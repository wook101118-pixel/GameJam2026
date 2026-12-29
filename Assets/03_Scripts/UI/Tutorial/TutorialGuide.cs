using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Only present in DevScene(Tutorial). Existing game systems still own every action.
public sealed class TutorialGuide : MonoBehaviour
{
    public RTSController controls;
    public ChamberBuilder builder;
    public ChamberData barracks;
    public TextMeshProUGUI chapter, story, instruction, marker;
    public UnityEngine.UI.Image progress;
    [Tooltip("Frame around the word Enter in the instruction")]
    public RectTransform enterKey;
    public Button advanceButton, leaveButton;

    [TextArea(2, 4)] public string[] narration =
    {
        "이 세계의 작은 구석, 풀잎 끝에 이슬이 맺히고 벌레들은 저마다의 아침을 맞습니다.\n덤불 아래에서 새로운 강자가 기지개를 켜고 있다는 것도 모른 채.",
        "첫 길을 낸 것은 힘센 턱도, 날카로운 발톱도 아니었습니다.\n흙 너머에서 풍겨 오는 달콤한 냄새를 따라, 작은 더듬이 한 쌍이 움직입니다.",
        "일개미들이 물어 온 흙 한 알에도 쓰임이 있습니다.\n어제까지 길을 막던 흙이, 오늘은 새 식구를 맞을 방의 벽이 됩니다.",
        "버섯에서 얻은 단물이 알을 품은 방으로 스며듭니다.\n고요하던 껍질 안쪽에서, 누군가 단단한 턱으로 첫 문을 두드립니다.",
        "갓 태어난 병정이 낯선 굴에 첫발을 내딛습니다.\n뒤따르는 발소리가 하나둘 포개지자, 작은 행렬에도 제법 무게가 실립니다.",
        "그 진동을 느낀 것은 개미들뿐만이 아니었습니다.\n얇은 흙벽 너머, 먼저 이 땅을 차지한 녀석이 몸을 일으킵니다.",
        "다시 덤불 위로 이슬 한 방울이 떨어집니다.\n그 짧은 사이, 땅속 지도의 한 귀퉁이는 개미들의 것이 되었습니다."
    };

    enum Step { Intro, Dig, Build, Hatch, Squad, Fight, End }
    static readonly string[] Titles = { "서막", "첫 굴", "병정방", "첫 병정", "부대 편성", "첫 전투", "튜토리얼 완료" };
    Step step;
    float since, nextCheck;
    TileContent[] tiles;
    Transform target;
    Camera view;
    RaidDirector raids;
    ResourceManager resources;
    AntData soldier;
    int sugar;
    readonly HudNumber soilCount = new();
    bool opened, collected, built, moved, won;
    Health opponent;
    ColonyDashboard dashboard;
    bool clicked;

    void Awake()
    {
        raids = FindAnyObjectByType<RaidDirector>();
        if (raids) raids.enabled = false;
    }

    void Start()
    {
        view = Camera.main;
        if (view && view.orthographic) view.orthographicSize = Mathf.Max(view.orthographicSize, 33f);
        dashboard = FindAnyObjectByType<ColonyDashboard>();
        advanceButton.onClick.AddListener(() => clicked = true);
        leaveButton.onClick.AddListener(Leave);
        tiles = FindObjectsByType<TileContent>(FindObjectsInactive.Exclude);
        resources = ResourceManager.Instance;
        sugar = resources.GetResource(ResourceType.Sugar);
        soldier = barracks.Prefab.GetComponent<BroodChamber>().Kind;
        builder.Built += OnBuilt;
        controls.SquadMoveOrdered += OnMove;
        resources.OnResourceChanged += OnBalance;
        foreach (var tile in tiles)
            if (IsMushroom(tile)) tile.GetComponent<HexTile>().Excavated += OnOpened;
        Show(Step.Intro);
    }

    void OnDestroy()
    {
        soilCount.Stop();
        if (raids) raids.enabled = true;
        if (builder) builder.Built -= OnBuilt;
        if (controls) controls.SquadMoveOrdered -= OnMove;
        if (resources) resources.OnResourceChanged -= OnBalance;
        if (tiles != null)
            foreach (var tile in tiles)
                if (tile && IsMushroom(tile)) tile.GetComponent<HexTile>().Excavated -= OnOpened;
        if (opponent) opponent.Died -= OnVictory;
    }

    void Leave()
    {
        if (!enabled) return;
        enabled = false;
        if (ColonySave.Current) ColonySave.Current.ReturnToTitle();
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(ColonySave.TitleScene);
        }
    }

    static bool IsMushroom(TileContent tile) =>
        tile.Content == CellContent.FirstMushroom || tile.Content == CellContent.Mushroom;

    void OnOpened() => opened = true;

    void RenderSoil()
    {
        if (step != Step.Build || built || resources.GetResource(ResourceType.ExcavatedSoil) >= barracks.SoilCost) return;
        instruction.text = DigKeys + $"굴착토 모으기   {soilCount.Value} / {barracks.SoilCost}";
    }

    void OnBalance(ResourceType type, int amount, int max)
    {
        if (type != ResourceType.Sugar) return;
        if (opened && amount > sugar) collected = true;
        sugar = amount;
    }

    void OnBuilt(ChamberData data) => built |= data == barracks;
    void OnVictory() => won = true;

    bool HasSoldier(int slot)
    {
        foreach (var unit in controls.Squads[slot])
            if (unit is SoldierController) return true;
        return false;
    }

    void OnMove(int slot)
    {
        if (step == Step.Squad && HasSoldier(slot)) moved = true;
    }

    void Show(Step value)
    {
        step = value;
        clicked = false;
        bool reading = value == Step.Intro || value == Step.End;
        if (builder.IsPlacing && value != Step.Build) builder.StopPlacing();
        if (reading) controls.Input.DisableInput();
        else controls.Input.EnableInput();
        dashboard.ShowLessonTools(!reading, value == Step.Build, value == Step.Squad || value == Step.Fight);
        advanceButton.interactable = reading;
        advanceButton.image.raycastTarget = reading;
        if (value == Step.End && raids) raids.enabled = false;
        if (value == Step.Fight && raids) raids.enabled = true;
        since = Time.unscaledTime;
        int i = (int)value;
        chapter.text = i >= 1 && i <= 5 ? $"0{i}   /   {Titles[i]}" : Titles[i];
        story.text = narration[i];
        progress.fillAmount = Mathf.Min(i / 5f, 1);
        nextCheck = 0;
        target = null;
        instruction.text = value == Step.Intro ? "Enter   첫 굴 파기" :
                           value == Step.End ? (ColonySave.IsTutorialReplay ? "Enter   메인 메뉴로" : "Enter   새 군락 시작") : "";
        if (value == Step.End)
            story.text = ColonySave.IsTutorialReplay ? "연습을 마쳤습니다. 기존 군락은 그대로 보존됩니다."
                            : "연습을 마쳤습니다. 이제 새 둥지에서 시작합니다.\n본편은 30초마다 자동으로 저장됩니다.";
        PlaceEnterKey();
    }

    void PlaceEnterKey()
    {
        const string key = "Enter";
        int start = instruction.text.IndexOf(key, System.StringComparison.Ordinal);
        enterKey.gameObject.SetActive(start >= 0);
        if (start < 0) return;
        instruction.ForceMeshUpdate();
        var letters = instruction.textInfo.characterInfo;
        Vector2 min = letters[start].bottomLeft;
        Vector2 max = new Vector2(letters[start + key.Length - 1].topRight.x, letters[start].topRight.y);
        enterKey.anchoredPosition = instruction.rectTransform.anchoredPosition + (min + max) / 2f;
        enterKey.sizeDelta = max - min + new Vector2(26f, 18f);
    }

    void Update()
    {
        if (Time.timeScale == 0) return;
        float elapsed = Time.unscaledTime - since;
        // Space pauses the game.
        bool advance = clicked || (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame);
        clicked = false;
        if (step == Step.End)
        {
            if (advance || elapsed >= 7f)
            {
                enabled = false;
                ColonySave.FinishTutorial();
            }
            return;
        }

        if (step == Step.Intro)
        {
            if (advance) Show(Step.Dig);
            return;
        }
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.2f;
        target = null;
        bool ready = elapsed >= 4 || advance;
        switch (step)
        {
            case Step.Dig:
                if (collected && ready) Show(Step.Build);
                else if (opened) instruction.text = collected ? "버섯의 당분이 저장되었습니다." : "일개미가 버섯의 당분을 둥지로 나를 때까지 기다리세요.";
                else GuideDig(false);
                break;
            case Step.Build:
                int soil = resources.GetResource(ResourceType.ExcavatedSoil);
                if (built && ready) Show(Step.Hatch);
                else if (built) instruction.text = "병정방이 완성되었습니다.";
                else if (builder.CanUseStarter(barracks))
                    instruction.text = $"{barracks.DisplayName} 선택   >   여왕 주변 빈칸에 무료 건설";
                else if (soil < barracks.SoilCost)
                {
                    soilCount.Set(soil, RenderSoil);
                    RenderSoil();
                }
                else instruction.text = $"아래 건설 탭에서 {barracks.DisplayName} 선택   >   파낸 빈칸을 좌클릭";
                break;
            case Step.Hatch:
                if (controls.UnitList.Exists(u => u is SoldierController))
                {
                    instruction.text = "첫 병정개미가 태어났습니다.";
                    if (ready) Show(Step.Squad);
                }
                else if (elapsed > soldier.HatchSeconds + 1 && sugar < soldier.SugarCost) GuideDig(false);
                else instruction.text = $"당분 {soldier.SugarCost}개를 쓰면 {soldier.HatchSeconds:0.#}초 뒤 자동으로 부화합니다. 잠시 기다리세요.";
                break;
            case Step.Squad:
                if (moved && ready) { Show(Step.Fight); break; }
                int slot = 0;
                while (slot < SquadRoster.SlotCount && !HasSoldier(slot)) slot++;
                if (slot < SquadRoster.SlotCount)
                    instruction.text = $"{slot}번 부대를 선택하고 열린 길을 우클릭해 이동하세요.";
                else
                {
                    var ant = controls.UnitList.Find(u => u is SoldierController);
                    if (ant) target = ant.transform;
                    if (ant) instruction.text = "병정개미 좌클릭 (Shift + 클릭으로 여러 마리 선택)   >   Ctrl + 1 또는 Ctrl + 1번 칸 클릭";
                    else if (sugar < soldier.SugarCost) GuideDig(false);
                    else instruction.text = "새 병정개미가 부화할 때까지 기다리세요.";
                }
                break;
            case Step.Fight:
                if (won && ready) { Show(Step.End); break; }
                if (won) { instruction.text = "첫 전투에서 승리했습니다."; break; }
                if (!opponent)
                    foreach (var hp in Health.Active)
                    {
                        if (hp.Team != Team.Wild || !hp.IsAlive || !hp.TryGetComponent(out Enemy enemy)
                            || enemy.Data.Content != CellContent.SoilBeetle) continue;
                        opponent = hp;
                        hp.Died += OnVictory;
                        break;
                    }
                if (opponent) target = opponent.transform;
                if (target) instruction.text = "부대 번호를 누르고 적 근처로 우클릭하세요. 사정거리에 들면 자동 공격합니다.";
                else GuideDig(true);
                break;
        }
    }

    const string DigKeys = "흙 좌클릭 또는 드래그   >   ";

    // Point at the exposed wall nearest the room, never deep inside solid rock.
    void GuideDig(bool fight)
    {
        TileContent goal = null;
        foreach (var tile in tiles)
        {
            if (!tile.isActiveAndEnabled || tile.IsSealed) continue;
            if (fight ? tile.Content != CellContent.SoilBeetle : !IsMushroom(tile)) continue;
            goal = tile;
            if (fight || tile.Content == CellContent.FirstMushroom) break;
        }
        if (goal)
        {
            float best = float.PositiveInfinity;
            foreach (var tile in tiles)
            {
                if (!tile.isActiveAndEnabled || !tile.IsRevealed || tile.IsSealed || (!fight && tile.IsKnownDanger)) continue;
                float distance = (tile.transform.position - goal.transform.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                target = tile.transform;
            }
        }
        instruction.text = fight
            ? DigKeys + "빨간 느낌표 입구를 열고 병정들을 보내세요."
            : "표시된 흙을 클릭해 버섯방까지 굴을 파세요. 다시 누르면 취소됩니다.";
    }

    void LateUpdate()
    {
        bool visible = target && target.gameObject.activeInHierarchy && view;
        marker.gameObject.SetActive(visible);
        if (!visible) return;
        Vector3 point = target.position;
        if (target.TryGetComponent(out Collider body)) point = body.bounds.center + Vector3.up * body.bounds.extents.y;
        Vector3 screen = view.WorldToScreenPoint(point);
        float scale = marker.canvas.scaleFactor;
        screen.y += (30 + 5 * Mathf.Sin(Time.unscaledTime * 4)) * scale;
        var safe = new Vector2(Mathf.Clamp(screen.x, 45 * scale, Screen.width - 45 * scale),
                              Mathf.Clamp(screen.y, 460 * scale, Screen.height - 45 * scale));
        Vector2 offset = (Vector2)screen - safe;
        bool outside = offset.sqrMagnitude > 1;
        marker.rectTransform.localRotation = outside
            ? Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.down, offset)) : Quaternion.identity;
        if (outside)
        {
            instruction.text = "화면을 표시 방향으로 옮기거나 마우스 휠로 축소하세요.";
        }
        screen.x = safe.x;
        screen.y = safe.y;
        screen.z = 0;
        marker.rectTransform.position = screen;
    }
}
