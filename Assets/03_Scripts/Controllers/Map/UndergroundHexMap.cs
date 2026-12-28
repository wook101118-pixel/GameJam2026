using UnityEngine;

// Build the walls before RTSController.Awake spawns ants around them.
[DefaultExecutionOrder(-100)]
public class UndergroundHexMap : MonoBehaviour
{
    [SerializeField] 
    private HexagonController   tilePrefab;
    [SerializeField] 
    private Transform           diggableWalls;
    [SerializeField]
    private Transform           boundaryWalls;

    [SerializeField]
    private float               cellSpacing = 1.42f;

    private void Awake()
    {
        Bounds bounds  = tilePrefab.GetComponent<MeshFilter>().sharedMesh.bounds;

        float spacing  = cellSpacing * transform.lossyScale.x;
        float diameter = 2f * spacing / Mathf.Sqrt(3f);
        var   rotation = transform.rotation * Quaternion.Euler(0f, -30f, 0f);

        for (int i = diggableWalls.childCount - 1; i >= 0; --i)
        {
            Transform rock                            = diggableWalls.GetChild(i);
                                                      
            float height                              = rock.GetComponent<Renderer>().bounds.max.y - rock.position.y;
            Vector3 center                            = rock.position + Vector3.up * (height * 0.5f);
                                                      
            var tile                                  = Instantiate(tilePrefab, center, rotation);
            tile.name                                 = rock.name;
                                                      
            tile.transform.localScale                 = new Vector3(diameter / bounds.size.x, height / bounds.size.y, spacing / bounds.size.z);
            tile.GetComponent<MeshRenderer>().enabled = false;

            tile.transform.SetParent(transform, true);
            rock.SetParent(tile.transform, true);
        }

        foreach (Transform rock in boundaryWalls)
        {
            var blocker = new GameObject("Boundary " + rock.name).transform;
            blocker.SetPositionAndRotation(rock.position, rotation);
            blocker.SetParent(transform, true);
            HexagonController.CreateNavigationBlockers(blocker, new Bounds(Vector3.zero, new Vector3(diameter, transform.lossyScale.y * 2f, spacing)));
        }
    }
}