using System;
using System.Collections.Generic;
using UnityEngine;

// A neutral creature found behind a tile. It helps the colony once a contract is paid for.
public class Symbiont : MonoBehaviour, ITooltipSource
{
    private static readonly List<Symbiont> active = new List<Symbiont>();
    public static IReadOnlyList<Symbiont> Active => active;

    [SerializeField]
    private string displayName;
    [SerializeField, Tooltip("Shown on the contract button")]
    private string effectText;
    [SerializeField, Min(0)]
    private int proteinCost = 5;

    public string DisplayName => displayName;
    public string EffectText => effectText;
    public string TooltipName => displayName;
    public string TooltipDescription => effectText;
    public int ProteinCost => proteinCost;
    public bool IsContracted { get; private set; }

    public event Action Contracted;

    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);

    private void Start()
    {
        Colony.Instance.Announce($"{displayName} 발견! 계약할 수 있습니다");
        Colony.Instance.ReportSymbiontFound(this);
    }

    internal void RestoreContract()
    {
        IsContracted = true;
        Contracted?.Invoke();
    }

    public bool TryContract()
    {
        if (IsContracted) return false;
        if (!ResourceManager.Instance.UseResource(ResourceType.Protein, proteinCost))
        {
            Colony.Instance.Announce("단백질이 부족합니다");
            return false;
        }

        IsContracted = true;
        Colony.Instance.Announce($"{displayName} 계약 완료");
        Contracted?.Invoke();
        return true;
    }
}
