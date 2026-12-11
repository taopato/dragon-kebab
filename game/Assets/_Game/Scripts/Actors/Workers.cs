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
            s.rig = Rig.Knight(g.transform, 1.7f);
            var sword = Art.Model("Weapons/Sword", s.rig.Hand, Vector3.zero, 0.8f);
            sword.transform.localRotation = Quaternion.Euler(0, 0, 0);
            Art.SetLayerShadows(sword, false);
            s.walker = g.AddComponent<Walker>();
            s.walker.Rig = s.rig;
            s.walker.Speed = 3.6f;
            s.fighter = g.AddComponent<Fighter>();
            s.fighter.Damage = Balance.SoldierDamage * 2;
            s.fighter.Interval = Balance.SoldierAttackInterval;
            s.fighter.Range = 1.7f;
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
            Dragon prey = NearestPrey(p);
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

        // Soldiers hunt the small forest dragons only; the deep forest is the player's job.
        private static Dragon NearestPrey(Vector3 p)
        {
            Dragon best = null;
            float bestD = 40f * 40f;
            foreach (var d in Dragon.All)
            {
                if (d.Dead || d.Wave || d.Tier > 1) continue;
                float sq = (d.transform.position - p).sqrMagnitude;
                if (sq < bestD) { bestD = sq; best = d; }
            }
            return best;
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
                if (l.transform.position.z > World.DeepMinZ) continue;
                float d = (l.transform.position - p).sqrSqr();
                if (d < bestD) { bestD = d; best = l; }
            }
            return best;
        }
    }

    internal static class VecExt
    {
        public static float sqrSqr(this Vector3 v) => v.x * v.x + v.z * v.z;
    }

    public sealed class GrillChef : MonoBehaviour
    {
        private Grill grill;
        private Walker walker;
        private float think;

        public static void Create(Grill grill, Vector3 start, string look, bool animate)
        {
            var worker = Art.Empty("Grill chef", null, start).AddComponent<GrillChef>();
            worker.grill = grill;
            worker.walker = worker.gameObject.AddComponent<Walker>();
            worker.walker.Speed = Balance.StaffSpeed;
            worker.walker.Rig = Rig.Character(worker.transform, look, 1.6f, Hat.Chef);
            grill.Chef = worker.transform;
            if (animate) Tween.ScaleIn(worker.walker.Rig.transform, Vector3.one);
        }

        private void Update()
        {
            think -= Time.deltaTime;
            if (think > 0f) return;
            think = Balance.StaffThinkInterval;

            Vector3 station = grill.CookZone.transform.position;
            if (grill.Burning)
                walker.GoTo(station + Vector3.back * Balance.StaffSafeDistance);
            else if (!grill.ChefPresent)
                walker.GoTo(station);
            else
            {
                walker.Halt();
                walker.Face(grill.Position);
            }
        }
    }

    // Each porter serves a single destination and carries one product per trip.
    public sealed class ServicePorter : MonoBehaviour
    {
        private Walker walker;
        private ItemStack back;
        private Counter market;
        private DriveThru drive;
        private Zone destination, source;
        private Vector3 home;
        private ItemType product;
        private float think, transfer;
        private bool delivering;

        public static void Create(Vector3 home, string look, Counter market, DriveThru drive, bool animate)
        {
            var worker = Art.Empty("Service porter", null, home).AddComponent<ServicePorter>();
            worker.market = market;
            worker.drive = drive;
            worker.destination = drive != null ? drive.WindowZone : market.StockZone;
            worker.home = home;
            worker.walker = worker.gameObject.AddComponent<Walker>();
            worker.walker.Speed = Balance.StaffSpeed;
            worker.walker.Rig = Rig.Character(worker.transform, look, 1.6f, Hat.Fez);
            worker.back = Art.Empty("Back", worker.transform, new Vector3(0f, 0.95f, -0.42f)).AddComponent<ItemStack>();
            worker.back.Capacity = Balance.StaffCapacity;
            if (animate) Tween.ScaleIn(worker.walker.Rig.transform, Vector3.one);
        }

        private void Update()
        {
            think -= Time.deltaTime;
            transfer -= Time.deltaTime;
            if (think <= 0f)
            {
                think = Balance.StaffThinkInterval;
                ChooseWork();
            }

            walker.Rig.Carrying = !back.IsEmpty;
            if (transfer > 0f || (market != null && market.Burning)) return;
            transfer = Balance.TransferInterval;
            var display = DisplayFor(product);
            if (delivering)
            {
                if (destination.ActorPresent(transform) && display.CanAccept(product) && !back.IsEmpty)
                {
                    destination.MarkOccupied();
                    display.Add(back.TakeTop(product));
                }
            }
            else if (CanCollect(source) && source.ActorPresent(transform) && !back.IsFull
                && display.Capacity - display.Count > back.Count)
            {
                source.MarkOccupied();
                back.Add(source.Stack.TakeTop(product));
            }
        }

        private void ChooseWork()
        {
            if (market != null && market.Burning)
            {
                walker.GoTo(home);
                return;
            }

            if (delivering && back.IsEmpty)
            {
                delivering = false;
                source = null;
            }
            if (!back.IsEmpty && (!CanCollect(source) || back.IsFull || DisplayFor(product).Capacity - DisplayFor(product).Count <= back.Count))
                delivering = true;
            if (delivering)
            {
                walker.GoTo(destination.transform.position);
                return;
            }
            if (back.IsEmpty && (!CanCollect(source) || DisplayFor(product).IsFull)) SelectSource();
            walker.GoTo(source != null ? source.transform.position : home);
        }

        private void SelectSource()
        {
            source = null;
            int bestNeed = -1;
            int mostStock = 0;
            void Consider(Zone candidate)
            {
                if (!CanCollect(candidate) || (drive != null && candidate.Item == ItemType.Adana)) return;
                var display = DisplayFor(candidate.Item);
                if (display.IsFull) return;
                bool shortage = drive != null ? drive.OrderNeeds(candidate.Item) : market.OrderNeeds(candidate.Item);
                int need = Balance.StockNeed(display.Capacity - display.Count, shortage);
                if (need < bestNeed || (need == bestNeed && candidate.Stack.Count <= mostStock)) return;
                source = candidate;
                product = candidate.Item;
                bestNeed = need;
                mostStock = candidate.Stack.Count;
            }

            foreach (var grill in Game.I.Grills) Consider(grill.OutZone);
            Consider(Game.I.Ayran.OutZone);
        }

        private static bool CanCollect(Zone zone)
            => zone != null && zone.isActiveAndEnabled && !zone.Stack.IsEmpty
                && (zone.Grill == null || !zone.Grill.Burning);

        private ItemStack DisplayFor(ItemType type) => drive != null ? drive.Tray : market.DisplayFor(type);
    }

    public sealed class Barracks : MonoBehaviour
    {
        public static Barracks Create(Transform parent, Vector3 pos)
        {
            var root = Art.Empty("Barracks", parent, pos);
            var b = root.AddComponent<Barracks>();
            var tower = Art.Model("Kenney/Castle/towerSquareBase", root.transform, new Vector3(0f, 0, 0.6f), 2.2f, 0f, true);
            VillageNavigation.Block(tower.transform, Balance.BarracksFootprint, Balance.BarracksFootprint);
            var roof = Art.Model("Kenney/Castle/towerSquareRoof", root.transform, new Vector3(0f, 0, 0.6f), 2.2f, 0f, true);
            roof.transform.localPosition += Vector3.up * Art.Bounds(tower).size.y;
            root.transform.localScale = new Vector3(1f, 0.8f, 1f);
            Art.Model("Kenney/Castle/flagBannerShort", root.transform, new Vector3(-1.4f, 0f, -0.6f), 2.4f);
            Art.Model("Kenney/Town/bannerRed", root.transform, new Vector3(1.4f, 0.0f, -0.5f), 1.5f);
            Art.Model("Kenney/Castle/siegeBallista", root.transform, new Vector3(2.6f, 0f, -1.4f), 1.0f, -30f);
            return b;
        }

        public void Recruit(bool animate)
        {
            Soldier.Create(transform.position + new Vector3(Random.Range(-1f, 1f), 0, -2.2f));
            if (animate) Art.Burst(transform.position + new Vector3(0, 1, -2), Art.Hex("#90CAF9"), 16, 0.35f, 4f, 0.8f, 1f);
        }
    }
}
