using UnityEngine;

// Shows a panel beside a selected ant after the mouse has rested on it for a moment.
// The panel sits to the lower right of the ant, or to the lower left when it would leave the screen.
public class AntTooltip : MonoBehaviour
{
    [SerializeField]
    private RectTransform  panel;
    [SerializeField, Min(0f), Tooltip("Seconds the mouse must stay on the ant")]
    private float          delay = 0.7f;
    [SerializeField, Min(0f), Tooltip("Space between the ant and the panel, in canvas units")]
    private float          gap = 24f;
    [SerializeField, Min(0f), Tooltip("How far below the ant's centre the panel sits, in canvas units")]
    private float          dropDistance = 60f;

    private RTSController  rtsController;
    private MouseClick     mouseClick;
    private Camera         mainCamera;
    private Canvas         canvas;
    private int            layerUnit;

    private UnitController hovered;
    private float          hoverTime;

    private void Awake()
    {
        canvas    = GetComponentInParent<Canvas>();
        layerUnit = LayerMask.GetMask("Unit");
        panel.gameObject.SetActive(false);
    }

    private void Start()
    {
        mainCamera    = Camera.main;
        rtsController = FindAnyObjectByType<RTSController>();
        if (rtsController) mouseClick = rtsController.GetComponent<MouseClick>();
        if (!mainCamera || !mouseClick || !rtsController.Input) enabled = false;
    }

    private void OnDisable()
    {
        hovered = null;
        if (panel) panel.gameObject.SetActive(false);
    }

    // Runs after the camera and the ants have moved, so the panel does not trail behind.
    private void LateUpdate()
    {
        var unit = FindSelectedUnitUnderMouse(out var hitCollider);
        if (unit != hovered)
        {
            hovered   = unit;
            hoverTime = 0f;
        }
        else if (unit)
        {
            hoverTime += Time.unscaledDeltaTime;
        }

        bool visible = unit && hoverTime >= delay;
        if (visible) PlaceBeside(unit, hitCollider);
        if (panel.gameObject.activeSelf != visible) panel.gameObject.SetActive(visible);
    }

    private UnitController FindSelectedUnitUnderMouse(out Collider hitCollider)
    {
        hitCollider = null;
        Vector2 point = rtsController.Input.ScreenPoint;
        if (!Physics.Raycast(mainCamera.ScreenPointToRay(point), out var hit, Mathf.Infinity, layerUnit)) return null;

        var unit = hit.collider.GetComponentInParent<UnitController>();
        if (!unit || !rtsController.IsSelected(unit) || mouseClick.IsOverUI(point)) return null;

        hitCollider = hit.collider;
        return unit;
    }

    private void PlaceBeside(UnitController unit, Collider unitCollider)
    {
        Vector3 extents  = unitCollider.bounds.extents;
        Vector3 position = unit.transform.position;
        Vector3 side     = mainCamera.transform.right * Mathf.Max(extents.x, extents.z);
        Vector2 center   = mainCamera.WorldToScreenPoint(position);
        float   offset   = mainCamera.WorldToScreenPoint(position + side).x - center.x + gap * canvas.scaleFactor;
        Vector2 size     = panel.rect.size * canvas.scaleFactor;

        float left = center.x + offset;
        if (left + size.x > Screen.width) left = center.x - offset - size.x;
        float bottom = center.y - size.y * 0.5f - dropDistance * canvas.scaleFactor;

        // Keep the whole panel visible near the top and bottom edges too.
        left   = Mathf.Clamp(left, 0f, Mathf.Max(0f, Screen.width - size.x));
        bottom = Mathf.Clamp(bottom, 0f, Mathf.Max(0f, Screen.height - size.y));
        panel.position = new Vector2(left, bottom) + size * panel.pivot;
    }
}
