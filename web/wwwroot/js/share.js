// Del (step 20): knapper med data-share deler en fil med enhedens del-menu (Web Share API), fx et referat som Markdown. Knappen vises kun, når
// browseren kan dele filer. Filen hentes fra appen med brugerens login og deles som en fil, aldrig som et link, der kræver login.
const buttons = document.querySelectorAll('[data-share]');

function canShareFiles() {
  try {
    return typeof navigator.canShare === 'function' &&
      navigator.canShare({ files: [new File(['x'], 'test.txt', { type: 'text/plain' })] });
  } catch {
    return false;
  }
}

if (buttons.length > 0 && canShareFiles()) {
  for (const button of buttons) {
    button.hidden = false;
    button.addEventListener('click', async () => {
      button.disabled = true;
      try {
        const response = await fetch(button.dataset.shareUrl, { credentials: 'same-origin' });
        if (!response.ok) {
          throw new Error(String(response.status));
        }

        const blob = await response.blob();
        const file = new File([blob], button.dataset.shareName || 'fil', { type: blob.type || 'application/octet-stream' });
        await navigator.share({ files: [file], title: button.dataset.shareTitle || file.name });
      } catch (error) {
        if (error?.name !== 'AbortError') {
          window.location.href = button.dataset.shareUrl;
        }
      } finally {
        button.disabled = false;
      }
    });
  }
}
