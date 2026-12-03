import { getJson } from './api.js';
import { applyAssistant, applyTheme, forget, readStored, remember } from './appearance.js';
// Den fælles toast (step 46): viser også beskederne fra serveren (_Alerts) og findes som window.showToast på alle sider.
import './toast.js';
import { confirmDialog } from './confirm.js';

// Fælles script for alle sider (modul, ingen inline-scripts på grund af CSP).
// Registrerer service workeren, styrer skuffen på mobil og viser forbindelsen i sidebaren.

if ('serviceWorker' in navigator) {
  window.addEventListener('load', () => {
    navigator.serviceWorker.register('/sw.js').catch(() => {
      // Uden service worker virker appen stadig, bare ikke offline.
    });
  });
}

// Knapper med data-confirm spørger først i et vindue (js/confirm.js, step 47), fx før noget slettes for altid. Uden JavaScript sendes formularen bare.
// Klikket stoppes, mens vinduet er åbent. Siger brugeren ja, klikkes der igen på knappen (og kun den ene gang), så formularen sendes som normalt.
//   data-confirm="…"        spørgsmålet
//   data-confirm-title="…"  overskriften (standard: Er du sikker?)
//   data-confirm-ok="…"     tekst på den røde knap (standard: knappens title eller tekst, fx Slet)
const confirmedTriggers = new WeakSet();
let askingForConfirmation = false;

function confirmOptions(trigger) {
  const label = (trigger.dataset.confirmOk ?? trigger.getAttribute('title') ?? trigger.textContent ?? '').replace(/\s+/g, ' ').trim();
  return {
    title: trigger.dataset.confirmTitle ?? 'Er du sikker?',
    message: trigger.dataset.confirm,
    confirmText: label && label.length <= 30 ? label : 'Fortsæt'
  };
}

document.addEventListener('click', async (event) => {
  const trigger = event.target.closest('[data-confirm]');
  if (!trigger) return;
  if (confirmedTriggers.delete(trigger)) return;

  event.preventDefault();
  event.stopImmediatePropagation();
  if (askingForConfirmation) return;

  askingForConfirmation = true;
  try {
    if (await confirmDialog(confirmOptions(trigger))) {
      confirmedTriggers.add(trigger);
      trigger.click();
    }
  } finally {
    askingForConfirmation = false;
  }
}, true);

// Skuffen med menuen på mobil ("Mere" i bundnavigationen). Åben flyttes fokus ind i skuffen, og resten af siden kan ikke nås (inert).
// Escape, et klik ved siden af og en bredere skærm lukker den, og fokus kommer tilbage til knappen (step 24).
const navButton = document.querySelector('[data-nav-open]');
const sidebar = document.getElementById('sidebar');
const outsideNav = [document.querySelector('main'), document.querySelector('.bottom-nav')].filter(Boolean);

function openNav() {
  document.body.classList.add('nav-open');
  navButton?.setAttribute('aria-expanded', 'true');
  for (const element of outsideNav) element.inert = true;
  sidebar?.querySelector('a[href], button, summary')?.focus();
}

function closeNav(returnFocus) {
  if (!document.body.classList.contains('nav-open')) return;
  document.body.classList.remove('nav-open');
  navButton?.setAttribute('aria-expanded', 'false');
  for (const element of outsideNav) element.inert = false;
  if (returnFocus) navButton?.focus();
}

window.matchMedia('(min-width: 768px)').addEventListener('change', (event) => {
  if (event.matches) closeNav(false);
});

document.addEventListener('click', (event) => {
  if (event.target.closest('[data-nav-open]')) {
    openNav();
  } else if (event.target.closest('[data-nav-close]')) {
    closeNav(true);
  }

  // Luk brugermenuen, når der klikkes uden for den.
  for (const menu of document.querySelectorAll('details.user-menu[open]')) {
    if (!menu.contains(event.target)) menu.removeAttribute('open');
  }
});

document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape') {
    closeNav(true);
    for (const menu of document.querySelectorAll('details.user-menu[open]')) menu.removeAttribute('open');
  }
});

// Fanerne under Indstillinger rulles vandret på mobil: den aktive fane rulles frem, så den kan ses.
for (const tabs of document.querySelectorAll('nav.tabs')) {
  const active = tabs.querySelector('.tab.active');
  if (active && tabs.scrollWidth > tabs.clientWidth) {
    const offset = active.getBoundingClientRect().left - tabs.getBoundingClientRect().left;
    tabs.scrollLeft += offset - (tabs.clientWidth - active.offsetWidth) / 2;
  }
}

// Assistentens navn og billede fra sidste side vises med det samme. Statusfeltet henter de nyeste (js/appearance.js).
const stored = readStored();
if (stored) applyAssistant(stored.assistantName, stored.avatarUrl);

// Log ud glemmer navn, billede og tema på enheden.
document.addEventListener('submit', (event) => {
  if (event.target.closest('form[action$="/Account/Logout"]')) forget();
});

// Statusfeltet i sidebaren: forbindelsen til serveren (api) via /Connection/Status, og Offline uden net.
// Svaret har også assistentens navn og billede og brugerens tema, når api svarer.

const status = document.querySelector('[data-status]');
const STATUS_INTERVAL_MS = 30000;

// Tilstandene fra ConnectionViewModelMapper og den farve, de giver prikken (online = grøn).
const STATUS_STATE = { connected: 'online', warning: 'warning', unconfigured: 'checking', error: 'error' };

function showStatus(state, text, detail) {
  if (!status) return;
  status.dataset.state = state;
  status.querySelector('[data-status-text]').textContent = text;
  const detailElement = status.querySelector('[data-status-detail]');
  if (detailElement) {
    detailElement.textContent = detail ?? '';
    detailElement.hidden = !detail;
    detailElement.title = detail ?? '';
  }
}

async function refreshStatus() {
  if (!status) return;
  if (!navigator.onLine) {
    showStatus('offline', 'Offline');
    return;
  }

  try {
    const result = await getJson('/Connection/Status');
    showStatus(STATUS_STATE[result.state] ?? 'error', result.text, result.detail);
    if (result.assistantName) {
      applyAssistant(result.assistantName, result.avatarUrl);
      applyTheme(result.theme);
      remember(result);
    }
  } catch {
    showStatus('error', 'Ingen forbindelse til serveren');
  }
}

if (status) {
  showStatus('checking', 'Forbinder …');
  window.addEventListener('online', refreshStatus);
  window.addEventListener('offline', refreshStatus);
  setInterval(refreshStatus, STATUS_INTERVAL_MS);
  refreshStatus();
}
