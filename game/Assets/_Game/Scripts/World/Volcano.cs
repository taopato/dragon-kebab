using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    // Fire Valley rule (ANALIZ §4.2): lava heat makes the grills cook faster, but now and then a grill flares up
    // and stops until someone puts it out. The player douses a fire by standing next to it; the Water Well
    // unlock brings a bucket carrier who runs to every fire. Out in the forest, lava cracks glow, then erupt.
    public sealed class Volcano : MonoBehaviour
    {
        public static Volcano I;

        public static bool Active => I != null && I.isActiveAndEnabled;
        public static int Flared, Doused;   // dev stats
        public static float GrillRate => Active ? Balance.LavaGrillRate : 1f;

        private readonly Dictionary<Grill, float> nextFlare = new Dictionary<Grill, float>();
        private readonly Dictionary<IBurnable, float> douse = new Dictionary<IBurnable, float>();
        private Transform bar, barFill;
        private ParticleSystem spray;
        private float sizzleAt;

        public static void Build(Transform root)
        {
            I = new GameObject("Volcano").AddComponent<Volcano>();
            I.BuildDouseBar();
            for (int i = 0; i < Balance.LavaCrackPos.Length; i++)
                LavaCrack.Create(root, Balance.LavaCrackPos[i], i * 3.7f);
            var save = Game.I.Save;
            if (save.unlocked.Count == 0 && save.wave == 0)
                Tween.Delay(1.2f, () => Game.I.Hud.Banner(Loc.T("lava.hint"), Art.Hex("#FF5722")));
        }

        private void OnDestroy() { if (I == this) I = null; }

        private void BuildDouseBar()
        {
            bar = Art.Empty("Douse bar", transform).transform;
            Art.Prim(PrimitiveType.Quad, bar, Vector3.zero, new Vector3(1.06f, 0.17f, 1f), Color.black, default, false)
                .GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#12324A"));
            barFill = Art.Prim(PrimitiveType.Quad, bar, new Vector3(0, 0, -0.01f), new Vector3(1f, 0.11f, 1f), Color.white, default, false).transform;
            barFill.GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#4FC3F7"));
            bar.gameObject.SetActive(false);
            spray = Art.Particles(transform, Vector3.zero, new Color(0.75f, 0.92f, 1f, 0.9f), 0f, 0.22f, 3.2f, 0.45f, 1.4f);
            var shape = spray.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.05f;
        }

        // Steam, a hiss and the flames are gone. Used by the player and by the bucket carrier.
        public static void PutOut(IBurnable target)
        {
            if (target == null || !target.Burning) return;
            target.Douse();
            Doused++;
            if (Active) Game.I.Quests?.Count(QuestKind.Douse, 1);
            Art.Burst(target.Position + Vector3.up * 1.1f, new Color(0.92f, 0.95f, 1f, 0.9f), 26, 0.45f, 2.4f, 0.9f, -0.5f);
            Sfx.PlayAt(target.Position, Sfx.Sizzle, 0.8f, 0.6f);
            Sfx.PlayAt(target.Position, Sfx.Whoosh, 0.35f, 1.6f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Flares();
            PlayerDouse(dt);
        }

        // Each lit grill flares up on its own timer; a dragon's fire does not reset it.
        private void Flares()
        {
            foreach (var g in Game.I.Grills)
            {
                if (!g.Active) continue;
                if (!nextFlare.TryGetValue(g, out float at))
                {
                    nextFlare[g] = Time.time + Random.Range(Balance.FlareFirst, Balance.FlareFirst + Balance.FlareSpread);
                    continue;
                }
                if (g.Burning) { nextFlare[g] = Mathf.Max(at, Time.time + Balance.FlareMin); continue; }
                if (Time.time < at) continue;
                nextFlare[g] = Time.time + Random.Range(Balance.FlareMin, Balance.FlareMin + Balance.FlareSpread);
                g.Burn(Balance.FlareSeconds);
                Flared++;
                if (Debug.isDebugBuild) Debug.Log($"[Dev] regional flare t={Time.time:F1}");
                Art.Burst(g.Position + Vector3.up * 1.2f, Art.Hex("#FF6D00"), 30, 0.6f, 4f, 0.8f, -0.6f);
                Game.I.Hud.Float(g.Position + Vector3.up * 2.6f, Loc.T("lava.flare"), Art.Hex("#FF7043"), 1.1f);
                Juice.Shake(0.12f, 0.12f);
            }
        }

        // Standing beside a fire puts it out after a moment, with a blue progress bar and a water spray.
        private void PlayerDouse(float dt)
        {
            var p = Game.I.Player;
            IBurnable target = null;
            if (p != null && !p.Fainted)
            {
                float best = Balance.DouseReach * Balance.DouseReach;
                foreach (var t in Grill.Targets)
                {
                    if (!t.Active || !t.Burning) continue;
                    Vector3 d = t.Position - p.transform.position;
                    d.y = 0f;
                    if (d.sqrMagnitude < best) { best = d.sqrMagnitude; target = t; }
                }
            }
            var keys = new List<IBurnable>(douse.Keys);
            foreach (var k in keys) if (k != target) douse.Remove(k);
            var em = spray.emission;
            if (target == null)
            {
                bar.gameObject.SetActive(false);
                em.rateOverTime = 0f;
                return;
            }
            douse.TryGetValue(target, out float progress);
            progress += dt / Balance.DouseSeconds;
            douse[target] = progress;
            bar.gameObject.SetActive(true);
            bar.position = target.Position + Vector3.up * 2.4f;
            bar.rotation = Game.I.Cam.transform.rotation;
            float k01 = Mathf.Clamp01(progress);
            barFill.localScale = new Vector3(k01, 0.11f, 1f);
            barFill.localPosition = new Vector3(-0.5f * (1f - k01), 0, -0.01f);
            Vector3 from = p.transform.position + Vector3.up * 1.2f;
            spray.transform.position = from;
            spray.transform.rotation = Quaternion.LookRotation((target.Position + Vector3.up * 1f) - from);
            em.rateOverTime = 70f;
            if (Time.time > sizzleAt) { sizzleAt = Time.time + 0.35f; Sfx.PlayAt(target.Position, Sfx.Sizzle, 0.35f, 1.3f); }
            if (progress >= 1f)
            {
                douse.Remove(target);
                PutOut(target);
            }
        }
    }

    // A crack in the forest floor: dull red, then pulsing orange as a warning, then a lava spout that burns.
    public sealed class LavaCrack : MonoBehaviour
    {
        private Material glowMat, coreMat;
        private ParticleSystem spout, smoke;
        private Light glow;
        private float phase, period, hurtAt;

        public static LavaCrack Create(Transform parent, Vector3 pos, float phase)
        {
            var g = Art.Empty("Lava crack", parent, pos);
            g.transform.localRotation = Quaternion.Euler(0f, phase * 47f, 0f);
            var c = g.AddComponent<LavaCrack>();
            float size = Balance.LavaRadius * 2.4f;
            c.glowMat = Art.Decal(g.transform, Vector3.zero, size * 1.12f, CrackGlow, Art.Hex("#B3260B"), Art.DecalArea).GetComponent<MeshRenderer>().sharedMaterial;
            c.coreMat = Art.Decal(g.transform, Vector3.up * 0.005f, size, CrackCore, Art.Hex("#FF8A1F"), Art.DecalAreaOver).GetComponent<MeshRenderer>().sharedMaterial;
            c.spout = Art.Particles(g.transform, new Vector3(0, 0.1f, 0), new Color(1f, 0.5f, 0.1f, 1f), 0f, 0.55f, 4.5f, 0.7f, 0.9f);
            var shape = c.spout.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = Balance.LavaRadius * 0.5f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            c.smoke = Art.Particles(g.transform, new Vector3(0, 0.2f, 0), new Color(0.35f, 0.3f, 0.3f, 0.5f), 0f, 0.6f, 0.8f, 1.6f, -0.08f);
            c.glow = new GameObject("Lava light").AddComponent<Light>();
            c.glow.transform.SetParent(g.transform, false);
            c.glow.transform.localPosition = new Vector3(0, 1.2f, 0);
            c.glow.type = LightType.Point;
            c.glow.color = Art.Hex("#FF6A1A");
            c.glow.range = 4.5f;
            c.glow.shadows = LightShadows.None;
            c.phase = phase;
            c.period = Balance.LavaPeriod + (phase % 3f);
            return c;
        }

        private void Update()
        {
            float t = Mathf.Repeat(Time.time + phase, period);
            float eruptAt = period - Balance.LavaErupt;
            float warnAt = eruptAt - Balance.LavaWarning;
            bool erupting = t >= eruptAt;
            bool warning = !erupting && t >= warnAt;
            float pulse = Mathf.Sin(Time.time * 14f) * 0.5f + 0.5f;

            Color dull = Art.Hex("#8E2A12"), hot = Art.Hex("#FF8A1F"), white = Art.Hex("#FFE27A");
            Color core = erupting ? white : warning ? Color.Lerp(dull, hot, 0.4f + pulse * 0.6f) : Color.Lerp(dull, hot, 0.25f + Mathf.Sin(Time.time * 1.5f + phase) * 0.1f);
            core.a = erupting ? 1f : warning ? 0.85f + pulse * 0.15f : 0.75f;
            coreMat.SetColor("_BaseColor", core);
            Color halo = erupting ? Art.Hex("#FF5A12") : Art.Hex("#B3260B");
            halo.a = erupting ? 0.9f : warning ? 0.45f + pulse * 0.35f : 0.28f;
            glowMat.SetColor("_BaseColor", halo);
            glow.intensity = erupting ? 3.2f : warning ? 0.8f + pulse * 1.2f : 0.35f;

            var em = spout.emission; em.rateOverTime = erupting ? 70f : 0f;
            em = smoke.emission; em.rateOverTime = warning ? 10f : erupting ? 18f : 1.5f;

            if (!erupting) return;
            var p = Game.I.Player;
            if (p == null || p.Fainted || Time.time < hurtAt) return;
            Vector3 d = p.transform.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > Balance.LavaRadius * Balance.LavaRadius) return;
            hurtAt = Time.time + Balance.LavaTick;
            p.Hurt(Balance.LavaDamage, transform.position);
        }

        // Jagged cracks radiating from the centre: a thin bright core and a wide soft glow, from one shape.
        private static Texture2D crackCore, crackGlow;
        private static Texture2D CrackCore { get { if (crackCore == null) MakeCracks(); return crackCore; } }
        private static Texture2D CrackGlow { get { if (crackGlow == null) MakeCracks(); return crackGlow; } }

        private static void MakeCracks()
        {
            var rng = new System.Random(5);
            var segs = new List<Vector4>();
            void Branch(Vector2 a, float angle, float length, int depth)
            {
                Vector2 p = a;
                int steps = 5;
                for (int i = 0; i < steps; i++)
                {
                    angle += (float)(rng.NextDouble() - 0.5) * 0.9f;
                    Vector2 q = p + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (length / steps);
                    segs.Add(new Vector4(p.x, p.y, q.x, q.y));
                    if (depth > 0 && i == 2) Branch(q, angle + (rng.NextDouble() < 0.5 ? 0.8f : -0.8f), length * 0.5f, depth - 1);
                    p = q;
                }
            }
            for (int k = 0; k < 5; k++)
                Branch(new Vector2(0.5f, 0.5f), k * Mathf.PI * 2f / 5f + (float)rng.NextDouble() * 0.6f, 0.42f, 1);

            const int n = 128;
            crackCore = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "crack" };
            crackGlow = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "crack glow" };
            var core = new Color[n * n];
            var glow = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / n, (y + 0.5f) / n);
                float d = 9f;
                foreach (var s in segs)
                {
                    Vector2 a = new Vector2(s.x, s.y), b = new Vector2(s.z, s.w);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / Mathf.Max(1e-6f, (b - a).sqrMagnitude));
                    d = Mathf.Min(d, Vector2.Distance(p, a + (b - a) * t));
                }
                float r = Vector2.Distance(p, new Vector2(0.5f, 0.5f));
                float width = Mathf.Lerp(0.03f, 0.008f, Mathf.Clamp01(r / 0.45f));
                float pool = Mathf.Clamp01((0.09f - r) / 0.03f);
                float c = Mathf.Max(Mathf.Clamp01((width - d) / 0.006f + 0.5f), pool);
                core[y * n + x] = new Color(1f, 1f, 1f, c);
                float g = Mathf.Exp(-d * d / 0.0018f) * Mathf.Clamp01(1f - r * 1.6f) + pool * 0.6f;
                glow[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(g));
            }
            crackCore.SetPixels(core); crackCore.Apply(true);
            crackGlow.SetPixels(glow); crackGlow.Apply(true);
        }
    }

    // Stone well with a little roof; its bucket carrier runs to every burning grill or counter.
    public static class WaterWell
    {
        public static GameObject Create(Transform parent, Vector3 pos, bool animate)
        {
            var g = Art.Empty("Water well", parent, pos);
            var t = g.transform;
            VillageNavigation.Block(t, 1.6f, 1.6f);
            Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.38f, 0), new Vector3(1.4f, 0.38f, 1.4f), Art.Hex("#8D8A86"));
            Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.77f, 0), new Vector3(1.5f, 0.04f, 1.5f), Art.Hex("#6E6A66"));
            Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.75f, 0), new Vector3(1.12f, 0.02f, 1.12f), Art.Hex("#2F86C9"), default, false);
            for (int s = -1; s <= 1; s += 2)
                Art.Prim(PrimitiveType.Cube, t, new Vector3(s * 0.66f, 1.3f, 0), new Vector3(0.12f, 1.1f, 0.12f), Art.Hex("#6D4C33"));
            Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 1.6f, 0), new Vector3(0.1f, 0.7f, 0.1f), Art.Hex("#8A6242"), new Vector3(0, 0, 90f));
            for (int s = -1; s <= 1; s += 2)
                Art.Prim(PrimitiveType.Cube, t, new Vector3(0, 2.0f, s * 0.36f), new Vector3(1.7f, 0.07f, 0.85f), Art.Hex("#B5452A"), new Vector3(s * 32f, 0, 0));
            Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0.15f, 1.15f, 0), new Vector3(0.24f, 0.14f, 0.24f), Art.Hex("#8A6242"));
            if (animate)
            {
                Tween.ScaleIn(t, Vector3.one, 0.5f);
                Art.Burst(pos + Vector3.up, Art.Hex("#4FC3F7"), 24, 0.3f, 3f, 0.8f, 0.6f);
            }
            return g;
        }
    }

    public sealed class Bucketeer : MonoBehaviour
    {
        public static readonly List<Bucketeer> All = new List<Bucketeer>();

        private Walker walker;
        private Transform bucket;
        private IBurnable target;
        private Vector3 home;
        private float think, pour;

        public static void Create(Vector3 home, bool animate)
        {
            var b = Art.Empty("Bucket carrier", null, home).AddComponent<Bucketeer>();
            b.home = home;
            b.walker = b.gameObject.AddComponent<Walker>();
            b.walker.Staff = true;
            b.walker.Rig = Rig.Character(b.transform, "character-female-c", 1.55f, Hat.Cap);
            b.bucket = Art.Empty("Bucket", b.walker.Rig.Hand).transform;
            Art.Prim(PrimitiveType.Cylinder, b.bucket, new Vector3(0, -0.2f, 0), new Vector3(0.3f, 0.16f, 0.3f), Art.Hex("#8A6242"));
            Art.Prim(PrimitiveType.Cylinder, b.bucket, new Vector3(0, -0.05f, 0), new Vector3(0.26f, 0.01f, 0.26f), Art.Hex("#4FC3F7"), default, false);
            if (animate) Tween.ScaleIn(b.walker.Rig.transform, Vector3.one);
            All.Add(b);
        }

        private void OnDestroy() => All.Remove(this);

        private void Update()
        {
            walker.Speed = Balance.StaffSpeed * Balance.BucketSpeed * Balance.StaffSpeedFactor(Game.I.Save.GetLevel("staffspeed"));
            think -= Time.deltaTime;
            if (think > 0f) return;
            think = 0.2f;
            if (target != null && (!target.Active || !target.Burning)) target = null;
            if (target == null) target = Pick();
            if (target == null)
            {
                pour = 0f;
                walker.GoTo(home, 0.3f);
                return;
            }
            Vector3 to = target.Position - transform.position;
            to.y = 0f;
            if (to.magnitude > Balance.DouseReach - 0.3f)
            {
                pour = 0f;
                walker.GoTo(target.Position + Vector3.back * 1.9f, 0.4f);
                return;
            }
            walker.Halt();
            walker.Face(target.Position);
            pour += 0.2f;
            if (pour >= Balance.BucketPourSeconds)
            {
                walker.Rig.Act("interact-right", 1.4f);
                Volcano.PutOut(target);
                target = null;
                pour = 0f;
            }
        }

        // Nearest fire nobody else is already running to.
        private IBurnable Pick()
        {
            IBurnable best = null;
            float bestD = float.MaxValue;
            foreach (var t in Grill.Targets)
            {
                if (!t.Active || !t.Burning) continue;
                bool taken = false;
                foreach (var other in All) if (other != this && other.target == t) taken = true;
                if (taken) continue;
                float d = (t.Position - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = t; }
            }
            return best;
        }
    }
}
