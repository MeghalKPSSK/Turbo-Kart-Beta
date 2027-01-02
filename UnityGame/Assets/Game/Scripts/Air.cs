using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
namespace PMW
{
    /// Draws the contact shadows and the shafts of sun over the player's picture (PMWAir.shader).
    public class Air : MonoBehaviour
    {
        class Pass : ScriptableRenderPass
        {
            public Material m; public Pass() { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing; requiresIntermediateTexture = true; ConfigureInput(ScriptableRenderPassInput.Depth); }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame) { var r = frame.Get<UniversalResourceData>(); if (r.isActiveTargetBackBuffer) return; var from = r.activeColorTexture; var d = graph.GetTextureDesc(from); d.name = "PMW Air"; d.clearBuffer = false; d.msaaSamples = MSAASamples.None; var to = graph.CreateTexture(d); graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(from, to, m, 0), "PMW Air"); r.cameraColor = to; }
        }
        public Camera cam; public Light sun; Pass pass; Material m;
        void OnEnable() { m = new Material(Resources.Load<Shader>("Shaders/PMWAir")); pass = new Pass { m = m }; RenderPipelineManager.beginCameraRendering += Draw; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Draw; if (m) Destroy(m); }
        void Draw(ScriptableRenderContext context, Camera c)
        {
            if (c != cam || Options.Quality == 0 && Options.Look == 0) return; var d = -sun.transform.forward; var at = cam.WorldToViewportPoint(cam.transform.position + d * 1000); var seen = at.z > 0 ? Mathf.Clamp01(1.6f - Mathf.Max(Mathf.Abs(at.x - .5f), Mathf.Abs(at.y - .5f))) * Mathf.Clamp01(Vector3.Dot(cam.transform.forward, d) * 2) : 0;
            m.SetVector("_SunAt", new Vector4(at.x, at.y, seen, 0)); m.SetVector("_SunDir", d); m.SetVector("_SunTint", sun.color * sun.intensity * .5f); cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
        }
    }
}
