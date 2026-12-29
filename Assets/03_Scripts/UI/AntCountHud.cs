using System;
using TMPro;
using UnityEngine;

// Lists how many ants of each kind the colony has.
public class AntCountHud : MonoBehaviour
{
    [Serializable]
    private class Row
    {
        public AntData kind;
        public TextMeshProUGUI text;
        public readonly HudNumber count = new();
        public void Render() => text.text = $"{kind.DisplayName} :  {count.Value}";
    }

    [SerializeField]
    private TextMeshProUGUI totalText;
    [SerializeField]
    private Row[] rows;

    private RTSController rts;

    private readonly HudNumber total = new();

    private void Start()
    {
        rts = FindAnyObjectByType<RTSController>();
        rts.UnitsChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (rts) rts.UnitsChanged -= Refresh;
        total.Stop();
        foreach (var row in rows) row.count.Stop();
    }

    private void Refresh()
    {
        total.Set(rts.UnitList.Count, () => totalText.text = $"총 개미 수 :  {total.Value}");
        foreach (var row in rows)
        {
            int amount = 0;
            foreach (var unit in rts.UnitList)
                if (unit.Kind == row.kind) amount++;
            row.count.Set(amount, row.Render);
        }
    }
}
