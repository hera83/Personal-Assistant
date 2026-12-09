// Diagrammer i chatten (step 96). Tegner det diagram, værktøjet Vis diagram (api, step 95) sender som `display` (type `chart`), som SVG uden
// biblioteker og uden inline styles (CSP, views.md): farver og størrelser står i css/site.css (.chart-*), og positionerne er attributter.
// Linje (tidsrækker), punkter og søjler. Højst 6 serier i fast rækkefølge, så en serie har samme farve, uanset hvor mange der er (dataviz).
// Hover og tastatur viser alle serier ved det x, der er tættest på (pil til venstre og højre, Home og End), og tallene står også i en tabel
// under diagrammet (Vis tallene), så ingenting kun kan læses i et værktøjstip. Al tekst fra serveren sættes med textContent.
// Diagrammet er kun til øjet: det læses aldrig op, og assistenten siger kun, at der er et diagram.

const SVG_NS = 'http://www.w3.org/2000/svg';
const MAX_SERIES = 6;
const TABLE_ROWS = 200; // så mange rækker i tabellen (api sender højst 600 punkter pr. serie)
const HEIGHT = 260;
const MIN_WIDTH = 260;
const MARGIN = { top: 14, right: 22, bottom: 40, left: 46 };
const BAR_MAX = 24; // en søjle er højst 24 px tyk
const BAR_GAP = 2; // og der er 2 px luft mellem søjler, der rører hinanden
const DOT_RADIUS = 4; // en prik er mindst 8 px
const LINE_MARKERS_MAX = 40; // en linje har kun prikker ved hvert punkt, når der er få

const KIND_NAMES = { line: 'Liniediagram', scatter: 'Punktdiagram', bar: 'Søjlediagram' };
const MINUTE = 60000;
const HOUR = 3600000;
const DAY = 86400000;
const TIME_STEPS = [MINUTE, 5 * MINUTE, 10 * MINUTE, 15 * MINUTE, 30 * MINUTE, HOUR, 2 * HOUR, 3 * HOUR, 6 * HOUR, 12 * HOUR, DAY, 2 * DAY, 5 * DAY, 10 * DAY, 30 * DAY, 90 * DAY, 365 * DAY];

// ---------------------------------------------------------------------------------------------------------------------------------------
// Tal og tid (rene funktioner, så de kan afprøves uden en side)
// ---------------------------------------------------------------------------------------------------------------------------------------

const numberFormats = new Map();

function numberFormat(digits) {
  let format = numberFormats.get(digits);
  if (!format) {
    format = new Intl.NumberFormat('da-DK', { minimumFractionDigits: digits, maximumFractionDigits: digits });
    numberFormats.set(digits, format);
  }

  return format;
}

const valueFormat = new Intl.NumberFormat('da-DK', { maximumFractionDigits: 2 });

/** Færrest decimaler (højst 2), der viser alle værdierne præcis: 10 og 9 giver 0, 10 og 8,5 giver 1. */
export function valueDigitsFor(values) {
  let digits = 0;
  for (const value of values) {
    while (digits < 2 && Math.abs(Math.round(value * 10 ** digits) / 10 ** digits - value) > 1e-9) digits++;
  }

  return digits;
}

/** Antal decimaler, en akse skal have, når tallene står med den givne afstand (0,5 giver 1, 2 giver 0). */
export function decimalsFor(step) {
  if (!(step > 0)) return 0;
  return Math.max(0, Math.min(6, Math.ceil(-Math.log10(step) - 1e-9)));
}

/** Pæne tal på en akse: 1, 2 eller 5 gange en tierpotens, der dækker fra min til max. */
export function niceTicks(min, max, target = 5) {
  if (!Number.isFinite(min) || !Number.isFinite(max)) return { ticks: [0, 1], step: 1 };
  if (max < min) [min, max] = [max, min];
  if (min === max) {
    const pad = min === 0 ? 1 : Math.abs(min) * 0.1;
    min -= pad;
    max += pad;
  }

  const rough = (max - min) / Math.max(1, target);
  const magnitude = 10 ** Math.floor(Math.log10(rough));
  const normalized = rough / magnitude;
  const step = (normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 5 ? 5 : 10) * magnitude;
  const digits = decimalsFor(step) + 2;
  const first = Math.floor(min / step + 1e-9) * step;
  const last = Math.ceil(max / step - 1e-9) * step;
  const ticks = [];
  for (let value = first; value <= last + step / 2; value += step) {
    ticks.push(Number(value.toFixed(digits)));
  }

  return { ticks, step };
}

const zoneFormats = new Map();

/** Forskydningen fra UTC i millisekunder for et tidspunkt i en tidszone (IANA), eller i browserens egen, når zonen ikke kendes. */
export function offsetMs(ms, timeZone) {
  const own = () => -new Date(ms).getTimezoneOffset() * MINUTE;
  if (!timeZone) return own();
  try {
    let format = zoneFormats.get(timeZone);
    if (!format) {
      format = new Intl.DateTimeFormat('en-US', {
        timeZone, hourCycle: 'h23', year: 'numeric', month: 'numeric', day: 'numeric', hour: 'numeric', minute: 'numeric', second: 'numeric'
      });
      zoneFormats.set(timeZone, format);
    }

    const parts = format.formatToParts(new Date(ms));
    const get = (type) => Number(parts.find((x) => x.type === type)?.value);
    return Date.UTC(get('year'), get('month') - 1, get('day'), get('hour'), get('minute'), get('second')) - Math.floor(ms / 1000) * 1000;
  } catch {
    return own();
  }
}

const clockFormats = new Map();
const dateFormats = new Map();

function zoneKey(timeZone) {
  return timeZone || '';
}

function partsOf(cache, timeZone, options, ms) {
  const key = zoneKey(timeZone);
  let format = cache.get(key);
  if (!format) {
    try {
      format = new Intl.DateTimeFormat('da-DK', { ...options, ...(timeZone ? { timeZone } : {}) });
    } catch {
      format = new Intl.DateTimeFormat('da-DK', options);
    }

    cache.set(key, format);
  }

  return format.formatToParts(new Date(ms));
}

/** Klokkeslættet på dansk i zonen: "08.00". */
export function formatClock(ms, timeZone) {
  const parts = partsOf(clockFormats, timeZone, { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' }, ms);
  return `${parts.find((x) => x.type === 'hour')?.value}.${parts.find((x) => x.type === 'minute')?.value}`;
}

/** Datoen på dansk i zonen: "14. dec", og med året "14. dec 2026". */
export function formatDate(ms, timeZone, withYear = false) {
  const parts = partsOf(dateFormats, timeZone, { day: 'numeric', month: 'short', year: 'numeric' }, ms);
  const day = parts.find((x) => x.type === 'day')?.value;
  const month = (parts.find((x) => x.type === 'month')?.value ?? '').replace(/\.$/, '');
  const year = parts.find((x) => x.type === 'year')?.value;
  return withYear ? `${day}. ${month} ${year}` : `${day}. ${month}`;
}

/** Et tidspunkt til værktøjstip og tabel: "14. dec 08.05", og kun datoen ("14. dec 2026"), når alle punkter er midnat. */
export function formatTime(ms, timeZone, dateOnly = false) {
  return dateOnly ? formatDate(ms, timeZone, true) : `${formatDate(ms, timeZone)} ${formatClock(ms, timeZone)}`;
}

/** Tidspunkter på en akse: hele timer, kvarter eller døgn (efter zonens ur), så der højst er `target` af dem. */
export function timeTicks(min, max, target, timeZone) {
  const span = Math.max(max - min, MINUTE);
  const step = TIME_STEPS.find((x) => span / x <= target) ?? TIME_STEPS[TIME_STEPS.length - 1];
  const offset = offsetMs(min, timeZone);
  const ticks = [];
  for (let local = Math.ceil((min + offset) / step) * step; ticks.length < 200; local += step) {
    const tick = local - offsetMs(local - offset, timeZone);
    if (tick > max) break;
    if (tick >= min) ticks.push(tick);
  }

  return { ticks, step };
}

// ---------------------------------------------------------------------------------------------------------------------------------------
// Modellen: det, der tegnes, ud fra api's display
// ---------------------------------------------------------------------------------------------------------------------------------------

/** Gør api's display til det, der tegnes, eller null, når der intet er at vise. Peger aldrig på noget uden for punkterne. */
export function buildModel(spec) {
  if (!spec || typeof spec !== 'object') return null;
  const kind = Object.keys(KIND_NAMES).includes(spec.kind) ? spec.kind : 'line';
  const xKind = ['time', 'number', 'text'].includes(spec.xKind) ? spec.xKind : 'number';
  const categories = Array.isArray(spec.categories) ? spec.categories.map(String) : [];
  const series = (Array.isArray(spec.series) ? spec.series : [])
    .slice(0, MAX_SERIES)
    .map((x, index) => ({
      index,
      name: String(x?.name ?? `Serie ${index + 1}`),
      points: (Array.isArray(x?.points) ? x.points : [])
        .filter((p) => Array.isArray(p) && Number.isFinite(p[0]) && Number.isFinite(p[1]))
        .map((p) => [p[0], p[1]])
    }))
    .filter((x) => x.points.length > 0);
  if (series.length === 0) return null;

  if (xKind !== 'text') {
    for (const item of series) item.points.sort((a, b) => a[0] - b[0]);
  }

  const xs = [...new Set(series.flatMap((x) => x.points.map((p) => p[0])))].sort((a, b) => a - b);
  const ys = series.flatMap((x) => x.points.map((p) => p[1]));
  return {
    kind,
    xKind,
    categories,
    title: String(spec.title || 'Diagram'),
    xLabel: spec.xLabel ? String(spec.xLabel) : '',
    yLabel: spec.yLabel ? String(spec.yLabel) : '',
    unit: spec.unit ? String(spec.unit) : '',
    timeZone: spec.timeZone || null,
    dateOnly: Boolean(spec.xDateOnly),
    downsampled: Boolean(spec.downsampled),
    totalPoints: Number(spec.totalPoints) || 0,
    series,
    xs,
    pointCount: series.reduce((sum, x) => sum + x.points.length, 0),
    yMin: Math.min(...ys),
    yMax: Math.max(...ys),
    valueDigits: valueDigitsFor(ys)
  };
}

/** x som tekst: et tidspunkt i zonen, et tal eller navnet på kategorien. */
export function formatX(model, x) {
  if (model.xKind === 'time') return formatTime(x, model.timeZone, model.dateOnly);
  if (model.xKind === 'text') return model.categories[Math.round(x)] ?? String(x);
  return valueFormat.format(x);
}

/** En værdi med enheden: "7,2 mmol/L". Alle værdier i et diagram har samme antal decimaler; `minDigits` bruges til gennemsnit. */
export function formatValue(model, value, minDigits = 0) {
  const text = numberFormat(Math.min(2, Math.max(model.valueDigits ?? 0, minDigits))).format(value);
  return model.unit ? `${text} ${model.unit}` : text;
}

/** Seneste, laveste, højeste og gennemsnit for én serie (til linjen under titlen og til den tilgængelige beskrivelse). */
export function stats(points) {
  if (points.length === 0) return null;
  const values = points.map((p) => p[1]);
  return {
    last: values[values.length - 1],
    min: Math.min(...values),
    max: Math.max(...values),
    average: values.reduce((sum, x) => sum + x, 0) / values.length
  };
}

/** Beskrivelsen til skærmlæsere: hvad diagrammet er, og tallene i grove træk. */
export function summarize(model) {
  const count = model.series.length;
  const parts = [`${KIND_NAMES[model.kind]}: ${model.title}.`, `${count} ${count === 1 ? 'serie' : 'serier'}, ${model.pointCount} punkter.`];
  if (model.xKind === 'time' && model.xs.length > 0) {
    parts.push(`Fra ${formatX(model, model.xs[0])} til ${formatX(model, model.xs[model.xs.length - 1])}.`);
  }

  if (count === 1) {
    const one = stats(model.series[0].points);
    parts.push(`Laveste ${formatValue(model, one.min)}, højeste ${formatValue(model, one.max)} og gennemsnit ${formatValue(model, one.average, 1)}.`);
  } else {
    parts.push(`Værdierne ligger fra ${formatValue(model, model.yMin)} til ${formatValue(model, model.yMax)}.`);
  }

  return parts.join(' ');
}

// ---------------------------------------------------------------------------------------------------------------------------------------
// Elementer
// ---------------------------------------------------------------------------------------------------------------------------------------

function html(tag, className, text) {
  const element = document.createElement(tag);
  if (className) element.className = className;
  if (text !== undefined) element.textContent = text;
  return element;
}

function svg(tag, attributes = {}, text) {
  const element = document.createElementNS(SVG_NS, tag);
  for (const [name, value] of Object.entries(attributes)) {
    if (value !== undefined && value !== null) element.setAttribute(name, String(value));
  }

  if (text !== undefined) element.textContent = text;
  return element;
}

const round = (value) => Math.round(value * 100) / 100;

function seriesClass(index) {
  return `chart-s${index + 1}`;
}

/** En søjle med runde ender (4 px) i den ende, der peger væk fra grundlinjen, og firkantet ved grundlinjen. */
function barPath(x, baseline, width, top) {
  const height = Math.abs(top - baseline);
  if (height < 0.5) return `M${round(x)},${round(baseline)}h${round(width)}`;
  const r = Math.min(4, width / 2, height);
  const up = top < baseline;
  const y = up ? top : baseline;
  if (up) {
    return `M${round(x)},${round(baseline)}V${round(y + r)}a${r},${r} 0 0 1 ${r},${-r}h${round(width - 2 * r)}a${r},${r} 0 0 1 ${r},${r}V${round(baseline)}Z`;
  }

  return `M${round(x)},${round(baseline)}V${round(y + height - r)}a${r},${r} 0 0 0 ${r},${r}h${round(width - 2 * r)}a${r},${r} 0 0 0 ${r},${-r}V${round(baseline)}Z`;
}

function nearestIndex(sorted, value) {
  let low = 0;
  let high = sorted.length - 1;
  while (low < high) {
    const middle = (low + high) >> 1;
    if (sorted[middle] < value) low = middle + 1;
    else high = middle;
  }

  if (low > 0 && Math.abs(sorted[low - 1] - value) <= Math.abs(sorted[low] - value)) low--;
  return low;
}

// ---------------------------------------------------------------------------------------------------------------------------------------
// Diagrammet
// ---------------------------------------------------------------------------------------------------------------------------------------

/**
 * Laver kortet med diagrammet (titel, tal, tegning, forklaring og tabel) ud fra api's display. Tegningen laves igen, når kortet skifter bredde,
 * så teksten altid har samme størrelse. Giver null, når der intet er at vise.
 */
export function renderChart(spec) {
  const model = buildModel(spec);
  if (!model) return null;

  const card = html('figure', 'chart-card');
  card.dataset.chart = model.kind;
  card.append(html('figcaption', 'chart-title', model.title));

  const axisTitle = [model.yLabel, model.unit && model.unit !== model.yLabel ? `(${model.unit})` : ''].filter(Boolean).join(' ');
  if (axisTitle) card.append(html('p', 'chart-axis-title', axisTitle));

  if (model.series.length === 1 && model.kind !== 'bar') {
    const one = stats(model.series[0].points);
    const line = html('p', 'chart-summary');
    for (const [label, value] of [['Seneste', one.last], ['Laveste', one.min], ['Højeste', one.max]]) {
      const item = html('span', 'chart-summary-item');
      item.append(html('span', 'chart-summary-label', `${label} `), html('strong', 'chart-summary-value', formatValue(model, value)));
      line.append(item);
    }

    card.append(line);
  }

  if (model.series.length > 1) card.append(legend(model));

  const plot = html('div', 'chart-plot');
  const live = html('div', 'sr-only');
  live.setAttribute('role', 'status');
  live.setAttribute('aria-live', 'polite');
  card.append(plot, live);

  if (model.downsampled) {
    card.append(html('p', 'chart-note', `Diagrammet viser ${model.pointCount} af ${model.totalPoints} punkter. Det højeste og laveste punkt er med.`));
  }

  card.append(table(model));

  let drawnWidth = 0;
  const draw = () => {
    const width = Math.max(MIN_WIDTH, Math.floor(plot.clientWidth));
    if (width === drawnWidth && plot.firstChild) return;
    drawnWidth = width;
    plot.replaceChildren(drawSvg(model, width, live));
  };

  if (typeof ResizeObserver === 'function') new ResizeObserver(draw).observe(plot);
  else draw();
  return card;
}

/** Finder diagrammerne, der står som JSON i siden (en genåbnet samtale), og tegner dem. */
export function hydrateCharts(root) {
  for (const slot of root.querySelectorAll('[data-chart-json]')) {
    let spec = null;
    try {
      spec = JSON.parse(slot.content.textContent ?? '');
    } catch {
      spec = null;
    }

    const card = spec ? renderChart(spec) : null;
    if (card) slot.replaceWith(card);
    else slot.remove();
  }
}

// Punkter har en form pr. serie, så de også kan skilles ad uden farver (punktdiagram, dataviz: sekundær kodning, når farverne ikke er nok).
const SHAPES = ['circle', 'square', 'triangle', 'diamond', 'down', 'hexagon'];

function shapeOf(model, index) {
  return model.kind === 'scatter' ? SHAPES[index % SHAPES.length] : 'circle';
}

function marker(shape, cx, cy, r, className) {
  const polygon = (points) => svg('polygon', { class: className, points: points.map(([x, y]) => `${round(cx + x * r)},${round(cy + y * r)}`).join(' ') });
  switch (shape) {
    case 'square': return svg('rect', { class: className, x: round(cx - r), y: round(cy - r), width: 2 * r, height: 2 * r, rx: 1 });
    case 'triangle': return polygon([[0, -1.25], [1.15, 0.95], [-1.15, 0.95]]);
    case 'down': return polygon([[0, 1.25], [1.15, -0.95], [-1.15, -0.95]]);
    case 'diamond': return polygon([[0, -1.35], [1.35, 0], [0, 1.35], [-1.35, 0]]);
    case 'hexagon': return polygon([[1.1, 0], [0.55, 0.95], [-0.55, 0.95], [-1.1, 0], [-0.55, -0.95], [0.55, -0.95]]);
    default: return svg('circle', { class: className, cx, cy, r });
  }
}

// Forklaringens tegn: samme form som i diagrammet (en linje med prik, en søjle eller en prik), og navnet står ved siden af.
function legendKey(model, item) {
  const key = svg('svg', { class: `chart-key ${seriesClass(item.index)}`, width: 22, height: 14, viewBox: '0 0 22 14', 'aria-hidden': 'true', focusable: 'false' });
  if (model.kind === 'bar') {
    key.append(svg('rect', { class: 'chart-bar', x: 4, y: 1, width: 14, height: 12, rx: 3 }));
  } else {
    if (model.kind === 'line') key.append(svg('line', { class: 'chart-line', x1: 0, x2: 22, y1: 7, y2: 7 }));
    key.append(marker(shapeOf(model, item.index), 11, 7, DOT_RADIUS, 'chart-dot'));
  }

  return key;
}

function legend(model) {
  const list = html('ul', 'chart-legend');
  for (const item of model.series) {
    const entry = html('li', 'chart-legend-item');
    entry.append(legendKey(model, item), html('span', 'chart-legend-name', item.name));
    list.append(entry);
  }

  return list;
}

// Tallene som tabel under diagrammet (Vis tallene): det, ingen skal være nødt til at holde musen over for at se.
function table(model) {
  const details = html('details', 'chart-table');
  details.append(html('summary', null, 'Vis tallene'));
  const scroll = html('div', 'chart-table-scroll');
  // Et område, der kan rulles, skal kunne nås med tastaturet.
  scroll.tabIndex = 0;
  scroll.setAttribute('role', 'region');
  scroll.setAttribute('aria-label', `Tallene i diagrammet ${model.title}`);
  const grid = html('table', 'chart-table-grid');
  grid.append(html('caption', 'sr-only', `Tallene i diagrammet ${model.title}`));

  const head = html('tr');
  const first = html('th', null, model.xLabel || (model.xKind === 'time' ? 'Tid' : model.xKind === 'text' ? 'Kategori' : 'x'));
  first.scope = 'col';
  head.append(first);
  for (const item of model.series) {
    const cell = html('th', null, model.unit ? `${item.name} (${model.unit})` : item.name);
    cell.scope = 'col';
    head.append(cell);
  }

  const header = html('thead');
  header.append(head);
  const body = html('tbody');
  const lookups = model.series.map((item) => new Map(item.points.map((p) => [p[0], p[1]])));
  for (const x of model.xs.slice(0, TABLE_ROWS)) {
    const row = html('tr');
    const label = html('th', null, formatX(model, x));
    label.scope = 'row';
    row.append(label);
    for (const lookup of lookups) row.append(html('td', null, lookup.has(x) ? numberFormat(model.valueDigits).format(lookup.get(x)) : ''));
    body.append(row);
  }

  grid.append(header, body);
  scroll.append(grid);
  details.append(scroll);
  if (model.xs.length > TABLE_ROWS) {
    details.append(html('p', 'chart-note', `Tabellen viser de første ${TABLE_ROWS} af ${model.xs.length} rækker.`));
  }

  return details;
}

function drawSvg(model, width, live) {
  const margin = { ...MARGIN, bottom: MARGIN.bottom + (model.xLabel ? 16 : 0) };

  // y: søjler starter altid ved 0, linjer og punkter ved data.
  let yLow = model.yMin;
  let yHigh = model.yMax;
  if (model.kind === 'bar') {
    yLow = Math.min(0, yLow);
    yHigh = Math.max(0, yHigh);
  } else {
    const pad = (yHigh - yLow) * 0.06 || Math.abs(yHigh) * 0.1 || 1;
    yLow -= pad;
    yHigh += pad;
  }

  const yAxis = niceTicks(yLow, yHigh, 5);
  const domain = [yAxis.ticks[0], yAxis.ticks[yAxis.ticks.length - 1]];
  const yDigits = decimalsFor(yAxis.step);
  const yLabels = yAxis.ticks.map((x) => numberFormat(yDigits).format(x));
  margin.left = Math.max(MARGIN.left, Math.max(...yLabels.map((x) => x.length)) * 7 + 16);

  const plotWidth = width - margin.left - margin.right;
  const plotHeight = HEIGHT - margin.top - margin.bottom;
  const bottom = margin.top + plotHeight;
  const sy = (y) => margin.top + (1 - (y - domain[0]) / (domain[1] - domain[0])) * plotHeight;

  // x: søjler og tekst ligger i bånd (ét pr. x), tid og tal på en lineær akse.
  const banded = model.kind === 'bar' || model.xKind === 'text';
  const bands = model.xKind === 'text' ? Math.max(model.categories.length, model.xs.length ? Math.max(...model.xs) + 1 : 0) : model.xs.length;
  const bandOf = (x) => (model.xKind === 'text' ? Math.round(x) : nearestIndex(model.xs, x));
  const band = plotWidth / Math.max(1, bands);
  let xLow = model.xs[0];
  let xHigh = model.xs[model.xs.length - 1];
  if (xLow === xHigh) {
    const pad = model.xKind === 'time' ? 30 * MINUTE : Math.abs(xLow) * 0.1 || 1;
    xLow -= pad;
    xHigh += pad;
  }

  const sx = (x) => banded ? margin.left + (bandOf(x) + 0.5) * band : margin.left + ((x - xLow) / (xHigh - xLow)) * plotWidth;

  const root = svg('svg', {
    class: 'chart-svg', width, height: HEIGHT, viewBox: `0 0 ${width} ${HEIGHT}`, role: 'img', tabindex: 0,
    'aria-label': `${summarize(model)} Brug piletasterne til at læse værdierne.`
  });

  // Gitter og y-aksen.
  const grid = svg('g', { class: 'chart-grid' });
  yAxis.ticks.forEach((tick, i) => {
    const y = round(sy(tick));
    grid.append(svg('line', { class: tick === 0 && model.kind === 'bar' ? 'chart-baseline' : 'chart-gridline', x1: margin.left, x2: width - margin.right, y1: y, y2: y }));
    grid.append(svg('text', { class: 'chart-tick', x: margin.left - 8, y: y + 4, 'text-anchor': 'end' }, yLabels[i]));
  });

  grid.append(svg('line', { class: 'chart-baseline', x1: margin.left, x2: width - margin.right, y1: round(bottom), y2: round(bottom) }));
  root.append(grid);

  // x-aksen.
  const axis = svg('g', { class: 'chart-x-axis' });
  const labels = xTicks(model, { banded, bands, band, plotWidth, xLow, xHigh, margin, sx });
  labels.forEach((label) => {
    const x = round(label.x);
    const anchor = x - 22 < 0 ? 'start' : x + 22 > width ? 'end' : 'middle';
    const text = svg('text', { class: 'chart-tick', x, y: bottom + 16, 'text-anchor': anchor });
    text.append(svg('tspan', { x, dy: 0 }, label.top));
    if (label.bottom) text.append(svg('tspan', { x, dy: 14 }, label.bottom));
    axis.append(svg('line', { class: 'chart-tick-mark', x1: x, x2: x, y1: round(bottom), y2: round(bottom) + 4 }));
    axis.append(text);
  });

  if (model.xLabel) {
    axis.append(svg('text', { class: 'chart-axis-label', x: margin.left + plotWidth / 2, y: HEIGHT - 6, 'text-anchor': 'middle' }, model.xLabel));
  }

  root.append(axis);

  // Data.
  const data = svg('g', { class: 'chart-data' });
  const groups = []; // søjlerne, grupperet pr. x, så de kan løftes sammen
  if (model.kind === 'bar') {
    const count = model.series.length;
    const group = Math.min(band * 0.8, count * BAR_MAX + (count - 1) * BAR_GAP);
    const thickness = Math.max(2, Math.min(BAR_MAX, (group - (count - 1) * BAR_GAP) / count));
    const used = count * thickness + (count - 1) * BAR_GAP;
    const baseline = sy(Math.max(domain[0], Math.min(domain[1], 0)));
    model.series.forEach((item, slot) => {
      for (const [x, y] of item.points) {
        const left = sx(x) - used / 2 + slot * (thickness + BAR_GAP);
        const bar = svg('path', { class: `chart-bar ${seriesClass(item.index)}`, d: barPath(left, baseline, thickness, sy(y)) });
        (groups[bandOf(x)] ??= []).push(bar);
        data.append(bar);
      }
    });
  } else {
    for (const item of model.series) {
      const coordinates = item.points.map(([x, y]) => `${round(sx(x))},${round(sy(y))}`);
      if (model.kind === 'line') {
        if (model.series.length === 1 && item.points.length > 1) {
          const first = item.points[0];
          const last = item.points[item.points.length - 1];
          data.append(svg('path', {
            class: `chart-area ${seriesClass(item.index)}`,
            d: `M${round(sx(first[0]))},${round(bottom)}L${coordinates.join('L')}L${round(sx(last[0]))},${round(bottom)}Z`
          }));
        }

        data.append(svg('polyline', { class: `chart-line ${seriesClass(item.index)}`, points: coordinates.join(' ') }));
      }

      const dotted = model.kind === 'scatter' ? item.points : item.points.length <= LINE_MARKERS_MAX ? item.points : [item.points[item.points.length - 1]];
      for (const [x, y] of dotted) {
        data.append(marker(shapeOf(model, item.index), round(sx(x)), round(sy(y)), DOT_RADIUS, `chart-dot ${seriesClass(item.index)}`));
      }
    }
  }

  root.append(data);

  // Hover og tastatur: markøren, værktøjstippet og stoppene.
  const cursor = svg('g', { class: 'chart-cursor' });
  const cursorLine = svg('line', { class: 'chart-cursor-line', y1: margin.top, y2: round(bottom) });
  cursor.append(cursorLine);
  const tip = svg('g', { class: 'chart-tip' });
  root.append(cursor, tip);

  const stops = buildStops(model);
  let active = -1;
  let lifted = null;
  const show = (index, announce) => {
    if (stops.length === 0) return;
    active = Math.max(0, Math.min(stops.length - 1, index));
    const stop = stops[active];
    const x = round(sx(stop.x));
    cursor.dataset.visible = 'true';
    cursorLine.setAttribute('x1', x);
    cursorLine.setAttribute('x2', x);
    for (const dot of cursor.querySelectorAll('.chart-cursor-dot')) dot.remove();
    for (const row of stop.rows) {
      cursor.append(svg('circle', { class: `chart-cursor-dot ${seriesClass(row.series)}`, cx: x, cy: round(sy(row.y)), r: DOT_RADIUS + 1 }));
    }

    for (const bar of lifted ?? []) bar.classList.remove('chart-active');
    lifted = model.kind === 'bar' ? groups[bandOf(stop.x)] ?? null : null;
    for (const bar of lifted ?? []) bar.classList.add('chart-active');
    cursorLine.dataset.hidden = model.kind === 'bar' || model.kind === 'scatter' ? 'true' : 'false';

    drawTip(tip, model, stop, { x, width, margin, sy });
    if (announce) live.textContent = tipText(model, stop);
  };

  const hide = () => {
    active = -1;
    delete cursor.dataset.visible;
    delete tip.dataset.visible;
    for (const bar of lifted ?? []) bar.classList.remove('chart-active');
    lifted = null;
  };

  const hit = svg('rect', { class: 'chart-hit', x: margin.left, y: margin.top, width: round(plotWidth), height: round(plotHeight) });
  root.append(hit);
  hit.addEventListener('pointermove', (event) => {
    const box = root.getBoundingClientRect();
    const scale = box.width > 0 ? width / box.width : 1;
    const px = (event.clientX - box.left) * scale;
    const py = (event.clientY - box.top) * scale;
    show(nearestStop(stops, model, px, py, sx, sy), false);
  });
  hit.addEventListener('pointerleave', () => {
    if (document.activeElement !== root) hide();
  });
  root.addEventListener('keydown', (event) => {
    const moves = { ArrowLeft: -1, ArrowUp: -1, ArrowRight: 1, ArrowDown: 1 };
    if (event.key in moves) show(active < 0 ? (moves[event.key] > 0 ? 0 : stops.length - 1) : active + moves[event.key], true);
    else if (event.key === 'Home') show(0, true);
    else if (event.key === 'End') show(stops.length - 1, true);
    else if (event.key === 'Escape') hide();
    else return;
    event.preventDefault();
  });
  root.addEventListener('blur', hide);
  return root;
}

// x-aksens mærker: { x, top, bottom }. Tid har klokkeslættet og under det datoen, når den skifter.
function xTicks(model, geometry) {
  const { banded, bands, band, plotWidth, xLow, xHigh, margin, sx } = geometry;
  const fit = Math.max(2, Math.floor(plotWidth / (model.xKind === 'time' ? 84 : 56)));
  if (banded) {
    const every = Math.max(1, Math.ceil(bands / fit));
    const entries = model.xKind === 'text' ? [...Array(bands).keys()] : model.xs;
    return entries
      .map((x, i) => ({ x, i }))
      .filter((x) => x.i % every === 0)
      .map(({ x, i }) => {
        const text = model.xKind === 'text' ? model.categories[i] ?? '' : formatX(model, x);
        return { x: margin.left + (i + 0.5) * band, top: text.length > 12 ? `${text.slice(0, 11)}…` : text };
      });
  }

  if (model.xKind === 'time') {
    const { ticks, step } = timeTicks(xLow, xHigh, fit, model.timeZone);
    const dayLabels = step >= DAY || model.dateOnly;
    const withYear = xHigh - xLow >= 180 * DAY;
    let previousDate = '';
    return ticks.map((tick) => {
      const date = formatDate(tick, model.timeZone, withYear);
      if (dayLabels) return { x: sx(tick), top: date };
      const result = { x: sx(tick), top: formatClock(tick, model.timeZone), bottom: date !== previousDate ? date : '' };
      previousDate = date;
      return result;
    });
  }

  const { ticks, step } = niceTicks(xLow, xHigh, fit);
  const format = numberFormat(decimalsFor(step));
  return ticks.filter((x) => x >= xLow && x <= xHigh).map((x) => ({ x: sx(x), top: format.format(x) }));
}

// Stoppene, markøren kan stå på: ét pr. x for linjer og søjler (med værdien i hver serie, der har et punkt tæt på) og ét pr. punkt for punkter.
function buildStops(model) {
  if (model.kind === 'scatter') {
    return model.series
      .flatMap((item) => item.points.map(([x, y]) => ({ x, rows: [{ series: item.index, name: item.name, y }] })))
      .sort((a, b) => a.x - b.x || a.rows[0].y - b.rows[0].y);
  }

  const reach = model.series.map((item) => {
    const span = item.points[item.points.length - 1][0] - item.points[0][0];
    return item.points.length > 1 ? Math.max(span / (item.points.length - 1), 1e-9) : Infinity;
  });
  const sorted = model.series.map((item) => item.points.map((p) => p[0]));
  return model.xs.map((x) => ({
    x,
    rows: model.series.flatMap((item, i) => {
      const at = nearestIndex(sorted[i], x);
      const distance = Math.abs(sorted[i][at] - x);
      // En serie med et punkt på en anden tid viser det kun, når det ligger tæt på (inden for et trin af serien).
      return model.xKind === 'text' || model.kind === 'bar' ? (distance === 0 ? [{ series: item.index, name: item.name, y: item.points[at][1] }] : [])
        : distance <= reach[i] ? [{ series: item.index, name: item.name, y: item.points[at][1] }] : [];
    })
  })).filter((stop) => stop.rows.length > 0);
}

function nearestStop(stops, model, px, py, sx, sy) {
  if (model.kind === 'scatter') {
    let best = 0;
    let distance = Infinity;
    stops.forEach((stop, i) => {
      const d = (sx(stop.x) - px) ** 2 + (sy(stop.rows[0].y) - py) ** 2;
      if (d < distance) {
        distance = d;
        best = i;
      }
    });
    return best;
  }

  let best = 0;
  let distance = Infinity;
  // Stoppene er sorteret efter x, så den tætteste findes med en binær søgning, men billigt nok til at tage dem alle (højst 3600).
  for (let i = 0; i < stops.length; i++) {
    const d = Math.abs(sx(stops[i].x) - px);
    if (d < distance) {
      distance = d;
      best = i;
    } else if (d > distance) break;
  }

  return best;
}

function tipText(model, stop) {
  const rows = stop.rows.map((row) => `${row.name}: ${formatValue(model, row.y)}`).join('. ');
  return `${formatX(model, stop.x)}. ${rows}.`;
}

// Værktøjstippet er en del af tegningen (SVG) og ikke et element med style, fordi CSP ikke tillader style-attributter. Værdien er det, der
// fylder, og navnet er sekundært (dataviz: værdien leder). Det er aldrig det eneste sted, et tal står: tabellen har dem alle.
function drawTip(tip, model, stop, { x, width, margin, sy }) {
  tip.replaceChildren();
  tip.dataset.visible = 'true';
  const box = svg('rect', { class: 'chart-tip-box', rx: 8, ry: 8 });
  tip.append(box);
  const title = svg('text', { class: 'chart-tip-title', x: 10, y: 18 }, formatX(model, stop.x));
  tip.append(title);
  let widest = title.getComputedTextLength();
  stop.rows.forEach((row, i) => {
    const y = 38 + i * 18;
    tip.append(svg('line', { class: `chart-tip-key ${seriesClass(row.series)}`, x1: 10, x2: 24, y1: y - 4, y2: y - 4 }));
    const value = svg('text', { class: 'chart-tip-value', x: 30, y }, formatValue(model, row.y));
    tip.append(value);
    const valueWidth = value.getComputedTextLength();
    let rowWidth = 30 + valueWidth;
    if (model.series.length > 1) {
      const name = svg('text', { class: 'chart-tip-name', x: 30 + valueWidth + 8, y }, row.name);
      tip.append(name);
      rowWidth += 8 + name.getComputedTextLength();
    }

    widest = Math.max(widest + 10, rowWidth) - (widest + 10 > rowWidth ? 10 : 0);
  });

  const tipWidth = Math.ceil(Math.max(widest + 10, 80)) + 10;
  const tipHeight = 28 + stop.rows.length * 18 + 4;
  box.setAttribute('width', tipWidth);
  box.setAttribute('height', tipHeight);
  const right = x + 14 + tipWidth <= width - 4;
  const left = right ? x + 14 : Math.max(4, x - 14 - tipWidth);
  const middle = stop.rows.reduce((sum, row) => sum + sy(row.y), 0) / stop.rows.length;
  const top = Math.max(2, Math.min(HEIGHT - margin.bottom - tipHeight, middle - tipHeight / 2));
  tip.setAttribute('transform', `translate(${round(left)},${round(top)})`);
}
