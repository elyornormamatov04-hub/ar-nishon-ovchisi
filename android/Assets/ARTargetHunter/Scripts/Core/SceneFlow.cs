using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ARTargetHunter
{
    /// <summary>Values that survive scene changes: the chosen level.</summary>
    public static class GameSession
    {
        public static int LevelIndex = 0;
    }

    public static class SceneNames
    {
        public const string Splash = "00_Splash";
        public const string MainMenu = "01_MainMenu";
        public const string ARArena = "02_ARArena";
    }

    /// <summary>Scene loading with a black fade, implemented by a persistent overlay canvas.</summary>
    public class SceneFlow : MonoBehaviour
    {
        static SceneFlow instance;
        CanvasGroup group;
        bool busy;

        static SceneFlow Instance
        {
            get
            {
                if (instance != null) return instance;
                var go = new GameObject("[SceneFlow]");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<SceneFlow>();
                instance.Build();
                return instance;
            }
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            var img = new GameObject("Fade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(transform, false);
            img.color = new Color(0.02f, 0.03f, 0.07f, 1f);
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        public static void Load(string sceneName)
        {
            if (Instance.busy) return;
            Instance.StartCoroutine(Instance.LoadRoutine(sceneName));
        }

        IEnumerator LoadRoutine(string sceneName)
        {
            busy = true;
            Time.timeScale = 1f;
            group.blocksRaycasts = true;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.25f) { group.alpha = t; yield return null; }
            group.alpha = 1f;
            var op = SceneManager.LoadSceneAsync(sceneName);
            while (!op.isDone) yield return null;
            yield return null;
            for (float t = 1f; t > 0; t -= Time.unscaledDeltaTime / 0.3f) { group.alpha = t; yield return null; }
            group.alpha = 0f;
            group.blocksRaycasts = false;
            busy = false;
        }
    }
}
