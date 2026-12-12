using System.Collections.Generic;

namespace DragonKebab
{
    public enum RegionTheme { Forest, Fire, Ice, Desert, Peak }

    // The region route on the world map. Regions are played in order; a chest waits between two regions.
    public static class Regions
    {
        public sealed class Def
        {
            public string Id;
            public RegionTheme Theme;
            public bool Playable;      // false: shown on the map as "coming soon"
        }

        public static readonly Def[] All =
        {
            new Def { Id = "forest", Theme = RegionTheme.Forest, Playable = true },
            new Def { Id = "ice", Theme = RegionTheme.Ice, Playable = true },
            new Def { Id = "fire", Theme = RegionTheme.Fire, Playable = true },
            new Def { Id = "desert", Theme = RegionTheme.Desert, Playable = true },
            new Def { Id = "peak", Theme = RegionTheme.Peak, Playable = true },
        };

        public enum State { Done, Current, Next, Locked }

        private static SaveData Save => Game.I.Save;

        public static bool IsDone(string id) => Save.regionsDone.Contains(id);

        // Called by the region-finish flow once the final wave is beaten.
        public static void Complete(string id)
        {
            if (Save.FinishRegion(id)) Game.I.SaveNow();
        }

        // Index of the region the player is on: the first one not finished.
        public static int CurrentIndex
        {
            get
            {
                for (int i = 0; i < All.Length; i++) if (!IsDone(All[i].Id)) return i;
                return All.Length - 1;
            }
        }

        public static State StateOf(int i)
        {
            if (IsDone(All[i].Id)) return State.Done;
            int c = CurrentIndex;
            if (i == c) return State.Current;
            return i == c + 1 ? State.Next : State.Locked;
        }

        // The region whose village is being played (saved; empty means the first one).
        public static int PlayingIndex
        {
            get
            {
                string id = Save.region;
                for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i;
                return 0;
            }
        }

        public static Def Playing => All[PlayingIndex];

        public static bool AtFrontier => PlayingIndex == All.Length - 1 || IsDone(All[All.Length - 2].Id);

        // Where the chef marker stands: the village being played.
        public static int MarkerIndex => PlayingIndex;

        // The next region can be travelled to once the one before it is finished.
        public static bool CanTravel(int i) => i != PlayingIndex && All[i].Playable && !IsDone(All[i].Id) && i == CurrentIndex;

        public static string ChestId(int afterRegion) => "chest" + afterRegion;
        public static int ChestReward(int afterRegion) => Balance.MapChestRewards[System.Math.Min(afterRegion, Balance.MapChestRewards.Length - 1)];
        public static bool ChestReady(int afterRegion) => IsDone(All[afterRegion].Id) && !Save.chestsClaimed.Contains(ChestId(afterRegion));
        public static bool ChestClaimed(int afterRegion) => Save.chestsClaimed.Contains(ChestId(afterRegion));

        public static bool ClaimChest(int afterRegion)
        {
            if (!ChestReady(afterRegion)) return false;
            Save.chestsClaimed.Add(ChestId(afterRegion));
            Game.I.Economy.Add(ChestReward(afterRegion));
            Game.I.SaveNow();
            return true;
        }

        // Unlock progress of the region being played (village unlock pads).
        public static (int done, int total) Progress()
        {
            var u = Game.I.Unlocks;
            if (u == null) return (0, 0);
            int done = 0;
            foreach (var d in u.Defs) if (u.IsUnlocked(d.Id)) done++;
            return (done, u.Defs.Count);
        }

        public static bool AnyChestReady()
        {
            for (int i = 0; i < All.Length - 1; i++) if (ChestReady(i)) return true;
            return false;
        }

        public static readonly List<string> NameKeys = new List<string> { "r.forest", "r.ice", "r.fire", "r.desert", "r.peak" };
    }
}
