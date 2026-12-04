using UnityEngine;

namespace ARTargetHunter
{
    /// <summary>Short vibrations on Android (respects the Vibration setting).</summary>
    public static class Haptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static bool initialised;
#endif

        public static void Pulse(long milliseconds = 30)
        {
            if (!GameSettings.Vibration) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (!initialised)
                {
                    initialised = true;
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                if (vibrator != null) { vibrator.Call("vibrate", milliseconds); return; }
            }
            catch (System.Exception e) { Debug.LogWarning("Vibration failed: " + e.Message); }
            Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
