using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Connects the buttons of the UI_Colony prefab to the game.
// It never moves anything: change the layout in the prefab.
public sealed class ColonyDashboard : MonoBehaviour
{
    [Header("Time")]
    [SerializeField] private Button pause;
    [SerializeField] private Button speed;

    [Header("Only shown when the scene has a surface map")]
    [SerializeField] private Button level;
    [SerializeField] private Button foraging;

    [Header("Map")]
    [SerializeField] private ColonyMap map;
    [SerializeField] private Button queenButton;
    [SerializeField] private Button goalButton;
    [SerializeField] private Button mapZoom;

    [Header("Construction")]
    [SerializeField] private Button buildTab;
    [SerializeField] private Button upgradeTab;
    [SerializeField] private GameObject build;
    [SerializeField] private GameObject upgrades;
    [SerializeField] private TextMeshProUGUI hint;
    [SerializeField, Tooltip("Multiplied with the color of the open tab. White leaves it unchanged")]
    private Color openTabTint = new Color(1f, 1f, 1f, 0f);
    [SerializeField, Tooltip("Shown under the open tab")]
    private GameObject buildUnderline;
    [SerializeField] private GameObject upgradeUnderline;

    [Header("Dialogs")]
    [SerializeField] private BossConfirmPanel boss;
    [SerializeField] private ResultPanel result;

    private RTSController rts;
    private ChamberBuilder builder;
    private CameraController cameraControl;
    private ColonyGoals goals;
    private Queen queen;
    private FoodTaskManager food;
    private bool hasSurface;
    private float playSpeed = 1f;
    private bool paused;
    private bool showingUpgrades;
    private bool tutorial;
    private Color buildTabColor;
    private Color upgradeTabColor;

    private void Awake()
    {
        rts = FindAnyObjectByType<RTSController>();
        builder = rts.GetComponent<ChamberBuilder>();
        food = rts.GetComponent<FoodTaskManager>();
        cameraControl = Camera.main.GetComponent<CameraController>();
        goals = FindAnyObjectByType<ColonyGoals>();
        queen = FindAnyObjectByType<Queen>();

        pause.onClick.AddListener(TogglePause);
        speed.onClick.AddListener(CycleSpeed);

        hasSurface = SurfaceWorld.Instance;
        level.gameObject.SetActive(hasSurface);
        foraging.gameObject.SetActive(hasSurface);
        level.onClick.AddListener(SwitchMap);
        foraging.onClick.AddListener(() => food.SetSurfaceGather(!food.SurfaceGather));

        map.Initialize(FindAnyObjectByType<UndergroundHexMap>(), builder, rts);
        queenButton.onClick.AddListener(FocusOnQueen);
        goalButton.onClick.AddListener(() =>
        {
            if (goals.NextTarget) cameraControl.FocusOn(goals.NextTarget.transform.position);
        });
        mapZoom.onClick.AddListener(map.ToggleZoom);

        buildTabColor = buildTab.image.color;
        upgradeTabColor = upgradeTab.image.color;
        buildTab.onClick.AddListener(() => ShowUpgrades(false));
        upgradeTab.onClick.AddListener(() => ShowUpgrades(true));
        ShowUpgrades(false);
    }

    public void ShowLessonTools(bool gathering, bool building, bool commanding)
    {
        tutorial = true;
        GetComponentInChildren<ResourceHud>(true).gameObject.SetActive(gathering);
        GetComponentInChildren<StatusHud>(true).gameObject.SetActive(gathering);
        GetComponentInChildren<GroupPanel>(true).gameObject.SetActive(commanding);
        pause.gameObject.SetActive(gathering);
        speed.gameObject.SetActive(gathering);
        map.transform.parent.gameObject.SetActive(false);
        build.transform.parent.gameObject.SetActive(building);
        upgradeTab.gameObject.SetActive(false);
    }

    private void FocusOnQueen()
    {
        if (queen) cameraControl.FocusOn(queen.transform.position);
    }

    private void SwitchMap()
    {
        builder.StopPlacing();
        cameraControl.SetSurface(!cameraControl.IsSurface);
    }

    private void ShowUpgrades(bool value)
    {
        showingUpgrades = value;
        if (value) builder.StopPlacing();
        build.SetActive(!value);
        upgrades.SetActive(value);
        buildUnderline.SetActive(!value);
        upgradeUnderline.SetActive(value);
        buildTab.image.color = value ? buildTabColor : buildTabColor * openTabTint;
        upgradeTab.image.color = value ? upgradeTabColor * openTabTint : upgradeTabColor;
    }

    private void TogglePause()
    {
        if (boss.IsOpen || result.IsOpen) return;
        paused = !paused;
        ApplySpeed();
    }

    private void CycleSpeed()
    {
        if (boss.IsOpen || result.IsOpen) return;
        playSpeed = playSpeed == 1f ? 2f : playSpeed == 2f ? 3f : 1f;
        paused = false;
        ApplySpeed();
    }

    private void ApplySpeed()
    {
        Time.timeScale = paused ? 0f : playSpeed;
        pause.GetComponentInChildren<TextMeshProUGUI>().text = paused ? "계속" : "일시정지";
        speed.GetComponentInChildren<TextMeshProUGUI>().text = $"{playSpeed:0}배속";
    }

    private void Update()
    {
        if (GamePauseMenu.IsOpen || (tutorial && !pause.gameObject.activeSelf)) return;
        if (!rts.isActiveAndEnabled || boss.IsOpen || result.IsOpen) return;
        goalButton.interactable = goals.NextTarget;
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (GameKeys.Pressed(GameKeys.Action.Pause)) TogglePause();
            if (GameKeys.Pressed(GameKeys.Action.Map))
            {
                if (hasSurface) SwitchMap();
                else map.ToggleZoom();
            }
            if (GameKeys.Pressed(GameKeys.Action.Queen)) FocusOnQueen();
        }
        if (hasSurface)
        {
            var label = level.GetComponentInChildren<TextMeshProUGUI>();
            string destination = (cameraControl.IsSurface ? "지하 보기" : "지상 보기") + $" [{GameKeys.Get(GameKeys.Action.Map)}]";
            if (label.text != destination) label.text = destination;
            bool collecting = food.SurfaceGather;
            string status = collecting ? $"지상 채집  {food.SurfaceWorkers}마리" : "지상 채집 꺼짐";
            var count = foraging.GetComponentInChildren<TextMeshProUGUI>();
            if (count.text != status) count.text = status;
        }
        string description = cameraControl.IsSurface ? "굴 입구를 통해 먹이를 지하로 운반합니다"
            : builder.CanUseStarter(builder.Placing) ? "여왕 주변 6칸 중 한 곳에 무료 건설"
            : builder.IsPlacing ? "빈 굴을 클릭해 건설   ·   Shift 연속 건설   ·   우클릭 취소"
            : showingUpgrades ? $"다음 부화부터 능력치 +{Colony.StrengthPerLevel:P0}씩"
            : tutorial ? "병정방을 선택하세요"
            : builder.FreeStarterAvailable ? "여왕 옆 일개미방 1회 건설 무료" : "빈칸에 방을 지으세요";
        if (hint.text != description) hint.text = description;
    }

    private void OnDestroy()
    {
        if (paused || playSpeed != 1f) Time.timeScale = 1f;
    }
}
