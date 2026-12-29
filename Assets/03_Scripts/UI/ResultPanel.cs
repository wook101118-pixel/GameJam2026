using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Opens when the queen dies or every goal is reached.
public class ResultPanel : MonoBehaviour
{
    [SerializeField]
    private GameObject panel;
    [SerializeField]
    private TextMeshProUGUI text;
    [SerializeField]
    private Button restartButton;
    [SerializeField, Tooltip("Only shown after a victory")]
    private Button continueButton;
    public bool IsOpen => panel.activeSelf;

    private void Start()
    {
        panel.SetActive(false);
        restartButton.onClick.AddListener(Restart);
        continueButton.onClick.AddListener(() => panel.SetActive(false));

        FindAnyObjectByType<Queen>().Health.Died += OnQueenDied;
        FindAnyObjectByType<ColonyGoals>().Completed += () => Open("모든 목표를 이루었습니다!", true);
    }

    private void OnQueenDied()
    {
        FindAnyObjectByType<RTSController>().enabled = false;
        Open("여왕이 죽었습니다", false);
    }

    private void Open(string message, bool canContinue)
    {
        text.text = message;
        continueButton.gameObject.SetActive(canContinue);
        if (!canContinue)
        {
            var restart = (RectTransform)restartButton.transform;
            restart.anchoredPosition = new Vector2(0f, restart.anchoredPosition.y);
        }
        panel.SetActive(true);
    }

    private static void Restart()
    {
        ColonySave.Restart();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }
}
