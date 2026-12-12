using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    // Drive-thru lane along the south edge: cars queue at the service window, order big (kebab + ayran) and tip well.
    // The player (or a cook) drops food into the window zone; the front car takes what it needs.
    public sealed class DriveThru : MonoBehaviour
    {
        private static float WindowX => Side == 1 ? 4.6f : 6.6f;
        internal static int Side => RegionProfile.Current.RoadSide;
        internal static Vector3 Road(float x, float y, float z) => RegionProfile.Current.Road(x, y, z);
        internal static Vector3 Entry => Road(24f, 0f, LaneZ);
        internal static Vector3 Turn => Road(0.4f, 0f, LaneZ);
        public static Vector3 Window(Vector3 offset) => Road(WindowX + offset.x, offset.y, -10.4f + offset.z);
        public const float LaneZ = -12.6f;
        public ItemStack Tray, MoneyPile;
        public Zone WindowZone, MoneyZone;
        public readonly List<Car> Cars = new List<Car>();
        public int Served;
        public Transform Cashier;

        public bool OrderNeeds(ItemType product)
        {
            if (Cars.Count == 0) return false;
            var front = Cars[0];
            return (product == ItemType.Ayran ? front.WantsAyran : front.Wants) > Tray.CountOf(product);
        }
        private float spawnTimer = 3f, serveTimer;

        public static DriveThru Create(Transform parent)
        {
            var root = Art.Empty("DriveThru", parent);
            var d = root.AddComponent<DriveThru>();
            Color asphalt = Art.Hex("#777B73"), line = Art.Hex("#E1D5B8");
            // Lane from the east edge to the window, then down to the south.
            Art.Prim(PrimitiveType.Cube, root.transform, Road(12.5f, -0.46f, LaneZ), new Vector3(22f, 1f, 2.8f), asphalt).GetComponent<MeshRenderer>().receiveShadows = true;
            Art.Prim(PrimitiveType.Cube, root.transform, Road(0.4f, -0.46f, -19f), new Vector3(2.8f, 1f, 15.6f), asphalt);
            for (float x = 3f; x < 24f; x += 2.2f)
                Art.Prim(PrimitiveType.Cube, root.transform, Road(x, 0.045f, LaneZ), new Vector3(1.1f, 0.01f, 0.12f), line, default, false);
            for (float z = -15f; z > -27f; z -= 2.2f)
                Art.Prim(PrimitiveType.Cube, root.transform, Road(0.4f, 0.045f, z), new Vector3(0.12f, 0.01f, 1.1f), line, default, false);

            // Service kiosk with a window facing the lane.
            var kiosk = Art.Empty("Service kiosk", root.transform, Window(new Vector3(0, 0, 0.6f)));
            VillageArt.MarketStall(kiosk.transform, "drive.window", Art.Hex("#487469"));
            VillageNavigation.Block(kiosk.transform, Balance.CounterFootprint.x, Balance.CounterFootprint.y);
            var edge = Balance.RoadEdgeCenter;
            var curbPos = Road(edge.x, edge.y, edge.z);
            var curb = Art.Prim(PrimitiveType.Cube, root.transform, curbPos,
                new Vector3(Balance.RoadEdgeWidth, Balance.RoadEdgeDepth, Balance.RoadEdgeDepth), Art.Hex("#A89E8C"));
            VillageNavigation.Block(curb.transform.parent, Balance.RoadEdgeWidth, Balance.RoadEdgeDepth, curbPos);
            Art.Model("Kenney/Town/lantern", root.transform, Window(new Vector3(1.7f, 0, 0.9f)), 1.8f);

            d.Tray = Art.Empty("Tray", root.transform, Window(new Vector3(0, 0.98f, 0.35f))).AddComponent<ItemStack>();
            d.Tray.Capacity = 24; d.Tray.Columns = 4; d.Tray.Rows = 1; d.Tray.CellX = 0.45f;
            // Cars order mostly kebab: ayran may take only a few places so the tray never fills up with drinks.
            d.Tray.MaxOf = t => t == ItemType.Ayran ? Balance.DriveAyranShelf : d.Tray.Capacity;
            d.WindowZone = Zone.Create(ZoneKind.CounterStock, root.transform, Window(new Vector3(0, 0, 2.3f)), d.Tray, ItemType.Kebab, Art.Hex("#4FC3F7"));
            d.WindowZone.Stack2 = d.Tray;
            d.WindowZone.Item2 = ItemType.Ayran;

            var money = Art.Empty("DriveMoney", root.transform, Window(new Vector3(-2.6f, 0, 2.0f)));
            Art.Decal(money.transform, Vector3.zero, 2.0f, Sprites.SoftShadow, Color.white);
            d.MoneyPile = Art.Empty("Pile", money.transform, new Vector3(0, 0.02f, 0)).AddComponent<ItemStack>();
            d.MoneyPile.AnyType = false; d.MoneyPile.Accepts = ItemType.Money; d.MoneyPile.Capacity = 600;
            d.MoneyPile.Columns = 2; d.MoneyPile.Rows = 3; d.MoneyPile.CellX = 0.56f; d.MoneyPile.CellZ = 0.34f;
            d.MoneyZone = Zone.Create(ZoneKind.Money, root.transform, money.transform.position, d.MoneyPile, ItemType.Money, Art.Hex("#AED581"), Balance.MoneyZoneRadius);
            return d;
        }

        public Vector3 Slot(int i) => Road(WindowX + i * 3.6f, 0f, LaneZ);

        private void Update()
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f && Cars.Count < Balance.MaxCars)
            {
                spawnTimer = Balance.CarInterval;
                Cars.Add(Car.Spawn(this, Cars.Count));
            }
            if (Cars.Count == 0) return;
            Car front = Cars[0];
            if (!front.AtWindow || Cashier == null || !Cashier.gameObject.activeInHierarchy) return;
            serveTimer -= Time.deltaTime;
            if (serveTimer > 0f) return;
            serveTimer = Balance.ServeInterval;
            if (front.Wants > 0 && Tray.CountOf(ItemType.Kebab) > 0) { front.Receive(Tray.TakeTop(ItemType.Kebab)); return; }
            if (front.WantsAyran > 0 && Tray.CountOf(ItemType.Ayran) > 0) { front.Receive(Tray.TakeTop(ItemType.Ayran)); return; }
            if (front.Wants > 0 || front.WantsAyran > 0) return;
            Counter.Pay(MoneyPile, front.transform.position + Vector3.up * 0.5f, front.Order, front.AyranOrder, front.Tip, front.PatienceRatio);
            Served++;
            Game.I.RecordKebabSale(front.Order);
            Remove(front, false);
        }

        public void Lose(Car car)
        {
            Game.I.LoseOrder(car.transform.position);
            Remove(car, true);
        }

        private void Remove(Car car, bool angry)
        {
            int index = Cars.IndexOf(car);
            if (index < 0) return;
            car.Leave(angry);
            Cars.RemoveAt(index);
            for (int i = index; i < Cars.Count; i++) Cars[i].MoveTo(i);
        }
    }

    public sealed class Billboard : MonoBehaviour
    {
        private void LateUpdate() { if (Game.I != null) transform.rotation = Game.I.Cam.transform.rotation; }
    }

    // A Kenney car that drives along the lane, waits at the window with an order bubble and leaves south.
    public sealed class Car : MonoBehaviour
    {
        public int Order, Wants, AyranOrder, WantsAyran, Tip;
        public bool AtWindow;
        public float PatienceRatio => patience.Ratio;
        private OrderPatience patience;
        private DriveThru lane;
        private int slot;
        private bool leaving;
        private readonly List<Vector3> path = new List<Vector3>();
        private float speed = 6f;
        private Transform body;
        private GameObject bubble;
        private Text kebabText, ayranText;
        private Image moodFace;
        private ItemStack seat;

        private static readonly string[] Models = { "sedan", "taxi", "suv", "van", "hatchbackSports", "delivery" };

        public static Car Spawn(DriveThru lane, int slot)
        {
            var g = new GameObject("Car");
            g.transform.position = DriveThru.Entry;
            g.transform.rotation = Quaternion.LookRotation(Vector3.left * DriveThru.Side);
            var c = g.AddComponent<Car>();
            c.lane = lane;
            string model = Models[Random.Range(0, Models.Length)];
            c.body = Art.Model("Cars/" + model, g.transform, Vector3.zero, 2.6f, 180f, true).transform;
            Art.Decal(g.transform, Vector3.zero, 3.2f, Sprites.SoftShadow, Color.white);
            c.Order = c.Wants = Random.Range(3, 7);
            if (lane != null && Game.I.Counter.SellsAyran) c.AyranOrder = c.WantsAyran = Random.Range(1, 4);
            c.Tip = Random.Range(Balance.CarMinTip, Balance.CarMaxTip + 1);
            c.patience = new OrderPatience(Balance.CarPatience);
            c.seat = Art.Empty("Seat", g.transform, new Vector3(0, 0.9f, 0)).AddComponent<ItemStack>();
            c.seat.Capacity = 30;
            c.BuildBubble();
            c.MoveTo(slot);
            return c;
        }

        private void BuildBubble()
        {
            bubble = new GameObject("Bubble", typeof(RectTransform));
            bubble.transform.SetParent(transform, false);
            bubble.transform.localPosition = new Vector3(0, 2.6f, 0);
            var canvas = bubble.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)bubble.transform).sizeDelta = new Vector2(150, 110);
            bubble.transform.localScale = Vector3.one * 0.0095f;
            bool ayran = AyranOrder > 0;
            var bg = Ui.Image(bubble.transform, Sprites.RoundRect, Color.white, new Vector2(ayran ? 75 : 0, 0), new Vector2(ayran ? 300 : 150, 100));
            bg.type = Image.Type.Sliced;
            moodFace = Ui.Image(bubble.transform, Sprites.CustomerFace(CustomerMood.Happy), Color.white,
                new Vector2(ayran ? 224 : 71, 43), new Vector2(49, 49));
            Ui.Image(bubble.transform, Sprites.Of(Sprites.KebabIcon), Color.white, new Vector2(-34, 0), new Vector2(70, 70));
            kebabText = Ui.Label(bubble.transform, "", 52, Art.Hex("#3E2723"), new Vector2(36, 0), new Vector2(80, 80));
            if (ayran)
            {
                Ui.Image(bubble.transform, Sprites.Of(Sprites.AyranIcon), Color.white, new Vector2(116, 0), new Vector2(70, 70));
                ayranText = Ui.Label(bubble.transform, "", 52, Art.Hex("#1565C0"), new Vector2(186, 0), new Vector2(80, 80));
            }
            bubble.AddComponent<Billboard>();
            bubble.SetActive(false);
        }

        public void MoveTo(int i)
        {
            slot = i;
            AtWindow = false;
            path.Clear();
            path.Add(lane.Slot(i));
        }

        public void Receive(Item item)
        {
            patience.StartService();
            if (item.Type == ItemType.Ayran) WantsAyran--; else Wants--;
            seat.Add(item, true, 0.8f);
            Tween.Delay(0.3f, () => { if (item != null && seat != null) { seat.TakeTop(); ItemFactory.Release(item); } });
            Tween.Pop(bubble.transform, 0.25f, 0.2f, Vector3.one * 0.0095f);
        }

        public void Leave(bool angry)
        {
            leaving = true;
            AtWindow = false;
            bubble.SetActive(false);
            path.Clear();
            if (angry)
            {
                Sfx.PlayAt(transform.position, Sfx.Horn, 0.45f);
                float shoulder = DriveThru.Turn.z - Balance.CarExitShoulder;
                path.Add(new Vector3(transform.position.x, 0f, shoulder));
                path.Add(new Vector3(DriveThru.Turn.x, 0f, shoulder));
            }
            else
            {
                Sfx.PlayAt(transform.position, Sfx.Unlock, 0.25f, 1.6f);
                Art.Burst(transform.position + Vector3.up * 2.2f, Art.Hex("#FF5A7A"), 6, 0.35f, 2f, 0.8f, -0.2f);
                path.Add(DriveThru.Turn);
            }
            path.Add(DriveThru.Road(0.4f, 0f, -30f));
            speed = 7f;
        }

        private void Update()
        {
            if (!leaving && patience.Advance(Time.deltaTime, Game.I.ProtectsCustomerPatience))
                lane.Lose(this);
            if (path.Count > 0)
            {
                Vector3 d = path[0] - transform.position;
                d.y = 0f;
                float dist = d.magnitude;
                // Keep distance to the car ahead.
                bool blocked = false;
                if (!leaving && slot > 0 && slot - 1 < lane.Cars.Count && lane.Cars[slot - 1] != this)
                    blocked = (transform.position.x - lane.Cars[slot - 1].transform.position.x) * DriveThru.Side < Balance.CarGap;
                if (dist < 0.05f) path.RemoveAt(0);
                else if (!blocked)
                {
                    float step = Mathf.Min(dist, speed * Time.deltaTime);
                    transform.position += d / dist * step;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 6f);
                    body.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 18f)) * 0.03f;
                }
            }
            if (leaving)
            {
                if (path.Count == 0) { seat.Clear(); Destroy(gameObject); }
                return;
            }
            if (path.Count == 0) AtWindow = slot == 0;
            bool show = slot <= 1 && path.Count == 0 && (Wants > 0 || WantsAyran > 0);
            if (bubble.activeSelf != show) bubble.SetActive(show);
            if (show)
            {
                patience.Paint(moodFace, bubble.transform, 2.6f);
                kebabText.text = Wants > 0 ? Wants.ToString(Loc.Culture) : "";
                if (ayranText != null) ayranText.text = WantsAyran > 0 ? WantsAyran.ToString(Loc.Culture) : "";
            }
        }
    }
}
