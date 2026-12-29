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
    private readonly HudNumber workers = new();
    private readonly HudNumber soldiers = new();
    private readonly HudNumber health = new();

    private void Start()
    {
        rts = FindAnyObjectByType<RTSController>();
        raids = FindAnyObjectByType<RaidDirector>();
        queen = FindAnyObjectByType<Queen>();
        rts.UnitsChanged += RefreshUnits;
        queen.Health.Damaged += RefreshHealth;
        raids.CountdownChanged += Render;
        RefreshUnits();
        RefreshHealth();
    }

    private void OnDestroy()
    {
        if (rts) rts.UnitsChanged -= RefreshUnits;
        if (queen) queen.Health.Damaged -= RefreshHealth;
        if (raids) raids.CountdownChanged -= Render;
        workers.Stop();
        soldiers.Stop();
        health.Stop();
    }

    private void RefreshHealth() => health.Set(Mathf.CeilToInt(queen.Health.Current), Render);

    private void RefreshUnits()
    {
        int count = 0;
        foreach (var unit in rts.UnitList)
            if (unit is AntController) count++;
        workers.Set(count, Render);
        soldiers.Set(rts.UnitList.Count - count, Render);
    }

    private void Render()
    {
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, raids.TimeLeft));
        string raidColor = raids.IsWarning ? "#F88267" : "#F4BF60";
        text.text = $"여왕 {health.Value}    일개미 {workers.Value}    전투 {soldiers.Value}    <color={raidColor}>{raids.RaidNumber}차 습격 {seconds / 60}:{seconds % 60:00}</color>";
    }
}
