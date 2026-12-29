using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shares the colony HUD's canvas and font. The panel never consumes mouse commands.
public sealed class SquadHud : MonoBehaviour
{
    private SquadRoster roster;
    private RectTransform panel;
    private TextMeshProUGUI header;
    private TextMeshProUGUI slots;
    private TextMeshProUGUI members;

    public static void Create(Transform status, TMP_FontAsset font, SquadRoster roster)
    {
        var go = new GameObject("Squad HUD", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(status.parent, false);
        go.transform.SetSiblingIndex(status.GetSiblingIndex() + 1);
        var background = go.GetComponent<Image>();
        background.color = new Color32(29, 23, 20, 225);
        background.raycastTarget = false;
        go.AddComponent<SquadHud>().Initialize(font, roster);
    }

    private void Initialize(TMP_FontAsset font, SquadRoster source)
    {
        roster = source;
        panel = (RectTransform)transform;
        panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.zero;
        panel.anchoredPosition = new Vector2(24, 24);
        header = Line("Active Squad", font, 23, 12);
        slots = Line("Shortcuts", font, 21, 48);
        members = Line("Members", font, 21, 86);
        roster.Changed += Refresh;
        Refresh();
    }

    private TextMeshProUGUI Line(string title, TMP_FontAsset font, int size, float top)
    {
        var line = new GameObject(title, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        var rect = line.rectTransform;
        rect.SetParent(panel, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(18, -top);
        rect.sizeDelta = new Vector2(344, 34);
        line.font = font;
        line.fontSize = size;
        line.raycastTarget = false;
        line.alignment = TextAlignmentOptions.TopLeft;
        return line;
    }

    private void Refresh()
    {
        int active = roster.ActiveSlot;
        var buffer = new StringBuilder();
        for (int i = 1; i <= SquadRoster.SlotCount; i++)
        {
            int slot = i % SquadRoster.SlotCount;
            string color = active == slot ? "#FFCD63" : roster[slot].Count > 0 ? "#FFF4DD" : "#948C84";
            buffer.Append($"<pos={(i - 1) * 34}><color={color}>{slot}</color>");
        }
        slots.text = buffer.ToString();
        buffer.Clear();
        if (active < 0)
        {
            header.text = "부대";
            buffer.Append("개미 선택 후 Ctrl + 숫자로 추가");
        }
        else
        {
            header.text = $"<color=#FFCD63>{active}번 부대</color>   {roster[active].Count}마리";
            var counts = new Dictionary<AntData, int>();
            foreach (var unit in roster[active])
            {
                counts.TryGetValue(unit.Kind, out var count);
                counts[unit.Kind] = count + 1;
            }
            foreach (var pair in counts)
                buffer.AppendLine($"{pair.Key.DisplayName}<pos=258><color=#FFCD63>{pair.Value}마리</color>");
            buffer.Append("<size=18><color=#D5CABA>Shift + 우클릭   부대 이동</color></size>");
        }
        members.text = buffer.ToString();
        float height = members.preferredHeight;
        members.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        panel.sizeDelta = new Vector2(380, height + 102);
    }

    private void OnDestroy()
    {
        if (roster != null) roster.Changed -= Refresh;
    }
}
