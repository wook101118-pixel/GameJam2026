using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Left click: ants are selected, tiles are dug. Right click: selected ants move.
// Shift toggles just the clicked ant. Group cards and squad slots select multiple ants.
[RequireComponent(typeof(RTSController), typeof(AntTaskManager))]
public class MouseClick : MonoBehaviour
{
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    private RTSController  rtsController;
    private AntTaskManager digging;
    private ChamberBuilder builder; // Optional
    private Camera         mainCamera;
    private UndergroundHexMap map;
    private int            groundMask;
    private int            clickMask;
    private HexTile        dangerToConfirm;

    // The boss window sits in the UI, which this class does not know. It listens here and answers.
    public event Action<EnemyData, Action> BossRoomClicked;
    public bool IsWaitingForAnswer { get; set; }

    public bool IsPlacing => rtsController.IsPlacingMarker || (builder && builder.IsPlacing);

    private void Awake()
    {
        rtsController = GetComponent<RTSController>();
        digging       = GetComponent<AntTaskManager>();
        builder       = GetComponent<ChamberBuilder>();
        mainCamera    = Camera.main;
        map           = FindAnyObjectByType<UndergroundHexMap>();
        groundMask    = LayerMask.GetMask("Ground");
        clickMask     = LayerMask.GetMask("Unit", "Hexagon");
    }

    private void OnEnable()
    {
        rtsController.Input.RightButtonDown += OnRightClick;
        rtsController.SelectionCanceled     += ForgetDanger;
    }

    private void OnDisable()
    {
        rtsController.Input.RightButtonDown -= OnRightClick;
        rtsController.SelectionCanceled     -= ForgetDanger;
    }

    public bool IsOverUI(Vector2 point)
    {
        var system = EventSystem.current;
        if (!system) return false;

        system.RaycastAll(new PointerEventData(system) { position = point }, uiHits);
        return uiHits.Exists(hit => hit.module is GraphicRaycaster);
    }

    public bool IsOnTile(Vector2 point) => Find<HexTile>(point);

    public void OnLeftClick(Vector2 point)
    {
        if (!isActiveAndEnabled || IsWaitingForAnswer || IsOverUI(point)) return;

        if (rtsController.IsPlacingMarker)
        {
            MoveToGround(point);
            return;
        }

        if (builder && builder.IsPlacing)
        {
            builder.PlaceAt(point);
            return;
        }

        var tile = Find<HexTile>(point);
        if (tile)
        {
            ClickTile(tile);
            return;
        }

        ForgetDanger();
        ClickUnit(Find<UnitController>(point));
    }

    private void ClickUnit(UnitController unit)
    {
        bool shift = rtsController.Input.ShiftPressed;
        if (!unit)
        {
            if (!shift) rtsController.DeselectAll();
        }
        else if (rtsController.Input.CtrlPressed) rtsController.SelectSingleUnit(unit);
        else if (shift) rtsController.ShiftClickSelectUnit(unit);
        else            rtsController.ClickSelectUnit(unit);
    }

    // A tile with an enemy needs a second click, and a boss room a window,
    // so that no fight starts by accident.
    private void ClickTile(HexTile tile)
    {
        bool shift = rtsController.Input.ShiftPressed;
        var content = tile.GetComponent<TileContent>();
        bool needsConfirm = content.IsKnownDanger && !content.IsSealed && !digging.IsRequested(tile);
        if (needsConfirm && content.KnownBoss && BossRoomClicked != null)
        {
            ForgetDanger();
            BossRoomClicked?.Invoke(content.KnownBoss, () => digging.ClickDig(tile, shift));
            return;
        }

        if (needsConfirm && tile != dangerToConfirm)
        {
            ForgetDanger();
            dangerToConfirm = tile;
            tile.GetComponent<HexTileView>().Select();
            Colony.Instance.Announce($"{content.DisplayName}: 한 번 더 클릭하면 굴착합니다");
            return;
        }

        ForgetDanger();
        digging.ClickDig(tile, shift);
    }

    private void ForgetDanger()
    {
        if (dangerToConfirm) dangerToConfirm.GetComponent<HexTileView>().Deselect();
        dangerToConfirm = null;
    }

    private void OnRightClick(Vector2 point)
    {
        if (!mainCamera.pixelRect.Contains(point) || IsWaitingForAnswer || IsOverUI(point)) return;

        if (builder && builder.IsPlacing)
            builder.StopPlacing();
        else if (!TryAttack(point)) MoveToGround(point);
    }

    // Enemy models have no click collider. Pick the closest body to the cursor.
    private bool TryAttack(Vector2 point)
    {
        if (rtsController.IsPlacingMarker) return false;
        Enemy enemy = null;
        float best = float.PositiveInfinity;
        float pixels = mainCamera.pixelHeight / (2f * mainCamera.orthographicSize);
        foreach (var hp in Health.Active)
        {
            if (!hp.IsAlive || hp.Team != Team.Wild || !hp.TryGetComponent(out Enemy candidate)) continue;
            Vector3 screen = mainCamera.WorldToScreenPoint(hp.transform.position);
            if (screen.z < mainCamera.nearClipPlane || screen.z > mainCamera.farClipPlane) continue;
            Vector2 feet = mainCamera.WorldToScreenPoint(hp.GroundPosition);
            float distance = Vector2.Distance(point, Vector2.Lerp(feet, screen, 0.65f));
            if (distance >= best || distance > Mathf.Max(12f, hp.Radius * pixels * 1.3f)) continue;
            best = distance;
            enemy = candidate;
        }
        if (!enemy) return false;

        var target = enemy.GetComponent<Health>();
        int selected = 0, ordered = 0;
        foreach (var unit in rtsController.UnitList)
        {
            if (unit is not SoldierController soldier || !soldier.IsSelected) continue;
            selected++;
            if (soldier.OrderAttack(target)) ordered++;
        }
        if (selected == 0) return false;
        Colony.Instance.Announce(ordered > 0 ? $"{enemy.Data.DisplayName} 집중 공격 · {ordered}마리" : "적에게 가는 길이 막혀 있습니다");
        return true;
    }

    private void MoveToGround(Vector2 point)
    {
        if (!IsOnTile(point) && Physics.Raycast(mainCamera.ScreenPointToRay(point), out var hit, Mathf.Infinity, groundMask))
        {
            if (map && !SurfaceWorld.IsAbove(hit.point) && !map.IsOpen(map.WorldToCell(hit.point))) return;
            rtsController.MoveSelectedUnits(hit.point);
        }
    }

    // Null when something else is in front.
    private T Find<T>(Vector2 point) where T : Behaviour
    {
        if (!Physics.Raycast(mainCamera.ScreenPointToRay(point), out var hit, Mathf.Infinity, clickMask)) return null;

        var found = hit.collider.GetComponentInParent<T>();
        return found && found.isActiveAndEnabled ? found : null;
    }
}
