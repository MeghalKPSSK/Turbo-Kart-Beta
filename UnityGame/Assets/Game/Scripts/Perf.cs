using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using Unity.Profiling; using System.IO; using System.Text;
namespace PMW
{
    /// Keeps the frame rate steady: when the graphics card falls behind, the picture is drawn a little smaller and sharpened back up, one small step at a time.
    /// In the editor it also writes what each stretch of driving cost to Logs/perf.txt.
    public class Perf : MonoBehaviour
    {
        const float Aim = 1 / 60f, Least = .72f; static readonly FrameTiming[] last = new FrameTiming[1]; float gpu, cpu, all, since, change; int n; public static float Cut = 1; public static bool Testing; bool sweeping;
        public static void Begin(GameObject on) { Testing = false; View = -1; if (!on.GetComponent<Perf>()) on.AddComponent<Perf>(); }
#if UNITY_EDITOR
        ProfilerRecorder draws, passes, tris, shadow; static readonly string[] Watch = { "GC.Collect", "FixedBehaviourUpdate", "BehaviourUpdate", "LateBehaviourUpdate", "Physics.Simulate", "RenderPipelineManager.DoRenderLoop_Internal()", "Gfx.WaitForPresentOnGfxThread", "EditorLoop", "Camera.Render", "Mesh.CreateMesh", "Shader.CreateGPUProgram" }; readonly ProfilerRecorder[] watch = new ProfilerRecorder[Watch.Length]; float noted; float worst; readonly StringBuilder log = new();
        void OnEnable() { for (var i = 0; i < Watch.Length; i++) watch[i] = new ProfilerRecorder(Watch[i], 1, ProfilerRecorderOptions.Default | ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.StartImmediately); draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"); passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"); tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"); shadow = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count"); }
        void OnDisable() { foreach (var w in watch) w.Dispose(); draws.Dispose(); passes.Dispose(); tris.Dispose(); shadow.Dispose(); }
#endif
#if UNITY_EDITOR
        /// Who asks for all the drawing: every visible renderer, grouped by where it hangs.
        static void Count()
        {
            var by = new System.Collections.Generic.Dictionary<string, (int n, int seen, int subs, long tris, int shadow)>(); foreach (var r in FindObjectsByType<Renderer>()) { if (!r.enabled) continue; var t = r.transform; var name = ""; while (t) { var q = System.Text.RegularExpressions.Regex.Replace(t.name, "[-0-9.,() ]+", "#"); name = name == "" ? q : (t.parent == null || t.parent.parent == null ? q + "/" : "") + name; t = t.parent; } name += " L" + r.gameObject.layer + " " + r.GetType().Name; by.TryGetValue(name, out var c); var m = r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null; long k = 0; if (m) for (var i = 0; i < m.subMeshCount; i++) k += m.GetIndexCount(i) / 3; var s = r.sharedMaterials.Length; by[name] = (c.n + 1, c.seen + (r.isVisible ? 1 : 0), c.subs + (r.isVisible ? s : 0), c.tris + (r.isVisible ? k : 0), c.shadow + (r.isVisible && r.shadowCastingMode != ShadowCastingMode.Off ? s : 0)); }
            var l = new System.Collections.Generic.List<string>(); foreach (var (k, c) in by) l.Add($"{c.subs,6} draws  {c.seen,5}/{c.n,-5} seen  {c.tris / 1000,6} k tris  {c.shadow,5} shadow  {k}"); l.Sort((a, b) => string.CompareOrdinal(b, a)); File.WriteAllLines("Logs/scene.txt", l);
        }
#endif
#if UNITY_EDITOR
        int shown, spot, mirrorWas;
        /// Every kind of traffic, parked ahead in daylight, two at a time.
        void Parade()
        {
            var old = GameObject.Find("parade"); if (old) Destroy(old); var root = new GameObject("parade").transform; Sky.Turn(Sky.Kind.Clear, true); Sky.Hour = 11; var g = Game.I; g.player.Place(new Vector3(146, 14.6f, -798), Quaternion.Euler(0, -90, 0), 0); foreach (var c in Traffic.I.cars) c.gameObject.SetActive(false);
            var ids = new[] { "traffic_sedan", "traffic_hatch", "traffic_estate", "traffic_suv", "traffic_pickup", "traffic_van", "traffic_truck", "traffic_bus" }; var paint = new Color[] { new(.08f, .17f, .36f), new(.5f, .06f, .06f), new(.1f, .11f, .12f), new(.86f, .86f, .84f), new(.62f, .4f, .16f), new(.86f, .86f, .84f), new(.08f, .17f, .36f), new(.70f, .10f, .09f) };
            for (var i = 0; i < 2; i++) { var n = (shown + i) % ids.Length; var big = n > 5; var at = City.On(146 - (big ? 15 : 9.5f), -798 + (i == 0 ? -1 : 1) * (big ? 4.6f : 3f), 0); var o = Art.Build(ids[n], root, null, Art.Body(ids[n], paint[n], big ? new Color(.88f, .84f, .74f) : Color.white, big ? 2 : 0), 9); o.transform.SetPositionAndRotation(at, Quaternion.Euler(0, (shown / 8) % 2 == 0 ? (i == 0 ? 60 : 120) : (i == 0 ? -125 : -55), 0)); } shown += 2;
        }
        /// What each effect really costs: switched off one at a time, with the plain picture measured before and after.
        System.Collections.IEnumerator Sweep(bool finish = false)
        {
            Testing = sweeping = true; Sky.Turn(Sky.Kind.Clear, true); Sky.Hour = 12; var rp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; var cam = Camera.main; var u = cam.GetUniversalAdditionalCameraData(); var post = GameObject.Find("Post").GetComponent<Volume>(); var air = FindAnyObjectByType<Air>(); var ms = rp.msaaSampleCount; var sd = rp.shadowDistance; File.AppendAllText("Logs/perf.txt", "sweep\n");
            ScriptableRendererFeature ao = null; if (rp.rendererDataList[0] is UniversalRendererData data) foreach (var q in data.rendererFeatures) if (q && q.name.Contains("Occlusion")) ao = q;
            void Soft(SoftShadowQuality q) { if (RenderSettings.sun) RenderSettings.sun.GetUniversalAdditionalLightData().softShadowQuality = q; }
            void After(bool on) { if (!ao) return; const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; var s = ao.GetType().GetField("m_Settings", any)?.GetValue(ao); s?.GetType().GetField("AfterOpaque", any)?.SetValue(s, on); }
            void Named(string n, System.Action<MeshRenderer> what) { foreach (var r in FindObjectsByType<MeshRenderer>()) if (r.name.StartsWith(n)) what(r); } void Fronts(System.Action<Material> what) { foreach (var m in City.I.fronts.Values) what(m); }
            var tries = new (string n, System.Action off, System.Action on)[] { ("as it is", null, null), ("picture .72", () => rp.renderScale = .72f, () => rp.renderScale = 1), ("picture .5", () => rp.renderScale = .5f, () => rp.renderScale = 1), ("MSAA 2", () => rp.msaaSampleCount = 2, () => rp.msaaSampleCount = ms), ("MSAA off", () => rp.msaaSampleCount = 1, () => rp.msaaSampleCount = ms), ("as it is", null, null), ("all post off", () => u.renderPostProcessing = false, () => u.renderPostProcessing = true), ("air off", () => { if (air) air.enabled = false; }, () => { if (air) air.enabled = true; }), ("shadows off", () => u.renderShadows = false, () => u.renderShadows = true), ("soft shadows low", () => Soft(SoftShadowQuality.Low), () => Soft(SoftShadowQuality.UsePipelineSettings)), ("hard shadows", () => RenderSettings.sun.shadows = LightShadows.Hard, () => RenderSettings.sun.shadows = LightShadows.Soft), ("AO off", () => ao.SetActive(false), () => ao.SetActive(true)), ("AO before", () => After(false), () => After(true)), ("cards off", () => Island.I.Pictures(false), () => Island.I.Pictures(true)), ("near trees off", () => Forest.Hide = 1, () => Forest.Hide = 0), ("mid trees off", () => Forest.Hide = 2, () => Forest.Hide = 0), ("far trees off", () => Forest.Hide = 4, () => Forest.Hide = 0), ("undergrowth off", () => Forest.Hide = 8, () => Forest.Hide = 0), ("tree shade off", () => Forest.Hide = 16, () => Forest.Hide = 0), ("mirror off", () => { mirrorWas = Options.Mirror; Options.Mirror = 0; }, () => Options.Mirror = mirrorWas), ("people off", () => Crowd.Hidden = true, () => Crowd.Hidden = false), ("house shade off", () => Named("Houses", r => r.shadowCastingMode = ShadowCastingMode.Off), () => Named("Houses", r => r.shadowCastingMode = ShadowCastingMode.On)), ("trim off", () => Named("Trim", r => r.forceRenderingOff = true), () => Named("Trim", r => r.forceRenderingOff = false)), ("trim shade off", () => Named("Trim", r => r.shadowCastingMode = ShadowCastingMode.Off), () => { }), ("fences off", () => Named("Fences", r => r.forceRenderingOff = true), () => Named("Fences", r => r.forceRenderingOff = false)), ("no lacquer", () => Fronts(m => m.DisableKeyword("_COAT")), () => Fronts(m => m.EnableKeyword("_COAT"))), ("no rooms", () => Fronts(m => m.SetFloat("_Facade", 0)), () => Fronts(m => m.SetFloat("_Facade", 1))), ("no relief", () => Fronts(m => m.SetFloat("_Parallax", 0)), () => Fronts(m => m.SetFloat("_Parallax", .7f))), ("as it is", null, null), ("nothing but sky", () => cam.farClipPlane = 1, () => cam.farClipPlane = 9000), ("as it is", null, null) };
            T V<T>() where T : VolumeComponent { post.profile.TryGet<T>(out var v); return v; } void Act(VolumeComponent v, bool on) { if (v) v.active = on; } var hdr = rp.hdrColorBufferPrecision;
            if (finish) tries = new (string n, System.Action off, System.Action on)[] { ("as it is", null, null), ("motion blur off", () => Act(V<MotionBlur>(), false), () => Act(V<MotionBlur>(), true)), ("bloom off", () => Act(V<Bloom>(), false), () => Act(V<Bloom>(), true)), ("fringe off", () => Act(V<ChromaticAberration>(), false), () => Act(V<ChromaticAberration>(), true)), ("all three off", () => { Act(V<MotionBlur>(), false); Act(V<Bloom>(), false); Act(V<ChromaticAberration>(), false); }, () => { Act(V<MotionBlur>(), true); Act(V<Bloom>(), true); Act(V<ChromaticAberration>(), true); }), ("plain upscale", () => rp.upscalingFilter = UpscalingFilterSelection.Linear, () => rp.upscalingFilter = UpscalingFilterSelection.FSR), ("no opaque copy", () => rp.supportsCameraOpaqueTexture = false, () => rp.supportsCameraOpaqueTexture = true), ("hdr off", () => rp.supportsHDR = false, () => rp.supportsHDR = true), ("as it is", null, null), ("no copy + plain", () => { rp.supportsCameraOpaqueTexture = false; rp.upscalingFilter = UpscalingFilterSelection.Linear; }, () => { rp.supportsCameraOpaqueTexture = true; rp.upscalingFilter = UpscalingFilterSelection.FSR; }), ("two cascades", () => rp.shadowCascadeCount = 2, () => rp.shadowCascadeCount = 4), ("near + far 1500", () => cam.farClipPlane = 1500, () => cam.farClipPlane = 9000), ("as it is", null, null) };
            rp.renderScale = 1; foreach (var t in tries) { t.off?.Invoke(); yield return new WaitForSecondsRealtime(1.2f); var from = Time.unscaledTime; var f0 = Time.frameCount; yield return new WaitForSecondsRealtime(4); var took = (Time.unscaledTime - from) / (Time.frameCount - f0); t.on?.Invoke(); File.AppendAllText("Logs/perf.txt", $"   {t.n,-18} {took * 1000:0.0} ms  {1 / took:0} fps\n"); }
            File.AppendAllText("Logs/perf.txt", "sweep done\n"); rp.shadowDistance = sd; sweeping = false; Options.Apply();
        }
#endif
        /// Films what is on the screen, every frame of it, for showing: thirty to the second however long each takes to draw.
        static int reel; System.Collections.IEnumerator Film() { var to = $"Logs/film{reel++}"; System.IO.Directory.CreateDirectory(to); Time.captureFramerate = 30; var wait = new WaitForEndOfFrame(); for (var n = 0; n < 1500 && Time.captureFramerate == 30; n++) { yield return wait; var t = ScreenCapture.CaptureScreenshotAsTexture(); var small = RenderTexture.GetTemporary(1280, 720); Graphics.Blit(t, small); var was = RenderTexture.active; RenderTexture.active = small; var o = new Texture2D(1280, 720, TextureFormat.RGB24, false); o.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); o.Apply(); RenderTexture.active = was; RenderTexture.ReleaseTemporary(small); System.IO.File.WriteAllBytes($"{to}/{n:00000}.jpg", o.EncodeToJPG(88)); Destroy(t); Destroy(o); } Time.captureFramerate = 0; }
        /// Places to look from while testing: over the town, at people, on roofs, up at a tower, round the port.
        public static int View = -1; public static void Look(Camera cam)
        {
            var me = Game.I.player.transform.position; var b = City.I.Bounds; var mid = new Vector3(b.center.x, 0, b.center.y); Vector3 from, at; var t = Time.unscaledTime * .05f; var port = World.Places.Find(q => q.kind == "port"); var quay = port == null ? me : World.ToGame(new(port.x, port.y)); quay.y = City.Height(quay.x, quay.z);
            switch (View)
            {
                case 0: at = mid + Vector3.up * 50; from = mid + new Vector3(Mathf.Cos(t) * 330, 170, Mathf.Sin(t) * 330); break;
                case 1: at = Crowd.Near(me, false, out var yaw) + Vector3.up * 1.1f; from = at + Quaternion.Euler(0, yaw + 25, 0) * Vector3.forward * 4.2f + Vector3.up * .35f; break;
                case 2: at = Crowd.Near(me, true, out yaw) + Vector3.up * 1; from = at + Quaternion.Euler(0, yaw + 20, 0) * Vector3.forward * 11 + Vector3.up * 4.5f; break;
                case 3: at = mid + Vector3.up * 90; from = mid + new Vector3(-150, 6, -150); from.y = City.Height(from.x, from.z) + 30; break;
                case 4: at = quay + Vector3.up * 12; from = quay + new Vector3(Mathf.Cos(t) * 75, 24, Mathf.Sin(t) * 75); break;
                case 5: at = quay + Vector3.up * 2; from = quay + new Vector3(Mathf.Cos(t) * 24, 4, Mathf.Sin(t) * 24); break;
                case 6: at = me + Vector3.up * 14; from = me + new Vector3(Mathf.Cos(t) * 60, 42, Mathf.Sin(t) * 60); break;
                default: at = me + Vector3.up * 3; from = me + new Vector3(Mathf.Cos(t) * 14, 2.2f, Mathf.Sin(t) * 14); break;
            }
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); cam.fieldOfView = 55;
        }
        void Update()
        {
            FrameTimingManager.CaptureFrameTimings(); var dt = Time.unscaledDeltaTime; if (FrameTimingManager.GetLatestTimings(1, last) > 0) { gpu += (float)last[0].gpuFrameTime; cpu += (float)last[0].cpuMainThreadFrameTime; } all += dt; n++; since += dt;
#if UNITY_EDITOR
            worst = Mathf.Max(worst, dt); if (dt > .030f && Time.frameCount > 200) { log.Clear(); log.AppendFormat("   hitch {0:0} ms at {1:0} s:", dt * 1000, Time.unscaledTime); for (var i = 0; i < watch.Length; i++) if (watch[i].Valid && watch[i].LastValue > 1000000) log.AppendFormat("  {0} {1:0.0}", Watch[i], watch[i].LastValue / 1e6f); log.Append('\n'); try { File.AppendAllText("Logs/perf.txt", log.ToString()); } catch { } }
            // for measuring only, never in the built game: ] puts the car in the middle of town
            var k = UnityEngine.InputSystem.Keyboard.current; if (k != null && Game.I && Game.I.player && !Menu.Open) { if (k.leftBracketKey.wasPressedThisFrame) { Testing = true; Spots.Visiting = "safe"; Menu.Show(1); } if (k.quoteKey.wasPressedThisFrame) { Testing = true; Spots.Visiting = "garage"; Menu.Show(1); } }
            if (k != null && !Title.Open) foreach (var q in new[] { k.digit0Key, k.digit4Key, k.digit5Key, k.digit6Key, k.digit7Key, k.digit8Key, k.digit9Key }) if (q.wasPressedThisFrame) Testing = true;
            if (k != null && Game.I && Game.I.player && !Title.Open && !Menu.Open) { if (k.jKey.wasPressedThisFrame) { Testing = true; Spots.Ace(); } if (k.kKey.wasPressedThisFrame) { Testing = true; Career.Skip(); } if (k.iKey.wasPressedThisFrame) { Testing = true; Career.Fell(); Game.I.hud.Say($"{Career.Down} down"); } if (k.lKey.wasPressedThisFrame) { Testing = true; Career.Free = !Career.Free; Game.I.hud.Say(Career.Free ? "All open" : "As earned"); } if (k.yKey.wasPressedThisFrame) { Testing = true; Spots.Lengths(); } if (k.oKey.wasPressedThisFrame) { Testing = true; Spots.Visit(); } }
            if (k != null && k.f5Key.wasPressedThisFrame && Game.I && Game.I.player) { Testing = true; StartCoroutine(Island.Tour()); }
            if (k != null && k.f10Key.wasPressedThisFrame && Game.I && Game.I.player) { Testing = true; StartCoroutine(Island.Ram()); }
            if (k != null && k.f9Key.wasPressedThisFrame && Game.I && Game.I.player) { Testing = true; var say = Island.Both(Game.I.player.transform.position, 170); Debug.Log(say); System.IO.File.AppendAllText("Logs/flood.txt", say + "\n"); }
            if (k != null && k.f7Key.wasPressedThisFrame && Game.I) { Testing = true; if (Time.captureFramerate == 0) StartCoroutine(Film()); else Time.captureFramerate = 0; }
            if (k != null && k.f6Key.wasPressedThisFrame && Game.I && Game.I.player) { Testing = true; View = View >= 7 ? -1 : View + 1; }
            if (k != null && k.backslashKey.wasPressedThisFrame && Game.I && Game.I.player) { Testing = true; Parade(); }
            if (k != null && k.semicolonKey.wasPressedThisFrame && Game.I && Game.I.player && !sweeping) StartCoroutine(Sweep(k.shiftKey.isPressed)); if (k != null && k.bKey.wasPressedThisFrame && Game.I && Game.I.player) { Testing = true; Sky.Turn(Sky.Kind.Clear, true); Sky.Hour = 10; var r = System.Array.Find(Island.Roads, q => q.name == "forest trail"); var at = r.start + 22 + 44 * spot - 7; spot = (spot + 1) % 8; var way = Island.Along(at); Game.I.player.Place(Island.P[at] + Vector3.up * .5f, Quaternion.LookRotation(way), 0); }
            if (k != null && k.commaKey.wasPressedThisFrame && Game.I && Game.I.player) { Testing = true; Police.Dummy(); } if (k != null && k.nKey.wasPressedThisFrame && !Title.Open) { Testing = true; Sky.Turn(Sky.Kind.Clear, true); Sky.Hour = Sky.Hour is > 6 and < 19 ? 22 : 11; }
            if (k != null && k.periodKey.wasPressedThisFrame && Game.I && Game.I.player) { Testing = true; Police.Test(); }
            if (k != null && k.rightBracketKey.wasPressedThisFrame && Game.I && Game.I.player) { Count(); Testing = true; Game.I.player.Place(new Vector3(146, 14.6f, -798), Quaternion.Euler(0, k.shiftKey.isPressed ? -90 : 0, 0), 0); }
#endif
            if (since < 1) return; var f = all / n; var g = gpu / n / 1000f; var c = cpu / n / 1000f; change -= since; since = 0;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset rp && change <= 0 && !Menu.Open && !sweeping)
            {
                // only when drawing is what holds the frame up; a smaller picture does nothing for a busy processor. Judged by the processor's time: Macs report nonsense for the graphics card's
                var was = Cut; if (f > Aim * 1.12f && c < Aim * .85f && Cut > Least) Cut = Mathf.Max(Least, Cut - .07f); else if (Cut < 1 && f < Aim * .85f) Cut = Mathf.Min(1, Cut + .05f);
                if (was != Cut) { rp.renderScale = Options.Scale * Cut; rp.upscalingFilter = Options.Filter(rp.renderScale); change = Cut > was ? 5 : 2; }
            }
#if UNITY_EDITOR
            if ((noted += 1) >= 5) { noted = 0; log.Clear(); log.AppendFormat("{0:0} s  {1:0} fps  worst {2:0} ms  cpu {3:0.0} ms  gpu {4:0.0} ms  draws {5}  passes {6}  tris {7:0.00} M  shadow casters {8}  picture x{9:0.00}  at {10}\n", Time.unscaledTime, 1 / f, worst * 1000, c * 1000, g * 1000, draws.LastValue, passes.LastValue, tris.LastValue / 1e6f, shadow.LastValue, Options.Scale * Cut, Game.I && Game.I.player ? Game.I.player.transform.position.ToString("0") : "-"); try { File.AppendAllText("Logs/perf.txt", log.ToString()); } catch { } worst = 0; }
#endif
            all = gpu = cpu = 0; n = 0;
        }
    }
}
