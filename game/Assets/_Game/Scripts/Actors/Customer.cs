using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    // Walk-in villager or knight: queues for a dish and optional ayran, then pays and leaves.
    public sealed class Customer : MonoBehaviour
    {
        public int Order, Wants, Tip, AyranOrder, WantsAyran;
        public ItemType Dish { get; private set; }
        public bool AtCounter;

        private Counter counter;
        private Walker walker;
        private ItemStack hands;
        private int slot;
        private bool leaving;
        private GameObject bubble, ayranRow;
        private Text bubbleText, ayranText;
        private Rig rig;
        private static int lastLook = -1;

        public static Customer Spawn(Counter counter, int slot)
        {
            var g = new GameObject("Customer");
            g.transform.position = new Vector3(counter.Position.x + Random.Range(-1.5f, 1.5f), 0f, -19f);
            var c = g.AddComponent<Customer>();
            c.counter = counter;
            bool knight = Random.value < Balance.KnightChance;
            if (knight) c.rig = Rig.Knight(g.transform, 1.65f);
            else
            {
                int look = Random.Range(0, Rig.Villagers.Length);
                if (look == lastLook) look = (look + 1) % Rig.Villagers.Length;
                lastLook = look;
                c.rig = Rig.Character(g.transform, Rig.Villagers[look], Random.Range(1.45f, 1.6f));
            }
            c.walker = g.AddComponent<Walker>();
            c.walker.Rig = c.rig;
            c.walker.Speed = Random.Range(2.6f, 3.2f);
            c.Order = c.Wants = Balance.CustomerOrder(knight, Random.value);
            c.Dish = Balance.CustomerDish(knight, c.Order, counter.AvailableAdana());
            c.Tip = knight ? Random.Range(1, 4) : 0;
            if (counter.SellsAyran && Random.value < Balance.AyranOrderChance) c.AyranOrder = c.WantsAyran = Random.Range(1, 3);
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
            var bg = Ui.Image(bubble.transform, Sprites.RoundRect, Color.white, new Vector2(0, AyranOrder > 0 ? 45 : 0), new Vector2(150, AyranOrder > 0 ? 190 : 100));
            bg.type = Image.Type.Sliced;
            var dishIcon = Dish == ItemType.Adana ? Sprites.AdanaIcon : Sprites.KebabIcon;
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
            walker.GoTo(counter.QueueSlot(i));
        }

        public void Receive(Item item)
        {
            if (item.Type == ItemType.Ayran) WantsAyran--; else Wants--;
            hands.Add(item, true, 0.5f);
            Tween.Pop(bubble.transform, 0.3f, 0.2f, Vector3.one * 0.0085f);
            rig.Carrying = true;
        }

        public void Leave()
        {
            leaving = true;
            AtCounter = false;
            bubble.SetActive(false);
            rig.Act("emote-yes", 1.3f);
            Art.Burst(transform.position + Vector3.up * 2.2f, Art.Hex("#FF5A7A"), 6, 0.35f, 2f, 0.8f, -0.2f);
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
            if (walker.Arrived)
            {
                walker.Face(transform.position + Vector3.forward);
                AtCounter = slot == 0;
            }
            bool show = slot <= 3 && (Wants > 0 || WantsAyran > 0);
            if (bubble.activeSelf != show) bubble.SetActive(show);
            if (show)
            {
                bubbleText.text = Wants > 0 ? Wants.ToString() : "";
                if (ayranText != null) ayranText.text = WantsAyran > 0 ? WantsAyran.ToString() : "";
                bubble.transform.rotation = Game.I.Cam.transform.rotation;
            }
        }
    }
}
