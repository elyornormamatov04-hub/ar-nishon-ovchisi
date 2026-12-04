using System.Collections;
using UnityEngine;
using UnityEngine.XR.Management;

namespace ARTargetHunter
{
    public enum ARAvailability { Unknown, Supported, Unsupported }

    /// <summary>
    /// Tracks whether AR can be used on this device.
    ///
    /// The splash screen only checks that an XR provider (ARCore loader) is running. The definitive
    /// device check (ARCore supported / needs install / unsupported) is performed by the ARSession in
    /// the AR scene; if that reports "Unsupported", <see cref="ARContext"/> calls <see cref="MarkUnsupported"/>,
    /// switches to Preview mode on a virtual floor, and the main menu shows a clear explanation from then on.
    /// (Calling ARSession.CheckAvailability() in a scene without an ARSession is avoided on purpose: it can
    /// cache a false "Unsupported" state in AR Foundation's static session state.)
    /// </summary>
    public static class ARSupport
    {
        public static ARAvailability Status { get; private set; } = ARAvailability.Unknown;
        public static bool Checked { get; private set; }

        public static bool IsPreviewOnly => Status == ARAvailability.Unsupported;

        public static string StatusMessage => Status switch
        {
            ARAvailability.Supported => "AR tizimi tayyor",
            ARAvailability.Unsupported => Application.isEditor
                ? "Unity Editor: AR kamera yo'q - virtual polda 3D rejim (o'ng tugma bilan aylantiring)"
                : "Bu telefon Google ARCore'ni qo'llamaydi. O'yinni virtual polda 3D rejimda o'ynash mumkin.",
            _ => "AR tekshirilmoqda..."
        };

        public static bool XRProviderRunning
        {
            get
            {
                var s = XRGeneralSettings.Instance;
                return s != null && s.Manager != null && s.Manager.activeLoader != null;
            }
        }

        public static IEnumerator Check()
        {
            if (Checked) yield break;
            yield return null; // XR is initialised before the first scene loads; one frame is enough
            Status = XRProviderRunning ? ARAvailability.Supported : ARAvailability.Unsupported;
            Checked = true;
        }

        /// <summary>Called by the AR scene when the ARSession reports that ARCore is not supported.</summary>
        public static void MarkUnsupported() { Status = ARAvailability.Unsupported; Checked = true; }
    }
}
