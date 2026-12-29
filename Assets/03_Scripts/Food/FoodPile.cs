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
    private SpriteRenderer outline;
    private readonly HudNumber shownAmount = new();

    public ResourceType Type { get; private set; }
    public FoodPile Source { get; private set; }
    public int Amount => amount;
    public bool HasFreeFood => amount > reserved;

    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);
    private void OnDestroy() => shownAmount.Stop();

    public void Drop(ResourceType type, int foodAmount, Vector3 groundPoint)
    {
        if (foodAmount <= 0) return;
        FoodPile pile = Instantiate(this, groundPoint, Quaternion.identity);
        pile.Source = Source ? Source : this;
        pile.Type   = type;
        pile.amount = foodAmount;
        var settings = FindAnyObjectByType<UndergroundLighting>();
        if (settings && settings.ResourceOutlines)
        {
            Color color = type == ResourceType.Sugar ? sugarColor : proteinColor;
            pile.outline = WorldIndicators.Create(pile.transform, WorldIndicators.Ring, color, 4f);
            pile.outline.transform.localPosition = Vector3.up * 0.12f;
        }
        pile.RefreshLabel();
    }

    public int Reserve(int wanted)
    {
        int granted = Mathf.Min(wanted, amount - reserved);
        reserved += granted;
        RefreshOutline();
        return granted;
    }

    public void CancelReservation(int count)
    {
        reserved -= count;
        RefreshOutline();
    }

    public void TakeReserved(int count)
    {
        reserved -= count;
        amount   -= count;
        if (amount > 0) RefreshLabel();
        else            Destroy(gameObject);
    }

    private void RefreshLabel()
    {
        RefreshOutline();
        shownAmount.Set(amount, RenderLabel);
    }

    private void RenderLabel()
    {
        string resourceName = ResourceManager.Instance.GetResourceData(Type).ResourceName;
        label.Show($"{resourceName} {shownAmount.Value}", Type == ResourceType.Sugar ? sugarColor : proteinColor);
    }

    private void RefreshOutline()
    {
        if (!outline) return;
        Color color = outline.color;
        color.a = HasFreeFood ? 1f : 0.5f;
        outline.color = color;
    }
}
