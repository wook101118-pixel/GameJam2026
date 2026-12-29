using System;
using System.Collections.Generic;
using UnityEngine;

// A small top-down picture of the tunnels for the soil shader. The shader reads it to round the
// walls, darken the floor next to them and hide the rock that nobody has discovered.
public sealed class TunnelMap : IDisposable
{
    private const int Resolution = 512;
    private const int KernelSize = 129;
    private const float KernelRadius = 1.8f; // In cells

    private static readonly int Map = Shader.PropertyToID("_TunnelMap");
    private static readonly int Area = Shader.PropertyToID("_TunnelMapArea");

    private readonly UndergroundHexMap map;
    private readonly HashSet<HexCoord> open = new();
    private readonly HashSet<HexCoord> seen = new();
    private readonly float[] values = new float[Resolution * Resolution * 2];
    private readonly ushort[] pixels = new ushort[Resolution * Resolution * 2];
    private readonly float[] openKernel = CreateKernel(0.24f);
    private readonly float[] seenKernel = CreateKernel(0.34f);
    private readonly Texture2D texture;
    private readonly Vector2 corner;
    private readonly float size;
    private bool changed = true;

    public TunnelMap(UndergroundHexMap owner)
    {
        map = owner;
        size = (map.BoundaryDistance + 3) * map.Spacing * 2f;
        corner = new Vector2(map.transform.position.x, map.transform.position.z) - Vector2.one * (size * 0.5f);
        texture = new Texture2D(Resolution, Resolution, TextureFormat.RGHalf, false, true)
        {
            name = "Tunnel map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
        Shader.SetGlobalTexture(Map, texture);
        Shader.SetGlobalVector(Area, new Vector4(corner.x, corner.y, 1f / size, 0f));
    }

    // The walls around a tunnel can be seen from it.
    public void Open(HexCoord cell)
    {
        if (open.Add(cell)) Add(cell, openKernel, 0);
        See(cell);
        for (int i = 0; i < HexCoord.DirectionCount; i++) See(cell.Neighbor(i));
    }

    public void See(HexCoord cell)
    {
        if (seen.Add(cell)) Add(cell, seenKernel, 1);
    }

    // Many cells can open in one frame, so the upload happens once.
    public void Upload()
    {
        if (!changed) return;
        changed = false;
        texture.SetPixelData(pixels, 0);
        texture.Apply(false);
    }

    private void Add(HexCoord cell, float[] kernel, int channel)
    {
        changed = true;
        Vector3 world = map.CellToWorld(cell);
        var center = (new Vector2(world.x, world.z) - corner) * (Resolution / size);
        float reach = KernelRadius * map.Spacing * Resolution / size;
        Quaternion toCell = Quaternion.Inverse(map.TileRotation);
        float toKernel = size / Resolution / map.Spacing;
        int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - reach)), maxX = Mathf.Min(Resolution - 1, Mathf.CeilToInt(center.x + reach));
        int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - reach)), maxY = Mathf.Min(Resolution - 1, Mathf.CeilToInt(center.y + reach));
        for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                Vector3 local = toCell * new Vector3(x + 0.5f - center.x, 0f, y + 0.5f - center.y) * toKernel;
                int index = (y * Resolution + x) * 2 + channel;
                values[index] += Sample(kernel, local.x, local.z);
                pixels[index] = Mathf.FloatToHalf(Mathf.Clamp01(values[index]));
            }
    }

    private static float Sample(float[] kernel, float x, float y)
    {
        const float scale = (KernelSize - 1) / (2f * KernelRadius);
        x = (x + KernelRadius) * scale;
        y = (y + KernelRadius) * scale;
        int column = Mathf.FloorToInt(x), row = Mathf.FloorToInt(y);
        if (column < 0 || row < 0 || column >= KernelSize - 1 || row >= KernelSize - 1) return 0f;
        int i = row * KernelSize + column;
        return Mathf.Lerp(Mathf.Lerp(kernel[i], kernel[i + 1], x - column),
            Mathf.Lerp(kernel[i + KernelSize], kernel[i + KernelSize + 1], x - column), y - row);
    }

    // One blurred hexagon. Neighbors add up to exactly 1, so no seam shows between open cells.
    private static float[] CreateKernel(float blur)
    {
        const float step = 2f * KernelRadius / (KernelSize - 1);
        var hexagon = new float[KernelSize * KernelSize];
        for (int y = 0; y < KernelSize; y++)
            for (int x = 0; x < KernelSize; x++)
            {
                float px = Mathf.Abs(x * step - KernelRadius), py = Mathf.Abs(y * step - KernelRadius);
                float edge = 0.5f - Mathf.Max(py, px * 0.8660254f + py * 0.5f);
                hexagon[y * KernelSize + x] = Mathf.Clamp01(edge / step + 0.5f);
            }

        int radius = Mathf.CeilToInt(blur * 3f / step);
        var weights = new float[radius * 2 + 1];
        float sum = 0f;
        for (int i = -radius; i <= radius; i++)
            sum += weights[i + radius] = Mathf.Exp(-0.5f * Mathf.Pow(i * step / blur, 2f));
        for (int i = 0; i < weights.Length; i++) weights[i] /= sum;
        return Blur(Blur(hexagon, weights, 1), weights, KernelSize);
    }

    private static float[] Blur(float[] source, float[] weights, int stride)
    {
        var result = new float[source.Length];
        int radius = weights.Length / 2;
        for (int i = 0; i < source.Length; i++)
        {
            int position = stride == 1 ? i % KernelSize : i / KernelSize;
            for (int j = -radius; j <= radius; j++)
                if (position + j >= 0 && position + j < KernelSize)
                    result[i] += source[i + j * stride] * weights[j + radius];
        }
        return result;
    }

    public void Dispose() => UnityEngine.Object.Destroy(texture);
}
