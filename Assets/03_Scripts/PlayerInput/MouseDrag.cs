using System;
using System.Collections.Generic;
using UnityEngine;

// A left drag draws a rectangle that orders digging or selects ants.
// Started on a tile it always digs. Started anywhere else, ants inside come first and tiles second.
// While digging, Shift cancels orders instead of giving them.
[RequireComponent(typeof(RTSController), typeof(MouseClick), typeof(AntTaskManager))]
public class MouseDrag : MonoBehaviour
{
    [SerializeField]
    private RectTransform       dragRectangle;
    [SerializeField]
    private float               dragThreshold = 5f;

    private RTSController       rtsController;
    private MouseClick          mouseClick;
    private AntTaskManager      digging;
    private Camera              mainCamera;
    private DragSelectionView   view;
    private HexScreenOverlap    overlap;

    private bool                pressed;
    private bool                dragging;
    private bool                startedOnTile;
    // Kept in the world, so it stays on the same tile when the camera moves.
    private Vector3             startInWorld;
    private Vector2             lastPoint;

    private HexTile[]                 tiles; // Every tile this drag may mark
    private readonly HashSet<HexTile> marked = new HashSet<HexTile>();

    private Vector2 StartOnScreen => mainCamera.WorldToScreenPoint(startInWorld);

    private void Awake()
    {
        rtsController = GetComponent<RTSController>();
        mouseClick    = GetComponent<MouseClick>();
        digging       = GetComponent<AntTaskManager>();
        mainCamera    = Camera.main;
        view          = new DragSelectionView(dragRectangle);
        overlap       = new HexScreenOverlap();

        CancelDrag();
    }

    private void OnEnable()
    {
        rtsController.Input.LeftButtonDown += BeginDrag;
        rtsController.Input.PointChanged   += UpdateDrag;
        rtsController.Input.LeftButtonUp   += EndDrag;
        rtsController.SelectionCanceled    += CancelDrag;
    }

    private void OnDisable()
    {
        rtsController.Input.LeftButtonDown -= BeginDrag;
        rtsController.Input.PointChanged   -= UpdateDrag;
        rtsController.Input.LeftButtonUp   -= EndDrag;
        rtsController.SelectionCanceled    -= CancelDrag;
        CancelDrag();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) CancelDrag();
    }

    private void BeginDrag(Vector2 point)
    {
        if (!mainCamera.pixelRect.Contains(point) || mouseClick.IsOverUI(point)) return;

        // Any depth will do: the camera is orthographic and never turns.
        startInWorld  = mainCamera.ScreenToWorldPoint(new Vector3(point.x, point.y, mainCamera.nearClipPlane));
        lastPoint     = point;
        pressed       = true;
        startedOnTile = mouseClick.IsOnTile(point);
    }

    private void UpdateDrag(Vector2 point)
    {
        // While a chamber is placed, the mouse only clicks.
        if (!pressed || mouseClick.IsPlacing) return;

        if (!dragging)
        {
            if ((point - StartOnScreen).sqrMagnitude < dragThreshold * dragThreshold) return;
            dragging = true;
            tiles = FindTilesToMark();
        }

        lastPoint = point;
    }

    private void EndDrag(Vector2 point)
    {
        if (!pressed) return;
        if (!mainCamera.pixelRect.Contains(point) || mouseClick.IsOverUI(point))
        {
            CancelDrag();
            return;
        }

        UpdateDrag(point);
        bool wasDragging = dragging;
        if (dragging)
        {
            MarkRectangle();
            if (startedOnTile || marked.Count > 0) GiveDigOrders();
            else                                   SelectUnits();
        }

        CancelDrag();
        if (!wasDragging) mouseClick.OnLeftClick(point);
    }

    private void CancelDrag()
    {
        foreach (var tile in marked) SetPreview(tile, false);
        marked.Clear();

        pressed  = false;
        dragging = false;
        tiles    = null;
        view.Hide();
    }

    // The camera can move while the mouse stays still.
    private void LateUpdate()
    {
        if (!dragging) return;

        view.ShowRectangle(StartOnScreen, lastPoint);
        MarkRectangle();
    }

    // A drag must not start a fight by accident. Dangerous tiles have to be clicked.
    private static HexTile[] FindTilesToMark() =>
        Array.FindAll(FindObjectsByType<HexTile>(), tile => !tile.GetComponent<TileContent>().IsKnownDanger);

    // Marks nothing while the drag would select ants.
    private void MarkRectangle()
    {
        bool digs = startedOnTile || !rtsController.UnitList.Exists(IsInside);
        overlap.SetArea(mainCamera, ScreenQuad.FromPoints(StartOnScreen, lastPoint));
        foreach (var tile in tiles)
            if (tile) SetMarked(tile, digs && overlap.Contains(tile));
    }

    private bool IsInside(UnitController unit)
    {
        if (SurfaceWorld.IsAbove(unit.transform.position) != SurfaceWorld.IsAbove(mainCamera.transform.position)) return false;
        Vector3 screenPoint = mainCamera.WorldToScreenPoint(unit.transform.position);
        return screenPoint.z > 0f && ScreenQuad.RectFromPoints(StartOnScreen, lastPoint).Contains(screenPoint);
    }

    private void GiveDigOrders()
    {
        bool cancel = rtsController.Input.ShiftPressed;
        foreach (var tile in marked)
        {
            if (cancel) digging.CancelDig(tile);
            else        digging.RequestDragged(tile);
        }
    }

    private void SelectUnits()
    {
        if (!rtsController.Input.ShiftPressed) rtsController.DeselectAll();

        foreach (var unit in rtsController.UnitList)
            if (IsInside(unit)) rtsController.DragSelectUnit(unit);
    }

    private void SetMarked(HexTile tile, bool value)
    {
        if (value ? marked.Add(tile) : marked.Remove(tile)) SetPreview(tile, value);
    }

    private static void SetPreview(HexTile tile, bool visible)
    {
        if (tile) tile.GetComponent<HexTileView>().SetDragPreview(visible);
    }
}
