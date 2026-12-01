// Siderne under Dokumenter: Markdown vises renset (js/markdown.js), CSV vises som en tabel, editoren har Rediger og Forhåndsvisning,
// og en fil uploades, så snart den er valgt (data-confirm spørger i js/site.js). Uden JavaScript virker siderne som formularer,
// og teksten vises, som den er.
import { renderMarkdown } from './markdown.js';

// Så mange rækker vises højst i en CSV-tabel. Resten ses i editoren eller i filen.
const MAX_ROWS = 500;

for (const element of document.querySelectorAll('[data-markdown]')) {
  element.innerHTML = renderMarkdown(element.textContent);
}

for (const element of document.querySelectorAll('[data-csv]')) {
  const text = element.textContent;
  element.replaceChildren(csvTable(text));
}

for (const editor of document.querySelectorAll('[data-doc-editor]')) {
  setUpEditor(editor);
}

// Upload: filen sendes, så snart den er valgt. Knappen til uden JavaScript skjules.
for (const input of document.querySelectorAll('[data-auto-submit]')) {
  input.addEventListener('change', () => {
    if (input.files.length > 0) input.form.requestSubmit();
  });
  for (const button of input.form.querySelectorAll('[data-nojs]')) button.hidden = true;
}

function setUpEditor(editor) {
  const tabs = editor.querySelector('[data-editor-tabs]');
  const text = editor.querySelector('[data-editor-text]');
  const preview = editor.querySelector('[data-editor-preview]');
  if (!tabs) return;

  tabs.hidden = false;
  tabs.addEventListener('click', (event) => {
    const tab = event.target.closest('[data-editor-tab]');
    if (!tab) return;
    const showPreview = tab.dataset.editorTab === 'preview';
    for (const other of tabs.querySelectorAll('[data-editor-tab]')) {
      const active = other === tab;
      other.classList.toggle('active', active);
      other.setAttribute('aria-selected', String(active));
    }

    if (showPreview) {
      if (editor.dataset.kind === 'csv') preview.replaceChildren(csvTable(text.value));
      else preview.innerHTML = text.value.trim() ? renderMarkdown(text.value) : '<p class="muted">Filen er tom.</p>';
    }

    text.hidden = showPreview;
    preview.hidden = !showPreview;
  });
}

// En tabel ud fra CSV-tekst. Skilletegnet er semikolon, komma eller tabulator, alt efter hvad første linje bruger mest.
function csvTable(text) {
  const rows = parseCsv(text.replace(/\r\n?/g, '\n'));
  const wrap = document.createElement('div');
  wrap.className = 'table-wrap';
  if (rows.length === 0) {
    const empty = document.createElement('p');
    empty.className = 'muted';
    empty.textContent = 'Filen er tom.';
    wrap.append(empty);
    return wrap;
  }

  const table = document.createElement('table');
  table.className = 'table csv-table';
  const head = document.createElement('thead');
  head.append(row(rows[0], 'th'));
  const body = document.createElement('tbody');
  for (const values of rows.slice(1, MAX_ROWS + 1)) body.append(row(values, 'td'));
  table.append(head, body);
  wrap.append(table);
  if (rows.length > MAX_ROWS + 1) {
    const more = document.createElement('p');
    more.className = 'field-hint';
    more.textContent = `Viser de første ${MAX_ROWS} rækker af ${rows.length - 1}.`;
    wrap.append(more);
  }

  return wrap;
}

function row(values, cell) {
  const tr = document.createElement('tr');
  for (const value of values) {
    const td = document.createElement(cell);
    td.textContent = value;
    tr.append(td);
  }
  return tr;
}

function parseCsv(text) {
  const firstLine = text.split('\n', 1)[0];
  const delimiter = [';', ',', '\t'].reduce((best, candidate) =>
    firstLine.split(candidate).length > firstLine.split(best).length ? candidate : best, ';');
  const rows = [];
  let values = [];
  let value = '';
  let quoted = false;
  for (let i = 0; i < text.length; i++) {
    const char = text[i];
    if (quoted) {
      if (char === '"' && text[i + 1] === '"') {
        value += '"';
        i++;
      } else if (char === '"') {
        quoted = false;
      } else {
        value += char;
      }
    } else if (char === '"' && value === '') {
      quoted = true;
    } else if (char === delimiter) {
      values.push(value);
      value = '';
    } else if (char === '\n') {
      values.push(value);
      if (values.some((x) => x.trim() !== '')) rows.push(values);
      values = [];
      value = '';
    } else {
      value += char;
    }
  }

  values.push(value);
  if (values.some((x) => x.trim() !== '')) rows.push(values);
  return rows;
}
