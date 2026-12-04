// AR Nishon Ovchisi – synthesised sound effects (Web Audio API, no audio files).
let ctx = null;
let enabled = true;
let volume = 0.8;

export function setAudio(on, vol) { enabled = on; volume = vol; }

function ac() {
  if (!ctx) {
    const A = window.AudioContext || window.webkitAudioContext;
    if (!A) return null;
    ctx = new A();
  }
  if (ctx.state === 'suspended') ctx.resume();
  return ctx;
}

/** Must be called from a user gesture once so mobile browsers allow sound. */
export function unlockAudio() { ac(); }

function tone(f0, f1, dur, type = 'square', gain = 0.25, delay = 0) {
  const a = ac(); if (!a) return;
  const t = a.currentTime + delay;
  const o = a.createOscillator(), g = a.createGain();
  o.type = type;
  o.frequency.setValueAtTime(f0, t);
  o.frequency.exponentialRampToValueAtTime(Math.max(20, f1), t + dur);
  g.gain.setValueAtTime(0.0001, t);
  g.gain.exponentialRampToValueAtTime(gain * volume, t + 0.01);
  g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
  o.connect(g).connect(a.destination);
  o.start(t); o.stop(t + dur + 0.02);
}

function noise(dur, gain = 0.5, cutoff = 900) {
  const a = ac(); if (!a) return;
  const n = Math.floor(a.sampleRate * dur);
  const buf = a.createBuffer(1, n, a.sampleRate);
  const d = buf.getChannelData(0);
  for (let i = 0; i < n; i++) d[i] = (Math.random() * 2 - 1) * Math.pow(1 - i / n, 2);
  const src = a.createBufferSource(); src.buffer = buf;
  const f = a.createBiquadFilter(); f.type = 'lowpass'; f.frequency.value = cutoff;
  const g = a.createGain(); g.gain.value = gain * volume;
  src.connect(f).connect(g).connect(a.destination);
  src.start();
}

const SFX = {
  click: () => tone(1200, 900, 0.05, 'square', 0.12),
  shoot: () => { tone(900, 220, 0.18, 'square', 0.18); noise(0.08, 0.15, 3000); },
  hit: (p = 1) => { tone(660 * p, 990 * p, 0.16, 'triangle', 0.3); tone(990 * p, 1320 * p, 0.12, 'triangle', 0.18, 0.04); },
  creature: () => { tone(500, 900, 0.12, 'sawtooth', 0.18); tone(900, 300, 0.2, 'triangle', 0.2, 0.08); },
  explosion: () => noise(0.7, 0.9, 700),
  coin: () => { tone(988, 988, 0.07, 'square', 0.18); tone(1319, 1319, 0.12, 'square', 0.18, 0.07); },
  powerup: () => [523, 659, 784, 1047].forEach((f, i) => tone(f, f, 0.08, 'square', 0.16, i * 0.07)),
  lifelost: () => tone(440, 110, 0.5, 'sawtooth', 0.25),
  countdown: () => tone(660, 660, 0.15, 'sine', 0.3),
  go: () => tone(1320, 1320, 0.35, 'square', 0.22),
  victory: () => [523, 659, 784, 1047, 784, 1047].forEach((f, i) => tone(f, f, 0.12, 'square', 0.18, i * 0.12)),
  defeat: () => [392, 330, 262, 196].forEach((f, i) => tone(f, f, 0.2, 'sawtooth', 0.18, i * 0.2)),
  block: () => tone(220, 180, 0.1, 'square', 0.2),
  place: () => tone(300, 700, 0.15, 'sine', 0.3),
  shutter: () => noise(0.12, 0.5, 4000),
};

export function play(name, ...args) {
  if (!enabled) return;
  try { SFX[name] && SFX[name](...args); } catch (e) { /* audio is optional */ }
}
