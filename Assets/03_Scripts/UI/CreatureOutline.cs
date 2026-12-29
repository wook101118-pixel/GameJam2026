using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// Outlines the creature under the mouse and all selected units.
// Their models are drawn into a mask, and the outline follows the edge of that mask on screen,
// so its width does not depend on the zoom or the model. Nothing is drawn when there is nothing to outline.
[RequireComponent(typeof(AntTooltip))]
public class CreatureOutline : MonoBehaviour
{
    [SerializeField]
    private Shader shader;
    [SerializeField]
    private Color  color = Color.white;
    [SerializeField, Range(1f, 8f), Tooltip("Width in pixels on a screen 1080 pixels high")]
    private float  width = 2.5f;

    private readonly List<SkinnedMeshRenderer> models = new List<SkinnedMeshRenderer>();
    private readonly List<SkinnedMeshRenderer> found  = new List<SkinnedMeshRenderer>();
    private AntTooltip  tooltip;
    private Camera      mainCamera;
    private Material    material;
    private OutlinePass pass;

    private void Awake()
    {
        tooltip    = GetComponent<AntTooltip>();
        mainCamera = Camera.main;
        material   = CoreUtils.CreateEngineMaterial(shader);
        pass       = new OutlinePass(models, material);
    }

    private void OnEnable()  => RenderPipelineManager.beginCameraRendering += OnBeginCamera;
    private void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
    private void OnDestroy() => CoreUtils.Destroy(material);

    private void OnBeginCamera(ScriptableRenderContext context, Camera view)
    {
        if (view != mainCamera) return;

        models.Clear();
        if (tooltip.Hovered) Add(tooltip.Hovered);
        foreach (var health in Health.Active)
            if (health.TryGetComponent(out UnitController unit) && unit.IsSelected && unit != tooltip.Hovered) Add(unit);
        if (models.Count == 0) return;

        pass.SetLook(color, width);
        view.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
    }

    private void Add(Component creature)
    {
        creature.GetComponentsInChildren(found);
        foreach (var model in found)
            if (model.enabled && model.sharedMesh) models.Add(model);
    }

    private class OutlinePass : ScriptableRenderPass
    {
        private static readonly int OutlineColor = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineStep  = Shader.PropertyToID("_OutlineStep");

        private readonly List<SkinnedMeshRenderer> models;
        private readonly Material material;
        private float width;

        private class PassData
        {
            public List<SkinnedMeshRenderer> models;
            public Material      material;
            public TextureHandle mask;
        }

        public OutlinePass(List<SkinnedMeshRenderer> models, Material material)
        {
            this.models     = models;
            this.material   = material;
            // Health bars and labels are transparent, so they stay on top of the outline.
            renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
        }

        public void SetLook(Color color, float width)
        {
            this.width = width;
            material.SetColor(OutlineColor, color);
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var screen = frame.Get<UniversalCameraData>().cameraTargetDescriptor;
            float pixels = Mathf.Max(1f, width * screen.height / 1080f);
            material.SetVector(OutlineStep, new Vector4(pixels / screen.width, pixels / screen.height));

            var mask = graph.CreateTexture(new TextureDesc(screen.width, screen.height)
            {
                name        = "Creature silhouettes",
                format      = GraphicsFormat.R8_UNorm,
                msaaSamples = MSAASamples.MSAA4x,
                clearBuffer = true,
                clearColor  = Color.clear
            });

            using (var builder = graph.AddRasterRenderPass<PassData>("Creature silhouettes", out var data))
            {
                data.models   = models;
                data.material = material;
                builder.SetRenderAttachment(mask, 0);
                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                {
                    foreach (var model in data.models)
                        for (int i = 0; i < model.sharedMesh.subMeshCount; i++)
                            context.cmd.DrawRenderer(model, data.material, i, 0);
                });
            }

            using (var builder = graph.AddRasterRenderPass<PassData>("Creature outline", out var data))
            {
                data.material = material;
                data.mask     = mask;
                builder.UseTexture(mask);
                builder.SetRenderAttachment(frame.Get<UniversalResourceData>().activeColorTexture, 0);
                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                    Blitter.BlitTexture(context.cmd, data.mask, new Vector4(1f, 1f, 0f, 0f), data.material, 1));
            }
        }
    }
}
