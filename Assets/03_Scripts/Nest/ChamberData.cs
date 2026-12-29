using UnityEngine;

// One kind of chamber the player can build. What it does is in its prefab.
[CreateAssetMenu(fileName = "ChamberData", menuName = "DataBase/ChamberData")]
public class ChamberData : ScriptableObject
{
    [SerializeField]
    private string displayName;
    [SerializeField, Min(0), Tooltip("Paid with excavated soil")]
    private int soilCost = 30;
    [SerializeField] private bool starterEligible;
    [SerializeField]
    private GameObject prefab;

    public string DisplayName => displayName;
    public int SoilCost => soilCost;
    public bool StarterEligible => starterEligible;
    public GameObject Prefab => prefab;
}
