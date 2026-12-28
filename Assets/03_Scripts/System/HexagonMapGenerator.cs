using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[DefaultExecutionOrder(-100)]
public class HexagonMapGenerator : MonoBehaviour
{
    [SerializeField] 
    private MeshFilter  tilePrefab;
    [SerializeField] 
    private int         width = 12;
    [SerializeField] 
    private int         height = 8;


    [SerializeField] 
    private Transform   generatedTiles;
    [SerializeField] 
    private Vector2Int  generatedSize;
    [SerializeField] 
    private MeshFilter  generatedPrefab;

    private void Awake()
    {
        if (!generatedTiles || generatedSize != new Vector2Int(width, height) || generatedPrefab != tilePrefab)
            GenerateMap();
    }

    public void GenerateMap()
    {
        if (!tilePrefab || !tilePrefab.sharedMesh || tilePrefab.gameObject.scene.IsValid())
        {
            return;
        }

        Vector3 size = Vector3.Scale(tilePrefab.sharedMesh.bounds.size, tilePrefab.transform.localScale);
        if (width < 1 || height < 1 || size.x <= 0 || size.z <= 0)
        {
            return;
        }

        ClearMap();
        generatedTiles = new GameObject("Tiles").transform;
        generatedTiles.SetParent(transform, false);
        generatedSize = new Vector2Int(width, height);
        generatedPrefab = tilePrefab;

        float stepX   = size.x * 0.75f;
        float centerX = (width - 1) * stepX * 0.5f;
        float centerZ = (height - 1 + (width > 1 ? 0.5f : 0f)) * size.z * 0.5f;

        for (int column = 0; column < width; column++)
        {
            float x = column * stepX - centerX;
            float offset = (column % 2) * 0.5f;
            for (int row = 0; row < height; row++)
            {
                Transform tile = CreateTile();
                tile.name = $"HexagonTile_{column}_{row}";
                tile.localPosition = new Vector3(x, 0f, (row + offset) * size.z - centerZ);
                tile.localRotation = Quaternion.identity;
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tile);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tile.gameObject);
                }
#endif
            }
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
            Undo.RegisterCreatedObjectUndo(generatedTiles.gameObject, "Generate Hexagon Map");
#endif
    }

    private Transform CreateTile()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
            return ((GameObject)PrefabUtility.InstantiatePrefab(tilePrefab.gameObject, generatedTiles)).transform;
#endif
        return Instantiate(tilePrefab, generatedTiles, false).transform;
    }

    public void ClearMap()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
            Undo.RegisterCompleteObjectUndo(this, "Edit Hexagon Map");
#endif
        if (!generatedTiles || generatedTiles.parent != transform) return;

#if UNITY_EDITOR
        if (!Application.isPlaying)
            Undo.DestroyObjectImmediate(generatedTiles.gameObject);
        else
#endif
        {
            generatedTiles.gameObject.SetActive(false);
            Destroy(generatedTiles.gameObject);
        }
        generatedTiles = null;
        generatedPrefab = null;
        generatedSize = default;
    }
}
