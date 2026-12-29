using UnityEngine;

// An arrow on the ground around the queen that points to the next target.
public class DirectionArrow : MonoBehaviour
{
    [SerializeField]
    private ColonyGoals goals;
    [SerializeField, Tooltip("Points along its own Z axis")]
    private Transform arrow;
    [SerializeField, Min(0f)]
    private float distance = 9f;
    private Vector3 initialScale;
    private Camera view;

    // Before ColonyGoals.Start, which sends the first change.
    private void Awake()
    {
        initialScale = arrow.localScale;
        view = Camera.main;
        goals.Changed += Refresh;
    }

    private void LateUpdate()
    {
        if (view && arrow.gameObject.activeSelf)
            arrow.localScale = initialScale * Mathf.Clamp(view.orthographicSize / 21f, 0.55f, 1.55f);
    }

    private void Refresh()
    {
        bool isVisible = goals.NextTarget && goals.StepsToTarget > 0;
        arrow.gameObject.SetActive(isVisible);
        if (!isVisible) return;

        Vector3 direction = goals.NextTarget.transform.position - transform.position;
        direction.y = 0f;
        direction.Normalize();
        arrow.position = transform.position + direction * distance;
        arrow.rotation = Quaternion.LookRotation(direction);
    }
}
