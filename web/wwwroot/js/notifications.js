import { getJson } from './api.js';
import { maintainPush } from './push.js';
import { connectRealtime, hasRealtimeConnection } from './realtime.js';
import { showToast } from './toast.js';

// Klokken i menuen (step 19): antallet af ulæste, nye notifikationer på realtidskanalen (den fælles toast øverst til højre) og service
// workeren, der siger til, når en push er kommet. Har siden ingen forbindelse til realtidskanalen (fx Dokumenter), åbnes en, når siden er
// indlæst, så nye notifikationer også kommer frem her.

const badges = document.querySelectorAll('[data-notification-badge]');
const list = document.querySelector('[data-notification-list]');
// Længere end andre toasts: den har et link, og der skal være tid til at klikke.
const NOTIFICATION_TOAST_MS = 8000;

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

function showNotificationToast(notification) {
  if (document.visibilityState !== 'visible') return;
  showToast(notification.body ?? '', {
    type: 'info',
    title: notification.title,
    href: openUrl(notification),
    duration: NOTIFICATION_TOAST_MS
  });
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
    showNotificationToast(message.notification);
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
