using UnityEngine;

namespace DragonKebab
{
    // "Exit the game?" card for the Android back button when no other panel is open.
    internal sealed class ExitPrompt
    {
        private readonly RectTransform overlay, sheet, close, stay, exit;
        private float previousTimeScale = 1f;

        public bool IsOpen => overlay.gameObject.activeSelf;

        public ExitPrompt(RectTransform parent)
        {
            overlay = Ui.Image(parent, Sprites.Of(Texture2D.whiteTexture), new Color(0.05f, 0.06f, 0.05f, 0.62f),
                Vector2.zero, Vector2.zero).rectTransform;
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            sheet = UiKit.Card(overlay, new Vector2(0f, 40f), new Vector2(880f, 580f), UiKit.Paper,
                UiKit.PaperRim, border: 10f, shadow: 16f);
            close = UiKit.SheetHeader(sheet, Loc.T("exit.title"), 860f);
            Ui.Label(sheet, Loc.T("exit.body"), 38, UiKit.Ink, new Vector2(0f, 95f), new Vector2(780f, 80f));
            stay = Button(-20f, UiKit.Green, "exit.stay");
            exit = Button(-165f, Art.Hex("#A0522D"), "exit.leave");
            overlay.gameObject.SetActive(false);
        }

        private RectTransform Button(float y, Color color, string key)
        {
            var button = UiKit.Button3D(sheet, new Vector2(0f, y), new Vector2(650f, 118f), color);
            var label = Ui.Label(button.Face.rectTransform, Loc.T(key), 44, Color.white, Vector2.zero, new Vector2(600f, 100f));
            Ui.Outline(label, UiKit.Darken(color, 0.45f), 3f);
            return button.Root;
        }

        public void Open()
        {
            if (IsOpen) return;
            previousTimeScale = Time.timeScale;
            overlay.SetAsLastSibling();
            overlay.gameObject.SetActive(true);
            Time.timeScale = 0f;
            Tween.Pop(sheet, 0.06f, 0.2f, Vector3.one);
        }

        public void Close()
        {
            if (!IsOpen) return;
            overlay.gameObject.SetActive(false);
            Time.timeScale = previousTimeScale;
        }

        public bool Tap(Vector2 screen)
        {
            if (!IsOpen) return false;
            if (UiKit.Near(exit, screen, 8f)) Leave();
            else if (UiKit.Near(stay, screen, 8f) || UiKit.Near(close, screen, 28f) || !UiKit.Near(sheet, screen, 0f)) Close();
            return true;
        }

        private void Leave()
        {
            if (!Game.I.SaveNow())
            {
                Close();
                Game.I.Hud.Toast(Loc.T("save.retry"), 3f);
                return;
            }
            Application.Quit();
        }
    }
}
