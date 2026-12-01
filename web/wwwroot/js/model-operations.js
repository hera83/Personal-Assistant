// Live fremdrift for modeloperationer på siden Modeller (views/AiServers/Models.cshtml).
// Henter /AiServers/Operations/{id} hvert halvandet sekund, så længe en operation står i kø eller kører.
// Når en operation bliver færdig, genindlæses siden, så modellisten passer.
import { getJson } from './api.js';

const container = document.querySelector('[data-operations]');
const intervalMs = 1500;

function update(element, operation) {
  const bar = element.querySelector('progress');
  if (bar) {
    if (operation.percent === null || operation.percent === undefined) {
      bar.removeAttribute('value');
    } else {
      bar.value = operation.percent;
    }
  }

  const text = element.querySelector('[data-progress-text]');
  if (text) {
    text.textContent = [operation.statusText, operation.progressText].filter(Boolean).join(' · ');
  }

  const label = element.querySelector('[data-status-label]');
  if (label) {
    label.textContent = operation.statusLabel;
  }
}

async function poll() {
  try {
    const data = await getJson(container.dataset.url);
    let finished = false;
    for (const operation of data.operations) {
      const element = container.querySelector(`[data-operation-id="${operation.id}"]`);
      if (!element) {
        continue;
      }

      update(element, operation);
      if (element.dataset.active === 'true' && !operation.isActive) {
        finished = true;
      }
    }

    if (finished || !data.anyActive) {
      window.location.reload();
      return;
    }
  } catch {
    // Netværket kan være væk et øjeblik. Der prøves igen ved næste gennemløb.
  }

  window.setTimeout(poll, intervalMs);
}

if (container && container.dataset.active === 'true') {
  window.setTimeout(poll, intervalMs);
}
