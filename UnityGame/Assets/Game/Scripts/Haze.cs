using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.RenderGraphModule; using UnityEngine.Rendering.Universal;
namespace PMW
{
    /// Draws all smoke and dust into a picture of half the width and height and lays it over the scene once. Nothing is done while there is no smoke.
    public class Haze : MonoBehaviour
    {
        class Pass : ScriptableRenderPass
        {
            class Puffs { public RendererListHandle list; } class Mix { public TextureHandle from; public Material m; } public Material mix; static readonly ShaderTagId tag = new("PMWHaze");
            public Pass() { renderPassEvent = RenderPassEvent.AfterRenderingTransparents; requiresIntermediateTexture = true; ConfigureInput(ScriptableRenderPassInput.Depth); }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var r = frame.Get<UniversalResourceData>(); if (r.isActiveTargetBackBuffer) return; var cam = frame.Get<UniversalCameraData>(); var draw = new DrawingSettings(tag, new SortingSettings(cam.camera) { criteria = SortingCriteria.CommonTransparent }); var filter = new FilteringSettings(RenderQueueRange.transparent); var list = graph.CreateRendererList(new RendererListParams(frame.Get<UniversalRenderingData>().cullResults, draw, filter));
                var d = graph.GetTextureDesc(r.activeColorTexture); d.name = "PMW Haze"; d.width = Mathf.Max(1, d.width / 2); d.height = Mathf.Max(1, d.height / 2); d.msaaSamples = MSAASamples.None; d.clearBuffer = true; d.clearColor = new Color(0, 0, 0, 1); d.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat; d.filterMode = FilterMode.Bilinear; var half = graph.CreateTexture(d);
                using (var b = graph.AddRasterRenderPass<Puffs>("PMW Haze", out var data)) { data.list = list; b.UseRendererList(list); b.UseTexture(r.cameraDepthTexture); b.SetRenderAttachment(half, 0); b.SetRenderFunc((Puffs p, RasterGraphContext c) => c.cmd.DrawRendererList(p.list)); }
                using (var b = graph.AddRasterRenderPass<Mix>("PMW Haze over", out var data)) { data.from = half; data.m = mix; b.UseTexture(half); b.UseTexture(r.cameraDepthTexture); b.SetRenderAttachment(r.activeColorTexture, 0); b.SetRenderFunc((Mix p, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, p.from, new Vector4(1, 1, 0, 0), p.m, 0)); }
            }
        }
        public static bool Half = true; static readonly List<ParticleSystem> puffs = new(); Pass pass; Material mix;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { puffs.Clear(); Half = true; }
        public static void Add(ParticleSystem p) => puffs.Add(p);
        void OnEnable() { mix = new Material(Resources.Load<Shader>("Shaders/PMWHazeMix")); pass = new Pass { mix = mix }; RenderPipelineManager.beginCameraRendering += Draw; } void OnDisable() { RenderPipelineManager.beginCameraRendering -= Draw; if (mix) Destroy(mix); }
        bool any; void LateUpdate() { any = false; for (var i = puffs.Count - 1; i >= 0; i--) { if (!puffs[i]) { puffs.RemoveAt(i); continue; } if (puffs[i].particleCount > 0) any = true; } Shader.SetGlobalFloat("_HazeHalf", Half ? 1 : 0); }
        void Draw(ScriptableRenderContext context, Camera c) { if (Half && any && c.cameraType == CameraType.Game) c.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass); }
    }
}
