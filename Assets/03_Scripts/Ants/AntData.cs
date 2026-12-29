using UnityEngine;

// Stats shared by every ant of one kind. Add an asset to make a new kind.
[CreateAssetMenu(fileName = "AntData", menuName = "DataBase/AntData")]
public class AntData : ScriptableObject
{
    [SerializeField]
    private string displayName;
    [SerializeField, TextArea, Tooltip("Shown in the tooltip")]
    private string description;

    [Header("Hatching")]
    [SerializeField]
    private UnitController unitPrefab;
    [SerializeField, Min(0)]
    private int sugarCost = 5;
    [SerializeField, Min(0)]
    private int proteinCost;
    [SerializeField, Min(0.1f)]
    private float hatchSeconds = 5f;

    [SerializeField, Min(0), Tooltip("Protein for the first level. Each level costs this much more")]
    private int upgradeCost = 20;

    [Header("Stats")]
    [SerializeField, Min(0.1f)]
    private float moveSpeed = 3.5f;
    [SerializeField, Min(0.1f), Tooltip("Durability removed per second")]
    private float digPower = 20f;
    [SerializeField]
    private CombatStats combat = new CombatStats();

    public string DisplayName => displayName;
    public string Description => description;
    public UnitController UnitPrefab => unitPrefab;
    public int SugarCost => sugarCost;
    public int ProteinCost => proteinCost;
    public int UpgradeCost => upgradeCost;
    public float HatchSeconds => hatchSeconds;
    public float MoveSpeed => moveSpeed;
    public float DigPower => digPower;
    public CombatStats Combat => combat;
}
