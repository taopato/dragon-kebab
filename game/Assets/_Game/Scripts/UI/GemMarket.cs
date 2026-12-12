using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    public sealed class GemMarket
    {
        private readonly RectTransform overlay, sheet;
        private readonly RectTransform close, outfit, coins, ad;
        private readonly Text balance, outfitText, coinsText, adText;
        private float previousTimeScale;
        private bool rewardPending;

        public bool IsOpen => overlay.gameObject.activeSelf;

        public GemMarket(RectTransform parent)
        {
            overlay = Ui.Image(parent, Sprites.RoundRect, new Color(0.06f, 0.08f, 0.11f, 0.8f),
                Vector2.zero, Vector2.zero).rectTransform;
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            sheet = Ui.Image(overlay, Sprites.RoundRect, Art.Hex("#222E36"),
                Vector2.zero, new Vector2(864f, 840f)).rectTransform;
            Ui.Label(sheet, Loc.T("gems.market"), 60, Art.Hex("#DFF5FF"), new Vector2(0f, 326f), new Vector2(760f, 90f));
            Ui.Image(sheet, Sprites.Of(Sprites.Gem), Color.white, new Vector2(-84f, 236f), new Vector2(59f, 59f));
            balance = Ui.Label(sheet, "", 43, Art.Hex("#80DFFC"), new Vector2(30f, 236f), new Vector2(164f, 72f));

            (outfit, outfitText) = Row(133f, Art.Hex("#426A8D"), "");
            (coins, coinsText) = Row(23f, Art.Hex("#426A8D"), "");
            (ad, adText) = Row(-87f, Art.Hex("#3F7163"), "");
            var payments = Ui.Label(sheet, Loc.T("gems.pending"), 29, Art.Hex("#AAC1C8"),
                new Vector2(0f, -205f), new Vector2(720f, 95f));
            payments.horizontalOverflow = HorizontalWrapMode.Wrap;
            (close, _) = Row(-326f, Art.Hex("#465761"), Loc.T("gems.close"));
            overlay.gameObject.SetActive(false);
        }

        private (RectTransform rect, Text text) Row(float y, Color color, string label)
        {
            var face = Ui.Image(sheet, Sprites.RoundRect, color, new Vector2(0f, y), new Vector2(710f, 87f)).rectTransform;
            var text = Ui.Label(face, label, 36, Art.Hex("#F1FCFF"), Vector2.zero, new Vector2(675f, 74f));
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 26;
            text.resizeTextMaxSize = 36;
            return (face, text);
        }

        public void Open()
        {
            if (IsOpen) return;
            previousTimeScale = Time.timeScale;
            overlay.SetAsLastSibling();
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
            outfitText.text = game.Save.gemEmblem ? Loc.T("gems.owned") : Loc.F("gems.outfit", Balance.ChefEmblemGems);
            coinsText.text = Loc.F("gems.coins", Balance.GemCoinReward, Balance.GemCoinCost);
            ad.gameObject.SetActive(game.Tutorial != null && game.Tutorial.IsComplete && Time.time >= Balance.GemAdMinTime);
            adText.text = game.Save.CanEarnGemAd(System.DateTime.UtcNow)
                ? Loc.F("gems.video", Balance.GemAdReward) : Loc.T("gems.limit");
        }

        public bool Tap(Vector2 screen)
        {
            if (!IsOpen) return false;
            var game = Game.I;
            if (Hits(close, screen) || !Hits(sheet, screen)) Close();
            else if (Hits(outfit, screen) && !game.Save.gemEmblem)
            {
                if (game.Save.TrySpendGems(Balance.ChefEmblemGems))
                {
                    game.Save.gemEmblem = true;
                    game.Player.ShowGemEmblem();
                    game.SaveNow();
                }
                else game.Hud.Toast(Loc.T("gems.low"));
            }
            else if (Hits(coins, screen))
            {
                if (game.Save.TrySpendGems(Balance.GemCoinCost))
                {
                    game.Economy.Add(Balance.GemCoinReward);
                    game.SaveNow();
                }
                else game.Hud.Toast(Loc.T("gems.low"));
            }
            else if (Hits(ad, screen) && !rewardPending && game.Save.CanEarnGemAd(System.DateTime.UtcNow))
            {
                rewardPending = true;
                AdService.ShowRewarded(success =>
                {
                    rewardPending = false;
                    if (Game.I != game) return;
                    if (success && game.Save.TryEarnGemAd(System.DateTime.UtcNow)) game.SaveNow();
                    else if (!success) game.Hud.Toast(Loc.T("ad.notready"));
                    if (IsOpen) Refresh();
                });
            }
            if (IsOpen) Refresh();
            return true;
        }

        public void DebugBuyEmblem()
        {
            if (Debug.isDebugBuild && IsOpen) Tap(RectTransformUtility.WorldToScreenPoint(null, outfit.position));
        }

        private static bool Hits(RectTransform area, Vector2 screen)
            => area.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(area, screen);
    }
}
