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
        public static float PatienceDrain => Active && !SpringBuilt ? Balance.DesertPatienceDrain : 1f;
        public static float AyranBoost => Active && SpringBuilt ? Balance.SpringAyranBoost : 1f;

        private float nextCaravan;

        public static void Build(Transform root)
        {
            I = new GameObject("Desert").AddComponent<Desert>();
            SpringBuilt = false;
            I.nextCaravan = Time.time + Balance.CaravanFirst;
            var save = Game.I.Save;
            if (save.unlocked.Count == 0 && save.wave == 0)
                Tween.Delay(1.2f, () => Game.I.Hud.Banner(Loc.T("desert.hint"), Art.Hex("#E0A23A")));
        }

        private void OnDestroy() { if (I == this) I = null; }

        private void Update()
        {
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
