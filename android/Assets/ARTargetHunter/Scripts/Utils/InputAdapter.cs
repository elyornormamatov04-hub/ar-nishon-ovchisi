using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using ETouchPhase = UnityEngine.InputSystem.TouchPhase;
#endif

namespace ARTargetHunter
{
    public enum PointerPhase { Began, Moved, Stationary, Ended }

    public struct PointerSample
    {
        public int id;
        public Vector2 position;
        public Vector2 delta;
        public PointerPhase phase;
    }

    /// <summary>
    /// One input API for touch (device) and mouse (Unity Editor), working with either the new
    /// Input System or the legacy Input Manager, whichever the project has enabled.
    /// </summary>
    public static class InputAdapter
    {
        static readonly List<PointerSample> samples = new List<PointerSample>();
        static readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        static int lastFrame = -1;
        static bool mouseWasDown;
        static Vector2 lastMouse;
        const int MouseId = -100;

        public static IReadOnlyList<PointerSample> Pointers { get { Refresh(); return samples; } }

        /// <summary>Mouse wheel delta (Editor only, used for scaling in builder mode).</summary>
        public static float Scroll
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;
#else
                return Input.mouseScrollDelta.y;
#endif
            }
        }

        /// <summary>Mouse movement while the right button is held (Editor camera orbit in Preview mode).</summary>
        public static Vector2 RightDragDelta
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current;
                return m != null && m.rightButton.isPressed ? m.delta.ReadValue() : Vector2.zero;
#else
                return Input.GetMouseButton(1) ? new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 20f : Vector2.zero;
#endif
            }
        }

        /// <summary>Android back button / Escape key.</summary>
        public static bool BackPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }

        static void Refresh()
        {
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            samples.Clear();
#if ENABLE_INPUT_SYSTEM
            if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable();
            foreach (var t in ETouch.activeTouches)
            {
                samples.Add(new PointerSample
                {
                    id = t.touchId, position = t.screenPosition, delta = t.delta, phase = Map(t.phase)
                });
            }
            if (samples.Count == 0 && Mouse.current != null)
                AddMouse(Mouse.current.leftButton.isPressed, Mouse.current.position.ReadValue());
#else
            Input.simulateMouseWithTouches = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                samples.Add(new PointerSample
                {
                    id = t.fingerId, position = t.position, delta = t.deltaPosition, phase = Map(t.phase)
                });
            }
            if (samples.Count == 0 && Input.mousePresent)
                AddMouse(Input.GetMouseButton(0), Input.mousePosition);
#endif
        }

        static void AddMouse(bool down, Vector2 pos)
        {
            var s = new PointerSample { id = MouseId, position = pos, delta = pos - lastMouse };
            if (down && !mouseWasDown) { s.phase = PointerPhase.Began; s.delta = Vector2.zero; samples.Add(s); }
            else if (down) { s.phase = s.delta.sqrMagnitude > 0.01f ? PointerPhase.Moved : PointerPhase.Stationary; samples.Add(s); }
            else if (mouseWasDown) { s.phase = PointerPhase.Ended; samples.Add(s); }
            mouseWasDown = down;
            lastMouse = pos;
        }

#if ENABLE_INPUT_SYSTEM
        static PointerPhase Map(ETouchPhase p) => p switch
        {
            ETouchPhase.Began => PointerPhase.Began,
            ETouchPhase.Moved => PointerPhase.Moved,
            ETouchPhase.Stationary => PointerPhase.Stationary,
            _ => PointerPhase.Ended
        };
#else
        static PointerPhase Map(UnityEngine.TouchPhase p) => p switch
        {
            UnityEngine.TouchPhase.Began => PointerPhase.Began,
            UnityEngine.TouchPhase.Moved => PointerPhase.Moved,
            UnityEngine.TouchPhase.Stationary => PointerPhase.Stationary,
            _ => PointerPhase.Ended
        };
#endif

        /// <summary>True if a UI element (button, panel…) is under the screen position.</summary>
        public static bool IsOverUI(Vector2 screenPos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var data = new PointerEventData(es) { position = screenPos };
            uiHits.Clear();
            es.RaycastAll(data, uiHits);
            return uiHits.Count > 0;
        }

        /// <summary>Returns the first pointer that began this frame and is not over UI.</summary>
        public static bool TryGetWorldTap(out PointerSample tap)
        {
            foreach (var p in Pointers)
            {
                if (p.phase == PointerPhase.Began && !IsOverUI(p.position)) { tap = p; return true; }
            }
            tap = default;
            return false;
        }
    }
}
