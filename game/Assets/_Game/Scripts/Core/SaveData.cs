using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DragonKebab
{
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public int money, offlineUnclaimed, offlineSaleCoins;

        public void RecordOfflineSale(int baseCoins)
        {
            if (baseCoins <= 0 || !Balance.CanRunOffline(this)) return;
            offlineSaleCoins = (int)Math.Min((long)offlineSaleCoins + baseCoins,
                Balance.OfflineCap(region) * Balance.OfflineSaleCoinsPerCredit);
        }

        public void AccrueOffline(long nowUtcTicks)
        {
            offlineUnclaimed = Mathf.Clamp(offlineUnclaimed, 0, Balance.OfflineCap(region));
            int award = Balance.OfflineCoins(this, nowUtcTicks);
            offlineUnclaimed += award;
            offlineSaleCoins -= award * Balance.OfflineSaleCoinsPerCredit;
        }
        public int diamonds;
        public bool gemWalletInitialized, gemEmblem, gemMarketIntroduced;
        public int chefColor, ownedChefColors;
        public long gemAdDay, dailyLastDay;
        public int dailyStreak;

        public int ClaimableDailyDay(DateTime utcNow)
        {
            long today = utcNow.Date.Ticks;
            if (today <= dailyLastDay) return 0;
            return today - dailyLastDay == TimeSpan.TicksPerDay && dailyStreak > 0 && dailyStreak < Balance.DailyDays
                ? dailyStreak + 1 : 1;
        }

        public bool TryClaimDaily(DateTime utcNow, out int coins)
        {
            coins = 0;
            int day = ClaimableDailyDay(utcNow);
            if (day == 0) return false;
            dailyLastDay = utcNow.Date.Ticks;
            dailyStreak = day;
            coins = Balance.DailyCoins[day - 1];
            AddGems(Balance.DailyGems[day - 1]);
            if (day != Balance.DailyDays) return true;
            if (OwnsChefColor(Balance.DailyHat)) AddGems(Balance.DailyDuplicateHatGems);
            else ownedChefColors |= 1 << Balance.DailyHat;
            return true;
        }
        public int gemAdsClaimed;

        public void InitializeGemWallet()
        {
            if (gemWalletInitialized) return;
            gemWalletInitialized = true;
            diamonds = Balance.WelcomeGems;
            for (int i = 0; i < Regions.All.Length; i++)
                if (regionsDone.Contains(Regions.All[i].Id)) AddGems(Balance.RegionGems[i]);
        }

        public bool FinishRegion(string id)
        {
            if (regionsDone.Contains(id)) return false;
            int index = Array.FindIndex(Regions.All, region => region.Id == id);
            if (index < 0) return false;
            InitializeGemWallet();
            regionsDone.Add(id);
            AddGems(Balance.RegionGems[index]);
            return true;
        }

        public void AddGems(int amount)
        {
            if (amount <= 0) return;
            diamonds = (int)Math.Min((long)diamonds + amount, int.MaxValue);
            gemMarketIntroduced = true;
        }

        public bool TrySpendGems(int amount)
        {
            if (amount <= 0 || diamonds < amount) return false;
            diamonds -= amount;
            return true;
        }

        public bool OwnsChefColor(int id)
            => id == 0 || (id == 2 && gemEmblem) || (ownedChefColors & (1 << id)) != 0;

        public bool TryEquipChefColor(int id)
        {
            if (id < 0 || id >= Balance.ChefDyes.Length) return false;
            if (!OwnsChefColor(id))
            {
                if (!TrySpendGems(Balance.ChefEmblemGems)) return false;
                ownedChefColors |= 1 << id;
            }
            chefColor = id;
            return true;
        }

        public bool CanEarnGemAd(DateTime utcNow)
        {
            long day = utcNow.Date.Ticks;
            return day > gemAdDay || (day == gemAdDay && gemAdsClaimed < Balance.GemAdsPerDay);
        }

        public bool TryEarnGemAd(DateTime utcNow)
        {
            if (!CanEarnGemAd(utcNow)) return false;
            long day = utcNow.Date.Ticks;
            if (day > gemAdDay) { gemAdDay = day; gemAdsClaimed = 0; }
            gemAdsClaimed++;
            AddGems(Balance.GemAdReward);
            return true;
        }
        [Serializable]
        public sealed class VillageVisit
        {
            public string id;
            public bool saved;
            public int wave, kebabs, questIndex, questProgress, fireWood, stars, money, offlineSaleCoins;
            public int questKind = -1;
            public string questUnlock;
            public List<string> unlocked, partialIds;
            public List<int> partialPaid;
        }

        public List<VillageVisit> villages = new List<VillageVisit>();
        public int regionKebabs;

        private VillageVisit Visit(string id, bool create = false)
        {
            var entry = villages.Find(v => v.id == id);
            if (entry != null || !create) return entry;
            entry = new VillageVisit { id = id };
            villages.Add(entry);
            return entry;
        }

        public void SwitchVillage(string current, string destination)
        {
            var old = Visit(current, true);
            old.saved = true;
            old.wave = wave;
            old.kebabs = regionKebabs;
            old.questIndex = questIndex;
            old.questKind = questKind;
            old.questProgress = questProgress;
            old.questUnlock = questUnlock;
            old.fireWood = fireWood;
            // Unclaimed raid loot and offline earnings are banked into the village they were earned in.
            old.money = (int)Math.Min((long)money + pendingRaidCoins + Mathf.Clamp(offlineUnclaimed, 0, Balance.OfflineCap(current)), int.MaxValue);
            old.offlineSaleCoins = offlineSaleCoins;
            offlineUnclaimed = 0;
            AddGems(pendingRaidGems);
            pendingRaidGems = 0;
            old.unlocked = new List<string>(unlocked);
            old.partialIds = new List<string>(partialIds);
            old.partialPaid = new List<int>(partialPaid);

            region = destination;
            var next = Visit(destination);
            bool restore = next?.saved == true;
            unlocked = restore ? new List<string>(next.unlocked) : new List<string>();
            partialIds = restore ? new List<string>(next.partialIds) : new List<string>();
            partialPaid = restore ? new List<int>(next.partialPaid) : new List<int>();
            wave = restore ? next.wave : 0;
            regionKebabs = restore ? next.kebabs : 0;
            questIndex = restore ? next.questIndex : 0;
            questKind = restore ? next.questKind : -1;
            questProgress = restore ? next.questProgress : 0;
            questUnlock = restore ? next.questUnlock : "";
            fireWood = restore ? next.fireWood : -1;
            // Every village keeps its own purse: a new region always starts from zero coins.
            money = restore ? next.money : 0;
            offlineSaleCoins = restore ? next.offlineSaleCoins : 0;
            pendingRaidCoins = 0;
            tutorialStep = (int)Tutorial.Stage.Complete;
        }

        public int StarsFor(string id)
        {
            string current = string.IsNullOrEmpty(region) ? Regions.All[0].Id : region;
            var visit = Visit(id);
            int waves = id == current ? wave : visit?.wave ?? 0;
            int kebabs = id == current ? regionKebabs : visit?.kebabs ?? 0;
            int stars = regionsDone.Contains(id) ? 1 : 0;
            if (waves >= Balance.RegionStarWaves) stars |= 2;
            if (kebabs >= Balance.RegionStarKebabs) stars |= 4;
            return stars;
        }

        public int AwardStars(string id)
        {
            int current = StarsFor(id);
            var visit = Visit(id, current != 0);
            if (visit == null) return 0;
            int newlyEarned = current & ~visit.stars;
            if (newlyEarned == 0) return 0;
            int reward = Balance.RegionStarGems * RegionStarCount(newlyEarned);
            visit.stars |= newlyEarned;
            AddGems(reward);
            return reward;
        }

        public static int RegionStarCount(int flags) => (flags & 1) + ((flags >> 1) & 1) + ((flags >> 2) & 1);

        public int wave, pendingRaidCoins, pendingRaidGems;
        public int tutorialStep;
        public int questIndex, questProgress;
        public int questKind = -1;
        public string questUnlock = "";
        public List<string> unlocked = new List<string>();
        public List<string> partialIds = new List<string>();
        public List<int> partialPaid = new List<int>();
        public List<string> levelIds = new List<string>();
        public List<int> levelVals = new List<int>();
        public string lang = "";
        public bool muted, disableHaptics;
        public float boostLeft;
        public long lastSavedUtcTicks;
        public string region = "";   // village being played; empty = forest
        public int fireWood = -1;     // Frost Pass bonfire logs; -1 = not lit yet
        public List<string> regionsDone = new List<string>();
        public List<string> chestsClaimed = new List<string>();

        public int GetLevel(string id)
        {
            int i = levelIds.IndexOf(id);
            return i >= 0 ? levelVals[i] : 0;
        }

        public void SetLevel(string id, int level)
        {
            int i = levelIds.IndexOf(id);
            if (i >= 0) levelVals[i] = level;
            else { levelIds.Add(id); levelVals.Add(level); }
        }

        public bool IsUnlocked(string id) => unlocked.Contains(id);

        public bool GrantMasterStart(int regionIndex, bool directTest)
        {
            if (regionIndex <= 0 || regionIndex >= Regions.All.Length || unlocked.Count > 0
                || regionsDone.Contains(Regions.All[regionIndex].Id)
                || (!directTest && !regionsDone.Contains(Regions.All[regionIndex - 1].Id))) return false;
            foreach (string id in Balance.MasterStartUnlocks) Unlock(id);
            tutorialStep = (int)Tutorial.Stage.Complete;
            return true;
        }

        public void Unlock(string id)
        {
            if (!unlocked.Contains(id)) unlocked.Add(id);
            SetPaid(id, 0);
        }

        public int GetPaid(string id)
        {
            int i = partialIds.IndexOf(id);
            return i >= 0 ? partialPaid[i] : 0;
        }

        public void SetPaid(string id, int paid)
        {
            int i = partialIds.IndexOf(id);
            if (paid <= 0)
            {
                if (i >= 0) { partialIds.RemoveAt(i); partialPaid.RemoveAt(i); }
                return;
            }
            if (i >= 0) partialPaid[i] = paid;
            else { partialIds.Add(id); partialPaid.Add(paid); }
        }

        public string ToJson() => JsonUtility.ToJson(this);

        public static SaveData FromJson(string json) => Parse(json) ?? new SaveData();

        private static SaveData Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null) return null;
                if (data.gemEmblem && (data.ownedChefColors & (1 << 2)) == 0)
                {
                    data.ownedChefColors |= 1 << 2;
                    data.chefColor = 2;
                    data.gemMarketIntroduced = true;
                }
                if (data.chefColor < 0 || data.chefColor >= Balance.ChefDyes.Length || !data.OwnsChefColor(data.chefColor))
                    data.chefColor = 0;
                data.NormalizeCollections();
                return data;
            }
            catch (Exception error) { Debug.LogWarning("[Save] unreadable: " + error.Message); return null; }
        }

        private void NormalizeCollections()
        {
            unlocked ??= new List<string>();
            regionsDone ??= new List<string>();
            chestsClaimed ??= new List<string>();
            villages ??= new List<VillageVisit>();
            villages.RemoveAll(visit => visit == null || string.IsNullOrEmpty(visit.id));
            foreach (var visit in villages)
            {
                visit.unlocked ??= new List<string>();
                NormalizePairs(ref visit.partialIds, ref visit.partialPaid);
            }
            NormalizePairs(ref partialIds, ref partialPaid);
            NormalizePairs(ref levelIds, ref levelVals);
        }

        private static void NormalizePairs(ref List<string> keys, ref List<int> values)
        {
            keys ??= new List<string>();
            values ??= new List<int>();
            int count = Math.Min(keys.Count, values.Count);
            keys.RemoveRange(count, keys.Count - count);
            values.RemoveRange(count, values.Count - count);
        }

        [NonSerialized] private bool recoveredBackup;

        public SaveData Copy()
        {
            var copy = FromJson(ToJson());
            copy.recoveredBackup = recoveredBackup;
            return copy;
        }

        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        public static SaveData Load() => Load(FilePath);

        public static SaveData Load(string path)
        {
            var primary = Read(path);
            if (primary != null) return primary;

            var backup = Read(path + ".bak");
            if (backup == null) return new SaveData();
            backup.recoveredBackup = true;
            return backup;
        }

        private static SaveData Read(string path)
        {
            try { return File.Exists(path) ? Parse(File.ReadAllText(path)) : null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        public void Write(long nowUtcTicks, bool keepPrevious = true) => Write(FilePath, nowUtcTicks, keepPrevious);

        public void Write(string path, long nowUtcTicks, bool keepPrevious = true)
        {
            long previousCheckpoint = lastSavedUtcTicks;
            lastSavedUtcTicks = Math.Max(lastSavedUtcTicks, nowUtcTicks);
            string tmp = path + ".tmp";
            string backup = path + ".bak";
            try
            {
                File.WriteAllText(tmp, ToJson());
                if (!keepPrevious) File.Delete(backup);
                if (File.Exists(path))
                    File.Replace(tmp, path, keepPrevious && !recoveredBackup ? backup : null);
                else File.Move(tmp, path);
                recoveredBackup = false;
            }
            catch
            {
                lastSavedUtcTicks = previousCheckpoint;
                throw;
            }
        }
    }
}
