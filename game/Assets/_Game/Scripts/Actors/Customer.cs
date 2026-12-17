using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    public enum CustomerMood { Happy, Waiting, Angry }

    public struct OrderPatience
    {
        private readonly float total;
        private float remaining;
        private bool serving;

        public float Ratio => remaining;
        public CustomerMood Mood => Ratio > Balance.HappyPatienceRatio ? CustomerMood.Happy
            : Ratio >= Balance.AngryPatienceRatio ? CustomerMood.Waiting : CustomerMood.Angry;

        public OrderPatience(float seconds)
        {
            total = seconds;
            remaining = 1f;
            serving = false;
        }

        public void StartService() => serving = true;

        public bool Advance(float seconds, bool protectedByTutorial)
        {
            if (serving) return false;
            float floor = protectedByTutorial ? Balance.AngryPatienceRatio : 0f;
            remaining = Mathf.Max(floor, remaining - seconds / total);
            return remaining <= 0f;
        }

        public void Paint(Image face, Transform bubble, float height)
        {
            var mood = Mood;
            face.sprite = Sprites.CustomerFace(mood);
            float shake = mood == CustomerMood.Angry ? Mathf.Sin(Time.time * 30f) * 0.045f : 0f;
            bubble.localPosition = new Vector3(shake, height, 0f);
        }
    }

    // Walk-in villager or knight: queues for a dish and optional ayran, then pays and leaves.
    public sealed class Customer : MonoBehaviour
    {
        public int Order, Wants, Tip, AyranOrder, WantsAyran, SpecialOrder, WantsSpecial;
        public bool Vip { get; private set; }
        public bool Multi => SpecialOrder > 0 || AyranOrder > 0;
        public bool Completed => Wants == 0 && WantsSpecial == 0 && WantsAyran == 0;
        public bool ServedAny => Wants != Order || WantsSpecial != SpecialOrder || WantsAyran != AyranOrder;

        public int WantsProduct(ItemType product)
            => product == ItemType.Ayran ? WantsAyran : product == ItemType.Adana
                ? WantsSpecial + (Dish == ItemType.Adana ? Wants : 0) : Dish == product ? Wants : 0;
        public ItemType Dish { get; private set; }
        public bool AtCounter;
        public bool Caravan { get; private set; }
        public float PatienceRatio => patience.Ratio;
        public CustomerMood Mood => patience.Mood;

        private Counter counter;
        private Walker walker;
        private ItemStack hands;
        private int slot;
        private bool leaving;
        private GameObject bubble;
        private Text bubbleText, ayranText, specialText;
        private Image moodFace;
        private RectTransform bubbleBackground;
        private const float OrderRowSpacing = 78f;
        private OrderPatience patience;
        private Rig rig;
        private static int lastLook = -1;

        public static Customer Spawn(Counter counter, int slot, bool caravan = false, bool firstOrder = false)
        {
            var g = new GameObject(caravan ? "Caravan merchant" : "Customer");
            g.transform.position = new Vector3(counter.Position.x + Random.Range(-1.5f, 1.5f), 0f, -19f);
            var c = g.AddComponent<Customer>();
            c.counter = counter;
            c.Caravan = caravan;
            bool knight = !firstOrder && !caravan && Random.value < Balance.KnightChance;
            c.Vip = !firstOrder && !caravan && !knight && counter.InviteVip();
            if (c.Vip) g.name = "VIP customer";
            if (caravan)
            {
                // Desert caravan merchant: fez, a travel pack and a big group order.
                c.rig = Rig.Character(g.transform, "character-male-f", 1.62f, Hat.Fez);
                Art.Prim(PrimitiveType.Cube, g.transform, new Vector3(0, 1.0f, -0.42f), new Vector3(0.62f, 0.62f, 0.34f), Art.Hex("#A0522D"));
                Art.Prim(PrimitiveType.Cube, g.transform, new Vector3(0, 1.33f, -0.42f), new Vector3(0.66f, 0.08f, 0.38f), Art.Hex("#E8B04A"));
            }
            else if (knight) c.rig = Rig.Knight(g.transform, 1.65f);
            else
            {
                int look = Random.Range(0, Rig.Villagers.Length);
                if (look == lastLook) look = (look + 1) % Rig.Villagers.Length;
                lastLook = look;
                c.rig = Rig.Character(g.transform, Regions.PlayingIndex == 0 ? Rig.Villagers[look] : RegionProfile.Current.Local(look), Random.Range(1.45f, 1.6f), c.Vip ? Hat.Crown : Hat.None);
            }
            c.walker = g.AddComponent<Walker>();
            c.walker.Rig = c.rig;
            c.walker.Speed = Random.Range(2.6f, 3.2f);
            c.Order = c.Wants = caravan ? Balance.CaravanOrder : firstOrder ? 1 : Balance.CustomerOrder(knight, Random.value);
            int specialtyStock = counter.AvailableAdana();
            bool mixed = !firstOrder && !caravan && specialtyStock > 0 && (c.Vip || Random.value < Balance.SpecialtyOrderChance);
            c.Dish = mixed || caravan ? ItemType.Kebab : Balance.CustomerDish(knight, c.Order, specialtyStock);
            if (mixed)
            {
                c.SpecialOrder = c.WantsSpecial = 1;
                c.Order = c.Wants = Mathf.Max(1, c.Order - 1);
            }
            c.Tip = caravan ? Balance.CaravanTip : knight ? Balance.KnightTip : Random.Range(0, Balance.VillagerMaxTip + 1);
            if (caravan && counter.SellsAyran) c.AyranOrder = c.WantsAyran = Balance.CaravanAyran;
            else if (!knight && counter.SellsAyran && Random.value < Balance.AyranOrderChance) c.AyranOrder = c.WantsAyran = 1;
            if (c.Vip) c.Tip = Mathf.Max(1, c.Tip) * Balance.VipTipMultiplier;
            c.patience = new OrderPatience(Balance.CustomerPatience(knight || caravan, c.Order + c.AyranOrder + c.SpecialOrder)
                * (caravan ? Balance.CaravanPatience : c.Vip ? Balance.VipPatience : 1f));
            c.hands = Art.Empty("Hands", g.transform, new Vector3(0, 0.95f, 0.42f)).AddComponent<ItemStack>();
            c.hands.Capacity = 20;
            c.BuildBubble();
            c.MoveToSlot(slot);
            return c;
        }

        private void BuildBubble()
        {
            var canvas = Ui.WorldCanvas(transform, Vector3.up * 2.35f, new Vector2(156f, 102f), 0.0085f);
            bubble = canvas.gameObject;
            Color back = Vip ? Art.Hex("#FFF0B2") : Caravan ? Art.Hex("#FFD966") : Color.white;
            bubbleBackground = Ui.Image(bubble.transform, Sprites.RoundRect, back, Vector2.zero, new Vector2(156f, 101f)).rectTransform;
            moodFace = Ui.Image(bubble.transform, Sprites.CustomerFace(CustomerMood.Happy), Color.white,
                new Vector2(76f, 45f), new Vector2(49f, 49f));
            bubbleText = OrderRow(Dish == ItemType.Adana ? Sprites.SpecialtyIcon : Sprites.KebabIcon);
            if (SpecialOrder > 0) specialText = OrderRow(Sprites.SpecialtyIcon);
            if (AyranOrder > 0) ayranText = OrderRow(Sprites.AyranIcon);
            UpdateOrderLabels();
            bubble.SetActive(false);
        }

        private void UpdateOrderLabels()
        {
            float next = UpdateOrderRow(bubbleText, Wants, 0f);
            next = UpdateOrderRow(specialText, WantsSpecial, next);
            next = UpdateOrderRow(ayranText, WantsAyran, next);
            float top = Mathf.Max(0f, next - OrderRowSpacing);
            bubbleBackground.anchoredPosition = new Vector2(0f, top * 0.5f);
            bubbleBackground.sizeDelta = new Vector2(156f, top + 101f);
            moodFace.rectTransform.anchoredPosition = new Vector2(76f, top + 45f);
        }

        private static float UpdateOrderRow(Text label, int remaining, float y)
        {
            if (label == null) return y;
            var row = (RectTransform)label.transform.parent;
            row.gameObject.SetActive(remaining > 0);
            if (remaining <= 0) return y;
            row.anchoredPosition = new Vector2(0f, y);
            label.text = remaining.ToString(Loc.Culture);
            return y + OrderRowSpacing;
        }

        private Text OrderRow(Texture2D icon)
        {
            var row = Ui.Rect("Order line", bubble.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(156f, 77f));
            Ui.Image(row, Sprites.Of(icon), Color.white, new Vector2(-35f, 0f), new Vector2(65f, 65f));
            return Ui.Label(row, "", 49, Art.Hex("#3E2723"), new Vector2(38f, 0f), new Vector2(71f, 72f));
        }

        public void MoveToSlot(int i)
        {
            slot = i;
            AtCounter = false;
            if (i == 0 && bubble != null) bubble.transform.localScale = Vector3.one * 0.0085f;
            walker.GoTo(counter.QueueSlot(i));
        }

        public void Receive(Item item)
        {
            patience.StartService();
            if (item.Type == ItemType.Ayran) WantsAyran--;
            else if (item.Type == ItemType.Adana && Dish != ItemType.Adana) WantsSpecial--;
            else Wants--;
            UpdateOrderLabels();
            hands.Add(item, true, 0.5f);
            Tween.Pop(bubble.transform, 0.3f, 0.2f, Vector3.one * 0.0085f);
            rig.Carrying = true;
        }

        public void Leave(bool angry = false)
        {
            leaving = true;
            AtCounter = false;
            bubble.SetActive(false);
            if (!angry) rig.Act("emote-yes", 1.3f);
            if (!angry) Art.Burst(transform.position + Vector3.up * 2.2f, Art.Hex("#FF5A7A"), 6, 0.35f, 2f, 0.8f, -0.2f);
            Tween.Delay(0.35f, () => { if (this != null) walker.GoTo(counter.ExitPoint); });
        }

        private void Update()
        {
            if (Game.I == null) return;
            if (leaving)
            {
                if (walker.Arrived && (transform.position - counter.ExitPoint).sqrMagnitude < 1f)
                {
                    hands.Clear();
                    Destroy(gameObject);
                }
                return;
            }
            // Only the customers at the front lose patience; the rest of the line waits calmly for their turn.
            if (slot < Balance.ImpatientQueueSlots && patience.Advance(Time.deltaTime * Desert.PatienceDrain, Game.I.ProtectsCustomerPatience))
            {
                counter.Lose(this);
                return;
            }
            if (walker.Arrived)
            {
                walker.Face(transform.position + Vector3.forward);
                AtCounter = slot == 0;
            }
            // Only the first three in line show their order; the ones behind are smaller so bubbles do not pile up.
            // A caravan always shows its golden order bubble, wherever it stands.
            bool show = (slot <= 2 || Caravan || Vip) && !Completed;
            if (bubble.activeSelf != show) bubble.SetActive(show);
            if (show)
            {
                if (slot > 0) bubble.transform.localScale = Vector3.one * (0.0085f * (Caravan ? 0.9f : slot == 1 ? 0.8f : 0.65f));
                patience.Paint(moodFace, bubble.transform, 2.35f);
                bubble.transform.rotation = Game.I.Cam.transform.rotation;
            }
        }
    }
}
