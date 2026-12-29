using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows how much of one resource the colony has.
public class Counts : MonoBehaviour
{
        [SerializeField] private ResourceType type;
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI counts;

        private ResourceManager resources;
        private readonly HudNumber count = new();

        private void Start()
        {
                resources = ResourceManager.Instance;
                resources.OnResourceChanged += OnResourceChanged;

                Sprite sprite = resources.GetResourceData(type).Icon;
                if (sprite) icon.sprite = sprite;
                count.Set(resources.GetResource(type), Render);
        }

        private void OnDestroy()
        {
                if (resources) resources.OnResourceChanged -= OnResourceChanged;
                count.Stop();
        }

        private void OnResourceChanged(ResourceType changed, int amount, int max)
        {
                if (changed == type) count.Set(amount, Render);
        }

        private void Render()
        {
                int value = count.Value;
                counts.text = value.ToString();
                if (value >= 1000)
                {
                        counts.text = $"{value / 1000}k";
                }
                if (value >= 1000000)
                {
                        counts.text = $"{value / 1000000}m";
                }
                if (value >= 1000000000)
                {
                        counts.text = $"{value / 1000000000}b";
                }
        }
}
