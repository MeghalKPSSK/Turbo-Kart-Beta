using System.Collections.Generic; using UnityEngine; using UnityEngine.UI; using UnityEngine.Rendering.Universal;
namespace PMW
{
    /// What the driver sees: dash, dials, wheel, hands, pillars and mirrors, built to fit whichever car you are in. Bikes need none of it: there is nothing between you and the road.
    public class Cabin : MonoBehaviour
    {
        public Vector3 Eye { get; private set; } Vehicle car; Transform wheel; readonly Transform[] arms = new Transform[2]; Image revs, nitro; Text gear, speed, unit; Vector3 hub;
        static Material Skin => Art.Plain("cabin", new Color(.42f, .41f, .45f), .3f); static Material Soft => Art.Plain("cabin soft", new Color(.23f, .23f, .25f), .2f); static Material Metal => Art.Plain("cabin metal", new Color(.72f, .73f, .76f), .6f, .8f); static Material Glove => Art.Plain("glove", new Color(.2f, .2f, .22f), .25f); static Material Cuff => Art.Plain("cuff", new Color(1, .18f, .5f), .3f); static Material Sleeve => Art.Plain("sleeve", new Color(.36f, .36f, .44f), .15f);
        public static Vector3 EyeOf(Spec s) => s.bike ? new Vector3(0, 1.42f, -.1f) : new Vector3(-.36f * s.width / 1.93f, s.roof - .235f, -.12f);

        public static Cabin Fit(Vehicle v) { var c = new GameObject("Cabin").AddComponent<Cabin>(); c.transform.SetParent(v.transform, false); c.car = v; c.Eye = EyeOf(v.spec); if (!v.spec.bike) c.Build(); return c; }
        Transform Put(string name, Sheet s, Transform on = null) { var g = s.Build(name, on ? on : transform, false); g.layer = 8; return g.transform; }
        /// A round bar from a to b, thicker or thinner at either end, with round tips.
        static void Bar(Sheet s, Material m, Vector3 a, Vector3 b, float ra, float rb, int round = 12)
        {
            var d = (b - a).normalized; var u = Vector3.Cross(d, Mathf.Abs(d.y) < .9f ? Vector3.up : Vector3.right).normalized; var w = Vector3.Cross(d, u); var rings = new List<int[]>(); void Ring(Vector3 c, float r, float lean) { var q = new int[round + 1]; for (var k = 0; k <= round; k++) { var t = k * Mathf.PI * 2 / round; var o = u * Mathf.Cos(t) + w * Mathf.Sin(t); q[k] = s.Vertex(c + o * r, (o * Mathf.Cos(lean) + d * Mathf.Sin(lean)).normalized, new(k / (float)round, 0)); } rings.Add(q); }
            for (var k = 0; k <= 3; k++) { var l = -Mathf.PI / 2 * (1 - k / 3f); Ring(a + d * Mathf.Sin(l) * ra, Mathf.Max(.0005f, Mathf.Cos(l) * ra), l); } for (var k = 0; k <= 3; k++) { var l = Mathf.PI / 2 * k / 3f; Ring(b + d * Mathf.Sin(l) * rb, Mathf.Max(.0005f, Mathf.Cos(l) * rb), l); }
            for (var r = 0; r + 1 < rings.Count; r++) for (var k = 0; k < round; k++) { int i = rings[r][k], j = rings[r][k + 1], n = rings[r + 1][k], o = rings[r + 1][k + 1]; s.Out(m, i, j, n); s.Out(m, j, o, n); }
        }
        static void Hoop(Sheet s, Material m, float R, float r, float from = 0, float to = 360)
        {
            const int around = 48, thick = 10; var ids = new int[around + 1, thick + 1]; for (var i = 0; i <= around; i++) { var a = Mathf.Lerp(from, to, i / (float)around) * Mathf.Deg2Rad; var o = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0); for (var k = 0; k <= thick; k++) { var t = k * Mathf.PI * 2 / thick; var n = o * Mathf.Cos(t) + Vector3.forward * Mathf.Sin(t); ids[i, k] = s.Vertex(o * R + n * r, n, new(i, k)); } }
            for (var i = 0; i < around; i++) for (var k = 0; k < thick; k++) { s.Out(m, ids[i, k], ids[i, k + 1], ids[i + 1, k]); s.Out(m, ids[i, k + 1], ids[i + 1, k + 1], ids[i + 1, k]); }
        }
        void Build()
        {
            var s = car.spec; var e = Eye; var side = s.width / 2 - .13f; var top = s.roof - .055f; var sheet = new Sheet();
            // The dash: one skin pulled across the car, humped over the dials.
            var cut = new Vector2[] { new(1.32f, -.33f), new(1.05f, -.262f), new(.82f, -.236f), new(.7f, -.244f), new(.655f, -.272f), new(.66f, -.31f), new(.7f, -.4f), new(.64f, -.47f), new(.5f, -.62f), new(.42f, -.9f) }; const int across = 30; var ids = new int[across + 1, cut.Length]; Vector3 On(int i, int k) { var x = Mathf.Lerp(-side, side, i / (float)across); var hump = Mathf.Exp(-Mathf.Pow((x - e.x) / .2f, 4)) * (k == 2 ? .055f : k == 3 ? .078f : k == 4 ? .072f : 0); return new(x, e.y + cut[k].y + hump, e.z + cut[k].x - (k is 3 or 4 ? hump * .8f : 0)); }
            for (var i = 0; i <= across; i++) for (var k = 0; k < cut.Length; k++) { var a = On(Mathf.Min(across, i + 1), k) - On(Mathf.Max(0, i - 1), k); var b = On(i, Mathf.Min(cut.Length - 1, k + 1)) - On(i, Mathf.Max(0, k - 1)); var o = Vector3.Cross(b, a).normalized; if (o.y * .5f - o.z < 0) o = -o; ids[i, k] = sheet.Vertex(On(i, k), o, new(i, k)); }
            for (var i = 0; i < across; i++) for (var k = 0; k + 1 < cut.Length; k++) { sheet.Out(k < 4 ? Soft : Skin, ids[i, k], ids[i + 1, k], ids[i, k + 1]); sheet.Out(k < 4 ? Soft : Skin, ids[i + 1, k], ids[i + 1, k + 1], ids[i, k + 1]); }
            Bar(sheet, Metal, new(-side, e.y - .425f, e.z + .683f), new(side, e.y - .425f, e.z + .683f), .006f, .006f); for (var q = -1; q <= 1; q++) { var x = q * .16f + .02f; if (Mathf.Abs(x - e.x) < .22f) continue; Bar(sheet, Metal, new(x, e.y - .36f, e.z + .665f), new(x, e.y - .36f, e.z + .69f), .034f, .034f, 18); Bar(sheet, Soft, new(x, e.y - .36f, e.z + .655f), new(x, e.y - .36f, e.z + .69f), .027f, .027f, 18); }
            foreach (var q in new[] { -1, 1 }) { Bar(sheet, Skin, new(q * (side + .02f), e.y - .3f, e.z + 1.2f), new(q * (side - .19f), top - .005f, e.z + .3f), .033f, .028f); Bar(sheet, Skin, new(q * (side + .03f), e.y - .29f, e.z + 1.1f), new(q * (side + .03f), e.y - .27f, e.z - .9f), .05f, .05f); Bar(sheet, Skin, new(q * (side - .19f), top, e.z + .3f), new(q * (side - .16f), top, e.z - .9f), .03f, .03f); Bar(sheet, Skin, new(q * (side - .02f), e.y - .3f, e.z - .42f), new(q * (side - .16f), top, e.z - .5f), .05f, .05f); }
            Bar(sheet, Skin, new(-side + .19f, top, e.z + .3f), new(side - .19f, top, e.z + .3f), .03f, .03f); sheet.Box(Soft, new(-side + .16f, top + .005f, e.z - .9f), new(side - .16f, top + .03f, e.z + .3f)); Put("dash", sheet);
            // Dials: a small screen behind the wheel.
            var c = new GameObject("dials", typeof(RectTransform)) { layer = 8 }; c.transform.SetParent(transform, false); c.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace; var r = (RectTransform)c.transform; r.sizeDelta = new(620, 210); r.localScale = Vector3.one * .00044f; r.localPosition = new(e.x, e.y - .222f, e.z + .583f); r.localRotation = Quaternion.Euler(-14, 0, 0); var mid = new Vector2(.5f, .5f);
            var back = Ui.Fill(r, "Back").gameObject.AddComponent<Image>(); back.color = new Color(.012f, .012f, .018f); Image Strip(float y, float h, Color k) { var o = Ui.Box(r, "Strip", mid, new(0, y), new(560, h)).gameObject.AddComponent<Image>(); o.color = new Color(1, 1, 1, .1f); var i = Ui.Box(r, "Bar", mid, new(0, y), new(560, h)).gameObject.AddComponent<Image>(); i.sprite = Ui.Art("hud/plate"); i.color = k; i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Horizontal; return i; }
            revs = Strip(72, 34, Ui.Acid); nitro = Strip(-86, 14, Ui.Pink); gear = Ui.Say(r, "1", Ui.Anton, 112, Ui.Acid, mid, new(-190, -10)); speed = Ui.Say(r, "0", Ui.Anton, 112, Color.white, mid, new(120, -10), TextAnchor.MiddleRight); unit = Ui.Say(r, "KM/H", Ui.Anton, 34, new Color(1, 1, 1, .6f), mid, new(200, -32)); Layer(c.transform);
            // The wheel, flat at the bottom, and two gloved hands at a quarter to three.
            hub = new(e.x, e.y - .285f, e.z + .5f); wheel = new GameObject("wheel").transform; wheel.SetParent(transform, false); wheel.localPosition = hub; wheel.localRotation = Quaternion.Euler(20, 0, 0); var w = new Sheet(); Hoop(w, Soft, .172f, .0155f); Hoop(w, Cuff, .172f, .0162f, -5, 5); Bar(w, Skin, new(0, 0, .01f), new(0, 0, .03f), .052f, .05f, 20); Bar(w, Metal, new(0, 0, -.012f), new(0, 0, .01f), .026f, .03f, 18);
            foreach (var q in new[] { -1, 1 }) Bar(w, Metal, new(q * .04f, 0, .012f), new(q * .165f, .004f, .004f), .013f, .009f); Bar(w, Metal, new(0, -.04f, .012f), new(0, -.165f, .004f), .014f, .009f);
            foreach (var q in new[] { -1, 1 }) { var x = q * .172f; Bar(w, Glove, new(x, -.03f, -.012f), new(x * 1.02f, .034f, -.008f), .03f, .028f); for (var f = 0; f < 4; f++) Bar(w, Glove, new(x + q * .016f, -.034f + f * .022f, .002f), new(x - q * .02f, -.032f + f * .022f, .014f), .0115f, .0105f, 8); Bar(w, Glove, new(x - q * .004f, .03f, -.018f), new(x - q * .03f, .058f, -.008f), .012f, .01f, 8); }
            Bonnet(); Put("rim", w, wheel); for (var i = 0; i < 2; i++) { var a = new Sheet(); Bar(a, Cuff, Vector3.zero, new(0, 0, -.035f), .033f, .036f); Bar(a, Sleeve, new(0, 0, -.03f), new(0, 0, -.36f), .038f, .055f); arms[i] = Put("arm", a); }
            // Mirrors: one over the dash, one on each door, all from the same look back.
            Glass(new(.03f, top - .07f, e.z + .52f), new(.21f, .052f), Quaternion.Euler(-6, Mathf.Clamp(e.x * 38, -18, 18), 0), new Rect(.84f, 0, -.68f, 1)); foreach (var q in new[] { -1, 1 }) Glass(new(q * (s.width / 2 + .075f), e.y - .17f, e.z + .66f), new(.175f, .105f), Quaternion.Euler(-2, q < 0 ? -20 : 32, 0), q < 0 ? new Rect(1, 0, -.42f, 1) : new Rect(.42f, 0, -.42f, 1));
        }
        /// Seen from behind, most of a bonnet slopes away and would not be drawn, so the car's own is laid over again as a sheet with two sides.
        void Bonnet()
        {
            var s = car.spec; Art.ModelPart body = null; foreach (var p in Art.Load(s.id).parts) if (p.name == "Body") body = p; if (body == null) return; var g = new GameObject("bonnet") { layer = 2 }; var c = g.AddComponent<MeshCollider>(); c.sharedMesh = body.mesh; const int across = 40, along = 40; float x0 = s.width / 2 - .03f, z0 = Eye.z + .8f, z1 = s.length / 2 - .02f;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var a = new List<Vector2>(); var b = new List<Vector2>(); var at = new int[across + 1, along + 1]; for (var i = 0; i <= across; i++) for (var k = 0; k <= along; k++) { at[i, k] = -1; var from = new Vector3(Mathf.Lerp(-x0, x0, i / (float)across), 3, Mathf.Lerp(z0, z1, k / (float)along)); if (!c.Raycast(new Ray(from, Vector3.down), out var h, 4) || h.point.y > Eye.y - .1f || h.point.y < .42f) continue; at[i, k] = v.Count; v.Add(h.point + Vector3.up * .003f); n.Add(h.normal); a.Add(h.textureCoord); b.Add(h.textureCoord2); }
            var t = new List<int>(); void Tri(int p, int q, int r) { if (p < 0 || q < 0 || r < 0) return; if (Mathf.Max((a[p] - a[q]).magnitude, (a[q] - a[r]).magnitude) > .12f || Mathf.Abs(v[p].y - v[q].y) > .16f || Mathf.Abs(v[q].y - v[r].y) > .16f) return; t.Add(p); t.Add(q); t.Add(r); t.Add(p); t.Add(r); t.Add(q); } for (var i = 0; i < across; i++) for (var k = 0; k < along; k++) { Tri(at[i, k], at[i, k + 1], at[i + 1, k + 1]); Tri(at[i, k], at[i + 1, k + 1], at[i + 1, k]); }
            Destroy(c); if (t.Count == 0) { Destroy(g); return; } var m = new Mesh { name = "bonnet", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, a); m.SetUVs(1, b); m.SetTriangles(t, 0); m.RecalculateBounds(); g.layer = 8; g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r_ = g.AddComponent<MeshRenderer>(); r_.sharedMaterial = car.body; r_.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void Glass(Vector3 at, Vector2 size, Quaternion turn, Rect part)
        {
            var s = new Sheet(); s.Box(Soft, new(-size.x / 2 - .008f, -size.y / 2 - .008f, .002f), new(size.x / 2 + .008f, size.y / 2 + .008f, .035f)); var t = Put("mirror", s); t.localPosition = at; t.localRotation = turn; var c = new GameObject("glass", typeof(RectTransform)) { layer = 8 }; c.transform.SetParent(t, false); c.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace; var r = (RectTransform)c.transform; r.sizeDelta = size * 1000; r.localScale = Vector3.one * .001f; var i = Ui.Fill(r, "picture").gameObject.AddComponent<RawImage>(); i.texture = Mirror.Picture; i.uvRect = part; Layer(c.transform);
        }
        static void Layer(Transform t) { t.gameObject.layer = 8; for (var i = 0; i < t.childCount; i++) Layer(t.GetChild(i)); }
        void LateUpdate()
        {
            if (!wheel) return; var turn = Mathf.Clamp(car.steerAngle * Mathf.Rad2Deg * 7, -135, 135); wheel.localRotation = Quaternion.Euler(20, 0, 0) * Quaternion.Euler(0, 0, -turn);
            for (var i = 0; i < 2; i++) { var q = i == 0 ? -1 : 1; var hand = transform.InverseTransformPoint(wheel.TransformPoint(new(q * .176f, -.03f, -.035f))); var elbow = new Vector3(Eye.x + q * .25f, Eye.y - .6f, Eye.z + .14f); arms[i].localPosition = hand; arms[i].localRotation = Quaternion.LookRotation(hand - elbow); }
            revs.fillAmount = car.rpm; revs.color = car.rpm > .9f ? Time.time * 14 % 1 < .5f ? Color.white : Ui.Pink : car.rpm > .75f ? new Color(1, .5f, .15f) : Ui.Acid; nitro.fillAmount = car.nitro; gear.text = car.speed < -1 ? "R" : car.gear.ToString(); speed.text = Mathf.RoundToInt(Options.Speed(Mathf.Abs(car.speed))).ToString(); unit.text = Options.Unit;
        }
    }

    /// One camera looking back, drawn small and every other frame. The torn-paper mirror and the ones in the car all show it.
    public class Mirror : MonoBehaviour
    {
        static Mirror I; static RenderTexture picture; Camera cam; public static RenderTexture Picture { get { if (!picture) { picture = new RenderTexture(896, 224, 24) { name = "mirror" }; picture.Create(); } return picture; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; if (picture) picture.Release(); picture = null; }
        /// Shown at the top of the screen: from outside the car, if the player wants it.
        public static bool Up => Options.Mirror == 1 && Game.I && !(Game.I.Inside && !Game.I.player.spec.bike) && !Menu.Choosing && !Game.I.Behind;
        public static void Make() { I = new GameObject("Mirror").AddComponent<Mirror>(); }
        void Awake() { cam = gameObject.AddComponent<Camera>(); cam.targetTexture = Picture; cam.fieldOfView = 21; cam.aspect = 4; cam.nearClipPlane = .3f; cam.farClipPlane = 600; cam.cullingMask = ~(1 << 8 | 1 << 5); cam.depth = -5; cam.allowMSAA = false; var far = new float[32]; for (var i = 0; i < 32; i++) far[i] = 240; far[6] = 90; far[9] = 160; cam.layerCullDistances = far; cam.enabled = false; Cheap.Plain(cam); }
        void LateUpdate()
        {
            var g = Game.I; if (!g || !g.player || Menu.Open || Title.Open || Intro.Playing || !Up && !(g.Inside && !g.player.spec.bike)) { cam.enabled = false; return; } var s = g.player.spec; var t = g.player.transform; transform.SetPositionAndRotation(t.TransformPoint(0, s.roof + .06f, -s.length * .22f), t.rotation * Quaternion.Euler(3.5f, 180, 0)); cam.enabled = Time.frameCount % 3 == 0;
        }
    }
    static class Cheap { public static void Plain(Camera c) { var u = c.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; u.renderShadows = false; u.antialiasing = AntialiasingMode.None; } }
}
