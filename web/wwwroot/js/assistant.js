// Siden Assistent: samtalen på realtidskanalen (api/.claude/CLAUDE.md, Realtidsprotokol).
// En besked sendes som user_message. Svaret kommer som assistant_start, assistant_delta og assistant_done og vises som Markdown,
// der renses (js/markdown.js). Bruger assistenten et værktøj, kommer tool_call og tool_result, og skal brugeren godkende det,
// kommer confirmation_request, som besvares med confirmation_response. Stop sender cancel, og Ny samtale starter forfra (step 45: efter at et
// vindue har spurgt, om samtalen skal gemmes eller slettes).
// Tale (step 12): mikrofonknappen starter den håndfri tilstand (voice_start). En ytring sendes som speech_start, lyd og speech_end
// (speech_cancel, hvis den var baggrundslyd), og svaret læses op (audio_start, lyd og audio_end). Taler brugeren, mens assistenten
// svarer, stopper afspilningen med det samme, og svaret stoppes med interrupt. Kun tale gør det: et klik eller et fjernsyn bliver
// aldrig til en ytring (js/speech-detection.js). Venter et kald på godkendelse, er ytringen svaret på det (ja eller nej).
// Projekter (step 18): en ny samtale fra projektsiden sender projectId med den første besked eller ytring (data-project-id).
// Oplæsning af dokumenter (step 56): beder brugeren assistenten læse et dokument op, kommer read_aloud_start, og kortet med fremdriften og
// knapperne Pause, Fortsæt og Stop står i samtalen (js/read-aloud.js). Sætningernes lyd har readId på audio_start og audio_end og spilles i
// sin egen kø. Lyden holdes tilbage, mens et svar læses op, og mens brugeren taler. Siger brugeren noget, sættes oplæsningen på pause.
// Al tekst fra serveren sættes med textContent eller renses, før den vises.
import { connectRealtime } from './realtime.js';
import { createReadAloud } from './read-aloud.js';
import { renderMarkdown } from './markdown.js';
import { hydrateCharts, renderChart } from './chart.js';
import { hydrateDiagrams, renderDiagram } from './diagram.js';
import { currentAvatarUrl, setAvatar } from './appearance.js';
import { postJson, requestToken } from './api.js';
import { createVoice, microphoneError, readSetting, voiceSupported, VOICE_KEYS, writeSetting } from './voice.js';

// Så mange filer kan vedhæftes en besked (som i api).
const MAX_ATTACHMENTS = 5;

const ICONS = '/lib/lucide/icons.svg';

// Teksterne i statusmærket. AssistantViewModelMapper har de samme for de tilstande, siden kan starte i.
const STATE_TEXT = {
  connecting: 'Forbinder …',
  loading: 'Gør klar …',
  ready: 'Klar til samtale',
  answering: 'Svarer …',
  confirming: 'Venter på din godkendelse',
  offline: 'Ingen forbindelse til serveren',
  no_model: 'Ingen sprogmodel',
  server_inactive: 'Sprogmodellen er slået fra',
  server_error: 'Sprogmodellen svarer ikke',
  listening: 'Lytter …',
  hearing: 'Hører dig …',
  transcribing: 'Skriver det, du sagde …',
  speaking: 'Taler …'
};

// Opvarmningens trin fra api (warmup_step, step 49): det, der gøres klar, skrives i statusmærket. Ordene står i bestemt form, så de passer
// efter "Indlæser": "Indlæser sprogmodellen og hukommelsen …".
const STEP_TEXT = {
  chat: 'sprogmodellen',
  embeddings: 'hukommelsen',
  speech_in: 'talegenkendelsen',
  speech_out: 'stemmen'
};
const PROMPT_STEP_TEXT = 'Gør instruktionerne klar …';
const VOICE_LOADING_TEXT = 'Gør tale klar …';

// Et trin vises først, når det har taget længere end det her: en model, der allerede er indlæst, svarer på få millisekunder, og mærket skal
// ikke skifte tekst for ingenting. Instrukserne har længere tid, for et tjek af en cache, der virker, tager 0,2-1,5 s, og først derover er
// det rigtigt arbejde (step 51). Trin, der begyndte næsten samtidig, regnes for samtidige (STEP_TOLERANCE_MS), så de står i samme tekst.
const STEP_DELAY_MS = 500;
const PROMPT_STEP_DELAY_MS = 2000;
const STEP_TOLERANCE_MS = 30;

// Teksterne i den håndfri tilstand under beskederne.
// Bjælken i skrivefeltet (step 50) har kun den korte tekst. Den lange står som en hjælpelinje under feltet, når der er noget at sige.
const VOICE_TEXT = {
  loading: ['', ''], // det, der gøres klar, står i statusmærket øverst (step 49) og ikke her
  listening: ['Lytter …', ''],
  hearing: ['Hører dig …', ''],
  transcribing: ['Skriver det, du sagde …', ''],
  answering: ['Tænker …', ''],
  speaking: ['Taler …', ''],
  confirming: ['Venter på din godkendelse', 'Sig ja eller nej, eller brug knapperne.']
};

const SPEAKER_OFF_TEXT = 'Svarene læses ikke op. Klik på højttaleren for at slå oplæsning til.';
const VOICE_PLACEHOLDER = 'Eller skriv en besked …';

// Fejl fra sprogmodellens server: assistenten kan ikke svare lige nu.
const SERVER_ERRORS = ['server_unavailable', 'server_failed', 'timeout', 'model_missing', 'server_error'];

// Fejl, der kan gå over af sig selv (step 90): det fejlede svar får knappen Prøv igen. Den sender beskeden "Prøv igen", som api forstår som den
// oprindelige opgave (step 89), så det samme virker skrevet, sagt og klikket. Ingen knap ved fx en manglende model eller en ugyldig besked.
const RETRY_ERRORS = ['server_unavailable', 'server_failed', 'timeout', 'unexpected'];
const RETRY_TEXT = 'Prøv igen';
const RETRY_STATUS_TEXT = 'Sprogmodellens server fejlede. Prøver igen';

const timeFormat = new Intl.DateTimeFormat('da-DK', { hour: '2-digit', minute: '2-digit' });
const root = document.querySelector('[data-assistant]');

if (root) {
  start(root);
}

function start(root) {
  const log = root.querySelector('[data-chat-log]');
  const welcome = root.querySelector('[data-welcome]');
  const form = root.querySelector('[data-composer]');

  // Svar, der allerede står på siden, vises som renset Markdown.
  for (const element of root.querySelectorAll('[data-markdown]')) {
    element.innerHTML = renderMarkdown(element.textContent);
  }

  // Diagrammer fra værktøjet Vis diagram, der står på siden som JSON (en genåbnet samtale), tegnes (step 96).
  hydrateCharts(root);

  // Procesdiagrammer fra værktøjet Vis procesdiagram (step 99) tegnes af Mermaid i en skjult ramme. Kan et diagram ikke tegnes, har det knappen Ret diagrammet,
  // som beder assistenten om at rette koden. Uden en sprogmodel (ingen formular) kan der intet sendes.
  hydrateDiagrams(root, { onFix: (text) => (form ? sendMessage(text, []) : false), onChange: () => scrollToEnd(false) });

  if (!form) return; // Ingen sprogmodel: siden viser kun den tomme tilstand.

  const input = form.querySelector('[data-chat-input]');
  const sendButton = form.querySelector('[data-send]');
  const stopButton = form.querySelector('[data-stop]');
  const newButton = root.querySelector('[data-new-conversation]');
  const chip = root.querySelector('[data-chat-state]');
  const cookieName = root.dataset.conversationCookie;
  const touch = window.matchMedia('(pointer: coarse)').matches;
  const attachButton = form.querySelector('[data-attach]');
  const attachInput = form.querySelector('[data-attach-input]');
  const attachmentList = form.querySelector('[data-attachments]');
  const documentUrl = root.dataset.documentUrl; // /Documents/File, som filens id sættes efter
  let attachments = []; // filer, der er vedhæftet næste besked: { id, name, path, element }
  let uploading = 0;

  let conversationId = root.dataset.conversationId || null;
  // En samtale, der er åbnet fra siden Samtaler (/Assistant/Index/{id}), huskes, så den også vises næste gang. Adressen bliver
  // /Assistant igen, så en genindlæsning efter Ny samtale ikke viser den gamle samtale.
  if (conversationId) rememberConversation(conversationId);
  if (/^\/assistant\/index\//i.test(location.pathname)) history.replaceState(null, '', '/Assistant');
  // En ny samtale, der startes fra projektsiden (/Assistant?projectId=…): projektets id sendes med beskederne, til samtalen er oprettet.
  let projectId = root.dataset.projectId || null;
  let idle = root.dataset.state === 'server_inactive' ? 'server_inactive' : 'connecting'; // tilstanden, når assistenten ikke svarer
  let answer = null; // svaret, der skrives: { id, text, element, activity, content, meta, frame, stopping, calls }
  const pending = new Set(); // kald, der venter på brugerens godkendelse

  // Tale: den håndfri tilstand, hvad den er i gang med, og svaret, der læses op.
  const voiceButton = form.querySelector('[data-voice]');
  const voiceError = form.querySelector('[data-voice-error]');
  const voicePanel = root.querySelector('[data-voice-panel]');
  const voiceText = voicePanel?.querySelector('[data-voice-text]');
  const voiceHint = form.querySelector('[data-voice-hint]');
  const speakerButton = form.querySelector('[data-speaker]');
  const textPlaceholder = input.placeholder;
  const voiceAllowed = voiceSupported() && readSetting(VOICE_KEYS.enabled, 'on') !== 'off';
  let voiceMode = false;
  let voicePhase = 'listening'; // listening, hearing eller transcribing, når assistenten ikke svarer
  let voiceNote = ''; // en besked i panelet, fx at oplæsningen ikke er sat op
  let speakerOn = readSetting(VOICE_KEYS.speaker, 'on') !== 'off';
  let voiceSpeakSent = false; // api har fået voice_start med speak: true, så stemmen er (eller bliver) indlæst
  const activeSteps = new Map(); // trin i opvarmningen, der er begyndt og ikke færdige: trinnet og hvornår det begyndte (ms), i rækkefølge
  const stepTimers = new Map(); // trinnets timer, der opdaterer mærket, når ventetiden er gået
  let stepText = ''; // den seneste tekst, så mærket ikke skifter til noget andet mellem to trin, der følger efter hinanden
  let modelStepShown = false; // et trin med en model har været vist: de næste modeller vises med det samme (ikke instrukserne)
  let speakingId = null; // det seneste svar, der må læses op
  let audioFor = null; // svaret, hvis lyd afspilles lige nu
  let audioRate = 22050;
  const ignoreDone = new Set(); // svar, der er afsluttet her, før serverens assistant_done kom ('' = et svar uden id)
  let errorTimer = 0;
  // Step 27: lytter først, når tale ind er klar (voice_status), så ytringer ikke venter bag en model, der indlæses. En ytring er åben fra
  // speech_start til speech_end. Barge er fra brugeren begynder at tale, til api har skrevet ytringen ned: oplæsningen er på pause, og
  // først en gyldig tekst stopper den, så ekko og støj ikke afbryder assistenten.
  let voiceReady = false;
  let utteranceOpen = false;
  let utterancePlayback = false; // assistentens stemme var hørbar, da ytringen begyndte
  let barge = false;
  let bargeTimer = 0;
  const BARGE_TIMEOUT_MS = 20000;
  const NO_WORDS_REASONS = ['echo', 'not_danish', 'repeats', 'credit', 'no_speech'];
  // Oplæsningen af et dokument (step 56): de binære rammer hører til svaret ('answer'), til oplæsningen ('reading') eller til en sætning,
  // kortet ikke spiller ('skip'). Startede eller fortsatte et svar oplæsningen, venter lyden, til svaret er læst op (readTurn), højst
  // READ_TURN_WAIT_MS efter svaret, hvis der ingen lyd kommer.
  let audioRoute = null;
  let readTurn = null;
  let readTurnTimer = 0;
  const READ_TURN_WAIT_MS = 8000;

  const voice = createVoice({
    onSpeechStart: speechStarted,
    onAudioFrame: (frame) => {
      if (utteranceOpen) channel.sendAudio(frame);
    },
    onSpeechEnd: speechEnded,
    onSpeechCancel: speechCancelled,
    onPlaybackEnd() {
      // Svaret er læst helt op: næste ytring afbryder ikke noget.
      if (audioFor !== null && audioFor === speakingId) speakingId = null;
      audioFor = null;
      update();
    }
  });

  const readAloud = createReadAloud({
    log,
    send: (message) => channel.send(message),
    player: voice.reading,
    ensureContext: voice.ensureContext,
    documentUrl,
    focusFallback: input
  });

  const channel = connectRealtime({
    onOpen() {
      // Modellen varmes op, så første svar ikke venter på, at den bliver indlæst. I den håndfri tilstand også tale ind og tale ud.
      idle = 'loading';
      voiceReady = false;
      resetSteps();
      if (voiceMode) {
        voiceSpeakSent = speakerOn;
        channel.send({ type: 'voice_start', speak: speakerOn });
      } else {
        channel.send({ type: 'warmup' });
      }

      update();
    },
    onClose() {
      resetSteps();
      utteranceOpen = false;
      endBarge(false);
      stopSpeaking();
      audioRoute = null;
      releaseReadTurn();
      readAloud.disconnect();
      if (answer) failAnswer({ message: 'Forbindelsen til serveren blev afbrudt.' });
      idle = 'offline';
      update();
    },
    onMessage(message) {
      handle(message);
      update();
    },
    onAudio(buffer) {
      if (audioRoute === 'reading') readAloud.audio(buffer);
      else if (audioRoute !== 'skip' && audioFor !== null) voice.playAudio(buffer);
    }
  });

  // Fejlede det sidste svar i samtalen, før siden blev åbnet, har det også knappen Prøv igen (step 90).
  if (log.lastElementChild?.matches('.msg-assistant.msg-failed')) addRetryButton(log.lastElementChild);
  if (log.childElementCount > 0) scrollToEnd(true);
  update();

  // Sender en besked fra skrivefeltet eller knappen Prøv igen (step 90). false, når den ikke kunne sendes.
  function sendMessage(text, files) {
    if (!text || answer || uploading > 0) return false;
    const speak = voiceMode && speakerOn;
    if (!channel.send({ type: 'user_message', text, conversationId, projectId: newProjectId(), attachmentIds: files.map((x) => x.id), speak })) return false;
    removeRetryButtons();
    welcome.hidden = true;
    appendUserMessage(text, files);
    answer = createAnswer();
    update();
    scrollToEnd(true);
    return true;
  }

  form.addEventListener('submit', (event) => {
    event.preventDefault();
    const files = attachments.filter((x) => x.id);
    if (!sendMessage(input.value.trim(), files)) return;
    clearAttachments();
    input.value = '';
    update();
  });

  // Knappen Prøv igen under et svar, der fejlede (step 90): sender "Prøv igen", som api forstår som den oprindelige opgave (step 89).
  log.addEventListener('click', (event) => {
    const button = event.target.closest('[data-retry]');
    if (!button || !log.contains(button)) return;
    // Knappen forsvinder med beskeden, så fokus flyttes til skrivefeltet i stedet for at forsvinde.
    if (sendMessage(RETRY_TEXT, []) && !touch) input.focus();
  });

  // Enter sender, Shift+Enter giver en ny linje. På touch-skærme giver Enter en ny linje, og knappen sender.
  input.addEventListener('keydown', (event) => {
    if (event.key === 'Enter' && !event.shiftKey && !event.isComposing && !touch) {
      event.preventDefault();
      form.requestSubmit();
    }
  });
  input.addEventListener('input', update);

  // Vedhæft fil: filen uploades med det samme til Dokumenthotel/Vedhæftninger og sendes med næste besked.
  attachButton?.addEventListener('click', () => attachInput.click());
  attachInput?.addEventListener('change', async () => {
    const files = [...attachInput.files];
    attachInput.value = '';
    for (const file of files) await attach(file);
  });

  stopButton.addEventListener('click', () => {
    stopSpeaking();
    speakingId = null;
    if (answer && channel.send({ type: 'cancel' })) {
      answer.stopping = true;
      update();
    }
  });

  // Den håndfri tilstand: mikrofonknappen starter og stopper den, og højttaleren slår oplæsningen fra og til (huskes på enheden). Skrivefeltet
  // kan bruges hele tiden, også mens mikrofonen er tændt.
  voiceButton?.addEventListener('click', () => (voiceMode ? stopVoice() : startVoice()));
  speakerButton?.addEventListener('click', () => {
    speakerOn = !speakerOn;
    writeSetting(VOICE_KEYS.speaker, speakerOn ? 'on' : 'off');
    if (!speakerOn) stopSpeaking();
    prepareSpeaker();
    update();
  });

  // Ny samtale (step 45): har samtalen beskeder, og gemmes historikken, spørger et vindue, om samtalen skal gemmes eller slettes. Gem starter
  // bare en ny samtale, for samtalen ligger allerede i historikken. Slet fjerner den først i api. Uden historik er samtalen midlertidig, og
  // en ny samtale starter med det samme.
  const newDialog = root.querySelector('[data-new-dialog]');
  const newDialogError = newDialog?.querySelector('[data-new-dialog-error]');
  const saveHistory = root.dataset.saveHistory !== 'false';
  const discardUrl = root.dataset.discardUrl;

  newButton?.addEventListener('click', () => {
    if (answer) return;
    if (conversationId && saveHistory && newDialog?.showModal) {
      newDialogError.hidden = true;
      newDialog.showModal();
    } else {
      startNewConversation();
    }
  });

  newDialog?.querySelector('[data-new-save]').addEventListener('click', () => {
    newDialog.close();
    startNewConversation();
  });

  newDialog?.querySelector('[data-new-cancel]').addEventListener('click', () => newDialog.close());

  // Et klik på det mørke felt uden for vinduet er Annuller. Escape lukker vinduet af sig selv.
  newDialog?.addEventListener('click', (event) => {
    if (event.target === newDialog) newDialog.close();
  });

  newDialog?.querySelector('[data-new-delete]').addEventListener('click', async (event) => {
    const button = event.currentTarget;
    const id = conversationId;
    if (!id || button.disabled) return;
    button.disabled = true;
    button.setAttribute('aria-busy', 'true');
    newDialogError.hidden = true;
    try {
      const result = await postJson(`${discardUrl}/${encodeURIComponent(id)}`);
      if (!result.ok || !result.data?.ok) throw new Error(result.data?.error ?? 'Samtalen kunne ikke slettes. Prøv igen om lidt.');
      newDialog.close();
      startNewConversation();
    } catch (error) {
      newDialogError.textContent = error.message || 'Samtalen kunne ikke slettes. Prøv igen om lidt.';
      newDialogError.hidden = false;
    } finally {
      button.disabled = false;
      button.removeAttribute('aria-busy');
    }
  });

  function startNewConversation() {
    conversationId = null;
    forgetConversation();
    leaveProject();
    // En oplæsning stoppes, og kortet forsvinder med samtalen (step 56).
    readAloud.stop();
    releaseReadTurn();
    log.replaceChildren();
    welcome.hidden = false;
    update();
    window.scrollTo({ top: 0 });
    input.focus();
  }

  for (const card of root.querySelectorAll('[data-prompt]')) {
    card.addEventListener('click', () => {
      input.value = card.dataset.prompt;
      update();
      input.focus();
      input.setSelectionRange(input.value.length, input.value.length);
    });
  }

  function handle(message) {
    switch (message.type) {
      case 'status':
        idle = message.state in STATE_TEXT ? message.state : 'ready';
        resetSteps();
        break;
      case 'assistant_start':
        if (!answer) return;
        answer.id = message.messageId;
        speakingId = message.messageId;
        conversationId = message.conversationId;
        rememberConversation(conversationId);
        // Den nye samtale hører nu til projektet. Adressen bliver /Assistant, så en genindlæsning viser samtalen og ikke en ny.
        if (projectId && message.newConversation) {
          projectId = null;
          if (location.search) history.replaceState(null, '', '/Assistant');
        }
        // Samtalens projekt (protokol 9, step 67).
        if ('projectId' in message) showProject(message.projectId, message.projectName);
        addTime(answer.meta, new Date(message.createdAt));
        if (message.droppedMessages > 0) {
          addText(answer.meta, 'Ældre beskeder er ikke med i svaret, fordi samtalen er lang.');
        }
        break;
      case 'conversation_project':
        // Samtalen er kommet i et projekt (eller ud af det) under svaret, fx fordi assistenten åbnede projektet (step 67).
        if (message.conversationId === conversationId) showProject(message.projectId, message.projectName);
        break;
      case 'assistant_delta':
        if (answer && message.messageId === answer.id) {
          answer.retry = null;
          answer.text += message.text;
          scheduleRender();
        }
        break;
      case 'assistant_retry':
        // Sprogmodellens server fejlede, før svaret havde vist noget, og api prøver igen (protokol 10, step 87). Svaret fortsætter med samme id.
        if (answer && message.messageId === answer.id) {
          answer.retry = retryStatus(message);
          setStatus(answer, answer.retry);
        }
        break;
      case 'sources':
        if (answer && message.messageId === answer.id) showSources(answer.sources, message.sources);
        break;
      case 'tool_call':
        if (answer && message.messageId === answer.id) {
          answer.retry = null;
          startToolCall(answer, message);
        }
        break;
      case 'confirmation_request':
        if (answer && message.messageId === answer.id) askConfirmation(answer, message);
        break;
      case 'tool_result':
        if (answer && message.messageId === answer.id) {
          finishToolCall(answer, message);
          showChart(answer, message);
          showDiagram(answer, message);
        }
        break;
      case 'assistant_done':
        waitForReadTurn(message.messageId);
        if (ignoreDone.delete(message.messageId ?? '')) break;
        if (message.status === 'complete') idle = 'ready';
        finishAnswer(message.status);
        break;
      case 'warmup_step':
        warmupStep(message);
        break;
      case 'voice_status':
        voiceStatus(message);
        break;
      case 'transcript_final':
        transcript(message);
        break;
      case 'read_aloud_start':
        readAloud.start(message);
        holdReadTurn();
        scrollToEnd(false);
        break;
      case 'read_aloud_progress':
        if (readAloud.progress(message)) holdReadTurn();
        break;
      case 'read_aloud_end':
        readAloud.end(message);
        if (audioRoute === 'reading' || audioRoute === 'skip') audioRoute = null;
        break;
      case 'audio_start':
        // En sætning fra oplæsningen af et dokument (step 56) har readId. Den spilles i oplæsningens egen kø, også når højttaleren er slået fra.
        if (message.readId) {
          audioRoute = readAloud.audioStart(message) ? 'reading' : 'skip';
          break;
        }

        audioRoute = 'answer';
        // Svaret læses op, når den håndfri tilstand og højttaleren er slået til, og brugeren ikke har afbrudt det.
        if (voiceMode && speakerOn && message.messageId === speakingId) {
          audioFor = message.messageId;
          audioRate = message.sampleRate;
          voice.startPlayback(message.sampleRate);

          // Brugeren taler eller venter på at blive skrevet ned: lyden gemmes, til det er afgjort, om svaret skal stoppes.
          if (barge) voice.pausePlayback();
        }
        break;
      case 'audio_end':
        if (message.readId) {
          if (audioRoute === 'reading') readAloud.audioEnd(message);
          audioRoute = null;
          break;
        }

        audioRoute = null;
        if (audioFor !== null && message.messageId === audioFor) voice.endPlayback();
        else if (message.messageId === speakingId) speakingId = null; // intet blev afspillet (fx højttaleren er slået fra)
        break;
      case 'audio_error':
        voiceNote = message.message;
        if (audioFor === null && message.messageId === speakingId) speakingId = null;
        break;
      case 'error':
        handleError(message);
        break;
    }
  }

  function handleError(message) {
    endBarge(true);
    if (message.code === 'speech_unavailable') {
      stopVoice(message.message);
      return;
    }

    // Samtalen eller projektet findes ikke længere: næste besked starter en ny samtale uden projekt.
    if (message.code === 'not_found' && (message.replyTo === 'user_message' || message.replyTo === 'speech_end')) {
      conversationId = null;
      forgetConversation();
      leaveProject();
    }

    // Fejl i opvarmningen af tale (step 49): den håndfri tilstand slutter med fejlen under skrivefeltet, i stedet for at mærket bliver ved
    // med at skrive, at tale gøres klar.
    if (message.replyTo === 'voice_start') {
      resetSteps();
      stopVoice(message.message);
      return;
    }

    // Fejl i tale ind vises i panelet, og assistenten lytter videre.
    if (message.replyTo === 'speech_end') {
      voicePhase = 'listening';
      voiceNote = message.message;
      return;
    }

    if (message.replyTo === 'warmup') {
      resetSteps();
      if (SERVER_ERRORS.includes(message.code)) idle = 'server_error';
      else if (idle === 'loading') idle = 'ready';
      return;
    }

    // Kun fejl på en besked fra brugeren vises i samtalen. "busy" kan ikke ske herfra, fordi Send er slået fra under et svar.
    if (message.replyTo !== 'user_message' || message.code === 'busy') return;

    if (message.code === 'no_model' || message.code === 'server_inactive') idle = message.code;
    else if (SERVER_ERRORS.includes(message.code)) idle = 'server_error';
    if (answer) failAnswer(message);
  }

  function finishAnswer(status) {
    if (!answer) return;
    const current = answer;
    answer = null;
    closeAllConfirmations(current, 'Stoppet');
    cancelAnimationFrame(current.frame);
    current.element.classList.remove('msg-streaming');
    foldToolCalls(current);
    if (current.text) {
      current.content.innerHTML = renderMarkdown(current.text);
    } else {
      current.content.textContent = status === 'cancelled' ? 'Stoppet, før svaret begyndte.' : 'Intet svar.';
      current.content.className = 'msg-note';
    }

    if (status === 'cancelled') addStatus(current.meta, 'Stoppet');
    if (status === 'failed') {
      current.element.classList.add('msg-failed');
      addStatus(current.meta, 'Svaret fejlede');
    }

    if (!touch) input.focus();
  }

  // Svaret fejlede: det, der nåede at komme, bliver stående, og fejlen vises under det.
  function failAnswer(error) {
    const current = answer;
    answer = null;
    closeAllConfirmations(current, 'Stoppet');
    cancelAnimationFrame(current.frame);
    current.element.classList.remove('msg-streaming');
    foldToolCalls(current);
    current.element.classList.add('msg-failed');
    if (current.text) {
      current.content.innerHTML = renderMarkdown(current.text);
    } else {
      current.content.replaceChildren();
      if (current.calls.size === 0) current.element.classList.add('msg-error');
    }

    const text = document.createElement('p');
    text.className = 'msg-error-text';
    text.textContent = error.message;
    if (error.detail) {
      const detail = document.createElement('span');
      detail.className = 'msg-detail';
      detail.textContent = error.detail;
      text.append(detail);
    }

    current.content.append(text);
    if (RETRY_ERRORS.includes(error.code)) addRetryButton(current.element);
    scrollToEnd(false);
  }

  // Knappen Prøv igen (step 90) nederst i et svar, der fejlede, fordi sprogmodellens server ikke svarede. Der er højst én, og den forsvinder,
  // når en ny besked sendes, skrevet, sagt eller med knappen.
  function addRetryButton(element) {
    const bubble = element.querySelector('.msg-bubble');
    if (!bubble || bubble.querySelector('[data-retry]')) return;
    const actions = document.createElement('div');
    actions.className = 'msg-actions';
    actions.dataset.retryActions = '';
    actions.innerHTML =
      `<button type="button" class="btn btn-secondary btn-s" data-retry><svg class="icon icon-s" aria-hidden="true"><use href="${ICONS}#rotate-ccw"></use></svg>${RETRY_TEXT}</button>`;
    bubble.append(actions);
  }

  function removeRetryButtons() {
    for (const element of log.querySelectorAll('[data-retry-actions]')) element.remove();
  }

  // "Sprogmodellens server fejlede. Prøver igen (1 af 2) …" (assistant_retry, step 87): i svaret under prikkerne og i statusmærket.
  function retryStatus(message) {
    const attempt = Number(message.attempt) || 1;
    const max = Math.max(attempt, Number(message.maxAttempts) || attempt);
    return `${RETRY_STATUS_TEXT} (${attempt} af ${max}) …`;
  }

  // Prikker og status (step 41): fra svaret begynder, til teksten kommer, hopper tre prikker (.typing i .thinking). Bruger assistenten et værktøj,
  // står der under dem kort, hvad den bruger: "Bruger Dexcom MCP" (MCP-serverens navn) eller "Bruger Lommeregner". Teksten står, til næste kald
  // eller svaret kommer. Selve kortene er skjult, mens svaret arbejder, og foldes sammen til "Brugte …", når det er færdigt (foldToolCalls).
  function setStatus(current, text) {
    const target = current.content.querySelector('.thinking-text');
    if (target) target.textContent = text;
  }

  // Det, kaldet kaldes i status og i sammenfatningen: den eksterne servers navn, ellers værktøjets visningsnavn.
  function callLabel(message) {
    return message.source || message.displayName;
  }

  // "Brugte Dexcom MCP, Lommeregner": de forskellige navne i den rækkefølge, de blev brugt, højst fem og så "og N til" (som ToolSummary i web).
  const SUMMARY_MAX = 5;

  function toolSummary(labels) {
    const distinct = [...new Set(labels)];
    const shown = distinct.slice(0, SUMMARY_MAX).join(', ');
    return distinct.length > SUMMARY_MAX ? `Brugte ${shown} og ${distinct.length - SUMMARY_MAX} til` : `Brugte ${shown}`;
  }

  // Svaret er færdigt, stoppet eller fejlet: kortene foldes sammen under "Brugte …", som kan foldes ud til input og resultat.
  function foldToolCalls(current) {
    if (current.calls.size === 0) return;
    current.group.querySelector('.tool-group-text').textContent = toolSummary([...current.calls.values()].map((x) => x.label));
    current.group.hidden = false;
    current.group.open = false;
  }

  // Et værktøjskald: "Bruger: Lommeregner" med input, der kan foldes ud, til resultatet kommer.
  function startToolCall(current, message) {
    setStatus(current, `Bruger ${callLabel(message)}`);
    current.group.hidden = false;
    const element = document.createElement('details');
    element.className = 'tool-call tool-running';
    element.dataset.callId = message.callId;
    element.innerHTML =
      `<summary><svg class="icon icon-s" aria-hidden="true"><use href="${ICONS}#wrench"></use></svg>` +
      '<span class="tool-call-name"></span><span class="tool-call-status"><span class="spinner" aria-hidden="true"></span>Kører …</span></summary>' +
      '<div class="tool-call-body"><div class="tool-call-label">Input</div><pre></pre></div>';
    element.querySelector('.tool-call-name').textContent = `Bruger: ${message.displayName}`;
    element.querySelector('pre').textContent = pretty(message.arguments);
    current.activity.append(element);
    current.calls.set(message.callId, { element, displayName: message.displayName, label: callLabel(message) });
    scrollToEnd(false);
  }

  function finishToolCall(current, message) {
    const call = current.calls.get(message.callId);
    if (!call) return;
    const { element } = call;
    element.classList.remove('tool-running');
    element.classList.add(message.ok ? 'tool-ok' : 'tool-failed');
    element.querySelector('.tool-call-name').textContent = `Brugte: ${call.displayName}`;
    element.querySelector('.tool-call-status').textContent = message.ok ? 'OK' : message.approved === false ? 'Afvist' : 'Fejlede';
    const body = element.querySelector('.tool-call-body');
    if (message.result) {
      body.append(label('Resultat'), block('pre', prettyText(message.result)));
    }

    if (message.error) {
      body.append(label('Fejl'), block('p', message.error, 'tool-call-error'));
    }

    closeConfirmation(current, message.callId, message.approved === false ? 'Afvist' : 'Godkendt');
  }

  // Et diagram (step 96): værktøjet Vis diagram sender det, brugeren skal se, i display ved siden af resultatet, som sprogmodellen får. Kortet står
  // over teksten, så snart kaldet er færdigt, og bliver stående. Er tallene ikke til at tegne, kommer der intet, og værktøjskortet viser resultatet.
  function showChart(current, message) {
    if (!message.ok || !message.display || message.display.type !== 'chart') return;
    const card = renderChart(message.display);
    if (!card) return;
    current.charts.append(card);
    current.charts.hidden = false;
    scrollToEnd(false);
  }

  // Et procesdiagram (step 99): værktøjet Vis procesdiagram sender Mermaid-koden i display, og kortet står sammen med graferne over teksten. Mermaid
  // tegner det i en skjult ramme, og kortet vokser, når billedet kommer, så siden ruller med, hvis brugeren står nederst. Diagrammet læses aldrig op.
  function showDiagram(current, message) {
    if (!message.ok || !message.display || message.display.type !== 'diagram') return;
    const card = renderDiagram(message.display, { onFix: (text) => sendMessage(text, []), onChange: () => scrollToEnd(false) });
    if (!card) return;
    current.charts.append(card);
    current.charts.hidden = false;
    scrollToEnd(false);
  }

  // Bekræftelseskortet: hvad værktøjet vil gøre, detaljerne og Godkend og Afvis (tools.md regel 10).
  function askConfirmation(current, message) {
    const card = document.createElement('div');
    card.className = 'confirm-card';
    card.dataset.confirmId = message.callId;
    card.setAttribute('role', 'group');
    card.innerHTML =
      `<div class="confirm-title"><svg class="icon icon-s" aria-hidden="true"><use href="${ICONS}#shield-alert"></use></svg><span></span></div>` +
      '<p class="confirm-text"></p>' +
      '<details class="confirm-details"><summary>Vis detaljer</summary><pre></pre></details>' +
      '<div class="actions confirm-actions"><button type="button" class="btn btn-primary btn-s" data-approve>Godkend</button>' +
      '<button type="button" class="btn btn-secondary btn-s" data-reject>Afvis</button></div>';
    card.setAttribute('aria-label', `Godkend ${message.displayName}`);
    card.querySelector('.confirm-title span').textContent = `${message.displayName} skal godkendes`;
    card.querySelector('.confirm-text').textContent = message.description;
    card.querySelector('.confirm-details pre').textContent = pretty(message.arguments);
    const respond = (approved) => {
      if (channel.send({ type: 'confirmation_response', callId: message.callId, approved })) {
        closeConfirmation(current, message.callId, approved ? 'Godkendt' : 'Afvist');
        update();
      }
    };
    card.querySelector('[data-approve]').addEventListener('click', () => respond(true));
    card.querySelector('[data-reject]').addEventListener('click', () => respond(false));

    current.group.hidden = false;
    const call = current.calls.get(message.callId);
    if (call) call.element.after(card);
    else current.activity.append(card);
    pending.add(message.callId);
    scrollToEnd(true);
  }

  function closeConfirmation(current, callId, text) {
    const card = [...current.activity.querySelectorAll('.confirm-card')].find((x) => x.dataset.confirmId === callId);
    pending.delete(callId);
    if (!card || card.dataset.closed) return;
    card.dataset.closed = 'true';
    card.querySelector('.confirm-actions').replaceChildren(block('span', text, 'confirm-result'));
  }

  function closeAllConfirmations(current, text) {
    for (const callId of [...pending]) closeConfirmation(current, callId, text);
  }

  // Den håndfri tilstand starter: mikrofonen åbnes (browseren spørger om lov første gang), og tale og samtale varmes op.
  async function startVoice() {
    if (voiceMode || !voiceAllowed) return;
    hideVoiceError();
    try {
      await voice.start(readSetting(VOICE_KEYS.device, ''));
    } catch (error) {
      showVoiceError(microphoneError(error));
      return;
    }

    voiceMode = true;
    voiceReady = false;
    voicePhase = 'listening';
    voiceNote = '';
    voiceSpeakSent = speakerOn;
    channel.send({ type: 'voice_start', speak: speakerOn });
    update();
  }

  async function stopVoice(reason = '') {
    if (!voiceMode) return;
    voiceMode = false;
    voiceReady = false;
    utteranceOpen = false;
    endBarge(false);
    stopSpeaking();
    await voice.stop();
    channel.send({ type: 'voice_stop' });
    voiceNote = '';
    if (reason) showVoiceError(reason);
    update();
  }

  function stopSpeaking() {
    voice.stopPlayback(false);
    audioFor = null;
  }

  // Brugeren begynder at tale. Taler assistenten, sættes oplæsningen på pause med det samme i browseren. Den stoppes først (og svaret
  // på serveren), når api har skrevet ytringen ned, og den er en besked (transcript). Er den ekko eller støj, fortsætter oplæsningen, hvor
  // den slap (step 27). Venter et kald på godkendelse, er ytringen svaret på det: spørgsmålet stopper, men resten af svaret læses op.
  function speechStarted() {
    if (!voiceMode || !voiceReady) return;
    utteranceOpen = true;
    // Oplæsningen af et dokument holdes tilbage, til ytringen er afgjort (step 56).
    readAloud.hold('speech', true);

    // Var assistentens stemme hørbar, da ytringen begyndte? Så sammenligner api teksten med det, assistenten har sagt (ekko).
    utterancePlayback = voice.playing;
    if (pending.size > 0) {
      const current = audioFor;
      voice.stopPlayback(false);
      if (current !== null) voice.startPlayback(audioRate);
    } else {
      barge = true;
      voice.pausePlayback();
      clearTimeout(bargeTimer);
      bargeTimer = setTimeout(() => endBarge(true), BARGE_TIMEOUT_MS);
    }

    channel.send({ type: 'speech_start', conversationId, projectId: newProjectId(), playback: utterancePlayback });
    voicePhase = 'hearing';
    voiceNote = '';
    update();
  }

  function speechEnded() {
    if (!voiceMode || !utteranceOpen) return;
    utteranceOpen = false;
    channel.send({ type: 'speech_end', conversationId, projectId: newProjectId() });
    voicePhase = 'transcribing';
    update();
  }

  // Ytringen var baggrundslyd (fx musik uden pauser), eller den håndfri tilstand stoppede midt i den: api glemmer lyden.
  function speechCancelled() {
    if (utteranceOpen) channel.send({ type: 'speech_cancel' });
    utteranceOpen = false;
    endBarge(true);
    if (!voiceMode) return;
    voicePhase = 'listening';
    update();
  }

  // Brugerens ytring er afgjort. resume: det var ekko eller støj, så oplæsningen fortsætter, hvor den slap. Ellers sagde brugeren noget,
  // og oplæsningen stoppes (api stopper svaret, når teksten er gyldig).
  function endBarge(resume) {
    clearTimeout(bargeTimer);
    readAloud.hold('speech', false);
    if (!barge) return;
    barge = false;
    if (resume) {
      voice.resumePlayback();
    } else {
      stopSpeaking();
      speakingId = null;
    }
  }

  function stepDelay(step) {
    return step === 'prompt' ? PROMPT_STEP_DELAY_MS : STEP_DELAY_MS;
  }

  // Et trin i opvarmningen begynder eller slutter (step 49). Det vises først, når ventetiden er gået (step 51: instrukserne venter længere).
  function warmupStep(message) {
    const step = message.step;
    if (message.state === 'loading') {
      if (activeSteps.has(step)) return;
      activeSteps.set(step, performance.now());
      stepTimers.set(step, setTimeout(() => {
        stepTimers.delete(step);
        update();
      }, stepDelay(step)));
      return;
    }

    activeSteps.delete(step);
    clearTimeout(stepTimers.get(step));
    stepTimers.delete(step);
  }

  // Opvarmningen er færdig (status og voice_status), eller forbindelsen er åbnet eller lukket: trinene glemmes.
  function resetSteps() {
    for (const timer of stepTimers.values()) clearTimeout(timer);
    stepTimers.clear();
    activeSteps.clear();
    stepText = '';
    modelStepShown = false;
  }

  // Det, der gøres klar lige nu, som en tekst til statusmærket: "Indlæser sprogmodellen og hukommelsen …". Tom, når intet er vist endnu. Er først
  // en model vist, vises de næste modeller med det samme (så mærket ikke blinker mellem to trin, der følger efter hinanden), men instrukserne
  // venter altid deres tid (step 51): et tjek af en cache, der virker, skal ikke ses.
  function prepareText() {
    const now = performance.now();
    const visible = [...activeSteps]
      .filter(([step, since]) => (step !== 'prompt' && modelStepShown) || now - since >= stepDelay(step) - STEP_TOLERANCE_MS)
      .map(([step]) => step);
    const loads = visible.filter((step) => step in STEP_TEXT).map((step) => STEP_TEXT[step]);
    if (loads.length > 0) {
      modelStepShown = true;
      const list = loads.length === 1 ? loads[0] : `${loads.slice(0, -1).join(', ')} og ${loads[loads.length - 1]}`;
      stepText = `Indlæser ${list} …`;
      return stepText;
    }

    if (visible.includes('prompt')) {
      stepText = PROMPT_STEP_TEXT;
      return stepText;
    }

    // Intet trin er i gang lige nu, men en model er vist: næste trin begynder om et øjeblik, og teksten bliver stående.
    return activeSteps.size === 0 && modelStepShown ? stepText : '';
  }

  // Oplæsningen blev slået til, efter at voice_start blev sendt med speak: false: stemmen er ikke indlæst, så api får at vide, at den skal.
  // Først når den første opvarmning er færdig (voice_status): api tager kun én ad gangen.
  function prepareSpeaker() {
    if (!voiceMode || !voiceReady || !speakerOn || voiceSpeakSent) return;
    voiceSpeakSent = true;
    channel.send({ type: 'voice_start', speak: true });
  }

  // Svar på voice_start: samtalens tilstand og om tale ind og tale ud er klar.
  function voiceStatus(message) {
    const chat = message.chat?.state;
    idle = chat === 'no_model' || chat === 'server_inactive' ? chat : chat === 'failed' ? 'server_error' : 'ready';
    resetSteps();
    if (!voiceMode) return;
    const speechIn = message.speechIn?.state;
    voiceReady = true;
    prepareSpeaker();
    if (speechIn === 'no_model' || speechIn === 'server_inactive') {
      stopVoice(speechIn === 'no_model'
        ? 'Tale ind er ikke sat op. En administrator skal vælge en model til rollen Tale ind under Indstillinger → Modelroller.'
        : 'Serveren til Tale ind er slået fra. En administrator kan slå den til under Indstillinger → AI-servere.');
      return;
    }

    voiceNote = speechIn === 'failed' ? 'Tale ind svarer ikke lige nu. Prøv igen om lidt.'
      : message.speechOut?.state !== 'ready' ? 'Svarene læses ikke op, fordi rollen Tale ud ikke er klar.'
        : '';
  }

  // Det, brugeren sagde. Var det svaret på en godkendelse, lukkes kortet. Ellers bliver det en besked, og svaret begynder.
  function transcript(message) {
    // Ytringen er skrevet ned: assistenten lytter igen, også når den var svaret på en godkendelse.
    voicePhase = 'listening';
    if (message.forConfirmation) {
      if (!utteranceOpen) readAloud.hold('speech', false);
      if (answer && typeof message.confirmation === 'boolean') {
        for (const callId of [...pending]) closeConfirmation(answer, callId, message.confirmation ? 'Godkendt' : 'Afvist');
        voiceNote = '';
      } else {
        voiceNote = message.text ? `Jeg hørte "${message.text}". Sig ja eller nej, eller brug knapperne.` : '';
      }

      return;
    }

    if (!message.text) {
      // Ingen ord, eller api fandt ud af, at det var ekko eller noget, modellen fandt på: assistenten lytter videre og fortsætter oplæsningen.
      // Var det ekko, lærer taleregistreringen, hvor højt det er, så det ikke afbryder igen.
      if (utterancePlayback && NO_WORDS_REASONS.includes(message.reason)) voice.markEcho();

      // Taler brugeren allerede igen, fortsætter oplæsningen først, når den ytring også er afgjort.
      if (!utteranceOpen) endBarge(true);
      return;
    }

    // Brugeren sagde noget, mens et dokument blev læst op: oplæsningen sættes på pause, og brugeren kan bede assistenten fortsætte den.
    readAloud.pause();
    endBarge(false);
    if (answer) {
      // Det afbrudte svar er ikke meldt færdigt endnu: det afsluttes her, og serverens assistant_done ignoreres.
      ignoreDone.add(answer.id ?? '');
      finishAnswer('cancelled');
    }

    removeRetryButtons();
    welcome.hidden = true;
    appendUserMessage(message.text, [], true);
    answer = createAnswer();
    scrollToEnd(true);
  }

  function showVoiceError(text) {
    if (!voiceError) return;
    clearTimeout(errorTimer);
    voiceError.textContent = text;
    voiceError.hidden = false;
    errorTimer = setTimeout(hideVoiceError, 12000);
  }

  function hideVoiceError() {
    if (voiceError) voiceError.hidden = true;
  }

  function updateVoice(busy, blocked, open) {
    if (voiceButton) {
      voiceButton.hidden = !voiceAllowed;
      voiceButton.disabled = !voiceMode && (!open || blocked);
      voiceButton.setAttribute('aria-pressed', String(voiceMode));
      voiceButton.classList.toggle('btn-recording', voiceMode);
      const label = voiceMode ? 'Stop den håndfri samtale' : `Tal med ${root.dataset.assistantName}`;
      voiceButton.setAttribute('aria-label', label);
      voiceButton.title = label;
    }

    if (!voicePanel) return;
    voicePanel.hidden = !voiceMode;
    form.classList.toggle('composer-voice', voiceMode);
    input.placeholder = voiceMode ? VOICE_PLACEHOLDER : textPlaceholder;
    const phase = !voiceReady ? 'loading' : pending.size > 0 ? 'confirming' : barge ? voicePhase : audioFor !== null ? 'speaking' : busy ? 'answering' : voicePhase;
    voicePanel.dataset.phase = phase;
    const [title, hint] = VOICE_TEXT[phase] ?? VOICE_TEXT.listening;
    voiceText.textContent = title;
    // Er oplæsningen slået fra, står det i panelet, så det ikke ligner en fejl, at svaret ikke høres.
    const silent = !speakerOn && (phase === 'listening' || phase === 'answering') ? SPEAKER_OFF_TEXT : '';
    voiceHint.textContent = voiceNote || silent || hint;
    voiceHint.hidden = voiceHint.textContent === '';
    speakerButton.hidden = !voiceMode;
    speakerButton.setAttribute('aria-pressed', String(speakerOn));
    speakerButton.title = speakerOn ? 'Læs ikke svarene op' : 'Læs svarene op';
    speakerButton.setAttribute('aria-label', speakerButton.title);
    speakerButton.querySelector('use').setAttribute('href', `${ICONS}#${speakerOn ? 'volume-2' : 'volume-x'}`);
  }

  function update() {
    const busy = answer !== null;
    const blocked = idle === 'no_model' || idle === 'server_inactive';
    const open = channel.isOpen;
    const speaking = audioFor !== null && !barge;
    const listening = voiceMode && !busy && !speaking && idle !== 'offline' && idle !== 'connecting';
    // Det, der gøres klar, står i mærket (step 49): trinene fra api, også efter et tryk på mikrofonen, indtil talen er klar.
    const prepare = prepareText();
    const voiceLoading = voiceMode && !voiceReady && idle !== 'offline' && idle !== 'connecting';
    const preparing = !busy && pending.size === 0 && (prepare !== '' || voiceLoading);
    const state = pending.size > 0 ? 'confirming' : barge ? voicePhase : speaking ? 'speaking' : busy ? 'answering' : preparing ? 'loading' : listening ? voicePhase : idle;
    chip.dataset.state = state;
    const retrying = state === 'answering' && answer?.retry;
    chip.querySelector('[data-chat-state-text]').textContent = retrying ? answer.retry :
      preparing ? prepare || (voiceLoading ? VOICE_LOADING_TEXT : STATE_TEXT.loading) : STATE_TEXT[state] ?? STATE_TEXT.ready;
    // Prøv igen (step 90) virker kun med forbindelse og uden et svar, der kører.
    for (const button of log.querySelectorAll('[data-retry], [data-diagram-fix]')) button.disabled = busy || !open || blocked || uploading > 0;
    updateVoice(busy, blocked, open);
    input.disabled = !open || blocked;
    sendButton.hidden = busy;
    sendButton.disabled = !open || blocked || input.value.trim() === '' || uploading > 0;
    if (attachButton) attachButton.disabled = !open || blocked || attachments.length >= MAX_ATTACHMENTS;
    stopButton.hidden = !busy;
    stopButton.disabled = !busy || answer.stopping;
    if (newButton) {
      newButton.hidden = log.childElementCount === 0;
      newButton.disabled = busy;
    }

    // Oplæsningen af et dokument (step 56) holdes tilbage, mens et svar læses op, og til det svar, der startede eller fortsatte den, er læst op.
    if (readTurn !== null && speakingId !== readTurn && audioFor !== readTurn) releaseReadTurn();
    readAloud.hold('answer', audioFor !== null);
    readAloud.hold('turn', readTurn !== null);
  }

  // Et svar startede eller fortsatte oplæsningen, og svaret læses op: dokumentet venter, til svaret er læst op, så de ikke taler i munden
  // på hinanden. api sender ikke oplæsningens lyd før, men en sætning, der var på pause her, kunne ellers fortsætte med det samme.
  function holdReadTurn() {
    if (!readAloud.playing || !voiceMode || !speakerOn || !answer?.id) return;
    readTurn = answer.id;
    clearTimeout(readTurnTimer);
  }

  function releaseReadTurn() {
    readTurn = null;
    clearTimeout(readTurnTimer);
  }

  // Svaret er færdigt. Begynder dets lyd ikke inden for READ_TURN_WAIT_MS (fx fordi oplæsningen af svaret fejlede), fortsætter dokumentet.
  function waitForReadTurn(messageId) {
    if (readTurn === null || messageId !== readTurn || audioFor !== null) return;
    clearTimeout(readTurnTimer);
    readTurnTimer = setTimeout(() => {
      if (readTurn !== null && audioFor !== readTurn) {
        releaseReadTurn();
        update();
      }
    }, READ_TURN_WAIT_MS);
  }

  // Markdown vises igen højst én gang pr. skærmbillede, mens svaret streames.
  function scheduleRender() {
    if (!answer || answer.frame) return;
    const current = answer;
    current.frame = requestAnimationFrame(() => {
      current.frame = 0;
      const stick = nearBottom();
      current.content.innerHTML = renderMarkdown(current.text);
      if (stick) scrollToEnd(true);
    });
  }

  function appendUserMessage(text, files, spoken = false) {
    const { element, bubble, meta } = createMessage('user');
    bubble.classList.add('msg-text');
    bubble.textContent = text;
    if (files.length > 0) bubble.after(attachmentLinks(files));
    addTime(meta, new Date());
    if (spoken) meta.append(spokenMark());
    log.append(element);
  }

  // "Sagt" ved en besked fra tale ind, som i views/Assistant/_Message.cshtml.
  function spokenMark() {
    const mark = block('span', 'Sagt', 'msg-source');
    mark.prepend(icon('mic'));
    return mark;
  }

  // Vedhæftede filer som links til filerne under Dokumenter, som i views/Assistant/_Message.cshtml.
  function attachmentLinks(files) {
    const list = document.createElement('ul');
    list.className = 'msg-attachments';
    for (const file of files) {
      const item = document.createElement('li');
      const link = document.createElement('a');
      link.className = 'chip chip-file';
      link.href = `${documentUrl}/${encodeURIComponent(file.id)}`;
      link.title = file.path;
      link.append(icon('paperclip'), document.createTextNode(file.name));
      item.append(link);
      list.append(item);
    }

    return list;
  }

  async function attach(file) {
    if (attachments.length >= MAX_ATTACHMENTS) {
      showAttachment({ name: file.name, error: `Du kan højst vedhæfte ${MAX_ATTACHMENTS} filer til en besked.` });
      return;
    }

    const entry = showAttachment({ name: file.name, uploading: true });
    attachments.push(entry);
    uploading++;
    update();
    try {
      const body = new FormData();
      body.append('file', file);
      const response = await fetch(form.dataset.attachUrl, {
        method: 'POST',
        body,
        credentials: 'same-origin',
        headers: { Accept: 'application/json', RequestVerificationToken: requestToken() }
      });
      const data = await response.json().catch(() => null);
      if (response.ok && data?.id) {
        Object.assign(entry, { id: data.id, name: data.name, path: data.path });
        renderAttachment(entry);
        // Step 54: en fil, der er lavet til Markdown, eller som mistede noget undervejs, får en besked.
        if (data.message) window.showToast?.(data.message, { type: data.warnings?.length ? 'warning' : 'info' });
      } else {
        failAttachment(entry, data?.error ?? 'Filen kunne ikke vedhæftes.');
      }
    } catch {
      failAttachment(entry, 'Ingen forbindelse til serveren. Prøv igen.');
    } finally {
      uploading--;
      update();
    }
  }

  // En vedhæftning over tekstfeltet: navnet, "uploader …" eller fejlen, og en knap, der fjerner den.
  function showAttachment(entry) {
    entry.element = document.createElement('li');
    entry.element.className = 'chip chip-file';
    attachmentList.append(entry.element);
    attachmentList.hidden = false;
    renderAttachment(entry);
    if (entry.error) failAttachment(entry, entry.error);
    return entry;
  }

  function renderAttachment(entry) {
    const remove = document.createElement('button');
    remove.type = 'button';
    remove.className = 'chip-remove';
    remove.setAttribute('aria-label', `Fjern ${entry.name}`);
    remove.append(icon('x'));
    remove.addEventListener('click', () => {
      attachments = attachments.filter((x) => x !== entry);
      entry.element.remove();
      attachmentList.hidden = attachmentList.childElementCount === 0;
      update();
    });
    const name = document.createElement('span');
    name.textContent = entry.uploading && !entry.id ? `${entry.name} (uploader …)` : entry.name;
    entry.element.dataset.state = entry.id ? 'ready' : 'uploading';
    entry.element.replaceChildren(icon('paperclip'), name, remove);
  }

  function failAttachment(entry, message) {
    attachments = attachments.filter((x) => x !== entry);
    entry.element.dataset.state = 'failed';
    entry.element.replaceChildren(icon('circle-alert'), document.createTextNode(`${entry.name}: ${message}`));
    setTimeout(() => {
      entry.element.remove();
      attachmentList.hidden = attachmentList.childElementCount === 0;
    }, 8000);
  }

  function clearAttachments() {
    attachments = [];
    attachmentList.replaceChildren();
    attachmentList.hidden = true;
  }

  // Kilderne fra dokumenterne under svaret: nummeret, som svaret henviser til, og et link til afsnittet i filen. De er foldet sammen under
  // "Kilder (N)" (step 72), som i views/Assistant/_Message.cshtml, så chatten er enkel.
  function showSources(container, sources) {
    if (!sources?.length) return;
    const summary = document.createElement('summary');
    summary.innerHTML = `<svg class="icon icon-s" aria-hidden="true"><use href="${ICONS}#book-open"></use></svg>`;
    const title = document.createElement('span');
    title.className = 'msg-sources-title';
    title.textContent = `Kilder (${sources.length})`;
    summary.append(title);
    const list = document.createElement('ol');
    for (const source of sources) {
      const item = document.createElement('li');
      const link = document.createElement('a');
      link.href = `${documentUrl}/${encodeURIComponent(source.fileId)}?afsnit=${source.ordinal}`;
      link.title = source.excerpt;
      const number = document.createElement('span');
      number.className = 'source-number';
      number.textContent = `[${source.number}]`;
      link.append(number, document.createTextNode(` ${source.path}`));
      item.append(link);
      if (source.heading) {
        const heading = document.createElement('span');
        heading.className = 'muted';
        heading.textContent = ` · ${source.heading}`;
        item.append(heading);
      }

      list.append(item);
    }

    container.open = false;
    container.replaceChildren(summary, list);
    container.hidden = false;
  }

  // Svaret har værktøjskaldene først (skjult, til der kommer et, og foldet sammen til "Brugte …", når svaret er færdigt) og så teksten, som i
  // views/Assistant/_Message.cshtml. Før teksten kommer, står prikkerne og statussen i stedet for den (step 41).
  function createAnswer() {
    const { element, bubble, meta } = createMessage('assistant');
    element.classList.add('msg-streaming');
    bubble.innerHTML =
      `<details class="tool-group" open hidden><summary><svg class="icon icon-s" aria-hidden="true"><use href="${ICONS}#wrench"></use></svg>` +
      '<span class="tool-group-text"></span></summary><div class="tool-activity"></div></details>' +
      '<div class="msg-charts" hidden></div>' +
      '<div class="markdown"><div class="thinking" role="status"><span class="typing" role="img" aria-label="Assistenten tænker"><span></span><span></span><span></span></span>' +
      '<span class="thinking-text"></span></div></div>' +
      '<details class="msg-sources" hidden></details>';
    log.append(element);
    return {
      id: null,
      text: '',
      element,
      group: bubble.querySelector('.tool-group'),
      activity: bubble.querySelector('.tool-activity'),
      charts: bubble.querySelector('.msg-charts'),
      content: bubble.querySelector('.markdown'),
      sources: bubble.querySelector('.msg-sources'),
      meta,
      frame: 0,
      stopping: false,
      retry: null,
      calls: new Map()
    };
  }

  function createMessage(role) {
    const element = document.createElement('article');
    element.className = `msg msg-${role}`;
    element.innerHTML =
      `<span class="msg-avatar" aria-hidden="true"${role === 'user' ? '' : ' data-assistant-avatar'}><svg class="icon icon-s"><use href="${ICONS}#${role === 'user' ? 'user' : 'audio-lines'}"></use></svg></span>` +
      '<div class="msg-body"><div class="msg-bubble"></div><div class="msg-meta"></div></div>';
    if (role !== 'user') setAvatar(element.querySelector('.msg-avatar'), currentAvatarUrl());
    return { element, bubble: element.querySelector('.msg-bubble'), meta: element.querySelector('.msg-meta') };
  }

  function rememberConversation(id) {
    document.cookie = `${cookieName}=${encodeURIComponent(id)}; path=/; samesite=lax${location.protocol === 'https:' ? '; secure' : ''}`;
  }

  function forgetConversation() {
    document.cookie = `${cookieName}=; path=/; max-age=0; samesite=lax${location.protocol === 'https:' ? '; secure' : ''}`;
  }

  // Projektet sendes kun, mens samtalen er ny. Bagefter hører samtalen til projektet i api.
  function newProjectId() {
    return conversationId ? null : projectId;
  }

  // Projektet øverst (step 67): et link til projektet med navnet, eller skjult uden projekt.
  function showProject(id, name) {
    const link = root.querySelector('[data-project-link]');
    if (!link) return;
    if (!id || !name) {
      link.hidden = true;
      return;
    }
    link.href = `${root.dataset.projectUrl}/${id}`;
    link.querySelector('[data-project-name]').textContent = name;
    link.hidden = false;
  }

  // Ny samtale uden projekt: projektet skjules, og adressen bliver /Assistant.
  function leaveProject() {
    projectId = null;
    for (const element of root.querySelectorAll('[data-project]')) element.hidden = true;
    if (location.search) history.replaceState(null, '', '/Assistant');
  }
}

function addTime(meta, date) {
  const time = document.createElement('time');
  time.dateTime = date.toISOString();
  time.textContent = timeFormat.format(date);
  meta.prepend(time);
}

function addStatus(meta, text) {
  meta.append(block('span', text, 'msg-status'));
}

function addText(meta, text) {
  meta.append(block('span', text));
}

function label(text) {
  return block('div', text, 'tool-call-label');
}

function block(tag, text, className) {
  const element = document.createElement(tag);
  element.textContent = text;
  if (className) element.className = className;
  return element;
}

function pretty(value) {
  return JSON.stringify(value ?? {}, null, 2);
}

// Et resultat er JSON, men kan være afkortet. Så vises teksten, som den er.
function prettyText(text) {
  try {
    return pretty(JSON.parse(text));
  } catch {
    return text;
  }
}

function nearBottom() {
  return window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 160;
}

function scrollToEnd(force) {
  if (force || nearBottom()) window.scrollTo({ top: document.documentElement.scrollHeight });
}

// Et ikon fra lib/lucide/icons.svg som SVG-element (ingen innerHTML med tekst fra serveren).
function icon(name) {
  const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  svg.setAttribute('class', 'icon icon-s');
  svg.setAttribute('aria-hidden', 'true');
  const use = document.createElementNS('http://www.w3.org/2000/svg', 'use');
  use.setAttribute('href', `${ICONS}#${name}`);
  svg.append(use);
  return svg;
}
