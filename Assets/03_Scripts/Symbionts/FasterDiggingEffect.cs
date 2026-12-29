using UnityEngine;

// Digger worm: every worker digs faster.
public class FasterDiggingEffect : SymbiontEffect
{
    [SerializeField, Min(1f)]
    private float multiplier = 1.5f;

    protected override void Begin() => Colony.Instance.MultiplyDigPower(multiplier);
}
