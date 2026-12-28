using UnityEngine;

// Stats shared by every tile of one kind. Add an asset to make a new kind.
[CreateAssetMenu(fileName = "TileData", menuName = "DataBase/TileData")]
public class TileData : ScriptableObject
{
    [SerializeField, Min(1f)]
    private float maxDurability = 100f;

    [Header("Reward")]
    [SerializeField]
    private ResourceType rewardType = ResourceType.ExcavatedSoil;
    [SerializeField, Min(0)]
    private int rewardAmount = 10;

    public float MaxDurability => maxDurability;
    public ResourceType RewardType => rewardType;
    public int RewardAmount => rewardAmount;
}
