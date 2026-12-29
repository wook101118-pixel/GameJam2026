using System;
using System.Collections.Generic;
using UnityEngine;

// Builds the map that MapGenerator decided, and shows what lies next to the open tunnels.
// It runs early so the walls exist before RTSController.Awake spawns ants around them.
[DefaultExecutionOrder(-100)]
public class UndergroundHexMap : MonoBehaviour
{
    [Header("Generation")]
    [SerializeField]
    private MapGenerationData generationData;
    [SerializeField, Tooltip("Use a new seed on every play")]
    private bool randomizeSeed = true;
    [SerializeField, Tooltip("The same seed always builds the same map")]
    private int seed;

    [Header("Prefabs")]
    [SerializeField]
    private HexTile tilePrefab;
    [SerializeField, Tooltip("One is picked at random for each tile")]
    private GameObject[] rockPrefabs;
    [SerializeField, Range(0f, 1f), Tooltip("Chance to add a sculpted HD rock to an interior wall")]
    private float sculptedRockChance;
    [SerializeField]
    private GameObject[] boundaryRockPrefabs;

    [Header("Size")]
    [SerializeField, Tooltip("Distance between neighboring cells, before this object's scale")]
    private float cellSpacing = 1.42f;
    [SerializeField, Min(0f), Tooltip("Rock fills this distance from the center, so the camera never sees past the map")]
    private float rockRadius = 230f;

    private readonly Dictionary<HexCoord, TileContent> tiles = new Dictionary<HexCoord, TileContent>();
    private Dictionary<HexCoord, SpecialRoom> rooms; // Every cell of a room leads to the same room.
    private bool isOpeningRoom;
    private Colony colony;
    private readonly HashSet<HexCoord> openCells = new HashSet<HexCoord>();
    private readonly Dictionary<HexCoord, (Mesh mesh, int mask)> walls = new();

    private System.Random rockRandom;
    private HexTerrain terrain;
    private Material[] wallMaterials;
    private UndergroundLighting lighting;
    private Transform     container;
    private Quaternion    tileRotation;
    private Bounds        tileMeshBounds;
    private float         spacing;  // Between two opposite edges of a cell
    private float         diameter; // Between two opposite corners of a cell

    // Counts the start area too.
    public int OpenCellCount => openCells.Count;
    public IReadOnlyCollection<HexCoord> OpenCells => openCells;
    public int BoundaryDistance => generationData.BoundaryDistance;
    public bool TryGetKnownTile(HexCoord cell, out TileContent tile) =>
        tiles.TryGetValue(cell, out tile) && tile.IsRevealed && tile.isActiveAndEnabled;
    public float Spacing => spacing;
    public Quaternion TileRotation => tileRotation;
    public float WallHeight => transform.lossyScale.y;

    public event Action CellOpened;
    public event Action<HexCoord> CellOpenedAt;

    private void Awake()
    {
        if (Time.timeScale == 0f) Time.timeScale = 1f;
        if (randomizeSeed) seed = Environment.TickCount;

        rockRandom     = new System.Random(seed);
        container      = new GameObject("Generated Map").transform;
        tileRotation   = transform.rotation * Quaternion.Euler(0f, -30f, 0f);
        tileMeshBounds = tilePrefab.GetComponent<MeshFilter>().sharedMesh.bounds;
        spacing        = cellSpacing * transform.lossyScale.x;
        diameter       = 2f * spacing / Mathf.Sqrt(3f);

        lighting = GetComponent<UndergroundLighting>();
        gameObject.AddComponent<ColonyAudio>();
        if (lighting)
        {
            terrain = new HexTerrain(spacing, WallHeight, tileRotation, seed);
            var source = rockPrefabs[0].GetComponent<Renderer>().sharedMaterials;
            wallMaterials = new[] { source[1], source[0] };
            lighting.Initialize(this, terrain.CreateFloor());
        }
        Build(MapGenerator.Generate(generationData, seed, out rooms));
    }

    private void Start()
    {
        colony = Colony.Instance;
        colony.BossDefeated += RefreshRevealedTiles;
    }

    // A defeated boss unlocks rooms, and their entrances have to show it.
    private void RefreshRevealedTiles()
    {
        foreach (var (cell, tile) in tiles)
            if (tile.IsRevealed) RevealTile(cell, tile);
    }

    public Vector3 CellToWorld(HexCoord cell)
    {
        var local = new Vector3(cell.Q + cell.R * 0.5f, 0f, cell.R * Mathf.Sqrt(3f) * 0.5f);
        return transform.position + transform.rotation * local * spacing;
    }

    public HexCoord WorldToCell(Vector3 position)
    {
        Vector3 local = Quaternion.Inverse(transform.rotation) * (position - transform.position) / spacing;
        float r = local.z / (Mathf.Sqrt(3f) * 0.5f);
        return HexCoord.Round(local.x - r * 0.5f, r);
    }

    public bool IsOpen(HexCoord cell) => openCells.Contains(cell);

    // The start area is open but was never dug.
    public bool IsDug(HexCoord cell) => openCells.Contains(cell) && tiles.ContainsKey(cell);

    public HexCoord FindFarthestOpenCell()
    {
        var farthest = new HexCoord(0, 0).Neighbor(0);
        foreach (var cell in openCells)
            if (cell.DistanceFromCenter > farthest.DistanceFromCenter) farthest = cell;
        return farthest;
    }

    // Null when the map has none.
    public TileContent FindTile(CellContent content)
    {
        foreach (var tile in tiles.Values)
            if (tile.Content == content) return tile;
        return null;
    }

    // How many tiles have to be dug to open this cell. A room also opens from its entrances.
    public int CountStepsTo(HexCoord cell)
    {
        int steps = int.MaxValue;
        foreach (var goal in CellsThatOpen(cell))
            foreach (var open in openCells) steps = Mathf.Min(steps, open.DistanceTo(goal));
        return steps;
    }

    private IEnumerable<HexCoord> CellsThatOpen(HexCoord cell)
    {
        yield return cell;
        if (IsOpen(cell) || !rooms.TryGetValue(cell, out var room)) yield break;

        foreach (var member in room.Cells)
        {
            yield return member;
            for (int direction = 0; direction < HexCoord.DirectionCount; direction++)
            {
                var neighbor = member.Neighbor(direction);
                if (!IsOpen(neighbor) && tiles.ContainsKey(neighbor) && FindRoomOpenedBy(neighbor) == room) yield return neighbor;
            }
        }
    }

    // Also shows tiles that no tunnel touches yet.
    public void RevealAround(Vector3 position, int radius)
    {
        float distance = radius * spacing + 0.1f;
        foreach (var (cell, tile) in tiles)
        {
            Vector3 offset = CellToWorld(cell) - position;
            offset.y = 0f;
            if (offset.magnitude <= distance) RevealTile(cell, tile);
        }
    }

    private void Build(Dictionary<HexCoord, CellContent> map)
    {
        foreach (var (cell, content) in map)
        {
            if (content == CellContent.Open)          continue;
            if (content == CellContent.Boundary)      CreateBoundary(cell);
            else                                      CreateTile(cell, content);
        }

        foreach (var (cell, room) in rooms)
            if (cell != room.Anchor) tiles[cell].SetRoomAnchor(tiles[room.Anchor]);

        foreach (var (cell, content) in map)
            if (content == CellContent.Open) OpenCell(cell);

        FillOutside();
    }

    // Only for the look. The boundary already keeps everyone inside.
    private void FillOutside()
    {
        var outside = new List<Vector3>();
        int lastRing = Mathf.CeilToInt(rockRadius / (spacing * Mathf.Sqrt(3f) * 0.5f));
        for (int distance = generationData.BoundaryDistance + 1; distance <= lastRing; distance++)
            foreach (var cell in HexCoord.Ring(distance))
            {
                Vector3 center = CellToWorld(cell);
                if (Vector3.Distance(center, transform.position) > rockRadius) continue;
                if (terrain != null) outside.Add(center);
                else CreateRock(boundaryRockPrefabs, cell).transform.SetParent(container, true);
            }
        if (outside.Count == 0) return;
        var background = new GameObject("Outer rock", typeof(MeshFilter), typeof(MeshRenderer));
        background.transform.SetParent(container, false);
        background.GetComponent<MeshFilter>().sharedMesh = terrain.CreateBackground(outside);
        var renderer = background.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = wallMaterials[0];
        lighting.SetSurface(renderer, false);
    }

    private void CreateTile(HexCoord cell, CellContent content)
    {
        GameObject rock = terrain == null ? CreateRock(rockPrefabs, cell) : null;
        float height    = rock ? rock.GetComponent<Renderer>().bounds.max.y - rock.transform.position.y : WallHeight;
        Vector3 center  = CellToWorld(cell) + Vector3.up * (height * 0.5f);

        HexTile tile = Instantiate(tilePrefab, center, tileRotation, container);
        tile.name = $"{content} {cell}";
        tile.transform.localScale = new Vector3(
            diameter / tileMeshBounds.size.x, height / tileMeshBounds.size.y, spacing / tileMeshBounds.size.z);
        // The rock is what the player sees. The tile's own mesh is only used for clicks.
        tile.GetComponent<MeshRenderer>().enabled = false;
        if (rock) rock.transform.SetParent(tile.transform, true);
        else rock = CreateWall(cell, tile.transform);

        var tileContent = tile.GetComponent<TileContent>();
        tileContent.Initialize(content);
        tiles.Add(cell, tileContent);
        if (lighting)
        {
            Renderer detail = null;
            if (sculptedRockChance > 0 && rockRandom.NextDouble() < sculptedRockChance)
            {
                // The continuous mesh seals gaps between the irregular FBX silhouettes.
                var stone = CreateRock(rockPrefabs, cell);
                stone.transform.SetParent(rock.transform, true);
                detail = stone.GetComponent<Renderer>();
            }
            lighting.Watch(cell, tileContent, rock.GetComponent<Renderer>(), detail);
        }
        tile.Excavated += () => OnExcavated(cell);
    }

    // The room that opens as a whole when this cell is dug. Null when there is none or it is sealed.
    private SpecialRoom FindRoomOpenedBy(HexCoord cell)
    {
        if (rooms.TryGetValue(cell, out var own)) return CanOpen(own) ? own : null;
        if (cell.DistanceFromCenter <= generationData.RoomExclusionRadius) return null;

        for (int direction = 0; direction < HexCoord.DirectionCount; direction++)
            if (rooms.TryGetValue(cell.Neighbor(direction), out var room) && CanOpen(room)) return room;
        return null;
    }

    private bool CanOpen(SpecialRoom room)
    {
        var anchor = tiles[room.Anchor];
        return !IsOpen(room.Anchor) && anchor.isActiveAndEnabled && !anchor.IsLocked;
    }

    private void RevealTile(HexCoord cell, TileContent tile)
    {
        // Tiles of the room itself already know their anchor.
        var room = rooms.ContainsKey(cell) ? null : FindRoomOpenedBy(cell);
        tile.Reveal(room == null ? null : tiles[room.Anchor]);
    }

    private void OnExcavated(HexCoord cell)
    {
        if (isOpeningRoom) return;

        var room = FindRoomOpenedBy(cell);
        if (room == null)
        {
            OpenCell(cell);
            return;
        }

        isOpeningRoom = true;
        foreach (var member in room.Cells)
        {
            var tile = tiles[member].GetComponent<HexTile>();
            tile.TakeDamage(tile.Durability);
        }
        isOpeningRoom = false;

        OpenCell(cell);
        foreach (var member in room.Cells) OpenCell(member);
    }

    private void CreateBoundary(HexCoord cell)
    {
        var blocker = new GameObject($"Boundary {cell}").transform;
        blocker.SetPositionAndRotation(CellToWorld(cell), tileRotation);
        blocker.SetParent(container, true);
        if (terrain == null) CreateRock(boundaryRockPrefabs, cell).transform.SetParent(blocker, true);
        else lighting.SetSurface(CreateWall(cell, blocker).GetComponent<Renderer>(), false);

        var size = new Vector3(diameter, WallHeight * 2f, spacing);
        HexNavBlocker.Create(blocker, new Bounds(Vector3.zero, size));
    }

    private GameObject CreateWall(HexCoord cell, Transform parent)
    {
        var wall = new GameObject("Rock", typeof(MeshFilter), typeof(MeshRenderer));
        wall.transform.position = CellToWorld(cell);
        wall.transform.SetParent(parent, true);
        var mesh = terrain.CreateWall(wall.transform.position);
        walls.Add(cell, (mesh, 0));
        wall.GetComponent<MeshFilter>().sharedMesh = mesh;
        wall.GetComponent<MeshRenderer>().sharedMaterials = wallMaterials;
        return wall;
    }

    private void OnDestroy()
    {
        if (colony) colony.BossDefeated -= RefreshRevealedTiles;
        terrain?.Dispose();
    }

    // Turning a rock by whole edges keeps it inside its hexagon and hides the repetition.
    private GameObject CreateRock(GameObject[] prefabs, HexCoord cell)
    {
        GameObject prefab = prefabs[rockRandom.Next(prefabs.Length)];
        var turn = Quaternion.Euler(0f, 60f * rockRandom.Next(HexCoord.DirectionCount), 0f);
        return Instantiate(prefab, CellToWorld(cell), turn * prefab.transform.rotation);
    }

    private void OpenCell(HexCoord cell)
    {
        if (!openCells.Add(cell)) return;
        CellOpenedAt?.Invoke(cell);
        for (int direction = 0; direction < HexCoord.DirectionCount; direction++)
        {
            var neighbor = cell.Neighbor(direction);
            if (tiles.TryGetValue(neighbor, out var tile)) RevealTile(neighbor, tile);
            if (!walls.TryGetValue(neighbor, out var wall) || IsOpen(neighbor)) continue;
            wall.mask |= 1 << ((direction + 3) % HexCoord.DirectionCount);
            walls[neighbor] = wall;
            terrain.SetExposedFaces(wall.mesh, wall.mask);
        }
        CellOpened?.Invoke();
    }
}
