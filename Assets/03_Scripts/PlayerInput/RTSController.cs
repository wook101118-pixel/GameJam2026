using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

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
    public SquadRoster                      Squads { get; } = new();
    public event Action<int>                SquadMoveOrdered;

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
        unit.Health.Died += () =>
        {
            UnitList.Remove(unit);
            Squads.Remove(unit);
        };
    }

    // Ctrl + digit saves the selected ants as a squad, and the digit alone selects them again.
    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || !inputData || Time.timeScale == 0f || keyboard.altKey.isPressed) return;

        for (int number = 0; number < SquadRoster.SlotCount; number++)
        {
            // The top row starts with 1 and ends with 0.
            Key digit = number == 0 ? Key.Digit0 : Key.Digit1 + (number - 1);
            if (!keyboard[digit].wasPressedThisFrame && !keyboard[Key.Numpad0 + number].wasPressedThisFrame) continue;
            if (inputData.CtrlPressed) RegisterSquad(number);
            else                       SelectSquad(number);
            return;
        }
    }

    public void RegisterSquad(int number)
    {
        var selected = new HashSet<UnitController>(UnitList.FindAll(unit => unit.IsSelected));
        if (selected.Count == 0) return;

        Squads.Save(number, selected);
        foreach (var member in Squads[number]) member.SelectUnit();
    }

    public void SelectSquad(int number)
    {
        if (Squads[number].Count == 0) return;

        CancelSelection();
        foreach (var member in Squads[number]) member.SelectUnit();
        Squads.Activate(number);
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

    public void SelectSingleUnit(UnitController unit)
    {
        DeselectAll();
        unit.SelectUnit();
    }

    public void ShiftClickSelectUnit(UnitController unit)
    {
        Squads.Deselect();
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
        Squads.Deselect();
        foreach (var member in WithGroup(unit))
            member.SelectUnit();
    }

    // Soldiers of one group are always selected together.
    private static IEnumerable<UnitController> WithGroup(UnitController unit) =>
        unit.Group != null ? unit.Group.Members : new[] { unit };

    public void DeselectAll()
    {
        IsPlacingMarker = false;
        Squads.Deselect();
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
        if (Squads.ActiveSlot >= 0)
        {
            MoveSquad(endPosition);
            return;
        }

        orderedGroups.Clear();
        foreach (var unit in UnitList)
        {
            if (!unit || !unit.IsSelected) continue;
            if (unit.Group == null) unit.MoveTo(endPosition);
            // A part of a group goes alone. The others keep their marker.
            else if (unit is SoldierController soldier && !unit.Group.Members.All(member => member.IsSelected))
                soldier.MoveWithSquad(endPosition);
            else orderedGroups.Add(unit.Group);
        }
        foreach (var group in orderedGroups) group.SetMarker(endPosition);
    }

    private void MoveSquad(Vector3 endPosition)
    {
        var members = Squads[Squads.ActiveSlot];
        for (int i = 0; i < members.Count; i++)
        {
            Vector3 destination = SquadPosition(endPosition, i);
            if (members[i] is SoldierController soldier) soldier.MoveWithSquad(destination);
            else                                         members[i].MoveTo(destination);
        }
        SquadMoveOrdered?.Invoke(Squads.ActiveSlot);
    }

    // Fills hexagonal rings around the click, without sending a unit through a wall.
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
        // Even and odd slots take opposite sides, so a small squad stays centered.
        float angle = (slot / 2 + 0.5f) * Mathf.PI / (3 * ring) + (slot % 2) * Mathf.PI;
        var point = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (3f * ring);
        if (!NavMesh.SamplePosition(point, out var hit, 0.5f, NavMesh.AllAreas) ||
            NavMesh.Raycast(center, hit.position, out _, NavMesh.AllAreas)) return center;
        return hit.position;
    }
}
