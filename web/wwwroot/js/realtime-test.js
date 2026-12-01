// Testside til realtidskanalen (kun i Development): ping og ekko gennem web til api.
const log = document.querySelector('[data-realtime-log]');
const buttons = {
  connect: document.querySelector('[data-realtime-connect]'),
  ping: document.querySelector('[data-realtime-ping]'),
  echo: document.querySelector('[data-realtime-echo]'),
  close: document.querySelector('[data-realtime-close]')
};
const sent = new Map();
let socket = null;
let counter = 0;

function write(text) {
  log.textContent += `${new Date().toLocaleTimeString('da-DK')}  ${text}\n`;
}

function setConnected(connected) {
  buttons.connect.disabled = connected;
  buttons.ping.disabled = !connected;
  buttons.echo.disabled = !connected;
  buttons.close.disabled = !connected;
}

buttons.connect.addEventListener('click', () => {
  const scheme = location.protocol === 'https:' ? 'wss' : 'ws';
  socket = new WebSocket(`${scheme}://${location.host}/Realtime/Connect`);
  socket.addEventListener('open', () => { write('Forbundet'); setConnected(true); });
  socket.addEventListener('close', (event) => { write(`Lukket (${event.code})`); setConnected(false); });
  socket.addEventListener('error', () => write('Fejl på forbindelsen'));
  socket.addEventListener('message', (event) => {
    const message = JSON.parse(event.data);
    if (message.type === 'pong' && sent.has(message.id)) {
      write(`pong ${message.id}: ${Math.round(performance.now() - sent.get(message.id))} ms`);
      sent.delete(message.id);
    } else {
      write(`${message.type}: ${JSON.stringify(message)}`);
    }
  });
});

buttons.ping.addEventListener('click', () => {
  const id = String(++counter);
  sent.set(id, performance.now());
  socket.send(JSON.stringify({ type: 'ping', id }));
});

buttons.echo.addEventListener('click', () => socket.send(JSON.stringify({ type: 'echo', text: 'Hej fra browseren' })));
buttons.close.addEventListener('click', () => socket.close(1000));
