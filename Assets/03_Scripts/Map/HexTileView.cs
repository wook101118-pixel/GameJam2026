using UnityEngine;

// What the player sees on a tile: selection, dig request and progress.
[RequireComponent(typeof(HexTile), typeof(DigSite))]
public class HexTileView : MonoBehaviour
{
    [SerializeField]
    private GameObject hexagonMarker;

    [Header("Tile Feedback")]
    [SerializeField] private Color selectedColor  = new Color32(40, 235, 85, 185);
    [SerializeField] private Color requestedColor = new Color32(255, 220, 20, 200);
    [SerializeField] private Color diggingColor   = new Color32(255, 113, 12, 215);

    private HexTile tile;
    private DigSite site;
    private HexagonFeedback feedback;
    private AntTaskManager taskManager;

    private bool selected;
    private bool dragPreview;

    private void Awake()
    {
        tile = GetComponent<HexTile>();
        site = GetComponent<DigSite>();

        feedback = hexagonMarker.AddComponent<HexagonFeedback>();
        feedback.Initialize(GetComponent<MeshFilter>().sharedMesh.bounds, site, ReachableEdgeMask);
        hexagonMarker.SetActive(false);

        tile.Damaged      += ShowProgress;
        tile.Excavated    += Deselect;
        site.StateChanged += Refresh;
    }

    // The map scales the tile after Awake. The marker uses the same top as the drag test.
    private void Start() => feedback.PlaceInFront();

    public void Select()
    {
        selected = true;
        Refresh();
    }

    public void Deselect()
    {
        selected = false;
        Refresh();
    }

    public void SetDragPreview(bool visible)
    {
        if (dragPreview == visible) return;
        dragPreview = visible;
        Refresh();
    }

    private int ReachableEdgeMask()
    {
        if (!taskManager) taskManager = FindAnyObjectByType<AntTaskManager>();
        return taskManager.ReachableEdgeMask(site);
    }

    private void ShowProgress()
    {
        if (hexagonMarker.activeSelf) feedback.SetProgress(tile.DugRatio);
    }

    private void Refresh()
    {
        bool hasState = selected || site.IsRequested || site.IsDigging;
        bool visible = tile.Durability > 0f && (hasState || dragPreview);
        hexagonMarker.SetActive(visible);
        if (!visible) return;

        if (!hasState)
        {
            feedback.ShowPreview(selectedColor);
            return;
        }

        bool highlighted = selected || dragPreview;
        Color color = site.IsDigging ? diggingColor : site.IsRequested ? requestedColor : selectedColor;
        feedback.Show(color, tile.DugRatio, highlighted ? selectedColor : Color.clear);
    }
}
