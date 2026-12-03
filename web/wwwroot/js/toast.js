// Den fælles toast (step 46): en kort besked i øverste højre hjørne, der lukker af sig selv.
//
//   import { showToast } from './toast.js';          (i et modul)
//   showToast('Samtalen er slettet.');                (success, 3 sekunder)
//   showToast('Kunne ikke gemme.', { type: 'danger' });  (6 sekunder)
//   window.showToast(...)                              (overalt, hvor modulet er indlæst)
//
// Beskeder fra serveren (TempData efter en handling) står i views/Shared/_Alerts.cshtml som <template data-toast data-toast-type="…">.
// Modulet viser dem, når siden er indlæst. js/site.js importerer modulet, så det findes på alle sider, også login.

/** Hvor længe en toast står. En fejl får længere tid, så den ikke overses. */
export const TOAST_MS = 3000;
export const TOAST_ERROR_MS = 6000;

const ICONS = { success: 'circle-check', danger: 'circle-alert', warning: 'circle-alert', info: 'info' };
const TYPES = Object.keys(ICONS);
const SVG_NS = 'http://www.w3.org/2000/svg';

let stack = null;

function getStack() {
  if (stack?.isConnected) return stack;
  stack = document.createElement('div');
  stack.className = 'toast-stack';
  stack.dataset.toastStack = '';
  document.body.append(stack);
  return stack;
}

function icon(name, className = 'icon') {
  const svg = document.createElementNS(SVG_NS, 'svg');
  svg.setAttribute('class', className);
  svg.setAttribute('aria-hidden', 'true');
  const use = document.createElementNS(SVG_NS, 'use');
  use.setAttribute('href', `/lib/lucide/icons.svg#${name}`);
  svg.append(use);
  return svg;
}

/**
 * Viser en toast.
 * @param {string} message Beskeden. Vises som tekst, aldrig som HTML.
 * @param {{ type?: 'success'|'danger'|'warning'|'info', duration?: number, title?: string, href?: string }} [options]
 *   `duration` i millisekunder (0 = lukker kun med krydset), `title` en fed overskrift og `href` gør beskeden til et link.
 * @returns {HTMLElement} toasten, hvis kalderen vil lukke den (`toast.remove()`).
 */
export function showToast(message, options = {}) {
  const type = TYPES.includes(options.type) ? options.type : 'success';
  const duration = options.duration ?? (type === 'danger' ? TOAST_ERROR_MS : TOAST_MS);

  const toast = document.createElement('div');
  toast.className = `toast toast-${type}`;
  // En fejl læses op med det samme. Resten venter, til skærmlæseren er færdig.
  toast.setAttribute('role', type === 'danger' ? 'alert' : 'status');

  const body = document.createElement(options.href ? 'a' : 'div');
  body.className = 'toast-body';
  if (options.href) body.href = options.href;
  if (options.title) {
    const title = document.createElement('strong');
    title.textContent = options.title;
    body.append(title);
  }
  if (message || !options.title) {
    const text = document.createElement('span');
    text.textContent = message;
    body.append(text);
  }

  const close = document.createElement('button');
  close.type = 'button';
  close.className = 'toast-close';
  close.setAttribute('aria-label', 'Luk beskeden');
  close.append(icon('x', 'icon icon-s'));

  toast.append(icon(ICONS[type], 'icon toast-icon'), body, close);
  getStack().append(toast);

  let timer = null;
  let remaining = duration;
  let startedAt = 0;

  const dismiss = () => {
    clearTimeout(timer);
    if (!toast.isConnected) return;
    toast.classList.add('toast-leaving');
    // Uden animation (reduceret bevægelse) sker transitionend aldrig, så toasten fjernes også efter en frist.
    const done = () => toast.remove();
    toast.addEventListener('transitionend', done, { once: true });
    setTimeout(done, 400);
  };

  // Musen eller tastaturet på toasten stopper uret, så den kan læses og klikkes. Når den slipper, fortsætter tiden.
  const start = () => {
    if (!(remaining > 0)) return;
    startedAt = Date.now();
    clearTimeout(timer);
    timer = setTimeout(dismiss, remaining);
  };
  const pause = () => {
    if (!(remaining > 0) || !timer) return;
    clearTimeout(timer);
    timer = null;
    remaining = Math.max(1000, remaining - (Date.now() - startedAt));
  };

  close.addEventListener('click', dismiss);
  toast.addEventListener('mouseenter', pause);
  toast.addEventListener('mouseleave', start);
  toast.addEventListener('focusin', pause);
  toast.addEventListener('focusout', start);
  start();

  return toast;
}

window.showToast = showToast;

// Beskederne fra serveren (_Alerts): vis hver og én og fjern skabelonen, så en genindlæsning fra historikken ikke viser dem igen.
function showServerMessages() {
  for (const template of document.querySelectorAll('template[data-toast]')) {
    const message = template.content.textContent.trim() || template.textContent.trim();
    template.remove();
    if (message) showToast(message, { type: template.dataset.toastType });
  }
}

showServerMessages();
