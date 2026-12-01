// Indstillinger (step 10): temaet skifter med det samme, når det vælges på Generelt, og Soul-fanen har Rediger, Forhåndsvisning
// (Markdown renset med js/markdown.js) og Eksempel på prompt (POST /Settings/PromptPreview). Uden JavaScript virker siderne som formularer.
import { postJson } from './api.js';
import { applyTheme } from './appearance.js';
import { renderMarkdown } from './markdown.js';

// ---------- Generelt: temaet ----------
const general = document.querySelector('[data-settings-general]');
if (general) {
  const chosen = () => general.querySelector('[data-theme-choice]:checked')?.value;
  general.addEventListener('change', (event) => {
    if (event.target.matches('[data-theme-choice]')) applyTheme(chosen());
  });

  // Nulstil ændringer sætter formularen tilbage. Temaet følger med, når browseren har nulstillet felterne.
  general.addEventListener('reset', () => setTimeout(() => applyTheme(chosen() ?? general.dataset.savedTheme), 0));

  // Forlades siden uden at gemme, gælder det gemte tema igen. Gemmes formularen, gælder det valgte.
  let saving = false;
  general.addEventListener('submit', () => { saving = true; });
  window.addEventListener('pagehide', () => {
    if (!saving) applyTheme(general.dataset.savedTheme);
  });
}

// ---------- Soul: faner, forhåndsvisning og eksempel på prompt ----------
const soul = document.querySelector('[data-soul-form]');
if (soul) {
  const tabs = soul.querySelector('[data-soul-tabs]');
  const editor = soul.querySelector('[data-soul-editor]');
  const preview = soul.querySelector('[data-soul-panel="preview"]');
  const prompt = soul.querySelector('[data-soul-prompt]');
  let requested = null;

  tabs.hidden = false;
  soul.querySelector('[data-soul-nojs]').hidden = true;

  async function showPrompt() {
    const text = editor.value;
    if (requested === text) return;
    requested = text;
    prompt.textContent = 'Henter eksemplet …';
    try {
      const result = await postJson(soul.dataset.previewUrl, { soul: text });
      prompt.textContent = result.ok ? (result.data?.prompt ?? result.data?.error ?? 'Eksemplet kunne ikke laves.') : 'Eksemplet kunne ikke laves.';
      if (!result.ok || !result.data?.prompt) requested = null;
    } catch {
      prompt.textContent = 'Ingen forbindelse til serveren. Prøv igen.';
      requested = null;
    }
  }

  function select(name) {
    for (const tab of tabs.querySelectorAll('[data-soul-tab]')) {
      const active = tab.dataset.soulTab === name;
      tab.classList.toggle('active', active);
      tab.setAttribute('aria-selected', String(active));
    }

    for (const panel of soul.querySelectorAll('[data-soul-panel]')) panel.hidden = panel.dataset.soulPanel !== name;
    if (name === 'preview') {
      preview.innerHTML = editor.value.trim() ? renderMarkdown(editor.value) : '<p class="muted">Soul\'en er tom.</p>';
    } else if (name === 'prompt') {
      showPrompt();
    }
  }

  tabs.addEventListener('click', (event) => {
    const tab = event.target.closest('[data-soul-tab]');
    if (tab) select(tab.dataset.soulTab);
  });

  // Nulstil ændringer går tilbage til redigering, så det gemte kan ses.
  soul.addEventListener('reset', () => setTimeout(() => select('edit'), 0));

  // Uden JavaScript viser siden eksemplet under editoren. Med JavaScript startes altid i Rediger.
  select('edit');
}
