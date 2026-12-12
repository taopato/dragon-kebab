using UnityEngine;

namespace DragonKebab
{
    public static class RegionalArt
    {
        public static void Weapon(Transform hand, int tier, RegionTheme theme)
        {
            string model = theme switch
            {
                RegionTheme.Ice => tier == 3 ? "Sword_Golden" : "Sword",
                RegionTheme.Fire => tier == 0 ? "Axe_Small" : "Axe_Double",
                RegionTheme.Desert => tier < 2 ? "Axe_Small" : "Sword_Golden",
                _ => tier < 2 ? "Axe_Small" : "Axe_Double"
            };
            Color dye = theme switch
            {
                RegionTheme.Ice => Art.Hex("#AEEBFF"),
                RegionTheme.Fire => Art.Hex("#FFA573"),
                RegionTheme.Desert => Art.Hex("#F8D58A"),
                _ => Art.Hex("#CBB8FF")
            };
            float height = Balance.RegionalWeaponBaseHeight + tier * Balance.RegionalWeaponTierHeight;
            var weapon = Art.Model("Weapons/" + model, hand, new Vector3(0f, -0.12f, 0f), height);
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", Color.Lerp(Color.white, dye, 0.65f));
            tint.SetColor("_Color", Color.Lerp(Color.white, dye, 0.65f));
            foreach (var renderer in weapon.GetComponentsInChildren<Renderer>())
                renderer.SetPropertyBlock(tint);

            Vector3 accent = new Vector3(0f, height * 0.36f, -0.065f);
            var jewel = Art.Empty("Regional weapon inlay", hand, accent).transform;
            var shape = theme == RegionTheme.Fire ? new Vector3(0.14f, 0.23f, 0.08f)
                : theme == RegionTheme.Desert ? new Vector3(0.21f, 0.11f, 0.10f)
                : new Vector3(0.15f, 0.18f, 0.09f);
            Art.Prim(PrimitiveType.Sphere, jewel, Vector3.zero, shape, dye, new Vector3(0f, 0f, 27f), false);
            Art.Prim(PrimitiveType.Sphere, jewel, new Vector3(-0.025f, 0.04f, -0.04f),
                new Vector3(0.045f, 0.053f, 0.018f), Color.Lerp(dye, Color.white, 0.65f), default, false);
        }

        public static Transform Specialty(Transform parent, Vector3 position, RegionTheme theme, float scale)
        {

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
                case RegionTheme.Forest:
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
