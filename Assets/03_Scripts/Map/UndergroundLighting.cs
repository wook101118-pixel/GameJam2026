using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The map owns the lights and the shared particle pool. A collapsing wall can be
// disabled immediately without taking its dust or the light transition with it.
[RequireComponent(typeof(UndergroundHexMap))]
public sealed class UndergroundLighting : MonoBehaviour
{
    [SerializeField] private Shader surfaceShader;
    [SerializeField] private Shader particleShader;
    [SerializeField] private Transform floors;
    [Header("Soil shader")]
    [SerializeField, Tooltip("Only for the Colony/Soil shader. Leave empty for Underground Surface")]
    private Texture2D soilTop;
    [SerializeField] private Texture2D soilClay;
    [SerializeField, Tooltip("On: hexagon walls with the textures of the rock prefabs. Off: round walls made of soil")]
    private bool hexagonRocks = true;
    [SerializeField] private Color roofColor = new Color(0.27f, 0.225f, 0.19f);
    [SerializeField] private Color floorColor = new Color(0.5f, 0.36f, 0.265f);
    [SerializeField] private Color wallColor = new Color(0.56f, 0.42f, 0.31f);
    [SerializeField, Range(0f, 1f), Tooltip("Brightness of rock that nobody has discovered")]
    private float unseenBrightness = 0.06f;
    [SerializeField, Min(0f), Tooltip("The map camera is far away, so the shared distance of 50 shows no shadows at all")]
    private float shadowDistance = 120f;
    [Header("Tunnel lights")]
    [SerializeField, Range(0, 8)] private int maxLights = 8;
    [SerializeField, Range(2800, 3400)] private int temperature = 3150;
    [SerializeField, Min(0.1f)] private float radiusInCells = 2.4f;
    [SerializeField, Min(0f)] private float intensity = 37f;
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.35f;
    [Header("Indicators")]
    [SerializeField] private bool pheromoneIcons = true;
    [SerializeField] private bool pheromoneSmoke = true;
    [SerializeField] private bool trailArrows = true;
    [SerializeField] private bool creatureIndicators = true;
    [SerializeField] private bool resourceOutlines = true;

    public bool PheromoneIcons => pheromoneIcons;
    public bool PheromoneSmoke => pheromoneSmoke;
    public bool TrailArrows => trailArrows;
    public bool CreatureIndicators => creatureIndicators;
    public bool ResourceOutlines => resourceOutlines;
    public Texture GroundTexture { get; private set; }

    private sealed class Lamp
    {
        public Light light;
        public Vector3 target;
        public float brightness;
    }

    private readonly Dictionary<HexCoord, MeshRenderer> floorByCell = new();
    private MeshRenderer floorTemplate;
    private readonly AntWallVisibility visibility = new();
    private readonly Dictionary<(Material source, bool revealed, bool ground), Material> surfaces = new();
    private readonly HashSet<HexCoord> junctions = new();
    private readonly HashSet<HexCoord> digging = new();
    private readonly List<HexCoord> candidates = new();
    private readonly List<HexCoord> chosen = new();
    private readonly List<Lamp> lamps = new();
    private readonly System.Random dustRandom = new();
    private MaterialPropertyBlock damage;
    private static readonly int Damage = Shader.PropertyToID("_Damage");
    private UndergroundHexMap map;
    private Camera view;
    private ParticleSystem dust;
    private Material particles;
    private float spacing;
    private float nextUpdate;
    private Vector3 focus;
    private TunnelMap tunnels; // Null without the soil shader
    private float sharedShadowDistance;
    private ColorGradingMode sharedGrading;

    public void Initialize(UndergroundHexMap owner, Mesh floorMesh)
    {
        map = owner;
        damage = new MaterialPropertyBlock();
        view = Camera.main;
        spacing = map.Spacing;
        if (soilTop)
        {
            tunnels = new TunnelMap(map);
            var pipeline = UniversalRenderPipeline.asset;
            sharedShadowDistance = pipeline.shadowDistance;
            sharedGrading = pipeline.colorGradingMode;
            pipeline.shadowDistance = shadowDistance;
            // The other mode cuts off everything a lamp lights brightly and leaves a flat orange.
            pipeline.colorGradingMode = ColorGradingMode.HighDynamicRange;
            Shader.SetGlobalTexture("_SoilTop", soilTop);
            Shader.SetGlobalTexture("_SoilClay", soilClay);
            Shader.SetGlobalVector("_SoilRoofColor", roofColor.linear);
            Shader.SetGlobalVector("_SoilFloorColor", floorColor.linear);
            Shader.SetGlobalVector("_SoilWallColor", wallColor.linear);
            Shader.SetGlobalFloat("_SoilUnseen", unseenBrightness);
            Shader.SetGlobalFloat("_HexagonRocks", hexagonRocks ? 1f : 0f);
        }
        map.CellOpenedAt += OnCellOpened;
        foreach (var floor in floors.GetComponentsInChildren<MeshRenderer>())
        {
            var cell = map.WorldToCell(floor.transform.position);
            floorByCell.Add(cell, floor);
            var groundMaterial = floor.sharedMaterials[1];
            if (!GroundTexture) GroundTexture = groundMaterial.mainTexture;
            // The continuous mesh shares its edge vertices with the rounded wall shader.
            if ((tunnels == null || hexagonRocks) && map.ApplyFormicariumFloor(floor))
                floor.transform.position = map.CellToWorld(cell);
            else
            {
                floor.transform.SetPositionAndRotation(map.CellToWorld(cell), Quaternion.identity);
                floor.transform.localScale = Vector3.one;
                Vector3 scale = floor.transform.lossyScale;
                floor.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
                floor.GetComponent<MeshFilter>().sharedMesh = floorMesh;
                floor.sharedMaterials = new[] { groundMaterial };
            }
            floor.enabled = false;
            floor.shadowCastingMode = ShadowCastingMode.Off;
            SetSurface(floor, false, isFloor: tunnels != null);
            if (!floorTemplate) floorTemplate = floor;
        }

        particles = new Material(particleShader);
        dust = CreateEmitter("Excavation dust", transform);
        for (int i = 0; i < maxLights; i++)
        {
            var light = new GameObject("Tunnel light").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.type = LightType.Point;
            light.useColorTemperature = true;
            light.colorTemperature = temperature;
            light.range = spacing * radiusInCells;
            light.shadows = LightShadows.None;
            light.enabled = false;
            light.intensity = 0f;
            lamps.Add(new Lamp { light = light });
        }
    }

    public void SetSurface(Renderer renderer, bool revealed, Material[] materials = null, bool isFloor = false)
    {
        materials ??= renderer.sharedMaterials;
        for (int i = 0; i < materials.Length; i++)
        {
            Material source = materials[i];
            if (!source) continue;
            bool ground = isFloor || source.name == "Ground" || source.name == "Silt";
            var key = (source, revealed, ground);
            if (!surfaces.TryGetValue(key, out var surface))
            {
                surface = new Material(surfaceShader) { name = source.name + " (Underground)" };
                surface.CopyPropertiesFromMaterial(source);
                // Rock prefabs use Lit materials without the underground wall properties.
                surface.SetFloat("_WallOpacity", 1f);
                surface.SetFloat("_WallDepth", 1f);
                surface.EnableKeyword("_NORMALMAP");
                bool roof = source.name == "Roof" || source.name == "Outcrop";
                if (ground) surface.EnableKeyword("_TUNNEL_GROUND");
                surface.color = ground ? new Color(1.14f, 0.99f, 0.78f)
                    : roof ? new Color(0.93f, 0.89f, 0.82f)
                    : new Color(0.9f, 0.78f, 0.66f);
                if (surface.HasProperty("_EmissionColor"))
                    surface.SetColor("_EmissionColor", ground ? new Color(0.019f, 0.009f, 0.004f)
                        : revealed ? new Color(0.012f, 0.008f, 0.005f) : Color.black);
                if (roof && !revealed) surface.color = new Color(0.49f, 0.48f, 0.47f);
                if (source.name == "Sediment" && !revealed)
                    surface.color = new Color(0.69f, 0.6f, 0.52f);
                surfaces.Add(key, surface);
            }
            materials[i] = surface;
        }
        renderer.sharedMaterials = materials;
    }

    // Tint the ground itself so the chamber keeps the soil grain and contact shadows.
    public void SetChamberFloor(HexCoord cell, Transform chamber)
    {
        if (tunnels == null || !floorByCell.TryGetValue(cell, out var floor)) return;
        var overlay = chamber.Find("Floor");
        if (!overlay || !overlay.TryGetComponent<MeshRenderer>(out var plate) || !plate.sharedMaterial) return;
        var center = map.CellToWorld(cell);
        var properties = new MaterialPropertyBlock();
        floor.GetPropertyBlock(properties);
        properties.SetVector("_Chamber", new Vector4(center.x, center.z, 1f / spacing, 0f));
        properties.SetColor("_ChamberTint", plate.sharedMaterial.color);
        floor.SetPropertyBlock(properties);
        plate.enabled = false;
    }

    public void SetBoundary(HexCoord cell, Renderer rock, Renderer detail)
    {
        SetSurface(rock, false);
        if (detail) SetSurface(detail, false);
        visibility.Register(cell, rock, detail);
    }

    public void SetBedrock(HexCoord cell, Renderer rock, Renderer detail)
    {
        SetSurface(rock, false);
        SetSurface(detail, false);
        var tint = new MaterialPropertyBlock();
        tint.SetColor("_BaseColor", new Color(0.36f, 0.37f, 0.4f));
        if (tunnels != null) tint.SetFloat("_Bedrock", 1f);
        rock.SetPropertyBlock(tint);
        detail.SetPropertyBlock(tint);
        visibility.Register(cell, rock, detail);
    }

    public void Watch(HexCoord cell, TileContent content, Renderer rock, Renderer detail = null)
    {
        var site = content.GetComponent<DigSite>();
        var tile = site.Tile;
        var original = rock.sharedMaterials;
        SetSurface(rock, false);
        var detailMaterials = detail ? detail.sharedMaterials : null;
        if (detail) SetSurface(detail, false);
        visibility.Register(cell, rock, detail);
        content.Revealed += _ =>
        {
            tunnels?.See(cell);
            SetSurface(rock, true, original);
            if (detail) SetSurface(detail, true, detailMaterials);
            visibility.Register(cell, rock, detail);
        };
        site.StateChanged += () =>
        {
            if (site.IsDigging) digging.Add(cell);
            else digging.Remove(cell);
            nextUpdate = 0;
        };
        int stage = 0;
        tile.Damaged += () =>
        {
            int nextStage = Mathf.FloorToInt(tile.DugRatio * 10);
            if (nextStage == stage) return;
            stage = nextStage;
            // Preserve the per-wall opacity while excavation changes the crack pattern.
            rock.GetPropertyBlock(damage);
            damage.SetFloat(Damage, tile.DugRatio);
            rock.SetPropertyBlock(damage);
            if (detail) detail.SetPropertyBlock(damage);
            if (view && view.orthographicSize <= 28f)
                EmitDust(rock.bounds.center + Vector3.up * rock.bounds.extents.y, 6, 0.8f);
        };
        tile.Excavated += () =>
        {
            digging.Remove(cell);
            if (view && view.orthographicSize <= 36f)
                EmitDust(rock.bounds.center + Vector3.up * rock.bounds.extents.y, 28, 1.75f);
        };
    }

    private void OnCellOpened(HexCoord cell)
    {
        tunnels?.Open(cell);
        // The FBX contains only the inner 331 floors. Create outer floors on demand.
        if (!floorByCell.TryGetValue(cell, out var floor) && floorTemplate)
        {
            floor = Instantiate(floorTemplate, map.CellToWorld(cell), floorTemplate.transform.rotation, floors);
            floor.SetPropertyBlock(null);
            floor.name = $"Floor {cell}";
            floorByCell.Add(cell, floor);
        }
        if (floor) floor.enabled = true;
        // Reconsider only the new cell and its six neighbors.
        CheckJunction(cell);
        for (int i = 0; i < HexCoord.DirectionCount; i++) CheckJunction(cell.Neighbor(i));
        nextUpdate = 0f;
    }

    private void CheckJunction(HexCoord cell)
    {
        if (!map.IsOpen(cell)) return;
        int exits = 0;
        for (int i = 0; i < HexCoord.DirectionCount; i++)
            if (map.IsOpen(cell.Neighbor(i))) exits++;
        if (exits >= 3 || cell == default) junctions.Add(cell);
    }

    private void LateUpdate()
    {
        tunnels?.Upload();
        if (!view || !map) return;
        visibility.Refresh(map, view);
        if (Time.unscaledTime >= nextUpdate)
        {
            nextUpdate = Time.unscaledTime + 0.15f;
            var ray = view.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            if (new Plane(Vector3.up, map.transform.position).Raycast(ray, out float distance))
                focus = ray.GetPoint(distance);
            chosen.Clear();
            ChooseLights(digging);
            ChooseLights(junctions);
            AssignLights();
        }

        foreach (var lamp in lamps)
        {
            var light = lamp.light;
            float step = intensity * Time.unscaledDeltaTime / fadeSeconds;
            if (light.transform.position != lamp.target)
            {
                light.intensity = Mathf.MoveTowards(light.intensity, 0f, step);
                if (light.intensity == 0f) light.transform.position = lamp.target;
            }
            else light.intensity = Mathf.MoveTowards(light.intensity, lamp.brightness, step);
            light.enabled = light.intensity > 0f;
        }
    }

    private void ChooseLights(HashSet<HexCoord> cells)
    {
        candidates.Clear();
        float reach = view.orthographicSize * Mathf.Max(1.5f, view.aspect) + spacing * radiusInCells;
        foreach (var cell in cells)
            if ((map.CellToWorld(cell) - focus).sqrMagnitude < reach * reach) candidates.Add(cell);
        candidates.Sort(CompareDistance);
        foreach (var cell in candidates)
        {
            if (chosen.Count == lamps.Count) break;
            bool overlaps = false;
            foreach (var other in chosen)
                if (cell.DistanceTo(other) <= 1)
                {
                    overlaps = true;
                    break;
                }
            if (!overlaps) chosen.Add(cell);
        }
    }

    private int CompareDistance(HexCoord a, HexCoord b)
    {
        float first = (map.CellToWorld(a) - focus).sqrMagnitude;
        float second = (map.CellToWorld(b) - focus).sqrMagnitude;
        return first.CompareTo(second);
    }

    private void AssignLights()
    {
        foreach (var lamp in lamps) lamp.brightness = 0f;
        // Keep existing assignments even when the camera changes the priority order.
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = chosen.Count - 1; i >= 0; i--)
            {
                var cell = chosen[i];
                bool working = digging.Contains(cell);
                Vector3 position = map.CellToWorld(cell) + Vector3.up * (spacing * 0.52f);
                Lamp available = null;
                foreach (var lamp in lamps)
                {
                    if (lamp.brightness > 0f) continue;
                    if (lamp.target == position) { available = lamp; break; }
                    if (pass == 1 && (available == null || lamp.light.intensity < available.light.intensity))
                        available = lamp;
                }
                if (available == null) continue;
                available.target = position;
                available.brightness = intensity * (working ? 1.5f : 1f);
                chosen.RemoveAt(i);
            }
        }
    }

    public ParticleSystem CreateEmitter(string name, Transform parent)
    {
        var system = new GameObject(name).AddComponent<ParticleSystem>();
        system.transform.SetParent(parent, false);
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 256;
        var emission = system.emission;
        emission.enabled = false;
        var shape = system.shape;
        shape.enabled = false;
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        system.GetComponent<ParticleSystemRenderer>().sharedMaterial = particles;
        system.Play();
        return system;
    }

    private void EmitDust(Vector3 center, int count, float size)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (float)dustRandom.NextDouble() * Mathf.PI * 2f;
            float radius = (float)dustRandom.NextDouble() * spacing * 0.38f;
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            var particle = new ParticleSystem.EmitParams
            {
                position = center + new Vector3(offset.x, 0f, offset.y),
                velocity = new Vector3(offset.x, 2f, offset.y) * 0.65f,
                startSize = Mathf.Lerp(0.25f, size, (float)dustRandom.NextDouble()),
                startLifetime = Mathf.Lerp(0.35f, 0.85f, (float)dustRandom.NextDouble()),
                startColor = new Color(0.94f, 0.73f, 0.48f, 0.65f)
            };
            dust.Emit(particle, 1);
        }
    }

    private void OnDestroy()
    {
        if (map) map.CellOpenedAt -= OnCellOpened;
        visibility.Dispose();
        foreach (var surface in surfaces.Values) Destroy(surface);
        if (particles) Destroy(particles);
        if (tunnels != null)
        {
            tunnels.Dispose();
            UniversalRenderPipeline.asset.shadowDistance = sharedShadowDistance;
            UniversalRenderPipeline.asset.colorGradingMode = sharedGrading;
        }
    }
}
