// Indstillinger → AI-servere: formularerne Tilføj og Rediger. En servertype, der er bygget ind i api (fx Indbygget tale (Piper)),
// har ingen adresse og nøgle, så felterne skjules, når den er valgt. Uden JavaScript står felterne der, og en tom adresse er i orden.
const form = document.querySelector('[data-server-form]');
if (form) {
  const addressless = new Set((form.dataset.addresslessTypes || '').split(',').filter(Boolean));
  const type = form.querySelector('select[name="ServerType"]');
  const fields = form.querySelectorAll('[data-address-field]');

  const update = () => {
    const hide = addressless.has(type.value);
    for (const field of fields) field.hidden = hide;
  };

  type?.addEventListener('change', update);
  if (type) update();
}
