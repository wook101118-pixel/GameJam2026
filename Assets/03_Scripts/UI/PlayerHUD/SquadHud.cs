using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The prefab contains editable sample text and the numbered shortcuts.
public sealed class SquadHud : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI header;
    [SerializeField] private TextMeshProUGUI total;
    [SerializeField] private TextMeshProUGUI[] slots;
    [SerializeField] private TextMeshProUGUI members;
    [SerializeField] private TextMeshProUGUI counts;
    [SerializeField] private TextMeshProUGUI hint;
    [SerializeField] private string emptyHint = "개미 선택 후 Ctrl + 숫자로 추가";

    [Header("Shortcut colors")]
    [SerializeField] private Color selectedColor = new Color32(255, 205, 99, 255);
    [SerializeField] private Color savedColor = new Color32(255, 244, 221, 255);
    [SerializeField] private Color emptyColor = new Color32(148, 140, 132, 255);

    private SquadRoster roster;
    private string moveHint;

    private void Start()
    {
        var rts = FindAnyObjectByType<RTSController>();
        if (!rts) return;
        moveHint = hint.text;
        roster = rts.Squads;
        for (int i = 0; i < slots.Length; i++)
        {
            int number = i;
            var button = slots[i].GetComponentInParent<Button>();
            button.onClick.AddListener(() =>
            {
                if (!rts || !rts.isActiveAndEnabled || !rts.Input || Time.timeScale == 0f) return;
                if (rts.Input.CtrlPressed) rts.RegisterSquad(number);
                else rts.SelectSquad(number);
            });
        }
        roster.Changed += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        int active = roster.ActiveSlot;
        for (int i = 0; i < slots.Length; i++)
            slots[i].color = i == active ? selectedColor : roster[i].Count > 0 ? savedColor : emptyColor;

        header.text = active < 0 ? "부대" : $"{active}번 부대";
        total.text = active < 0 ? "" : $"{roster[active].Count}마리";
        hint.text = active < 0 ? emptyHint : moveHint;
        if (active < 0)
        {
            members.text = counts.text = "";
            return;
        }

        var byKind = new Dictionary<AntData, int>();
        foreach (var unit in roster[active])
        {
            byKind.TryGetValue(unit.Kind, out int count);
            byKind[unit.Kind] = count + 1;
        }
        var names = new StringBuilder();
        var amounts = new StringBuilder();
        foreach (var pair in byKind)
        {
            if (names.Length > 0)
            {
                names.AppendLine();
                amounts.AppendLine();
            }
            names.Append(pair.Key.DisplayName);
            amounts.Append($"{pair.Value}마리");
        }
        members.text = names.ToString();
        counts.text = amounts.ToString();
    }

    private void OnDestroy()
    {
        if (roster != null) roster.Changed -= Refresh;
    }
}
