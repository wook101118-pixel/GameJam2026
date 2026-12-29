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
    [SerializeField, Min(0)] private float introSeconds = 4f;
    private bool expanded = true;

    private ColonyGoals goals;

    private void Start()
    {
        goals = FindAnyObjectByType<ColonyGoals>();
        goals.Changed += Refresh;
        Refresh();
        if (questHeader)
        {
            questHeader.gameObject.SetActive(false);
            questHeader.onClick.AddListener(Toggle);
            Invoke(nameof(Dock), introSeconds);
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
        if (questHeader) questHeader.onClick.RemoveListener(Toggle);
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
