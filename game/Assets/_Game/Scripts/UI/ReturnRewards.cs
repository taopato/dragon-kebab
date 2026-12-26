using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    internal sealed class ReturnRewards
    {
        private readonly RectTransform overlay, close, collect;
        private readonly UiKit.Button doubleButton;
        private readonly Text amount, feedback;
        private bool requesting;
        private float previousTimeScale;

        public bool IsOpen => overlay.gameObject.activeSelf;

        public ReturnRewards(RectTransform parent)
        {
            overlay = Ui.Image(parent, Sprites.Of(Texture2D.whiteTexture), new Color(0.05f, 0.06f, 0.05f, 0.62f),
                Vector2.zero, Vector2.zero).rectTransform;
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            var sheet = UiKit.Card(overlay, new Vector2(0f, 40f), new Vector2(880f, 690f), UiKit.Paper,
                UiKit.PaperRim, border: 10f, shadow: 16f);
            close = UiKit.SheetHeader(sheet, Loc.T("offline.title"), 860f);
            Ui.Label(sheet, Loc.T("offline.amount"), 35, UiKit.Ink, new Vector2(0f, 122f), new Vector2(760f, 67f));
            Ui.Image(sheet, Sprites.Of(Sprites.CoinIcon), Color.white, new Vector2(0f, 24f), new Vector2(104f, 104f));
            amount = Ui.Label(sheet, "", 57, UiKit.Ink, new Vector2(0f, -56f), new Vector2(620f, 78f));
            var button = UiKit.Button3D(sheet, new Vector2(0f, -150f), new Vector2(650f, 91f), UiKit.Green);
            collect = button.Root;
            Ui.Label(button.Face.rectTransform, Loc.T("offline.claim"), 39, Color.white, Vector2.zero, new Vector2(585f, 82f));
            doubleButton = UiKit.Button3D(sheet, new Vector2(0f, -251f), new Vector2(650f, 84f), UiKit.Blue);
            var face = doubleButton.Face.rectTransform;
            Ui.Image(face, Sprites.Of(Sprites.Play), Color.white, new Vector2(-245f, 0f), new Vector2(47f, 47f));
            Ui.Label(face, Loc.T("offline.double"), 36, Color.white, new Vector2(17f, 0f), new Vector2(500f, 76f));
            feedback = Ui.Label(sheet, "", 28, UiKit.InkSoft, new Vector2(0f, -309f), new Vector2(780f, 47f));
            overlay.gameObject.SetActive(false);
        }

        public void Refresh()
        {
            int coins = Game.I.PendingOfflineCoins;
            if (coins <= 0) return;
            if (!IsOpen)
            {
                previousTimeScale = Time.timeScale;
                overlay.SetAsLastSibling();
                overlay.gameObject.SetActive(true);
                feedback.text = "";
                if (!(Debug.isDebugBuild && Game.Dev.Shots.Count > 0)) Time.timeScale = 0f;
            }
            amount.text = "+" + Ui.Money(coins);
            doubleButton.SetColor(!requesting && AdService.RewardedReady ? UiKit.Blue : UiKit.Grey);
        }

        public bool Tap(Vector2 screen)
        {
            if (!IsOpen) return false;
            if (requesting) return true;
            if (Hits(close, screen) || Hits(collect, screen)) Claim(false);
            else if (Hits(doubleButton.Root, screen))
            {
                if (!AdService.RewardedReady) { feedback.text = Loc.T("ad.notready"); return true; }
                requesting = true;
                var game = Game.I;
                AdService.ShowRewarded(ok =>
                {
                    requesting = false;
                    if (Game.I != game || !IsOpen) return;
                    if (ok) Claim(true);
                    else feedback.text = Loc.T("ad.notready");
                });
            }
            return true;
        }

        // Android back collects the plain amount, as the close button does.
        internal void Back() { if (!requesting) Claim(false); }

        internal void DebugDouble()
        {
            if (Debug.isDebugBuild && IsOpen)
                Tap(RectTransformUtility.WorldToScreenPoint(null, doubleButton.Root.position));
        }

        private void Claim(bool doubled)
        {
            if (!Game.I.ClaimOffline(doubled))
            {
                feedback.text = Loc.T("save.retry");
                return;
            }
            overlay.gameObject.SetActive(false);
            Time.timeScale = previousTimeScale;
        }

        private static bool Hits(RectTransform rect, Vector2 screen)
            => RectTransformUtility.RectangleContainsScreenPoint(rect, screen);
    }
}
