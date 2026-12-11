using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    public interface IBurnable
    {
        Vector3 Position { get; }
        bool Burning { get; }
        bool Active { get; }
        void Burn(float seconds);
    }

    // Kebab grill: raw meat on the north ledge -> cooks -> skewers on the south tray.
    public sealed class Grill : MonoBehaviour, IBurnable
    {
        public static readonly List<IBurnable> Targets = new List<IBurnable>();

        public ItemStack Input, Output;
        public Zone InZone, OutZone;
        public int Received;

        private float timer;
        private float burnUntil;
        private Transform cookingSkewer;
        private ParticleSystem smoke, fire;
        private Transform progressFill;
        private GameObject progressBar;
        private Transform coals;

        public Vector3 Position => transform.position;
        public bool Burning => Time.time < burnUntil;
        public bool Active => isActiveAndEnabled;

        public static Grill Create(Transform parent, Vector3 pos, ItemType product)
        {
            var root = Art.Empty("Grill", parent, pos);
            var g = root.AddComponent<Grill>();
            g.BuildVisual(product);

            g.Input = Art.Empty("Input", root.transform, new Vector3(0, 0.92f, 0.72f)).AddComponent<ItemStack>();
            g.Input.AnyType = false; g.Input.Accepts = ItemType.Meat; g.Input.Capacity = Balance.GrillInputCap;
            g.Input.Columns = 4; g.Input.Rows = 1; g.Input.CellX = 0.48f;
            g.Input.Changed += () => { };

            g.Output = Art.Empty("Output", root.transform, new Vector3(0, 0.92f, -0.78f)).AddComponent<ItemStack>();
            g.Output.AnyType = false; g.Output.Accepts = product; g.Output.Capacity = Balance.GrillOutputCap;
            g.Output.Columns = 3; g.Output.Rows = 1; g.Output.CellX = 0.62f;

            g.InZone = Zone.Create(ZoneKind.GrillIn, root.transform, new Vector3(0, 0, 1.95f), g.Input, ItemType.Meat, Art.Hex("#FFB74D"));
            g.InZone.Grill = g;
            g.OutZone = Zone.Create(ZoneKind.GrillOut, root.transform, new Vector3(0, 0, -2.0f), g.Output, product, Art.Hex("#81C784"));
            g.OutZone.Grill = g;
            return g;
        }

        private void BuildVisual(ItemType product)
        {
            Transform t = transform;
            Color brick = Art.Hex("#B5553C"), brickDark = Art.Hex("#8E3F2D"), stone = Art.Hex("#D9C7A8"), wood = Art.Hex("#9C6B3F");
            Art.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.38f, 0), new Vector3(2.1f, 0.76f, 1.0f), brick);
            Art.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.8f, 0), new Vector3(2.2f, 0.1f, 1.08f), stone);
            for (int i = 0; i < 4; i++)
                Art.Prim(PrimitiveType.Cube, t, new Vector3(-0.78f + i * 0.52f, 0.25f, -0.505f), new Vector3(0.42f, 0.16f, 0.02f), brickDark);
            coals = Art.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.86f, 0), new Vector3(1.9f, 0.04f, 0.8f), Art.Hex("#FF6F2C")).transform;
            coals.GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#FF7A30"));
            for (int i = 0; i < 9; i++)
                Art.Prim(PrimitiveType.Cube, t, new Vector3(-0.88f + i * 0.22f, 0.9f, 0), new Vector3(0.035f, 0.035f, 0.86f), Art.Hex("#3A3A3A"));
            // Ledges for the raw meat (north) and finished kebabs (south).
            Art.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.84f, 0.72f), new Vector3(2.1f, 0.12f, 0.5f), wood);
            Art.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.42f, 0.72f), new Vector3(1.9f, 0.84f, 0.4f), Art.Hex("#7D5232"));
            Art.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.84f, -0.78f), new Vector3(2.1f, 0.12f, 0.55f), wood);
            Art.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.42f, -0.78f), new Vector3(1.9f, 0.84f, 0.45f), Art.Hex("#7D5232"));
            // Chimney hood.
            Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0.85f, 1.5f, 0.25f), new Vector3(0.22f, 0.65f, 0.22f), brickDark);
            Art.Prim(PrimitiveType.Cylinder, t, new Vector3(0.85f, 2.17f, 0.25f), new Vector3(0.3f, 0.04f, 0.3f), Art.Hex("#4E342E"));

            var skewerPos = new Vector3(-0.2f, 0.94f, 0f);
            if (product == ItemType.Adana)
            {
                cookingSkewer = ItemFactory.AdanaSkewer(t, skewerPos);
                var sign = Ui.WorldCanvas(t, new Vector3(0, 2.35f, -0.35f), new Vector2(220, 45), 0.0085f);
                sign.gameObject.AddComponent<Billboard>();
                var label = Ui.Label(sign.transform, Loc.T("u.grill3"), 30, Color.white, Vector2.zero, new Vector2(220, 45));
                Ui.Outline(label, Art.Hex("#54271D"), 2f);
            }
            else cookingSkewer = Art.Model("Kenney/Food/skewer", t, skewerPos, 0.8f, 90f, true).transform;
            cookingSkewer.gameObject.SetActive(false);

            smoke = Art.Particles(t, new Vector3(0.85f, 2.2f, 0.25f), new Color(0.92f, 0.92f, 0.92f, 0.55f), 4f, 0.55f, 0.6f, 2.2f, -0.05f);
            fire = Art.Particles(t, new Vector3(0, 1.0f, 0), new Color(1f, 0.45f, 0.1f, 0.9f), 0f, 0.7f, 1.6f, 0.7f, -0.3f);

            progressBar = Art.Empty("Progress", t, new Vector3(0, 1.75f, 0));
            Art.Prim(PrimitiveType.Cube, progressBar.transform, Vector3.zero, new Vector3(1.0f, 0.12f, 0.02f), Art.Hex("#263238"), default, false)
                .GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#263238"));
            progressFill = Art.Prim(PrimitiveType.Cube, progressBar.transform, new Vector3(0, 0, -0.02f), new Vector3(0.94f, 0.08f, 0.02f), Art.Hex("#FFCA28"), default, false).transform;
            progressFill.GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#FFCA28"));
            progressBar.SetActive(false);
        }

        private void OnEnable() { if (!Targets.Contains(this)) Targets.Add(this); }
        private void OnDisable() { Targets.Remove(this); }

        public void Burn(float seconds)
        {
            burnUntil = Time.time + seconds;
            var em = fire.emission; em.rateOverTime = 30f;
            fire.Play();
            Sfx.Play(Sfx.Whoosh, 0.5f, 0.7f);
        }

        public float Speed = 1f;

        private void Update()
        {
            bool burning = Burning;
            var fe = fire.emission;
            fe.rateOverTime = burning ? 30f : 0f;
            InZone.Usable = OutZone.Usable = true;

            var recipe = Balance.GrillRecipe(Output.Accepts);
            bool canCook = !burning && Input.Count >= recipe.Meat && !Output.IsFull;
            cookingSkewer.gameObject.SetActive(canCook);
            progressBar.SetActive(canCook);
            var se = smoke.emission;
            se.rateOverTime = canCook ? 7f : 1.5f;
            coals.localScale = new Vector3(1.9f, 0.04f + (canCook ? Mathf.Abs(Mathf.Sin(Time.time * 6f)) * 0.01f : 0f), 0.8f);

            if (!canCook) { timer = 0f; return; }
            timer += Time.deltaTime * Speed;
            cookingSkewer.localRotation = Quaternion.Euler(timer * 220f, 90f, 0f);
            float k = Mathf.Clamp01(timer / recipe.Seconds);
            progressFill.localScale = new Vector3(0.94f * k, 0.08f, 0.02f);
            progressFill.localPosition = new Vector3(-0.47f + 0.47f * k, 0f, -0.02f);
            progressBar.transform.rotation = Game.I.Cam.transform.rotation;
            if (timer < recipe.Seconds) return;
            timer = 0f;
            for (int i = 0; i < recipe.Meat; i++) ItemFactory.Release(Input.TakeTop(ItemType.Meat));
            Item dish = ItemFactory.Get(Output.Accepts, cookingSkewer.position);
            Output.Add(dish, true, 0.6f);
            Received++;
        }
    }
}
