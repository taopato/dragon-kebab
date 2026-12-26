using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    // Bottom sheet listing the levelled upgrades; opens while the player stands at the smith's tent.
    // Rows the player cannot afford can be taken for free by watching a rewarded ad (with a cooldown).
    public sealed class UpgradePanel : MonoBehaviour
    {
        private const float AdCooldown = 120f;
        private const int Columns = 3;
        private const float CardW = 318f, CardH = 372f, GapX = 14f, GapY = 18f, GridTop = -300f;

        private RectTransform holder, sheet, close;
        private readonly List<Card> cards = new List<Card>();
        private readonly List<Tab> tabs = new List<Tab>();
        private UpgradeTab active = UpgradeTab.You;
        private float standAt = -10f;
        private bool dismissed, open;
        private float adUsedAt = -999f;
        private Hud hud;

        private sealed class Card
        {
            public UpgradeDef Def;
            public RectTransform Root, Glow;
            public UiKit.Button Button;
            public Image Coin, Play;
            public Image[] Segments;
            public Text Level, Effect, Price;
            public bool ViaAd;
        }

        private sealed class Tab
        {
            public UpgradeTab Id;
            public RectTransform Root;
            public RectTransform Badge;
        }

        public static UpgradePanel Create(Hud hud)
        {
            var p = new GameObject("UpgradePanel", typeof(RectTransform)).AddComponent<UpgradePanel>();
            p.hud = hud;
            p.holder = (RectTransform)p.transform;
            p.holder.SetParent(hud.Safe, false);
            p.holder.anchorMin = Vector2.zero; p.holder.anchorMax = Vector2.one; p.holder.offsetMin = p.holder.offsetMax = Vector2.zero;
            return p;
        }

        private static readonly Color Track = Art.Hex("#5A3A22"), CardFill = Art.Hex("#FFF9EE");
        private static readonly Color NextValue = Art.Hex("#2E9E3E");

        // The sheet is rebuilt on every open and tab switch: cards depend on what is unlocked.
        private void Build()
        {
            if (sheet != null) Destroy(sheet.gameObject);
            cards.Clear();
            tabs.Clear();
            var defs = Game.I.Upgrades.Defs.FindAll(d => d.Tab == active && d.Visible());
            int lines = Mathf.Max(1, (defs.Count + Columns - 1) / Columns);
            float height = -GridTop + lines * (CardH + GapY) + 26f;

            // Sheet: dark rim, warm paper, a lighter band at the top for depth.
            sheet = UiKit.Card(holder, Vector2.zero, new Vector2(1050f, height), UiKit.Paper, UiKit.PaperRim, new Vector2(0.5f, 0f), 10f, 16f);
            sheet.pivot = new Vector2(0.5f, 0f);
            sheet.anchoredPosition = new Vector2(0f, 20f);
            var band = Ui.Image(sheet, Sprites.RoundRect, new Color(1f, 1f, 1f, 0.35f), new Vector2(0f, -150f), new Vector2(1010f, 120f), new Vector2(0.5f, 1f));
            band.raycastTarget = false;

            close = UiKit.SheetHeader(sheet, Loc.T("up.title"), 1030f);

            // Tabs: a dark track with the selected segment raised in gold.
            var track = Ui.Image(sheet, Sprites.RoundRect, Track, new Vector2(0f, -196f), new Vector2(990f, 96f), new Vector2(0.5f, 1f)).rectTransform;
            Ui.Image(track, Sprites.RoundRect, new Color(0f, 0f, 0f, 0.25f), new Vector2(0f, 4f), new Vector2(978f, 84f));
            string[] keys = { "tab.you", "tab.crew", "tab.shop" };
            Texture2D[] icons = { Sprites.SwordIcon, Sprites.ChefHatIcon, Sprites.KebabIcon };
            for (int i = 0; i < 3; i++)
            {
                var id = (UpgradeTab)i;
                bool on = id == active;
                var t = new Tab { Id = id };
                t.Root = Ui.Rect("Tab", track, new Vector2(0.5f, 0.5f), new Vector2(-326f + i * 326f, 0f), new Vector2(318f, 84f));
                if (on)
                {
                    var b = UiKit.Button3D(t.Root, Vector2.zero, new Vector2(318f, 84f), UiKit.Gold);
                    b.Root.anchoredPosition = new Vector2(0f, 4f);
                }
                Ui.Image(t.Root, Sprites.Of(icons[i]), on ? Color.white : new Color(1f, 1f, 1f, 0.55f), new Vector2(-92f, on ? 6f : 0f), new Vector2(58f, 58f));
                var label = Ui.Label(t.Root, Loc.T(keys[i]), 44, on ? UiKit.Ink : Art.Hex("#E9D3B3"), new Vector2(28f, on ? 6f : 0f), new Vector2(200f, 80f));
                if (!on) Ui.Outline(label, new Color(0f, 0f, 0f, 0.35f), 2f);
                t.Badge = Ui.Image(t.Root, Sprites.Of(Sprites.Circle), UiKit.Red, new Vector2(140f, 34f), new Vector2(42f, 42f)).rectTransform;
                Ui.Outline(t.Badge.GetComponent<Image>(), Color.white, 3f);
                Ui.Label(t.Badge, "!", 32, Color.white, new Vector2(0f, 1f), new Vector2(42f, 42f));
                tabs.Add(t);
            }

            for (int i = 0; i < defs.Count; i++)
            {
                int col = i % Columns, line = i / Columns;
                int inLine = Mathf.Min(Columns, defs.Count - line * Columns);
                float x0 = -(inLine - 1) * (CardW + GapX) * 0.5f;
                cards.Add(BuildCard(defs[i], new Vector2(x0 + col * (CardW + GapX), GridTop - line * (CardH + GapY) - CardH * 0.5f)));
            }
        }

        private Card BuildCard(UpgradeDef d, Vector2 pos)
        {
            var c = new Card { Def = d };
            c.Root = UiKit.Card(sheet, pos, new Vector2(CardW, CardH), CardFill, Art.Hex("#B98A5E"), new Vector2(0.5f, 1f), 6f, 8f);
            // Icon on a warm glow.
            Ui.Image(c.Root, Sprites.RoundRect, Art.Hex("#FBE7C4"), new Vector2(0f, 92f), new Vector2(CardW - 24f, 150f));
            c.Glow = Ui.Image(c.Root, Sprites.Of(Sprites.Glow), Art.Hex("#FFD36B"), new Vector2(0f, 94f), new Vector2(210f, 210f)).rectTransform;
            Ui.Image(c.Root, Sprites.Of(d.Icon != null ? d.Icon : Sprites.Circle), Color.white, new Vector2(0f, 94f), new Vector2(130f, 130f));
            // Level pill in the corner.
            var pill = Ui.Image(c.Root, Sprites.RoundRect, Track, new Vector2(-CardW * 0.5f + 62f, 150f), new Vector2(96f, 44f)).rectTransform;
            c.Level = Ui.Label(pill, "", 28, Color.white, new Vector2(0f, 1f), new Vector2(96f, 44f));
            // Name and the change it makes (next value in green).
            var name = Ui.Label(c.Root, d.Name, 32, UiKit.Ink, new Vector2(0f, -6f), new Vector2(CardW - 20f, 44f));
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 18;
            name.resizeTextMaxSize = name.fontSize;
            c.Effect = Ui.Label(c.Root, "", 25, UiKit.InkSoft, new Vector2(0f, -46f), new Vector2(CardW - 24f, 36f));
            c.Effect.supportRichText = true;
            c.Effect.horizontalOverflow = HorizontalWrapMode.Wrap;
            c.Effect.resizeTextForBestFit = true;
            c.Effect.resizeTextMinSize = 14;
            c.Effect.resizeTextMaxSize = c.Effect.fontSize;
            // Segmented level bar.
            int n = d.Max;
            float segW = Mathf.Min(48f, (CardW - 50f - (n - 1) * 6f) / n);
            float sx = -((n - 1) * (segW + 6f)) * 0.5f;
            Ui.Image(c.Root, Sprites.RoundRect, new Color(0.3f, 0.18f, 0.08f, 0.18f), new Vector2(0f, -86f), new Vector2(n * (segW + 6f) + 10f, 26f));
            c.Segments = new Image[n];
            for (int k = 0; k < n; k++)
                c.Segments[k] = Ui.Image(c.Root, Sprites.RoundRect, Color.white, new Vector2(sx + k * (segW + 6f), -86f), new Vector2(segW, 16f));
            // Price button across the bottom.
            c.Button = UiKit.Button3D(c.Root, new Vector2(0f, -140f), new Vector2(CardW - 30f, 88f), UiKit.Green);
            var face = c.Button.Face.rectTransform;
            c.Coin = Ui.Image(face, Sprites.Of(Sprites.Bill), Color.white, new Vector2(-70f, 0f), new Vector2(64f, 40f));
            c.Play = Ui.Image(face, Sprites.Of(Sprites.Play), Color.white, new Vector2(-82f, 0f), new Vector2(54f, 54f));
            c.Price = Ui.Label(face, "", 44, Color.white, new Vector2(26f, 2f), new Vector2(180f, 80f));
            Ui.Outline(c.Price, new Color(0f, 0f, 0f, 0.4f), 3f);
            return c;
        }

        private void Refresh()
        {
            var up = Game.I.Upgrades;
            int money = Game.I.Economy.Money;
            bool adReady = AdService.RewardedReady && Time.unscaledTime - adUsedAt > AdCooldown;
            foreach (var t in tabs)
                t.Badge.gameObject.SetActive(t.Id != active && up.AnyAffordable(t.Id));
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.06f;
            foreach (var c in cards)
            {
                int level = up.Level(c.Def);
                bool max = up.IsMax(c.Def);
                int price = up.Price(c.Def);
                bool afford = !max && money >= price;
                c.Level.text = max ? Loc.T("up.max") : Loc.F("up.lv", level + 1);
                for (int k = 0; k < c.Segments.Length; k++)
                    c.Segments[k].color = k < level ? (max ? UiKit.Gold : Art.Hex("#4CAF50")) : new Color(1f, 1f, 1f, 0.7f);
                c.Effect.text = max ? Loc.T("eff.max") : Highlight(c.Def.Effect(level));
                c.ViaAd = !max && !afford && adReady;
                c.Coin.enabled = !max && !c.ViaAd;
                c.Play.enabled = c.ViaAd;
                c.Price.text = max ? Loc.T("up.max") : c.ViaAd ? Loc.T("ad.watch") : Ui.Money(price);
                c.Price.fontSize = c.ViaAd ? 26 : 38;
                c.Price.rectTransform.anchoredPosition = new Vector2(max ? 0f : 26f, 2f);
                c.Button.SetColor(max ? Art.Hex("#C9A46A") : afford ? UiKit.Green : c.ViaAd ? UiKit.Blue : UiKit.Grey);
                c.Glow.localScale = Vector3.one * (afford ? pulse : 0.9f);
                c.Glow.GetComponent<Image>().color = afford ? Art.Hex("#FFD36B") : new Color(1f, 0.86f, 0.55f, 0.45f);
            }
        }

        // "Speed 100% → 110%": the part after the arrow (what you get) in green.
        private static string Highlight(string effect)
        {
            int k = effect.IndexOf('→');
            if (k < 0) return effect;
            return effect.Substring(0, k) + "<color=#2E9E3E>→" + effect.Substring(k + 1) + "</color>";
        }

        public bool Tap(Vector2 screen)
        {
            if (!open) return false;
            if (UiKit.Near(close, screen, 30f)) { dismissed = true; Show(false); return true; }
            foreach (var t in tabs)
            {
                if (!UiKit.Near(t.Root, screen, 10f)) continue;
                if (t.Id != active)
                {
                    active = t.Id;
                    Build();
                    Refresh();
                    Sfx.Play(Sfx.Pick, 0.35f, 1.1f);
                }
                return true;
            }
            foreach (var c in cards)
            {
                // The whole card buys, not only the price button: a thumb is wider than the button.
                if (!RectTransformUtility.RectangleContainsScreenPoint(c.Root, screen, null)) continue;
                var up = Game.I.Upgrades;
                if (up.IsMax(c.Def)) return true;
                if (c.ViaAd)
                {
                    var def = c.Def;
                    AdService.ShowRewarded(ok =>
                    {
                        if (!ok) { hud.Toast(Loc.T("ad.notready")); return; }
                        adUsedAt = Time.unscaledTime;
                        if (up.Buy(def, true)) hud.Toast(Loc.T("ad.free.got"));
                        Refresh();
                    });
                }
                else if (up.Buy(c.Def, false))
                {
                    Tween.Pop(c.Root, 0.08f, 0.2f, Vector3.one);
                    Art.Burst(Game.I.Player.transform.position + Vector3.up * 1.5f, Art.Hex("#FFD54F"), 20, 0.25f, 4f, 0.8f, 1f);
                }
                else Tween.Pop(c.Button.Root, 0.1f, 0.15f, Vector3.one);
                Refresh();
                return true;
            }
            return sheet != null && RectTransformUtility.RectangleContainsScreenPoint(sheet, screen, null);
        }

        public void StandingOn() => standAt = Time.time;
        public bool IsOpen => open;
        internal void Dismiss() { dismissed = true; Show(false); }

        private void Show(bool show)
        {
            open = show;
            if (!show) { if (sheet != null) sheet.gameObject.SetActive(false); return; }
            // Open on a tab that has something to buy, if the last one has nothing.
            var up = Game.I.Upgrades;
            var dev = Game.Dev;
            if (dev != null && dev.UpgradeTab >= 0) active = (UpgradeTab)dev.UpgradeTab;
            else if (!up.AnyAffordable(active))
                for (int i = 0; i < 3; i++)
                    if (up.AnyAffordable((UpgradeTab)i)) { active = (UpgradeTab)i; break; }
            Build();
            Refresh();
            Tween.ScaleIn(sheet, Vector3.one, 0.25f);
            Sfx.Play(Sfx.Pick, 0.4f, 0.8f);
        }

        private void Update()
        {
            bool standing = Time.time - standAt < 0.3f;
            if (!standing) dismissed = false;
            if (standing && !open && !dismissed) Show(true);
            else if (!standing && open) Show(false);
            if (open) Refresh();
        }
    }
}
