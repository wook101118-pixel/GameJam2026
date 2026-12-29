using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The cards follow the actual chamber groups. The same selection is used by
// unit clicks, drag selection, keyboard shortcuts and the tactical map.
public sealed class GroupPanel : MonoBehaviour
{
    [Header("Ants to choose from")]
    [SerializeField] private Button workers;
    [SerializeField, Tooltip("One group each. More groups go to the next page")]
    private Button[] cards;
    [SerializeField] private Button previous;
    [SerializeField] private Button next;
    [SerializeField, Tooltip("Shown instead of the cards while there are no groups")]
    private TextMeshProUGUI workerActivity;

    [Header("Orders. Hidden buttons leave their space to the others")]
    [SerializeField] private TextMeshProUGUI detail;
    [SerializeField] private Button action;
    [SerializeField] private Button gather;
    [SerializeField] private Button rally;
    [SerializeField] private Button recall;
    [SerializeField] private Button hatch;

    private TextMeshProUGUI[] names;
    private int[] counts;
    private int[] capacities;
    private AntGroup[] displayed;
    private RTSController rts;
    private ChamberBuilder builder;
    private FoodTaskManager food;
    private AntTaskManager digging;
    private AntGroup current;
    private int page;
    private int lastWorkers = -1;
    private int lastPending = -1;
    private int lastCarrying = -1;
    private int lastDigging = -1;
    private bool lastPlacing;
    private float nextUpdate;
    private AntGroup previousGroup;
    private Vector3? lastMarker;
    private int lastHatch = -1;
    private bool lastProduction;

    private void Awake()
    {
        rts = FindAnyObjectByType<RTSController>();
        builder = rts.GetComponent<ChamberBuilder>();
        digging = rts.GetComponent<AntTaskManager>();
        food = rts.GetComponent<FoodTaskManager>();
        names = new TextMeshProUGUI[cards.Length];
        counts = new int[cards.Length];
        capacities = new int[cards.Length];
        displayed = new AntGroup[cards.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            int slot = i;
            names[i] = cards[i].GetComponentInChildren<TextMeshProUGUI>();
            cards[i].onClick.AddListener(() => SelectGroup(slot));
        }
        workers.onClick.AddListener(SelectWorkers);
        previous.onClick.AddListener(() => ChangePage(-1));
        next.onClick.AddListener(() => ChangePage(1));
        action.onClick.AddListener(ToggleAction);
        gather.onClick.AddListener(ToggleGather);
        rally.onClick.AddListener(() => { if (current != null) rts.SelectGroup(current, true); });
        recall.onClick.AddListener(Recall);
        hatch.onClick.AddListener(() =>
        {
            if (current != null) current.Reinforce = !current.Reinforce;
            Refresh();
        });
    }

    // All starting units exist after the RTS controller has finished Awake.
    private void Start() => Refresh();

    private void SelectWorkers()
    {
        current = null;
        rts.SelectWorkers();
        Refresh();
    }

    private void SelectGroup(int slot)
    {
        if (slot >= displayed.Length || displayed[slot] == null) return;
        current = displayed[slot];
        rts.SelectGroup(current, false);
        Refresh();
    }

    private void ChangePage(int step)
    {
        page += step;
        Refresh();
    }

    private void ToggleAction()
    {
        if (current == null) digging.SetDigging(!digging.DiggingEnabled);
        else current.SetAttack(!current.AttackEnabled);
        Refresh();
    }

    private void ToggleGather()
    {
        if (current == null) food.SetWorkersGather(!food.WorkersGather);
        else
        {
            current.SetGather(!current.GatherEnabled);
            if (current.GatherEnabled && !current.Marker.HasValue)
                Colony.Instance.Announce("집결 지점 주변의 식량을 채집합니다");
        }
        Refresh();
    }

    private void Recall()
    {
        if (current == null) return;
        rts.SelectGroup(current, false);
        current.SetMarker(FindAnyObjectByType<UndergroundHexMap>().CellToWorld(default));
        Refresh();
    }

    private void Update()
    {
        if (!rts.isActiveAndEnabled) return;
        var keyboard = Keyboard.current;
        if (keyboard != null && Time.timeScale > 0f && !rts.Input.CtrlPressed && !keyboard.altKey.isPressed)
        {
            // A saved squad takes its digit over.
            if (keyboard.digit1Key.wasPressedThisFrame && rts.Squads[1].Count == 0) SelectWorkers();
            if (keyboard.digit2Key.wasPressedThisFrame && rts.Squads[2].Count == 0) SelectGroup(0);
            if (keyboard.digit3Key.wasPressedThisFrame && rts.Squads[3].Count == 0) SelectGroup(1);
            if (keyboard.digit4Key.wasPressedThisFrame && rts.Squads[4].Count == 0) SelectGroup(2);
        }
        if (Time.unscaledTime < nextUpdate) return;
        nextUpdate = Time.unscaledTime + 0.12f;
        Refresh();
    }

    private void Refresh()
    {
        int groupCount = builder.Groups.Count;
        int pageCount = Mathf.Max(1, Mathf.CeilToInt(groupCount / (float)cards.Length));
        page = Mathf.Clamp(page, 0, pageCount - 1);
        previous.gameObject.SetActive(pageCount > 1);
        next.gameObject.SetActive(pageCount > 1);
        previous.interactable = page > 0;
        next.interactable = page < pageCount - 1;
        workerActivity.gameObject.SetActive(groupCount == 0);
        int workerCount = 0;
        int carrying = 0;
        int working = 0;
        AntGroup selected = null;
        bool selectedWorkers = false;
        foreach (var unit in rts.UnitList)
        {
            if (unit is AntController worker)
            {
                workerCount++;
                if (worker.State == EAntState.Carry) carrying++;
                if (worker.State == EAntState.Dig) working++;
                if (worker.IsSelected) selectedWorkers = true;
            }
            else if (unit.IsSelected && unit.Group != null) selected = unit.Group;
        }
        if (selected != null) current = selected;
        else if (selectedWorkers || (current != null && !builder.Groups.Contains(current))) current = null;
        if (lastWorkers != workerCount)
        {
            workers.GetComponentInChildren<TextMeshProUGUI>().text = $"1  일개미  {workerCount}";
            lastWorkers = workerCount;
        }
        HudStyle.SetState(workers, current == null, HudStyle.Mint);
        for (int i = 0; i < cards.Length; i++)
        {
            int index = page * cards.Length + i;
            var group = index < groupCount ? builder.Groups[index] : null;
            cards[i].gameObject.SetActive(group != null);
            if (group != null)
            {
                if (displayed[i] != group || counts[i] != group.Members.Count || capacities[i] != group.Capacity)
                {
                    counts[i] = group.Members.Count;
                    capacities[i] = group.Capacity;
                    string count = group.Capacity > 0 ? $"{counts[i]}/{group.Capacity}" : $"{counts[i]}마리";
                    names[i].text = $"{i + 2}  {group.Kind.DisplayName}\n{count}";
                }
                HudStyle.SetState(cards[i], group == current, group.Tint);
            }
            displayed[i] = group;
        }

        bool isWorker = current == null;
        bool attack = isWorker ? digging.DiggingEnabled : current.AttackEnabled;
        bool collecting = isWorker ? food.WorkersGather : current.GatherEnabled;
        var label = action.GetComponentInChildren<TextMeshProUGUI>();
        string title = isWorker ? "굴착" : "전투";
        if (label.text != title) label.text = title;
        HudStyle.SetState(action, attack, isWorker ? HudStyle.Mint : HudStyle.Coral);
        HudStyle.SetState(gather, collecting, HudStyle.Gold);
        rally.gameObject.SetActive(!isWorker);
        recall.gameObject.SetActive(!isWorker);
        rally.interactable = recall.interactable = !isWorker && current.Members.Count > 0;
        HudStyle.SetState(rally, rts.IsPlacingMarker, HudStyle.Mint);
        bool hasChamber = !isWorker && current.Capacity > 0;
        hatch.gameObject.SetActive(hasChamber);
        if (hasChamber) HudStyle.SetState(hatch, current.Reinforce, HudStyle.Mint);
        if (isWorker)
        {
            if (lastPending != digging.PendingCount || lastCarrying != carrying || lastDigging != working ||
                lastPlacing || previousGroup != null)
            {
                detail.text = $"굴착 {working}   운반 {carrying}\n대기 중인 칸 {digging.PendingCount}";
                workerActivity.text = "굴착할 칸을 클릭하거나 드래그하세요";
            }
            lastPending = digging.PendingCount;
            lastCarrying = carrying;
            lastDigging = working;
        }
        else
        {
            int percent = -1;
            foreach (var chamber in builder.Chambers)
                if (chamber.TryGetComponent(out BroodChamber brood) && brood.Group == current && brood.IsHatching)
                    percent = Mathf.Max(percent, brood.HatchPercent);
            if (previousGroup != current || lastPlacing != rts.IsPlacingMarker || lastMarker != current.VisibleMarker ||
                lastHatch != percent || current.Reinforce != lastProduction)
            {
                string status = rts.IsPlacingMarker ? "통로를 클릭하세요" : current.VisibleMarker.HasValue ? "집결 명령" : "대기 중";
                string production = percent >= 0 ? $"부화 {percent}%" : !current.Reinforce ? "부화 중지" : "우클릭으로 이동";
                detail.text = $"편대 {current.Number}  {status}\n{production}";
                lastHatch = percent;
                lastProduction = current.Reinforce;
            }
            lastMarker = current.VisibleMarker;
        }
        previousGroup = current;
        lastPlacing = rts.IsPlacingMarker;
    }
}
