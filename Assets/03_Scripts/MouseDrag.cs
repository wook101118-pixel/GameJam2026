using UnityEngine;

[RequireComponent(typeof(RTSController), typeof(MouseClick))]
public class MouseDrag : MonoBehaviour
{
    [SerializeField]
    private RectTransform   dragRectangle;
    [SerializeField] 
    private float           dragThreshold = 5f;

    private RTSController   rtsController;
    private MouseClick      mouseClick;
    private Camera          mainCamera;
    private Canvas          canvas;
    private Vector2         start;
    private bool            pressed;
    private bool            dragging;

    // Clipping a convex hexagon against six planes adds at most six vertices.
    private readonly Plane[] selectionPlanes = new Plane[6];
    private readonly Vector3[] corners = new Vector3[12];
    private readonly Vector3[] clipped = new Vector3[12];

    private void Awake()
    {
        rtsController = GetComponent<RTSController>();
        mouseClick    = GetComponent<MouseClick>();
        mainCamera    = Camera.main;

        if (dragRectangle) canvas = dragRectangle.GetComponentInParent<Canvas>();

        CancelDrag();
    }

    private void OnEnable()
    {
        var input = rtsController.Input;
        if (!input) return;

        input.LeftButtonDown            += BeginDrag;
        input.PointChanged              += UpdateDrag;
        input.LeftButtonUp              += EndDrag;
        rtsController.SelectionCanceled += CancelDrag;
    }

    private void OnDisable()
    {
        var input = rtsController.Input;

        if (input)
        {
            input.LeftButtonDown        -= BeginDrag;
            input.PointChanged          -= UpdateDrag;
            input.LeftButtonUp          -= EndDrag;
        }

        rtsController.SelectionCanceled -= CancelDrag;
        CancelDrag();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) CancelDrag();
    }

    private void BeginDrag(Vector2 point)
    {
        if (mouseClick.IsOverUI(point)) return;

        start   = point;
        pressed = true;
    }

    private void UpdateDrag(Vector2 point)
    {
        if (!pressed) return;

        if (!dragging && (point - start).sqrMagnitude >= dragThreshold * dragThreshold)
        {
            dragging = true;
            if (dragRectangle) dragRectangle.gameObject.SetActive(true);
        }

        if (dragging && dragRectangle) DrawDragRectangle(point);
    }

    private void EndDrag(Vector2 point)
    {
        if (!pressed) return;

        UpdateDrag(point);
        bool wasDragging = dragging;
        CancelDrag();

        if (wasDragging)
            SelectInRect(Rect.MinMaxRect(Mathf.Min(start.x, point.x), Mathf.Min(start.y, point.y),
                                         Mathf.Max(start.x, point.x), Mathf.Max(start.y, point.y)));
        else
            mouseClick.OnLeftClick(point);
    }

    private void CancelDrag()
    {
        pressed = false;
        dragging = false;
        if (dragRectangle) dragRectangle.gameObject.SetActive(false);
    }

    private void DrawDragRectangle(Vector2 point)
    {
        var parent = (RectTransform)dragRectangle.parent;

        Camera uiCamera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, start, uiCamera, out var a);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, point, uiCamera, out var b);

        dragRectangle.localPosition = (a + b) * 0.5f;

        dragRectangle.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Abs(a.x - b.x));
        dragRectangle.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Abs(a.y - b.y));
    }

    private void SelectInRect(Rect rect)
    {
        if (!mainCamera) return;
        if (!rtsController.Input.ShiftPressed) rtsController.DeselectAll();

        if (rtsController.CurrentMode == SelectionMode.Unit)
        {
            int layer = LayerMask.NameToLayer("Unit");
            foreach (var unit in rtsController.UnitList)
                if (IsInside(unit, layer, rect)) rtsController.DragSelectUnit(unit);
        }
        else
        {
            int layer = LayerMask.NameToLayer("Hexagon");
            BuildSelectionPlanes(rect);
            foreach (var hexagon in rtsController.GetActiveHexagons())
                if (OverlapsHexagonTop(hexagon, layer)) rtsController.DragSelectHexagon(hexagon);
        }
    }

    private bool IsInside(MonoBehaviour target, int layer, Rect rect)
    {
        if (!target || !target.isActiveAndEnabled || target.gameObject.layer != layer) return false;

        Vector3 screenPoint = mainCamera.WorldToScreenPoint(target.transform.position);
        return screenPoint.z > 0f && rect.Contains(screenPoint);
    }

    private void BuildSelectionPlanes(Rect rect)
    {
        // Extrude the screen rectangle along the camera rays, including the near and far limits.
        Ray min = mainCamera.ScreenPointToRay(rect.min);
        Ray max = mainCamera.ScreenPointToRay(rect.max);
        Transform cameraTransform = mainCamera.transform;
        Vector3 right = cameraTransform.right;
        Vector3 up = cameraTransform.up;
        Vector3 forward = cameraTransform.forward;

        selectionPlanes[0] = new Plane(Vector3.Cross(up, min.direction), min.origin);
        selectionPlanes[1] = new Plane(Vector3.Cross(max.direction, up), max.origin);
        selectionPlanes[2] = new Plane(Vector3.Cross(min.direction, right), min.origin);
        selectionPlanes[3] = new Plane(Vector3.Cross(right, max.direction), max.origin);
        selectionPlanes[4] = new Plane(forward, cameraTransform.position + forward * mainCamera.nearClipPlane);
        selectionPlanes[5] = new Plane(-forward, cameraTransform.position + forward * mainCamera.farClipPlane);
    }

    private bool OverlapsHexagonTop(HexagonController hexagon, int layer)
    {
        if (!hexagon || !hexagon.isActiveAndEnabled || hexagon.gameObject.layer != layer) return false;
        if (!hexagon.TryGetComponent(out MeshFilter filter) || !filter.sharedMesh) return false;

        // Flat-top HexagonTile has its left and right tips on the local X axis.
        Bounds bounds = filter.sharedMesh.bounds;
        Vector3 center = bounds.center + Vector3.up * bounds.extents.y;
        Vector3 x = Vector3.right * bounds.extents.x;
        Vector3 z = Vector3.forward * bounds.extents.z;
        Transform tile = hexagon.transform;
        corners[0] = tile.TransformPoint(center + x);
        corners[1] = tile.TransformPoint(center + x * 0.5f + z);
        corners[2] = tile.TransformPoint(center - x * 0.5f + z);
        corners[3] = tile.TransformPoint(center - x);
        corners[4] = tile.TransformPoint(center - x * 0.5f - z);
        corners[5] = tile.TransformPoint(center + x * 0.5f - z);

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
        int written = 0;
        Vector3 previous = input[count - 1];
        float previousDistance = plane.GetDistanceToPoint(previous);
        for (int i = 0; i < count; i++)
        {
            Vector3 current = input[i];
            float distance = plane.GetDistanceToPoint(current);
            if ((previousDistance < 0f && distance > 0f) || (previousDistance > 0f && distance < 0f))
            {
                float t = previousDistance / (previousDistance - distance);
                output[written++] = Vector3.LerpUnclamped(previous, current, t);
            }
            if (distance >= 0f) output[written++] = current;
            previous = current;
            previousDistance = distance;
        }
        return written;
    }
}
