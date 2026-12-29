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
    private readonly Plane ground = new Plane(Vector3.up, Vector3.zero);

    private RTSController rts;
    private Camera        view;
    private ChamberData   placing;

    public IReadOnlyList<ChamberData> Choices => choices;
    public bool IsPlacing => placing;
    public event System.Action<ChamberData> Built;

    private void Awake()
    {
        rts  = GetComponent<RTSController>();
        view = Camera.main;
        StopPlacing();
    }

    private void OnEnable() => rts.SelectionCanceled += StopPlacing;
    private void OnDisable() => rts.SelectionCanceled -= StopPlacing;

    public void StartPlacing(ChamberData chamber)
    {
        placing = chamber;
        Colony.Instance.Announce($"{chamber.DisplayName}: 파낸 칸을 클릭하세요");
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

        preview.transform.position = map.CellToWorld(cell) + Vector3.up * 0.2f;
        preview.startColor = preview.endColor = CanBuildOn(cell) ? Color.green : Color.red;
    }

    public void PlaceAt(Vector2 screenPoint)
    {
        if (!TryGetCell(screenPoint, out var cell)) return;

        if (!CanBuildOn(cell))
            Colony.Instance.Announce("파낸 빈칸에만 지을 수 있습니다");
        else if (!ResourceManager.Instance.UseResource(ResourceType.ExcavatedSoil, placing.SoilCost))
            Colony.Instance.Announce("굴착토가 부족합니다");
        else
        {
            Build(placing, cell);
            // Hold Shift to build several.
            if (!rts.Input.ShiftPressed) StopPlacing();
        }
    }

    public bool CanBuildOn(HexCoord cell) =>
        map.IsDug(cell) && !chambers.ContainsKey(cell) && !Colony.Instance.HasSymbiontIn(map, cell);

    public void Build(ChamberData chamber, HexCoord cell)
    {
        GameObject built = Instantiate(chamber.Prefab, map.CellToWorld(cell), chamber.Prefab.transform.rotation);
        chambers.Add(cell, built);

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

        if (brood.Group == null) brood.Group = new AntGroup(Instantiate(markerPrefab));
    }

    private void Merge(AntGroup from, AntGroup into)
    {
        from.MergeInto(into);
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
