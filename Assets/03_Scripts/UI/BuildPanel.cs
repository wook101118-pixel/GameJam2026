using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One button per kind of chamber.
public class BuildPanel : MonoBehaviour
{
    [SerializeField, Tooltip("Copied for each chamber")]
    private Button buttonTemplate;
    private ChamberBuilder builder;

    private void Start()
    {
        buttonTemplate.gameObject.SetActive(false);
        builder = FindAnyObjectByType<ChamberBuilder>();
        var guide = FindAnyObjectByType<TutorialGuide>();
        bool tutorial = guide && guide.builder == builder;
        foreach (var chamber in builder.Choices)
        {
            if (!tutorial || chamber == guide.barracks) AddButton(chamber);
        }
    }

    private void AddButton(ChamberData chamber)
    {
        Button button = Instantiate(buttonTemplate, buttonTemplate.transform.parent);
        button.name = chamber.DisplayName;
        button.gameObject.SetActive(true);
        var caption = button.GetComponentInChildren<TextMeshProUGUI>();
        caption.text = Describe(chamber, builder.CanUseStarter(chamber));
        if (builder.CanUseStarter(chamber))
        {
            builder.Built += _ =>
            {
                if (caption && !builder.FreeStarterAvailable) caption.text = Describe(chamber);
            };
        }
        button.onClick.AddListener(() =>
        {
            if (builder.Placing == chamber) builder.StopPlacing();
            else builder.StartPlacing(chamber);
        });
    }

    private static string Describe(ChamberData chamber, bool free = false)
    {
        string price = free ? "여왕 옆 건설 무료" : $"굴착토 {chamber.SoilCost}";
        string text = $"<size=22>{chamber.DisplayName}</size>\n{price}";
        if (!chamber.Prefab.TryGetComponent(out BroodChamber brood)) return text;

        var kind = brood.Kind;
        return kind.ProteinCost > 0
            ? $"{text}\n당분 {kind.SugarCost}  단백질 {kind.ProteinCost}"
            : $"{text}\n자동 부화  당분 {kind.SugarCost}";
    }
}
