using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ARTargetHunter
{
    /// <summary>Tiny tween helpers (unscaled time so they also run while the game is paused).</summary>
    public static class UIAnim
    {
        public static IEnumerator Fade(CanvasGroup g, float from, float to, float duration)
        {
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                g.alpha = Mathf.Lerp(from, to, t / duration);
                yield return null;
            }
            g.alpha = to;
        }

        public static IEnumerator Pop(Transform tr, float duration = 0.35f, float overshoot = 1.15f)
        {
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                float s = k < 0.6f ? Mathf.Lerp(0.6f, overshoot, k / 0.6f) : Mathf.Lerp(overshoot, 1f, (k - 0.6f) / 0.4f);
                tr.localScale = Vector3.one * s;
                yield return null;
            }
            tr.localScale = Vector3.one;
        }

        /// <summary>Shows a screen: activates it, fades it in and pops its "Card" child.</summary>
        public static void Show(MonoBehaviour host, GameObject screen)
        {
            screen.SetActive(true);
            if (!screen.TryGetComponent<CanvasGroup>(out var g)) g = screen.AddComponent<CanvasGroup>();
            host.StartCoroutine(Fade(g, 0f, 1f, 0.2f));
            var card = screen.transform.Find("Card");
            if (card != null) host.StartCoroutine(Pop(card, 0.3f, 1.06f));
        }
    }

    /// <summary>Continuous gentle pulse (used for titles and hints).</summary>
    public class UIPulse : MonoBehaviour
    {
        public float speed = 2f, amount = 0.05f;
        void Update() => transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * speed) * amount);
    }

    /// <summary>Short message at the top of the screen that fades out.</summary>
    public class Toast : MonoBehaviour
    {
        Text text;
        CanvasGroup group;
        Coroutine routine;

        public static Toast Create(Transform canvas)
        {
            var panel = UIFactory.Panel(canvas, "Toast", UITheme.Dark.WithAlpha(0.92f), 34, false);
            panel.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(940, 120), new Vector2(0, -250));
            UIFactory.Glow(panel, UITheme.Primary.WithAlpha(0.6f), 3);
            var toast = panel.gameObject.AddComponent<Toast>();
            toast.text = UIFactory.Label(panel.transform, "", 36, UITheme.Text);
            toast.text.rectTransform.Stretch(24, 24, 8, 8);
            toast.group = panel.gameObject.AddComponent<CanvasGroup>();
            toast.group.alpha = 0;
            toast.group.blocksRaycasts = false;
            return toast;
        }

        public void Show(string message, float seconds = 2.5f)
        {
            text.text = message;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Run(seconds));
        }

        IEnumerator Run(float seconds)
        {
            yield return UIAnim.Fade(group, group.alpha, 1f, 0.15f);
            yield return new WaitForSecondsRealtime(seconds);
            yield return UIAnim.Fade(group, 1f, 0f, 0.4f);
        }
    }

    /// <summary>Keeps its RectTransform inside Screen.safeArea (notches, rounded corners).</summary>
    public class SafeArea : MonoBehaviour
    {
        Rect last;
        void Update()
        {
            var sa = Screen.safeArea;
            if (sa == last || Screen.width == 0 || Screen.height == 0) return;
            last = sa;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
