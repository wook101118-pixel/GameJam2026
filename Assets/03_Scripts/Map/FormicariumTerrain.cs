using System.Collections.Generic;
using UnityEngine;

// Reuse the FBX meshes without importing the test scene's layout or gameplay.
internal sealed class FormicariumTerrain
{
    private readonly List<MeshFilter> walls = new();
    private readonly List<MeshFilter> borders = new();
    private readonly Dictionary<string, MeshFilter> floors = new();
    public Material[] WallMaterials { get; }
    private readonly Material[] blackMaterials;
    private readonly System.Random random;

    public FormicariumTerrain(GameObject model, int seed)
    {
        random = new System.Random(seed ^ 0x54f1);
        foreach (var part in model.GetComponentsInChildren<MeshFilter>(true))
        {
            if (part.name.StartsWith("Wall_")) walls.Add(part);
            else if (part.name.StartsWith("Border_")) borders.Add(part);
            else if (part.name.StartsWith("Floor_")) floors[part.name] = part;
        }
        // Both FBX variants mix Outcrop and Sediment. Reserve black for permanent walls.
        var materials = walls[0].GetComponent<Renderer>().sharedMaterials;
        WallMaterials = new[] { materials[1], materials[1] };
        blackMaterials = new[] { materials[0], materials[0] };
    }

    public bool ApplyFloor(MeshRenderer floor)
    {
        if (!floors.TryGetValue(floor.name, out var part)) return false;
        floor.GetComponent<MeshFilter>().sharedMesh = part.sharedMesh;
        floor.sharedMaterials = part.GetComponent<Renderer>().sharedMaterials;
        floor.transform.localScale *= 1.08f;
        return true;
    }

    public HashSet<HexCoord> ChooseBedrock(Dictionary<HexCoord, CellContent> map,
        Dictionary<HexCoord, SpecialRoom> rooms, MapGenerationData data, int count)
    {
        var result = new HashSet<HexCoord>();
        if (borders.Count == 0 || count <= 0) return result;
        var candidates = new List<HexCoord>();
        foreach (var (cell, content) in map)
        {
            if (content != CellContent.Soil || rooms.ContainsKey(cell)) continue;
            if (cell.DistanceFromCenter <= data.RoomExclusionRadius ||
                cell.DistanceFromCenter >= data.BoundaryDistance - 1) continue;
            // All reserved paths follow one of the six rays from the queen.
            if (cell.Q == 0 || cell.R == 0 || cell.Q + cell.R == 0) continue;
            candidates.Add(cell);
        }

        // Keep a complete ring of traversable cells around each obstacle.
        for (int i = candidates.Count - 1; i >= 0 && result.Count < count; i--)
        {
            int index = random.Next(i + 1);
            var cell = candidates[index];
            candidates[index] = candidates[i];
            bool isolated = true;
            for (int d = 0; d < HexCoord.DirectionCount; d++)
                if (result.Contains(cell.Neighbor(d))) { isolated = false; break; }
            if (isolated) result.Add(cell);
        }
        return result;
    }

    public Renderer AddRock(Transform parent, Vector3 scale, bool bedrock)
    {
        var parts = bedrock ? borders : walls;
        if (parts.Count == 0) return null;
        var part = parts[random.Next(parts.Count)];
        var stone = new GameObject(part.name, typeof(MeshFilter), typeof(MeshRenderer));
        stone.GetComponent<MeshFilter>().sharedMesh = part.sharedMesh;
        var renderer = stone.GetComponent<MeshRenderer>();
        renderer.sharedMaterials = bedrock ? blackMaterials : WallMaterials;
        var turn = Quaternion.Euler(0f, 30f + random.Next(6) * 60f, 0f);
        stone.transform.SetPositionAndRotation(parent.position, turn * part.transform.rotation);
        // FBX local Z is vertical. Lift the sculpted top just above the continuous roof.
        stone.transform.localScale = new Vector3(scale.x, scale.z, scale.y * 1.08f);
        stone.transform.SetParent(parent, true);
        return renderer;
    }
}
