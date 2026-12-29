using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows how much of each resource the colony has.
public class ResourceHud : MonoBehaviour
{
    [Serializable]
    private class Row
    {
        public ResourceType type;
        public Image icon;
        [Tooltip("Only shown when the resource has no icon")]
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI amountText;
        [Tooltip("Stretched over its parent. Its right edge moves with the stored amount")]
        public RectTransform bar;
        private readonly HudNumber count = new();
        private int maximum;

        public void Set(int amount, int max)
        {
            bool limitChanged = maximum != max;
            maximum = max;
            count.Set(amount, Render);
            if (limitChanged) Render();
        }

        public void Stop() => count.Stop();

        private void Render()
        {
            int amount = count.Value;
            amountText.text = maximum < 0 ? amount.ToString() : $"{amount}/{maximum}";
            float ratio = maximum < 0 ? 1f : maximum == 0 ? 0f : (float)amount / maximum;
            bar.anchorMax = new Vector2(ratio, 1f);
        }
    }

    [SerializeField]
    private Row[] rows;

    private ResourceManager resources;

    private void Start()
    {
        resources = ResourceManager.Instance;
        foreach (var row in rows)
        {
            var data = resources.GetResourceData(row.type);
            row.icon.sprite   = data.Icon;
            row.icon.enabled  = data.Icon;
            row.nameText.text = data.ResourceName;
            row.nameText.enabled = !data.Icon;
        }
        resources.OnResourceChanged += OnResourceChanged;
        Refresh();
    }

    private void OnDestroy()
    {
        if (resources) resources.OnResourceChanged -= OnResourceChanged;
        foreach (var row in rows) row.Stop();
    }

    private void OnResourceChanged(ResourceType type, int amount, int max) => Refresh();

    private void Refresh()
    {
        foreach (var row in rows)
        {
            int amount = resources.GetResource(row.type);
            int max = resources.GetMaxResource(row.type);
            row.Set(amount, max);
        }
    }
}
