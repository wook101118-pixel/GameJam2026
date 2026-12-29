using System;
using TMPro;
using UnityEngine;

// The colored hexagon on a tile, with its dig progress and workers.
public sealed class HexagonFeedback : MonoBehaviour
{
    // Part of the cell that is covered. The rest is the gap between neighbors.
    private const float Size = 0.88f;
    // Enough to pass the highest rock.
    private const float DistanceToCamera = 2f;

    private static Sprite hexagon;
    private static Sprite outline;
    private static Sprite dashed;
    private static Sprite square;
    private SpriteRenderer marker;
    private SpriteRenderer selection;
    private readonly SpriteRenderer[] edges = new SpriteRenderer[DigSite.EdgeCount];
    private Bounds tileBounds;
    private Transform billboard;
    private SpriteRenderer track;
    private SpriteRenderer fill;
    private DigSite site;
    private Func<int> reachableEdgeMask;
    private TextMeshPro workerCount;
    private int displayedCount = -1;
    private int displayedCapacity = -1;
    private bool showWorkArrows;
    private float nextCapacityCheck;
    private Camera view;

    public void Initialize(Bounds bounds, DigSite digSite, Func<int> getEdgeMask)
    {
        site = digSite;
        tileBounds = bounds;
        reachableEdgeMask = getEdgeMask;
        marker = GetComponent<SpriteRenderer>();

        if (!hexagon)
        {
            square = CreateSprite(Texture2D.whiteTexture);
            hexagon = CreateSprite(CreateHexagonMask(true, false));
            outline = CreateSprite(CreateHexagonMask(false, false));
            dashed = CreateSprite(CreateHexagonMask(false, true));
        }
        marker.sprite = hexagon;
        transform.localScale = new Vector3(bounds.size.x * Size, bounds.size.z * Size, 1f);
    }

    // Moving straight toward an orthographic camera changes nothing on the screen,
    // except that no rock can cover the marker any more.
    public void PlaceInFront()
    {
        view = Camera.main;
        Vector3 top = site.transform.TransformPoint(tileBounds.center + Vector3.up * tileBounds.extents.y);
        transform.position = view ? top - view.transform.forward * DistanceToCamera : top;
        // Below the name labels of the tiles.
        marker.sortingOrder = -10;
    }

    private static Texture2D CreateHexagonMask(bool filled, bool dotted)
    {
        const int size = 256;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float dy = Mathf.Abs(y + 0.5f - size * 0.5f);
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - size * 0.5f);
                float edge = size * 0.5f - Mathf.Max(dy, dx + dy * 0.5f);
                float along = dy > dx + dy * 0.5f ? dx : dy;
                bool stroke = edge < 5f && (!dotted || along % 24f < 14f);
                byte alpha = (byte)(Mathf.Clamp01(edge + 0.5f) * (stroke ? 255 : filled ? 85 : 0));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return texture;
    }

    private static Sprite CreateSprite(Texture2D texture)
    {
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            Vector2.one * 0.5f, texture.width, 0, SpriteMeshType.FullRect);
    }

    public void ShowPreview(Color color)
    {
        marker.sprite = outline;
        marker.color = color;
        if (selection) selection.enabled = false;
        foreach (var edge in edges) if (edge) edge.enabled = false;
        if (billboard) billboard.gameObject.SetActive(false);
    }

    public void Show(Color color, float progress, Color highlight)
    {
        marker.sprite = site.IsDigging ? hexagon : site.IsRequested ? dashed : outline;
        marker.color = color;
        if (highlight.a > 0 && (site.IsDigging || site.IsRequested))
        {
            if (!selection)
            {
                selection = CreateBar("Selection", transform, highlight, 1);
                selection.sprite = outline;
                selection.transform.localScale = Vector3.one * 1.07f;
            }
            selection.color = highlight;
            selection.enabled = true;
        }
        else if (selection) selection.enabled = false;
        if (billboard) billboard.gameObject.SetActive(true);
        SetProgress(progress);
        nextCapacityCheck = 0f;
    }

    public void SetProgress(float progress)
    {
        if (!track)
        {
            var indicators = FindAnyObjectByType<UndergroundLighting>();
            showWorkArrows = !indicators || indicators.TrailArrows;
            // Cancel the non-uniform scale of the rock before rotating toward the camera.
            var pivot = new GameObject("Dig HUD pivot").transform;
            pivot.SetParent(transform, false);
            Vector3 scale = transform.lossyScale;
            pivot.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            billboard = new GameObject("Dig HUD").transform;
            billboard.SetParent(pivot, false);
            billboard.localScale = Vector3.one * Mathf.Min(scale.x, scale.y);
            track = CreateBar("Dig Progress", billboard, new Color32(32, 26, 22, 255), 1);
            track.transform.localScale = new Vector3(0.44f, 0.061f, 1f);
            fill = CreateBar("Fill", track.transform, new Color32(255, 244, 189, 255), 2);
            CreateWorkerCount();
        }

        track.enabled = progress > 0f;
        float width = Mathf.Clamp01(progress) * 0.96f;
        fill.transform.localScale = new Vector3(width, 0.65f, 1f);
        fill.transform.localPosition = new Vector3((width - 0.96f) * 0.5f, 0f, 0.01f);
    }

    private void CreateWorkerCount()
    {
        var badge = CreateBar("Dig Workers", billboard, track.color, 3);
        badge.transform.localPosition = new Vector3(0f, -0.125f, -0.01f);
        badge.transform.localScale = new Vector3(0.30f, 0.145f, 1f);

        var label = new GameObject("Count", typeof(RectTransform));
        label.layer = gameObject.layer;
        label.transform.SetParent(badge.transform, false);
        label.transform.localPosition = new Vector3(0f, 0f, -0.01f);
        label.transform.localScale = new Vector3(0.5f, 1f, 1f);
        workerCount = label.AddComponent<TextMeshPro>();
        workerCount.rectTransform.sizeDelta = new Vector2(2f, 1f);
        workerCount.alignment = TextAlignmentOptions.Center;
        workerCount.textWrappingMode = TextWrappingModes.NoWrap;
        workerCount.fontStyle = FontStyles.Bold;
        workerCount.fontSize = 6.5f;
        workerCount.sortingLayerID = marker.sortingLayerID;
        workerCount.sortingOrder = marker.sortingOrder + 4;
    }

    private void UpdateWorkerCount()
    {
        int count = site.CountDiggingWorkers();
        if (displayedCount == count && Time.time < nextCapacityCheck) return;
        nextCapacityCheck = Time.time + 0.25f;
        int mask = reachableEdgeMask();
        int capacity = 0;
        for (int i = 0; i < edges.Length; i++)
        {
            bool reachable = (mask & (1 << i)) != 0;
            if (reachable) capacity++;
            if (!showWorkArrows) continue;
            if (!edges[i] && reachable)
            {
                edges[i] = CreateBar("Work arrow", transform, Color.white, 2);
                edges[i].sprite = WorldIndicators.Arrow;
                Vector3 point = DigPathFinder.EdgeCenter(site.transform, tileBounds, i);
                Vector3 offset = transform.InverseTransformVector(point - site.transform.position);
                edges[i].transform.localPosition = offset * 0.79f;
                edges[i].transform.localScale = new Vector3(0.15f, 0.16f, 1f);
                edges[i].transform.localRotation = Quaternion.Euler(0f, 0f,
                    Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg + 90f);
            }
            if (edges[i])
            {
                edges[i].enabled = reachable;
                edges[i].color = site.WorkerAt(i) ? new Color32(255, 145, 38, 255) : Color.white;
            }
        }
        capacity = Mathf.Min(capacity, DigSite.WorkerLimit);
        if (displayedCount == count && displayedCapacity == capacity) return;
        displayedCount = count;
        displayedCapacity = capacity;
        workerCount.transform.parent.gameObject.SetActive(capacity > 0);
        workerCount.SetText("{0}/{1}", (float)count, capacity);
    }

    private SpriteRenderer CreateBar(string label, Transform parent, Color color, int order)
    {
        var part = new GameObject(label);
        part.layer = gameObject.layer;
        part.transform.SetParent(parent, false);
        var sprite = part.AddComponent<SpriteRenderer>();
        sprite.sharedMaterial = marker.sharedMaterial;
        sprite.sprite = square;
        sprite.sortingLayerID = marker.sortingLayerID;
        sprite.sortingOrder = marker.sortingOrder + order;
        sprite.color = color;
        return sprite;
    }

    private void LateUpdate()
    {
        if (!billboard || !billboard.gameObject.activeSelf) return;
        UpdateWorkerCount();
        if (!view) view = Camera.main;
        if (!view) return;

        billboard.rotation = view.transform.rotation;
    }
}
