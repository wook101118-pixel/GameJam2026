using UnityEngine;

public enum ResourceType
{
    Sugar = 0,
    Protein = 1,
    ExcavatedSoil = 2
}

[CreateAssetMenu(fileName = "ResourceSO", menuName = "DataBase/Resource")]
public sealed class ResourceSO : ScriptableObject
{
    [SerializeField] private ResourceType resourceType;
    [SerializeField] private string resourceName;
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField, Min(0)] private int defaultAmount;
    [SerializeField, Min(-1), Tooltip("-1 = Unlimited")] private int maxAmount = 200;

    public ResourceType ResourceType => resourceType;
    public string ResourceName => resourceName;
    public string Description => description;
    public Sprite Icon => icon;
    public int DefaultAmount => defaultAmount;
    public int MaxAmount => maxAmount;
}
