using UnityEngine;

// Marks a cell that is about to be hit. The inner ring closes when the attack lands.
public class CellWarning : MonoBehaviour
{
    [SerializeField]
    private Transform innerRing;

    private float duration;
    private float elapsed;

    public CellWarning Show(Vector3 center, float seconds)
    {
        CellWarning warning = Instantiate(this, center, Quaternion.identity);
        warning.duration = seconds;
        var edge = WorldIndicators.Create(warning.transform, WorldIndicators.Ring, new Color(1f, 0.34f, 0.16f), 8f);
        edge.transform.localPosition = Vector3.up * 0.35f;
        return warning;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        innerRing.localScale = Vector3.one * Mathf.Clamp01(1f - elapsed / duration);
        if (elapsed >= duration) Destroy(gameObject);
    }
}
