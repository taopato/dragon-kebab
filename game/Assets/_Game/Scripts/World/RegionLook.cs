using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    // Per-region dressing of the shared village layout. Applied to the scenery right after it is built
    // (before shops and workers are added), so only ground, trees, rocks and plants are touched.
    public static class RegionLook
    {
        public static void Apply(RegionTheme theme, Transform scenery, Light sun)
        {
            if (theme == RegionTheme.Ice) Snow(scenery, sun);
            if (theme == RegionTheme.Fire) Volcanic(scenery, sun);
        }

        // Fire Valley: ash ground, red-gold leaves, dark basalt rocks, a hot hazy light and embers in the air.
        private static void Volcanic(Transform scenery, Light sun)
        {
            var clones = new Dictionary<Material, Material>();
            var ash = AshTexture();
            foreach (var r in scenery.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.HasProperty("_BaseColor")) continue;
                    if (!clones.TryGetValue(m, out var c)) clones[m] = c = Scorched(m, ash);
                    if (c != m) { mats[i] = c; changed = true; }
                }
                if (changed) r.sharedMaterials = mats;
            }
            if (sun != null) sun.color = Art.Hex("#FFD1A6");
            RenderSettings.ambientSkyColor = Art.Hex("#F0B48C");
            RenderSettings.ambientEquatorColor = Art.Hex("#B5715A");
            RenderSettings.ambientGroundColor = Art.Hex("#5E3A2E");
            RenderSettings.fogColor = Art.Hex("#D99A78");
            Embers.Create();
        }

        private static Material Scorched(Material m, Texture2D ash)
        {
            Color col = m.GetColor("_BaseColor");
            string name = m.name;
            if (name.StartsWith("Meadow"))
            {
                var c = new Material(m) { name = "Ash ground" };
                c.SetTexture("_BaseMap", ash);
                c.SetColor("_BaseColor", Color.white);
                return c;
            }
            if (name.StartsWith("Sandstone"))
            {
                var c = new Material(m) { name = m.name + " scorched" };
                bool courtyard = col.r > 0.85f;
                if (!courtyard) c.SetTexture("_BaseMap", ash);
                c.SetColor("_BaseColor", courtyard ? Art.Hex("#B8A196") : Art.Hex("#6E5148"));
                return c;
            }
            Color.RGBToHSV(col, out float h, out float s, out float v);
            if (h > 0.17f && h < 0.45f && s > 0.18f)
            {
                // Leaves turn red-gold; darker greens go deep crimson, light ones amber.
                var leaf = new Material(m) { name = m.name + " ember" };
                leaf.SetColor("_BaseColor", v > 0.6f ? Art.Hex("#E0782E") : Art.Hex("#B23A22"));
                return leaf;
            }
            if (s < 0.12f && v > 0.35f && v < 0.85f)
            {
                var rock = new Material(m) { name = m.name + " basalt" };
                rock.SetColor("_BaseColor", Color.Lerp(col, Art.Hex("#4A3D3A"), 0.6f));
                return rock;
            }
            return m;
        }

        // Grey-brown ash with soft darker patches, pale cinders and a few glowing embers; tiles.
        private static Texture2D ash;
        private static Texture2D AshTexture()
        {
            if (ash != null) return ash;
            const int n = 256;
            ash = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "ash" };
            var px = new Color[n * n];
            Color dark = Art.Hex("#5B4A44"), light = Art.Hex("#8C7A70");
            var rng = new System.Random(9);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float a = x / (float)n * Mathf.PI * 2f, b = y / (float)n * Mathf.PI * 2f;
                float noise = Mathf.PerlinNoise(2f + Mathf.Cos(a) * 1.4f, 4f + Mathf.Sin(a) * 1.4f + Mathf.Cos(b) * 1.4f) * 0.6f
                              + Mathf.PerlinNoise(8f + Mathf.Sin(b) * 3.2f, 1f + Mathf.Cos(a) * 3.2f) * 0.4f;
                Color c = Color.Lerp(dark, light, Mathf.SmoothStep(0.3f, 0.75f, noise));
                double roll = rng.NextDouble();
                if (roll < 0.006) c = Art.Hex("#B9ABA2");
                else if (roll < 0.0075) c = Art.Hex("#FF7A2A");
                c.a = 1f;
                px[y * n + x] = c;
            }
            ash.SetPixels(px);
            ash.Apply(true);
            return ash;
        }

        // Frost Pass: snow on the ground and on every green leaf, cold light and fog, falling snow.
        private static void Snow(Transform scenery, Light sun)
        {
            var clones = new Dictionary<Material, Material>();
            var snowTexture = SnowTexture();
            foreach (var r in scenery.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.HasProperty("_BaseColor")) continue;
                    if (!clones.TryGetValue(m, out var c))
                    {
                        c = Snowy(m, snowTexture);
                        clones[m] = c;
                    }
                    if (c != m) { mats[i] = c; changed = true; }
                }
                if (changed) r.sharedMaterials = mats;
            }

            if (sun != null) sun.color = Art.Hex("#EEF4FF");
            RenderSettings.ambientSkyColor = Art.Hex("#D5E3EE");
            RenderSettings.ambientEquatorColor = Art.Hex("#B7C3CC");
            RenderSettings.ambientGroundColor = Art.Hex("#7F909C");
            RenderSettings.fogColor = Art.Hex("#C8D7E2");
            Snowfall.Create();
        }

        // Snow-dresses an object built after the scenery (the choppable village pines).
        private static readonly Dictionary<Material, Material> frostCache = new Dictionary<Material, Material>();
        public static void Frost(GameObject g)
        {
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.HasProperty("_BaseColor")) continue;
                    if (!frostCache.TryGetValue(m, out var c)) frostCache[m] = c = Snowy(m, null);
                    if (c != m) { mats[i] = c; changed = true; }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        // Soft drifts: white with faint blue hollows and a few sparkles, tiling.
        private static Texture2D snow;
        private static Texture2D SnowTexture()
        {
            if (snow != null) return snow;
            const int n = 256;
            snow = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "snow" };
            var px = new Color[n * n];
            Color white = Art.Hex("#FBFDFF"), hollow = Art.Hex("#D6E3EE");
            var rng = new System.Random(3);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                // Tileable noise: sample on a torus.
                float a = u * Mathf.PI * 2f, b = v * Mathf.PI * 2f;
                float noise = Mathf.PerlinNoise(3f + Mathf.Cos(a) * 1.3f, 7f + Mathf.Sin(a) * 1.3f + Mathf.Cos(b) * 1.3f)
                              * 0.65f + Mathf.PerlinNoise(11f + Mathf.Sin(b) * 3f, 5f + Mathf.Cos(a) * 3f) * 0.35f;
                Color c = Color.Lerp(hollow, white, Mathf.SmoothStep(0.25f, 0.75f, noise));
                if (rng.NextDouble() < 0.004) c = Color.white * 1.05f;
                c.a = 1f;
                px[y * n + x] = c;
            }
            snow.SetPixels(px);
            snow.Apply(true);
            return snow;
        }

        // A snowy copy of a material, or the material itself when it needs no change.
        private static Material Snowy(Material m, Texture2D snowTexture)
        {
            Color col = m.GetColor("_BaseColor");
            string name = m.name;
            if (name.StartsWith("Meadow"))
            {
                var c = new Material(m) { name = "Snow ground" };
                if (snowTexture != null) c.SetTexture("_BaseMap", snowTexture);
                c.SetColor("_BaseColor", Color.white);
                return c;
            }
            if (name.StartsWith("Sandstone"))
            {
                var c = new Material(m) { name = m.name + " frost" };
                // Courtyard and trail lie under packed blue-grey snow, so the bonfire's warm circle reads clearly.
                bool courtyard = col.r > 0.85f;
                if (snowTexture != null) c.SetTexture("_BaseMap", snowTexture);
                c.SetColor("_BaseColor", courtyard ? Art.Hex("#D2DDE6") : Art.Hex("#B8C8D4"));
                return c;
            }
            Color.RGBToHSV(col, out float h, out float s, out float v);
            bool green = h > 0.17f && h < 0.45f && s > 0.18f;
            if (!green) return m;
            var snowy = new Material(m) { name = m.name + " snow" };
            snowy.SetColor("_BaseColor", Color.Lerp(col, Art.Hex("#EAF2F8"), 0.78f));
            return snowy;
        }
    }

    // Glowing embers drifting up around the player (Fire Valley).
    public sealed class Embers : MonoBehaviour
    {
        public static Embers Create()
        {
            var g = new GameObject("Embers");
            var e = g.AddComponent<Embers>();
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 5f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.startColor = new ParticleSystem.MinMaxGradient(Art.Hex("#FFB24A"), Art.Hex("#FF5A1F"));
            main.gravityModifier = -0.03f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            var emission = ps.emission;
            emission.rateOverTime = 45f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 0.5f, 30f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.5f;
            noise.frequency = 0.3f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Art.ParticleBase;   // takes the particle colours
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return e;
        }

        private void LateUpdate()
        {
            var game = Game.I;
            if (game == null || game.Player == null) return;
            Vector3 p = game.Player.transform.position;
            transform.position = new Vector3(p.x, 0.2f, p.z + 3f);
        }
    }

    // Light snowfall in a box that follows the camera's view of the player.
    public sealed class Snowfall : MonoBehaviour
    {
        public static Snowfall Create()
        {
            var g = new GameObject("Snowfall");
            var s = g.AddComponent<Snowfall>();
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 6f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
            main.startColor = new Color(1f, 1f, 1f, 0.9f);
            main.gravityModifier = 0.06f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 900;
            var emission = ps.emission;
            emission.rateOverTime = 120f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 0.5f, 34f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.25f;
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.material = Art.Transparent(Sprites.Circle, Color.white);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return s;
        }

        private void LateUpdate()
        {
            var game = Game.I;
            if (game == null || game.Player == null) return;
            Vector3 p = game.Player.transform.position;
            transform.position = new Vector3(p.x, 8f, p.z + 3f);
        }
    }
}
