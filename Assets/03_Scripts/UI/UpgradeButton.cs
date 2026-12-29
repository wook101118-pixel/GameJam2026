using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Buys the next level for one kind of ant.
[RequireComponent(typeof(Button))]
public class UpgradeButton : MonoBehaviour
{
    [SerializeField]
    private AntData kind;
    [SerializeField]
    private TextMeshProUGUI text;

    private readonly HudNumber level = new();
    private readonly HudNumber cost = new();

    private void Start()
    {
        GetComponent<Button>().onClick.AddListener(Buy);
        Refresh();
    }

    private void Buy()
    {
        if (Colony.Instance.TryUpgrade(kind)) Refresh();
        else Colony.Instance.Announce("강화에 필요한 단백질이 부족합니다");
    }

    private void Refresh()
    {
        level.Set(Colony.Instance.LevelOf(kind) + 1, Render);
        cost.Set(Colony.Instance.UpgradeCostOf(kind), Render);
    }

    private void Render() => text.text = $"{kind.DisplayName}  {level.Value}단계\n단백질 {cost.Value}";

    private void OnDestroy()
    {
        level.Stop();
        cost.Stop();
    }
}
