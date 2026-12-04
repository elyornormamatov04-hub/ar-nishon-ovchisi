using System.Collections.Generic;
using UnityEngine;

namespace ARTargetHunter
{
    public enum Sfx { Click, Shoot, Hit, Explosion, Coin, PowerUp, LifeLost, Countdown, Go, Victory, Defeat, Place, Select, Delete, Shutter, Block }

    /// <summary>
    /// Plays sound effects. All clips are synthesised at start-up (no audio files needed),
    /// which keeps the APK small and the project self-contained.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        static SoundManager instance;
        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        AudioSource[] sources;
        int next;

        public static void Ensure()
        {
            if (instance != null) return;
            var go = new GameObject("[SoundManager]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SoundManager>();
            instance.Init();
        }

        void Init()
        {
            sources = new AudioSource[6];
            for (int i = 0; i < sources.Length; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
                sources[i].spatialBlend = 0f;
            }
            clips[Sfx.Click] = SfxSynth.Blip("click", 1200, 900, 0.05f, 0.35f, SfxSynth.Wave.Square);
            clips[Sfx.Shoot] = SfxSynth.Sweep("shoot", 900, 220, 0.18f, 0.45f, SfxSynth.Wave.Square, 0.15f);
            clips[Sfx.Hit] = SfxSynth.Chord("hit", new[] { 660f, 990f }, 0.18f, 0.5f);
            clips[Sfx.Explosion] = SfxSynth.Noise("explosion", 0.7f, 0.9f, 900f);
            clips[Sfx.Coin] = SfxSynth.Arpeggio("coin", new[] { 988f, 1319f }, 0.07f, 0.4f);
            clips[Sfx.PowerUp] = SfxSynth.Arpeggio("powerup", new[] { 523f, 659f, 784f, 1047f }, 0.07f, 0.4f);
            clips[Sfx.LifeLost] = SfxSynth.Sweep("lifelost", 440, 110, 0.5f, 0.55f, SfxSynth.Wave.Saw, 0f);
            clips[Sfx.Countdown] = SfxSynth.Blip("beep", 660, 660, 0.15f, 0.45f, SfxSynth.Wave.Sine);
            clips[Sfx.Go] = SfxSynth.Blip("go", 1320, 1320, 0.35f, 0.5f, SfxSynth.Wave.Square);
            clips[Sfx.Victory] = SfxSynth.Arpeggio("victory", new[] { 523f, 659f, 784f, 1047f, 784f, 1047f }, 0.12f, 0.45f);
            clips[Sfx.Defeat] = SfxSynth.Arpeggio("defeat", new[] { 392f, 330f, 262f, 196f }, 0.2f, 0.45f, SfxSynth.Wave.Saw);
            clips[Sfx.Place] = SfxSynth.Sweep("place", 300, 700, 0.15f, 0.45f, SfxSynth.Wave.Sine, 0f);
            clips[Sfx.Select] = SfxSynth.Blip("select", 880, 1100, 0.08f, 0.35f, SfxSynth.Wave.Sine);
            clips[Sfx.Delete] = SfxSynth.Sweep("delete", 600, 150, 0.2f, 0.4f, SfxSynth.Wave.Square, 0f);
            clips[Sfx.Shutter] = SfxSynth.Noise("shutter", 0.12f, 0.6f, 4000f);
            clips[Sfx.Block] = SfxSynth.Blip("block", 220, 180, 0.1f, 0.5f, SfxSynth.Wave.Square);
        }

        public static void Play(Sfx sfx, float volume = 1f, float pitch = 1f)
        {
            if (!GameSettings.SoundOn) return;
            Ensure();
            if (!instance.clips.TryGetValue(sfx, out var clip)) return;
            var src = instance.sources[instance.next];
            instance.next = (instance.next + 1) % instance.sources.Length;
            src.pitch = pitch;
            src.volume = Mathf.Clamp01(volume * GameSettings.Volume);
            src.clip = clip;
            src.Play();
        }
    }
}
