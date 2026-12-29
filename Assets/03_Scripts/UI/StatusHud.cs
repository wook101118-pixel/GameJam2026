using TMPro;
using UnityEngine;

// Shows the number of ants and the time until the next raid.
public class StatusHud : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI text;

    private RTSController rts;
    private RaidDirector raids;
    private Queen queen;
    private int lastWorkers = -1;
    private int lastSoldiers = -1;
    private int lastSeconds = -1;
    private int lastHealth = -1;
    private int lastRaid = -1;

    private void Start()
    {
        rts   = FindAnyObjectByType<RTSController>();
        raids = FindAnyObjectByType<RaidDirector>();
        queen = FindAnyObjectByType<Queen>();
    }

    private void Update()
    {
        int workers = 0;
        foreach (var unit in rts.UnitList)
            if (unit is AntController) workers++;
        int soldiers = rts.UnitList.Count - workers;

        int seconds = Mathf.CeilToInt(Mathf.Max(0f, raids.TimeLeft));
        int health = queen ? Mathf.CeilToInt(queen.Health.Current) : 0;
        if (lastWorkers == workers && lastSoldiers == soldiers && lastSeconds == seconds &&
            lastHealth == health && lastRaid == raids.RaidNumber) return;
        lastWorkers = workers;
        lastSoldiers = soldiers;
        lastSeconds = seconds;
        lastHealth = health;
        lastRaid = raids.RaidNumber;
        string raidColor = raids.IsWarning ? "#F88267" : "#F4BF60";
        text.text = $"여왕 {health}    일개미 {workers}    전투 {soldiers}    <color={raidColor}>{raids.RaidNumber}차 습격 {seconds / 60}:{seconds % 60:00}</color>";
    }
}
