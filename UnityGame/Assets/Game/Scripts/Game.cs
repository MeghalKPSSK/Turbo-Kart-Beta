using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
namespace PMW
{
    /// Starts the game in whatever scene is open, so there is nothing to set up in the editor: press Play.
    public class Game : MonoBehaviour
    {
        public static Game I; public City city; public Vehicle player; public Camera cam; public Light sun; public bool night; Hud hud; ReflectionProbe probe; float look, shake, fov = 62; Vector3 eye; float probeAt; bool pilot; int goalI, goalJ;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { foreach (var c in FindObjectsByType<Camera>()) Destroy(c.gameObject); foreach (var l in FindObjectsByType<Light>()) Destroy(l.gameObject); new GameObject("Project Most Wanted").AddComponent<Game>(); }

        void Awake()
        {
            I = this; Intro.Play(); Title.Show(); Application.runInBackground = true; Application.targetFrameRate = 60; Time.fixedDeltaTime = .01f; Time.maximumDeltaTime = .06f; Physics.gravity = Vector3.down * 13; Physics.IgnoreLayerCollision(8, 2); Look(); Options.Apply();
            city = new GameObject("City").AddComponent<City>(); city.Generate(night); var at = Spawn(4, 2, out var turn); Drive("car_apex_gp", at, turn); new GameObject("Traffic").AddComponent<Traffic>();
            new GameObject("Stunts").AddComponent<Stunts>(); var air = cam.gameObject.AddComponent<Air>(); air.cam = cam; air.sun = sun; Fx.Motes(cam.transform); hud = new GameObject("HUD").AddComponent<Hud>(); eye = at - turn * Vector3.forward * 7 + Vector3.up * 2.5f; Debug.Log($"[pmw] ready in {Time.realtimeSinceStartup:0.0}s");
        }
        /// Puts the player in this car. Until the garage is built, C steps through the cars and B through the bikes.
        public void Drive(string id, Vector3 at, Quaternion turn, float speed = 0) { if (player) Destroy(player.gameObject); player = Vehicle.Create(Spec.All[id], at, turn, Spec.All[id].paint, 0); player.Hit += (c, v) => { shake = Mathf.Max(shake, Mathf.Clamp01(v / 22)); Stunts.Crash(v); if (v > 9) Freeze(Mathf.Min(.09f, v * .004f)); }; if (speed > 0) player.Place(at, turn, speed); Menu.Dress(); }
        void Next(bool bike) { var ids = new System.Collections.Generic.List<string>(); foreach (var q in Spec.All.Values) if (q.bike == bike) ids.Add(q.id); var t = player.transform; Drive(ids[(ids.IndexOf(player.spec.id) + 1) % ids.Count], t.position + Vector3.up * .1f, t.rotation, Mathf.Max(0, player.speed)); hud.Say(player.spec.name); }
        /// A place on the road out of junction (i, j), heading north, in the right-hand lane.
        public Vector3 Spawn(int i, int j, out Quaternion turn) { var x = city.rx[i] + City.Lane * .5f + .2f; var z = city.rz[j] + city.WidthZ(j) / 2 + 14; turn = Quaternion.LookRotation(City.On(x, z + 2) - City.On(x, z)); return City.On(x, z, .12f); }

        void Look()
        {
            RenderSettings.skybox = new Material(Shader.Find("Skybox/Panoramic")); RenderSettings.skybox.SetTexture("_MainTex", Art.Tex(night ? "sky_night" : "sky_day")); RenderSettings.skybox.SetFloat("_Exposure", night ? 1.1f : 1.08f); RenderSettings.skybox.SetFloat("_Rotation", night ? 200 : 265.6f);
            sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = night ? Quaternion.Euler(27, 38, 0) : Quaternion.LookRotation(-new Vector3(-.574f * .669f, .743f, -.819f * .669f)); /* where the sun is in the photograph */ sun.color = night ? new Color(.45f, .56f, .85f) : new Color(1, .965f, .9f); sun.intensity = night ? .5f : 2.7f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .92f; RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = night ? new Color(.07f, .09f, .16f) : new Color(.78f, .88f, 1.06f); RenderSettings.ambientEquatorColor = night ? new Color(.07f, .07f, .1f) : new Color(.78f, .8f, .82f); RenderSettings.ambientGroundColor = night ? new Color(.03f, .03f, .04f) : new Color(.48f, .46f, .43f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = night ? new Color(.05f, .06f, .1f) : new Color(.62f, .67f, .77f); RenderSettings.fogDensity = night ? .0021f : .00021f; RenderSettings.reflectionIntensity = 1;
            cam = new GameObject("Camera").AddComponent<Camera>(); cam.gameObject.tag = "MainCamera"; cam.gameObject.AddComponent<AudioListener>(); cam.nearClipPlane = .15f; cam.farClipPlane = 9000; cam.allowHDR = true; var far = new float[32]; far[6] = 190; cam.layerCullDistances = far; var u = cam.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; u.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; u.renderShadows = true;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset rp) { rp.shadowDistance = 150; rp.msaaSampleCount = 2; rp.shadowCascadeCount = 3; rp.supportsCameraDepthTexture = true; } QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; Texture.SetGlobalAnisotropicFilteringLimits(8, 16);
            var v = new GameObject("Post").AddComponent<Volume>(); v.isGlobal = true; v.priority = 10; var p = v.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var t = p.Add<Tonemapping>(true); t.mode.value = TonemappingMode.ACES; var b = p.Add<Bloom>(true); b.threshold.value = 1.05f; b.intensity.value = .55f; b.scatter.value = .68f; var c = p.Add<ColorAdjustments>(true); c.postExposure.value = night ? .5f : .24f; c.contrast.value = 12; c.saturation.value = night ? -9 : 7; c.colorFilter.value = night ? new Color(.94f, .98f, 1) : Color.white;
            var g = p.Add<Vignette>(true); g.intensity.value = .2f; g.smoothness.value = .5f; blur = p.Add<MotionBlur>(true); blur.quality.value = MotionBlurQuality.Medium; blur.intensity.value = .2f; blur.clamp.value = .04f; bend = p.Add<ChromaticAberration>(true); bend.intensity.value = 0; if (night) { var s = p.Add<SplitToning>(true); s.shadows.value = new Color(.42f, .47f, .53f); s.highlights.value = new Color(.6f, .53f, .42f); s.balance.value = 10; }
            probe = new GameObject("Reflections").AddComponent<ReflectionProbe>(); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting; probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; probe.resolution = 128; probe.size = Vector3.one * 3000; probe.farClipPlane = 420; probe.shadowDistance = 0; probe.cullingMask = ~(1 << 8 | 1 << 6 | 1 << 9); probe.hdr = true; probe.intensity = 1;
        }
        bool menuShut; float garageAt; MotionBlur blur; ChromaticAberration bend;

        void Update()
        {
            if (thaw > 0 && Time.unscaledTime > thaw && !Menu.Open) { thaw = 0; Time.timeScale = 1; }
            if (Menu.Open) { hud.gameObject.SetActive(Menu.Choosing); return; } if (menuShut) { menuShut = false; return; } var esc = Keyboard.current; if (!Intro.Playing && !Title.Open && esc != null && (esc.escapeKey.wasPressedThisFrame || esc.mKey.wasPressedThisFrame)) { Menu.Show(esc.mKey.wasPressedThisFrame ? 0 : 0); menuShut = true; return; }
            var k = Keyboard.current; var g = Gamepad.current; var p = player; float a = 0, b = 0, s = 0; bool hand = false, nos = false;
            if (k != null) { if (k.wKey.isPressed || k.upArrowKey.isPressed) a = 1; if (k.sKey.isPressed || k.downArrowKey.isPressed) b = 1; s = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0); hand = k.spaceKey.isPressed; nos = k.leftShiftKey.isPressed || k.nKey.isPressed; if (k.rKey.wasPressedThisFrame) Recover(); if (k.cKey.wasPressedThisFrame && !Title.Open) { Next(false); p = player; } if (k.bKey.wasPressedThisFrame && !Title.Open) { Next(true); p = player; } if (k.pKey.wasPressedThisFrame || k.f9Key.wasPressedThisFrame) { pilot = !pilot; Nearest(p.transform.position, out goalI, out goalJ); hud.Say(!pilot ? "You drive" : World.Waypoint != null ? "Self-drive" : "Self-drive round town"); } }
            if (g != null) { a = Mathf.Max(a, g.rightTrigger.ReadValue()); b = Mathf.Max(b, g.leftTrigger.ReadValue()); if (Mathf.Abs(g.leftStick.x.ReadValue()) > .08f) s = g.leftStick.x.ReadValue(); hand |= g.buttonSouth.isPressed || g.buttonEast.isPressed; nos |= g.rightShoulder.isPressed; }
#if UNITY_EDITOR
            // Trying things out: 7 a ramp, 8 a tree, 9 a lamp post, 0 the highway.
            if (k != null) { var here = p.transform.position; if (k.digit7Key.wasPressedThisFrame) { var (at, way) = Island.I.Launch[tried++ % Island.I.Launch.Count]; RunUp(at - way * 60, way, 40); } if (k.digit8Key.wasPressedThisFrame && Island.I.Victim(here, out var tree, out var line)) RunUp(tree - line * 28, line, 36); if (k.digit9Key.wasPressedThisFrame && Breakables.Nearest(here, out var post, out var arm)) { var way = Quaternion.Euler(0, 0, 0) * (new Vector3(arm.z, 0, -arm.x) * .955f - arm * .296f); RunUp(post - way * 22, way, 26); } }
#endif
            if (p.transform.position.y < Mathf.Max(-1.2f, City.Height(p.transform.position.x, p.transform.position.z) - 5)) Recover();
            hud.gameObject.SetActive(!Intro.Playing && !Title.Open); if (Intro.Playing || Title.Open) { p.throttle = p.brake = p.steerInput = 0; p.hold = true; return; } p.hold = false;
            if (pilot) Drive(ref a, ref b, ref s); p.throttle = a; p.brake = b; p.steerInput = s; p.handbrake = hand; p.boost = nos;
        }
        public void Nearest(Vector3 at, out int i, out int j) { i = j = 0; for (var n = 0; n < city.NX; n++) if (Mathf.Abs(city.rx[n] - at.x) < Mathf.Abs(city.rx[i] - at.x)) i = n; for (var n = 0; n < city.NZ; n++) if (Mathf.Abs(city.rz[n] - at.z) < Mathf.Abs(city.rz[j] - at.z)) j = n; }
        public void Shake(float s) => shake = Mathf.Max(shake, s);
        float thaw; /// A blink of slow motion on a hard hit, so it lands.
        public void Freeze(float s) { if (Menu.Open || thaw > Time.unscaledTime) return; thaw = Time.unscaledTime + s; Time.timeScale = .12f; }
        /// Drops the car somewhere already rolling.
        public void RunUp(Vector3 at, Vector3 way, float v) { way.y = 0; at.y = City.Height(at.x, at.z) + .5f; player.Place(at, Quaternion.LookRotation(way), v); eye = at - way.normalized * 6 + Vector3.up * 2; look = player.transform.eulerAngles.y; }
        /// Fast travel: onto the road nearest a place.
        public void Jump(Vector3 to) { var t = player.transform; foreach (var (at, way) in Island.I.Launch) if ((at - to).sqrMagnitude < 900) { RunUp(at - way * 105 , way, 22); World.Go(null); return; } if (Island.Out(to.x, to.z) > 14) { var n = Island.Nearest(to); var r = Island.Roads[Island.Owner(n)]; n = Mathf.Clamp(n - 8, r.start, r.start + r.count - 1); player.Place(Island.P[n] + Vector3.up * .4f, Quaternion.LookRotation(Island.Along(n))); } else player.Place(City.On(to.x, to.z, .3f), t.rotation); Recover(); eye = player.transform.position - player.transform.forward * 6 + Vector3.up * 2; look = player.transform.eulerAngles.y; if (World.Waypoint != null) World.Go(World.Waypoint, World.WaypointName); }
        void Recover() { var t = player.transform; var here = t.position; if (Island.Out(here.x, here.z) > 14) { var n = Island.Nearest(here); var way = Island.Along(n); if (Vector3.Dot(way, t.forward) < 0) way = -way; var road = Island.Roads[Island.Owner(n)]; player.Place(Island.P[n] + new Vector3(way.z, 0, -way.x).normalized * (road.width * .22f) + Vector3.up * .35f, Quaternion.LookRotation(way)); return; } here.x = Mathf.Clamp(here.x, city.Bounds.xMin, city.Bounds.xMax); here.z = Mathf.Clamp(here.z, city.Bounds.yMin, city.Bounds.yMax); Nearest(here, out var i, out var j); Vector3 at; Quaternion turn; if (Mathf.Abs(city.rx[i] - here.x) < Mathf.Abs(city.rz[j] - here.z)) { var up = t.forward.z >= 0 ? 1 : -1; at = City.On(city.rx[i] + up * 2.2f, here.z, .15f); turn = Quaternion.LookRotation(new Vector3(0, 0, up)); } else { var up = t.forward.x >= 0 ? 1 : -1; at = City.On(here.x, city.rz[j] - up * 2.2f, .15f); turn = Quaternion.LookRotation(new Vector3(up, 0, 0)); } player.Place(at, turn); }
        /// F9: the car drives itself round the block, for looking at the city and for testing.
        void Drive(ref float a, ref float b, ref float s)
        {
            var t = player.transform; if (World.Waypoint != null && World.Way.Count > 1) { Follow(t, ref a, ref b, ref s); return; } if (Island.Out(t.position.x, t.position.z) > 20) { pilot = false; return; } var goal = city.Node(goalI, goalJ); var to = goal - t.position; to.y = 0; if (to.magnitude < 26) { var f = t.forward; int di = Mathf.Abs(f.x) > Mathf.Abs(f.z) ? (int)Mathf.Sign(f.x) : 0, dj = di == 0 ? (int)Mathf.Sign(f.z) : 0; bool Ok(int i, int j) => i >= 0 && j >= 0 && i < city.NX && j < city.NZ; if (Random.value < .5f && Ok(goalI + di, goalJ + dj)) { goalI += di; goalJ += dj; } else if (Ok(goalI + dj, goalJ - di)) { goalI += dj; goalJ -= di; } else if (Ok(goalI - dj, goalJ + di)) { goalI -= dj; goalJ += di; } else { goalI -= di; goalJ -= dj; } }
            var l = t.InverseTransformPoint(goal); var ang = Mathf.Atan2(l.x, l.z); s = Mathf.Clamp(ang * 2.4f, -1, 1); var v = Mathf.Abs(ang) > .3f ? 11 : Mathf.Clamp(to.magnitude * .28f, 13, 40); a = player.speed < v ? 1 : 0; b = player.speed > v + 3 ? .8f : 0;
        }
        /// Self-drive along the way on the map, slowing for bends and for whoever is in front.
        void Follow(Transform t, ref float a, ref float b, ref float s)
        {
            var way = World.Way; var speed = Mathf.Abs(player.speed); Vector3 Ahead(float d) { var i = Mathf.Min(World.Done, way.Count - 2); var p = World.Beside(t.position, way[i], way[i + 1]); for (i++; i < way.Count; i++) { var l = Vector3.Distance(p, way[i]); if (l >= d) return Vector3.Lerp(p, way[i], d / l); d -= l; p = way[i]; } return way[^1]; }
            Vector3 near = Ahead(7 + speed * .45f), far = Ahead(18 + speed * 1.5f), side = near - t.position; side.y = 0; near += new Vector3(side.z, 0, -side.x).normalized * 2.6f; var l = t.InverseTransformPoint(near); var turn = Mathf.Atan2(l.x, l.z); s = Mathf.Clamp(turn * 2.2f, -1, 1); var f = t.InverseTransformPoint(far); var bend = Mathf.Abs(Mathf.Atan2(f.x, f.z)); var v = Mathf.Lerp(46, 9, Mathf.Clamp01(bend / .75f)); if (World.Remaining < 60) v = Mathf.Min(v, 10);
            if (Island.Out(t.position.x, t.position.z) < 15)      // the lights are for us as well
            {
                var d = t.forward; var north = Mathf.Abs(d.z) > Mathf.Abs(d.x); Nearest(t.position, out var i, out var j); for (var n = 0; n < 2; n++) { var gap = north ? (city.rz[j] - t.position.z) * Mathf.Sign(d.z) - city.WidthZ(j) / 2 : (city.rx[i] - t.position.x) * Mathf.Sign(d.x) - city.WidthX(i) / 2; if (gap < 2) { if (north) j = Mathf.Clamp(j + (int)Mathf.Sign(d.z), 0, city.NZ - 1); else i = Mathf.Clamp(i + (int)Mathf.Sign(d.x), 0, city.NX - 1); continue; } if (!Traffic.Go(i, j, north) && gap < 60) { v = Mathf.Min(v, Mathf.Sqrt(2 * 5 * Mathf.Max(0, gap - 6))); if (gap < 12) stuckAt = Time.time; } else if (gap < 45) v = Mathf.Min(v, 14); break; }
            }
            if (speed > 1.5f || player.hold) stuckAt = Time.time; else if (Time.time - stuckAt > 6) { stuckAt = Time.time; var q = Ahead(28); var w = Ahead(34) - q; if (w.sqrMagnitude > 1) RunUp(q + new Vector3(w.z, 0, -w.x).normalized * 2.6f, w, 6); return; }
            if (Physics.SphereCast(t.position + Vector3.up * .7f + t.forward * 3, .9f, t.forward, out var hit, 8 + speed * 1.1f, 1 << 9)) v = Mathf.Min(v, Mathf.Max(0, hit.distance * .8f - 3)); a = speed < v ? 1 : 0; b = speed > v + 3 ? .9f : 0;
        }
        float stuckAt; int frames, tried; float tellAt; /// In the editor, the log says how it runs: speed, and whether traffic is stuck.
        void Tell() { frames++; if (tellAt == 0) tellAt = Time.unscaledTime + 10; if (Time.unscaledTime < tellAt) return; var stuck = 0; var about = 0; foreach (var c in Traffic.I.cars) if (c.gameObject.activeSelf) { about++; if (c.Stale) stuck++; } var more = "";
#if UNITY_EDITOR
            more = $", draws {UnityEditor.UnityStats.drawCalls} tris {UnityEditor.UnityStats.triangles / 1000}k shadow {UnityEditor.UnityStats.shadowCasters}";
#endif
            Debug.Log($"[pmw] {frames / 10f:0} fps, {about} cars about, {stuck} stuck, overtakes {TrafficCar.Passes} out of town {TrafficCar.Left} into town {TrafficCar.Entered} on to another road {TrafficCar.Turned}{more}"); frames = 0; tellAt = Time.unscaledTime + 10; }
        void LateUpdate()
        {
            if (Application.isEditor) Tell();
            if (!player) return; var dt = Time.deltaTime; var t = player.transform; cam.cullingMask = Menu.Garage ? ~(1 << 6) : ~0; if (Menu.Garage) { Menu.Look(cam.transform, t, player.spec.bike); cam.fieldOfView = 46; eye = cam.transform.position; look = t.eulerAngles.y; blur.intensity.value = 0; if (Time.unscaledTime > garageAt) { garageAt = Time.unscaledTime + .3f; probe.transform.position = t.position + Vector3.up * 1.4f; probe.RenderProbe(); } return; } if (Menu.Open) return; if (Title.Open) { Title.Camera(cam.transform, t); cam.fieldOfView = 46; eye = cam.transform.position; look = t.eulerAngles.y; probe.transform.position = t.position + Vector3.up * 1.4f; if (Time.time > probeAt) { probeAt = Time.time + .5f; probe.RenderProbe(); } return; } var v = player.rb.linearVelocity; var fast = Mathf.Clamp01(v.magnitude / 75); var dir = v.magnitude > 5 && player.speed > 0 ? Vector3.Slerp(t.forward, v.normalized, .55f) : t.forward; var want = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; look = Mathf.LerpAngle(look, want, 1 - Mathf.Exp(-(4.5f + fast * 4) * dt)); var q = Quaternion.Euler(0, look, 0);
            var pivot = t.position + Vector3.up * 1.15f; var back = (player.spec.bike ? 4.2f : 5.1f) * Options.Back + fast * .7f + (player.nitroOn ? .55f : 0); var at = pivot - q * Vector3.forward * back + Vector3.up * (.95f + fast * .1f); if (Physics.SphereCast(pivot, .3f, (at - pivot).normalized, out var h, (at - pivot).magnitude, ~(1 << 8 | 1 << 2 | 1 << 9))) at = pivot + (at - pivot).normalized * h.distance;
            eye = Vector3.Lerp(eye, at, 1 - Mathf.Exp(-22 * dt)); if ((eye - at).magnitude > 6) eye = at; shake = Mathf.MoveTowards(shake, 0, dt * 2.2f); var j = (shake * .22f + fast * fast * .014f + (player.nitroOn ? .02f : 0)) * new Vector3(Mathf.PerlinNoise(Time.time * 23, 0) - .5f, Mathf.PerlinNoise(0, Time.time * 27) - .5f, 0); cam.transform.position = eye + q * j; cam.transform.rotation = Quaternion.LookRotation(pivot + q * Vector3.forward * 5 + Vector3.up * .12f - eye) * Quaternion.Euler(0, 0, -player.steerAngle * fast * 9);
            fov = Mathf.Lerp(fov, 60 + fast * 17 + (player.nitroOn ? 9 : 0), dt * 4); cam.fieldOfView = fov; blur.intensity.value = .1f + fast * .45f; bend.intensity.value = Mathf.Lerp(bend.intensity.value, player.nitroOn ? .4f : fast * .06f, dt * 5);
            probe.transform.position = t.position + Vector3.up * 1.4f; if (Time.time > probeAt) { probeAt = Time.time + .4f; probe.RenderProbe(); }
        }
    }
}
