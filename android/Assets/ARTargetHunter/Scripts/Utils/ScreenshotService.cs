using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ARTargetHunter
{
    /// <summary>
    /// Captures the AR view (camera image + virtual objects, without UI) and saves it as PNG.
    /// On Android 10+ the image is also inserted into the Gallery (Pictures/AR Nishon Ovchisi) via MediaStore,
    /// which needs no storage permission. A copy always stays in the app folder.
    /// </summary>
    public class ScreenshotService : MonoBehaviour
    {
        static ScreenshotService instance;
        bool busy;

        public static string Folder => Path.Combine(Application.persistentDataPath, "Screenshots");

        public static void Capture(Action<string> onDone)
        {
            if (instance == null)
            {
                var go = new GameObject("[ScreenshotService]");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<ScreenshotService>();
            }
            if (!instance.busy) instance.StartCoroutine(instance.CaptureRoutine(onDone));
        }

        IEnumerator CaptureRoutine(Action<string> onDone)
        {
            busy = true;
            // Hide every screen-space canvas so the photo shows only the AR scene.
            var hidden = new List<Canvas>();
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c.enabled && c.isRootCanvas && c.renderMode != RenderMode.WorldSpace) { c.enabled = false; hidden.Add(c); }
            }
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            foreach (var c in hidden) if (c != null) c.enabled = true;

            string message;
            try
            {
                Directory.CreateDirectory(Folder);
                string name = $"ARTargetHunter_{DateTime.Now:yyyyMMdd_HHmmss}.png";
                string path = Path.Combine(Folder, name);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                message = TryAddToGallery(path, name) ? "Galereyaga saqlandi: Pictures/AR Nishon Ovchisi" : "Saqlandi: " + path;
            }
            catch (Exception e)
            {
                message = "Skrinshot saqlanmadi: " + e.Message;
                Debug.LogError(e);
            }
            Destroy(tex);
            SoundManager.Play(Sfx.Shutter);
            busy = false;
            onDone?.Invoke(message);
        }

        static bool TryAddToGallery(string filePath, string fileName)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var buildVersion = new AndroidJavaClass("android.os.Build$VERSION");
                if (buildVersion.GetStatic<int>("SDK_INT") < 29) return false; // scoped MediaStore insert needs API 29+

                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var resolver = activity.Call<AndroidJavaObject>("getContentResolver");
                using var values = new AndroidJavaObject("android.content.ContentValues");
                values.Call("put", "_display_name", fileName);
                values.Call("put", "mime_type", "image/png");
                values.Call("put", "relative_path", "Pictures/AR Nishon Ovchisi");
                using var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media");
                using var collection = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
                using var item = resolver.Call<AndroidJavaObject>("insert", collection, values);
                if (item == null) return false;
                using var output = resolver.Call<AndroidJavaObject>("openOutputStream", item);
                using var input = new AndroidJavaObject("java.io.FileInputStream", filePath);
                using var fileUtils = new AndroidJavaClass("android.os.FileUtils");
                fileUtils.CallStatic<long>("copy", input, output);
                input.Call("close");
                output.Call("close");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Gallery export failed, file kept in app folder: " + e.Message);
                return false;
            }
#else
            return false;
#endif
        }
    }
}
