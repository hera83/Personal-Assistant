// En push åbner /Notifications/Open/{id}: formularen sendes med det samme, så notifikationen markeres som læst (POST), og dens side åbnes.
const form = document.querySelector('form[data-auto-submit]');
if (form) {
  if (typeof form.requestSubmit === 'function') form.requestSubmit();
  else form.submit();
}
