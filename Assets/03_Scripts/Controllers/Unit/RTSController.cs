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

    private void Awake()
    {
        selectedUnits    = new HashSet<UnitController>();
        selectedHexagons = new HashSet<HexTile>();
        taskManager      = GetComponent<AntTaskManager>();

        CurrentMode      = startingMode;
        UnitList         = unitSpawner ? 
            unitSpawner.SpawnUnits() : new List<UnitController>(FindObjectsByType<UnitController>());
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
        if (selectedUnits.Remove(unit))
            unit.DeselectUnit();
        else
            DragSelectUnit(unit);
    }

    public void DragSelectUnit(UnitController unit)
    {
        if (selectedUnits.Add(unit)) unit.SelectUnit();
    }
    public HexTile[] GetActiveHexagons() => FindObjectsByType<HexTile>();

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
        foreach (var unit in selectedUnits)
            if (unit) unit.MoveTo(endPosition);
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
