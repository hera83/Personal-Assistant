// Test modeller på siden Modelroller (views/ModelRoles/Index.cshtml). Rollerne testes én ad gangen med /ModelRoles/TestRole.
// Tabellen står klar med det samme med en række pr. rolle (Venter, Tester … med en tæller og færdig), så man kan se, hvad der sker,
// også mens en model indlæses (et minut ved en kold indlæsning). Rækkefølgen er samlet efter model (se ModelRolesViewModelMapper).
// Uden JavaScript sendes formularen og tester alle roller på én gang.
import { postJson } from './api.js';

const SLOW_AFTER_SECONDS = 10;
const TABLE_COLUMNS = 8;

const form = document.querySelector('[data-test-form]');
const table = document.querySelector('[data-test-table]');
const body = document.querySelector('[data-test-results]');
const status = document.querySelector('[data-test-status]');
const progress = document.querySelector('[data-test-progress]');
const button = document.querySelector('[data-test-button]');
const icon = document.querySelector('[data-test-icon]');
const spinner = document.querySelector('[data-test-spinner]');
const label = document.querySelector('[data-test-label]');

function cell(row, text, className) {
  const td = document.createElement('td');
  td.textContent = text ?? '–';
  if (className) td.className = className;
  row.append(td);
  return td;
}

function badge(td, ok) {
  const span = document.createElement('span');
  span.className = ok ? 'badge badge-success' : 'badge badge-danger';
  span.textContent = ok ? 'OK' : 'Fejl';
  td.replaceChildren(span);
}

/** 7 s, 1 min 5 s. */
function formatDuration(seconds) {
  const total = Math.max(0, Math.round(seconds));
  return total < 60 ? `${total} s` : `${Math.floor(total / 60)} min ${total % 60} s`;
}

/** En rolle, der venter på sin tur. Samme antal kolonner som resultatet, så tabellen ikke hopper, når rækken skiftes. */
function pendingRow(role) {
  const row = document.createElement('tr');
  row.dataset.state = 'waiting';
  row.dataset.role = role.role;
  cell(row, role.name);
  cell(row, role.model || '–');
  const outcome = cell(row, '');
  const waiting = document.createElement('span');
  waiting.className = 'badge';
  waiting.textContent = 'Venter';
  outcome.append(waiting);
  for (let index = row.cells.length; index < TABLE_COLUMNS; index += 1) {
    cell(row, '–');
  }
  return row;
}

/** Rækken for den rolle, der testes nu: en spinner og tiden, der går. */
function markRunning(row) {
  row.dataset.state = 'running';
  const running = document.createElement('span');
  running.className = 'badge badge-info';
  const dot = document.createElement('span');
  dot.className = 'spinner';
  dot.setAttribute('aria-hidden', 'true');
  running.append(dot, 'Tester …');
  row.cells[2].replaceChildren(running);
  row.cells[3].textContent = '0 s';
  row.cells[3].classList.add('nowrap', 'test-timer');
}

/** Hvert sekund: tiden på rækken, og efter lidt tid en forklaring på, hvorfor det tager så lang tid. */
function tick(row, startedAt) {
  const seconds = (performance.now() - startedAt) / 1000;
  row.cells[3].textContent = formatDuration(seconds);
  if (seconds >= SLOW_AFTER_SECONDS && !row.querySelector('[data-test-slow]')) {
    const note = document.createElement('div');
    note.className = 'small muted';
    note.dataset.testSlow = '';
    note.textContent = 'Modellen indlæses på serveren. Det kan tage et minut.';
    row.cells[2].append(note);
  }
}

function resultRow(result) {
  const row = document.createElement('tr');
  row.dataset.state = 'done';
  row.dataset.role = result.role ?? '';
  cell(row, result.displayName);
  cell(row, result.modelName);
  const outcome = cell(row, '');
  badge(outcome, result.ok);
  if (!result.ok && result.error) {
    const error = document.createElement('div');
    error.className = 'text-danger small';
    error.textContent = result.error;
    outcome.append(error);
  }
  if (result.toolsText) {
    const tools = document.createElement('div');
    tools.className = result.toolsOk ? 'muted small' : 'text-warning small';
    tools.textContent = result.toolsText;
    outcome.append(tools);
  }
  if (result.transcriptText) {
    const heard = document.createElement('div');
    heard.className = 'muted small';
    heard.textContent = result.transcriptText;
    outcome.append(heard);
  }
  cell(row, result.secondsText, 'nowrap');
  cell(row, result.loadText, 'nowrap');
  cell(row, result.tokensPerSecondText);
  cell(row, result.contextText);
  const vram = cell(row, result.vramText);
  if (result.fullyInVram === false) {
    const note = document.createElement('div');
    note.className = 'text-warning small';
    note.textContent = 'En del ligger i RAM og er langsommere.';
    vram.append(note);
  }
  return row;
}

/** Knappen viser, at testen kører. Den er ikke `disabled`, så tastaturfokus bliver, hvor det var. */
function setBusy(busy) {
  button.setAttribute('aria-busy', String(busy));
  form.dataset.busy = String(busy);
  // `hidden` er kun en egenskab på HTML-elementer og ikke på SVG, så ikonet skjules med attributten.
  icon.toggleAttribute('hidden', busy);
  spinner.toggleAttribute('hidden', !busy);
  label.textContent = busy ? 'Tester …' : 'Test modeller';
}

/** Resultaterne for én rolle. Går kaldet galt, står fejlen på rollens række, og de andre roller testes stadig. */
async function testRole(role) {
  try {
    const response = await postJson(`/ModelRoles/TestRole?role=${encodeURIComponent(role.role)}`);
    if (!response.ok || !Array.isArray(response.data)) {
      throw new Error(`svar ${response.status}`);
    }

    if (response.data.length > 0) {
      return response.data;
    }

    return [{ role: role.role, displayName: role.name, modelName: role.model, ok: false, error: 'Rollen blev ikke testet.', secondsText: '–' }];
  } catch (error) {
    // Uden net kaster fetch en TypeError med browserens engelske tekst. Så vises samme besked som resten af appen (step 24).
    const text = error instanceof TypeError ? 'Ingen forbindelse til serveren. Prøv igen.' : `Testen kunne ikke køre (${error.message}).`;
    return [{ role: role.role, displayName: role.name, modelName: role.model, ok: false, error: text, secondsText: '–' }];
  }
}

if (form && body && table && status && progress && button && icon && spinner && label) {
  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    if (form.dataset.busy === 'true') {
      return;
    }

    const roles = JSON.parse(form.dataset.roles || '[]');
    if (roles.length === 0) {
      status.textContent = 'Der er ingen roller at teste. Ret fejlene ved rollerne, og prøv igen.';
      return;
    }

    setBusy(true);
    const rows = roles.map(pendingRow);
    body.replaceChildren(...rows);
    table.hidden = false;
    progress.max = roles.length;
    progress.value = 0;
    progress.hidden = false;

    const startedAt = performance.now();
    let passed = 0;
    let failed = 0;
    for (let index = 0; index < roles.length; index += 1) {
      const role = roles[index];
      const row = rows[index];
      status.textContent = `Tester ${role.name} (${index + 1} af ${roles.length}). Kold indlæsning af en model kan tage et minut.`;
      markRunning(row);
      const roleStartedAt = performance.now();
      const timer = window.setInterval(() => tick(row, roleStartedAt), 1000);
      const results = await testRole(role);
      window.clearInterval(timer);

      row.replaceWith(...results.map(resultRow));
      passed += results.filter((x) => x.ok).length;
      failed += results.filter((x) => !x.ok).length;
      progress.value = index + 1;
    }

    const summary = failed === 0 ? `${passed} af ${passed} roller er OK` : `${passed} af ${passed + failed} roller er OK, ${failed} med fejl`;
    status.textContent = `Færdig på ${formatDuration((performance.now() - startedAt) / 1000)}: ${summary}. Genindlæs siden for at se målingerne i budgettet.`;
    setBusy(false);
  });
}
