using UnityEngine;

namespace DragonKebab
{
    public sealed class DoughBench : MonoBehaviour
    {
        private ItemStack stock, oven;
        private float nextDough, nextTransfer;

        public static void Create(Grill grill)
        {
            var root = Art.Empty("Dough bench", grill.transform.parent, grill.Position + Balance.DoughBenchOffset);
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
            Art.Model("Kenney/Town/stallBench", root.transform, Vector3.zero, 1.3f, 0f, true);
            Art.Model("Kenney/Food/fryingPan", root.transform, new Vector3(-0.28f, 0.82f, 0.12f), 0.5f, 15f, true);
            var sign = Ui.WorldCanvas(root.transform, Vector3.up * 1.45f, new Vector2(210, 48), 0.008f);
            sign.gameObject.AddComponent<Billboard>();
            Ui.Outline(Ui.Label(sign.transform, Loc.T("dough.sign"), 29, Color.white, Vector2.zero, new Vector2(210, 48)), Art.Hex("#443A31"), 2f);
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
