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

        private RectTransform sheet, close;
        private Text title;
        private readonly List<Row> rows = new List<Row>();
        private float standAt = -10f;
        private bool dismissed, open;
        private float adUsedAt = -999f;
        private Hud hud;

        private sealed class Row
        {
            public UpgradeDef Def;
            public RectTransform Root, Button;
            public Image ButtonBg, Icon, Coin, Play;
            public Text Name, Level, Effect, Price;
            public bool ViaAd;
        }

        public static UpgradePanel Create(Hud hud)
        {
            var p = new GameObject("UpgradePanel", typeof(RectTransform)).AddComponent<UpgradePanel>();
            p.hud = hud;
            var holder = (RectTransform)p.transform;
            holder.SetParent(hud.Safe, false);
            holder.anchorMin = Vector2.zero; holder.anchorMax = Vector2.one; holder.offsetMin = holder.offsetMax = Vector2.zero;
            p.sheet = Ui.Rect("Sheet", holder, Vector2.zero, Vector2.zero, Vector2.zero);
            p.sheet.anchorMin = new Vector2(0f, 0f);
            p.sheet.anchorMax = new Vector2(1f, 0f);
            p.sheet.pivot = new Vector2(0.5f, 0f);
            p.sheet.anchoredPosition = new Vector2(0, 20);
            p.sheet.sizeDelta = new Vector2(-40, 1180);
            var bg = p.sheet.gameObject.AddComponent<Image>();
            bg.sprite = Sprites.RoundRect;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.16f, 0.12f, 0.1f, 0.95f);
            bg.raycastTarget = false;
            p.title = Ui.Label(p.sheet, Loc.T("up.title"), 52, Art.Hex("#FFE082"), new Vector2(-70, -70), new Vector2(800, 80), new Vector2(0.5f, 1f));
            p.close = Ui.Image(p.sheet, Sprites.Of(Sprites.Circle), Art.Hex("#E53935"), new Vector2(-80, -72), new Vector2(118, 118), new Vector2(1f, 1f)).rectTransform;
            Ui.Label(p.close, "X", 60, Color.white, Vector2.zero, new Vector2(110, 110));
            p.sheet.gameObject.SetActive(false);
            return p;
        }

        public void StandingOn() => standAt = Time.time;
        public bool IsOpen => open;

        private void BuildRows()
        {
            foreach (var r in rows) Destroy(r.Root.gameObject);
            rows.Clear();
            float y = -160f;
            foreach (var d in Game.I.Upgrades.Defs)
            {
                if (!d.Visible()) continue;
                var row = new Row { Def = d };
                row.Root = Ui.Image(sheet, Sprites.RoundRect, new Color(1f, 0.97f, 0.9f, 0.1f), new Vector2(0, y), new Vector2(980, 122), new Vector2(0.5f, 1f)).rectTransform;
                var iconBg = Ui.Image(row.Root, Sprites.Of(Sprites.Circle), new Color(1f, 1f, 1f, 0.12f), new Vector2(-415, 0), new Vector2(108, 108));
                row.Icon = Ui.Image(row.Root, d.Icon != null ? Sprite.Create(d.Icon, new Rect(0, 0, d.Icon.width, d.Icon.height), new Vector2(0.5f, 0.5f)) : Sprites.Of(Sprites.Circle), d.IconTint, new Vector2(-415, 0), new Vector2(100, 100));
                row.Name = Ui.Label(row.Root, d.Name, 40, Color.white, new Vector2(-340, 24), new Vector2(420, 50), null, TextAnchor.MiddleLeft);
                row.Name.rectTransform.pivot = new Vector2(0f, 0.5f);
                row.Level = Ui.Label(row.Root, "", 30, Art.Hex("#FFD54F"), new Vector2(60, 24), new Vector2(160, 50), null, TextAnchor.MiddleLeft);
                row.Effect = Ui.Label(row.Root, "", 28, Art.Hex("#D7CCC8"), new Vector2(-340, -24), new Vector2(560, 44), null, TextAnchor.MiddleLeft);
                row.Effect.rectTransform.pivot = new Vector2(0f, 0.5f);
                row.Effect.horizontalOverflow = HorizontalWrapMode.Wrap;
                row.ButtonBg = Ui.Image(row.Root, Sprites.RoundRect, Art.Hex("#43A047"), new Vector2(355, 0), new Vector2(250, 96));
                row.Button = row.ButtonBg.rectTransform;
                row.Coin = Ui.Image(row.Button, Sprites.Of(Sprites.Bill), Color.white, new Vector2(-78, 0), new Vector2(66, 42));
                row.Play = Ui.Image(row.Button, Sprites.Of(Sprites.Play), Color.white, new Vector2(-82, 0), new Vector2(60, 60));
                row.Price = Ui.Label(row.Button, "", 40, Color.white, new Vector2(30, 0), new Vector2(170, 80));
                Ui.Outline(row.Price, new Color(0, 0, 0, 0.35f), 2f);
                rows.Add(row);
                y -= 134f;
            }
            sheet.sizeDelta = new Vector2(sheet.sizeDelta.x, 190f + rows.Count * 134f);
        }

        private void Refresh()
        {
            var up = Game.I.Upgrades;
            int money = Game.I.Economy.Money;
            bool adReady = AdService.RewardedReady && Time.unscaledTime - adUsedAt > AdCooldown;
            foreach (var r in rows)
            {
                int level = up.Level(r.Def);
                bool max = up.IsMax(r.Def);
                int price = up.Price(r.Def);
                r.Level.text = Loc.F("up.level", level, r.Def.Max);
                r.Effect.text = max ? Loc.T("eff.max") : r.Def.Effect(level);
                bool afford = !max && money >= price;
                r.ViaAd = !max && !afford && adReady;
                r.Coin.enabled = !max && !r.ViaAd;
                r.Play.enabled = r.ViaAd;
                r.Price.text = max ? Loc.T("up.max") : r.ViaAd ? Loc.T("ad.watch") : Ui.Money(price);
                r.Price.fontSize = r.ViaAd ? 30 : 40;
                r.ButtonBg.color = max ? Art.Hex("#6D4C41") : afford ? Art.Hex("#43A047") : r.ViaAd ? Art.Hex("#1E88E5") : Art.Hex("#757575");
            }
        }

        public bool Tap(Vector2 screen)
        {
            if (!open) return false;
            if (Near(close, screen, 30f)) { dismissed = true; Show(false); return true; }
            foreach (var r in rows)
            {
                // The whole row buys, not only the price button: a thumb is wider than the button.
                if (!RectTransformUtility.RectangleContainsScreenPoint(r.Root, screen, null)) continue;
                var up = Game.I.Upgrades;
                if (up.IsMax(r.Def)) return true;
                if (r.ViaAd)
                {
                    var def = r.Def;
                    AdService.ShowRewarded(ok =>
                    {
                        if (!ok) { hud.Toast(Loc.T("ad.notready")); return; }
                        adUsedAt = Time.unscaledTime;
                        if (up.Buy(def, true)) hud.Toast(Loc.T("ad.free.got"));
                        Refresh();
                    });
                }
                else if (up.Buy(r.Def, false))
                {
                    Tween.Pop(r.Root, 0.06f, 0.2f, Vector3.one);
                    Art.Burst(Game.I.Player.transform.position + Vector3.up * 1.5f, Art.Hex("#FFD54F"), 20, 0.25f, 4f, 0.8f, 1f);
                }
                else Tween.Pop(r.Button, 0.1f, 0.15f, Vector3.one);
                Refresh();
                return true;
            }
            return RectTransformUtility.RectangleContainsScreenPoint(sheet, screen, null);
        }

        private static bool Near(RectTransform r, Vector2 screen, float slop)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(r, screen, null, out Vector2 local)) return false;
            Rect rect = r.rect;
            return local.x >= rect.xMin - slop && local.x <= rect.xMax + slop && local.y >= rect.yMin - slop && local.y <= rect.yMax + slop;
        }

        private void Show(bool show)
        {
            open = show;
            sheet.gameObject.SetActive(show);
            if (show)
            {
                BuildRows();
                Refresh();
                Tween.ScaleIn(sheet, Vector3.one, 0.25f);
                Sfx.Play(Sfx.Pick, 0.4f, 0.8f);
            }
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
