using UnityEngine;

namespace DragonKebab
{
    public sealed class DoughBench : MonoBehaviour
    {
        private ItemStack stock, oven;
        private float nextDough, nextTransfer;

        public static void Create(Grill grill)
        {
            var root = Art.Empty("Dough bench", grill.transform.parent, grill.transform.TransformPoint(Balance.DoughBenchOffset));
            root.transform.rotation = grill.transform.rotation;
            var bench = root.AddComponent<DoughBench>();
            bench.oven = grill.Dough;
            bench.stock = Art.Empty("Prepared dough", root.transform, new Vector3(0.28f, 0.84f, -0.12f)).AddComponent<ItemStack>();
            bench.stock.AnyType = false;
            bench.stock.Accepts = ItemType.Dough;
            bench.stock.Capacity = Balance.DoughCapacity;
            bench.stock.Columns = 2;
            bench.stock.CellX = 0.32f;
            bench.stock.CellZ = 0.32f;
            VillageNavigation.Block(root.transform, Balance.DoughBenchFootprint.x, Balance.DoughBenchFootprint.y);
            VillageArt.DoughTable(root.transform);
            Art.Model("Kenney/Town/stallBench", root.transform, new Vector3(0f, 0f, 0.57f), 1.3f, 0f, true);
            var flour = Art.Hex("#E0BC91");
            Art.Prim(PrimitiveType.Sphere, root.transform, new Vector3(-0.43f, 0.87f, 0.11f),
                new Vector3(0.46f, 0.45f, 0.42f), flour);
            Art.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(-0.43f, 1.10f, 0.11f),
                new Vector3(0.16f, 0.033f, 0.16f), Art.Hex("#8C623F"));
            Art.Model("Kenney/Food/plate", root.transform, new Vector3(0.30f, 0.78f, -0.11f), 0.54f, 0f, true);
            var sign = Ui.WorldCanvas(root.transform, Vector3.up * 1.67f, new Vector2(290, 64), 0.009f);
            sign.gameObject.AddComponent<Billboard>();
            var label = UiKit.Card(sign.transform, Vector2.zero, new Vector2(290, 64), UiKit.PaperRim, UiKit.RimLight,
                border: 4f, shadow: 5f);
            Ui.Label(label, Loc.T("dough.sign"), 39, UiKit.Parchment, Vector2.zero, new Vector2(270, 60));
        }

        private void Update()
        {
            if (Time.time >= nextDough && !stock.IsFull)
            {
                nextDough = Time.time + Balance.DoughTime;
                stock.Add(ItemFactory.Get(ItemType.Dough, stock.transform.position));
            }
            if (Time.time >= nextTransfer && stock.TransferTo(oven, ItemType.Dough))
                nextTransfer = Time.time + Balance.TransferInterval;
        }
    }
}
