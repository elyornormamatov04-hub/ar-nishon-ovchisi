using UnityEngine;

namespace ARTargetHunter
{
    /// <summary>Minimal software synthesiser producing retro-arcade sound effects as AudioClips.</summary>
    public static class SfxSynth
    {
        public enum Wave { Sine, Square, Saw, Triangle }
        const int Rate = 44100;

        static float Osc(Wave w, float phase)
        {
            float p = phase - Mathf.Floor(phase);
            return w switch
            {
                Wave.Square => p < 0.5f ? 0.6f : -0.6f,
                Wave.Saw => (p * 2f - 1f) * 0.6f,
                Wave.Triangle => 1f - 4f * Mathf.Abs(p - 0.5f),
                _ => Mathf.Sin(p * Mathf.PI * 2f)
            };
        }

        static float Envelope(float t, float duration, float attack = 0.005f)
        {
            if (t < attack) return t / attack;
            float k = (t - attack) / Mathf.Max(0.0001f, duration - attack);
            return Mathf.Clamp01(1f - k) * Mathf.Clamp01(1f - k);
        }

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip Blip(string name, float f0, float f1, float duration, float gain, Wave wave)
            => Sweep(name, f0, f1, duration, gain, wave, 0f);

        public static AudioClip Sweep(string name, float f0, float f1, float duration, float gain, Wave wave, float noise)
        {
            int n = Mathf.CeilToInt(duration * Rate);
            var d = new float[n];
            float phase = 0;
            var rnd = new System.Random(name.GetHashCode());
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float f = Mathf.Lerp(f0, f1, t / duration);
                phase += f / Rate;
                float s = Osc(wave, phase) * (1f - noise) + ((float)rnd.NextDouble() * 2f - 1f) * noise;
                d[i] = s * Envelope(t, duration) * gain;
            }
            return Make(name, d);
        }

        public static AudioClip Chord(string name, float[] freqs, float duration, float gain)
        {
            int n = Mathf.CeilToInt(duration * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float s = 0;
                foreach (var f in freqs) s += Osc(Wave.Triangle, f * t);
                d[i] = s / freqs.Length * Envelope(t, duration) * gain;
            }
            return Make(name, d);
        }

        public static AudioClip Arpeggio(string name, float[] notes, float noteLength, float gain, Wave wave = Wave.Square)
        {
            int per = Mathf.CeilToInt(noteLength * Rate);
            var d = new float[per * notes.Length];
            for (int k = 0; k < notes.Length; k++)
            for (int i = 0; i < per; i++)
            {
                float t = (float)i / Rate;
                d[k * per + i] = Osc(wave, notes[k] * t) * Envelope(t, noteLength, 0.003f) * gain;
            }
            return Make(name, d);
        }

        /// <summary>Low-pass filtered noise burst (explosions, camera shutter).</summary>
        public static AudioClip Noise(string name, float duration, float gain, float cutoff)
        {
            int n = Mathf.CeilToInt(duration * Rate);
            var d = new float[n];
            var rnd = new System.Random(name.GetHashCode());
            float rc = 1f / (cutoff * 2f * Mathf.PI), dt = 1f / Rate, alpha = dt / (rc + dt);
            float y = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float x = (float)rnd.NextDouble() * 2f - 1f;
                y += alpha * (x - y);
                float rumble = Mathf.Sin(t * 55f * Mathf.PI * 2f) * 0.3f * Mathf.Clamp01(1f - t / duration);
                d[i] = Mathf.Clamp((y * 2.2f + rumble) * Envelope(t, duration, 0.002f) * gain, -1f, 1f);
            }
            return Make(name, d);
        }
    }
}
