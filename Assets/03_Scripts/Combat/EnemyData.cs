using UnityEngine;

// Stats of one kind of enemy. Its look is in the enemy's prefab.
[CreateAssetMenu(fileName = "EnemyData", menuName = "DataBase/EnemyData")]
public class EnemyData : ScriptableObject
{
    [SerializeField]
    private CellContent content;
    [SerializeField]
    private string displayName;
    [SerializeField, TextArea, Tooltip("Shown in the tooltip. Empty = the pattern is shown")]
    private string description;
    [SerializeField]
    private Color nameColor = Color.white;
    [SerializeField, Tooltip("Bosses are announced, and can unlock the next boss")]
    private bool isBoss;
    [SerializeField, TextArea, Tooltip("Shown before a boss room is opened")]
    private string pattern;

    [Header("Stats")]
    [SerializeField, Min(0.1f)]
    private float moveSpeed = 3f;
    [SerializeField]
    private CombatStats combat = new CombatStats();

    [Header("Reward")]
    [SerializeField]
    private ResourceType rewardType = ResourceType.Protein;
    [SerializeField, Min(0)]
    private int rewardAmount = 3;

    public CellContent Content => content;
    public bool Passive => content == CellContent.Trilobite;
    public string DisplayName => displayName;
    public string Description => string.IsNullOrEmpty(description) ? pattern : description;
    public Color NameColor => nameColor;
    public bool IsBoss => isBoss;
    public string Pattern => pattern;
    public float MoveSpeed => moveSpeed;
    public CombatStats Combat => combat;
    public ResourceType RewardType => rewardType;
    public int RewardAmount => rewardAmount;
}
