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
    private LineRenderer line;
    private float initialWidth;
    private Camera view;

    // Before ColonyGoals.Start, which sends the first change.
    private void Awake()
    {
        initialScale = arrow.localScale;
        line = arrow.GetComponent<LineRenderer>();
        if (line) initialWidth = line.widthMultiplier;
        view = Camera.main;
        goals.Changed += Refresh;
    }

    private void LateUpdate()
    {
        if (view && arrow.gameObject.activeSelf)
        {
            float zoom = view.orthographicSize / 21f;
            arrow.localScale = initialScale * zoom;
            // LineRenderer widths use world units even with local points.
            if (line) line.widthMultiplier = initialWidth * zoom;
        }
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
