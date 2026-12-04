using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ARTargetHunter
{
    /// <summary>
    /// All in-game screens of the AR scene, built in code:
    /// scanning guide, placement panel, level briefing, HUD (score / timer / lives / objectives / crosshair),
    /// countdown, pause menu, settings, victory/results screen and game-over screen.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        GameManager gm;
        Transform canvasTr;

        // Screens
        GameObject scanScreen, placeScreen, briefScreen, hudScreen, pauseScreen, settingsScreen, resultScreen;
        // Scan / place
        Text scanStatus, placeHint;
        Button placeButton;
        // Briefing
        Text briefLevel, briefTitle, briefTagline, briefObjective, briefRules, briefStats;
        // HUD
        Text scoreText, timeText, livesText, objectiveText, comboText, hintText, countdownText;
        Image crosshair, damageFlash;
        // Results
        Text resultTitle, resultReason, resultStats;
        Image[] stars = new Image[3];
        Button nextButton;
        Toast toast;
        Text previewBanner;
        float hintTimer;

        public static GameUI Create(GameManager manager)
        {
            var canvas = UIFactory.CreateCanvas("GameUI", 10);
            var ui = canvas.gameObject.AddComponent<GameUI>();
            ui.gm = manager;
            ui.canvasTr = canvas.transform;
            ui.Build();
            return ui;
        }

        // ------------------------------------------------------------------ build

        void Build()
        {
            var safe = UIFactory.Rect(canvasTr, "SafeArea").Stretch();
            safe.gameObject.AddComponent<SafeArea>();

            BuildHud(safe);
            BuildScan(safe);
            BuildPlace(safe);
            BuildBriefing(safe);
            BuildPause(safe);
            BuildResult(safe);
            settingsScreen = SettingsPanel.Build(safe, () => { settingsScreen.SetActive(false); pauseScreen.SetActive(true); }, false);

            countdownText = UIFactory.Label(safe, "", 260, UITheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            countdownText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(1000, 400), new Vector2(0, 120));
            UIFactory.Glow(countdownText, UITheme.Primary.WithAlpha(0.8f), 6);
            countdownText.gameObject.SetActive(false);

            damageFlash = UIFactory.Image(canvasTr, "DamageFlash", UITheme.Danger.WithAlpha(0f));
            damageFlash.rectTransform.Stretch();

            toast = Toast.Create(safe);

            var fps = UIFactory.Label(safe, "", 28, UITheme.Success, TextAnchor.LowerLeft);
            fps.rectTransform.Place(new Vector2(0, 0), new Vector2(200, 50), new Vector2(20, 20));
            fps.gameObject.AddComponent<FpsCounter>().label = fps;

            previewBanner = UIFactory.Label(safe, "", 26, UITheme.Accent);
            previewBanner.rectTransform.Band(false, 60, 6, 30);
            previewBanner.gameObject.SetActive(false);
        }

        void BuildHud(RectTransform safe)
        {
            hudScreen = UIFactory.Rect(safe, "HUD").Stretch().gameObject;
            var top = UIFactory.Panel(hudScreen.transform, "TopBar", UITheme.Dark.WithAlpha(0.78f), 40, true);
            top.rectTransform.Band(true, 190, 24, 24);

            var pause = UIFactory.Button(top.transform, "II", UITheme.Primary, () => gm.Pause(), 56);
            pause.GetComponent<RectTransform>().Place(new Vector2(0, 0.5f), new Vector2(130, 130), new Vector2(30, 0));

            scoreText = Stat(top.transform, "BALL", new Vector2(0.27f, 0.5f), UITheme.Text);
            timeText = Stat(top.transform, "VAQT", new Vector2(0.55f, 0.5f), UITheme.Primary);
            livesText = Stat(top.transform, "HAYOT", new Vector2(0.83f, 0.5f), new Color(1f, 0.35f, 0.45f));
            // Heart icon drawn as a sprite (the built-in font has no heart glyph).
            livesText.alignment = TextAnchor.MiddleLeft;
            livesText.rectTransform.Stretch(130, 0, 40, 0);
            var heart = UIFactory.Image(livesText.transform.parent, "HeartIcon", new Color(1f, 0.3f, 0.42f), UITheme.Heart);
            heart.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(64, 58), new Vector2(-34, -20));
            heart.preserveAspect = true;

            // Restart button required by the assignment on the AR screen (next to pause).
            var restart = UIFactory.Button(hudScreen.transform, "QAYTA", UITheme.Secondary, () => gm.Restart(), 30, UITheme.Text, 26);
            restart.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(116, 80), new Vector2(-24, -230), new Vector2(1, 1));

            var obj = UIFactory.Panel(hudScreen.transform, "Objectives", UITheme.Dark.WithAlpha(0.6f), 30, true);
            obj.rectTransform.Band(true, 80, 230, 140);
            objectiveText = UIFactory.Label(obj.transform, "", 34, UITheme.Text);
            objectiveText.rectTransform.Stretch(16, 16, 0, 0);

            comboText = UIFactory.Label(hudScreen.transform, "", 54, UITheme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            comboText.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(600, 90), new Vector2(0, -330));

            crosshair = UIFactory.Image(hudScreen.transform, "Crosshair", Color.white.WithAlpha(0.85f), UITheme.RingSprite);
            crosshair.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(90, 90), Vector2.zero);
            var dot = UIFactory.Image(crosshair.transform, "Dot", UITheme.Primary, UITheme.Circle);
            dot.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(14, 14), Vector2.zero);

            hintText = UIFactory.Label(hudScreen.transform, "Ekranga teging - otish!", 40, UITheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            hintText.rectTransform.Band(false, 90, 230, 60);
            UIFactory.Glow(hintText, UITheme.Dark, 3);

            var photo = UIFactory.Button(hudScreen.transform, "SURAT", UITheme.Accent, () => gm.TakeScreenshot(), 36);
            photo.GetComponent<RectTransform>().Place(new Vector2(1, 0), new Vector2(200, 120), new Vector2(-30, 90));
        }

        Text Stat(Transform parent, string caption, Vector2 anchor, Color valueColor)
        {
            var box = UIFactory.Rect(parent, caption).Place(anchor, new Vector2(260, 160), Vector2.zero);
            var cap = UIFactory.Label(box, caption, 30, UITheme.Muted, TextAnchor.UpperCenter, FontStyle.Bold);
            cap.rectTransform.Stretch(0, 0, 8, 110);
            var val = UIFactory.Label(box, "0", 66, valueColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            val.rectTransform.Stretch(0, 0, 40, 0);
            return val;
        }

        void BuildScan(RectTransform safe)
        {
            scanScreen = UIFactory.Rect(safe, "ScanScreen").Stretch().gameObject;
            BackButton(scanScreen.transform);
            var ring = UIFactory.Image(scanScreen.transform, "ScanRing", UITheme.Primary.WithAlpha(0.7f), UITheme.RingSprite);
            ring.rectTransform.Place(new Vector2(0.5f, 0.55f), new Vector2(320, 320), Vector2.zero);
            ring.gameObject.AddComponent<UIPulse>().amount = 0.12f;
            var phone = UIFactory.Panel(ring.transform, "Phone", Color.white.WithAlpha(0.9f), 18, false);
            phone.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(90, 160), Vector2.zero);
            phone.gameObject.AddComponent<PhoneSway>();

            var card = UIFactory.Panel(scanScreen.transform, "Card", UITheme.Panel, 40, false);
            card.rectTransform.Band(false, 380, 60, 50);
            var title = UIFactory.Label(card.transform, "SIRTNI SKANERLANG", 50, UITheme.Primary, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Band(true, 90, 25);
            scanStatus = UIFactory.Label(card.transform, "", 40, UITheme.Text);
            scanStatus.rectTransform.Band(true, 100, 120, 30);
            var help = UIFactory.Label(card.transform,
                "Kamerani polga yoki stolga qarating va telefonni sekin u yoqdan bu yoqqa harakatlantiring.",
                32, UITheme.Muted);
            help.rectTransform.Band(true, 120, 225, 40);
        }

        void BuildPlace(RectTransform safe)
        {
            placeScreen = UIFactory.Rect(safe, "PlaceScreen").Stretch().gameObject;
            BackButton(placeScreen.transform);
            var card = UIFactory.Panel(placeScreen.transform, "Card", UITheme.Panel, 40, true);
            card.rectTransform.Band(false, 560, 60, 50);
            var title = UIFactory.Label(card.transform, "MAYDONNI JOYLASHTIRING", 50, UITheme.Primary, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Band(true, 90, 20);
            placeHint = UIFactory.Label(card.transform, "", 36, UITheme.Text);
            placeHint.rectTransform.Band(true, 100, 105, 30);

            var sizeRow = UIFactory.Rect(card.transform, "Size");
            sizeRow.Band(true, 100, 215, 40);
            UIFactory.HLayout(sizeRow, 16);
            var labels = new[] { "STOL", "XONA", "POL" };
            var btns = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                btns[i] = UIFactory.Button(sizeRow, labels[i], UITheme.Muted, () =>
                {
                    GameSettings.Arena = (ArenaSize)idx;
                    RefreshSize();
                }, 36);
            }
            void RefreshSize()
            {
                for (int i = 0; i < 3; i++)
                    btns[i].GetComponent<Image>().color = (int)GameSettings.Arena == i ? UITheme.Primary : UITheme.Muted.WithAlpha(0.55f);
            }
            RefreshSize();

            placeButton = UIFactory.Button(card.transform, "JOYLASHTIRISH", UITheme.Success, () => gm.PlaceArena(), 52);
            placeButton.GetComponent<RectTransform>().Band(false, 140, 40, 60);
        }

        void BuildBriefing(RectTransform safe)
        {
            briefScreen = UIFactory.Rect(safe, "BriefScreen").Stretch().gameObject;
            UIFactory.Scrim(briefScreen.transform).color = UITheme.Scrim.WithAlpha(0.45f);
            var card = UIFactory.Panel(briefScreen.transform, "Card", UITheme.Panel, 44);
            card.rectTransform.Stretch(60, 60, 260, 200);
            UIFactory.Glow(card, UITheme.Primary.WithAlpha(0.4f), 3);
            var v = UIFactory.VLayout(card.rectTransform, 18, new RectOffset(50, 50, 50, 50));
            v.childForceExpandHeight = false;

            briefLevel = UIFactory.Label(card.transform, "", 40, UITheme.Muted, TextAnchor.MiddleCenter, FontStyle.Bold); briefLevel.Size(60);
            briefTitle = UIFactory.Label(card.transform, "", 72, UITheme.Primary, TextAnchor.MiddleCenter, FontStyle.Bold); briefTitle.Size(100);
            briefTagline = UIFactory.Label(card.transform, "", 36, UITheme.Text); briefTagline.Size(60);
            briefStats = UIFactory.Label(card.transform, "", 40, UITheme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold); briefStats.Size(70);
            briefObjective = UIFactory.Label(card.transform, "", 40, UITheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold); briefObjective.Size(110);
            briefRules = UIFactory.Label(card.transform, "", 30, UITheme.Muted, TextAnchor.UpperLeft); briefRules.Size(370);
            var spacer = UIFactory.Rect(card.transform, "Spacer"); spacer.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;

            UIFactory.Button(card.transform, "BOSHLASH", UITheme.Success, () => gm.StartLevel(), 58).Size(150);
            var row = UIFactory.Rect(card.transform, "Row"); row.Size(120);
            UIFactory.HLayout(row, 24);
            UIFactory.Button(row, "KO'CHIRISH", UITheme.PanelLight, () => gm.Reposition(), 38, UITheme.Text);
            UIFactory.Button(row, "MENYU", UITheme.PanelLight, () => gm.ExitToMenu(), 38, UITheme.Text);
        }

        void BuildPause(RectTransform safe)
        {
            pauseScreen = UIFactory.Scrim(safe, "PauseScreen").gameObject;
            var card = UIFactory.Panel(pauseScreen.transform, "Card", UITheme.Panel, 44);
            card.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(820, 1120), Vector2.zero);
            UIFactory.Glow(card, UITheme.Primary.WithAlpha(0.4f), 3);
            UIFactory.VLayout(card.rectTransform, 28, new RectOffset(60, 60, 60, 60));
            UIFactory.Label(card.transform, "PAUZA", 80, UITheme.Primary, TextAnchor.MiddleCenter, FontStyle.Bold).Size(130);
            UIFactory.Button(card.transform, "DAVOM ETISH", UITheme.Success, () => gm.Resume(), 50).Size(140);
            UIFactory.Button(card.transform, "QAYTA BOSHLASH", UITheme.Primary, () => gm.Restart(), 46).Size(130);
            UIFactory.Button(card.transform, "MAYDONNI KO'CHIRISH", UITheme.PanelLight, () => gm.Reposition(), 46, UITheme.Text).Size(130);
            UIFactory.Button(card.transform, "SOZLAMALAR", UITheme.PanelLight, () => { pauseScreen.SetActive(false); settingsScreen.SetActive(true); }, 46, UITheme.Text).Size(130);
            UIFactory.Button(card.transform, "BOSH MENYU", UITheme.Danger, () => gm.ExitToMenu(), 46, UITheme.Text).Size(130);
        }

        void BuildResult(RectTransform safe)
        {
            resultScreen = UIFactory.Scrim(safe, "ResultScreen").gameObject;
            var card = UIFactory.Panel(resultScreen.transform, "Card", UITheme.Panel, 44);
            card.rectTransform.Stretch(60, 60, 200, 160);
            UIFactory.Glow(card, UITheme.Accent.WithAlpha(0.45f), 3);
            var v = UIFactory.VLayout(card.rectTransform, 16, new RectOffset(50, 50, 50, 50));
            v.childForceExpandHeight = false;

            resultTitle = UIFactory.Label(card.transform, "", 96, UITheme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold); resultTitle.Size(140);
            resultReason = UIFactory.Label(card.transform, "", 40, UITheme.Text); resultReason.Size(70);
            var starRow = UIFactory.Rect(card.transform, "Stars"); starRow.Size(180);
            UIFactory.HLayout(starRow, 10).childForceExpandWidth = false;
            for (int i = 0; i < 3; i++)
            {
                stars[i] = UIFactory.Image(starRow, "Star" + i, UITheme.Muted, UITheme.Star);
                stars[i].Size(160, 160);
                stars[i].preserveAspect = true;
            }
            resultStats = UIFactory.Label(card.transform, "", 40, UITheme.Text, TextAnchor.UpperCenter); resultStats.Size(520);
            var spacer = UIFactory.Rect(card.transform, "Spacer"); spacer.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;

            nextButton = UIFactory.Button(card.transform, "KEYINGI DARAJA", UITheme.Success, () => gm.NextLevel(), 52);
            nextButton.Size(140);
            var row = UIFactory.Rect(card.transform, "Row"); row.Size(130);
            UIFactory.HLayout(row, 20);
            UIFactory.Button(row, "QAYTA", UITheme.Primary, () => gm.Restart(), 40);
            UIFactory.Button(row, "SURAT", UITheme.Accent, () => gm.TakeScreenshot(), 40);
            UIFactory.Button(row, "MENYU", UITheme.PanelLight, () => gm.ExitToMenu(), 40, UITheme.Text);
        }

        void BackButton(Transform parent)
        {
            var b = UIFactory.Button(parent, "< MENYU", UITheme.Dark.WithAlpha(0.8f), () => gm.ExitToMenu(), 38, UITheme.Text);
            b.GetComponent<RectTransform>().Place(new Vector2(0, 1), new Vector2(240, 110), new Vector2(30, -30));
        }

        void Update()
        {
            // Shows why the game runs without the AR camera (unsupported device / Unity Editor).
            bool preview = ARContext.Instance != null && ARContext.Instance.IsPreview;
            if (preview != previewBanner.gameObject.activeSelf)
            {
                previewBanner.gameObject.SetActive(preview);
                previewBanner.text = ARSupport.StatusMessage;
            }
        }

        // ------------------------------------------------------------------ state changes

        public void OnStateChanged(GameState s)
        {
            scanScreen.SetActive(s == GameState.Scanning);
            placeScreen.SetActive(s == GameState.Placing);
            hudScreen.SetActive(s == GameState.Countdown || s == GameState.Playing || s == GameState.Paused);
            pauseScreen.SetActive(s == GameState.Paused);
            settingsScreen.SetActive(false);
            if (s == GameState.Briefing) ShowBriefing(); else briefScreen.SetActive(false);
            if (s == GameState.Won || s == GameState.Lost) ShowResult(s == GameState.Won); else resultScreen.SetActive(false);
            if (s == GameState.Placing)
                placeHint.text = GameSettings.ShowHints ? "Halqani sirtga qarating va ekranga teging" : "";
            if (s == GameState.Playing || s == GameState.Countdown)
            {
                hintTimer = GameSettings.ShowHints ? 4f : 0f;
                UpdateHud();
            }
            if (s == GameState.Paused) UIAnim.Show(this, pauseScreen);
        }

        void ShowBriefing()
        {
            var L = gm.Level;
            briefLevel.text = $"DARAJA {L.number} / {LevelCatalog.Count}";
            briefTitle.text = L.title;
            briefTitle.color = L.accent;
            briefTagline.text = L.tagline;
            briefStats.text = $"VAQT {L.timeLimit:0} s  |  HAYOT {L.lives}  |  REKORD {ProgressStore.GetBestScore(gm.LevelIndex)}";
            briefObjective.text = "MAQSAD: " + L.ObjectiveText;
            briefRules.text = L.RulesText;
            UIAnim.Show(this, briefScreen);
        }

        void ShowResult(bool won)
        {
            resultTitle.text = won ? "G'ALABA!" : "O'YIN TUGADI";
            resultTitle.color = won ? UITheme.Accent : UITheme.Danger;
            resultReason.text = gm.EndReason;
            for (int i = 0; i < 3; i++) stars[i].color = i < gm.Stars ? UITheme.Accent : UITheme.Muted.WithAlpha(0.35f);
            var L = gm.Level;
            string s = $"<b>BALL  {gm.Score}</b>{(gm.NewBest ? "  <color=#40E680>YANGI REKORD!</color>" : "")}\n" +
                       $"Rekord: {ProgressStore.GetBestScore(gm.LevelIndex)}" +
                       (gm.Rank > 0 ? $"   Reytingda: {gm.Rank}-o'rin" : "") + "\n" +
                       $"Nishonlar: {gm.TargetsDestroyed}/{gm.RequiredTargets}   Jonzotlar: {gm.CharactersDefeated}/{gm.RequiredCharacters}";
            if (L.dronesToDestroy > 0) s += $"\nDronlar: {gm.DronesDestroyed}/{L.dronesToDestroy}";
            s += $"\nAniqlik: {gm.Accuracy}%  ({gm.Hits}/{gm.Shots} o'q)\n" +
                 $"Tangalar: {gm.CoinsCollected}   Qolgan hayot: {Mathf.Max(0, gm.Lives)}";
            if (won) s += $"\nVaqt bonusi: +{gm.TimeBonus}   Hayot bonusi: +{gm.LivesBonus}";
            resultStats.text = s;
            nextButton.gameObject.SetActive(won && gm.HasNextLevel);
            if (won && !gm.HasNextLevel) resultReason.text = "Siz barcha darajalarni yutdingiz!";
            UIAnim.Show(this, resultScreen);
            if (won) StartCoroutine(PopStars());
        }

        IEnumerator PopStars()
        {
            for (int i = 0; i < gm.Stars; i++)
            {
                yield return new WaitForSecondsRealtime(0.25f);
                StartCoroutine(UIAnim.Pop(stars[i].transform, 0.35f, 1.4f));
                SoundManager.Play(Sfx.Coin, 0.8f, 1f + i * 0.15f);
            }
        }

        // ------------------------------------------------------------------ live updates

        public void SetStatus(string text) => scanStatus.text = text;

        public void SetPlacementValid(bool valid)
        {
            placeButton.interactable = valid;
            if (GameSettings.ShowHints)
                placeHint.text = valid ? "Ekranga teging yoki JOYLASHTIRISH tugmasini bosing" : "Markazdagi halqani topilgan sirtga qarating";
        }

        public void UpdateHud()
        {
            scoreText.text = gm.Score.ToString();
            float t = Mathf.Max(0, gm.TimeLeft);
            timeText.text = Mathf.CeilToInt(t).ToString();
            timeText.color = t <= 10f ? (Mathf.Repeat(Time.time, 0.6f) < 0.3f ? UITheme.Danger : UITheme.Text) : UITheme.Primary;
            livesText.text = Mathf.Max(0, gm.Lives).ToString();
            var L = gm.Level;
            string o = $"NISHON {gm.TargetsDestroyed}/{gm.RequiredTargets}    JONZOT {gm.CharactersDefeated}/{gm.RequiredCharacters}";
            if (L.dronesToDestroy > 0) o += $"    DRON {gm.DronesDestroyed}/{L.dronesToDestroy}";
            objectiveText.text = o;
            comboText.text = gm.Combo >= 2 ? $"KOMBO x{gm.Combo}" : "";
            if (hintTimer > 0f)
            {
                hintTimer -= Time.unscaledDeltaTime;
                hintText.text = GameSettings.Aim == AimMode.Crosshair
                    ? "Telefonni burib mo'ljalga oling va ekranga teging"
                    : (gm.Level.dronesToDestroy > 0 ? "Teging va oting! Kristallni dronlardan himoya qiling" : "Teging va oting! Qora bombaga tegmang");
            }
            else hintText.text = "";
        }

        public void ShowCountdown(string text)
        {
            countdownText.gameObject.SetActive(!string.IsNullOrEmpty(text));
            if (string.IsNullOrEmpty(text)) return;
            countdownText.text = text;
            StartCoroutine(UIAnim.Pop(countdownText.transform, 0.4f, 1.3f));
        }

        public void OnFired() => StartCoroutine(UIAnim.Pop(crosshair.transform, 0.15f, 1.35f));

        public void ShowToast(string message) => toast.Show(message);

        public void FlashDamage() => StartCoroutine(Flash());

        IEnumerator Flash()
        {
            for (float t = 0; t < 0.45f; t += Time.unscaledDeltaTime)
            {
                damageFlash.color = UITheme.Danger.WithAlpha(0.45f * (1f - t / 0.45f));
                yield return null;
            }
            damageFlash.color = UITheme.Danger.WithAlpha(0f);
        }
    }

    /// <summary>Animated phone icon on the scanning screen (shows the "move side to side" motion).</summary>
    public class PhoneSway : MonoBehaviour
    {
        void Update()
        {
            var rt = (RectTransform)transform;
            rt.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 2f) * 70f, 0);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 2f) * -12f);
        }
    }
}
