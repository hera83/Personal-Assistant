// Mikrofonen gennem en AudioWorklet (js/capture-worklet.js): PCM16 i 16 kHz mono i rammer på 20 ms med niveauet (RMS). Bruges af
// den håndfri samtale (js/voice.js) og mødeoptagelsen (js/meeting.js). Lyden gemmes aldrig i browseren.

// Lydsammenhænge, hvor optagelsen allerede er indlæst. Den indlæses kun én gang pr. sammenhæng.
const capturing = new WeakSet();

// Ekkodæmpning, så assistentens oplæsning ikke kommer med. Uden automatisk lydstyrke: den skruer op for et fjernsyn i rummet ved siden af,
// mens ingen taler, så det bliver lige så højt som talen. api jævner i stedet lydstyrken ud i hver ytring.
const BASE = { echoCancellation: true, autoGainControl: false, channelCount: 1 };

// Åbner mikrofonen (browseren spørger om lov første gang) og sender rammerne til onFrame({ pcm, rms }). Den valgte mikrofon bruges, og
// findes den ikke længere, bruges standardmikrofonen. Støjdæmpningen er til som standard: den holder et fjernsyn og ventilationen ude af
// den håndfri samtale, og den hjalp Whisper turbo meget i et støjende rum og langt fra mikrofonen (step 30). Mødeoptagelsen giver den
// fra, når brugeren har slået den fra under Indstillinger → Enheder og tilladelser (step 31): Parakeet fik op til 9,6 procentpoint
// flere ordfejl med den.
export async function openMicrophone(context, deviceId, onFrame, { noiseSuppression = true } = {}) {
  const constraints = { ...BASE, noiseSuppression };
  let stream;
  try {
    stream = await navigator.mediaDevices.getUserMedia({ audio: deviceId ? { ...constraints, deviceId: { exact: deviceId } } : constraints });
  } catch (error) {
    if (!deviceId || error?.name !== 'OverconstrainedError') throw error;
    stream = await navigator.mediaDevices.getUserMedia({ audio: constraints });
  }

  let source = null;
  let worklet = null;
  try {
    if (!capturing.has(context)) {
      await context.audioWorklet.addModule('/js/capture-worklet.js');
      capturing.add(context);
    }
    source = context.createMediaStreamSource(stream);
    worklet = new AudioWorkletNode(context, 'capture-processor');
    worklet.port.onmessage = (event) => onFrame(event.data);
    source.connect(worklet);
  } catch (error) {
    source?.disconnect();
    stream.getTracks().forEach((track) => track.stop());
    throw error;
  }

  return {
    // Lukker mikrofonen. Rammer, der er på vej, kommer ikke frem.
    close() {
      worklet.port.onmessage = null;
      source.disconnect();
      worklet.disconnect();
      stream.getTracks().forEach((track) => track.stop());
    },
    // Mikrofonen blev taget (fx af et andet program) eller fjernet.
    onEnded(handler) {
      stream.getAudioTracks().forEach((track) => track.addEventListener('ended', handler));
    }
  };
}

// Holder skærmen tændt, mens den er slået til, og beder om det igen, når siden bliver synlig (browseren slipper den, når siden skjules).
export function createWakeLock() {
  let lock = null;
  let wanted = false;

  async function request() {
    if (!wanted || document.visibilityState !== 'visible') return;
    try {
      lock = (await navigator.wakeLock?.request('screen')) ?? null;
    } catch {
      lock = null;
    }
  }

  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'visible') request();
  });

  return {
    async acquire() {
      wanted = true;
      await request();
    },
    release() {
      wanted = false;
      lock?.release().catch(() => {});
      lock = null;
    },
    get supported() {
      return Boolean(navigator.wakeLock);
    }
  };
}
