using UnityEngine;

namespace ARTargetHunter
{
    /// <summary>Entry point of the AR scene: prepares audio/UI and starts the game (GameManager).</summary>
    [RequireComponent(typeof(ARContext))]
    public class ARSceneBootstrap : MonoBehaviour
    {
        void Awake()
        {
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            SoundManager.Ensure();
            UIFactory.EnsureEventSystem();
            gameObject.AddComponent<GameManager>();
        }
    }
}
