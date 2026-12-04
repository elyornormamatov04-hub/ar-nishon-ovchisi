using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ARTargetHunter
{
    /// <summary>
    /// Builds uGUI elements in code with a consistent style. All screens of the game are created
    /// through these helpers, so the look is uniform and every button is wired at creation time.
    /// Reference resolution is 1080×1920 (portrait).
    /// </summary>
    public static class UIFactory
    {
        public static Canvas CreateCanvas(string name, int sortingOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            EnsureEventSystem();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null || UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            var module = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        // ---------- Layout helpers ----------

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Anchors to a single point (0..1) with a fixed size and offset.</summary>
        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 size, Vector2 offset, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = offset;
            return rt;
        }

        /// <summary>Stretches horizontally, anchored to top or bottom with a fixed height.</summary>
        public static RectTransform Band(this RectTransform rt, bool top, float height, float inset = 0, float side = 0)
        {
            float y = top ? 1 : 0;
            rt.anchorMin = new Vector2(0, y); rt.anchorMax = new Vector2(1, y);
            rt.pivot = new Vector2(0.5f, y);
            rt.sizeDelta = new Vector2(-side * 2, height);
            rt.anchoredPosition = new Vector2(0, top ? -inset : inset);
            return rt;
        }

        public static VerticalLayoutGroup VLayout(RectTransform rt, float spacing, RectOffset padding = null, bool fit = false)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = padding ?? new RectOffset(0, 0, 0, 0);
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            if (fit)
            {
                var f = rt.gameObject.AddComponent<ContentSizeFitter>();
                f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            return v;
        }

        public static HorizontalLayoutGroup HLayout(RectTransform rt, float spacing, RectOffset padding = null)
        {
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = padding ?? new RectOffset(0, 0, 0, 0);
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = true; h.childForceExpandHeight = true;
            return h;
        }

        public static LayoutElement Size(this Component c, float preferredHeight = -1, float preferredWidth = -1, float flexibleWidth = -1)
        {
            if (!c.TryGetComponent<LayoutElement>(out var le)) le = c.gameObject.AddComponent<LayoutElement>();
            if (preferredHeight >= 0) { le.preferredHeight = preferredHeight; le.minHeight = preferredHeight; }
            if (preferredWidth >= 0) { le.preferredWidth = preferredWidth; le.minWidth = preferredWidth; }
            if (flexibleWidth >= 0) le.flexibleWidth = flexibleWidth;
            return le;
        }

        // ---------- Elements ----------

        public static Image Image(Transform parent, string name, Color color, Sprite sprite = null, bool raycast = false)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        /// <summary>Rounded panel. Set <paramref name="blockInput"/> for modal panels.</summary>
        public static Image Panel(Transform parent, string name, Color color, int radius = 36, bool blockInput = true)
            => Image(parent, name, color, UITheme.Rounded(radius), blockInput);

        /// <summary>Full-screen dark overlay that also blocks touches to the game behind it.</summary>
        public static Image Scrim(Transform parent, string name = "Scrim")
        {
            var img = Image(parent, name, UITheme.Scrim, null, true);
            img.rectTransform.Stretch();
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(parent, "Text");
            var t = rt.gameObject.AddComponent<Text>();
            t.font = UITheme.Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            return t;
        }

        public static Shadow Glow(Graphic g, Color c, float distance = 3f)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = c;
            o.effectDistance = new Vector2(distance, -distance);
            return o;
        }

        /// <summary>Rounded button with label, press animation and click sound.</summary>
        public static Button Button(Transform parent, string label, Color color, Action onClick,
            int fontSize = 44, Color? textColor = null, int radius = 34)
        {
            var img = Image(parent, "Button_" + label, color, UITheme.Rounded(radius), true);
            var btn = img.gameObject.AddComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 1f, 1f, 0.95f);
            cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            cb.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.6f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            var txt = Label(img.transform, label, fontSize, textColor ?? UITheme.Dark, TextAnchor.MiddleCenter, FontStyle.Bold);
            txt.rectTransform.Stretch(12, 12, 6, 6);
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 18;
            txt.resizeTextMaxSize = fontSize;
            img.gameObject.AddComponent<ButtonFeedback>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        public static void SetLabel(this Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        /// <summary>Settings row: label on the left, ON/OFF pill on the right.</summary>
        public static Button SwitchRow(Transform parent, string label, Func<bool> get, Action<bool> set)
        {
            var row = Panel(parent, "Row_" + label, UITheme.PanelLight, 28, false);
            row.Size(110);
            var t = Label(row.transform, label, 40, UITheme.Text, TextAnchor.MiddleLeft);
            t.rectTransform.Stretch(36, 260, 0, 0);
            UnityEngine.UI.Button pill = null;
            pill = Button(row.transform, "", UITheme.Success, () =>
            {
                set(!get());
                Refresh();
            }, 36, UITheme.Dark, 30);
            pill.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(200, 74), new Vector2(-28, 0));
            void Refresh()
            {
                bool on = get();
                pill.GetComponent<Image>().color = on ? UITheme.Success : UITheme.Muted.WithAlpha(0.6f);
                pill.SetLabel(on ? "YONIQ" : "O'CHIQ");
            }
            Refresh();
            return pill;
        }

        /// <summary>Settings row with a horizontal slider (0..1).</summary>
        public static Slider SliderRow(Transform parent, string label, float value, Action<float> onChange)
        {
            var row = Panel(parent, "Row_" + label, UITheme.PanelLight, 28, false);
            row.Size(110);
            var t = Label(row.transform, label, 40, UITheme.Text, TextAnchor.MiddleLeft);
            t.rectTransform.Stretch(36, 460, 0, 0);

            var root = Rect(row.transform, "Slider").Place(new Vector2(1, 0.5f), new Vector2(400, 60), new Vector2(-36, 0));
            var slider = root.gameObject.AddComponent<Slider>();
            var bg = Image(root, "Background", UITheme.Dark, UITheme.Rounded(14), true);
            bg.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            bg.rectTransform.anchorMin = new Vector2(0, 0.35f); bg.rectTransform.anchorMax = new Vector2(1, 0.65f);
            bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;
            var fillArea = Rect(root, "Fill Area");
            fillArea.anchorMin = new Vector2(0, 0.35f); fillArea.anchorMax = new Vector2(1, 0.65f);
            fillArea.offsetMin = new Vector2(10, 0); fillArea.offsetMax = new Vector2(-10, 0);
            var fill = Image(fillArea, "Fill", UITheme.Primary, UITheme.Rounded(14));
            fill.rectTransform.Stretch();
            var handleArea = Rect(root, "Handle Area").Stretch(20, 20, 0, 0);
            var handle = Image(handleArea, "Handle", Color.white, UITheme.Circle, true);
            handle.rectTransform.sizeDelta = new Vector2(56, 0);
            handle.rectTransform.anchorMin = new Vector2(0, 0); handle.rectTransform.anchorMax = new Vector2(0, 1);
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0; slider.maxValue = 1;
            slider.value = value;
            slider.onValueChanged.AddListener(v => onChange(v));
            return slider;
        }

        /// <summary>Row of mutually exclusive options (e.g. arena size).</summary>
        public static void SegmentRow(Transform parent, string label, string[] options, Func<int> get, Action<int> set)
        {
            var row = Panel(parent, "Row_" + label, UITheme.PanelLight, 28, false);
            row.Size(190);
            var t = Label(row.transform, label, 40, UITheme.Text, TextAnchor.UpperLeft);
            t.rectTransform.Stretch(36, 36, 18, 100);
            var strip = Rect(row.transform, "Options");
            strip.anchorMin = new Vector2(0, 0); strip.anchorMax = new Vector2(1, 0);
            strip.pivot = new Vector2(0.5f, 0);
            strip.sizeDelta = new Vector2(-48, 84); strip.anchoredPosition = new Vector2(0, 20);
            HLayout(strip, 14);
            var buttons = new UnityEngine.UI.Button[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                int idx = i;
                buttons[i] = Button(strip, options[i], UITheme.Muted, () => { set(idx); Refresh(); }, 34, UITheme.Dark, 26);
            }
            void Refresh()
            {
                int cur = get();
                for (int i = 0; i < buttons.Length; i++)
                    buttons[i].GetComponent<Image>().color = i == cur ? UITheme.Primary : UITheme.Muted.WithAlpha(0.55f);
            }
            Refresh();
        }

        /// <summary>Horizontally scrolling strip; returns the content transform to add items to.</summary>
        public static RectTransform HorizontalScroll(Transform parent, string name, float itemSpacing, out ScrollRect scroll)
        {
            var view = Rect(parent, name);
            var mask = view.gameObject.AddComponent<RectMask2D>();
            mask.padding = Vector4.zero;
            var bg = view.gameObject.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.001f); // receives drag events
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = true; scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 30;
            var content = Rect(view, "Content");
            content.anchorMin = new Vector2(0, 0); content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 0.5f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var h = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = itemSpacing;
            h.padding = new RectOffset(20, 20, 10, 10);
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.viewport = view;
            return content;
        }

        /// <summary>Vertically scrolling area for long content (instructions).</summary>
        public static RectTransform VerticalScroll(Transform parent, string name, out ScrollRect scroll)
        {
            var view = Rect(parent, name);
            view.gameObject.AddComponent<RectMask2D>();
            var bg = view.gameObject.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.001f);
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true;
            scroll.scrollSensitivity = 30;
            var content = Rect(view, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            VLayout(content, 24, new RectOffset(8, 8, 8, 40), true);
            scroll.content = content;
            scroll.viewport = view;
            return content;
        }
    }

    /// <summary>Small press "squash" and click sound for every button.</summary>
    public class ButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        Vector3 baseScale = Vector3.one;
        void Awake() => baseScale = transform.localScale;
        public void OnPointerDown(PointerEventData e) => transform.localScale = baseScale * 0.94f;
        public void OnPointerUp(PointerEventData e) => transform.localScale = baseScale;
        public void OnPointerClick(PointerEventData e)
        {
            var b = GetComponent<Button>();
            if (b != null && b.interactable) SoundManager.Play(Sfx.Click);
        }
        void OnDisable() => transform.localScale = baseScale;
    }
}
