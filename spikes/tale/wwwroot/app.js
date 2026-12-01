// Testside til tale-spiket (step 02, punkt 6 og 11). ?auto=1 kører et fast forløb og sender resultatet til /Browser/Result.
const $ = (id) => document.getElementById(id);
const params = new URLSearchParams(location.search);
const auto = params.get('auto') === '1';
const t0 = performance.now();
const now = () => Math.round(performance.now() - t0);
const results = { userAgent: navigator.userAgent, auto, events: [], measures: {} };

function log(type, data = {}) {
  const entry = { t: now(), type, ...data };
  results.events.push(entry);
  $('log').textContent += `${entry.t} ms  ${type} ${JSON.stringify(data)}\n`;
  $('log').scrollTop = $('log').scrollHeight;
}

function measure(name, value) {
  (results.measures[name] ??= []).push(Math.round(value));
}

let ctx, stream, worklet, socket;
let speaking = false, speechFrames = 0, silenceFrames = 0, noiseFloor = -60;
let speechStartAt = 0, speechEndAt = 0;
let playing = [], nextPlayTime = 0, playbackSampleRate = 22050, playbackActive = false, firstAudioPending = false;
let interruptAt = 0;
let frames = 0, lastFrameAt = 0, frameGaps = [];

const SPEECH_START_FRAMES = 3;   // 60 ms tale før speech_start
const SPEECH_END_FRAMES = 35;    // 700 ms stilhed før speech_end

async function start() {
  const echo = $('echo').checked;
  stream = await navigator.mediaDevices.getUserMedia({
    audio: { echoCancellation: echo, noiseSuppression: true, autoGainControl: true, channelCount: 1 }
  });
  const track = stream.getAudioTracks()[0];
  log('mic', { label: track.label, settings: track.getSettings() });
  ctx = new AudioContext();
  await ctx.audioWorklet.addModule('capture-worklet.js');
  const source = ctx.createMediaStreamSource(stream);
  worklet = new AudioWorkletNode(ctx, 'capture-processor');
  worklet.port.onmessage = (e) => onFrame(e.data);
  source.connect(worklet);
  log('audiocontext', { sampleRate: ctx.sampleRate, baseLatency: ctx.baseLatency, outputLatency: ctx.outputLatency });

  const stt = params.get('stt');
  socket = new WebSocket(`${location.protocol === 'https:' ? 'wss' : 'ws'}://${location.host}/Realtime/Connect${stt ? `?stt=${encodeURIComponent(stt)}` : ''}`);
  socket.binaryType = 'arraybuffer';
  socket.onopen = () => { log('ws_open'); ping(); };
  socket.onclose = () => log('ws_close');
  socket.onmessage = (e) => (typeof e.data === 'string' ? onMessage(JSON.parse(e.data)) : onAudio(e.data));
  $('start').disabled = true;
  $('stop').disabled = false;
  setState('lytter');
}

function ping() {
  if (socket?.readyState === WebSocket.OPEN) socket.send(JSON.stringify({ type: 'ping', t: performance.now() }));
}

function stop() {
  stopPlayback('stop');
  socket?.close();
  stream?.getTracks().forEach((t) => t.stop());
  ctx?.close();
  $('start').disabled = false;
  $('stop').disabled = true;
  setState('stoppet');
}

function setState(s) { $('state').textContent = s; }

function onFrame({ pcm, rms }) {
  const at = performance.now();
  if (lastFrameAt) frameGaps.push(at - lastFrameAt);
  lastFrameAt = at;
  frames++;
  const db = 20 * Math.log10(rms + 1e-9);
  // Støjgulvet følger de laveste niveauer langsomt.
  noiseFloor = db < noiseFloor ? db : noiseFloor + 0.02;
  const threshold = Math.max(noiseFloor + Number($('threshold').value), -50);
  const isSpeech = db > threshold;
  $('level').firstElementChild.style.width = `${Math.max(0, Math.min(100, (db + 70) * 1.5))}%`;

  if (isSpeech) { speechFrames++; silenceFrames = 0; } else { silenceFrames++; speechFrames = 0; }

  if (!speaking && speechFrames >= SPEECH_START_FRAMES) {
    speaking = true;
    speechStartAt = at;
    // Afspilningen er i gang, så længe der er planlagt lyd efter ctx.currentTime (mere pålideligt end onended).
    const remainingMs = ctx ? Math.max(0, (nextPlayTime - ctx.currentTime) * 1000) : 0;
    log('speech_start', { db: Math.round(db), noise: Math.round(noiseFloor), playbackRemainingMs: Math.round(remainingMs) });
    if (playbackActive || remainingMs > 50) interrupt();
    socket?.readyState === WebSocket.OPEN && socket.send(JSON.stringify({ type: 'speech_start' }));
  }

  if (speaking && socket?.readyState === WebSocket.OPEN) socket.send(pcm);

  if (speaking && silenceFrames >= SPEECH_END_FRAMES) {
    speaking = false;
    speechEndAt = at;
    log('speech_end', { durationMs: Math.round(at - speechStartAt) });
    firstAudioPending = true;
    socket?.readyState === WebSocket.OPEN && socket.send(JSON.stringify({ type: 'speech_end' }));
    setState('tænker');
  }
}

function interrupt() {
  interruptAt = performance.now();
  // Tid fra tale blev opdaget (første taleramme) til afspilningen er stoppet: VAD-ventetid + stop() + lydkortets latens.
  const vadDelayMs = SPEECH_START_FRAMES * 20;
  const stoppedIn = stopPlayback('interrupt');
  const outputMs = ((ctx?.baseLatency ?? 0) + (ctx?.outputLatency ?? 0)) * 1000;
  measure('playbackStopMs', stoppedIn);
  measure('speechOnsetToSilenceMs', vadDelayMs + stoppedIn + outputMs);
  log('interrupt', { playbackStoppedMs: Math.round(stoppedIn * 10) / 10, vadDelayMs, outputMs: Math.round(outputMs) });
  socket?.readyState === WebSocket.OPEN && socket.send(JSON.stringify({ type: 'interrupt' }));
}

function stopPlayback(reason) {
  const started = performance.now();
  for (const node of playing) { try { node.stop(); } catch { /* allerede stoppet */ } }
  playing = [];
  nextPlayTime = 0;
  playbackActive = false;
  firstAudioPending = false;
  if (reason !== 'stop') setState('lytter');
  return performance.now() - started;
}

function onMessage(m) {
  switch (m.type) {
    case 'pong': measure('wsRoundTripMs', performance.now() - m.t); log('pong'); break;
    case 'transcript_final': measure('sttMs', m.sttMs); log('transcript_final', { text: m.text, sttMs: Math.round(m.sttMs) }); break;
    case 'audio_start':
      playbackSampleRate = m.sampleRate;
      measure('ttsFirstSentenceMs', m.ttsMs);
      log('audio_start', { ttsMs: Math.round(m.ttsMs), serverSinceSpeechEndMs: Math.round(m.sinceSpeechEndMs) });
      break;
    case 'audio_end': log('audio_end'); break;
    case 'interrupted':
      measure('serverStopMs', m.serverStopMs);
      measure('interruptAckMs', performance.now() - interruptAt);
      log('interrupted', { serverStopMs: Math.round(m.serverStopMs), ackMs: Math.round(performance.now() - interruptAt) });
      break;
    default: log(m.type, m);
  }
}

function onAudio(buffer) {
  if (!ctx || (!firstAudioPending && !playbackActive)) return; // svar efter en afbrydelse afspilles ikke
  const pcm = new Int16Array(buffer);
  const audio = ctx.createBuffer(1, pcm.length, playbackSampleRate);
  const data = audio.getChannelData(0);
  for (let i = 0; i < pcm.length; i++) data[i] = pcm[i] / 32768;
  const node = ctx.createBufferSource();
  node.buffer = audio;
  node.connect(ctx.destination);
  const at = Math.max(ctx.currentTime + 0.02, nextPlayTime);
  node.start(at);
  nextPlayTime = at + audio.duration;
  playing.push(node);
  node.onended = () => {
    playing = playing.filter((n) => n !== node);
    if (playing.length === 0 && ctx.currentTime >= nextPlayTime - 0.01) { playbackActive = false; setState('lytter'); }
  };
  if (firstAudioPending) {
    firstAudioPending = false;
    playbackActive = true;
    const firstSoundMs = performance.now() - speechEndAt + (at - ctx.currentTime) * 1000;
    measure('speechEndToFirstSoundMs', firstSoundMs);
    log('first_sound', { sinceSpeechEndMs: Math.round(firstSoundMs) });
    setState('taler');
  }
}

async function recordMeeting(seconds = 30) {
  const source = stream ?? await navigator.mediaDevices.getUserMedia({ audio: true });
  const type = 'audio/webm;codecs=opus';
  const recorder = new MediaRecorder(source, { mimeType: type, audioBitsPerSecond: 24000 });
  const chunks = [];
  recorder.ondataavailable = (e) => e.data.size && chunks.push(e.data);
  const done = new Promise((resolve) => (recorder.onstop = resolve));
  recorder.start(1000);
  log('record_start', { mimeType: recorder.mimeType, audioBitsPerSecond: recorder.audioBitsPerSecond });
  await new Promise((r) => setTimeout(r, seconds * 1000));
  recorder.stop();
  await done;
  const blob = new Blob(chunks, { type });
  const form = new FormData();
  form.append('file', blob, 'optagelse.webm');
  const response = await fetch('/Browser/Recording', { method: 'POST', body: form });
  results.measures.recordingBytes = [blob.size];
  results.measures.recordingMbPerHour = [Math.round(blob.size / seconds * 3600 / 1e5) / 10];
  log('record_saved', { bytes: blob.size, mbPerHour: blob.size / seconds * 3600 / 1e6, status: response.status });
}

async function sendResult() {
  const gaps = frameGaps.slice(10);
  results.frames = frames;
  results.frameGapMs = gaps.length ? { mean: avg(gaps), p95: pct(gaps, 0.95), max: Math.max(...gaps) } : null;
  results.summary = Object.fromEntries(Object.entries(results.measures).map(([k, v]) => [k, { n: v.length, median: pct(v, 0.5), p90: pct(v, 0.9), max: Math.max(...v) }]));
  const response = await fetch('/Browser/Result', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(results) });
  log('result_sent', { status: response.status });
}

const avg = (a) => Math.round(a.reduce((s, x) => s + x, 0) / a.length * 10) / 10;
const pct = (a, p) => { const s = [...a].sort((x, y) => x - y); return Math.round(s[Math.min(s.length - 1, Math.ceil(p * s.length) - 1)]); };

$('start').onclick = () => start().catch((e) => log('error', { message: e.message }));
$('stop').onclick = stop;
$('record').onclick = () => recordMeeting().catch((e) => log('error', { message: e.message }));
$('send').onclick = sendResult;

if (auto) {
  (async () => {
    const seconds = Number(params.get('seconds') ?? 40);
    await start();
    setInterval(ping, 5000);
    recordMeeting(30).catch((e) => log('error', { message: e.message }));
    await new Promise((r) => setTimeout(r, seconds * 1000));
    stop();
    await sendResult();
    log('auto_done');
  })().catch((e) => log('error', { message: e.message }));
}
