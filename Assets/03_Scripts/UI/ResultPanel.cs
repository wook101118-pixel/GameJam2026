using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Opens when the queen dies or the last boss is defeated.
public class ResultPanel : MonoBehaviour
{
    [SerializeField]
    private CellContent lastBoss = CellContent.ArmoredBeetle;
    [SerializeField]
    private GameObject panel;
    [SerializeField]
    private TextMeshProUGUI text;
    [SerializeField]
    private Button restartButton;
    [SerializeField, Tooltip("Only shown after a victory")]
    private Button continueButton;

    private void Start()
    {
        panel.SetActive(false);
        restartButton.onClick.AddListener(Restart);
        continueButton.onClick.AddListener(() => panel.SetActive(false));

        FindAnyObjectByType<Queen>().Health.Died += OnQueenDied;
        Colony.Instance.BossDefeated += OnBossDefeated;
    }

    private void OnQueenDied()
    {
        FindAnyObjectByType<RTSController>().enabled = false;
        Open("여왕이 죽었습니다", false);
    }

    private void OnBossDefeated()
    {
        if (Colony.Instance.IsBossDefeated(lastBoss)) Open("모든 보스를 물리쳤습니다!", true);
    }

    private void Open(string message, bool canContinue)
    {
        text.text = message;
        continueButton.gameObject.SetActive(canContinue);
        panel.SetActive(true);
    }

    private static void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().path);
}
