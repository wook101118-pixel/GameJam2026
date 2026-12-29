using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One button per kind of chamber.
public class BuildPanel : MonoBehaviour
{
    [SerializeField, Tooltip("Copied for each chamber")]
    private Button buttonTemplate;
    private ChamberBuilder builder;
    private readonly System.Collections.Generic.Dictionary<ChamberData, Button> buttons = new();

    private void Start()
    {
        buttonTemplate.gameObject.SetActive(false);
        builder = FindAnyObjectByType<ChamberBuilder>();
        var guide = FindAnyObjectByType<TutorialGuide>();
        bool tutorial = guide && guide.builder == builder;
        foreach (var chamber in builder.Choices)
        {
            bool locked = tutorial && chamber.Prefab.TryGetComponent(out BroodChamber brood)
                                   && brood.Kind.UnitPrefab is AntController;
            AddButton(chamber, locked);
        }
    }

    private void AddButton(ChamberData chamber, bool locked)
    {
        Button button = Instantiate(buttonTemplate, buttonTemplate.transform.parent);
        button.name = chamber.DisplayName;
        button.gameObject.SetActive(true);
        if (locked)
        {
            button.interactable = false;
            button.GetComponentInChildren<TextMeshProUGUI>().text = $"<size=22>{chamber.DisplayName}</size>\n튜토리얼 잠금";
            HudStyle.SetState(button, false, HudStyle.Dim);
            return;
        }
        buttons.Add(chamber, button);
        button.GetComponentInChildren<TextMeshProUGUI>().text = Describe(chamber);
        button.onClick.AddListener(() =>
        {
            if (builder.Placing == chamber) builder.StopPlacing();
            else builder.StartPlacing(chamber);
        });
    }

    private void Update()
    {
        foreach (var pair in buttons)
        {
            bool placing = pair.Key == builder.Placing;
            bool affordable = ResourceManager.Instance.CanUseResource(ResourceType.ExcavatedSoil, pair.Key.SoilCost);
            HudStyle.SetState(pair.Value, placing, affordable ? HudStyle.Gold : HudStyle.Dim);
        }
    }

    private static string Describe(ChamberData chamber)
    {
        string text = $"<size=22>{chamber.DisplayName}</size>\n굴착토 {chamber.SoilCost}";
        if (!chamber.Prefab.TryGetComponent(out BroodChamber brood)) return text;

        text += $"  당분 {brood.Kind.SugarCost}";
        return brood.Kind.ProteinCost > 0 ? $"{text}\n단백질 {brood.Kind.ProteinCost}" : text;
    }
}
