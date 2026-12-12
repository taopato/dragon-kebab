using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    // Desert caravan rule (ANALIZ §4.3): the heat wears customers' patience thin, and every so often a caravan
    // merchant arrives with a big group order (kebabs and ayran), long patience and a big tip.
    // The Oasis Spring unlock gives shade (normal patience) and water (the ayran barrel fills faster).
    public sealed class Desert : MonoBehaviour
    {
        public static Desert I;
        public static bool SpringBuilt;
        public static int Caravans;   // dev stat

        public static bool Active => I != null && I.isActiveAndEnabled;
        // Player heat (0 cool, 1 baking): out in the sun it builds up and then costs health; shade heals.
        public static float Heat;
        public static readonly List<(Vector3 Pos, float Radius)> Shades = new List<(Vector3, float)>();
        private float hotToastAt;

        public static bool InShade(Vector3 p)
        {
            if (!Active) return true;
            foreach (var (pos, r) in Shades)
            {
                float dx = p.x - pos.x, dz = p.z - pos.z;
                if (dx * dx + dz * dz <= r * r) return true;
            }
            return false;
        }
        public static float PatienceDrain => Active && !SpringBuilt ? Balance.DesertPatienceDrain : 1f;
        public static float AyranBoost => Active && SpringBuilt ? Balance.SpringAyranBoost : 1f;

        private float nextCaravan;

        public static void Build(Transform root)
        {
            I = new GameObject("Desert").AddComponent<Desert>();
            SpringBuilt = false;
            Heat = 0f;
            Shades.Clear();
            // The market stall's awning is the first shade; palms out in the hunt give a little more.
            Shades.Add((World.CounterPos + new Vector3(0f, 0f, -0.4f), Balance.CounterShade));
            foreach (var p in Balance.ForestPinePos) ShadePalm(root, p);
            foreach (float side in new[] { 1f, -1f })
                foreach (var p in Balance.SidePinePos) ShadePalm(root, Vector3.Scale(p, new Vector3(side, 1f, 1f)));
            I.nextCaravan = Time.time + Balance.CaravanFirst;
            var save = Game.I.Save;
            if (save.unlocked.Count == 0 && save.wave == 0)
                Tween.Delay(1.2f, () => Game.I.Hud.Banner(Loc.T("desert.hint"), Art.Hex("#E0A23A")));
        }

        private void OnDestroy() { if (I == this) I = null; }

        private void Update()
        {
            UpdateHeat(Time.deltaTime);
            if (Time.time < nextCaravan) return;
            var g = Game.I;
            // Caravans start once the stall has a second grill.
            if (!g.Unlocks.IsUnlocked("grill2") || g.Counter.CaravanWaiting)
            {
                nextCaravan = Time.time + 5f;
                return;
            }
            nextCaravan = Time.time + Balance.CaravanInterval;
            g.Counter.CaravanWaiting = true;
        }

        private void UpdateHeat(float dt)
        {
            var p = Game.I.Player;
            if (p == null || p.Fainted) { Heat = 0f; return; }
            bool shade = InShade(p.transform.position);
            Heat = Mathf.Clamp01(Heat + (shade ? -dt / Balance.HeatFall : dt / Balance.HeatRise));
            if (Heat >= 0.99f && Time.time > hotToastAt)
            {
                hotToastAt = Time.time + 14f;
                Game.I.Hud.Toast(Loc.T("desert.hot"), 2.2f);
            }
        }

        // A tall palm with a round patch of shade under it.
        private static void ShadePalm(Transform root, Vector3 pos)
        {
            var g = Art.Empty("Shade palm", root, pos);
            Art.Model("Kenney/Nature/tree_palmTall", g.transform, Vector3.zero, 4.2f, pos.x * 37f);
            Art.Decal(g.transform, Vector3.up * 0.01f, Balance.PalmShade * 2f, Sprites.SoftShadow, new Color(0.18f, 0.12f, 0.05f, 0.55f), Art.DecalArea);
            VillageNavigation.Block(g.transform, 0.6f, 0.6f);
            Shades.Add((pos, Balance.PalmShade));
        }

        // Sun sails over the grills: striped cloth on four poles, shade for the cook and the grill.
        public static void BuildSails(Transform root, IList<Grill> grills, bool animate)
        {
            for (int i = 0; i < grills.Count; i++)
            {
                Vector3 c = grills[i].Position + new Vector3(-1.1f, 0f, 0f);
                var sail = Art.Empty("Sun sail", root, c).transform;
                foreach (var corner in new[] { new Vector3(-1.9f, 0, -1.5f), new Vector3(1.9f, 0, -1.5f), new Vector3(-1.9f, 0, 1.5f), new Vector3(1.9f, 0, 1.5f) })
                    Art.Prim(PrimitiveType.Cylinder, sail, corner + Vector3.up * 1.4f, new Vector3(0.09f, 1.4f, 0.09f), Art.Hex("#6B4A2E"));
                for (int k = 0; k < 5; k++)
                    Art.Prim(PrimitiveType.Cube, sail, new Vector3(-1.6f + k * 0.8f, 2.75f + (k % 2) * 0.04f, 0f), new Vector3(0.8f, 0.05f, 3.2f),
                        Art.Hex(k % 2 == 0 ? "#F4E2B8" : "#D9653B"), new Vector3(8f, 0f, 0f));
                Shades.Add((c, Balance.SailShade));
                if (animate) Tween.ScaleIn(sail, Vector3.one, 0.45f);
            }
        }

        public static void Announce()
        {
            Caravans++;
            if (Debug.isDebugBuild) Debug.Log($"[Dev] caravan t={Time.time:F1}");
            Game.I.Hud.Banner(Loc.T("caravan.come"), Art.Hex("#E0A23A"));
            Sfx.Play(Sfx.Horn, 0.4f, 0.75f);
        }

        // A small oasis: a round pool, reeds, two palms and a few sandstones.
        public static void BuildOasis(Transform parent, Vector3 pos, bool animate)
        {
            SpringBuilt = true;
            Shades.Add((pos, Balance.OasisShade));
            var g = Art.Empty("Oasis spring", parent, pos);
            var t = g.transform;
            VillageNavigation.Block(t, 1.7f, 1.7f);
            Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.06f, 0), new Vector3(1.6f, 0.06f, 1.6f), Art.Hex("#C9A46E"));
            Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.1f, 0), new Vector3(1.38f, 0.03f, 1.38f), Art.Hex("#3AA7D6"), default, false);
            Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.12f, 0), new Vector3(0.8f, 0.02f, 0.8f), Art.Hex("#6FD0F0"), default, false);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + 0.4f;
                Art.Model("Kenney/Nature/rock_smallA", t, new Vector3(Mathf.Cos(a) * 0.74f, 0, Mathf.Sin(a) * 0.74f), 0.26f, i * 50f);
            }
            Art.Model("Kenney/Nature/tree_palmBend", t, new Vector3(-0.5f, 0, 0.5f), 3.2f, 40f);
            Art.Model("Kenney/Nature/tree_palm", t, new Vector3(0.55f, 0, 0.45f), 2.8f, 200f);
            Art.Model("Kenney/Nature/plant_bush", t, new Vector3(0.5f, 0, -0.5f), 0.36f);
            Art.Particles(t, new Vector3(0, 0.15f, 0), new Color(0.85f, 0.95f, 1f, 0.7f), 4f, 0.12f, 0.4f, 0.8f, 0.2f);
            if (animate)
            {
                Tween.ScaleIn(t, Vector3.one, 0.5f);
                Art.Burst(pos + Vector3.up, Art.Hex("#6FD0F0"), 24, 0.3f, 3f, 0.8f, 0.6f);
            }
        }
    }
}
