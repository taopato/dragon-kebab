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
        public int Order, Wants, Tip, AyranOrder, WantsAyran;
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
        private GameObject bubble, ayranRow;
        private Text bubbleText, ayranText;
        private Image moodFace;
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
                c.rig = Rig.Character(g.transform, Regions.PlayingIndex == 0 ? Rig.Villagers[look] : RegionProfile.Current.Local(look), Random.Range(1.45f, 1.6f));
            }
            c.walker = g.AddComponent<Walker>();
            c.walker.Rig = c.rig;
            c.walker.Speed = Random.Range(2.6f, 3.2f);
            c.Order = c.Wants = caravan ? Balance.CaravanOrder : firstOrder ? 1 : Balance.CustomerOrder(knight, Random.value);
            bool ordersSpecialty = knight || (!firstOrder && !caravan && Random.value < Balance.SpecialtyOrderChance);
            c.Dish = caravan ? ItemType.Kebab : Balance.CustomerDish(ordersSpecialty, c.Order, counter.AvailableAdana());
            c.Tip = caravan ? Balance.CaravanTip : knight ? Balance.KnightTip : Random.Range(0, Balance.VillagerMaxTip + 1);
            if (caravan && counter.SellsAyran) c.AyranOrder = c.WantsAyran = Balance.CaravanAyran;
            else if (!knight && counter.SellsAyran && Random.value < Balance.AyranOrderChance) c.AyranOrder = c.WantsAyran = 1;
            c.patience = new OrderPatience(Balance.CustomerPatience(knight || caravan, c.Order + c.AyranOrder) * (caravan ? Balance.CaravanPatience : 1f));
            c.hands = Art.Empty("Hands", g.transform, new Vector3(0, 0.95f, 0.42f)).AddComponent<ItemStack>();
            c.hands.Capacity = 20;
            c.BuildBubble();
            c.MoveToSlot(slot);
            return c;
        }

        private void BuildBubble()
        {
            bubble = new GameObject("Bubble", typeof(RectTransform));
            bubble.transform.SetParent(transform, false);
            bubble.transform.localPosition = new Vector3(0, 2.35f, 0);
            var canvas = bubble.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)bubble.transform;
            rt.sizeDelta = new Vector2(150, 110);
            rt.localScale = Vector3.one * 0.0085f;
            var bg = Ui.Image(bubble.transform, Sprites.RoundRect, Caravan ? Art.Hex("#FFD966") : Color.white, new Vector2(0, AyranOrder > 0 ? 45 : 0), new Vector2(150, AyranOrder > 0 ? 190 : 100));
            bg.type = Image.Type.Sliced;
            moodFace = Ui.Image(bubble.transform, Sprites.CustomerFace(CustomerMood.Happy), Color.white,
                new Vector2(73, AyranOrder > 0 ? 113 : 44), new Vector2(49, 49));
            var dishIcon = Dish == ItemType.Adana ? Sprites.SpecialtyIcon : Sprites.KebabIcon;
            Ui.Image(bubble.transform, Sprites.Of(dishIcon), Color.white, new Vector2(-34, 0), new Vector2(70, 70));
            bubbleText = Ui.Label(bubble.transform, "", 52, Art.Hex("#3E2723"), new Vector2(36, 0), new Vector2(80, 80));
            if (AyranOrder > 0)
            {
                ayranRow = Art.Empty("Ayran", bubble.transform);
                ayranRow.AddComponent<RectTransform>();
                Ui.Image(ayranRow.transform, Sprites.Of(Sprites.AyranIcon), Color.white, new Vector2(-34, 88), new Vector2(70, 70));
                ayranText = Ui.Label(ayranRow.transform, "", 52, Art.Hex("#1565C0"), new Vector2(36, 88), new Vector2(80, 80));
            }
            bubble.SetActive(false);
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
            if (item.Type == ItemType.Ayran) WantsAyran--; else Wants--;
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
            bool show = (slot <= 2 || Caravan) && (Wants > 0 || WantsAyran > 0);
            if (bubble.activeSelf != show) bubble.SetActive(show);
            if (show)
            {
                if (slot > 0) bubble.transform.localScale = Vector3.one * (0.0085f * (Caravan ? 0.9f : slot == 1 ? 0.8f : 0.65f));
                patience.Paint(moodFace, bubble.transform, 2.35f);
                bubbleText.text = Wants > 0 ? Wants.ToString(Loc.Culture) : "";
                if (ayranText != null) ayranText.text = WantsAyran > 0 ? WantsAyran.ToString(Loc.Culture) : "";
                bubble.transform.rotation = Game.I.Cam.transform.rotation;
            }
        }
    }
}
