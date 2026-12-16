using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DragonKebab
{
    // Materials, primitives, Kenney models and particles built at runtime.
    public static class Art
    {
        private static Material litBase, unlitBase, transparentBase, particleBase;
        private static readonly Dictionary<Color, Material> litCache = new Dictionary<Color, Material>();
        private static readonly Dictionary<Color, Material> unlitCache = new Dictionary<Color, Material>();

        private static Material LitBase => litBase ? litBase : litBase = Load("Lit", "Universal Render Pipeline/Lit");
        private static Material UnlitBase => unlitBase ? unlitBase : unlitBase = Load("Unlit", "Universal Render Pipeline/Unlit");
        private static Material TransparentBase => transparentBase ? transparentBase : transparentBase = Load("UnlitTransparent", "Universal Render Pipeline/Unlit");
        public static Material ParticleBase => particleBase ? particleBase : particleBase = Load("Particle", "Universal Render Pipeline/Particles/Unlit");

        private static Material Load(string name, string shader)
        {
            var m = Resources.Load<Material>("Materials/" + name);
            return m != null ? m : new Material(Shader.Find(shader));
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out Color c);
            return c;
        }

        public static Material Lit(Color c)
        {
            if (litCache.TryGetValue(c, out Material m)) return m;
            m = new Material(LitBase) { name = "Lit " + ColorUtility.ToHtmlStringRGB(c) };
            m.SetColor("_BaseColor", c);
            litCache[c] = m;
            return m;
        }

        public static Material LitInstance(Color c)
        {
            var m = new Material(LitBase);
            m.SetColor("_BaseColor", c);
            return m;
        }

        public static Material Unlit(Color c)
        {
            if (unlitCache.TryGetValue(c, out Material m)) return m;
            m = new Material(UnlitBase);
            m.SetColor("_BaseColor", c);
            unlitCache[c] = m;
            return m;
        }

        public static Material Transparent(Texture texture, Color c)
        {
            var m = new Material(TransparentBase);
            m.SetTexture("_BaseMap", texture);
            m.SetColor("_BaseColor", c);
            return m;
        }

        public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color, Vector3 euler = default, bool shadows = true)
        {
            var g = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            g.transform.localRotation = Quaternion.Euler(euler);
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = Lit(color);
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return g;
        }

        public static GameObject Empty(string name, Transform parent, Vector3 pos = default)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            return g;
        }

        // Loads a Kenney model from Resources, scaled so its height (or footprint) matches, pivot at bottom centre.
        public static GameObject Model(string path, Transform parent, Vector3 pos, float size, float yaw = 0f, bool byWidth = false)
        {
            var root = new GameObject(path.Substring(path.LastIndexOf('/') + 1));
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogWarning("[Art] Missing model " + path);
                Prim(PrimitiveType.Cube, root.transform, new Vector3(0, size * 0.5f, 0), Vector3.one * size, Color.magenta);
            }
            else
            {
                var inst = Object.Instantiate(prefab, root.transform);
                inst.transform.localPosition = Vector3.zero;
                Bounds b = Bounds(inst);
                float measure = byWidth ? Mathf.Max(b.size.x, b.size.z) : b.size.y;
                if (measure > 0.0001f) inst.transform.localScale *= size / measure;
                b = Bounds(inst);
                inst.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
                foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            }
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            VillageNavigation.BlockScenery(path, root, size);
            return root;
        }

        public static Bounds Bounds(GameObject g)
        {
            var renderers = g.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        public static void SetLayerShadows(GameObject g, bool cast)
        {
            foreach (var r in g.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        // Fixed draw order for everything lying flat on the ground. All decals sit at the same height and are
        // transparent, so without this Unity sorts them by camera distance and overlapping ones (the bonfire's
        // warm circle over a work ring, a tower range over a shadow) swap order as the camera moves: the colours
        // under the player seem to flicker or change depending on where he stands.
        public const int DecalArea = 2901, DecalAreaOver = 2902, DecalMark = 2903, DecalShadow = 2904, DecalTop = 2905, DecalTopOver = 2906;

        // Flat quad lying on the ground with a generated texture (rings, pads, shadows).
        // queue: one of the Decal* layers; 0 = rings/pads, or shadows for the soft shadow texture.
        public static GameObject Decal(Transform parent, Vector3 pos, float size, Texture texture, Color color, int queue = 0)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos + Vector3.up * 0.043f;
            g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            g.transform.localScale = new Vector3(size, size, 1f);
            var r = g.GetComponent<MeshRenderer>();
            var material = Transparent(texture, color);
            material.renderQueue = queue != 0 ? queue : texture == Sprites.SoftShadow ? DecalShadow : DecalMark;
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return g;
        }

        public static ParticleSystem Particles(Transform parent, Vector3 pos, Color color, float rate, float size, float speed, float life, float gravity = 0f, bool loop = true)
        {
            var g = new GameObject("Particles");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = loop;
            main.duration = 1f;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            main.playOnAwake = loop;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var sizeOver = ps.sizeOverLifetime;
            sizeOver.enabled = true;
            sizeOver.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
            var renderer = g.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ParticleBase;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (loop) ps.Play();
            return ps;
        }

        // One-shot burst (confetti, dust, hit sparks) that destroys itself.
        public static void Burst(Vector3 worldPos, Color color, int count, float size, float speed, float life, float gravity = 1f)
        {
            var ps = Particles(null, worldPos, color, 0f, size, speed, life, gravity, false);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            ps.Emit(count);
            Object.Destroy(ps.gameObject, life + 0.2f);
        }
    }
}
