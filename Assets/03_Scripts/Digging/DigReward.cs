using UnityEngine;

// Gives the tile's resource when it is dug out.
[RequireComponent(typeof(HexTile))]
public class DigReward : MonoBehaviour
{
    private HexTile tile;

    private void Awake()
    {
        tile = GetComponent<HexTile>();
        tile.Excavated += GiveReward;
    }

    private void GiveReward()
    {
        ResourceManager.Instance.AddResource(tile.Data.RewardType, tile.Data.RewardAmount);
    }
}
