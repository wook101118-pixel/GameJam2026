using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [SerializeField]
    private Transform _target;

    [Header("Free camera (no target)")]
    [SerializeField, Min(0f)] private float panSpeed = 28f;
    [SerializeField, Min(0f)] private float panRadius = 86f;
    [SerializeField, Min(0.1f)] private float minZoom = 6f;
    [SerializeField, Min(0.1f)] private float maxZoom = 48f;
    [SerializeField, Range(0.01f, 0.5f)] private float zoomStep = 0.12f;

    private Vector3 _offset;
    private Camera mapCamera;
    private Vector3 origin;
    private Vector3 savedPosition;
    private float savedZoom;
    public bool IsSurface { get; private set; }
    private float PanLimit => IsSurface ? 42f : panRadius;
    private float initialSize;
    private readonly Plane ground = new Plane(Vector3.up, Vector3.zero);
    private float returnAt;
    private Vector3 returnPosition;
    private bool returnSurface;
    private float returnZoom;

    public void PreviewRaid(Vector3 point)
    {
        if (!mapCamera) return;
        returnPosition = transform.position;
        returnSurface = IsSurface;
        returnZoom = mapCamera.orthographicSize;
        FocusOn(point);
        returnAt = Time.unscaledTime + 2.5f;
    }

    public void FocusOn(Vector3 point)
    {
        returnAt = 0;
        if (!mapCamera) return;
        SetSurface(SurfaceWorld.IsAbove(point));
        Ray ray = mapCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
        if (!ground.Raycast(ray, out float distance)) return;
        Vector3 offset = Vector3.ProjectOnPlane(point - ray.GetPoint(distance), Vector3.up);
        transform.position = origin + Vector3.ClampMagnitude(transform.position + offset - origin, PanLimit);
    }

    public void SetSurface(bool above)
    {
        returnAt = 0;
        if (!mapCamera || !SurfaceWorld.Instance || above == IsSurface) return;
        IsSurface = above;
        origin += above ? SurfaceWorld.Center : -SurfaceWorld.Center;
        (savedPosition, transform.position) = (transform.position, savedPosition);
        (savedZoom, mapCamera.orthographicSize) = (mapCamera.orthographicSize, savedZoom);
        SurfaceWorld.Instance.ShowSurface(above);
    }

    private void Start()
    {
        if (_target)
        {
            _offset = transform.position - _target.position;
            return;
        }

        if (!TryGetComponent(out mapCamera) || !mapCamera.orthographic)
        {
            enabled = false;
            return;
        }

        var underground = FindAnyObjectByType<UndergroundHexMap>();
        if (underground) panRadius = Mathf.Max(panRadius, underground.BoundaryDistance * underground.Spacing);
        initialSize = mapCamera.orthographicSize;
        // Move back along the view axis so the near plane clears the walls at full zoom-out.
        float depth = (mapCamera.nearClipPlane + mapCamera.farClipPlane) * 0.5f;
        var ray = new Ray(transform.position, transform.forward);
        if (ground.Raycast(ray, out float distance))
            transform.position = ray.GetPoint(distance - depth);
        origin = transform.position;
        savedPosition = origin + SurfaceWorld.Center;
        savedZoom = 17f;
    }

    private void Update()
    {
        if (!mapCamera) return;

        var mouse = Mouse.current;
        var events = UnityEngine.EventSystems.EventSystem.current;
        if (mouse != null && (!events || !events.IsPointerOverGameObject()))
        {
            float scroll = Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f);
            if (scroll != 0f)
            {
                returnAt = 0;
                ZoomAt(mouse.position.ReadValue(), scroll);
            }
        }

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            float x = GameKeys.Held(GameKeys.Action.Right) - GameKeys.Held(GameKeys.Action.Left);
            float y = GameKeys.Held(GameKeys.Action.Up) - GameKeys.Held(GameKeys.Action.Down);
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = Vector3.ClampMagnitude(right * x + forward * y, 1f);
            if (direction.sqrMagnitude > 0) returnAt = 0;
            transform.position += direction * (panSpeed * mapCamera.orthographicSize / initialSize * Time.unscaledDeltaTime);
        }

        if (returnAt > 0 && Time.unscaledTime >= returnAt)
        {
            SetSurface(returnSurface);
            transform.position = returnPosition;
            mapCamera.orthographicSize = returnZoom;
        }
        transform.position = origin + Vector3.ClampMagnitude(transform.position - origin, PanLimit);
    }

    private void ZoomAt(Vector2 cursor, float scroll)
    {
        Ray ray = mapCamera.ScreenPointToRay(cursor);
        if (!ground.Raycast(ray, out float distance)) return;
        Vector3 before = ray.GetPoint(distance);
        float size = mapCamera.orthographicSize * Mathf.Pow(1f - zoomStep, scroll);
        mapCamera.orthographicSize = Mathf.Clamp(size, minZoom, Mathf.Max(minZoom, IsSurface ? 30f : maxZoom));
        ray = mapCamera.ScreenPointToRay(cursor);
        if (ground.Raycast(ray, out distance))
            transform.position += Vector3.ProjectOnPlane(before - ray.GetPoint(distance), Vector3.up);
    }

    private void LateUpdate()
    {
        if (_target) transform.position = _offset + _target.position;
    }
}
