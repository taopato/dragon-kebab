using UnityEngine;

namespace DragonKebab
{
    // Drive-thru vehicles that fit the region: town cars in the forest, snowmobiles and sleds on the glacier,
    // iron steam carts on the volcano, dune buggies and canopy carts in the desert, covered wagons on the peak.
    // Every vehicle faces local +Z, is about 2.6 m long and sits on y = 0.
    public static class Vehicles
    {
        private static readonly string[] Cars = { "sedan", "taxi", "suv", "van", "hatchbackSports", "delivery" };

        public static Transform Build(Transform parent)
        {
            switch (RegionProfile.Theme)
            {
                case RegionTheme.Ice: return Random.value < 0.6f ? Snowmobile(parent) : Sled(parent);
                case RegionTheme.Fire: return SteamCart(parent);
                case RegionTheme.Desert: return Random.value < 0.6f ? Buggy(parent) : CanopyCart(parent, Pick("#E0A458", "#C8553D", "#2A9D8F"));
                case RegionTheme.Peak: return CoveredWagon(parent);
                default:
                    return Art.Model("Cars/" + Cars[Random.Range(0, Cars.Length)], parent, Vector3.zero, 2.6f, 180f, true).transform;
            }
        }

        private static Color Pick(params string[] hex) => Art.Hex(hex[Random.Range(0, hex.Length)]);

        private static GameObject Box(Transform p, Vector3 pos, Vector3 size, Color c, Vector3 euler = default)
            => Art.Prim(PrimitiveType.Cube, p, pos, size, c, euler);

        private static void Wheel(Transform p, Vector3 pos, float radius, float width, Color tyre, Color hub)
        {
            Art.Prim(PrimitiveType.Cylinder, p, pos, new Vector3(radius * 2f, width * 0.5f, radius * 2f), tyre, new Vector3(0, 0, 90));
            float side = Mathf.Sign(pos.x);
            Art.Prim(PrimitiveType.Cylinder, p, pos + new Vector3(side * width * 0.52f, 0, 0), new Vector3(radius, 0.02f, radius), hub, new Vector3(0, 0, 90));
        }

        // A rider: coat, head and a little hat in the region colour.
        private static void Rider(Transform p, Vector3 seat, Color coat, Color hat)
        {
            Art.Prim(PrimitiveType.Capsule, p, seat + new Vector3(0, 0.38f, 0), new Vector3(0.42f, 0.34f, 0.36f), coat);
            Art.Prim(PrimitiveType.Sphere, p, seat + new Vector3(0, 0.86f, 0.02f), Vector3.one * 0.3f, Art.Hex("#F1C27D"));
            Art.Prim(PrimitiveType.Cylinder, p, seat + new Vector3(0, 1.0f, 0.02f), new Vector3(0.32f, 0.06f, 0.32f), hat);
        }

        private static Transform Snowmobile(Transform parent)
        {
            var t = Art.Empty("Snowmobile", parent).transform;
            Color paint = Pick("#D62828", "#F77F00", "#3A86FF", "#2B9348");
            Color dark = Art.Hex("#263238"), steel = Art.Hex("#B0BEC5");
            // Skis in front, track at the back.
            for (int s = -1; s <= 1; s += 2)
            {
                Box(t, new Vector3(s * 0.48f, 0.05f, 0.75f), new Vector3(0.16f, 0.06f, 1.2f), steel);
                Box(t, new Vector3(s * 0.48f, 0.13f, 1.33f), new Vector3(0.16f, 0.06f, 0.2f), steel, new Vector3(-35, 0, 0));
                Box(t, new Vector3(s * 0.48f, 0.3f, 0.75f), new Vector3(0.06f, 0.42f, 0.08f), dark);
            }
            Box(t, new Vector3(0, 0.25f, -0.55f), new Vector3(0.95f, 0.4f, 1.4f), dark);
            for (int i = 0; i < 4; i++) Box(t, new Vector3(0, 0.06f, -1.1f + i * 0.37f), new Vector3(0.98f, 0.07f, 0.12f), Art.Hex("#455A64"));
            // Hood, seat and windshield.
            Box(t, new Vector3(0, 0.6f, 0.55f), new Vector3(0.95f, 0.42f, 1.1f), paint, new Vector3(12, 0, 0));
            Box(t, new Vector3(0, 0.55f, -0.5f), new Vector3(0.8f, 0.22f, 1.2f), Art.Hex("#1B1B1E"));
            Box(t, new Vector3(0, 0.95f, 0.25f), new Vector3(0.8f, 0.36f, 0.05f), new Color(0.75f, 0.9f, 1f), new Vector3(-25, 0, 0));
            Box(t, new Vector3(0, 0.72f, 1.05f), new Vector3(0.5f, 0.12f, 0.06f), Art.Hex("#FFF3B0"));
            Rider(t, new Vector3(0, 0.62f, -0.45f), paint, Art.Hex("#ECEFF1"));
            return t;
        }

        private static Transform Sled(Transform parent)
        {
            var t = Art.Empty("Sled", parent).transform;
            Color wood = Art.Hex("#8D5A35"), runner = Art.Hex("#CFD8DC"), fur = Pick("#F1E3C6", "#B0BEC5", "#8D6E63");
            for (int s = -1; s <= 1; s += 2)
            {
                Box(t, new Vector3(s * 0.55f, 0.06f, 0f), new Vector3(0.1f, 0.08f, 2.5f), runner);
                Box(t, new Vector3(s * 0.55f, 0.25f, 1.32f), new Vector3(0.1f, 0.08f, 0.45f), runner, new Vector3(-55, 0, 0));
                for (int k = -1; k <= 1; k++) Box(t, new Vector3(s * 0.55f, 0.22f, k * 0.8f), new Vector3(0.08f, 0.3f, 0.08f), wood);
            }
            Box(t, new Vector3(0, 0.42f, -0.05f), new Vector3(1.3f, 0.12f, 2.2f), wood);
            Box(t, new Vector3(0, 0.65f, -1.05f), new Vector3(1.3f, 0.45f, 0.1f), wood);
            Box(t, new Vector3(0.6f, 0.62f, -0.05f), new Vector3(0.08f, 0.32f, 2.0f), wood);
            Box(t, new Vector3(-0.6f, 0.62f, -0.05f), new Vector3(0.08f, 0.32f, 2.0f), wood);
            // Fur blanket and a bundle of crates.
            Box(t, new Vector3(0, 0.55f, 0.35f), new Vector3(1.1f, 0.14f, 1.0f), fur);
            Box(t, new Vector3(0, 0.7f, -0.6f), new Vector3(0.7f, 0.45f, 0.55f), Art.Hex("#A1887F"));
            Rider(t, new Vector3(0, 0.5f, 0.2f), Art.Hex(RegionProfile.Current.Dye), fur);
            return t;
        }

        private static Transform SteamCart(Transform parent)
        {
            var t = Art.Empty("SteamCart", parent).transform;
            Color iron = Art.Hex("#3E3A39"), rust = Art.Hex("#8C3B1F"), brass = Art.Hex("#C9A227"), glow = Art.Hex("#FF6D00");
            for (int s = -1; s <= 1; s += 2)
            {
                Wheel(t, new Vector3(s * 0.62f, 0.38f, 0.75f), 0.38f, 0.18f, iron, brass);
                Wheel(t, new Vector3(s * 0.62f, 0.45f, -0.7f), 0.45f, 0.2f, iron, brass);
            }
            Box(t, new Vector3(0, 0.75f, 0f), new Vector3(1.1f, 0.5f, 2.3f), rust);
            Box(t, new Vector3(0, 0.62f, 0f), new Vector3(1.16f, 0.1f, 2.36f), iron);
            // Boiler drum up front, chimney with smoke and an ember-glow firebox.
            Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 1.25f, 0.55f), new Vector3(0.8f, 0.55f, 0.8f), iron, new Vector3(90, 0, 0));
            Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 1.25f, 1.1f), new Vector3(0.84f, 0.04f, 0.84f), brass, new Vector3(90, 0, 0));
            Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 1.95f, 0.75f), new Vector3(0.22f, 0.4f, 0.22f), iron);
            Box(t, new Vector3(0, 0.82f, 1.17f), new Vector3(0.5f, 0.22f, 0.04f), glow);
            Art.Particles(t, new Vector3(0, 2.4f, 0.75f), new Color(0.35f, 0.33f, 0.32f, 0.8f), 10f, 0.5f, 0.9f, 1.4f, -0.05f);
            Art.Particles(t, new Vector3(0, 0.85f, 1.2f), glow, 6f, 0.12f, 0.4f, 0.5f, -0.2f);
            Box(t, new Vector3(0, 1.08f, -0.6f), new Vector3(0.9f, 0.16f, 0.8f), Art.Hex("#5D4037"));
            Rider(t, new Vector3(0, 1.0f, -0.6f), Art.Hex("#4E342E"), iron);
            return t;
        }

        private static Transform Buggy(Transform parent)
        {
            var t = Art.Empty("DuneBuggy", parent).transform;
            Color paint = Pick("#E9C46A", "#F4A261", "#E76F51", "#2A9D8F"), frame = Art.Hex("#2F2F2F"), tyre = Art.Hex("#212121");
            for (int s = -1; s <= 1; s += 2)
            {
                Wheel(t, new Vector3(s * 0.7f, 0.42f, 0.85f), 0.42f, 0.32f, tyre, Art.Hex("#BDBDBD"));
                Wheel(t, new Vector3(s * 0.72f, 0.48f, -0.8f), 0.48f, 0.38f, tyre, Art.Hex("#BDBDBD"));
            }
            Box(t, new Vector3(0, 0.62f, 0.05f), new Vector3(1.0f, 0.3f, 2.2f), paint);
            Box(t, new Vector3(0, 0.78f, 0.85f), new Vector3(0.95f, 0.22f, 0.7f), paint, new Vector3(10, 0, 0));
            // Roll cage.
            for (int s = -1; s <= 1; s += 2)
            {
                Box(t, new Vector3(s * 0.45f, 1.25f, -0.55f), new Vector3(0.07f, 0.95f, 0.07f), frame);
                Box(t, new Vector3(s * 0.45f, 1.2f, 0.2f), new Vector3(0.07f, 0.9f, 0.07f), frame, new Vector3(-20, 0, 0));
                Box(t, new Vector3(s * 0.45f, 1.7f, -0.15f), new Vector3(0.07f, 0.07f, 0.85f), frame);
            }
            Box(t, new Vector3(0, 1.7f, -0.55f), new Vector3(0.97f, 0.07f, 0.07f), frame);
            Box(t, new Vector3(0, 1.62f, 0.3f), new Vector3(0.97f, 0.07f, 0.07f), frame);
            Box(t, new Vector3(0, 0.95f, -1.0f), new Vector3(0.6f, 0.35f, 0.3f), Art.Hex("#795548"));
            Rider(t, new Vector3(0, 0.72f, -0.3f), Art.Hex("#F5F0E1"), Art.Hex("#E9C46A"));
            return t;
        }

        // Kenney cart with a cloth canopy (desert) or an arched cover (peak).
        private static Transform CanopyCart(Transform parent, Color cloth)
        {
            var t = Art.Empty("CanopyCart", parent).transform;
            Art.Model("Kenney/Town/cart", t, Vector3.zero, 2.5f, 90f, true);
            for (int s = -1; s <= 1; s += 2)
                for (int k = -1; k <= 1; k += 2)
                    Box(t, new Vector3(s * 0.55f, 1.3f, k * 0.8f), new Vector3(0.06f, 1.2f, 0.06f), Art.Hex("#6D4C41"));
            Box(t, new Vector3(0, 1.92f, 0f), new Vector3(1.35f, 0.07f, 1.9f), cloth);
            for (int i = -2; i <= 2; i++) Box(t, new Vector3(0, 1.85f, i * 0.4f), new Vector3(1.38f, 0.1f, 0.08f), Color.Lerp(cloth, Color.white, 0.5f));
            Rider(t, new Vector3(0, 0.75f, 0.45f), Art.Hex("#F5F0E1"), cloth);
            return t;
        }

        private static Transform CoveredWagon(Transform parent)
        {
            var t = Art.Empty("CoveredWagon", parent).transform;
            Color wood = Art.Hex("#6D4C41"), cover = Pick("#EDE7F6", "#D1C4E9", "#FFF8E1"), trim = Art.Hex(RegionProfile.Current.Dye);
            for (int s = -1; s <= 1; s += 2)
            {
                Wheel(t, new Vector3(s * 0.68f, 0.42f, 0.75f), 0.42f, 0.12f, wood, Art.Hex("#3E2723"));
                Wheel(t, new Vector3(s * 0.68f, 0.5f, -0.75f), 0.5f, 0.12f, wood, Art.Hex("#3E2723"));
            }
            Box(t, new Vector3(0, 0.75f, 0f), new Vector3(1.2f, 0.36f, 2.2f), wood);
            // Arched cloth cover from a half-sunk cylinder, with ribs in the region colour.
            Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 1.0f, -0.15f), new Vector3(1.2f, 0.85f, 1.25f), cover, new Vector3(90, 0, 0));
            for (int i = -1; i <= 1; i++)
                Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 1.0f, -0.15f + i * 0.7f), new Vector3(1.24f, 0.05f, 1.29f), trim, new Vector3(90, 0, 0));
            Box(t, new Vector3(0, 1.05f, 0.85f), new Vector3(1.0f, 0.12f, 0.35f), wood);
            Rider(t, new Vector3(0, 1.0f, 0.85f), trim, Art.Hex("#4A148C"));
            return t;
        }
    }
}
