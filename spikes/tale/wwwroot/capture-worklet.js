// AudioWorklet: nedsampler mikrofonen til 16 kHz mono og sender rammer på 20 ms (320 samples) som Int16 sammen med niveauet (RMS).
class CaptureProcessor extends AudioWorkletProcessor {
  constructor() {
    super();
    this.ratio = sampleRate / 16000;
    this.position = 0;
    this.frame = new Int16Array(320);
    this.filled = 0;
    this.energy = 0;
  }

  process(inputs) {
    const input = inputs[0];
    if (!input || input.length === 0) return true;
    const channel = input[0];
    // Lineær nedsampling: tag et sample for hver "ratio" input-samples.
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
}

registerProcessor('capture-processor', CaptureProcessor);
