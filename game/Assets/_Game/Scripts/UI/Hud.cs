using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    public sealed class Hud : MonoBehaviour
    {
        public RectTransform Root, Safe;
        public UpgradePanel Upgrades;
        private Text money, wave, toast, banner, hint, boostText;
        private RectTransform moneyPill, hintPill, offArrow, gear, menu, boostButton;
        private Image bannerBg, damage, boostBg;
        private float toastUntil, bannerUntil, damageUntil;
        private int shownMoney;
        private Text muteLabel, langLabel, resetLabel, privacyLabel;
        private bool resetArmed;
        private Rect lastSafe;

        private sealed class Floater { public Text Text; public Vector3 World; public float Start, Life, Scale; public bool Busy; }
        private readonly List<Floater> floaters = new List<Floater>();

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
            damage = Ui.Image(Root, Sprites.Of(Sprites.Vignette), new Color(0.9f, 0.1f, 0.05f, 0f), Vector2.zero, Vector2.zero);
            damage.rectTransform.anchorMin = Vector2.zero; damage.rectTransform.anchorMax = Vector2.one;
            damage.rectTransform.sizeDelta = Vector2.zero;
            Joystick.Create(Root);
            Safe = Ui.Rect("Safe", Root, Vector2.zero, Vector2.zero, Vector2.zero);
            Safe.anchorMin = Vector2.zero; Safe.anchorMax = Vector2.one; Safe.offsetMin = Safe.offsetMax = Vector2.zero;
            ApplySafeArea();

            Color pill = new Color(0.12f, 0.1f, 0.12f, 0.72f);
            moneyPill = Ui.Image(Safe, Sprites.RoundRect, pill, new Vector2(190, -80), new Vector2(330, 104), new Vector2(0, 1)).rectTransform;
            Ui.Image(moneyPill, Sprites.Of(Sprites.Bill), Color.white, new Vector2(-100, 0), new Vector2(100, 62));
            money = Ui.Label(moneyPill, "0", 60, Color.white, new Vector2(40, 0), new Vector2(200, 90), null, TextAnchor.MiddleLeft);

            var wavePill = Ui.Image(Safe, Sprites.RoundRect, pill, new Vector2(-300, -80), new Vector2(380, 92), new Vector2(1, 1)).rectTransform;
            wave = Ui.Label(wavePill, "", 38, Color.white, Vector2.zero, new Vector2(360, 80));

            boostBg = Ui.Image(Safe, Sprites.RoundRect, Art.Hex("#1E88E5"), new Vector2(150, -200), new Vector2(250, 92), new Vector2(0, 1));
            boostButton = boostBg.rectTransform;
            Ui.Image(boostButton, Sprites.Of(Sprites.Play), Color.white, new Vector2(-88, 0), new Vector2(58, 58));
            boostText = Ui.Label(boostButton, "", 36, Color.white, new Vector2(28, 0), new Vector2(180, 80));
            Ui.Outline(boostText, new Color(0, 0, 0, 0.35f), 2f);

            gear = Ui.Image(Safe, Sprites.Of(Sprites.Circle), pill, new Vector2(-62, -80), new Vector2(92, 92), new Vector2(1, 1)).rectTransform;
            Ui.Label(gear, "≡", 56, Color.white, new Vector2(0, 4), new Vector2(90, 90));
            menu = Ui.Image(Safe, Sprites.RoundRect, new Color(0.1f, 0.08f, 0.1f, 0.94f), new Vector2(-250, -380), new Vector2(480, 440), new Vector2(1, 1)).rectTransform;
            muteLabel = Ui.Label(menu, "", 42, Color.white, new Vector2(0, 150), new Vector2(460, 90));
            langLabel = Ui.Label(menu, "", 42, Color.white, new Vector2(0, 50), new Vector2(460, 90));
            privacyLabel = Ui.Label(menu, "", 32, Art.Hex("#B3E5FC"), new Vector2(0, -50), new Vector2(460, 90));
            resetLabel = Ui.Label(menu, "", 38, Art.Hex("#FF8A80"), new Vector2(0, -150), new Vector2(460, 90));
            menu.gameObject.SetActive(false);
            Joystick.BlocksStart = OnTap;

            hintPill = Ui.Image(Safe, Sprites.RoundRect, new Color(1f, 0.97f, 0.9f, 0.95f), new Vector2(0, -300), new Vector2(760, 100), new Vector2(0.5f, 1)).rectTransform;
            hint = Ui.Label(hintPill, "", 42, Art.Hex("#4E342E"), Vector2.zero, new Vector2(740, 90));

            Upgrades = UpgradePanel.Create(this);

            toast = Ui.Label(Root, "", 60, Color.white, new Vector2(0, 260), new Vector2(1000, 120));
            Ui.Outline(toast, new Color(0.2f, 0.1f, 0f, 0.9f), 4f);
            bannerBg = Ui.Image(Root, Sprites.RoundRect, new Color(0.9f, 0.3f, 0.2f, 0.92f), new Vector2(0, 520), new Vector2(900, 150));
            banner = Ui.Label(bannerBg.transform, "", 62, Color.white, Vector2.zero, new Vector2(880, 140));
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

        private static bool Inside(RectTransform r, Vector2 screen) => r.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(r, screen, null);

        private bool OnTap(Vector2 screen)
        {
            if (Upgrades.Tap(screen)) return true;
            if (Inside(gear, screen))
            {
                menu.gameObject.SetActive(!menu.gameObject.activeSelf);
                resetArmed = false;
                RefreshMenu();
                return true;
            }
            if (Inside(boostButton, screen))
            {
                if (Game.I.BoostLeft > 0f) return true;
                AdService.ShowRewarded(ok =>
                {
                    if (!ok) { Toast(Loc.T("ad.notready")); return; }
                    Game.I.StartBoost();
                    Toast(Loc.T("ad.boost.got"));
                    Banner(Loc.T("ad.boost.got"), Art.Hex("#1E88E5"));
                });
                return true;
            }
            if (!menu.gameObject.activeSelf) return false;
            if (Inside(muteLabel.rectTransform, screen)) { Sfx.Muted = !Sfx.Muted; RefreshMenu(); return true; }
            if (Inside(langLabel.rectTransform, screen)) { Game.I.SwitchLanguage(); return true; }
            if (Inside(privacyLabel.rectTransform, screen)) { AdService.ShowPrivacyOptions(() => { }); return true; }
            if (Inside(resetLabel.rectTransform, screen))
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
            muteLabel.text = Loc.T(Sfx.Muted ? "menu.sound.off" : "menu.sound.on");
            langLabel.text = Loc.English ? "Language: English  ›  TR" : "Dil: Türkçe  ›  EN";
            privacyLabel.text = Loc.T("menu.privacy");
            privacyLabel.gameObject.SetActive(AdService.PrivacyOptionsRequired);
            resetLabel.text = Loc.T(resetArmed ? "menu.reset.sure" : "menu.reset");
        }

        public void Toast(string text, float seconds = 1.8f)
        {
            toast.text = text;
            toastUntil = Time.unscaledTime + seconds;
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
            bool show = !string.IsNullOrEmpty(text) && !Upgrades.IsOpen;
            if (hintPill.gameObject.activeSelf != show) hintPill.gameObject.SetActive(show);
            if (show && hint.text != text)
            {
                hint.text = text;
                Tween.Pop(hintPill, 0.12f, 0.25f, Vector3.one);
            }
        }

        public void DamageFlash() => damageUntil = Time.unscaledTime + 0.35f;

        // Pop-up number or word floating up from a world position (damage, crits, combos).
        public void Float(Vector3 world, string text, Color color, float scale = 1f)
        {
            Floater f = floaters.Find(x => !x.Busy);
            if (f == null)
            {
                if (floaters.Count >= 40) return;
                var t = Ui.Label(Root, "", 64, Color.white, Vector2.zero, new Vector2(500, 110));
                Ui.Outline(t, new Color(0.15f, 0.05f, 0f, 0.95f), 4f);
                f = new Floater { Text = t };
                floaters.Add(f);
            }
            f.Busy = true;
            f.Text.text = text;
            f.Text.color = color;
            f.World = world + new Vector3(Random.Range(-0.25f, 0.25f), 0, Random.Range(-0.1f, 0.1f));
            f.Start = Time.unscaledTime;
            f.Life = 0.85f;
            f.Scale = scale;
            f.Text.gameObject.SetActive(true);
        }

        private void UpdateFloaters()
        {
            var cam = Game.I.Cam;
            foreach (var f in floaters)
            {
                if (!f.Busy) continue;
                float k = (Time.unscaledTime - f.Start) / f.Life;
                if (k >= 1f) { f.Busy = false; f.Text.gameObject.SetActive(false); continue; }
                Vector3 sp = cam.WorldToScreenPoint(f.World + Vector3.up * k * 1.1f);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, sp, null, out Vector2 local);
                f.Text.rectTransform.anchoredPosition = local;
                float pop = k < 0.15f ? Mathf.Lerp(0.4f, 1.25f, k / 0.15f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((k - 0.15f) / 0.2f));
                f.Text.transform.localScale = Vector3.one * pop * f.Scale;
                var c = f.Text.color;
                c.a = k > 0.65f ? 1f - (k - 0.65f) / 0.35f : 1f;
                f.Text.color = c;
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
            if (!w.Enabled) wave.text = Loc.T("village.safe");
            else if (w.Active) wave.text = Loc.F("wave.attack", w.Number);
            else
            {
                int s = Mathf.CeilToInt(w.Countdown);
                wave.text = Loc.F("wave.next", w.Number, (s / 60) + ":" + (s % 60).ToString("00"));
            }
            wave.color = w.Active ? Art.Hex("#FF8A65") : Color.white;

            // 2x income button: offered once the stall has made its first sales.
            bool offer = Game.I.Counter.Sold >= 3 || Game.I.BoostLeft > 0f || Game.I.Save.tutorialStep >= 6;
            if (boostButton.gameObject.activeSelf != offer) boostButton.gameObject.SetActive(offer);
            if (offer)
            {
                float left = Game.I.BoostLeft;
                if (left > 0f)
                {
                    int s = Mathf.CeilToInt(left);
                    boostText.text = Loc.F("ad.boost.on", (s / 60) + ":" + (s % 60).ToString("00"));
                    boostBg.color = Art.Hex("#F9A825");
                }
                else
                {
                    boostText.text = Loc.T("ad.boost");
                    boostBg.color = AdService.RewardedReady ? Art.Hex("#1E88E5") : Art.Hex("#78909C");
                    boostButton.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 3f) * 0.03f);
                }
            }

            float dmg = Mathf.Clamp01((damageUntil - Time.unscaledTime) / 0.35f);
            var p = Game.I.Player;
            float low = p != null && !p.Fainted && p.Hp < p.MaxHp * 0.3f ? 0.25f + Mathf.Sin(Time.unscaledTime * 6f) * 0.1f : 0f;
            damage.color = new Color(0.85f, 0.05f, 0.02f, Mathf.Max(dmg * 0.55f, low));
            UpdateFloaters();

            if (Time.unscaledTime > toastUntil) toast.text = "";
            if (bannerBg.gameObject.activeSelf && Time.unscaledTime > bannerUntil) bannerBg.gameObject.SetActive(false);
        }
    }
}
