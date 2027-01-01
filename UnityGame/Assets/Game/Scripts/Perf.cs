using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using Unity.Profiling; using System.IO; using System.Text;
namespace PMW
{
    /// Keeps the frame rate steady: when the graphics card falls behind, the picture is drawn a little smaller and sharpened back up, one small step at a time.
    /// In the editor it also writes what each stretch of driving cost to Logs/perf.txt.
    public class Perf : MonoBehaviour
    {
        const float Aim = 1 / 60f, Least = .72f; static readonly FrameTiming[] last = new FrameTiming[1]; float gpu, cpu, all, since, change; int n; public static float Cut = 1; public static bool Testing;
        public static void Begin(GameObject on) { if (!on.GetComponent<Perf>()) on.AddComponent<Perf>(); }
#if UNITY_EDITOR
        ProfilerRecorder draws, passes, tris, shadow; static readonly string[] Watch = { "GC.Collect", "FixedBehaviourUpdate", "BehaviourUpdate", "LateBehaviourUpdate", "Physics.Simulate", "RenderPipelineManager.DoRenderLoop_Internal()", "Gfx.WaitForPresentOnGfxThread", "EditorLoop", "Camera.Render", "Mesh.CreateMesh", "Shader.CreateGPUProgram" }; readonly ProfilerRecorder[] watch = new ProfilerRecorder[Watch.Length]; float noted; float worst; readonly StringBuilder log = new();
        void OnEnable() { for (var i = 0; i < Watch.Length; i++) watch[i] = new ProfilerRecorder(Watch[i], 1, ProfilerRecorderOptions.Default | ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.StartImmediately); draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"); passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"); tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"); shadow = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count"); }
        void OnDisable() { foreach (var w in watch) w.Dispose(); draws.Dispose(); passes.Dispose(); tris.Dispose(); shadow.Dispose(); }
#endif
        void Update()
        {
            FrameTimingManager.CaptureFrameTimings(); var dt = Time.unscaledDeltaTime; if (FrameTimingManager.GetLatestTimings(1, last) > 0) { gpu += (float)last[0].gpuFrameTime; cpu += (float)last[0].cpuMainThreadFrameTime; } all += dt; n++; since += dt;
#if UNITY_EDITOR
            worst = Mathf.Max(worst, dt); if (dt > .030f && Time.frameCount > 200) { log.Clear(); log.AppendFormat("   hitch {0:0} ms at {1:0} s:", dt * 1000, Time.unscaledTime); for (var i = 0; i < watch.Length; i++) if (watch[i].Valid && watch[i].LastValue > 1000000) log.AppendFormat("  {0} {1:0.0}", Watch[i], watch[i].LastValue / 1e6f); log.Append('\n'); try { File.AppendAllText("Logs/perf.txt", log.ToString()); } catch { } }
            // for measuring only, never in the built game: ] puts the car in the middle of town
            var k = UnityEngine.InputSystem.Keyboard.current; if (k != null && k.rightBracketKey.wasPressedThisFrame && Game.I && Game.I.player) { Testing = true; Game.I.player.Place(new Vector3(146, 14.6f, -798), Quaternion.identity, 0); }
#endif
            if (since < 1) return; var f = all / n; var g = gpu / n / 1000f; var c = cpu / n / 1000f; change -= since; since = 0;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset rp && change <= 0 && !Menu.Open)
            {
                // only when drawing is what holds the frame up; a smaller picture does nothing for a busy processor
                var was = Cut; if (f > Aim * 1.12f && (g > c * 1.05f || g <= 0) && Cut > Least) Cut = Mathf.Max(Least, Cut - .07f); else if (Cut < 1 && f < Aim * 1.06f && g > 0 && g < Aim * .62f) Cut = Mathf.Min(1, Cut + .05f);
                if (was != Cut) { rp.renderScale = Options.Scale * Cut; change = Cut > was ? 5 : 2; }
            }
#if UNITY_EDITOR
            if ((noted += 1) >= 5) { noted = 0; log.Clear(); log.AppendFormat("{0:0} s  {1:0} fps  worst {2:0} ms  cpu {3:0.0} ms  gpu {4:0.0} ms  draws {5}  passes {6}  tris {7:0.00} M  shadow casters {8}  picture x{9:0.00}  at {10}\n", Time.unscaledTime, 1 / f, worst * 1000, c * 1000, g * 1000, draws.LastValue, passes.LastValue, tris.LastValue / 1e6f, shadow.LastValue, Options.Scale * Cut, Game.I && Game.I.player ? Game.I.player.transform.position.ToString("0") : "-"); try { File.AppendAllText("Logs/perf.txt", log.ToString()); } catch { } worst = 0; }
#endif
            all = gpu = cpu = 0; n = 0;
        }
    }
}
