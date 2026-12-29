using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.AI;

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
    public SquadRoster Squads { get; } = new SquadRoster();
    public event Action<int> SquadMoveOrdered;

    private static readonly Key[] Digits =
    {
        Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
        Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
    };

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
            Squads.Remove(unit);
        };
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || !inputData || Time.timeScale == 0f || keyboard.altKey.isPressed) return;
        for (int i = 0; i < Digits.Length; i++)
        {
            if (!keyboard[Digits[i]].wasPressedThisFrame &&
                !keyboard[(Key)((int)Key.Numpad0 + i)].wasPressedThisFrame) continue;
            if (inputData.CtrlPressed) RegisterSquad(i);
            else SelectSquad(i); // Shift + digit also switches instead of adding.
            return;
        }
    }

    public void RegisterSquad(int number)
    {
        if (selectedUnits.Count == 0) return;
        Squads.Save(number, selectedUnits);
        // Newly added ants and existing members should all display selection markers.
        foreach (var member in Squads[number])
            if (selectedUnits.Add(member)) member.SelectUnit();
    }

    public void SelectSquad(int number)
    {
        var members = Squads[number];
        if (members.Count == 0) return;
        CancelSelection();
        foreach (var unit in members)
            if (unit && selectedUnits.Add(unit)) unit.SelectUnit();
        Squads.Activate(number);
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

    public void SelectSingleUnit(UnitController unit)
    {
        DeselectAll();
        selectedUnits.Add(unit);
        unit.SelectUnit();
    }

    public void ShiftClickSelectUnit(UnitController unit)
    {
        Squads.Deselect();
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
        Squads.Deselect();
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
        Squads.Deselect();
        foreach (var unit in selectedUnits)
            if (unit) unit.DeselectUnit();

        foreach (var hexagon in selectedHexagons)
            if (hexagon) ViewOf(hexagon).Deselect();

        selectedUnits.Clear();
        selectedHexagons.Clear();
    }

    public void MoveSelectedUnits(Vector3 endPosition)
    {
        // Keep both normal and Shift-right-click scoped to the recalled roster.
        if (Squads.ActiveSlot >= 0)
        {
            var members = Squads[Squads.ActiveSlot];
            for (int i = 0; i < members.Count; i++)
            {
                var member = members[i];
                if (!member) continue;
                var destination = SquadPosition(endPosition, i);
                if (member is SoldierController soldier) soldier.MoveWithSquad(destination);
                else member.MoveTo(destination);
            }
            SquadMoveOrdered?.Invoke(Squads.ActiveSlot);
            return;
        }

        var groups = new HashSet<AntGroup>();
        foreach (var unit in selectedUnits)
        {
            if (unit.Group == null) unit.MoveTo(endPosition);
            else if (unit is SoldierController soldier && !AllSelected(unit.Group))
                soldier.MoveWithSquad(endPosition);
            else groups.Add(unit.Group);
        }
        foreach (var group in groups) group.SetMarker(endPosition);
    }

    private bool AllSelected(AntGroup group)
    {
        foreach (var member in group.Members)
            if (!selectedUnits.Contains(member)) return false;
        return true;
    }

    // Fill hexagonal rings around the click, without sending a unit through a wall.
    private static Vector3 SquadPosition(Vector3 center, int index)
    {
        if (index == 0) return center;
        int ring = 1;
        int slot = index - 1;
        while (slot >= 6 * ring)
        {
            slot -= 6 * ring;
            ring++;
        }
        float angle = (slot / 2 + 0.5f) * Mathf.PI / (3 * ring) + (slot % 2) * Mathf.PI;
        var point = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (3f * ring);
        if (!NavMesh.SamplePosition(point, out var hit, 0.5f, NavMesh.AllAreas) ||
            NavMesh.Raycast(center, hit.position, out _, NavMesh.AllAreas)) return center;
        return hit.position;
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
