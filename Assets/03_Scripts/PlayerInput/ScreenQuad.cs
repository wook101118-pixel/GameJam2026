using UnityEngine;

// Four corners on the screen, in counterclockwise order.
public readonly struct ScreenQuad
{
    public readonly Vector2 A, B, C, D;

    private ScreenQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        A = a;
        B = b;
        C = c;
        D = d;
    }

    public static Rect RectFromPoints(Vector2 p, Vector2 q)
    {
        Vector2 min = Vector2.Min(p, q);
        Vector2 max = Vector2.Max(p, q);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    // At least one pixel wide and high, so a straight drag still covers something.
    public static ScreenQuad FromPoints(Vector2 p, Vector2 q)
    {
        Rect rect   = RectFromPoints(p, q);
        rect.width  = Mathf.Max(1f, rect.width);
        rect.height = Mathf.Max(1f, rect.height);

        return new ScreenQuad(rect.min, new Vector2(rect.xMax, rect.yMin),
                              rect.max, new Vector2(rect.xMin, rect.yMax));
    }

    public static ScreenQuad FromLine(Vector2 from, Vector2 to, float width)
    {
        Vector2 along = (to - from).normalized * (width * 0.5f);
        Vector2 side  = new Vector2(-along.y, along.x);

        return new ScreenQuad(from - along - side, to + along - side,
                              to + along + side, from - along + side);
    }
}
