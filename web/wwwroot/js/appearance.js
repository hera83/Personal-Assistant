// Assistentens navn og billede og brugerens tema fra Indstillinger (step 10). site.js henter dem med statusfeltet (/Connection/Status)
// og husker dem på enheden, så de vises med det samme på næste side. js/theme.js sætter temaet, før siden tegnes.
// Elementer med data-assistant-label får navnet, og elementer med data-assistant-avatar får billedet (ellers standardikonet).

const STORE = 'appearance';
const THEME = 'theme';
const ICONS = '/lib/lucide/icons.svg';

export function readStored() {
  try {
    return JSON.parse(localStorage.getItem(STORE) ?? 'null');
  } catch {
    return null;
  }
}

export function remember(appearance) {
  try {
    localStorage.setItem(STORE, JSON.stringify({ assistantName: appearance.assistantName, avatarUrl: appearance.avatarUrl ?? null }));
  } catch {
    // Uden lager vises navn og billede, når statusfeltet har svaret.
  }
}

/** Log ud glemmer udseendet på enheden, så den næste bruger ikke ser det. */
export function forget() {
  try {
    localStorage.removeItem(STORE);
    localStorage.removeItem(THEME);
  } catch {
    // Intet at glemme.
  }
}

/** System, Light eller Dark fra api. System fjerner data-theme, så temaet følger enheden. */
export function applyTheme(theme) {
  const value = theme === 'Light' ? 'light' : theme === 'Dark' ? 'dark' : null;
  if (value) {
    document.documentElement.dataset.theme = value;
  } else {
    delete document.documentElement.dataset.theme;
  }

  try {
    if (value) localStorage.setItem(THEME, value);
    else localStorage.removeItem(THEME);
  } catch {
    // Temaet gælder siden, men huskes ikke til næste side.
  }
}

export function applyAssistant(name, avatarUrl) {
  // Adressen huskes som data-avatar-url på <html>. Den må ikke hedde data-assistant-avatar, for så ville <html> selv blive udskiftet nedenfor.
  document.documentElement.dataset.avatarUrl = avatarUrl ?? '';
  if (name) {
    for (const element of document.querySelectorAll('[data-assistant-label]')) element.textContent = name;
    document.querySelector('[data-brand-tagline]')?.removeAttribute('hidden');
  }

  for (const element of document.querySelectorAll('[data-assistant-avatar]')) setAvatar(element, avatarUrl);
}

/** Billedet, når der er et, ellers standardikonet (audio-lines). */
export function setAvatar(element, avatarUrl) {
  const current = element.querySelector('img');
  if (avatarUrl) {
    if (current?.getAttribute('src') === avatarUrl) return;
    const image = document.createElement('img');
    image.src = avatarUrl;
    image.alt = '';
    element.replaceChildren(image);
  } else if (current) {
    const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
    svg.setAttribute('class', element.dataset.assistantAvatar === 'brand' ? 'brand-mark' : 'icon icon-s');
    svg.setAttribute('aria-hidden', 'true');
    const use = document.createElementNS('http://www.w3.org/2000/svg', 'use');
    use.setAttribute('href', `${ICONS}#audio-lines`);
    svg.append(use);
    element.replaceChildren(svg);
  }
}

/** Billedet til nye beskeder i samtalen (js/assistant.js). */
export function currentAvatarUrl() {
  return document.documentElement.dataset.avatarUrl || null;
}
