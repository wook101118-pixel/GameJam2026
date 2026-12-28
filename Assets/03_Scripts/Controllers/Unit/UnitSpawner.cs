using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class UnitSpawner : MonoBehaviour
{
    [SerializeField]
    private Transform  unitParent;
    [SerializeField]
    private GameObject unitPrefab;
    [SerializeField]
    private int        maxUnitCount;

    private Vector2    minSize = new Vector2(-22, -22);
    private Vector2    maxSize = new Vector2(22, 22);

    public List<UnitController> SpawnUnits()
    {
        List<UnitController> unitList = new List<UnitController>(maxUnitCount);
        int hexagonMask = LayerMask.GetMask("Hexagon");
        var agent = unitPrefab.GetComponent<NavMeshAgent>();
        Physics.SyncTransforms();

        for (int i = 0; i < maxUnitCount; ++i)
        {
            if (!TryGetSpawnPosition(hexagonMask, agent, out var position)) break;
            GameObject     clone    = Instantiate(unitPrefab, position, Quaternion.identity);
            UnitController unit     = clone.GetComponent<UnitController>();

            clone.transform.SetParent(unitParent);

            unitList.Add(unit);
        }

        return unitList;
    }

    private bool TryGetSpawnPosition(int hexagonMask, NavMeshAgent agent, out Vector3 position)
    {
        const float checkHeight = 10f;
        position = default;

        // Carving is applied on the next navigation update. Check walls at spawn time too.
        for (int attempt = 0; attempt < 128; ++attempt)
        {
            var sample = new Vector3(Random.Range(minSize.x, maxSize.x), 0, Random.Range(minSize.y, maxSize.y));
            if (!NavMesh.SamplePosition(sample, out var hit, 1f, agent.areaMask)) continue;
            if (Physics.SphereCast(hit.position + Vector3.up * checkHeight, agent.radius + 0.5f,
                    Vector3.down, out _, checkHeight, hexagonMask, QueryTriggerInteraction.Ignore)) continue;
            position = hit.position + Vector3.up * agent.baseOffset;
            return true;
        }

        return false;
    }
}
