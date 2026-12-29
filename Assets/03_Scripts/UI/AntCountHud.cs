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
    }

    [SerializeField]
    private TextMeshProUGUI totalText;
    [SerializeField]
    private Row[] rows;

    private RTSController rts;

    private void Start() => rts = FindAnyObjectByType<RTSController>();

    private void Update()
    {
        totalText.text = $"총 개미 수 :  {rts.UnitList.Count}";
        foreach (var row in rows)
            row.text.text = $"{row.kind.DisplayName} :  {rts.UnitList.FindAll(unit => unit.Kind == row.kind).Count}";
    }
}
