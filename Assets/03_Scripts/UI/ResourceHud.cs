using System;
using TMPro;
using UnityEngine;

// Shows how much of each resource the colony has.
public class ResourceHud : MonoBehaviour
{
    [Serializable]
    private class Row
    {
        public ResourceType type;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI amountText;
        [Tooltip("Stretched over its parent. Its right edge moves with the stored amount")]
        public RectTransform bar;
    }

    [SerializeField]
    private Row[] rows;

    private ResourceManager resources;

    private void Start()
    {
        resources = ResourceManager.Instance;
        foreach (var row in rows) row.nameText.text = resources.GetResourceData(row.type).ResourceName;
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
        foreach (var row in rows)
        {
            int amount = resources.GetResource(row.type);
            int max = resources.GetMaxResource(row.type);
            row.amountText.text = max < 0 ? amount.ToString() : $"{amount}/{max}";
            float ratio = max < 0 ? 1f : max == 0 ? 0f : (float)amount / max;
            row.bar.anchorMax = new Vector2(ratio, 1f);
        }
    }
}
