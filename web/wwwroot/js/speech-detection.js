// Taleregistrering (VAD) til tale ind: afgør ud fra lydniveauet i rammer på 20 ms, hvornår brugeren begynder og holder op med at
// tale. Modulet kender hverken mikrofonen eller siden, så det kan afprøves for sig. js/voice.js bruger det.
//
// Tærsklen for tale følger rummet og er den højeste af:
// - 12 dB over støjgulvet, det laveste niveau, der er hørt. Det følger lavere niveauer med det samme og stiger 1 dB i sekundet.
// - 4 dB over baggrunden: det niveau, 90 % af lyden de seneste 4 sekunder ligger under, mens ingen taler, og assistenten ikke læser
//   op. Lyd, der kommer og går, fx et fjernsyn i rummet ved siden af, tæller derfor med, og brugeren skal tale tydeligt over den.
//   Indtil baggrunden er kendt (det første sekund), er det 18 dB over midten (medianen) af det, der er hørt.
// - 10 dB over rummets typiske niveau: midten (medianen) af alt, der er hørt de seneste 20 s, også ytringer og oplæsning. Et fjernsyn,
//   der taler det meste af tiden, sætter det niveau, mens brugeren kun taler engang imellem. Det bryder kæden, hvor hver replik fra
//   et fjernsyn, der tændes undervejs (eller er i en pause, da mikrofonen starter), blev hørt som tale og aldrig lærte baggrunden.
// - -50 dB (-35 dB, indtil baggrunden er kendt, så et fjernsyn ikke er en ytring, lige når mikrofonen starter).
// Mens assistenten læser op, skal talen være 8 dB højere, så højttaleren ikke afbryder den. Browserens ekkodæmpning fjerner ikke alt, så
// tærsklen lærer også, hvor højt ekkoet er (step 27): den er mindst 6 dB over det niveau, 75 % af lyden de seneste 2 sekunders oplæsning
// ligger under, og det huskes til næste oplæsning. Siger api, at en ytring var ekko (markEcho), er tærsklen under oplæsning 4 dB over den
// ytrings højeste niveau, så det samme ekko ikke kommer igen. De første 400 ms af en oplæsning er ekkodæmperen ikke tilpasset, så der skal
// talen være 10 dB højere endnu.
//
// Efter 60 ms over tærsklen (100 ms, mens assistenten læser op) er lyden en mulig ytring. Den bliver først en ytring, når der har
// været 160 ms tale, og den et sted har været 9 dB over tærsklen. Så sendes den med lyden fra 200 ms før, og først da afbryder den
// assistenten. Ellers glemmes den, når der kommer en pause, eller efter 2 s, og lyden bliver en del af baggrunden. Et klik, et bank
// eller fjernsynet afbryder derfor ikke assistenten og sendes ikke.
//
// En ytring slutter efter 500 ms uden tale. Lyd, der er 20 dB under det højeste i ytringen, tæller som stilhed, så ytringen også
// slutter, når brugeren holder op, og et fjernsyn fortsætter. Mens en (mulig) ytring er i gang, gælder tærsklen fra, da den begyndte. En ytring uden en pause i 20 s er ikke en person, der taler, men
// baggrundslyd (fx musik eller en støvsuger): den bliver den nye baggrund, og ytringen sendes kun, hvis noget i den var mindst
// 15 dB højere (brugeren talte, og så fortsatte lyden). Ellers annulleres den.
//
// 12 dB, 60 ms, 500 ms og 200 ms kommer fra tale-spiket (step 02). Baggrunden og den mulige ytring kom til, fordi et fjernsyn i
// rummet ved siden af holdt ytringer åbne og blev hørt som tale. De øvrige værdier er afprøvet med en simulering med danske ytringer,
// et fjernsyn gennem en væg og med åben dør, klik, musik og oplæsning (step 12, rettelsen efter afslutningen). Et højt fjernsyn, der
// tændes, mens mikrofonen er åben, kan ikke skelnes fra en person på lydstyrken. Så hjælper det at stoppe og starte mikrofonen,
// fordi baggrunden så måles med fjernsynet.

const START_FRAMES = 3; // 60 ms over tærsklen, før lyden er en mulig ytring
const PLAYBACK_START_FRAMES = 5; // 100 ms, mens assistenten læser op
const END_FRAMES = 25; // 500 ms stilhed, før en ytring slutter
const PRE_ROLL_FRAMES = 10; // 200 ms lyd fra lige før talen kommer med, så første stavelse ikke mangler
const FLOOR_MARGIN_DB = 12;
const FLOOR_RISE_DB = 0.02; // pr. ramme, dvs. 1 dB i sekundet
const BACKGROUND_FRAMES = 200; // 4 s
const BACKGROUND_PERCENTILE = 0.9;
const BACKGROUND_MARGIN_DB = 4;
const BACKGROUND_READY_FRAMES = 40; // ca. 1 s efter start
const STARTUP_MARGIN_DB = 18;
const STARTUP_MIN_THRESHOLD_DB = -35;
const MIN_THRESHOLD_DB = -50;
const PLAYBACK_EXTRA_DB = 8;
const ECHO_FRAMES = 100; // 2 s af oplæsningen
const ECHO_READY_FRAMES = 25; // 0,5 s, før ekkoets niveau kendes
const ECHO_PERCENTILE = 0.75;
const ECHO_MARGIN_DB = 6;
const PLAYBACK_GRACE_FRAMES = 20; // 400 ms
const PLAYBACK_GRACE_DB = 10;
const PLAYBACK_GAP_FRAMES = 50; // 1 s uden oplæsning: den næste oplæsning begynder forfra
const ECHO_FEEDBACK_DECAY_DB = 0.005; // pr. ramme med oplæsning, dvs. 0,25 dB i sekundet
const ECHO_FEEDBACK_BELOW_PEAK_DB = 2;
const SPEECH_FRAMES = 8; // 160 ms tale, før det er en ytring
const CLEAR_DB = 9; // og et sted 9 dB over tærsklen (over 60 ms)
const CANDIDATE_FRAMES = 100; // 2 s: en mulig ytring, der ikke er blevet en ytring, glemmes
const DROP_DB = 20;
const BACKGROUND_SOUND_FRAMES = 1000; // 20 s uden en pause
const STRONG_DB = 15;
const PEAK_FRAMES = 3; // det højeste niveau måles over 60 ms, så et enkelt klik ikke tæller
const ROOM_FRAMES = 1000; // 20 s: rummets typiske niveau er midten (medianen) af alt, der er hørt
const ROOM_MARGIN_DB = 10;
const ROOM_READY_FRAMES = 50;
const ROOM_EVERY_FRAMES = 5; // medianen regnes igen hver 100. ms

/**
 * @param {{ onStart?: () => void, onAudio?: (pcm: ArrayBuffer) => void, onEnd?: () => void, onCancel?: () => void,
 *   onDiscard?: () => void }} callbacks
 *   onStart: en ytring begynder. onAudio: lyden i ytringen (også de 200 ms fra før). onEnd: ytringen er slut og skal skrives ned.
 *   onCancel: ytringen var baggrundslyd og skal glemmes. onDiscard: en mulig ytring blev glemt (der er intet sendt).
 */
export function createSpeechDetector({ onStart, onAudio, onEnd, onCancel, onDiscard } = {}) {
  let floor = -60;
  let background = []; // niveauerne (dB) i baggrunden, de nyeste sidst
  let heard = []; // alt, der er hørt, til tærsklen, indtil baggrunden er kendt
  let room = []; // alt, der er hørt de seneste 30 s, også ytringer og oplæsning
  let roomLevel = -Infinity;
  let roomCountdown = 0;
  let echo = []; // niveauerne (dB) under oplæsningen, de nyeste sidst
  let echoLevel = -Infinity; // ekkoets niveau, husket fra den seneste oplæsning
  let echoFeedback = -Infinity; // niveauet, api har sagt var ekko (markEcho)
  let lastPeak = -Infinity; // det højeste niveau i den seneste ytring, der blev sendt
  let playFrames = 0; // rammer med oplæsning i træk, til opstartsmargenen
  let gapFrames = 0; // rammer uden oplæsning i træk
  let preRoll = []; // { pcm, db, playing }
  let loudFrames = 0;
  // Den mulige ytring eller ytringen: rammerne (indtil den er en ytring), niveauerne, niveauerne uden oplæsning (room), antallet
  // af rammer med tale, det højeste niveau, tærsklen, da den begyndte, og rammerne med stilhed i træk.
  let current = null;
  let confirmed = false;

  function reset() {
    floor = -60;
    background = [];
    heard = [];
    room = [];
    roomLevel = -Infinity;
    roomCountdown = 0;
    echo = [];
    echoLevel = -Infinity;
    echoFeedback = -Infinity;
    lastPeak = -Infinity;
    playFrames = 0;
    gapFrames = 0;
    preRoll = [];
    loudFrames = 0;
    current = null;
    confirmed = false;
  }

  function threshold(playing) {
    const ready = background.length >= BACKGROUND_READY_FRAMES;
    const quiet = ready
      ? percentile(background, BACKGROUND_PERCENTILE) + BACKGROUND_MARGIN_DB
      : percentile(heard, 0.5) + STARTUP_MARGIN_DB;
    const minimum = ready ? MIN_THRESHOLD_DB : STARTUP_MIN_THRESHOLD_DB;
    const base = Math.max(floor + FLOOR_MARGIN_DB, quiet, roomLevel + ROOM_MARGIN_DB, minimum);
    if (!playing) return base;
    const grace = playFrames < PLAYBACK_GRACE_FRAMES ? PLAYBACK_GRACE_DB : 0;
    return Math.max(base + PLAYBACK_EXTRA_DB, Math.max(echoLevel, echoFeedback) + ECHO_MARGIN_DB) + grace;
  }

  /**
   * Én ramme på 20 ms: lyden (PCM16), niveauet (RMS i dB, 0 er fuldt udslag), og om assistenten læser op lige nu.
   * Returnerer, om rammen er tale, og tærsklen.
   */
  function push(pcm, db, playing = false) {
    floor = db < floor ? db : floor + FLOOR_RISE_DB;

    // Oplæsningen: hvor længe den har varet, og hvor højt ekkoet er. En bekræftet ytring tæller ikke, for det er brugeren, der taler.
    // En mulig ytring tæller med: vedvarende højt ekko er også en mulig ytring, og ellers lærte tærsklen det aldrig.
    if (playing) {
      gapFrames = 0;
      playFrames++;
      echoFeedback -= ECHO_FEEDBACK_DECAY_DB; // glemmer langsomt, så en forkert dom ikke bliver hængende
      if (!confirmed) {
        remember(echo, db, ECHO_FRAMES);
        if (echo.length >= ECHO_READY_FRAMES) echoLevel = percentile(echo, ECHO_PERCENTILE);
      }
    } else if (++gapFrames >= PLAYBACK_GAP_FRAMES) {
      playFrames = 0;
      echo = [];
    }

    if (!playing && !current && background.length < BACKGROUND_READY_FRAMES) remember(heard, db);
    // Rummets typiske niveau tæller alt med, også ytringer, der blev sendt. Et fjernsyn, der taler det meste af tiden, bliver derfor
    // en del af det, selv om dets replikker først blev hørt som tale, mens brugeren kun taler engang imellem.
    remember(room, db, ROOM_FRAMES);
    if (--roomCountdown <= 0) {
      roomLevel = room.length >= ROOM_READY_FRAMES ? percentile(room, 0.5) : -Infinity;
      roomCountdown = ROOM_EVERY_FRAMES;
    }

    // I en (mulig) ytring gælder tærsklen fra, da den begyndte, så en lang ytring ikke selv kan hæve tærsklen og slutte for tidligt.
    const limit = current ? current.threshold : threshold(playing);
    const loud = db > limit;
    loudFrames = loud ? loudFrames + 1 : 0;

    if (!current) {
      preRoll.push({ pcm, db, playing });
      if (preRoll.length > PRE_ROLL_FRAMES) {
        // Lyd, der ikke blev til en ytring, er baggrund. Mens assistenten læser op, er det dens egen stemme, og den tæller ikke.
        const old = preRoll.shift();
        if (!old.playing) remember(background, old.db);
      }

      if (loudFrames >= (playing ? PLAYBACK_START_FRAMES : START_FRAMES)) {
        current = { frames: [], levels: [], room: [], speech: 0, peak: -Infinity, threshold: limit, quiet: 0 };
        for (const frame of preRoll.splice(0)) add(frame.pcm, frame.db, frame.db > limit, frame.playing);
        check();
      }

      return { speech: loud, threshold: limit };
    }

    add(pcm, db, loud, playing);
    current.quiet = !loud || db < current.peak - DROP_DB ? current.quiet + 1 : 0;
    check();
    return { speech: loud, threshold: limit };
  }

  function add(pcm, db, loud, playing) {
    if (confirmed) onAudio?.(pcm);
    else current.frames.push(pcm);
    const levels = current.levels;
    levels.push(db);
    if (!playing) current.room.push(db);
    if (loud) current.speech++;
    if (levels.length >= PEAK_FRAMES) current.peak = Math.max(current.peak, meanDb(levels.slice(-PEAK_FRAMES)));
  }

  function check() {
    if (!confirmed) {
      if (current.speech >= SPEECH_FRAMES && current.peak >= current.threshold + CLEAR_DB) {
        // Det er tale: ytringen begynder med lyden fra før.
        confirmed = true;
        const frames = current.frames;
        current.frames = [];
        onStart?.();
        for (const pcm of frames) onAudio?.(pcm);
      } else if (current.quiet >= END_FRAMES || current.levels.length >= CANDIDATE_FRAMES) {
        // Ikke tale (fx et klik eller fjernsynet): lyden er baggrund, og intet er sendt.
        const room = end().room;
        for (const db of room) remember(background, db);
        onDiscard?.();
      }

      return;
    }

    if (current.quiet >= END_FRAMES) {
      // Pausen er kommet: ytringen skal skrives ned, og pausen efter den er baggrund.
      const ended = end();
      lastPeak = ended.peak;
      for (const db of ended.room.slice(-END_FRAMES)) remember(background, db);
      onEnd?.();
    } else if (current.levels.length >= BACKGROUND_SOUND_FRAMES) {
      // 20 s uden en pause: lyden er den nye baggrund.
      const ended = end();
      background = (ended.room.length >= BACKGROUND_READY_FRAMES ? ended.room : ended.levels).slice(-BACKGROUND_FRAMES);
      const limit = percentile(background, BACKGROUND_PERCENTILE) + STRONG_DB;
      if (ended.levels.filter((db) => db > limit).length >= SPEECH_FRAMES) onEnd?.();
      else onCancel?.();
    }
  }

  function end() {
    const ended = current;
    current = null;
    confirmed = false;
    loudFrames = 0;
    return ended;
  }

  function remember(list, db, limit = BACKGROUND_FRAMES) {
    list.push(db);
    if (list.length > limit) list.shift();
  }

  return {
    push,
    reset,
    /**
     * api har sagt, at den seneste ytring, der blev sendt, var ekko af assistentens egen stemme: tærsklen under oplæsning er så over den
     * ytrings højeste niveau, og det samme ekko afbryder ikke igen.
     */
    markEcho() {
      if (lastPeak > -Infinity) echoFeedback = Math.max(echoFeedback, lastPeak - ECHO_FEEDBACK_BELOW_PEAK_DB);
    },
    /** Om en ytring er i gang (en mulig ytring tæller ikke). */
    get speaking() {
      return confirmed;
    }
  };
}

// Niveauet, en andel (0-1) af værdierne ligger under. Uden værdier: -Infinity.
function percentile(values, share) {
  if (values.length === 0) return -Infinity;
  const sorted = [...values].sort((a, b) => a - b);
  return sorted[Math.min(sorted.length - 1, Math.floor(share * sorted.length))];
}

// Gennemsnittet af nogle niveauer i dB, regnet som energi.
function meanDb(levels) {
  const energy = levels.reduce((sum, db) => sum + 10 ** (db / 10), 0) / levels.length;
  return 10 * Math.log10(energy + 1e-18);
}
