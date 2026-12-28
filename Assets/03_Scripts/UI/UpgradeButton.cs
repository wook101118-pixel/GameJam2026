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
    }

    private void Refresh()
    {
        int nextLevel = Colony.Instance.LevelOf(kind) + 1;
        text.text = $"{kind.DisplayName} 강화 {nextLevel}\n단백질 {Colony.Instance.UpgradeCostOf(kind)}";
    }
}
