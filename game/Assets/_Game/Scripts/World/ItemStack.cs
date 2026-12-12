using System;
using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    // A stack of items: a single column (carried on a back) or a grid pile on the ground/table.
    public sealed class ItemStack : MonoBehaviour
    {
        public int Capacity = 999;
        public bool AnyType = true;
        public bool SeparateFoodTypes;
        public ItemType Accepts;
        public Func<ItemType, int> MaxOf;   // optional per-type limit on a shared shelf
        public int Columns = 1, Rows = 1;
        public float CellX = 0.6f, CellZ = 0.6f;
        public event Action Changed;

        private readonly List<Item> items = new List<Item>();

        public int Count => items.Count;
        public bool IsFull => items.Count >= Capacity;
        public bool IsEmpty => items.Count == 0;
        public IReadOnlyList<Item> Items => items;
        private bool Grid => Columns * Rows > 1;

        public int CountOf(ItemType t)
        {
            int n = 0;
            for (int i = 0; i < items.Count; i++) if (items[i].Type == t) n++;
            return n;
        }

        public int ValueOf(ItemType t)
        {
            int n = 0;
            for (int i = 0; i < items.Count; i++) if (items[i].Type == t) n += items[i].Value;
            return n;
        }

        public int RoomFor(ItemType t) => Mathf.Max(0, Mathf.Min(Capacity - Count, MaxOf == null ? int.MaxValue : MaxOf(t) - CountOf(t)));

        public bool CanAccept(ItemType t) => !IsFull && (AnyType || t == Accepts) && (MaxOf == null || CountOf(t) < MaxOf(t))
            && (!SeparateFoodTypes || IsEmpty || Balance.CarryGroup(items[0].Type) == Balance.CarryGroup(t));

        public void Add(Item item, bool animate = true, float arc = 0.9f)
        {
            items.Add(item);
            Vector3 slot = Slot(items.Count - 1);
            if (animate) Tween.FlyTo(item.transform, transform, slot, 0.28f, arc);
            else
            {
                item.transform.SetParent(transform, false);
                item.transform.localPosition = slot;
                item.transform.localRotation = Quaternion.identity;
            }
            Changed?.Invoke();
        }

        // Removes the top-most item of the given type (or any type) and returns it, still parented here.
        public Item TakeTop(ItemType? type = null)
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                if (type.HasValue && items[i].Type != type.Value) continue;
                Item item = items[i];
                items.RemoveAt(i);
                if (i < items.Count) Relayout(i);
                Changed?.Invoke();
                return item;
            }
            return null;
        }

        public bool TransferTo(ItemStack destination, ItemType type)
        {
            if (destination == null || !destination.CanAccept(type)) return false;
            Item item = TakeTop(type);
            if (item == null) return false;
            destination.Add(item);
            return true;
        }

        public void Clear()
        {
            foreach (var item in items) ItemFactory.Release(item);
            items.Clear();
            Changed?.Invoke();
        }

        private void Relayout(int from)
        {
            for (int i = from; i < items.Count; i++) Tween.MoveLocal(items[i].transform, Slot(i), 0.12f);
        }

        public Vector3 Slot(int index)
        {
            if (!Grid)
            {
                float y = 0f;
                for (int i = 0; i < index && i < items.Count; i++) y += Item.Height(items[i].Type);
                return new Vector3(0f, y, 0f);
            }
            int perLayer = Columns * Rows;
            int layer = index / perLayer;
            int cell = index % perLayer;
            int cx = cell % Columns, cz = cell / Columns;
            float h = Item.Height(AnyType ? (items.Count > 0 ? items[0].Type : ItemType.Meat) : Accepts);
            return new Vector3((cx - (Columns - 1) * 0.5f) * CellX, layer * h, (cz - (Rows - 1) * 0.5f) * CellZ);
        }

        public Vector3 TopWorld => transform.TransformPoint(Slot(items.Count));
    }

    // The soft shadow under a money pile shows only while coins lie there; an empty pile left a dark smudge
    // in the middle of its green ring.
    public sealed class StackShadow : MonoBehaviour
    {
        private ItemStack stack;
        private Renderer shadow;

        public static void Attach(GameObject decal, ItemStack stack)
        {
            var s = decal.AddComponent<StackShadow>();
            s.stack = stack;
            s.shadow = decal.GetComponent<Renderer>();
            s.shadow.enabled = false;
        }

        private void LateUpdate()
        {
            bool on = stack != null && stack.Count > 0;
            if (shadow.enabled != on) shadow.enabled = on;
        }
    }
}
