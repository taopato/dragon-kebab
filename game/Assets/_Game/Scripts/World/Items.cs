using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    public enum ItemType { Meat, Kebab, Money, Ayran, Adana, Wood, Dough }

    public sealed class Item : MonoBehaviour
    {
        public ItemType Type;
        public int Value;

        public static float Height(ItemType t) => t switch
        {
            ItemType.Meat => 0.2f,
            ItemType.Kebab or ItemType.Adana => 0.15f,
            ItemType.Ayran => 0.34f,
            ItemType.Wood => 0.19f,
            _ => 0.11f
        };
    }

    // Pools the stackable item visuals.
    public static class ItemFactory
    {
        private static readonly Dictionary<ItemType, Stack<Item>> pool = new Dictionary<ItemType, Stack<Item>>();
        private static Transform poolRoot;

        public static Item Get(ItemType type, Vector3 worldPos, int value = 0)
        {
            if (!pool.TryGetValue(type, out Stack<Item> stack)) pool[type] = stack = new Stack<Item>();
            Item item = null;
            while (stack.Count > 0 && item == null) item = stack.Pop();
            if (item == null) item = Build(type);
            item.gameObject.SetActive(true);
            item.transform.SetParent(null);
            item.transform.position = worldPos;
            item.transform.rotation = Quaternion.identity;
            item.transform.localScale = Vector3.one;
            item.Value = value;
            return item;
        }

        public static void Release(Item item)
        {
            if (item == null) return;
            Tween.Kill(item.transform);
            if (poolRoot == null) poolRoot = new GameObject("ItemPool").transform;
            item.transform.SetParent(poolRoot, false);
            item.gameObject.SetActive(false);
            if (!pool.TryGetValue(item.Type, out Stack<Item> stack)) pool[item.Type] = stack = new Stack<Item>();
            stack.Push(item);
        }

        private static Item Build(ItemType type)
        {
            var root = new GameObject(type.ToString());
            var item = root.AddComponent<Item>();
            item.Type = type;
            switch (type)
            {
                case ItemType.Meat:
                    Art.Model("Kenney/Food/meatRaw", root.transform, Vector3.zero, 0.5f, 0f, true);
                    break;
                case ItemType.Kebab:
                    var plate = Art.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.02f, 0), new Vector3(0.5f, 0.02f, 0.5f), Art.Hex("#F4EEE0"));
                    plate.name = "Plate";
                    var sk = Art.Model("Kenney/Food/skewer", root.transform, new Vector3(0, 0.05f, 0), 0.62f, 35f, true);
                    sk.transform.localScale = new Vector3(1.25f, 1.6f, 1.25f);
                    break;
                case ItemType.Adana:
                    Art.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.02f, 0), new Vector3(0.5f, 0.02f, 0.5f), Art.Hex("#F4EEE0"));
                    RegionalArt.Specialty(root.transform, new Vector3(0, 0.1f, 0), RegionProfile.Theme, 1f).localRotation = Quaternion.Euler(0, 35f, 0);
                    break;
                case ItemType.Ayran:
                    string cupModel = RegionProfile.Theme switch
                    {
                        RegionTheme.Fire => "sodaGlass",
                        RegionTheme.Desert => "glass",
                        RegionTheme.Peak => "glass",
                        _ => "cup"
                    };
                    var cup = Art.Model("Kenney/Food/" + cupModel, root.transform, Vector3.zero, 0.34f);
                    foreach (var r in cup.GetComponentsInChildren<MeshRenderer>())
                    {
                        var mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++) mats[i] = Art.Lit(i == 0 ? Art.Hex("#F7F4EC") : Art.Hex(RegionProfile.Current.Dye));
                        r.sharedMaterials = mats;
                    }
                    Art.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.335f, 0), new Vector3(0.24f, 0.01f, 0.24f), Art.Hex("#FFFFFF"));
                    break;
                case ItemType.Dough:
                    Art.Prim(PrimitiveType.Sphere, root.transform, Vector3.up * 0.06f,
                        new Vector3(0.25f, 0.12f, 0.25f), Art.Hex("#F6DBA5"));
                    break;
                case ItemType.Wood:
                    // A split log lying across the back: bark body, pale cut ends with a ring.
                    var log = Art.Empty("Log", root.transform, new Vector3(0, 0.1f, 0)).transform;
                    log.localRotation = Quaternion.Euler(0, 0, 90f);
                    Art.Prim(PrimitiveType.Cylinder, log, Vector3.zero, new Vector3(0.19f, 0.27f, 0.19f), Art.Hex("#7A4A2A"));
                    for (int e = -1; e <= 1; e += 2)
                    {
                        Art.Prim(PrimitiveType.Cylinder, log, new Vector3(0, e * 0.27f, 0), new Vector3(0.165f, 0.012f, 0.165f), Art.Hex("#E9C48E"), default, false);
                        Art.Prim(PrimitiveType.Cylinder, log, new Vector3(0, e * 0.278f, 0), new Vector3(0.07f, 0.008f, 0.07f), Art.Hex("#C08A52"), default, false);
                    }
                    Art.Prim(PrimitiveType.Cube, log, new Vector3(0.09f, 0.05f, 0), new Vector3(0.03f, 0.2f, 0.06f), Art.Hex("#5E371D"), default, false);
                    break;
                case ItemType.Money:
                    Art.Prim(PrimitiveType.Cube, root.transform, new Vector3(0, 0.05f, 0), new Vector3(0.52f, 0.1f, 0.3f), Art.Hex("#58B947"));
                    Art.Prim(PrimitiveType.Cube, root.transform, new Vector3(0, 0.05f, 0), new Vector3(0.12f, 0.104f, 0.304f), Art.Hex("#E8F5C8"));
                    break;
            }
            return item;
        }

        public static Transform AdanaSkewer(Transform parent, Vector3 pos)
        {
            var skewer = Art.Empty("Adana Skewer", parent, pos).transform;
            Art.Prim(PrimitiveType.Cube, skewer, Vector3.zero, new Vector3(0.64f, 0.026f, 0.035f), Art.Hex("#B8864B"));
            for (int i = 0; i < 4; i++)
                Art.Prim(PrimitiveType.Sphere, skewer, new Vector3(-0.17f + i * 0.085f, 0, 0),
                    new Vector3(0.16f, 0.1f, 0.13f), Art.Hex(i % 2 == 0 ? "#A63823" : "#BA472A"));
            return skewer;
        }
    }
}
