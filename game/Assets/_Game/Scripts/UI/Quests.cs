using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    public enum QuestKind { Unlock, Sell, Hunt, Fast, Upgrade, Wave, Adana, Wood, Douse, Caravan }

    public struct QuestDef
    {
        public QuestKind Kind;
        public int Target;
        public int Reward, GemReward;
        public string UnlockId;   // Unlock quests only
    }

    // Pure quest rules (EditMode tested): after the tutorial the player always has exactly one goal on screen.
    // Even steps point at the next building, odd steps ask for an activity that grows a little each round.
    public static class QuestRules
    {
        public static QuestDef Make(int index, string nextUnlockId, int nextUnlockPrice, bool smith, bool waves, bool adana,
            RegionTheme theme = RegionTheme.Forest, QuestKind? retained = null)
        {
            int round = index / 2;
            if ((!retained.HasValue || retained == QuestKind.Unlock) && index % 2 == 0 && !string.IsNullOrEmpty(nextUnlockId))
                return new QuestDef { Kind = QuestKind.Unlock, Target = 1, UnlockId = nextUnlockId, Reward = UnlockReward(nextUnlockPrice) };

            var pool = new List<QuestKind>();
            if (theme == RegionTheme.Ice) pool.Add(QuestKind.Wood);
            if (theme == RegionTheme.Fire) pool.Add(QuestKind.Douse);
            if (theme == RegionTheme.Desert) pool.Add(QuestKind.Caravan);
            if (theme == RegionTheme.Peak && waves) pool.Add(QuestKind.Wave);
            pool.Add(QuestKind.Sell);
            pool.Add(QuestKind.Hunt);
            pool.Add(QuestKind.Fast);
            if (smith) pool.Add(QuestKind.Upgrade);
            if (waves) pool.Add(QuestKind.Wave);
            if (adana) pool.Add(QuestKind.Adana);
            var kind = retained.HasValue && retained.Value != QuestKind.Unlock
                ? retained.Value : pool[round % pool.Count];
            int target = kind switch
            {
                QuestKind.Sell => 8 + 4 * Mathf.Min(round, 10),
                QuestKind.Hunt => 5 + 2 * Mathf.Min(round, 10),
                QuestKind.Fast => 3 + Mathf.Min(round, 8),
                QuestKind.Adana => 4 + 2 * Mathf.Min(round, 8),
                QuestKind.Wood => Balance.QuestWood,
                QuestKind.Douse => Balance.QuestDouse,
                QuestKind.Caravan => Balance.QuestCaravan,
                _ => 1
            };
            int reward = kind switch
            {
                QuestKind.Sell => target * 3,
                QuestKind.Hunt => target * 4,
                QuestKind.Fast => target * 6,
                QuestKind.Adana => target * 6,
                QuestKind.Upgrade => 25 + 5 * round,
                _ => 40 + 10 * round
            };
            int gems = kind == QuestKind.Wood || kind == QuestKind.Douse || kind == QuestKind.Caravan ? Balance.QuestRegionalGems : 0;
            return new QuestDef { Kind = kind, Target = target, Reward = reward, GemReward = gems };
        }

        // A quarter of the building's price comes back, so following the goals speeds the game up.
        public static int UnlockReward(int price) => Mathf.Max(10, Mathf.RoundToInt(price * 0.25f / 5f) * 5);
    }

    // Tracks the current quest, counts progress from game events and pays the reward when the player taps the bar.
    public sealed class Quests : MonoBehaviour
    {
        public QuestDef Current { get; private set; }
        public bool Done => Current.Kind == QuestKind.Unlock ? Game.I.Unlocks.IsUnlocked(Current.UnlockId) : Progress >= Current.Target;
        public int Progress => Game.I.Save.questProgress;
        public bool Active => Game.I.Tutorial != null && Game.I.Tutorial.IsComplete;

        private int lastSold, lastKills, lastFast, lastWave, lastAdana;
        private bool ready;

        public static Quests Create()
        {
            var q = new GameObject("Quests").AddComponent<Quests>();
            Game.I.Upgrades.Bought += _ => q.Count(QuestKind.Upgrade, 1);
            return q;
        }

        private void Start()
        {
            Snapshot();
            Build(false);
        }

        private void Snapshot()
        {
            var g = Game.I;
            lastSold = g.Counter.Sold;
            lastKills = g.PlayerKills;
            lastFast = g.FastServed;
            lastWave = g.Save.wave;
            lastAdana = g.Counter.AdanaSold;
        }

        // Picks the quest for the saved index; an Unlock quest keeps its building across reloads.
        private void Build(bool fresh)
        {
            var g = Game.I;
            var save = g.Save;
            UnlockDef next = null;
            if (!fresh && !string.IsNullOrEmpty(save.questUnlock))
                foreach (var d in g.Unlocks.Defs) if (d.Id == save.questUnlock) next = d;
            if (next == null)
                foreach (var d in g.Unlocks.VisiblePads()) { next = d; break; }
            Current = QuestRules.Make(save.questIndex, next?.Id, next?.Price ?? 0,
                g.Unlocks.IsUnlocked("smith"), g.Waves.Enabled, g.Unlocks.IsUnlocked("grill3"), Regions.Playing.Theme,
                !fresh && save.questKind >= 0 && save.questKind <= (int)QuestKind.Caravan ? (QuestKind?)save.questKind : null);
            save.questKind = (int)Current.Kind;
            save.questUnlock = Current.Kind == QuestKind.Unlock ? Current.UnlockId : "";
            if (fresh) save.questProgress = 0;
            ready = Done;
        }

        public string Text()
        {
            var c = Current;
            if (c.Kind == QuestKind.Unlock)
            {
                foreach (var d in Game.I.Unlocks.Defs) if (d.Id == c.UnlockId) return Loc.F("q.unlock", d.Title);
                return Loc.F("q.unlock", c.UnlockId);
            }
            string key = "q." + c.Kind.ToString().ToLowerInvariant();
            return Loc.F(key, c.Target);
        }

        public float Fraction => Current.Kind == QuestKind.Unlock ? (Done ? 1f : UnlockFraction()) : Mathf.Clamp01(Progress / (float)Mathf.Max(1, Current.Target));

        private float UnlockFraction()
        {
            foreach (var d in Game.I.Unlocks.Defs)
                if (d.Id == Current.UnlockId && d.Price > 0)
                    return Mathf.Clamp01((Game.I.Save.GetPaid(d.Id) + Mathf.Min(Game.I.Economy.Money, d.Price)) / (float)d.Price) * 0.99f;
            return 0f;
        }

        public string ProgressText => Current.Kind == QuestKind.Unlock || Current.Target <= 1 ? "" : Mathf.Min(Progress, Current.Target) + "/" + Current.Target;

        public void Count(QuestKind kind, int amount)
        {
            if (!Active || amount <= 0 || Current.Kind != kind) return;
            Game.I.Save.questProgress += amount;
        }

        private void Update()
        {
            var g = Game.I;
            // Turn game counters into quest progress. Deltas survive reloads because counters restart with the session.
            Delta(QuestKind.Sell, g.Counter.Sold, ref lastSold);
            Delta(QuestKind.Hunt, g.PlayerKills, ref lastKills);
            Delta(QuestKind.Fast, g.FastServed, ref lastFast);
            Delta(QuestKind.Wave, g.Save.wave, ref lastWave);
            Delta(QuestKind.Adana, g.Counter.AdanaSold, ref lastAdana);
            if (!Active) return;
            // A building quest can go stale if its pad disappeared (old save); skip to the next goal.
            if (Current.Kind == QuestKind.Unlock && string.IsNullOrEmpty(Current.UnlockId)) Advance();
            bool done = Done;
            if (done && !ready)
            {
                ready = true;
                Sfx.Play(Sfx.Unlock, 0.45f, 1.3f);
                Haptics.Light();
            }
        }

        private void Delta(QuestKind kind, int value, ref int last)
        {
            if (value > last) Count(kind, value - last);
            last = value;
        }

        // Pays the reward as flying bills and moves on.
        public bool Claim()
        {
            if (!Active || !Done) return false;
            int reward = Current.Reward * Game.I.IncomeMultiplier;
            Game.I.Economy.Add(reward);
            if (Current.GemReward > 0)
            {
                Game.I.Save.AddGems(Current.GemReward);
                Game.I.Hud.Toast(Loc.F("quest.gems", Current.GemReward));
            }
            Game.I.Hud.Float(Game.I.Player.transform.position + Vector3.up * 2.4f, "+" + Ui.Money(reward), Art.Hex("#C5E1A5"), 1.2f);
            Art.Burst(Game.I.Player.transform.position + Vector3.up * 1.6f, Art.Hex("#FFD54F"), 26, 0.25f, 5f, 0.8f, 1f);
            Sfx.Play(Sfx.Coin, 0.6f, 1.2f);
            if (Debug.isDebugBuild) Debug.Log($"[Dev] quest {Current.Kind} coins={reward} gems={Current.GemReward}");
            Advance();
            return true;
        }

        private void Advance()
        {
            Game.I.Save.questIndex++;
            Build(true);
            Game.I.SaveNow();
        }
    }
}
