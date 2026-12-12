using UnityEngine;

namespace DragonKebab
{
    // Moves items between a carrier's back stack and the zones it stands in, and picks up loose drops.
    public sealed class Interactor : MonoBehaviour
    {
        public ItemStack Back;
        public bool IsPlayer;
        public bool CanFeedGrills = true;
        public bool CanTakeKebabs = true;
        public bool CanCollectLoose = true;
        public System.Action OnTransfer;

        private float timer;

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = Balance.TransferInterval;
            Vector3 p = transform.position;
            // Only the area the carrier stands deepest in is used, so neighbouring areas never fire together.
            var zones = Zone.All;
            Zone best = null;
            float bestDepth = float.MaxValue;
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                Zone z = zones[i];
                if (z == null || !z.Usable || !z.Contains(p)) continue;
                float depth = z.Depth01(p);
                if (depth < bestDepth) { bestDepth = depth; best = z; }
            }
            if (best != null) Handle(best);
            if (CanCollectLoose) CollectLoose(p);
        }

        private void Handle(Zone z)
        {
            switch (z.Kind)
            {
                case ZoneKind.GrillIn:
                    if (!CanFeedGrills) return;
                    z.MarkOccupied();
                    Give(z.Stack, ItemType.Meat);
                    break;
                case ZoneKind.GrillOut:
                    if (!CanTakeKebabs) return;
                    z.MarkOccupied();
                    Take(z.Stack, z.Item);
                    break;
                case ZoneKind.DepotIn:
                    if (!IsPlayer) return;
                    z.MarkOccupied();
                    Give(z.Stack, ItemType.Meat);
                    break;
                case ZoneKind.DepotOut:
                    if (!IsPlayer) return;
                    z.MarkOccupied();
                    Take(z.Stack, ItemType.Meat);
                    break;
                case ZoneKind.CounterStock:
                    if (!CanTakeKebabs && !IsPlayer) return;
                    z.MarkOccupied();
                    Give(z.Stack, z.Item);
                    if (z.Stack2 != null) Give(z.Stack2, z.Item2);
                    if (z.Counter != null) Give(z.Counter.AdanaDisplay, ItemType.Adana);
                    break;
                case ZoneKind.Upgrade:
                    if (IsPlayer) Game.I.Hud.Upgrades.StandingOn();
                    break;
                case ZoneKind.Money:
                    if (!IsPlayer) return;
                    z.MarkOccupied();
                    for (int k = 0; k < 2; k++) CollectMoney(z.Stack);
                    break;
                case ZoneKind.Fuel:
                    // Logs feed the Frost Pass bonfire; the lumberjack fills it on his own.
                    if (!IsPlayer) return;
                    z.MarkOccupied();
                    Give(z.Stack, ItemType.Wood);
                    break;
                case ZoneKind.Trash:
                    // Player only: no worker ever empties its basket here.
                    if (!IsPlayer || z.Bin == null) return;
                    z.MarkOccupied();
                    z.Bin.Throw(Back);
                    break;
                case ZoneKind.Unlock:
                    if (IsPlayer && z.Pad != null) z.Pad.PayFrom(transform);
                    break;
            }
        }

        private void Give(ItemStack target, ItemType type)
        {
            if (target == null || !target.CanAccept(type) || Back.CountOf(type) == 0) return;
            Item item = Back.TakeTop(type);
            target.Add(item, true, 0.7f);
            if (IsPlayer && type == ItemType.Wood) Game.I.Quests?.Count(QuestKind.Wood, 1);
            OnTransfer?.Invoke();
            if (IsPlayer) Sfx.Play(Sfx.Drop, 0.35f, 1f + target.Count * 0.01f);
        }

        private void Take(ItemStack source, ItemType type)
        {
            if (source == null || source.CountOf(type) == 0 || !Back.CanAccept(type)) return;
            Item item = source.TakeTop(type);
            Back.Add(item, true, 0.7f);
            OnTransfer?.Invoke();
            if (IsPlayer) Sfx.Play(Sfx.Pick, 0.35f, 1f + Back.Count * 0.03f);
        }

        private void CollectMoney(ItemStack pile)
        {
            if (pile == null || pile.IsEmpty) return;
            Item bill = pile.TakeTop();
            int value = bill.Value;
            if (IsPlayer) Game.I.Hud.CoinTrail(bill.transform.position);
            Vector3 target = transform.InverseTransformPoint(transform.position + Vector3.up * 1.2f);
            Tween.FlyTo(bill.transform, transform, target, 0.22f, 0.8f, () =>
            {
                ItemFactory.Release(bill);
                Game.I.Economy.Add(value);
            });
            Sfx.Play(Sfx.Coin, 0.3f, 1f + Mathf.Repeat(Time.time * 3f, 0.4f));
            Haptics.Light();
        }

        private void CollectLoose(Vector3 p)
        {
            var loose = LooseItem.All;
            for (int i = loose.Count - 1; i >= 0; i--)
            {
                LooseItem l = loose[i];
                if (l == null || !l.Ready || !Back.CanAccept(l.Type)) continue;
                Vector3 d = l.transform.position - p;
                d.y = 0f;
                float reach = IsPlayer ? Balance.PlayerPickupRadius : Balance.PickupRadius;
                if (d.sqrMagnitude > reach * reach) continue;
                Item item = l.Claim();
                Back.Add(item, true, 1.1f);
                if (IsPlayer) Sfx.Play(Sfx.Pick, 0.4f, 1f + Back.Count * 0.04f);
                return;
            }
        }
    }
}
