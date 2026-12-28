using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class HexagonDragLine : MaskableGraphic
{
    private readonly List<Vector2> vertices = new List<Vector2>();

    public static HexagonDragLine Create(Canvas parent)
    {
        var go = new GameObject("Hexagon Drag Line", typeof(RectTransform), typeof(CanvasRenderer));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent.transform, false);
        var line = go.AddComponent<HexagonDragLine>();
        line.rectTransform.anchorMin = Vector2.zero;
        line.rectTransform.anchorMax = Vector2.one;
        line.rectTransform.sizeDelta = Vector2.zero;
        line.color = new Color32(55, 255, 90, 255);
        line.raycastTarget = false;
        return line;
    }

    public void Append(Vector2[] stroke)
    {
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        // Keep the mesh below the UI vertex limit during very long drags.
        if (vertices.Count >= 64000) vertices.RemoveRange(0, 32000);
        foreach (Vector2 point in stroke)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, point, camera, out var local);
            vertices.Add(local);
        }
        SetVerticesDirty();
    }

    public void Clear()
    {
        vertices.Clear();
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        for (int i = 0; i < vertices.Count; i += 4)
        {
            for (int j = 0; j < 4; ++j)
                mesh.AddVert(vertices[i + j], color, Vector2.zero);
            mesh.AddTriangle(i, i + 2, i + 1);
            mesh.AddTriangle(i, i + 3, i + 2);
        }
    }
}
