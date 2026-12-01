// Temaet fra Indstillinger sættes, før siden tegnes, så den ikke blinker (data-theme på <html>, se site.css og js/appearance.js).
// Almindeligt script uden defer i <head>, fordi det skal køre, før <body> tegnes.
try {
  const theme = localStorage.getItem('theme');
  if (theme === 'light' || theme === 'dark') document.documentElement.dataset.theme = theme;
} catch {
  // Uden lager på enheden følger temaet enheden.
}
