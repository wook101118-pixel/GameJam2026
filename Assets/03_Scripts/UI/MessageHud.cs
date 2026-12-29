using TMPro;
using UnityEngine;

// Shows the colony's latest message for a few seconds.
public class MessageHud : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI text;
    [SerializeField, Min(0.1f)]
    private float duration = 3f;

    private float hideTime;

    private void Start()
    {
        text.text = "";
        // Set here because the outline belongs to the font material, which other texts share.
        text.outlineColor = new Color32(18, 25, 29, 246);
        text.outlineWidth = 0.18f;
        Colony.Instance.Announced += Show;
    }

    private void Show(string message)
    {
        text.text = message;
        hideTime  = Time.unscaledTime + duration;
    }

    private void Update()
    {
        if (Time.unscaledTime >= hideTime && text.text.Length != 0) text.text = "";
    }
}
