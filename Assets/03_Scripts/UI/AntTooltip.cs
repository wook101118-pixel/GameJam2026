using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows the name and description of a creature after the mouse has rested on it for a moment.
// The player's units must be selected first. The queen, enemies and symbionts cannot be, so hovering is enough.
// The panel follows the mouse on its lower right, or on its lower left when it would leave the screen.
// The mouse pointer is hidden while the panel is shown, so that it does not cover the text.
public class AntTooltip : MonoBehaviour
{
    [SerializeField]
    private RectTransform   panel;
    [SerializeField]
    private TextMeshProUGUI nameText;
    [SerializeField]
    private TextMeshProUGUI descriptionText;
    [SerializeField, Min(0f), Tooltip("Seconds the mouse must stay on the creature")]
    private float           delay = 0.7f;
    [SerializeField, Min(0f), Tooltip("Space between the mouse and the panel, in canvas units")]
    private float           gap = 20f;
    [SerializeField, Min(0f), Tooltip("How far below the mouse the top of the panel sits, in canvas units")]
    private float           dropDistance = 20f;

    private RTSController   rtsController;
    private MouseClick      mouseClick;
    private Camera          mainCamera;
    private Canvas          canvas;
    private int             layerUnit;

    private Component       hovered;
    private float           hoverTime;
    private bool            hidPointer;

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
        HidePointer(false);
    }

    // Runs after the camera and the creatures have moved, so the creature under the mouse is up to date.
    private void LateUpdate()
    {
        var target = FindTargetUnderMouse();
        if (target != hovered)
        {
            hovered   = target;
            hoverTime = 0f;
        }
        else if (target)
        {
            hoverTime += Time.unscaledDeltaTime;
        }

        bool visible = target && hoverTime >= delay;
        if (panel.gameObject.activeSelf != visible) panel.gameObject.SetActive(visible);
        HidePointer(visible && Application.isFocused);
        if (!visible) return;

        ShowText((ITooltipSource)target);
        PlaceBeside(rtsController.Input.ScreenPoint);
    }

    // Only shows the pointer again if it was hidden here.
    private void HidePointer(bool hide)
    {
        if (hidPointer == hide) return;
        hidPointer     = hide;
        Cursor.visible = !hide;
    }

    private Component FindTargetUnderMouse()
    {
        Vector2 point = rtsController.Input.ScreenPoint;
        Ray ray = mainCamera.ScreenPointToRay(point);
        Component target = FindSelectedUnit(ray);
        if (!target) target = FindOtherCreature(ray, point);
        return target && !mouseClick.IsOverUI(point) ? target : null;
    }

    private UnitController FindSelectedUnit(Ray ray)
    {
        if (!Physics.Raycast(ray, out var hit, Mathf.Infinity, layerUnit)) return null;

        var unit = hit.collider.GetComponentInParent<UnitController>();
        return unit && unit.IsSelected ? unit : null;
    }

    // These have no colliders, so the mouse is tested against the bounds of their models.
    private Component FindOtherCreature(Ray ray, Vector2 point)
    {
        Component nearest = null;
        float nearestDistance = float.PositiveInfinity;

        foreach (var health in Health.Active)
            if (health.TryGetComponent(out ITooltipSource source) && !(source is UnitController)) Check((Component)source);
        foreach (var symbiont in Symbiont.Active) Check(symbiont);

        return nearest;

        void Check(Component creature)
        {
            var model = creature.GetComponentInChildren<SkinnedMeshRenderer>();
            if (!model || !model.enabled || !IsHit(model, ray)) return;

            float distance = ((Vector2)mainCamera.WorldToScreenPoint(model.bounds.center) - point).sqrMagnitude;
            if (distance >= nearestDistance) return;

            nearest         = creature;
            nearestDistance = distance;
        }
    }

    // The local bounds turn with the model, so they fit closer than the world bounds.
    private static bool IsHit(SkinnedMeshRenderer model, Ray ray)
    {
        if (!model.bounds.IntersectRay(ray)) return false;

        Transform space = model.rootBone ? model.rootBone : model.transform;
        var local = new Ray(space.InverseTransformPoint(ray.origin), space.InverseTransformVector(ray.direction));
        return model.localBounds.IntersectRay(local);
    }

    private void ShowText(ITooltipSource source)
    {
        nameText.text        = source.TooltipName;
        descriptionText.text = source.TooltipDescription;
        descriptionText.gameObject.SetActive(!string.IsNullOrEmpty(source.TooltipDescription));
        // The height follows the text, and PlaceBeside needs the final size.
        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
    }

    private void PlaceBeside(Vector2 point)
    {
        float   offset = gap * canvas.scaleFactor;
        Vector2 size   = panel.rect.size * canvas.scaleFactor;

        float left = point.x + offset;
        if (left + size.x > Screen.width) left = point.x - offset - size.x;
        float bottom = point.y - size.y - dropDistance * canvas.scaleFactor;

        // Keep the whole panel visible near the top and bottom edges too.
        left   = Mathf.Clamp(left, 0f, Mathf.Max(0f, Screen.width - size.x));
        bottom = Mathf.Clamp(bottom, 0f, Mathf.Max(0f, Screen.height - size.y));
        panel.position = new Vector2(left, bottom) + size * panel.pivot;
    }
}
