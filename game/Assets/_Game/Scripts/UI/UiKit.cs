using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    // Shared look for menus: parchment cards with a dark rim and drop shadow, a red title ribbon,
    // raised "3D" buttons with a darker lip, and level pips. Everything is built from the round-rect
    // and circle sprites, so no image files are needed.
    public static class UiKit
    {
        public static readonly Color Parchment = Art.Hex("#FBEBCB");
        public static readonly Color ParchmentLight = Art.Hex("#FFF8EA");
        public static readonly Color Rim = Art.Hex("#6B3E1E");
        public static readonly Color RimLight = Art.Hex("#C9A27A");
        public static readonly Color Ink = Art.Hex("#4A2C14");
        public static readonly Color InkSoft = Art.Hex("#8A6A4F");
        public static readonly Color Green = Art.Hex("#43A047");
        public static readonly Color Blue = Art.Hex("#1E88E5");
        public static readonly Color Grey = Art.Hex("#A1938A");
        public static readonly Color Red = Art.Hex("#E53935");
        public static readonly Color Orange = Art.Hex("#F57C00");
        public static readonly Color Gold = Art.Hex("#FFC21A");

        public static Color Darken(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        // Card: shadow underneath, rim, then the fill. Returns the root to put content on.
        public static RectTransform Card(Transform parent, Vector2 pos, Vector2 size, Color fill, Color rim,
            Vector2? anchor = null, float border = 8f, float shadow = 10f)
        {
            var root = Ui.Rect("Card", parent, anchor ?? new Vector2(0.5f, 0.5f), pos, size);
            if (shadow > 0f) Stretch(Ui.Image(root, Sprites.RoundRect, new Color(0f, 0f, 0f, 0.28f), Vector2.zero, Vector2.zero), new Vector2(0f, -shadow), 0f);
            Stretch(Ui.Image(root, Sprites.RoundRect, rim, Vector2.zero, Vector2.zero), Vector2.zero, 0f);
            Stretch(Ui.Image(root, Sprites.RoundRect, fill, Vector2.zero, Vector2.zero), Vector2.zero, border);
            return root;
        }

        private static void Stretch(Image image, Vector2 offset, float inset)
        {
            var rt = image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset) + offset;
            rt.offsetMax = new Vector2(-inset, -inset) + offset;
        }

        public sealed class Button
        {
            public RectTransform Root;
            public Image Face, Lip, Gloss;

            public void SetColor(Color c)
            {
                Face.color = c;
                Lip.color = Darken(c, 0.62f);
            }
        }

        // Raised button: a darker lip below the face makes it read as pressable.
        public static Button Button3D(Transform parent, Vector2 pos, Vector2 size, Color color, Vector2? anchor = null, bool round = false)
        {
            Sprite sprite = round ? Sprites.Of(Sprites.Circle) : Sprites.RoundRect;
            var b = new Button { Root = Ui.Rect("Button", parent, anchor ?? new Vector2(0.5f, 0.5f), pos, size) };
            float lip = Mathf.Clamp(size.y * 0.08f, 5f, 10f);
            Ui.Image(b.Root, sprite, new Color(0f, 0f, 0f, 0.25f), new Vector2(0f, -lip - 4f), size);
            b.Lip = Ui.Image(b.Root, sprite, Darken(color, 0.62f), new Vector2(0f, -lip * 0.5f), size);
            b.Face = Ui.Image(b.Root, sprite, color, new Vector2(0f, lip * 0.5f), size - new Vector2(0f, round ? 0f : lip));
            b.Gloss = Ui.Image(b.Face.rectTransform, sprite, new Color(1f, 1f, 1f, 0.2f),
                new Vector2(0f, size.y * 0.18f), new Vector2(size.x * (round ? 0.6f : 1f) - 18f, size.y * 0.36f));
            return b;
        }

        // Red title ribbon with folded tails, for the top edge of a sheet.
        public static Text Ribbon(Transform parent, string text, Vector2 pos, float width, Vector2? anchor = null)
        {
            var root = Ui.Rect("Ribbon", parent, anchor ?? new Vector2(0.5f, 0.5f), pos, new Vector2(width, 110f));
            Color red = Art.Hex("#D63A2F"), dark = Art.Hex("#8E1F17");
            Ui.Image(root, Sprites.RoundRect, dark, new Vector2(-width * 0.5f + 20f, -22f), new Vector2(110f, 84f));
            Ui.Image(root, Sprites.RoundRect, dark, new Vector2(width * 0.5f - 20f, -22f), new Vector2(110f, 84f));
            Ui.Image(root, Sprites.RoundRect, new Color(0f, 0f, 0f, 0.25f), new Vector2(0f, -8f), new Vector2(width - 60f, 96f));
            Ui.Image(root, Sprites.RoundRect, red, Vector2.zero, new Vector2(width - 60f, 96f));
            Ui.Image(root, Sprites.RoundRect, new Color(1f, 1f, 1f, 0.16f), new Vector2(0f, 22f), new Vector2(width - 90f, 34f));
            var label = Ui.Label(root, text, 48, Color.white, new Vector2(0f, 2f), new Vector2(width - 90f, 96f));
            Ui.Outline(label, new Color(0.35f, 0.05f, 0.03f, 0.8f), 3f);
            return label;
        }

        // Row of level dots, left to right from pos.
        public static Image[] Pips(Transform parent, Vector2 pos, int count, float size = 24f, float gap = 32f)
        {
            var pips = new Image[count];
            for (int i = 0; i < count; i++)
                pips[i] = Ui.Image(parent, Sprites.Of(Sprites.Circle), Color.white, pos + new Vector2(i * gap, 0f), new Vector2(size, size));
            return pips;
        }

        public static void SetPips(Image[] pips, int level)
        {
            for (int i = 0; i < pips.Length; i++)
                pips[i].color = i < level ? Gold : new Color(0.42f, 0.25f, 0.12f, 0.25f);
        }

        public static readonly Color Paper = Art.Hex("#F6E3C1");
        public static readonly Color PaperRim = Art.Hex("#4A2A14");
        public static readonly Color HeaderColor = Art.Hex("#E8562A");
        public static readonly Color HeaderDark = Art.Hex("#9C2E12");

        // Orange title plate across the top of a sheet, with a round red close button. Returns the button.
        public static RectTransform SheetHeader(RectTransform sheet, string title, float width)
        {
            var head = Ui.Rect("Header", sheet, new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(width, 124f));
            Ui.Image(head, Sprites.RoundRect, HeaderDark, new Vector2(0f, -8f), new Vector2(width, 124f));
            Ui.Image(head, Sprites.RoundRect, HeaderColor, Vector2.zero, new Vector2(width, 120f));
            Ui.Image(head, Sprites.RoundRect, new Color(1f, 1f, 1f, 0.18f), new Vector2(0f, 30f), new Vector2(width - 40f, 44f));
            var label = Ui.Label(head, title, 60, Color.white, new Vector2(-30f, 2f), new Vector2(width - 230f, 110f));
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 32;
            label.resizeTextMaxSize = label.fontSize;
            Ui.Outline(label, HeaderDark, 4f);
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.3f, 0.08f, 0.02f, 0.8f);
            shadow.effectDistance = new Vector2(0f, -6f);
            var x = Button3D(head, new Vector2(-62f, 4f), new Vector2(104f, 104f), Red, new Vector2(1f, 0.5f), true);
            var xl = Ui.Label(x.Face.rectTransform, "X", 60, Color.white, new Vector2(0f, 2f), new Vector2(100f, 100f));
            Ui.Outline(xl, Art.Hex("#7F1010"), 3f);
            return x.Root;
        }

        // Touch test with a margin around the rect: thumbs are wider than buttons.
        public static bool Near(RectTransform r, Vector2 screen, float slop)
        {
            if (r == null || !r.gameObject.activeInHierarchy) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(r, screen, null, out Vector2 local)) return false;
            Rect rect = r.rect;
            return local.x >= rect.xMin - slop && local.x <= rect.xMax + slop && local.y >= rect.yMin - slop && local.y <= rect.yMax + slop;
        }
    }
}
