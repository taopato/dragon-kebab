using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    // Map layout (metres). +z is north (forest), -z south (road and customers).
    public static class World
    {
        public const float MinX = -10.5f, MaxX = 10.5f, MinZ = -13f;
        public static float MaxZ = 28.5f;
        public const float WallZ = 6.5f;
        public const float ForestMinZ = 10f, ForestMaxZ = 27f;
        public const float DeepMinZ = 31f, DeepMaxZ = 42f;
        public static readonly List<GameObject> DeepBlockers = new List<GameObject>();

        public static readonly Vector3 PlayerStart = new Vector3(0, 0, -1f);
        public static readonly Vector3 CounterPos = new Vector3(-4.5f, 0, -6.2f);
        public static readonly Vector3[] GrillPos = { new Vector3(1.2f, 0, -2.4f), new Vector3(4.4f, 0, -2.4f), new Vector3(7.6f, 0, -2.4f) };
        public static readonly Vector3 BarracksPos = new Vector3(-7.4f, 0, 1.6f);
        public static readonly Vector3[] TowerPos = { new Vector3(-7.2f, 0, WallZ), new Vector3(7.2f, 0, WallZ) };
        public static readonly Vector3 GatePos = new Vector3(0, 0, WallZ);

        public static Vector3 RandomForestPoint() => new Vector3(Random.Range(-9f, 9f), 0, Random.Range(ForestMinZ + 1f, ForestMaxZ));
        public static Vector3 RandomDeepPoint() => new Vector3(Random.Range(-8.5f, 8.5f), 0, Random.Range(DeepMinZ + 1f, DeepMaxZ - 1f));
        public static readonly Vector3 TentPos = new Vector3(-8.4f, 0, -2.6f);
        public static readonly Vector3 AyranPos = new Vector3(-1.2f, 0, -6.6f);

        // "Derin Orman": clears the tree line north of the forest and lets the player walk to the Earth Dragons.
        public static void OpenDeepForest(bool animate)
        {
            foreach (var g in DeepBlockers)
            {
                if (g == null) continue;
                if (animate) { var t = g.transform; Art.Burst(t.position + Vector3.up, Art.Hex("#8BC34A"), 10, 0.4f, 3f, 0.7f, 1f); Tween.ScaleOut(t, 0.4f, () => Object.Destroy(g)); }
                else Object.Destroy(g);
            }
            DeepBlockers.Clear();
            MaxZ = DeepMaxZ;
            CameraFollow.MaxZ = DeepMaxZ - 4f;
        }

        public static void BuildScenery(Transform root)
        {
            Color grass = Art.Hex("#8CC56A"), forest = Art.Hex("#6FAE57"), plaza = Art.Hex("#E9D2A6"), road = Art.Hex("#D8BE8C"), stone = Art.Hex("#C9B79C");
            Art.Prim(PrimitiveType.Cube, root, new Vector3(0, -0.5f, 8f), new Vector3(90f, 1f, 90f), grass).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Art.Prim(PrimitiveType.Cube, root, new Vector3(0, -0.49f, 20f), new Vector3(26f, 1f, 28f), forest);
            Art.Prim(PrimitiveType.Cube, root, new Vector3(0, -0.48f, -4f), new Vector3(23f, 1f, 20f), plaza);
            Art.Prim(PrimitiveType.Cube, root, new Vector3(-4.5f, -0.47f, -16f), new Vector3(3.2f, 1f, 16f), road);
            Art.Prim(PrimitiveType.Cube, root, new Vector3(0, -0.47f, 7.6f), new Vector3(3f, 1f, 5f), road);
            // Stone border of the plaza.
            for (float x = -11.5f; x <= 11.5f; x += 1.15f)
            {
                if (Mathf.Abs(x + 4.5f) < 1.8f || Mathf.Abs(x - 0.4f) < 1.8f) continue;
                Art.Prim(PrimitiveType.Cube, root, new Vector3(x, 0.06f, -14.05f), new Vector3(1.05f, 0.18f, 0.35f), stone);
            }

            // Forest: dense trees on the edges, a few clumps inside.
            var rng = new System.Random(7);
            string[] trees = { "tree_default", "tree_oak", "tree_detailed", "tree_fat", "tree_pineRoundA", "tree_cone", "tree_pineTallA" };
            for (int i = 0; i < 46; i++)
            {
                bool left = i % 2 == 0;
                float x = (left ? -1f : 1f) * (11.5f + (float)rng.NextDouble() * 6f);
                float z = -14f + (float)rng.NextDouble() * 46f;
                Art.Model("Kenney/Nature/" + trees[rng.Next(trees.Length)], root, new Vector3(x, 0, z), 3.2f + (float)rng.NextDouble() * 2f, (float)rng.NextDouble() * 360f);
            }
            DeepBlockers.Clear();
            MaxZ = 28.5f;
            CameraFollow.MaxZ = 26f;
            for (int i = 0; i < 24; i++)
            {
                float x = -11f + (float)rng.NextDouble() * 22f;
                float z = 29.3f + (float)rng.NextDouble() * 1.6f;
                DeepBlockers.Add(Art.Model("Kenney/Nature/" + trees[rng.Next(trees.Length)], root, new Vector3(x, 0, z), 3.5f + (float)rng.NextDouble() * 2f, (float)rng.NextDouble() * 360f));
            }
            // Deep forest floor, scattered trees, rocks and the far tree wall.
            Art.Prim(PrimitiveType.Cube, root, new Vector3(0, -0.49f, 37f), new Vector3(26f, 1f, 14f), Art.Hex("#5E9A4C"));
            for (int i = 0; i < 26; i++)
            {
                float x = -14f + (float)rng.NextDouble() * 28f;
                float z = 43f + (float)rng.NextDouble() * 6f;
                Art.Model("Kenney/Nature/" + trees[rng.Next(trees.Length)], root, new Vector3(x, 0, z), 4f + (float)rng.NextDouble() * 2f, (float)rng.NextDouble() * 360f);
            }
            for (int i = 0; i < 18; i++)
            {
                bool left = i % 2 == 0;
                float x = (left ? -1f : 1f) * (11.5f + (float)rng.NextDouble() * 5f);
                float z = 30f + (float)rng.NextDouble() * 13f;
                Art.Model("Kenney/Nature/" + trees[rng.Next(trees.Length)], root, new Vector3(x, 0, z), 3.8f + (float)rng.NextDouble() * 2f, (float)rng.NextDouble() * 360f);
            }
            Vector3[] deep = { new Vector3(-6f, 0, 34f), new Vector3(5.5f, 0, 37.5f), new Vector3(-2.5f, 0, 40f), new Vector3(7.5f, 0, 32.5f) };
            foreach (var c in deep)
            {
                Art.Model("Kenney/Nature/rock_largeA", root, c, 1.4f, (float)rng.NextDouble() * 360f);
                Art.Model("Kenney/Nature/mushroom_redGroup", root, c + new Vector3(1.4f, 0, -0.8f), 0.45f);
                Art.Model("Kenney/Nature/tree_pineTallA", root, c + new Vector3(-1.6f, 0, 0.9f), 4.5f, (float)rng.NextDouble() * 360f);
            }
            Vector3[] clumps = { new Vector3(-6.5f, 0, 14f), new Vector3(6.8f, 0, 18.5f), new Vector3(-3f, 0, 23.5f), new Vector3(4f, 0, 12.2f) };
            foreach (var c in clumps)
            {
                Art.Model("Kenney/Nature/" + trees[rng.Next(trees.Length)], root, c, 3.4f, (float)rng.NextDouble() * 360f);
                Art.Model("Kenney/Nature/plant_bushLarge", root, c + new Vector3(1.1f, 0, -0.6f), 0.9f, (float)rng.NextDouble() * 360f);
                Art.Model("Kenney/Nature/rock_smallC", root, c + new Vector3(-0.9f, 0, -0.8f), 0.5f, (float)rng.NextDouble() * 360f);
            }
            string[] small = { "grass", "grass_large", "flower_redA", "flower_yellowA", "mushroom_red", "mushroom_redGroup", "plant_bush", "rock_smallA" };
            for (int i = 0; i < 60; i++)
            {
                float x = -10.5f + (float)rng.NextDouble() * 21f;
                float z = 8.5f + (float)rng.NextDouble() * 20f;
                string n = small[rng.Next(small.Length)];
                Art.Model("Kenney/Nature/" + n, root, new Vector3(x, 0, z), n.StartsWith("rock") || n.StartsWith("plant") ? 0.45f : 0.3f, (float)rng.NextDouble() * 360f);
            }
            Art.Model("Kenney/Nature/log_stack", root, new Vector3(9.2f, 0, 17f), 0.9f, 20f);
            Art.Model("Kenney/Nature/stump_round", root, new Vector3(-8.8f, 0, 21f), 0.5f);
            Art.Model("Kenney/Nature/campfire_stones", root, new Vector3(-8.6f, 0, 9.5f), 0.4f);
            Art.Model("Kenney/Nature/tent_smallOpen", root, new Vector3(-9.6f, 0, 11f), 1.6f, 120f);

            // Village decoration.
            Art.Model("Kenney/Town/lantern", root, new Vector3(-1.8f, 0, -9.5f), 2.0f);
            Art.Model("Kenney/Town/lantern", root, new Vector3(-7.3f, 0, -9.5f), 2.0f);
            Art.Model("Kenney/Town/lantern", root, new Vector3(2.2f, 0, 4.5f), 2.0f);
            Art.Model("Kenney/Town/lantern", root, new Vector3(-2.2f, 0, 4.5f), 2.0f);
            Art.Model("Kenney/Town/cart", root, new Vector3(9.4f, 0, -3.8f), 1.4f, -30f);
            Art.Model("Kenney/Nature/log_stack", root, new Vector3(9.5f, 0, 1.5f), 0.9f, 90f);
            Art.Model("Kenney/Town/fountainRound", root, new Vector3(7.8f, 0, -6.4f), 1.2f, 0f, true).transform.localScale = Vector3.one * 1.4f;
            Art.Model("Kenney/Nature/plant_bushLarge", root, new Vector3(10.6f, 0, -6f), 1.0f);
            Art.Model("Kenney/Nature/plant_bushLarge", root, new Vector3(-10.6f, 0, -10f), 1.0f);
            Art.Model("Kenney/Nature/flower_redA", root, new Vector3(-9.8f, 0, -5f), 0.35f);
            Art.Model("Kenney/Nature/flower_yellowA", root, new Vector3(10.2f, 0, -2.5f), 0.35f);
        }

        // Low stone walls along WallZ with a gap for the gate; added by the "Sur" unlock.
        public static GameObject BuildWall(Transform root)
        {
            var wall = Art.Empty("Wall", root);
            wall.transform.localScale = new Vector3(1f, 0.7f, 1f);
            for (float x = -12f; x <= 12.01f; x += 2f)
            {
                if (Mathf.Abs(x) < 2.1f) continue;
                if (Mathf.Abs(Mathf.Abs(x) - 7.2f) < 1.2f) continue; // tower slots
                var seg = Art.Model("Kenney/Castle/wall", wall.transform, new Vector3(x, 0, WallZ), 2.05f, 90f, true);
                var box = seg.AddComponent<BoxCollider>();
                box.center = new Vector3(0, 0.75f, 0);
                box.size = new Vector3(2f, 1.5f, 0.8f);
            }
            return wall;
        }
    }

    // Keeps the forest populated with prey.
    public sealed class ForestSpawner : MonoBehaviour
    {
        private float timer;
        public int Whelps;
        public int Brutes;

        private void Start()
        {
            for (int i = 0; i < Balance.ForestLizards; i++) Dragon.Spawn(DragonKind.Lizard, World.RandomForestPoint(), false);
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = 2.5f;
            int lizards = 0, whelps = 0, brutes = 0;
            foreach (var d in Dragon.All)
            {
                if (d.Wave || d.Dead) continue;
                if (d.Kind == DragonKind.Lizard) lizards++;
                else if (d.Kind == DragonKind.Brute) brutes++;
                else whelps++;
            }
            if (brutes < Brutes) { Dragon.Spawn(DragonKind.Brute, World.RandomDeepPoint(), false); return; }
            Vector3 player = Game.I.Player.transform.position;
            Vector3 p = World.RandomForestPoint();
            for (int tries = 0; tries < 5 && (p - player).sqrMagnitude < 36f; tries++) p = World.RandomForestPoint();
            if (lizards < Balance.ForestLizards) Dragon.Spawn(DragonKind.Lizard, p, false);
            else if (whelps < Whelps) Dragon.Spawn(DragonKind.Whelp, p, false);
        }
    }

    // Periodic dragon raids once the first tower stands.
    public sealed class WaveManager : MonoBehaviour
    {
        public bool Enabled;
        public float Countdown = Balance.WaveFirstDelay;
        public int Alive;
        public bool Active => Alive > 0 || spawning > 0;
        public int Number => Game.I.Save.wave + 1;
        private int spawning;

        public void Enable(bool first)
        {
            if (Enabled) return;
            Enabled = true;
            Countdown = first ? Balance.WaveFirstDelay : Balance.WaveInterval;
        }

        private void Update()
        {
            if (!Enabled || Active) return;
            Countdown -= Time.deltaTime;
            if (Countdown > 0f) return;
            StartWave();
        }

        public void StartWave()
        {
            int wave = Game.I.Save.wave;
            int points = Balance.WavePoints(wave);
            bool boss = Balance.BossWave(wave);
            Game.I.Hud.Banner(Loc.T(boss ? "wave.boss" : "wave.coming"), Art.Hex(boss ? "#F9A825" : "#FF7043"));
            if (boss)
            {
                spawning++;
                Tween.Delay(1.5f, () =>
                {
                    spawning--;
                    var e = Dragon.Spawn(DragonKind.Elder, new Vector3(0, 0, World.ForestMaxZ + 1f), true);
                    Alive++;
                    e.Died += _ => OnDragonDied();
                    Juice.Shake(0.4f, 0.6f);
                });
            }
            Sfx.Play(Sfx.Roar, 0.7f, 0.8f);
            float delay = 0f;
            while (points > 0)
            {
                DragonKind kind = wave >= 3 && points >= 3 && Random.value < 0.35f ? DragonKind.FireDrake : DragonKind.Whelp;
                points -= kind == DragonKind.FireDrake ? 3 : 1;
                spawning++;
                Tween.Delay(delay, () =>
                {
                    spawning--;
                    var d = Dragon.Spawn(kind, new Vector3(Random.Range(-8f, 8f), 0, World.ForestMaxZ + 1f), true);
                    Alive++;
                    d.Died += _ => OnDragonDied();
                });
                delay += 0.9f;
            }
        }

        private void OnDragonDied()
        {
            Alive--;
            if (Active) return;
            Game.I.Save.wave++;
            Countdown = Balance.WaveInterval;
            Game.I.Gate?.Repair();
            Game.I.Hud.Banner(Loc.T("wave.won"), Art.Hex("#66BB6A"));
            Game.I.SaveNow();
        }
    }
}
