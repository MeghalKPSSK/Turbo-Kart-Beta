using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
namespace PMW
{
    /// The clock and the weather. A day takes 48 minutes; the weather makes up its own mind every few minutes, and the roads stay wet for a while after.
    public class Sky : MonoBehaviour
    {
        public static Sky I; public static float Hour = 9, Dark, Soak, Drops; public static string Weather => Names[(int)(I ? I.next : Kind.Clear)]; public static float Grip => 1 - .16f * Soak; public static bool Lamps => Dark > .35f || I && (I.now.fog > .003f || I.now.rain > .3f);
        public enum Kind { Clear, Cloudy, Rain, Storm, Fog } public static readonly string[] Names = { "CLEAR", "CLOUDY", "RAIN", "STORM", "FOG" };
        struct Mood { public float cloud, rain, fog, sun, haze; public static Mood Mix(Mood a, Mood b, float t) => new() { cloud = Mathf.Lerp(a.cloud, b.cloud, t), rain = Mathf.Lerp(a.rain, b.rain, t), fog = Mathf.Lerp(a.fog, b.fog, t), sun = Mathf.Lerp(a.sun, b.sun, t), haze = Mathf.Lerp(a.haze, b.haze, t) }; }
        static readonly Mood[] Moods = { new() { cloud = 0, rain = 0, fog = 0, sun = 1, haze = .05f }, new() { cloud = .74f, rain = 0, fog = .0002f, sun = .42f, haze = .14f }, new() { cloud = 1, rain = .65f, fog = .0017f, sun = .12f, haze = .42f }, new() { cloud = 1, rain = 1, fog = .0024f, sun = .06f, haze = .5f }, new() { cloud = .8f, rain = 0, fog = .0125f, sun = .16f, haze = 1 } };
        Kind next; Mood now, from; float turnAt, changeAt, thunderAt, boomAt = -1, flash, litAt; Material sky; Light sun; ColorAdjustments grade; SplitToning tone; ParticleSystem rain, splash; AudioSource hiss; readonly List<Light> street = new(), heads = new(); Light beam; readonly List<(Vector3 at, float d)> near = new(); float glow = -1; readonly List<Material> washed = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; Dark = Soak = Drops = 0; }
        public static string Clock { get { var m = Mathf.FloorToInt(Hour * 60); return $"{m / 60 % 24:00}:{m % 60:00}"; } }

        void Awake()
        {
            I = this; Hour = PlayerPrefs.GetFloat("nlr.hour", 9.5f); next = (Kind)Mathf.Clamp(PlayerPrefs.GetInt("nlr.sky", 0), 0, 4); now = from = Moods[(int)next]; turnAt = -99; changeAt = Time.time + Random.Range(150, 300); sun = Game.I.sun; Soak = now.rain > 0 ? 1 : 0;
            sky = new Material(Resources.Load<Shader>("Shaders/PMWSky")); sky.SetTexture("_Day", Art.Tex("sky_day")); sky.SetTexture("_Dusk", Art.Tex("sky_sunset")); sky.SetTexture("_Night", Art.Tex("sky_night")); RenderSettings.skybox = sky; var v = GameObject.Find("Post").GetComponent<Volume>().profile; v.TryGet(out grade); tone = v.Add<SplitToning>(true); tone.balance.value = 10;
            // ACES filmic tonemapping + bloom + vignette (Most Wanted golden-hour grade), subtle DOF off for gameplay clarity.
            if(!v.TryGet<Tonemapping>(out var tm)) tm = v.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            if(!v.TryGet<Bloom>(out var bloom)) bloom = v.Add<Bloom>(true); bloom.threshold.Override(.85f); bloom.intensity.Override(.55f); bloom.scatter.Override(.65f);
            if(!v.TryGet<Vignette>(out var vig)) vig = v.Add<Vignette>(true); vig.intensity.Override(.22f); vig.smoothness.Override(.45f); hiss = gameObject.AddComponent<AudioSource>(); hiss.clip = Sound.Clip("rain"); hiss.loop = true; hiss.volume = 0; hiss.priority = 30; hiss.Play();
            for (var i = 0; i < 9; i++) street.Add(Lamp("street light", new Color(1, .78f, .5f), 128, 21)); for (var i = 0; i < 4; i++) heads.Add(Lamp("traffic beam", new Color(1, .95f, .86f), 62, 34)); beam = Lamp("headlights", new Color(1, .96f, .88f), 74, 78); Rain();
        }
        Light Lamp(string n, Color c, float angle, float range) { var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(transform, false); l.type = LightType.Spot; l.spotAngle = angle; l.innerSpotAngle = angle * .35f; l.range = range; l.color = c; l.shadows = LightShadows.None; l.enabled = false; return l; }
        void Rain()
        {
            ParticleSystem Make(string n, Color c, int most) { var g = new GameObject(n) { layer = 2 }; g.transform.SetParent(transform, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = most; m.startSpeed = 0; var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false; var r = g.GetComponent<ParticleSystemRenderer>(); r.material = Fx.Mat(n, c, false, true); r.shadowCastingMode = ShadowCastingMode.Off; p.Play(); return p; }
            rain = Make("raindrop", new Color(.74f, .80f, .90f, .30f), 2600); var q = rain.GetComponent<ParticleSystemRenderer>(); q.renderMode = ParticleSystemRenderMode.Stretch; q.velocityScale = .034f; q.lengthScale = 1; splash = Make("splash", new Color(.85f, .9f, 1, .38f), 900); var z = splash.sizeOverLifetime; z.enabled = true; z.size = new(1, AnimationCurve.Linear(0, .3f, 1, 1));
        }
        static float Ss(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        public static void Turn(Kind to, bool quick = false) { if (!I) return; I.from = I.now; I.next = to; I.turnAt = Time.time - (quick ? 20 : 0); I.changeAt = Time.time + Random.Range(190, 420); PlayerPrefs.SetInt("nlr.sky", (int)to); if (Game.I.hud && !Title.Open) Game.I.hud.Say(to switch { Kind.Clear => "Skies clearing", Kind.Cloudy => "Clouding over", Kind.Rain => "Here comes the rain", Kind.Storm => "Storm warning", _ => "Fog rolling in" }); }
        void OnDestroy() { PlayerPrefs.SetFloat("nlr.hour", Hour); PlayerPrefs.Save(); Shader.SetGlobalFloat("_Soak", 0); Shader.SetGlobalFloat("_Drops", 0); }

        void Update()
        {
            var dt = Time.deltaTime; var g = Game.I; if (!g || !g.player || !sun) return;
#if UNITY_EDITOR
            // Trying things out: [ an hour on, ] the next weather.
            var k = Keyboard.current; if (k != null && !Menu.Open) { if (k.leftBracketKey.wasPressedThisFrame) Hour += 1; if (k.rightBracketKey.wasPressedThisFrame) Turn((Kind)(((int)next + 1) % 5), true); }
#endif
            if (Options.Clock == 0) Hour += dt / 120; else Hour = Options.Clock == 1 ? 12 : Options.Clock == 2 ? 18.7f : 23; Hour %= 24;
            if (Options.Weather > 0) { var w = (Kind)(Options.Weather - 1); if (w != next) Turn(w); } else if (Time.time > changeAt) { var r = Random.value; Turn(next is Kind.Rain or Kind.Storm ? r < .5f ? Kind.Cloudy : r < .8f ? Kind.Clear : Kind.Fog : r < .34f ? Kind.Clear : r < .56f ? Kind.Cloudy : r < .78f ? Kind.Rain : r < .89f ? Kind.Storm : Kind.Fog); }
            now = Mood.Mix(from, Moods[(int)next], Ss(0, 24, Time.time - turnAt)); Soak = Mathf.MoveTowards(Soak, now.rain > .08f ? 1 : 0, dt / (now.rain > .08f ? 26 : 110)); Drops = now.rain; var shop = Menu.Shopping; Shader.SetGlobalFloat("_Soak", shop ? 0 : Soak); Shader.SetGlobalFloat("_Drops", shop ? 0 : Drops);
            if (!shop) Light_(g, dt); Water(g, dt, shop); Beams(g, shop); hiss.volume = Mathf.Lerp(hiss.volume, shop || Menu.Open ? 0 : now.rain * (g.Inside ? .30f : .5f) * Sound.Master, 1 - Mathf.Exp(-3 * Time.unscaledDeltaTime));
        }
        void Light_(Game g, float dt)
        {
            var h = Hour; float day = Ss(6.7f, 8.8f, h) * (1 - Ss(16.6f, 18.3f, h)), night = 1 - Ss(4.9f, 6.2f, h) * (1 - Ss(19.3f, 20.6f, h)), dusk = Mathf.Max(0, 1 - day - night); Dark = night; var c = now.cloud; var moon = h is > 20 or < 5.4f; float up = moon ? 34 : Mathf.Max(3.5f, day * 48.4f + dusk * Mathf.Lerp(4, 10.5f, Mathf.Clamp01(Mathf.Min(h - 5.4f, 20 - h) / 1.5f))), east = moon ? 318 : 90 + (h - 6) / 13 * 180;
            sun.transform.rotation = Quaternion.LookRotation(-(Quaternion.Euler(-up, east, 0) * Vector3.forward)); var power = moon ? .5f * (h > 12 ? Ss(20, 20.7f, h) : 1 - Ss(4.8f, 5.4f, h)) : (day * 2.7f + dusk * 1.9f) * Ss(5.4f, 6.1f, h) * (1 - Ss(19.3f, 20, h)); sun.color = Color.Lerp(moon ? new Color(.45f, .56f, .85f) : Color.Lerp(new Color(1, .60f, .34f), new Color(1, .965f, .9f), day), new Color(.86f, .90f, 1), c * .7f); sun.intensity = power * now.sun + flash * 2.4f; sun.shadowStrength = Mathf.Lerp(.92f, .5f, c);
            Color Tri(Color a, Color b, Color n) => a * day + b * dusk + n * night; var above = Tri(new(.92f, 1.02f, 1.20f), new(.68f, .62f, .74f), new(.105f, .13f, .23f)); var level = Tri(new(.92f, .94f, .95f), new(.78f, .58f, .49f), new(.12f, .125f, .18f)); var below = Tri(new(.48f, .46f, .43f), new(.30f, .25f, .22f), new(.075f, .075f, .095f)); Color Grey(Color q) { var l = q.grayscale; return Color.Lerp(q, new Color(l * .93f, l * .97f, l * 1.05f) * (.82f - .18f * now.rain), c * .85f); }
            RenderSettings.ambientSkyColor = Grey(above) * (1 + flash * 1.6f); RenderSettings.ambientEquatorColor = Grey(level) * (1 + flash); RenderSettings.ambientGroundColor = Grey(below); var clear = Tri(new(.62f, .67f, .77f), new(.74f, .53f, .44f), new(.05f, .06f, .10f)); var murk = Tri(new(.60f, .63f, .67f), new(.46f, .42f, .44f), new(.115f, .115f, .145f)); var air = Color.Lerp(clear, murk, Mathf.Clamp01(c)); RenderSettings.fogColor = air * (1 + flash * .5f); RenderSettings.fogDensity = Tri1(.00021f, .00042f, .0011f) + now.fog;
            float Tri1(float a, float b, float n) => a * day + b * dusk + n * night; sky.SetVector("_Mix", new Vector4(day, dusk, night, 0)); var q_ = (moon ? 318 : east) / 360; sky.SetVector("_Turn", new Vector4(.598f - east / 360, .5547f - east / 360, .8516f - q_, 0)); sky.SetFloat("_Cloud", c); sky.SetColor("_CloudLit", Tri(new(.66f, .69f, .74f), new(.58f, .44f, .42f), new(.17f, .16f, .19f)) * Mathf.Lerp(1, .62f, now.rain)); sky.SetColor("_CloudDark", Tri(new(.33f, .355f, .41f), new(.26f, .20f, .24f), new(.060f, .064f, .090f)) * Mathf.Lerp(1, .58f, now.rain)); sky.SetColor("_Air", air); sky.SetFloat("_Haze", now.haze); sky.SetVector("_Drift", new Vector4(Time.time * .0042f, Time.time * .0027f, 0, 0)); sky.SetFloat("_Flash", flash);
            grade.postExposure.value = Tri1(.34f, .42f, .62f) + (g.Inside ? 0 : 0) + c * day * .12f; grade.saturation.value = Tri1(7, 10, -7) - c * 9; grade.colorFilter.value = Color.Lerp(Color.white, new(.94f, .98f, 1), Mathf.Max(night, c * .5f)); tone.shadows.value = Color.Lerp(new Color(.5f, .5f, .5f), new Color(.42f, .47f, .53f), night); tone.highlights.value = Color.Lerp(new Color(.5f, .5f, .5f), new Color(.6f, .53f, .42f), Mathf.Max(night, dusk * .6f));
            var want = Mathf.Max(night, Mathf.Max(dusk * .7f, Mathf.Max(now.rain * .45f, now.fog > .004f ? .5f : 0))); if (Mathf.Abs(want - glow) > .02f) { glow = want; City.I.Glow(glow); }
            if (Time.time > shadeAt) { shadeAt = Time.time + 2; if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset rp) rp.shadowDistance = Mathf.Lerp(new[] { 80, 120, 150 }[Options.Quality], 55, Mathf.Max(night, c * .8f)); }
            // Thunder: the flash first, the rest a moment later.
            flash = Mathf.Max(0, flash - dt * 5.5f); if (next == Kind.Storm && now.rain > .8f) { if (thunderAt == 0) thunderAt = Time.time + Random.Range(3, 9); if (Time.time > thunderAt) { thunderAt = Time.time + Random.Range(7, 24); flash = 1; boomAt = Time.time + Random.Range(.35f, 2.6f); litAt = Time.time + .16f; } } if (litAt > 0 && Time.time > litAt) { litAt = 0; flash = .8f; } if (boomAt > 0 && Time.time > boomAt) { boomAt = -1; Sound.Play(Random.value < .5f ? "thunder1" : "thunder2", .9f, Random.Range(.88f, 1.08f)); }
        }
        void Water(Game g, float dt, bool shop)
        {
            if (now.rain < .02f || shop || dt <= 0) return; var cam = g.cam.transform; var v = g.player.rb.linearVelocity; var wind = new Vector3(2.4f, 0, 1.1f) * now.rain; var count = Mathf.RoundToInt(2300 * now.rain * dt / .62f * Random.Range(.8f, 1.2f)); var at = cam.position + v * .34f + cam.forward * 7; for (var i = 0; i < count; i++) { var p = at + new Vector3(Random.Range(-15f, 15), Random.Range(4f, 12), Random.Range(-15f, 15)); rain.Emit(new ParticleSystem.EmitParams { position = p, velocity = new Vector3(wind.x, -Random.Range(20f, 26), wind.z), startLifetime = Random.Range(.45f, .75f), startSize = Random.Range(.012f, .026f) }, 1); }
            count = Mathf.RoundToInt(760 * now.rain * dt); at = g.player.transform.position + v * .25f + cam.forward * 5; for (var i = 0; i < count; i++) { var p = at + new Vector3(Random.Range(-13f, 13), 0, Random.Range(-13f, 13)); p.y = Mathf.Abs(City.Height(p.x, p.z) - at.y) < 3 ? City.Height(p.x, p.z) + .05f : at.y - .25f; splash.Emit(new ParticleSystem.EmitParams { position = p, velocity = Vector3.up * .5f, startLifetime = Random.Range(.08f, .16f), startSize = Random.Range(.05f, .15f) }, 1); }
        }
        float poolAt, shadeAt;
        /// Real light from the nearest lamp posts and head lamps; the rest only look lit.
        void Beams(Game g, bool shop)
        {
            var on = Lamps && !shop; var t = g.player.transform; var s = g.player.spec; beam.enabled = on; if (on) { beam.transform.SetPositionAndRotation(t.TransformPoint(new(0, 1.5f, s.length / 2 - .2f)), t.rotation * Quaternion.Euler(7.5f, 0, 0)); beam.color = Garage.LampColour(g.player.spec.id); beam.intensity = Mathf.Lerp(700, 2700, Dark); g.player.body.SetFloat("_Head", 7); } else if (!shop && Dark < .3f) g.player.body.SetFloat("_Head", 2.5f);
            if (Time.time < poolAt) { if (on) Follow(); return; } poolAt = Time.time + .3f; near.Clear(); var eye = t.position + t.forward * 18; if (on) Breakables.Lamps(eye, 85, near); near.Sort((a, b) => a.d.CompareTo(b.d)); for (var i = 0; i < street.Count; i++) { var l = street[i]; l.enabled = on && i < near.Count; if (!l.enabled) continue; l.transform.SetPositionAndRotation(near[i].at, Quaternion.LookRotation(Vector3.down)); l.intensity = 820 * Mathf.Clamp01((Dark - .2f) * 1.6f) * Mathf.Clamp01((90 - near[i].d) / 25); }
            carried.Clear(); if (on && Traffic.I) { foreach (var c in Traffic.I.cars) if (c.gameObject.activeSelf && !c.loose) { var d = (c.transform.position - eye).sqrMagnitude; if (d < 70 * 70) carried.Add((c, d)); } carried.Sort((a, b) => a.d.CompareTo(b.d)); } for (var i = 0; i < heads.Count; i++) heads[i].enabled = i < carried.Count; if (on) Follow();
        }
        readonly List<(TrafficCar c, float d)> carried = new(); void Follow() { for (var i = 0; i < heads.Count && i < carried.Count; i++) { var c = carried[i].c; if (!c) continue; var t = c.transform; heads[i].transform.SetPositionAndRotation(t.TransformPoint(new(0, 1.3f, c.length / 2 - .2f)), t.rotation * Quaternion.Euler(9, 0, 0)); heads[i].intensity = 1050 * Mathf.Clamp01(Dark * 1.3f + .2f); } }
    }
}
