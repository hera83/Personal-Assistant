// Service worker for Personlig assistent (se .claude/pwa.md).
// - Statiske filer (css, js, lib, ikoner) caches. Versionerede URL'er (?v=…) hentes fra cachen først, fordi en ny version
//   får en ny URL. Filer uden version (fx et modul, som et andet modul importerer) hentes fra netværket først, så en ny
//   version altid slår igennem, og cachen bruges kun uden net.
// - Sider hentes altid fra netværket, så der aldrig vises forældede data. Uden net vises offline-siden.
// - Kald med data (POST, JSON, WebSocket) går altid direkte til serveren.
// - Push (step 19): beskeden er krypteret til denne browser og har kun titel, kort tekst, siden og et tag. Den vises med showNotification,
//   og et klik åbner siden i appen. Åbne sider får besked, så klokken opdateres. Intet fra en push caches.
// - Rammen til procesdiagrammer (step 99, /diagram-frame.html) er en navigation i en skjult <iframe>, men ingen side: den hentes fra netværket først
//   som en fil og må aldrig erstattes af offline-siden, for så ville diagrammerne vente på en ramme, der aldrig bliver klar.

const VERSION = 'v5';
const STATIC_CACHE = `static-${VERSION}`;
const OFFLINE_URL = '/offline.html';
const DIAGRAM_FRAME_URL = '/diagram-frame.html';
const PRECACHE = [
  OFFLINE_URL,
  '/css/site.css',
  '/lib/lucide/icons.svg',
  '/lib/inter/inter-latin-wght-normal.woff2',
  '/icons/icon-192.png',
  '/manifest.webmanifest'
];

self.addEventListener('install', (event) => {
  event.waitUntil(
    caches.open(STATIC_CACHE)
      .then((cache) => cache.addAll(PRECACHE))
      .then(() => self.skipWaiting())
  );
});

self.addEventListener('activate', (event) => {
  event.waitUntil(
    caches.keys()
      .then((keys) => Promise.all(keys.filter((key) => key !== STATIC_CACHE).map((key) => caches.delete(key))))
      .then(() => self.clients.claim())
  );
});

self.addEventListener('fetch', (event) => {
  const request = event.request;
  if (request.method !== 'GET') return;

  const url = new URL(request.url);
  if (url.origin !== self.location.origin) return;

  if (url.pathname === DIAGRAM_FRAME_URL) {
    event.respondWith(networkFirst(request));
    return;
  }

  if (request.mode === 'navigate') {
    event.respondWith(fetch(request).catch(() => caches.match(OFFLINE_URL)));
    return;
  }

  if (isStatic(url.pathname)) {
    event.respondWith(url.searchParams.has('v') ? cacheFirst(request, url) : networkFirst(request));
  }
});

self.addEventListener('push', (event) => {
  let data = {};
  try {
    data = event.data?.json() ?? {};
  } catch {
    data = { title: event.data?.text() };
  }

  event.waitUntil((async () => {
    await self.registration.showNotification(data.title || 'Personlig assistent', {
      body: data.body || undefined,
      tag: data.tag || undefined,
      icon: '/icons/icon-192.png',
      badge: '/icons/icon-192.png',
      lang: 'da',
      data: { url: data.url || '/Notifications' }
    });
    for (const client of await self.clients.matchAll({ type: 'window', includeUncontrolled: true })) {
      client.postMessage({ type: 'notification-push' });
    }
  })());
});

// Et klik åbner siden i appen (kun egne sider): i en åben fane, ellers i et nyt vindue.
self.addEventListener('notificationclick', (event) => {
  event.notification.close();
  const target = new URL(event.notification.data?.url || '/Notifications', self.location.origin);
  if (target.origin !== self.location.origin) return;

  event.waitUntil((async () => {
    const windows = await self.clients.matchAll({ type: 'window', includeUncontrolled: true });
    const open = windows.find((client) => new URL(client.url).origin === self.location.origin);
    if (open) {
      try {
        await open.focus();
        await open.navigate(target.href);
        return;
      } catch {
        // En fane, som service workeren ikke styrer, kan ikke sendes videre. Så åbnes et nyt vindue.
      }
    }

    await self.clients.openWindow(target.href);
  })());
});

function isStatic(path) {
  return /^\/(css|js|lib|icons)\//.test(path) || path === '/manifest.webmanifest' || path === OFFLINE_URL;
}

async function networkFirst(request) {
  const cache = await caches.open(STATIC_CACHE);
  try {
    const response = await fetch(request);
    if (response.ok) await cache.put(request, response.clone());
    return response;
  } catch (error) {
    const cached = await cache.match(request);
    if (cached) return cached;
    throw error;
  }
}

async function cacheFirst(request, url) {
  const cache = await caches.open(STATIC_CACHE);
  const cached = await cache.match(request);
  if (cached) return cached;

  const response = await fetch(request);
  if (response.ok) {
    // Fjern ældre versioner af samme fil, så cachen ikke vokser.
    if (url.search) {
      for (const key of await cache.keys()) {
        const old = new URL(key.url);
        if (old.pathname === url.pathname && old.search && old.search !== url.search) await cache.delete(key);
      }
    }
    await cache.put(request, response.clone());
  }
  return response;
}
