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
        private LooseItem claim;      // the meat this soldier is walking to (others leave it alone)
        private float idleSince;
        private Duty duty;
        private float think, transfer, timeout;
        private int health = Balance.SoldierHp(Game.I != null && Game.I.Save != null ? Game.I.Save.GetLevel("soldierhp") : 0);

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
            // Hits whatever dragon is in reach, the hunted one first: no running alongside a dragon without swinging.
            soldier.fighter.Preferred = () => soldier.target;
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
                health = Balance.SoldierHp(Game.I.Save.GetLevel("soldierhp"));
                walker.Warp(home);
                walker.enabled = true;
                fighter.enabled = true;
                rig.gameObject.SetActive(true);
                duty = Duty.Idle;
            }

            var game = Game.I;
            walker.Speed = Balance.StaffSpeed * Balance.StaffSpeedFactor(game.Save.GetLevel("staffspeed"));
            fighter.Damage = Balance.SoldierDamage + game.Save.GetLevel("soldierpower");
            back.Capacity = Balance.SoldierCapacity + game.Save.GetLevel("soldierbag") * 2;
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
                // Pick up any meat within reach, not only the one we were heading for.
                var drop = NearestDrop(transform.position, Balance.PickupRadius, false);
                if (drop != null)
                {
                    back.Add(drop.Claim());
                    if (drop == claim) claim = null;
                }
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
                    if (Fighter.InReach(position, target, fighter.Range))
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

            // Outside a wave the soldier picks the most useful job, re-checked every think:
            //   1. basket full            -> bank the meat at the depot
            //   2. meat lying around      -> collect the nearest piece nobody else is fetching
            //   3. just killed something  -> wait a moment at the body for the drops
            //   4. a dragon to hunt       -> hunt it
            //   5. nothing to do          -> bank a half-full basket (or after a short wait), else go home
            if (back.IsFull)
            {
                claim = null;
                Deliver(game);
                return;
            }
            claim = NearestDrop(position, Balance.SoldierLootSearch, true);
            if (claim != null)
            {
                duty = Duty.Looting;
                idleSince = Time.time;
                walker.GoTo(claim.transform.position);
                return;
            }
            if (duty == Duty.Looting && Time.time < timeout)
            {
                walker.GoTo(lootCenter);
                return;
            }
            target = FindPrey(position, game.Save.GetLevel("soldierarmor") > 0);
            if (target != null)
            {
                duty = Duty.Hunting;
                idleSince = Time.time;
                timeout = Time.time + Balance.SoldierHuntTimeout;
                Chase(target);
                return;
            }
            if (duty != Duty.Delivering && duty != Duty.Idle) idleSince = Time.time;
            bool worthIt = back.Count * 2 >= back.Capacity || Time.time - idleSince > Balance.SoldierIdleBank;
            if (!back.IsEmpty && (duty == Duty.Delivering || worthIt))
            {
                Deliver(game);
                return;
            }
            duty = Duty.Idle;
            walker.GoTo(home);
        }

        private void Deliver(Game game)
        {
            if (!game.Depot.isActiveAndEnabled) { duty = Duty.Idle; walker.GoTo(home); return; }
            duty = Duty.Delivering;
            walker.GoTo(game.Depot.InZone.transform.position);
        }

        private void Chase(Dragon dragon)
        {
            Vector3 position = dragon.transform.position;
            // Stop as soon as the sword reaches the body; no need to walk into the dragon.
            if (!Fighter.InReach(transform.position, dragon, fighter.Range * 0.85f))
                walker.GoTo(position, Mathf.Max(0.3f, fighter.Range * 0.7f + Fighter.BodyRadius(dragon) - Balance.NavigationArrivalTolerance));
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

        // Nearest ready meat in the forest within range; reserved: skip pieces another soldier is fetching.
        private LooseItem NearestDrop(Vector3 position, float range, bool reserved)
        {
            LooseItem nearest = null;
            float best = range * range;
            foreach (var drop in LooseItem.All)
            {
                if (!drop.Ready || drop.Type != ItemType.Meat || drop.transform.position.z > World.MaxZ) continue;
                float distance = (drop.transform.position - position).sqrSqr();
                if (distance >= best) continue;
                if (reserved && TakenByOther(drop)) continue;
                nearest = drop;
                best = distance;
            }
            return nearest;
        }

        private bool TakenByOther(LooseItem drop)
        {
            foreach (var soldier in All)
                if (soldier != this && soldier.claim == drop && soldier.duty == Duty.Looting) return true;
            return false;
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
            worker.walker = worker.gameObject.AddComponent<Walker>(); worker.walker.Staff = true;
            worker.walker.Speed = Balance.StaffSpeed;
            worker.walker.Rig = Rig.Character(worker.transform, look, 1.6f, Hat.Chef);
            Props.Tongs(worker.walker.Rig.Hand);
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

    // Service porters carry finished food from the grills (and the ayran barrel) to whichever sales point needs it
    // most: the market stall or the drive-thru window. Food already on its way with another porter counts as stock,
    // so two porters never race to fill the same display while the other one runs dry.
    public sealed class ServicePorter : MonoBehaviour
    {
        public static readonly List<ServicePorter> All = new List<ServicePorter>();

        private Walker walker;
        private ItemStack back;
        private Zone destination, source;
        private Vector3 home;
        private ItemType product;
        private float think, transfer;
        private bool delivering;

        public int Carried => back.Count;
        public int DrinksInTransit => back.CountOf(ItemType.Ayran);
        public string Describe() => $"{(destination == null ? "-" : IsDrive(destination) ? "drive" : "stall")}:{product}:{back.Count}{(delivering ? "D" : "")}";

        public static void Create(Vector3 home, string look, bool animate)
        {
            var worker = Art.Empty("Service porter", null, home).AddComponent<ServicePorter>();
            worker.home = home;
            worker.walker = worker.gameObject.AddComponent<Walker>(); worker.walker.Staff = true;
            worker.walker.Speed = Balance.StaffSpeed;
            worker.walker.Rig = Rig.Character(worker.transform, look, 1.6f, Hat.Fez);
            worker.back = Art.Empty("Back", worker.transform, new Vector3(0f, 0.95f, -0.42f)).AddComponent<ItemStack>();
            worker.back.Capacity = Balance.StaffCapacity;
            if (animate) Tween.ScaleIn(worker.walker.Rig.transform, Vector3.one);
            All.Add(worker);
        }

        private void OnDestroy() => All.Remove(this);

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
            if (transfer > 0f || destination == null || Closed(destination)) return;
            transfer = Balance.TransferInterval;
            var display = Display(destination, product);
            if (delivering)
            {
                if (destination.ActorPresent(transform) && display.CanAccept(product) && back.CountOf(product) > 0)
                {
                    destination.MarkOccupied();
                    display.Add(back.TakeTop(product), true, 0.6f);
                }
            }
            else if (CanCollect(source) && source.ActorPresent(transform) && !back.IsFull
                && Free(destination, product, this) > back.Count)
            {
                source.MarkOccupied();
                back.Add(source.Stack.TakeTop(product), true, 0.6f);
            }
        }

        private void ChooseWork()
        {
            if (delivering && back.IsEmpty)
            {
                delivering = false;
                source = null;
                destination = null;
            }
            if (destination != null && Closed(destination))
            {
                // The stall caught fire or closed: take the food to the other sales point instead.
                destination = back.IsEmpty ? null : BestDestination(product, out _);
                if (destination == null) { walker.GoTo(home); return; }
            }
            if (!back.IsEmpty && (back.IsFull || !CanCollect(source) || Free(destination, product, this) <= back.Count))
                delivering = true;
            if (delivering)
            {
                if (back.CountOf(product) == 0) { delivering = false; return; }
                if (!Display(destination, product).CanAccept(product))
                {
                    // This shelf is full: the other sales point may be waiting for exactly this food.
                    var other = BestDestination(product, out _);
                    if (other != null) destination = other;
                }
                walker.GoTo(destination.transform.position);
                return;
            }
            if (back.IsEmpty && (!CanCollect(source) || destination == null || Free(destination, product, this) <= 0)) SelectTask();
            walker.GoTo(source != null ? source.transform.position : home);
        }

        // Picks the product source and the sales point whose shelf is emptiest relative to what customers want now.
        private void SelectTask()
        {
            source = null;
            destination = null;
            int bestNeed = 0;
            int mostStock = 0;
            void Consider(Zone candidate)
            {
                if (!CanCollect(candidate)) return;
                Zone target = BestDestination(candidate.Item, out int need);
                if (target == null || need < bestNeed || (need == bestNeed && candidate.Stack.Count <= mostStock)) return;
                source = candidate;
                destination = target;
                product = candidate.Item;
                bestNeed = need;
                mostStock = candidate.Stack.Count;
            }

            foreach (var grill in Game.I.Grills) Consider(grill.OutZone);
            if (Game.I.Ayran != null) Consider(Game.I.Ayran.OutZone);
        }

        private Zone BestDestination(ItemType item, out int bestNeed)
        {
            Zone best = null;
            bestNeed = 0;
            foreach (var zone in SalesPoints())
            {
                if (!Accepts(zone, item)) continue;
                int free = Free(zone, item, this);
                if (free <= 0) continue;
                var display = Display(zone, item);
                int need = Balance.ShelfPriority(display.CountOf(item) + Mathf.Max(0, display.RoomFor(item) - free), free, Shortage(zone, item));
                if (need <= bestNeed) continue;
                best = zone;
                bestNeed = need;
            }
            return best;
        }

        private static IEnumerable<Zone> SalesPoints()
        {
            var game = Game.I;
            if (game.Counter != null && game.Counter.isActiveAndEnabled && !game.Counter.Burning) yield return game.Counter.StockZone;
            if (game.Drive != null && game.Drive.isActiveAndEnabled && game.Drive.Cashier != null) yield return game.Drive.WindowZone;
        }

        private static bool Closed(Zone zone)
        {
            var game = Game.I;
            if (zone == game.Counter.StockZone) return !game.Counter.isActiveAndEnabled || game.Counter.Burning;
            return game.Drive == null || !game.Drive.isActiveAndEnabled;
        }

        private static bool IsDrive(Zone zone) => Game.I.Drive != null && zone == Game.I.Drive.WindowZone;

        // The drive-thru sells kebab and ayran; Adana stays at the stall for the knights.
        private static bool Accepts(Zone zone, ItemType item)
            => !(IsDrive(zone) && item == ItemType.Adana) && Display(zone, item).Capacity > 0;

        private static ItemStack Display(Zone zone, ItemType item)
            => IsDrive(zone) ? Game.I.Drive.Tray : Game.I.Counter.DisplayFor(item);

        private static bool Shortage(Zone zone, ItemType item)
            => IsDrive(zone) ? Game.I.Drive.OrderNeeds(item) : Game.I.Counter.OrderNeeds(item);

        // Free shelf slots minus food other porters are already bringing there.
        private static int Free(Zone zone, ItemType item, ServicePorter asking)
        {
            if (zone == null) return 0;
            var display = Display(zone, item);
            int free = display.RoomFor(item);
            int total = display.Capacity - display.Count;
            foreach (var porter in All)
            {
                if (porter == asking || porter.destination != zone) continue;
                int incoming = Mathf.Max(porter.back.Count, porter.delivering ? 0 : 1);
                if (porter.product == item) free -= incoming;
                else if (IsDrive(zone)) total -= incoming;   // the drive-thru tray is shared by every product
            }
            return Mathf.Min(free, total);
        }

        private static bool CanCollect(Zone zone)
            => zone != null && zone.isActiveAndEnabled && !zone.Stack.IsEmpty
                && (zone.Grill == null || !zone.Grill.Burning);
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
            porter.walker = porter.gameObject.AddComponent<Walker>(); porter.walker.Staff = true;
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

        // Lowest raw-meat level wins, counting meat other porters are already carrying there.
        // A grill with a chef comes first: meat on an unstaffed grill waits until the player cooks it.
        private Grill ChooseGrill()
        {
            Grill best = null;
            float lowestFill = float.PositiveInfinity;
            float nearest = float.PositiveInfinity;
            foreach (var grill in Game.I.Grills)
            {
                int incoming = 0;
                foreach (var porter in All)
                    if (porter != this && porter.target == grill) incoming += porter.back.Count;
                int stock = grill.Input.Count + incoming;
                if (!CanDeliver(grill) || !Balance.NeedsMeat(stock, grill.Input.Capacity)) continue;
                float fill = (float)stock / grill.Input.Capacity + (grill.Chef != null ? 0f : Balance.UnstaffedGrillPenalty);
                if (grill.Output.Accepts == ItemType.Adana && grill.Output.IsEmpty && Game.I.Counter.AdanaDisplay.IsEmpty
                    && stock < Balance.RegionalRecipe(ItemType.Adana, RegionProfile.Theme).Meat)
                    fill -= Balance.SpecialtyStockUrgency;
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
