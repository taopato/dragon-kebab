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
        void Douse();   // put the fire out now (bucket of water)
    }

    // A portion reserves its ingredients once and keeps its progress while paused.
    public struct GrillBatch
    {
        public float Elapsed { get; private set; }
        public bool Started => Elapsed > 0f;

        public bool Advance(float workSeconds, float cookSeconds, bool staffed, bool burning,
            bool hasIngredients, bool outputFull, out bool reserveMeat)
        {
            reserveMeat = false;
            if (!staffed || burning || workSeconds <= 0f) return false;
            if (!Started)
            {
                if (!hasIngredients || outputFull) return false;
                reserveMeat = true;
            }

            Elapsed = Mathf.Min(Elapsed + workSeconds, cookSeconds);
            if (Elapsed < cookSeconds || outputFull) return false;
            Elapsed = 0f;
            return true;
        }
    }

    // Inputs, work area and outputs use the station's local orientation.
    public sealed class Grill : MonoBehaviour, IBurnable
    {
        public static readonly List<IBurnable> Targets = new List<IBurnable>();

        public ItemStack Input, Output, Dough;
        public Zone InZone, CookZone, OutZone;
        public int Received;
        public Transform Chef;
        public bool ChefPresent => CookZone.ActorPresent(Chef);

        private GrillBatch batch;
        private float burnUntil;
        private Transform cookingSkewer;
        private ParticleSystem smoke, fire;
        private Transform progressFill;
        private MeshRenderer progressRenderer;
        private Material workingFill, pausedFill;
        private GameObject progressBar;
        private Transform coals;

        public Vector3 Position => transform.position;
        public bool Working { get; private set; }
        public Vector3 SkewerPosition => cookingSkewer.position;
        private float flipAt;
        private bool flipLeft;

        // Turning the skewer: whoever cooks reaches over the coals, the meat spins and sparks jump.
        public void Flip(Rig cook)
        {
            flipLeft = !flipLeft;
            cook?.Act(flipLeft ? "interact-left" : "interact-right", 1.3f);
            Tween.Pop(cookingSkewer, 0.25f, 0.18f, cookingSkewer.localScale);
            Art.Burst(cookingSkewer.position + Vector3.up * 0.15f, Art.Hex("#FFB74D"), 7, 0.09f, 2.2f, 0.45f, 0.4f);
            Sfx.PlayAt(transform.position, Sfx.Drop, 0.12f, 1.6f + Random.value * 0.3f);
        }
        public bool Burning => Time.time < burnUntil;
        public bool Active => isActiveAndEnabled;
        private (int Meat, int Dough, float Seconds) Recipe => Balance.RegionalRecipe(Output.Accepts, RegionProfile.Theme);

        private bool IngredientsReady
        {
            get
            {
                var recipe = Recipe;
                return Input.Count >= recipe.Meat && (recipe.Dough == 0 || Dough.Count >= recipe.Dough);
            }
        }

        public bool HasWork => batch.Started || IngredientsReady;
        public bool CanCook => Active && !Burning && HasWork && !Output.IsFull;
        public int MeatCommitted => (Received + (batch.Started ? 1 : 0)) * Recipe.Meat;

        public static Grill Create(Transform parent, Vector3 pos, Quaternion rotation, ItemType product, Vector3 cookOffset)
        {
            var root = Art.Empty("Grill", parent, pos);
            root.transform.localRotation = rotation;
            var g = root.AddComponent<Grill>();
            g.BuildVisual(product);
            VillageNavigation.Block(root.transform, Balance.GrillFootprint.x, Balance.GrillFootprint.y);

            g.Input = Art.Empty("Input", root.transform, new Vector3(0, 0.92f, 0.72f)).AddComponent<ItemStack>();
            g.Input.AnyType = false; g.Input.Accepts = ItemType.Meat; g.Input.Capacity = Balance.GrillInputCap;
            g.Input.Columns = 4; g.Input.Rows = 1; g.Input.CellX = 0.48f;

            if (Balance.RegionalRecipe(product, RegionProfile.Theme).Dough > 0)
            {
                g.Dough = Art.Empty("Dough stock", root.transform, new Vector3(0.88f, 1.0f, -0.64f)).AddComponent<ItemStack>();
                g.Dough.AnyType = false;
                g.Dough.Accepts = ItemType.Dough;
                g.Dough.Capacity = Balance.DoughCapacity;
            }
            g.Output = Art.Empty("Output", root.transform, new Vector3(0, 0.92f, -0.78f)).AddComponent<ItemStack>();
            g.Output.AnyType = false; g.Output.Accepts = product; g.Output.Capacity = Balance.GrillOutputCap;
            g.Output.Columns = 3; g.Output.Rows = 1; g.Output.CellX = 0.62f;

            g.InZone = Zone.Create(ZoneKind.GrillIn, root.transform, Balance.GrillUnlockOffset, g.Input, ItemType.Meat, Art.Hex("#FFB74D"));
            g.CookZone = Zone.Create(ZoneKind.GrillCook, root.transform, cookOffset, null, product, Art.Hex("#FFF0C3"), Balance.WorkAreaHalf);
            g.CookZone.Grill = g;
            g.OutZone = Zone.Create(ZoneKind.GrillOut, root.transform, new Vector3(0, 0, -2.0f), g.Output, product, Art.Hex("#81C784"));
            g.OutZone.Grill = g;
            return g;
        }

        private void BuildVisual(ItemType product)
        {
            Transform t = transform;
            if (Balance.RegionalRecipe(product, RegionProfile.Theme).Dough > 0) VillageArt.StoneOven(t);
            else VillageArt.Hearth(t, product == ItemType.Adana);
            coals = Art.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.89f, 0), new Vector3(1.9f, 0.04f, 0.80f), Art.Hex("#AD4D32")).transform;
            coals.GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#AD4D32"));
            for (int i = 0; i < 9; i++)
            {
                float x = -0.88f + i * 0.22f;
                Art.Prim(PrimitiveType.Cube, t, new Vector3(x, 0.93f, 0), new Vector3(0.045f, 0.028f, 0.88f), Art.Hex("#352F2E"));
                var ember = Art.Prim(PrimitiveType.Cube, t, new Vector3(x + 0.065f, 0.917f, Mathf.Sin(i * 2.2f) * 0.24f),
                    new Vector3(0.09f, 0.012f, 0.11f), Art.Hex("#EA7742"), default, false);
                ember.GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#EA7742"));
            }

            var skewerPos = new Vector3(-0.2f, 0.97f, 0f);
            if (product == ItemType.Adana)
            {
                cookingSkewer = RegionalArt.Specialty(t, skewerPos, Regions.Playing.Theme, 1.3f);
                var sign = Ui.WorldCanvas(t, new Vector3(0, 2.35f, -0.35f), new Vector2(220, 45), 0.0085f);
                sign.gameObject.AddComponent<Billboard>();
                var label = Ui.Label(sign.transform, Loc.T("u.grill3"), 30, Color.white, Vector2.zero, new Vector2(220, 45));
                Ui.Outline(label, Art.Hex("#54271D"), 2f);
            }
            else cookingSkewer = Art.Model("Kenney/Food/skewer", t, skewerPos, 0.8f, 90f, true).transform;
            cookingSkewer.gameObject.SetActive(false);

            smoke = Art.Particles(t, new Vector3(0.86f, 2.28f, 0.25f), new Color(0.91f, 0.85f, 0.76f, 0.45f), 4f, 0.44f, 0.49f, 2.1f, -0.04f);
            fire = Art.Particles(t, new Vector3(0, 1.0f, 0), new Color(1f, 0.45f, 0.1f, 0.9f), 0f, 0.7f, 1.6f, 0.7f, -0.3f);

            progressBar = Art.Empty("Progress", t, new Vector3(0, 1.75f, 0));
            Art.Prim(PrimitiveType.Cube, progressBar.transform, Vector3.zero, new Vector3(1.0f, 0.12f, 0.02f), Art.Hex("#263238"), default, false)
                .GetComponent<MeshRenderer>().sharedMaterial = Art.Unlit(Art.Hex("#263238"));
            progressFill = Art.Prim(PrimitiveType.Cube, progressBar.transform, new Vector3(0, 0, -0.02f), new Vector3(0.94f, 0.08f, 0.02f), Art.Hex("#FFCA28"), default, false).transform;
            progressRenderer = progressFill.GetComponent<MeshRenderer>();
            workingFill = Art.Unlit(Art.Hex("#FFCA28"));
            pausedFill = Art.Unlit(Art.Hex("#B4A7A0"));
            progressBar.SetActive(false);
        }

        private void OnEnable() { if (!Targets.Contains(this)) Targets.Add(this); }
        private void OnDisable() { Targets.Remove(this); }

        public void Douse() => burnUntil = 0f;

        public void Burn(float seconds)
        {
            burnUntil = Time.time + seconds;
            var em = fire.emission; em.rateOverTime = 30f;
            fire.Play();
            Sfx.PlayAt(transform.position, Sfx.Whoosh, 0.5f, 0.7f);
        }

        public float Speed = 1f;
        public static float ChefSkill = 1f;   // crew upgrade: a trained chef cooks faster

        private void LateUpdate()
        {
            bool burning = Burning;
            var fe = fire.emission;
            fe.rateOverTime = burning ? 30f : 0f;
            var recipe = Recipe;
            bool player = CookZone.PlayerPresent;
            bool chef = ChefPresent;
            bool staffed = player || chef;
            bool finished = batch.Advance(Time.deltaTime * Speed * Balance.CookRate(player, chef) * (chef ? ChefSkill : 1f) * Warmth.GrillRate(transform.position) * Volcano.GrillRate, recipe.Seconds, staffed, burning,
                IngredientsReady, Output.IsFull, out bool reserveMeat);
            if (reserveMeat)
            {
                for (int i = 0; i < recipe.Meat; i++) ItemFactory.Release(Input.TakeTop(ItemType.Meat));
                for (int i = 0; i < recipe.Dough; i++) ItemFactory.Release(Dough.TakeTop(ItemType.Dough));
            }
            if (finished)
            {
                Item dish = ItemFactory.Get(Output.Accepts, cookingSkewer.position);
                Output.Add(dish, true, 0.6f);
                Received++;
            }

            bool working = staffed && !burning && batch.Started && batch.Elapsed < recipe.Seconds;
            Working = working;
            if (working && Time.time >= flipAt)
            {
                flipAt = Time.time + Balance.FlipInterval;
                Rig cook = chef ? Chef.GetComponentInChildren<Rig>() : null;
                var p = Game.I.Player;
                if (cook == null && player && !p.Moving) cook = p.Rig;
                Flip(cook);
            }
            cookingSkewer.gameObject.SetActive(batch.Started);
            bool showProgress = batch.Started || (staffed && HasWork);
            progressBar.SetActive(showProgress);
            var se = smoke.emission;
            se.rateOverTime = working ? 7f : 1.5f;
            coals.localScale = new Vector3(1.9f, 0.04f + (working ? Mathf.Abs(Mathf.Sin(Time.time * 6f)) * 0.01f : 0f), 0.8f);
            if (!showProgress) return;
            cookingSkewer.localRotation = Quaternion.Euler(batch.Elapsed * 220f, 90f, 0f);
            float k = batch.Elapsed / recipe.Seconds;
            progressFill.localScale = new Vector3(0.94f * k, 0.08f, 0.02f);
            progressFill.localPosition = new Vector3(-0.47f + 0.47f * k, 0f, -0.02f);
            progressRenderer.sharedMaterial = working ? workingFill : pausedFill;
            progressBar.transform.rotation = Game.I.Cam.transform.rotation;
        }
    }
}
