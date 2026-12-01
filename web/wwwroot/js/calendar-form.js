// Ny aftale og Ret aftale (step 21): klokkeslæt og påmindelse skjules for en heldagsaftale. Uden JavaScript vises alle felter, og en
// heldagsaftale gemmes uden klokkeslæt og påmindelse.
const form = document.querySelector('[data-calendar-form]');
const allDay = form?.querySelector('[data-all-day]');

function update() {
  for (const element of form.querySelectorAll('[data-timed]')) {
    element.hidden = allDay.checked;
  }

  for (const element of form.querySelectorAll('[data-all-day-hint]')) {
    element.hidden = !allDay.checked;
  }
}

if (form && allDay) {
  allDay.addEventListener('change', update);
  update();
}
