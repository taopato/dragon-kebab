using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    // An item lying on the ground (meat dropped by a dragon), waiting for a carrier.
    public sealed class LooseItem : MonoBehaviour
    {
        public static readonly List<LooseItem> All = new List<LooseItem>();

        private Item item;
        private float readyAt;
        private float spin;

        public bool Ready => Time.time >= readyAt;
        public ItemType Type => item.Type;

        public static void Drop(ItemType type, Vector3 from, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 r = Random.insideUnitCircle * 0.9f;
                Vector3 land = new Vector3(from.x + r.x, 0f, from.z + r.y);
                land.x = Mathf.Clamp(land.x, World.MinX, World.MaxX);
                if (VillageNavigation.TryPoint(land, out var reachable)) land = reachable;
                var holder = new GameObject("Loose " + type);
                holder.transform.position = land;
                var loose = holder.AddComponent<LooseItem>();
                loose.item = ItemFactory.Get(type, from + Vector3.up * 0.6f);
                loose.readyAt = Time.time + 0.45f;
                loose.spin = Random.Range(0f, 360f);
                Tween.FlyTo(loose.item.transform, holder.transform, Vector3.up * 0.08f, 0.4f, 1.4f);
                All.Add(loose);
            }
        }

        public Item Claim()
        {
            All.Remove(this);
            Item claimed = item;
            item = null;
            claimed.transform.SetParent(null, true);
            Destroy(gameObject, 0.01f);
            return claimed;
        }

        private void Update()
        {
            if (item == null || !Ready) return;
            spin += Time.deltaTime * 70f;
            item.transform.localRotation = Quaternion.Euler(0f, spin, 0f);
            item.transform.localPosition = Vector3.up * (0.1f + Mathf.Sin(Time.time * 4f + spin) * 0.05f);
        }

        private void OnDestroy() { All.Remove(this); }
    }
}
