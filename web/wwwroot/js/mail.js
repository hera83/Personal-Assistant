// Siden for en mail (step 20): afsenderens HTML er utroværdigt indhold. Den står som tekst i <template data-mail-html> og renses med DOMPurify,
// før den vises: billeder (de kunne fortælle afsenderen, at mailen er åbnet), styles, formularer, scripts og indlejret indhold fjernes, og links
// åbner i en ny fane uden at sende adressen videre. Uden JavaScript vises mailens tekst.
import DOMPurify from '/lib/dompurify/purify.es.mjs';

const template = document.querySelector('[data-mail-html]');
const target = document.querySelector('[data-mail-body]');
const text = document.querySelector('[data-mail-text]');

if (template && target) {
  const html = template.content.textContent ?? '';
  DOMPurify.addHook('afterSanitizeAttributes', (node) => {
    if (node.tagName === 'A' && node.hasAttribute('href')) {
      node.setAttribute('target', '_blank');
      node.setAttribute('rel', 'noopener noreferrer');
    }
  });
  const clean = DOMPurify.sanitize(html, {
    USE_PROFILES: { html: true },
    FORBID_TAGS: ['img', 'picture', 'source', 'video', 'audio', 'track', 'iframe', 'frame', 'frameset', 'object', 'embed', 'style', 'link', 'meta',
      'base', 'form', 'input', 'button', 'textarea', 'select', 'option', 'svg', 'math', 'canvas'],
    FORBID_ATTR: ['style', 'background', 'srcset', 'poster', 'formaction', 'class', 'id']
  });
  if (clean.trim().length > 0) {
    target.innerHTML = clean;
    target.hidden = false;
    if (text) {
      text.hidden = true;
    }

    if (/<img[\s>]/i.test(html)) {
      const note = document.querySelector('[data-mail-images]');
      if (note) {
        note.hidden = false;
      }
    }
  }
}
