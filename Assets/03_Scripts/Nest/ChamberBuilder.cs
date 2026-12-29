using System.Collections.Generic;
using UnityEngine;

// Lets the player put chambers on cells that were dug out.
[RequireComponent(typeof(RTSController))]
public class ChamberBuilder : MonoBehaviour
{
    [SerializeField]
    private ChamberData[] choices;
    [SerializeField]
    private UndergroundHexMap map;
    [SerializeField, Tooltip("Outline of the cell under the mouse")]
    private LineRenderer preview;
    [SerializeField]
    private ContentLabel markerPrefab;

    private readonly Dictionary<HexCoord, GameObject> chambers = new Dictionary<HexCoord, GameObject>();
    private readonly List<AntGroup> groups = new();
    private readonly Dictionary<AntData, AntGroup> reserves = new();
    private int groupNumber;
    private readonly Plane ground = new Plane(Vector3.up, Vector3.zero);

    private RTSController rts;
    private Camera        view;
    private ChamberData   placing;

    public IReadOnlyList<ChamberData> Choices => choices;
    public IReadOnlyList<AntGroup> Groups => groups;
    public IEnumerable<GameObject> Chambers => chambers.Values;
    internal readonly Dictionary<HexCoord, ChamberData> BuiltKinds = new();
    public ChamberData Placing => placing;
    public bool IsPlacing => placing;
    public bool FreeStarterAvailable { get; private set; } = true;
    public bool CanUseStarter(ChamberData chamber) =>
        FreeStarterAvailable && chamber && chamber.StarterEligible;
    public event System.Action<ChamberData> Built;

    private void Awake()
    {
        rts  = GetComponent<RTSController>();
        view = Camera.main;
        // Draw the same line a second time only where opaque geometry hides it.
        var occluded = Resources.Load<Material>("OccludedPlacement");
        if (occluded != null)
            preview.sharedMaterials = new[] { preview.sharedMaterial, occluded };
        preview.useWorldSpace = false;
        preview.loop = true;
        preview.positionCount = HexCoord.DirectionCount;
        preview.transform.rotation = Quaternion.identity;
        for (int i = 0; i < HexCoord.DirectionCount; i++)
            preview.SetPosition(i, HexTerrain.Corner(i, map.Spacing, map.TileRotation));
        StopPlacing();
    }

    private void OnEnable() => rts.SelectionCanceled += StopPlacing;
    private void OnDisable() => rts.SelectionCanceled -= StopPlacing;

    public void StartPlacing(ChamberData chamber)
    {
        view.GetComponent<CameraController>().SetSurface(false);
        rts.DeselectAll();
        placing = chamber;
        Colony.Instance.Announce(CanUseStarter(chamber)
            ? $"{chamber.DisplayName} · 여왕 주변에 1회 무료 건설"
            : $"{chamber.DisplayName} · 빈칸을 클릭하세요");
    }

    public void StopPlacing()
    {
        placing = null;
        preview.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!IsPlacing) return;

        bool hasCell = TryGetCell(rts.Input.ScreenPoint, out var cell);
        preview.gameObject.SetActive(hasCell);
        if (!hasCell) return;

        bool open = map.IsOpen(cell);
        float height = open ? 0.2f : map.WallHeight;
        preview.transform.position = map.CellToWorld(cell) + Vector3.up * height;
        preview.startColor = preview.endColor = CanBuildOn(cell) ? Color.green : Color.red;
    }

    public void PlaceAt(Vector2 screenPoint)
    {
        if (!placing || !TryGetCell(screenPoint, out var cell)) return;

        bool free = cell.DistanceFromCenter == 1 && CanUseStarter(placing);
        if (!CanBuildOn(cell))
            Colony.Instance.Announce("건설 가능한 빈칸을 선택하세요");
        else if (!free && !ResourceManager.Instance.UseResource(ResourceType.ExcavatedSoil, placing.SoilCost))
            Colony.Instance.Announce("굴착토가 부족합니다");
        else
        {
            Build(placing, cell);
            // Hold Shift to build several.
            if (!rts.Input.ShiftPressed) StopPlacing();
        }
    }

    public bool CanBuildOn(HexCoord cell) =>
        (map.IsDug(cell) || (cell.DistanceFromCenter == 1 && map.IsOpen(cell) &&
            placing && placing.Prefab.TryGetComponent<BroodChamber>(out _))) &&
        !chambers.ContainsKey(cell) && !Colony.Instance.HasSymbiontIn(map, cell);

    public void Build(ChamberData chamber, HexCoord cell)
    {
        GameObject built = Instantiate(chamber.Prefab, map.CellToWorld(cell), map.TileRotation * chamber.Prefab.transform.rotation);
        if (map.TryGetComponent<UndergroundLighting>(out var lighting)) lighting.SetChamberFloor(cell, built.transform);
        chambers.Add(cell, built);
        BuiltKinds.Add(cell, chamber);
        if (built.TryGetComponent(out BroodBed bed)) bed.Place(cell, map.Spacing, chambers);
        if (cell.DistanceFromCenter == 1 && CanUseStarter(chamber)) FreeStarterAvailable = false;

        if (built.TryGetComponent(out BroodChamber brood) && brood.Kind.UnitPrefab is SoldierController)
            JoinNeighbors(brood, cell);
        Built?.Invoke(chamber);
    }

    // Connected chambers of one kind form one group. Leave a gap to keep two groups apart.
    private void JoinNeighbors(BroodChamber brood, HexCoord cell)
    {
        for (int direction = 0; direction < HexCoord.DirectionCount; direction++)
        {
            if (!chambers.TryGetValue(cell.Neighbor(direction), out var other)) continue;
            if (!other.TryGetComponent(out BroodChamber neighbor) || neighbor.Kind != brood.Kind) continue;

            if (brood.Group == null) brood.Group = neighbor.Group;
            else if (brood.Group != neighbor.Group) Merge(neighbor.Group, brood.Group);
        }

        if (brood.Group == null) brood.Group = CreateGroup(brood.Kind);
        brood.Group.AddChamber(brood);
    }

    private AntGroup CreateGroup(AntData kind)
    {
        int number = ++groupNumber;
        Color tint = Color.HSVToRGB(Mathf.Repeat(0.46f + (number - 1) * 0.382f, 1f), 0.52f, 1f);
        var group = new AntGroup(Instantiate(markerPrefab), map.GetComponent<UndergroundLighting>(), tint, kind, number);
        groups.Add(group);
        return group;
    }

    // Emergency hatchlings and recruited allies do not have a brood chamber.
    public void JoinReserve(SoldierController unit)
    {
        if (!reserves.TryGetValue(unit.Kind, out var group))
            reserves.Add(unit.Kind, group = CreateGroup(unit.Kind));
        group.Add(unit);
    }

    private void Merge(AntGroup from, AntGroup into)
    {
        from.MergeInto(into);
        groups.Remove(from);
        foreach (var chamber in chambers.Values)
            if (chamber.TryGetComponent(out BroodChamber brood) && brood.Group == from) brood.Group = into;
    }

    private bool TryGetCell(Vector2 screenPoint, out HexCoord cell)
    {
        cell = default;
        Ray ray = view.ScreenPointToRay(screenPoint);
        if (!ground.Raycast(ray, out float distance)) return false;

        cell = map.WorldToCell(ray.GetPoint(distance));
        return true;
    }
}
