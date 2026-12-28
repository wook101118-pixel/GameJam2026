using TMPro;
using UnityEngine;

public sealed class HexagonFeedback : MonoBehaviour
{
    private static Sprite hexagon;
    private static Sprite square;
    private SpriteRenderer marker;
    private SpriteRenderer track;
    private SpriteRenderer fill;
    private HexagonController tile;
    private TextMeshPro workerCount;
    private int displayedCount = -1;
    private int displayedCapacity = -1;
    private float nextCapacityCheck;
    private Camera view;

    public void Initialize(Vector3 meshSize)
    {
        tile = GetComponentInParent<HexagonController>();
        marker = GetComponent<SpriteRenderer>();
        // Share neutral sprites so the original green texture cannot tint the status colors.
        if (!hexagon)
        {
            square = CreateSprite(Texture2D.whiteTexture);
            hexagon = CreateSprite(CreateHexagonMask());
        }
        marker.sprite = hexagon;
        transform.localScale = new Vector3(meshSize.x * 0.97f, meshSize.z * 0.97f, 1f);
    }

    private static Texture2D CreateHexagonMask()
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
                byte alpha = (byte)(Mathf.Clamp01(edge + 0.5f) * (edge < 4f ? 255 : 205));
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
        marker.color = color;
        if (track) track.gameObject.SetActive(false);
    }

    public void Show(Color color, float progress)
    {
        marker.color = color;
        if (track) track.gameObject.SetActive(true);
        SetProgress(progress);
        nextCapacityCheck = 0f;
    }

    public void SetProgress(float progress)
    {
        if (!track)
        {
            track = CreateBar("Dig Progress", transform, new Color32(32, 26, 22, 255), 1);
            track.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            track.transform.localScale = new Vector3(0.38f, 0.042f, 1f);
            fill = CreateBar("Fill", track.transform, new Color32(255, 244, 189, 255), 2);
            CreateWorkerCount();
        }

        float width = Mathf.Clamp01(progress) * 0.96f;
        fill.transform.localScale = new Vector3(width, 0.65f, 1f);
        fill.transform.localPosition = new Vector3((width - 0.96f) * 0.5f, 0f, 0.01f);
    }

    private void CreateWorkerCount()
    {
        var badge = CreateBar("Dig Workers", track.transform, track.color, 3);
        // The marker's local -Y points up the screen once the bar follows the camera.
        badge.transform.localPosition = new Vector3(0f, -1.8f, 0.01f);
        badge.transform.localScale = new Vector3(0.32f, 2.1f, 1f);

        var label = new GameObject("Count", typeof(RectTransform));
        label.layer = gameObject.layer;
        label.transform.SetParent(badge.transform, false);
        label.transform.localPosition = new Vector3(0f, 0f, 0.01f);
        label.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
        workerCount = label.AddComponent<TextMeshPro>();
        workerCount.rectTransform.sizeDelta = Vector2.one;
        workerCount.alignment = TextAlignmentOptions.Center;
        workerCount.fontStyle = FontStyles.Bold;
        workerCount.fontSize = 6f;
        workerCount.sortingLayerID = marker.sortingLayerID;
        workerCount.sortingOrder = marker.sortingOrder + 4;
    }

    private void UpdateWorkerCount()
    {
        int count = 0;
        for (int i = 0; i < HexagonController.EdgeCount; ++i)
        {
            var worker = tile.WorkerAt(i);
            if (worker && worker.State == EAntState.Dig) count++;
        }

        if (displayedCount == count && Time.time < nextCapacityCheck) return;
        nextCapacityCheck = Time.time + 0.25f;
        int capacity = tile.CountReachableEdges();
        if (displayedCount == count && displayedCapacity == capacity) return;
        displayedCount = count;
        displayedCapacity = capacity;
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
        if (!track || !track.gameObject.activeSelf) return;
        UpdateWorkerCount();
        if (!view) view = Camera.main;
        if (!view) return;

        // Keep the bar on the top face and align its long axis with screen right.
        Vector3 right = transform.InverseTransformVector(view.transform.right);
        track.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(right.y, right.x) * Mathf.Rad2Deg);
    }
}
