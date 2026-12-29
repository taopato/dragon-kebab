using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DragonKebab
{
    public sealed class Hud : MonoBehaviour
    {
        public RectTransform Root, Safe;
        public UpgradePanel Upgrades;
        private Text money, wave, toast, banner, hint, boostText, streakText;
        private RectTransform streakPill;
        private RectTransform offArrowIcon;
        private RectTransform moneyPill, hintPill, offArrow, gear, boostButton, mapButton;
        private RectTransform questPill, questFill;
        private Image questBg, questFillImage;
        private Text questText, questCount, questReward;
        private RectTransform settings, settingsPanel, soundRow, langRow, vibrationRow, privacyRow, privacyPolicyRow, shareRow, rateRow, resetRow, closeRow, closeX;
        private UiKit.Button resetButton;
        private Image muteIcon;
        private float timeScaleWas = 1f;
        public bool SettingsOpen => settings != null && settings.gameObject.activeSelf;
        // Phone thumbs need about 44 pt: buttons are 120 canvas units and their hit area reaches further.
        private const float ButtonSize = 120f, TouchSlop = 28f;
        private Image mapDot;
        private Image bannerBg, damage, frost, heat, boostBg;
        private float toastUntil, bannerUntil, damageUntil;
        private int shownMoney, lastMoneyText = -1, lastDiamondText = -1;
        private Text muteLabel, langLabel, vibrationLabel, resetLabel, privacyLabel, versionLabel;
        private float coinTrailAt;
        private int activeCoinTrails;
        private bool resetArmed;
        private Rect lastSafe;
        private int safeWidth, safeHeight;
        private static readonly Color Cream = Art.Hex("#F9E8CA");
        private static readonly Color Border = Art.Hex("#AD8C5F");
        private static readonly Color Panel = Art.Hex("#28322C");

        private sealed class Floater { public Text Text; public Image Icon; public Vector3 World; public float Start, Life, Scale; public bool Busy; }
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

        private GemMarket gemMarket;
        private ReturnRewards returnRewards;
        private DailyRewards dailyRewards;
        private ExitPrompt exitPrompt;
        // Android adds its virtual keyboard with the first back press, and sends press and release in one frame.
        // Polling Keyboard.current misses that first press; an action does not.
        private readonly InputAction back = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
        private RectTransform dailyButton;
        private Image dailyDot;
        private RectTransform raidPanel, raidFill;
        private Image raidIcon;
        private Text raidLabel;
        private RectTransform gemPill;
        private Text gemText;

        private void Build()
        {
            damage = Ui.Image(Root, Sprites.Of(Sprites.Vignette), new Color(0.9f, 0.1f, 0.05f, 0f), Vector2.zero, Vector2.zero);
            damage.rectTransform.anchorMin = Vector2.zero; damage.rectTransform.anchorMax = Vector2.one;
            damage.rectTransform.sizeDelta = Vector2.zero;
            frost = Ui.Image(Root, Sprites.Of(Sprites.Vignette), new Color(0.55f, 0.8f, 1f, 0f), Vector2.zero, Vector2.zero);
            frost.rectTransform.anchorMin = Vector2.zero; frost.rectTransform.anchorMax = Vector2.one;
            frost.rectTransform.sizeDelta = Vector2.zero;
            frost.raycastTarget = false;
            heat = Ui.Image(Root, Sprites.Of(Sprites.Vignette), new Color(1f, 0.55f, 0.15f, 0f), Vector2.zero, Vector2.zero);
            heat.rectTransform.anchorMin = Vector2.zero; heat.rectTransform.anchorMax = Vector2.one;
            heat.rectTransform.sizeDelta = Vector2.zero;
            heat.raycastTarget = false;
            Joystick.Create(Root);
            Safe = Ui.Rect("Safe", Root, Vector2.zero, Vector2.zero, Vector2.zero);
            Safe.anchorMin = Vector2.zero; Safe.anchorMax = Vector2.one; Safe.offsetMin = Safe.offsetMax = Vector2.zero;
            ApplySafeArea();

            moneyPill = FramedPanel(Safe, new Vector2(146, -64), new Vector2(240, 83), new Vector2(0, 1));
            Ui.Image(moneyPill, Sprites.Of(Sprites.Bill), Art.Hex("#DADF9C"), new Vector2(-78, 0), new Vector2(62, 42));
            money = Ui.Label(moneyPill, "0", 46, Cream, new Vector2(32, 1), new Vector2(130, 72), null, TextAnchor.MiddleLeft);

            streakPill = FramedPanel(Safe, new Vector2(354, -64), new Vector2(151, 64), new Vector2(0f, 1f));
            Ui.Image(streakPill, Sprites.Of(Sprites.Flame), Color.white, new Vector2(-49, 0), new Vector2(31, 35));
            streakText = Ui.Label(streakPill, "", 30, Cream, new Vector2(15, 0), new Vector2(100, 56));
            streakPill.gameObject.SetActive(false);

            gemPill = FramedPanel(Safe, new Vector2(499, -64), new Vector2(134, 76), new Vector2(0, 1));
            Ui.Image(gemPill, Sprites.Of(Sprites.Gem), Color.white, new Vector2(-41, 0), new Vector2(39, 39));
            gemText = Ui.Label(gemPill, "", 33, Art.Hex("#9DE8FD"), new Vector2(23, 0), new Vector2(78, 57));

            var wavePill = FramedPanel(Safe, new Vector2(-302, -64), new Vector2(304, 83), new Vector2(1, 1));
            Ui.Image(wavePill, Sprites.Of(Sprites.Heart), Art.Hex("#D6AC72"), new Vector2(-118, 0), new Vector2(34, 34));
            wave = Ui.Label(wavePill, "", 33, Cream, new Vector2(19, 0), new Vector2(246, 68));
            wave.resizeTextForBestFit = true;
            wave.resizeTextMinSize = 24;
            wave.resizeTextMaxSize = 33;
            wave.horizontalOverflow = HorizontalWrapMode.Wrap;
            wave.verticalOverflow = VerticalWrapMode.Truncate;
            wave.rectTransform.sizeDelta = new Vector2(246f, 43f);

            boostBg = Ui.Image(Safe, Sprites.RoundRect, Art.Hex("#3D6656"), new Vector2(140, -160), new Vector2(222, 82), new Vector2(0, 1));
            boostButton = boostBg.rectTransform;
            Ui.Image(boostButton, Sprites.Of(Sprites.Play), Cream, new Vector2(-76, 0), new Vector2(44, 44));
            boostText = Ui.Label(boostButton, "", 31, Cream, new Vector2(21, 0), new Vector2(164, 70));

            gear = FramedPanel(Safe, new Vector2(-82, -74), new Vector2(ButtonSize, ButtonSize - 8f), new Vector2(1, 1));
            Ui.Image(gear, Sprites.Of(Sprites.Gear), Cream, Vector2.zero, new Vector2(70, 70));
            mapButton = FramedPanel(Safe, new Vector2(-82, -202), new Vector2(ButtonSize, ButtonSize - 8f), new Vector2(1, 1));
            Ui.Image(mapButton, Sprites.Of(Sprites.MapIcon), Color.white, Vector2.zero, new Vector2(92, 92));
            mapDot = Ui.Image(mapButton, Sprites.Of(Sprites.Circle), Art.Hex("#E53935"), new Vector2(46, 42), new Vector2(30, 30));
            dailyButton = FramedPanel(Safe, new Vector2(82, -274), new Vector2(ButtonSize, ButtonSize - 8f), new Vector2(0, 1));
            Ui.Image(dailyButton, Sprites.Of(Sprites.StarIcon), Color.white, Vector2.zero, new Vector2(68, 68));
            dailyDot = Ui.Image(dailyButton, Sprites.Of(Sprites.Circle), UiKit.Red, new Vector2(46f, 42f), new Vector2(30f, 30f));
            dailyButton.gameObject.SetActive(false);
            BuildSettings();
            Joystick.BlocksStart = OnTap;

            hintPill = FramedPanel(Safe, new Vector2(0, -251), new Vector2(716, 76), new Vector2(0.5f, 1));
            hint = Ui.Label(hintPill, "", 35, Cream, Vector2.zero, new Vector2(686, 65));
            hint.resizeTextForBestFit = true;
            hint.resizeTextMinSize = 24;
            hint.resizeTextMaxSize = 35;
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;

            BuildQuestBar();
            BuildRaidBar();
            Upgrades = UpgradePanel.Create(this);

            toast = Ui.Label(Root, "", 49, Cream, new Vector2(0, 220), new Vector2(950, 105));
            Ui.Outline(toast, new Color(0.18f, 0.13f, 0.1f, 0.94f), 3f);
            bannerBg = Ui.Image(Root, Sprites.RoundRect, Panel, new Vector2(0, 450), new Vector2(790, 108));
            banner = Ui.Label(bannerBg.transform, "", 49, Cream, Vector2.zero, new Vector2(758, 98));
            Ui.Outline(banner, new Color(0, 0, 0, 0.28f), 2f);
            bannerBg.gameObject.SetActive(false);

            // Edge badge for an off-screen goal: a round gold-rimmed button with the arrow turning inside it.
            offArrow = Ui.Image(Root, Sprites.Of(Sprites.Circle), Art.Hex("#5D3208"), Vector2.zero, new Vector2(112, 112)).rectTransform;
            Ui.Image(offArrow, Sprites.Of(Sprites.Circle), Art.Hex("#FFC21A"), Vector2.zero, new Vector2(100, 100));
            Ui.Image(offArrow, Sprites.Of(Sprites.Circle), Art.Hex("#3E2723"), Vector2.zero, new Vector2(84, 84));
            offArrowIcon = Ui.Image(offArrow, Sprites.Of(Sprites.Arrow), Art.Hex("#FFC21A"), Vector2.zero, new Vector2(62, 62)).rectTransform;
            offArrow.gameObject.SetActive(false);

            Game.I.Economy.Changed += _ => Tween.Pop(moneyPill, 0.08f, 0.15f, Vector3.one);
            shownMoney = Game.I.Economy.Money;
            gemMarket = new GemMarket(Safe);
            returnRewards = new ReturnRewards(Root);
            dailyRewards = new DailyRewards(Root);
            exitPrompt = new ExitPrompt(Root);
            RefreshMenu();
        }

        // One goal at a time under the top bar: text, progress line and the reward; tap to collect when done.
        private void BuildQuestBar()
        {
            questPill = FramedPanel(Safe, new Vector2(0, -262), new Vector2(760, 104), new Vector2(0.5f, 1));
            questBg = questPill.GetChild(0).GetComponent<Image>();
            Ui.Image(questPill, Sprites.Of(Sprites.Star), Art.Hex("#FFD54F"), new Vector2(-330, 6), new Vector2(54, 54));
            questText = Ui.Label(questPill, "", 34, Cream, new Vector2(-60, 8), new Vector2(480, 60), null, TextAnchor.MiddleLeft);
            questText.resizeTextForBestFit = true;
            questText.resizeTextMinSize = 22;
            questText.resizeTextMaxSize = 34;
            questText.horizontalOverflow = HorizontalWrapMode.Wrap;
            questCount = Ui.Label(questPill, "", 28, Art.Hex("#FFE082"), new Vector2(170, 8), new Vector2(110, 50));
            var chip = Ui.Image(questPill, Sprites.RoundRect, Art.Hex("#3D6656"), new Vector2(295, 6), new Vector2(140, 62)).rectTransform;
            Ui.Image(chip, Sprites.Of(Sprites.Bill), Art.Hex("#DADF9C"), new Vector2(-40, 0), new Vector2(44, 30));
            questReward = Ui.Label(chip, "", 32, Cream, new Vector2(20, 0), new Vector2(90, 56));
            var track = Ui.Image(questPill, Sprites.RoundRect, new Color(0f, 0f, 0f, 0.35f), new Vector2(0, -38), new Vector2(700, 12)).rectTransform;
            questFillImage = Ui.Image(track, Sprites.RoundRect, Art.Hex("#8BC34A"), Vector2.zero, new Vector2(700, 12));
            questFill = questFillImage.rectTransform;
            questFill.anchorMin = questFill.anchorMax = new Vector2(0f, 0.5f);
            questFill.pivot = new Vector2(0f, 0.5f);
            questFill.anchoredPosition = Vector2.zero;
            questPill.gameObject.SetActive(false);
        }

        private void BuildRaidBar()
        {
            raidPanel = FramedPanel(Safe, new Vector2(0f, -360f), new Vector2(695f, 76f), new Vector2(0.5f, 1f));
            raidIcon = Ui.Image(raidPanel, Sprites.Of(Sprites.FlameIcon), Color.white, new Vector2(-293f, 0f), new Vector2(52, 52));
            raidLabel = Ui.Label(raidPanel, "", 35, Cream, new Vector2(22f, 5f), new Vector2(574f, 56f));
            raidLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            raidLabel.verticalOverflow = VerticalWrapMode.Truncate;
            raidLabel.resizeTextForBestFit = true;
            raidLabel.resizeTextMinSize = 24;
            raidLabel.resizeTextMaxSize = raidLabel.fontSize;
            raidFill = Ui.Image(raidPanel, Sprites.RoundRect, Art.Hex("#EF704B"), new Vector2(-263f, -28f), new Vector2(552f, 11f)).rectTransform;
            raidFill.pivot = new Vector2(0f, 0.5f);
            raidPanel.gameObject.SetActive(false);
        }

        private void UpdateRaidBar()
        {
            var waves = Game.I.Waves;
            var boss = waves.Boss;
            bool bossActive = boss != null && !boss.Dead;
            bool show = bossActive || waves.Previewing;
            if (raidPanel.gameObject.activeSelf != show) raidPanel.gameObject.SetActive(show);
            if (!show) return;
            raidFill.gameObject.SetActive(bossActive);
            if (bossActive)
            {
                raidIcon.sprite = Sprites.Of(Sprites.FlameIcon);
                raidLabel.text = Loc.T(waves.KingBattle ? "king.title" : "raid.boss");
                raidFill.sizeDelta = new Vector2(552f * boss.Hp / boss.MaxHp, 11f);
                return;
            }
            Texture2D icon = waves.NextPattern switch
            {
                RaidPattern.Swarm => Sprites.Speed,
                RaidPattern.Armored => Sprites.ShieldIcon,
                _ => Sprites.BowIcon
            };
            raidIcon.sprite = Sprites.Of(icon);
            int count = waves.PreviewCount;
            raidLabel.text = Loc.F(count == 1 ? "raid.preview.one" : "raid.preview", Loc.T("raid." + waves.NextPattern), count,
                Mathf.Max(1, Mathf.CeilToInt(waves.Countdown)));
        }

        private void UpdateQuestBar()
        {
            var q = Game.I.Quests;
            bool show = q != null && q.Active && !Upgrades.IsOpen && !hintPill.gameObject.activeSelf;
            if (questPill.gameObject.activeSelf != show) questPill.gameObject.SetActive(show);
            if (!show) return;
            bool done = q.Done;
            questText.text = done ? Loc.T("q.claim") : q.Text();
            questCount.text = done ? "" : q.ProgressText;
            questReward.text = "+" + Ui.Money(q.Current.Reward * Game.I.IncomeMultiplier);
            questFill.sizeDelta = new Vector2(700f * q.Fraction, 12f);
            questBg.color = done ? Color.Lerp(Panel, Art.Hex("#7CA34B"), 0.55f + Mathf.Sin(Time.unscaledTime * 6f) * 0.15f) : Panel;
            questPill.localScale = Vector3.one * (done ? 1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 0.04f : 1f);
        }

        private const float SettingsHeight = 1371f, SettingsRowStep = 131f;

        // Full-screen settings sheet: the game pauses behind it and every row is a big button.
        private void BuildSettings()
        {
            settings = Ui.Image(Root, Sprites.Of(Texture2D.whiteTexture), new Color(0.05f, 0.06f, 0.05f, 0.62f), Vector2.zero, Vector2.zero).rectTransform;
            settings.anchorMin = Vector2.zero; settings.anchorMax = Vector2.one; settings.sizeDelta = Vector2.zero;
            settingsPanel = UiKit.Card(settings, new Vector2(0, 40), new Vector2(900, SettingsHeight), UiKit.Paper, UiKit.PaperRim, new Vector2(0.5f, 0.5f), 10f, 16f);
            closeX = UiKit.SheetHeader(settingsPanel, Loc.T("menu.title"), 880f);

            muteLabel = Row(settingsPanel, 270, Art.Hex("#2F9E8F"), Sprites.SpeakerIcon, out soundRow, out _);
            muteIcon = soundRow.GetComponentsInChildren<Image>()[^1];
            langLabel = Row(settingsPanel, 120, Art.Hex("#2F7FD0"), Sprites.GlobeIcon, out langRow, out _);
            vibrationLabel = Row(settingsPanel, 0f, Art.Hex("#617E4C"), Sprites.HeartIcon, out vibrationRow, out _);
            privacyLabel = Row(settingsPanel, -30, Art.Hex("#6A5ACD"), Sprites.ShieldIcon, out privacyRow, out _);
            var policy = Row(settingsPanel, -165f, Art.Hex("#546E7A"), Sprites.GlobeIcon, out privacyPolicyRow, out _);
            policy.text = Loc.T("menu.privacy.policy");
            // The rate half exists only where the store has a page to open; otherwise share takes the whole row.
            bool rate = StoreLinks.CanRate;
            var share = Row(settingsPanel, 0f, Art.Hex("#C2571A"), Sprites.ShareIcon, out shareRow, out _, rate ? 370f : 760f);
            share.text = Loc.T("menu.share");
            if (rate)
            {
                Row(settingsPanel, 0f, Art.Hex("#B07A10"), Sprites.StarIcon, out rateRow, out _, 370f).text = Loc.T("menu.rate");
                shareRow.anchoredPosition = new Vector2(-195f, 0f);
                rateRow.anchoredPosition = new Vector2(195f, 0f);
            }
            resetLabel = Row(settingsPanel, -180, Art.Hex("#A0522D"), Sprites.ResetIcon, out resetRow, out resetButton);
            var close = Row(settingsPanel, -507.5f, UiKit.Green, null, out closeRow, out _);
            close.text = Loc.T("menu.close");
            close.fontSize = 52;
            versionLabel = Ui.Label(settingsPanel, "", 30, UiKit.InkSoft, new Vector2(0, -627.5f), new Vector2(700, 50));
            versionLabel.text = Loc.F("menu.version", Application.version);
            settings.gameObject.SetActive(false);
        }

        // A raised button row with a round icon at the left.
        private static Text Row(RectTransform parent, float y, Color color, Texture2D icon, out RectTransform row, out UiKit.Button button, float width = 760f)
        {
            button = UiKit.Button3D(parent, new Vector2(0, y), new Vector2(width, 124), color);
            row = button.Root;
            var face = button.Face.rectTransform;
            var label = Ui.Label(face, "", 44, Color.white, new Vector2(icon != null ? 50 : 0, 0), new Vector2(width - 160f, 110));
            Ui.Outline(label, UiKit.Darken(color, 0.45f), 3f);
            if (icon != null)
            {
                Ui.Image(face, Sprites.Of(Sprites.Circle), new Color(1f, 1f, 1f, 0.9f), new Vector2(80f - width * 0.5f, 0), new Vector2(96, 96));
                Ui.Image(face, Sprites.Of(icon), Color.white, new Vector2(80f - width * 0.5f, 0), new Vector2(76, 76));
            }
            return label;
        }

        public void OpenGemMarket() => gemMarket.Open();
        internal void DebugBuyEmblem() => gemMarket.DebugBuyEmblem();
        internal void DebugOpenDaily() { if (!returnRewards.IsOpen) dailyRewards.Open(); }
        internal void DebugDoubleOffline() => returnRewards.DebugDouble();

        public void OpenSettings(bool open)
        {
            if (open == SettingsOpen) return;
            settings.gameObject.SetActive(open);
            if (open) settings.SetAsLastSibling();   // above floating numbers and toasts
            resetArmed = false;
            RefreshMenu();
            if (open)
            {
                timeScaleWas = Time.timeScale;
                if (!(Debug.isDebugBuild && Game.Dev.Shots.Count > 0)) Time.timeScale = 0f;
                // Shrinks to fit squat screens (tablets, unfolded phones).
                Tween.Pop(settingsPanel, 0.06f, 0.2f, Vector3.one * Mathf.Min(1f, (Root.rect.height - 120f) / SettingsHeight));
            }
            else Time.timeScale = timeScaleWas;
        }

        private static RectTransform FramedPanel(Transform parent, Vector2 position, Vector2 size, Vector2 anchor)
        {
            var border = Ui.Image(parent, Sprites.RoundRect, Border, position, size, anchor).rectTransform;
            Ui.Image(border, Sprites.RoundRect, Panel, Vector2.zero, size - new Vector2(4f, 4f));
            return border;
        }

        private void ApplySafeArea()
        {
            Rect s = Screen.safeArea;
            int width = Screen.width, height = Screen.height;
            if (!Ui.TryApplySafeArea(Safe, s, width, height)) return;
            lastSafe = s;
            safeWidth = width;
            safeHeight = height;
        }

        private static bool Inside(RectTransform r, Vector2 screen) => Inside(r, screen, 0f);

        // Hit test with extra margin around the graphic, in canvas units.
        private static bool Inside(RectTransform r, Vector2 screen, float slop)
        {
            if (!r.gameObject.activeInHierarchy
                || !RectTransformUtility.ScreenPointToLocalPointInRectangle(r, screen, null, out Vector2 local)) return false;
            Rect rect = r.rect;
            return local.x >= rect.xMin - slop && local.x <= rect.xMax + slop && local.y >= rect.yMin - slop && local.y <= rect.yMax + slop;
        }

        // Android's back button arrives as Escape: it closes the topmost panel, or asks before leaving the game.
        private void Back()
        {
            if (exitPrompt.IsOpen) exitPrompt.Close();
            else if (WorldMap.IsOpen) WorldMap.Close();
            else if (returnRewards.IsOpen) returnRewards.Back();
            else if (dailyRewards.IsOpen) dailyRewards.Close();
            else if (gemMarket.IsOpen) gemMarket.Back();
            else if (SettingsOpen) OpenSettings(false);
            else if (Upgrades.IsOpen) Upgrades.Dismiss();
            // iPhone apps do not quit themselves; Escape there can only come from an external keyboard.
            else if (Application.platform != RuntimePlatform.IPhonePlayer) exitPrompt.Open();
        }

        private bool OnTap(Vector2 screen)
        {
            if (exitPrompt.Tap(screen)) return true;
            if (WorldMap.IsOpen) return true;
            if (returnRewards.Tap(screen) || dailyRewards.Tap(screen)) return true;
            if (gemMarket.Tap(screen)) return true;
            if (SettingsOpen) { SettingsTap(screen); return true; }
            if (Upgrades.Tap(screen)) return true;
            if (Inside(questPill, screen, 12f))
            {
                if (Game.I.Quests.Claim()) Tween.Pop(questPill, 0.12f, 0.25f, Vector3.one);
                return true;
            }
            if (Game.I.GemsVisible && Inside(gemPill, screen))
            {
                gemMarket.Open();
                return true;
            }
            if (Inside(dailyButton, screen, TouchSlop))
            {
                dailyRewards.Open();
                return true;
            }
            if (Inside(mapButton, screen, TouchSlop))
            {
                WorldMap.Open();
                return true;
            }
            if (Inside(gear, screen, TouchSlop))
            {
                OpenSettings(true);
                return true;
            }
            if (Inside(boostButton, screen, TouchSlop * 0.5f))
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
            if (Game.I.GemsVisible)
                foreach (var def in Game.I.Unlocks.VisiblePads())
                    if (def.Pad.TryGemTap(screen)) return true;
            return false;
        }

        private void SettingsTap(Vector2 screen)
        {
            const float slop = 10f;
            if (Inside(closeX, screen, TouchSlop) || Inside(closeRow, screen, slop)) { OpenSettings(false); return; }
            if (Inside(soundRow, screen, slop))
            {
                Sfx.Muted = !Sfx.Muted;
                Game.I.Save.muted = Sfx.Muted;
                Game.I.SaveNow();
                RefreshMenu();
                Tween.Pop(soundRow, 0.08f, 0.15f, Vector3.one);
                return;
            }
            if (Inside(langRow, screen, slop)) { OpenSettings(false); Game.I.SwitchLanguage(); return; }
            if (Inside(vibrationRow, screen, slop))
            {
                var save = Game.I.Save;
                save.disableHaptics = !save.disableHaptics;
                if (!save.disableHaptics) Haptics.Light();
                Game.I.SaveNow();
                RefreshMenu();
                return;
            }
            if (Inside(privacyRow, screen, slop)) { AdService.ShowPrivacyOptions(() => { }); return; }
            if (Inside(privacyPolicyRow, screen, slop))
            {
                Application.OpenURL("https://taopato.github.io/dragon-kebab/privacy.html" + (Loc.English ? "#english" : "#turkce"));
                return;
            }
            if (Inside(shareRow, screen, slop))
            {
                if (!StoreLinks.Share()) { OpenSettings(false); Toast(Loc.T("menu.share.copied")); }
                return;
            }
            if (rateRow != null && Inside(rateRow, screen, slop))
            {
                if (!StoreLinks.Rate()) { OpenSettings(false); Toast(Loc.T("menu.rate.failed")); }
                return;
            }
            if (Inside(resetRow, screen, slop))
            {
                if (resetArmed) { OpenSettings(false); Game.I.ResetProgress(); return; }
                resetArmed = true;
                RefreshMenu();
                Tween.Pop(resetRow, 0.1f, 0.2f, Vector3.one);
                return;
            }
            if (!Inside(settingsPanel, screen)) OpenSettings(false);
        }

        private void RefreshMenu()
        {
            muteLabel.text = Loc.T(Sfx.Muted ? "menu.sound.off" : "menu.sound.on");
            langLabel.text = Loc.English ? "Language: English  ›  Türkçe" : "Dil: Türkçe  ›  English";
            privacyLabel.text = Loc.T("menu.privacy");
            bool privacy = AdService.PrivacyOptionsRequired;
            privacyRow.gameObject.SetActive(privacy);
            // Rows close up when the privacy row is not needed.
            vibrationLabel.text = Loc.T(Game.I.Save.disableHaptics ? "menu.haptics.off" : "menu.haptics.on");
            float y = 442.5f;
            foreach (var row in new[] { soundRow, langRow, vibrationRow, privacyRow, privacyPolicyRow, shareRow, resetRow })
            {
                if (!row.gameObject.activeSelf) continue;
                row.anchoredPosition = new Vector2(row.anchoredPosition.x, y);
                if (row == shareRow && rateRow != null) rateRow.anchoredPosition = new Vector2(rateRow.anchoredPosition.x, y);
                y -= SettingsRowStep;
            }
            resetLabel.text = Loc.T(resetArmed ? "menu.reset.sure" : "menu.reset");
            resetButton.SetColor(Art.Hex(resetArmed ? "#D32F2F" : "#A0522D"));
            muteIcon.sprite = Sprites.Of(Sfx.Muted ? Sprites.SpeakerOffIcon : Sprites.SpeakerIcon);
        }

        internal void ClearToast() => toast.text = "";

        public void Toast(string text, float seconds = 1.8f, float y = 220f)
        {
            if (gemMarket?.IsOpen == true && y == 220f) return;
            toast.rectTransform.anchoredPosition = new Vector2(0f, y);
            toast.text = text;
            toastUntil = Time.unscaledTime + seconds;
            Tween.Pop(toast.transform, 0.3f, 0.3f, Vector3.one);
        }

        public void Banner(string text, Color color)
        {
            banner.text = text;
            bannerBg.color = Color.Lerp(Panel, color, 0.35f);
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

        public void CoinTrail(Vector3 from)
        {
            if (Time.unscaledTime < coinTrailAt || activeCoinTrails >= Balance.CoinTrailMaxVisible) return;
            Vector3 screen = Game.I.Cam.WorldToScreenPoint(from);
            if (screen.z <= 0f || screen.x < 0f || screen.x > Screen.width || screen.y < 0f || screen.y > Screen.height) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screen, null, out var local);
            coinTrailAt = Time.unscaledTime + Balance.CoinTrailInterval;
            for (int i = 0; i < Balance.CoinTrailCount; i++)
            {
                var trail = Ui.Image(Root, Sprites.Of(Sprites.CoinIcon), Color.white,
                    local + new Vector2(i * 18f - 27f, (i % 2) * 23f), new Vector2(56f, 56f)).rectTransform;
                activeCoinTrails++;
                Tween.FlyTo(trail, moneyPill, new Vector3(-78f, 0f), 0.37f + i * 0.055f, 55f + i * 23f, () =>
                {
                    Destroy(trail.gameObject);
                    activeCoinTrails--;
                    Tween.Pop(moneyPill, 0.12f, 0.20f, Vector3.one);
                });
            }
        }

        public void DamageFlash() => damageUntil = Time.unscaledTime + 0.35f;

        // Pop-up number or word floating up from a world position (damage, crits, combos).
        public void Float(Vector3 world, string text, Color color, float scale = 1f)
            => FloatGraphic(world, text, color, scale, null);

        public void FloatMood(Vector3 world, CustomerMood mood)
            => FloatGraphic(world, "", Color.white, 1f, Sprites.CustomerFace(mood));

        private void FloatGraphic(Vector3 world, string text, Color color, float scale, Sprite icon)
        {
            Floater f = floaters.Find(x => !x.Busy);
            if (f == null)
            {
                if (floaters.Count >= 40) return;
                var t = Ui.Label(Root, "", 64, Color.white, Vector2.zero, new Vector2(500, 110));
                Ui.Outline(t, new Color(0.15f, 0.05f, 0f, 0.95f), 4f);
                var image = Ui.Image(t.transform, null, Color.white, Vector2.zero, new Vector2(62, 62));
                f = new Floater { Text = t, Icon = image };
                floaters.Add(f);
            }
            f.Busy = true;
            f.Text.text = text;
            f.Text.color = color;
            f.Icon.sprite = icon;
            f.Icon.enabled = icon != null;
            f.Icon.color = Color.white;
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
                bool visible = gemMarket?.IsOpen != true;
                if (f.Text.gameObject.activeSelf != visible) f.Text.gameObject.SetActive(visible);
                if (!visible) continue;
                Vector3 sp = cam.WorldToScreenPoint(f.World + Vector3.up * k * 1.1f);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, sp, null, out Vector2 local);
                f.Text.rectTransform.anchoredPosition = local;
                float pop = k < 0.15f ? Mathf.Lerp(0.4f, 1.25f, k / 0.15f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((k - 0.15f) / 0.2f));
                f.Text.transform.localScale = Vector3.one * pop * f.Scale;
                var c = f.Text.color;
                c.a = k > 0.65f ? 1f - (k - 0.65f) / 0.35f : 1f;
                f.Text.color = c;
                f.Icon.color = new Color(1f, 1f, 1f, c.a);
            }
        }

        // Points at a world target that is outside the screen.
        public void PointAt(Vector3? world)
        {
            if (world == null) { offArrow.gameObject.SetActive(false); return; }
            Vector3 sp = Game.I.Cam.WorldToScreenPoint(world.Value);
            bool behind = sp.z < 0f;
            float m = 0.08f;
            // On screen (even under the top bar) the 3D arrow above the target already shows the way.
            bool inside = !behind && sp.x > 0f && sp.x < Screen.width && sp.y > 0f && sp.y < Screen.height;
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
            offArrow.anchoredPosition = local;
            offArrow.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.06f);
            offArrowIcon.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f);
            offArrowIcon.anchoredPosition = dir * 6f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
        }

        private void OnEnable() => back.Enable();

        private void OnDisable() => back.Disable();

        private void OnDestroy() => back.Dispose();

        private void Update()
        {
            if (Screen.safeArea != lastSafe || Screen.width != safeWidth || Screen.height != safeHeight) ApplySafeArea();
            if (back.WasPressedThisFrame()) Back();
            if (!exitPrompt.IsOpen && !SettingsOpen && !dailyRewards.IsOpen && !gemMarket.IsOpen && !WorldMap.IsOpen && !Upgrades.IsOpen)
                returnRewards.Refresh();
            bool dailyVisible = Game.I.GemsVisible;
            if (dailyButton.gameObject.activeSelf != dailyVisible) dailyButton.gameObject.SetActive(dailyVisible);
            if (dailyVisible) dailyDot.enabled = Game.I.Save.ClaimableDailyDay(System.DateTime.UtcNow) > 0;
            int target = Game.I.Economy.Money;
            if (shownMoney != target)
            {
                int step = Mathf.Max(1, Mathf.Abs(target - shownMoney) / 8);
                shownMoney = shownMoney < target ? Mathf.Min(target, shownMoney + step) : Mathf.Max(target, shownMoney - step);
            }
            if (lastMoneyText != shownMoney)
            {
                lastMoneyText = shownMoney;
                money.text = Ui.Money(shownMoney);
            }
            bool gemsVisible = Game.I.GemsVisible;
            if (gemPill.gameObject.activeSelf != gemsVisible) gemPill.gameObject.SetActive(gemsVisible);
            if (lastDiamondText != Game.I.Save.diamonds)
            {
                lastDiamondText = Game.I.Save.diamonds;
                gemText.text = Ui.Money(lastDiamondText);
            }
            bool chest = Regions.AnyChestReady() || Regions.CanTravel(Regions.CurrentIndex);
            if (mapDot.gameObject.activeSelf != chest) mapDot.gameObject.SetActive(chest);
            int streak = Game.I.HappyStreak;
            if (streakPill.gameObject.activeSelf != (streak > 0)) streakPill.gameObject.SetActive(streak > 0);
            if (streak > 0) streakText.text = Balance.HappyStreakMultiplier(streak).ToString("×0.00", Loc.Culture);

            var w = Game.I.Waves;
            if (!w.Enabled) wave.text = Loc.T("village.safe");
            else if (w.Active) wave.text = Loc.T("wave.attack");
            else
            {
                int s = Mathf.CeilToInt(w.Countdown);
                wave.text = Loc.F("wave.next", w.Number, Loc.Countdown(s));
            }
            wave.color = w.Active ? Art.Hex("#FFC29E") : Cream;

            bool offer = Game.I.BoostLeft > 0f || (Game.I.Tutorial.IsComplete && Time.time >= Balance.IncomeOfferDelay);
            if (boostButton.gameObject.activeSelf != offer) boostButton.gameObject.SetActive(offer);
            if (offer)
            {
                float left = Game.I.BoostLeft;
                if (left > 0f)
                {
                    int s = Mathf.CeilToInt(left);
                    boostText.text = Loc.F("ad.boost.on", Loc.Countdown(s));
                    boostBg.color = Art.Hex("#8A642F");
                }
                else
                {
                    boostText.text = Loc.T("ad.boost");
                    boostBg.color = AdService.RewardedReady ? Art.Hex("#3D6656") : Art.Hex("#555E54");
                    boostButton.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 3f) * 0.03f);
                }
            }

            float dmg = Mathf.Clamp01((damageUntil - Time.unscaledTime) / 0.35f);
            var p = Game.I.Player;
            float low = p != null && !p.Fainted && p.Hp < p.MaxHp * 0.3f ? 0.25f + Mathf.Sin(Time.unscaledTime * 6f) * 0.1f : 0f;
            damage.color = new Color(0.85f, 0.05f, 0.02f, Mathf.Max(dmg * 0.55f, low));
            frost.color = new Color(0.62f, 0.85f, 1f, Warmth.Active ? Warmth.Chill * 0.45f : 0f);
            heat.color = new Color(1f, 0.55f, 0.15f, Desert.Active ? Desert.Heat * 0.38f : 0f);
            UpdateFloaters();
            UpdateQuestBar();
            UpdateRaidBar();

            if (Time.unscaledTime > toastUntil) toast.text = "";
            if (bannerBg.gameObject.activeSelf && Time.unscaledTime > bannerUntil) bannerBg.gameObject.SetActive(false);
        }
    }
}
