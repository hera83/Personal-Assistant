// AudioWorklet til tale ind (step 12, fra tale-spiket): nedsampler mikrofonen til 16 kHz mono og sender rammer på 20 ms
// (320 samples) som PCM16 sammen med niveauet (RMS), som taleregistreringen i js/speech-detection.js bruger.
// Før nedsamplingen fjerner et lavpasfilter lyd over 7 kHz (8. ordens Butterworth). Uden det foldes alt over 8 kHz, fx s-lyde, hvæs
// og fjernsynets diskant, ned i talen med fuld styrke, og tale ind hører dårligere. Et 16 kHz-signal kan kun rumme lyd op til 8 kHz.
const CUTOFF_HZ = 7000;
const SECTIONS = 4; // fire biquads giver 8. orden

class CaptureProcessor extends AudioWorkletProcessor {
  constructor() {
    super();
    this.ratio = sampleRate / 16000;
    this.position = 0;
    this.frame = new Int16Array(320);
    this.filled = 0;
    this.energy = 0;
    this.filters = butterworth(sampleRate, CUTOFF_HZ, SECTIONS);
    this.buffer = new Float32Array(128);
  }

  process(inputs) {
    const input = inputs[0];
    if (!input || input.length === 0) return true;
    const channel = this.lowpass(input[0]);

    // Lineær nedsampling: ét sample for hver "ratio" samples fra mikrofonen.
    while (this.position < channel.length) {
      const i = Math.floor(this.position);
      const t = this.position - i;
      const a = channel[i];
      const b = i + 1 < channel.length ? channel[i + 1] : a;
      const v = Math.max(-1, Math.min(1, a + (b - a) * t));
      this.frame[this.filled++] = v * 32767;
      this.energy += v * v;
      if (this.filled === this.frame.length) {
        const rms = Math.sqrt(this.energy / this.frame.length);
        this.port.postMessage({ pcm: this.frame.buffer, rms }, [this.frame.buffer]);
        this.frame = new Int16Array(320);
        this.filled = 0;
        this.energy = 0;
      }

      this.position += this.ratio;
    }

    this.position -= channel.length;
    return true;
  }

  // Lavpasfilteret: blokken gennem de fire biquads efter hinanden (Direct Form II transposed).
  lowpass(samples) {
    if (this.buffer.length !== samples.length) this.buffer = new Float32Array(samples.length);
    const out = this.buffer;
    for (let i = 0; i < samples.length; i++) {
      let x = samples[i];
      for (const f of this.filters) {
        const y = f.b0 * x + f.z1;
        f.z1 = f.b1 * x - f.a1 * y + f.z2;
        f.z2 = f.b2 * x - f.a2 * y;
        x = y;
      }

      out[i] = x;
    }

    return out;
  }
}

// Butterworth-lavpas som biquads (RBJ-formlerne) med hver sin Q, så de tilsammen er et Butterworth-filter af orden 2 × sections.
function butterworth(rate, cutoff, sections) {
  const w0 = (2 * Math.PI * Math.min(cutoff, 0.45 * rate)) / rate;
  const cos = Math.cos(w0);
  const order = sections * 2;
  return Array.from({ length: sections }, (_, k) => {
    const q = 1 / (2 * Math.sin(((2 * k + 1) * Math.PI) / (2 * order)));
    const alpha = Math.sin(w0) / (2 * q);
    const a0 = 1 + alpha;
    return { b0: (1 - cos) / 2 / a0, b1: (1 - cos) / a0, b2: (1 - cos) / 2 / a0, a1: (-2 * cos) / a0, a2: (1 - alpha) / a0, z1: 0, z2: 0 };
  });
}

registerProcessor('capture-processor', CaptureProcessor);
