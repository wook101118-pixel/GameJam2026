using UnityEngine;

// A bar above the owner's head. It is hidden until the owner gets hurt.
public class HealthBar : MonoBehaviour
{
    [SerializeField]
    private Health health;
    [SerializeField]
    private GameObject bar;
    [SerializeField, Tooltip("Shrinks to the left, so its pivot must be on the left end")]
    private Transform fill;

    private Camera view;
    private Vector3 initialScale;

    private void Awake()
    {
        health.Changed += Refresh;
        initialScale = bar.transform.localScale;
        if (health.Team == Team.Wild)
            fill.GetComponentInChildren<SpriteRenderer>(true).color = new Color(1f, 0.32f, 0.15f);
        bar.SetActive(false);
    }

    private void Refresh()
    {
        bar.SetActive(health.Current < health.Max);
        fill.localScale = new Vector3(health.Current / health.Max, 1f, 1f);
    }

    private void LateUpdate()
    {
        if (!view) view = Camera.main;
        if (!view || !bar.activeSelf) return;
        transform.rotation = view.transform.rotation;
        bar.transform.localScale = initialScale * Mathf.Clamp(view.orthographicSize / 21f, 0.7f, 1.8f);
    }
}
