using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ARTargetHunter
{
    /// <summary>Splash screen: logo animation while ARCore availability is checked, then the main menu.</summary>
    public class SplashController : MonoBehaviour
    {
        Text status;
        Transform ringTr;
        Image barFill;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.Portrait;
            SoundManager.Ensure();
        }

        void Start()
        {
            var canvas = UIFactory.CreateCanvas("SplashUI");
            var bg = UIFactory.Image(canvas.transform, "Background", UITheme.Background);
            bg.rectTransform.Stretch();
            var glow = UIFactory.Image(canvas.transform, "Glow", UITheme.Primary.WithAlpha(0.18f), UITheme.SoftCircle);
            glow.rectTransform.Place(new Vector2(0.5f, 0.58f), new Vector2(1400, 1400), Vector2.zero);
            glow.gameObject.AddComponent<UIPulse>().amount = 0.08f;

            var ring = UIFactory.Image(canvas.transform, "Ring", UITheme.Primary, UITheme.RingSprite);
            ring.rectTransform.Place(new Vector2(0.5f, 0.62f), new Vector2(360, 360), Vector2.zero);
            var ring2 = UIFactory.Image(ring.transform, "Ring2", UITheme.Secondary, UITheme.RingSprite);
            ring2.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(230, 230), Vector2.zero);
            var core = UIFactory.Image(ring.transform, "Core", UITheme.Accent, UITheme.Circle);
            core.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(90, 90), Vector2.zero);
            ring.gameObject.AddComponent<UIPulse>().amount = 0.06f;
            ringTr = ring.transform;

            var title = UIFactory.Label(canvas.transform, "AR NISHON\nOVCHISI", 140, UITheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0.5f, 0.38f), new Vector2(1000, 380), Vector2.zero);
            title.lineSpacing = 0.85f;
            UIFactory.Glow(title, UITheme.Primary.WithAlpha(0.8f), 5);
            var sub = UIFactory.Label(canvas.transform, "Kengaytirilgan reallikdagi nishon ovi", 38, UITheme.Muted);
            sub.rectTransform.Place(new Vector2(0.5f, 0.27f), new Vector2(1000, 60), Vector2.zero);

            var bar = UIFactory.Image(canvas.transform, "Bar", UITheme.PanelLight, UITheme.Rounded(14));
            bar.rectTransform.Place(new Vector2(0.5f, 0.15f), new Vector2(640, 28), Vector2.zero);
            barFill = UIFactory.Image(bar.transform, "Fill", UITheme.Primary, UITheme.Rounded(14));
            barFill.rectTransform.anchorMin = Vector2.zero;
            barFill.rectTransform.anchorMax = new Vector2(0, 1);
            barFill.rectTransform.offsetMin = barFill.rectTransform.offsetMax = Vector2.zero;
            status = UIFactory.Label(canvas.transform, "AR tekshirilmoqda...", 34, UITheme.Muted);
            status.rectTransform.Place(new Vector2(0.5f, 0.11f), new Vector2(1000, 60), Vector2.zero);
            var credit = UIFactory.Label(canvas.transform, "Unity  |  AR Foundation  |  Google ARCore", 28, UITheme.Muted.WithAlpha(0.6f));
            credit.rectTransform.Place(new Vector2(0.5f, 0.04f), new Vector2(1000, 50), Vector2.zero);

            StartCoroutine(UIAnim.Pop(title.transform, 0.6f, 1.1f));
            StartCoroutine(Run());
        }

        void Update()
        {
            if (ringTr != null) ringTr.Rotate(0, 0, -40f * Time.deltaTime);
        }

        IEnumerator Run()
        {
            float start = Time.realtimeSinceStartup;
            StartCoroutine(ARSupport.Check());
            const float minDuration = 2.4f;
            while (!ARSupport.Checked || Time.realtimeSinceStartup - start < minDuration)
            {
                float k = Mathf.Clamp01((Time.realtimeSinceStartup - start) / minDuration);
                if (!ARSupport.Checked) k = Mathf.Min(k, 0.9f);
                barFill.rectTransform.anchorMax = new Vector2(k, 1);
                yield return null;
            }
            barFill.rectTransform.anchorMax = Vector2.one;
            status.text = ARSupport.StatusMessage;
            status.color = ARSupport.IsPreviewOnly ? UITheme.Accent : UITheme.Success;
            yield return new WaitForSeconds(ARSupport.IsPreviewOnly ? 1.6f : 0.5f);
            SceneFlow.Load(SceneNames.MainMenu);
        }
    }
}
