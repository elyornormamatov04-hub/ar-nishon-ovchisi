using UnityEngine;
using UnityEngine.UI;

namespace ARTargetHunter
{
    /// <summary>Optional FPS readout (Settings › Show FPS) used to verify the 30 FPS target.</summary>
    public class FpsCounter : MonoBehaviour
    {
        public Text label;
        float accum; int frames; float timer;

        void Update()
        {
            if (label == null) return;
            label.enabled = GameSettings.ShowFps;
            if (!label.enabled) return;
            accum += Time.unscaledDeltaTime; frames++; timer += Time.unscaledDeltaTime;
            if (timer >= 0.5f)
            {
                float fps = frames / Mathf.Max(0.0001f, accum);
                label.text = $"{fps:0} FPS";
                label.color = fps >= 30f ? UITheme.Success : UITheme.Danger;
                accum = 0; frames = 0; timer = 0;
            }
        }
    }
}
