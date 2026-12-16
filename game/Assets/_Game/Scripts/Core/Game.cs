using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DragonKebab
{
    // Boots the whole game from code into the empty Main scene.
    public sealed class Game : MonoBehaviour
    {
        public static Game I;
        public static DevArgs Dev;
        private static SaveData testTravelSave;

        public Economy Economy;
        public SaveData Save;
        public Player Player;
        public Counter Counter;
        public readonly List<Grill> Grills = new List<Grill>();
        public UnlockManager Unlocks;
        public Upgrades Upgrades;
        public WaveManager Waves;
        public ForestSpawner Forest;
        public Gate Gate;
        public Barracks Barracks;
        public MeatDepot Depot;
        public int MeatHarvested { get; private set; }
        public int DrinksServed { get; set; }

        public int MeatSpoiled { get; private set; }
        public void RecordHarvest(int meat) => MeatHarvested += meat;
        public void RecordSpoil(int meat) => MeatSpoiled += meat;
        public AyranBarrel Ayran;
        public DriveThru Drive;
        public Hud Hud;
        public Camera Cam;
        public Tutorial Tutorial;
        public Quests Quests;
        public int PlayerKills { get; private set; }
        public int FastServed { get; private set; }
        public void RecordKill() => PlayerKills++;
        public void RecordFastService() => FastServed++;

        public int KebabPrice = Balance.KebabPrice;
        public int Popularity;
        public int HappyStreak { get; private set; }
        public int LostOrders { get; private set; }
        // Nobody walks away while the player still runs the stall alone (hunting, cooking and selling):
        // patience starts to count once a cashier is hired.
        public bool ProtectsCustomerPatience => Time.time < Balance.TutorialPatienceTime || !Tutorial.IsComplete
            || (Unlocks != null && (!Unlocks.IsUnlocked("cashier") || !Unlocks.IsUnlocked("chef1")));

        public void FinishOrder(float patienceRatio)
        {
            if (patienceRatio >= Balance.AngryPatienceRatio)
                HappyStreak = Mathf.Min(HappyStreak + 1, Balance.MaxHappyStreak);
        }

        public void RecordKebabSale(int count)
        {
            if (count <= 0) return;
            int before = Save.regionKebabs;
            Save.regionKebabs = (int)Math.Min((long)before + count, int.MaxValue);
            if (before < Balance.RegionStarKebabs && Save.regionKebabs >= Balance.RegionStarKebabs) AwardRegionStars();
        }

        public void AwardRegionStars()
        {
            int gems = Save.AwardStars(Regions.Playing.Id);
            if (gems <= 0) return;
            Hud.Toast(Loc.F("stars.reward", gems));
            SaveNow();
        }

        public void LoseOrder(Vector3 from)
        {
            LostOrders++;
            HappyStreak = 0;
            Hud.FloatMood(from + Vector3.up * 2.2f, CustomerMood.Angry);
        }
        public float BoostLeft;
        public Light Sun;
        public int IncomeMultiplier => BoostLeft > 0f ? 2 : 1;
        public double StallIncomePerSecond => Balance.StallCoinsPerSecond(Save) * Balance.RegionIncome(Regions.PlayingIndex);
        public bool GemsVisible
        {
            get
            {
                if (Save.gemMarketIntroduced) return true;
                if (Tutorial?.IsComplete != true || Time.time < Balance.GemIntroSeconds) return false;
                Save.gemMarketIntroduced = true;
                return true;
            }
        }

        private float saveTimer;
        private bool paused;
        private int pendingOfflineCoins;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (I != null || SceneManager.GetActiveScene().name != "Main") return;
            new GameObject("Game").AddComponent<Game>();
        }

        private void Awake()
        {
            I = this;
            if (testTravelSave == null) Dev = Debug.isDebugBuild || Application.isEditor ? DevArgs.Parse() : new DevArgs();
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Time.timeScale = Dev.TimeScale;
            Save = testTravelSave ?? (Dev.Fresh ? new SaveData() : SaveData.Load());
            if (testTravelSave != null)
            {
                testTravelSave = null;
                Dev.UnlockAll = false;
                Dev.Money = 0;
                Dev.Weapon = -1;
                Dev.PlayerPos = null;
                Dev.Shots.RemoveAll(shot => shot.time <= Time.time);
            }
            Save.InitializeGemWallet();
            foreach (var region in Regions.All) Save.AwardStars(region.Id);
            if (Dev.Money > 0) Save.money = Dev.Money;
            if (!string.IsNullOrEmpty(Dev.Region)) Save.region = Dev.Region;
            bool masterStart = Save.GrantMasterStart(Regions.PlayingIndex, Debug.isDebugBuild && Dev.Fresh && !string.IsNullOrEmpty(Dev.Region));
            Loc.Init(Dev.Lang ?? Save.lang);
            Economy = new Economy(Save.money);
            BoostLeft = Save.boostLeft;
            Sfx.Init(gameObject);
            Sfx.Muted = Dev.Mute || Save.muted;
            AdService.Create(false);

            SetupCameraAndLight();
            var root = new GameObject("World").transform;
            World.BuildScenery(root);
            RegionLook.Apply(Regions.Playing.Theme, root, Sun);
            var courtyard = root.GetComponentInChildren<CourtyardTiles>();
            courtyard.MatchRegionalSurface();
            // Batch only the permanent, non-interactive ground flora after the region paints it.
            StaticBatchingUtility.Combine(root.Find("Batched ground flora").gameObject);

            Counter = Counter.Create(root, World.CounterPos);
            for (int i = 0; i < World.GrillPos.Length; i++)
            {
                Vector3 cookOffset = i == 0 ? Balance.FirstCookOffset : Balance.ExtraCookOffset;
                var rotation = RegionProfile.Current.GrillRotation(i);
                var g = Grill.Create(root, World.GrillPos[i], rotation, i == 2 ? ItemType.Adana : ItemType.Kebab, cookOffset);
                Grills.Add(g);
                if (i > 0) g.gameObject.SetActive(false);
            }
            Gate = Gate.Create(root, World.GatePos);
            Barracks = Barracks.Create(root, World.BarracksPos);
            Barracks.gameObject.SetActive(false);
            Depot = MeatDepot.Create(root);
            Depot.gameObject.SetActive(false);
            var tent = UpgradeTent.Create(root, World.TentPos);
            TrashBin.Create(root, World.TrashPos);
            tent.gameObject.SetActive(false);
            if (Regions.Playing.Theme == RegionTheme.Ice) Warmth.Build(root);
            if (Regions.Playing.Theme == RegionTheme.Fire) Volcano.Build(root);
            if (Regions.Playing.Theme == RegionTheme.Desert) Desert.Build(root);
            if (Regions.Playing.Theme == RegionTheme.Peak) Peak.Build(root);
            Ayran = AyranBarrel.Create(root, World.AyranPos);
            Ayran.gameObject.SetActive(false);
            Drive = DriveThru.Create(root);
            Drive.gameObject.SetActive(false);

            Player = Player.Create(World.PlayerStart);
            Forest = new GameObject("Forest").AddComponent<ForestSpawner>();
            Waves = new GameObject("Waves").AddComponent<WaveManager>();
            Hud = Hud.Create();
            Unlocks = new GameObject("Unlocks").AddComponent<UnlockManager>();
            Upgrades = new Upgrades();
            Upgrades.Define();
            DefineUnlocks(root, tent);
            Unlocks.Prioritize(RegionProfile.Current.EarlyUnlocks);
            if (Regions.IsDone(Regions.Playing.Id) && Save.unlocked.Count == 0)
                foreach (var def in Unlocks.Defs)
                    if (def.Id != "king" && def.Id != "cook2") Save.Unlock(def.Id);
            Unlocks.RestoreAll();
            var navigation = VillageNavigation.Create(root);
            foreach (var def in Unlocks.Defs)
                if (Unlocks.IsUnlocked(def.Id)) courtyard.Reveal(def.PadPos, false);
            Unlocks.Unlocked += def =>
            {
                navigation.RequestRebuild();
                courtyard.Reveal(def.PadPos, true);
            };
            CourtyardLocal.Populate(root);
            Upgrades.RestoreAll();
            Tutorial = Tutorial.Create();
            Quests = Quests.Create();
            if (masterStart && Debug.isDebugBuild)
                Debug.Log($"[Dev] master-start region={Regions.Playing.Id} ready={string.Join(",", Balance.MasterStartUnlocks)}");
            if (Debug.isDebugBuild && Regions.PlayingIndex > 0)
                Debug.Log($"[Dev] region-rule t={Time.time:F2} theme={Regions.Playing.Theme} fireWood={Save.fireWood} flares={Volcano.Active} heat={Desert.Active} peak={Peak.Active}");
            Economy.Changed += m => Save.money = m;
            ResumeEarnings();
            // Closed the game during the King's attack: he comes back.
            if (Unlocks.IsUnlocked("king") && !Regions.IsDone(Regions.Playing.Id))
                Tween.Delay(Balance.KingReturnDelay, () => Waves.SummonKing());
            if (Dev.Autoplay) gameObject.AddComponent<AutoPilot>();
            // The King is left out: summoning him ends the region (test him with --boss / --complete-at).
            if (Dev.UnlockAll) Tween.Delay(0.2f, () => { foreach (var d in Unlocks.Defs) if (!Unlocks.IsUnlocked(d.Id) && d.Id != "king") Unlocks.Complete(d); });
            gameObject.AddComponent<DevRunner>();
        }

        private void DefineUnlocks(Transform root, UpgradeTent tent)
        {
            var u = Unlocks;
            u.Add("grill2", "u.grill2", Balance.FirstGrillPrice, Grills[1].InZone.transform.position, a => Show(Grills[1].gameObject, a));
            // Design §5: the cashier is the first automation, right after the second grill.
            u.Add("cashier", "u.cashier", Balance.CashierPrice, World.CounterPos + new Vector3(2.6f, 0, 2.6f), a =>
                Counter.Cashier = CreateCashier(root, Counter.RegisterZone.transform.position, a), () => u.IsUnlocked("grill2"));
            u.Add("smith", "u.smith", 40, World.TentPos + new Vector3(0, 0, -1.9f), a => Show(tent.gameObject, a));
            u.Add("tower1", "u.tower1", 60, World.TowerPos[0] + new Vector3(0, 0, -1.6f), a =>
            {
                Show(Tower.Create(root, World.TowerPos[0]).gameObject, a);
                Waves.Enable(a);
                Forest.Whelps = RegionProfile.Current.Whelps;
            });
            AddChef(0, "chef1", "character-male-e", () => u.IsUnlocked("cashier"));
            if (Warmth.Active)
            {
                // Frost Pass: a lumberjack keeps the bonfire fed; braziers keep every grill warm.
                u.Add("lumber", "u.lumber", Balance.LumberPrice, Balance.LumberPad,
                    a => Lumberjack.Create(Balance.LumberPad, a), () => u.IsUnlocked("cashier"));
                u.Add("heaters", "u.heaters", Balance.HeaterPrice, Balance.HeaterPad,
                    a => Warmth.AddHeaters(Grills, a), () => u.IsUnlocked("grill2") && u.IsUnlocked("lumber"));
            }
            if (Peak.Active)
            {
                u.Add("ballista", "u.ballista", Balance.BallistaPrice, Balance.BallistaPad,
                    a => Ballista.Create(root, Balance.BallistaPos, a));
            }
            if (Desert.Active)
            {
                // Desert: an oasis spring gives shade (normal patience) and water (faster ayran).
                u.Add("spring", "u.spring", Balance.SpringPrice, Balance.SpringPad,
                    a => Desert.BuildOasis(root, Balance.SpringPos, a), () => u.IsUnlocked("cashier"));
                u.Add("shades", "u.shades", Balance.ShadesPrice, World.CounterPos + new Vector3(2.6f, 0f, 4.6f),
                    a => Desert.BuildSails(root, Grills, a), () => u.IsUnlocked("grill2"));
            }
            if (Volcano.Active)
            {
                // Fire Valley: a well and a bucket carrier who puts out every flare-up.
                u.Add("well", "u.well", Balance.WellPrice, Balance.WellPad, a =>
                {
                    WaterWell.Create(root, Balance.WellPos, a);
                    Bucketeer.Create(Balance.BucketHome, a);
                }, () => u.IsUnlocked("cashier"));
            }
            u.Add("wall", "u.wall", 120, new Vector3(0, 0, World.WallZ - 2.2f), a =>
            {
                Show(World.BuildWall(root), a);
                Gate.Build();
            });
            u.Add("cook", "u.cook", Balance.ServicePorterPrice, Balance.MarketPorterPad, a =>
                ServicePorter.Create(Balance.MarketPorterHome, "character-male-a", a), () => u.IsUnlocked("chef1"));
            u.Add("ayran", "u.ayran", 160, World.AyranPos + new Vector3(0, 0, -1.6f), a =>
            {
                Show(Ayran.gameObject, a);
                Counter.EnableAyran();
            });
            u.Add("barracks", "u.barracks", Balance.BarracksDepotPrice, World.BarracksPos + new Vector3(0, 0, -2.6f), a =>
            {
                Show(Barracks.gameObject, a);
                Show(Depot.gameObject, a);
                Barracks.Recruit(a);
            });
            AddChef(1, "chef2", "character-female-a", () => u.IsUnlocked("barracks") && u.IsUnlocked("grill2"));
            u.Add("supply", "u.supply", Balance.SupplyPorterPrice, Balance.SupplyPorterPad,
                a => SupplyPorter.Create(Depot, Balance.SupplyPorterPad, "character-male-a", a), () => u.IsUnlocked("barracks"));
            u.Add("tower2", "u.tower2", 200, World.TowerPos[1] + new Vector3(0, 0, -1.6f), a => Show(Tower.Create(root, World.TowerPos[1]).gameObject, a));
            // Tarık's sketch: the hunt grows to the east ("yer 1"), later to the west ("yer 2").
            u.Add("east", "u.east", Balance.EastGroundPrice, Balance.EastGroundPad, a => World.OpenSide(true, a, root),
                () => u.IsUnlocked("barracks"));
            Vector3 specialtyPad = Grills[2].InZone.transform.position;
            if (Grills[2].Dough != null) specialtyPad.x = Balance.BakeryUnlockX * RegionProfile.Current.BakerySide;
            u.Add("grill3", "u.grill3", 300, specialtyPad, a =>
            {
                Show(Grills[2].gameObject, a);
                if (Grills[2].Dough != null)
                {
                    VillageArt.ExpandCourtyard(root);
                    DoughBench.Create(Grills[2]);
                }
                Counter.EnableAdana();
            });
            AddChef(2, "chef3", "character-male-d", () => u.IsUnlocked("grill3"));
            u.Add("drive", "u.drive", Balance.DriveWindowPrice, Drive.WindowZone.transform.position, a =>
            {
                Show(Drive.gameObject, a);
                Drive.Cashier = CreateCashier(root, DriveThru.Window(Balance.DriveCashierOffset), a);
                ServicePorter.Create(Drive.WindowZone.transform.position, "character-female-b", a);
            }, () => u.IsUnlocked("chef3"));
            u.Add("soldier2", "u.soldier", Balance.SecondSoldierPrice, World.BarracksPos + new Vector3(0, 0, -4.7f), a => Barracks.Recruit(a));
            u.Add("west", "u.west", Balance.WestGroundPrice, Balance.WestGroundPad, a => World.OpenSide(false, a, root),
                () => u.IsUnlocked("east"));
            u.Add("deep", "u.deep", 500, new Vector3(0, 0, 27.2f), a =>
            {
                World.OpenDeepForest(a);
                Forest.Brutes = RegionProfile.Current.Brutes;
            });
            // Preserve a second market porter already purchased or partially paid for in an older save.
            u.Add("cook2", "u.cook2", Balance.LegacyPorterPrice, Balance.LegacyPorterHome, a =>
                ServicePorter.Create(Balance.LegacyPorterHome, "character-female-a", a),
                () => Save.GetPaid("cook2") > 0);
            u.Add("supply2", "u.supply2", Balance.SupplyPorter2Price, Balance.SupplyPorter2Pad,
                a => SupplyPorter.Create(Depot, Balance.SupplyPorter2Pad, "character-female-e", a), () => u.IsUnlocked("drive") && u.IsUnlocked("barracks"));
            u.Add("soldier3", "u.soldier", Balance.ThirdSoldierPrice, World.BarracksPos + new Vector3(0, 0, -4.7f), a => Barracks.Recruit(a));
            // Region finale: once the village is complete, pay at the gate to call the Dragon King.
            u.Add("king", "u.king", Balance.KingPrice, World.GatePos + new Vector3(0f, 0f, -2.8f), a =>
            {
                if (a) Waves.SummonKing();
            }, () => VillageComplete() && !Regions.IsDone(Regions.Playing.Id));

            void AddChef(int index, string id, string look, Func<bool> available)
            {
                var grill = Grills[index];
                Vector3 offset = Balance.ChefUnlockOffset;
                if (grill.Dough != null) offset.z = -offset.z;
                Vector3 pad = grill.transform.TransformPoint(offset);
                u.Add(id, "u." + id, Balance.ChefPrices[index], pad,
                    animate => GrillChef.Create(grill, pad, Regions.PlayingIndex == 0 ? look : RegionProfile.Current.Local(index), animate), available);
            }
        }

        // Every building of this region is up (the legacy porter slot does not count).
        public bool VillageComplete()
        {
            foreach (var d in Unlocks.Defs)
                if (d.Id != "king" && d.Id != "cook2" && !Unlocks.IsUnlocked(d.Id)) return false;
            return true;
        }

        // The Dragon King fell: the region is won and the next one opens on the map.
        public void CompleteRegion()
        {
            var region = Regions.Playing;
            if (Regions.IsDone(region.Id)) return;
            Regions.Complete(region.Id);
            AwardRegionStars();
            if (Debug.isDebugBuild)
                Debug.Log($"[Dev] region completed region={region.Id} diamonds={Save.diamonds}");
            Hud.Banner(Loc.T("region.won"), Art.Hex("#F9A825"));
            if (region.Id == "peak")
            {
                // The final reward: the Golden Hearth raises the kebab price everywhere from now on.
                Upgrades.RestoreAll();
                Tween.Delay(2.6f, () => { if (Hud != null) Hud.Banner(Loc.T("hearth.won"), Art.Hex("#FFC107")); });
            }
            Juice.Shake(0.3f, 0.4f);
            for (int i = 0; i < 4; i++)
                Tween.Delay(i * 0.35f, () => Art.Burst(Player.transform.position + Vector3.up * 2f, Color.HSVToRGB(UnityEngine.Random.value, 0.7f, 1f), 30, 0.3f, 6f, 1.2f, 1.5f));
            Sfx.Play(Sfx.Unlock, 0.9f, 0.8f);
            SaveNow();
            Tween.Delay(3.5f, () => { if (Hud != null) WorldMap.Open(); });
        }

        // Moves to another region. Each village keeps its own coins (a new one starts at zero);
        // diamonds and every upgrade level travel along.
        public bool Travel(string regionId)
        {
            var destination = Save.Copy();
            destination.money = Economy.Money;
            destination.offlineUnclaimed = pendingOfflineCoins;
            destination.boostLeft = BoostLeft;
            destination.SwitchVillage(Regions.Playing.Id, regionId);
            if (!Dev.Fresh && !TryWriteSave(destination, DateTime.UtcNow.Ticks)) return false;
            Save = destination;
            pendingOfflineCoins = 0;
            Economy.Reset(destination.money);
            if (Debug.isDebugBuild && Dev.Fresh) testTravelSave = destination;
            Reload();
            return true;
        }

        private static Transform CreateCashier(Transform parent, Vector3 position, bool animate)
        {
            var cashier = Art.Empty("Cashier", parent, position);
            cashier.transform.rotation = Quaternion.Euler(0, 180f, 0);
            var rig = Rig.Character(cashier.transform, RegionProfile.Current.Local(1), 1.5f, Hat.Fez);
            if (animate) Tween.ScaleIn(rig.transform, Vector3.one);
            return cashier.transform;
        }

        private static void Show(GameObject g, bool animate)
        {
            Vector3 scale = g.transform.localScale;
            g.SetActive(true);
            if (!animate) return;
            if (g.GetComponentInChildren<Collider>() == null)
            {
                Tween.ScaleIn(g.transform, scale, 0.5f);
                return;
            }
            foreach (Transform detail in g.transform)
            {
                if (!detail.TryGetComponent(out MeshRenderer _) || detail.GetComponentInChildren<Collider>() != null) continue;
                Vector3 target = detail.localPosition;
                detail.localPosition -= Vector3.up * 0.35f;
                Tween.MoveLocal(detail, target, 0.32f);
            }
        }

        private void SetupCameraAndLight()
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            Cam = camGo.AddComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = Art.Hex("#A5BDA9");
            Cam.nearClipPlane = 1f;
            Cam.farClipPlane = 120f;
            Cam.cullingMask &= ~(1 << 31);
            camGo.AddComponent<AudioListener>();
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            camGo.AddComponent<CameraFollow>();

            var profile = Resources.Load<VolumeProfile>("DragonVolume");
            if (profile != null)
            {
                var vol = new GameObject("Volume").AddComponent<Volume>();
                vol.isGlobal = true;
                vol.sharedProfile = profile;
            }

            var sun = Sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Art.Hex("#FFF0D7");
            sun.intensity = 1.17f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            sun.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Art.Hex("#C0D0BE");
            RenderSettings.ambientEquatorColor = Art.Hex("#A8A18F");
            RenderSettings.ambientGroundColor = Art.Hex("#546858");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Art.Hex("#91A78E");
            RenderSettings.fogStartDistance = 24f;
            RenderSettings.fogEndDistance = 61f;
        }

        public Grill EmptiestGrill()
        {
            Grill best = null;
            foreach (var g in Grills)
            {
                if (!g.isActiveAndEnabled || g.Input.IsFull) continue;
                if (best == null || g.Input.Count < best.Input.Count
                    || (g.Input.Count == best.Input.Count && g.Received < best.Received))
                    best = g;
            }
            return best;
        }

        public void StartBoost() => BoostLeft = 180f;

        public void SwitchLanguage()
        {
            Save.lang = Loc.English ? "tr" : "en";
            SaveNow();
            Reload();
        }

        public void SaveNow()
        {
            if (Dev.Fresh || paused) return;
            WriteSave(DateTime.UtcNow.Ticks);
        }

        public int PendingOfflineCoins => pendingOfflineCoins;

        private void ResumeEarnings()
        {
            if (Dev.Fresh)
            {
                if (Debug.isDebugBuild) pendingOfflineCoins = Math.Max(0, Dev.OfflineTestCoins);
                return;
            }
            long now = DateTime.UtcNow.Ticks;
            int before = Save.offlineUnclaimed;
            int previousCredit = Save.offlineSaleCoins;
            Save.AccrueOffline(now);
            pendingOfflineCoins = Save.offlineUnclaimed;
            if (!WriteSave(now))
            {
                pendingOfflineCoins = Save.offlineUnclaimed = before;
                Save.offlineSaleCoins = previousCredit;
            }
        }

        public bool ClaimOffline(bool doubled)
        {
            if (pendingOfflineCoins <= 0) return false;
            int before = pendingOfflineCoins;
            int award = (int)Math.Min((long)before * (doubled ? 2L : 1L), int.MaxValue - Economy.Money);
            pendingOfflineCoins = 0;
            if (!Dev.Fresh && !WriteSave(DateTime.UtcNow.Ticks, award))
            {
                pendingOfflineCoins = Save.offlineUnclaimed = before;
                return false;
            }
            Economy.Add(award);
            Hud.Toast(Loc.F("offline.earned", Ui.Money(award)), 3f);
            return true;
        }

        private bool WriteSave(long nowUtcTicks, int earned = 0)
        {
            Save.money = Economy.Money + earned;
            Save.boostLeft = BoostLeft;
            Save.offlineUnclaimed = pendingOfflineCoins;
            if (TryWriteSave(Save, nowUtcTicks)) return true;
            Save.money = Economy.Money;
            return false;
        }

        private static bool TryWriteSave(SaveData data, long nowUtcTicks, bool keepPrevious = true)
        {
            try { data.Write(nowUtcTicks, keepPrevious); return true; }
            catch (Exception error)
            {
                Debug.LogWarning("[Save] " + error.Message);
                return false;
            }
        }

        public void ResetProgress()
        {
            var reset = new SaveData { lang = Save.lang };
            if (!Dev.Fresh && !TryWriteSave(reset, DateTime.UtcNow.Ticks, keepPrevious: false))
            {
                Hud.Toast(Loc.T("save.retry"), 3f);
                return;
            }
            Save = reset;
            pendingOfflineCoins = 0;
            BoostLeft = 0f;
            Economy.Reset(0);
            Reload();
        }

        private void Reload()
        {
            Time.timeScale = Dev.TimeScale;
            Dragon.All.Clear();
            LooseItem.All.Clear();
            Zone.All.Clear();
            Grill.Targets.Clear();
            Soldier.All.Clear();
            ServicePorter.All.Clear();
            SupplyPorter.All.Clear();
            SceneManager.sceneLoaded += Reboot;
            SceneManager.LoadScene(0);
        }

        private static void Reboot(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= Reboot;
            new GameObject("Game").AddComponent<Game>();
        }

        private void Update()
        {
            if (paused) return;
            if (BoostLeft > 0f) BoostLeft = Mathf.Max(0f, BoostLeft - Time.unscaledDeltaTime);
            saveTimer += Time.unscaledDeltaTime;
            if (saveTimer > 5f) { saveTimer = 0f; SaveNow(); }
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused == paused) return;
            if (isPaused)
            {
                SaveNow();
                paused = true;
            }
            else
            {
                paused = false;
                ResumeEarnings();
            }
        }
        private void OnApplicationQuit() => SaveNow();
        private void OnDestroy() { if (I == this) I = null; }
    }
}
