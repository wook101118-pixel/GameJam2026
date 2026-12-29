using TMPro;
using UnityEngine;

// Shows how far the goals are, and what to do next.
public class GoalHud : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI text;

    private ColonyGoals goals;

    private void Start()
    {
        goals = FindAnyObjectByType<ColonyGoals>();
        goals.Changed += Refresh;
        Refresh();
    }

    private readonly HudNumber area = new();
    private readonly HudNumber bosses = new();
    private readonly HudNumber steps = new();
    private TileContent lastTarget;

    private void OnDestroy()
    {
        if (goals) goals.Changed -= Refresh;
        area.Stop();
        bosses.Stop();
        steps.Stop();
    }

    private void Refresh()
    {
        area.Set(goals.Area, Render);
        bosses.Set(goals.DefeatedBosses, Render);
        steps.Set(goals.StepsToTarget, Render, goals.NextTarget == lastTarget);
        lastTarget = goals.NextTarget;
        Render();
    }

    private void Render() =>
        text.text = $"<color=#F4BF60>굴 {area.Value}/{goals.TargetArea}칸</color>     보스 {bosses.Value}/{goals.BossCount}\n{NextStep()}";

    private string NextStep()
    {
        TileContent target = goals.NextTarget;
        if (!target) return "굴을 더 넓히세요";
        if (goals.StepsToTarget == 0) return $"{target.DisplayName} 처치하기";
        if (target.Content == CellContent.FirstMushroom)
            return $"화살표 방향으로 버섯방까지 굴착 ({steps.Value}칸)";
        return $"다음: {target.DisplayName} ({steps.Value}칸)";
    }
}
