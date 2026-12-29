using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows what waits in a boss room before it is dug out. The game stands still while it is open.
public class BossConfirmPanel : MonoBehaviour
{
    [SerializeField]
    private GameObject panel;
    [SerializeField]
    private TextMeshProUGUI nameText;
    [SerializeField]
    private TextMeshProUGUI patternText;
    [SerializeField]
    private Button digButton;
    [SerializeField]
    private Button cancelButton;

    private RTSController rts;
    private Action confirmed;
    private float previousTimeScale;
    public bool IsOpen => confirmed != null;

    private void Awake()
    {
        rts = FindAnyObjectByType<RTSController>();
        panel.SetActive(false);
        digButton.onClick.AddListener(Confirm);
        cancelButton.onClick.AddListener(Close);
    }

    private void OnEnable() => rts.SelectionCanceled += Close;

    private void OnDisable()
    {
        rts.SelectionCanceled -= Close;
        Close();
    }

    public void Ask(EnemyData boss, Action onConfirmed)
    {
        if (confirmed == null) previousTimeScale = Time.timeScale;
        confirmed        = onConfirmed;
        nameText.text    = boss.DisplayName;
        nameText.color   = boss.NameColor;
        patternText.text = $"체력 {boss.Combat.maxHealth}   공격력 {boss.Combat.attackDamage}\n\n{boss.Pattern}";
        panel.SetActive(true);
        Time.timeScale = 0f;
    }

    private void Confirm()
    {
        Action action = confirmed;
        Close();
        action?.Invoke();
    }

    private void Close()
    {
        if (confirmed == null) return;

        confirmed = null;
        panel.SetActive(false);
        Time.timeScale = previousTimeScale;
    }
}
