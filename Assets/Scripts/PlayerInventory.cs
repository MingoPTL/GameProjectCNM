using System;

namespace ForestSurvival
{
    public enum SupplyKind { Ammo, Food, Battery }

    // Plain C# so stacking and transfers can be verified without launching Unity.
    public sealed class PlayerInventory
    {
        public struct Slot
        {
            public SupplyKind Kind;
            public int Count;
            public bool Empty => Count == 0;
        }
        readonly Slot[] slots;
        public int Capacity => slots.Length;
        public Slot this[int index] => slots[index];
        public int Used { get { int n = 0; foreach (Slot slot in slots) if (!slot.Empty) n++; return n; } }
        public PlayerInventory(int capacity = 12) { if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity)); slots = new Slot[capacity]; }
        public static int StackLimit(SupplyKind kind) => kind == SupplyKind.Ammo ? 48 : 5;
        public int Count(SupplyKind kind) { int n = 0; foreach (Slot slot in slots) if (slot.Kind == kind) n += slot.Count; return n; }
        public bool CanAdd(SupplyKind kind, int count)
        {
            if (count <= 0) return false;
            int room = 0;
            foreach (Slot slot in slots) room += slot.Empty ? StackLimit(kind) : slot.Kind == kind ? StackLimit(kind) - slot.Count : 0;
            return room >= count;
        }
        public bool TryAdd(SupplyKind kind, int count)
        {
            if (!CanAdd(kind, count)) return false;
            for (int pass = 0; pass < 2; pass++) for (int i = 0; i < slots.Length && count > 0; i++)
            {
                Slot slot = slots[i];
                if (pass == 0 ? slot.Empty || slot.Kind != kind : !slot.Empty) continue;
                int add = Math.Min(count, StackLimit(kind) - slot.Count);
                slot.Kind = kind; slot.Count += add; slots[i] = slot; count -= add;
            }
            return true;
        }
        public bool RemoveAt(int index, int count)
        {
            if (index < 0 || index >= Capacity || count <= 0 || slots[index].Count < count) return false;
            Slot slot = slots[index]; slot.Count -= count; slots[index] = slot.Count == 0 ? default : slot; return true;
        }
        public bool Consume(SupplyKind kind, int count)
        {
            if (count <= 0 || Count(kind) < count) return false;
            for (int i = 0; i < Capacity && count > 0; i++)
            {
                if (slots[i].Empty || slots[i].Kind != kind) continue;
                int take = Math.Min(count, slots[i].Count); RemoveAt(i, take); count -= take;
            }
            return true;
        }
        public void Move(int from, int to)
        {
            if (from < 0 || to < 0 || from >= Capacity || to >= Capacity || from == to || slots[from].Empty) return;
            Slot source = slots[from], target = slots[to];
            if (!target.Empty && source.Kind == target.Kind)
            {
                int move = Math.Min(source.Count, StackLimit(source.Kind) - target.Count);
                target.Count += move; slots[to] = target; if (move > 0) RemoveAt(from, move);
            }
            else { slots[to] = source; slots[from] = target; }
        }
        public bool Split(int index)
        {
            if (index < 0 || index >= Capacity || slots[index].Count < 2) return false;
            for (int i = 0; i < Capacity; i++) if (slots[i].Empty)
            {
                Slot source = slots[index]; int count = source.Count / 2;
                slots[i] = new Slot { Kind = source.Kind, Count = count }; RemoveAt(index, count); return true;
            }
            return false;
        }
        public void Sort()
        {
            int[] totals = { Count(SupplyKind.Ammo), Count(SupplyKind.Food), Count(SupplyKind.Battery) };
            Array.Clear(slots, 0, slots.Length);
            for (int i = 0; i < totals.Length; i++) if (totals[i] > 0) TryAdd((SupplyKind)i, totals[i]);
        }
    }
}
