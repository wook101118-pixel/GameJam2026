using System.Collections;
using UnityEngine;

// Root aphid: gives sugar again and again.
public class GiveSugarEffect : SymbiontEffect
{
    [SerializeField, Min(1)]
    private int amount = 1;
    [SerializeField, Min(0.1f)]
    private float interval = 5f;

    protected override void Begin() => StartCoroutine(GiveForever());

    private IEnumerator GiveForever()
    {
        var wait = new WaitForSeconds(interval);
        while (true)
        {
            yield return wait;
            ResourceManager.Instance.AddResource(ResourceType.Sugar, amount);
        }
    }
}
