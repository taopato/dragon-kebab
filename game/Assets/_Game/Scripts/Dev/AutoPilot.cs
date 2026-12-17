using UnityEngine;
using UnityEngine.AI;

namespace DragonKebab
{
    // Plays the core loop by itself (smoke test and screenshot runs): sell, collect, unlock, cook, hunt.
    public sealed class AutoPilot : MonoBehaviour
    {
        private NavMeshPath route;
        private Vector3[] corners = System.Array.Empty<Vector3>();
        private int corner;
        private float think;
        private Grill feeding;
        public string Doing;

        private void Awake() => route = new NavMeshPath();

        private void Update()
        {
            var g = Game.I;
            var p = g.Player;
            think -= Time.deltaTime;
            if (think <= 0f)
            {
                think = Balance.NavigationRetry;
                Vector3 goal = Decide(g, p);
                if (VillageNavigation.TryPoint(goal, out var destination)
                    && NavMesh.CalculatePath(p.transform.position, destination, NavMesh.AllAreas, route))
                    corners = route.corners;
                else corners = System.Array.Empty<Vector3>();
                corner = 1;
            }
            Vector2 input = Vector2.zero;
            while (corner < corners.Length)
            {
                Vector3 direction = corners[corner] - p.transform.position;
                float stop = corner == corners.Length - 1 ? Balance.AutoPilotStopDistance : Balance.NavigationCornerTolerance;
                if (direction.sqrSqr() > stop * stop)
                {
                    input = new Vector2(direction.x, direction.z).normalized;
                    break;
                }
                corner++;
            }
            p.AutoInput = input;
        }

        private Vector3 Decide(Game g, Player p)
        {
            if (g.Unlocks.IsUnlocked("king") && !Regions.IsDone(Regions.Playing.Id))
            {
                Doing = "defend against the king";
                foreach (var dragon in Dragon.All)
                    if (dragon.Wave && dragon.Kind == DragonKind.Elder && !dragon.Dead) return dragon.transform.position;
                return World.GatePos + Balance.DefenseRallyOffset;
            }
            if (g.Waves.LootReady) { Doing = "raid loot"; return g.Waves.LootPosition; }
            if (g.Quests != null && g.Quests.Done) g.Quests.Claim();
            var back = p.Back;
            int meat = back.CountOf(ItemType.Meat);
            var counter = g.Counter;
            if (counter.CanReceive(back)) { Doing = "stock"; return counter.StockZone.transform.position; }
            if (ServicePorter.All.Count == 0 && g.Ayran.isActiveAndEnabled && !g.Ayran.Output.IsEmpty
                && back.CanAccept(ItemType.Ayran) && !counter.AyranDisplay.IsFull
                && (counter.AyranDisplay.Count < Balance.DrinkReserve || counter.OrderNeeds(ItemType.Ayran)))
            { Doing = "take drinks"; return g.Ayran.OutZone.transform.position; }
            if (g.Drive != null && g.Drive.isActiveAndEnabled && g.Drive.MoneyPile.Count > 0) { Doing = "drive money"; return g.Drive.MoneyZone.transform.position; }
            foreach (var d in g.Unlocks.VisiblePads())
                if (g.Economy.Money >= d.Pad.Remaining) { Doing = "unlock " + d.Id; return d.PadPos; }
            // Improve combat and carrying capacity once the cashier frees the player from the counter.
            if (g.Unlocks.IsUnlocked("smith") && g.Unlocks.IsUnlocked("chef1"))
            {
                UpgradeDef cheap = null;
                foreach (var u in g.Upgrades.Defs)
                    if (u.Visible() && !g.Upgrades.IsMax(u) && g.Upgrades.Price(u) <= g.Economy.Money && (cheap == null || g.Upgrades.Price(u) < g.Upgrades.Price(cheap))) cheap = u;
                if (cheap != null)
                {
                    Vector3 tent = World.TentPos + new Vector3(0, 0, -1.9f);
                    if ((p.transform.position - tent).sqrMagnitude < 1f) g.Upgrades.Buy(cheap, false);
                    Doing = "upgrade " + cheap.Id;
                    return tent;
                }
            }
            if (!counter.Burning && !counter.RegisterZone.ActorPresent(counter.Cashier) && counter.HasOrderToServe)
            { Doing = "serve"; return counter.RegisterZone.transform.position; }
            if (counter.MoneyPile.Count > 0) { Doing = "money"; return counter.MoneyZone.transform.position; }
            if (Volcano.Active && Bucketeer.All.Count == 0)
                foreach (var t in Grill.Targets)
                    if (t.Active && t.Burning) { Doing = "douse"; return t.Position + Vector3.back * 1.9f; }
            if (Warmth.Active)
            {
                if (back.CountOf(ItemType.Wood) > 0) { Doing = "fuel"; return Warmth.Fire.FuelZone.transform.position; }
                var wood = Warmth.Guide(p);
                if (wood.HasValue && back.IsEmpty) { Doing = "wood"; return wood.Value; }
            }
            if (meat == 0 || feeding == null || feeding.Input.IsFull) feeding = null;
            if (feeding != null) { Doing = "feed"; return feeding.InZone.transform.position; }

            Grill ready = null, cooking = null;
            foreach (var gr in g.Grills)
            {
                if (!gr.Active || counter.DisplayFor(gr.Output.Accepts).IsFull) continue;
                if (!gr.Output.IsEmpty && (ready == null || gr.Output.Count > ready.Output.Count)) ready = gr;
                if (gr.CanCook && !gr.ChefPresent && (cooking == null || gr.Received < cooking.Received)) cooking = gr;
            }
            if (ready != null && back.CanAccept(ready.Output.Accepts) && (cooking == null || ready.Output.IsFull || ready.Output.Count >= 3))
            { Doing = "take"; return ready.OutZone.transform.position; }
            if (cooking != null && !back.IsFull)
            { Doing = "cook"; return cooking.CookZone.transform.position; }
            Dragon prey = null;
            float bestPrey = float.MaxValue;
            foreach (var d in Dragon.All)
            {
                if (d.Dead || !d.CanBeHurtBy(p.WeaponTier)) continue;
                float dd = (d.transform.position - p.transform.position).sqrMagnitude;
                if (dd < bestPrey) { bestPrey = dd; prey = d; }
            }
            if (meat > 0 && (back.IsFull || prey == null || meat >= 3))
            {
                feeding = g.EmptiestGrill();
                if (feeding != null) { Doing = "feed"; return feeding.InZone.transform.position; }
            }
            if (back.CanAccept(ItemType.Meat) && meat == 0 && g.Depot.isActiveAndEnabled && !g.Depot.Stock.IsEmpty
                && SupplyPorter.All.Count == 0 && g.EmptiestGrill() != null)
            { Doing = "take meat from depot"; return g.Depot.OutZone.transform.position; }
            LooseItem nearest = null;
            float best = float.MaxValue;
            foreach (var l in LooseItem.All)
            {
                float dd = (l.transform.position - p.transform.position).sqrMagnitude;
                if (dd < best) { best = dd; nearest = l; }
            }
            if (nearest != null && back.CanAccept(nearest.Type)) { Doing = "loot"; return nearest.transform.position; }
            if (prey != null && back.CanAccept(ItemType.Meat)) { Doing = "hunt"; return prey.transform.position; }
            Doing = "idle";
            return new Vector3(0, 0, 10f);
        }
    }
}
