using UnityEngine;

public class HexagonController : MonoBehaviour
{
    [SerializeField]
    private GameObject hexagonMarker;

    public void SelectUnit()
    {
        hexagonMarker.SetActive(true);
    }

    public void DeselectUnit()
    {
        hexagonMarker.SetActive(false);
    }
}