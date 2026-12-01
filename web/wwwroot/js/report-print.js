// Den printvenlige side for et referat (step 16): Markdown'en vises renset (js/markdown.js), og knappen åbner browserens udskrift, hvor
// referatet også kan gemmes som PDF.
import { renderMarkdown } from './markdown.js';

for (const element of document.querySelectorAll('[data-markdown]')) {
  element.innerHTML = renderMarkdown(element.textContent);
}

document.querySelector('[data-print]')?.addEventListener('click', () => window.print());
