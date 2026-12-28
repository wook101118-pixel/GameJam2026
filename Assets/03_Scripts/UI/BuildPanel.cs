using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One button per kind of chamber.
public class BuildPanel : MonoBehaviour
{
    [SerializeField, Tooltip("Copied for each chamber")]
    private Button buttonTemplate;

    private void Start()
    {
        buttonTemplate.gameObject.SetActive(false);
        var builder = FindAnyObjectByType<ChamberBuilder>();
        foreach (var chamber in builder.Choices) AddButton(builder, chamber);
    }

    private void AddButton(ChamberBuilder builder, ChamberData chamber)
    {
        Button button = Instantiate(buttonTemplate, buttonTemplate.transform.parent);
        button.GetComponentInChildren<TextMeshProUGUI>().text = $"{chamber.DisplayName}\n굴착토 {chamber.SoilCost}";
        button.onClick.AddListener(() => builder.StartPlacing(chamber));
        button.gameObject.SetActive(true);
    }
}
