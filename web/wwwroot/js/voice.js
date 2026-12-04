// Tale i browseren (step 12): mikrofonen (js/microphone.js), taleregistreringen (VAD) i js/speech-detection.js, hvis tærskel følger
// rummet og dets baggrundslyd, og afspilningskøen til oplæsningen (js/audio-playback.js), som kan stoppes med det samme, når brugeren
// afbryder. Lyden sendes kun, mens brugeren taler, og gemmes aldrig i browseren.
import { createSpeechDetector } from './speech-detection.js';
import { createWakeLock, openMicrophone } from './microphone.js';
import { createPlayback } from './audio-playback.js';

// Valgene for denne enhed under Indstillinger → Enheder og tilladelser (kun i browseren).
export const VOICE_KEYS = {
  device: 'voice.device',
  enabled: 'voice.enabled',
  speaker: 'voice.speaker',
  meetingNoiseSuppression: 'meeting.noiseSuppression'
};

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
// Så længe efter oplæsningen mikrofonen stadig kan høre den: rummets efterklang og højttalerens forsinkelse (browserens lydkø), og de 200 ms
// lyd fra før en ytring, der sendes med. Taleregistreringen og `playback` i speech_start regner det som oplæsning (step 27).
const PLAYBACK_TAIL_MS = 600;

export function createVoice({ onSpeechStart, onAudioFrame, onSpeechEnd, onSpeechCancel, onLevel, onPlaybackEnd } = {}) {
  let context = null;
  let microphone = null;
  let tailUntil = 0;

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

  const playback = createPlayback(ensureContext, () => {
    tailUntil = performance.now() + PLAYBACK_TAIL_MS;
    onPlaybackEnd?.();
  });

  // Oplæsningen af et dokument (step 56) har sin egen kø, så et svar kan læses op imellem uden at blande sig med den. Den tæller med, når
  // taleregistreringen og ekko-filteret skal vide, om assistentens stemme kan høres.
  const reading = createPlayback(ensureContext, () => {
    tailUntil = performance.now() + PLAYBACK_TAIL_MS;
  });

  // Assistentens stemme kan høres i rummet: der er lyd i højttaleren nu, eller den er lige holdt op.
  const isPlaying = () => playback.playing || reading.playing || performance.now() < tailUntil;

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
    const { speech, threshold } = detector.push(pcm, db, isPlaying());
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
    // Pause, mens brugeren taler: oplæsningen stopper med det samme, men resten gemmes, og resumePlayback fortsætter, hvor den slap
    // (step 27). Svaret stoppes først, når api har skrevet ytringen ned, og den er en besked.
    pausePlayback: () => playback.pause(),
    resumePlayback: () => playback.resume(),
    // api sagde, at den seneste ytring var ekko: tærsklen under oplæsning hæves over den.
    markEcho: () => detector.markEcho(),
    // Køen til oplæsningen af et dokument (step 56, js/read-aloud.js): extend, play, end, mark, pause, resume og stop.
    reading,
    get listening() {
      return microphone !== null;
    },
    // Der er (var lige) lyd i højttaleren. Til taleregistreringen og til playback i speech_start.
    get playing() {
      return isPlaying();
    }
  };
}
