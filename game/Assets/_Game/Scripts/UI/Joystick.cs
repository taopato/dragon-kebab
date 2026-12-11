using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DragonKebab
{
    // Floating joystick: appears where the finger lands. WASD/arrow keys work in the editor.
    public sealed class Joystick : MonoBehaviour
    {
        public static Vector2 Value;
        public static bool Touching;
        public static System.Func<Vector2, bool> BlocksStart;   // HUD buttons swallow touches that start on them

        private RectTransform canvasRect, baseRt, knob;
        private CanvasGroup group;
        private bool active;
        private Vector2 origin;
        private const float Radius = 120f;

        public static Joystick Create(RectTransform canvas)
        {
            var g = new GameObject("Joystick", typeof(RectTransform));
            g.transform.SetParent(canvas, false);
            var j = g.AddComponent<Joystick>();
            j.canvasRect = canvas;
            var rt = (RectTransform)g.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            j.group = g.AddComponent<CanvasGroup>();
            j.group.blocksRaycasts = false;
            j.baseRt = Ui.Image(g.transform, Sprites.Of(Sprites.Circle), new Color(1, 1, 1, 0.28f), Vector2.zero, new Vector2(Radius * 2.2f, Radius * 2.2f)).rectTransform;
            var ring = Ui.Image(j.baseRt, Sprites.Of(Sprites.Ring), new Color(1, 1, 1, 0.85f), Vector2.zero, new Vector2(Radius * 2.2f, Radius * 2.2f));
            j.knob = Ui.Image(j.baseRt, Sprites.Of(Sprites.Circle), new Color(1, 1, 1, 0.95f), Vector2.zero, new Vector2(Radius * 0.95f, Radius * 0.95f)).rectTransform;
            j.baseRt.anchorMin = j.baseRt.anchorMax = Vector2.zero;
            j.group.alpha = 0f;
            return j;
        }

        private static bool Pointer(out Vector2 pos)
        {
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                pos = touch.primaryTouch.position.ReadValue();
                return true;
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed)
            {
                pos = mouse.position.ReadValue();
                return true;
            }
            pos = default;
            return false;
        }

        private void Update()
        {
            bool pressed = Pointer(out Vector2 screen);
            if (pressed && !active && !Touching)
            {
                Touching = true;
                if (BlocksStart == null || !BlocksStart(screen))
                {
                    active = true;
                    origin = screen;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
                    baseRt.anchoredPosition = local + canvasRect.rect.size * 0.5f;
                    knob.anchoredPosition = Vector2.zero;
                }
            }
            if (!pressed) { Touching = false; active = false; }

            Vector2 v = Vector2.zero;
            if (active)
            {
                float scale = canvasRect.lossyScale.x;
                Vector2 delta = (screen - origin) / Mathf.Max(0.0001f, scale);
                Vector2 clamped = Vector2.ClampMagnitude(delta, Radius);
                knob.anchoredPosition = clamped;
                v = clamped / Radius;
                if (v.magnitude < 0.12f) v = Vector2.zero;
            }
            var kb = Keyboard.current;
            if (kb != null)
            {
                Vector2 k = new Vector2(
                    (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0),
                    (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0));
                if (k != Vector2.zero) v = k.normalized;
            }
            Value = v;
            group.alpha = Mathf.MoveTowards(group.alpha, active ? 1f : 0f, Time.unscaledDeltaTime * 8f);
        }
    }
}
