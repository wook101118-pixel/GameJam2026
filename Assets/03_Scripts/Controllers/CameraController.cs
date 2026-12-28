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
    private float initialSize;
    private readonly Plane ground = new Plane(Vector3.up, Vector3.zero);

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

        initialSize = mapCamera.orthographicSize;
        // Move back along the view axis so the near plane clears the walls at full zoom-out.
        float depth = (mapCamera.nearClipPlane + mapCamera.farClipPlane) * 0.5f;
        var ray = new Ray(transform.position, transform.forward);
        if (ground.Raycast(ray, out float distance))
            transform.position = ray.GetPoint(distance - depth);
        origin = transform.position;
    }

    private void Update()
    {
        if (!mapCamera) return;

        var mouse = Mouse.current;
        if (mouse != null)
        {
            float scroll = Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f);
            if (scroll != 0f) ZoomAt(mouse.position.ReadValue(), scroll);
        }

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            float x = keyboard.dKey.ReadValue() - keyboard.aKey.ReadValue();
            float y = keyboard.wKey.ReadValue() - keyboard.sKey.ReadValue();
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = Vector3.ClampMagnitude(right * x + forward * y, 1f);
            transform.position += direction * (panSpeed * mapCamera.orthographicSize / initialSize * Time.deltaTime);
        }

        transform.position = origin + Vector3.ClampMagnitude(transform.position - origin, panRadius);
    }

    private void ZoomAt(Vector2 cursor, float scroll)
    {
        Ray ray = mapCamera.ScreenPointToRay(cursor);
        if (!ground.Raycast(ray, out float distance)) return;
        Vector3 before = ray.GetPoint(distance);
        float size = mapCamera.orthographicSize * Mathf.Pow(1f - zoomStep, scroll);
        mapCamera.orthographicSize = Mathf.Clamp(size, minZoom, Mathf.Max(minZoom, maxZoom));
        ray = mapCamera.ScreenPointToRay(cursor);
        if (ground.Raycast(ray, out distance))
            transform.position += Vector3.ProjectOnPlane(before - ray.GetPoint(distance), Vector3.up);
    }

    private void LateUpdate()
    {
        if (_target) transform.position = _offset + _target.position;
    }
}
