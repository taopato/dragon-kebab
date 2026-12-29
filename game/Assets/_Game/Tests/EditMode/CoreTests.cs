using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace DragonKebab.Tests
{
    public sealed class CoreTests
    {
        [TestCase(-1f)]
        [TestCase(1f)]
        public void HuntingGroundNavigationEntersFromNorthOfTheVillage(float side)
        {
            var root = new GameObject("Hunting passage test");
            bool east = World.EastOpen;
            bool west = World.WestOpen;
            try
            {
                World.EastOpen = side > 0;
                World.WestOpen = side < 0;
                VillageNavigation.Create(root.transform);
                var path = new NavMeshPath();
                var prey = new Vector3(side * 17f, 0f, 4f);
                Assert.IsTrue(NavMesh.CalculatePath(Vector3.zero, prey, NavMesh.AllAreas, path));
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status);
                Assert.IsTrue(Array.Exists(path.corners, corner => corner.z >= World.SidePassageZ));
                var villageBoundary = new Vector3(side * (World.SideFence - 0.6f), 0f, 4f);
                Assert.IsFalse(NavMesh.SamplePosition(villageBoundary, out _, 0.25f, NavMesh.AllAreas));
            }
            finally
            {
                World.EastOpen = east;
                World.WestOpen = west;
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [TestCase("forest", 1f)]
        [TestCase("desert", -1f)]
        public void BakeryExpansionOpensOnlyItsOwnSideAndAllowsReturning(string region, float side)
        {
            var root = new GameObject("Bakery bounds test");
            root.SetActive(false);
            Game originalGame = Game.I;
            try
            {
                var game = root.AddComponent<Game>();
                game.Save = new SaveData { region = region };
                Game.I = game;

                Vector3 start = new Vector3(side * 10f, 0f, -4f);
                Vector3 courtyard = new Vector3(side * 12f, 0f, -4f);
                Vector3 step = courtyard;
                World.ClampMove(start, ref step);
                Assert.AreEqual(side * World.MaxX, step.x);

                game.Save.Unlock("grill3");
                step = courtyard;
                World.ClampMove(start, ref step);
                Assert.AreEqual(courtyard, step);
                step = new Vector3(-side * 12f, 0f, -4f);
                World.ClampMove(Vector3.zero, ref step);
                Assert.AreEqual(-side * World.MaxX, step.x);

                step = new Vector3(courtyard.x, 0f, 3f);
                World.ClampMove(courtyard, ref step);
                Assert.AreEqual(Balance.BakeryCourtNorth, step.z);
                step = new Vector3(side * 9f, 0f, 3f);
                World.ClampMove(courtyard, ref step);
                Assert.AreEqual(3f, step.z);
            }
            finally
            {
                Game.I = originalGame;
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void DamagedSaveRecoversThePreviousCheckpointAndRetainsItDuringRepair()
        {
            string directory = Path.Combine(Path.GetTempPath(), "DragonKebab-" + Guid.NewGuid());
            Directory.CreateDirectory(directory);
            try
            {
                string path = Path.Combine(directory, "save.json");
                var save = new SaveData { money = 42, region = "ice" };
                save.Write(path, 100);
                save.money = 55;
                save.Write(path, 200);
                Assert.AreEqual(55, SaveData.Load(path).money);

                File.WriteAllText(path, "{broken");
                var recovered = SaveData.Load(path);
                Assert.AreEqual(42, recovered.money);
                Assert.AreEqual(100, recovered.lastSavedUtcTicks);
                Assert.AreEqual("ice", recovered.region);

                recovered.Copy().Write(path, 300);
                Assert.AreEqual(300, SaveData.Load(path).lastSavedUtcTicks);
                Assert.AreEqual(100, SaveData.Load(path + ".bak").lastSavedUtcTicks);

                new SaveData().Write(path, 400, keepPrevious: false);
                Assert.AreEqual(0, SaveData.Load(path).money);
                Assert.IsFalse(File.Exists(path + ".bak"));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void OlderVillageSnapshotWithMissingCollectionsCanBeRevisited()
        {
            const string json = "{\"region\":\"ice\",\"villages\":[{\"id\":\"forest\",\"saved\":true,\"money\":75}]}";
            var save = SaveData.FromJson(json);
            save.SwitchVillage("ice", "forest");
            Assert.AreEqual(75, save.money);
            Assert.IsEmpty(save.unlocked);
            Assert.AreEqual(0, save.GetPaid("cashier"));
        }

        [Test]
        public void VillageNavigationBlocksDirectMovementButFindsAPathAroundBuildings()
        {
            var world = new GameObject("Navigation test");
            try
            {
                var building = new GameObject("Test building");
                building.transform.SetParent(world.transform);
                VillageNavigation.Block(building.transform, Balance.CounterFootprint.x, Balance.CounterFootprint.y);
                VillageNavigation.Create(world.transform);

                var from = new Vector3(0f, 0f, -3f);
                var to = new Vector3(0f, 0f, 3f);
                bool intersects = NavMesh.Raycast(from, to, out var edge, NavMesh.AllAreas);
                Assert.IsTrue(intersects);
                Assert.Less(edge.position.z, 0f);
                var path = new NavMeshPath();
                Assert.IsTrue(NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path));
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status);
                Assert.Greater(path.corners.Length, 2);
                Assert.IsFalse(NavMesh.SamplePosition(Vector3.zero, out _, 0.1f, NavMesh.AllAreas));
            }
            finally { UnityEngine.Object.DestroyImmediate(world); }
        }

        [Test]
        public void NewlyOpenedGrillsLeaveEveryCookingSquareReachable()
        {
            var world = new GameObject("Village grill layout");
            try
            {
                foreach (var position in World.GrillPos)
                {
                    var grill = new GameObject("Grill footprint");
                    grill.transform.SetParent(world.transform);
                    grill.transform.position = position;
                    VillageNavigation.Block(grill.transform, Balance.GrillFootprint.x, Balance.GrillFootprint.y);
                }
                VillageNavigation.Create(world.transform);

                var path = new NavMeshPath();
                for (int i = 0; i < World.GrillPos.Length; i++)
                {
                    var offset = i == 0 ? Balance.FirstCookOffset : Balance.ExtraCookOffset;
                    var cookSquare = World.GrillPos[i] + offset;
                    Assert.IsTrue(NavMesh.SamplePosition(cookSquare, out var hit, Balance.NavigationCornerTolerance, NavMesh.AllAreas));
                    Assert.IsTrue(NavMesh.CalculatePath(World.PlayerStart, hit.position, NavMesh.AllAreas, path));
                    Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(world); }
        }

        [Test]
        public void MasterStartFollowsThePreviousConquestAndPreservesExistingVillages()
        {
            var save = new SaveData();
            Assert.IsFalse(save.GrantMasterStart(1, false));
            save.FinishRegion("forest");
            Assert.IsTrue(save.GrantMasterStart(1, false));
            foreach (string id in Balance.MasterStartUnlocks) Assert.IsTrue(save.IsUnlocked(id));
            Assert.IsFalse(save.GrantMasterStart(1, false));
            Assert.IsFalse(save.GrantMasterStart(0, true));
        }

        [Test]
        public void RaidPreviewMatchesThePlannedSpeciesAndBossCadence()
        {
            Assert.That(Balance.RaidPlan(0, 0), Has.All.EqualTo(DragonKind.Whelp));
            Assert.That(Balance.RaidPlan(1, 0), Does.Contain(DragonKind.Brute));
            Assert.That(Balance.RaidPlan(2, 0), Does.Contain(DragonKind.FireDrake));
            Assert.That(Balance.RaidPlan(4, 0), Does.Contain(DragonKind.Elder));
            Assert.That(Balance.RaidPlan(4, 0), Is.EqualTo(Balance.RaidPlan(4, 0)));
        }

        [Test]
        public void MixedOrderCreditsEachMenuLineOnce()
        {
            int total = Balance.OrderValue(ItemType.Kebab, 2, 1, 3, 7, 1);
            Assert.AreEqual(14 + Balance.AyranPrice + Balance.AdanaPrice + 3, total);
        }

        [Test]
        public void DailyCalendarPaysOnceAndRestartsAfterAMissedDay()
        {
            var save = new SaveData();
            var monday = new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc);
            Assert.IsTrue(save.TryClaimDaily(monday, out int coins));
            Assert.AreEqual(Balance.DailyCoins[0], coins);
            Assert.IsFalse(save.TryClaimDaily(monday.AddHours(23), out _));
            Assert.IsFalse(save.TryClaimDaily(monday.AddDays(-1), out _));
            Assert.IsTrue(save.TryClaimDaily(monday.AddDays(1), out _));
            Assert.AreEqual(2, save.dailyStreak);
            Assert.IsTrue(save.TryClaimDaily(monday.AddDays(3), out _));
            Assert.AreEqual(1, save.dailyStreak);
        }

        [Test]
        public void SeventhDailyRewardAddsAnOwnedHatOrItsGemValue()
        {
            var save = new SaveData();
            var day = new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Utc);
            for (int i = 0; i < Balance.DailyDays; i++) Assert.IsTrue(save.TryClaimDaily(day.AddDays(i), out _));
            Assert.IsTrue(save.OwnsChefColor(Balance.DailyHat));
            Assert.AreEqual(1, save.ClaimableDailyDay(day.AddDays(Balance.DailyDays)));
            Assert.AreEqual(7, SaveData.FromJson(save.ToJson()).dailyStreak);
        }

        [Test]
        public void RegionStarsPayOnceAndVillageProgressSurvivesTravel()
        {
            var save = new SaveData();
            save.FinishRegion("forest");
            save.wave = Balance.RegionStarWaves;
            save.regionKebabs = Balance.RegionStarKebabs;
            save.Unlock("grill2");
            save.SetPaid("cashier", 17);
            Assert.AreEqual(7, save.StarsFor("forest"));
            Assert.AreEqual(3 * Balance.RegionStarGems, save.AwardStars("forest"));
            save.SwitchVillage("forest", "ice");
            Assert.IsFalse(save.IsUnlocked("grill2"));
            Assert.AreEqual(0, save.wave);
            Assert.AreEqual(7, save.StarsFor("forest"));
            save = SaveData.FromJson(save.ToJson());
            save.SwitchVillage("ice", "forest");
            Assert.IsTrue(save.IsUnlocked("grill2"));
            Assert.AreEqual(17, save.GetPaid("cashier"));
            Assert.AreEqual(Balance.RegionStarKebabs, save.regionKebabs);
            Assert.AreEqual(0, save.AwardStars("forest"));
        }

        [Test]
        public void EachVillageKeepsItsOwnPurse()
        {
            var save = new SaveData { money = 900, pendingRaidCoins = 100, pendingRaidGems = 2, offlineUnclaimed = 50 };
            int gems = save.diamonds;
            save.SwitchVillage("forest", "ice");
            Assert.AreEqual(0, save.money, "a new region starts from zero coins");
            Assert.AreEqual(0, save.pendingRaidCoins);
            Assert.AreEqual(0, save.offlineUnclaimed, "offline coins stay with the village that earned them");
            Assert.AreEqual(gems + 2, save.diamonds, "diamonds stay shared");
            save.money = 35;
            save = SaveData.FromJson(save.ToJson());
            save.SwitchVillage("ice", "forest");
            Assert.AreEqual(1050, save.money, "the forest purse, its raid loot and offline coins come back");
            save.SwitchVillage("forest", "ice");
            Assert.AreEqual(35, save.money);
        }

        [Test]
        public void RegionalQuestsMatchTheirMechanicsAndRetainTheSavedKind()
        {
            var frost = QuestRules.Make(1, null, 0, false, false, false, RegionTheme.Ice);
            Assert.AreEqual(QuestKind.Wood, frost.Kind);
            Assert.AreEqual(5, frost.Target);
            Assert.AreEqual(QuestKind.Douse, QuestRules.Make(1, null, 0, false, false, false, RegionTheme.Fire).Kind);
            Assert.AreEqual(QuestKind.Caravan, QuestRules.Make(1, null, 0, false, false, false, RegionTheme.Desert).Kind);
            Assert.AreEqual(frost.Kind, QuestRules.Make(8, "tower1", 65, true, true, true, RegionTheme.Ice, frost.Kind).Kind);
        }

        [Test]
        public void DrinkProductionKeepsASmallReserveAndCapsQueueDemand()
        {
            Assert.AreEqual(2, Balance.DrinkTarget(0));
            Assert.AreEqual(5, Balance.DrinkTarget(3));
            Assert.AreEqual(7, Balance.DrinkTarget(20));
            Assert.GreaterOrEqual(Balance.CounterAyranShelf, Balance.CaravanAyran);
            Assert.GreaterOrEqual(Balance.DriveAyranShelf, 3);
        }

        [Test]
        public void TemporaryEmptySafeAreaKeepsTheLastUsableLayout()
        {
            var root = new GameObject("Safe area test", typeof(RectTransform));
            try
            {
                var frame = (RectTransform)root.transform;
                Assert.IsTrue(Ui.TryApplySafeArea(frame, new Rect(0, 72, 1290, 2540), 1290, 2796));
                Vector2 min = frame.anchorMin;
                Vector2 max = frame.anchorMax;
                Assert.IsFalse(Ui.TryApplySafeArea(frame, Rect.zero, 1290, 2796));
                Assert.IsFalse(Ui.TryApplySafeArea(frame, new Rect(0, 0, 10, 10), 0, 0));
                Assert.AreEqual(min, frame.anchorMin);
                Assert.AreEqual(max, frame.anchorMax);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void OnlyTheStoneOvenRecipesUseDough()
        {
            Assert.AreEqual((2, 1, 3.2f), Balance.RegionalRecipe(ItemType.Adana, RegionTheme.Forest));
            Assert.AreEqual((2, 1, 3.4f), Balance.RegionalRecipe(ItemType.Adana, RegionTheme.Desert));
            Assert.AreEqual(0, Balance.RegionalRecipe(ItemType.Adana, RegionTheme.Fire).Dough);
            Assert.AreEqual(0, Balance.RegionalRecipe(ItemType.Kebab, RegionTheme.Forest).Dough);
        }

        [Test]
        public void DiamondWalletMigratesOnceAndPaysEachRegionOnce()
        {
            var save = SaveData.FromJson("{\"regionsDone\":[\"forest\"]}");
            save.InitializeGemWallet();
            Assert.AreEqual(Balance.WelcomeGems + Balance.RegionGems[0], save.diamonds);
            Assert.IsFalse(save.FinishRegion("forest"));
            Assert.IsTrue(save.FinishRegion("ice"));
            Assert.IsFalse(save.FinishRegion("ice"));
            Assert.IsTrue(save.TrySpendGems(12));
            Assert.IsFalse(save.TrySpendGems(1000));
            int balance = save.diamonds;
            save = SaveData.FromJson(save.ToJson());
            save.InitializeGemWallet();
            Assert.AreEqual(balance, save.diamonds);
        }

        [Test]
        public void DiamondVideoRewardsResetDailyAndRejectClockRollback()
        {
            var save = new SaveData();
            save.InitializeGemWallet();
            var day = new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Utc);
            for (int i = 0; i < Balance.GemAdsPerDay; i++) Assert.IsTrue(save.TryEarnGemAd(day));
            Assert.IsFalse(save.TryEarnGemAd(day));
            Assert.IsFalse(save.TryEarnGemAd(day.AddDays(-1)));
            Assert.IsTrue(save.TryEarnGemAd(day.AddDays(1)));
            Assert.AreEqual(Balance.WelcomeGems + Balance.GemAdReward * (Balance.GemAdsPerDay + 1), save.diamonds);
        }

        [Test]
        public void InstantUnlockUsesRemainingPriceAndClampsGemCost()
        {
            Assert.AreEqual(0, Balance.GemUnlockPrice(100, 49, 1));
            Assert.AreEqual(3, Balance.GemUnlockPrice(100, 50, 1));
            Assert.AreEqual(6, Balance.GemUnlockPrice(800, 700, 1));
            Assert.AreEqual(30, Balance.GemUnlockPrice(9999, 9999, 1));
            Assert.AreEqual(0, Balance.GemUnlockPrice(400, 301, 1, true));
            Assert.AreEqual(9, Balance.GemUnlockPrice(400, 300, 1, true));
        }

        [Test]
        public void CoinBundleTracksIncomeAndChefColorsKeepOwnership()
        {
            Assert.AreEqual(60, Balance.GemCoinBundle(0.1, "forest"));
            Assert.AreEqual(180, Balance.GemCoinBundle(10, "forest"));
            Assert.AreEqual(372, Balance.GemCoinBundle(10, "peak"));
            var save = new SaveData();
            save.InitializeGemWallet();
            Assert.IsFalse(save.gemMarketIntroduced);
            Assert.IsTrue(save.TryEquipChefColor(1));
            Assert.IsTrue(save.TryEquipChefColor(0));
            Assert.IsTrue(save.TryEquipChefColor(1));
            Assert.IsFalse(save.TryEquipChefColor(3));
            Assert.IsTrue(SaveData.FromJson(save.ToJson()).OwnsChefColor(1));
            save.AddGems(1);
            Assert.IsTrue(save.gemMarketIntroduced);
        }

        [Test]
        public void AnOldChefEmblemBecomesAnOwnedFrostBlueHat()
        {
            var save = SaveData.FromJson("{\"gemEmblem\":true}");
            Assert.AreEqual(2, save.chefColor);
            Assert.IsTrue(save.OwnsChefColor(2));
            Assert.IsTrue(save.gemMarketIntroduced);
        }

        [Test]
        public void EconomyNeverGoesNegative()
        {
            var e = new Economy(10);
            Assert.IsFalse(e.TrySpend(11));
            Assert.IsTrue(e.TrySpend(10));
            Assert.AreEqual(0, e.Money);
            e.Add(-5);
            Assert.AreEqual(0, e.Money);
        }

        [Test]
        public void BillsSumToAmount()
        {
            foreach (int amount in new[] { 1, 5, 7, 15, 23, 100 })
            {
                int sum = 0;
                foreach (int b in Balance.Bills(amount)) { Assert.Greater(b, 0); sum += b; }
                Assert.AreEqual(amount, sum);
            }
            Assert.AreEqual(0, Balance.Bills(0).Length);
        }

        [Test]
        public void UnlockPaymentStopsAtPriceAndMoney()
        {
            Assert.AreEqual(2, UnlockMath.NextPayment(30, 0, 100));
            Assert.AreEqual(1, UnlockMath.NextPayment(30, 29, 100));
            Assert.AreEqual(0, UnlockMath.NextPayment(30, 30, 100));
            Assert.AreEqual(3, UnlockMath.NextPayment(300, 0, 3));
            Assert.AreEqual(0, UnlockMath.NextPayment(300, 0, 0));
        }

        [Test]
        public void SaveRoundTripKeepsPartialPayments()
        {
            var s = new SaveData { money = 42, wave = 3 };
            s.SetPaid("grill2", 12);
            s.Unlock("tower1");
            var back = SaveData.FromJson(s.ToJson());
            Assert.AreEqual(42, back.money);
            Assert.AreEqual(3, back.wave);
            Assert.AreEqual(12, back.GetPaid("grill2"));
            Assert.IsTrue(back.IsUnlocked("tower1"));
            back.Unlock("grill2");
            Assert.AreEqual(0, back.GetPaid("grill2"));
            Assert.IsNotNull(SaveData.FromJson("{broken"));
        }

        [Test]
        public void CustomerOrdersAreInRange()
        {
            for (int i = 0; i <= 20; i++)
            {
                float r = i / 20f;
                int villager = Balance.CustomerOrder(false, r), knight = Balance.CustomerOrder(true, r);
                Assert.That(villager, Is.InRange(1, 2));
                Assert.That(knight, Is.InRange(3, 5));
            }
        }

        [Test]
        public void AdanaRecipeUsesTwoMeatsAndSellsForFourteen()
        {
            Assert.AreEqual((2, 3.5f), Balance.GrillRecipe(ItemType.Adana));
            Assert.AreEqual((1, Balance.CookTime), Balance.GrillRecipe(ItemType.Kebab));
            Assert.AreEqual(14, Balance.OrderValue(ItemType.Adana, 1, 0, 0, 8));
            Assert.AreEqual(61, Balance.OrderValue(ItemType.Adana, 4, 1, 2, 8));
            Assert.AreEqual(37, Balance.OrderValue(ItemType.Kebab, 4, 1, 2, 8));
        }

        [Test]
        public void OnlyKnightsOrderAdanaWhenTheirOrderCanBeFilled()
        {
            Assert.AreEqual(ItemType.Kebab, Balance.CustomerDish(false, 2, 5));
            Assert.AreEqual(ItemType.Kebab, Balance.CustomerDish(true, 4, 0));
            Assert.AreEqual(ItemType.Kebab, Balance.CustomerDish(true, 4, 3));
            Assert.AreEqual(ItemType.Adana, Balance.CustomerDish(true, 4, 4));
        }

        [Test]
        public void StaffingBonusesRequireBothOperators()
        {
            Assert.AreEqual(1f, Balance.CookRate(true, false));
            Assert.AreEqual(1f, Balance.CookRate(false, true));
            Assert.AreEqual(1.5f, Balance.CookRate(true, true));
            Assert.AreEqual(1f, Balance.SaleRate(true, false));
            Assert.AreEqual(1f, Balance.SaleRate(false, true));
            Assert.AreEqual(2f, Balance.SaleRate(true, true));
        }

        [Test]
        public void TutorialKeepsWaitingCustomerInYellowWithoutExpiring()
        {
            var patience = new OrderPatience(30f);
            Assert.AreEqual(CustomerMood.Happy, patience.Mood);
            Assert.IsFalse(patience.Advance(200f, true));
            Assert.AreEqual(CustomerMood.Waiting, patience.Mood);
            Assert.AreEqual(0.3f, patience.Ratio);
            Assert.IsFalse(patience.Advance(1f, false));
            Assert.AreEqual(CustomerMood.Angry, patience.Mood);
            Assert.IsTrue(patience.Advance(30f, false));
        }

        [Test]
        public void FirstServedProductFreezesPatienceForTheRestOfTheOrder()
        {
            var patience = new OrderPatience(50f);
            Assert.IsFalse(patience.Advance(10f, false));
            patience.StartService();
            Assert.IsFalse(patience.Advance(100f, false));
            Assert.AreEqual(0.8f, patience.Ratio);
        }

        [Test]
        public void TipUsesStrictFastThresholdAndStreakCapsAtFiftyPercent()
        {
            Assert.AreEqual(102, Balance.OrderPayment(100, 2, 0.8f, 0, 1));
            Assert.AreEqual(122, Balance.OrderPayment(100, 2, 0.81f, 0, 1));
            Assert.AreEqual(366, Balance.OrderPayment(100, 2, 1f, 14, 2));
        }

        [Test]
        public void PorterScoringAccountsForCounterSpaceAndUnfilledOrders()
        {
            Assert.Greater(Balance.StockNeed(8, true), Balance.StockNeed(13, false));
            Assert.Less(Balance.StockNeed(8, true), Balance.StockNeed(15, false));
        }

        [Test]
        public void GrillBatchRequiresAnOperatorAndResumesWithoutReservingMoreMeat()
        {
            var batch = new GrillBatch();
            Assert.IsFalse(batch.Advance(4f, 3f, false, false, true, false, out bool reserve));
            Assert.IsFalse(reserve);
            Assert.AreEqual(0f, batch.Elapsed);
            Assert.IsFalse(batch.Advance(1f, 3f, true, false, false, false, out reserve));
            Assert.IsFalse(reserve);

            Assert.IsFalse(batch.Advance(1f, 3f, true, false, true, false, out reserve));
            Assert.IsTrue(reserve);
            Assert.IsFalse(batch.Advance(4f, 3f, false, false, false, false, out reserve));
            Assert.IsFalse(reserve);
            Assert.AreEqual(1f, batch.Elapsed);
            Assert.IsTrue(batch.Advance(2f, 3f, true, false, false, false, out reserve));
            Assert.IsFalse(reserve);
            Assert.IsFalse(batch.Started);
        }

        [Test]
        public void GrillBatchKeepsReservedPortionThroughFireAndFullOutput()
        {
            var batch = new GrillBatch();
            Assert.IsFalse(batch.Advance(1f, 3f, true, false, true, true, out bool reserve));
            Assert.IsFalse(reserve);
            Assert.IsFalse(batch.Advance(1f, 3f, true, false, true, false, out reserve));
            Assert.IsTrue(reserve);
            Assert.IsFalse(batch.Advance(5f, 3f, true, true, false, false, out reserve));
            Assert.AreEqual(1f, batch.Elapsed);

            Assert.IsFalse(batch.Advance(2f, 3f, true, false, false, true, out reserve));
            Assert.AreEqual(3f, batch.Elapsed);
            Assert.IsFalse(batch.Advance(1f, 3f, false, false, false, false, out reserve));
            Assert.IsTrue(batch.Advance(1f, 3f, true, false, false, false, out reserve));
            Assert.IsFalse(reserve);
            Assert.IsFalse(batch.Advance(1f, 3f, true, false, false, false, out reserve));
        }

        [Test]
        public void RegisterChecksLivePositionAndOnlyTheAssignedCashierCanSubstitute()
        {
            var root = new GameObject("Test register");
            Game originalGame = Game.I;
            try
            {
                var gameObject = new GameObject("Test game");
                gameObject.SetActive(false);
                gameObject.transform.SetParent(root.transform);
                Game.I = gameObject.AddComponent<Game>();
                var player = new GameObject("Test player");
                player.transform.SetParent(root.transform);
                Game.I.Player = player.AddComponent<Player>();
                var counter = root.AddComponent<Counter>();
                counter.RegisterZone = new GameObject("Register").AddComponent<Zone>();
                counter.RegisterZone.transform.SetParent(root.transform);
                counter.RegisterZone.Kind = ZoneKind.Register;
                counter.RegisterZone.Radius = 1f;
                var porter = new GameObject("Test porter");
                porter.transform.SetParent(root.transform);

                player.transform.position = new Vector3(0.95f, 0f, 0.95f);
                Assert.IsTrue(counter.Serving, "The dashed corner is inside the register.");
                player.transform.position = new Vector3(1.01f, 0f, 0f);
                Assert.IsFalse(counter.Serving, "Leaving the register stops service immediately.");
                counter.Cashier = porter.transform;
                Assert.IsTrue(counter.Serving);
                porter.transform.position = player.transform.position;
                Assert.IsFalse(counter.Serving);
                porter.transform.position = Vector3.zero;
                porter.SetActive(false);
                Assert.IsFalse(counter.Serving);
            }
            finally
            {
                Game.I = originalGame;
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void OfflineCoinsRequireTheFullStaffedChainAndARealAbsence()
        {
            long before = new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc).Ticks;
            var save = new SaveData { lastSavedUtcTicks = before };
            save.Unlock("cashier");
            save.Unlock("cook");
            save.RecordOfflineSale(2000);
            Assert.AreEqual(0, save.offlineSaleCoins);
            Assert.AreEqual(0, Balance.OfflineCoins(save, before + TimeSpan.TicksPerHour));
            save.Unlock("chef1");
            save.Unlock("barracks");
            save.Unlock("supply");
            save.RecordOfflineSale(2000);
            Assert.AreEqual(0, Balance.OfflineCoins(save, before + TimeSpan.FromMinutes(9).Ticks));
            Assert.AreEqual(0, Balance.OfflineCoins(save, before));
            Assert.AreEqual(0, Balance.OfflineCoins(save, before - 1));
        }

        [Test]
        public void OfflineCoinsCapTwoHoursAndSpendCreditBeforeAnImmediateReopen()
        {
            long before = new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc).Ticks;
            var save = new SaveData { lastSavedUtcTicks = before };
            foreach (string id in new[] { "cashier", "chef1", "cook", "supply", "barracks" }) save.Unlock(id);
            save.RecordOfflineSale(2000);
            long twoHours = before + 2 * TimeSpan.TicksPerHour;
            Assert.AreEqual(60, Balance.OfflineCoins(save, twoHours));
            save.AccrueOffline(twoHours);
            Assert.AreEqual(60, save.offlineUnclaimed);
            Assert.AreEqual(0, save.offlineSaleCoins);
            save.lastSavedUtcTicks = twoHours;
            save = SaveData.FromJson(save.ToJson());
            save.offlineUnclaimed = 0;
            Assert.AreEqual(0, Balance.OfflineCoins(save, twoHours + TimeSpan.FromSeconds(30).Ticks));
            Assert.AreEqual(0, Balance.OfflineCoins(save, twoHours + 2 * TimeSpan.TicksPerHour));
            save.offlineUnclaimed = 9000;
            save.AccrueOffline(twoHours);
            Assert.AreEqual(60, save.offlineUnclaimed);
        }

        [Test]
        public void ItemStackChecksCapacityAndAcceptedType()
        {
            var root = new GameObject("Test stack");
            try
            {
                var stack = root.AddComponent<ItemStack>();
                stack.Capacity = 1;
                stack.AnyType = false;
                stack.Accepts = ItemType.Kebab;

                Assert.IsTrue(stack.CanAccept(ItemType.Kebab));
                Assert.IsFalse(stack.CanAccept(ItemType.Adana));
                Item kebab = AddItem(stack, ItemType.Kebab);
                Assert.IsTrue(stack.IsFull);
                Assert.IsFalse(stack.CanAccept(ItemType.Kebab));
                Assert.AreSame(kebab, stack.TakeTop());
                Assert.IsTrue(stack.CanAccept(ItemType.Kebab));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void QuestsAlternateBuildingsAndGrowingActivities()
        {
            var first = QuestRules.Make(0, "grill2", 30, false, false, false);
            Assert.AreEqual(QuestKind.Unlock, first.Kind);
            Assert.AreEqual("grill2", first.UnlockId);
            Assert.GreaterOrEqual(first.Reward, 10);

            var activity = QuestRules.Make(1, "grill2", 30, false, false, false);
            Assert.AreNotEqual(QuestKind.Unlock, activity.Kind);
            Assert.Greater(activity.Target, 0);
            Assert.Greater(activity.Reward, 0);

            // With nothing left to build every quest is an activity, and later rounds ask for more.
            var early = QuestRules.Make(1, null, 0, true, true, true);
            var late = QuestRules.Make(1 + 2 * 6, null, 0, true, true, true);
            Assert.AreNotEqual(QuestKind.Unlock, QuestRules.Make(4, null, 0, true, true, true).Kind);
            Assert.AreEqual(early.Kind, QuestKind.Sell);
            Assert.AreEqual(QuestKind.Sell, late.Kind);
            Assert.Greater(late.Target, early.Target);
            Assert.AreEqual(75, QuestRules.UnlockReward(300));
        }

        [Test]
        public void SharedTrayLimitsDrinksSoFoodAlwaysFits()
        {
            var root = new GameObject("Drive tray test");
            try
            {
                var tray = root.AddComponent<ItemStack>();
                tray.Capacity = 5;
                tray.MaxOf = t => t == ItemType.Ayran ? 2 : tray.Capacity;
                AddItem(tray, ItemType.Ayran);
                AddItem(tray, ItemType.Ayran);
                Assert.IsFalse(tray.CanAccept(ItemType.Ayran));
                Assert.AreEqual(0, tray.RoomFor(ItemType.Ayran));
                Assert.IsTrue(tray.CanAccept(ItemType.Kebab));
                Assert.AreEqual(3, tray.RoomFor(ItemType.Kebab));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void PortersFillWaitingOrdersFirstThenTheEmptierShelf()
        {
            // A waiting order beats any shelf level.
            Assert.Greater(Balance.ShelfPriority(10, 5, true), Balance.ShelfPriority(0, 20, false));
            // Without orders the shelf with less stock wins, even if it has less free room.
            Assert.Greater(Balance.ShelfPriority(2, 4, false), Balance.ShelfPriority(8, 16, false));
            // A full shelf is never chosen.
            Assert.AreEqual(0, Balance.ShelfPriority(0, 0, true));
        }

        [Test]
        public void FullStorageKeepsRawMeatOnTheCarrier()
        {
            var root = new GameObject("Transfer test");
            try
            {
                var carrier = Art.Empty("Carrier", root.transform).AddComponent<ItemStack>();
                var storage = Art.Empty("Storage", root.transform).AddComponent<ItemStack>();
                storage.Capacity = 1;
                var meat = AddItem(carrier, ItemType.Meat);
                var stored = AddItem(storage, ItemType.Meat);

                Assert.IsFalse(carrier.TransferTo(storage, ItemType.Meat));
                Assert.AreSame(meat, carrier.Items[0]);
                Assert.AreSame(stored, storage.Items[0]);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void PlayerCarriesKebabAndAdanaTogetherButKeepsRawMeatSeparate()
        {
            var root = new GameObject("Player bag test");
            try
            {
                var bag = root.AddComponent<ItemStack>();
                bag.SeparateFoodTypes = true;
                AddItem(bag, ItemType.Adana);
                Assert.IsTrue(bag.CanAccept(ItemType.Kebab));
                Assert.IsTrue(bag.CanAccept(ItemType.Adana));
                Assert.IsFalse(bag.CanAccept(ItemType.Meat));
                Assert.IsFalse(bag.CanAccept(ItemType.Ayran));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void SupplyPorterTargetsOnlyGrillsBelowSixtyPercent()
        {
            Assert.IsTrue(Balance.NeedsMeat(5, 10));
            Assert.IsFalse(Balance.NeedsMeat(6, 10));
            Assert.IsFalse(Balance.NeedsMeat(7, 10));
        }

        [Test]
        public void ItemStackTakesNewestMatchingItemAndKeepsTheOtherOrder()
        {
            var root = new GameObject("Test stack");
            Tween existingTween = UnityEngine.Object.FindAnyObjectByType<Tween>();
            Item ayran = null;
            try
            {
                var stack = root.AddComponent<ItemStack>();
                Item firstMeat = AddItem(stack, ItemType.Meat);
                Item lastMeat = AddItem(stack, ItemType.Meat);
                ayran = AddItem(stack, ItemType.Ayran);

                Assert.IsNull(stack.TakeTop(ItemType.Adana));
                Assert.AreSame(lastMeat, stack.TakeTop(ItemType.Meat));
                Assert.That(stack.Items, Is.EqualTo(new[] { firstMeat, ayran }));
                Assert.AreSame(ayran, stack.TakeTop());
                Assert.AreSame(firstMeat, stack.TakeTop());
                Assert.IsNull(stack.TakeTop());
            }
            finally
            {
                if (ayran != null) Tween.Kill(ayran.transform);
                Tween currentTween = UnityEngine.Object.FindAnyObjectByType<Tween>();
                if (existingTween == null && currentTween != null)
                    UnityEngine.Object.DestroyImmediate(currentTween.gameObject);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Item AddItem(ItemStack stack, ItemType type)
        {
            var item = new GameObject(type.ToString()).AddComponent<Item>();
            item.Type = type;
            stack.Add(item, animate: false);
            return item;
        }

        [Test]
        public void UnlockManagerUsesDefinitionOrderAndSkipsCompletedUnlocks()
        {
            var root = new GameObject("Test unlocks");
            root.SetActive(false);
            Game originalGame = Game.I;
            try
            {
                var game = root.AddComponent<Game>();
                game.Save = new SaveData();
                Game.I = game;
                var unlocks = root.AddComponent<UnlockManager>();
                unlocks.VisibleAtOnce = 0;
                var restored = new List<string>();
                unlocks.Add("grill2", "u.grill2", 30, Vector3.zero, _ => restored.Add("grill2"));
                unlocks.Add("tower1", "u.tower1", 60, Vector3.zero, _ => restored.Add("tower1"));
                unlocks.Add("cashier", "u.cashier", 80, Vector3.zero, _ => restored.Add("cashier"));

                game.Save.SetPaid("grill2", 20);
                game.Save.Unlock("tower1");
                Assert.AreEqual("grill2", unlocks.NextLocked().Id);
                game.Save.Unlock("grill2");
                Assert.AreEqual("cashier", unlocks.NextLocked().Id);
                unlocks.RestoreAll();
                Assert.That(restored, Is.EqualTo(new[] { "grill2", "tower1" }));
                game.Save.Unlock("cashier");
                Assert.IsNull(unlocks.NextLocked());
            }
            finally
            {
                Game.I = originalGame;
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [TestCase(0, 3)]
        [TestCase(1, 5)]
        [TestCase(2, 6)]
        [TestCase(3, 7)]
        [TestCase(4, 9)]
        [TestCase(5, 11)]
        [TestCase(8, 15)]
        public void WavePointsFollowTheWaveBudget(int wave, int expected)
            => Assert.AreEqual(expected, Balance.WavePoints(wave));

        [Test]
        public void RateButtonNeedsACopyInstalledByTheStore()
        {
            Assert.IsTrue(StoreLinks.CanRateOn(RuntimePlatform.Android, "com.android.vending", false, ""));
            Assert.IsFalse(StoreLinks.CanRateOn(RuntimePlatform.Android, null, false, ""));
            Assert.IsFalse(StoreLinks.CanRateOn(RuntimePlatform.Android, "com.android.chrome", false, ""));
            Assert.IsFalse(StoreLinks.CanRateOn(RuntimePlatform.IPhonePlayer, null, true, "123"));
            Assert.IsFalse(StoreLinks.CanRateOn(RuntimePlatform.IPhonePlayer, null, false, ""));
            Assert.IsTrue(StoreLinks.CanRateOn(RuntimePlatform.IPhonePlayer, null, false, "123"));
        }

        [Test]
        public void SharedTextCarriesThePublicPageInTheGameLanguage()
        {
            bool english = Loc.English;
            try
            {
                Loc.English = true;
                StringAssert.EndsWith(StoreLinks.PageUrl(true), StoreLinks.ShareText);
                StringAssert.Contains("Dragon Kebab Tycoon", StoreLinks.ShareText);
                Loc.English = false;
                StringAssert.EndsWith(StoreLinks.PageUrl(false), StoreLinks.ShareText);
                StringAssert.Contains("Dragon Kebab Tycoon", StoreLinks.ShareText);
            }
            finally { Loc.English = english; }
        }

        [Test]
        public void TranslationsAreComplete()
        {
            Assert.IsEmpty(Loc.Problems(), string.Join(", ", Loc.Problems()));
        }
    }
}
