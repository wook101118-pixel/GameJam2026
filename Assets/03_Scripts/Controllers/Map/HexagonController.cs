using UnityEngine;
using UnityEngine.AI;

public class HexagonController : MonoBehaviour
{
    [SerializeField]
    private GameObject   hexagonMarker;
    [SerializeField]
    private float        maxDurability = 100f;

    [Header("Tile Feedback")]
    [SerializeField] private Color selectedColor = new Color32(40, 235, 85, 185);
    [SerializeField] private Color requestedColor = new Color32(255, 220, 20, 200);
    [SerializeField] private Color diggingColor = new Color32(255, 113, 12, 215);

    private bool selected;
    private bool dragPreview;
    private bool requested;
    private bool digging;
    private HexagonFeedback feedback;
    private AntTaskManager taskManager;

    public const int EdgeCount = 6;
    private readonly AntController[] workers = new AntController[EdgeCount];
    public float Durability { get; private set; }
    public int AssignedCount { get; private set; }
    public AntController WorkerAt(int edge) => workers[edge];

    private void Awake()
    {
        Durability = maxDurability;
        Bounds bounds = GetComponent<MeshFilter>().sharedMesh.bounds;
        CreateNavigationBlockers(bounds);
        feedback = hexagonMarker.AddComponent<HexagonFeedback>();
        feedback.Initialize(bounds.size);
        RefreshMarker();
    }

    private void CreateNavigationBlockers(Bounds bounds)
    {
        // The union of these three inscribed rectangles is the flat-top hexagon.
        // As children they stop carving automatically when the tile is excavated.
        Vector3 size = bounds.size;
        size.x *= 0.5f;
        for (int i = 0; i < 3; i++)
        {
            var blocker = new GameObject("Tunnel Blocker");
            blocker.transform.SetParent(transform, false);
            blocker.transform.localPosition = bounds.center;
            blocker.transform.localRotation = Quaternion.Euler(0f, i * 60f, 0f);
            var obstacle = blocker.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = size;
            obstacle.carveOnlyStationary = false;
            obstacle.carving = true;
        }
    }

    public bool TryReserve(AntController ant, int edge)
    {
        if (!ant || !isActiveAndEnabled || Durability <= 0f || edge < 0 || edge >= EdgeCount) return false;
        if (workers[edge] || System.Array.IndexOf(workers, ant) >= 0) return false;

        workers[edge] = ant;
        AssignedCount++;
        return true;
    }

    public void Release(AntController ant)
    {
        int edge = System.Array.IndexOf(workers, ant);
        if (edge < 0) return;
        workers[edge] = null;
        AssignedCount--;
        if (!digging) return;
        foreach (var worker in workers)
            if (worker && worker.State == EAntState.Dig) return;
        digging = false;
        RefreshMarker();
    }

    public void Dig(AntController ant, int edge, float amount)
    {
        // Each ant contributes its own power only after arriving at its reserved edge.
        if (!ant || workers[edge] != ant || ant.State != EAntState.Dig || amount <= 0f) return;
        if (!digging && Durability > 0f)
            SoundManager1.Instance.PlaySFX3D("SFX_dig", ant.transform.position, randomPitch: 0.06f, maxDuration: 1.05f);
        Durability = Mathf.Max(0f, Durability - amount);
        if (Durability > 0f)
        {
            if (!digging)
            {
                digging = true;
                RefreshMarker();
            }
            feedback.SetProgress(1f - Durability / maxDurability);
            return;
        }

        requested = digging = false;
        foreach (var worker in workers)
            if (worker) worker.CancelDig();
        DeselectUnit();
        gameObject.SetActive(false);
    }

    public void SelectUnit(AntTaskManager manager)
    {
        taskManager = manager;
        selected = true;
        RefreshMarker();
    }

    public void DeselectUnit()
    {
        selected = false;
        RefreshMarker();
    }

    public int CountReachableEdges() => taskManager ? taskManager.CountReachableEdges(this) : 0;

    public void SetDigRequested(bool value, AntTaskManager manager)
    {
        taskManager = manager;
        requested = value;
        RefreshMarker();
    }

    public void SetDragPreview(bool visible)
    {
        if (dragPreview == visible) return;
        dragPreview = visible;
        RefreshMarker();
    }

    private void RefreshMarker()
    {
        bool visible = Durability > 0f && (selected || requested || digging || dragPreview);
        hexagonMarker.SetActive(visible);
        if (!visible) return;

        if (dragPreview && !selected && !requested && !digging)
        {
            feedback.ShowPreview(selectedColor);
            return;
        }

        Color color = selected || dragPreview ? selectedColor : digging ? diggingColor : requestedColor;
        feedback.Show(color, 1f - Durability / maxDurability);
    }
}
