using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The colors that change while playing. Positions, sizes and fonts are set in the UI_Colony prefab.
public static class HudStyle
{
    public static readonly Color Ink = new Color32(18, 25, 29, 246);
    public static readonly Color Slate = new Color32(39, 53, 57, 250);
    public static readonly Color Text = new Color32(244, 240, 227, 255);
    public static readonly Color Dim = new Color32(161, 177, 176, 255);
    public static readonly Color Gold = new Color32(244, 191, 96, 255);
    public static readonly Color Mint = new Color32(115, 221, 190, 255);
    public static readonly Color Coral = new Color32(248, 130, 103, 255);

    public static void SetState(Button button, bool active, Color accent)
    {
        Color background = active ? accent : Slate;
        Color foreground = active ? Ink : accent;
        if (button.targetGraphic.color != background) button.targetGraphic.color = background;
        var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label.color != foreground) label.color = foreground;
    }
}
