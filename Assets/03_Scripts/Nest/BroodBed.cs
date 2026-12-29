using System.Collections.Generic;
using UnityEngine;

// A seven-cell bed replaces only the floor meshes. Eggs and chambers stay independent.
public sealed class BroodBed : MonoBehaviour
{
    [SerializeField] private MeshFilter floor;
    [SerializeField] private Mesh variantA, variantB, sevenHex;
    private bool joined;

    public void Place(HexCoord cell, float spacing, IReadOnlyDictionary<HexCoord, GameObject> rooms)
    {
        Show(((cell.Q + cell.R) & 1) == 0 ? variantA : variantB, spacing, false);
        // The last cell built can be the center or any member of the ring.
        if (TryJoin(cell, spacing, rooms)) return;
        for (int i = 0; i < HexCoord.DirectionCount; i++)
            if (TryJoin(cell.Neighbor(i), spacing, rooms)) return;
    }

    private bool TryJoin(HexCoord center, float spacing, IReadOnlyDictionary<HexCoord, GameObject> rooms)
    {
        bool Available(HexCoord cell) =>
            rooms.TryGetValue(cell, out var room) && room.TryGetComponent(out BroodBed bed) &&
            !bed.joined && bed.sevenHex == sevenHex;

        if (!sevenHex || !Available(center)) return false;
        for (int i = 0; i < HexCoord.DirectionCount; i++)
            if (!Available(center.Neighbor(i))) return false;

        var middle = rooms[center].GetComponent<BroodBed>();
        middle.joined = true;
        middle.Show(sevenHex, spacing, true);
        for (int i = 0; i < HexCoord.DirectionCount; i++)
        {
            var neighbor = rooms[center.Neighbor(i)].GetComponent<BroodBed>();
            neighbor.joined = true;
            neighbor.floor.gameObject.SetActive(false);
        }
        return true;
    }

    private void Show(Mesh mesh, float spacing, bool patch)
    {
        floor.sharedMesh = mesh;
        // Chamber roots have a -30 degree offset. Bed meshes use the map's own axes.
        float scale = spacing * (patch ? 0.64f : 0.55f);
        floor.transform.localRotation = Quaternion.Euler(0f, 30f, 0f);
        floor.transform.localScale = new Vector3(scale, 1.5f, scale);
    }
}
