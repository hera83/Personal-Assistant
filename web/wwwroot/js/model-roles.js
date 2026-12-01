// Test modeller på siden Modelroller (views/ModelRoles/Index.cshtml). Rollerne testes én ad gangen med /ModelRoles/TestRole,
// så resultaterne vises, efterhånden som de kommer. Uden JavaScript sendes formularen og tester alle roller på én gang.
import { postJson } from './api.js';

const form = document.querySelector('[data-test-form]');
const table = document.querySelector('[data-test-table]');
const body = document.querySelector('[data-test-results]');
const status = document.querySelector('[data-test-status]');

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

function showResult(result) {
  const row = document.createElement('tr');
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
  body.append(row);
}

if (form && body && table && status) {
  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    const roles = JSON.parse(form.dataset.roles || '[]');
    const button = form.querySelector('button');
    button.disabled = true;
    body.replaceChildren();
    table.hidden = false;

    for (const { role, name } of roles) {
      status.textContent = `Tester ${name} … Kold indlæsning af en model kan tage et minut.`;
      try {
        const response = await postJson(`/ModelRoles/TestRole?role=${encodeURIComponent(role)}`);
        if (!response.ok || !Array.isArray(response.data)) {
          throw new Error(`svar ${response.status}`);
        }
        response.data.forEach(showResult);
      } catch (error) {
        // Uden net kaster fetch en TypeError med browserens engelske tekst. Så vises samme besked som resten af appen (step 24).
        const text = error instanceof TypeError ? 'Ingen forbindelse til serveren. Prøv igen.' : `Testen kunne ikke køre (${error.message}).`;
        showResult({ displayName: name, modelName: '', ok: false, error: text, secondsText: '–' });
      }
    }

    status.textContent = 'Færdig. Genindlæs siden for at se målingerne i budgettet.';
    button.disabled = false;
  });
}
