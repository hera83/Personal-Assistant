// Tegner Mermaid-kode til SVG i den skjulte ramme /diagram-frame.html (step 99). Rammen er en <iframe sandbox="allow-scripts"> uden allow-same-origin og
// har sin egen CSP (SecurityHeadersMiddleware): ingen adgang til siden, cookies, lager eller netværk, så koden fra et dokument, en mail eller en webside
// ikke kan gøre andet end at blive til et billede. Siden sender { id, code, theme, themeVariables } og får { id, ok, svg } eller { id, ok: false, error } tilbage.
// Mermaid kører med securityLevel strict og uden HTML i teksterne (htmlLabels false), så det, der kommer ud, er rent SVG med SVG-tekst.
(function () {
  'use strict';

  const post = (message) => parent.postMessage(message, '*');
  let configured = '';

  // Antal tegn i fejlbeskeden til siden. Mermaids fejl kan have hele koden med.
  const MAX_ERROR = 600;

  function configure(variables) {
    const key = JSON.stringify(variables ?? {});
    if (key === configured) return;
    configured = key;
    mermaid.initialize({
      startOnLoad: false,
      securityLevel: 'strict',
      theme: 'base',
      themeVariables: variables ?? {},
      fontFamily: (variables && variables.fontFamily) || 'Arial, sans-serif',
      htmlLabels: false,
      flowchart: { htmlLabels: false, useMaxWidth: false },
      sequence: { useMaxWidth: false },
      state: { useMaxWidth: false },
      class: { htmlLabels: false, useMaxWidth: false },
      er: { useMaxWidth: false },
      gantt: { useMaxWidth: false },
      journey: { useMaxWidth: false },
      timeline: { useMaxWidth: false },
      mindmap: { useMaxWidth: false }
    });
  }

  /** Giver svg'et en bredde og højde ud fra viewBox, så <img> får sin naturlige størrelse (uden dem tegner browseren det i 300 x 150). */
  function withSize(svg) {
    const match = /<svg\b[^>]*>/i.exec(svg);
    if (!match) return svg;
    const tag = match[0];
    const box = /viewBox="\s*([-\d.eE+]+)[\s,]+([-\d.eE+]+)[\s,]+([-\d.eE+]+)[\s,]+([-\d.eE+]+)\s*"/i.exec(tag);
    if (!box) return svg;
    const width = Math.ceil(Number(box[3]));
    const height = Math.ceil(Number(box[4]));
    if (!(width > 0) || !(height > 0)) return svg;
    const sized = tag
      .replace(/\s(?:width|height)="[^"]*"/gi, '')
      .replace(/\sstyle="[^"]*max-width[^"]*"/i, '')
      .replace(/<svg\b/i, `<svg width="${width}" height="${height}"`);
    return svg.replace(tag, sized);
  }

  window.addEventListener('message', async (event) => {
    if (event.source !== parent) return;
    const { id, code, themeVariables } = event.data || {};
    if (typeof id !== 'number' || typeof code !== 'string') return;
    try {
      configure(themeVariables);
      const { svg } = await mermaid.render(`diagram-${id}`, code);
      post({ id, ok: true, svg: withSize(svg) });
    } catch (error) {
      post({ id, ok: false, error: String((error && error.message) || error).slice(0, MAX_ERROR) });
    } finally {
      // Mermaid lægger et midlertidigt element i siden, når en tegning fejler. Det fjernes, så rammen ikke vokser.
      document.querySelectorAll('[id^="ddiagram-"], [id^="diagram-"]').forEach((element) => element.remove());
    }
  });

  post({ ready: true });
})();
