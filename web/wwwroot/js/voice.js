// Tale i browseren (step 12): mikrofonen (js/microphone.js), taleregistreringen (VAD) i js/speech-detection.js, hvis tærskel følger
// rummet og dets baggrundslyd, og afspilningskøen til oplæsningen (js/audio-playback.js), som kan stoppes med det samme, når brugeren
// afbryder. Lyden sendes kun, mens brugeren taler, og gemmes aldrig i browseren.
import { createSpeechDetector } from './speech-detection.js';
import { createWakeLock, openMicrophone } from './microphone.js';
import { createPlayback } from './audio-playback.js';

// Valgene for denne enhed under Indstillinger → Enheder og tilladelser (kun i browseren).
export const VOICE_KEYS = { device: 'voice.device', enabled: 'voice.enabled', speaker: 'voice.speaker' };

export function readSetting(key, fallback) {
  try {
    return localStorage.getItem(key) ?? fallback;
  } catch {
    return fallback;
  }
}

export function writeSetting(key, value) {
  try {
    localStorage.setItem(key, value);
  } catch {
    // Privat vindue eller blokeret lager: valget gælder kun, til siden lukkes.
  }
}

// Mikrofonen kræver en sikker side (https eller localhost) og en browser med mediaDevices.
export function voiceSupported() {
  return Boolean(window.isSecureContext && navigator.mediaDevices?.getUserMedia && window.AudioWorkletNode);
}

// Mikrofonerne på enheden. Navnene kommer først, når siden har fået lov til at bruge mikrofonen.
export async function listMicrophones() {
  if (!navigator.mediaDevices?.enumerateDevices) return [];
  const devices = await navigator.mediaDevices.enumerateDevices();
  return devices.filter((x) => x.kind === 'audioinput');
}

// En fejl fra getUserMedia som en tekst til brugeren.
export function microphoneError(error) {
  switch (error?.name) {
    case 'NotAllowedError':
    case 'SecurityError':
      return 'Mikrofonen er blokeret. Giv siden lov til at bruge mikrofonen i browserens indstillinger, og prøv igen.';
    case 'NotFoundError':
    case 'OverconstrainedError':
      return 'Der er ingen mikrofon. Tilslut en, eller vælg en anden under Indstillinger → Enheder og tilladelser.';
    case 'NotReadableError':
      return 'Mikrofonen bruges af et andet program. Luk det, og prøv igen.';
    default:
      return 'Mikrofonen kunne ikke startes.';
  }
}

// onSpeechStart: brugeren taler (en ytring begynder). onAudioFrame: lyden i ytringen. onSpeechEnd: ytringen er slut og skal skrives
// ned. onSpeechCancel: ytringen var baggrundslyd (fx musik) og skal glemmes. onLevel(db, speech, threshold): niveauet hver 20. ms,
// om det er tale, og tærsklen for tale.
export function createVoice({ onSpeechStart, onAudioFrame, onSpeechEnd, onSpeechCancel, onLevel, onPlaybackEnd } = {}) {
  let context = null;
  let microphone = null;

  // Siden holder skærmen tændt i den håndfri tilstand og beder om det igen, når den bliver synlig.
  const wakeLock = createWakeLock();

  const detector = createSpeechDetector({
    onStart: () => onSpeechStart?.(),
    onAudio: (pcm) => onAudioFrame?.(pcm),
    onEnd: () => onSpeechEnd?.(),
    onCancel: () => onSpeechCancel?.()
  });

  function ensureContext() {
    context ??= new AudioContext();
    if (context.state === 'suspended') context.resume().catch(() => {});
    return context;
  }

  const playback = createPlayback(ensureContext, () => onPlaybackEnd?.());

  async function start(deviceId) {
    if (microphone) return;
    microphone = await openMicrophone(ensureContext(), deviceId, onFrame);

    // Taleregistreringen måler rummet forfra, fx hvis et fjernsyn er tændt siden sidst.
    detector.reset();
    await wakeLock.acquire();
  }

  async function stop() {
    microphone?.close();
    microphone = null;
    // En ytring, der var i gang, skal ikke skrives ned.
    const speaking = detector.speaking;
    detector.reset();
    if (speaking) onSpeechCancel?.();
    wakeLock.release();
  }

  function onFrame({ pcm, rms }) {
    const db = 20 * Math.log10(rms + 1e-9);
    const { speech, threshold } = detector.push(pcm, db, playback.playing);
    onLevel?.(db, speech, threshold);
  }

  return {
    start,
    stop,
    ensureContext,
    // Oplæsningen: audio_start åbner køen, lyden planlægges i forlængelse af hinanden, og audio_end lukker den.
    startPlayback: (rate) => playback.start(rate),
    playAudio: (buffer) => playback.play(buffer),
    // Der kommer ikke mere lyd. Køen spilles færdig.
    endPlayback: () => playback.end(),
    // Afbrydelse: alt, der er planlagt, stoppes med det samme.
    stopPlayback: (notify = true) => playback.stop(notify),
    get listening() {
      return microphone !== null;
    },
    get playing() {
      return playback.playing;
    }
  };
}
