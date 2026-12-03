// Bekræftelsesvinduet (step 47): erstatter browserens egen confirm-boks, så alle spørgsmål ser ens ud og følger appens tema.
//
//   import { confirmDialog } from './confirm.js';
//   if (await confirmDialog({ message: 'Samtalen slettes for altid.', confirmText: 'Slet' })) { … }
//
// Knapper med data-confirm bruger vinduet automatisk (js/site.js). Vinduet er et <dialog> som det under Ny samtale (.dialog):
// fokus går ind i vinduet og tilbage til knappen, Escape og et klik ved siden af er Annuller, og Tab bliver i vinduet.
// Fokus ligger på Annuller, så et tryk på Enter aldrig sletter noget.

const SVG_NS = 'http://www.w3.org/2000/svg';

function icon(name) {
  const svg = document.createElementNS(SVG_NS, 'svg');
  svg.setAttribute('class', 'icon');
  svg.setAttribute('aria-hidden', 'true');
  const use = document.createElementNS(SVG_NS, 'use');
  use.setAttribute('href', `/lib/lucide/icons.svg#${name}`);
  svg.append(use);
  return svg;
}

function element(tag, className, text) {
  const result = document.createElement(tag);
  if (className) result.className = className;
  if (text !== undefined) result.textContent = text;
  return result;
}

let counter = 0;

/**
 * Viser vinduet og venter på svaret.
 * @param {{ title?: string, message: string, confirmText?: string, cancelText?: string, danger?: boolean }} options
 * @returns {Promise<boolean>} true, hvis brugeren bekræftede.
 */
export function confirmDialog({ title = 'Er du sikker?', message, confirmText = 'Fortsæt', cancelText = 'Annuller', danger = true } = {}) {
  const dialog = document.createElement('dialog');
  if (typeof dialog.showModal !== 'function') {
    // En meget gammel browser uden <dialog>: brug browserens egen boks, så intet slettes uden et spørgsmål.
    return Promise.resolve(window.confirm(message));
  }

  const id = `confirm-dialog-${++counter}`;
  dialog.className = 'dialog dialog-confirm';
  dialog.setAttribute('aria-labelledby', `${id}-title`);
  dialog.setAttribute('aria-describedby', `${id}-text`);

  const iconBox = element('span', `dialog-icon${danger ? ' dialog-icon-danger' : ''}`);
  iconBox.setAttribute('aria-hidden', 'true');
  iconBox.append(icon(danger ? 'trash-2' : 'circle-alert'));
  const heading = element('h2', null, title);
  heading.id = `${id}-title`;
  const text = element('p', null, message);
  text.id = `${id}-text`;
  const body = element('div', 'dialog-body');
  body.append(iconBox, heading, text);

  const cancel = element('button', 'btn btn-secondary', cancelText);
  cancel.type = 'button';
  cancel.autofocus = true;
  const confirm = element('button', `btn ${danger ? 'btn-danger' : 'btn-primary'}`);
  confirm.type = 'button';
  confirm.append(icon(danger ? 'trash-2' : 'check'), confirmText);
  const actions = element('div', 'dialog-actions');
  actions.append(cancel, confirm);

  dialog.append(body, actions);
  document.body.append(dialog);

  const opener = document.activeElement;

  return new Promise((resolve) => {
    cancel.addEventListener('click', () => dialog.close('cancel'));
    confirm.addEventListener('click', () => dialog.close('confirm'));
    // Et klik uden for vinduet rammer selve <dialog>-elementet (der er ingen polstring), og det er Annuller.
    dialog.addEventListener('click', (event) => {
      if (event.target === dialog) dialog.close('cancel');
    });
    dialog.addEventListener('close', () => {
      const confirmed = dialog.returnValue === 'confirm';
      dialog.remove();
      if (opener instanceof HTMLElement && opener.isConnected) opener.focus();
      resolve(confirmed);
    }, { once: true });

    dialog.showModal();
    cancel.focus();
  });
}
