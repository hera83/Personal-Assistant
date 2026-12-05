// Oplæsningen af et dokument i chatten (step 56, realtidsprotokol 7). api læser dokumentet op sætning for sætning med rollen Tale ud:
// read_aloud_start viser kortet med titlen, stien, fremdriften og knapperne Pause, Fortsæt og Stop. Hver sætning kommer som audio_start med
// readId og index, lyden og audio_end og spilles i sin egen kø (voice.reading fra js/voice.js), så et svar kan læses op imellem. Når en sætning
// er spillet færdig, sendes read_aloud_played, og api sender de næste (den holder sig få sætninger foran). read_aloud_progress siger, hvor
// langt oplæsningen er, og om den er på pause, og read_aloud_end, at den er færdig, stoppet eller fejlet. Knapperne sender read_aloud_control.
// Siden kan holde lyden tilbage uden at sætte oplæsningen på pause i api (hold): mens et svar læses op, og mens brugeren taler.
// Al tekst fra serveren sættes med textContent.
const ICONS = '/lib/lucide/icons.svg';

// Efter et tryk på Pause eller Fortsæt kan en fremdrift med den gamle tilstand være på vej. Den ændrer ikke kortet tilbage så længe.
const PENDING_MS = 3000;

const LABELS = {
  playing: 'Læser op',
  paused: 'På pause',
  finished: 'Læst op',
  stopped: 'Stoppet',
  error: 'Oplæsningen stoppede'
};

const DISCONNECTED = 'Oplæsningen stoppede, fordi forbindelsen til serveren blev afbrudt.';

export function createReadAloud({ log, send, player, ensureContext, documentUrl, focusFallback }) {
  let current = null; // oplæsningen: { readId, title, count, index, state, pending, pendingAt, stopping, card }
  const holds = new Set(); // det, der holder lyden tilbage lige nu ('answer', 'turn' og 'speech')
  const ended = new Set(); // oplæsninger, der er slut her: hændelser, der kommer bagefter, ignoreres

  function start(message) {
    if (current) finish('stopped');
    if (ended.has(message.readId)) return;
    ensureContext?.();
    player.stop(false);
    const card = createCard(message);
    log.append(card.element);
    current = {
      readId: message.readId,
      title: message.title || message.path || 'dokumentet',
      count: Math.max(0, message.sentences ?? 0),
      index: 0,
      state: 'playing',
      pending: null,
      pendingAt: 0,
      stopping: false,
      card
    };
    render();
    announce(`Læser ${current.title} op`);
    sync();
  }

  // Fremdriften fra api. true, når oplæsningen er fortsat (fra pause til i gang), uden at brugeren trykkede her.
  function progress(message) {
    if (!current || message.readId !== current.readId || current.stopping) return false;
    current.index = Math.max(0, message.index ?? current.index);
    current.count = Math.max(0, message.sentences ?? current.count);
    let state = message.state === 'paused' ? 'paused' : 'playing';
    if (current.pending) {
      if (state === current.pending || performance.now() - current.pendingAt > PENDING_MS) current.pending = null;
      else state = current.state;
    }

    const resumed = current.state === 'paused' && state === 'playing';
    setState(state);
    render();
    return resumed;
  }

  function end(message) {
    if (!current || message.readId !== current.readId) return;
    const reason = message.reason === 'finished' ? 'finished' : message.reason === 'error' ? 'error' : 'stopped';
    finish(reason, message.message);
  }

  // En sætnings lyd begynder. false: lyden hører ikke til oplæsningen på kortet og skal ikke spilles.
  function audioStart(message) {
    if (!current || message.readId !== current.readId || current.stopping) return false;
    player.extend(message.sampleRate);
    return true;
  }

  function audio(buffer) {
    if (current && !current.stopping) player.play(buffer);
  }

  // Sætningen er sendt: når den er spillet færdig (også efter en pause), får api besked, så den sender de næste.
  function audioEnd(message) {
    if (!current || message.readId !== current.readId || current.stopping) return;
    player.end();
    const { readId } = current;
    const index = message.index;
    player.mark(() => {
      if (current?.readId === readId && !current.stopping) send({ type: 'read_aloud_played', readId, index });
    });
  }

  // Lyden holdes tilbage, så længe noget har sat et hold. Oplæsningen i api fortsætter med de sætninger, den har sendt.
  function hold(name, on) {
    if (on) holds.add(name);
    else holds.delete(name);
    sync();
  }

  // Brugeren sagde noget, mens oplæsningen kørte: den sættes på pause, og brugeren kan bede assistenten fortsætte den.
  function pause() {
    if (current?.state === 'playing' && !current.stopping) control('pause');
  }

  // Ny samtale: oplæsningen stoppes, og kortet forsvinder med samtalen.
  function stop() {
    if (!current) return;
    send({ type: 'read_aloud_control', readId: current.readId, action: 'stop' });
    ended.add(current.readId);
    player.stop(false);
    current = null;
  }

  // Forbindelsen er afbrudt: api har stoppet oplæsningen, og kortet siger det.
  function disconnect() {
    if (current) finish('error', DISCONNECTED);
  }

  function control(action) {
    const state = action === 'pause' ? 'paused' : 'playing';
    if (!send({ type: 'read_aloud_control', readId: current.readId, action })) return;
    current.pending = state;
    current.pendingAt = performance.now();
    setState(state);
    render();
  }

  function setState(state) {
    if (current.state === state) return;
    current.state = state;
    announce(state === 'paused' ? 'Oplæsningen er sat på pause' : 'Oplæsningen fortsætter');
    sync();
  }

  function sync() {
    if (!current) return;
    if (current.state === 'playing' && holds.size === 0) player.resume();
    else player.pause();
  }

  // Oplæsningen er slut: kortet bliver stående med udfaldet, og knapperne forsvinder.
  function finish(reason, message) {
    const { card } = current;
    ended.add(current.readId);
    current.stopping = true;
    current.state = reason;
    if (reason === 'finished') current.index = current.count;
    player.stop(false);
    render();
    if (reason === 'error') {
      card.error.textContent = message || 'Oplæsningen stoppede.';
      card.error.hidden = false;
    }

    announce(reason === 'finished' ? 'Oplæsningen er færdig' : reason === 'stopped' ? 'Oplæsningen er stoppet' : card.error.textContent);
    const hadFocus = card.element.contains(document.activeElement);
    card.actions.hidden = true;
    if (hadFocus) focusFallback?.focus();
    current = null;
  }

  function onToggle(readId) {
    if (current?.readId !== readId || current.stopping) return;
    control(current.state === 'paused' ? 'resume' : 'pause');
  }

  function onStop(readId) {
    if (current?.readId !== readId || current.stopping) return;
    send({ type: 'read_aloud_control', readId, action: 'stop' });
    // Kortet siger Stoppet med det samme. read_aloud_end fra api kommer bagefter og ignoreres.
    finish('stopped');
  }

  function render() {
    const { card, state, count } = current;
    card.element.dataset.state = state;
    card.label.textContent = LABELS[state];
    card.progress.max = Math.max(1, count);
    card.progress.value = Math.min(current.index, count);
    card.count.textContent = count === 0 ? '' : state === 'finished' ? `${count} af ${count} sætninger`
      : `Sætning ${Math.min(current.index + 1, count)} af ${count}`;
    const paused = state === 'paused';
    card.toggleIcon.setAttribute('href', `${ICONS}#${paused ? 'play' : 'pause'}`);
    card.toggleText.textContent = paused ? 'Fortsæt' : 'Pause';
  }

  // Skærmlæseren får kun skift i tilstanden, ikke hver sætning. Teksten sættes lidt efter, så et nyt kort også bliver læst op.
  function announce(text) {
    const target = current?.card.status;
    if (!target) return;
    clearTimeout(target.timer);
    target.timer = setTimeout(() => {
      target.textContent = text;
    }, 50);
  }

  // "a", "a og b" og "a, b og c".
  function joinNames(names) {
    return names.length < 2 ? names.join('') : `${names.slice(0, -1).join(', ')} og ${names[names.length - 1]}`;
  }

  function createCard(message) {
    const element = document.createElement('div');
    element.className = 'read-card';
    element.dataset.readCard = '';
    element.setAttribute('role', 'group');
    element.innerHTML =
      '<div class="read-card-head">' +
      `<span class="read-card-icon" aria-hidden="true"><svg class="icon icon-s"><use href="${ICONS}#book-open"></use></svg></span>` +
      '<div class="read-card-text"><span class="read-card-label" data-read-label></span><a class="read-card-title" data-read-title></a>' +
      '<span class="read-card-path" data-read-path></span></div></div>' +
      '<p class="read-card-skip" data-read-skip hidden></p>' +
      '<progress class="progress" data-read-progress aria-label="Fremdrift i oplæsningen"></progress>' +
      '<div class="read-card-foot"><span class="read-card-count" data-read-count></span>' +
      '<div class="actions" data-read-actions>' +
      `<button type="button" class="btn btn-secondary btn-s" data-read-toggle><svg class="icon icon-s" aria-hidden="true"><use href="${ICONS}#pause"></use></svg><span>Pause</span></button>` +
      `<button type="button" class="btn btn-secondary btn-s" data-read-stop><svg class="icon icon-s" aria-hidden="true"><use href="${ICONS}#square"></use></svg><span>Stop</span></button>` +
      '</div></div>' +
      '<p class="read-card-error" data-read-error hidden></p>' +
      '<p class="sr-only" role="status" aria-live="polite" data-read-status></p>';

    const title = message.title || message.path || 'Dokument';
    element.setAttribute('aria-label', `Oplæsning af ${title}`);
    const link = element.querySelector('[data-read-title]');
    link.textContent = title;
    if (message.fileId && documentUrl) link.href = `${documentUrl}/${encodeURIComponent(message.fileId)}`;
    element.querySelector('[data-read-path]').textContent = message.path ?? '';

    // Det, der springes over (step 60), fx "Springer over: indholdsfortegnelsen og tabellerne". Navnene kommer fra api og sættes som tekst.
    const skipping = Array.isArray(message.skipping) ? message.skipping.filter(x => typeof x === 'string' && x.trim()) : [];
    if (skipping.length) {
      const skip = element.querySelector('[data-read-skip]');
      skip.textContent = `Springer over: ${joinNames(skipping)}`;
      skip.hidden = false;
    }

    const toggle = element.querySelector('[data-read-toggle]');
    const readId = message.readId;
    toggle.addEventListener('click', () => onToggle(readId));
    element.querySelector('[data-read-stop]').addEventListener('click', () => onStop(readId));

    return {
      element,
      label: element.querySelector('[data-read-label]'),
      progress: element.querySelector('[data-read-progress]'),
      count: element.querySelector('[data-read-count]'),
      actions: element.querySelector('[data-read-actions]'),
      toggleIcon: toggle.querySelector('use'),
      toggleText: toggle.querySelector('span'),
      error: element.querySelector('[data-read-error]'),
      status: element.querySelector('[data-read-status]')
    };
  }

  return {
    start,
    progress,
    end,
    audioStart,
    audio,
    audioEnd,
    hold,
    pause,
    stop,
    disconnect,
    get active() {
      return current !== null;
    },
    // Oplæsningen kører i api (ikke på pause). Lyden kan stadig være holdt tilbage her.
    get playing() {
      return current !== null && !current.stopping && current.state === 'playing';
    }
  };
}
