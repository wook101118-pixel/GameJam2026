using UnityEngine;
using UnityEngine.AI;

public static class HexNavBlocker
{
    // Three rotated boxes cover one hexagon and keep ants from walking through it.
    public static void Create(Transform parent, Bounds bounds)
    {
        Vector3 size = bounds.size;
        size.x *= 0.5f;
        for (int i = 0; i < 3; i++)
        {
            var blocker = new GameObject("Tunnel Blocker");
            blocker.transform.SetParent(parent, false);
            blocker.transform.localPosition = bounds.center;
            blocker.transform.localRotation = Quaternion.Euler(0f, i * 60f, 0f);
            var obstacle = blocker.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = size;
            obstacle.carveOnlyStationary = false;
            obstacle.carving = true;
        }
    }
}
