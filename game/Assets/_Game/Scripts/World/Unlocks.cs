using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    public sealed class UnlockDef
    {
        public string Id;
        public string Title;
        public int Price;
        public Vector3 PadPos;
        public Func<bool> Available;
        public Action<bool> Apply;   // argument: animate (false when restoring a save)
        public UnlockPad Pad;
    }

    // Dashed square on the ground; standing on it drains money into it until the thing is built.
    public sealed class UnlockPad : MonoBehaviour
    {
        public UnlockDef Def;
        private Text priceText;
        private Image fill;
        private Transform visual;
        private UiKit.Button gemButton;
        private Text gemPrice;
        private int lastGemPrice;

        public int Paid => Game.I.Save.GetPaid(Def.Id);
        public int Remaining => Def.Price - Paid;

        public static UnlockPad Create(UnlockDef def, Transform parent)
        {
            var g = Art.Empty("Pad " + def.Id, parent, def.PadPos);
            var pad = g.AddComponent<UnlockPad>();
            pad.Def = def;
            pad.visual = Art.Empty("Visual", g.transform).transform;
            Art.Decal(pad.visual, Vector3.zero, 2.1f, Sprites.DashedSquare, new Color(1f, 1f, 1f, 0.95f));
            var canvas = Ui.WorldCanvas(pad.visual, new Vector3(0, 0.05f, 0), new Vector2(240, 240), 0.0085f);
            canvas.transform.localRotation = Quaternion.Euler(90, 0, 0);
            pad.fill = Ui.Image(canvas.transform, Sprites.RoundRect, new Color(0.35f, 0.85f, 0.35f, 0.55f), new Vector2(0, -100), new Vector2(200, 0));
            pad.fill.rectTransform.pivot = new Vector2(0.5f, 0f);
            var title = Ui.Label(canvas.transform, def.Title, 30, Color.white, new Vector2(0, 52), new Vector2(230, 40));
            Ui.Outline(title, new Color(0, 0, 0, 0.6f), 2f);
            Ui.Image(canvas.transform, Sprites.Of(Sprites.Bill), Color.white, new Vector2(-58, -8), new Vector2(64, 40));
            pad.priceText = Ui.Label(canvas.transform, "", 50, Color.white, new Vector2(22, -10), new Vector2(150, 60), null, TextAnchor.MiddleLeft);
            Ui.Outline(pad.priceText, new Color(0, 0, 0, 0.6f), 2f);
            pad.gemButton = UiKit.Button3D(canvas.transform, new Vector2(0f, -82f), new Vector2(140f, 54f), UiKit.Blue);
            Ui.Image(pad.gemButton.Face.rectTransform, Sprites.Of(Sprites.Gem), Color.white,
                new Vector2(-39f, 0f), new Vector2(36f, 36f));
            pad.gemPrice = Ui.Label(pad.gemButton.Face.rectTransform, "", 36, Color.white,
                new Vector2(22f, 0f), new Vector2(82f, 50f));
            pad.gemButton.Root.gameObject.SetActive(false);
            var zone = Zone.Create(ZoneKind.Unlock, g.transform, Vector3.zero, null, ItemType.Money, Color.white, 1.0f);
            zone.transform.localPosition = Vector3.zero;
            zone.Pad = pad;
            def.Pad = pad;
            pad.Refresh();
            Tween.ScaleIn(pad.visual, Vector3.one, 0.4f);
            return pad;
        }

        public void Refresh()
        {
            priceText.text = Ui.Money(Remaining);
            fill.rectTransform.sizeDelta = new Vector2(200, 200f * Paid / Mathf.Max(1, Def.Price));
        }

        public void PayFrom(Transform payer)
        {
            int amount = UnlockMath.NextPayment(Def.Price, Paid, Game.I.Economy.Money);
            if (amount <= 0) return;
            Game.I.Economy.TrySpend(amount);
            Game.I.Save.SetPaid(Def.Id, Paid + amount);
            Item bill = ItemFactory.Get(ItemType.Money, payer.position + Vector3.up * 1.3f);
            Tween.FlyTo(bill.transform, transform, Vector3.up * 0.1f, 0.25f, 1f, () => ItemFactory.Release(bill));
            Sfx.Play(Sfx.Coin, 0.22f, 0.8f + 0.6f * Paid / Mathf.Max(1, Def.Price));
            Refresh();
            if (Remaining <= 0) Game.I.Unlocks.Complete(Def);
        }

        public bool TryGemTap(Vector2 screen)
        {
            var game = Game.I;
            if (!gemButton.Root.gameObject.activeInHierarchy || Def.Pad != this
                || game.Cam.WorldToScreenPoint(gemButton.Root.position).z <= 0f
                || !RectTransformUtility.RectangleContainsScreenPoint(gemButton.Root, screen, game.Cam)) return false;
            int cost = Balance.GemUnlockPrice(Def.Price, Remaining, game.StallIncomePerSecond);
            if (cost == 0 || game.Unlocks.IsUnlocked(Def.Id) || !(Def.Available?.Invoke() ?? true)) return true;
            if (game.Save.TrySpendGems(cost)) game.Unlocks.Complete(Def);
            else game.Hud.Toast(Loc.T("gems.low"));
            return true;
        }

        private void Update()
        {
            var game = Game.I;
            int cost = game.GemsVisible && Def.Id != "king"
                ? Balance.GemUnlockPrice(Def.Price, Remaining, game.StallIncomePerSecond) : 0;
            if (gemButton.Root.gameObject.activeSelf != (cost > 0)) gemButton.Root.gameObject.SetActive(cost > 0);
            if (cost > 0)
            {
                if (lastGemPrice != cost) gemPrice.text = Ui.Money(cost);
                gemButton.SetColor(game.Save.diamonds >= cost ? UiKit.Blue : UiKit.Grey);
            }
            lastGemPrice = cost;
            visual.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 3f) * 0.025f);
        }
    }

    // Reveals the next pads in order and applies finished unlocks.
    public sealed class UnlockManager : MonoBehaviour
    {
        public readonly List<UnlockDef> Defs = new List<UnlockDef>();
        public int VisibleAtOnce = 2;
        public event Action<UnlockDef> Unlocked;

        public void Add(string id, string titleKey, int price, Vector3 pad, Action<bool> apply, Func<bool> available = null)
            => Defs.Add(new UnlockDef { Id = id, Title = Loc.T(titleKey), Price = Mathf.RoundToInt(price * Balance.RegionPrice(Regions.PlayingIndex) / 5f) * 5, PadPos = pad, Apply = apply, Available = available });

        public bool IsUnlocked(string id) => Game.I.Save.IsUnlocked(id);

        public void RestoreAll()
        {
            foreach (var d in Defs) if (IsUnlocked(d.Id)) d.Apply(false);
            RefreshPads();
        }

        public void Complete(UnlockDef def)
        {
            Game.I.Save.Unlock(def.Id);
            if (def.Pad != null)
            {
                var pad = def.Pad;
                def.Pad = null;
                Tween.ScaleOut(pad.transform, 0.2f, () => Destroy(pad.gameObject));
            }
            def.Apply(true);
            Art.Burst(def.PadPos + Vector3.up * 0.5f, Art.Hex("#FFD54F"), 30, 0.35f, 6f, 1.2f, 1.5f);
            Art.Burst(def.PadPos + Vector3.up * 0.5f, Art.Hex("#4FC3F7"), 20, 0.3f, 5f, 1.2f, 1.5f);
            Sfx.Play(Sfx.Unlock, 0.6f);
            Game.I.Hud.Toast(Loc.F("unlocked", def.Title));
            Unlocked?.Invoke(def);
            Game.I.SaveNow();
            RefreshPads();
        }

        public UnlockDef NextLocked()
        {
            foreach (var d in Defs) if (!IsUnlocked(d.Id) && (d.Available?.Invoke() ?? true)) return d;
            return null;
        }

        public IEnumerable<UnlockDef> VisiblePads()
        {
            foreach (var d in Defs) if (d.Pad != null) yield return d;
        }

        public void RefreshPads()
        {
            int shown = 0;
            foreach (var d in Defs)
            {
                if (IsUnlocked(d.Id)) continue;
                if (shown < VisibleAtOnce && (d.Available?.Invoke() ?? true))
                {
                    if (d.Pad == null) UnlockPad.Create(d, transform);
                    shown++;
                }
                else if (d.Pad != null) { Destroy(d.Pad.gameObject); d.Pad = null; }
            }
        }
    }
}
