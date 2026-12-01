// Mødet efter optagelsen (step 15): et klik på et tidspunkt i transskriptionen, en markering eller en note afspiller lyden derfra.
// Afspilleren henter lyden med Range (/Meetings/AudioFile/{id}), så den kan springe uden at hente hele filen først.
const player = document.querySelector('[data-player]');
if (player) {
  document.addEventListener('click', (event) => {
    const button = event.target.closest('[data-seek]');
    if (!button) return;
    const seconds = Number(button.dataset.seek);
    if (!Number.isFinite(seconds)) return;
    player.currentTime = seconds;
    player.play().catch(() => {
      // Browseren kan kræve, at brugeren selv starter afspilningen. Afspilleren står på tidspunktet.
    });
    player.scrollIntoView({ block: 'nearest' });
  });
}

// Referatet, Transskribér igen eller en leverance laves i baggrunden (step 16): siden spørger hvert 5. sekund og genindlæses, når arbejdet
// er færdigt. Afspiller lyden, venter den, til den er stoppet.
const details = document.querySelector('[data-meeting-details]');
if (details?.dataset.working === 'true') {
  const started = Date.now();
  const timer = setInterval(async () => {
    if (Date.now() - started > 60 * 60 * 1000) {
      clearInterval(timer);
      return;
    }

    try {
      const response = await fetch(`/MeetingReports/State/${details.dataset.meetingId}`, { headers: { Accept: 'application/json' } });
      if (!response.ok) return;
      const state = await response.json();
      const working = state.status === 'Pending' || state.status === 'Generating' || state.retranscription === 'Queued'
        || state.retranscription === 'Running' || state.deliverablesWorking > 0;
      if (!working && (!player || player.paused)) {
        clearInterval(timer);
        location.reload();
      }
    } catch {
      // Nettet er væk et øjeblik: der spørges igen ved næste tik.
    }
  }, 5000);
}
