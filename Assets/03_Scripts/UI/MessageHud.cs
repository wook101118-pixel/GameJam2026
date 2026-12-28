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
        Colony.Instance.Announced += Show;
    }

    private void Show(string message)
    {
        text.text = message;
        hideTime  = Time.time + duration;
    }

    private void Update()
    {
        if (Time.time >= hideTime) text.text = "";
    }
}
