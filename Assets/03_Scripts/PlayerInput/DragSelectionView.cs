using UnityEngine;

// Draws the drag on the canvas: the rectangle, or the line painted over tiles.
public class DragSelectionView
{
    private readonly RectTransform rectangle;
    private readonly Canvas        canvas;
    private HexagonDragLine        line;

    public DragSelectionView(RectTransform rectangle)
    {
        this.rectangle = rectangle;
        canvas = rectangle.GetComponentInParent<Canvas>();
    }

    public void ShowRectangle(Vector2 start, Vector2 end)
    {
        if (!rectangle) return;

        var parent = (RectTransform)rectangle.parent;
        Camera uiCamera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, start, uiCamera, out var a);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, end, uiCamera, out var b);

        rectangle.localPosition = (a + b) * 0.5f;
        rectangle.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Abs(a.x - b.x));
        rectangle.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Abs(a.y - b.y));
        rectangle.gameObject.SetActive(true);
    }

    public void ExtendLine(ScreenQuad segment)
    {
        if (!line && canvas) line = HexagonDragLine.Create(canvas);
        if (line) line.Append(segment);
    }

    public void Hide()
    {
        if (line)      line.Clear();
        if (rectangle) rectangle.gameObject.SetActive(false);
    }

    public void DestroyLine()
    {
        if (line) Object.Destroy(line.gameObject);
    }
}
