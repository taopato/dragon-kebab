using UnityEngine;

namespace DragonKebab
{
    // Ayran barrel: fills cups by itself; carry them to the stall (customers sometimes order ayran with kebabs).
    public sealed class AyranBarrel : MonoBehaviour
    {
        public ItemStack Output;
        public Zone OutZone;
        public float Speed = 1f;
        private float timer;
        private Transform barrel, progress;
        public int Produced { get; private set; }
        public int PeakStock { get; private set; }

        public static AyranBarrel Create(Transform parent, Vector3 pos)
        {
            var root = Art.Empty("AyranBarrel", parent, pos);
            var a = root.AddComponent<AyranBarrel>();
            VillageNavigation.Block(root.transform, Balance.BarrelFootprint.x, Balance.BarrelFootprint.y);
            Art.Decal(root.transform, Vector3.zero, 2.6f, Sprites.SoftShadow, Color.white);
            Art.Model("Kenney/Town/stallBench", root.transform, new Vector3(0, 0, 0.2f), 0.75f, 0f, true).transform.localScale = new Vector3(1.6f, 1f, 1.2f);
            a.barrel = Art.Model("Kenney/Food/barrel", root.transform, new Vector3(-0.55f, 0.72f, 0.25f), 1.05f).transform;
            Art.Prim(PrimitiveType.Cylinder, a.barrel, new Vector3(0.38f, 0.32f, -0.1f), new Vector3(0.08f, 0.12f, 0.08f), Art.Hex("#B0BEC5"), new Vector3(0, 0, 90));
            Art.Model("Kenney/Town/bannerGreen", root.transform, new Vector3(1.1f, 0f, 0.6f), 1.6f);
            a.Output = Art.Empty("Cups", root.transform, new Vector3(0.45f, 0.78f, 0.1f)).AddComponent<ItemStack>();
            a.Output.AnyType = false; a.Output.Accepts = ItemType.Ayran; a.Output.Capacity = Balance.AyranCap;
            a.Output.Columns = 3; a.Output.Rows = 2; a.Output.CellX = 0.3f; a.Output.CellZ = 0.3f;
            a.OutZone = Zone.Create(ZoneKind.GrillOut, root.transform, new Vector3(0, 0, -1.6f), a.Output, ItemType.Ayran, Art.Hex("#90CAF9"));
            var bar = Art.Empty("Progress", root.transform, new Vector3(0, 2.3f, 0)).transform;
            Art.Prim(PrimitiveType.Quad, bar, Vector3.zero, new Vector3(0.9f, 0.12f, 1f), Color.black, default, false)
                .GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#263238"));
            a.progress = Art.Prim(PrimitiveType.Quad, bar, new Vector3(0, 0, -0.01f), new Vector3(0.84f, 0.07f, 1f), Color.white, default, false).transform;
            a.progress.GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#64B5F6"));
            return a;
        }

        private void Update()
        {
            var cam = Game.I.Cam.transform;
            progress.parent.rotation = cam.rotation;
            int stock = Stock(out int demand);
            PeakStock = Mathf.Max(PeakStock, stock);
            if (Output.IsFull || stock >= Balance.DrinkTarget(demand)) { SetBar(1f); return; }
            timer += Time.deltaTime * Speed * Desert.AyranBoost;
            SetBar(timer / Balance.AyranTime);
            if (timer < Balance.AyranTime) return;
            timer = 0f;
            Item cup = ItemFactory.Get(ItemType.Ayran, barrel.position + Vector3.up * 0.3f);
            Output.Add(cup, true, 0.6f);
            Produced++;
            PeakStock = Mathf.Max(PeakStock, stock + 1);
            Tween.Pop(barrel, 0.08f, 0.2f, barrel.localScale);
            Sfx.Play(Sfx.Drop, 0.15f, 1.5f);
        }

        private int Stock(out int demand)
        {
            var game = Game.I;
            var counter = game.Counter;
            var drive = game.Drive;
            demand = 0;
            foreach (var customer in counter.Queue)
                demand += customer.WantsAyran;

            int stock = Output.Count + counter.AyranDisplay.Count + game.Player.Back.CountOf(ItemType.Ayran);
            if (drive != null && drive.isActiveAndEnabled)
            {
                foreach (var car in drive.Cars) demand += car.WantsAyran;
                stock += drive.Tray.CountOf(ItemType.Ayran);
            }
            foreach (var porter in ServicePorter.All) stock += porter.DrinksInTransit;
            return stock;
        }

        private void SetBar(float k)
        {
            k = Mathf.Clamp01(k);
            progress.localScale = new Vector3(0.84f * k, 0.07f, 1f);
            progress.localPosition = new Vector3(-0.42f * (1f - k), 0, -0.01f);
        }
    }
}
