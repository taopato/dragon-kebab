using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    public sealed class GemMarket
    {
        private sealed class Offer
        {
            public RectTransform Card;
            public UiKit.Button Button;
            public Image PriceIcon;
            public Text Description, Price;

            public void SetPrice(string label, Color color, bool showIcon)
            {
                Button.SetColor(color);
                PriceIcon.enabled = showIcon;
                Price.rectTransform.anchoredPosition = new Vector2(showIcon ? 29f : 0f, 0f);
                Price.rectTransform.sizeDelta = new Vector2(showIcon ? 100f : 152f, 67f);
                Price.text = label;
            }
        }

        private readonly RectTransform overlay, sheet, close, wardrobe, wardrobeBack;
        private readonly Offer[] colors = new Offer[Balance.ChefDyes.Length];
        private readonly Offer outfit, coins, ad;
        private readonly Text balance;
        private float previousTimeScale;
        private bool rewardPending;

        public bool IsOpen => overlay.gameObject.activeSelf;

        public GemMarket(RectTransform parent)
        {
            overlay = Ui.Image(parent, Sprites.Of(Texture2D.whiteTexture), new Color(0.05f, 0.06f, 0.05f, 0.62f),
                Vector2.zero, Vector2.zero).rectTransform;
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;

            sheet = UiKit.Card(overlay, new Vector2(0f, 40f), new Vector2(900f, 700f), UiKit.Paper,
                UiKit.PaperRim, border: 10f, shadow: 16f);
            close = UiKit.SheetHeader(sheet, Loc.T("gems.market"), 880f);
            Vector2 top = new Vector2(0.5f, 1f);
            var wallet = UiKit.Card(sheet, new Vector2(0f, -194f), new Vector2(190f, 68f),
                UiKit.ParchmentLight, UiKit.RimLight, top, 4f, 0f);
            Ui.Image(wallet, Sprites.Of(Sprites.Gem), Color.white, new Vector2(-54f, 0f), new Vector2(46f, 46f));
            balance = Label(wallet, "", 42, UiKit.Ink, new Vector2(27f, 0f), new Vector2(112f, 62f));

            outfit = Row(sheet, -306f, Sprites.ChefHatIcon, "gems.wardrobe", Loc.T("gems.wardrobe.desc"), Sprites.Gem);
            coins = Row(sheet, -453f, Sprites.CoinIcon, "gems.coins", "", Sprites.Gem);
            ad = Row(sheet, -600f, Sprites.Gem, "gems.video", "", Sprites.Play);
            wardrobe = UiKit.Card(overlay, new Vector2(0f, 40f), new Vector2(900f, 750f), UiKit.Paper,
                UiKit.PaperRim, border: 10f, shadow: 16f);
            wardrobeBack = UiKit.SheetHeader(wardrobe, Loc.T("gems.wardrobe"), 880f);
            for (int i = 0; i < colors.Length; i++)
                colors[i] = Row(wardrobe, -216f - i * 143f, Sprites.ChefHatIcon, "gems.dye." + i, "", Sprites.Gem,
                    Art.Hex(Balance.ChefDyes[i]));
            wardrobe.gameObject.SetActive(false);
            overlay.gameObject.SetActive(false);
        }

        private Offer Row(RectTransform parent, float y, Texture2D icon, string title, string description,
            Texture2D priceIcon, Color? tint = null)
        {
            var row = new Offer
            {
                Card = UiKit.Card(parent, new Vector2(0f, y), new Vector2(802f, 130f),
                    UiKit.ParchmentLight, UiKit.RimLight, new Vector2(0.5f, 1f), 5f, 6f)
            };
            Ui.Image(row.Card, Sprites.Of(Sprites.Circle), UiKit.Parchment, new Vector2(-337f, 0f), new Vector2(90f, 90f));
            Ui.Image(row.Card, Sprites.Of(icon), tint ?? Color.white, new Vector2(-337f, 0f), new Vector2(75f, 75f));
            var textBox = new Vector2(462f, 50f);
            Label(row.Card, Loc.T(title), 38, UiKit.Ink, new Vector2(-51f, 23f), textBox, TextAnchor.MiddleLeft);
            row.Description = Label(row.Card, description, 29, UiKit.InkSoft, new Vector2(-51f, -23f), textBox, TextAnchor.MiddleLeft);

            row.Button = UiKit.Button3D(row.Card, new Vector2(294f, 0f), new Vector2(172f, 82f), UiKit.Green);
            var face = row.Button.Face.rectTransform;
            row.PriceIcon = Ui.Image(face, Sprites.Of(priceIcon), Color.white, new Vector2(-46f, 0f), new Vector2(44f, 44f));
            row.Price = Label(face, "", 37, Color.white, Vector2.zero, new Vector2(116f, 67f));
            Ui.Outline(row.Price, new Color(0f, 0f, 0f, 0.42f), 2f);
            return row;
        }

        private static Text Label(Transform parent, string text, int size, Color color, Vector2 pos, Vector2 box,
            TextAnchor align = TextAnchor.MiddleCenter)
        {
            var label = Ui.Label(parent, text, size, color, pos, box, align: align);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.RoundToInt(label.fontSize * 0.8f);
            label.resizeTextMaxSize = label.fontSize;
            return label;
        }

        public void Open()
        {
            if (IsOpen) return;
            previousTimeScale = Time.timeScale;
            Game.I.Hud.ClearToast();
            overlay.SetAsLastSibling();
            SetWardrobe(false);
            overlay.gameObject.SetActive(true);
            if (!(Debug.isDebugBuild && Game.Dev.Shots.Count > 0)) Time.timeScale = 0f;
            Refresh();
        }

        private void Close()
        {
            overlay.gameObject.SetActive(false);
            Time.timeScale = previousTimeScale;
        }

        private void Refresh()
        {
            var game = Game.I;
            balance.text = Ui.Money(game.Save.diamonds);
            outfit.SetPrice(Loc.T("gems.colors"), UiKit.Blue, false);
            for (int i = 0; i < colors.Length; i++)
            {
                bool equipped = game.Save.chefColor == i;
                bool owned = game.Save.OwnsChefColor(i);
                colors[i].Description.text = Loc.T(equipped ? "gems.equipped" : "gems.hat.desc");
                if (owned) colors[i].SetPrice(Loc.T(equipped ? "gems.equipped.short" : "gems.equip"),
                    equipped ? UiKit.Grey : UiKit.Green, false);
                else SetPurchasePrice(colors[i], Balance.ChefEmblemGems);
            }

            coins.Description.text = Loc.F("gems.coins.desc", Ui.Money(Balance.GemCoinBundle(game.StallIncomePerSecond, game.Save.region)));
            SetPurchasePrice(coins, Balance.GemCoinCost);

            bool showAd = game.Tutorial != null && game.Tutorial.IsComplete && Time.time >= Balance.GemAdMinTime;
            ad.Card.gameObject.SetActive(showAd);
            sheet.sizeDelta = new Vector2(sheet.sizeDelta.x, showAd ? 700f : 553f);
            if (!showAd) return;
            bool canEarn = game.Save.CanEarnGemAd(System.DateTime.UtcNow);
            ad.Description.text = canEarn ? Loc.F("gems.video.desc", Balance.GemAdReward) : Loc.T("gems.limit");
            ad.SetPrice(Loc.T(rewardPending ? "gems.loading" : canEarn ? "gems.watch" : "gems.limit.short"),
                !rewardPending && canEarn ? UiKit.Blue : UiKit.Grey, !rewardPending && canEarn);
        }

        private static void SetPurchasePrice(Offer offer, int cost)
        {
            offer.SetPrice(Ui.Money(cost), Game.I.Save.diamonds >= cost ? UiKit.Green : UiKit.Grey, true);
        }

        // Android back: the wardrobe returns to the market, the market closes.
        internal void Back()
        {
            if (wardrobe.gameObject.activeSelf) SetWardrobe(false);
            else Close();
        }

        public bool Tap(Vector2 screen)
        {
            if (!IsOpen) return false;
            if (wardrobe.gameObject.activeSelf)
            {
                if (Hits(wardrobeBack, screen) || !Hits(wardrobe, screen)) SetWardrobe(false);
                else
                    for (int i = 0; i < colors.Length; i++)
                        if (Hits(colors[i].Button.Root, screen)) { EquipColor(i); break; }
                Refresh();
                return true;
            }
            var game = Game.I;
            if (Hits(close, screen) || !Hits(sheet, screen)) Close();
            else if (Hits(outfit.Button.Root, screen)) SetWardrobe(true);
            else if (Hits(coins.Button.Root, screen))
            {
                if (game.Save.TrySpendGems(Balance.GemCoinCost))
                {
                    game.Economy.Add(Balance.GemCoinBundle(game.StallIncomePerSecond, game.Save.region));
                    game.SaveNow();
                }
                else ShowFeedback("gems.low");
            }
            else if (Hits(ad.Button.Root, screen) && !rewardPending)
            {
                if (game.Save.CanEarnGemAd(System.DateTime.UtcNow))
                {
                    rewardPending = true;
                    AdService.ShowRewarded(success =>
                    {
                        rewardPending = false;
                        if (Game.I != game) return;
                        if (success && game.Save.TryEarnGemAd(System.DateTime.UtcNow)) game.SaveNow();
                        else if (!success) ShowFeedback("ad.notready");
                        if (IsOpen) Refresh();
                    });
                }
                else ShowFeedback("gems.limit.toast");
            }
            if (IsOpen) Refresh();
            return true;
        }

        private void ShowFeedback(string key)
        {
            string text = Loc.T(key);
            var panel = wardrobe.gameObject.activeSelf ? wardrobe : sheet;
            if (IsOpen)
                Game.I.Hud.Toast(text, y: panel.anchoredPosition.y - panel.rect.height * 0.5f - 72f);
            else
                Game.I.Hud.Toast(text);
        }

        private void SetWardrobe(bool show)
        {
            wardrobe.gameObject.SetActive(show);
            sheet.gameObject.SetActive(!show);
        }

        private void EquipColor(int id)
        {
            var game = Game.I;
            if (!game.Save.TryEquipChefColor(id)) { ShowFeedback("gems.low"); return; }
            game.Player.ApplyChefColor();
            game.SaveNow();
        }

        public void DebugBuyEmblem()
        {
            if (!Debug.isDebugBuild || !IsOpen) return;
            SetWardrobe(true);
            EquipColor(2);
            Refresh();
        }

        private static bool Hits(RectTransform area, Vector2 screen)
            => area.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(area, screen);
    }
}
