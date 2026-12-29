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
        int nextLevel = Colony.Instance.LevelOf(kind) + 1;
        text.text = $"{kind.DisplayName}  {nextLevel}단계\n단백질 {Colony.Instance.UpgradeCostOf(kind)}";
    }
}
