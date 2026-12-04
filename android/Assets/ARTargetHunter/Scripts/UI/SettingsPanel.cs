using System;
using UnityEngine;
using UnityEngine.UI;

namespace ARTargetHunter
{
    /// <summary>Settings screen, shared by the main menu and the in-game pause menu.</summary>
    public static class SettingsPanel
    {
        public static GameObject Build(Transform parent, Action onBack, bool fromMainMenu)
        {
            var root = UIFactory.Scrim(parent, "SettingsScreen").gameObject;
            var card = UIFactory.Panel(root.transform, "Card", UITheme.Panel, 44);
            card.rectTransform.Stretch(50, 50, 170, 130);
            UIFactory.Glow(card, UITheme.Primary.WithAlpha(0.35f), 3);

            var title = UIFactory.Label(card.transform, "SOZLAMALAR", 64, UITheme.Primary, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Band(true, 130, 20);

            var list = UIFactory.VerticalScroll(card.transform, "List", out _);
            list.parent.GetComponent<RectTransform>().Stretch(36, 36, 160, 170);

            UIFactory.SwitchRow(list, "Ovoz effektlari", () => GameSettings.SoundOn, v => GameSettings.SoundOn = v);
            UIFactory.SliderRow(list, "Ovoz balandligi", GameSettings.Volume, v => GameSettings.Volume = v);
            UIFactory.SwitchRow(list, "Tebranish (vibratsiya)", () => GameSettings.Vibration, v => GameSettings.Vibration = v);
            UIFactory.SwitchRow(list, "Topilgan sirtlarni ko'rsatish", () => GameSettings.ShowPlanes, v => GameSettings.ShowPlanes = v);
            UIFactory.SwitchRow(list, "Maslahatlarni ko'rsatish", () => GameSettings.ShowHints, v => GameSettings.ShowHints = v);
            UIFactory.SwitchRow(list, "FPS hisoblagichi", () => GameSettings.ShowFps, v => GameSettings.ShowFps = v);
            UIFactory.SegmentRow(list, "Mo'ljal olish usuli", new[] { "TEGINISH NUQTASI", "TELEFON HARAKATI" },
                () => (int)GameSettings.Aim, i => GameSettings.Aim = (AimMode)i);
            UIFactory.SegmentRow(list, "Maydon o'lchami (real dunyoda)", new[] { "STOL 70sm", "XONA 1.2m", "POL 2m" },
                () => (int)GameSettings.Arena, i => GameSettings.Arena = (ArenaSize)i);
            if (!fromMainMenu)
            {
                var note = UIFactory.Label(list, "Maydon o'lchami keyingi joylashtirishda qo'llanadi.", 30, UITheme.Muted);
                note.Size(60);
            }
            else
            {
                UIFactory.SwitchRow(list, "Barcha darajalarni ochish (namoyish)", () => GameSettings.UnlockAllLevels, v => GameSettings.UnlockAllLevels = v);
                Button reset = null;
                reset = UIFactory.Button(list, "NATIJALARNI TOZALASH", UITheme.Danger.WithAlpha(0.85f), () =>
                {
                    ProgressStore.ResetAll();
                    reset.SetLabel("TOZALANDI");
                }, 38, UITheme.Text);
                reset.Size(110);
            }

            var back = UIFactory.Button(card.transform, "ORQAGA", UITheme.Primary, () => onBack?.Invoke(), 46);
            back.GetComponent<RectTransform>().Band(false, 120, 30, 160);
            root.SetActive(false);
            return root;
        }
    }
}
