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
            var resources = ResourceManager.Instance;
            int before = resources.GetResource(ResourceType.Sugar);
            resources.AddResource(ResourceType.Sugar, amount);
            if (resources.GetResource(ResourceType.Sugar) > before)
                ColonyAudio.At("SFX_jinditmul", transform.position, 0.65f, 0.35f);
        }
    }
}
