// Svar fra sprogmodellen er utroværdigt indhold (step 07, Beslutninger): Markdown laves til HTML med marked
// og renses med DOMPurify, før det sættes ind. Billeder, formularer og style fjernes, og links åbner i en ny fane.
import { marked } from '/lib/marked/marked.esm.js';
import DOMPurify from '/lib/dompurify/purify.es.mjs';

marked.use({ gfm: true, breaks: true });

// Overskrifterne rykkes ét niveau ned (# bliver h2), fordi siden selv har sin h1. Så har hver side kun én h1, og overskrifterne
// i et svar eller et dokument ligger under sidens egen i skærmlæserens oversigt (step 24).
marked.use({
  renderer: {
    heading({ tokens, depth }) {
      const level = Math.min(depth + 1, 6);
      return `<h${level}>${this.parser.parseInline(tokens)}</h${level}>\n`;
    }
  }
});

// Et link til et dokument som Word, Excel eller PDF (step 55, værktøjet Eksportér dokument giver /Documents/Export/<id>?format=pdf).
// Det er et relativt link til appen selv og hentes som en fil med navnet fra api i stedet for at åbne en tom fane.
const EXPORT_LINK = /^\/Documents\/(?:Export\/[0-9a-f-]{36}\?format=(?:docx|xlsx|pdf)|ExportDocx\/[0-9a-f-]{36})$/i;

DOMPurify.addHook('afterSanitizeAttributes', (node) => {
  if (node.tagName === 'A' && node.hasAttribute('href')) {
    if (EXPORT_LINK.test(node.getAttribute('href'))) {
      node.setAttribute('download', '');
      node.removeAttribute('target');
      node.removeAttribute('rel');
      return;
    }

    node.setAttribute('target', '_blank');
    node.setAttribute('rel', 'noopener noreferrer');
  }
});

const options = {
  USE_PROFILES: { html: true },
  // Billeder ville hente fra fremmede adresser (og kunne sende data ud), og formularer hører ikke til i et svar.
  FORBID_TAGS: ['img', 'picture', 'source', 'video', 'audio', 'iframe', 'style', 'form', 'input', 'button', 'textarea', 'select'],
  FORBID_ATTR: ['style']
};

// En dansk dato i starten af en linje eller et punkt ("24. december 2027 er en fredag.", "- 24. december: Juleaftensdag")
// er ikke en nummereret liste. Punktummet efter dagen escapes derfor, undtagen i kodeblokke, hvor teksten vises, som den er.
const DANISH_DATE = /^([ \t]*(?:(?:[-*+>]|\d{1,9}[.)])[ \t]+)*\d{1,2})\.(?=[ \t]+(?:januar|februar|marts|april|maj|juni|juli|august|september|oktober|november|december)\b)/i;
const CODE_FENCE = /^[ \t]{0,3}(`{3,}|~{3,})/;

function escapeDanishDates(text) {
  let fence = null;
  return text.split('\n').map((line) => {
    const match = CODE_FENCE.exec(line);
    if (match) {
      if (fence === null) {
        fence = match[1][0];
      } else if (match[1][0] === fence) {
        fence = null;
      }
      return line;
    }
    return fence === null ? line.replace(DANISH_DATE, '$1\\.') : line;
  }).join('\n');
}

export function renderMarkdown(text) {
  return DOMPurify.sanitize(marked.parse(escapeDanishDates(text ?? ''), { async: false }), options);
}
