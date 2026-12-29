using UnityEngine;

// Thorn beetle: becomes a unit that the player can command.
public class JoinArmyEffect : SymbiontEffect
{
    [SerializeField]
    private UnitController unitPrefab;

    protected override void Begin()
    {
        var unit = Instantiate(unitPrefab, transform.position, transform.rotation);
        var rts = FindAnyObjectByType<RTSController>();
        rts.AddUnit(unit);
        if (unit is SoldierController soldier && rts.TryGetComponent(out ChamberBuilder builder))
            builder.JoinReserve(soldier);
        Destroy(gameObject);
    }
}
