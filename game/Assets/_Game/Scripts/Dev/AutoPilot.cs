using UnityEngine;

namespace DragonKebab
{
    // Plays the core loop by itself (smoke test and screenshot runs): sell, collect, unlock, cook, hunt.
    public sealed class AutoPilot : MonoBehaviour
    {
        private Vector3 goal;
        private float think;
        public string Doing;

        private void Update()
        {
            var g = Game.I;
            var p = g.Player;
            think -= Time.deltaTime;
            if (think <= 0f) { think = 0.25f; goal = Decide(g, p); }
            Vector3 d = goal - p.transform.position;
            d.y = 0f;
            p.AutoInput = d.magnitude < 0.35f ? Vector2.zero : new Vector2(d.x, d.z).normalized;
        }

        private Vector3 Decide(Game g, Player p)
        {
            var back = p.Back;
            int meat = back.CountOf(ItemType.Meat);
            var counter = g.Counter;
            Vector3 register = counter.RegisterZone.transform.position;

            if (counter.CanReceive(back)) { Doing = "sell"; return register; }
            if (g.Drive != null && g.Drive.isActiveAndEnabled && g.Drive.MoneyPile.Count > 0) { Doing = "drive money"; return g.Drive.MoneyZone.transform.position; }
            // Cheapest affordable upgrade at the smith's tent.
            if (g.Unlocks.IsUnlocked("smith"))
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
            if (!counter.CashierHired && counter.Queue.Count > 0)
            {
                var front = counter.Queue[0];
                if ((front.Wants > 0 && !counter.DisplayFor(front.Dish).IsEmpty)
                    || (front.WantsAyran > 0 && !counter.AyranDisplay.IsEmpty)) { Doing = "serve"; return register; }
            }
            if (counter.MoneyPile.Count > 0) { Doing = "money"; return counter.MoneyZone.transform.position; }
            foreach (var d in g.Unlocks.VisiblePads())
                if (g.Economy.Money >= d.Pad.Remaining) { Doing = "unlock " + d.Id; return d.PadPos; }
            Grill ready = null;
            foreach (var gr in g.Grills)
                if (gr.isActiveAndEnabled && !counter.DisplayFor(gr.Output.Accepts).IsFull
                    && gr.Output.Count >= 3 && (ready == null || gr.Output.Count > ready.Output.Count)) ready = gr;
            bool stuck = ready != null && (ready.Output.IsFull || ready.Input.IsFull);
            if ((meat == 0 || stuck) && ready != null && !back.IsFull) { Doing = "take"; return ready.OutZone.transform.position; }
            Dragon prey = null;
            float bestPrey = float.MaxValue;
            foreach (var d in Dragon.All)
            {
                if (d.Dead || !d.CanBeHurtBy(p.WeaponTier)) continue;
                float dd = (d.transform.position - p.transform.position).sqrMagnitude;
                if (dd < bestPrey) { bestPrey = dd; prey = d; }
            }
            if (meat > 0 && (back.IsFull || prey == null || meat >= 6))
            {
                var grill = g.EmptiestGrill();
                if (grill != null) { Doing = "feed"; return grill.InZone.transform.position; }
            }
            LooseItem nearest = null;
            float best = float.MaxValue;
            foreach (var l in LooseItem.All)
            {
                float dd = (l.transform.position - p.transform.position).sqrMagnitude;
                if (dd < best) { best = dd; nearest = l; }
            }
            if (nearest != null && !back.IsFull) { Doing = "loot"; return nearest.transform.position; }
            if (prey != null && !back.IsFull) { Doing = "hunt"; return prey.transform.position; }
            foreach (var gr in g.Grills)
                if (gr.isActiveAndEnabled && !counter.DisplayFor(gr.Output.Accepts).IsFull
                    && gr.Output.Count > 0 && !back.IsFull) { Doing = "take"; return gr.OutZone.transform.position; }
            Doing = "idle";
            return new Vector3(0, 0, 10f);
        }
    }
}
