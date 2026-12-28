using UnityEngine;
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

        for (int i = 0; i < maxUnitCount; ++i)
        {
            Vector3        position = new Vector3(Random.Range(minSize.x, maxSize.x), 1, Random.Range(minSize.y, maxSize.y));

            GameObject     clone    = Instantiate(unitPrefab, position, Quaternion.identity);
            UnitController unit     = clone.GetComponent<UnitController>();

            clone.transform.SetParent(unitParent);

            unitList.Add(unit);
        }

        return unitList;
    }
}