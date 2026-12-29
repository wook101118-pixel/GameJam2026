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
    [SerializeField, Tooltip("Turns fighting on and off. Workers dig and gather on their own")]
    private Button action;
    [SerializeField] private Button rally;
    [SerializeField] private Button recall;
    [SerializeField] private Button hatch;

    [Header("Look of the cards")]
    [SerializeField] private Sprite normalCard;
    [SerializeField, Tooltip("The card whose orders are shown")]
    private Sprite selectedCard;

    private TextMeshProUGUI[] names;
    private HudNumber[] counts;
    private TextMeshProUGUI workersText;
    private readonly HudNumber workerTotal = new();
    private readonly HudNumber digging = new();
    private readonly HudNumber carrying = new();
    private readonly HudNumber pending = new();
    private int[] capacities;
    private AntGroup[] displayed;
    private RTSController rts;
    private ChamberBuilder builder;
    private AntTaskManager digTasks;
    private AntGroup current;
    private int page;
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
        digTasks = rts.GetComponent<AntTaskManager>();
        workersText = workers.GetComponentInChildren<TextMeshProUGUI>();
        workerActivity.text = "굴착할 칸을 클릭하거나 드래그하세요";
        names = new TextMeshProUGUI[cards.Length];
        counts = new HudNumber[cards.Length];
        capacities = new int[cards.Length];
        displayed = new AntGroup[cards.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            int slot = i;
            counts[i] = new HudNumber();
            names[i] = cards[i].GetComponentInChildren<TextMeshProUGUI>();
            cards[i].onClick.AddListener(() => SelectGroup(slot));
        }
        workers.onClick.AddListener(SelectWorkers);
        previous.onClick.AddListener(() => ChangePage(-1));
        next.onClick.AddListener(() => ChangePage(1));
        action.onClick.AddListener(ToggleAttack);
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

    private void OnDestroy()
    {
        foreach (var number in counts) number.Stop();
        workerTotal.Stop();
        digging.Stop();
        carrying.Stop();
        pending.Stop();
    }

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

    private void ToggleAttack()
    {
        if (current == null) return;
        current.SetAttack(!current.AttackEnabled);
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
        int carryingCount = 0;
        int diggingCount = 0;
        AntGroup selected = null;
        bool selectedWorkers = false;
        foreach (var unit in rts.UnitList)
        {
            if (unit is AntController worker)
            {
                workerCount++;
                if (worker.State == EAntState.Carry) carryingCount++;
                if (worker.State == EAntState.Dig) diggingCount++;
                if (worker.IsSelected) selectedWorkers = true;
            }
            else if (unit.IsSelected && unit.Group != null) selected = unit.Group;
        }
        if (selected != null) current = selected;
        else if (selectedWorkers || (current != null && !builder.Groups.Contains(current))) current = null;
        workerTotal.Set(workerCount, () => workersText.text = $"1  일개미\n{workerTotal.Value}마리");
        for (int i = 0; i < cards.Length; i++)
        {
            int index = page * cards.Length + i;
            var group = index < groupCount ? builder.Groups[index] : null;
            cards[i].gameObject.SetActive(group != null);
            if (group != null)
            {
                int slot = i;
                bool isSameGroup = displayed[i] == group;
                bool capacityChanged = capacities[i] != group.Capacity;
                displayed[i] = group;
                capacities[i] = group.Capacity;
                counts[i].Set(group.Members.Count, () => RenderCard(slot), isSameGroup);
                if (capacityChanged) RenderCard(i);
            }
            displayed[i] = group;
        }

        bool isWorker = current == null;
        workers.image.sprite = isWorker ? selectedCard : normalCard;
        for (int i = 0; i < cards.Length; i++)
            cards[i].image.sprite = !isWorker && displayed[i] == current ? selectedCard : normalCard;
        action.gameObject.SetActive(!isWorker);
        rally.gameObject.SetActive(!isWorker);
        recall.gameObject.SetActive(!isWorker);
        rally.interactable = recall.interactable = !isWorker && current.Members.Count > 0;
        bool hasChamber = !isWorker && current.Capacity > 0;
        hatch.gameObject.SetActive(hasChamber);
        if (isWorker)
        {
            digging.Set(diggingCount, RenderWork);
            carrying.Set(carryingCount, RenderWork);
            pending.Set(digTasks.PendingCount, RenderWork);
            if (lastPlacing || previousGroup != null) RenderWork();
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

    private void RenderCard(int slot)
    {
        var group = displayed[slot];
        if (group == null) return;
        string count = group.Capacity > 0 ? $"{counts[slot].Value}/{group.Capacity}" : $"{counts[slot].Value}마리";
        names[slot].text = $"{slot + 2}  {group.Kind.DisplayName}\n{count}";
    }

    // The same text shows a group's orders while a group is selected.
    private void RenderWork()
    {
        if (current != null) return;
        detail.text = $"굴착 {digging.Value}   운반 {carrying.Value}\n대기 중인 칸 {pending.Value}";
    }
}
