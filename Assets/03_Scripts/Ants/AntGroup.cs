using System.Collections.Generic;
using UnityEngine;

// Soldiers from connected chambers. They are commanded together, through one pheromone marker.
public class AntGroup
{
    private const float Spread = 2.5f;

    private readonly List<UnitController> members = new List<UnitController>();
    private readonly ContentLabel markerView;

    public IReadOnlyList<UnitController> Members => members;
    // Null until the player gives the first order.
    public Vector3? Marker { get; private set; }

    public AntGroup(ContentLabel markerView)
    {
        this.markerView = markerView;
        markerView.gameObject.SetActive(false);
    }

    public void Add(UnitController unit)
    {
        members.Add(unit);
        unit.Group = this;
        // Read the group again, because it may have been merged since.
        unit.Health.Died += () => unit.Group.members.Remove(unit);
    }

    public void SetMarker(Vector3 point)
    {
        Marker = point;
        markerView.transform.position = point;
        markerView.gameObject.SetActive(true);
        foreach (var unit in members) unit.MoveTo(PointNearMarker());
    }

    public Vector3 PointNearMarker()
    {
        Vector2 offset = Random.insideUnitCircle * Spread;
        return Marker.Value + new Vector3(offset.x, 0f, offset.y);
    }

    public void MergeInto(AntGroup other)
    {
        foreach (var unit in members)
        {
            other.members.Add(unit);
            unit.Group = other;
        }
        members.Clear();
        Object.Destroy(markerView.gameObject);
    }
}
