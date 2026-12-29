using System;
using System.Collections.Generic;

// A shortcut remembers the actual ants selected at registration, independent of brood chambers.
public sealed class SquadRoster
{
    public const int SlotCount = 10;
    private readonly List<UnitController>[] slots = new List<UnitController>[SlotCount];
    public int ActiveSlot { get; private set; } = -1;
    public event Action Changed;

    public SquadRoster()
    {
        for (int i = 0; i < SlotCount; i++) slots[i] = new List<UnitController>();
    }

    public IReadOnlyList<UnitController> this[int number] => slots[number];

    public void Save(int number, HashSet<UnitController> selection)
    {
        if (selection.Count == 0) return;
        // Transfer only the selected ants. Keep existing members and their formation order.
        var destination = slots[number];
        foreach (var unit in selection)
        {
            foreach (var slot in slots)
                if (slot != destination) slot.Remove(unit);
            if (!destination.Contains(unit)) destination.Add(unit);
        }
        Activate(number);
    }

    public void Activate(int number)
    {
        ActiveSlot = number;
        Changed?.Invoke();
    }

    public void Deselect()
    {
        if (ActiveSlot >= 0) Activate(-1);
    }

    public void DisbandActive()
    {
        if (ActiveSlot < 0) return;
        slots[ActiveSlot].Clear();
        Deselect();
    }

    public void Remove(UnitController unit)
    {
        bool changed = false;
        foreach (var slot in slots) changed |= slot.Remove(unit);
        if (!changed) return;
        if (ActiveSlot >= 0 && slots[ActiveSlot].Count == 0) ActiveSlot = -1;
        Changed?.Invoke();
    }
}
