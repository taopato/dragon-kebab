using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    // An item lying on the ground (meat dropped by a dragon), waiting for a carrier.
    // Left alone it blinks for a few seconds and spoils, so the field never fills with forgotten meat.
    public sealed class LooseItem : MonoBehaviour
    {
        public static readonly List<LooseItem> All = new List<LooseItem>();

        private Item item;
        private float readyAt, spoilAt;
        private float spin;
        private bool spoiling;

        public bool Ready => Time.time >= readyAt;
        public ItemType Type => item.Type;

        public static void Drop(ItemType type, Vector3 from, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 r = Random.insideUnitCircle * 0.9f;
                Vector3 land = Reachable(new Vector3(from.x + r.x, 0f, from.z + r.y));
                var holder = new GameObject("Loose " + type);
                holder.transform.position = land;
                var loose = holder.AddComponent<LooseItem>();
                loose.item = ItemFactory.Get(type, from + Vector3.up * 0.6f);
                loose.readyAt = Time.time + 0.45f;
                loose.spoilAt = loose.readyAt + Balance.LooseItemLife;
                loose.spin = Random.Range(0f, 360f);
                Tween.FlyTo(loose.item.transform, holder.transform, Vector3.up * 0.08f, 0.4f, 1.4f);
                All.Add(loose);
            }
        }

        // Drops land where the player can stand: inside the play bounds and connected to the village by a path,
        // never wedged behind a rock or tree trunk.
        private static readonly UnityEngine.AI.NavMeshPath probe = new UnityEngine.AI.NavMeshPath();

        public static Vector3 Reachable(Vector3 land)
        {
            const float inset = 0.4f;
            land.x = Mathf.Clamp(land.x, World.PlayMinX + inset, World.PlayMaxX - inset);
            land.z = Mathf.Clamp(land.z, World.MinZ + inset, World.MaxZ - inset);
            if (!VillageNavigation.TryPoint(land, out var point)) return land;
            if (VillageNavigation.TryPoint(World.PlayerStart, out var start)
                && UnityEngine.AI.NavMesh.CalculatePath(start, point, UnityEngine.AI.NavMesh.AllAreas, probe)
                && probe.status == UnityEngine.AI.NavMeshPathStatus.PathPartial && probe.corners.Length > 0)
                point = probe.corners[probe.corners.Length - 1];
            point.x = Mathf.Clamp(point.x, World.PlayMinX + inset, World.PlayMaxX - inset);
            point.z = Mathf.Clamp(point.z, World.MinZ + inset, World.MaxZ - inset);
            return point;
        }

        public Item Claim()
        {
            All.Remove(this);
            Item claimed = item;
            claimed.gameObject.SetActive(true);
            item = null;
            claimed.transform.SetParent(null, true);
            Destroy(gameObject, 0.01f);
            return claimed;
        }

        private void Update()
        {
            if (item == null || !Ready || spoiling) return;
            spin += Time.deltaTime * 70f;
            item.transform.localRotation = Quaternion.Euler(0f, spin, 0f);
            item.transform.localPosition = Vector3.up * (0.1f + Mathf.Sin(Time.time * 4f + spin) * 0.05f);
            float left = spoilAt - Time.time;
            if (left <= 0f) { Spoil(); return; }
            // Blinks faster and faster before it goes.
            bool blink = left < Balance.LooseItemBlink && Mathf.Repeat(Time.time * Mathf.Lerp(7f, 2.5f, left / Balance.LooseItemBlink), 1f) < 0.35f;
            if (item.gameObject.activeSelf == blink) item.gameObject.SetActive(!blink);
        }

        private void Spoil()
        {
            spoiling = true;
            All.Remove(this);
            item.gameObject.SetActive(true);
            if (item.Type == ItemType.Meat && Game.I != null) Game.I.RecordSpoil(1);
            Art.Burst(transform.position + Vector3.up * 0.2f, Art.Hex("#A1887F"), 6, 0.18f, 1.2f, 0.5f, -0.2f);
            Item spoiled = item;
            item = null;
            // Released a frame later so the pool does not stop the tween that is calling back.
            Tween.ScaleOut(spoiled.transform, 0.3f, () => Tween.Delay(0f, () =>
            {
                ItemFactory.Release(spoiled);
                if (this != null) Destroy(gameObject);
            }));
        }

        private void OnDestroy() { All.Remove(this); }
    }
}
