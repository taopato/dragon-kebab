using System;
using UnityEngine;

namespace DragonKebab
{
    // Every tuning number lives here so the economy can be balanced without touching game logic.
    public static class Balance
    {
        // Physics footprints and navigation tolerances are in world metres.
        public static readonly Vector3 NavigationFloor = new Vector3(64f, 1f, 80f);   // wide enough for the side grounds
        public const float NavigationFloorCenterZ = 11f;
        public const float NavigationActorRadius = 0.22f;
        public const float NavigationMinRockSize = 0.9f;
        public const float NavigationBlockHeight = 1.3f;
        public const float NavigationTrunkRadius = 0.09f;
        public const float NavigationVoxelSize = 0.1f;
        public const float NavigationSnap = 2f;
        public const float NavigationAcceleration = 80f;
        public const float NavigationTurnSpeed = 12f;
        public const float NavigationAnimationSpeed = 6f;
        public const float NavigationRetry = 0.25f;
        public const float NavigationEscapeDistance = 2.2f;
        public const float AutoPilotStopDistance = 0.27f;
        public const float NavigationProbeHeight = 0.45f;
        public const float NavigationProbeRadius = 0.18f;
        public const float NavigationRepathDistance = 0.2f;
        public const float NavigationCornerTolerance = 0.16f;
        public const float NavigationArrivalTolerance = 0.08f;
        public static readonly Vector3 GrillUnlockOffset = new Vector3(0f, 0f, 1.95f);
        public static readonly Vector3 FirstCookOffset = new Vector3(-2.35f, 0f, 0f);   // clear of the feed and pickup rings
        public static readonly Vector3 ExtraCookOffset = new Vector3(-2.35f, 0f, 0f);
        public const float GateClearance = 0.8f;
        public static readonly Vector2 GrillFootprint = new Vector2(2.21f, 1.78f);
        public static readonly Vector2 CounterFootprint = new Vector2(2.94f, 1.50f);
        public static readonly Vector2 TentFootprint = new Vector2(2.50f, 1.32f);
        public static readonly Vector2 BarrelFootprint = new Vector2(1.45f, 0.73f);
        public const float TowerFootprint = 1.90f;
        public const float BarracksFootprint = 2.10f;
        public static readonly Vector2 CottageFootprint = new Vector2(3.25f, 2.64f);
        public static readonly Vector2 WallFootprint = new Vector2(2.05f, 0.8f);
        public static readonly Vector2 GateFootprint = new Vector2(3.1f, 0.65f);
        public const float RoadEdgeWidth = 21.4f;
        public const float RoadEdgeDepth = 0.21f;
        public static readonly Vector3 RoadEdgeCenter = new Vector3(12.7f, 0f, -11.25f);

        public const float PlayerSpeed = 5.4f;
        public const int StartCapacity = 8;
        public const float TransferInterval = 0.08f;
        public const float PickupRadius = 1.6f;
        public const float PlayerPickupRadius = 2.1f;

        // Ground areas are generous: a thumb on a phone cannot stop on a coin.
        public const float ZoneRadius = 1.2f;
        public const float WorkAreaHalf = 1.0f;
        public const float RegisterHalf = 1.05f;
        public const float MoneyZoneRadius = 1.3f;
        public const float LooseItemLife = 30f;
        public const float LooseItemBlink = 6f;

        public const int WelcomeGems = 20;
        public static readonly int[] RegionGems = { 20, 25, 30, 35, 50 };
        public const int ChefEmblemGems = 12;
        public const int GemCoinCost = 15;
        public const float GemIntroSeconds = 60f;
        public const int GemCoinMinutes = 10;
        public const int GemUnlockMin = 3, GemUnlockMax = 30;
        public const int GemHireMin = 8, GemHireCoinsPerGem = 35;
        public const double GemUnlockIncomeMinutes = 2d;
        public static readonly string[] ChefDyes = { "#FAFAF5", "#E57373", "#4DD0E1", "#9575CD" };

        public static int GemUnlockPrice(int price, int remaining, double incomePerSecond, bool hiresCrew = false)
        {
            if (price <= 0 || remaining <= 0 || (long)remaining * 2 < price) return 0;
            if (hiresCrew && (long)remaining * 4 > (long)price * 3) return 0;
            double cost = incomePerSecond > 0d
                ? Math.Ceiling(remaining / (incomePerSecond * 60d * GemUnlockIncomeMinutes))
                : GemUnlockMax;
            if (hiresCrew) cost = Math.Max(cost, Math.Ceiling(remaining / (double)GemHireCoinsPerGem));
            return (int)Math.Min(GemUnlockMax, Math.Max(hiresCrew ? GemHireMin : GemUnlockMin, cost));
        }

        public static int GemCoinBundle(double incomePerSecond, string regionId)
            => (int)Math.Min(3 * OfflineCap(regionId), Math.Max(0d, Math.Floor(incomePerSecond * 60d * GemCoinMinutes)));
        public const int GemAdReward = 5;
        public const int GemAdsPerDay = 2;
        public const float GemAdMinTime = 180f;

        public const int FirstGrillPrice = 25;
        public static readonly Vector3 StarterPrey = new Vector3(0.8f, 0f, 11.1f);

        public const float CookTime = 1.6f;
        public const float FlipInterval = 0.75f;
        public const float SoundFullDistance = 5f;
        public const float SoundSilentDistance = 18f;
        public const int KebabPrice = 5;
        public const float AdanaCookTime = 3.5f;
        public const float DoughTime = 3.1f;
        public const int DoughCapacity = 4;
        public const float SpecialtyStockUrgency = 0.35f;
        public const float SpecialtyOrderChance = 0.30f;
        // Side hunting grounds (World.OpenSide): prey kept in each open ground and unlock prices.
        public const int SidePrey = 5, SideWhelps = 2;
        public const float PreyRespawnInterval = 0.9f, PreySpawnDistance = 4.75f;
        public const int PreySpawnAttempts = 8;
        public const int EastGroundPrice = 350, WestGroundPrice = 650;
        public static readonly Vector3 EastGroundPad = new Vector3(9.0f, 0f, 12.5f), WestGroundPad = new Vector3(-9.0f, 0f, 12.5f);

        public const float BakeryCourtEdge = 14.3f;
        public const float BakeryCourtSouth = -8.8f;
        public const float BakeryCourtNorth = 1.2f;
        public const float BakeryUnlockX = 9.25f;
        public static readonly Vector3 DoughBenchOffset = new Vector3(-1.55f, 0f, -3.4f);
        public static readonly Vector2 DoughBenchFootprint = new Vector2(1.2f, 0.85f);

        public static (int Meat, int Dough, float Seconds) RegionalRecipe(ItemType product, RegionTheme theme)
        {
            if (product != ItemType.Adana) return (1, 0, CookTime);
            return theme switch
            {
                RegionTheme.Forest => (2, 1, 3.2f),
                RegionTheme.Ice => (1, 0, 3.1f),
                RegionTheme.Fire => (2, 0, 2.4f),
                RegionTheme.Desert => (2, 1, 3.4f),
                RegionTheme.Peak => (3, 0, 4.2f),
                _ => (2, 0, AdanaCookTime)
            };
        }
        public const int AdanaPrice = 14;
        public const int BillValue = 5;
        public const int GrillInputCap = 14;
        public const int GrillOutputCap = 18;
        public const int CounterCap = 24;

        public const float CustomerInterval = 3.5f;
        public const float KnightChance = 0.25f;
        public const float AyranOrderChance = 0.45f;
        public const float VillagerPatience = 30f;
        public const float KnightPatience = 40f;
        public const float PatiencePerProduct = 4f;
        public const float CarPatience = 50f;
        public const float TutorialPatienceTime = 210f;
        public const float HappyPatienceRatio = 0.6f;
        public const float AngryPatienceRatio = 0.3f;
        public const float FastServiceRatio = 0.8f;
        public const float FastServiceTip = 0.2f;
        public const int MaxHappyStreak = 10;
        public const float HappyStreakBonus = 0.05f;
        public const float PopularitySpawnBonus = 0.1f;
        public const float CustomerSpawnVariance = 0.3f;
        public const int VillagerMaxTip = 1;
        public const int KnightTip = 2;
        public const int CarMinTip = 3;
        public const int CarMaxTip = 7;
        public const float CarGap = 3.4f;
        public const float CarExitShoulder = 2f;
        public const float HornSeconds = 0.28f;
        public const float HornLowHz = 380f;
        public const float HornHighHz = 470f;
        public static readonly int[] PopularityPrices = { 200, 500, 1200, 2500 };

        public static float CustomerPatience(bool knight, int products)
            => (knight ? KnightPatience : VillagerPatience) + products * PatiencePerProduct;

        public static float PopularityFactor(int level) => 1f + Mathf.Max(0, level) * PopularitySpawnBonus;

        public static float HappyStreakMultiplier(int streak) => 1f + Mathf.Min(streak, MaxHappyStreak) * HappyStreakBonus;

        public static int OrderPayment(int basePrice, int tip, float patienceRatio, int streak, int incomeMultiplier)
        {
            float fastTip = patienceRatio > FastServiceRatio ? basePrice * FastServiceTip : 0f;
            return Mathf.RoundToInt((basePrice + tip + fastTip) * HappyStreakMultiplier(streak) * incomeMultiplier);
        }
        public const int MaxQueue = 6;
        public const int ImpatientQueueSlots = 2;
        public const float ServeInterval = 0.16f;
        public const float StaffSpeed = 3.6f;
        public const int StaffCapacity = 4;
        public const float StaffThinkInterval = 0.25f;
        public const float StaffSpeedPerLevel = 0.1f;
        public static float StaffSpeedFactor(int level) => 1f + StaffSpeedPerLevel * level;
        // Crew upgrades (smith panel, Crew tab).
        public static readonly int[] CrewPrices = { 100, 250, 550, 1100, 2200 };
        public static float ChefSkill(int level) => 1f + 0.2f * level;          // chef cooking speed
        public static float CashierSkill(int level) => 1f + 0.2f * level;       // cashier serving speed
        public static float TowerRate(int level) => 1f + 0.15f * level;         // archer fire rate
        public static int SoldierHp(int level) => SoldierHealth + 20 * level;
        public const float StaffSafeDistance = 2.2f;
        public const float ChefAssist = 1.5f;
        public const float CashierAssist = 2f;
        public const int ServiceOrderNeed = 6;
        public const int CashierPrice = 110;
        public const int ServicePorterPrice = 300;
        public const int DriveWindowPrice = 850;
        public const int LegacyPorterPrice = 450;
        public static readonly int[] ChefPrices = { 180, 400, 620 };
        public static readonly Vector3 ChefUnlockOffset = new Vector3(-2.35f, 0f, -2.25f);   // just south of the cook square
        public static Vector3 MarketPorterHome => RegionProfile.Current.Counter + new Vector3(-2.7f, 0f, 3.4f);
        public static Vector3 MarketPorterPad => MarketPorterHome;
        public static Vector3 LegacyPorterHome => RegionProfile.Current.Counter + new Vector3(2.6f, 0f, 2.6f);
        public static readonly Vector3 DriveCashierOffset = new Vector3(1.8f, 0f, 1.4f);

        public static ItemType CarryGroup(ItemType type) => type == ItemType.Adana ? ItemType.Kebab : type;

        public static float CookRate(bool player, bool chef) => player && chef ? ChefAssist : 1f;

        public static float SaleRate(bool player, bool cashier) => player && cashier ? CashierAssist : 1f;

        // Which sales point a service porter fills next: a waiting order first, then the emptier shelf.
        // Comparing shelf stock (not free space) keeps two sales points equally stocked.
        public static int ShelfPriority(int stocked, int freeSlots, bool frontNeedsProduct)
            => freeSlots <= 0 ? 0 : (frontNeedsProduct ? 1000 : 0) + 100 - Mathf.Min(stocked, 99);

        public static int StockNeed(int freeSlots, bool frontNeedsProduct)
            => freeSlots + (frontNeedsProduct ? ServiceOrderNeed : 0);
        public const int MinOfflineSeconds = 10 * 60, MaxOfflineSeconds = 45 * 60;
        public const int OfflineBaseCap = 60, OfflineCapPerRegion = 16;
        public const int OfflineSaleCoinsPerCredit = 5;
        public const double OfflineEfficiency = 0.10d;

        public static int OfflineCap(string regionId)
        {
            int index = Array.FindIndex(Regions.All, region => region.Id == regionId);
            return OfflineBaseCap + Math.Max(0, index) * OfflineCapPerRegion;
        }

        public static bool CanRunOffline(SaveData save)
            => save.IsUnlocked("cashier") && save.IsUnlocked("chef1") && save.IsUnlocked("cook")
                && save.IsUnlocked("supply") && save.IsUnlocked("barracks");

        public const int PlayerHp = 100;
        public const int HpPerLevel = 40;
        public const float RegenVillage = 30f;
        public const float RegenField = 4f;
        public const float RespawnSeconds = 2.6f;
        public const float CritChance = 0.15f;

        // Weapon tiers: a dragon of tier N needs weapon tier >= N.
        public static readonly (int Prey, int Whelps, int Brutes, int Queue, int RoadSide, float LaneOffset, float BeastScale)[] RegionTuning =
        {
            // RegionTheme order: Forest, Fire, Ice, Desert, Peak. RoadSide 1 = kiosk east, -1 = kiosk west.
            (ForestLizards, ForestWhelps, 4, MaxQueue, 1, 0f, 1f),
            (11, 4, 3, 5, -1, -1.2f, 1.12f),
            (8, 3, 3, 5, 1, -1f, 1.15f),
            (7, 1, 2, 7, -1, 0.8f, 0.9f),
            (4, 4, 4, 5, 1, -0.45f, 1.27f)
        };

        // Where every station of a village stands (x, z), RegionTheme order: Forest, Fire, Ice, Desert, Peak.
        // Feature = bonfire (Ice), well (Fire), oasis spring (Desert), ballista (Peak).
        // Checked offline for overlapping areas and pads: python tools/layout_check.py (keep both in step).
        public static readonly (Vector2 Counter, Vector2 Drink, Vector2 Grill1, Vector2 Grill2, Vector2 Grill3,
            Vector2 Depot, Vector2 Tent, Vector2 Barracks, Vector2 Feature)[] RegionLayouts =
        {
            (new Vector2(-6.8f, -6.6f), new Vector2(-1.8f, -5.6f), new Vector2(0.2f, -2.0f), new Vector2(6.4f, -3.2f), new Vector2(11.65f, -2.4f),
                new Vector2(-4.6f, 2.6f), new Vector2(-8.4f, 2.0f), new Vector2(2.4f, 3.4f), Vector2.zero),
            (new Vector2(3.8f, -6.8f), new Vector2(1.6f, 0.8f), new Vector2(-4.6f, -3.2f), new Vector2(-7.2f, 0.8f), new Vector2(-2.6f, 1.6f),
                new Vector2(4.6f, 3.2f), new Vector2(9.0f, -6.0f), new Vector2(8.4f, 1.2f), new Vector2(4.4f, -0.8f)),
            (new Vector2(-3.4f, -6.8f), new Vector2(7.8f, -4.2f), new Vector2(-5.0f, 0.8f), new Vector2(7.4f, 0.4f), new Vector2(3.4f, -4.0f),
                new Vector2(4.6f, 3.4f), new Vector2(-9.0f, -5.2f), new Vector2(-8.4f, 2.4f), new Vector2(-0.2f, -0.2f)),
            (new Vector2(5.6f, -6.2f), new Vector2(-6.0f, -0.6f), new Vector2(2.5f, 1.6f), new Vector2(-1.6f, -3.6f), new Vector2(-11.65f, -4.6f),
                new Vector2(-4.6f, 3.0f), new Vector2(1.2f, -7.6f), new Vector2(-8.4f, 2.2f), new Vector2(6.7f, 2.6f)),
            (new Vector2(-3.8f, -7.9f), new Vector2(6.0f, -4.4f), new Vector2(4.4f, 2.2f), new Vector2(-4.2f, -1.0f), new Vector2(3.2f, -2.8f),
                new Vector2(-4.6f, 3.2f), new Vector2(9.0f, 2.4f), new Vector2(-8.4f, 2.4f), new Vector2(0.2f, 2.2f))
        };

        // Quarter-turns affect each station's input, pickup, work square and chef approach together.
        public static readonly (int FirstTurn, int SecondTurn, int ThirdTurn, int BakerySide)[] RegionKitchens =
        {
            (0, 0, 0, 1),   // Forest: familiar grill-to-market route, bakery east.
            (2, 0, 1, 0),   // Fire: two facing hearths on the west, wrap station near the supply route.
            (2, 2, 3, 0),   // Ice: the first hearth is near the bonfire, the far hearth needs a heater.
            (3, 1, 2, -1),  // Desert: awning route to the market, bakery on the west.
            (1, 3, 0, 0)    // Peak: defensive approach above a separate market terrace.
        };

        public static readonly string[] MasterStartUnlocks = { "grill2", "cashier" };
        public const int CourtyardLocals = 3;
        public const float CourtyardTileSize = 2.25f, CourtyardLocalSpeed = 1.55f, CourtyardLocalPause = 5f;
        public const float RegionalWeaponBaseHeight = 0.64f, RegionalWeaponTierHeight = 0.115f;
        public static readonly string[] WeaponModel = { "Axe_Small", "Sword", "Axe_Double", "Sword_Golden" };
        public static readonly int[] WeaponDamage = { 1, 3, 7, 16 };

        public static readonly int[] MapChestRewards = { 90, 150, 240, 360 };

        public const int AyranPrice = 3;
        public const float AyranTime = 6.5f;
        public const int AyranCap = 3, CounterAyranShelf = 4, DriveAyranShelf = 3;
        public const int DrinkReserve = 2, DrinkNetworkCap = 7;

        public static int DrinkTarget(int pendingOrders)
            => DrinkReserve + Mathf.Clamp(pendingOrders, 0, DrinkNetworkCap - DrinkReserve);
        public const float CarInterval = 11f;
        public const int MaxCars = 3;

        public const int PlayerDamage = 1;
        public const float PlayerAttackInterval = 0.38f;
        public const float PlayerAttackRange = 2.1f;

        public const int SoldierDamage = 2;
        public const int SoldierHealth = 60;
        public const float SoldierRespawnTime = 5f;
        public const float SoldierReach = 2.3f;
        public const float DragonBodyRadius = 0.45f;   // x dragon size: attack reach is measured to the body
        public const float SoldierHuntTimeout = 12f;
        public const float SoldierLootWait = 0.9f;
        public static readonly Vector3 TrashZoneOffset = new Vector3(1.5f, 0f, 0.6f);

        // Frost Pass warmth (ANALIZ §4.1): a bonfire warms the village; logs from snowy pines keep it burning.
        public static Vector3 BonfirePos => RegionProfile.Current.Feature;
        public static readonly Vector3 FuelZoneOffset = new Vector3(0f, 0f, -1.75f);
        public static readonly Vector3 WoodPileOffset = new Vector3(1.45f, 0f, -0.1f);
        public static Vector3 LumberPad => BonfirePos + new Vector3(2.0f, 0f, 0f);
        public static Vector3 HeaterPad => BonfirePos + new Vector3(0f, 0f, 2.6f);
        public static readonly Vector3 HeaterOffset = new Vector3(1.55f, 0f, 0.95f);
        public static readonly Vector3[] PinePos =
        {
            new Vector3(-5.8f, 0f, 4.9f), new Vector3(-9.6f, 0f, 4.4f), new Vector3(-9.9f, 0f, -0.4f),
            new Vector3(-9.8f, 0f, -7.6f), new Vector3(-9.8f, 0f, -9.9f), new Vector3(9.7f, 0f, 3.4f)
        };
        public const int FireWoodCap = 24, FireWoodStart = 12, FireWoodFull = 16;
        public const float FireBurnSeconds = 4f;
        public const float WarmMinRadius = 4f, WarmMaxRadius = 9f, HeaterRadius = 2.3f;
        public const float ColdPlayerSpeed = 0.8f, ColdWorkerSpeed = 0.6f, ColdGrillRate = 0.7f;
        public const float ChillRise = 4f, ChillFall = 0.8f;   // seconds to full chill / to thaw again
        public const int PineHits = 3, PineWood = 3;
        // Pines out in the hunt (Tarık: "most trees on screen can be chopped"); side ones are mirrored west.
        public static readonly Vector3[] ForestPinePos =
        {
            new Vector3(-7.5f, 0f, 10.8f), new Vector3(-3.8f, 0f, 12.6f), new Vector3(3.2f, 0f, 11.4f), new Vector3(6.6f, 0f, 14.2f),
            new Vector3(-8.4f, 0f, 16.2f), new Vector3(-1.4f, 0f, 16.6f), new Vector3(4.6f, 0f, 18.6f), new Vector3(8.3f, 0f, 20.6f),
            new Vector3(-5.6f, 0f, 21.4f), new Vector3(0.8f, 0f, 22.4f), new Vector3(-8.6f, 0f, 25.2f), new Vector3(5.8f, 0f, 25.0f),
            new Vector3(-3.2f, 0f, 25.6f), new Vector3(1.8f, 0f, 13.8f)
        };
        public static readonly Vector3[] SidePinePos =
        {
            new Vector3(15.6f, 0f, 5.6f), new Vector3(19.4f, 0f, 11.6f), new Vector3(23.2f, 0f, 6.8f), new Vector3(18.2f, 0f, 22.6f),
            new Vector3(22.4f, 0f, 16.8f), new Vector3(14.2f, 0f, 26.2f), new Vector3(24.0f, 0f, 26.0f)
        };
        // Climate (Ice cold, Desert heat): away from warmth/shade the player loses health little by little,
        // next to it he heals. Exposure builds up over ChillRise/HeatRise seconds before it starts to hurt.
        public const float ClimateDrain = 1.6f, ClimateHeal = 7f;
        public const float HeatRise = 5f, HeatFall = 1f;
        public const float CounterShade = 2.8f, OasisShade = 4.6f, SailShade = 2.9f, PalmShade = 2.3f;
        public const int ShadesPrice = 90;
        public const float PineRegrow = 25f, ChopInterval = 0.42f, ChopReach = 1.5f, PineBlock = 0.8f;
        public const int LumberCapacity = 4;
        public const float LumberChopInterval = 0.6f;
        public const int LumberPrice = 225, HeaterPrice = 260;

        // Fire Valley (ANALIZ §4.2): hot grills that flare up, a well with a bucket carrier, lava cracks in the forest.
        public const float LavaGrillRate = 1.4f;
        public const float FlareFirst = 25f, FlareMin = 35f, FlareSpread = 25f, FlareSeconds = 10f;
        public const float DouseReach = 2.6f, DouseSeconds = 1.0f;
        public const float BucketSpeed = 1.15f, BucketPourSeconds = 0.6f;
        public static Vector3 WellPos => RegionProfile.Current.Feature;
        public static Vector3 WellPad => FeaturePad;
        public static Vector3 BucketHome => RegionProfile.Current.Feature + new Vector3(1.4f, 0f, -1.2f);
        public const int WellPrice = 290;
        public static readonly Vector3[] LavaCrackPos =
        {
            new Vector3(-5f, 0f, 12.6f), new Vector3(3.6f, 0f, 15.2f), new Vector3(-2.2f, 0f, 19.6f),
            new Vector3(6.2f, 0f, 22.4f), new Vector3(-6.6f, 0f, 24.6f)
        };
        public const float LavaRadius = 1.3f, LavaPeriod = 9f, LavaWarning = 1.6f, LavaErupt = 2f, LavaTick = 0.5f;
        public const int LavaDamage = 6;

        // Desert caravan (ANALIZ §4.3): heat wears patience; caravans bring big orders; an oasis spring helps.
        public const float DesertPatienceDrain = 1.25f, SpringAyranBoost = 1.22f;
        public const float CaravanFirst = 55f, CaravanInterval = 70f, CaravanPatience = 2f;
        public const int CaravanOrder = 5, CaravanAyran = 2, CaravanTip = 25, SpringPrice = 220;
        public static Vector3 SpringPos => RegionProfile.Current.Feature;
        public static Vector3 SpringPad => FeaturePad;

        // Dragon Peak, the final region (ANALIZ §4.4): bigger, more frequent waves; a ballista; the Golden Hearth.
        public const float PeakWaveTime = 0.7f, PeakWavePower = 1.4f, HearthBonus = 1.1f;
        public static Vector3 BallistaPos => RegionProfile.Current.Feature;
        public static Vector3 BallistaPad => FeaturePad;
        public static Vector3 FeaturePad => RegionProfile.Current.Feature + new Vector3(0f, 0f, -2.1f);
        public const float BallistaRange = 13f, BallistaInterval = 2.6f;
        public const int BallistaDamage = 4, BallistaPrice = 400;
        public const float SoldierLootSearch = 14f;   // soldiers collect any meat this close, whoever killed the dragon
        public const float SoldierIdleBank = 4f;      // with nothing to do, bank a small load after this many seconds
        public const float SoldierDefenseRange = 8f;
        public const int SoldiersPerTarget = 2;
        public const int DepotCapacity = 40;
        public const int DepotCapacityPerLevel = 20;
        public const int SupplyFillPercent = 60;
        public const float UnstaffedGrillPenalty = 0.5f;
        public const int SupplyPorterPrice = 550;
        public const int SupplyPorter2Price = 900;
        public const int BarracksDepotPrice = 500;
        public const int SecondSoldierPrice = 390, ThirdSoldierPrice = 750;
        public const float ConservationSampleInterval = 1f;
        public static Vector3 DepotPosition => RegionProfile.Current.Depot;
        public static readonly Vector3 DepotInputOffset = new Vector3(0f, 0f, 1.85f);
        public static readonly Vector3 DepotOutputOffset = new Vector3(0f, 0f, -1.8f);
        public static Vector3 SupplyPorterPad => DepotPosition + new Vector3(DepotPosition.x <= 0f ? 2.6f : -2.6f, 0f, -0.6f);
        public static Vector3 SupplyPorter2Pad => DepotPosition + new Vector3(DepotPosition.x <= 0f ? 2.6f : -2.6f, 0f, 1.5f);
        public static readonly Vector3 DefenseRallyOffset = Vector3.back * 1.15f;

        public static bool NeedsMeat(int count, int capacity)
            => capacity > 0 && (long)count * 100 < (long)capacity * SupplyFillPercent;
        public const float SoldierAttackInterval = 0.55f;
        public const int SoldierCapacity = 5;

        public const float TowerRange = 9.5f;
        public const float TowerInterval = 0.9f;
        public const int TowerDamage = 2;

        // Later regions: dearer buildings, richer customers.
        public static float RegionPrice(int region) => Mathf.Pow(1.6f, region);
        public static float RegionIncome(int region) => Mathf.Pow(1.35f, region);
        public const int KingPrice = 1500;   // summoning the Dragon King ends the region
        public const float KingReturnDelay = 5f;

        public const float WaveFirstDelay = 30f;
        public const float WaveInterval = 100f;
        public const int GateHealth = 60;
        public const float BurnSeconds = 8f;

        public const int ForestLizards = 9;
        public const int ForestWhelps = 3;

        public static int RegionalDragonHp(int baseHp, DragonKind kind, int region)
        {
            float perRegion = kind is DragonKind.Brute or DragonKind.FireDrake or DragonKind.Elder ? 0.085f
                : kind == DragonKind.Whelp ? 0.05f : 0f;
            return Mathf.RoundToInt(baseHp * (1f + Mathf.Clamp(region, 0, 4) * perRegion));
        }

        public const float KingRevealSeconds = 2f, KingBreathWarning = 1.5f, KingBreathEvery = 6.5f;
        public const float KingBreathRadius = 2.35f, KingFirstBreath = 2.8f;
        public const int KingBreathDamage = 27, KingWhelpCall = 4;
        public const int KingChestCoins = 400, KingChestGems = 3;
        public const float KingRevealZoom = 1.34f;
        public const int QuestWood = 5, QuestDouse = 3, QuestCaravan = 1, QuestRegionalGems = 2;
        public const int RegionStarWaves = 20, RegionStarKebabs = 500, RegionStarGems = 5;
        public const int DailyDays = 7, DailyHat = 3, DailyDuplicateHatGems = 20;
        public static readonly int[] DailyCoins = { 35, 0, 55, 0, 70, 100, 0 };
        public static readonly int[] DailyGems = { 0, 5, 0, 10, 0, 0, 0 };
        public const float IncomeOfferDelay = 180f, CoinTrailInterval = 0.25f;
        public const int CoinTrailCount = 4, CoinTrailMaxVisible = 16;
        public const float VipPatience = 0.82f;
        public const int VipTipMultiplier = 3, FirstVipGuests = 3, VipGuestInterval = 9;
        public const float RaidPreviewSeconds = 10f;
        public const float RaidBruteSpeed = 0.8f, RaidSwarmSpeed = 1.30f;
        public const int RaidChestBaseCoins = 35, RaidChestCoinsPerWave = 12;
        public const float RaidLootReach = 1.25f;
        public const int RaidLootCoinCap = 1000000, RaidLootGemCap = 100;
        public static readonly Vector3 RaidChestOffset = new Vector3(1.8f, 0f, -2.3f);

        public static RaidPattern RaidType(int wave, int region) => (RaidPattern)((wave + region) % 3);

        public static DragonKind[] RaidPlan(int wave, int region)
        {
            int points = Mathf.RoundToInt(WavePoints(wave) * (region >= 4 ? PeakWavePower : 1f));
            var plan = new System.Collections.Generic.List<DragonKind>();
            if (BossWave(wave)) plan.Add(DragonKind.Elder);
            RaidPattern pattern = RaidType(wave, region);
            while (points > 0)
            {
                if (points >= 3 && pattern != RaidPattern.Swarm)
                {
                    plan.Add(pattern == RaidPattern.Armored ? DragonKind.Brute : DragonKind.FireDrake);
                    points -= 3;
                }
                else
                {
                    plan.Add(DragonKind.Whelp);
                    points--;
                }
            }
            return plan.ToArray();
        }

        public static bool BossWave(int wave) => wave > 0 && (wave + 1) % 5 == 0;
        public static int WavePoints(int wave) => 3 + Mathf.RoundToInt(wave * 1.5f);
        public static int UpgradeCost(int baseCost, int level) => Mathf.RoundToInt(baseCost * Mathf.Pow(1.25f, level));
        public static int PayStep(int price) => Mathf.Max(1, Mathf.CeilToInt(price * 0.04f));
        public static (int Meat, float Seconds) GrillRecipe(ItemType product)
            => product == ItemType.Adana ? (2, AdanaCookTime) : (1, CookTime);

        public static float GrillSpeed(int level) => 1f + level * 0.25f;
        public static int UpgradedKebabPrice(int level) => KebabPrice + level;

        public static int CustomerOrder(bool knight, float roll)
            => knight ? 3 + Mathf.Min(2, Mathf.FloorToInt(roll * 3f)) : 1 + Mathf.Min(1, Mathf.FloorToInt(roll * 2f));

        public static ItemType CustomerDish(bool knight, int order, int availableAdana)
            => knight && availableAdana >= order ? ItemType.Adana : ItemType.Kebab;

        public static int OrderValue(ItemType dish, int quantity, int ayrans, int tip, int kebabPrice, int specialty = 0)
            => quantity * (dish == ItemType.Adana ? AdanaPrice : kebabPrice) + specialty * AdanaPrice
                + ayrans * AyranPrice + tip;

        public static int OfflineCoins(SaveData save, long nowUtcTicks)
        {
            if (!CanRunOffline(save) || save.lastSavedUtcTicks <= 0 || nowUtcTicks <= save.lastSavedUtcTicks) return 0;
            double away = (nowUtcTicks - save.lastSavedUtcTicks) / (double)TimeSpan.TicksPerSecond;
            if (away < MinOfflineSeconds) return 0;

            int visitCap = OfflineCap(save.region);
            int budget = Math.Min(visitCap, Math.Max(0, save.offlineSaleCoins) / OfflineSaleCoinsPerCredit);
            int room = Math.Max(0, visitCap - Math.Max(0, save.offlineUnclaimed));
            double earned = Math.Min(MaxOfflineSeconds, away) * StallCoinsPerSecond(save) * OfflineEfficiency;
            return (int)Math.Min(Math.Min(budget, room), Math.Floor(earned));
        }

        public static double StallCoinsPerSecond(SaveData save)
        {
            double speed = GrillSpeed(Math.Max(0, save.GetLevel("grill")));
            double interval = CustomerInterval / PopularityFactor(save.GetLevel("popularity"));
            double knightRate = KnightChance / interval;
            double totalDemand = (1d - KnightChance) / interval * 1.5d + knightRate * 4d;
            double adanaRate = save.IsUnlocked("grill3") ? Math.Min(knightRate * 4d, speed / AdanaCookTime) : 0d;
            int kebabGrills = save.IsUnlocked("grill2") ? 2 : 1;
            double kebabRate = Math.Min(totalDemand - adanaRate, kebabGrills * speed / CookTime);

            // Estimate the staffed counter's sales from grill capacity and order sizes.
            double serviceShare = (kebabRate + adanaRate) / totalDemand;
            double tipsPerSecond = knightRate * 2d * serviceShare;
            double drinksPerSecond = save.IsUnlocked("ayran") ? (1d - KnightChance) * AyranOrderChance / interval * serviceShare : 0d;
            double coinsPerSecond = kebabRate * UpgradedKebabPrice(Math.Max(0, save.GetLevel("taste")))
                + adanaRate * AdanaPrice + drinksPerSecond * AyranPrice + tipsPerSecond;
            return coinsPerSecond;
        }

        // Splits a payment into bills of BillValue; the last bill carries the remainder.
        public static int[] Bills(int amount)
        {
            if (amount <= 0) return new int[0];
            int count = Mathf.CeilToInt(amount / (float)BillValue);
            var bills = new int[count];
            for (int i = 0; i < count; i++) bills[i] = BillValue;
            bills[count - 1] = amount - BillValue * (count - 1);
            return bills;
        }
    }
}
