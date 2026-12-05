import { requestToken } from './api.js';
import { showToast } from './toast.js';

// Indstillinger → Oplæsning (step 58): Lyt afspiller teksten i Prøv oplæsningen med brugerens stemme, og søgefeltet filtrerer de
// indbyggede forkortelser. Vis virker uden JavaScript (en almindelig formular), så knappen Lyt og søgefeltet vises først her.

const LISTEN_TEXT = 'Lyt';
const STOP_TEXT = 'Stop';

const form = document.querySelector('[data-read-aloud-form]');
if (form) {
  const text = form.querySelector('[data-read-aloud-text]');
  const listen = form.querySelector('[data-read-aloud-listen]');
  const label = listen.querySelector('[data-read-aloud-listen-label]');
  const icon = listen.querySelector('use');
  const status = form.querySelector('[data-read-aloud-status]');
  let audio = null;
  let url = null;
  let request = null;

  const setButton = (playing) => {
    label.textContent = playing ? STOP_TEXT : LISTEN_TEXT;
    icon.setAttribute('href', `/lib/lucide/icons.svg#${playing ? 'square' : 'play'}`);
  };

  const reset = (message = '') => {
    audio?.pause();
    audio = null;
    if (url) URL.revokeObjectURL(url);
    url = null;
    request = null;
    listen.removeAttribute('aria-busy');
    setButton(false);
    status.textContent = message;
  };

  const fail = (message) => {
    reset(message);
    showToast(message, { type: 'danger' });
  };

  const play = async () => {
    const value = text.value.trim();
    if (!value) {
      reset('Skriv en tekst, du vil høre.');
      text.focus();
      return;
    }

    const controller = new AbortController();
    request = controller;
    listen.setAttribute('aria-busy', 'true');
    setButton(true);
    status.textContent = 'Henter lyden …';
    let response;
    try {
      response = await fetch('/ReadAloud/Speak', {
        method: 'POST',
        credentials: 'same-origin',
        headers: { 'Content-Type': 'application/json', Accept: 'audio/wav, application/json', RequestVerificationToken: requestToken() },
        body: JSON.stringify({ text: value }),
        signal: controller.signal
      });
    } catch {
      if (request === controller) fail('Ingen forbindelse til serveren. Prøv igen.');
      return;
    }

    if (request !== controller) return;
    if (!response.ok || !response.headers.get('content-type')?.includes('audio/')) {
      const data = response.headers.get('content-type')?.includes('json') ? await response.json().catch(() => null) : null;
      if (request === controller) fail(data?.message ?? 'Teksten kan ikke læses op lige nu.');
      return;
    }

    const blob = await response.blob();
    if (request !== controller) return;
    url = URL.createObjectURL(blob);
    audio = new Audio(url);
    audio.addEventListener('ended', () => reset('Teksten er læst op.'));
    listen.removeAttribute('aria-busy');
    status.textContent = 'Læser op …';
    try {
      await audio.play();
    } catch {
      fail('Browseren ville ikke afspille lyden. Klik på Lyt igen.');
    }
  };

  listen.addEventListener('click', () => {
    if (request || audio) {
      request?.abort();
      reset('Oplæsningen er stoppet.');
      return;
    }
    play();
  });

  listen.hidden = false;
}

// Søgning i de indbyggede forkortelser: i begge kolonner, uden forskel på store og små bogstaver.
const builtIn = document.querySelector('[data-builtin]');
if (builtIn) {
  const field = builtIn.querySelector('[data-builtin-search-field]');
  const search = builtIn.querySelector('[data-builtin-search]');
  const rows = [...builtIn.querySelectorAll('[data-builtin-row]')];
  const none = builtIn.querySelector('[data-builtin-none]');

  search.addEventListener('input', () => {
    const query = search.value.trim().toLocaleLowerCase('da');
    let shown = 0;
    for (const row of rows) {
      const match = !query || row.textContent.toLocaleLowerCase('da').includes(query);
      row.hidden = !match;
      if (match) shown++;
    }
    none.hidden = shown > 0;
  });

  field.hidden = false;
}
