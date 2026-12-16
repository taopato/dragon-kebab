using UnityEngine;

namespace DragonKebab
{
    // Authored village and character variations. Stable unlock IDs and weapon tiers travel with the save.
    public sealed class RegionProfile
    {
        private RegionProfile(RegionTheme theme, string dye, string chef, string[] locals, params string[] earlyUnlocks)
        {
            var tuning = Balance.RegionTuning[(int)theme];
            var layout = Balance.RegionLayouts[(int)theme];
            var kitchen = Balance.RegionKitchens[(int)theme];
            Counter = At(layout.Counter);
            Drink = At(layout.Drink);
            Grills = new[] { At(layout.Grill1), At(layout.Grill2), At(layout.Grill3) };
            GrillTurns = new[] { kitchen.FirstTurn, kitchen.SecondTurn, kitchen.ThirdTurn };
            BakerySide = kitchen.BakerySide;
            Depot = At(layout.Depot);
            Tent = At(layout.Tent);
            Barracks = At(layout.Barracks);
            Feature = At(layout.Feature);
            Trash = theme == RegionTheme.Peak ? new Vector3(7.8f, 0f, -12.2f)
                : tuning.RoadSide == 1 ? new Vector3(-9.3f, 0f, -12.2f) : new Vector3(8.0f, 0f, -12.2f);
            Prey = tuning.Prey;
            Whelps = tuning.Whelps;
            Brutes = tuning.Brutes;
            Queue = tuning.Queue;
            RoadSide = tuning.RoadSide;
            LaneOffset = tuning.LaneOffset;
            BeastScale = tuning.BeastScale;
            Dye = dye;
            Chef = "character-" + chef;
            Locals = locals;
            EarlyUnlocks = earlyUnlocks;
        }

        public readonly Vector3 Counter, Drink, Depot, Tent, Barracks, Feature, Trash;
        public readonly Vector3[] Grills;
        private readonly int[] GrillTurns;
        public readonly int Prey, Whelps, Brutes, Queue, RoadSide, BakerySide;
        public readonly float LaneOffset, BeastScale;
        public readonly string Dye, Chef;
        private readonly string[] Locals;
        public readonly string[] EarlyUnlocks;

        private static readonly RegionProfile Forest = new RegionProfile(RegionTheme.Forest, "#A44939",
            "male-b", new[] { "female-a", "male-a", "female-b", "male-d" });
        private static readonly RegionProfile Ice = new RegionProfile(RegionTheme.Ice, "#678DB4",
            "female-e", new[] { "female-e", "male-f", "female-c", "male-e" }, "lumber", "heaters", "smith", "tower1");
        private static readonly RegionProfile Fire = new RegionProfile(RegionTheme.Fire, "#B34F3B",
            "male-d", new[] { "male-d", "female-d", "male-c", "female-a" }, "smith", "well", "tower1");
        private static readonly RegionProfile Desert = new RegionProfile(RegionTheme.Desert, "#BD853A",
            "female-f", new[] { "male-f", "female-f", "male-e", "female-b" }, "ayran", "spring", "shades", "cook");
        private static readonly RegionProfile Peak = new RegionProfile(RegionTheme.Peak, "#785FAA",
            "male-e", new[] { "male-e", "female-c", "male-d", "female-e" }, "ballista", "tower1", "wall");

        public static RegionProfile Current => Game.I != null && Game.I.Save != null ? For(Regions.Playing.Theme) : Forest;

        public static RegionProfile For(RegionTheme theme) => theme switch
        {
            RegionTheme.Ice => Ice,
            RegionTheme.Fire => Fire,
            RegionTheme.Desert => Desert,
            RegionTheme.Peak => Peak,
            _ => Forest
        };

        private static Vector3 At(Vector2 p) => new Vector3(p.x, 0f, p.y);

        public Vector3 Road(float x, float y, float z) => new Vector3(x * RoadSide, y, z + LaneOffset);

        public Quaternion GrillRotation(int index) => Quaternion.Euler(0f, GrillTurns[index] * 90f, 0f);

        public string Local(int slot) => "character-" + Locals[slot % Locals.Length];

        public static RegionTheme Theme => Game.I != null && Game.I.Save != null ? Regions.Playing.Theme : RegionTheme.Forest;
    }
}
