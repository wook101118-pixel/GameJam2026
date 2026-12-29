using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows how far the goals are, and what to do next.
public class GoalHud : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI text;
    [SerializeField] private Button questHeader;
    [SerializeField] private RectTransform arrow;
    private bool expanded = true;

    private ColonyGoals goals;
    private ResourceManager food;
    private EmergencyHatching emergency;
    private ChamberBuilder builder;

    private void Start()
    {
        if (FindAnyObjectByType<TutorialGuide>())
        {
            if (questHeader) questHeader.gameObject.SetActive(false);
            gameObject.SetActive(false);
            return;
        }
        goals = FindAnyObjectByType<ColonyGoals>();
        food = ResourceManager.Instance;
        emergency = FindAnyObjectByType<EmergencyHatching>();
        builder = FindAnyObjectByType<ChamberBuilder>();
        food.OnResourceChanged += OnResourceChanged;
        if (emergency) emergency.EggsLaid += Render;
        if (builder) builder.Built += OnBuilt;
        goals.Changed += Refresh;
        Refresh();
        if (questHeader)
        {
            questHeader.onClick.AddListener(Toggle);
            Dock();
        }
    }

    private void Dock()
    {
        var rect = (RectTransform)transform;
        var header = (RectTransform)questHeader.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = header.anchoredPosition + Vector2.down * header.rect.height;
        rect.sizeDelta = new Vector2(header.rect.width, 108);
        text.fontSize = 22;
        text.enableAutoSizing = true;
        text.fontSizeMin = 17;
        text.fontSizeMax = 22;
        text.margin = new Vector4(12, 5, 12, 5);
        questHeader.gameObject.SetActive(true);
    }

    private void Toggle()
    {
        expanded = !expanded;
        arrow.localRotation = Quaternion.Euler(0, 0, expanded ? 180 : -90);
        gameObject.SetActive(expanded);
    }

    private readonly HudNumber area = new();
    private readonly HudNumber bosses = new();
    private readonly HudNumber steps = new();
    private TileContent lastTarget;

    private void OnDestroy()
    {
        if (goals) goals.Changed -= Refresh;
        if (food) food.OnResourceChanged -= OnResourceChanged;
        if (emergency) emergency.EggsLaid -= Render;
        if (builder) builder.Built -= OnBuilt;
        if (questHeader) questHeader.onClick.RemoveListener(Toggle);
        area.Stop();
        bosses.Stop();
        steps.Stop();
    }

    private void OnResourceChanged(ResourceType type, int amount, int max)
    {
        if (type == ResourceType.Sugar && Preparing) Render();
    }

    private void OnBuilt(ChamberData chamber)
    {
        if (Preparing) Render();
    }

    private bool Preparing => goals.NextTarget && goals.NextTarget.Content == CellContent.FirstMushroom &&
                              goals.StepsToTarget == 0;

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
        if (!target) return goals.Area >= goals.TargetArea ? "군락 목표 달성" : "굴을 더 넓히세요";
        if (Preparing)
        {
            if (emergency && emergency.PendingSoldiers > 0)
                return $"여왕이 병정 {emergency.PendingSoldiers}마리 부화 중";
            if (emergency && !emergency.HasHarvested && food.GetResource(ResourceType.Sugar) == 0)
                return "일개미가 첫 당분을 운반 중";
            if (builder)
                foreach (var group in builder.Groups)
                    if (group.Capacity > 0 && group.Kind.ProteinCost == 0)
                        return group.Reinforce ? "병정 부화를 기다리세요" : "병정 부화를 재개하세요";
            return "빈 굴에 병정방을 지으세요";
        }
        if (target.Content == CellContent.Trilobite)
            return goals.StepsToTarget == 0 ? "병정을 보내 삼엽충 사냥" : $"첫 사냥 · 삼엽충까지 {steps.Value}칸";
        if (goals.StepsToTarget == 0) return $"{target.DisplayName} 처치하기";
        if (target.Content == CellContent.FirstMushroom)
            return $"금색 표식의 버섯방까지 {steps.Value}칸 굴착";
        return $"다음: {target.DisplayName} ({steps.Value}칸)";
    }
}
