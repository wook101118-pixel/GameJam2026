using UnityEngine;

// Lantern larva: shows what is inside the tiles around it.
public class ScoutEffect : SymbiontEffect
{
    [SerializeField, Min(1), Tooltip("In cells")]
    private int radius = 3;

    protected override void Begin()
    {
        FindAnyObjectByType<UndergroundHexMap>().RevealAround(transform.position, radius);
    }
}
