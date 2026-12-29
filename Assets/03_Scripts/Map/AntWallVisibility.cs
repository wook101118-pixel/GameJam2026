using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A wall can consist of the continuous tunnel mesh and an extra sculpted rock.
// Swap both together without changing the collider or the excavation property block.
internal sealed class AntWallVisibility
{
    private readonly Dictionary<HexCoord, (Renderer rock, Renderer detail)> walls = new();
    private readonly Dictionary<Material, Material> translucent = new();
    private readonly Dictionary<Renderer, Material[]> originals = new();
    private const float FadeSeconds = 0.25f;
    private const float HiddenOpacity = 0.55f;
    private static readonly int Opacity = Shader.PropertyToID("_WallOpacity");
    private readonly HashSet<HexCoord> current = new();
    private readonly Dictionary<HexCoord, float> progress = new();
    private readonly List<HexCoord> active = new();
    private MaterialPropertyBlock properties;
    private RTSController controls;

    public void Register(HexCoord cell, Renderer rock, Renderer detail = null)
    {
        walls[cell] = (rock, detail);
        // Revealing a cell replaces its materials, even when it is already faded.
        if (progress.TryGetValue(cell, out float amount))
        {
            Fade(rock);
            Fade(detail);
            ApplyOpacity(cell, amount);
        }
    }

    public void Refresh(UndergroundHexMap map, Camera view)
    {
        if (!controls) controls = Object.FindAnyObjectByType<RTSController>();
        current.Clear();
        Vector3 towardEye = -view.transform.forward;
        if (controls && towardEye.y > 0.01f)
        {
            float top = map.transform.position.y + map.WallHeight;
            foreach (var unit in controls.UnitList)
            {
                if (!unit || !unit.isActiveAndEnabled) continue;
                var bounds = unit.SelectionBounds;
                Vector3 body = bounds.center;
                if (SurfaceWorld.IsAbove(body) || body.y >= top) continue;
                var viewport = view.WorldToViewportPoint(body);
                if (viewport.z <= 0 || viewport.x < -0.1f || viewport.x > 1.1f ||
                    viewport.y < -0.1f || viewport.y > 1.1f) continue;

                // Trace the lower body and both flanks up to the top of the wall.
                body.y -= bounds.extents.y * 0.45f;
                Vector3 side = view.transform.right * unit.Health.Radius;
                Vector3 ray = towardEye * ((top - body.y) / towardEye.y);
                for (int i = 1; i <= 3; i++)
                {
                    Vector3 point = body + ray * (i / 3f);
                    Check(map, point);
                    Check(map, point - side);
                    Check(map, point + side);
                }
            }
        }

        UpdateFades(Time.deltaTime);
    }

    private void UpdateFades(float deltaTime)
    {
        foreach (var cell in current)
        {
            if (!progress.TryAdd(cell, 0f)) continue;
            active.Add(cell);
            var wall = walls[cell];
            Fade(wall.rock);
            Fade(wall.detail);
        }

        // Reverse from the current point on the same curve if the ant turns around.
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var cell = active[i];
            float target = current.Contains(cell) ? 1f : 0f;
            float amount = progress[cell];
            if (amount == target && target == 1f) continue;
            amount = Mathf.MoveTowards(amount, target, deltaTime / FadeSeconds);
            progress[cell] = amount;
            ApplyOpacity(cell, amount);
            if (amount > 0f || target > 0f) continue;
            var wall = walls[cell];
            Restore(wall.rock);
            Restore(wall.detail);
            active.RemoveAt(i);
            progress.Remove(cell);
        }
    }

    private void ApplyOpacity(HexCoord cell, float amount)
    {
        var wall = walls[cell];
        float alpha = Mathf.SmoothStep(1f, HiddenOpacity, amount);
        SetOpacity(wall.rock, alpha);
        SetOpacity(wall.detail, alpha);
    }

    private void SetOpacity(Renderer renderer, float alpha)
    {
        if (!renderer) return;
        properties ??= new MaterialPropertyBlock();
        renderer.GetPropertyBlock(properties);
        properties.SetFloat(Opacity, alpha);
        renderer.SetPropertyBlock(properties);
    }

    private void Check(UndergroundHexMap map, Vector3 point)
    {
        var cell = map.WorldToCell(point);
        if (!map.IsOpen(cell) && walls.ContainsKey(cell)) current.Add(cell);
    }

    private void Fade(Renderer renderer)
    {
        if (!renderer) return;
        var original = renderer.sharedMaterials;
        originals[renderer] = original;
        var faded = new Material[original.Length];
        for (int i = 0; i < original.Length; i++)
        {
            var source = original[i];
            if (!source) continue;
            if (!translucent.TryGetValue(source, out var copy))
            {
                copy = new Material(source) { renderQueue = (int)RenderQueue.Transparent - 50 };
                copy.SetFloat(Opacity, HiddenOpacity);
                copy.SetFloat("_WallDepth", 0f);
                translucent.Add(source, copy);
            }
            faded[i] = copy;
        }
        renderer.sharedMaterials = faded;
    }

    private void Restore(Renderer renderer)
    {
        if (renderer is null) return;
        if (originals.Remove(renderer, out var materials) && renderer) renderer.sharedMaterials = materials;
    }

    public void Dispose()
    {
        foreach (var material in translucent.Values) Object.Destroy(material);
    }
}
