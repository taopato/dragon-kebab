using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    public enum ZoneKind { GrillIn, GrillCook, GrillOut, DepotIn, DepotOut, CounterStock, Register, Money, Unlock, Upgrade, Trash, Fuel }

    // Ground areas for item transfers and staffed work.
    public sealed class Zone : MonoBehaviour
    {
        public static readonly List<Zone> All = new List<Zone>();

        public ZoneKind Kind;
        public ItemStack Stack;
        public ItemType Item;
        public float Radius = Balance.ZoneRadius;
        public UnlockPad Pad;
        public Counter Counter;
        public TrashBin Bin;
        public Grill Grill;
        public ItemStack Stack2;    // stock areas can take ayran into a second display
        public ItemType Item2;
        public bool Usable = true;

        private Transform ring;
        private Material ringMaterial;
        private Color baseColor;
        private float occupiedUntil;

        private bool IsWorkArea => Kind == ZoneKind.GrillCook || Kind == ZoneKind.Register;

        public bool PlayerPresent
        {
            get
            {
                var player = Game.I != null ? Game.I.Player : null;
                return player != null && player.isActiveAndEnabled && !player.Fainted && ActorPresent(player.transform);
            }
        }

        public bool ActorPresent(Transform actor)
            => isActiveAndEnabled && Usable && actor != null && actor.gameObject.activeInHierarchy && Contains(actor.position);

        public static Zone Create(ZoneKind kind, Transform parent, Vector3 pos, ItemStack stack, ItemType item, Color color, float radius = Balance.ZoneRadius)
        {
            var g = Art.Empty(kind + " Zone", parent, pos);
            var z = g.AddComponent<Zone>();
            z.Kind = kind;
            z.Stack = stack;
            z.Item = item;
            z.Radius = radius;
            z.baseColor = new Color(color.r, color.g, color.b, z.IsWorkArea ? 0.92f : 0.58f);
            if (kind != ZoneKind.Unlock)
            {
                var texture = z.IsWorkArea ? Sprites.DashedSquare : Sprites.Ring;
                var decal = Art.Decal(g.transform, Vector3.zero, radius * (z.IsWorkArea ? 2.25f : 2.15f), texture, z.baseColor);
                z.ring = decal.transform;
                z.ringMaterial = decal.GetComponent<MeshRenderer>().sharedMaterial;
            }
            if (z.IsWorkArea)
            {
                var canvas = Ui.WorldCanvas(g.transform, Vector3.up * 0.05f, new Vector2(190, 60), 0.0085f);
                canvas.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var label = Ui.Label(canvas.transform, Loc.T(kind == ZoneKind.GrillCook ? "zone.cook" : "zone.register"),
                    33, Color.white, Vector2.zero, new Vector2(190, 60));
                Ui.Outline(label, new Color(0f, 0f, 0f, 0.7f), 2f);
            }
            return z;
        }

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        public bool Contains(Vector3 p)
        {
            Vector3 c = transform.position;
            float dx = p.x - c.x, dz = p.z - c.z;
            if (IsWorkArea) return Mathf.Abs(dx) <= Radius && Mathf.Abs(dz) <= Radius;
            return dx * dx + dz * dz <= Radius * Radius;
        }

        public void MarkOccupied() => occupiedUntil = Time.time + 0.15f;

        private void Update()
        {
            if (ring == null) return;
            bool staffed = (Counter != null && ActorPresent(Counter.Cashier)) || (Grill != null && Grill.ChefPresent);
            bool on = IsWorkArea ? PlayerPresent || staffed : Time.time < occupiedUntil;
            if (!IsWorkArea)
            {
                float s = Radius * 2.15f * (on ? 1.08f + Mathf.Sin(Time.time * 10f) * 0.03f : 1f);
                ring.localScale = new Vector3(s, s, 1f);
            }
            ringMaterial.SetColor("_BaseColor", on ? Color.Lerp(baseColor, Color.white, 0.40f) : baseColor);
        }
    }
}
