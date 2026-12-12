using UnityEngine;

namespace DragonKebab
{
    public static class RegionalArt
    {
        public static void Weapon(Transform hand, int tier, RegionTheme theme)
        {
            Color steel = theme == RegionTheme.Ice ? Art.Hex("#AAEDFA") : theme == RegionTheme.Fire
                ? Art.Hex("#F19350") : theme == RegionTheme.Desert ? Art.Hex("#E9C477") : Art.Hex("#C0A9EE");
            Color shaft = Art.Hex("#382B2A");
            float power = 0.8f + 0.12f * tier;
            Art.Prim(PrimitiveType.Cylinder, hand, new Vector3(0f, 0.15f, 0f), new Vector3(0.095f, 0.30f * power, 0.095f), shaft);
            Art.Prim(PrimitiveType.Cylinder, hand, new Vector3(0f, 0.38f * power, 0f), new Vector3(0.14f, 0.065f, 0.14f), steel);

            if (theme == RegionTheme.Ice)
            {
                Art.Prim(PrimitiveType.Cube, hand, new Vector3(0f, 0.62f * power, 0f), new Vector3(0.16f, 0.55f * power, 0.12f), steel);
                Art.Prim(PrimitiveType.Cube, hand, new Vector3(0f, 0.91f * power, 0f), new Vector3(0.145f, 0.145f, 0.112f), steel, new Vector3(0, 0, 45));
            }
            else if (theme == RegionTheme.Fire)
            {
                Art.Prim(PrimitiveType.Cube, hand, new Vector3(0.09f, 0.58f * power, 0f), new Vector3(0.29f, 0.51f * power, 0.12f), steel);
                Art.Prim(PrimitiveType.Cube, hand, new Vector3(0.215f, 0.59f * power, 0f), new Vector3(0.08f, 0.52f * power, 0.095f), Art.Hex("#FFDD8C"));
            }
            else if (theme == RegionTheme.Desert)
            {
                for (int i = 0; i < 4; i++)
                    Art.Prim(PrimitiveType.Cube, hand, new Vector3(i * i * 0.012f, (0.43f + i * 0.145f) * power, 0f),
                        new Vector3(0.14f, 0.225f * power, 0.092f), steel, new Vector3(0, 0, -i * 13f));
            }
            else
            {
                Art.Prim(PrimitiveType.Cube, hand, new Vector3(0f, 0.60f * power, 0f), new Vector3(0.55f * power, 0.23f, 0.23f), steel);
                Art.Prim(PrimitiveType.Cube, hand, new Vector3(0.27f * power, 0.60f * power, 0f), new Vector3(0.08f, 0.27f, 0.27f), Art.Hex("#DED2FF"));
            }
        }

        public static Transform Specialty(Transform parent, Vector3 position, RegionTheme theme, float scale)
        {
            if (theme == RegionTheme.Forest) return ItemFactory.AdanaSkewer(parent, position);
            var dish = Art.Empty("Regional dish", parent, position).transform;
            dish.localScale = Vector3.one * scale;
            switch (theme)
            {
                case RegionTheme.Ice:
                    Art.Model("Kenney/Food/skewerVegetables", dish, Vector3.zero, 0.57f, 25f, true);
                    break;
                case RegionTheme.Fire:
                    var wrap = Art.Model("Kenney/Food/bread", dish, Vector3.zero, 0.39f, 27f, true);
                    wrap.transform.localScale = new Vector3(0.72f, 1f, 1.47f);
                    Art.Model("Kenney/Food/meatSausage", dish, new Vector3(0.09f, 0.07f, 0f), 0.35f, 25f, true);
                    break;
                case RegionTheme.Desert:
                    Flatbread(dish);
                    break;
                case RegionTheme.Peak:
                    Art.Model("Kenney/Food/meatRibs", dish, Vector3.zero, 0.5f, 35f, true);
                    break;
            }
            return dish;
        }

        private static void Flatbread(Transform dish)
        {
            Art.Prim(PrimitiveType.Cylinder, dish, Vector3.zero, new Vector3(0.48f, 0.035f, 0.42f), Art.Hex("#EABD7A"));
            Art.Prim(PrimitiveType.Cylinder, dish, Vector3.up * 0.026f, new Vector3(0.42f, 0.022f, 0.36f), Art.Hex("#AD5A38"));
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 2.4f;
                Art.Prim(PrimitiveType.Cube, dish, new Vector3(Mathf.Cos(angle) * 0.12f, 0.05f, Mathf.Sin(angle) * 0.12f),
                    new Vector3(0.044f, 0.015f, 0.034f), Art.Hex("#43834E"));
            }
        }
    }
}
