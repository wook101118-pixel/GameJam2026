using TMPro;
using UnityEngine;

// Shows how much of each resource the colony has.
public class ResourceHud : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI text;

    private static readonly ResourceType[] Shown =
        { ResourceType.Sugar, ResourceType.Protein, ResourceType.ExcavatedSoil };

    private ResourceManager resources;

    private void Start()
    {
        resources = ResourceManager.Instance;
        resources.OnResourceChanged += OnResourceChanged;
        Refresh();
    }

    private void OnDestroy()
    {
        if (resources) resources.OnResourceChanged -= OnResourceChanged;
    }

    private void OnResourceChanged(ResourceType type, int amount, int max) => Refresh();

    private void Refresh()
    {
        var parts = new string[Shown.Length];
        for (int i = 0; i < Shown.Length; i++) parts[i] = Describe(Shown[i]);
        text.text = string.Join("     ", parts);
    }

    private string Describe(ResourceType type)
    {
        string resourceName = resources.GetResourceData(type).ResourceName;
        int max = resources.GetMaxResource(type);
        string limit = max < 0 ? "" : $"/{max}"; // -1 = Unlimited
        return $"{resourceName} {resources.GetResource(type)}{limit}";
    }
}
