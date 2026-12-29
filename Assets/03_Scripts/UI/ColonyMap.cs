using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A camera-aligned plan of discovered tunnels. It only queries revealed
// neighbors, never the contents of an unexplored cell.
// Keep its pivot in the middle: everything is drawn around it.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ColonyMap : MaskableGraphic, IPointerDownHandler, IDragHandler
{
    private static readonly Color Ink = new Color32(18, 25, 29, 246);
    private static readonly Color Slate = new Color32(39, 53, 57, 250);
    private static readonly Color Text = new Color32(244, 240, 227, 255);
    private static readonly Color Gold = new Color32(244, 191, 96, 255);
    private static readonly Color Mint = new Color32(115, 221, 190, 255);
    private static readonly Color Coral = new Color32(248, 130, 103, 255);

    private UndergroundHexMap map;
    private ChamberBuilder builder;
    private Camera view;
    private CameraController cameraControl;
    private RTSController rts;
    private RaidDirector raids;
    private ColonyGoals goals;
    private float nextUpdate;
    private Vector3 right;
    private Vector3 forward;
    private float scale;
    private bool fullMap;

    public void ToggleZoom()
    {
        fullMap = !fullMap;
        SetVerticesDirty();
    }

    public void Initialize(UndergroundHexMap underground, ChamberBuilder chambers, RTSController controller)
    {
        map = underground;
        builder = chambers;
        rts = controller;
        view = Camera.main;
        cameraControl = view.GetComponent<CameraController>();
        raids = FindAnyObjectByType<RaidDirector>();
        goals = FindAnyObjectByType<ColonyGoals>();
        right = Vector3.ProjectOnPlane(view.transform.right, Vector3.up).normalized;
        forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
        color = Color.white;
        SetVerticesDirty();
    }

    private void Update()
    {
        if (!map || Time.unscaledTime < nextUpdate) return;
        nextUpdate = Time.unscaledTime + 0.12f;
        SetVerticesDirty();
    }

    private Vector3 Center => cameraControl.IsSurface ? SurfaceWorld.Center : map.transform.position;

    private Vector2 Project(Vector3 position)
    {
        Vector3 offset = position - Center;
        return new Vector2(Vector3.Dot(right, offset), Vector3.Dot(forward, offset)) * scale;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!map || !view || !builder) return;
        var rect = rectTransform.rect;
        if (cameraControl.IsSurface)
        {
            float range = fullMap ? SurfaceWorld.HalfWidth * Mathf.Sqrt(2f) : 32f;
            scale = Mathf.Min(rect.width, rect.height) / (range * 2f);
            DrawClearing(mesh, rect);
        }
        else DrawTunnels(mesh, rect);

        foreach (var pile in FoodPile.Active)
            if (Visible(pile.transform.position))
                Hex(mesh, Project(pile.transform.position), 4f, pile.Type == ResourceType.Sugar ? Gold : Coral);
        foreach (var unit in Health.Active)
        {
            if (!unit || !unit.IsAlive || !Visible(unit.transform.position)) continue;
            Color tint = unit.Team == Team.Wild ? Coral : Text;
            if (unit.TryGetComponent(out UnitController ant) && ant.Group != null) tint = ant.Group.Tint;
            Hex(mesh, Project(unit.transform.position), 2.7f, tint);
        }

        foreach (var group in builder.Groups)
            if (group.VisibleMarker is Vector3 marker && Visible(marker))
            {
                Vector2 p = Project(marker);
                Hex(mesh, p, 6f, group.Tint);
                Hex(mesh, p, 3f, Ink);
            }
        if (!cameraControl.IsSurface && raids && raids.IsWarning) Hex(mesh, Project(raids.AttackPoint), 7f, Coral);
        if (!cameraControl.IsSurface) Hex(mesh, Vector2.zero, 5f, Text);
        if (SurfaceWorld.Instance)
        {
            Vector2 entrance = cameraControl.IsSurface ? Vector2.zero : Project(SurfaceWorld.Instance.UndergroundEntrance);
            Hex(mesh, entrance, 6f, Mint);
            Hex(mesh, entrance, 3.5f, Ink);
        }
        DrawViewport(mesh, rect);
        // Mark only the objective already available through the focus button.
        if (!cameraControl.IsSurface && goals && goals.NextTarget && goals.StepsToTarget > 0)
        {
            var p = Project(goals.NextTarget.transform.position);
            float range = Mathf.Min(rect.width, rect.height) * 0.5f - 10f;
            if (range > 0f)
            {
                p = Vector2.ClampMagnitude(p, range);
                Hex(mesh, p, 9f, Gold);
                Hex(mesh, p, 6f, Ink);
                Hex(mesh, p, 3f, Gold);
            }
        }

        bool Visible(Vector3 point) => SurfaceWorld.IsAbove(point) == cameraControl.IsSurface && rect.Contains(Project(point));
    }

    private void DrawClearing(VertexHelper mesh, Rect rect)
    {
        float size = SurfaceWorld.HalfWidth * scale;
        var green = new Color32(66, 93, 60, 255);
        if (fullMap)
        {
            mesh.AddVert(Vector2.up * size * Mathf.Sqrt(2f), green, Vector2.zero);
            mesh.AddVert(Vector2.right * size * Mathf.Sqrt(2f), green, Vector2.zero);
            mesh.AddVert(Vector2.down * size * Mathf.Sqrt(2f), green, Vector2.zero);
            mesh.AddVert(Vector2.left * size * Mathf.Sqrt(2f), green, Vector2.zero);
        }
        else
        {
            mesh.AddVert(rect.min, green, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin, rect.yMax), green, Vector2.zero);
            mesh.AddVert(rect.max, green, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax, rect.yMin), green, Vector2.zero);
        }
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(0, 2, 3);
    }

    private void DrawTunnels(VertexHelper mesh, Rect rect)
    {
        int radiusInCells = 4;
        foreach (var cell in map.OpenCells)
            radiusInCells = Mathf.Max(radiusInCells, cell.DistanceFromCenter + 2);
        if (fullMap) radiusInCells = map.BoundaryDistance;
        scale = Mathf.Min(rect.width, rect.height) / (2f * map.Spacing * (radiusInCells + 0.5f));
        float radius = map.Spacing * scale / Mathf.Sqrt(3f);
        foreach (var cell in map.OpenCells)
        {
            Vector2 point = Project(map.CellToWorld(cell));
            Hex(mesh, point, radius, new Color32(110, 91, 64, 255));
        }

        for (int ring = 1; ring < Mathf.Min(map.BoundaryDistance, radiusInCells); ring++)
        foreach (var cell in HexCoord.Ring(ring))
        {
            if (!map.TryGetKnownTile(cell, out var tile)) continue;
            Vector2 point = Project(map.CellToWorld(cell));
            Color tint = tile.IsKnownDanger ? Coral : tile.HasKnownFood ? Gold : Slate;
            Hex(mesh, point, radius * 0.92f, tint);
            if (tile.GetComponent<DigSite>().IsRequested) Hex(mesh, point, radius * 0.55f, Mint);
        }

        foreach (var chamber in builder.Chambers)
        {
            var tint = chamber.TryGetComponent(out BroodChamber brood) && brood.Group != null
                ? brood.Group.Tint : Mint;
            Hex(mesh, Project(chamber.transform.position), radius * 0.68f, tint);
        }
    }

    private static void Hex(VertexHelper mesh, Vector2 center, float radius, Color color)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(center, color, Vector2.zero);
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3f;
            mesh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1 + (i + 1) % 6, start + 1 + i);
        }
    }

    private void DrawViewport(VertexHelper mesh, Rect bounds)
    {
        Ray ray = view.ViewportPointToRay(new Vector3(0.5f, 0.5f));
        if (!new Plane(Vector3.up, map.transform.position).Raycast(ray, out float distance)) return;
        Vector2 center = Project(ray.GetPoint(distance));
        float height = view.orthographicSize * scale;
        Vector2 extents = new Vector2(height * view.aspect, height / Mathf.Abs(view.transform.forward.y));
        Vector2 min = Vector2.Max(center - extents, bounds.min);
        Vector2 max = Vector2.Min(center + extents, bounds.max);
        if (min.x >= max.x || min.y >= max.y) return;
        Line(mesh, min, new Vector2(max.x, min.y));
        Line(mesh, new Vector2(min.x, max.y), max);
        Line(mesh, min, new Vector2(min.x, max.y));
        Line(mesh, new Vector2(max.x, min.y), max);
    }

    private static void Line(VertexHelper mesh, Vector2 a, Vector2 b)
    {
        int index = mesh.currentVertCount;
        Vector2 width = Vector2.Perpendicular((b - a).normalized) * 0.8f;
        var tint = new Color32(224, 240, 236, 185);
        mesh.AddVert(a + width, tint, Vector2.zero);
        mesh.AddVert(b + width, tint, Vector2.zero);
        mesh.AddVert(b - width, tint, Vector2.zero);
        mesh.AddVert(a - width, tint, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }

    public void OnPointerDown(PointerEventData data)
    {
        if (!map || !rts.isActiveAndEnabled || scale <= 0f) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, data.position,
                data.pressEventCamera, out var local)) return;
        Vector3 point = Center + (right * local.x + forward * local.y) / scale;
        if (cameraControl.IsSurface)
        {
            Vector3 offset = point - Center;
            if (Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.z)) >= SurfaceWorld.HalfWidth - 1f) return;
            if (data.button == PointerEventData.InputButton.Right || rts.IsPlacingMarker) rts.MoveSelectedUnits(point);
            else if (data.button == PointerEventData.InputButton.Left) cameraControl.FocusOn(point);
            SetVerticesDirty();
            return;
        }
        var cell = map.WorldToCell(point);
        if (cell.DistanceFromCenter >= map.BoundaryDistance) return;
        if (data.button == PointerEventData.InputButton.Right || rts.IsPlacingMarker)
        {
            if (map.IsOpen(cell)) rts.MoveSelectedUnits(map.CellToWorld(cell));
        }
        else if (data.button == PointerEventData.InputButton.Left) cameraControl.FocusOn(point);
        SetVerticesDirty();
    }

    public void OnDrag(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left && !rts.IsPlacingMarker) OnPointerDown(data);
    }
}
