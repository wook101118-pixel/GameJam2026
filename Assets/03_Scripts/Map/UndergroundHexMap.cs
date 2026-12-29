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
    [SerializeField]
    private GameObject[] boundaryRockPrefabs;

    [Header("Size")]
    [SerializeField, Tooltip("Distance between neighboring cells, before this object's scale")]
    private float cellSpacing = 1.42f;

    private readonly Dictionary<HexCoord, TileContent> tiles = new Dictionary<HexCoord, TileContent>();
    private Dictionary<HexCoord, SpecialRoom> rooms;
    private bool openingRoom;
    private Colony colony;

    private System.Random rockRandom;
    private Transform     container;
    private Quaternion    tileRotation;
    private Bounds        tileMeshBounds;
    private float         spacing;  // Between two opposite edges of a cell
    private float         diameter; // Between two opposite corners of a cell

    private void Awake()
    {
        if (randomizeSeed) seed = Environment.TickCount;

        rockRandom     = new System.Random(seed);
        container      = new GameObject("Generated Map").transform;
        tileRotation   = transform.rotation * Quaternion.Euler(0f, -30f, 0f);
        tileMeshBounds = tilePrefab.GetComponent<MeshFilter>().sharedMesh.bounds;
        spacing        = cellSpacing * transform.lossyScale.x;
        diameter       = 2f * spacing / Mathf.Sqrt(3f);

        Build(MapGenerator.Generate(generationData, seed, out rooms));
    }

    private void Start()
    {
        colony = Colony.Instance;
        colony.BossDefeated += RefreshRevealedTiles;
    }

    private void OnDestroy()
    {
        if (colony) colony.BossDefeated -= RefreshRevealedTiles;
    }

    private void RefreshRevealedTiles()
    {
        foreach (var (cell, tile) in tiles)
            if (tile.IsRevealed && tile.gameObject.activeSelf) RevealTile(cell, tile);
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

    // The start area is open but was never dug.
    public bool IsDug(HexCoord cell) => tiles.TryGetValue(cell, out var tile) && !tile.gameObject.activeSelf;

    public HexCoord FindFarthestOpenCell()
    {
        var farthest = new HexCoord(0, 0).Neighbor(0);
        foreach (var cell in tiles.Keys)
            if (IsDug(cell) && cell.DistanceFromCenter > farthest.DistanceFromCenter) farthest = cell;
        return farthest;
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
            if (content == CellContent.Open) RevealNeighbors(cell);
    }

    private void CreateTile(HexCoord cell, CellContent content)
    {
        GameObject rock = CreateRock(rockPrefabs, cell);
        float height    = rock.GetComponent<Renderer>().bounds.max.y - rock.transform.position.y;
        Vector3 center  = CellToWorld(cell) + Vector3.up * (height * 0.5f);

        HexTile tile = Instantiate(tilePrefab, center, tileRotation, container);
        tile.name = $"{content} {cell}";
        tile.transform.localScale = new Vector3(
            diameter / tileMeshBounds.size.x, height / tileMeshBounds.size.y, spacing / tileMeshBounds.size.z);
        // The rock is what the player sees. The tile's own mesh is only used for clicks.
        tile.GetComponent<MeshRenderer>().enabled = false;
        rock.transform.SetParent(tile.transform, true);

        var tileContent = tile.GetComponent<TileContent>();
        tileContent.Initialize(content);
        tiles.Add(cell, tileContent);
        tile.Excavated += () => OnExcavated(cell);
    }

    // Preview and excavation must resolve a shared entrance in the same order.
    private SpecialRoom EntranceTarget(HexCoord cell)
    {
        if (cell.DistanceFromCenter <= generationData.RoomExclusionRadius || rooms.ContainsKey(cell))
            return null;
        for (int i = 0; i < HexCoord.DirectionCount; i++)
        {
            if (!rooms.TryGetValue(cell.Neighbor(i), out var room)) continue;
            var anchor = tiles[room.Anchor];
            if (anchor.GetComponent<HexTile>().CanBeDug && !anchor.IsSealed) return room;
        }
        return null;
    }

    private void RevealTile(HexCoord cell, TileContent tile)
    {
        if (!tile.GetComponent<HexTile>().CanBeDug) return;
        var target = EntranceTarget(cell);
        tile.Reveal(target == null ? null : tiles[target.Anchor]);
    }

    private void OnExcavated(HexCoord cell)
    {
        if (openingRoom) return;
        if (!rooms.TryGetValue(cell, out var room)) room = EntranceTarget(cell);
        if (room == null || tiles[room.Anchor].IsSealed)
        {
            RevealNeighbors(cell);
            return;
        }

        openingRoom = true;
        try
        {
            foreach (var member in room.Cells)
            {
                var tile = tiles[member].GetComponent<HexTile>();
                if (tile.CanBeDug) tile.TakeDamage(tile.Durability);
            }
        }
        finally
        {
            openingRoom = false;
        }
        RevealNeighbors(cell);
        foreach (var member in room.Cells) RevealNeighbors(member);
    }

    private void CreateBoundary(HexCoord cell)
    {
        GameObject rock = CreateRock(boundaryRockPrefabs, cell);

        var blocker = new GameObject($"Boundary {cell}").transform;
        blocker.SetPositionAndRotation(CellToWorld(cell), tileRotation);
        blocker.SetParent(container, true);
        rock.transform.SetParent(blocker, true);

        var size = new Vector3(diameter, transform.lossyScale.y * 2f, spacing);
        HexNavBlocker.Create(blocker, new Bounds(Vector3.zero, size));
    }

    // Turning a rock by whole edges keeps it inside its hexagon and hides the repetition.
    private GameObject CreateRock(GameObject[] prefabs, HexCoord cell)
    {
        GameObject prefab = prefabs[rockRandom.Next(prefabs.Length)];
        var turn = Quaternion.Euler(0f, 60f * rockRandom.Next(HexCoord.DirectionCount), 0f);
        return Instantiate(prefab, CellToWorld(cell), turn * prefab.transform.rotation);
    }

    private void RevealNeighbors(HexCoord openCell)
    {
        for (int direction = 0; direction < HexCoord.DirectionCount; direction++)
        {
            var cell = openCell.Neighbor(direction);
            if (tiles.TryGetValue(cell, out var tile)) RevealTile(cell, tile);
        }
    }
}
