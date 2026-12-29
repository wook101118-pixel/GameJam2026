using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Soldiers from connected chambers. They are commanded together, through one pheromone marker.
public class AntGroup
{
    private const float Spread = 2.5f;

    private readonly List<UnitController> members = new List<UnitController>();
    private readonly ContentLabel markerView;
    private readonly PheromoneView effects;

    public AntData Kind { get; }
    public int Number { get; }
    public Color Tint { get; }
    public bool AttackEnabled { get; private set; } = true;
    public bool GatherEnabled { get; private set; }
    public bool Reinforce { get; set; } = true;
    public int Capacity { get; private set; }
    public void AddChamber(BroodChamber chamber) => Capacity += chamber.Capacity;
    public bool IsSelected => members.Exists(member => member && member.IsSelected);
    public IReadOnlyList<UnitController> Members => members;
    // Null until the player gives the first order.
    public Vector3? Marker { get; private set; }

    public AntGroup(ContentLabel markerView, UndergroundLighting lighting, Color tint, AntData kind, int number)
    {
        Kind = kind;
        Number = number;
        Tint = tint;
        this.markerView = markerView;
        if (lighting)
        {
            markerView.UseIconOnly();
            effects = markerView.gameObject.AddComponent<PheromoneView>();
            effects.Initialize(this, lighting, tint);
        }
        markerView.gameObject.SetActive(false);
    }

    public void Add(UnitController unit)
    {
        if (unit.Group == this) return;
        bool selected = IsSelected;
        members.Add(unit);
        unit.Group = this;
        // Read the group again, because it may have been merged since.
        unit.Health.Died += () => unit.Group.Remove(unit);
        if (selected) unit.SelectUnit();
        if (unit is SoldierController soldier) soldier.RefreshOrders();
        if (Marker.HasValue) markerView.gameObject.SetActive(true);
    }

    private void Remove(UnitController unit)
    {
        members.Remove(unit);
        if (members.Count == 0) markerView.gameObject.SetActive(false);
    }

    public void SetAttack(bool enabled)
    {
        AttackEnabled = enabled;
        foreach (var unit in members)
            if (unit is SoldierController soldier) soldier.RefreshOrders();
    }

    public void SetGather(bool enabled)
    {
        GatherEnabled = enabled;
        if (enabled) return;
        foreach (var unit in members)
            if (unit.TryGetComponent(out AntCarrier carrier)) carrier.CancelPickup();
    }

    public void SetMarker(Vector3 point)
    {
        Marker = point;
        if (effects) effects.Clear();
        markerView.transform.position = point;
        markerView.gameObject.SetActive(members.Count > 0);
        foreach (var unit in members) unit.MoveTo(PointNearMarker());
    }

    public Vector3 PointNearMarker()
    {
        Vector2 offset = Random.insideUnitCircle * Spread;
        Vector3 point = Marker.Value + new Vector3(offset.x, 0f, offset.y);
        // A scatter point near a tunnel wall can land inside an obstacle.
        return NavMesh.SamplePosition(point, out var hit, 0.5f, NavMesh.AllAreas) ? hit.position : Marker.Value;
    }

    public void MergeInto(AntGroup other)
    {
        other.Capacity += Capacity;
        bool inheritMarker = !other.Marker.HasValue && Marker.HasValue;
        bool selected = IsSelected || other.IsSelected;
        foreach (var unit in members)
        {
            other.members.Add(unit);
            unit.Group = other;
        }
        members.Clear();
        if (selected)
            foreach (var unit in other.members) unit.SelectUnit();
        other.SetAttack(other.AttackEnabled);
        other.SetGather(other.GatherEnabled);
        if (inheritMarker) other.SetMarker(Marker.Value);
        else if (other.Marker.HasValue) other.markerView.gameObject.SetActive(other.members.Count > 0);
        markerView.gameObject.SetActive(false);
        Object.Destroy(markerView.gameObject);
    }
}
