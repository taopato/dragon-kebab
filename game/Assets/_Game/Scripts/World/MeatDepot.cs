using UnityEngine;

namespace DragonKebab
{
    public sealed class MeatDepot : MonoBehaviour
    {
        public ItemStack Stock;
        public Zone InZone, OutZone;
        public int Delivered { get; private set; }
        public int Supplied { get; private set; }

        public static MeatDepot Create(Transform parent)
        {
            var root = Art.Empty("Meat depot", parent, Balance.DepotPosition);
            var depot = root.AddComponent<MeatDepot>();
            var icon = IconMaker.Render("Kenney/Food/meatRaw", 30f, 15f);
            VillageArt.MarketStall(root.transform, "depot.sign", Art.Hex("#435D62"), icon);
            VillageNavigation.Block(root.transform, Balance.CounterFootprint.x, Balance.CounterFootprint.y);

            depot.Stock = Art.Empty("Raw meat", root.transform, new Vector3(0f, 0.98f, 0.05f)).AddComponent<ItemStack>();
            depot.Stock.AnyType = false;
            depot.Stock.Accepts = ItemType.Meat;
            depot.Stock.Columns = 5;
            depot.Stock.Rows = 2;
            depot.Stock.CellX = 0.51f;
            depot.Stock.CellZ = 0.52f;
            depot.Stock.Capacity = Balance.DepotCapacity + Balance.DepotCapacityPerLevel * Game.I.Save.GetLevel("depot");
            depot.InZone = Zone.Create(ZoneKind.DepotIn, root.transform, Balance.DepotInputOffset,
                depot.Stock, ItemType.Meat, Art.Hex("#F4AD66"));
            depot.OutZone = Zone.Create(ZoneKind.DepotOut, root.transform, Balance.DepotOutputOffset,
                depot.Stock, ItemType.Meat, Art.Hex("#BAD797"));
            return depot;
        }

        public void Receive(ItemStack carrier)
        {
            if (!carrier.TransferTo(Stock, ItemType.Meat)) return;
            InZone.MarkOccupied();
            Delivered++;
        }

        public void Supply(Grill grill, ItemStack carrier)
        {
            if (!carrier.TransferTo(grill.Input, ItemType.Meat)) return;
            grill.InZone.MarkOccupied();
            Supplied++;
        }
    }
}