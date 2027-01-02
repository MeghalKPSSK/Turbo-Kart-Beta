using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
namespace PMW
{
    /// Starts the game in whatever scene is open, so there is nothing to set up in the editor: press Play.
    public class Game : MonoBehaviour
    {
        public static Game I; public City city; public Vehicle player; public Camera cam; public Light sun; public bool night; public Hud hud; ReflectionProbe probe; float look, shake, fov = 62; Vector3 eye; float probeAt; bool pilot;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { foreach (var c in FindObjectsByType<Camera>()) Destroy(c.gameObject); foreach (var l in FindObjectsByType<Light>()) Destroy(l.gameObject); new GameObject("Project Most Wanted").AddComponent<Game>(); }

        /// The world goes up in small pieces behind the studio intros, so the pictures run smoothly and always run to the end.
        bool ready; public static bool Ready => I && I.ready; Text loadText; RectTransform loadBar; GameObject loadView; float loadAt; const int LoadSteps = 175; readonly System.Diagnostics.Stopwatch bootClock = new();
        void Awake() { StartCoroutine(Boot_()); }
        void BootFailed(System.Exception e) { Debug.LogError("[pmw] BOOT FAILED: " + e); var c = new GameObject("BootError").AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 1100; var t = new GameObject("Msg").AddComponent<Text>(); t.transform.SetParent(c.transform, false); t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.fontSize = 22; t.color = Color.red; t.text = "BOOT ERROR: " + e.Message; t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one; t.rectTransform.offsetMin = new(40, 40); t.rectTransform.offsetMax = new(-40, -40); }
        /// Runs the building steps, a few milliseconds of them a frame while an intro is on and most of the frame once it is over.
        System.Collections.IEnumerator Boot_()
        {
            try { Prepare(); } catch (System.Exception e) { BootFailed(e); yield break; }
            while (Intro.Playing && !Intro.Rolling) yield return null;
            var began = Time.realtimeSinceStartup; var steps = new System.Collections.Generic.Stack<System.Collections.IEnumerator>(); steps.Push(Steps()); var done = 0; var worst = 0f; bootClock.Restart();
            while (steps.Count > 0)
            {
                var from = bootClock.Elapsed.TotalMilliseconds; bool more; try { more = steps.Peek().MoveNext(); } catch (System.Exception e) { BootFailed(e); yield break; }
                var took = (float)(bootClock.Elapsed.TotalMilliseconds - from); worst = Mathf.Max(worst, took); if (took > 40) Debug.Log($"[pmw] boot step {done} took {took:0} ms"); done++;
                if (!more) steps.Pop(); else if (steps.Peek().Current is System.Collections.IEnumerator inner) { steps.Push(inner); continue; }
                if (bootClock.Elapsed.TotalMilliseconds < (Intro.Playing ? 6 : 28)) continue; Progress(done / (float)LoadSteps); yield return null; bootClock.Restart();
            }
            ready = true; if (loadView) Destroy(loadView); Debug.Log($"[pmw] ready in {Time.realtimeSinceStartup:0.0}s, world {Time.realtimeSinceStartup - began:0.0}s in {done} steps, longest {worst:0} ms, intro {(Intro.Playing ? "still on" : "over")}");
        }
        /// Shown only when the intros are over and the world is not up yet.
        void Progress(float k)
        {
            if (Intro.Playing) return; if (!loadView)
            {
                loadView = new GameObject("Loading"); Ui.Canvas(loadView, 900); var back = Ui.Fill(loadView.transform, "Black").gameObject.AddComponent<Image>(); back.color = Color.black; var art = Resources.Load<Texture2D>("Title/logo"); if (art) { var l = Ui.Box(loadView.transform, "Logo", new(.5f, .5f), new(0, 60), new(620, 620f * art.height / art.width)).gameObject.AddComponent<RawImage>(); l.texture = art; }
                var rail = Ui.Box(loadView.transform, "Rail", new(.5f, 0), new(0, 120), new(620, 8)); rail.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, .15f); loadBar = Ui.Box(rail, "Bar", new(0, .5f), Vector2.zero, new(0, 8)); loadBar.pivot = new(0, .5f); loadBar.gameObject.AddComponent<Image>().color = Ui.Acid; loadText = Ui.Say(loadView.transform, "LOADING", Ui.Anton, 30, Ui.Paper, new(.5f, 0), new(0, 160));
            }
            loadBar.sizeDelta = new(620 * Mathf.Clamp01(k), 8);
        }
        void Prepare() { I = this; Time.timeScale = 1; AudioListener.pause = false; Look(); Intro.Play(); Application.runInBackground = true; Application.targetFrameRate = 120; Perf.Begin(gameObject); Time.fixedDeltaTime = .01f; Time.maximumDeltaTime = .06f; Physics.gravity = Vector3.down * 13; Physics.IgnoreLayerCollision(8, 2); }
        System.Collections.IEnumerator Steps()
        {
            Options.Apply(); yield return null;
            city = new GameObject("City").AddComponent<City>(); yield return city.Generate(night); var at = Spawn(4, 2, out var turn); if (LoadLastPosition(out var savedAt, out var savedTurn)) { at = savedAt; turn = savedTurn; } Title.Show(); yield return null; Drive(Career.Ride(Garage.SelectedRide), at, turn); eye = at - turn * Vector3.forward * 7 + Vector3.up * 2.5f; yield return null; var traffic = new GameObject("Traffic").AddComponent<Traffic>(); if (Title.Open) traffic.gameObject.SetActive(false); yield return null;
            new GameObject("Sound").AddComponent<Sound>(); Music.Begin(); yield return null; Crowd.Begin(); yield return null; Mirror.Make(); new GameObject("Stunts").AddComponent<Stunts>(); var air = cam.gameObject.AddComponent<Air>(); air.cam = cam; air.sun = sun; cam.gameObject.AddComponent<Haze>(); Fx.Motes(cam.transform); yield return null; hud = new GameObject("HUD").AddComponent<Hud>(); yield return null; new GameObject("Spots").AddComponent<Spots>(); yield return null; new GameObject("Sky").AddComponent<Sky>(); yield return null; new GameObject("Police").AddComponent<Police>(); yield return null;
            BuildSaveIndicator();
        }
        void BuildSaveIndicator()
        {
            Ui.Canvas(gameObject, 430);
            saveIndicator = Ui.Box(transform, "SaveIndicator", new(1, 0), new(-42, 70), new(230, 74));
            Ui.Pic(saveIndicator, "tape", new(.5f, .5f), Vector2.zero, new(230, 74), null, 14, -1);
            saveSpinner = Ui.Pic(saveIndicator, "bar", new(.5f, .5f), new(-72, 0), new(38, 38), Ui.Acid).rectTransform;
            saveText = Ui.Say(saveIndicator, "SAVING", Ui.Anton, 26, Ui.Ink, new(.5f, .5f), new(28, 0));
            saveIndicator.gameObject.SetActive(false);
        }
        public void ShowSaving()
        {
            if (!saveIndicator) return;
            saveIndicator.gameObject.SetActive(true);
            saveIndicatorAt = Time.unscaledTime + 1.1f;
            saveText.text = "SAVING";
        }
        const string PositionX = "nlr.position.x";
        const string PositionY = "nlr.position.y";
        const string PositionZ = "nlr.position.z";
        const string Heading = "nlr.position.heading";
        float savedAt;

        static bool Float(string key, out float value)
        {
            var text = PlayerPrefs.GetString(key, "");
            return float.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out value);
        }

        bool LoadLastPosition(out Vector3 at, out Quaternion turn)
        {
            at = default;
            turn = Quaternion.identity;
            if (!Float(PositionX, out var x) || !Float(PositionY, out var y) || !Float(PositionZ, out var z) || !Float(Heading, out var heading)) return false;
            at = new Vector3(x, y, z);
            if (!float.IsFinite(at.x) || !float.IsFinite(at.y) || !float.IsFinite(at.z) || !float.IsFinite(heading)) return false;
            var outside = Mathf.Abs(at.x) > 10000 || Mathf.Abs(at.z) > 10000;
            if (outside) { at = FindNearbySafeSpot(at); heading = 0; }
            at.y = City.Height(at.x, at.z) + .35f;
            turn = Quaternion.Euler(0, heading, 0);
            return true;
        }

        Vector3 FindNearbySafeSpot(Vector3 preferred)
        {
            World.Place nearest = null;
            var distance = float.PositiveInfinity;
            foreach (var place in World.Places)
            {
                if (place.kind is not "garage" and not "safe") continue;
                var point = World.ToGame(new Vector2(place.x, place.y));
                var d = (new Vector2(point.x, point.z) - new Vector2(preferred.x, preferred.z)).sqrMagnitude;
                if (d >= distance) continue;
                distance = d;
                nearest = place;
            }
            if (nearest == null) { var spawn = Spawn(4, 2, out _); return spawn; }
            return Spots.On(World.ToGame(new Vector2(nearest.x, nearest.y)));
        }

        void SaveLastPosition()
        {
            if (!player || !player.rb) return;
            var at = player.transform.position;
            PlayerPrefs.SetString(PositionX, at.x.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.SetString(PositionY, at.y.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.SetString(PositionZ, at.z.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.SetString(Heading, player.transform.eulerAngles.y.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        void OnApplicationQuit() => SaveLastPosition();
        void OnApplicationPause(bool paused) { if (paused) SaveLastPosition(); }
        void OnDestroy() => SaveLastPosition();

        const float AutoSaveInterval = 300;
        float nextAutoSave = AutoSaveInterval;
        RectTransform saveIndicator;
        RectTransform saveSpinner;
        Text saveText;
        float saveIndicatorAt;
        void ResumeGameplay()
        {
            if (Traffic.I) Traffic.I.gameObject.SetActive(true);
            thaw = 0;
            AudioListener.pause = false;
            Time.timeScale = 1;
        }
        public void StartNewGame()
        {
            Police.Forget(); Spots.Drop(); Story.Forget(); SaveSystem.NewGame(); Career.Forget();
            var at = Spawn(4, 2, out var turn);
            Drive(Garage.SelectedRide, at, turn);
            eye = at - turn * Vector3.forward * 7 + Vector3.up * 2.5f;
            nextAutoSave = AutoSaveInterval;
            SaveSystem.AutoSave("NEW GAME");
            ResumeGameplay();
        }

        public bool ContinueFromAutoSave()
        {
            var save = SaveSystem.ReadAuto();
            if (save == null) return false;
            ApplyLoadedSave(save);
            nextAutoSave = AutoSaveInterval;
            ResumeGameplay();
            return true;
        }
        public void ResetAutoSaveTimer() => nextAutoSave = AutoSaveInterval;

        public bool LoadSaveSlot(int slot)
        {
            var save = SaveSystem.ReadSlot(slot);
            if (save == null) return false;
            ApplyLoadedSave(save);
            SaveSystem.AutoSave($"LOADED SAVE {slot}");
            nextAutoSave = AutoSaveInterval;
            ResumeGameplay();
            return true;
        }

        void ApplyLoadedSave(SaveData save)
        {
            Police.Forget(); Spots.Drop(); Story.Forget(); SaveSystem.Restore(save); Career.Forget();
            if (save.ride == null || !Spec.All.ContainsKey(save.ride)) save.ride = Garage.DefaultRide;
            var at = new Vector3(save.positionX, save.positionY, save.positionZ);
            if (!float.IsFinite(at.x) || !float.IsFinite(at.y) || !float.IsFinite(at.z))
                at = Spawn(4, 2, out _);
            at.y = City.Height(at.x, at.z) + .35f;
            var turn = Quaternion.Euler(0, save.heading, 0);
            Drive(Career.Ride(save.ride), at, turn);
            eye = at - turn * Vector3.forward * 7 + Vector3.up * 2.5f;
            World.Go(null);
        }
        /// Puts the player in this car. Until the garage is built, C steps through the cars and B through the bikes.
        /// A loaded game brings its own dents; what stood here before does not count.
        public static bool Loading; public void Note() { if (player) PlayerPrefs.SetString("nlr.s.dmg." + player.spec.id, player.Damage.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)); if (player) PlayerPrefs.SetString("nlr.s.scars." + player.spec.id, player.Scars()); }
        public void Drive(string id, Vector3 at, Quaternion turn, float speed = 0) { if (!Spec.All.ContainsKey(id)) id = Garage.DefaultRide; Garage.SelectRide(id); if (player) { if (!Loading) Note(); Destroy(player.gameObject); } Loading = false; player = Vehicle.Create(Spec.All[id], at, turn, Spec.All[id].paint, 0); player.Hit += (c, v) => { Spots.Bump(v); Police.Bump(c, v); shake = Mathf.Max(shake, Mathf.Clamp01(v / 22)); Sound.Hit(c.GetContact(0).point, v); Stunts.Crash(v); if (v > 9) Freeze(Mathf.Min(.09f, v * .004f)); }; if (speed > 0) player.Place(at, turn, speed); Garage.Fit(player); if (float.TryParse(PlayerPrefs.GetString("nlr.s.dmg." + id, ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var hurt) && hurt > .005f) { player.health = Mathf.Clamp01(1 - hurt); player.Scar(PlayerPrefs.GetString("nlr.s.scars." + id, "")); } }      // parked with a dent, found with a dent
        void Next(bool bike) { var ids = new System.Collections.Generic.List<string>(); foreach (var q in Spec.All.Values) if (q.bike == bike) ids.Add(q.id); var t = player.transform; Drive(ids[(ids.IndexOf(player.spec.id) + 1) % ids.Count], t.position + Vector3.up * .1f, t.rotation, Mathf.Max(0, player.speed)); hud.Say(player.spec.name); }
        /// A place on the road out of junction (i, j), heading north, in the right-hand lane.
        public Vector3 Spawn(int i, int j, out Quaternion turn) { var x = city.rx[i] + City.Lane * .5f + .2f; var z = city.rz[j] + city.WidthZ(j) / 2 + 14; turn = Quaternion.LookRotation(City.On(x, z + 2) - City.On(x, z)); return City.On(x, z, .12f); }

        void Look()
        {
            var skyShader = Shader.Find("Skybox/Panoramic"); if (skyShader) { RenderSettings.skybox = new Material(skyShader); RenderSettings.skybox.SetTexture("_MainTex", Art.Tex(night ? "sky_night" : "sky_day")); RenderSettings.skybox.SetFloat("_Exposure", night ? 1.1f : 1.08f); RenderSettings.skybox.SetFloat("_Rotation", night ? 200 : 265.6f); } else Debug.LogWarning("[pmw] Skybox/Panoramic shader missing in build, continuing without skybox");
            sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = night ? Quaternion.Euler(27, 38, 0) : Quaternion.LookRotation(-new Vector3(-.574f * .669f, .743f, -.819f * .669f)); /* where the sun is in the photograph */ sun.color = night ? new Color(.45f, .56f, .85f) : new Color(1, .965f, .9f); sun.intensity = night ? .5f : 2.7f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .92f; RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = night ? new Color(.07f, .09f, .16f) : new Color(.78f, .88f, 1.06f); RenderSettings.ambientEquatorColor = night ? new Color(.07f, .07f, .1f) : new Color(.78f, .8f, .82f); RenderSettings.ambientGroundColor = night ? new Color(.03f, .03f, .04f) : new Color(.48f, .46f, .43f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = night ? new Color(.05f, .06f, .1f) : new Color(.62f, .67f, .77f); RenderSettings.fogDensity = night ? .0021f : .00021f; RenderSettings.reflectionIntensity = 1;
            cam = new GameObject("Camera").AddComponent<Camera>(); cam.gameObject.tag = "MainCamera"; cam.gameObject.AddComponent<AudioListener>(); cam.nearClipPlane = .15f; cam.farClipPlane = 9000; cam.allowHDR = true; var far = new float[32]; far[6] = 190; far[City.Fine] = 260; cam.layerCullDistances = far; var u = cam.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; u.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; u.renderShadows = true;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset rp) { rp.shadowDistance = 150; rp.msaaSampleCount = 4; rp.shadowCascadeCount = 3; rp.supportsCameraDepthTexture = true; rp.maxAdditionalLightsCount = 8; if (rp.rendererDataList.Length > 0 && rp.rendererDataList[0] is UniversalRendererData ur) { Debug.Log($"[pmw] lights: {ur.renderingMode}"); if (ur.renderingMode != RenderingMode.ForwardPlus) ur.renderingMode = RenderingMode.ForwardPlus; } }
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; Texture.SetGlobalAnisotropicFilteringLimits(16, 16);   // grazing-angle surfaces (road, car flanks) stay detailed instead of smearing
            var v = new GameObject("Post").AddComponent<Volume>(); v.isGlobal = true; v.priority = 10; var p = v.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var t = p.Add<Tonemapping>(true); t.mode.value = TonemappingMode.ACES; var b = p.Add<Bloom>(true); b.threshold.value = 1.05f; b.intensity.value = .55f; b.scatter.value = .68f; b.downscale.Override(BloomDownscaleMode.Quarter); b.maxIterations.Override(5); b.highQualityFiltering.Override(false); var c = p.Add<ColorAdjustments>(true); c.postExposure.value = night ? .5f : .24f; c.contrast.value = 16; c.saturation.value = night ? -9 : 7; c.colorFilter.value = night ? new Color(.94f, .98f, 1) : Color.white;
            var g = p.Add<Vignette>(true); g.intensity.value = .2f; g.smoothness.value = .5f; blur = p.Add<MotionBlur>(true); blur.quality.value = MotionBlurQuality.Low; blur.intensity.value = .2f; blur.clamp.value = .04f; bend = p.Add<ChromaticAberration>(true); bend.intensity.value = 0; if (false) { var s = p.Add<SplitToning>(true); s.shadows.value = new Color(.42f, .47f, .53f); s.highlights.value = new Color(.6f, .53f, .42f); s.balance.value = 10; }
            probe = new GameObject("Reflections").AddComponent<ReflectionProbe>(); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting; probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; probe.resolution = 128; probe.size = Vector3.one * 3000; probe.farClipPlane = 420; probe.shadowDistance = 0; probe.cullingMask = ~(1 << 8 | 1 << 6 | 1 << 9); probe.hdr = true; probe.intensity = 1;
        }
        /// Bonnet, driver's seat and bumper: the camera rides on the car.
        public bool Inside => Options.Camera == 4; public bool Behind { get; private set; }
        Cabin cabin; bool seat, turned; float crowd; Vector2 glance; float glanceAt; Quaternion head = Quaternion.identity; Transform rider;
        void Glance(float dt)
        {
            var k = Keyboard.current; var m = Mouse.current; var pad = Gamepad.current; Behind = k != null && k.zKey.isPressed || pad != null && pad.rightStickButton.isPressed; if (m != null && m.rightButton.isPressed) { var d = m.delta.ReadValue(); glance += new Vector2(d.x, -d.y) * .14f; glanceAt = Time.time + .8f; }
            if (pad != null) { var s = new Vector2(pad.rightStick.x.ReadValue(), pad.rightStick.y.ReadValue()); if (s.magnitude > .15f) { glance = Vector2.Lerp(glance, new Vector2(s.x * 110, -s.y * 20), dt * 8); glanceAt = Time.time + .1f; } }
            if (Time.time > glanceAt) glance = Vector2.Lerp(glance, Vector2.zero, 1 - Mathf.Exp(-5 * dt)); glance.x = Mathf.Clamp(glance.x, -160, 160); glance.y = Mathf.Clamp(glance.y, -25, 30);
        }
        static void Head(Transform r, bool on) { r.gameObject.SetActive(true); foreach (Transform p in r) if (p.name is "Helmet" or "Visor" or "Neck") p.gameObject.SetActive(on); }
        bool Seat(Transform t, float speed, float dt)
        {
            var c = Options.Camera; var s = player.spec; if (rider) Head(rider, true); rider = s.bike ? player.visual.Find("Rider") : null; if (c < 3) return false; if (rider) { rider.gameObject.SetActive(true); Head(rider, c != 4 || Behind); if (c == 5 || c == 3) rider.gameObject.SetActive(c == 3 ? false : true); }
            if (Inside && (!cabin || cabin.transform.parent != t)) cabin = Cabin.Fit(player); if (cabin) cabin.gameObject.SetActive(Inside && !Behind); var on = s.bike ? player.visual : t; var fast = Mathf.Clamp01(speed / 75); shake = Mathf.MoveTowards(shake, 0, dt * 2.2f);
            var at = Behind ? new Vector3(0, s.bike ? 1.5f : s.roof + .12f, -s.length / 2 + .2f) : c == 4 ? Cabin.EyeOf(s) : c == 3 ? new Vector3(0, s.bike ? 1.18f : s.roof + .03f, s.bike ? .28f : .62f) : new Vector3(0, s.bike ? .8f : .55f, s.length / 2 + .12f);
            var aim = Quaternion.Euler(c == 3 ? 6 : c == 4 ? 9 : 1, 0, 0); if (!seat) { seat = true; head = on.rotation; }
            head = Quaternion.Slerp(head, on.rotation, 1 - Mathf.Exp(-26 * dt)); var j = (shake * .05f + fast * fast * .0028f + (player.offRoad ? fast * .012f : 0)) * new Vector3(Mathf.PerlinNoise(Time.time * 19, 0) - .5f, Mathf.PerlinNoise(0, Time.time * 24) - .5f, 0) * 2;
            if (c == 4 && cabin) at += cabin.Sway; cam.transform.SetPositionAndRotation(on.TransformPoint(at + j), head * aim * Quaternion.Euler(glance.y, glance.x + (Behind ? 180 : c == 4 ? player.steerAngle * Mathf.Rad2Deg * .45f : 0), 0)); cam.nearClipPlane = .05f; fov = Mathf.Lerp(fov, (c == 4 ? 62 : 68) + fast * (c == 4 ? 9 : 13) + (player.nitroOn ? 7 : 0), dt * 5); cam.fieldOfView = fov; blur.intensity.value = 0; bend.intensity.value = Mathf.Lerp(bend.intensity.value, player.nitroOn ? .35f : fast * .05f, dt * 5);
            probe.transform.position = t.position + Vector3.up * 1.4f; if (Time.time > probeAt) { probeAt = Time.time + .4f; probe.RenderProbe(); }
            return true;
        }
        public static readonly string[] Views = { "Close", "Normal", "Far", "Bonnet", "Driver's seat", "Bumper" };
        /// The speedbreaker: time thickens for a few seconds so that a gap can be threaded. It fills again by going fast.
        float slow, slowLeft = 1, slowSaid; Image slowBar; GameObject slowView; public static float Slow => I ? I.slow : 0;
        void Breaker()
        {
            if (thaw > 0) return; var k = Keyboard.current; var pad = Gamepad.current; var dt = Time.unscaledDeltaTime; var held = k != null && ControlBindings.IsPressed(k, ControlAction.SlowTime) || pad != null && pad.leftShoulder.isPressed; var can = !Spots.Holding && !Story.On && player.rb.linearVelocity.magnitude > 8 && slowLeft > (slow > 0 ? 0 : .12f); var on = held && can;
            if (held && !can && slow <= 0 && slowLeft <= .12f && Time.unscaledTime > slowSaid) { slowSaid = Time.unscaledTime + 4; hud.Say("Speedbreaker is filling up"); } if (on && slow <= 0) Sound.Play("nitro_on", .35f, .5f);
            slowLeft = Mathf.Clamp01(slowLeft + (on ? -dt / 5.5f : dt / (player.rb.linearVelocity.magnitude > 36 ? 13 : 32))); var was = slow; slow = Mathf.MoveTowards(slow, on ? 1 : 0, dt * 5); if (slow > 0 || was > 0) Time.timeScale = Mathf.Lerp(1, .36f, slow);
            if (!slowView) { slowView = new GameObject("Speedbreaker"); Ui.Canvas(slowView, 425); var rail = Ui.Box(slowView.transform, "Rail", new(.5f, 0), new(0, 46), new(260, 7)); rail.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .55f); var bar = Ui.Box(rail, "Bar", new(0, .5f), Vector2.zero, new(260, 7)); bar.pivot = new(0, .5f); slowBar = bar.gameObject.AddComponent<Image>(); } var show = hud.gameObject.activeSelf && slowLeft < .995f; if (slowView.activeSelf != show) slowView.SetActive(show); slowBar.rectTransform.sizeDelta = new(260 * slowLeft, 7); slowBar.color = Color.Lerp(Ui.Mint, Ui.Pink, slow);
        }
        bool menuShut; float garageAt; MotionBlur blur; ChromaticAberration bend;

        void Update()
        {
            if (!ready) return; if (thaw > 0 && Time.unscaledTime > thaw && !Menu.Open && !Title.Open && !Intro.Playing) { thaw = 0; Time.timeScale = 1; }
            if (Menu.Open || Title.Open) { slow = 0; if (slowView) slowView.SetActive(false); } if (Menu.Open) { hud.gameObject.SetActive(Menu.Choosing); return; }
            if (Intro.Playing || Title.Open) { hud.gameObject.SetActive(false); player.throttle = player.brake = player.steerInput = 0; player.hold = true; return; }
            if (menuShut) { menuShut = false; return; } Career.Begin(); Breaker();
            var esc = Keyboard.current; if (!Intro.Playing && !Title.Open && esc != null && (esc.escapeKey.wasPressedThisFrame || esc.mKey.wasPressedThisFrame)) { Menu.Show(esc.mKey.wasPressedThisFrame ? 0 : 2); menuShut = true; return; }
            var k = Keyboard.current; var g = Gamepad.current; var p = player; float a = 0, b = 0, s = 0; bool hand = false, nos = false;
            if (k != null) { if (ControlBindings.IsPressed(k, ControlAction.Accelerate) || k.upArrowKey.isPressed) a = 1; if (ControlBindings.IsPressed(k, ControlAction.Brake) || k.downArrowKey.isPressed) b = 1; s = (ControlBindings.IsPressed(k, ControlAction.SteerRight) || k.rightArrowKey.isPressed ? 1 : 0) - (ControlBindings.IsPressed(k, ControlAction.SteerLeft) || k.leftArrowKey.isPressed ? 1 : 0); hand = ControlBindings.IsPressed(k, ControlAction.Handbrake); nos = ControlBindings.IsPressed(k, ControlAction.Nitro) || k.nKey.isPressed; if (k[ControlBindings.Get(ControlAction.Recover)].wasPressedThisFrame) Recover(); if ((k.cKey.wasPressedThisFrame || k.bKey.wasPressedThisFrame) && !Title.Open) hud.Say("Swap rides at a safe house, garage or dealer"); if (k.pKey.wasPressedThisFrame || k.f9Key.wasPressedThisFrame) if (!Spots.Running || Perf.Testing) { pilot = !pilot; auto = new Pilot(World.Waypoint == null); hud.Say(pilot ? "Look, no hands" : "Got it"); } }
            if (!Title.Open && !Intro.Playing && (k != null && k[ControlBindings.Get(ControlAction.Camera)].wasPressedThisFrame || g != null && g.dpad.up.wasPressedThisFrame)) { Options.Camera = (Options.Camera + 1) % Views.Length; hud.Say(Views[Options.Camera]); Sound.Play("tick", .5f); }
            if (g != null) { a = Mathf.Max(a, g.rightTrigger.ReadValue()); b = Mathf.Max(b, g.leftTrigger.ReadValue()); if (Mathf.Abs(g.leftStick.x.ReadValue()) > .08f) s = g.leftStick.x.ReadValue(); hand |= g.buttonSouth.isPressed || g.buttonEast.isPressed; nos |= g.rightShoulder.isPressed; }
#if UNITY_EDITOR
            // Trying things out: 7 a ramp, 8 a tree, 9 a lamp post, 0 the highway.
            if (k != null) { var here = p.transform.position; if (k.digit4Key.wasPressedThisFrame) Police.Test(); if (k.digit6Key.wasPressedThisFrame) Spots.Open("garage"); if (k.digit5Key.wasPressedThisFrame) Spots.Try(); if (k.digit0Key.wasPressedThisFrame) { TrafficCar c = null; foreach (var q in Traffic.I.cars) if (q.gameObject.activeSelf && !q.loose && q.speed > 5 && (!c || (q.transform.position - here).sqrMagnitude < (c.transform.position - here).sqrMagnitude)) c = q; if (c) RunUp(c.transform.position - c.transform.forward * 12, c.transform.forward, c.speed + 9); } if (k.digit7Key.wasPressedThisFrame) { var (at, way) = Island.I.Launch[tried++ % Island.I.Launch.Count]; RunUp(at - way * 60, way, 40); } if (k.digit8Key.wasPressedThisFrame && Island.I.Victim(here, out var tree, out var line)) RunUp(tree - line * 28, line, 36); if (k.digit9Key.wasPressedThisFrame && Breakables.Nearest(here, out var post, out var arm)) { var way = Quaternion.Euler(0, 0, 0) * (new Vector3(arm.z, 0, -arm.x) * .955f - arm * .296f); RunUp(post - way * 22, way, 26); } }
#endif
            if (p.transform.position.y < Mathf.Max(-1.2f, City.Height(p.transform.position.x, p.transform.position.z) - 5)) Recover();
            hud.gameObject.SetActive(Perf.View < 0 && !Intro.Playing && !Title.Open && !Story.On && !Spots.Parade); if (Intro.Playing || Title.Open) { p.throttle = p.brake = p.steerInput = 0; p.hold = true; return; }
            if (Spots.Holding || Time.time < heldUntil) { p.throttle = p.brake = p.steerInput = 0; p.boost = false; p.hold = true; return; }
            p.hold = false; if (parking) { if (Mathf.Abs(s) + a + b > .2f || p.rb.linearVelocity.magnitude < .15f) parking = false; else { p.throttle = p.brake = p.steerInput = 0; p.boost = false; p.hold = true; return; } }
            if (pilot) Drive(ref a, ref b, ref s); p.throttle = a; p.brake = b; p.steerInput = s; p.handbrake = hand; p.boost = nos && Career.Nitro; if (nos && !Career.Nitro && Time.time > dryAt) { dryAt = Time.time + 6; hud.Say("No nitro yet. Take down Sana first"); }
        }
        public void Nearest(Vector3 at, out int i, out int j) { i = j = 0; for (var n = 0; n < city.NX; n++) if (Mathf.Abs(city.rx[n] - at.x) < Mathf.Abs(city.rx[i] - at.x)) i = n; for (var n = 0; n < city.NZ; n++) if (Mathf.Abs(city.rz[n] - at.z) < Mathf.Abs(city.rz[j] - at.z)) j = n; }
        public void Shake(float s) => shake = Mathf.Max(shake, s);
        float thaw; /// A blink of slow motion on a hard hit, so it lands.
        public void Freeze(float s) { if (Menu.Open || thaw > Time.unscaledTime) return; thaw = Time.unscaledTime + s; Time.timeScale = .12f; }
        /// Drops the car somewhere already rolling.
        public void RunUp(Vector3 at, Vector3 way, float v) { way.y = 0; at.y = City.Height(at.x, at.z) + .5f; player.Place(at, Quaternion.LookRotation(way), v); eye = at - way.normalized * 6 + Vector3.up * 2; look = player.transform.eulerAngles.y; }
        /// Fast travel: onto the road nearest a place.
        public bool Piloting => pilot; public void Jump(Vector3 to) { Spots.Drop("RUN DROPPED"); var t = player.transform; foreach (var (at, way) in Island.I.Launch) if ((at - to).sqrMagnitude < 900) { RunUp(at - way * 105, way, 22); World.Go(null); return; } if (Island.Out(to.x, to.z) > 14) { var n = Island.Nearest(to); var r = Island.Roads[Island.Owner(n)]; var spot = Island.P[n]; var flat = to - spot; flat.y = 0; var on = flat.magnitude < r.width / 2 + 1; if (!on) n = Mathf.Clamp(n - 8, r.start, r.start + r.count - 1); player.Place((on ? new Vector3(to.x, spot.y, to.z) : Island.P[n]) + Vector3.up * .4f, Quaternion.LookRotation(Island.Along(n))); } /* a marker on the road: right in its ring */ else player.Place(City.On(to.x, to.z, .3f), t.rotation); Recover(); eye = player.transform.position - player.transform.forward * 6 + Vector3.up * 2; look = player.transform.eulerAngles.y; if (World.Waypoint != null) World.Go(World.Waypoint, World.WaypointName); }
        void Recover() { var t = player.transform; var here = t.position; if (Island.Out(here.x, here.z) > 14) { var n = Island.Nearest(here); var way = Island.Along(n); if (Vector3.Dot(way, t.forward) < 0) way = -way; var road = Island.Roads[Island.Owner(n)]; player.Place(Island.P[n] + new Vector3(way.z, 0, -way.x).normalized * (road.width * .22f) + Vector3.up * .35f, Quaternion.LookRotation(way)); return; } here.x = Mathf.Clamp(here.x, city.Bounds.xMin, city.Bounds.xMax); here.z = Mathf.Clamp(here.z, city.Bounds.yMin, city.Bounds.yMax); Nearest(here, out var i, out var j); Vector3 at; Quaternion turn; if (Mathf.Abs(city.rx[i] - here.x) < Mathf.Abs(city.rz[j] - here.z)) { var up = t.forward.z >= 0 ? 1 : -1; at = City.On(city.rx[i] + up * 2.2f, here.z, .15f); turn = Quaternion.LookRotation(new Vector3(0, 0, up)); } else { var up = t.forward.x >= 0 ? 1 : -1; at = City.On(here.x, city.rz[j] - up * 2.2f, .15f); turn = Quaternion.LookRotation(new Vector3(up, 0, 0)); } player.Place(at, turn); }
        /// Ours alone: it is not in any list of controls. Touching the wheel or the pedals takes the car back.
        void Drive(ref float a, ref float b, ref float s)
        {
            if (Mathf.Abs(s) > .2f || a > .2f || b > .2f) { pilot = false; return; }
            if (World.Waypoint == null) { if (!auto.Roam) { pilot = false; return; } World.Place to = null; var n = 0; var me = World.ToMap(player.transform.position); foreach (var q in World.Places) { if (q.kind == "area" || q.kind == "ramp") continue; var d = (new Vector2(q.x, q.y) - me).magnitude * World.Metres; if (d > 500 && d < 5000 && Random.Range(0, ++n) == 0) to = q; } if (to == null) { pilot = false; return; } World.Go(new(to.x, to.y), to.name); }
            if (auto.Drive(player, ref a, ref b, ref s)) { pilot = false; parking = true; World.Go(null); hud.Say("You are here"); }
        }
        float heldUntil, dryAt; /// Everybody still and facing the right way before the lights.
        public void HandsOn() => pilot = false; public void Settle() { pilotWas = pilot; if (pilot) auto = new Pilot(false); eye = player.transform.position - player.transform.forward * 6 + Vector3.up * 2; look = player.transform.eulerAngles.y; } bool pilotWas; public void Hold(float s) => heldUntil = Time.time + s; Pilot auto; bool parking; public bool Parking => pilot && auto != null && !auto.Roam && !Spots.Running;
        int frames, tried; float tellAt; /// In the editor, the log says how it runs: speed, and whether traffic is stuck.
        void Tell()
        {
            frames++; if (tellAt == 0) tellAt = Time.unscaledTime + 10; if (Time.unscaledTime < tellAt) return; var stuck = 0; var about = 0; foreach (var c in Traffic.I.cars) if (c.gameObject.activeSelf) { about++; if (c.Stale) stuck++; }
            var more = "";
#if UNITY_EDITOR
            more = $", draws {UnityEditor.UnityStats.drawCalls} tris {UnityEditor.UnityStats.triangles / 1000}k shadow {UnityEditor.UnityStats.shadowCasters}";
#endif
            var heard = new float[1024]; AudioListener.GetOutputData(heard, 0); var loud = 1e-9f; foreach (var x in heard) loud += x * x / heard.Length; more += $", sound {10 * System.Math.Log10(loud):0} dB rpm {player.rpm:0.00} gear {player.gear}";
            Debug.Log($"[pmw] {frames / 10f:0} fps, {about} cars about, {stuck} stuck, overtakes {TrafficCar.Passes} out of town {TrafficCar.Left} into town {TrafficCar.Entered} on to another road {TrafficCar.Turned} dodged {TrafficCar.Dodged} moved over {TrafficCar.Yielded} drove on after a crash {TrafficCar.Rejoined}{more}"); frames = 0; tellAt = Time.unscaledTime + 10;
        }
        void LateUpdate()
        {
            if (!ready) return; if (saveIndicator && saveIndicator.gameObject.activeSelf)
            {
                if (saveSpinner) saveSpinner.Rotate(0, 0, 180 * Time.unscaledDeltaTime);
                if (Time.unscaledTime >= saveIndicatorAt) saveIndicator.gameObject.SetActive(false);
            }
            if (!Title.Open && !Intro.Playing)
            {
                if (!Perf.Testing) nextAutoSave -= Time.unscaledDeltaTime;
                if (nextAutoSave <= 0)
                {
                    nextAutoSave = AutoSaveInterval;
                    SaveSystem.AutoSave("5 MINUTES");
                }
            }
            if (player && Time.unscaledTime > savedAt)
            {
                savedAt = Time.unscaledTime + 2;
                SaveLastPosition();
            }
            if (Application.isEditor) Tell();
            if (!player) return; var dt = Time.deltaTime; var t = player.transform; cam.cullingMask = Menu.Shopping ? 1 << 8 | 1 << Room.Layer : ~(1 << Room.Layer); Room.Show(Menu.Shopping, t); probe.cullingMask = Menu.Shopping ? 1 << Room.Layer : ~(1 << 8 | 1 << 6 | 1 << 9 | 1 << City.Fine | 1 << Room.Layer); if (Menu.Shopping) { Menu.Look(cam.transform, t, player.spec.bike); cam.nearClipPlane = .1f; cam.fieldOfView = Menu.Zoom; eye = cam.transform.position; look = t.eulerAngles.y; if (cabin) cabin.gameObject.SetActive(false); if (rider) Head(rider, true); blur.intensity.value = 0; if (Time.unscaledTime > garageAt) { garageAt = Time.unscaledTime + .3f; probe.transform.position = t.position + Vector3.up * 1.4f; probe.RenderProbe(); } return; }
            if (Menu.Open) return; if (Title.Open) { Title.Camera(cam.transform, t); cam.fieldOfView = 46; eye = cam.transform.position; look = t.eulerAngles.y; probe.transform.position = t.position + Vector3.up * 1.4f; if (Time.unscaledTime > probeAt) { probeAt = Time.unscaledTime + .5f; probe.RenderProbe(); } return; }
            if (Perf.View >= 0 && !Story.On) { Perf.Look(cam); eye = t.position - t.forward * 6 + Vector3.up * 2; look = t.eulerAngles.y; return; }
            if (Spots.Parade) { Spots.Show_(cam); eye = t.position - t.forward * 6 + Vector3.up * 2; look = t.eulerAngles.y; blur.intensity.value = 0; if (cabin) cabin.gameObject.SetActive(false); if (rider) Head(rider, true); return; }
            if (Story.On) { Story.Camera(cam, t, player.spec.bike); eye = t.position - t.forward * 6 + Vector3.up * 2; look = t.eulerAngles.y; blur.intensity.value = 0; if (cabin) cabin.gameObject.SetActive(false); if (rider) Head(rider, true); if (Time.time > probeAt) { probeAt = Time.time + .4f; probe.transform.position = t.position + Vector3.up * 1.4f; probe.RenderProbe(); } return; }
            var v = player.rb.linearVelocity; Glance(dt); if (Seat(t, v.magnitude, dt)) return; if (cabin) cabin.gameObject.SetActive(false); if (seat) { seat = false; eye = t.position - t.forward * 5 + Vector3.up * 2; look = t.eulerAngles.y; }
            cam.nearClipPlane = .15f; var fast = Mathf.Clamp01(v.magnitude / 75); var dir = v.magnitude > 5 && player.speed > 0 ? Vector3.Slerp(t.forward, v.normalized, .55f) : t.forward; var want = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; look = Mathf.LerpAngle(look, want, 1 - Mathf.Exp(-(4.5f + fast * 4) * (1 - .93f * player.donut) * dt)); /* the camera stands still while the car goes round */ var q = Quaternion.Euler(0, look + glance.x + (Behind ? 180 : 0), 0);
            var pivot = t.position + Vector3.up * 1.15f; var back = (player.spec.bike ? 4.2f : 5.1f) * Options.Back + fast * .7f + (player.nitroOn ? .55f : 0); var usual = pivot - q * Vector3.forward * back; /* somebody on the bumper: look over their roof instead of through it */ crowd = Mathf.MoveTowards(crowd, Physics.CheckCapsule(usual + q * Vector3.forward * .8f, usual - q * Vector3.forward * .9f, .7f, 1 << 9, QueryTriggerInteraction.Ignore) ? 1 : 0, dt * 3); var ease = Mathf.SmoothStep(0, 1, crowd);
            var at = pivot - q * Vector3.forward * back * (1 - .26f * ease) + Vector3.up * (.95f + fast * .1f + .95f * ease); if (Physics.SphereCast(pivot, .3f, (at - pivot).normalized, out var h, (at - pivot).magnitude, ~(1 << 8 | 1 << 2 | 1 << 9))) at = pivot + (at - pivot).normalized * h.distance;
            eye = Vector3.Lerp(eye, at, 1 - Mathf.Exp(-22 * dt)); if ((eye - at).magnitude > 6) eye = at; shake = Mathf.MoveTowards(shake, 0, dt * 2.2f); var j = (shake * .22f + fast * fast * .014f + (player.nitroOn ? .02f : 0)) * new Vector3(Mathf.PerlinNoise(Time.time * 23, 0) - .5f, Mathf.PerlinNoise(0, Time.time * 27) - .5f, 0); if (Behind != turned) { turned = Behind; eye = at; }
            cam.transform.position = eye + q * j; cam.transform.rotation = Quaternion.LookRotation(pivot + q * Vector3.forward * 5 + Vector3.up * (.12f - 1.1f * Mathf.SmoothStep(0, 1, crowd)) - eye) * Quaternion.Euler(0, 0, -player.steerAngle * fast * 9);
            fov = Mathf.Lerp(fov, 60 + fast * 17 + (player.nitroOn ? 9 + 9 * Nitro.Kick : 0), dt * 4); cam.fieldOfView = fov; blur.intensity.value = .1f + fast * .45f; blur.active = fast > .12f; bend.intensity.value = Mathf.Lerp(bend.intensity.value, player.nitroOn ? .4f : fast * .06f, dt * 5);
            probe.transform.position = t.position + Vector3.up * 1.4f; if (Time.time > probeAt) { probeAt = Time.time + .4f; probe.RenderProbe(); }
        }
    }
}
