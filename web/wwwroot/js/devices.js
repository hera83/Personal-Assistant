// Indstillinger → Enheder og tilladelser (step 12): mikrofonen og oplæsningen på denne enhed. Valgene gemmes i browseren med nøglerne
// i js/voice.js (VOICE_KEYS), fordi de hører til enheden og ikke til brugeren. Test mikrofon viser lydniveauet, tærsklen for tale som
// en streg i bjælken, og om tale registreres, med samme taleregistrering (VAD) som samtalen. Lyden sendes ingen steder hen.
import { createVoice, listMicrophones, microphoneError, readSetting, voiceSupported, VOICE_KEYS, writeSetting } from './voice.js';

const TEST_SECONDS = 30;

const root = document.querySelector('[data-devices]');
if (root) {
  start(root);
}

function start(root) {
  const permission = root.querySelector('[data-mic-permission]');
  const permissionText = root.querySelector('[data-mic-permission-text]');
  const select = root.querySelector('[data-microphone]');
  const hint = root.querySelector('[data-microphone-hint]');
  const meter = root.querySelector('[data-level]');
  const bars = [...meter.children];
  const levelText = root.querySelector('[data-level-text]');
  const enabled = root.querySelector('[data-voice-enabled]');
  const speaker = root.querySelector('[data-voice-speaker]');
  const meetingNoise = root.querySelector('[data-meeting-noise-suppression]');
  const testButton = root.querySelector('[data-mic-test]');
  const testText = root.querySelector('[data-mic-test-text]');
  let testing = false;
  let heard = false;
  let stopTimer = 0;
  let frame = 0;
  let latest = { db: -100, speech: false, threshold: null };

  // Valgene for samtalen kan sættes, også når mikrofonen ikke kan bruges her.
  enabled.checked = readSetting(VOICE_KEYS.enabled, 'on') !== 'off';
  speaker.checked = readSetting(VOICE_KEYS.speaker, 'on') !== 'off';
  meetingNoise.checked = readSetting(VOICE_KEYS.meetingNoiseSuppression, 'off') === 'on';
  enabled.disabled = false;
  speaker.disabled = false;
  meetingNoise.disabled = false;
  enabled.addEventListener('change', () => writeSetting(VOICE_KEYS.enabled, enabled.checked ? 'on' : 'off'));
  speaker.addEventListener('change', () => writeSetting(VOICE_KEYS.speaker, speaker.checked ? 'on' : 'off'));
  meetingNoise.addEventListener('change', () => writeSetting(VOICE_KEYS.meetingNoiseSuppression, meetingNoise.checked ? 'on' : 'off'));

  if (!voiceSupported()) {
    showPermission('danger', window.isSecureContext
      ? 'Browseren kan ikke bruge mikrofonen her. Prøv en nyere browser.'
      : 'Mikrofonen kræver en sikker forbindelse (https). Åbn appen med https.');
    levelText.textContent = '';
    hint.hidden = true;
    return;
  }

  const voice = createVoice({ onLevel: queueLevel });
  select.disabled = false;
  testButton.disabled = false;

  select.addEventListener('change', async () => {
    writeSetting(VOICE_KEYS.device, select.value);
    if (testing) {
      await stopTest(false);
      await startTest();
    }
  });
  testButton.addEventListener('click', () => (testing ? stopTest(true) : startTest()));
  navigator.mediaDevices.addEventListener?.('devicechange', fillMicrophones);
  window.addEventListener('pagehide', () => voice.stop());

  fillMicrophones();
  watchPermission();

  async function startTest() {
    testButton.disabled = true;
    try {
      await voice.start(select.value);
    } catch (error) {
      levelText.textContent = microphoneError(error);
      testButton.disabled = false;
      watchPermission();
      return;
    }

    testing = true;
    heard = false;
    testButton.disabled = false;
    testText.textContent = 'Stop test';
    levelText.textContent = 'Sig noget. Bjælken viser lydniveauet, og stregen viser, hvor højt du skal tale.';
    stopTimer = setTimeout(() => stopTest(true), TEST_SECONDS * 1000);
    // Navnene på mikrofonerne kommer, når siden har fået lov.
    await fillMicrophones();
    watchPermission();
  }

  async function stopTest(report) {
    clearTimeout(stopTimer);
    if (!testing) return;
    testing = false;
    await voice.stop();
    testText.textContent = 'Test mikrofon';
    latest = { db: -100, speech: false, threshold: null };
    showLevel();
    if (report) {
      levelText.textContent = heard
        ? 'Mikrofonen virker: assistenten kan høre dig.'
        : 'Der kom ingen tale. Tal tættere på mikrofonen, eller vælg en anden.';
    }
  }

  // Niveauet kommer hver 20. ms. Bjælken tegnes højst én gang pr. skærmbillede.
  function queueLevel(db, speech, threshold) {
    latest = { db, speech, threshold };
    if (speech && testing && !heard) {
      heard = true;
      levelText.textContent = 'Jeg kan høre dig.';
    }

    frame ||= requestAnimationFrame(() => {
      frame = 0;
      showLevel();
    });
  }

  // -60 dB og derunder er stille, -10 dB er fuldt udslag. Stregen er den første bjælke over tærsklen for tale: lyd, der ikke når
  // den, fx et fjernsyn i rummet ved siden af, hører assistenten ikke som tale.
  function showLevel() {
    const level = Math.max(0, Math.min(1, (latest.db + 60) / 50));
    const lit = Math.round(level * bars.length);
    const limit = latest.threshold === null
      ? -1
      : Math.max(0, Math.min(bars.length - 1, Math.round((latest.threshold + 60) / 50 * bars.length)));
    bars.forEach((bar, index) => {
      bar.classList.toggle('on', index < lit);
      bar.classList.toggle('limit', index === limit);
    });
    meter.classList.toggle('speech', latest.speech);
    meter.setAttribute('aria-valuenow', String(Math.round(level * 100)));
  }

  async function fillMicrophones() {
    let devices = [];
    try {
      devices = await listMicrophones();
    } catch {
      devices = [];
    }

    const chosen = readSetting(VOICE_KEYS.device, '');
    const standard = devices.find((x) => x.deviceId === 'default' && x.label);
    const options = [option('', standard ? `Standard (${standard.label.replace(/^(default|standard)\s*-\s*/i, '')})` : 'Standard')];
    let number = 0;
    for (const device of devices) {
      // Chromium har også de virtuelle valg "default" og "communications". Uden lov er id'et tomt.
      if (!device.deviceId || device.deviceId === 'default' || device.deviceId === 'communications') continue;
      number++;
      options.push(option(device.deviceId, device.label || `Mikrofon ${number}`));
    }

    if (chosen && !options.some((x) => x.value === chosen)) {
      options.push(option(chosen, 'Den valgte mikrofon (ikke tilsluttet)'));
    }

    select.replaceChildren(...options);
    select.value = chosen;
    hint.hidden = devices.some((x) => x.label);
  }

  async function watchPermission() {
    let status = null;
    try {
      status = await navigator.permissions?.query({ name: 'microphone' });
    } catch {
      status = null; // Browseren kan ikke svare på det (fx Firefox).
    }

    showPermissionState(status?.state);
    if (status) status.onchange = () => showPermissionState(status.state);
  }

  function showPermissionState(state) {
    switch (state) {
      case 'granted':
        showPermission('success', 'Mikrofonen er tilladt i denne browser.');
        break;
      case 'denied':
        showPermission('danger', 'Mikrofonen er blokeret i denne browser. Giv siden lov til at bruge mikrofonen i browserens indstillinger for siden, og genindlæs siden.');
        break;
      default:
        showPermission('info', 'Browseren spørger om lov, første gang du bruger mikrofonen.');
    }
  }

  function showPermission(kind, text) {
    permission.classList.toggle('alert-success', kind === 'success');
    permission.classList.toggle('alert-danger', kind === 'danger');
    permission.querySelector('use').setAttribute('href', `/lib/lucide/icons.svg#${kind === 'success' ? 'circle-check' : 'circle-alert'}`);
    permissionText.textContent = text;
  }
}

function option(value, text) {
  const element = document.createElement('option');
  element.value = value;
  element.textContent = text;
  return element;
}
