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
        private static Material previewMaterial;

        public int Paid => Game.I.Save.GetPaid(Def.Id);
        public int Remaining => Def.Price - Paid;
        private bool HiresCrew => Def.Id is "cashier" or "chef1" or "chef2" or "chef3" or "cook" or "cook2"
            or "lumber" or "well" or "barracks" or "supply" or "supply2" or "soldier2" or "soldier3" or "drive";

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
            var title = Ui.Label(canvas.transform, def.Title, 48, Color.white, new Vector2(0f, 53f), new Vector2(308f, 96f));
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 24;
            title.resizeTextMaxSize = title.fontSize;
            Ui.Outline(title, Art.Hex("#392C22"), 5f);
            Ui.Image(canvas.transform, Sprites.Of(Sprites.Bill), Color.white, new Vector2(-65f, -17f), new Vector2(54f, 36f));
            pad.priceText = Ui.Label(canvas.transform, "", 57, Art.Hex("#FFD56A"), new Vector2(26f, -17f),
                new Vector2(150f, 66f), null, TextAnchor.MiddleLeft);
            Ui.Outline(pad.priceText, Art.Hex("#49321D"), 5f);
            CreatePreview(pad.visual, def.Id);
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

        private static void CreatePreview(Transform parent, string id)
        {
            var model = Art.Empty("Unlock preview", parent, new Vector3(0f, 0.36f, 0.56f));
            var root = model.transform;
            switch (id)
            {
                case "grill2":
                case "grill3":
                    if (id == "grill3" && Game.I.Grills[2].Dough != null) VillageArt.StoneOven(root);
                    else VillageArt.Hearth(root, id == "grill3");
                    root.localScale = Vector3.one * 0.46f;
                    break;
                case "cashier":
                case "chef1":
                case "chef2":
                case "chef3":
                case "cook":
                case "cook2":
                case "lumber":
                case "supply":
                case "supply2":
                case "soldier2":
                case "soldier3":
                    bool chef = id.StartsWith("chef", StringComparison.Ordinal);
                    var rig = Rig.Character(root, RegionProfile.Current.Chef, 0.95f, chef ? Hat.Chef : Hat.Cap);
                    if (rig.transform.childCount > 0) rig.transform.GetChild(0).gameObject.SetActive(false);
                    break;
                default:
                    string prop = id switch
                    {
                        "smith" or "drive" => "Town/stall",
                        "tower1" or "tower2" => "Town/pillarWood",
                        "well" or "spring" => "Food/pot",
                        "wall" => "Town/fenceGate",
                        "ayran" => "Food/barrel",
                        "deep" => "Nature/log_stack",
                        "heaters" => "Nature/campfire_stones",
                        "ballista" => "Town/cart",
                        "king" => "Town/bannerRed",
                        _ => "Town/bannerGreen"
                    };
                    Art.Model("Kenney/" + prop, root, Vector3.zero, 1.04f, 22f);
                    break;
            }

            if (previewMaterial == null)
                previewMaterial = Art.Transparent(Texture2D.whiteTexture, new Color(0.66f, 0.89f, 1f, 0.45f));
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                Array.Fill(materials, previewMaterial);
                renderer.sharedMaterials = materials;
            }
            Art.SetLayerShadows(model, false);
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
            int cost = Balance.GemUnlockPrice(Def.Price, Remaining, game.StallIncomePerSecond, HiresCrew);
            if (cost == 0 || game.Unlocks.IsUnlocked(Def.Id) || !(Def.Available?.Invoke() ?? true)) return true;
            if (game.Save.TrySpendGems(cost)) game.Unlocks.Complete(Def);
            else game.Hud.Toast(Loc.T("gems.low"));
            return true;
        }

        private void Update()
        {
            var game = Game.I;
            int cost = game.GemsVisible && Def.Id != "king"
                ? Balance.GemUnlockPrice(Def.Price, Remaining, game.StallIncomePerSecond, HiresCrew) : 0;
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

        public void Prioritize(string[] ids)
        {
            for (int i = ids.Length - 1; i >= 0; i--)
            {
                int from = Defs.FindIndex(d => d.Id == ids[i]);
                if (from <= 0) continue;
                var def = Defs[from];
                Defs.RemoveAt(from);
                Defs.Insert(0, def);
            }
        }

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
            Art.Burst(def.PadPos + Vector3.up * 0.15f, Art.Hex("#DDBB8B"), 12, 0.42f, 2.7f, 0.42f, -0.5f);
            Juice.Shake(0.12f, 0.22f);
            Haptics.Light();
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
