using UnityEngine;

namespace DragonKebab
{
    // Authored village and character variations. Stable unlock IDs and weapon tiers travel with the save.
    public sealed class RegionProfile
    {
        private RegionProfile(float marketX, float marketZ, float drinkX, float drinkZ, float[] grillZ,
            int prey, int whelps, int brutes, int queue, int roadSide, float laneOffset, float scale, string dye,
            string chef, string[] locals, float ovenX = 8.2f)
        {
            Counter = At(marketX, marketZ);
            Drink = At(drinkX, drinkZ);
            Grills = new[] { At(0.4f, grillZ[0]), At(4.3f, grillZ[1]), At(ovenX, grillZ[2]) };
            Prey = prey; Whelps = whelps; Brutes = brutes; Queue = queue;
            RoadSide = roadSide; LaneOffset = laneOffset;
            BeastScale = scale; Dye = dye;
            Chef = "character-" + chef;
            Locals = locals;
        }

        public readonly Vector3 Counter, Drink;
        public readonly Vector3[] Grills;
        public readonly int Prey, Whelps, Brutes, Queue, RoadSide;
        public readonly float LaneOffset, BeastScale;
        public readonly string Dye, Chef;
        private readonly string[] Locals;

        private static readonly RegionProfile Forest = new RegionProfile(-4.5f, -6.2f, -1.2f, -6.6f,
            new[] { -2.4f, -2.4f, -2.4f }, Balance.ForestLizards, Balance.ForestWhelps, 3, Balance.MaxQueue, 1, 0f, 1f, "#A44939",
            "male-b", new[] { "female-a", "male-a", "female-b", "male-d" }, Balance.OrchardOvenX);
        private static readonly RegionProfile Ice = new RegionProfile(-5.9f, -5.5f, -0.4f, -6.8f,
            new[] { -1.8f, -3.6f, -2.8f }, 5, 2, 2, 5, 1, -1f, 1.15f, "#678DB4",
            "female-e", new[] { "female-e", "male-f", "female-c", "male-e" });
        private static readonly RegionProfile Fire = new RegionProfile(-4.3f, -5.3f, -1.2f, -7.2f,
            new[] { -3.1f, -1.35f, -3.1f }, 8, 3, 2, 5, -1, -1.2f, 1.12f, "#B34F3B",
            "male-d", new[] { "male-d", "female-d", "male-c", "female-a" });
        private static readonly RegionProfile Desert = new RegionProfile(-5.9f, -4.7f, -0.9f, -7.8f,
            new[] { -2.2f, -3.8f, -0.8f }, 7, 1, 2, 7, 1, 0.8f, 0.9f, "#BD853A",
            "female-f", new[] { "male-f", "female-f", "male-e", "female-b" }, Balance.OrchardOvenX);
        private static readonly RegionProfile Peak = new RegionProfile(-3.9f, -6.6f, -1.0f, -8.7f,
            new[] { -3.1f, -2f, -3.6f }, 4, 4, 4, 5, -1, -0.45f, 1.27f, "#785FAA",
            "male-e", new[] { "male-e", "female-c", "male-d", "female-e" });

        public static RegionProfile Current => Game.I != null && Game.I.Save != null ? For(Regions.Playing.Theme) : Forest;

        public static RegionProfile For(RegionTheme theme) => theme switch
        {
            RegionTheme.Ice => Ice,
            RegionTheme.Fire => Fire,
            RegionTheme.Desert => Desert,
            RegionTheme.Peak => Peak,
            _ => Forest
        };

        private static Vector3 At(float x, float z) => new Vector3(x, 0f, z);

        public Vector3 Road(float x, float y, float z) => new Vector3(x * RoadSide, y, z + LaneOffset);

        public string Local(int slot) => "character-" + Locals[slot % Locals.Length];

        public static RegionTheme Theme => Game.I != null && Game.I.Save != null ? Regions.Playing.Theme : RegionTheme.Forest;
    }
}
