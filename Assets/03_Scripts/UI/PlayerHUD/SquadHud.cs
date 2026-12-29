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
    [SerializeField] private Button disband;
    [SerializeField] private string emptyHint = "개미 선택 후 Ctrl + 숫자로 추가";

    [Header("Shortcut colors")]
    [SerializeField] private Color selectedColor = new Color32(255, 205, 99, 255);
    [SerializeField] private Color savedColor = new Color32(255, 244, 221, 255);
    [SerializeField] private Color emptyColor = new Color32(148, 140, 132, 255);

    private SquadRoster roster;
    private RTSController rts;
    private CanvasGroup visibility;
    private string moveHint;
    private int lastActive = -1;
    private readonly HudNumber totalCount = new();
    private readonly Dictionary<AntData, HudNumber> kindCounts = new();
    private readonly List<AntData> shownKinds = new();

    private void Start()
    {
        rts = FindAnyObjectByType<RTSController>();
        if (!rts) return;
        visibility = GetComponent<CanvasGroup>();
        rts.UnitsChanged += UpdateVisibility;
        moveHint = hint.text;
        roster = rts.Squads;
        if (disband) disband.onClick.AddListener(() =>
        {
            if (rts && rts.isActiveAndEnabled && Time.timeScale > 0f) roster.DisbandActive();
        });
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

    private void UpdateVisibility()
    {
        if (!visibility) return;
        bool visible = rts.UnitList.Exists(unit => unit is SoldierController);
        for (int i = 0; !visible && i < slots.Length; i++)
            visible = roster[i].Count > 0;
        visibility.alpha = visible ? 1f : 0f;
        visibility.interactable = visibility.blocksRaycasts = visible;
    }

    private void Refresh()
    {
        UpdateVisibility();
        int active = roster.ActiveSlot;
        if (disband) disband.gameObject.SetActive(active >= 0);
        for (int i = 0; i < slots.Length; i++)
            slots[i].color = i == active ? selectedColor : roster[i].Count > 0 ? savedColor : emptyColor;

        header.text = active < 0 ? "부대" : $"{active}번 부대";
        hint.text = active < 0 ? emptyHint : moveHint;
        // Another squad appears at once. Only a change within the same squad counts up or down.
        bool isSameSquad = active == lastActive;
        lastActive = active;
        shownKinds.Clear();
        if (active < 0)
        {
            total.text = members.text = counts.text = "";
            return;
        }

        totalCount.Set(roster[active].Count, RenderTotal, isSameSquad);
        var byKind = new Dictionary<AntData, int>();
        foreach (var unit in roster[active])
        {
            byKind.TryGetValue(unit.Kind, out int count);
            byKind[unit.Kind] = count + 1;
        }
        var names = new StringBuilder();
        foreach (var pair in byKind)
        {
            if (names.Length > 0) names.AppendLine();
            names.Append(pair.Key.DisplayName);
            shownKinds.Add(pair.Key);
            if (!kindCounts.TryGetValue(pair.Key, out var number)) kindCounts.Add(pair.Key, number = new HudNumber());
            number.Set(pair.Value, RenderCounts, isSameSquad);
        }
        members.text = names.ToString();
        RenderCounts();
    }

    private void RenderTotal() => total.text = roster.ActiveSlot < 0 ? "" : $"{totalCount.Value}마리";

    private void RenderCounts()
    {
        var amounts = new StringBuilder();
        foreach (var kind in shownKinds)
        {
            if (amounts.Length > 0) amounts.AppendLine();
            amounts.Append($"{kindCounts[kind].Value}마리");
        }
        counts.text = amounts.ToString();
    }

    private void OnDestroy()
    {
        if (rts) rts.UnitsChanged -= UpdateVisibility;
        if (roster != null) roster.Changed -= Refresh;
        totalCount.Stop();
        foreach (var number in kindCounts.Values) number.Stop();
    }
}
