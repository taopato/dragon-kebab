using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    public sealed class Customer : MonoBehaviour
    {
        public int Order, Wants, Tip;
        public bool AtCounter;

        private Counter counter;
        private Walker walker;
        private ItemStack hands;
        private int slot;
        private bool leaving;
        private GameObject bubble;
        private Text bubbleText;
        private Rig rig;

        private static readonly string[] Shirts = { "#4FC3F7", "#9575CD", "#FFB74D", "#81C784", "#F06292", "#A1887F", "#FFD54F", "#4DB6AC" };
        private static readonly string[] Skins = { "#F5CBA7", "#E0AC69", "#C68642", "#8D5524", "#FFDBAC" };

        public static Customer Spawn(Counter counter, int slot)
        {
            var g = new GameObject("Customer");
            g.transform.position = new Vector3(counter.Position.x + Random.Range(-1.5f, 1.5f), 0f, -19f);
            var c = g.AddComponent<Customer>();
            c.counter = counter;
            bool knight = Random.value < 0.3f;
            {
                Hat hat = knight ? Hat.Hood : (Hat)Random.Range(0, 5);
                if (hat == Hat.Chef) hat = Hat.None;
                c.rig = Rig.Human(g.transform, knight ? Art.Hex("#90A4AE") : Art.Hex(Shirts[Random.Range(0, Shirts.Length)]), Art.Hex("#455A64"),
                    Art.Hex(Skins[Random.Range(0, Skins.Length)]), hat, Random.value < 0.3f, Random.Range(0.85f, 0.95f));
            }
            c.walker = g.AddComponent<Walker>();
            c.walker.Rig = c.rig;
            c.walker.Speed = Random.Range(2.6f, 3.2f);
            c.Order = c.Wants = Balance.CustomerOrder(knight, Random.value);
            c.Tip = knight ? Random.Range(1, 4) : 0;
            c.hands = Art.Empty("Hands", g.transform, new Vector3(0, 0.95f, 0.45f)).AddComponent<ItemStack>();
            c.hands.Capacity = 20;
            c.BuildBubble();
            c.MoveToSlot(slot);
            return c;
        }

        private void BuildBubble()
        {
            bubble = new GameObject("Bubble", typeof(RectTransform));
            bubble.transform.SetParent(transform, false);
            bubble.transform.localPosition = new Vector3(0, 2.45f, 0);
            var canvas = bubble.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)bubble.transform;
            rt.sizeDelta = new Vector2(150, 110);
            rt.localScale = Vector3.one * 0.0085f;
            var bg = Ui.Image(bubble.transform, Sprites.RoundRect, Color.white, Vector2.zero, new Vector2(150, 100));
            bg.type = Image.Type.Sliced;
            Ui.Image(bubble.transform, Sprites.Of(Sprites.KebabIcon), Color.white, new Vector2(-34, 0), new Vector2(70, 70));
            bubbleText = Ui.Label(bubble.transform, "", 52, Art.Hex("#3E2723"), new Vector2(36, 0), new Vector2(80, 80));
            bubble.SetActive(false);
        }

        public void MoveToSlot(int i)
        {
            slot = i;
            AtCounter = false;
            walker.GoTo(counter.QueueSlot(i));
        }

        public void Receive(Item kebab)
        {
            Wants--;
            hands.Add(kebab, true, 0.5f);
            Tween.Pop(bubble.transform, 0.3f, 0.2f, Vector3.one * 0.0085f);
            rig.Carrying = true;
        }

        public void Leave()
        {
            leaving = true;
            AtCounter = false;
            bubbleText.text = "";
            bubble.SetActive(false);
            Art.Burst(transform.position + Vector3.up * 2.2f, Art.Hex("#FF5A7A"), 6, 0.35f, 2f, 0.8f, -0.2f);
            walker.GoTo(counter.ExitPoint);
        }

        private void Update()
        {
            if (Game.I == null) return;
            if (leaving)
            {
                if (walker.Arrived)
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
            bool show = slot <= 3 && Wants > 0;
            if (bubble.activeSelf != show) bubble.SetActive(show);
            if (show)
            {
                bubbleText.text = Wants.ToString();
                bubble.transform.rotation = Game.I.Cam.transform.rotation;
            }
        }
    }
}
