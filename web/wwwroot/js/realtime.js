// Realtidskanalen til api gennem relayet i web (/Realtime/Connect). Protokollen står i api/.claude/CLAUDE.md under Realtidsprotokol.
// Forbindelsen genoprettes af sig selv med stigende pause (1, 2, 4 … højst 30 sekunder) og straks, når nettet kommer tilbage.
// Tekstbeskeder er JSON. Binære rammer er lyd (protokol 2): oplæsningen fra api til onAudio og mikrofonen til api med sendAudio.
// Alle tekstbeskeder sendes også som hændelsen realtime-message på window, så klokken (js/notifications.js) kan se notifikationerne (step 19).

const connections = new Set();

// Har siden allerede en forbindelse? Ellers åbner js/notifications.js sin egen.
export function hasRealtimeConnection() {
  return connections.size > 0;
}

export function connectRealtime({ onOpen, onMessage, onAudio, onClose } = {}) {
  let socket = null;
  let attempts = 0;
  let timer = 0;

  function open() {
    clearTimeout(timer);
    const scheme = location.protocol === 'https:' ? 'wss' : 'ws';
    const current = new WebSocket(`${scheme}://${location.host}/Realtime/Connect`);
    current.binaryType = 'arraybuffer';
    socket = current;

    current.addEventListener('message', (event) => {
      if (typeof event.data !== 'string') {
        onAudio?.(event.data);
        return;
      }

      let message;
      try {
        message = JSON.parse(event.data);
      } catch {
        return;
      }

      window.dispatchEvent(new CustomEvent('realtime-message', { detail: message }));

      // hello kommer fra api, når forbindelsen er helt åben (gennem relayet).
      if (message.type === 'hello') {
        attempts = 0;
        onOpen?.(message);
      } else {
        onMessage?.(message);
      }
    });

    current.addEventListener('close', () => {
      if (socket !== current) return;
      socket = null;
      onClose?.();
      timer = setTimeout(open, Math.min(30000, 1000 * 2 ** attempts++));
    });
  }

  window.addEventListener('online', () => {
    if (!socket) {
      attempts = 0;
      open();
    }
  });

  open();

  const connection = {
    get isOpen() {
      return socket?.readyState === WebSocket.OPEN;
    },
    send(message) {
      if (socket?.readyState !== WebSocket.OPEN) return false;
      socket.send(JSON.stringify(message));
      return true;
    },
    // Lyd fra mikrofonen (PCM16 i 16 kHz mono) som en binær ramme.
    sendAudio(buffer) {
      if (socket?.readyState !== WebSocket.OPEN) return false;
      socket.send(buffer);
      return true;
    }
  };
  connections.add(connection);
  return connection;
}
