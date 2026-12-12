using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    // Frost Pass rule (ANALIZ §4.1): a bonfire warms the village. Inside its circle everything works as usual;
    // outside it the player and the staff walk slower and grills cook at half speed. Logs from the snowy
    // pines keep it burning; the fuller the wood pile, the wider the warm circle (4 m to 9 m).
    public static class Warmth
    {
        public static Bonfire Fire;
        public static readonly List<Vector3> Heaters = new List<Vector3>();
        public static float Chill;   // player only: 0 warm, 1 frozen through

        public static bool Active => Fire != null && Fire.isActiveAndEnabled;

        // Cold only bites inside the village: the forest beyond the wall keeps its own rules.
        public static bool IsWarm(Vector3 p)
        {
            if (!Active || p.z >= World.WallZ) return true;
            Vector3 d = p - Fire.transform.position;
            d.y = 0f;
            float r = Fire.Radius;
            if (d.sqrMagnitude <= r * r) return true;
            foreach (var h in Heaters)
            {
                float dx = p.x - h.x, dz = p.z - h.z;
                if (dx * dx + dz * dz <= Balance.HeaterRadius * Balance.HeaterRadius) return true;
            }
            return false;
        }

        // The player feels the cold everywhere (village, forest, hunting grounds): only the fire and the
        // grill braziers keep him warm.
        public static bool PlayerWarm(Vector3 p)
        {
            if (!Active) return true;
            Vector3 d = p - Fire.transform.position;
            d.y = 0f;
            float r = Fire.Radius;
            if (d.sqrMagnitude <= r * r) return true;
            foreach (var h in Heaters)
            {
                float dx = p.x - h.x, dz = p.z - h.z;
                if (dx * dx + dz * dz <= Balance.HeaterRadius * Balance.HeaterRadius) return true;
            }
            return false;
        }

        public static float WorkerSpeed(Vector3 p) => IsWarm(p) ? 1f : Balance.ColdWorkerSpeed;
        public static float GrillRate(Vector3 p) => IsWarm(p) ? 1f : Balance.ColdGrillRate;
        public static float PlayerSpeed => Active ? Mathf.Lerp(1f, Balance.ColdPlayerSpeed, Chill) : 1f;

        // Where the guide arrow should point when the fire runs low (after the tutorial).
        public static Vector3? Guide(Player player)
        {
            if (!Active || Fire.Pile.Count >= Balance.FireWoodFull / 3 || Lumberjack.All.Count > 0) return null;
            if (player.Back.CountOf(ItemType.Wood) > 0) return Fire.FuelZone.transform.position;
            Pine best = null;
            float bestD = float.MaxValue;
            foreach (var pine in Pine.All)
            {
                if (!pine.Standing || !pine.Reachable) continue;
                float d = (pine.transform.position - player.transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = pine; }
            }
            if (best != null) return best.transform.position;
            LooseItem log = LooseItem.All.Find(l => l.Ready && l.Type == ItemType.Wood);
            return log != null ? log.transform.position : (Vector3?)null;
        }

        // Builds everything the region needs: the fire, the pines, and remembers the grill heaters.
        public static void Build(Transform root)
        {
            Heaters.Clear();
            Chill = 0f;
            Bonfire.Create(root, Balance.BonfirePos);
            for (int i = 0; i < Balance.PinePos.Length; i++)
                Pine.Create(root, Balance.PinePos[i], i * 67f);
            // Choppable pines across the whole hunt: the forest band and both side grounds.
            for (int i = 0; i < Balance.ForestPinePos.Length; i++)
                Pine.Create(root, Balance.ForestPinePos[i], i * 41f);
            foreach (float s in new[] { 1f, -1f })
                for (int i = 0; i < Balance.SidePinePos.Length; i++)
                    Pine.Create(root, Vector3.Scale(Balance.SidePinePos[i], new Vector3(s, 1f, 1f)), i * 53f);
        }

        // A small iron brazier beside each grill: its own warm spot so the grill never freezes.
        public static void AddHeaters(IList<Grill> grills, bool animate)
        {
            foreach (var g in grills)
            {
                Vector3 pos = g.transform.position + Balance.HeaterOffset;
                Heaters.Add(pos);
                var b = Art.Empty("Brazier", g.transform, Balance.HeaterOffset);
                Art.Prim(PrimitiveType.Cylinder, b.transform, new Vector3(0, 0.28f, 0), new Vector3(0.12f, 0.28f, 0.12f), Art.Hex("#3B3330"));
                Art.Prim(PrimitiveType.Cylinder, b.transform, new Vector3(0, 0.6f, 0), new Vector3(0.62f, 0.09f, 0.62f), Art.Hex("#4A403B"));
                Art.Prim(PrimitiveType.Cylinder, b.transform, new Vector3(0, 0.66f, 0), new Vector3(0.5f, 0.03f, 0.5f), Art.Hex("#E2552A"), default, false);
                for (int k = 0; k < 3; k++)
                    Art.Prim(PrimitiveType.Cylinder, b.transform, new Vector3(0, 0.15f, 0), new Vector3(0.05f, 0.18f, 0.05f), Art.Hex("#3B3330"),
                        new Vector3(18f, k * 120f, 0f), false).transform.localPosition = new Vector3(Mathf.Sin(k * 2.094f) * 0.18f, 0.15f, Mathf.Cos(k * 2.094f) * 0.18f);
                Art.Particles(b.transform, new Vector3(0, 0.78f, 0), new Color(1f, 0.55f, 0.15f, 0.9f), 14f, 0.32f, 0.9f, 0.55f, -0.25f);
                var light = new GameObject("Glow").AddComponent<Light>();
                light.transform.SetParent(b.transform, false);
                light.transform.localPosition = new Vector3(0, 1.1f, 0);
                light.type = LightType.Point;
                light.color = Art.Hex("#FF9A3C");
                light.range = 3.2f;
                light.intensity = 1.6f;
                Art.Decal(b.transform, Vector3.zero, Balance.HeaterRadius * 2f, Bonfire.WarmTexture, new Color(1f, 0.6f, 0.25f, 0.28f), Art.DecalAreaOver);
                if (animate) Tween.ScaleIn(b.transform, Vector3.one, 0.45f);
            }
        }
    }

    public sealed class Bonfire : MonoBehaviour
    {
        public ItemStack Pile;
        public Zone FuelZone;
        public float Radius { get; private set; }

        private ParticleSystem flames, core, sparks;
        private Transform flameBody;
        private readonly List<Transform> tongues = new List<Transform>();
        private readonly List<Vector3> tongueSize = new List<Vector3>();
        private readonly List<float> tongueLean = new List<float>();

        // Unit flame tongue (base at 0, tip at y = 1, radius 0.5): a lathe of a teardrop with a pointed top.
        private static Mesh flameMesh;
        private static Mesh FlameMesh
        {
            get
            {
                if (flameMesh != null) return flameMesh;
                const int rings = 14, seg = 14;
                var v = new List<Vector3>();
                var tri = new List<int>();
                for (int i = 0; i <= rings; i++)
                {
                    float t = i / (float)rings;
                    float rad = 0.5f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.55f));
                    for (int j = 0; j < seg; j++)
                    {
                        float a = j * Mathf.PI * 2f / seg;
                        v.Add(new Vector3(Mathf.Cos(a) * rad, t, Mathf.Sin(a) * rad));
                    }
                }
                for (int i = 0; i < rings; i++)
                for (int j = 0; j < seg; j++)
                {
                    int a = i * seg + j, b = i * seg + (j + 1) % seg, c = a + seg, d = b + seg;
                    tri.AddRange(new[] { a, c, b, b, c, d });
                }
                flameMesh = new Mesh { name = "Flame tongue" };
                flameMesh.SetVertices(v);
                flameMesh.SetTriangles(tri, 0);
                flameMesh.RecalculateNormals();
                flameMesh.RecalculateBounds();
                return flameMesh;
            }
        }
        private Light glow;
        private Transform warmDecal, gauge, gaugeFill;
        private Material warmMat;
        private Text gaugeText;
        private Image gaugeFillImage;
        private float burnLeft, warnAt, coldToastAt;
        private int savedWood = -2;
        private bool wasOut;
        private readonly List<Transform> frostIcons = new List<Transform>();

        public bool Burning => burnLeft > 0f || Pile.Count > 0;

        public static Bonfire Create(Transform parent, Vector3 pos)
        {
            var root = Art.Empty("Bonfire", parent, pos);
            var f = root.AddComponent<Bonfire>();
            Warmth.Fire = f;
            var t = root.transform;
            VillageNavigation.Block(t, 1.7f, 1.7f);

            // Warm ground glow first so it sits under everything.
            var decal = Art.Decal(t, Vector3.zero, 2f, WarmTexture, new Color(1f, 0.6f, 0.25f, 0.5f), Art.DecalArea);
            f.warmDecal = decal.transform;
            f.warmMat = decal.GetComponent<MeshRenderer>().sharedMaterial;

            Art.Model("Kenney/Nature/campfire_stones", t, Vector3.zero, 2.3f, 0f, true);
            Art.Model("Kenney/Nature/campfire_logs", t, new Vector3(0, 0.02f, 0), 1.6f, 30f, true);
            // Cartoon flame: layered tongues (red, orange, yellow) that flicker, with particles licking above.
            f.flameBody = Art.Empty("Flame", t, new Vector3(0, 0.2f, 0)).transform;
            (string color, float w, float h, Vector3 at, float lean)[] tongues =
            {
                ("#E8461F", 0.95f, 1.9f, Vector3.zero, 0f), ("#E8461F", 0.5f, 1.05f, new Vector3(-0.42f, 0f, 0.05f), 24f),
                ("#E8461F", 0.45f, 0.95f, new Vector3(0.42f, 0f, 0.1f), -26f),
                ("#FF8A1A", 0.68f, 1.35f, new Vector3(0f, 0f, -0.22f), 0f), ("#FFC93C", 0.4f, 0.85f, new Vector3(0f, 0f, -0.42f), 0f)
            };
            foreach (var l in tongues)
            {
                var tongue = new GameObject("Tongue", typeof(MeshFilter), typeof(MeshRenderer));
                tongue.transform.SetParent(f.flameBody, false);
                tongue.transform.localPosition = l.at;
                tongue.transform.localRotation = Quaternion.Euler(0f, 0f, l.lean);
                tongue.transform.localScale = new Vector3(l.w, l.h, l.w);
                tongue.GetComponent<MeshFilter>().sharedMesh = FlameMesh;
                var mr = tongue.GetComponent<MeshRenderer>();
                mr.sharedMaterial = Art.Unlit(Art.Hex(l.color));
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                f.tongues.Add(tongue.transform);
                f.tongueSize.Add(tongue.transform.localScale);
                f.tongueLean.Add(l.lean);
            }
            f.flames = Art.Particles(t, new Vector3(0, 0.5f, 0), new Color(1f, 0.42f, 0.1f, 0.95f), 40f, 1.25f, 1.7f, 0.85f, -0.4f);
            f.core = Art.Particles(t, new Vector3(0, 0.4f, 0), new Color(1f, 0.85f, 0.35f, 1f), 26f, 0.8f, 1.2f, 0.55f, -0.35f);
            f.sparks = Art.Particles(t, new Vector3(0, 0.8f, 0), new Color(1f, 0.75f, 0.3f, 1f), 6f, 0.09f, 2.6f, 1.1f, -0.15f);
            var shape = f.flames.shape; shape.radius = 0.45f;
            shape = f.sparks.shape; shape.radius = 0.4f;
            f.glow = new GameObject("Firelight").AddComponent<Light>();
            f.glow.transform.SetParent(t, false);
            f.glow.transform.localPosition = new Vector3(0, 1.6f, 0);
            f.glow.type = LightType.Point;
            f.glow.color = Art.Hex("#FF8A30");
            f.glow.shadows = LightShadows.None;

            f.Pile = Art.Empty("Wood pile", t, Balance.WoodPileOffset + new Vector3(0, 0.04f, 0)).AddComponent<ItemStack>();
            f.Pile.AnyType = false;
            f.Pile.Accepts = ItemType.Wood;
            f.Pile.Columns = 1;
            f.Pile.Rows = 3;
            f.Pile.CellX = 0.6f;
            f.Pile.CellZ = 0.27f;
            f.Pile.Capacity = Balance.FireWoodCap;
            f.FuelZone = Zone.Create(ZoneKind.Fuel, t, Balance.FuelZoneOffset, f.Pile, ItemType.Wood, Art.Hex("#FF9E52"), 1.05f);

            var save = Game.I.Save;
            int start = save.fireWood < 0 ? Balance.FireWoodStart : Mathf.Min(save.fireWood, Balance.FireWoodCap);
            for (int i = 0; i < start; i++) f.Pile.Add(ItemFactory.Get(ItemType.Wood, t.position), false);
            f.burnLeft = start > 0 ? Balance.FireBurnSeconds : 0f;
            f.Radius = f.TargetRadius();
            f.BuildGauge();
            if (save.fireWood < 0) Tween.Delay(1.2f, () => Game.I.Hud.Banner(Loc.T("warm.hint"), Art.Hex("#FF8A30")));
            return f;
        }

        private void OnDestroy() { if (Warmth.Fire == this) Warmth.Fire = null; }

        private void BuildGauge()
        {
            var canvas = Ui.WorldCanvas(transform, new Vector3(0, 2.55f, 0), new Vector2(230, 64), 0.0105f);
            gauge = canvas.transform;
            Ui.Image(gauge, Sprites.RoundRect, Art.Hex("#3E2723"), new Vector2(14, 0), new Vector2(190, 40));
            gaugeFillImage = Ui.Image(gauge, Sprites.RoundRect, Art.Hex("#FF8A30"), new Vector2(14, 0), new Vector2(178, 28));
            gaugeFill = gaugeFillImage.transform;
            ((RectTransform)gaugeFill).pivot = new Vector2(0f, 0.5f);
            ((RectTransform)gaugeFill).anchoredPosition = new Vector2(14 - 89, 0);
            Ui.Image(gauge, Sprites.Of(Sprites.FlameIcon), Color.white, new Vector2(-92, 2), new Vector2(64, 64));
            gaugeText = Ui.Label(gauge, "", 26, Color.white, new Vector2(14, 1), new Vector2(178, 40));
            Ui.Outline(gaugeText, new Color(0f, 0f, 0f, 0.6f), 2f);
        }

        private float TargetRadius()
        {
            if (!Burning) return 0f;
            float fuel = Pile.Count + Mathf.Clamp01(burnLeft / Balance.FireBurnSeconds);
            return Mathf.Lerp(Balance.WarmMinRadius, Balance.WarmMaxRadius, Mathf.Clamp01(fuel / Balance.FireWoodFull));
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            // Burn: one log every few seconds, flying from the pile into the flames.
            if (burnLeft > 0f) burnLeft -= dt;
            if (burnLeft <= 0f && Pile.Count > 0)
            {
                Item log = Pile.TakeTop(ItemType.Wood);
                Tween.FlyTo(log.transform, transform, new Vector3(0, 0.3f, 0), 0.35f, 0.9f, () => Tween.Delay(0f, () => ItemFactory.Release(log)));
                burnLeft += Balance.FireBurnSeconds;
                if (burnLeft < 0.5f) burnLeft = Balance.FireBurnSeconds;
            }
            if (burnLeft < 0f) burnLeft = 0f;

            Radius = Mathf.MoveTowards(Radius, TargetRadius(), dt * 1.6f);
            float heat = Radius <= 0.01f ? 0f : Mathf.InverseLerp(0f, Balance.WarmMaxRadius, Radius);
            float s = Mathf.Max(0.01f, Radius * 2f);
            warmDecal.localScale = new Vector3(s, s, 1f);
            warmMat.SetColor("_BaseColor", new Color(1f, 0.6f, 0.25f, 0.5f + Mathf.Sin(Time.time * 3f) * 0.05f));
            var e = flames.emission; e.rateOverTime = Burning ? 14f + 32f * heat : 0f;
            e = core.emission; e.rateOverTime = Burning ? 8f + 20f * heat : 0f;
            e = sparks.emission; e.rateOverTime = Burning ? 2f + 6f * heat : 0f;
            glow.intensity = Burning ? (1.6f + heat * 2.2f) * (0.92f + Mathf.PerlinNoise(Time.time * 4f, 0f) * 0.16f) : 0f;
            glow.range = Radius + 2.5f;

            flameBody.gameObject.SetActive(Burning);
            if (Burning)
            {
                float size = Mathf.Lerp(0.55f, 1.05f, heat);
                for (int i = 0; i < tongues.Count; i++)
                {
                    float n = Mathf.PerlinNoise(Time.time * 5f + i * 3.1f, i) - 0.5f;
                    tongues[i].localRotation = Quaternion.Euler(n * 14f, 0f, tongueLean[i] + (Mathf.PerlinNoise(i, Time.time * 4f) - 0.5f) * 16f);
                    Vector3 b = tongueSize[i];
                    float stretch = 1f + n * 0.3f;
                    tongues[i].localScale = new Vector3(b.x * (1f - n * 0.15f), b.y * stretch, b.z * (1f - n * 0.15f));

                }
                flameBody.localScale = Vector3.one * size;
            }

            UpdateGauge();
            UpdateChill(dt);
            UpdateFrostIcons();
            Warn();

            if (Pile.Count != savedWood)
            {
                savedWood = Pile.Count;
                Game.I.Save.fireWood = savedWood;
            }
        }

        private void UpdateGauge()
        {
            float k = Mathf.Clamp01(Pile.Count / (float)Balance.FireWoodFull);
            gaugeFill.localScale = new Vector3(Mathf.Max(0.02f, k), 1f, 1f);
            bool low = Pile.Count < Balance.FireWoodFull / 3;
            gaugeFillImage.color = low ? Color.Lerp(Art.Hex("#E53935"), Art.Hex("#FF8A30"), Mathf.PingPong(Time.time * 2f, 1f)) : Art.Hex("#FF8A30");
            gaugeText.text = Pile.Count + "/" + Balance.FireWoodCap;
            var cam = Game.I.Cam;
            if (cam != null) gauge.rotation = cam.transform.rotation;
            float pulse = low ? 1f + Mathf.Sin(Time.time * 8f) * 0.06f : 1f;
            gauge.localScale = Vector3.one * 0.0105f * pulse;
        }

        // The player's chill builds up away from the fire and melts quickly next to it.
        private void UpdateChill(float dt)
        {
            var p = Game.I.Player;
            if (p == null || p.Fainted) { Warmth.Chill = 0f; return; }
            bool warm = Warmth.PlayerWarm(p.transform.position);
            Warmth.Chill = Mathf.Clamp01(Warmth.Chill + (warm ? -dt / Balance.ChillFall : dt / Balance.ChillRise));
            if (Warmth.Chill >= 0.99f && Time.time > coldToastAt)
            {
                coldToastAt = Time.time + 12f;
                Game.I.Hud.Toast(Loc.T("warm.cold"), 2f);
            }
        }

        // A bobbing snowflake over every grill that is cooking at half speed.
        private void UpdateFrostIcons()
        {
            var grills = Game.I.Grills;
            while (frostIcons.Count < grills.Count)
            {
                var c = Ui.WorldCanvas(grills[frostIcons.Count].transform, new Vector3(0.75f, 2.9f, 0f), new Vector2(80, 80), 0.011f);
                Ui.Image(c.transform, Sprites.Of(Sprites.SnowflakeIcon), Color.white, Vector2.zero, new Vector2(80, 80));
                frostIcons.Add(c.transform);
            }
            var cam = Game.I.Cam;
            for (int i = 0; i < grills.Count; i++)
            {
                bool cold = grills[i].Active && !Warmth.IsWarm(grills[i].transform.position);
                var icon = frostIcons[i];
                if (icon.gameObject.activeSelf != cold) icon.gameObject.SetActive(cold);
                if (!cold) continue;
                icon.localPosition = new Vector3(0.75f, 2.9f + Mathf.Sin(Time.time * 2.5f + i) * 0.08f, 0f);
                if (cam != null) icon.rotation = cam.transform.rotation;
            }
        }

        private void Warn()
        {
            bool low = Pile.Count < Balance.FireWoodFull / 3;
            bool outNow = !Burning;
            if (outNow && !wasOut) Game.I.Hud.Banner(Loc.T("warm.out"), Art.Hex("#4FA3E0"));
            // Without a lumberjack the guide arrow and hint already point the way; the toast is for a staffed fire.
            else if (low && !outNow && Lumberjack.All.Count > 0 && Time.time > warnAt)
            {
                warnAt = Time.time + 25f;
                Game.I.Hud.Toast(Loc.T("warm.low"), 2.2f);
            }
            if (!low) warnAt = Mathf.Min(warnAt, Time.time + 3f);
            wasOut = outNow;
        }

        // Radial warm glow with a soft brighter rim marking the edge of the warm circle.
        private static Texture2D warmTexture;
        public static Texture2D WarmTexture
        {
            get
            {
                if (warmTexture != null) return warmTexture;
                const int n = 128;
                warmTexture = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "warm" };
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    float fill = Mathf.Clamp01(1f - d) * 0.45f + 0.18f;
                    float rim = Mathf.Exp(-Mathf.Pow((d - 0.965f) / 0.022f, 2f));
                    float a = d > 1f ? 0f : Mathf.Max(fill * Mathf.Clamp01((1f - d) * 25f), rim);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
                warmTexture.SetPixels(px);
                warmTexture.Apply(true);
                return warmTexture;
            }
        }
    }

    // A snowy pine inside the village. Three blows of the axe fell it into logs; it grows back a while later.
    public sealed class Pine : MonoBehaviour
    {
        public static readonly List<Pine> All = new List<Pine>();

        public bool Standing { get; private set; } = true;
        public Lumberjack ClaimedBy;
        // A pine out in a side hunting ground can only be reached once that ground is bought.
        public bool Reachable
        {
            get
            {
                float x = transform.position.x;
                return x > World.SideFence - 0.5f ? World.EastOpen : x < -World.SideFence + 0.5f ? World.WestOpen : true;
            }
        }

        private Transform tree;
        private int hits;
        private float regrowAt, cooldown, wobble, fallT = -1f;
        private Vector3 fallAxis;

        public static Pine Create(Transform parent, Vector3 pos, float yaw)
        {
            var g = Art.Empty("Pine", parent, pos);
            var p = g.AddComponent<Pine>();
            Art.Model("Kenney/Nature/stump_round", g.transform, Vector3.zero, 0.55f, yaw);
            p.tree = Art.Empty("Tree", g.transform).transform;
            Art.Model("Kenney/Nature/tree_pineTallA", p.tree, Vector3.zero, 3.3f, yaw);
            RegionLook.Frost(g);
            VillageNavigation.Block(g.transform, Balance.PineBlock, Balance.PineBlock);
            All.Add(p);
            return p;
        }

        private void OnDestroy() => All.Remove(this);

        // Where a chopper stands: on the village side of the trunk.
        public Vector3 StandPoint
        {
            get
            {
                Vector3 toCenter = Balance.BonfirePos - transform.position;
                toCenter.y = 0f;
                return transform.position + toCenter.normalized * (Balance.PineBlock * 0.5f + 0.75f);
            }
        }

        public bool InReach(Vector3 p)
        {
            Vector3 d = p - transform.position;
            d.y = 0f;
            float r = Balance.PineBlock * 0.5f + Balance.ChopReach;
            return d.sqrMagnitude <= r * r;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            cooldown -= dt;
            if (!Standing)
            {
                if (fallT >= 0f) Fall(dt);
                if (Time.time >= regrowAt) Regrow();
                return;
            }
            if (wobble > 0f)
            {
                wobble = Mathf.Max(0f, wobble - dt * 3.5f);
                tree.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 45f) * wobble * 5f, 0f, Mathf.Cos(Time.time * 38f) * wobble * 4f);
            }
            var player = Game.I.Player;
            if (player == null || player.Fainted || cooldown > 0f || player.Fighter.Current != null || !InReach(player.transform.position)) return;
            cooldown = Balance.ChopInterval;
            Vector3 to = transform.position - player.transform.position;
            to.y = 0f;
            if (!player.Moving && to.sqrMagnitude > 0.01f) player.transform.rotation = Quaternion.LookRotation(to);
            player.Rig.Swing(2.0f);
            player.ShowAxe();
            Tween.Delay(0.1f, () => Hit(player.transform.position, null));
        }

        // One blow. On the last one the tree falls; logs go into `basket` first (the lumberjack), the rest drop.
        public void Hit(Vector3 from, ItemStack basket)
        {
            if (!Standing) return;
            hits++;
            wobble = 1f;
            Vector3 chips = transform.position + Vector3.up * 0.8f;
            Art.Burst(chips, Art.Hex("#C8935A"), 6, 0.12f, 2.4f, 0.5f, 1.2f);
            Art.Burst(transform.position + Vector3.up * 2.4f, Color.white, 10, 0.16f, 1.2f, 0.9f, 0.4f);
            Sfx.PlayAt(transform.position, Sfx.Chop, 0.6f, 0.9f + Random.value * 0.2f);
            if (hits < Balance.PineHits) return;

            Standing = false;
            hits = 0;
            regrowAt = Time.time + Balance.PineRegrow;
            Vector3 away = transform.position - from;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            fallAxis = Vector3.Cross(Vector3.up, away.normalized);
            fallT = 0f;
            int wood = Balance.PineWood;
            while (wood > 0 && basket != null && basket.CanAccept(ItemType.Wood))
            {
                basket.Add(ItemFactory.Get(ItemType.Wood, chips), true, 1.1f);
                wood--;
            }
            if (wood > 0) LooseItem.Drop(ItemType.Wood, Vector3.Lerp(transform.position, from, 0.55f), wood);
            Sfx.PlayAt(transform.position, Sfx.Roar, 0.35f, 1.7f);
            Haptics.Light();
        }

        private void Fall(float dt)
        {
            fallT += dt;
            float k = Mathf.Clamp01(fallT / 0.55f);
            tree.rotation = Quaternion.AngleAxis(k * k * 88f, fallAxis);
            if (k < 1f) return;
            fallT = -1f;
            Art.Burst(transform.position + Vector3.up * 0.3f, Color.white, 18, 0.22f, 2f, 0.8f, 0.3f);
            Tween.ScaleOut(tree, 0.3f, () => { if (tree != null) tree.gameObject.SetActive(false); });
        }

        private void Regrow()
        {
            Standing = true;
            ClaimedBy = null;
            tree.gameObject.SetActive(true);
            tree.localRotation = Quaternion.identity;
            Tween.ScaleIn(tree, Vector3.one, 0.6f);
        }
    }

    // Chops the nearest pine, carries the logs to the bonfire, and keeps the fire fed on his own.
    public sealed class Lumberjack : MonoBehaviour
    {
        public static readonly List<Lumberjack> All = new List<Lumberjack>();

        private Walker walker;
        private ItemStack back;
        private Pine target;
        private LooseItem pickup;
        private float think, act;
        private bool delivering;

        public static void Create(Vector3 start, bool animate)
        {
            var j = Art.Empty("Lumberjack", null, start).AddComponent<Lumberjack>();
            j.walker = j.gameObject.AddComponent<Walker>();
            j.walker.Staff = true;
            j.walker.Rig = Rig.Character(j.transform, "character-male-c", 1.65f, Hat.Cap);
            var axe = Art.Empty("Axe", j.walker.Rig.Hand).transform;
            axe.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var m = Art.Model("Weapons/Axe_Small", axe, Vector3.zero, 0.55f);
            m.transform.localPosition = new Vector3(0, -0.12f, 0);
            Art.SetLayerShadows(m, false);
            j.back = Art.Empty("Back", j.transform, new Vector3(0f, 0.95f, -0.42f)).AddComponent<ItemStack>();
            j.back.AnyType = false;
            j.back.Accepts = ItemType.Wood;
            if (animate) Tween.ScaleIn(j.walker.Rig.transform, Vector3.one);
            All.Add(j);
        }

        private void OnDestroy()
        {
            All.Remove(this);
            if (target != null && target.ClaimedBy == this) target.ClaimedBy = null;
        }

        private void Update()
        {
            var save = Game.I.Save;
            var fire = Warmth.Fire;
            if (fire == null) return;
            walker.Speed = Balance.StaffSpeed * Balance.StaffSpeedFactor(save.GetLevel("staffspeed"));
            back.Capacity = Balance.LumberCapacity + save.GetLevel("staffbag");
            walker.Rig.Carrying = !back.IsEmpty;

            think -= Time.deltaTime;
            if (think <= 0f)
            {
                think = Balance.StaffThinkInterval;
                Decide(fire);
            }
            act -= Time.deltaTime;
            if (act > 0f) return;

            if (delivering)
            {
                act = Balance.TransferInterval * 2f;
                if (fire.FuelZone.ActorPresent(transform) && back.Count > 0 && fire.Pile.CanAccept(ItemType.Wood))
                {
                    fire.Pile.Add(back.TakeTop(ItemType.Wood), true, 0.8f);
                    fire.FuelZone.MarkOccupied();
                }
                return;
            }
            if (pickup != null)
            {
                act = Balance.TransferInterval;
                if (pickup.Ready && (pickup.transform.position - transform.position).sqrMagnitude <= Balance.PickupRadius * Balance.PickupRadius
                    && back.CanAccept(ItemType.Wood))
                {
                    back.Add(pickup.Claim(), true, 1.1f);
                    pickup = null;
                }
                return;
            }
            if (target != null && target.Standing && target.InReach(transform.position))
            {
                act = Balance.LumberChopInterval;
                walker.Halt();
                walker.Face(target.transform.position);
                walker.Rig.Swing(1.5f);
                Pine t = target;
                Tween.Delay(0.12f, () => { if (this != null && t != null) t.Hit(transform.position, back); });
            }
        }

        private void Decide(Bonfire fire)
        {
            if (pickup != null && !LooseItem.All.Contains(pickup)) pickup = null;
            if (target != null && !target.Standing) Release();
            bool roomAtFire = fire.Pile.RoomFor(ItemType.Wood) > 0;
            if (delivering && back.IsEmpty) delivering = false;
            if (!delivering && back.Count > 0 && (back.IsFull || (FreePine() == null && NearestLog() == null)))
                delivering = true;

            if (delivering)
            {
                Release();
                walker.GoTo(fire.FuelZone.transform.position, 0.3f);
                return;
            }
            // A full fire needs nothing: wait beside it rather than felling the village bare.
            if (!roomAtFire && back.Count == 0)
            {
                Release();
                walker.GoTo(Balance.LumberPad, 0.3f);
                return;
            }
            if (pickup == null && !back.IsFull) pickup = NearestLog();
            if (pickup != null)
            {
                walker.GoTo(pickup.transform.position, 0.3f);
                return;
            }
            if (target == null)
            {
                target = FreePine();
                if (target != null) target.ClaimedBy = this;
            }
            // Already at the trunk: stand still so the axe can swing.
            if (target != null && target.InReach(transform.position)) walker.Halt();
            else if (target != null) walker.GoTo(target.StandPoint, 0.15f);
            else walker.GoTo(Balance.LumberPad, 0.3f);
        }

        private void Release()
        {
            if (target != null && target.ClaimedBy == this) target.ClaimedBy = null;
            target = null;
        }

        private Pine FreePine()
        {
            Pine best = null;
            float bestD = float.MaxValue;
            foreach (var p in Pine.All)
            {
                if (!p.Standing || (p.ClaimedBy != null && p.ClaimedBy != this) || p.transform.position.z >= World.WallZ) continue;
                float d = (p.transform.position - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = p; }
            }
            return best;
        }

        private LooseItem NearestLog()
        {
            LooseItem best = null;
            float bestD = 12f * 12f;
            foreach (var l in LooseItem.All)
            {
                if (!l.Ready || l.Type != ItemType.Wood || l.transform.position.z >= World.WallZ) continue;
                float d = (l.transform.position - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = l; }
            }
            return best;
        }
    }
}
