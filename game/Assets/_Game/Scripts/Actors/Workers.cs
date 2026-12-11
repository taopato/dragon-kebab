using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    // Knight from the barracks: defends against waves, otherwise hunts in the forest and brings meat to the grills.
    public sealed class Soldier : MonoBehaviour
    {
        public static readonly List<Soldier> All = new List<Soldier>();
        private Walker walker;
        private Fighter fighter;
        private ItemStack back;
        private Rig rig;
        private float think;

        public static Soldier Create(Vector3 pos)
        {
            var g = new GameObject("Soldier");
            g.transform.position = pos;
            var s = g.AddComponent<Soldier>();
            s.rig = Rig.Model(g.transform, "Kenney/Castle/knightBlue", 1.5f);
            s.walker = g.AddComponent<Walker>();
            s.walker.Rig = s.rig;
            s.walker.Speed = 3.6f;
            s.fighter = g.AddComponent<Fighter>();
            s.fighter.Damage = Balance.SoldierDamage;
            s.fighter.Interval = Balance.SoldierAttackInterval;
            s.fighter.Range = 1.6f;
            s.fighter.Rig = s.rig;
            s.back = Art.Empty("Back", g.transform, new Vector3(0, 1.0f, -0.45f)).AddComponent<ItemStack>();
            s.back.Capacity = Balance.SoldierCapacity;
            var it = g.AddComponent<Interactor>();
            it.Back = s.back;
            it.CanTakeKebabs = false;
            Tween.ScaleIn(s.rig.transform, Vector3.one);
            All.Add(s);
            return s;
        }

        private void OnDestroy() => All.Remove(this);

        private void Update()
        {
            think -= Time.deltaTime;
            if (think > 0f) return;
            think = 0.25f;
            Vector3 p = transform.position;
            // 1) Wave dragons anywhere get priority.
            Dragon enemy = Fighter.Nearest(p, 40f, true);
            if (enemy != null) { Chase(enemy); return; }
            // 2) Full (or nothing left to hunt) -> feed the emptiest grill.
            Dragon prey = Fighter.Nearest(p, 40f, false, true);
            LooseItem drop = NearestDrop(p);
            if (back.IsFull || (back.Count > 0 && prey == null && drop == null))
            {
                Grill g = Game.I.EmptiestGrill();
                if (g != null) { walker.GoTo(g.InZone.transform.position, 0.3f); return; }
            }
            // 3) Pick up meat lying around, else hunt.
            if (drop != null && !back.IsFull) { walker.GoTo(drop.transform.position, 0.4f); return; }
            if (prey != null) { Chase(prey); return; }
            walker.GoTo(Game.I.Barracks.transform.position + new Vector3(Random.Range(-1.5f, 1.5f), 0, -2f), 0.3f);
        }

        private void Chase(Dragon d)
        {
            Vector3 to = d.transform.position - transform.position;
            to.y = 0f;
            if (to.magnitude > fighter.Range * 0.8f) walker.GoTo(d.transform.position, fighter.Range * 0.7f);
            else walker.Face(d.transform.position);
        }

        private static LooseItem NearestDrop(Vector3 p)
        {
            LooseItem best = null;
            float bestD = 18f * 18f;
            foreach (var l in LooseItem.All)
            {
                float d = (l.transform.position - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = l; }
            }
            return best;
        }
    }

    // Carries finished kebabs from the grills to the stall.
    public sealed class Cook : MonoBehaviour
    {
        private Walker walker;
        private ItemStack back;
        private float think;

        public static Cook Create(Vector3 pos)
        {
            var g = new GameObject("Cook");
            g.transform.position = pos;
            var c = g.AddComponent<Cook>();
            var rig = Rig.Human(g.transform, Color.white, Art.Hex("#5D4037"), Art.Hex("#E0AC69"), Hat.Chef, false, 0.95f);
            c.walker = g.AddComponent<Walker>();
            c.walker.Rig = rig;
            c.walker.Speed = 3.2f;
            c.back = Art.Empty("Back", g.transform, new Vector3(0, 0.95f, 0.45f)).AddComponent<ItemStack>();
            c.back.Capacity = 6;
            var it = g.AddComponent<Interactor>();
            it.Back = c.back;
            it.CanFeedGrills = false;
            it.CanCollectLoose = false;
            Tween.ScaleIn(rig.transform, Vector3.one);
            return c;
        }

        private void Update()
        {
            think -= Time.deltaTime;
            if (think > 0f) return;
            think = 0.25f;
            int kebabs = back.CountOf(ItemType.Kebab);
            Grill best = null;
            int most = 0;
            foreach (var g in Game.I.Grills)
                if (g.isActiveAndEnabled && g.Output.Count > most) { most = g.Output.Count; best = g; }
            bool counterFull = Game.I.Counter.Display.IsFull;
            if (kebabs > 0 && (back.IsFull || best == null) && !counterFull)
                walker.GoTo(Game.I.Counter.RegisterZone.transform.position + new Vector3(0.5f, 0, 0), 0.3f);
            else if (best != null && !back.IsFull)
                walker.GoTo(best.OutZone.transform.position, 0.3f);
            else if (kebabs > 0 && !counterFull)
                walker.GoTo(Game.I.Counter.RegisterZone.transform.position + new Vector3(0.5f, 0, 0), 0.3f);
        }
    }

    public sealed class Barracks : MonoBehaviour
    {
        public static Barracks Create(Transform parent, Vector3 pos)
        {
            var root = Art.Empty("Barracks", parent, pos);
            var b = root.AddComponent<Barracks>();
            Color wall = Art.Hex("#E7D7B9"), roof = Art.Hex("#3F6FB5"), wood = Art.Hex("#8D6E63");
            Art.Prim(PrimitiveType.Cube, root.transform, new Vector3(0, 0.9f, 0.3f), new Vector3(3.2f, 1.8f, 2.4f), wall);
            Art.Prim(PrimitiveType.Cube, root.transform, new Vector3(0, 2.05f, 0.3f), new Vector3(3.5f, 0.5f, 2.7f), roof);
            Art.Prim(PrimitiveType.Cube, root.transform, new Vector3(0, 2.45f, 0.3f), new Vector3(2.6f, 0.35f, 1.9f), roof * 0.9f);
            Art.Prim(PrimitiveType.Cube, root.transform, new Vector3(0, 0.65f, -0.92f), new Vector3(1.0f, 1.3f, 0.06f), wood);
            Art.Model("Kenney/Castle/flagBannerShort", root.transform, new Vector3(1.3f, 0f, -1.1f), 2.6f);
            Art.Model("Kenney/Town/bannerRed", root.transform, new Vector3(-1.2f, 0.4f, -0.95f), 1.3f);
            // Training dummy.
            Art.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(2.4f, 0.6f, -1.2f), new Vector3(0.1f, 0.6f, 0.1f), wood);
            Art.Prim(PrimitiveType.Capsule, root.transform, new Vector3(2.4f, 1.15f, -1.2f), new Vector3(0.4f, 0.35f, 0.4f), Art.Hex("#D7B98E"));
            return b;
        }

        public void Recruit(bool animate)
        {
            Soldier.Create(transform.position + new Vector3(Random.Range(-1f, 1f), 0, -2.2f));
            if (animate) Art.Burst(transform.position + new Vector3(0, 1, -2), Art.Hex("#90CAF9"), 16, 0.35f, 4f, 0.8f, 1f);
        }
    }
}
