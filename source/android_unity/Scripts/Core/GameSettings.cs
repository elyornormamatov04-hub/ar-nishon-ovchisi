using System;
using UnityEngine;

namespace ARTargetHunter
{
    /// <summary>Physical size of the arena in the real world.</summary>
    public enum ArenaSize { Table = 0, Room = 1, Floor = 2 }

    /// <summary>
    /// How shots are aimed: at the point the player touches, or at the crosshair in the screen centre
    /// (the player aims by moving the phone – "qurilmani harakatlantirish orqali boshqarish").
    /// </summary>
    public enum AimMode { Touch = 0, Crosshair = 1 }

    /// <summary>
    /// Player-adjustable settings, persisted with PlayerPrefs.
    /// Every setter saves immediately and raises <see cref="Changed"/> so open screens can refresh.
    /// </summary>
    public static class GameSettings
    {
        const string KSound = "ath.sound", KVolume = "ath.volume", KVibration = "ath.vibration",
                     KPlanes = "ath.planes", KHints = "ath.hints", KFps = "ath.fps",
                     KArena = "ath.arena", KUnlock = "ath.unlockall", KAim = "ath.aim";

        public static event Action Changed;

        public static bool SoundOn { get => GetBool(KSound, true); set => SetBool(KSound, value); }
        public static float Volume
        {
            get => PlayerPrefs.GetFloat(KVolume, 0.8f);
            set { PlayerPrefs.SetFloat(KVolume, Mathf.Clamp01(value)); Save(); }
        }
        public static bool Vibration { get => GetBool(KVibration, true); set => SetBool(KVibration, value); }
        public static bool ShowPlanes { get => GetBool(KPlanes, true); set => SetBool(KPlanes, value); }
        public static bool ShowHints { get => GetBool(KHints, true); set => SetBool(KHints, value); }
        public static bool ShowFps { get => GetBool(KFps, false); set => SetBool(KFps, value); }
        public static bool UnlockAllLevels { get => GetBool(KUnlock, false); set => SetBool(KUnlock, value); }

        public static ArenaSize Arena
        {
            get => (ArenaSize)Mathf.Clamp(PlayerPrefs.GetInt(KArena, (int)ArenaSize.Room), 0, 2);
            set { PlayerPrefs.SetInt(KArena, (int)value); Save(); }
        }

        public static AimMode Aim
        {
            get => (AimMode)Mathf.Clamp(PlayerPrefs.GetInt(KAim, (int)AimMode.Touch), 0, 1);
            set { PlayerPrefs.SetInt(KAim, (int)value); Save(); }
        }

        /// <summary>Arena radius in metres. Level content is authored for radius 1, so this is the uniform scale.</summary>
        public static float ArenaScale => Arena switch
        {
            ArenaSize.Table => 0.35f,
            ArenaSize.Floor => 1.0f,
            _ => 0.6f
        };

        public static string ArenaLabel(ArenaSize s) => s switch
        {
            ArenaSize.Table => "STOL",
            ArenaSize.Floor => "POL",
            _ => "XONA"
        };

        static bool GetBool(string k, bool def) => PlayerPrefs.GetInt(k, def ? 1 : 0) == 1;
        static void SetBool(string k, bool v) { PlayerPrefs.SetInt(k, v ? 1 : 0); Save(); }
        static void Save() { PlayerPrefs.Save(); Changed?.Invoke(); }
    }
}
