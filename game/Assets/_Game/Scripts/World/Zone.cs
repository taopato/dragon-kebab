using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    public enum ZoneKind { GrillIn, GrillOut, Register, Money, Unlock, Upgrade }

    // A circle on the ground; carriers standing inside exchange items with its stack.
    public sealed class Zone : MonoBehaviour
    {
        public static readonly List<Zone> All = new List<Zone>();

        public ZoneKind Kind;
        public ItemStack Stack;
        public ItemType Item;
        public float Radius = 0.95f;
        public UnlockPad Pad;
        public Grill Grill;
        public Counter Counter;
        public ItemStack Stack2;    // registers take a second product (ayran) into a second display
        public ItemType Item2;
        public bool Usable = true;

        private Transform ring;
        private Material ringMaterial;
        private Color baseColor;
        private float occupiedUntil;

        public static Zone Create(ZoneKind kind, Transform parent, Vector3 pos, ItemStack stack, ItemType item, Color color, float radius = 0.95f)
        {
            var g = Art.Empty(kind + " Zone", parent, pos);
            var z = g.AddComponent<Zone>();
            z.Kind = kind;
            z.Stack = stack;
            z.Item = item;
            z.Radius = radius;
            z.baseColor = new Color(color.r, color.g, color.b, 0.58f);
            if (kind != ZoneKind.Unlock)
            {
                var decal = Art.Decal(g.transform, Vector3.zero, radius * 2.15f, Sprites.Ring, z.baseColor);
                z.ring = decal.transform;
                z.ringMaterial = decal.GetComponent<MeshRenderer>().sharedMaterial;
            }
            return z;
        }

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        public bool Contains(Vector3 p)
        {
            Vector3 c = transform.position;
            float dx = p.x - c.x, dz = p.z - c.z;
            return dx * dx + dz * dz <= Radius * Radius;
        }

        public void MarkOccupied() => occupiedUntil = Time.time + 0.15f;

        private void Update()
        {
            if (ring == null) return;
            bool on = Time.time < occupiedUntil;
            float s = Radius * 2.15f * (on ? 1.08f + Mathf.Sin(Time.time * 10f) * 0.03f : 1f);
            ring.localScale = new Vector3(s, s, 1f);
            ringMaterial.SetColor("_BaseColor", on ? Color.Lerp(baseColor, Color.white, 0.40f) : baseColor);
        }
    }
}
