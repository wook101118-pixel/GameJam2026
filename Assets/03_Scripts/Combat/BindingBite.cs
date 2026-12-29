using UnityEngine;

// The hunting spider's first bite ties its victim up with silk.
[RequireComponent(typeof(Fighter))]
public class BindingBite : MonoBehaviour
{
    [SerializeField, Min(0f)]
    private float bindSeconds = 2f;
    [SerializeField]
    private GameObject bindEffect;

    private Fighter fighter;

    private void Awake()
    {
        fighter = GetComponent<Fighter>();
        fighter.Bit += Bind;
    }

    private void Bind(Health victim)
    {
        fighter.Bit -= Bind;
        if (victim.IsAlive) Stun.Apply(victim, bindSeconds, bindEffect);
    }
}
