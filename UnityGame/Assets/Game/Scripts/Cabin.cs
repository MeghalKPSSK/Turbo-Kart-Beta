using System.Collections.Generic; using UnityEngine; using UnityEngine.UI; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
namespace PMW
{
    /// What the driver sees. The interior is carved from each car's own shape (tools/unity/build_cabins.py); here it gets its wheel, its dials, its mirrors and somebody to drive it.
    public class Cabin : MonoBehaviour
    {
        public Vector3 Eye { get; private set; } public Vector3 Sway { get; private set; } Vehicle car; Transform wheel; Driver driver; Image revs, nitro; Text gear, speed, unit, place; RawImage map; RectTransform arrow; float mapAt, shift; int lastGear; bool stick; Vector3 before; readonly List<(Renderer r, ShadowCastingMode was)> outside = new();
        public static Vector3 EyeOf(Spec s) => s.bike ? (Game.I && Game.I.player && Game.I.player.rider ? Game.I.player.rider.Eye + new Vector3(0, .02f, .05f) : new Vector3(0, 1.42f, -.1f)) : new Vector3(-.36f * s.width / 1.93f, s.roof - .235f, -.16f);
        public static Cabin Fit(Vehicle v) { var c = new GameObject("Cabin").AddComponent<Cabin>(); c.transform.SetParent(v.transform, false); c.car = v; c.Eye = EyeOf(v.spec); if (!v.spec.bike) c.Build(); return c; }

        void Build()
        {
            var s = car.spec; var e = Eye; var id = "cabin_" + s.id; Art.Parts(id, transform, _ => true, m => null, 8); var places = Art.Load(id).places; wheel = new GameObject("wheel").transform; wheel.SetParent(transform, false); wheel.localPosition = e + new Vector3(0, -.285f, .5f); Art.Parts("wheel", wheel, _ => true, m => null, 8);
            driver = Driver.Seat(transform, e); driver.Knob = places["Lever"] - e; stick = s.id is "car_brigand" or "car_emberline_gp" or "car_pip" or "car_norden" or "car_kitsune" or "car_halcyon" or "car_vector_gp";
            // Dials, sunk into the cowl.
            var mid = new Vector2(.5f, .5f); var r = Screen("dials", new(620, 200), .0004f, e + new Vector3(0, -.226f, .699f), Quaternion.Euler(-6, 0, 0)); var back = Ui.Fill(r, "Back").gameObject.AddComponent<Image>(); back.color = new Color(.012f, .012f, .018f); Image Strip(float y, float h, Color k) { var o = Ui.Box(r, "Strip", mid, new(0, y), new(560, h)).gameObject.AddComponent<Image>(); o.color = new Color(1, 1, 1, .1f); var i = Ui.Box(r, "Bar", mid, new(0, y), new(560, h)).gameObject.AddComponent<Image>(); i.sprite = Ui.Art("hud/plate"); i.color = k; i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Horizontal; return i; }
            revs = Strip(70, 34, Ui.Acid); nitro = Strip(-82, 14, Ui.Pink); gear = Ui.Say(r, "1", Ui.Anton, 112, Ui.Acid, mid, new(-220, -10));
            speed = Ui.Say(r, "0", Ui.Anton, 112, Color.white, mid, new(120, -10), TextAnchor.MiddleRight);
            ((RectTransform)speed.transform).sizeDelta = new(280, 150);
            unit = Ui.Say(r, "KM/H", Ui.Anton, 34, new Color(1, 1, 1, .6f), mid, new(200, -32)); Layer(r);
            // The screen in the middle shows where you are.
            r = Screen("nav", new(440, 224), .0005f, new(.005f, e.y - .30f, e.z + .674f), Quaternion.Euler(-14, 0, 0)); back = Ui.Fill(r, "Back").gameObject.AddComponent<Image>(); back.color = new Color(.02f, .022f, .03f); r.gameObject.AddComponent<RectMask2D>(); map = Ui.Fill(r, "map").gameObject.AddComponent<RawImage>(); map.texture = Resources.Load<Texture2D>("World/island"); map.color = new Color(.62f, .64f, .7f); arrow = Ui.Pic(r, "you", mid, Vector2.zero, new(44, 44)).rectTransform; var bar = Ui.Box(r, "bar", new(.5f, 0), new(0, 18), new(440, 36)).gameObject.AddComponent<Image>(); bar.color = new Color(0, 0, 0, .7f); place = Ui.Say(r, "-", Ui.Anton, 22, Ui.Acid, new(.5f, 0), new(0, 18)); Layer(r);
            // Mirrors: one on the screen's header, and the car's own on the doors.
            Glass("inner", new(.04f, e.y + .118f, e.z + .60f), new(.215f, .054f), Quaternion.Euler(-4, -20, 0), new Rect(.84f, 0, -.68f, 1), true); var door = places["Door"]; foreach (var q in new[] { -1, 1 }) Glass("door", new(q * door.x, door.y, door.z - .004f), new(.150f, .086f), Quaternion.identity, q < 0 ? new Rect(1, 0, -.42f, 1) : new Rect(.42f, 0, -.42f, 1), false);
            Hush(true);
        }
        /// While we sit inside, the interior throws the shadows (it has windows); the solid shell outside must not.
        void Hush(bool on) { if (on) { outside.Clear(); foreach (var r in car.visual.GetComponentsInChildren<MeshRenderer>(true)) if (!r.transform.IsChildOf(transform) && !car.wheels.Exists(w => r.transform.IsChildOf(w))) { outside.Add((r, r.shadowCastingMode)); r.shadowCastingMode = ShadowCastingMode.Off; } } else { foreach (var (r, was) in outside) if (r) r.shadowCastingMode = was; outside.Clear(); } }
        void OnEnable() { if (wheel) Hush(true); } void OnDisable() => Hush(false);
        RectTransform Screen(string name, Vector2 size, float scale, Vector3 at, Quaternion turn, Transform on = null) { var c = new GameObject(name, typeof(RectTransform)) { layer = 8 }; c.transform.SetParent(on ? on : transform, false); c.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace; var r = (RectTransform)c.transform; r.sizeDelta = size; r.localScale = Vector3.one * scale; r.localPosition = at; r.localRotation = turn; return r; }
        void Glass(string name, Vector3 at, Vector2 size, Quaternion turn, Rect part, bool shell)
        {
            if (shell) { var s = new Sheet(); var m = Art.Plain("mirror", new Color(.03f, .03f, .034f), .4f); s.Box(m, new(-size.x / 2 - .006f, -size.y / 2 - .006f, .002f), new(size.x / 2 + .006f, size.y / 2 + .006f, .022f)); s.Box(m, new(-.008f, size.y / 2, .008f), new(.008f, size.y / 2 + .05f, .024f)); var g = s.Build("mirror", transform, false); g.layer = 8; g.transform.localPosition = at; g.transform.localRotation = turn; }
            var r = Screen(name, size * 1000, .001f, at, turn); var i = Ui.Fill(r, "picture").gameObject.AddComponent<RawImage>(); i.texture = Mirror.Picture; i.uvRect = part; i.color = new Color(.9f, .92f, .95f); Layer(r);
        }
        static void Layer(Transform t) { t.gameObject.layer = 8; for (var i = 0; i < t.childCount; i++) Layer(t.GetChild(i)); }
        void LateUpdate()
        {
            if (!wheel) return; var dt = Time.deltaTime; if (dt <= 0) return; var a = car.transform.InverseTransformDirection(car.rb.linearVelocity - before) / Mathf.Max(dt, .004f); before = car.rb.linearVelocity; Sway = Vector3.Lerp(Sway, new Vector3(Mathf.Clamp(a.x * -.0014f, -.022f, .022f), Mathf.Clamp(a.y * -.0008f, -.012f, .012f), Mathf.Clamp(a.z * -.0012f, -.018f, .026f)), 1 - Mathf.Exp(-7 * dt));
            driver.Wheel = Mathf.Lerp(driver.Wheel, Mathf.Clamp(car.steerAngle * Mathf.Rad2Deg * 7, -104, 104), 1 - Mathf.Exp(-16 * dt)); wheel.localRotation = Quaternion.Euler(20, 0, 0) * Quaternion.Euler(0, 0, -driver.Wheel);
            if (car.gear != lastGear) { if (stick && car.speed > 1 && Mathf.Abs(driver.Wheel) < 45) shift = .62f; lastGear = car.gear; } shift -= dt; driver.Reach = Mathf.MoveTowards(driver.Reach, shift > .18f ? 1 : 0, dt * 6.5f); driver.Pose(dt, Sway * .6f);
            revs.fillAmount = car.rpm; revs.color = car.rpm > .9f ? Time.time * 14 % 1 < .5f ? Color.white : Ui.Pink : car.rpm > .75f ? new Color(1, .5f, .15f) : Ui.Acid; nitro.fillAmount = car.nitro; gear.text = car.speed < -1 ? "R" : car.gear.ToString(); speed.text = Mathf.RoundToInt(Options.Speed(Mathf.Abs(car.speed))).ToString(); unit.text = Options.Unit;
            var at = World.ToMap(car.transform.position); var size = World.Size; const float across = 74; var h = across * 224 / 440; map.uvRect = new Rect((at.x - across / 2) / size.x, 1 - (at.y + h / 2) / size.y, across / size.x, h / size.y); arrow.localRotation = Quaternion.Euler(0, 0, -car.transform.eulerAngles.y); if (Time.time > mapAt) { mapAt = Time.time + .3f; place.text = World.Waypoint != null ? $"{World.Hint}   {Options.Far(World.Remaining)}" : World.Area(at).ToUpperInvariant(); }
        }
    }

    /// One camera looking back, drawn small and every third frame. The torn-paper mirror and the ones in the car all show it.
    public class Mirror : MonoBehaviour
    {
        static RenderTexture picture; float woods; Camera cam; public static RenderTexture Picture { get { if (!picture) { picture = new RenderTexture(896, 224, 24) { name = "mirror" }; picture.Create(); } return picture; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { if (picture) picture.Release(); picture = null; }
        /// Shown at the top of the screen: from outside the car, if the player wants it.
        public static bool Up => Options.Mirror == 1 && Game.I && !(Game.I.Inside && !Game.I.player.spec.bike) && !Menu.Choosing && !Game.I.Behind;
        public static void Make() => new GameObject("Mirror").AddComponent<Mirror>();
        void Awake() { cam = gameObject.AddComponent<Camera>(); cam.targetTexture = Picture; cam.fieldOfView = 21; cam.aspect = 4; cam.nearClipPlane = .3f; cam.farClipPlane = 600; cam.cullingMask = ~(1 << 8 | 1 << 5 | 1 << Room.Layer); cam.depth = -5; cam.allowMSAA = false; var far = new float[32]; for (var i = 0; i < 32; i++) far[i] = 240; far[6] = 90; far[9] = 160; cam.layerCullDistances = far; cam.enabled = false; var u = cam.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; u.renderShadows = false; u.antialiasing = AntialiasingMode.None; }
        void LateUpdate()
        {
            var g = Game.I; if (!g || !g.player || Menu.Open || Title.Open || Intro.Playing || !Up && !(g.Inside && !g.player.spec.bike)) { cam.enabled = false; return; } var s = g.player.spec; var t = g.player.transform; transform.SetPositionAndRotation(t.TransformPoint(0, s.roof + .06f, -s.length * .22f), t.rotation * Quaternion.Euler(3.5f, 180, 0)); cam.enabled = Time.frameCount % 3 == 0; if (Mathf.Abs(Forest.Deep(t.position.x, t.position.z) - woods) > .3f) { woods = Forest.Deep(t.position.x, t.position.z); cam.farClipPlane = woods > .4f ? 190 : 600; }      // among trees nobody sees further back than this
        }
    }
}
