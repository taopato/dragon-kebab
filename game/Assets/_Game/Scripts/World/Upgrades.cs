using System;
using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    public enum UpgradeTab { You, Crew, Shop }

    public sealed class UpgradeDef
    {
        public UpgradeTab Tab;
        public string Id;
        public int[] Prices;
        public Func<int, string> Effect;     // text for level -> level+1
        public Action<int, bool> Apply;      // level, animate
        public Func<bool> Visible = () => true;
        public Texture2D Icon;
        public Color IconTint = Color.white;
        public int Max => Prices.Length;
        public string Name => Loc.T("up." + Id);
    }

    // Levelled upgrades bought at the smith's tent. Levels are saved; Apply() is replayed on load.
    public sealed class Upgrades
    {
        public readonly List<UpgradeDef> Defs = new List<UpgradeDef>();
        public event Action<UpgradeDef> Bought;

        public int Level(UpgradeDef d) => Game.I.Save.GetLevel(d.Id);
        public int Level(string id) => Game.I.Save.GetLevel(id);
        public bool IsMax(UpgradeDef d) => Level(d) >= d.Max;
        public int Price(UpgradeDef d) => IsMax(d) ? 0 : d.Prices[Level(d)];

        public UpgradeDef Get(string id) => Defs.Find(d => d.Id == id);

        public void Define()
        {
            var g = Game.I;
            var u = g.Unlocks;
            // ---- You: the player's own kit.
            Tab = UpgradeTab.You;
            Add("weapon", new[] { 120, 600, 2400 }, Sprites.SwordIcon,
                l => Loc.T("w" + Mathf.Min(l, 3)) + " → " + Loc.T("w" + Mathf.Min(l + 1, 3)) + "  (" + Loc.F("eff.damage", Balance.WeaponDamage[Mathf.Min(l, 3)], Balance.WeaponDamage[Mathf.Min(l + 1, 3)]) + ")",
                (l, a) => g.Player.SetWeapon(l, a));
            Add("bag", new[] { 40, 90, 180, 350, 700 }, Sprites.BasketIcon,
                l => Loc.F("eff.capacity", Bag(l), Bag(l + 1)),
                (l, a) => g.Player.Capacity = Bag(l));
            Add("speed", new[] { 60, 150, 350, 800 }, Sprites.BootIcon,
                l => Loc.F("eff.speed", 100 + l * 10, 110 + l * 10),
                (l, a) => g.Player.SpeedMul = 1f + l * 0.1f);
            Add("health", new[] { 50, 120, 280, 600, 1200 }, Sprites.HeartIcon,
                l => Loc.F("eff.hp", Balance.PlayerHp + l * Balance.HpPerLevel, Balance.PlayerHp + (l + 1) * Balance.HpPerLevel),
                (l, a) => { g.Player.MaxHp = Balance.PlayerHp + l * Balance.HpPerLevel; g.Player.Hp = g.Player.MaxHp; });

            // ---- Crew: every hired hand gets better. Each row appears once that worker exists.
            Tab = UpgradeTab.Crew;
            Add("chef", Balance.CrewPrices, Sprites.ChefHatIcon,
                l => Loc.F("eff.cook", Pct(Balance.ChefSkill(l)), Pct(Balance.ChefSkill(l + 1))),
                (l, a) => Grill.ChefSkill = Balance.ChefSkill(l), () => u.IsUnlocked("chef1"));
            Add("staffspeed", new[] { 80, 200, 450, 900, 1800 }, Sprites.BootIcon,
                l => Loc.F("eff.speed", Pct(Balance.StaffSpeedFactor(l)), Pct(Balance.StaffSpeedFactor(l + 1))),
                (l, a) => { }, () => u.IsUnlocked("cook") || u.IsUnlocked("supply"));
            Add("staffbag", new[] { 90, 220, 500, 1000 }, Sprites.BasketIcon,
                l => Loc.F("eff.capacity", Balance.StaffCapacity + l, Balance.StaffCapacity + l + 1),
                (l, a) => { }, () => u.IsUnlocked("cook") || u.IsUnlocked("supply"));
            Add("soldierpower", Balance.CrewPrices, Sprites.SwordIcon,
                l => Loc.F("eff.damage", Balance.SoldierDamage + l, Balance.SoldierDamage + l + 1),
                (l, a) => { }, () => u.IsUnlocked("barracks"));
            Add("soldierbag", new[] { 90, 220, 500, 1000, 2000 }, Sprites.BasketIcon,
                l => Loc.F("eff.capacity", Balance.SoldierCapacity + l * 2, Balance.SoldierCapacity + (l + 1) * 2),
                (l, a) => { }, () => u.IsUnlocked("barracks"));
            Add("soldierhp", new[] { 80, 200, 450, 900, 1800 }, Sprites.ShieldIcon,
                l => Loc.F("eff.hp", Balance.SoldierHp(l), Balance.SoldierHp(l + 1)),
                (l, a) => { }, () => u.IsUnlocked("barracks"));
            Add("tower", new[] { 120, 300, 700, 1500, 3000 }, Sprites.BowIcon,
                l => Loc.F("eff.tower", Balance.TowerDamage + l, Balance.TowerDamage + l + 1),
                (l, a) => Tower.Damage = Balance.TowerDamage + l,
                () => u.IsUnlocked("tower1"));
            Add("towerspeed", new[] { 150, 380, 850, 1700 }, Sprites.BowIcon,
                l => Loc.F("eff.speed", Pct(Balance.TowerRate(l)), Pct(Balance.TowerRate(l + 1))),
                (l, a) => Tower.Rate = Balance.TowerRate(l), () => u.IsUnlocked("tower1"));
            Add("cashier", Balance.CrewPrices, Sprites.CoinIcon,
                l => Loc.F("eff.speed", Pct(Balance.CashierSkill(l)), Pct(Balance.CashierSkill(l + 1))),
                (l, a) => Counter.CashierSkill = Balance.CashierSkill(l), () => u.IsUnlocked("cashier"));

            // ---- Shop: the kitchen and the menu.
            Tab = UpgradeTab.Shop;
            Add("grill", new[] { 80, 200, 450, 900, 1800 }, Sprites.FlameIcon,
                l => Loc.F("eff.speed", 100 + l * 25, 125 + l * 25),
                (l, a) => { foreach (var gr in g.Grills) gr.Speed = Balance.GrillSpeed(l); });
            Add("taste", new[] { 150, 400, 900, 2000, 4000 }, Sprites.KebabIcon,
                l => Loc.F("eff.price", Balance.UpgradedKebabPrice(l), Balance.UpgradedKebabPrice(l + 1)),
                (l, a) => g.KebabPrice = Mathf.RoundToInt(Balance.UpgradedKebabPrice(l) * Balance.RegionIncome(Regions.PlayingIndex) * Peak.HearthBonus));
            Add("popularity", Balance.PopularityPrices, Sprites.StarIcon,
                l => Loc.F("eff.popularity", Mathf.RoundToInt(Balance.PopularityFactor(l) * 100f),
                    Mathf.RoundToInt(Balance.PopularityFactor(l + 1) * 100f)),
                (l, a) => g.Popularity = l, () => u.IsUnlocked("cook"));
            Add("ayran", new[] { 100, 260, 600, 1300 }, Sprites.DrinkIcon,
                l => Loc.F("eff.speed", 100 + l * 30, 130 + l * 30),
                (l, a) => { if (g.Ayran != null) g.Ayran.Speed = 1f + l * 0.3f; },
                () => u.IsUnlocked("ayran"));
        }

        private UpgradeTab Tab;
        private static int Pct(float factor) => Mathf.RoundToInt(factor * 100f);

        public static int Bag(int level) => Balance.StartCapacity + level * 2;

        private void Add(string id, int[] prices, Texture2D icon, Func<int, string> effect, Action<int, bool> apply, Func<bool> visible = null)
            => Defs.Add(new UpgradeDef { Id = id, Tab = Tab, Prices = prices, Icon = icon, Effect = effect, Apply = apply, Visible = visible ?? (() => true) });

        public bool AnyAffordable(UpgradeTab tab)
        {
            foreach (var d in Defs)
                if (d.Tab == tab && d.Visible() && !IsMax(d) && Game.I.Economy.Money >= Price(d)) return true;
            return false;
        }

        public void RestoreAll()
        {
            foreach (var d in Defs) d.Apply(Level(d), false);
        }

        public bool Buy(UpgradeDef d, bool free)
        {
            if (IsMax(d)) return false;
            if (!free && !Game.I.Economy.TrySpend(Price(d))) return false;
            int level = Level(d) + 1;
            Game.I.Save.SetLevel(d.Id, level);
            d.Apply(level, true);
            Sfx.Play(Sfx.Unlock, 0.6f, 1.1f);
            Game.I.Hud.Toast(Loc.F("upgraded", d.Name));
            Bought?.Invoke(d);
            Game.I.SaveNow();
            return true;
        }

        public bool AnyAffordable()
        {
            foreach (var d in Defs)
                if (d.Visible() && !IsMax(d) && Game.I.Economy.Money >= Price(d)) return true;
            return false;
        }
    }

    // The smith's tent: standing in its circle opens the upgrade panel.
    public sealed class UpgradeTent : MonoBehaviour
    {
        public Zone Zone;
        private Transform spinner, badge;

        public static UpgradeTent Create(Transform parent, Vector3 pos)
        {
            var root = Art.Empty("UpgradeTent", parent, pos);
            var t = root.AddComponent<UpgradeTent>();
            VillageNavigation.Block(root.transform, Balance.TentFootprint.x, Balance.TentFootprint.y);
            Art.Model("Kenney/Town/stallGreen", root.transform, Vector3.zero, 2.7f, 180f, true);
            Art.Model("Kenney/Town/bannerGreen", root.transform, new Vector3(-1.6f, 0, 0.3f), 1.7f);
            Art.Model("Kenney/Nature/log_stack", root.transform, new Vector3(1.7f, 0, 0.4f), 0.7f, 70f);
            t.spinner = Art.Empty("Spinner", root.transform, new Vector3(0, 3.3f, 0)).transform;
            Art.Model("Weapons/Sword", t.spinner, new Vector3(0, -0.45f, 0), 0.9f);
            t.Zone = Zone.Create(ZoneKind.Upgrade, root.transform, new Vector3(0, 0, -1.9f), null, ItemType.Money, Art.Hex("#FFD54F"), Balance.MoneyZoneRadius);
            var c = Ui.WorldCanvas(root.transform, new Vector3(0, 2.6f, -0.6f), new Vector2(120, 120), 0.009f);
            t.badge = c.transform;
            Ui.Image(c.transform, Sprites.Of(Sprites.Circle), Art.Hex("#E53935"), Vector2.zero, new Vector2(90, 90));
            Ui.Label(c.transform, "!", 70, Color.white, new Vector2(0, 2), new Vector2(90, 90));
            c.gameObject.AddComponent<Billboard>();
            return t;
        }

        private void Update()
        {
            spinner.localRotation = Quaternion.Euler(0, Time.time * 70f, 0);
            spinner.localPosition = new Vector3(0, 3.3f + Mathf.Sin(Time.time * 2f) * 0.12f, 0);
            bool show = Game.I.Upgrades.AnyAffordable();
            if (badge.gameObject.activeSelf != show) badge.gameObject.SetActive(show);
            if (show) badge.localScale = Vector3.one * 0.009f * (1f + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.15f);
        }
    }
}
