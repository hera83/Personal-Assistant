import { getJson } from './api.js';
import { maintainPush } from './push.js';
import { connectRealtime, hasRealtimeConnection } from './realtime.js';

// Klokken i menuen (step 19): antallet af ulæste, nye notifikationer på realtidskanalen (en kort besked nederst på siden) og service
// workeren, der siger til, når en push er kommet. Har siden ingen forbindelse til realtidskanalen (fx Dokumenter), åbnes en, når siden er
// indlæst, så nye notifikationer også kommer frem her.

const badges = document.querySelectorAll('[data-notification-badge]');
const toasts = document.querySelector('[data-toasts]');
const list = document.querySelector('[data-notification-list]');
const TOAST_MS = 8000;

function showCount(count) {
  for (const badge of badges) {
    badge.textContent = count > 99 ? '99+' : String(count);
    badge.title = count === 1 ? '1 ulæst' : `${count} ulæste`;
    badge.hidden = !(count > 0);
  }
}

async function refreshCount() {
  try {
    const { unreadCount } = await getJson('/Notifications/Count');
    showCount(unreadCount);
  } catch {
    // Klokken viser det seneste antal, til serveren svarer igen.
  }
}

function openUrl(notification) {
  return `/Notifications/Open/${encodeURIComponent(notification.id)}`;
}

function showToast(notification) {
  if (!toasts || document.visibilityState !== 'visible') return;
  const toast = document.createElement('div');
  toast.className = 'toast';
  toast.setAttribute('role', 'status');

  const link = document.createElement('a');
  link.className = 'toast-link';
  link.href = openUrl(notification);
  const title = document.createElement('strong');
  title.textContent = notification.title;
  link.append(title);
  if (notification.body) {
    const body = document.createElement('span');
    body.textContent = notification.body;
    link.append(body);
  }

  const close = document.createElement('button');
  close.type = 'button';
  close.className = 'toast-close';
  close.setAttribute('aria-label', 'Luk');
  close.textContent = '×';
  close.addEventListener('click', () => toast.remove());

  toast.append(link, close);
  toasts.append(toast);
  setTimeout(() => toast.remove(), TOAST_MS);
}

// På siden Notifikationer kommer den nye øverst på listen.
function addToList(notification) {
  if (!list) return;
  document.querySelector('[data-notification-empty]')?.remove();
  const item = document.createElement('li');
  item.className = 'notification-item';
  item.dataset.read = 'false';
  const link = document.createElement('a');
  link.className = 'notification-link';
  link.href = openUrl(notification);
  const text = document.createElement('span');
  text.className = 'notification-text';
  const title = document.createElement('span');
  title.className = 'notification-title';
  title.textContent = notification.title;
  text.append(title);
  if (notification.body) {
    const body = document.createElement('span');
    body.className = 'notification-body';
    body.textContent = notification.body;
    text.append(body);
  }
  const meta = document.createElement('span');
  meta.className = 'notification-meta';
  meta.textContent = 'Lige nu · Ulæst';
  text.append(meta);
  link.append(text);
  item.append(link);
  list.prepend(item);
}

window.addEventListener('realtime-message', (event) => {
  const message = event.detail;
  if (message?.type === 'notification') {
    showCount(message.unreadCount);
    showToast(message.notification);
    addToList(message.notification);
  } else if (message?.type === 'notification_count') {
    showCount(message.unreadCount);
  }
});

navigator.serviceWorker?.addEventListener('message', (event) => {
  if (event.data?.type === 'notification-push') refreshCount();
});

document.addEventListener('visibilitychange', () => {
  if (document.visibilityState === 'visible') refreshCount();
});

refreshCount();

window.addEventListener('load', () => {
  if (!hasRealtimeConnection()) connectRealtime({});
  maintainPush().catch(() => {
    // Push holdes i orden næste gang appen åbnes.
  });
});
