using TMPro;
using UnityEngine;

// A name floating above a tile, always turned to the camera.
public class ContentLabel : MonoBehaviour
{
    [SerializeField]
    private TextMeshPro text;
    [SerializeField, Min(0f)]
    private float floatSpeed = 2.5f;
    [SerializeField, Min(0.1f)]
    private float floatDuration = 1.5f;

    private Camera view;
    private bool isFloating;
    private SpriteRenderer entranceIcon;

    private void Awake()
    {
        text.outlineColor = new Color32(15, 12, 10, 255);
        text.outlineWidth = 0.18f;
    }

    public void AddIndicator(Color color)
    {
        var indicator = WorldIndicators.Create(transform, WorldIndicators.Flag, color, 1.25f);
        indicator.transform.localPosition = text.transform.localPosition + Vector3.up * 1.4f;
        indicator.transform.localRotation = Quaternion.identity;
    }

    public void UseIconOnly() => text.gameObject.SetActive(false);

    public void Show(string displayName, Color color)
    {
        if (entranceIcon) entranceIcon.enabled = false;
        text.enabled = true;
        text.text  = displayName;
        text.color = color;
    }

    public void ShowEntrance(Sprite sprite)
    {
        if (!entranceIcon)
        {
            entranceIcon = new GameObject("Entrance Icon").AddComponent<SpriteRenderer>();
            entranceIcon.transform.SetParent(transform, false);
            entranceIcon.transform.localPosition = Vector3.up * 1.6f;
            entranceIcon.sortingOrder = text.sortingOrder;
        }

        entranceIcon.sprite = sprite;
        entranceIcon.enabled = true;
        text.enabled = false;
    }

    // Shows one last message, rises and disappears.
    public void FloatAway(string message)
    {
        text.text  = message;
        isFloating = true;
        Destroy(gameObject, floatDuration);
    }

    private void LateUpdate()
    {
        if (isFloating) transform.position += Vector3.up * (floatSpeed * Time.deltaTime);

        if (!view) view = Camera.main;
        if (view) transform.rotation = view.transform.rotation;
    }
}
