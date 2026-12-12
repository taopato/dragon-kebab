using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    // Kebab stall with separate product displays, a customer queue and a money pile.
    public sealed class Counter : MonoBehaviour, IBurnable
    {
        public ItemStack Display, AdanaDisplay, AyranDisplay, MoneyPile;
        public Zone StockZone, RegisterZone, MoneyZone;
        public Transform Cashier;
        public static float CashierSkill = 1f;   // crew upgrade
        public bool SellsAyran;
        public int Sold;
        public int AdanaSold { get; private set; }
        public int MultiOrders { get; private set; }
        public int VipServed { get; private set; }
        private int guestsUntilVip = Balance.FirstVipGuests;

        internal bool InviteVip()
        {
            if (!Game.I.Tutorial.IsComplete || !Game.I.Unlocks.IsUnlocked("cashier")
                || Time.time < Balance.TutorialPatienceTime || --guestsUntilVip > 0) return false;
            guestsUntilVip = Balance.VipGuestInterval;
            return true;
        }
        public readonly List<Customer> Queue = new List<Customer>();

        private bool firstCustomer = true;
        private float spawnTimer = 1f;
        private float serveTimer;
        private float burnUntil;
        private ParticleSystem fire;
        private Vector3 queueStart;

        public Vector3 Position => transform.position;
        public bool Burning => Time.time < burnUntil;
        public bool Active => isActiveAndEnabled;
        public bool Serving => !Burning && (RegisterZone.PlayerPresent || RegisterZone.ActorPresent(Cashier));
        public bool HasOrderToServe
        {
            get
            {
                if (Queue.Count == 0) return false;
                var front = Queue[0];
                return CanServe(front);
            }
        }
        public bool OrderNeeds(ItemType product)
        {
            if (Queue.Count == 0) return false;
            var front = Queue[0];
            return front.WantsProduct(product) > DisplayFor(product).Count;
        }

        public Vector3 QueueSlot(int i) => queueStart + (i < 2 ? new Vector3(0, 0, -1.2f * i) : new Vector3(-1.25f * (i - 1) * RegionProfile.Current.RoadSide, 0, -1.2f));
        public Vector3 ExitPoint => transform.position + new Vector3(-9f * RegionProfile.Current.RoadSide, 0, -9f);

        public static Counter Create(Transform parent, Vector3 pos)
        {
            var root = Art.Empty("Counter", parent, pos);
            var c = root.AddComponent<Counter>();
            VillageArt.MarketStall(root.transform, "market.sign", Art.Hex(RegionProfile.Current.Dye));
            VillageNavigation.Block(root.transform, Balance.CounterFootprint.x, Balance.CounterFootprint.y);
            c.Display = Art.Empty("Display", root.transform, new Vector3(-0.35f, 0.98f, -0.25f)).AddComponent<ItemStack>();
            c.Display.AnyType = false; c.Display.Accepts = ItemType.Kebab; c.Display.Capacity = Balance.CounterCap;
            c.Display.Columns = 3; c.Display.Rows = 1; c.Display.CellX = 0.5f;
            c.AdanaDisplay = Art.Empty("AdanaDisplay", root.transform, new Vector3(-0.35f, 0.98f, 0.35f)).AddComponent<ItemStack>();
            c.AdanaDisplay.AnyType = false; c.AdanaDisplay.Accepts = ItemType.Adana; c.AdanaDisplay.Capacity = 0;
            c.AdanaDisplay.Columns = 3; c.AdanaDisplay.Rows = 1; c.AdanaDisplay.CellX = 0.5f;
            c.AyranDisplay = Art.Empty("AyranDisplay", root.transform, new Vector3(0.95f, 0.98f, -0.25f)).AddComponent<ItemStack>();
            c.AyranDisplay.AnyType = false; c.AyranDisplay.Accepts = ItemType.Ayran; c.AyranDisplay.Capacity = 0;
            c.AyranDisplay.Columns = 2; c.AyranDisplay.Rows = 1; c.AyranDisplay.CellX = 0.34f;
            c.queueStart = pos + new Vector3(0, 0, -2.0f);

            c.StockZone = Zone.Create(ZoneKind.CounterStock, parent, pos + new Vector3(0, 0, 1.75f), c.Display, ItemType.Kebab, Art.Hex("#4FC3F7"));
            c.StockZone.Counter = c;
            c.StockZone.Stack2 = c.AyranDisplay;
            c.StockZone.Item2 = ItemType.Ayran;
            c.RegisterZone = Zone.Create(ZoneKind.Register, root.transform, new Vector3(1.8f, 0, -0.92f), null, ItemType.Kebab, Art.Hex("#BCE7A2"), Balance.RegisterHalf);
            c.RegisterZone.Counter = c;
            var money = Art.Empty("MoneyPile", parent, pos + new Vector3(-2.7f, 0, 1.2f));
            var shadow = Art.Decal(money.transform, Vector3.zero, 2.0f, Sprites.SoftShadow, Color.white);
            c.MoneyPile = Art.Empty("Pile", money.transform, new Vector3(0, 0.02f, 0)).AddComponent<ItemStack>();
            StackShadow.Attach(shadow, c.MoneyPile);
            c.MoneyPile.AnyType = false; c.MoneyPile.Accepts = ItemType.Money; c.MoneyPile.Capacity = 600;
            c.MoneyPile.Columns = 2; c.MoneyPile.Rows = 3; c.MoneyPile.CellX = 0.56f; c.MoneyPile.CellZ = 0.34f;
            c.MoneyZone = Zone.Create(ZoneKind.Money, parent, money.transform.position, c.MoneyPile, ItemType.Money, Art.Hex("#AED581"), Balance.MoneyZoneRadius);
            c.fire = Art.Particles(root.transform, new Vector3(0, 1.4f, 0), new Color(1f, 0.45f, 0.1f, 0.9f), 0f, 0.8f, 1.6f, 0.7f, -0.3f);
            return c;
        }

        public void EnableAyran()
        {
            SellsAyran = true;
            AyranDisplay.Capacity = Balance.CounterAyranShelf;
        }

        public void EnableAdana() => AdanaDisplay.Capacity = Balance.CounterCap;

        public ItemStack DisplayFor(ItemType product) => product switch
        {
            ItemType.Adana => AdanaDisplay,
            ItemType.Ayran => AyranDisplay,
            _ => Display
        };

        public bool CanReceive(ItemStack back)
            => (!Display.IsFull && back.CountOf(ItemType.Kebab) > 0)
                || (!AdanaDisplay.IsFull && back.CountOf(ItemType.Adana) > 0)
                || (!AyranDisplay.IsFull && back.CountOf(ItemType.Ayran) > 0);

        public int AvailableAdana()
        {
            // A knight only orders Adana when the whole order can be reserved.
            int available = AdanaDisplay.Count;
            foreach (var customer in Queue)
                available -= customer.WantsProduct(ItemType.Adana);
            return available;
        }

        private void OnEnable() { if (!Grill.Targets.Contains(this)) Grill.Targets.Add(this); }
        private void OnDisable() { Grill.Targets.Remove(this); }

        public void Douse() => burnUntil = 0f;

        // A desert caravan takes the next free place in the line, ahead of ordinary walk-ins.
        public bool CaravanWaiting;

        public void Burn(float seconds)
        {
            burnUntil = Time.time + seconds;
            Sfx.PlayAt(transform.position, Sfx.Whoosh, 0.5f, 0.7f);
        }

        // Pays an order into a money pile as bills flying from the buyer.
        public static int Pay(ItemStack pile, Vector3 from, int count, int ayrans, int tip, float patienceRatio, ItemType dish = ItemType.Kebab, int specialty = 0)
        {
            var game = Game.I;
            game.FinishOrder(patienceRatio);
            int basePrice = Balance.OrderValue(dish, count, ayrans, 0, game.KebabPrice, specialty);
            game.Save.RecordOfflineSale(basePrice);
            game.DrinksServed += ayrans;
            int total = Balance.OrderPayment(basePrice, tip, patienceRatio, game.HappyStreak, game.IncomeMultiplier);
            if (patienceRatio > Balance.FastServiceRatio) game.RecordFastService();
            if (patienceRatio > Balance.FastServiceRatio)
                game.Hud.Float(from + Vector3.up * 2f, Loc.T("customer.fast"), Art.Hex("#FFE092"), 0.8f);
            foreach (int bill in Balance.Bills(total))
                pile.Add(ItemFactory.Get(ItemType.Money, from + Vector3.up * 1.2f, bill), true, 1.2f);
            Sfx.PlayAt(from, Sfx.Coin, 0.5f, 0.9f);
            return total;
        }

        private void LateUpdate()
        {
            var fe = fire.emission;
            fe.rateOverTime = Burning ? 30f : 0f;

            if (CaravanWaiting && Queue.Count < RegionProfile.Current.Queue)
            {
                CaravanWaiting = false;
                Queue.Add(Customer.Spawn(this, Queue.Count, true));
                Desert.Announce();
            }
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f && Queue.Count < RegionProfile.Current.Queue)
            {
                float variance = Balance.CustomerSpawnVariance;
                spawnTimer = Balance.CustomerInterval / Balance.PopularityFactor(Game.I.Popularity)
                    * Random.Range(1f - variance, 1f + variance);
                Queue.Add(Customer.Spawn(this, Queue.Count, firstOrder: firstCustomer && Regions.PlayingIndex == 0));
                firstCustomer = false;
            }

            if (Queue.Count == 0) return;
            Customer front = Queue[0];
            if (!front.AtCounter || !Serving || !CanServe(front)) return;
            serveTimer -= Time.deltaTime * Balance.SaleRate(RegisterZone.PlayerPresent, RegisterZone.ActorPresent(Cashier))
                * (RegisterZone.ActorPresent(Cashier) ? CashierSkill : 1f);
            if (serveTimer > 0f) return;
            serveTimer = Balance.ServeInterval;
            ItemStack display = DisplayFor(front.Dish);
            if (front.Wants > 0 && !display.IsEmpty) front.Receive(display.TakeTop());
            else if (front.WantsSpecial > 0 && !AdanaDisplay.IsEmpty) front.Receive(AdanaDisplay.TakeTop());
            else if (front.WantsAyran > 0 && !AyranDisplay.IsEmpty) front.Receive(AyranDisplay.TakeTop());
            if (!front.Completed) return;
            Pay(MoneyPile, front.transform.position, front.Order, front.AyranOrder, front.Tip, front.PatienceRatio, front.Dish,
                front.SpecialOrder);
            Sold += front.Order + front.SpecialOrder;
            if (front.Dish == ItemType.Kebab) Game.I.RecordKebabSale(front.Order);
            AdanaSold += (front.Dish == ItemType.Adana ? front.Order : 0) + front.SpecialOrder;
            if (front.Multi) MultiOrders++;
            if (front.Vip) VipServed++;
            if (front.Caravan) Game.I.Quests?.Count(QuestKind.Caravan, 1);
            Remove(front, false);
        }

        private bool CanServe(Customer customer)
        {
            if (customer.Multi && !customer.ServedAny)
                return Display.Count >= customer.WantsProduct(ItemType.Kebab)
                    && AdanaDisplay.Count >= customer.WantsProduct(ItemType.Adana)
                    && AyranDisplay.Count >= customer.WantsAyran;
            return (customer.Wants > 0 && !DisplayFor(customer.Dish).IsEmpty)
                || (customer.WantsSpecial > 0 && !AdanaDisplay.IsEmpty)
                || (customer.WantsAyran > 0 && !AyranDisplay.IsEmpty);
        }

        public void Lose(Customer customer)
        {
            Game.I.LoseOrder(customer.transform.position);
            Remove(customer, true);
        }

        private void Remove(Customer customer, bool angry)
        {
            int index = Queue.IndexOf(customer);
            if (index < 0) return;
            customer.Leave(angry);
            Queue.RemoveAt(index);
            for (int i = index; i < Queue.Count; i++) Queue[i].MoveToSlot(i);
        }
    }
}
