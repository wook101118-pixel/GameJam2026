using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum SelectionMode
{
    Unit,
    Hexagon
}

public class RTSController : MonoBehaviour
{
    [SerializeField] 
    private InputData                       inputData;
    [SerializeField] 
    private UnitSpawner                     unitSpawner;
    [SerializeField] 
    private SelectionMode                   startingMode = SelectionMode.Unit;
    [SerializeField] 
    private UnityEvent<HexTile>             onHexagonInteract;

    private HashSet<UnitController>         selectedUnits;
    private HashSet<HexTile>                selectedHexagons;
    private AntTaskManager                 taskManager;

    public InputData                        Input => inputData;
    public SelectionMode                    CurrentMode { get; private set; }
    public List<UnitController>             UnitList    { get; private set; }
    public event Action                     SelectionCanceled;

    public bool IsSelected(UnitController unit) => selectedUnits.Contains(unit);

    private void Awake()
    {
        selectedUnits    = new HashSet<UnitController>();
        selectedHexagons = new HashSet<HexTile>();
        taskManager      = GetComponent<AntTaskManager>();

        CurrentMode      = startingMode;
        UnitList         = new List<UnitController>();

        IEnumerable<UnitController> startingUnits = unitSpawner ?
            unitSpawner.SpawnUnits() : FindObjectsByType<UnitController>();
        foreach (var unit in startingUnits) AddUnit(unit);
    }

    // Every unit the player can command goes through here, so dead ones leave the list.
    public void AddUnit(UnitController unit)
    {
        UnitList.Add(unit);
        unit.Health.Died += () =>
        {
            UnitList.Remove(unit);
            selectedUnits.Remove(unit);
        };
    }

    private void OnEnable()
    {
        if (!inputData)
        {
            return;
        }

        inputData.Cancel     += CancelSelection;
        inputData.ToggleMode += ToggleSelectionMode;
        inputData.EnableInput();
    }

    private void OnDisable()
    {
        if (inputData)
        {
            inputData.Cancel     -= CancelSelection;
            inputData.ToggleMode -= ToggleSelectionMode;
            inputData.DisableInput();
        }
        ResetSelection();
    }

    public void SelectUnitMode() => ChangeSelectionMode(SelectionMode.Unit);
    public void SelectHexagonMode() => ChangeSelectionMode(SelectionMode.Hexagon);

    public void ToggleSelectionMode()
    {
        ChangeSelectionMode(CurrentMode == SelectionMode.Unit ? SelectionMode.Hexagon : SelectionMode.Unit);
    }

    public void ChangeSelectionMode(SelectionMode mode)
    {
        if (CurrentMode == mode) return;

        ResetSelection();
        CurrentMode = mode;
    }

    private void CancelSelection()
    {
        ResetSelection();
        CurrentMode = SelectionMode.Unit;
    }

    private void ResetSelection()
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
        if (!selectedUnits.Contains(unit))
        {
            DragSelectUnit(unit);
            return;
        }

        foreach (var member in WithGroup(unit))
            if (selectedUnits.Remove(member)) member.DeselectUnit();
    }

    public void DragSelectUnit(UnitController unit)
    {
        foreach (var member in WithGroup(unit))
            if (selectedUnits.Add(member)) member.SelectUnit();
    }

    // Soldiers of one group are always selected together.
    private static IEnumerable<UnitController> WithGroup(UnitController unit) =>
        unit.Group != null ? unit.Group.Members : new[] { unit };


    // A drag must not start a fight by accident. Dangerous tiles are only selected by clicking.
    public HexTile[] GetDraggableHexagons() =>
        Array.FindAll(FindObjectsByType<HexTile>(), tile => !tile.GetComponent<TileContent>().IsKnownDanger);

    public void ClickSelectHexagon(HexTile hexagon)
    {
        DeselectAll();
        DragSelectHexagon(hexagon);
    }

    public void ShiftClickSelectHexagon(HexTile hexagon)
    {
        if (selectedHexagons.Remove(hexagon))
            ViewOf(hexagon).Deselect();
        else
            DragSelectHexagon(hexagon);
    }

    public void DragSelectHexagon(HexTile hexagon)
    {
        if (selectedHexagons.Add(hexagon)) ViewOf(hexagon).Select(taskManager);
    }

    private static HexTileView ViewOf(HexTile hexagon) => hexagon.GetComponent<HexTileView>();

    public void DeselectAll()
    {
        foreach (var unit in selectedUnits)
            if (unit) unit.DeselectUnit();

        foreach (var hexagon in selectedHexagons)
            if (hexagon) ViewOf(hexagon).Deselect();

        selectedUnits.Clear();
        selectedHexagons.Clear();
    }

    public void MoveSelectedUnits(Vector3 endPosition)
    {
        var groups = new HashSet<AntGroup>();
        foreach (var unit in selectedUnits)
        {
            if (unit.Group != null) groups.Add(unit.Group);
            else                    unit.MoveTo(endPosition);
        }
        foreach (var group in groups) group.SetMarker(endPosition);
    }

    public void InteractSelectedHexagons()
    {
        if (selectedHexagons.Count == 0) return;

        var targets = new List<HexTile>(selectedHexagons);
        selectedHexagons.Clear();
        foreach (var hexagon in targets)
        {
            if (!hexagon) continue;
            ViewOf(hexagon).Deselect();
            if (hexagon.isActiveAndEnabled) onHexagonInteract.Invoke(hexagon);
        }
    }
}
