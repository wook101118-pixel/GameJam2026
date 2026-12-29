using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// Shows the name and description of the creature under the mouse.
// The panel follows the mouse on its lower right, or on its lower left when it would leave the screen.
// The mouse pointer is hidden while the panel is shown, so that it does not cover the text.
public class AntTooltip : MonoBehaviour
{
    [SerializeField]
    private RectTransform   panel;
    [SerializeField]
    private CanvasGroup     panelGroup;
    [SerializeField]
    private TextMeshProUGUI nameText;
    [SerializeField]
    private TextMeshProUGUI descriptionText;
    [SerializeField, Min(0f), Tooltip("Space between the mouse and the panel, in canvas units")]
    private float           gap = 20f;
    [SerializeField, Min(0f), Tooltip("How far below the mouse the top of the panel sits, in canvas units")]
    private float           dropDistance = 20f;
    [SerializeField, Min(0f), Tooltip("Seconds the panel takes to fade in, 0 to show it at once")]
    private float           fadeInDuration = 0.15f;
    [SerializeField, Min(0f), Tooltip("Seconds the panel takes to fade out, 0 to hide it at once")]
    [FormerlySerializedAs("fadeDuration")]
    private float           fadeOutDuration = 0.15f;

    private RTSController   rtsController;
    private MouseClick      mouseClick;
    private Camera          mainCamera;
    private Canvas          canvas;
    private int             layerUnit;

    private bool            hidPointer;

    // The creature under the mouse, or null.
    public Component Hovered { get; private set; }

    private void Awake()
    {
        canvas    = GetComponentInParent<Canvas>();
        layerUnit = LayerMask.GetMask("Unit");
        SetAlpha(0f);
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
        Hovered = null;
        if (panelGroup) SetAlpha(0f);
        HidePointer(false);
    }

    // Runs after the camera and the creatures have moved, so the creature under the mouse is up to date.
    private void LateUpdate()
    {
        Hovered = FindTargetUnderMouse();
        bool visible = Hovered;
        HidePointer(visible && Application.isFocused);
        if (!visible)
        {
            FadeTo(0f, fadeOutDuration);
            return;
        }

        FadeTo(1f, fadeInDuration);
        ShowText((ITooltipSource)Hovered);
        PlaceBeside(rtsController.Input.ScreenPoint);
    }

    // Continues from the present alpha, so that a fade can turn around halfway. It works while the game is paused too.
    private void FadeTo(float target, float duration)
    {
        SetAlpha(duration > 0f ? Mathf.MoveTowards(panelGroup.alpha, target, Time.unscaledDeltaTime / duration) : target);
    }

    private void SetAlpha(float alpha)
    {
        panelGroup.alpha = alpha;
        bool active = alpha > 0f;
        if (panel.gameObject.activeSelf != active) panel.gameObject.SetActive(active);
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
        Component target = FindUnit(ray);
        if (!target) target = FindOtherCreature(ray, point);
        return target && !mouseClick.IsOverUI(point) ? target : null;
    }

    private UnitController FindUnit(Ray ray)
    {
        if (!Physics.Raycast(ray, out var hit, Mathf.Infinity, layerUnit)) return null;
        return hit.collider.GetComponentInParent<UnitController>();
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
