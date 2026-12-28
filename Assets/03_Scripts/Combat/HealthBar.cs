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

    private void Awake()
    {
        health.Damaged += Refresh;
        bar.SetActive(false);
    }

    private void Refresh()
    {
        bar.SetActive(true);
        fill.localScale = new Vector3(health.Current / health.Max, 1f, 1f);
    }

    private void LateUpdate()
    {
        if (!view) view = Camera.main;
        if (view) transform.rotation = view.transform.rotation;
    }
}
