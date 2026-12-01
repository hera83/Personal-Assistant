// GPU-profilen (views/AiServers/Gpu.cshtml): vælges et kendt kort i navnefeltet, udfyldes VRAM, hvis feltet er tomt.
const presets = new Map([...document.querySelectorAll('#gpu-presets option')].map((option) => [option.value, option.dataset.vram]));

for (const row of document.querySelectorAll('[data-gpu-row]')) {
  const name = row.querySelector('[data-gpu-name]');
  const vram = row.querySelector('[data-gpu-vram]');
  name?.addEventListener('change', () => {
    const value = presets.get(name.value.trim());
    if (value && vram && !vram.value) {
      vram.value = value;
    }
  });
}
