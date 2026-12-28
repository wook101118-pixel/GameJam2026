using UnityEngine;

[RequireComponent(typeof(RTSController), typeof(MouseClick))]
public class MouseDrag : MonoBehaviour
{
    [SerializeField]
    private RectTransform           dragRectangle;
    [SerializeField] 
    private float                   dragThreshold = 5f;
    [SerializeField]
    private float                   pathWidth = 6f;

    private RTSController           rtsController;
    private MouseClick              mouseClick;
    private Camera                  mainCamera;

    private Canvas                  canvas;
    private Vector2                 start;

    private bool                    pressed;
    private bool                    dragging;
    private bool                    useRectangle;
    private bool                    toggleHexagons;

    private HexagonDragLine         path;
    private Vector2                 previousPoint;
    private HexTile[]               remainingTiles;
    private int                     remainingCount;
    private readonly Vector2[]      stroke          = new Vector2[4];

    private readonly Plane[]        selectionPlanes = new Plane[6];
    private readonly Vector3[]      corners         = new Vector3[12];
    private readonly Vector3[]      clipped         = new Vector3[12];

    private void Awake()
    {
        rtsController = GetComponent<RTSController>();
        mouseClick    = GetComponent<MouseClick>();
        mainCamera    = Camera.main;

        canvas = dragRectangle.GetComponentInParent<Canvas>();

        CancelDrag();
    }

    private void OnEnable()
    {
        rtsController.Input.LeftButtonDown        += BeginDrag;
        rtsController.Input.PointChanged          += UpdateDrag;
        rtsController.Input.LeftButtonUp          += EndDrag;
        rtsController.SelectionCanceled           += CancelDrag;
    }

    private void OnDisable()
    {
        
        rtsController.Input.LeftButtonDown        -= BeginDrag;
        rtsController.Input.PointChanged          -= UpdateDrag;
        rtsController.Input.LeftButtonUp          -= EndDrag;
        
        rtsController.SelectionCanceled           -= CancelDrag;
        CancelDrag();
    }

    private void OnDestroy()
    {
        if (path) Destroy(path.gameObject);
    }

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

        if (!dragging && (point - start).sqrMagnitude >= dragThreshold * dragThreshold)
        {
            dragging = true;

            if (rtsController.CurrentMode == SelectionMode.Hexagon)
            {
                toggleHexagons = rtsController.Input.ShiftPressed;
                remainingTiles = rtsController.GetActiveHexagons();
                remainingCount = remainingTiles.Length;
                if (!useRectangle)
                {
                    if (!toggleHexagons) rtsController.DeselectAll();
                    previousPoint = start;
                    if (!path && canvas) path = HexagonDragLine.Create(canvas);
                }
            }

            if (useRectangle && dragRectangle) dragRectangle.gameObject.SetActive(true);
        }

        if (!dragging) return;

        if (!useRectangle) ExtendPath(point);
        else
        {
            previousPoint = point;
            if (dragRectangle) DrawDragRectangle(point);
        }
    }

    private void LateUpdate()
    {
        if (!dragging || !useRectangle || remainingTiles == null || !mainCamera) return;
        
        SetRectangleStroke(DragBounds(previousPoint));
        BuildSelectionPlanes();

        int layer = LayerMask.NameToLayer("Hexagon");
        foreach (var tile in remainingTiles)
        {
            if (tile) tile.GetComponent<HexTileView>().SetDragPreview(OverlapsHexagonTop(tile, layer));
        }
    }

    private Rect DragBounds(Vector2 point)
    {
        return Rect.MinMaxRect(Mathf.Min(start.x, point.x), Mathf.Min(start.y, point.y), Mathf.Max(start.x, point.x), Mathf.Max(start.y, point.y));
    }

    private void EndDrag(Vector2 point)
    {
        if (!pressed) return;

        UpdateDrag(point);
        bool wasDragging = dragging;

        if (wasDragging && useRectangle)
        {
            SelectInRect(DragBounds(point));
        }

        CancelDrag();

        if (!wasDragging)
        {
            mouseClick.OnLeftClick(point);
        }
    }

    private void CancelDrag()
    {
        if (useRectangle && remainingTiles != null)
        {
            foreach (var tile in remainingTiles)
            {
                if (tile)
                {
                    tile.GetComponent<HexTileView>().SetDragPreview(false);
                }
            }
        }

        pressed         = false;
        dragging        = false;
        remainingTiles  = null;
        remainingCount  = 0;

        if (path)          path.Clear();
        if (dragRectangle) dragRectangle.gameObject.SetActive(false);
    }

    private void DrawDragRectangle(Vector2 point)
    {
        RectTransform parent   = (RectTransform)dragRectangle.parent;

        Camera        uiCamera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, start, uiCamera, out var a);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, point, uiCamera, out var b);

        dragRectangle.localPosition = (a + b) * 0.5f;

        dragRectangle.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Abs(a.x - b.x));
        dragRectangle.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Abs(a.y - b.y));
    }

    private void SetRectangleStroke(Rect rect)
    {
        rect.width  = Mathf.Max(1f, rect.width);
        rect.height = Mathf.Max(1f, rect.height);

        stroke[0]   = rect.min;
        stroke[1]   = new Vector2(rect.xMax, rect.yMin);
        stroke[2]   = rect.max;
        stroke[3]   = new Vector2(rect.xMin, rect.yMax);
    }

    private void SelectInRect(Rect rect)
    {
        if (!mainCamera) return;

        if (rtsController.CurrentMode == SelectionMode.Hexagon)
        {
            if (!toggleHexagons) rtsController.DeselectAll();
            SetRectangleStroke(rect);
            SelectOverlappingTiles();
            return;
        }

        if (!rtsController.Input.ShiftPressed) rtsController.DeselectAll();

        int layer = LayerMask.NameToLayer("Unit");

        foreach (var unit in rtsController.UnitList)
            if (IsInside(unit, layer, rect)) rtsController.DragSelectUnit(unit);
    }

    private bool IsInside(MonoBehaviour target, int layer, Rect rect)
    {
        if (!target || !target.isActiveAndEnabled || target.gameObject.layer != layer) return false;

        Vector3 screenPoint = mainCamera.WorldToScreenPoint(target.transform.position);
        return screenPoint.z > 0f && rect.Contains(screenPoint);
    }

    private void ExtendPath(Vector2 point)
    {
        if (!mainCamera || point == previousPoint) return;

        Vector2 along = (point - previousPoint).normalized * (pathWidth * 0.5f);
        Vector2 side = new Vector2(-along.y, along.x);
        stroke[0] = previousPoint - along - side;
        stroke[1] = point + along - side;
        stroke[2] = point + along + side;
        stroke[3] = previousPoint - along + side;
        previousPoint = point;
        if (path) path.Append(stroke);

        SelectOverlappingTiles();
    }

    private void SelectOverlappingTiles()
    {
        if (remainingCount == 0) return;
        BuildSelectionPlanes();
        int layer = LayerMask.NameToLayer("Hexagon");

        for (int i = remainingCount - 1; i >= 0; --i)
        {
            var tile = remainingTiles[i];

            if (!OverlapsHexagonTop(tile, layer)) continue;

            if (toggleHexagons) rtsController.ShiftClickSelectHexagon(tile);
            else rtsController.DragSelectHexagon(tile);

            // Process each tile once, even when the path doubles back.
            if (!useRectangle) remainingTiles[i] = remainingTiles[--remainingCount];
        }
    }

    private void BuildSelectionPlanes()
    {
        Ray first                   = mainCamera.ScreenPointToRay(stroke[0]);
        Ray current                 = first;

        for (int i = 0; i < 4; ++i)
        {
            Ray next                = i == 3 ? first : mainCamera.ScreenPointToRay(stroke[i + 1]);
            Vector3 edge            = next.origin - current.origin;
            selectionPlanes[i]      = new Plane(Vector3.Cross(current.direction, edge), current.origin);
            current                 = next;
        }

        Transform cameraTransform   = mainCamera.transform;
        Vector3 forward             = cameraTransform.forward;
        selectionPlanes[4]          = new Plane(forward, cameraTransform.position + forward * mainCamera.nearClipPlane);
        selectionPlanes[5]          = new Plane(-forward, cameraTransform.position + forward * mainCamera.farClipPlane);
    }

    private bool OverlapsHexagonTop(HexTile hexagon, int layer)
    {
        if (!hexagon || !hexagon.isActiveAndEnabled || hexagon.gameObject.layer != layer) return false;
        if (!hexagon.TryGetComponent(out MeshFilter filter) || !filter.sharedMesh)        return false;

        Bounds bounds    = filter.sharedMesh.bounds;
        Vector3 center   = bounds.center + Vector3.up * bounds.extents.y;
        Vector3 x        = Vector3.right * bounds.extents.x;
        Vector3 z        = Vector3.forward * bounds.extents.z;

        Transform tile   = hexagon.transform;

        corners[0]       = tile.TransformPoint(center + x);
        corners[1]       = tile.TransformPoint(center + x * 0.5f + z);
        corners[2]       = tile.TransformPoint(center - x * 0.5f + z);
        corners[3]       = tile.TransformPoint(center - x);
        corners[4]       = tile.TransformPoint(center - x * 0.5f - z);
        corners[5]       = tile.TransformPoint(center + x * 0.5f - z);

        int count = 6;

        Vector3[] input = corners;
        Vector3[] output = clipped;

        foreach (Plane plane in selectionPlanes)
        {
            count = ClipPolygon(input, count, output, plane);

            if (count == 0) return false;

            (input, output) = (output, input);
        }

        return true;
    }

    private static int ClipPolygon(Vector3[] input, int count, Vector3[] output, Plane plane)
    {
        int written                 = 0;

        Vector3 previous            = input[count - 1];
        float previousDistance      = plane.GetDistanceToPoint(previous);

        for (int i = 0; i < count; i++)
        {
            Vector3 current         = input[i];
            float distance          = plane.GetDistanceToPoint(current);

            if ((previousDistance < 0f && distance > 0f) || (previousDistance > 0f && distance < 0f))
            {
                float t             = previousDistance / (previousDistance - distance);
                output[written++]   = Vector3.LerpUnclamped(previous, current, t);
            }

            if (distance >= 0f) output[written++] = current;

            previous                = current;
            previousDistance        = distance;
        }

        return written;
    }
}