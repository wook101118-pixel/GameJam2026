using UnityEngine;

// Tests whether the top of a tile is inside an area of the screen.
// The area becomes a box of six planes in the world, and the tile's top
// hexagon is cut by each plane. If anything is left, they overlap.
public class HexScreenOverlap
{
    private readonly Plane[]   planes  = new Plane[6];
    private readonly Vector3[] corners = new Vector3[12];
    private readonly Vector3[] clipped = new Vector3[12];
    private readonly int       layer   = LayerMask.NameToLayer("Hexagon");

    public void SetArea(Camera camera, ScreenQuad area)
    {
        Ray a = camera.ScreenPointToRay(area.A);
        Ray b = camera.ScreenPointToRay(area.B);
        Ray c = camera.ScreenPointToRay(area.C);
        Ray d = camera.ScreenPointToRay(area.D);
        planes[0] = SidePlane(a, b);
        planes[1] = SidePlane(b, c);
        planes[2] = SidePlane(c, d);
        planes[3] = SidePlane(d, a);

        Vector3 position = camera.transform.position;
        Vector3 forward  = camera.transform.forward;
        planes[4] = new Plane(forward, position + forward * camera.nearClipPlane);
        planes[5] = new Plane(-forward, position + forward * camera.farClipPlane);
    }

    public bool Contains(HexTile tile)
    {
        if (!tile || !tile.isActiveAndEnabled || tile.gameObject.layer != layer)   return false;
        if (!tile.TryGetComponent(out MeshFilter filter) || !filter.sharedMesh) return false;

        SetTopCorners(tile.transform, filter.sharedMesh.bounds);

        int count        = 6;
        Vector3[] input  = corners;
        Vector3[] output = clipped;
        foreach (Plane plane in planes)
        {
            count = ClipPolygon(input, count, output, plane);
            if (count == 0) return false;
            (input, output) = (output, input);
        }
        return true;
    }

    private static Plane SidePlane(Ray from, Ray to) =>
        new Plane(Vector3.Cross(from.direction, to.origin - from.origin), from.origin);

    private void SetTopCorners(Transform tile, Bounds bounds)
    {
        Vector3 center = bounds.center + Vector3.up * bounds.extents.y;
        Vector3 x      = Vector3.right * bounds.extents.x;
        Vector3 z      = Vector3.forward * bounds.extents.z;

        corners[0] = tile.TransformPoint(center + x);
        corners[1] = tile.TransformPoint(center + x * 0.5f + z);
        corners[2] = tile.TransformPoint(center - x * 0.5f + z);
        corners[3] = tile.TransformPoint(center - x);
        corners[4] = tile.TransformPoint(center - x * 0.5f - z);
        corners[5] = tile.TransformPoint(center + x * 0.5f - z);
    }

    // Keeps the part of the polygon in front of the plane and returns its corner count.
    private static int ClipPolygon(Vector3[] input, int count, Vector3[] output, Plane plane)
    {
        int written            = 0;
        Vector3 previous       = input[count - 1];
        float previousDistance = plane.GetDistanceToPoint(previous);

        for (int i = 0; i < count; i++)
        {
            Vector3 current = input[i];
            float distance  = plane.GetDistanceToPoint(current);

            bool crossesPlane = (previousDistance < 0f && distance > 0f) || (previousDistance > 0f && distance < 0f);
            if (crossesPlane)
            {
                float t = previousDistance / (previousDistance - distance);
                output[written++] = Vector3.LerpUnclamped(previous, current, t);
            }
            if (distance >= 0f) output[written++] = current;

            previous         = current;
            previousDistance = distance;
        }
        return written;
    }
}
