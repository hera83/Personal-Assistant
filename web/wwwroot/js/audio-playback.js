// Afspilningskøen til oplæsningen (step 12): audio_start åbner køen, lyden (PCM16 mono) planlægges i forlængelse af hinanden, og
// audio_end lukker den. stop() stopper alt med det samme (spiket: 113 ms fra tale til stilhed). Bruges af den håndfri samtale
// (js/voice.js) og svarene i møder (js/meeting.js).
//
// Step 27: pause() sætter oplæsningen på pause, når brugeren begynder at tale, og resume() fortsætter, hvor den slap, hvis ytringen viste
// sig at være ekko eller støj. Det, der ikke er spillet, gemmes (også lyd, der kommer under pausen), og stop() kasserer det.
//
// Step 56: oplæsningen af et dokument kommer sætning for sætning. extend() åbner køen igen uden at stoppe det, der spiller, og mark() kalder
// tilbage, når alt, der er lagt i køen indtil nu, er spillet færdig (også gennem en pause). stop() glemmer markeringerne.
export function createPlayback(ensureContext, onEnd) {
  let context = null;
  let entries = []; // { node, audio, at, marks }: det, der er planlagt, og hvornår det begynder
  let queued = []; // { audio, marks }: det, der venter på resume()
  let nextTime = 0;
  let sampleRate = 22050;
  let open = false;
  let paused = false;
  let active = false; // start() er kaldt, og onEnd er ikke meldt endnu

  function start(rate) {
    context = ensureContext();
    stop(false);
    sampleRate = rate || 22050;
    open = true;
    active = true;
  }

  // Mere lyd følger efter det, der allerede er i køen (næste sætning i en oplæsning). En pause gælder stadig.
  function extend(rate) {
    context = ensureContext();
    sampleRate = rate || sampleRate;
    open = true;
    active = true;
  }

  function schedule(audio, marks = []) {
    const node = context.createBufferSource();
    node.buffer = audio;
    node.connect(context.destination);
    const at = Math.max(context.currentTime + 0.03, nextTime);
    node.start(at);
    nextTime = at + audio.duration;
    const entry = { node, audio, at, marks };
    entries.push(entry);
    node.onended = () => {
      entries = entries.filter((x) => x !== entry);
      fire(entry.marks);
      finishIfDone();
    };
  }

  function play(buffer) {
    if (!context || !open) return;
    const pcm = new Int16Array(buffer);
    if (pcm.length === 0) return;
    const audio = context.createBuffer(1, pcm.length, sampleRate);
    const data = audio.getChannelData(0);
    for (let i = 0; i < pcm.length; i++) data[i] = pcm[i] / 32768;
    if (paused) queued.push({ audio, marks: [] });
    else schedule(audio);
  }

  // callback kaldes, når alt i køen indtil nu er spillet færdig. Er køen tom, kaldes den med det samme (efter dette kald).
  function mark(callback) {
    const last = queued.length > 0 ? queued[queued.length - 1] : entries[entries.length - 1];
    if (last) last.marks.push(callback);
    else queueMicrotask(callback);
  }

  function fire(marks) {
    for (const callback of marks.splice(0)) callback();
  }

  // Der kommer ikke mere lyd. Køen spilles færdig (efter en pause, når den genoptages).
  function end() {
    open = false;
    finishIfDone();
  }

  function finishIfDone() {
    if (!active || open || paused || entries.length > 0 || queued.length > 0) return;
    active = false;
    onEnd?.();
  }

  function stop(notify = true) {
    const wasPlaying = open || entries.length > 0 || queued.length > 0;
    open = false;
    paused = false;
    active = false;
    for (const entry of entries) {
      entry.node.onended = null;
      try {
        entry.node.stop();
      } catch {
        // Allerede stoppet.
      }
    }

    entries = [];
    queued = [];
    nextTime = 0;
    if (notify && wasPlaying) onEnd?.();
  }

  // Stopper lyden her og nu, men husker resten (også det, der er halvt spillet), så resume() kan fortsætte. Har køen ikke begyndt, er
  // pausen husket til lyden kommer, så et svar, der begynder, mens brugeren taler, ikke høres.
  function pause() {
    if (paused) return;
    paused = true;
    if (!context) return;
    const now = context.currentTime;
    const rest = [];
    const done = [];
    for (const entry of entries) {
      entry.node.onended = null;
      try {
        entry.node.stop();
      } catch {
        // Allerede stoppet.
      }

      const end = entry.at + entry.audio.duration;
      if (end <= now) {
        done.push(...entry.marks); // Var færdig
        continue;
      }

      const played = Math.max(0, Math.floor((now - entry.at) * entry.audio.sampleRate));
      if (played === 0) {
        rest.push({ audio: entry.audio, marks: entry.marks });
        continue;
      }

      const left = entry.audio.length - played;
      if (left <= 0) {
        done.push(...entry.marks);
        continue;
      }

      const tail = context.createBuffer(1, left, entry.audio.sampleRate);
      tail.getChannelData(0).set(entry.audio.getChannelData(0).subarray(played));
      rest.push({ audio: tail, marks: entry.marks });
    }

    entries = [];
    queued = [...rest, ...queued];
    nextTime = 0;
    fire(done);
  }

  function resume() {
    if (!paused) return;
    paused = false;
    const rest = queued;
    queued = [];
    for (const item of rest) schedule(item.audio, item.marks);
    finishIfDone();
  }

  return {
    start,
    extend,
    play,
    end,
    stop,
    pause,
    resume,
    mark,
    get paused() {
      return paused;
    },
    // Der er lyd i højttaleren nu (en pause tæller ikke): køen er åben, eller noget er planlagt.
    get playing() {
      if (paused) return false;
      return open || entries.length > 0 || (context !== null && context.currentTime < nextTime);
    }
  };
}
