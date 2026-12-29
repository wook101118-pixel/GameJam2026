using UnityEngine;
using UnityEngine.UI;

// Draws the drag rectangle on the canvas.
public class DragSelectionView
{
    private readonly RectTransform rectangle;
    private readonly Canvas        canvas;

    public DragSelectionView(RectTransform rectangle)
    {
        this.rectangle = rectangle;
        // The preview must never intercept the pointer release that commits the order.
        if (rectangle.TryGetComponent(out Graphic graphic)) graphic.raycastTarget = false;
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

    public void Hide()
    {
        if (rectangle) rectangle.gameObject.SetActive(false);
    }
}
