using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Subscribe before ColonyGoals.Start checks a restored colony.
[DefaultExecutionOrder(-50)]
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

    private Button titleButton;
    private ColonyGoals goals;
    private RTSController rts;
    private CameraController cameraControl;
    private ColonySave session;
    private Health queen;
    private float priorSpeed;
    private bool cameraEnabled, saveOnExit;

    private void Start()
    {
        panel.SetActive(false);
        titleButton = Instantiate(restartButton, panel.transform);
        titleButton.name = "ReturnToTitle";
        titleButton.onClick.AddListener(ReturnToTitle);
        restartButton.onClick.AddListener(Restart);
        if (gameObject.scene.name == ColonySave.GameScene)
        {
            continueButton.GetComponentInChildren<TMP_Text>(true).text = "엔딩 보기";
            continueButton.onClick.AddListener(WatchEnding);
        }
        else continueButton.onClick.AddListener(Continue);

        rts = FindAnyObjectByType<RTSController>();
        cameraControl = Camera.main.GetComponent<CameraController>();
        queen = FindAnyObjectByType<Queen>().Health;
        goals = FindAnyObjectByType<ColonyGoals>();
        queen.Died += OnQueenDied;
        goals.Completed += OnVictory;
    }

    private void OnDestroy()
    {
        if (queen) queen.Died -= OnQueenDied;
        if (goals) goals.Completed -= OnVictory;
    }

    private void Update()
    {
        if (IsOpen && GameKeys.Pressed(GameKeys.Action.Title)) ReturnToTitle();
    }

    private void OnQueenDied() => Open(false);
    private void OnVictory() => Open(true);

    private void Open(bool victory)
    {
        if (IsOpen) return;
        // A hit queued in this frame can land even after the clock stops.
        if (victory) queen.DamageBlocked = true;
        priorSpeed = Time.timeScale;
        cameraEnabled = cameraControl.enabled;
        session = ColonySave.Current ? ColonySave.Current : FindAnyObjectByType<ColonySave>();
        saveOnExit = victory && ColonySave.Current && gameObject.scene.name == ColonySave.GameScene;
        if (session) session.MenuOpen = true;
        Time.timeScale = 0f;
        cameraControl.enabled = false;
        rts.Input.DisableInput();
        EventSystem.current?.SetSelectedGameObject(null);

        var raid = FindAnyObjectByType<RaidDirector>();
        string heading = victory ? "<color=#F4BF60>군락의 승리</color>" : "<color=#FFA78A>여왕이 죽었습니다</color>";
        string waves = raid && raid.enabled ? $"      습격  {raid.RaidNumber - 1}회" : "";
        text.rectTransform.sizeDelta = new Vector2(1200f, 220f);
        text.rectTransform.anchoredPosition = new Vector2(0f, 100f);
        text.text = $"{heading}\n<size=34><color=#F1E7CD>굴  {goals.Area}칸      보스  {goals.DefeatedBosses}/{goals.BossCount}{waves}</color></size>";
        panel.GetComponent<Image>().color = new Color32(12, 18, 19, 224);

        continueButton.gameObject.SetActive(victory);
        Style(restartButton, victory ? -304 : -152, !victory);
        if (victory) Style(continueButton, 0, true);
        Style(titleButton, victory ? 304 : 152, false);
        titleButton.GetComponentInChildren<TMP_Text>(true).text = saveOnExit ? "저장 후 메뉴" : "메인 메뉴";
        transform.SetAsLastSibling();
        panel.SetActive(true);
    }

    private static void Style(Button button, float x, bool primary)
    {
        ((RectTransform)button.transform).anchoredPosition = new Vector2(x, -100f);
        button.image.color = primary ? new Color32(244, 191, 96, 255) : new Color32(68, 76, 74, 255);
        button.GetComponentInChildren<TMP_Text>(true).color = primary ? new Color32(31, 27, 19, 255) : new Color32(255, 255, 255, 255);
    }

    private void WatchEnding()
    {
        continueButton.interactable = restartButton.interactable = titleButton.interactable = false;
        ColonyEnding.Begin(FindAnyObjectByType<UndergroundHexMap>());
    }

    private void Continue()
    {
        panel.SetActive(false);
        queen.DamageBlocked = false;
        if (session) session.MenuOpen = false;
        cameraControl.enabled = cameraEnabled;
        rts.Input.EnableInput();
        Time.timeScale = priorSpeed;
    }

    private void ReturnToTitle()
    {
        if (saveOnExit && !session.Save())
        {
            titleButton.GetComponentInChildren<TMP_Text>().text = "저장 실패 · 재시도";
            return;
        }
        if (session) session.ReturnToTitle();
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(ColonySave.TitleScene);
        }
    }

    private static void Restart()
    {
        ColonySave.Restart();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }
}
