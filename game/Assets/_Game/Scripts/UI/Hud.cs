using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    public sealed class Hud : MonoBehaviour
    {
        public RectTransform Root, Safe;
        private Text money, wave, toast, banner, hint;
        private RectTransform moneyPill, hintPill, offArrow, gear, menu;
        private Image bannerBg;
        private float toastUntil, bannerUntil;
        private int shownMoney;
        private Text muteLabel, resetLabel;
        private bool resetArmed;
        private Rect lastSafe;

        public static Hud Create()
        {
            var g = new GameObject("HUD", typeof(RectTransform));
            var canvas = g.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = g.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0f;
            var h = g.AddComponent<Hud>();
            h.Root = (RectTransform)g.transform;
            h.Build();
            return h;
        }

        private void Build()
        {
            Joystick.Create(Root);
            Safe = Ui.Rect("Safe", Root, Vector2.zero, Vector2.zero, Vector2.zero);
            Safe.anchorMin = Vector2.zero; Safe.anchorMax = Vector2.one; Safe.offsetMin = Safe.offsetMax = Vector2.zero;
            ApplySafeArea();

            Color pill = new Color(0.12f, 0.1f, 0.12f, 0.72f);
            moneyPill = Ui.Image(Safe, Sprites.RoundRect, pill, new Vector2(190, -80), new Vector2(330, 104), new Vector2(0, 1)).rectTransform;
            Ui.Image(moneyPill, Sprites.Of(Sprites.Bill), Color.white, new Vector2(-100, 0), new Vector2(100, 62));
            money = Ui.Label(moneyPill, "0", 60, Color.white, new Vector2(40, 0), new Vector2(200, 90), null, TextAnchor.MiddleLeft);

            var wavePill = Ui.Image(Safe, Sprites.RoundRect, pill, new Vector2(-300, -80), new Vector2(380, 92), new Vector2(1, 1)).rectTransform;
            wave = Ui.Label(wavePill, "", 40, Color.white, Vector2.zero, new Vector2(360, 80));

            gear = Ui.Image(Safe, Sprites.Of(Sprites.Circle), pill, new Vector2(-62, -80), new Vector2(92, 92), new Vector2(1, 1)).rectTransform;
            Ui.Label(gear, "≡", 56, Color.white, new Vector2(0, 4), new Vector2(90, 90));
            menu = Ui.Image(Safe, Sprites.RoundRect, new Color(0.1f, 0.08f, 0.1f, 0.92f), new Vector2(-230, -290), new Vector2(420, 260), new Vector2(1, 1)).rectTransform;
            muteLabel = Ui.Label(menu, "", 44, Color.white, new Vector2(0, 60), new Vector2(400, 90));
            resetLabel = Ui.Label(menu, "", 40, Art.Hex("#FF8A80"), new Vector2(0, -60), new Vector2(400, 90));
            menu.gameObject.SetActive(false);
            Joystick.BlocksStart = OnTap;

            hintPill = Ui.Image(Safe, Sprites.RoundRect, new Color(1f, 0.97f, 0.9f, 0.95f), new Vector2(0, -215), new Vector2(760, 100), new Vector2(0.5f, 1)).rectTransform;
            hint = Ui.Label(hintPill, "", 42, Art.Hex("#4E342E"), Vector2.zero, new Vector2(740, 90));

            toast = Ui.Label(Root, "", 64, Color.white, new Vector2(0, 260), new Vector2(1000, 120));
            Ui.Outline(toast, new Color(0.2f, 0.1f, 0f, 0.9f), 4f);
            bannerBg = Ui.Image(Root, Sprites.RoundRect, new Color(0.9f, 0.3f, 0.2f, 0.92f), new Vector2(0, 520), new Vector2(880, 150));
            banner = Ui.Label(bannerBg.transform, "", 68, Color.white, Vector2.zero, new Vector2(860, 140));
            Ui.Outline(banner, new Color(0, 0, 0, 0.35f), 3f);
            bannerBg.gameObject.SetActive(false);

            offArrow = Ui.Image(Root, Sprites.Of(Sprites.Arrow), Art.Hex("#FFD54F"), Vector2.zero, new Vector2(110, 110)).rectTransform;
            Ui.Outline(offArrow.GetComponent<Image>(), new Color(0, 0, 0, 0.5f), 3f);
            offArrow.gameObject.SetActive(false);

            Game.I.Economy.Changed += _ => Tween.Pop(moneyPill, 0.08f, 0.15f, Vector3.one);
            shownMoney = Game.I.Economy.Money;
            RefreshMenu();
        }

        private void ApplySafeArea()
        {
            Rect s = Screen.safeArea;
            lastSafe = s;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            Safe.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height);
            Safe.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
        }

        private bool OnTap(Vector2 screen)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(gear, screen, null))
            {
                menu.gameObject.SetActive(!menu.gameObject.activeSelf);
                resetArmed = false;
                RefreshMenu();
                return true;
            }
            if (!menu.gameObject.activeSelf) return false;
            if (RectTransformUtility.RectangleContainsScreenPoint(muteLabel.rectTransform, screen, null))
            {
                Sfx.Muted = !Sfx.Muted;
                RefreshMenu();
                return true;
            }
            if (RectTransformUtility.RectangleContainsScreenPoint(resetLabel.rectTransform, screen, null))
            {
                if (resetArmed) { Game.I.ResetProgress(); return true; }
                resetArmed = true;
                RefreshMenu();
                return true;
            }
            menu.gameObject.SetActive(false);
            return RectTransformUtility.RectangleContainsScreenPoint(menu, screen, null);
        }

        private void RefreshMenu()
        {
            muteLabel.text = Sfx.Muted ? "Ses: Kapalı" : "Ses: Açık";
            resetLabel.text = resetArmed ? "Emin misin? Tekrar dokun" : "İlerlemeyi sıfırla";
        }

        public void Toast(string text)
        {
            toast.text = text;
            toastUntil = Time.unscaledTime + 1.8f;
            Tween.Pop(toast.transform, 0.3f, 0.3f, Vector3.one);
        }

        public void Banner(string text, Color color)
        {
            banner.text = text;
            bannerBg.color = color;
            bannerBg.gameObject.SetActive(true);
            bannerUntil = Time.unscaledTime + 2.4f;
            Tween.ScaleIn(bannerBg.transform, Vector3.one, 0.35f);
        }

        public void Hint(string text)
        {
            bool show = !string.IsNullOrEmpty(text);
            if (hintPill.gameObject.activeSelf != show) hintPill.gameObject.SetActive(show);
            if (show && hint.text != text)
            {
                hint.text = text;
                Tween.Pop(hintPill, 0.12f, 0.25f, Vector3.one);
            }
        }

        // Points at a world target that is outside the screen.
        public void PointAt(Vector3? world)
        {
            if (world == null) { offArrow.gameObject.SetActive(false); return; }
            Vector3 sp = Game.I.Cam.WorldToScreenPoint(world.Value);
            bool behind = sp.z < 0f;
            float m = 0.08f;
            bool inside = !behind && sp.x > Screen.width * m && sp.x < Screen.width * (1 - m) && sp.y > Screen.height * m && sp.y < Screen.height * (1 - m * 2.5f);
            offArrow.gameObject.SetActive(!inside);
            if (inside) return;
            Vector2 center = new Vector2(Screen.width, Screen.height) * 0.5f;
            Vector2 dir = ((Vector2)sp - center);
            if (behind) dir = -dir;
            dir.Normalize();
            float ex = Screen.width * (0.5f - m), ey = Screen.height * (0.5f - m * 2.5f);
            float k = Mathf.Min(ex / Mathf.Max(0.001f, Mathf.Abs(dir.x)), ey / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
            Vector2 pos = center + dir * k;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, pos, null, out Vector2 local);
            offArrow.anchoredPosition = local + Vector2.up * Mathf.Sin(Time.unscaledTime * 6f) * 8f;
            offArrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f);
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafe) ApplySafeArea();
            int target = Game.I.Economy.Money;
            if (shownMoney != target)
            {
                int step = Mathf.Max(1, Mathf.Abs(target - shownMoney) / 8);
                shownMoney = shownMoney < target ? Mathf.Min(target, shownMoney + step) : Mathf.Max(target, shownMoney - step);
            }
            money.text = Ui.Money(shownMoney);

            var w = Game.I.Waves;
            if (!w.Enabled) wave.text = "Köy güvende";
            else if (w.Active) wave.text = "Dalga " + w.Number + ": SALDIRI!";
            else
            {
                int s = Mathf.CeilToInt(w.Countdown);
                wave.text = "Dalga " + w.Number + "  " + (s / 60) + ":" + (s % 60).ToString("00");
            }
            wave.color = w.Active ? Art.Hex("#FF8A65") : Color.white;

            if (Time.unscaledTime > toastUntil) toast.text = "";
            if (bannerBg.gameObject.activeSelf && Time.unscaledTime > bannerUntil) bannerBg.gameObject.SetActive(false);
        }
    }
}
