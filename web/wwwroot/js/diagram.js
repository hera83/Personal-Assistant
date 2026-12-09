// Procesdiagrammer i chatten (step 99). Viser det diagram, værktøjet Vis procesdiagram (api, step 98) sender som `display` (type `diagram`): Mermaid-koden
// tegnes til SVG i en skjult, isoleret ramme (/diagram-frame.html, js/diagram-frame.js) og vises som et billede (<img src="data:image/svg+xml,…">).
//
// Hvorfor en ramme: Mermaid bygger sit SVG med inline-styles, som appens CSP ikke tillader (og ikke skal), og koden kan komme fra et dokument, en mail eller en
// webside, som assistenten har læst. Rammen er en <iframe sandbox="allow-scripts"> uden allow-same-origin og har sin egen CSP (SecurityHeadersMiddleware), så den
// ikke kan se siden, cookies eller lager og ikke kan hente noget. Det, der kommer ud, er en tekst med SVG, som vises som billede: et SVG som billede kan hverken
// køre scripts eller hente noget. Teksten fra serveren sættes med textContent.
//
// Mermaid er stort (5,5 MB), så rammen oprettes først, når det første diagram skal tegnes. Der tegnes ét diagram ad gangen. Farverne kommer fra sidens egne
// farver (lyst og mørkt tema), og diagrammerne tegnes igen, når temaet skifter. Diagrammet er kun til øjet og læses aldrig op.

const SVG_NS = 'http://www.w3.org/2000/svg';
const ICONS = '/lib/lucide/icons.svg';
const FRAME_URL = '/diagram-frame.html';

/** Så længe venter siden på, at rammen har hentet Mermaid, og på, at ét diagram bliver tegnet. */
export const FRAME_TIMEOUT_MS = 30000;
export const RENDER_TIMEOUT_MS = 20000;

export const TIMEOUT_TEXT = 'Diagrammet kunne ikke tegnes i tide.';
const MAX_ERROR_CHARS = 300;
const MIN_ZOOM = 0.25;
const MAX_ZOOM = 4;
const ZOOM_STEP = 1.25;

// ---------------------------------------------------------------------------------------------------------------------------------------
// Rene funktioner (kan afprøves uden en side)
// ---------------------------------------------------------------------------------------------------------------------------------------

/** Diagrammet fra api's display, eller null, hvis der intet er at vise (andre typer, ingen kode). */
export function buildModel(spec) {
  if (!spec || typeof spec !== 'object' || spec.type !== 'diagram') return null;
  const code = typeof spec.code === 'string' ? spec.code.trim() : '';
  if (!code) return null;
  const text = (value) => (typeof value === 'string' ? value.trim() : '');
  return {
    title: text(spec.title) || 'Procesdiagram',
    kind: text(spec.kind),
    kindLabel: text(spec.kindLabel) || 'Procesdiagram',
    code
  };
}

/**
 * Mermaids fejl på dansk og kort: linjen og det, den ventede (»Fejl i linje 2. Expecting 'SQE', … got 'PS'«). Kodestykket og pilen i fejlen udelades, for koden står
 * under Vis koden.
 */
export function describeError(raw) {
  const text = String(raw ?? '').replace(/\r/g, '');
  if (text === TIMEOUT_TEXT) return TIMEOUT_TEXT;
  const lines = text.split('\n').map((line) => line.trim()).filter((line) => line && !/^\.{3}/.test(line) && !/^-+\^?$/.test(line));
  if (lines.length === 0) return 'Mermaid kunne ikke læse koden.';
  const first = lines[0].replace(/^(?:Parse|Lexical Parse) error on line (\d+):?/i, 'Fejl i linje $1.').replace(/^Error:\s*/i, '');
  const rest = lines.slice(1).join(' ');
  const result = rest ? `${first} ${rest}` : first;
  return result.length > MAX_ERROR_CHARS ? `${result.slice(0, MAX_ERROR_CHARS - 1)}…` : result;
}

/**
 * Beskeden til assistenten, når diagrammet ikke kunne tegnes. Den nævner Mermaid og at vise diagrammet igen, så api forstår den som en bøn om et procesdiagram
 * (DiagramRequest.Asks), og sætter fejlen sidst, efter et punktum.
 */
export function fixMessage(model, error) {
  const title = model.title.length > 80 ? `${model.title.slice(0, 79)}…` : model.title;
  return `Mermaid-koden til procesdiagrammet »${title}« kan ikke tegnes. Ret koden, og vis procesdiagrammet igen med show_diagram. Fejlen: ${describeError(error)}`;
}

/** SVG'et som en adresse til et billede. */
export function svgDataUrl(svg) {
  return `data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}`;
}

/** Størrelsen på et diagram, når det skal fylde `available` px i bredden (højst 100 %). */
export function fitScale(naturalWidth, naturalHeight, availableWidth, availableHeight) {
  if (!(naturalWidth > 0) || !(naturalHeight > 0)) return 1;
  const ratio = Math.min(availableWidth / naturalWidth, availableHeight > 0 ? availableHeight / naturalHeight : Infinity);
  return Math.max(MIN_ZOOM, Math.min(1, Number.isFinite(ratio) ? ratio : 1));
}

export function clampZoom(scale) {
  return Math.max(MIN_ZOOM, Math.min(MAX_ZOOM, scale));
}

// ---------------------------------------------------------------------------------------------------------------------------------------
// Rammen, der tegner
// ---------------------------------------------------------------------------------------------------------------------------------------

let frame = null;
let frameReady = null; // { promise, resolve }
let nextId = 0;
const pending = new Map();
const queue = [];
let pumping = false;

function startFrame() {
  frame?.remove();
  frame = document.createElement('iframe');
  frame.className = 'diagram-frame';
  frame.setAttribute('sandbox', 'allow-scripts');
  frame.setAttribute('aria-hidden', 'true');
  frame.tabIndex = -1;
  frame.title = '';
  let resolve = () => {};
  const promise = new Promise((done) => { resolve = done; });
  frameReady = { promise, resolve };
  frame.src = FRAME_URL;
  document.body.append(frame);
}

window.addEventListener('message', (event) => {
  if (!frame || event.source !== frame.contentWindow) return;
  const message = event.data;
  if (!message || typeof message !== 'object') return;
  if (message.ready === true) {
    frameReady?.resolve(true);
    return;
  }

  if (typeof message.id === 'number') pending.get(message.id)?.(message);
});

function waitForFrame() {
  if (!frame) startFrame();
  const current = frameReady;
  return Promise.race([
    current.promise,
    new Promise((resolve) => setTimeout(() => resolve(false), FRAME_TIMEOUT_MS))
  ]);
}

async function renderOne(job) {
  if (!(await waitForFrame())) {
    startFrame(); // en ramme, der ikke blev klar, prøves forfra ved næste diagram
    return { ok: false, error: TIMEOUT_TEXT };
  }

  const id = ++nextId;
  return new Promise((resolve) => {
    const timer = setTimeout(() => {
      pending.delete(id);
      startFrame(); // en ramme, der hænger, erstattes, så de næste diagrammer ikke venter på den
      resolve({ ok: false, error: TIMEOUT_TEXT });
    }, RENDER_TIMEOUT_MS);
    pending.set(id, (message) => {
      clearTimeout(timer);
      pending.delete(id);
      if (message.ok === true && typeof message.svg === 'string' && /^\s*<svg[\s>]/i.test(message.svg)) resolve({ ok: true, svg: message.svg });
      else resolve({ ok: false, error: typeof message.error === 'string' ? message.error : 'Mermaid kunne ikke læse koden.' });
    });
    frame.contentWindow.postMessage({ id, code: job.code, themeVariables: job.themeVariables }, '*');
  });
}

async function pump() {
  if (pumping) return;
  pumping = true;
  try {
    while (queue.length > 0) {
      const job = queue.shift();
      job.resolve(await renderOne(job));
    }
  } finally {
    pumping = false;
  }
}

/** Tegner koden i rammen (ét diagram ad gangen) og giver `{ ok: true, svg }` eller `{ ok: false, error }`. */
export function renderSvg(code, themeVariables) {
  return new Promise((resolve) => {
    queue.push({ code, themeVariables, resolve });
    pump();
  });
}

// ---------------------------------------------------------------------------------------------------------------------------------------
// Farver fra temaet
// ---------------------------------------------------------------------------------------------------------------------------------------

let canvasContext = null;

/** En farve som #rrggbb. Mermaid forstår hex og rgb() og ikke var(), oklch() og color-mix(), så farven går gennem et canvas. */
function resolveColor(value, fallback) {
  const text = value.trim();
  if (/^#[0-9a-f]{6}$/i.test(text)) return text.toLowerCase();
  try {
    canvasContext ??= document.createElement('canvas').getContext('2d', { willReadFrequently: true });
    canvasContext.clearRect(0, 0, 1, 1);
    canvasContext.fillStyle = '#000000';
    canvasContext.fillStyle = text;
    canvasContext.fillRect(0, 0, 1, 1);
    const [r, g, b, a] = canvasContext.getImageData(0, 0, 1, 1).data;
    if (a === 0) return fallback;
    return `#${[r, g, b].map((x) => x.toString(16).padStart(2, '0')).join('')}`;
  } catch {
    return fallback;
  }
}

/** Mermaids temavariabler ud fra sidens farver (css/site.css), så diagrammet passer til det lyse og det mørke tema. */
export function themeVariables() {
  const style = getComputedStyle(document.documentElement);
  // Med Windows' høje kontrast bruges systemets farver, så diagrammet kan læses på den flade, brugeren har valgt.
  const forced = window.matchMedia?.('(forced-colors: active)').matches === true;
  const color = (name, fallback, system) => resolveColor(forced && system ? system : style.getPropertyValue(name), fallback);
  const surface = color('--surface', '#ffffff', 'Canvas');
  const surface2 = color('--surface-2', '#f7f9fc', 'Canvas');
  const text = color('--text', '#1b2433', 'CanvasText');
  const muted = color('--text-muted', '#5b6678', 'CanvasText');
  const border = color('--border-strong', '#cbd5e1', 'GrayText');
  const primary = color('--primary', '#2563eb', 'Highlight');
  const soft = color('--primary-soft', '#e6efff', 'Canvas');
  const softText = text;
  return {
    background: surface,
    fontFamily: '"Segoe UI", system-ui, Arial, sans-serif',
    fontSize: '15px',
    primaryColor: soft,
    primaryTextColor: softText,
    primaryBorderColor: primary,
    secondaryColor: surface2,
    secondaryTextColor: text,
    secondaryBorderColor: border,
    tertiaryColor: surface2,
    tertiaryTextColor: text,
    tertiaryBorderColor: border,
    lineColor: muted,
    textColor: text,
    mainBkg: soft,
    nodeBorder: primary,
    nodeTextColor: softText,
    clusterBkg: surface2,
    clusterBorder: border,
    titleColor: text,
    edgeLabelBackground: surface,
    labelBackground: surface,
    noteBkgColor: surface2,
    noteTextColor: text,
    noteBorderColor: border,
    actorBkg: soft,
    actorBorder: primary,
    actorTextColor: softText,
    actorLineColor: muted,
    signalColor: muted,
    signalTextColor: text,
    labelBoxBkgColor: surface2,
    labelBoxBorderColor: border,
    labelTextColor: text,
    loopTextColor: text,
    activationBkgColor: soft,
    activationBorderColor: primary,
    sequenceNumberColor: surface,
    altBackground: surface2,
    transitionColor: muted,
    transitionLabelColor: text,
    stateLabelColor: softText,
    stateBkg: soft,
    compositeBackground: surface2,
    compositeTitleBackground: soft,
    classText: softText,
    relationColor: muted,
    attributeBackgroundColorOdd: surface,
    attributeBackgroundColorEven: surface2,
    gridColor: border,
    taskBkgColor: soft,
    taskTextColor: softText,
    taskBorderColor: primary,
    activeTaskBkgColor: primary,
    doneTaskBkgColor: border,
    sectionBkgColor: surface2,
    sectionBkgColor2: soft,
    cScale0: soft,
    cScale1: surface2,
    cScale2: soft,
    cScaleLabel0: text,
    cScaleLabel1: text,
    cScaleLabel2: text
  };
}

// ---------------------------------------------------------------------------------------------------------------------------------------
// Elementer
// ---------------------------------------------------------------------------------------------------------------------------------------

function element(tag, className, text) {
  const result = document.createElement(tag);
  if (className) result.className = className;
  if (text !== undefined) result.textContent = text;
  return result;
}

function icon(name, className = 'icon icon-s') {
  const svg = document.createElementNS(SVG_NS, 'svg');
  svg.setAttribute('class', className);
  svg.setAttribute('aria-hidden', 'true');
  const use = document.createElementNS(SVG_NS, 'use');
  use.setAttribute('href', `${ICONS}#${name}`);
  svg.append(use);
  return svg;
}

function button(label, iconName, className = 'btn btn-secondary btn-s') {
  const result = element('button', className);
  result.type = 'button';
  if (iconName) result.append(icon(iconName));
  result.append(document.createTextNode(label));
  return result;
}

async function copyText(text) {
  try {
    await navigator.clipboard.writeText(text);
    return true;
  } catch {
    // Uden adgang til udklipsholderen (http, ældre browsere): markér teksten, og brug den gamle metode.
    const area = element('textarea', 'sr-only');
    area.value = text;
    document.body.append(area);
    area.select();
    let copied = false;
    try {
      copied = document.execCommand('copy');
    } catch {
      copied = false;
    }
    area.remove();
    return copied;
  }
}

// ---------------------------------------------------------------------------------------------------------------------------------------
// Kortet
// ---------------------------------------------------------------------------------------------------------------------------------------

const cards = new Set(); // kortene på siden, så de kan tegnes igen, når temaet skifter

/**
 * Laver kortet med diagrammet: titel og slags, billedet, Vis stort, Vis koden og Kopiér koden. Billedet kommer, når Mermaid har tegnet det. Kan koden ikke tegnes,
 * siger kortet hvorfor og har knappen Ret diagrammet, som kalder options.onFix(besked) (giver false, når beskeden ikke kunne sendes). Giver null, når der intet er
 * at vise.
 */
export function renderDiagram(spec, options = {}) {
  const model = buildModel(spec);
  if (!model) return null;

  const card = element('figure', 'diagram-card');
  card.dataset.diagram = model.kind || 'diagram';
  card.dataset.state = 'loading';

  // Step 100: giver modellen ingen titel, er titlen slagsen (»Flowdiagram«), og så står den kun én gang.
  const sameName = model.title.toLowerCase() === model.kindLabel.toLowerCase();
  const head = element('figcaption', 'diagram-head');
  head.append(element('span', 'diagram-title', model.title));
  if (!sameName) head.append(element('span', 'diagram-kind', model.kindLabel));

  const stage = element('div', 'diagram-stage');
  const status = element('p', 'diagram-status', 'Tegner diagrammet …');
  status.setAttribute('role', 'status');
  const image = element('img', 'diagram-image');
  image.hidden = true;
  image.alt = `${sameName ? model.title : `${model.title}. ${model.kindLabel}`}. Koden står under Vis koden.`;
  image.decoding = 'async';
  stage.append(status, image);

  const error = element('p', 'diagram-error');
  error.hidden = true;
  error.setAttribute('role', 'alert');

  const actions = element('div', 'diagram-actions');
  const openButton = button('Vis stort', 'maximize-2');
  openButton.dataset.diagramOpen = '';
  openButton.hidden = true;
  const fixButton = button('Ret diagrammet', 'wrench');
  fixButton.dataset.diagramFix = '';
  fixButton.hidden = true;
  actions.append(openButton, fixButton);

  const code = element('details', 'diagram-code');
  code.append(element('summary', null, 'Vis koden'));
  code.firstChild.prepend(icon('code-xml'));
  const pre = element('pre', 'diagram-code-text');
  pre.tabIndex = 0; // kan rulles, så tastaturet også kan nå den
  pre.setAttribute('role', 'region');
  pre.setAttribute('aria-label', `Mermaid-koden til ${model.title}`);
  pre.append(element('code', null, model.code));
  const copyButton = button('Kopiér koden', 'copy');
  copyButton.dataset.diagramCopy = '';
  const copied = element('span', 'sr-only');
  copied.setAttribute('role', 'status');
  code.append(pre, element('div', 'diagram-code-actions'));
  code.lastChild.append(copyButton, copied);

  card.append(head, stage, error, actions, code);

  let lastError = '';
  let svgUrl = '';
  let generation = 0;

  async function draw() {
    if (!card.isConnected && card.dataset.state !== 'loading') return;
    const current = ++generation;
    const first = card.dataset.state === 'loading';
    if (first) status.hidden = false;
    const result = await renderSvg(model.code, themeVariables());
    if (current !== generation) return; // et nyere tegnearbejde har overtaget
    if (result.ok) {
      svgUrl = svgDataUrl(result.svg);
      image.onload = () => {
        // Billedets egen størrelse (fra width og height i SVG'et) bliver dens attributter, så den kan skaleres ned med css uden at miste forholdet.
        image.width = image.naturalWidth;
        image.height = image.naturalHeight;
      };
      image.src = svgUrl;
      image.hidden = false;
      status.hidden = true;
      error.hidden = true;
      fixButton.hidden = true;
      openButton.hidden = false;
      card.dataset.state = 'ready';
      card.removeAttribute('aria-busy');
      options.onChange?.();
    } else {
      lastError = result.error;
      status.hidden = true;
      image.hidden = true;
      image.removeAttribute('src');
      svgUrl = '';
      error.textContent = `Diagrammet kunne ikke tegnes. ${describeError(result.error)}`;
      error.hidden = false;
      openButton.hidden = true;
      fixButton.hidden = !options.onFix;
      card.dataset.state = 'error';
      card.removeAttribute('aria-busy');
      code.open = true; // koden vises, så brugeren selv kan se, hvad der er galt
      options.onChange?.();
    }
  }

  card.setAttribute('aria-busy', 'true');
  cards.add(card);
  card.redraw = draw;
  // Tegningen starter, når kortet står på siden, så et kort, der bygges uden for siden, ikke tegnes for ingenting.
  queueMicrotask(draw);

  openButton.addEventListener('click', () => {
    if (svgUrl) openLarge(model, svgUrl, openButton);
  });

  fixButton.addEventListener('click', () => {
    const sent = options.onFix?.(fixMessage(model, lastError));
    if (sent === false) {
      error.textContent = `Diagrammet kunne ikke tegnes. ${describeError(lastError)} Assistenten kan ikke svare lige nu. Prøv igen om lidt.`;
    } else {
      // Beskeden er sendt: assistenten viser et nyt diagram, så knappen skal ikke trykkes igen.
      error.textContent = `Diagrammet kunne ikke tegnes. ${describeError(lastError)} Assistenten er bedt om at rette det.`;
      fixButton.hidden = true;
      error.tabIndex = -1; // fokus går ikke tabt, når knappen forsvinder
      error.focus({ preventScroll: true });
    }
  });

  copyButton.addEventListener('click', async () => {
    const ok = await copyText(model.code);
    copied.textContent = ok ? 'Koden er kopieret.' : 'Koden kunne ikke kopieres.';
    const label = copyButton.lastChild;
    label.textContent = ok ? 'Kopieret' : 'Kunne ikke kopiere';
    setTimeout(() => { label.textContent = 'Kopiér koden'; copied.textContent = ''; }, 2000);
  });

  return card;
}

/** Finder diagrammerne, der står som JSON i siden (en genåbnet samtale), og tegner dem. */
export function hydrateDiagrams(root, options = {}) {
  for (const slot of root.querySelectorAll('[data-diagram-json]')) {
    let spec = null;
    try {
      spec = JSON.parse(slot.content.textContent ?? '');
    } catch {
      spec = null;
    }

    const card = spec ? renderDiagram(spec, options) : null;
    if (card) slot.replaceWith(card);
    else slot.remove();
  }
}

// ---------------------------------------------------------------------------------------------------------------------------------------
// Vis stort
// ---------------------------------------------------------------------------------------------------------------------------------------

/** Diagrammet i et vindue, hvor det kan zoomes og rulles. Escape lukker, og fokus går tilbage til knappen. */
function openLarge(model, url, opener) {
  const dialog = document.createElement('dialog');
  if (typeof dialog.showModal !== 'function') return;
  dialog.className = 'dialog diagram-dialog';
  dialog.setAttribute('aria-label', `${model.title} (stort)`);

  const bar = element('div', 'diagram-dialog-bar');
  const title = element('h2', 'diagram-dialog-title', model.title);
  const zoomOut = button('Zoom ud', 'zoom-out');
  const level = element('span', 'diagram-zoom-level', '100 %');
  level.setAttribute('aria-live', 'polite');
  const zoomIn = button('Zoom ind', 'zoom-in');
  const fit = button('Tilpas', 'scan');
  const close = button('Luk', 'x', 'btn btn-primary btn-s');
  close.autofocus = true;
  const tools = element('div', 'diagram-dialog-tools');
  tools.append(zoomOut, level, zoomIn, fit, close);
  bar.append(title, tools);

  const scroll = element('div', 'diagram-zoom-scroll');
  scroll.tabIndex = 0;
  scroll.setAttribute('role', 'group');
  scroll.setAttribute('aria-label', `${model.title}. Brug piletasterne til at rulle.`);
  const image = element('img', 'diagram-zoom-image');
  image.alt = `${model.title.toLowerCase() === model.kindLabel.toLowerCase() ? model.title : `${model.title}. ${model.kindLabel}`}.`;
  scroll.append(image);
  dialog.append(bar, scroll);
  document.body.append(dialog);

  let scale = 1;
  let natural = { width: 0, height: 0 };
  const apply = (value) => {
    scale = clampZoom(value);
    if (natural.width > 0) {
      image.width = Math.round(natural.width * scale);
      image.height = Math.round(natural.height * scale);
    }
    level.textContent = `${Math.round(scale * 100)} %`;
    zoomOut.disabled = scale <= MIN_ZOOM + 1e-6;
    zoomIn.disabled = scale >= MAX_ZOOM - 1e-6;
  };
  const fitToWindow = () => apply(fitScale(natural.width, natural.height, scroll.clientWidth - 24, scroll.clientHeight - 24));

  image.onload = () => {
    natural = { width: image.naturalWidth, height: image.naturalHeight };
    fitToWindow();
  };
  image.src = url;

  zoomIn.addEventListener('click', () => apply(scale * ZOOM_STEP));
  zoomOut.addEventListener('click', () => apply(scale / ZOOM_STEP));
  fit.addEventListener('click', fitToWindow);
  close.addEventListener('click', () => dialog.close());
  dialog.addEventListener('click', (event) => {
    if (event.target === dialog) dialog.close();
  });
  dialog.addEventListener('keydown', (event) => {
    if (event.key === '+' || event.key === '=') { event.preventDefault(); apply(scale * ZOOM_STEP); }
    else if (event.key === '-') { event.preventDefault(); apply(scale / ZOOM_STEP); }
    else if (event.key === '0') { event.preventDefault(); fitToWindow(); }
  });
  dialog.addEventListener('close', () => {
    dialog.remove();
    if (opener?.isConnected) opener.focus();
  });

  dialog.showModal();
}

// ---------------------------------------------------------------------------------------------------------------------------------------
// Temaet skifter
// ---------------------------------------------------------------------------------------------------------------------------------------

let themeTimer = 0;

function redrawAll() {
  clearTimeout(themeTimer);
  themeTimer = setTimeout(() => {
    for (const card of cards) {
      if (!card.isConnected) cards.delete(card);
      else if (card.dataset.state === 'ready') card.redraw?.();
    }
  }, 50);
}

new MutationObserver(redrawAll).observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
window.matchMedia?.('(prefers-color-scheme: dark)').addEventListener?.('change', redrawAll);
window.matchMedia?.('(forced-colors: active)').addEventListener?.('change', redrawAll);
