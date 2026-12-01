import { currentSubscription, disablePush, enablePush, endpointHash, isIos, isStandalone, pushSupported } from './push.js';

// Indstillinger → Notifikationer (step 19): push på denne enhed med Slå push til og Slå push fra, og mærket Denne enhed på listen over enheder.

const root = document.querySelector('[data-push]');
if (root) {
  const status = root.querySelector('[data-push-status]');
  const statusText = root.querySelector('[data-push-status-text]');
  const enable = root.querySelector('[data-push-enable]');
  const disable = root.querySelector('[data-push-disable]');

  const show = (text, kind, { canEnable = false, canDisable = false } = {}) => {
    statusText.textContent = text;
    status.classList.toggle('alert-success', kind === 'ok');
    status.classList.toggle('alert-warning', kind === 'warning');
    enable.hidden = !canEnable;
    disable.hidden = !canDisable;
  };

  const markThisDevice = async (subscription) => {
    const hash = subscription ? await endpointHash(subscription.endpoint) : null;
    for (const row of document.querySelectorAll('[data-endpoint-hash]')) {
      row.querySelector('[data-this-device]').hidden = row.dataset.endpointHash !== hash;
    }
  };

  const refresh = async () => {
    if (!pushSupported()) {
      show(isIos() && !isStandalone()
        ? 'På iPhone og iPad kommer push kun til appen på hjemmeskærmen. Tryk på Del og Føj til hjemmeskærm, åbn appen derfra, og slå push til her.'
        : 'Browseren på denne enhed kan ikke vise push-notifikationer.', 'warning');
      return;
    }

    if (Notification.permission === 'denied') {
      show('Notifikationer er blokeret for siden i browseren. Tillad dem i browserens indstillinger for siden, og prøv igen.', 'warning');
      return;
    }

    const subscription = await currentSubscription();
    await markThisDevice(subscription);
    if (subscription && Notification.permission === 'granted') {
      show('Push er slået til på denne enhed.', 'ok', { canDisable: true });
    } else {
      show('Push er slået fra på denne enhed.', null, { canEnable: true });
    }
  };

  enable.addEventListener('click', async () => {
    enable.disabled = true;
    try {
      const result = await enablePush();
      if (result.ok) {
        location.reload();
        return;
      }

      const text = {
        denied: 'Du sagde nej til notifikationer. Tillad dem i browserens indstillinger for siden, og prøv igen.',
        dismissed: 'Push er ikke slået til. Klik på Slå push til, og vælg Tillad.',
        unavailable: 'Appens service worker kører ikke. Genindlæs siden, og prøv igen.'
      }[result.reason] ?? `Push kunne ikke slås til: ${result.message ?? 'abonnementet blev afvist'}.`;
      show(text, 'warning', { canEnable: result.reason !== 'denied' });
    } catch {
      show('Push kunne ikke slås til. Prøv igen om lidt.', 'warning', { canEnable: true });
    } finally {
      enable.disabled = false;
    }
  });

  disable.addEventListener('click', async () => {
    disable.disabled = true;
    try {
      await disablePush();
      location.reload();
    } catch {
      show('Push kunne ikke slås fra. Prøv igen om lidt.', 'warning', { canDisable: true });
      disable.disabled = false;
    }
  });

  refresh().catch(() => show('Push kunne ikke tjekkes. Genindlæs siden.', 'warning'));
}
