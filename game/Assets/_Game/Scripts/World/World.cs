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

        public static float CourtyardLimit(float z)
            => (RegionProfile.Theme == RegionTheme.Forest || RegionProfile.Theme == RegionTheme.Desert)
                && Game.I != null && Game.I.Save != null && Game.I.Save.IsUnlocked("grill3")
                && z >= Balance.OrchardCourtSouth && z <= Balance.OrchardCourtNorth
                ? Balance.OrchardCourtEdge : MaxX;

        public static readonly Vector3 PlayerStart = new Vector3(0, 0, -1f);
        public static Vector3 CounterPos => RegionProfile.Current.Counter;
        public static Vector3[] GrillPos => RegionProfile.Current.Grills;
        public static readonly Vector3 BarracksPos = new Vector3(-7.4f, 0, 1.6f);
        public static readonly Vector3[] TowerPos = { new Vector3(-7.2f, 0, WallZ), new Vector3(7.2f, 0, WallZ) };
        public static readonly Vector3 GatePos = new Vector3(0, 0, WallZ);

        public static Vector3 RandomForestPoint() => new Vector3(Random.Range(-9f, 9f), 0, Random.Range(ForestMinZ + 1f, ForestMaxZ));
        public static Vector3 WaveEntry(int index)
        {
            if (RegionProfile.Theme == RegionTheme.Peak && index % 3 != 0)
                return new Vector3(index % 3 == 1 ? -10f : 10f, 0f, WallZ - 1.3f);
            return new Vector3(Random.Range(-8f, 8f), 0f, ForestMaxZ + 1f);
        }

        public static Vector3 RandomDeepPoint() => new Vector3(Random.Range(-8.5f, 8.5f), 0, Random.Range(DeepMinZ + 1f, DeepMaxZ - 1f));
        public static readonly Vector3 TentPos = new Vector3(-8.4f, 0, -2.6f);
        public static readonly Vector3 TrashPos = new Vector3(-9.3f, 0, -12.2f);   // far corner, away from every station
        public static Vector3 AyranPos => RegionProfile.Current.Drink;

        // "Derin Orman": clears the tree line north of the forest and lets the player walk to the Earth Dragons.
        public static void OpenDeepForest(bool animate)
        {
            foreach (var g in DeepBlockers)
            {
                if (g == null) continue;
                foreach (var collider in g.GetComponentsInChildren<Collider>()) collider.enabled = false;
                if (animate) { var t = g.transform; Art.Burst(t.position + Vector3.up, Art.Hex("#8BC34A"), 10, 0.4f, 3f, 0.7f, 1f); Tween.ScaleOut(t, 0.4f, () => Object.Destroy(g)); }
                else Object.Destroy(g);
            }
            DeepBlockers.Clear();
            MaxZ = DeepMaxZ;
            CameraFollow.MaxZ = DeepMaxZ - 4f;
        }

        public static void BuildScenery(Transform root)
        {
            VillageArt.Ground(root);

            // Forest: dense trees on the edges, a few clumps inside.
            var rng = new System.Random(7 + Regions.PlayingIndex * 19);
            var theme = Regions.Playing.Theme;
            string[] trees = theme == RegionTheme.Desert
                ? new[] { "tree_palm", "tree_palmBend", "tree_palmTall", "tree_palm", "cactus_tall", "tree_palmTall", "cactus_short" }
                : theme == RegionTheme.Peak
                ? new[] { "tree_pineTallA", "tree_pineTallB", "tree_pineRoundA", "tree_pineSmallA", "tree_pineTallA", "tree_cone", "tree_pineTallB" }
                : new[] { "tree_default", "tree_oak", "tree_detailed", "tree_fat", "tree_pineRoundA", "tree_cone", "tree_pineTallA" };
            for (int i = 0; i < 46; i++)
            {
                bool left = i % 2 == 0;
                float x = (left ? -1f : 1f) * (11.5f + (float)rng.NextDouble() * 6f);
                float z = -14f + (float)rng.NextDouble() * 46f;
                string tree = trees[rng.Next(trees.Length)];
                float size = 3.2f + (float)rng.NextDouble() * 2f;
                float yaw = (float)rng.NextDouble() * 360f;
                bool expansionSite = (theme == RegionTheme.Forest || theme == RegionTheme.Desert)
                    && x > MaxX && x < Balance.OrchardCourtEdge + 2.1f
                    && z > Balance.OrchardCourtSouth - 1.45f && z < Balance.OrchardCourtNorth + 1.45f;
                if (!expansionSite) Art.Model("Kenney/Nature/" + tree, root, new Vector3(x, 0, z), size, yaw);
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
            // Deep forest trees and rocks.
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
            VillageArt.CourtyardProps(root);
            Art.Model("Kenney/Town/lantern", root, new Vector3(-1.8f, 0, -9.5f), 2.0f);
            Art.Model("Kenney/Town/lantern", root, new Vector3(-7.3f, 0, -9.5f), 2.0f);
            Art.Model("Kenney/Town/lantern", root, new Vector3(2.2f, 0, 4.5f), 2.0f);
            Art.Model("Kenney/Town/lantern", root, new Vector3(-2.2f, 0, 4.5f), 2.0f);
            bool bakeryRegion = theme == RegionTheme.Forest || theme == RegionTheme.Desert;
            var cartPosition = bakeryRegion ? new Vector3(13.9f, 0, -11f) : new Vector3(11.4f, 0, -5.4f);
            Art.Model("Kenney/Town/cart", root, cartPosition, 1.4f, -30f);
            Art.Model("Kenney/Nature/log_stack", root, new Vector3(9.5f, 0, 1.5f), 0.9f, 90f);
            Art.Model("Kenney/Town/fountainRound", root, new Vector3(9.4f, 0, -8.3f), 1.2f, 0f, true).transform.localScale = Vector3.one * 1.4f;
            Art.Model("Kenney/Nature/plant_bushLarge", root, new Vector3(bakeryRegion ? 15.1f : 10.6f, 0, -6f), 1.0f);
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
                VillageNavigation.Block(seg.transform.parent, Balance.WallFootprint.x, Balance.WallFootprint.y, seg.transform.localPosition);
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
            for (int i = 0; i < RegionProfile.Current.Prey; i++)
                Dragon.Spawn(DragonKind.Lizard, i == 0 && Regions.PlayingIndex == 0 ? Balance.StarterPrey : World.RandomForestPoint(), false);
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
            if (lizards < RegionProfile.Current.Prey) Dragon.Spawn(DragonKind.Lizard, p, false);
            else if (whelps < Whelps) Dragon.Spawn(DragonKind.Whelp, p, false);
        }
    }

    public enum RaidPattern { Swarm, Armored, Flying }

    // Periodic dragon raids once the first tower stands.
    public sealed class WaveManager : MonoBehaviour
    {
        public bool Enabled;
        public float Countdown = Balance.WaveFirstDelay;
        public int Alive;
        public bool Active => Alive > 0 || spawning > 0;
        public int Number => Game.I.Save.wave + 1;
        private int spawning;
        private int plannedWave = -1;
        private DragonKind[] plan;
        private GameObject lootChest;
        private bool kingBattle, kingQueued, calledWhelps;
        private float nextBreath;
        public bool KingBattle => kingBattle;
        public Dragon Boss { get; private set; }
        public bool Previewing => Enabled && !Active && Countdown <= Balance.RaidPreviewSeconds;
        public RaidPattern NextPattern => Balance.RaidType(Game.I.Save.wave, Regions.PlayingIndex);
        public int PreviewCount => Plan().Length;
        public bool LootReady => Game.I.Save.pendingRaidCoins > 0;
        public Vector3 LootPosition => World.GatePos + Balance.RaidChestOffset;

        private DragonKind[] Plan()
        {
            int wave = Game.I.Save.wave;
            if (wave != plannedWave)
            {
                plannedWave = wave;
                plan = Balance.RaidPlan(wave, Regions.PlayingIndex);
            }
            return plan;
        }

        public void Enable(bool first)
        {
            if (Enabled) return;
            Enabled = true;
            Countdown = first ? Balance.WaveFirstDelay : Balance.WaveInterval * Peak.WaveTime;
        }

        private void Update()
        {
            if (LootReady)
            {
                if (lootChest == null) BuildLoot();
                if (!Game.I.Player.Fainted && (Game.I.Player.transform.position - LootPosition).sqrMagnitude
                    <= Balance.RaidLootReach * Balance.RaidLootReach) ClaimLoot();
            }
            if (kingBattle) UpdateKing();
            if (!Enabled || Active) return;
            Countdown -= Time.deltaTime;
            if (Countdown > 0f) return;
            StartWave();
        }

        public void StartWave()
        {
            if (Active) return;
            var planned = Plan();
            RaidPattern pattern = NextPattern;
            Game.I.Gate.SetClosed(true);
            Game.I.Hud.Banner(Loc.T(Balance.BossWave(Game.I.Save.wave) ? "wave.boss" : "raid." + pattern), Art.Hex("#FF7043"));
            Sfx.Play(Sfx.Roar, 0.7f, 0.8f);
            if (Debug.isDebugBuild) Debug.Log($"[Dev] raid {Number} pattern={pattern} count={planned.Length}");
            for (int i = 0; i < planned.Length; i++)
            {
                DragonKind kind = planned[i];
                Vector3 entry = World.WaveEntry(i);
                spawning++;
                Tween.Delay(i * 0.8f, () =>
                {
                    spawning--;
                    var dragon = Dragon.Spawn(kind, entry, true);
                    Alive++;
                    if (kind == DragonKind.Elder) Boss = dragon;
                    else if (kind == DragonKind.Brute) dragon.SetRaidSpeed(Balance.RaidBruteSpeed);
                    else if (pattern == RaidPattern.Swarm) dragon.SetRaidSpeed(Balance.RaidSwarmSpeed);
                    dragon.Died += _ => OnDragonDied();
                });
            }
        }

        private void BuildLoot()
        {
            lootChest = Art.Empty("Raid loot", transform, LootPosition);
            var chest = lootChest.transform;
            Color wood = Art.Hex("#9A5B2E"), gold = Art.Hex("#F2B632");
            Art.Prim(PrimitiveType.Cube, chest, new Vector3(0f, 0.24f, 0f), new Vector3(1.22f, 0.48f, 0.76f), wood);
            Art.Prim(PrimitiveType.Cylinder, chest, new Vector3(0f, 0.45f, 0f), new Vector3(0.76f, 0.61f, 0.76f),
                wood, new Vector3(0f, 0f, 90f));
            foreach (float x in new[] { -0.43f, 0.43f })
                Art.Prim(PrimitiveType.Cube, chest, new Vector3(x, 0.29f, -0.38f), new Vector3(0.13f, 0.51f, 0.06f), gold);
            Art.Prim(PrimitiveType.Cube, chest, new Vector3(0f, 0.37f, -0.40f), new Vector3(0.18f, 0.16f, 0.09f), gold);
            Art.Decal(chest, Vector3.zero, 2.15f, Sprites.Ring, gold);
            var label = Ui.WorldCanvas(chest, Vector3.up * 1.04f, new Vector2(200f, 55f), 0.009f);
            label.gameObject.AddComponent<Billboard>();
            Ui.Outline(Ui.Label(label.transform, Loc.T("raid.chest"), 37, Color.white, Vector2.zero, new Vector2(200f, 55f)),
                Art.Hex("#49321D"), 3f);
            Tween.ScaleIn(chest, Vector3.one, 0.4f);
        }

        private void AddLoot(int coins, int gems)
        {
            var save = Game.I.Save;
            save.pendingRaidCoins = Mathf.Clamp(save.pendingRaidCoins + coins, 0, Balance.RaidLootCoinCap);
            save.pendingRaidGems = Mathf.Clamp(save.pendingRaidGems + gems, 0, Balance.RaidLootGemCap);
        }

        private void ClaimLoot()
        {
            var game = Game.I;
            int coins = game.Save.pendingRaidCoins, gems = game.Save.pendingRaidGems;
            game.Save.pendingRaidCoins = game.Save.pendingRaidGems = 0;
            game.Economy.Add(coins);
            game.Save.AddGems(gems);
            game.SaveNow();
            game.Hud.Toast(gems > 0 ? Loc.F("raid.loot.gems", Ui.Money(coins), gems) : Loc.F("raid.loot", Ui.Money(coins)));
            Art.Burst(LootPosition + Vector3.up * 0.4f, Art.Hex("#FFD54F"), 23, 0.24f, 5f, 0.8f, 1f);
            Sfx.Play(Sfx.Unlock, 0.65f);
            Destroy(lootChest);
            if (Debug.isDebugBuild) Debug.Log($"[Dev] raid loot coins={coins} gems={gems}");
        }

        // Buying the finale during a raid queues it at the gate until the current defense ends.
        public void SummonKing()
        {
            if (kingBattle || kingQueued || Regions.IsDone(Regions.Playing.Id)) return;
            if (Active) { kingQueued = true; return; }
            kingBattle = true;
            kingQueued = false;
            Game.I.Gate.SetClosed(true);
            Game.I.Hud.Banner(Loc.T("king.title"), Art.Hex("#F9A825"));
            Game.I.Cam.GetComponent<CameraFollow>().RevealKing();
            Sfx.Play(Sfx.Roar, 0.95f, 0.65f);
            QueueDragon(DragonKind.Elder, new Vector3(0f, 0f, World.ForestMaxZ - 5f), Balance.KingRevealSeconds, true);
            for (int i = 0; i < 2 + Regions.PlayingIndex; i++)
                QueueDragon(DragonKind.Whelp, World.WaveEntry(i), Balance.KingRevealSeconds + 0.5f + i * 0.8f);
        }

        private void QueueDragon(DragonKind kind, Vector3 entry, float delay, bool king = false)
        {
            spawning++;
            Tween.Delay(delay, () =>
            {
                spawning--;
                var dragon = Dragon.Spawn(kind, entry, true);
                Alive++;
                if (king)
                {
                    Boss = dragon;
                    nextBreath = Time.time + Balance.KingFirstBreath;
                }
                dragon.Died += _ =>
                {
                    if (king)
                    {
                        if (Debug.isDebugBuild) Debug.Log("[Dev] King's combat death");
                        AddLoot(Mathf.RoundToInt(Balance.KingChestCoins * Balance.RegionPrice(Regions.PlayingIndex)),
                            Balance.KingChestGems);
                        Juice.HitStop(0.3f, 0.12f);
                        Game.I.CompleteRegion();
                    }
                    OnDragonDied();
                };
            });
        }

        private void UpdateKing()
        {
            var king = Boss;
            if (king == null || king.Dead) return;
            if (!calledWhelps && king.Hp * 2 <= king.MaxHp)
            {
                calledWhelps = true;
                for (int i = 0; i < Balance.KingWhelpCall; i++)
                {
                    float angle = i * Mathf.PI * 2f / Balance.KingWhelpCall;
                    Vector3 entry = king.transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 2.25f;
                    QueueDragon(DragonKind.Whelp, entry, i * 0.26f);
                }
                Game.I.Hud.Banner(Loc.T("king.call"), Art.Hex("#F9A825"));
                if (Debug.isDebugBuild) Debug.Log("[Dev] king summoned 4 whelps");
            }

            var player = Game.I.Player;
            if (Time.time < nextBreath || player.Fainted) return;
            nextBreath = Time.time + Balance.KingBreathEvery;
            Vector3 center = player.transform.position;
            center.y = 0f;
            var warning = Art.Decal(transform, center, Balance.KingBreathRadius * 2f, Sprites.Ring,
                new Color(1f, 0.16f, 0.06f, 0.92f));
            var glow = Art.Decal(transform, center + Vector3.up * 0.005f,
                Balance.KingBreathRadius * 2f, Sprites.SoftShadow, new Color(1f, 0.18f, 0.07f, 0.47f));
            Sfx.Play(Sfx.Whoosh, 0.6f, 0.7f);
            Tween.Delay(Balance.KingBreathWarning, () =>
            {
                Destroy(warning);
                Destroy(glow);
                if (king == null || king.Dead) return;
                Art.Burst(center + Vector3.up * 0.2f, Art.Hex("#FF6932"), 35, 0.5f, 5f, 0.75f, -0.25f);
                Vector3 delta = player.transform.position - center;
                delta.y = 0f;
                bool hit = !player.Fainted && delta.sqrMagnitude <= Balance.KingBreathRadius * Balance.KingBreathRadius;
                if (hit) player.Hurt(Balance.KingBreathDamage, center);
                if (Debug.isDebugBuild) Debug.Log($"[Dev] king breath hit={hit} t={Time.time:F1}");
            });
        }

        private void OnDragonDied()
        {
            Alive--;
            if (Active) return;
            if (kingBattle)
            {
                kingBattle = false;
                Game.I.Gate.Repair();
                Countdown = Balance.WaveInterval * Peak.WaveTime;
                Game.I.SaveNow();
                return;
            }
            Game.I.Save.wave++;
            int wave = Game.I.Save.wave;
            int prize = Mathf.RoundToInt((Balance.RaidChestBaseCoins + Balance.RaidChestCoinsPerWave * wave)
                * Balance.RegionPrice(Regions.PlayingIndex));
            int gems = wave % 5 == 0 ? Mathf.Clamp(1 + wave / 10, 1, 3) : 0;
            AddLoot(prize, gems);
            Game.I.AwardRegionStars();
            Countdown = Balance.WaveInterval * Peak.WaveTime;
            Game.I.Gate?.Repair();
            Game.I.Hud.Banner(Loc.T("wave.won"), Art.Hex("#66BB6A"));
            Game.I.SaveNow();
            if (kingQueued)
            {
                kingQueued = false;
                SummonKing();
            }
        }
    }
}
