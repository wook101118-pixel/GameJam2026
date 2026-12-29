using System;
using System.Collections.Generic;
using UnityEngine;

// Knows every ant the player can command, and which of them are selected.
public class RTSController : MonoBehaviour
{
    [SerializeField] 
    private InputData                       inputData;
    [SerializeField] 
    private UnitSpawner                     unitSpawner;

    private readonly HashSet<AntGroup>       orderedGroups = new();

    public InputData                        Input => inputData;
    public List<UnitController>             UnitList    { get; } = new();
    public event Action                     SelectionCanceled;
    public bool IsPlacingMarker { get; private set; }

    private void Awake()
    {
        IEnumerable<UnitController> startingUnits = unitSpawner ?
            unitSpawner.SpawnUnits() : FindObjectsByType<UnitController>();
        foreach (var unit in startingUnits) AddUnit(unit);
    }

    // Every unit the player can command goes through here, so dead ones leave the list.
    public void AddUnit(UnitController unit)
    {
        UnitList.Add(unit);
        unit.Health.Died += () => UnitList.Remove(unit);
    }

    private void OnEnable()
    {
        if (!inputData)
        {
            return;
        }

        inputData.Cancel += CancelSelection;
        inputData.EnableInput();
    }

    private void OnDisable()
    {
        if (inputData)
        {
            inputData.Cancel -= CancelSelection;
            inputData.DisableInput();
        }
        CancelSelection();
    }

    private void CancelSelection()
    {
        SelectionCanceled?.Invoke();
        DeselectAll();
    }

    public void ClickSelectUnit(UnitController unit)
    {
        DeselectAll();
        DragSelectUnit(unit);
    }

    public void ShiftClickSelectUnit(UnitController unit)
    {
        if (!unit.IsSelected)
        {
            DragSelectUnit(unit);
            return;
        }

        foreach (var member in WithGroup(unit))
            member.DeselectUnit();
    }

    public void DragSelectUnit(UnitController unit)
    {
        foreach (var member in WithGroup(unit))
            member.SelectUnit();
    }

    // Soldiers of one group are always selected together.
    private static IEnumerable<UnitController> WithGroup(UnitController unit) =>
        unit.Group != null ? unit.Group.Members : new[] { unit };

    public void DeselectAll()
    {
        IsPlacingMarker = false;
        foreach (var unit in UnitList)
            if (unit && unit.IsSelected) unit.DeselectUnit();
    }

    public void SelectWorkers()
    {
        CancelSelection();
        foreach (var unit in UnitList)
            if (unit is AntController) unit.SelectUnit();
    }

    public void SelectGroup(AntGroup group, bool placeMarker)
    {
        CancelSelection();
        foreach (var unit in group.Members) unit.SelectUnit();
        IsPlacingMarker = placeMarker && group.Members.Count > 0;
        if (IsPlacingMarker) Colony.Instance.Announce("집결할 통로를 클릭하세요");
    }

    public void MoveSelectedUnits(Vector3 endPosition)
    {
        IsPlacingMarker = false;
        orderedGroups.Clear();
        foreach (var unit in UnitList)
        {
            if (!unit || !unit.IsSelected) continue;
            if (unit.Group != null) orderedGroups.Add(unit.Group);
            else                    unit.MoveTo(endPosition);
        }
        foreach (var group in orderedGroups) group.SetMarker(endPosition);
    }
}
