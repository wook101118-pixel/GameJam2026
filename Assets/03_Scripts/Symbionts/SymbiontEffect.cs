using UnityEngine;

// Base for what a symbiont does after the contract. Add one subclass per kind of help.
[RequireComponent(typeof(Symbiont))]
public abstract class SymbiontEffect : MonoBehaviour
{
    private void Awake() => GetComponent<Symbiont>().Contracted += Begin;

    protected abstract void Begin();
}
