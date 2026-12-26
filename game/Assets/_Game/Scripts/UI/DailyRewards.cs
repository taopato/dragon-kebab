using System;
using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    internal sealed class DailyRewards
    {
        private readonly RectTransform overlay, close;
        private readonly UiKit.Button claim;
        private readonly Text claimText;
        private readonly Image[] badges = new Image[Balance.DailyDays];
        private readonly Text[] details = new Text[Balance.DailyDays];
        private float previousTimeScale;

        public bool IsOpen => overlay.gameObject.activeSelf;

        public DailyRewards(RectTransform parent)
        {
            overlay = Ui.Image(parent, Sprites.Of(Texture2D.whiteTexture), new Color(0.05f, 0.06f, 0.05f, 0.62f),
                Vector2.zero, Vector2.zero).rectTransform;
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            var sheet = UiKit.Card(overlay, new Vector2(0f, 40f), new Vector2(960f, 875f), UiKit.Paper,
                UiKit.PaperRim, border: 10f, shadow: 16f);
            close = UiKit.SheetHeader(sheet, Loc.T("daily.title"), 940f);
            for (int i = 0; i < badges.Length; i++)
            {
                int row = i / 4, col = i % 4;
                float x = (row == 0 ? -294f : -196f) + col * 196f;
                var card = UiKit.Card(sheet, new Vector2(x, 144f - row * 202f), new Vector2(180f, 182f),
                    UiKit.ParchmentLight, UiKit.RimLight, border: 5f, shadow: 7f);
                Ui.Label(card, Loc.F("daily.day", i + 1), 28, UiKit.Ink, new Vector2(0f, 60f), new Vector2(160f, 48f));
                badges[i] = Ui.Image(card, Sprites.Of(Sprites.Circle), UiKit.Parchment, new Vector2(0f, -2f), new Vector2(75f, 75f));
                Texture2D icon = i == Balance.DailyDays - 1 ? Sprites.ChefHatIcon : Balance.DailyGems[i] > 0 ? Sprites.Gem : Sprites.CoinIcon;
                Ui.Image(badges[i].transform, Sprites.Of(icon), Color.white, Vector2.zero, new Vector2(64f, 64f));
                details[i] = Ui.Label(card, "", 26, UiKit.Ink, new Vector2(0f, -58f), new Vector2(167f, 49f));
                details[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                details[i].verticalOverflow = VerticalWrapMode.Truncate;
                details[i].resizeTextForBestFit = true;
                details[i].resizeTextMinSize = 17;
                details[i].resizeTextMaxSize = details[i].fontSize;
            }
            claim = UiKit.Button3D(sheet, new Vector2(0f, -313f), new Vector2(682f, 102f), UiKit.Green);
            claimText = Ui.Label(claim.Face.rectTransform, "", 43, Color.white, Vector2.zero, new Vector2(627f, 82f));
            overlay.gameObject.SetActive(false);
        }

        public void Open()
        {
            if (IsOpen) return;
            previousTimeScale = Time.timeScale;
            overlay.SetAsLastSibling();
            overlay.gameObject.SetActive(true);
            Refresh();
            if (!(Debug.isDebugBuild && Game.Dev.Shots.Count > 0)) Time.timeScale = 0f;
        }

        internal void Close()
        {
            overlay.gameObject.SetActive(false);
            Time.timeScale = previousTimeScale;
        }

        private void Refresh()
        {
            var save = Game.I.Save;
            int available = save.ClaimableDailyDay(DateTime.UtcNow);
            int completed = available > 0 ? available - 1 : save.dailyStreak;
            for (int i = 0; i < badges.Length; i++)
            {
                badges[i].color = i < completed ? Art.Hex("#B5DBA5") : i + 1 == available ? UiKit.Gold : UiKit.Parchment;
                details[i].text = i == Balance.DailyDays - 1 ? Loc.T("gems.dye." + Balance.DailyHat)
                    : Balance.DailyGems[i] > 0 ? Loc.F("daily.gems", Balance.DailyGems[i])
                    : Loc.F("daily.coins", Balance.DailyCoins[i]);
            }
            claim.SetColor(available > 0 ? UiKit.Green : UiKit.Grey);
            claimText.text = Loc.T(available > 0 ? "daily.take" : "daily.tomorrow");
        }

        public bool Tap(Vector2 screen)
        {
            if (!IsOpen) return false;
            if (RectTransformUtility.RectangleContainsScreenPoint(close, screen)) Close();
            else if (RectTransformUtility.RectangleContainsScreenPoint(claim.Root, screen))
            {
                var game = Game.I;
                if (game.Save.TryClaimDaily(DateTime.UtcNow, out int coins))
                {
                    game.Economy.Add(Mathf.RoundToInt(coins * Balance.RegionIncome(Regions.PlayingIndex)));
                    game.SaveNow();
                    Haptics.Light();
                    Sfx.Play(Sfx.Unlock, 0.65f);
                }
                Refresh();
            }
            return true;
        }
    }
}
