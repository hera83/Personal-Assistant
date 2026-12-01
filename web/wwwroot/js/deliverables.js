// Siden Leverancer (step 16): mens en leverance står i kø eller skrives, genindlæses siden hvert 10. sekund, så status og filen kommer frem.
const list = document.querySelector('[data-deliverables]');
if (list?.dataset.working === 'true') {
  setTimeout(() => location.reload(), 10000);
}
