using UnityEngine;

// Thorn beetle: becomes a unit that the player can command.
public class JoinArmyEffect : SymbiontEffect
{
    [SerializeField]
    private UnitController unitPrefab;

    protected override void Begin()
    {
        var unit = Instantiate(unitPrefab, transform.position, transform.rotation);
        FindAnyObjectByType<RTSController>().AddUnit(unit);
        Destroy(gameObject);
    }
}
