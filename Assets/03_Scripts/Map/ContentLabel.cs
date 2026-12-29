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
