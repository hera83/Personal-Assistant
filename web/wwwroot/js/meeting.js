// Mødeoptagelsen (step 15) på siden /Meetings/Live/{id}. Mikrofonen (js/microphone.js) sender al lyden i rammer på 20 ms over
// realtidskanalen (js/realtime.js) med meeting_start, meeting_pause, meeting_resume og meeting_stop (protokol 3 i api/.claude/CLAUDE.md).
// api optager, deler lyden i ytringer, skriver dem ned (meeting_segment) og svarer, når nogen siger assistentens navn (meeting_wake,
// assistant_* og lyden). Falder forbindelsen, gemmes lyden her i browseren og sendes, når forbindelsen er tilbage, så optagelsen
// fortsætter i samme fil uden hul. En ytring kan aldrig godkende en handling: kun kortet her på skærmen kan.
// Forslag til beslutninger og opgaver (step 17) kommer som meeting_suggestions (protokol 4) og vises i panelet Beslutninger og opgaver efter
// tidspunktet i optagelsen sammen med markeringerne og noterne. Bekræft, Ret og Afvis gemmes med /Meetings/ConfirmSuggestion og
// /Meetings/RejectSuggestion.
import { connectRealtime } from './realtime.js';
import { createWakeLock, openMicrophone } from './microphone.js';
import { createPlayback } from './audio-playback.js';
import { postJson } from './api.js';
import { showToast } from './toast.js';
import { microphoneError, readSetting, VOICE_KEYS, voiceSupported } from './voice.js';

const ICONS = '/lib/lucide/icons.svg';
const FRAME_MS = 20;
const FRAMES_PER_MESSAGE = 50; // 1 s lyd (32 kB) pr. besked, når den gemte lyd sendes. api tager højst 64 kB pr. besked.
const MAX_BUFFER_MS = 30 * 60 * 1000; // Samme tid, som api venter på, at forbindelsen kommer tilbage (Meetings:ReconnectMinutes).
const RESEND_FRAMES = 60_000 / FRAME_MS; // De seneste 60 s, der er sendt, kan sendes igen, hvis de forsvandt med forbindelsen (ca. 2 MB).
const SUGGESTION_LABELS = { suggested: 'Forslag', confirmed: 'Bekræftet', rejected: 'Afvist' };
const DUE_FORMAT = new Intl.DateTimeFormat('da-DK', { day: 'numeric', month: 'short', year: 'numeric' });

const root = document.querySelector('[data-meeting]');
if (root) init(root);

function init(root) {
  const meetingId = root.dataset.meetingId;
  const assistantName = root.dataset.assistantName || 'Assistenten';
  const el = (selector) => root.querySelector(selector);
  const startButton = el('[data-meeting-start]');
  const startLabel = el('[data-start-label]');
  const stopButton = el('[data-meeting-stop]');
  const pauseButton = el('[data-meeting-pause]');
  const resumeButton = el('[data-meeting-resume]');
  const stateText = el('[data-recording-state]');
  const timeText = el('[data-recording-time]');
  const indicatorTime = el('[data-indicator-time]');
  const meter = el('[data-level]');
  const bars = [...meter.children];
  const connectionText = el('[data-connection]');
  const modeText = el('[data-mode-text]');
  const transcript = el('[data-transcript]');
  const transcriptEmpty = el('[data-transcript-empty]');
  const liveBadge = el('[data-live-badge]');
  const marks = el('[data-marks]');
  const noteForm = el('[data-note-form]');
  const noteText = el('[data-note-text]');
  const noteButton = el('[data-note-add]');
  const markButtons = [...root.querySelectorAll('[data-mark]')];
  const marksEmpty = el('[data-marks-empty]');
  const suggestionTemplate = el('[data-suggestion-template]');
  const rejectedToggle = el('[data-show-rejected]');
  const rejectedLabel = el('[data-rejected-label]');
  const rejectedCount = el('[data-rejected-count]');
  const errorBox = el('[data-meeting-error]');
  const noticeBox = el('[data-meeting-notice]');
  const bannerTitle = el('[data-banner-title]');

  // phase: idle (optager ikke i denne fane), starting, recording, paused, stopping eller stopped.
  let phase = 'idle';
  let serverStatus = root.dataset.status;
  let attached = false; // api har svaret på meeting_start på den nuværende forbindelse.
  let wantPaused = false;
  let recordedMs = Number(root.dataset.durationMs) || 0;
  let queue = [];
  let queuedMs = 0;
  let bufferFull = false;
  // Lyden, der er sendt på forbindelsen, og de seneste rammer (højst 60 s). Falder forbindelsen, kan rammer være sendt uden at nå frem,
  // fordi browseren først opdager det lidt efter. Når api har taget optagelsen igen, siger meeting_status, hvor meget lyd api har, og det,
  // der mangler, sendes igen herfra før køen.
  let sentMs = 0;
  let sentFrames = [];
  let context = null;
  let microphone = null;
  let answer = null;
  let levelFrame = 0;
  let latestDb = -100;
  const wakeLock = createWakeLock();

  const ensureContext = () => {
    context ??= new AudioContext();
    if (context.state === 'suspended') context.resume().catch(() => {});
    return context;
  };
  const playback = createPlayback(ensureContext, () => setMode(`${assistantName} lytter`));

  if (matchMedia('(pointer: coarse)').matches) el('[data-mobile-warning]').hidden = false;

  const channel = connectRealtime({
    onOpen: () => {
      attached = false;
      setConnection('');
      if (phase === 'starting' || phase === 'recording' || phase === 'paused' || phase === 'stopping') {
        channel.send({ type: 'meeting_start', meetingId });
      }
      updateControls();
    },
    onMessage: handleMessage,
    onAudio: (buffer) => playback.play(buffer),
    onClose: () => {
      attached = false;
      if (phase !== 'idle' && phase !== 'stopped') {
        setConnection('Forbindelsen er væk. Lyden gemmes her i browseren og sendes, når forbindelsen er tilbage.');
      } else {
        setConnection('Forbinder …');
      }
      updateControls();
    }
  });

  if (!voiceSupported()) {
    showError('Optagelsen kræver en mikrofon og en sikker forbindelse (https). Åbn siden i en browser med mikrofon.');
  }

  startButton.addEventListener('click', start);
  pauseButton.addEventListener('click', pause);
  resumeButton.addEventListener('click', resume);
  stopButton.addEventListener('click', stop);
  for (const button of markButtons) button.addEventListener('click', () => mark(button.dataset.mark));
  noteForm.addEventListener('submit', (event) => {
    event.preventDefault();
    addNote();
  });
  for (const item of marks.querySelectorAll('[data-suggestion]')) wireSuggestion(item);
  rejectedToggle.addEventListener('click', () => {
    marks.classList.toggle('show-rejected');
    updateSuggestions();
  });
  updateSuggestions();

  // Lukker man siden under optagelsen, stopper mikrofonen. Browseren spørger først.
  window.addEventListener('beforeunload', (event) => {
    if (phase === 'recording' || phase === 'paused' || phase === 'stopping' || queue.length > 0) {
      event.preventDefault();
      event.returnValue = '';
    }
  });

  updateControls();

  async function start() {
    hideError();
    noticeBox.hidden = true;
    if (!channel.isOpen) {
      showError('Der er ingen forbindelse til serveren. Prøv igen om lidt.');
      return;
    }

    phase = 'starting';
    updateControls();
    try {
      microphone = await openMicrophone(ensureContext(), readSetting(VOICE_KEYS.device, ''), onFrame, {
        noiseSuppression: readSetting(VOICE_KEYS.meetingNoiseSuppression, 'off') === 'on'
      });
      microphone.onEnded(() => {
        if (phase === 'recording' || phase === 'paused') showError('Mikrofonen blev afbrudt. Klik på Fortsæt optagelse for at starte den igen.');
        closeMicrophone();
        phase = 'idle';
        updateControls();
      });
    } catch (error) {
      phase = 'idle';
      showError(microphoneError(error));
      updateControls();
      return;
    }

    await wakeLock.acquire();
    channel.send({ type: 'meeting_start', meetingId });
  }

  function pause() {
    if (phase !== 'recording') return;
    phase = 'paused';
    wantPaused = true;
    if (attached) {
      flush();
      channel.send({ type: 'meeting_pause' });
    }
    updateControls();
  }

  function resume() {
    if (phase !== 'paused') return;
    phase = 'recording';
    wantPaused = false;
    if (attached) channel.send({ type: 'meeting_resume' });
    updateControls();
  }

  // Stop: mikrofonen lukkes, lyden, der mangler, sendes, og api gemmer lyden og transskriptionen i mødets mappe.
  function stop() {
    if (phase !== 'recording' && phase !== 'paused') return;
    phase = 'stopping';
    closeMicrophone();
    wakeLock.release();
    if (attached) {
      flush();
      channel.send({ type: 'meeting_stop' });
    } else {
      setConnection('Venter på forbindelsen for at gemme den sidste lyd …');
    }
    updateControls();
  }

  function closeMicrophone() {
    microphone?.close();
    microphone = null;
    latestDb = -100;
    showLevel();
  }

  // En ramme fra mikrofonen: sendes med det samme, eller gemmes, til forbindelsen er tilbage.
  function onFrame({ pcm, rms }) {
    latestDb = 20 * Math.log10(rms + 1e-9);
    levelFrame ||= requestAnimationFrame(() => {
      levelFrame = 0;
      showLevel();
    });
    if (phase !== 'recording') return;

    recordedMs += FRAME_MS;
    root.dataset.recordedMs = String(recordedMs);
    showTime();
    if (attached && queue.length === 0 && channel.sendAudio(pcm)) {
      remember([pcm]);
      return;
    }

    if (queuedMs >= MAX_BUFFER_MS) {
      if (!bufferFull) {
        bufferFull = true;
        showError('Forbindelsen har været væk i 30 minutter. Lyden fra nu af gemmes ikke, før forbindelsen er tilbage.');
      }
      return;
    }

    queue.push(pcm);
    queuedMs += FRAME_MS;
  }

  // Den gemte lyd sendes i rækkefølge i beskeder på op til 1 s. Køen kortes først af til sidst, så en lang afbrydelse ikke kopieres igen og igen.
  function flush() {
    let sent = 0;
    while (sent < queue.length && channel.isOpen) {
      const frames = queue.slice(sent, sent + FRAMES_PER_MESSAGE);
      const bytes = frames.reduce((sum, x) => sum + x.byteLength, 0);
      const message = new Uint8Array(bytes);
      let offset = 0;
      for (const frame of frames) {
        message.set(new Uint8Array(frame), offset);
        offset += frame.byteLength;
      }

      if (!channel.sendAudio(message.buffer)) break;
      remember(frames);
      sent += frames.length;
      queuedMs -= frames.length * FRAME_MS;
    }

    if (sent > 0) queue = queue.slice(sent);
    if (queue.length === 0 && bufferFull) {
      bufferFull = false;
      hideError();
    }
  }

  function remember(frames) {
    sentFrames.push(...frames);
    sentMs += frames.length * FRAME_MS;
    if (sentFrames.length > RESEND_FRAMES + FRAMES_PER_MESSAGE * 10) sentFrames = sentFrames.slice(-RESEND_FRAMES);
  }

  // Det, der blev sendt, men som api ikke har, sendes igen før køen. Har api mere, end denne fane har sendt (fx fra en anden fane), er der
  // intet at sende igen, og tællingen følger api.
  function resendMissing(serverMs) {
    const missing = Math.min(Math.round((sentMs - serverMs) / FRAME_MS), sentFrames.length);
    if (missing > 0) {
      queue = [...sentFrames.slice(sentFrames.length - missing), ...queue];
      queuedMs += missing * FRAME_MS;
      sentFrames = sentFrames.slice(0, sentFrames.length - missing);
      sentMs -= missing * FRAME_MS;
    }

    sentMs = Math.max(sentMs, serverMs);
  }

  function handleMessage(message) {
    switch (message.type) {
      case 'meeting_status':
        onStatus(message);
        break;
      case 'meeting_segment':
        addSegment(message.startMs, message.text, message.speaker === 'assistant' ? assistantName : null);
        break;
      case 'meeting_wake':
        setMode(`${assistantName} svarer: »${message.question}«`);
        break;
      case 'assistant_start':
        answer = startAnswer();
        break;
      case 'assistant_delta':
        if (answer) answer.text.textContent += message.text;
        break;
      case 'assistant_done':
        if (answer && message.status !== 'complete') {
          answer.text.append(block('span', message.status === 'cancelled' ? ' (stoppet)' : ' (svaret fejlede)', 'muted'));
        }
        if (answer) closeConfirmations(answer, 'Stoppet');
        answer = null;
        if (!playback.playing) setMode(`${assistantName} lytter`);
        break;
      case 'tool_call':
        if (answer) addToolCall(answer, message);
        break;
      case 'tool_result':
        if (answer) finishToolCall(answer, message);
        break;
      case 'confirmation_request':
        askConfirmation(message);
        break;
      case 'audio_start':
        playback.start(message.sampleRate);
        setMode(`${assistantName} svarer`);
        break;
      case 'audio_end':
        playback.end();
        break;
      case 'meeting_suggestions':
        if (String(message.meetingId).toLowerCase() === meetingId.toLowerCase()) {
          for (const suggestion of message.suggestions ?? []) addSuggestion(suggestion);
        }
        break;
      case 'error':
        onError(message);
        break;
    }
  }

  function onStatus(message) {
    serverStatus = message.state;
    switch (message.state) {
      case 'recording':
      case 'paused':
        attached = true;
        if (phase === 'starting') {
          // Mødet kørte allerede (en anden fane eller efter en genindlæsning): tiden fortsætter fra serverens.
          recordedMs = Math.max(recordedMs, message.durationMs);
          phase = message.state === 'paused' ? 'paused' : 'recording';
          wantPaused = phase === 'paused';
          sentMs = message.durationMs;
          sentFrames = [];
        } else {
          // Forbindelsen er tilbage: rammer, der forsvandt med den gamle forbindelse, sendes igen.
          resendMissing(message.durationMs);
        }

        flush();
        if (phase === 'stopping') {
          channel.send({ type: 'meeting_stop' });
        } else if (wantPaused && message.state === 'recording') {
          channel.send({ type: 'meeting_pause' });
        } else if (!wantPaused && message.state === 'paused' && phase === 'recording') {
          channel.send({ type: 'meeting_resume' });
        }
        break;
      case 'stopped':
        attached = false;
        closeMicrophone();
        wakeLock.release();
        if (phase === 'stopping') {
          phase = 'stopped';
          location.assign(`/Meetings/Details/${meetingId}`);
          return;
        }

        phase = 'stopped';
        showNotice('Optagelsen er stoppet. Mødet kan ikke optages igen, men du kan se og høre det på mødets side.', true);
        break;
      case 'not_found':
        attached = false;
        closeMicrophone();
        wakeLock.release();
        phase = 'stopped';
        showError('Mødet findes ikke længere.');
        break;
      case 'taken_over':
        // En anden fane eller enhed optager nu. Lyden herfra kommer ikke med, så mikrofonen lukkes, og den gemte lyd glemmes.
        attached = false;
        closeMicrophone();
        wakeLock.release();
        queue = [];
        queuedMs = 0;
        phase = 'idle';
        showNotice('Optagelsen fortsætter i en anden fane eller på en anden enhed. Klik på Fortsæt optagelse for at optage herfra igen.');
        break;
    }

    updateControls();
  }

  function onError(message) {
    if (message.code === 'speech_unavailable') {
      showNotice(message.message);
      return;
    }

    if (message.replyTo === 'meeting_start' && answer) {
      answer.text.append(block('span', ' (svaret fejlede)', 'muted'));
    }

    showError(message.message || 'Der skete en fejl.');
  }

  function updateControls() {
    const recording = phase === 'recording' || phase === 'paused';
    startButton.hidden = recording || phase === 'stopping' || phase === 'stopped';
    startButton.disabled = phase === 'starting' || !channel.isOpen || !voiceSupported();
    startLabel.textContent = serverStatus === 'ready' ? 'Start optagelse' : 'Fortsæt optagelse';
    stopButton.hidden = !recording && phase !== 'stopping';
    stopButton.disabled = phase === 'stopping';
    pauseButton.hidden = phase !== 'recording';
    resumeButton.hidden = phase !== 'paused';
    for (const button of markButtons) button.disabled = !recording;
    noteButton.disabled = !recording;
    liveBadge.hidden = phase !== 'recording';
    root.dataset.phase = phase;
    stateText.textContent = {
      idle: serverStatus === 'ready' ? 'Ikke startet' : 'Klar til at fortsætte',
      starting: 'Starter …',
      recording: 'Optager …',
      paused: 'Pause',
      stopping: 'Gemmer …',
      stopped: 'Stoppet'
    }[phase];
    if (bannerTitle) bannerTitle.textContent = phase === 'stopped' ? 'Mødet er slut' : recording ? 'Mødet er i gang' : bannerTitle.textContent;
    showTime();
  }

  function showTime() {
    const text = timestamp(recordedMs);
    if (timeText.textContent !== text) {
      timeText.textContent = text;
      indicatorTime.textContent = text;
    }
  }

  // -60 dB og derunder er stille, -10 dB er fuldt udslag.
  function showLevel() {
    const level = phase === 'recording' ? Math.max(0, Math.min(1, (latestDb + 60) / 50)) : 0;
    const lit = Math.round(level * bars.length);
    bars.forEach((bar, index) => bar.classList.toggle('on', index < lit));
    meter.setAttribute('aria-valuenow', String(Math.round(level * 100)));
  }

  function setMode(text) {
    modeText.textContent = text;
  }

  function setConnection(text) {
    connectionText.textContent = text;
  }

  function timestamp(ms) {
    const seconds = Math.floor(Math.max(0, ms) / 1000);
    const pad = (value) => String(value).padStart(2, '0');
    return `${pad(Math.floor(seconds / 3600))}:${pad(Math.floor(seconds / 60) % 60)}:${pad(seconds % 60)}`;
  }

  function addSegment(startMs, text, speaker) {
    const item = document.createElement('li');
    item.className = speaker ? 'segment segment-assistant' : 'segment';
    item.dataset.startMs = String(startMs);
    const body = block('span', '', 'segment-text');
    if (speaker) body.append(block('strong', `${speaker}: `));
    body.append(text);
    item.append(block('span', timestamp(startMs), 'segment-time'), body);

    // Ytringerne kommer i rækkefølge, men et svar kan stå før en ytring, der blev skrevet ned bagefter.
    const after = [...transcript.children].reverse().find((x) => Number(x.dataset.startMs) <= startMs);
    if (after) after.after(item);
    else transcript.prepend(item);
    transcriptEmpty.hidden = true;
    scrollTranscript();
    return item;
  }

  function startAnswer() {
    const item = addSegment(recordedMs, '', assistantName);
    const text = item.querySelector('.segment-text');
    const activity = block('div', '', 'tool-activity');
    activity.hidden = true;
    item.append(activity);
    return { item, text, activity, calls: new Map() };
  }

  function addToolCall(current, message) {
    const line = block('p', `Bruger: ${message.displayName || message.name}`, 'meeting-tool small');
    current.activity.hidden = false;
    current.activity.append(line);
    current.calls.set(message.callId, line);
  }

  function finishToolCall(current, message) {
    const line = current.calls.get(message.callId);
    const status = message.approved === false ? 'Afvist' : message.ok ? 'OK' : 'Fejlede';
    if (line) line.textContent = line.textContent.replace(/^Bruger:/, 'Brugte:') + ` · ${status}`;
    closeConfirmation(current, message.callId, message.approved === false ? 'Afvist' : 'Godkendt');
  }

  // Bekræftelseskortet: kun her på skærmen kan en handling godkendes, aldrig med stemmen (tools.md regel 10-11).
  function askConfirmation(message) {
    const current = answer ?? startAnswer();
    const card = document.createElement('div');
    card.className = 'confirm-card';
    card.dataset.confirmId = message.callId;
    card.setAttribute('role', 'group');
    card.setAttribute('aria-label', `Godkend ${message.displayName}`);
    const title = block('div', '', 'confirm-title');
    title.innerHTML = `<svg class="icon icon-s" aria-hidden="true"><use href="${ICONS}#shield-alert"></use></svg>`;
    title.append(block('span', `${message.displayName} skal godkendes`));
    const details = document.createElement('details');
    details.className = 'confirm-details';
    details.append(block('summary', 'Vis detaljer'), block('pre', JSON.stringify(message.arguments ?? {}, null, 2)));
    const actions = block('div', '', 'actions confirm-actions');
    const approve = block('button', 'Godkend', 'btn btn-primary btn-s');
    const reject = block('button', 'Afvis', 'btn btn-secondary btn-s');
    approve.type = 'button';
    reject.type = 'button';
    actions.append(approve, reject);
    card.append(title, block('p', message.description, 'confirm-text'), details, actions);
    const respond = (approved) => {
      if (channel.send({ type: 'confirmation_response', callId: message.callId, approved })) {
        closeConfirmation(current, message.callId, approved ? 'Godkendt' : 'Afvist');
      }
    };
    approve.addEventListener('click', () => respond(true));
    reject.addEventListener('click', () => respond(false));
    current.activity.hidden = false;
    current.activity.append(card);
    setMode(`${assistantName} venter på din godkendelse`);
    scrollTranscript();
  }

  function closeConfirmation(current, callId, text) {
    const card = [...current.activity.querySelectorAll('.confirm-card')].find((x) => x.dataset.confirmId === callId);
    if (!card || card.dataset.closed) return;
    card.dataset.closed = 'true';
    card.querySelector('.confirm-actions').replaceChildren(block('span', text, 'confirm-result'));
  }

  function closeConfirmations(current, text) {
    for (const card of current.activity.querySelectorAll('.confirm-card:not([data-closed])')) closeConfirmation(current, card.dataset.confirmId, text);
  }

  async function mark(kind) {
    await save(`/Meetings/Mark/${meetingId}`, { kind, atMs: recordedMs, text: noteText.value.trim() || null });
  }

  async function addNote() {
    if (!noteText.value.trim()) {
      noteText.focus();
      return;
    }

    await save(`/Meetings/Note/${meetingId}`, { text: noteText.value.trim(), atMs: recordedMs });
  }

  async function save(url, body) {
    try {
      const response = await postJson(url, body);
      if (!response.ok || !response.data) throw new Error(String(response.status));
      noteText.value = '';
      addMark(response.data, url.includes('/Note/'));
    } catch {
      showToast('Markeringen kunne ikke gemmes. Prøv igen.', { type: 'danger' });
    }
  }

  function addMark(data, isNote) {
    const item = document.createElement('li');
    item.className = 'mark';
    item.dataset.kind = isNote ? 'note' : data.kind;
    item.dataset.atMs = String(data.atMs ?? '');
    const badge = block('span', isNote ? 'Note' : data.kindLabel, isNote ? 'badge' : `badge ${data.kind === 'task' ? 'badge-warning' : 'badge-info'}`);
    item.append(block('span', data.timestamp ?? '–', 'segment-time'), badge);
    if (data.text) item.append(block('span', data.text, 'mark-text'));
    insertByTime(item);
    updateSuggestions();
  }

  // Markeringer, noter og forslag står efter tidspunktet i optagelsen. Uden tidspunkt står de sidst, og ved samme tidspunkt efter dem, der er der.
  function insertByTime(item) {
    const at = timeOf(item);
    const next = [...marks.children].find((x) => timeOf(x) > at);
    if (next) next.before(item);
    else marks.append(item);
  }

  function timeOf(item) {
    return item.dataset.atMs ? Number(item.dataset.atMs) : Infinity;
  }

  // Et nyt forslag fra api. Et forslag, der allerede står her (fx hentet med siden), bliver, som det er, så brugerens valg ikke overskrives.
  function addSuggestion(data) {
    if ([...marks.querySelectorAll('[data-suggestion]')].some((x) => x.dataset.suggestionId === String(data.id))) return;
    const item = suggestionTemplate.content.firstElementChild.cloneNode(true);
    fillSuggestion(item, data);
    insertByTime(item);
    wireSuggestion(item);
    updateSuggestions();
  }

  // Felterne fra meeting_suggestions (sourceMs) eller fra /Meetings/ConfirmSuggestion (atMs).
  function fillSuggestion(item, data) {
    const field = (name) => item.querySelector(`[data-field="${name}"]`);
    const task = data.kind === 'task';
    const atMs = data.atMs ?? data.sourceMs?.[0] ?? null;
    item.dataset.suggestionId = String(data.id);
    item.dataset.kind = task ? 'task' : 'decision';
    item.dataset.atMs = atMs === null ? '' : String(atMs);
    item.dataset.assignee = task ? data.assignee ?? '' : '';
    item.dataset.dueDate = task ? data.dueDate ?? '' : '';
    field('time').textContent = atMs === null ? '–' : timestamp(atMs);
    field('kind').textContent = task ? 'Opgave' : 'Beslutning';
    field('kind').className = `badge ${task ? 'badge-warning' : 'badge-info'}`;
    const text = field('text');
    text.textContent = data.text;
    text.id = `suggestion-text-${item.dataset.suggestionId.replaceAll('-', '')}`;
    for (const button of item.querySelectorAll('.suggestion-actions button')) button.setAttribute('aria-describedby', text.id);
    field('assignee').textContent = item.dataset.assignee;
    field('assignee-wrap').hidden = !item.dataset.assignee;
    field('due').textContent = item.dataset.dueDate ? dueText(item.dataset.dueDate) : '';
    field('due-wrap').hidden = !item.dataset.dueDate;
    field('meta').hidden = !item.dataset.assignee && !item.dataset.dueDate;
    setSuggestionStatus(item, ['confirmed', 'rejected'].includes(data.status) ? data.status : 'suggested');
  }

  function setSuggestionStatus(item, status) {
    item.dataset.status = status;
    const badge = item.querySelector('[data-field="status"]');
    badge.textContent = SUGGESTION_LABELS[status];
    badge.className = `badge suggestion-status${status === 'confirmed' ? ' badge-success' : ''}`;
  }

  function wireSuggestion(item) {
    const form = item.querySelector('[data-suggestion-form]');
    const input = (name) => form.querySelector(`[data-input="${name}"]`);
    item.querySelector('[data-suggestion-confirm]').addEventListener('click', () => confirmSuggestion(item, {}));
    item.querySelector('[data-suggestion-reject]').addEventListener('click', () => rejectSuggestion(item));
    item.querySelector('[data-suggestion-edit]').addEventListener('click', () => {
      input('text').value = item.querySelector('[data-field="text"]').textContent;
      input('assignee').value = item.dataset.assignee ?? '';
      input('due').value = item.dataset.dueDate ?? '';
      form.querySelector('[data-task-fields]').hidden = item.dataset.kind !== 'task';
      form.hidden = false;
      item.classList.add('editing');
      input('text').focus();
    });
    item.querySelector('[data-suggestion-cancel]').addEventListener('click', () => closeSuggestionForm(item));
    // Ret gemmer rettelsen og bekræfter forslaget.
    form.addEventListener('submit', (event) => {
      event.preventDefault();
      const body = { text: input('text').value.trim() };
      if (!body.text) {
        input('text').focus();
        return;
      }

      if (item.dataset.kind === 'task') {
        body.assignee = input('assignee').value.trim() || null;
        body.dueDate = input('due').value || null;
      }
      confirmSuggestion(item, body);
    });
  }

  function closeSuggestionForm(item) {
    item.querySelector('[data-suggestion-form]').hidden = true;
    item.classList.remove('editing');
  }

  async function confirmSuggestion(item, body) {
    const data = await sendSuggestion(item, `/Meetings/ConfirmSuggestion/${item.dataset.suggestionId}`, body);
    if (!data?.suggestion) return;
    closeSuggestionForm(item);
    fillSuggestion(item, data.suggestion);
    updateSuggestions();
  }

  async function rejectSuggestion(item) {
    if (!(await sendSuggestion(item, `/Meetings/RejectSuggestion/${item.dataset.suggestionId}`))) return;
    closeSuggestionForm(item);
    setSuggestionStatus(item, 'rejected');
    updateSuggestions();
  }

  // Svaret fra web, eller null, når det ikke kunne gemmes. Fejlen (fx at mødet er stoppet) står på forslaget.
  async function sendSuggestion(item, url, body) {
    const error = item.querySelector('[data-field="error"]');
    const buttons = [...item.querySelectorAll('button')];
    for (const button of buttons) button.disabled = true;
    try {
      const response = await postJson(url, body);
      if (!response.ok) {
        error.textContent = response.data?.error ?? 'Forslaget kunne ikke gemmes. Prøv igen.';
        error.hidden = false;
        return null;
      }

      error.hidden = true;
      return response.data ?? {};
    } catch {
      error.textContent = 'Forslaget kunne ikke gemmes. Prøv igen.';
      error.hidden = false;
      return null;
    } finally {
      for (const button of buttons) button.disabled = false;
    }
  }

  // Afviste forslag vises kun med Vis afviste forslag, og panelet siger, når der ikke er noget at vise.
  function updateSuggestions() {
    const showRejected = marks.classList.contains('show-rejected');
    const rejected = marks.querySelectorAll('[data-suggestion][data-status="rejected"]').length;
    rejectedCount.textContent = String(rejected);
    rejectedToggle.hidden = rejected === 0;
    rejectedToggle.setAttribute('aria-pressed', String(showRejected));
    rejectedLabel.textContent = showRejected ? 'Skjul afviste forslag' : 'Vis afviste forslag';
    marksEmpty.hidden = [...marks.children].some((x) => showRejected || x.dataset.status !== 'rejected');
  }

  function dueText(date) {
    const [year, month, day] = date.split('-').map(Number);
    return DUE_FORMAT.format(new Date(year, month - 1, day));
  }

  function scrollTranscript() {
    transcript.lastElementChild?.scrollIntoView({ block: 'nearest' });
  }

  function showError(text) {
    errorBox.querySelector('span').textContent = text;
    errorBox.hidden = false;
  }

  function hideError() {
    errorBox.hidden = true;
  }

  function showNotice(text, withLink = false) {
    const span = noticeBox.querySelector('span');
    span.textContent = text;
    if (withLink) {
      const link = block('a', ' Til mødet');
      link.href = `/Meetings/Details/${meetingId}`;
      span.append(link);
    }
    noticeBox.hidden = false;
  }
}

function block(tag, text, className) {
  const element = document.createElement(tag);
  if (text) element.textContent = text;
  if (className) element.className = className;
  return element;
}
