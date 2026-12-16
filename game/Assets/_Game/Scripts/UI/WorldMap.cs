using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DragonKebab
{
    // World map: a miniature island diorama with a dashed route from region to region and a chest
    // between each pair. The village is paused while it is open.
    public sealed class WorldMap : MonoBehaviour
    {
        public static WorldMap I;
        public static bool IsOpen => I != null && I.open;

        private static readonly Vector3 Origin = new Vector3(400f, 0f, 0f);
        private const float SandTop = 0.32f, GroundTop = 0.56f, WaterY = 0.04f;
        private const float Pitch = 54f, ViewWidth = 15.5f;

        private static readonly Vector3[] IslandPos =
        {
            new Vector3(0f, 0f, 0f), new Vector3(3.6f, 0f, 13.5f), new Vector3(-3.4f, 0f, 27f), new Vector3(3.4f, 0f, 40.5f), new Vector3(-0.2f, 0f, 54f),
        };
        private static readonly float[] IslandRadius = { 5f, 4.6f, 4.8f, 4.8f, 5.2f };
        private static readonly Vector3[] ChestPos =
        {
            new Vector3(-2.6f, 0f, 7.4f), new Vector3(2.9f, 0f, 20.6f), new Vector3(-2.7f, 0f, 34f), new Vector3(2.4f, 0f, 47.6f),
        };

        private static readonly Color Cream = Art.Hex("#F9E8CA"), Border = Art.Hex("#AD8C5F"), Panel = Art.Hex("#28322C");
        private static readonly Color Gold = Art.Hex("#FFC93C"), Green = Art.Hex("#5BBF5A"), Grey = Art.Hex("#8C9399");

        private bool open, built;
        private Transform root;
        private Camera cam;
        private float focusZ, targetZ;
        private bool fogWas;
        private float timeScaleWas = 1f;

        // Input.
        private bool pressing;
        private Vector2 pressAt, lastPointer;
        private float dragged;

        // UI.
        private Canvas canvas;
        private RectTransform uiRoot, safe, closeButton, card, cardButton;
        private Rect lastSafeArea;
        private int safeWidth, safeHeight;
        private Text cardTitle, cardStatus, cardBody, cardButtonText, toast;
        private readonly Image[] regionStars = new Image[3];
        private RectTransform frontierNotice;
        private Image cardButtonBg, progressFill;
        private RectTransform progressBar;
        private float toastUntil;
        private readonly List<Badge> badges = new List<Badge>();
        private int selected;   // 0..4 regions, 100+i chests

        // World pieces that move.
        private readonly List<(Transform t, float phase)> dots = new List<(Transform, float)>();
        private readonly List<int> dotSegment = new List<int>();
        private readonly List<(Transform t, float phase, float speed)> clouds = new List<(Transform, float, float)>();
        private readonly List<(Transform t, float phase, Vector3 baseScale)> foam = new List<(Transform, float, Vector3)>();
        private readonly List<Transform> chestLids = new List<Transform>();
        private Transform dragon, boat, marker;

        private sealed class Badge
        {
            public int Key;
            public Vector3 World;
            public RectTransform Rect;
            public Image Ring, Fill, Icon;
            public Text Number, Name;
            public RectTransform NamePill;
        }

        public static void Open()
        {
            if (I == null) I = new GameObject("WorldMap").AddComponent<WorldMap>();
            I.Show();
        }

        public static void Close() { if (I != null) I.Hide(); }

        private void Show()
        {
            if (open) return;
            if (!built) Build();
            open = true;
            root.gameObject.SetActive(true);
            canvas.enabled = true;
            cam.enabled = true;
            Game.I.Cam.enabled = false;
            Game.I.Hud.GetComponent<Canvas>().enabled = false;
            fogWas = RenderSettings.fog;
            RenderSettings.fog = false;
            timeScaleWas = Time.timeScale;
            // Dev screenshot runs keep game time running so their timed shots still fire.
            if (!(Debug.isDebugBuild && Game.Dev.Shots.Count > 0)) Time.timeScale = 0f;
            Refresh();
            // A newly opened region is shown first, so the way forward is obvious.
            int focus = Regions.CanTravel(Regions.CurrentIndex) ? Regions.CurrentIndex : Regions.MarkerIndex;
            Select(focus, false);
            focusZ = targetZ = IslandPos[focus].z;
            Sfx.Play(Sfx.Pick, 0.5f, 1.2f);
        }

        private void Hide()
        {
            if (!open) return;
            open = false;
            root.gameObject.SetActive(false);
            canvas.enabled = false;
            cam.enabled = false;
            Game.I.Cam.enabled = true;
            Game.I.Hud.GetComponent<Canvas>().enabled = true;
            RenderSettings.fog = fogWas;
            Time.timeScale = timeScaleWas;
        }

        // ---------------------------------------------------------------- world

        private void Build()
        {
            built = true;
            root = new GameObject("MapWorld").transform;
            root.position = Origin;

            var camGo = new GameObject("MapCamera");
            cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Art.Hex("#1C6FA6");
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 160f;
            cam.cullingMask &= ~(1 << 31);
            cam.enabled = false;
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;

            BuildSea();
            for (int i = 0; i < Regions.All.Length; i++) BuildIsland(i);
            for (int i = 0; i < ChestPos.Length; i++) BuildChest(i);
            BuildRoute();
            BuildLife();
            foreach (var c in root.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>()) { var main = ps.main; main.useUnscaledTime = true; }
            BuildUi();
        }

        private void BuildSea()
        {
            var sea = Art.Prim(PrimitiveType.Plane, root, new Vector3(0f, 0f, 26f), new Vector3(9f, 1f, 13f), Art.Hex("#2B93D1"), default, false);
            sea.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var rng = new System.Random(7);
            // Darker deep-water patches and light sparkles give the flat sea some depth.
            for (int i = 0; i < 18; i++)
            {
                var p = new Vector3(R(rng, -16f, 16f), WaterY - 0.02f, R(rng, -10f, 64f));
                if (NearIsland(p, 1.5f)) continue;
                Art.Decal(root, p, R(rng, 4f, 9f), Sprites.SoftShadow, new Color(0.05f, 0.25f, 0.45f, 0.35f));
            }
            for (int i = 0; i < 40; i++)
            {
                var p = new Vector3(R(rng, -14f, 14f), WaterY + 0.01f, R(rng, -8f, 62f));
                if (NearIsland(p, 1.2f)) continue;
                var d = Art.Decal(root, p, R(rng, 0.25f, 0.55f), Sprites.Circle, new Color(1f, 1f, 1f, 0.55f));
                foam.Add((d.transform, R(rng, 0f, 6.28f), d.transform.localScale));
            }
        }

        private static float R(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        private static bool NearIsland(Vector3 p, float margin)
        {
            for (int i = 0; i < IslandPos.Length; i++)
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(IslandPos[i].x, IslandPos[i].z)) < IslandRadius[i] + margin) return true;
            return false;
        }

        private struct Palette { public Color Sand, Ground, Shallow, Leaf, Rock, Trunk; }

        private static Palette PaletteOf(RegionTheme t)
        {
            switch (t)
            {
                case RegionTheme.Fire: return new Palette { Sand = Art.Hex("#C98A5C"), Ground = Art.Hex("#8E3D2C"), Shallow = Art.Hex("#E07B4F"), Leaf = Art.Hex("#5B3A2E"), Rock = Art.Hex("#5A2A24"), Trunk = Art.Hex("#3A2420") };
                case RegionTheme.Ice: return new Palette { Sand = Art.Hex("#BFD6E8"), Ground = Art.Hex("#E3EEF6"), Shallow = Art.Hex("#A8E3F5"), Leaf = Art.Hex("#E4F1FA"), Rock = Art.Hex("#9CBAD6"), Trunk = Art.Hex("#6D5446") };
                case RegionTheme.Desert: return new Palette { Sand = Art.Hex("#F1CF86"), Ground = Art.Hex("#E7B565"), Shallow = Art.Hex("#7FDCE0"), Leaf = Art.Hex("#5FA34A"), Rock = Art.Hex("#C4733D"), Trunk = Art.Hex("#8A5A33") };
                case RegionTheme.Peak: return new Palette { Sand = Art.Hex("#8C8790"), Ground = Art.Hex("#4D4856"), Shallow = Art.Hex("#5C8FB8"), Leaf = Art.Hex("#3E5A44"), Rock = Art.Hex("#3B3742"), Trunk = Art.Hex("#2E2622") };
                default: return new Palette { Sand = Art.Hex("#F2D69C"), Ground = Art.Hex("#79C25A"), Shallow = Art.Hex("#7FD8EE"), Leaf = Art.Hex("#4FA347"), Rock = Art.Hex("#9A9590"), Trunk = Art.Hex("#7A5134") };
            }
        }

        private void BuildIsland(int index)
        {
            var def = Regions.All[index];
            var pal = PaletteOf(def.Theme);
            var island = Art.Empty("Island_" + def.Id, root, IslandPos[index]).transform;
            float r = IslandRadius[index];
            var rng = new System.Random(100 + index * 31);

            // Organic outline: a big disc and a few overlapping lobes.
            var lobes = new List<(Vector2 c, float r)> { (Vector2.zero, r) };
            for (int k = 0; k < 4; k++)
            {
                float a = k * 1.57f + R(rng, -0.5f, 0.5f);
                float lr = r * R(rng, 0.45f, 0.62f);
                lobes.Add((new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r - lr * 0.55f), lr));
            }
            foreach (var (c, lr) in lobes)
            {
                Art.Prim(PrimitiveType.Cylinder, island, new Vector3(c.x, WaterY - 0.01f, c.y), new Vector3(lr * 2.7f, 0.005f, lr * 2.7f), pal.Shallow, default, false);
                Art.Prim(PrimitiveType.Cylinder, island, new Vector3(c.x, SandTop * 0.5f - 0.1f, c.y), new Vector3(lr * 2f, SandTop * 0.5f + 0.1f, lr * 2f), pal.Sand);
                Art.Prim(PrimitiveType.Cylinder, island, new Vector3(c.x, (SandTop + GroundTop) * 0.5f, c.y), new Vector3(lr * 2f - 1.1f, (GroundTop - SandTop) * 0.5f, lr * 2f - 1.1f), pal.Ground);
            }
            var ring = Art.Decal(island, new Vector3(0f, WaterY + 0.015f, 0f), r * 2.9f, Sprites.Ring, new Color(1f, 1f, 1f, 0.5f));
            foam.Add((ring.transform, index * 1.3f, ring.transform.localScale));

            // Stone landing pad for the node.
            Art.Model("Kenney/Nature/path_stoneCircle", island, new Vector3(0f, GroundTop, 0f), 2.4f, 0f, true);

            switch (def.Theme)
            {
                case RegionTheme.Forest: DecorForest(island, rng, r, pal); break;
                case RegionTheme.Fire: DecorFire(island, rng, r, pal); break;
                case RegionTheme.Ice: DecorIce(island, rng, r, pal); break;
                case RegionTheme.Desert: DecorDesert(island, rng, r, pal); break;
                default: DecorPeak(island, rng, r, pal); break;
            }
        }

        // A free spot on the island top, away from the node pad and the route.
        private static Vector3 Spot(System.Random rng, float r, float minR = 1.9f)
        {
            for (int tries = 0; tries < 20; tries++)
            {
                float a = R(rng, 0f, 6.283f), d = R(rng, minR, r - 1.1f);
                var p = new Vector3(Mathf.Cos(a) * d, GroundTop, Mathf.Sin(a) * d);
                if (p.z < -0.6f && Mathf.Abs(p.x) < 2.4f) continue;   // keep the front of the pad clear for the chef marker
                return p;
            }
            return new Vector3(0f, GroundTop, r * 0.6f);
        }

        private GameObject Put(Transform parent, string model, Vector3 pos, float size, System.Random rng, Palette pal, bool recolor = true)
        {
            var g = Art.Model(model, parent, pos, size * R(rng, 0.85f, 1.15f), R(rng, 0f, 360f));
            if (recolor) Recolor(g, pal);
            return g;
        }

        // Kenney nature materials are named by surface (leafs*, wood*, stone*, dirt*): repaint them per theme.
        private static void Recolor(GameObject g, Palette pal)
        {
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name.ToLowerInvariant();
                    if (n.Contains("leaf") || n.Contains("grass") || n.Contains("cactus")) mats[i] = Art.Lit(pal.Leaf);
                    else if (n.Contains("wood") || n.Contains("bark") || n.Contains("trunk")) mats[i] = Art.Lit(pal.Trunk);
                    else if (n.Contains("stone") || n.Contains("rock") || n.Contains("dirt") || n.Contains("sand")) mats[i] = Art.Lit(pal.Rock);
                }
                r.sharedMaterials = mats;
            }
        }

        private void DecorForest(Transform t, System.Random rng, float r, Palette pal)
        {
            string[] trees = { "tree_oak", "tree_default", "tree_pineRoundA", "tree_detailed", "tree_fat", "tree_pineTallA" };
            for (int i = 0; i < 11; i++) Put(t, "Kenney/Nature/" + trees[i % trees.Length], Spot(rng, r, 2.2f), R(rng, 2.0f, 2.9f), rng, pal, false);
            for (int i = 0; i < 10; i++) Put(t, "Kenney/Nature/" + (i % 3 == 0 ? "plant_bushLarge" : i % 3 == 1 ? "flower_redA" : "mushroom_redGroup"), Spot(rng, r), 0.6f, rng, pal, false);
            Art.Model("Kenney/Town/stallRed", t, new Vector3(-2.3f, GroundTop, 1.0f), 1.7f, 20f);
            Art.Model("Kenney/Nature/tent_smallOpen", t, new Vector3(2.4f, GroundTop, 1.5f), 1.3f, -30f);
            Art.Model("Kenney/Nature/campfire_logs", t, new Vector3(1.4f, GroundTop, -0.6f), 0.35f);
            Art.Particles(t, new Vector3(1.4f, GroundTop + 0.35f, -0.6f), new Color(0.9f, 0.9f, 0.9f, 0.5f), 4f, 0.35f, 0.5f, 2.2f, -0.05f);
        }

        private void DecorFire(Transform t, System.Random rng, float r, Palette pal)
        {
            string[] rocks = { "rock_tallB", "rock_tallC", "rock_tallE", "rock_largeD" };
            for (int i = 0; i < 9; i++) Put(t, "Kenney/Nature/" + rocks[i % rocks.Length], Spot(rng, r, 2.6f), R(rng, 1.2f, 2.3f), rng, pal);
            for (int i = 0; i < 4; i++) Put(t, "Kenney/Nature/tree_simple_dark", Spot(rng, r), 1.9f, rng, pal);
            // Lava pools with rising embers.
            for (int i = 0; i < 2; i++)
            {
                var p = new Vector3(i == 0 ? -2.3f : 2.4f, GroundTop + 0.01f, i == 0 ? 1.4f : -0.4f);
                Art.Prim(PrimitiveType.Cylinder, t, p, new Vector3(1.7f, 0.02f, 1.3f), Color.white, default, false).GetComponent<Renderer>().sharedMaterial = Art.Unlit(Art.Hex("#FF7A1A"));
                Art.Prim(PrimitiveType.Cylinder, t, p + Vector3.up * 0.01f, new Vector3(1f, 0.02f, 0.75f), Color.white, default, false).GetComponent<Renderer>().sharedMaterial = Art.Unlit(Art.Hex("#FFD54F"));
                Art.Particles(t, p + Vector3.up * 0.1f, Art.Hex("#FF8F3A"), 6f, 0.12f, 0.8f, 1.6f, -0.2f);
            }
        }

        private void DecorIce(Transform t, System.Random rng, float r, Palette pal)
        {
            string[] trees = { "tree_pineTallB", "tree_pineSmallA", "tree_cone_dark", "tree_pineRoundA" };
            for (int i = 0; i < 12; i++) Put(t, "Kenney/Nature/" + trees[i % trees.Length], Spot(rng, r, 2.2f), R(rng, 1.9f, 3.0f), rng, pal);
            for (int i = 0; i < 4; i++) Put(t, "Kenney/Nature/rock_largeB", Spot(rng, r), R(rng, 0.6f, 1.1f), rng, pal);
            Art.Particles(t, new Vector3(0f, 4.5f, 0f), new Color(1f, 1f, 1f, 0.85f), 7f, 0.05f, 0.25f, 4f, 0.1f);
        }

        private void DecorDesert(Transform t, System.Random rng, float r, Palette pal)
        {
            string[] plants = { "tree_palmTall", "cactus_tall", "tree_palmBend", "cactus_short", "tree_palm" };
            for (int i = 0; i < 10; i++) Put(t, "Kenney/Nature/" + plants[i % plants.Length], Spot(rng, r, 2.2f), R(rng, 1.5f, 2.8f), rng, pal, false);
            for (int i = 0; i < 4; i++) Put(t, "Kenney/Nature/rock_largeD", Spot(rng, r), R(rng, 0.6f, 1.0f), rng, pal);
            Art.Model("Kenney/Nature/tent_detailedOpen", t, new Vector3(-2.3f, GroundTop, 1.3f), 1.2f, 25f);
            Art.Model("Kenney/Nature/statue_obelisk", t, new Vector3(2.4f, GroundTop, 1.6f), 2.0f);
            Art.Model("Kenney/Nature/pot_large", t, new Vector3(-1.3f, GroundTop, -1.3f), 0.45f);
        }

        private void DecorPeak(Transform t, System.Random rng, float r, Palette pal)
        {
            // A dark mountain behind the pad, with smaller spires around it.
            var m = Art.Model("Kenney/Nature/rock_tallA", t, new Vector3(0.3f, GroundTop, 2.6f), 6.5f, 15f);
            Recolor(m, pal);
            string[] rocks = { "rock_tallC", "rock_tallE", "stone_tallA", "stone_tallC", "rock_tallB" };
            for (int i = 0; i < 9; i++) Put(t, "Kenney/Nature/" + rocks[i % rocks.Length], Spot(rng, r, 2.4f), R(rng, 1.8f, 3.6f), rng, pal);
            Art.Particles(t, new Vector3(0.3f, 6.5f, 2.6f), new Color(0.35f, 0.3f, 0.35f, 0.6f), 3f, 0.7f, 0.4f, 3.5f, -0.04f);
        }

        private void BuildChest(int i)
        {
            var islet = Art.Empty("Chest" + i, root, ChestPos[i]).transform;
            var rock = Art.Model("Kenney/Nature/rock_largeB", islet, Vector3.zero, 0.9f, i * 70f);
            Recolor(rock, PaletteOf(Regions.All[i + 1].Theme));
            Art.Decal(islet, new Vector3(0f, WaterY + 0.015f, 0f), 2.6f, Sprites.Ring, new Color(1f, 1f, 1f, 0.45f));
            var chest = Art.Empty("Box", islet, new Vector3(0f, 0.78f, 0f)).transform;
            chest.localRotation = Quaternion.Euler(0f, -12f, 0f);
            Color wood = Art.Hex("#9A5B2E"), band = Art.Hex("#F2B632");
            Art.Prim(PrimitiveType.Cube, chest, new Vector3(0f, 0.2f, 0f), new Vector3(0.8f, 0.4f, 0.55f), wood);
            Art.Prim(PrimitiveType.Cube, chest, new Vector3(0f, 0.2f, 0f), new Vector3(0.84f, 0.08f, 0.59f), band);
            var lid = Art.Empty("Lid", chest, new Vector3(0f, 0.4f, 0.27f)).transform;
            Art.Prim(PrimitiveType.Cylinder, lid, new Vector3(0f, 0f, -0.27f), new Vector3(0.55f, 0.4f, 0.55f), wood, new Vector3(0f, 0f, 90f));
            Art.Prim(PrimitiveType.Cube, lid, new Vector3(0f, 0.05f, -0.55f), new Vector3(0.14f, 0.18f, 0.06f), band);
            chestLids.Add(lid);
        }

        // Route points in travel order: region, chest, region, chest, ...
        private static List<Vector3> RoutePoints()
        {
            var pts = new List<Vector3>();
            for (int i = 0; i < IslandPos.Length; i++)
            {
                pts.Add(IslandPos[i]);
                if (i < ChestPos.Length) pts.Add(ChestPos[i]);
            }
            return pts;
        }

        private void BuildRoute()
        {
            var pts = RoutePoints();
            for (int s = 0; s < pts.Count - 1; s++)
            {
                Vector3 p0 = pts[Mathf.Max(0, s - 1)], p1 = pts[s], p2 = pts[s + 1], p3 = pts[Mathf.Min(pts.Count - 1, s + 2)];
                // Start outside the node pad / chest rock so dots do not sit under them.
                const int samples = 60;
                var line = new List<Vector3>();
                for (int k = 0; k <= samples; k++) line.Add(CatmullRom(p0, p1, p2, p3, k / (float)samples));
                float travelled = 0f, next = 1.25f, total = 0f;
                for (int k = 1; k < line.Count; k++) total += Vector3.Distance(line[k - 1], line[k]);
                for (int k = 1; k < line.Count; k++)
                {
                    travelled += Vector3.Distance(line[k - 1], line[k]);
                    if (travelled < next || travelled > total - 1.1f) continue;
                    next += 0.7f;
                    var p = line[k];
                    p.y = HeightAt(p) + 0.03f;
                    var dot = Art.Prim(PrimitiveType.Cylinder, root, p, new Vector3(0.3f, 0.015f, 0.3f), Color.white, default, false);
                    dots.Add((dot.transform, travelled * 0.9f));
                    dotSegment.Add(s);
                }
            }
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        private static float HeightAt(Vector3 p)
        {
            for (int i = 0; i < IslandPos.Length; i++)
            {
                float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(IslandPos[i].x, IslandPos[i].z));
                if (d < IslandRadius[i] - 0.7f) return GroundTop;
                if (d < IslandRadius[i]) return SandTop;
            }
            return WaterY;
        }

        private void BuildLife()
        {
            // Chef marker standing by the current pad.
            var rig = Rig.Character(root, "character-male-b", 1.7f, Hat.Chef);
            rig.Puppet.Animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            marker = rig.transform;
            marker.rotation = Quaternion.Euler(0f, 180f, 0f);

            // The golden dragon circling Dragon Peak.
            var holder = Art.Empty("MapDragon", root).transform;
            var puppet = Puppet.Create(holder, "Dragon", 2.4f);
            puppet.Paint(new Dictionary<string, Color>
            {
                { "Main", Art.Hex("#F2B632") }, { "Belly", Art.Hex("#FFF1BD") }, { "Wings", Art.Hex("#B5651D") }, { "Claws", Art.Hex("#5A3A12") }, { "Eyes", Art.Hex("#141414") },
            });
            puppet.Animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            puppet.Loop("Flying");
            dragon = holder;

            boat = Art.Model("Kenney/Nature/canoe", root, new Vector3(-6f, WaterY, 9f), 1.5f, 0f, true).transform;

            var rng = new System.Random(3);
            for (int i = 0; i < 7; i++)
            {
                var c = Art.Empty("Cloud", root, new Vector3(R(rng, -12f, 12f), R(rng, 7f, 9f), R(rng, -4f, 60f))).transform;
                var mat = Art.Transparent(Texture2D.whiteTexture, new Color(1f, 1f, 1f, 0.82f));
                for (int k = 0; k < 4; k++)
                {
                    var puff = Art.Prim(PrimitiveType.Sphere, c, new Vector3(k * 0.9f - 1.3f, (k % 2) * 0.25f, R(rng, -0.3f, 0.3f)), Vector3.one * R(rng, 1.1f, 1.8f), Color.white, default, false);
                    puff.GetComponent<Renderer>().sharedMaterial = mat;
                }
                clouds.Add((c, R(rng, 0f, 30f), R(rng, 0.25f, 0.5f)));
            }
        }

        // ---------------------------------------------------------------- UI

        private void BuildUi()
        {
            var g = new GameObject("MapUI", typeof(RectTransform));
            canvas = g.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            var scaler = g.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0f;
            uiRoot = (RectTransform)g.transform;
            canvas.enabled = false;

            for (int i = 0; i < Regions.All.Length; i++) badges.Add(MakeBadge(i, IslandPos[i] + new Vector3(0f, 3.4f, 0.6f), 132f, true));
            for (int i = 0; i < ChestPos.Length; i++) badges.Add(MakeBadge(100 + i, ChestPos[i] + Vector3.up * 2.1f, 92f, false));

            safe = Ui.Rect("Safe", uiRoot, Vector2.zero, Vector2.zero, Vector2.zero);
            safe.anchorMax = Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            RefreshSafeArea();

            var title = Framed(safe, new Vector2(0f, -80f), new Vector2(640f, 108f), new Vector2(0.5f, 1f), Border, Panel);
            var titleText = Ui.Label(title, Loc.T("map.title"), 52, Gold, Vector2.zero, new Vector2(600f, 96f));
            Ui.Outline(titleText, new Color(0f, 0f, 0f, 0.45f), 3f);
            frontierNotice = Framed(safe, new Vector2(0f, -193f), new Vector2(800f, 80f), new Vector2(0.5f, 1f), Border, Panel);
            Ui.Label(frontierNotice, Loc.T("map.frontier"), 39, Gold, Vector2.zero, new Vector2(760f, 70f));
            frontierNotice.gameObject.SetActive(false);

            closeButton = Framed(safe, new Vector2(-80f, -80f), new Vector2(104f, 104f), new Vector2(1f, 1f), Art.Hex("#7A1E16"), Art.Hex("#D9493A"));
            var x = Ui.Label(closeButton, "X", 58, Color.white, new Vector2(0f, 2f), new Vector2(100f, 100f));
            Ui.Outline(x, new Color(0f, 0f, 0f, 0.4f), 2f);

            card = Framed(safe, new Vector2(0f, 250f), new Vector2(960f, 440f), new Vector2(0.5f, 0f), Border, Panel);
            cardTitle = Ui.Label(card, "", 56, Gold, new Vector2(0f, 162f), new Vector2(900f, 70f));
            cardStatus = Ui.Label(card, "", 35, Cream, new Vector2(0f, 104f), new Vector2(900f, 50f));
            for (int i = 0; i < regionStars.Length; i++)
                regionStars[i] = Ui.Image(card, Sprites.Of(Sprites.Star), Gold, new Vector2(272f + i * 52f, 106f),
                    new Vector2(43f, 43f));
            progressBar = Ui.Image(card, Sprites.RoundRect, Art.Hex("#151B17"), new Vector2(0f, 58f), new Vector2(760f, 30f)).rectTransform;
            progressFill = Ui.Image(progressBar, Sprites.RoundRect, Green, Vector2.zero, new Vector2(756f, 24f));
            progressFill.rectTransform.anchorMin = progressFill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            progressFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            progressFill.rectTransform.anchoredPosition = new Vector2(2f, 0f);
            cardBody = Ui.Label(card, "", 31, Art.Hex("#D8CDB8"), new Vector2(0f, -20f), new Vector2(880f, 110f));
            cardBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            cardButtonBg = Ui.Image(card, Sprites.RoundRect, Green, new Vector2(0f, -150f), new Vector2(440f, 104f));
            cardButton = cardButtonBg.rectTransform;
            cardButtonText = Ui.Label(cardButton, "", 44, Color.white, Vector2.zero, new Vector2(420f, 96f));
            Ui.Outline(cardButtonText, new Color(0f, 0f, 0f, 0.35f), 2f);

            toast = Ui.Label(uiRoot, "", 64, Gold, new Vector2(0f, 260f), new Vector2(950f, 120f));
            Ui.Outline(toast, new Color(0.18f, 0.1f, 0.02f, 0.95f), 4f);
        }

        private static RectTransform Framed(Transform parent, Vector2 pos, Vector2 size, Vector2 anchor, Color border, Color fill)
        {
            var b = Ui.Image(parent, Sprites.RoundRect, border, pos, size, anchor).rectTransform;
            Ui.Image(b, Sprites.RoundRect, fill, Vector2.zero, size - new Vector2(8f, 8f));
            return b;
        }

        private Badge MakeBadge(int key, Vector3 localWorld, float size, bool named)
        {
            var b = new Badge { Key = key, World = Origin + localWorld };
            b.Rect = Ui.Rect("Badge" + key, uiRoot, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            Ui.Image(b.Rect, Sprites.Of(Sprites.Circle), new Color(0f, 0f, 0f, 0.35f), new Vector2(0f, -7f), new Vector2(size, size));
            b.Ring = Ui.Image(b.Rect, Sprites.Of(Sprites.Circle), Gold, Vector2.zero, new Vector2(size, size));
            b.Fill = Ui.Image(b.Rect, Sprites.Of(Sprites.Circle), Panel, Vector2.zero, new Vector2(size * 0.8f, size * 0.8f));
            b.Icon = Ui.Image(b.Rect, Sprites.Of(Sprites.Star), Color.white, Vector2.zero, new Vector2(size * 0.52f, size * 0.52f));
            b.Number = Ui.Label(b.Rect, (key + 1).ToString(Loc.Culture), Mathf.RoundToInt(size * 0.46f), Color.white, new Vector2(0f, 2f), new Vector2(size, size));
            Ui.Outline(b.Number, new Color(0f, 0f, 0f, 0.4f), 2f);
            if (named)
            {
                b.NamePill = Framed(b.Rect, new Vector2(0f, -size * 0.5f - 34f), new Vector2(330f, 62f), new Vector2(0.5f, 0.5f), Border, Panel);
                b.Name = Ui.Label(b.NamePill, Loc.T(Regions.NameKeys[key]), 32, Cream, Vector2.zero, new Vector2(320f, 56f));
            }
            return b;
        }

        // ---------------------------------------------------------------- state

        private void Refresh()
        {
            int markerAt = Regions.MarkerIndex;
            foreach (var b in badges)
            {
                if (b.Key < 100)
                {
                    var st = Regions.StateOf(b.Key);
                    bool playable = Regions.All[b.Key].Playable;
                    bool here = b.Key == markerAt;
                    b.Ring.color = here ? Gold : st == Regions.State.Done ? Green : Grey;
                    b.Fill.color = here ? Art.Hex("#B8741A") : st == Regions.State.Done ? Art.Hex("#2E7D32") : Art.Hex("#4A5157");
                    b.Number.enabled = st != Regions.State.Done && (here || st == Regions.State.Current && playable);
                    b.Icon.enabled = !b.Number.enabled;
                    b.Icon.sprite = Sprites.Of(st == Regions.State.Done ? Sprites.Check : Sprites.Lock);
                    b.Icon.color = st == Regions.State.Done ? Color.white : Art.Hex("#D5D9DC");
                    if (!playable && st != Regions.State.Done && !here) b.Icon.sprite = Sprites.Of(Sprites.Lock);
                }
                else
                {
                    int i = b.Key - 100;
                    bool ready = Regions.ChestReady(i), claimed = Regions.ChestClaimed(i);
                    b.Ring.color = ready ? Gold : claimed ? Green : Grey;
                    b.Fill.color = ready ? Art.Hex("#B8741A") : claimed ? Art.Hex("#2E7D32") : Art.Hex("#4A5157");
                    b.Number.enabled = false;
                    b.Icon.enabled = true;
                    b.Icon.sprite = Sprites.Of(claimed ? Sprites.Check : ready ? Sprites.Star : Sprites.Lock);
                    b.Icon.color = ready ? Art.Hex("#FFE082") : Color.white;
                    chestLids[i].localRotation = Quaternion.Euler(claimed ? 70f : 0f, 0f, 0f);
                }
            }

            // Route colour: gold up to the marker, white beyond.
            int reachedPoint = markerAt * 2;
            for (int k = 0; k < dots.Count; k++)
            {
                bool done = dotSegment[k] < reachedPoint;
                dots[k].t.GetComponent<Renderer>().sharedMaterial = Art.Unlit(done ? Art.Hex("#FFD54F") : Art.Hex("#FFFFFF"));
            }

            var pad = Origin + IslandPos[markerAt] + new Vector3(0.9f, GroundTop, -2.3f);
            marker.position = pad;
        }

        private void Select(int key, bool pan)
        {
            selected = key;
            frontierNotice.gameObject.SetActive(Regions.AtFrontier);
            if (pan) targetZ = key < 100 ? IslandPos[key].z : ChestPos[key - 100].z;
            bool showBar = false;
            bool active = false;
            string button = "", status = "", body = "";
            if (key < 100)
            {
                var def = Regions.All[key];
                var st = Regions.StateOf(key);
                cardTitle.text = Loc.T(Regions.NameKeys[key]);
                body = Loc.T(Regions.NameKeys[key] + ".d");
                if (key == Regions.PlayingIndex && st == Regions.State.Done)
                {
                    status = Loc.T("map.done");
                    button = Loc.T("map.play");
                    active = true;
                }
                else if (st == Regions.State.Done)
                {
                    status = Loc.T("map.done");
                    button = Loc.T("map.revisit");
                    active = true;
                }
                else if (Regions.CanTravel(key))
                {
                    status = Loc.T("map.open");
                    body = body + "\n" + Loc.T("map.goal");
                    button = Loc.T("map.go");
                    active = true;
                }
                else if (key == Regions.MarkerIndex && def.Playable)
                {
                    var (done, total) = Regions.Progress();
                    status = Loc.F("map.progress", done, total);
                    showBar = total > 0;
                    if (showBar) progressFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(24f, 756f * done / Mathf.Max(1, total)), 24f);
                    body = body + "\n" + Loc.T("map.goal");
                    button = Loc.T("map.play");
                    active = true;
                }
                else if (st == Regions.State.Current)
                {
                    status = Loc.T("map.soon.long");
                    button = Loc.T("map.soon");
                }
                else
                {
                    status = Loc.F("map.locked", Loc.T(Regions.NameKeys[key - 1]));
                    button = Loc.T("map.lockedbtn");
                }
            }
            else
            {
                int i = key - 100;
                cardTitle.text = Loc.T("map.chest");
                body = Loc.F("map.chest.d", Ui.Money(Regions.ChestReward(i)));
                if (Regions.ChestClaimed(i)) { status = Loc.T("map.chest.claimed"); button = Loc.T("map.chest.claimed"); }
                else if (Regions.ChestReady(i)) { status = Loc.T("map.chest.ready"); button = Loc.F("map.chest.take", Ui.Money(Regions.ChestReward(i))); active = true; }
                else { status = Loc.F("map.chest.locked", Loc.T(Regions.NameKeys[i])); button = Loc.T("map.lockedbtn"); }
            }
            int starFlags = key < 100 ? Game.I.Save.StarsFor(Regions.All[key].Id) : 0;
            bool showStars = key < 100 && (key == Regions.PlayingIndex || Regions.IsDone(Regions.All[key].Id) || Regions.CanTravel(key));
            for (int i = 0; i < regionStars.Length; i++)
            {
                regionStars[i].enabled = showStars;
                regionStars[i].color = (starFlags & (1 << i)) != 0 ? Gold : Art.Hex("#6C7970");
            }
            if (key == Regions.All.Length - 1 && Regions.AtFrontier)
                body = Loc.T("r.peak.d") + "\n" + Loc.T("map.frontier.body");
            if (showStars && key < 100 && Regions.IsDone(Regions.All[key].Id)) body += "\n" + Loc.T("stars.goal");
            cardStatus.text = status;
            cardBody.text = body;
            cardButtonText.text = button;
            cardButtonBg.color = active ? Green : Art.Hex("#5B6168");
            progressBar.gameObject.SetActive(showBar);
            cardBody.rectTransform.anchoredPosition = new Vector2(0f, showBar ? -22f : 10f);
        }

        internal static bool DebugTravelNext()
        {
            if (!Debug.isDebugBuild || !IsOpen || !Regions.CanTravel(Regions.CurrentIndex)) return false;
            Game.Dev.TravelNextAt = -1f;
            Debug.Log($"[Dev] Map GO {Regions.Playing.Id} → {Regions.All[Regions.CurrentIndex].Id}");
            I.Select(Regions.CurrentIndex, false);
            I.Act();
            return true;
        }

        internal static bool DebugVisitPrevious()
        {
            int previous = Regions.PlayingIndex - 1;
            if (!Debug.isDebugBuild || !IsOpen || previous < 0 || !Regions.IsDone(Regions.All[previous].Id)) return false;
            Game.Dev.RevisitAt = -1f;
            Debug.Log($"[Dev] Map VISIT {Regions.Playing.Id} → {Regions.All[previous].Id}");
            I.Select(previous, false);
            I.Act();
            return true;
        }

        private void Act()
        {
            if (selected < 100)
            {
                var def = Regions.All[selected];
                if (Regions.CanTravel(selected) || (selected != Regions.PlayingIndex && Regions.IsDone(def.Id)))
                {
                    if (!Game.I.Travel(def.Id))
                    {
                        ShowToast(Loc.T("save.retry"));
                        return;
                    }
                    Sfx.Play(Sfx.Unlock, 0.7f, 1f);
                    Hide();
                    return;
                }
                if (selected == Regions.PlayingIndex) { Sfx.Play(Sfx.Pick, 0.5f, 1f); Hide(); }
                return;
            }
            int i = selected - 100;
            if (Regions.ClaimChest(i))
            {
                Sfx.Play(Sfx.Coin, 0.8f, 1f);
                ShowToast(Loc.F("map.chest.got", Ui.Money(Regions.ChestReward(i))));
                Refresh();
                Select(selected, false);
            }
        }

        private void ShowToast(string text)
        {
            toast.text = text;
            toastUntil = Time.unscaledTime + 1.8f;
        }

        // ---------------------------------------------------------------- frame

        private void RefreshSafeArea()
        {
            Rect area = Screen.safeArea;
            int width = Screen.width, height = Screen.height;
            if (area == lastSafeArea && width == safeWidth && height == safeHeight) return;
            if (!Ui.TryApplySafeArea(safe, area, width, height)) return;
            lastSafeArea = area;
            safeWidth = width;
            safeHeight = height;
        }

        private void Update()
        {
            if (!open) return;
            RefreshSafeArea();
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            HandleInput();

            focusZ = Mathf.Lerp(focusZ, targetZ, 1f - Mathf.Exp(-dt * 6f));
            float hfov = Camera.VerticalToHorizontalFieldOfView(cam.fieldOfView, Mathf.Max(0.3f, cam.aspect));
            float dist = ViewWidth * 0.5f / Mathf.Tan(hfov * 0.5f * Mathf.Deg2Rad);
            var rot = Quaternion.Euler(Pitch, 0f, 0f);
            Vector3 focus = Origin + new Vector3(0f, 0f, focusZ - 2.4f);
            cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * dist, rot);

            for (int k = 0; k < dots.Count; k++)
            {
                bool next = dotSegment[k] == Regions.MarkerIndex * 2 || dotSegment[k] == Regions.MarkerIndex * 2 + 1;
                float s = next ? 1f + 0.35f * Mathf.Max(0f, Mathf.Sin(dots[k].phase - t * 4f)) : 1f;
                dots[k].t.localScale = new Vector3(0.3f * s, 0.015f, 0.3f * s);
            }
            foreach (var (f, phase, baseScale) in foam)
                f.localScale = baseScale * (1f + Mathf.Sin(t * 1.3f + phase) * 0.05f);
            foreach (var (c, phase, speed) in clouds)
            {
                var p = c.localPosition;
                p.x = Mathf.Repeat(phase + t * speed, 34f) - 17f;
                c.localPosition = p;
            }
            for (int i = 0; i < chestLids.Count; i++)
                if (Regions.ChestReady(i)) chestLids[i].parent.localPosition = new Vector3(0f, 0.78f + Mathf.Abs(Mathf.Sin(t * 3f + i)) * 0.18f, 0f);

            Vector3 peak = Origin + IslandPos[4] + new Vector3(0.3f, 7.4f, 2.6f);
            float a = t * 0.45f;
            dragon.position = peak + new Vector3(Mathf.Cos(a) * 4.2f, Mathf.Sin(t * 1.3f) * 0.4f, Mathf.Sin(a) * 2.6f);
            dragon.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a) * 4.2f, 0f, Mathf.Cos(a) * 2.6f));
            boat.localPosition = new Vector3(5.2f + Mathf.Sin(t * 0.12f) * 1.2f, WaterY + Mathf.Sin(t * 1.7f) * 0.03f, 5.5f + Mathf.Cos(t * 0.12f) * 1.2f);
            boat.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.4f) * 3f, t * 7f, 0f);

            foreach (var b in badges)
            {
                Vector3 sp = cam.WorldToScreenPoint(b.World);
                bool visible = sp.z > 0f;
                b.Rect.gameObject.SetActive(visible);
                if (!visible) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(uiRoot, sp, null, out Vector2 local);
                bool pulse = (b.Key < 100 && b.Key == Regions.MarkerIndex) || (b.Key >= 100 && Regions.ChestReady(b.Key - 100));
                float bob = pulse ? Mathf.Sin(t * 3f) * 10f : 0f;
                b.Rect.anchoredPosition = local + new Vector2(0f, bob);
                float sel = b.Key == selected ? 1.12f : 1f;
                b.Rect.localScale = Vector3.one * sel * (pulse ? 1f + Mathf.Sin(t * 6f) * 0.03f : 1f);
            }
            if (toast.text.Length > 0 && t > toastUntil) toast.text = "";
        }

        private static bool Pointer(out Vector2 pos)
        {
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed) { pos = touch.primaryTouch.position.ReadValue(); return true; }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed) { pos = mouse.position.ReadValue(); return true; }
            pos = default;
            return false;
        }

        private void HandleInput()
        {
            bool down = Pointer(out Vector2 p);
            if (down && !pressing) { pressing = true; pressAt = lastPointer = p; dragged = 0f; }
            else if (down && pressing)
            {
                Vector2 d = p - lastPointer;
                lastPointer = p;
                dragged += d.magnitude;
                // Drag the sea: moving the finger down shows islands further up the route.
                float unitsPerPixel = 46f / Mathf.Max(1f, Screen.height);
                targetZ = Mathf.Clamp(targetZ - d.y * unitsPerPixel, IslandPos[0].z, IslandPos[IslandPos.Length - 1].z);
                focusZ = targetZ;
            }
            else if (!down && pressing)
            {
                pressing = false;
                if (dragged < Screen.height * 0.015f) Tap(pressAt);
            }
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Hide();
        }

        private bool Inside(RectTransform r, Vector2 screen) => r.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(r, screen, null);

        private void Tap(Vector2 screen)
        {
            if (Inside(closeButton, screen)) { Sfx.Play(Sfx.Pick, 0.5f, 1.3f); Hide(); return; }
            if (Inside(cardButton, screen)) { Act(); return; }
            if (Inside(card, screen)) return;
            Badge best = null;
            float bestD = Screen.height * 0.06f;
            foreach (var b in badges)
            {
                if (!b.Rect.gameObject.activeSelf) continue;
                float d = Vector2.Distance(RectTransformUtility.WorldToScreenPoint(null, b.Rect.position), screen);
                if (d < bestD) { bestD = d; best = b; }
            }
            if (best != null) { Sfx.Play(Sfx.Pick, 0.4f, 1.5f); Select(best.Key, true); }
        }

        // Dev screenshots: centre the view on a region.
        public static void Focus(int region)
        {
            if (!IsOpen) return;
            region = Mathf.Clamp(region, 0, IslandPos.Length - 1);
            I.focusZ = I.targetZ = IslandPos[region].z;
            I.Select(region, false);
        }

        private void OnDestroy() { if (I == this) I = null; }
    }
}
