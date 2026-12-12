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

        // 0 at the centre, 1 on the edge: picks the one area an actor is really standing in.
        public float Depth01(Vector3 p)
        {
            Vector3 c = transform.position;
            float dx = Mathf.Abs(p.x - c.x), dz = Mathf.Abs(p.z - c.z);
            return (IsWorkArea ? Mathf.Max(dx, dz) : Mathf.Sqrt(dx * dx + dz * dz)) / Mathf.Max(0.01f, Radius);
        }

        // Painted size on the ground (decals are drawn slightly larger than the trigger).
        private float Painted => Radius * (IsWorkArea ? 1.125f : 1.075f);

        private static bool Touch(Zone a, Zone b)
        {
            Vector3 pa = a.transform.position, pb = b.transform.position;
            if (a.IsWorkArea && b.IsWorkArea)
                return Mathf.Abs(pa.x - pb.x) < a.Painted + b.Painted && Mathf.Abs(pa.z - pb.z) < a.Painted + b.Painted;
            if (a.IsWorkArea || b.IsWorkArea)
            {
                Zone square = a.IsWorkArea ? a : b, circle = a.IsWorkArea ? b : a;
                Vector3 s = square.transform.position, c = circle.transform.position;
                float h = square.Painted;
                float dx = c.x - Mathf.Clamp(c.x, s.x - h, s.x + h), dz = c.z - Mathf.Clamp(c.z, s.z - h, s.z + h);
                return dx * dx + dz * dz < circle.Painted * circle.Painted;
            }
            float r = a.Painted + b.Painted;
            return (pa.x - pb.x) * (pa.x - pb.x) + (pa.z - pb.z) * (pa.z - pb.z) < r * r;
        }

        // Debug check: painted areas must never overlap, or one step would trigger two jobs.
        public static int CountOverlaps(bool log)
        {
            int count = 0;
            for (int i = 0; i < All.Count; i++)
            for (int j = i + 1; j < All.Count; j++)
            {
                Zone a = All[i], b = All[j];
                if (a == null || b == null || !a.Usable || !b.Usable || a.Kind == ZoneKind.Unlock || b.Kind == ZoneKind.Unlock) continue;
                if (!Touch(a, b)) continue;
                count++;
                if (log) Debug.Log($"[Dev] zone overlap {a.name}@{a.transform.position.x:F1},{a.transform.position.z:F1} x {b.name}@{b.transform.position.x:F1},{b.transform.position.z:F1}");
            }
            return count;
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
