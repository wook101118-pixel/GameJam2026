using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Both maps stay simulated. Only the camera and the sun switch views.
[DefaultExecutionOrder(-80)]
[RequireComponent(typeof(UndergroundHexMap), typeof(UndergroundLighting))]
public sealed class SurfaceWorld : MonoBehaviour
{
    public static SurfaceWorld Instance { get; private set; }
    // Leave enough separation for the expanded underground map and its camera margin.
    public static readonly Vector3 Center = new Vector3(650f, 0f, 0f);
    public const float HalfWidth = 50f;

    [SerializeField] private FoodPile foodPrefab;
    [SerializeField] private Shader forestShader;
    [SerializeField] private Light sun;

    private NavMeshData data;
    private NavMeshDataInstance floor;
    private NavMeshLinkInstance tunnel;
    private Material material;
    private Mesh forest;
    private Mesh entrance;
    private float caveIntensity;
    private float caveTemperature;

    public Vector3 UndergroundEntrance { get; private set; }
    public static bool IsAbove(Vector3 point) => point.x > Center.x * 0.5f;

    private void Awake()
    {
        var map = GetComponent<UndergroundHexMap>();
        UndergroundEntrance = map.CellToWorld(new HexCoord(0, 1));
        var size = new Vector3(HalfWidth * 2, 1f, HalfWidth * 2);
        var ground = new GameObject("Forest clearing") { layer = LayerMask.NameToLayer("Ground") };
        ground.transform.position = Center;
        var box = ground.AddComponent<BoxCollider>();
        box.center = Vector3.down * 0.5f;
        box.size = size;

        // Keep the underground bake and the excavation obstacles independent.
        var source = new NavMeshBuildSource
        {
            shape = NavMeshBuildSourceShape.Box,
            size = size,
            transform = Matrix4x4.Translate(Center + box.center)
        };
        data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),
            new List<NavMeshBuildSource> { source }, new Bounds(Center, size + Vector3.one * 10f),
            Vector3.zero, Quaternion.identity);
        floor = NavMesh.AddNavMeshData(data);
        tunnel = NavMesh.AddLink(new NavMeshLinkData
        {
            startPosition = UndergroundEntrance,
            endPosition = Center,
            width = 2.2f,
            bidirectional = true,
            costModifier = 0.01f
        });
        if (!floor.valid || !NavMesh.IsLinkValid(tunnel))
        {
            Debug.LogError("Unable to connect the forest clearing to the nest.");
            return;
        }

        Instance = this;
        caveIntensity = sun.intensity;
        caveTemperature = sun.colorTemperature;
        material = new Material(forestShader);
        material.mainTexture = GetComponent<UndergroundLighting>().GroundTexture;
        forest = SurfaceScenery.CreateClearing();
        entrance = SurfaceScenery.CreateEntrance();
        Render(ground, forest);
        var mouth = new GameObject("Nest entrance");
        mouth.transform.position = UndergroundEntrance;
        Render(mouth, entrance);
    }

    private void Start()
    {
        if (Instance != this || ColonySave.Restoring) return;
        foodPrefab.Drop(ResourceType.Sugar, 35, Center + new Vector3(10f, 0f, -4f));
        foodPrefab.Drop(ResourceType.Protein, 40, Center + new Vector3(-7f, 0f, 12f));
        foodPrefab.Drop(ResourceType.Sugar, 45, Center + new Vector3(-17f, 0f, -11f));
        foodPrefab.Drop(ResourceType.Protein, 50, Center + new Vector3(18f, 0f, 23f));
    }

    private void Render(GameObject target, Mesh mesh)
    {
        target.AddComponent<MeshFilter>().sharedMesh = mesh;
        target.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    public void ShowSurface(bool above)
    {
        sun.intensity = above ? 1.65f : caveIntensity;
        sun.colorTemperature = above ? 5300f : caveTemperature;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (NavMesh.IsLinkValid(tunnel)) tunnel.Remove();
        if (floor.valid) floor.Remove();
        Destroy(data);
        Destroy(material);
        Destroy(forest);
        Destroy(entrance);
    }
}
