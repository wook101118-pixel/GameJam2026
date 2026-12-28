using System.Collections.Generic;
using UnityEngine;

// Food lying on the ground. It counts only after workers carry it to a store.
public class FoodPile : MonoBehaviour
{
    private static readonly List<FoodPile> active = new List<FoodPile>();
    public static IReadOnlyList<FoodPile> Active => active;

    [SerializeField]
    private ContentLabel label;
    [SerializeField]
    private Color sugarColor = new Color32(255, 214, 120, 255);
    [SerializeField]
    private Color proteinColor = new Color32(255, 140, 120, 255);

    private int amount;
    private int reserved; // Promised to ants that are on their way

    public ResourceType Type { get; private set; }
    public bool HasFreeFood => amount > reserved;

    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);

    public void Drop(ResourceType type, int foodAmount, Vector3 groundPoint)
    {
        FoodPile pile = Instantiate(this, groundPoint, Quaternion.identity);
        pile.Type   = type;
        pile.amount = foodAmount;
        pile.RefreshLabel();
    }

    public int Reserve(int wanted)
    {
        int granted = Mathf.Min(wanted, amount - reserved);
        reserved += granted;
        return granted;
    }

    public void CancelReservation(int count) => reserved -= count;

    public void TakeReserved(int count)
    {
        reserved -= count;
        amount   -= count;
        if (amount > 0) RefreshLabel();
        else            Destroy(gameObject);
    }

    private void RefreshLabel()
    {
        string resourceName = ResourceManager.Instance.GetResourceData(Type).ResourceName;
        label.Show($"{resourceName} {amount}", Type == ResourceType.Sugar ? sugarColor : proteinColor);
    }
}
