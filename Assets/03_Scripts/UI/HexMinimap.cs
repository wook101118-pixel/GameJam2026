using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Draws the world as hexagon cells, where one cell is one whole map.
// The current cell always slides to the middle. Call SetCurrentCell when the player enters another map.
public sealed class HexMinimap : MaskableGraphic
{
    private const float CornerDistance = 2f / 3f; // From a cell's middle to its corner, in cell steps
    private const float EdgeSoftness   = 1.25f;   // In screen pixels

    [Header("World")]
    [SerializeField, Tooltip("The map the player is in (x = Q, y = R). Change it during play to try the movement")]
    private Vector2Int currentCell;
    [SerializeField, Min(0), Tooltip("Rings of maps around the cell (0, 0)")]
    private int        worldRadius = 4;
    [SerializeField, Min(0), Tooltip("Rings around the cell (0, 0) that are already open at the start")]
    private int        openRadius = 1;

    [Header("View")]
    [SerializeField, Min(1), Tooltip("Rings of cells shown around the current cell")]
    private int        viewRadius = 2;
    [SerializeField, Range(-180f, 180f), Tooltip("Degrees counterclockwise, so the cells line up with the map on screen")]
    private float      angle = 15f;
    [SerializeField, Min(0f), Tooltip("Seconds the minimap takes to slide to a new cell")]
    private float      slideTime = 0.18f;
    [SerializeField, Min(0f)]
    private float      padding = 12f;
    [SerializeField, Min(0f)]
    private float      cellGap = 4f;
    [SerializeField, Min(0f)]
    private float      borderWidth = 3f;

    [Header("Colors")]
    [SerializeField]
    private Color      backgroundColor = new Color32(26, 17, 11, 235);
    [SerializeField]
    private Color      borderColor = new Color32(84, 58, 37, 255);
    [SerializeField]
    private Color      closedColor = new Color32(74, 53, 37, 255);
    [SerializeField]
    private Color      openColor = new Color32(138, 98, 62, 255);
    [SerializeField]
    private Color      currentColor = new Color32(206, 148, 76, 255);

    private readonly HashSet<HexCoord> visited = new HashSet<HexCoord>();

    private Vector2 viewCenter; // In cell units, between two cells while sliding
    private Vector2 slideVelocity;

    public HexCoord CurrentCell => new HexCoord(currentCell.x, currentCell.y);

    public void SetCurrentCell(HexCoord cell) => currentCell = new Vector2Int(cell.Q, cell.R);

    protected override void Awake()
    {
        base.Awake();
        viewCenter = currentCell;
    }

    // Graphic also runs in the editor, where the minimap only shows a still preview.
    private void Update()
    {
        if (!Application.isPlaying) return;

        if (visited.Add(CurrentCell)) SetVerticesDirty();

        Vector2 target = currentCell;
        if (viewCenter == target) return;

        viewCenter = Vector2.SmoothDamp(viewCenter, target, ref slideVelocity, slideTime, Mathf.Infinity, Time.unscaledDeltaTime);
        if ((viewCenter - target).sqrMagnitude < 0.00001f)
        {
            viewCenter    = target;
            slideVelocity = Vector2.zero;
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();

        Rect    area   = rectTransform.rect;
        Vector2 middle = area.center;
        float   radius = Mathf.Min(area.width, area.height) * 0.5f;
        float   step   = (radius - padding) / (viewRadius + CornerDistance);
        if (step <= 0f) return;

        AddHexagon(mesh, middle, radius, angle, borderColor);
        AddHexagon(mesh, middle, radius - borderWidth, angle, backgroundColor);

        Vector2  view       = Application.isPlaying ? viewCenter : currentCell;
        HexCoord nearest    = HexCoord.Round(view.x, view.y);
        float    cellRadius = Mathf.Max(0f, (step - cellGap) / Mathf.Sqrt(3f));
        var      rotation   = Quaternion.Euler(0f, 0f, angle);

        for (int distance = 0; distance <= viewRadius + 1; distance++)
        {
            foreach (var offset in HexCoord.Ring(distance))
            {
                HexCoord cell = nearest + offset;
                bool isCurrent = cell == CurrentCell;
                bool isOpen = cell.DistanceFromCenter <= openRadius || visited.Contains(cell);
                if (cell.DistanceFromCenter > worldRadius && !isCurrent && !isOpen) continue;

                float q = cell.Q - view.x;
                float r = cell.R - view.y;

                // Cells shrink as they pass the outer ring, so they never cross the border.
                float cellDistance = Mathf.Max(Mathf.Abs(q), Mathf.Abs(r), Mathf.Abs(q + r));
                float scale = Mathf.Clamp01(1f + (viewRadius - cellDistance) / CornerDistance);
                if (scale <= 0f) continue;

                Vector2 direction = rotation * new Vector3(q + r * 0.5f, r * Mathf.Sqrt(3f) * 0.5f);
                Color cellColor = isCurrent ? currentColor : isOpen ? openColor : closedColor;
                AddHexagon(mesh, middle + direction * step, cellRadius * scale, angle + 30f, cellColor);
            }
        }
    }

    // A filled hexagon with a thin transparent rim, which keeps the slanted edges smooth.
    private void AddHexagon(VertexHelper mesh, Vector2 center, float radius, float firstAngle, Color fill)
    {
        fill *= color;
        Color clear = fill;
        clear.a = 0f;

        float softness = EdgeSoftness / (canvas ? canvas.scaleFactor : 1f);
        float inner    = Mathf.Max(0f, radius - softness);
        int   first    = mesh.currentVertCount;

        mesh.AddVert(center, fill, Vector2.zero);
        for (int i = 0; i < HexCoord.DirectionCount; i++)
        {
            float radians = (firstAngle + 60f * i) * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            mesh.AddVert(center + direction * inner, fill, Vector2.zero);
            mesh.AddVert(center + direction * radius, clear, Vector2.zero);
        }

        for (int i = 0; i < HexCoord.DirectionCount; i++)
        {
            int corner = first + 1 + i * 2;
            int next   = first + 1 + (i + 1) % HexCoord.DirectionCount * 2;
            mesh.AddTriangle(first, next, corner);
            mesh.AddTriangle(corner, next, next + 1);
            mesh.AddTriangle(corner, next + 1, corner + 1);
        }
    }
}
