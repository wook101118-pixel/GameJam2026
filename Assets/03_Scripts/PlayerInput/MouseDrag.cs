using UnityEngine;

// Turns a mouse drag into a selection: a rectangle, or a line painted over tiles.
[RequireComponent(typeof(RTSController), typeof(MouseClick))]
public class MouseDrag : MonoBehaviour
{
    [SerializeField]
    private RectTransform       dragRectangle;
    [SerializeField]
    private float               dragThreshold = 5f;
    [SerializeField]
    private float               pathWidth = 6f;

    private RTSController       rtsController;
    private MouseClick          mouseClick;
    private Camera              mainCamera;
    private DragSelectionView   view;
    private HexScreenOverlap    overlap;

    private bool                pressed;
    private bool                dragging;
    private bool                useRectangle;
    private bool                toggleHexagons;
    private Vector2             start;
    private Vector2             lastPoint;

    private HexTile[]           remainingTiles;
    private int                 remainingCount;

    private void Awake()
    {
        rtsController = GetComponent<RTSController>();
        mouseClick    = GetComponent<MouseClick>();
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

    private void OnDestroy() => view.DestroyLine();

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) CancelDrag();
    }

    private void BeginDrag(Vector2 point)
    {
        if (mouseClick.IsOverUI(point)) return;

        start        = point;
        pressed      = true;
        useRectangle = rtsController.CurrentMode == SelectionMode.Unit || rtsController.Input.CtrlPressed;
    }

    private void UpdateDrag(Vector2 point)
    {
        if (!pressed) return;

        if (!dragging && (point - start).sqrMagnitude >= dragThreshold * dragThreshold) StartDragging();
        if (!dragging) return;

        if (useRectangle)
        {
            lastPoint = point;
            view.ShowRectangle(start, point);
        }
        else
        {
            ExtendLine(point);
        }
    }

    private void EndDrag(Vector2 point)
    {
        if (!pressed) return;

        UpdateDrag(point);
        bool wasDragging = dragging;
        if (wasDragging && useRectangle) SelectInRectangle(point);

        CancelDrag();
        if (!wasDragging) mouseClick.OnLeftClick(point);
    }

    private void CancelDrag()
    {
        if (useRectangle && remainingTiles != null)
        {
            foreach (var tile in remainingTiles)
                if (tile) SetPreview(tile, false);
        }

        pressed        = false;
        dragging       = false;
        remainingTiles = null;
        remainingCount = 0;
        view.Hide();
    }

    private void StartDragging()
    {
        dragging  = true;
        lastPoint = start;
        if (rtsController.CurrentMode != SelectionMode.Hexagon) return;

        toggleHexagons = rtsController.Input.ShiftPressed;
        remainingTiles = rtsController.GetDraggableHexagons();
        remainingCount = remainingTiles.Length;
        if (!useRectangle && !toggleHexagons) rtsController.DeselectAll();
    }

    private void LateUpdate()
    {
        if (!dragging || !useRectangle || remainingTiles == null || !mainCamera) return;

        overlap.SetArea(mainCamera, ScreenQuad.FromPoints(start, lastPoint));
        foreach (var tile in remainingTiles)
            if (tile) SetPreview(tile, overlap.Contains(tile));
    }

    private void SelectInRectangle(Vector2 point)
    {
        if (!mainCamera) return;

        if (rtsController.CurrentMode == SelectionMode.Hexagon)
        {
            if (!toggleHexagons) rtsController.DeselectAll();
            SelectTilesIn(ScreenQuad.FromPoints(start, point));
        }
        else
        {
            if (!rtsController.Input.ShiftPressed) rtsController.DeselectAll();
            SelectUnitsIn(ScreenQuad.RectFromPoints(start, point));
        }
    }

    private void ExtendLine(Vector2 point)
    {
        if (!mainCamera || point == lastPoint) return;

        ScreenQuad segment = ScreenQuad.FromLine(lastPoint, point, pathWidth);
        lastPoint = point;
        view.ExtendLine(segment);
        SelectTilesIn(segment);
    }

    private void SelectTilesIn(ScreenQuad area)
    {
        overlap.SetArea(mainCamera, area);

        for (int i = remainingCount - 1; i >= 0; --i)
        {
            var tile = remainingTiles[i];
            if (!overlap.Contains(tile)) continue;

            if (toggleHexagons) rtsController.ShiftClickSelectHexagon(tile);
            else                rtsController.DragSelectHexagon(tile);

            // Process each tile once, even when the line doubles back.
            if (!useRectangle) remainingTiles[i] = remainingTiles[--remainingCount];
        }
    }

    private void SelectUnitsIn(Rect rect)
    {
        int layer = LayerMask.NameToLayer("Unit");
        foreach (var unit in rtsController.UnitList)
        {
            if (!unit || !unit.isActiveAndEnabled || unit.gameObject.layer != layer) continue;

            Vector3 screenPoint = mainCamera.WorldToScreenPoint(unit.transform.position);
            if (screenPoint.z > 0f && rect.Contains(screenPoint)) rtsController.DragSelectUnit(unit);
        }
    }

    private static void SetPreview(HexTile tile, bool visible) => tile.GetComponent<HexTileView>().SetDragPreview(visible);
}
