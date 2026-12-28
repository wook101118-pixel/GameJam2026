using UnityEngine;

// Gives a resource when the tile is dug out.
[RequireComponent(typeof(HexTile))]
public class DigReward : MonoBehaviour
{
    [SerializeField]
    private ResourceType resourceType = ResourceType.ExcavatedSoil;
    [SerializeField, Min(0)]
    private int          amount = 10;

    private void Awake()
    {
        GetComponent<HexTile>().Excavated += GiveReward;
    }

    private void GiveReward()
    {
        ResourceManager.Instance.AddResource(resourceType, amount);
    }
}
