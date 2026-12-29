using TMPro;
using UnityEngine;

// Shows the number of ants and the time until the next raid.
public class StatusHud : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI totalText;
    [SerializeField, Tooltip("Kinds of ants in the list, from top to bottom")]
    private AntData[] kinds;
    [SerializeField, Tooltip("One text per row. Rows without a kind are hidden")]
    private TextMeshProUGUI[] kindTexts;
    [SerializeField]
    private TextMeshProUGUI raidText;

    private RTSController rts;
    private RaidDirector raids;

    private void Start()
    {
        rts   = FindAnyObjectByType<RTSController>();
        raids = FindAnyObjectByType<RaidDirector>();

        for (int i = 0; i < kindTexts.Length; i++)
            kindTexts[i].transform.parent.gameObject.SetActive(i < kinds.Length);
    }

    private void Update()
    {
        totalText.text = $"총개미 수 :  {rts.UnitList.Count}";
        for (int i = 0; i < Mathf.Min(kinds.Length, kindTexts.Length); i++)
            kindTexts[i].text = $"{kinds[i].DisplayName} 수 :  {CountOf(kinds[i])}";

        int seconds = Mathf.CeilToInt(Mathf.Max(0f, raids.TimeLeft));
        raidText.text = $"{raids.RaidNumber}차 습격 {seconds / 60}:{seconds % 60:00}";
    }

    private int CountOf(AntData kind)
    {
        int count = 0;
        foreach (var unit in rts.UnitList)
            if (unit.Data == kind) count++;
        return count;
    }
}
