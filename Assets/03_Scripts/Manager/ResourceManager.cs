using System;
using System.Collections.Generic;
using UnityEngine;

public class ResourceManager : Singleton<ResourceManager>
{
    private class Balance
    {
        public int Amount;
        public int Max;
    }

    [SerializeField] private ResourceDictionary resourceDictionary;
    private readonly Dictionary<ResourceType, Balance> balances = new();

    public event Action<ResourceType, int, int> OnResourceChanged;
    public ResourceSO GetResourceData(ResourceType type) => resourceDictionary[type];

    private void Awake()
    {
        if (balances.Count == 0) ResetResources();
    }
    

    public void ResetResources()
    {
        if (!resourceDictionary) throw new InvalidOperationException("Assign ResourceDictionary.");
        foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
        {
            var data = resourceDictionary[type];
            balances[type] = new Balance { Amount = Limit(data.DefaultAmount, data.MaxAmount), Max = data.MaxAmount };
        }
        foreach (var pair in balances) Notify(pair.Key, pair.Value);
    }

    public int GetResource(ResourceType type) => balances[type].Amount;
    public int GetMaxResource(ResourceType type) => balances[type].Max;
    public bool CanUseResource(ResourceType type, int amount) => amount >= 0 && GetResource(type) >= amount;

    public void AddResource(ResourceType type, int amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        var balance = balances[type];
        int next = Limit((long)balance.Amount + amount, balance.Max);
        if (next == balance.Amount) return;
        balance.Amount = next;
        Notify(type, balance);
    }

    public bool UseResource(ResourceType type, int amount)
    {
        if (!CanUseResource(type, amount)) return false;
        if (amount == 0) return true;
        var balance = balances[type];
        balance.Amount -= amount;
        Notify(type, balance);
        return true;
    }

    public void SetMaxResource(ResourceType type, int max)
    {
        if (max < -1) throw new ArgumentOutOfRangeException(nameof(max));
        var balance = balances[type];
        if (balance.Max == max) return;
        balance.Max = max;
        balance.Amount = Limit(balance.Amount, max);
        Notify(type, balance);
    }

    private static int Limit(long amount, int max) => (int)Math.Min(amount, max == -1 ? int.MaxValue : max);
    private void Notify(ResourceType type, Balance balance) =>
        OnResourceChanged?.Invoke(type, balance.Amount, balance.Max);
}
