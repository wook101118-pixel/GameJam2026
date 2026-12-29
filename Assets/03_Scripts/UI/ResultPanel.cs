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
        bool hasEnding = gameObject.scene.name == ColonySave.GameScene;
        if (hasEnding)
            continueButton.GetComponentInChildren<TextMeshProUGUI>(true).text = "엔딩 보기";
        continueButton.onClick.AddListener(() =>
        {
            if (!hasEnding) { panel.SetActive(false); return; }
            continueButton.interactable = restartButton.interactable = false;
            ColonyEnding.Begin(FindAnyObjectByType<UndergroundHexMap>());
        });

        FindAnyObjectByType<Queen>().Health.Died += OnQueenDied;
        var goals = FindAnyObjectByType<ColonyGoals>();
        void Victory()
        {
            if (hasEnding) Time.timeScale = 0;
            Open("모든 목표를 이루었습니다!", true);
        }
        goals.Completed += Victory;
        if (goals.IsCompleted) Victory();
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
