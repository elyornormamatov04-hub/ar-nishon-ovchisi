using UnityEngine;
using UnityEngine.UI;

namespace ARTargetHunter
{
    /// <summary>
    /// Main menu scene (Uzbek UI): home screen with the game goal and controls visible at once,
    /// level selection (3 levels with lock state, stars and best score), leaderboard (reyting),
    /// settings, how-to-play instructions and exit. A rotating 3D showcase plays behind the menu.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        GameObject home, levels, settings, help, board;
        Transform safe;
        RectTransform levelList, boardList;

        void Awake()
        {
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            SoundManager.Ensure();
        }

        void Start()
        {
            MenuShowcase.Create();
            var canvas = UIFactory.CreateCanvas("MenuUI");
            var shade = UIFactory.Image(canvas.transform, "Shade", UITheme.Background.WithAlpha(0.35f), UITheme.VerticalGradient);
            shade.rectTransform.Stretch();
            safe = UIFactory.Rect(canvas.transform, "SafeArea").Stretch();
            safe.gameObject.AddComponent<SafeArea>();

            BuildHome();
            BuildLevels();
            BuildBoard();
            BuildHelp();
            settings = SettingsPanel.Build(safe, () => Show(home), true);
            Show(home);
        }

        void Update()
        {
            if (!InputAdapter.BackPressed) return;
            if (home.activeSelf) Quit();
            else Show(home);
        }

        void Show(GameObject screen)
        {
            home.SetActive(false); levels.SetActive(false); settings.SetActive(false); help.SetActive(false); board.SetActive(false);
            if (screen == levels) RefreshLevels();
            if (screen == board) RefreshBoard();
            UIAnim.Show(this, screen);
        }

        // ------------------------------------------------------------------ home

        void BuildHome()
        {
            home = UIFactory.Rect(safe, "Home").Stretch().gameObject;
            var title = UIFactory.Label(home.transform, "AR NISHON\nOVCHISI", 146, UITheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(1000, 380), new Vector2(0, -90), new Vector2(0.5f, 1f));
            title.lineSpacing = 0.85f;
            UIFactory.Glow(title, UITheme.Primary.WithAlpha(0.9f), 6);
            title.gameObject.AddComponent<UIPulse>().amount = 0.02f;
            var tag = UIFactory.Label(home.transform, "Xonangizdagi jonzotlar va nishonlarni ovlang!", 38, UITheme.Muted);
            tag.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(1000, 60), new Vector2(0, -480), new Vector2(0.5f, 1f));

            // Goal and controls on the first screen (assignment, section 8).
            var rules = UIFactory.Panel(home.transform, "Rules", UITheme.Panel.WithAlpha(0.88f), 30, false);
            rules.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(960, 250), new Vector2(0, -560), new Vector2(0.5f, 1f));
            var rt = UIFactory.Label(rules.transform,
                "<b>MAQSAD:</b> vaqt tugaguncha barcha nishon va jonzotlarni yo'q qiling.\n" +
                "<b>BOSHQARUV:</b> 1) polni skanerlang  2) maydonni joylashtiring\n" +
                "3) ekranga teging - o'q uchadi  4) telefonni yurib mo'ljal oling.",
                31, UITheme.Text, TextAnchor.MiddleLeft);
            rt.rectTransform.Stretch(34, 34, 14, 14);

            if (ARSupport.IsPreviewOnly)
            {
                var warn = UIFactory.Panel(home.transform, "ARWarning", UITheme.Danger.WithAlpha(0.3f), 30, false);
                warn.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(960, 120), new Vector2(0, -830), new Vector2(0.5f, 1f));
                var wt = UIFactory.Label(warn.transform, ARSupport.StatusMessage, 28, UITheme.Text);
                wt.rectTransform.Stretch(24, 24, 8, 8);
            }

            var col = UIFactory.Rect(home.transform, "Buttons");
            col.Place(new Vector2(0.5f, 0f), new Vector2(760, 820), new Vector2(0, 100), new Vector2(0.5f, 0f));
            UIFactory.VLayout(col, 26).childAlignment = TextAnchor.LowerCenter;
            UIFactory.Button(col, "O'YNASH", UITheme.Success, () => Show(levels), 64).Size(165);
            UIFactory.Button(col, "REYTING", UITheme.Primary, () => Show(board), 48).Size(130);
            UIFactory.Button(col, "QANDAY O'YNALADI", UITheme.PanelLight, () => Show(help), 44, UITheme.Text).Size(122);
            UIFactory.Button(col, "SOZLAMALAR", UITheme.PanelLight, () => Show(settings), 44, UITheme.Text).Size(122);
            UIFactory.Button(col, "CHIQISH", UITheme.Danger.WithAlpha(0.85f), Quit, 44, UITheme.Text).Size(122);

            var ver = UIFactory.Label(home.transform, $"v{Application.version}", 26, UITheme.Muted.WithAlpha(0.6f));
            ver.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(400, 50), new Vector2(0, 40));
        }

        void StartLevel(int index)
        {
            GameSession.LevelIndex = index;
            SceneFlow.Load(SceneNames.ARArena);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ level select

        void BuildLevels()
        {
            levels = UIFactory.Scrim(safe, "Levels").gameObject;
            levels.GetComponent<Image>().color = UITheme.Background.WithAlpha(0.6f);
            var card = UIFactory.Rect(levels.transform, "Card").Stretch(50, 50, 100, 80);
            var title = UIFactory.Label(card, "DARAJANI TANLANG", 70, UITheme.Primary, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Band(true, 120, 0);
            levelList = UIFactory.Rect(card, "List");
            levelList.Stretch(0, 0, 150, 170);
            UIFactory.VLayout(levelList, 34).childForceExpandHeight = true;
            var back = UIFactory.Button(card, "ORQAGA", UITheme.PanelLight, () => Show(home), 46, UITheme.Text);
            back.GetComponent<RectTransform>().Band(false, 130, 0, 120);
        }

        void RefreshLevels()
        {
            for (int i = levelList.childCount - 1; i >= 0; i--) Destroy(levelList.GetChild(i).gameObject);
            for (int i = 0; i < LevelCatalog.Count; i++) LevelCard(i);
        }

        void LevelCard(int index)
        {
            var L = LevelCatalog.Get(index);
            bool unlocked = ProgressStore.IsUnlocked(index);
            var panel = UIFactory.Panel(levelList, "Level" + L.number, UITheme.Panel, 44);
            UIFactory.Glow(panel, (unlocked ? L.accent : UITheme.Muted).WithAlpha(0.55f), 4);

            var badge = UIFactory.Image(panel.transform, "Badge", unlocked ? L.accent : UITheme.Muted, UITheme.Circle);
            badge.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(170, 170), new Vector2(40, 0), new Vector2(0, 0.5f));
            var num = UIFactory.Label(badge.transform, unlocked ? L.number.ToString() : "?", 90, UITheme.Dark, TextAnchor.MiddleCenter, FontStyle.Bold);
            num.rectTransform.Stretch();

            var name = UIFactory.Label(panel.transform, L.title, 50, unlocked ? UITheme.Text : UITheme.Muted, TextAnchor.UpperLeft, FontStyle.Bold);
            name.rectTransform.Stretch(240, 30, 34, 0);
            var info = UIFactory.Label(panel.transform,
                unlocked ? $"{L.tagline}\n{L.timeLimit:0} s  |  {L.lives} hayot  |  Rekord: {ProgressStore.GetBestScore(index)}"
                         : $"YOPIQ - avval {index}-darajani yuting",
                31, UITheme.Muted, TextAnchor.UpperLeft);
            info.rectTransform.Stretch(240, 30, 100, 0);

            var starRow = UIFactory.Rect(panel.transform, "Stars");
            starRow.Place(new Vector2(0, 0), new Vector2(240, 70), new Vector2(240, 26), new Vector2(0, 0));
            UIFactory.HLayout(starRow, 6).childForceExpandWidth = false;
            int stars = ProgressStore.GetStars(index);
            for (int s = 0; s < 3; s++)
            {
                var st = UIFactory.Image(starRow, "Star", s < stars ? UITheme.Accent : UITheme.Muted.WithAlpha(0.3f), UITheme.Star);
                st.Size(64, 64);
            }

            var play = UIFactory.Button(panel.transform, unlocked ? "O'YNASH" : "YOPIQ", unlocked ? UITheme.Success : UITheme.Muted,
                () => StartLevel(index), 40);
            play.GetComponent<RectTransform>().Place(new Vector2(1, 0), new Vector2(240, 110), new Vector2(-30, 26), new Vector2(1, 0));
            play.interactable = unlocked;
        }

        // ------------------------------------------------------------------ leaderboard

        void BuildBoard()
        {
            board = UIFactory.Scrim(safe, "Board").gameObject;
            var card = UIFactory.Panel(board.transform, "Card", UITheme.Panel, 44);
            card.rectTransform.Stretch(50, 50, 120, 100);
            var title = UIFactory.Label(card.transform, "REYTING", 70, UITheme.Primary, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Band(true, 130, 20);
            var list = UIFactory.VerticalScroll(card.transform, "List", out _);
            list.parent.GetComponent<RectTransform>().Stretch(50, 50, 160, 180);
            boardList = list;
            var back = UIFactory.Button(card.transform, "ORQAGA", UITheme.Primary, () => Show(home), 46);
            back.GetComponent<RectTransform>().Band(false, 120, 30, 160);
        }

        void RefreshBoard()
        {
            for (int i = boardList.childCount - 1; i >= 0; i--) Destroy(boardList.GetChild(i).gameObject);
            for (int lv = 0; lv < LevelCatalog.Count; lv++)
            {
                var L = LevelCatalog.Get(lv);
                UIFactory.Label(boardList, $"{L.number}-DARAJA: {L.title}", 40, L.accent, TextAnchor.MiddleLeft, FontStyle.Bold);
                var entries = ProgressStore.GetBoard(lv);
                if (entries.Count == 0)
                {
                    UIFactory.Label(boardList, "Hali natija yo'q", 32, UITheme.Muted, TextAnchor.MiddleLeft);
                    continue;
                }
                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    var row = UIFactory.Panel(boardList, "Row", i == 0 ? UITheme.Primary.WithAlpha(0.25f) : UITheme.PanelLight, 24, false);
                    row.Size(84);
                    var t = UIFactory.Label(row.transform, $"{i + 1}.   {e.score} ball   {new string('*', e.stars)}", 36,
                        UITheme.Text, TextAnchor.MiddleLeft, i == 0 ? FontStyle.Bold : FontStyle.Normal);
                    t.rectTransform.Stretch(30, 260, 0, 0);
                    var d = UIFactory.Label(row.transform, e.date, 28, UITheme.Muted, TextAnchor.MiddleRight);
                    d.rectTransform.Stretch(0, 30, 0, 0);
                }
            }
        }

        // ------------------------------------------------------------------ instructions

        void BuildHelp()
        {
            help = UIFactory.Scrim(safe, "Help").gameObject;
            var card = UIFactory.Panel(help.transform, "Card", UITheme.Panel, 44);
            card.rectTransform.Stretch(50, 50, 120, 100);
            var title = UIFactory.Label(card.transform, "QANDAY O'YNALADI", 60, UITheme.Primary, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Band(true, 130, 20);
            var list = UIFactory.VerticalScroll(card.transform, "Text", out _);
            list.parent.GetComponent<RectTransform>().Stretch(50, 50, 160, 180);
            Section(list, "1. BOSHLASH", "O'YNASH tugmasini bosing va darajani tanlang. Android kamera ruxsatini so'rasa - ruxsat bering.");
            Section(list, "2. SKANERLASH", "Kamerani polga yoki stolga qarating va telefonni sekin harakatlantiring. Topilgan sirt nuqtali to'r bilan ko'rinadi.");
            Section(list, "3. JOYLASHTIRISH", "STOL, XONA yoki POL o'lchamini tanlang. Yashil halqani sirtga qarating va ekranga teging - o'yin maydoni paydo bo'ladi.");
            Section(list, "4. OTISH", "Ekranga teging - energiya shari tekkan joyingizga uchadi. Sozlamalarda 'TELEFON HARAKATI' tanlansa, o'q ekran markazidagi mo'ljalga uchadi: telefonni burib nishonga oling. Maydon atrofida yurib, qulay burchak toping!");
            Section(list, "5. OBYEKTLAR",
                "<color=#FF4D4D>Nishon</color> - 100 ball (harakatlanuvchi 150)\n" +
                "<color=#66E055>Yashil jonzot</color> - yuradi, 150 ball\n" +
                "<color=#BBC4D6>Dubulg'ali jonzot</color> - 2 marta tegish kerak\n" +
                "<color=#E0A060>Qal'a</color> - buzing: yiqilgan jonzot 200 ball\n" +
                "<color=#FF40A0>Dron</color> - kristall tomon uchadi, 200 ball; yetib borsa -1 hayot\n" +
                "<color=#BBBBBB>Qora bomba</color> - TEGMANG: -1 hayot\n" +
                "<color=#FFC72E>Oltin tanga</color> - +50 ball va +3 soniya\n" +
                "<color=#FF6680>Yurak</color> - +1 hayot");
            Section(list, "6. G'ALABA VA MAG'LUBIYAT",
                "Vaqt tugaguncha barcha nishon va jonzotlarni yo'q qilsangiz - g'alaba. Vaqt tugasa yoki 3 hayot tugasa - o'yin tugaydi.\n" +
                "Yulduzlar: g'alaba uchun 1, hayot yo'qotmaslik uchun 1, vaqtning 30% qolishi uchun 1. Ketma-ket tegishlar KOMBO ko'paytuvchisini beradi (x2 gacha).");
            Section(list, "7. TUGMALAR", "II - pauza. QAYTA - darajani qaytadan boshlash. SURAT - skrinshotni galereyaga saqlash.");
            Section(list, "MASLAHAT", "Yorug' xonada va naqshli sirtda o'ynang. Yaltiroq yoki oq silliq pol yomon aniqlanadi.");
            var back = UIFactory.Button(card.transform, "ORQAGA", UITheme.Primary, () => Show(home), 46);
            back.GetComponent<RectTransform>().Band(false, 120, 30, 160);
        }

        static void Section(Transform parent, string head, string body)
        {
            // The parent VerticalLayoutGroup sizes each Text to its preferred (wrapped) height.
            UIFactory.Label(parent, head, 42, UITheme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Label(parent, body, 34, UITheme.Text, TextAnchor.UpperLeft);
        }
    }

    /// <summary>Slowly rotating 3D diorama behind the main menu (creatures, castle and targets).</summary>
    public class MenuShowcase : MonoBehaviour
    {
        public static void Create()
        {
            var root = new GameObject("MenuShowcase");
            root.AddComponent<MenuShowcase>();
            var arena = ModelFactory.Build(ModelId.ArenaPlatform);
            arena.transform.SetParent(root.transform, false);
            var items = new (ModelId id, Vector3 p, float s, float yaw)[]
            {
                (ModelId.EnergyCore, new Vector3(0, 0.04f, 0), 1.3f, 0),
                (ModelId.Creature, new Vector3(-0.35f, 0.04f, -0.45f), 1.6f, 20),
                (ModelId.ArmoredCreature, new Vector3(0.4f, 0.04f, -0.35f), 1.6f, -25),
                (ModelId.Target, new Vector3(-0.65f, 0.04f, 0.1f), 1.2f, 0),
                (ModelId.Target, new Vector3(0.65f, 0.04f, 0.25f), 1.2f, 0),
                (ModelId.Crate, new Vector3(0.12f, 0.04f, 0.55f), 1.2f, 10),
                (ModelId.Crate, new Vector3(0.32f, 0.04f, 0.55f), 1.2f, 0),
                (ModelId.Plank, new Vector3(0.22f, 0.21f, 0.55f), 1.2f, 0),
                (ModelId.Creature, new Vector3(0.22f, 0.25f, 0.55f), 1.2f, 0),
                (ModelId.Bomb, new Vector3(-0.2f, 0.04f, 0.65f), 1.2f, 0),
                (ModelId.Drone, new Vector3(0.1f, 0.55f, -0.1f), 1.4f, 0),
                (ModelId.Coin, new Vector3(-0.7f, 0.2f, -0.3f), 1.5f, 0),
            };
            foreach (var it in items)
            {
                var go = ModelFactory.Build(it.id);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = it.p;
                go.transform.localRotation = Quaternion.Euler(0, it.yaw, 0);
                go.transform.localScale = Vector3.one * it.s;
                if (it.id == ModelId.Creature || it.id == ModelId.ArmoredCreature) go.AddComponent<CreatureIdle>();
                if (it.id == ModelId.Drone) go.transform.GetChild(0).gameObject.AddComponent<Bobber>().Set(0.04f, 2f);
            }
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = UITheme.Background;
                cam.transform.SetPositionAndRotation(new Vector3(0, 1.25f, -2.5f), Quaternion.Euler(24f, 0, 0));
                cam.fieldOfView = 50f;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.38f, 0.34f, 0.5f);
        }

        void Update() => transform.Rotate(0, 12f * Time.deltaTime, 0);
    }
}
