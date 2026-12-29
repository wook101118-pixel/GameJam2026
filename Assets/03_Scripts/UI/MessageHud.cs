using DG.Tweening;
using TMPro;
using UnityEngine;

// Shows the colony's latest message for a few seconds.
public class MessageHud : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI text;
    [SerializeField, Min(0.1f)]
    private float duration = 3f;
    [SerializeField, Tooltip("Color of a raid alert while it blinks")]
    private Color alertColor = new Color32(248, 130, 103, 255);

    private float hideTime;
    private Colony colony;
    private RaidDirector raids;
    private Tween flash;
    private Color normal;

    private void Start()
    {
        text.text = "";
        // Set here because the outline belongs to the font material, which other texts share.
        text.outlineColor = new Color32(18, 25, 29, 246);
        text.outlineWidth = 0.18f;
        normal = text.color;
        colony = Colony.Instance;
        colony.Announced += Show;
        raids = FindAnyObjectByType<RaidDirector>();
        if (raids) raids.Alert += ShowAlert;
    }

    private void ShowAlert(string message)
    {
        Show(message);
        text.color = alertColor;
        flash = DOTween.To(() => text.alpha, a => text.alpha = a, 0.25f, duration / 10f)
            .SetLoops(10, LoopType.Yoyo).SetUpdate(true)
            .OnComplete(() => { text.color = normal; text.text = ""; flash = null; });
    }

    private void OnDestroy()
    {
        flash?.Kill();
        if (raids) raids.Alert -= ShowAlert;
        if (colony) colony.Announced -= Show;
    }

    private void Show(string message)
    {
        if (flash != null && flash.IsActive()) flash.Kill();
        flash = null;
        text.color = normal;
        text.text = message;
        hideTime  = Time.unscaledTime + duration;
    }

    private void Update()
    {
        if (Time.unscaledTime >= hideTime && text.text.Length != 0) text.text = "";
    }
}
