using TMPro;
using UnityEngine;

// Shows the number of ants and the time until the next raid.
public class StatusHud : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI text;

    private RTSController rts;
    private RaidDirector raids;

    private void Start()
    {
        rts   = FindAnyObjectByType<RTSController>();
        raids = FindAnyObjectByType<RaidDirector>();
        if (rts) SquadHud.Create(transform, text.font, rts.Squads);
    }

    private void Update()
    {
        int workers = 0;
        foreach (var unit in rts.UnitList)
            if (unit is AntController) workers++;
        int soldiers = rts.UnitList.Count - workers;

        int seconds = Mathf.CeilToInt(Mathf.Max(0f, raids.TimeLeft));
        text.text = $"일개미 {workers}   병정 {soldiers}   {raids.RaidNumber}차 습격 {seconds / 60}:{seconds % 60:00}";
    }
}
