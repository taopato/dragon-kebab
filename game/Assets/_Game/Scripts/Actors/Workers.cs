using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    public sealed class Soldier : MonoBehaviour
    {
        private enum Duty { Idle, Hunting, Looting, Delivering, Defending, Fainted }

        public static readonly List<Soldier> All = new List<Soldier>();
        private Walker walker;
        private Fighter fighter;
        private ItemStack back;
        private Rig rig;
        private Vector3 home, lootCenter;
        private Dragon target;
        private Duty duty;
        private float think, transfer, timeout;
        private int health = Balance.SoldierHealth;

        public int MeatCarried => back.Count;
        public bool Fainted => duty == Duty.Fainted;

        public static Soldier Create(Vector3 home)
        {
            var soldier = Art.Empty("Soldier", null, home).AddComponent<Soldier>();
            soldier.home = home;
            soldier.rig = Rig.Knight(soldier.transform, 1.7f);
            var sword = Art.Model("Weapons/Sword", soldier.rig.Hand, Vector3.zero, 0.8f);
            sword.transform.localRotation = Quaternion.identity;
            Art.SetLayerShadows(sword, false);
            soldier.walker = soldier.gameObject.AddComponent<Walker>();
            soldier.walker.Rig = soldier.rig;
            soldier.fighter = soldier.gameObject.AddComponent<Fighter>();
            soldier.fighter.Interval = Balance.SoldierAttackInterval;
            soldier.fighter.Range = Balance.SoldierReach;
            soldier.fighter.Rig = soldier.rig;
            soldier.fighter.TargetFilter = dragon => dragon == soldier.target;
            soldier.back = Art.Empty("Back", soldier.transform, new Vector3(0, 1f, -0.45f)).AddComponent<ItemStack>();
            soldier.back.AnyType = false;
            soldier.back.Accepts = ItemType.Meat;
            Tween.ScaleIn(soldier.rig.transform, Vector3.one);
            All.Add(soldier);
            return soldier;
        }

        private void OnDestroy() => All.Remove(this);

        public bool Hunts(Dragon dragon) => target == dragon && duty == Duty.Hunting;

        public void Hurt(int damage)
        {
            if (Fainted || damage <= 0) return;
            health -= damage;
            if (health > 0) return;

            duty = Duty.Fainted;
            target = null;
            timeout = Time.time + Balance.SoldierRespawnTime;
            LooseItem.Drop(ItemType.Meat, transform.position, back.Count);
            back.Clear();
            fighter.enabled = false;
            walker.enabled = false;
            rig.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (Fainted)
            {
                if (Time.time < timeout) return;
                health = Balance.SoldierHealth;
                walker.Warp(home);
                walker.enabled = true;
                fighter.enabled = true;
                rig.gameObject.SetActive(true);
                duty = Duty.Idle;
            }

            var game = Game.I;
            walker.Speed = Balance.StaffSpeed * Balance.StaffSpeedFactor(game.Save.GetLevel("staffspeed"));
            fighter.Damage = Balance.SoldierDamage + game.Save.GetLevel("soldierpower");
            back.Capacity = Balance.SoldierCapacity + game.Save.GetLevel("staffbag");
            rig.Carrying = !back.IsEmpty;

            think -= Time.deltaTime;
            if (game.Waves.Active != (duty == Duty.Defending))
            {
                target = null;
                duty = game.Waves.Active ? Duty.Defending : Duty.Idle;
                think = 0f;
            }
            if (think <= 0f)
            {
                think = Balance.StaffThinkInterval;
                Decide(game);
            }
            transfer -= Time.deltaTime;
            if (transfer > 0f) return;
            transfer = Balance.TransferInterval;
            if (duty == Duty.Delivering && game.Depot.InZone.ActorPresent(transform))
                game.Depot.Receive(back);
            else if (duty == Duty.Looting && !back.IsFull)
            {
                var drop = FindDrop();
                if (drop != null && (drop.transform.position - transform.position).sqrSqr() <= Balance.PickupRadius * Balance.PickupRadius)
                    back.Add(drop.Claim());
            }
        }

        private void Decide(Game game)
        {
            Vector3 position = transform.position;
            if (duty == Duty.Defending)
            {
                Vector3 rally = World.GatePos + Balance.DefenseRallyOffset;
                target = Fighter.Nearest(rally, Balance.SoldierDefenseRange, waveOnly: true);
                if (target == null) walker.GoTo(rally);
                else Chase(target);
                return;
            }

            if (duty == Duty.Hunting)
            {
                if (target != null && target.Dead)
                {
                    lootCenter = target.transform.position;
                    timeout = Time.time + Balance.SoldierLootWait;
                    target = null;
                    duty = Duty.Looting;
                }
                else if (target != null && Time.time < timeout && target.transform.position.z <= World.MaxZ)
                {
                    if ((target.transform.position - position).sqrSqr() <= fighter.Range * fighter.Range)
                        timeout = float.PositiveInfinity;
                    Chase(target);
                    return;
                }
                else
                {
                    target = null;
                    duty = Duty.Idle;
                    walker.GoTo(home);
                    return;
                }
            }

            if (duty == Duty.Looting && !back.IsFull)
            {
                var drop = FindDrop();
                if (drop != null) { walker.GoTo(drop.transform.position); return; }
                if (Time.time < timeout) { walker.GoTo(lootCenter); return; }
                duty = Duty.Idle;
            }

            if (duty == Duty.Delivering && back.IsEmpty) duty = Duty.Idle;
            if (duty != Duty.Delivering && !back.IsFull)
                target = FindPrey(position, game.Save.GetLevel("soldierarmor") > 0);
            if (target != null)
            {
                duty = Duty.Hunting;
                timeout = Time.time + Balance.SoldierHuntTimeout;
                Chase(target);
            }
            else if (!back.IsEmpty && game.Depot.isActiveAndEnabled)
            {
                duty = Duty.Delivering;
                walker.GoTo(game.Depot.InZone.transform.position);
            }
            else
            {
                duty = Duty.Idle;
                walker.GoTo(home);
            }
        }

        private void Chase(Dragon dragon)
        {
            Vector3 position = dragon.transform.position;
            if ((position - transform.position).sqrSqr() > fighter.Range * fighter.Range)
                walker.GoTo(position, fighter.Range - Balance.NavigationArrivalTolerance * 2f);
            else
            {
                walker.Halt();
                walker.Face(position);
            }
        }

        private static Dragon FindPrey(Vector3 position, bool armor)
        {
            Dragon best = null;
            float nearest = float.PositiveInfinity;
            foreach (var dragon in Dragon.All)
            {
                if (dragon.Dead || dragon.Wave || dragon.Tier > (armor ? 2 : 1)
                    || dragon.transform.position.z > (armor ? World.MaxZ : Mathf.Min(World.MaxZ, World.DeepMinZ))) continue;

                float distance = (position - dragon.transform.position).sqrSqr();
                if (distance >= nearest) continue;
                int hunters = 0;
                foreach (var soldier in All)
                    if (soldier.Hunts(dragon)) hunters++;
                if (hunters >= Balance.SoldiersPerTarget) continue;
                nearest = distance;
                best = dragon;
            }
            return best;
        }

        private LooseItem FindDrop()
        {
            LooseItem nearest = null;
            float best = float.PositiveInfinity;
            foreach (var drop in LooseItem.All)
            {
                if (!drop.Ready || drop.Type != ItemType.Meat
                    || drop.transform.position.z > World.MaxZ
                    || (drop.transform.position - lootCenter).sqrSqr() > Balance.SoldierLootRange * Balance.SoldierLootRange) continue;

                float distance = (drop.transform.position - transform.position).sqrSqr();
                if (distance >= best) continue;
                nearest = drop;
                best = distance;
            }
            return nearest;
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

            walker.Speed = Balance.StaffSpeed * Balance.StaffSpeedFactor(Game.I.Save.GetLevel("staffspeed"));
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

            var save = Game.I.Save;
            walker.Speed = Balance.StaffSpeed * Balance.StaffSpeedFactor(save.GetLevel("staffspeed"));
            back.Capacity = Balance.StaffCapacity + save.GetLevel("staffbag");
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

    public sealed class SupplyPorter : MonoBehaviour
    {
        public static readonly List<SupplyPorter> All = new List<SupplyPorter>();
        private MeatDepot depot;
        private Walker walker;
        private ItemStack back;
        private Grill target;
        private float think, transfer;
        private bool delivering;

        public int MeatCarried => back.Count;

        public static void Create(MeatDepot depot, Vector3 start, string look, bool animate)
        {
            var porter = Art.Empty("Supply porter", null, start).AddComponent<SupplyPorter>();
            porter.depot = depot;
            porter.walker = porter.gameObject.AddComponent<Walker>();
            porter.walker.Rig = Rig.Character(porter.transform, look, 1.6f, Hat.Fez);
            porter.back = Art.Empty("Back", porter.transform, new Vector3(0f, 0.95f, -0.42f)).AddComponent<ItemStack>();
            porter.back.AnyType = false;
            porter.back.Accepts = ItemType.Meat;
            if (animate) Tween.ScaleIn(porter.walker.Rig.transform, Vector3.one);
            All.Add(porter);
        }

        private void OnDestroy() => All.Remove(this);

        private void Update()
        {
            var save = Game.I.Save;
            walker.Speed = Balance.StaffSpeed * Balance.StaffSpeedFactor(save.GetLevel("staffspeed"));
            back.Capacity = Balance.StaffCapacity + save.GetLevel("staffbag");
            walker.Rig.Carrying = !back.IsEmpty;

            think -= Time.deltaTime;
            if (think <= 0f)
            {
                think = Balance.StaffThinkInterval;
                Decide();
            }
            transfer -= Time.deltaTime;
            if (transfer > 0f || !CanDeliver(target)) return;
            transfer = Balance.TransferInterval;
            if (delivering)
            {
                if (target.InZone.ActorPresent(transform)) depot.Supply(target, back);
            }
            else if (depot.OutZone.ActorPresent(transform) && target.Input.Capacity - target.Input.Count > back.Count
                && depot.Stock.TransferTo(back, ItemType.Meat))
                depot.OutZone.MarkOccupied();
        }

        private void Decide()
        {
            if (delivering && back.IsEmpty)
            {
                delivering = false;
                target = null;
            }
            if (!CanDeliver(target) || (back.IsEmpty && !Balance.NeedsMeat(target.Input.Count, target.Input.Capacity)))
                target = ChooseGrill();
            if (!back.IsEmpty && (back.IsFull || depot.Stock.IsEmpty || target == null
                || target.Input.Capacity - target.Input.Count <= back.Count))
                delivering = true;

            if (delivering && target != null) walker.GoTo(target.InZone.transform.position);
            else walker.GoTo(depot.OutZone.transform.position);
        }

        private Grill ChooseGrill()
        {
            Grill best = null;
            float lowestFill = float.PositiveInfinity;
            float nearest = float.PositiveInfinity;
            foreach (var grill in Game.I.Grills)
            {
                if (!CanDeliver(grill) || !Balance.NeedsMeat(grill.Input.Count, grill.Input.Capacity)) continue;
                float fill = (float)grill.Input.Count / grill.Input.Capacity;
                float distance = (transform.position - grill.InZone.transform.position).sqrSqr();
                if (fill > lowestFill || (fill == lowestFill && distance >= nearest)) continue;
                best = grill;
                lowestFill = fill;
                nearest = distance;
            }
            return best;
        }

        private static bool CanDeliver(Grill grill)
            => grill != null && grill.Active && !grill.Burning && !grill.Input.IsFull;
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
