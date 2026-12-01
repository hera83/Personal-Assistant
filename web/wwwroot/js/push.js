// Push på denne enhed (step 19): abonnementet hos browserens push-tjeneste med appens offentlige VAPID-nøgle, og meldingen til web.
// web giver abonnementet videre til api, som sender notifikationerne krypteret til browseren (RFC 8291). Adressen og nøglerne vises aldrig.
import { getJson, postJson } from './api.js';

const STORED = 'push.registered';
const DAY_MS = 24 * 60 * 60 * 1000;

export function pushSupported() {
  return 'serviceWorker' in navigator && 'PushManager' in window && 'Notification' in window;
}

export function isIos() {
  return /iPad|iPhone|iPod/.test(navigator.userAgent) || (/Macintosh/.test(navigator.userAgent) && navigator.maxTouchPoints > 1);
}

export function isStandalone() {
  return window.matchMedia('(display-mode: standalone)').matches || navigator.standalone === true;
}

// Service workeren, når den er klar. Uden den (fx registreringen fejlede) efter højst 10 sekunder null.
async function serviceWorker() {
  if (!('serviceWorker' in navigator)) return null;
  const timeout = new Promise((resolve) => setTimeout(() => resolve(null), 10000));
  return Promise.race([navigator.serviceWorker.ready, timeout]);
}

export async function currentSubscription() {
  if (!pushSupported()) return null;
  const registration = await serviceWorker();
  return registration ? registration.pushManager.getSubscription() : null;
}

function keyBytes(base64url) {
  const base64 = base64url.replace(/-/g, '+').replace(/_/g, '/');
  return Uint8Array.from(atob(base64.padEnd(Math.ceil(base64.length / 4) * 4, '=')), (c) => c.charCodeAt(0));
}

function toBase64Url(buffer) {
  return btoa(String.fromCharCode(...new Uint8Array(buffer))).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

// Er abonnementet lavet med appens nøgle? Safari viser ikke altid nøglen, og så regnes den for den samme.
function sameKey(subscription, publicKey) {
  const key = subscription.options?.applicationServerKey;
  return !key || toBase64Url(key) === publicKey;
}

// Fx "Edge på Windows" og "Safari på iPhone". Navnet står på listen over enheder.
export function deviceName() {
  const ua = navigator.userAgent;
  const browser = /Edg\//.test(ua) ? 'Edge' : /OPR\//.test(ua) ? 'Opera' : /Firefox\//.test(ua) ? 'Firefox'
    : /Chrome\//.test(ua) ? 'Chrome' : /Safari\//.test(ua) ? 'Safari' : 'Browser';
  const system = /iPhone/.test(ua) ? 'iPhone' : /iPad/.test(ua) || (/Macintosh/.test(ua) && navigator.maxTouchPoints > 1) ? 'iPad'
    : /Android/.test(ua) ? 'Android' : /Windows/.test(ua) ? 'Windows' : /Mac OS X/.test(ua) ? 'Mac' : /Linux/.test(ua) ? 'Linux' : 'en enhed';
  return `${browser} på ${system}`;
}

// SHA-256 af adressen som base64url, som api regner den, så siden kan vise, hvilken enhed er denne.
export async function endpointHash(endpoint) {
  return toBase64Url(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(endpoint)));
}

function readStored() {
  try {
    return JSON.parse(localStorage.getItem(STORED) ?? 'null');
  } catch {
    return null;
  }
}

function store(value) {
  try {
    if (value) localStorage.setItem(STORED, JSON.stringify(value));
    else localStorage.removeItem(STORED);
  } catch {
    // Uden localStorage meldes abonnementet bare ved hver side.
  }
}

async function register(subscription, publicKey) {
  const json = subscription.toJSON();
  const result = await postJson('/Notifications/RegisterDevice', {
    endpoint: json.endpoint,
    p256dh: json.keys?.p256dh,
    auth: json.keys?.auth,
    name: deviceName()
  });
  if (result.ok) store({ endpoint: json.endpoint, publicKey, at: Date.now() });
  return result;
}

async function subscribe(registration, publicKey) {
  return registration.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: keyBytes(publicKey) });
}

// Slå push til: browseren spørger om lov, abonnerer med appens nøgle, og web får abonnementet. reason er denied, unavailable eller rejected.
export async function enablePush() {
  const permission = await Notification.requestPermission();
  if (permission !== 'granted') return { ok: false, reason: permission === 'denied' ? 'denied' : 'dismissed' };

  const registration = await serviceWorker();
  if (!registration) return { ok: false, reason: 'unavailable' };

  const { publicKey } = await getJson('/Notifications/PushConfig');
  let subscription = await registration.pushManager.getSubscription();
  if (subscription && !sameKey(subscription, publicKey)) {
    await subscription.unsubscribe().catch(() => {});
    subscription = null;
  }

  subscription ??= await subscribe(registration, publicKey);
  const result = await register(subscription, publicKey);
  return result.ok ? { ok: true } : { ok: false, reason: 'rejected', message: result.data?.message };
}

// Slå push fra: abonnementet stoppes i browseren, og web får besked.
export async function disablePush() {
  const subscription = await currentSubscription();
  store(null);
  if (!subscription) return;
  const { endpoint } = subscription;
  await subscription.unsubscribe().catch(() => {});
  await postJson('/Notifications/UnregisterDevice', { endpoint });
}

// Når appen åbnes, højst én gang i døgnet: har appen fået nye nøgler, abonneres der igen, og web får abonnementet igen, så en enhed,
// der er fjernet efter fejl, melder sig igen. Kun når brugeren selv har slået push til på enheden.
export async function maintainPush() {
  if (!pushSupported() || Notification.permission !== 'granted') return;
  const subscription = await currentSubscription();
  if (!subscription) return;

  const stored = readStored();
  if (stored?.endpoint === subscription.endpoint && Date.now() - stored.at < DAY_MS) return;

  const { publicKey } = await getJson('/Notifications/PushConfig');
  if (sameKey(subscription, publicKey)) {
    await register(subscription, publicKey);
    return;
  }

  const registration = await serviceWorker();
  await subscription.unsubscribe().catch(() => {});
  if (registration) await register(await subscribe(registration, publicKey), publicKey);
}
