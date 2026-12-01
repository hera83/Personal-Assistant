// Afspilningskøen til oplæsningen (step 12): audio_start åbner køen, lyden (PCM16 mono) planlægges i forlængelse af hinanden, og
// audio_end lukker den. stop() stopper alt med det samme (spiket: 113 ms fra tale til stilhed). Bruges af den håndfri samtale
// (js/voice.js) og svarene i møder (js/meeting.js).
export function createPlayback(ensureContext, onEnd) {
  let context = null;
  let nodes = [];
  let nextTime = 0;
  let sampleRate = 22050;
  let open = false;

  function start(rate) {
    context = ensureContext();
    stop(false);
    sampleRate = rate || 22050;
    open = true;
  }

  function play(buffer) {
    if (!context || !open) return;
    const pcm = new Int16Array(buffer);
    if (pcm.length === 0) return;
    const audio = context.createBuffer(1, pcm.length, sampleRate);
    const data = audio.getChannelData(0);
    for (let i = 0; i < pcm.length; i++) data[i] = pcm[i] / 32768;
    const node = context.createBufferSource();
    node.buffer = audio;
    node.connect(context.destination);
    const at = Math.max(context.currentTime + 0.03, nextTime);
    node.start(at);
    nextTime = at + audio.duration;
    nodes.push(node);
    node.onended = () => {
      nodes = nodes.filter((x) => x !== node);
      if (!open && nodes.length === 0) onEnd?.();
    };
  }

  // Der kommer ikke mere lyd. Køen spilles færdig.
  function end() {
    open = false;
    if (nodes.length === 0) onEnd?.();
  }

  function stop(notify = true) {
    const wasPlaying = open || nodes.length > 0;
    open = false;
    for (const node of nodes) {
      node.onended = null;
      try {
        node.stop();
      } catch {
        // Allerede stoppet.
      }
    }

    nodes = [];
    nextTime = 0;
    if (notify && wasPlaying) onEnd?.();
  }

  return {
    start,
    play,
    end,
    stop,
    get playing() {
      return open || nodes.length > 0 || (context !== null && context.currentTime < nextTime);
    }
  };
}
