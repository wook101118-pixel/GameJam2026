using UnityEngine;

// Shared masks keep the thin colored marks readable against both soil and light.
public static class WorldIndicators
{
    private static Sprite ring;
    private static Sprite arrow;
    private static Sprite flag;
    private static Sprite pin;

    public static Sprite Pin => pin ? pin : pin = Make((x, y) =>
    {
        // Circular head with a hollow center and a tapered point.
        float radius = new Vector2(x, y - 0.32f).magnitude;
        float edge = y >= 0f ? 0.64f - radius : (y + 0.96f) * 0.58f - Mathf.Abs(x);
        if (edge < 0f || radius < 0.18f) return 0;
        return edge < 0.10f || radius < 0.28f ? 1 : 2;
    });

    public static Sprite Ring => ring ? ring : ring = Make((x, y) =>
    {
        float r = x * x + y * y;
        return r > 0.5f && r < 0.98f ? (r > 0.8f || r < 0.62f ? 1 : 2) : 0;
    });

    public static Sprite Arrow => arrow ? arrow : arrow = Make((x, y) =>
    {
        float distance = Mathf.Abs(y + Mathf.Abs(x) - 0.45f);
        return distance < 0.32f ? (distance > 0.19f ? 1 : 2) : 0;
    });

    public static Sprite Flag => flag ? flag : flag = Make((x, y) =>
    {
        float distance = Mathf.Abs(x) + Mathf.Abs(y);
        if (distance > 1f) return 0;
        return distance > 0.78f || distance < 0.36f ? 1 : 2;
    });

    private static Sprite Make(System.Func<float, float, int> shape)
    {
        const int size = 64;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int mark = shape((x + 0.5f) / 32f - 1f, (y + 0.5f) / 32f - 1f);
            if (mark == 1) pixels[y * size + x] = new Color32(22, 18, 12, 230);
            if (mark == 2) pixels[y * size + x] = new Color32(255, 255, 255, 255);
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
    }

    public static SpriteRenderer Create(Transform parent, Sprite sprite, Color color, float size)
    {
        var mark = new GameObject("Indicator").AddComponent<SpriteRenderer>();
        mark.transform.SetParent(parent, false);
        mark.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        mark.transform.localScale = Vector3.one * size;
        mark.sprite = sprite;
        mark.color = color;
        mark.sortingOrder = -2;
        return mark;
    }
}
