using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.UI;
namespace PMW
{
    /// The burn: a jet from each real exhaust tip, the light it throws on the road, tail-lamp trails, the thump when it lights and the rush at the edges of the screen.
    public class Nitro : MonoBehaviour
    {
        Vehicle car; readonly List<(Transform t, Material hot, Material outer, float size)> jets = new(); Light glow; readonly TrailRenderer[] trails = new TrailRenderer[2]; Transform ring; Material ringMat; float burn, lit = -9, popAt = -9; bool was; static Mesh tube, quad; static Texture2D halo; public static Color Hue = new(.25f, .5f, 1); public static float Kick => I ? Mathf.Exp(-(Time.time - I.lit) * 5) : 0; public static Nitro I; static RawImage rush; static Material rushMat;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; tube = quad = null; halo = null; rush = null; rushMat = null; }
        static void Shapes()
        {
            if (tube) return; const int n = 20, m = 18; var v = new List<Vector3>(); var no = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
            float R(float y) => y < .14f ? Mathf.Lerp(.62f, 1, Mathf.Sin(y / .14f * Mathf.PI / 2)) : Mathf.Pow(1 - (y - .14f) / .86f, .72f);
            for (var j = 0; j <= m; j++) { var y = Mathf.Pow(j / (float)m, 1.3f); var r = R(y); var slope = (R(Mathf.Min(1, y + .01f)) - R(Mathf.Max(0, y - .01f))) / .02f * .12f; for (var i = 0; i <= n; i++) { var a = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a)); v.Add(d * r - Vector3.forward * y); no.Add((d + Vector3.forward * slope).normalized); u.Add(new(i / (float)n, y)); if (i < n && j < m) { var k = j * (n + 1) + i; t.AddRange(new[] { k, k + 1, k + n + 1, k + 1, k + n + 2, k + n + 1 }); } } }
            tube = new Mesh { name = "jet" }; tube.SetVertices(v); tube.SetNormals(no); tube.SetUVs(0, u); tube.SetTriangles(t, 0); tube.bounds = new Bounds(new(0, 0, -.5f), new(3, 3, 2));
            quad = new Mesh { name = "thump" }; quad.vertices = new Vector3[] { new(-1, -1), new(-1, 1), new(1, 1), new(1, -1) }; quad.uv = new Vector2[] { new(0, 0), new(0, 1), new(1, 1), new(1, 0) }; quad.colors = new[] { Color.white, Color.white, Color.white, Color.white }; quad.triangles = new[] { 0, 1, 2, 0, 2, 3 }; quad.RecalculateBounds();
            halo = new Texture2D(128, 128, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; for (var y = 0; y < 128; y++) for (var x = 0; x < 128; x++) { var r = new Vector2(x - 63.5f, y - 63.5f).magnitude / 64; halo.SetPixel(x, y, new(1, 1, 1, r > .99f ? 0 : Mathf.Exp(-Mathf.Pow((r - .78f) / .09f, 2)) + .18f * Mathf.Clamp01(1 - r))); } halo.Apply();
        }
        public static Nitro On(Vehicle v)
        {
            Shapes(); var o = new GameObject("Nitro") { layer = 8 }; o.transform.SetParent(v.transform, false); var me = o.AddComponent<Nitro>(); me.car = v; I = me; var s = v.spec; me.Pipes(new List<Vector3> { s.bike ? new(.17f, .42f, -s.length / 2 + .1f) : new(-.36f, .33f, -s.length / 2 - .06f), s.bike ? Vector3.zero : new(.36f, .33f, -s.length / 2 - .06f) });
            me.glow = new GameObject("burn light").AddComponent<Light>(); me.glow.transform.SetParent(o.transform, false); me.glow.transform.localPosition = new(0, .55f, -s.length / 2 - .7f); me.glow.type = LightType.Point; me.glow.range = 9; me.glow.intensity = 0; me.glow.shadows = LightShadows.None;
            for (var i = 0; i < 2; i++) { var t = new GameObject("lamp trail").AddComponent<TrailRenderer>(); t.transform.SetParent(o.transform, false); t.transform.localPosition = new((i * 2 - 1) * (s.bike ? .03f : s.width * .39f), s.bike ? .85f : .72f, -s.length / 2 - .02f); t.time = .26f; t.minVertexDistance = .25f; t.widthCurve = AnimationCurve.Linear(0, s.bike ? .07f : .10f, 1, 0); t.material = Fx.Mat("lamptrail", new Color(5, .35f, .25f, .75f), true); t.startColor = Color.white; t.endColor = new(1, 1, 1, 0); t.emitting = false; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; me.trails[i] = t; }
            var r = new GameObject("thump") { layer = 2 }; r.transform.SetParent(o.transform, false); r.transform.localPosition = new(0, .45f, -s.length / 2 - .25f); r.AddComponent<MeshFilter>().sharedMesh = quad; var q = r.AddComponent<MeshRenderer>(); me.ringMat = new Material(Resources.Load<Shader>("Shaders/PMWFx")); me.ringMat.SetTexture("_MainTex", halo); me.ringMat.SetFloat("_Dst", 1); q.sharedMaterial = me.ringMat; q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; me.ring = r.transform; r.SetActive(false); return me;
        }
        /// Where the gas comes out: read off the tips of whichever exhaust is fitted.
        public void Pipes(List<Vector3> at)
        {
            foreach (var j in jets) if (j.t) Destroy(j.t.gameObject); jets.Clear(); foreach (var p in at) { if (p == Vector3.zero) continue; var many = at.Count(q => q != Vector3.zero); var o = new GameObject("jet"); o.transform.SetParent(transform, false); o.transform.localPosition = p; var k = car.spec.bike ? .062f : many > 2 ? .055f : .078f; Material Layer(float inner) { var g = new GameObject(inner > 0 ? "core" : "flame") { layer = 8 }; g.transform.SetParent(o.transform, false); g.transform.localScale = inner > 0 ? new(.55f, .55f, .62f) : Vector3.one; g.AddComponent<MeshFilter>().sharedMesh = tube; var r = g.AddComponent<MeshRenderer>(); var m = new Material(Resources.Load<Shader>("Shaders/PMWNitro")); m.SetFloat("_Inner", inner); m.SetFloat("_Seed", Random.value * 9); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return m; } var outer = Layer(0); var hot = Layer(1); o.SetActive(false); jets.Add((o.transform, hot, outer, k)); } Tint(Hue);
        }
        public void Pipes(Transform kit)
        {
            var found = new List<Vector3>(); foreach (var f in kit.GetComponentsInChildren<MeshFilter>()) { if (!f.name.StartsWith("exh_") || !f.sharedMesh) continue; var side = f.name == "exh_side"; var v = f.sharedMesh.vertices; var back = v.Min(p => p.z); if (side) back = v.Min(p => p.z); var tips = v.Where(p => p.z < back + .035f).ToList(); tips.Sort((a, b) => a.x.CompareTo(b.x)); var from = 0; for (var i = 1; i <= tips.Count; i++) if (i == tips.Count || tips[i].x - tips[i - 1].x > .045f) { float x = 0, lo = 9, hi = -9; for (var k = from; k < i; k++) { x += tips[k].x; lo = Mathf.Min(lo, tips[k].y); hi = Mathf.Max(hi, tips[k].y); } var at = new Vector3(x / (i - from), (lo + hi) / 2, back - .01f); if (i - from > 3 && !found.Exists(q => (q - at).sqrMagnitude < .0036f)) found.Add(at); from = i; } }
            if (found.Count > 0) Pipes(found.OrderBy(p => p.z).Take(6).ToList());
        }
        public void Tint(Color c) { Hue = c; foreach (var j in jets) { j.outer.SetColor("_Color", new(c.r * 3.4f + .1f, c.g * 3.4f + .15f, c.b * 5.2f + .2f)); j.hot.SetColor("_Color", new(c.r * 5 + .6f, c.g * 5 + .8f, c.b * 7 + 1)); foreach (var m in new[] { j.hot, j.outer }) m.SetColor("_Hot", new(5 + c.r * 2, 5.4f + c.g * 2, 6 + c.b * 3)); } }
        public void Pop() { popAt = Time.time; }
        void LateUpdate()
        {
            if (!car) return; var on = car.nitroOn; var dt = Time.deltaTime; if (on && !was) { lit = Time.time; Game.I.Shake(.55f); } was = on; burn = Mathf.MoveTowards(burn, on ? 1 : 0, dt * (on ? 9 : 5.5f)); var pop = Mathf.Clamp01(1 - (Time.time - popAt) / .11f); var power = Mathf.Max(burn, pop * .8f); var first = Mathf.Exp(-(Time.time - lit) * 4.5f) * burn;
            foreach (var (t, hot, outer, k) in jets) { var show = power > .01f && !Menu.Shopping; if (t.gameObject.activeSelf != show) t.gameObject.SetActive(show); if (!show) continue; var beat = .9f + .2f * Mathf.PerlinNoise(Time.time * 31, k * 99 + t.localPosition.x * 7); var size = pop > burn ? .75f : 1; t.localScale = new(k * (1 + first * .55f) * beat, k * (1 + first * .55f) * beat, (pop > burn ? .32f : .82f + first * 1.0f) * beat * (.35f + .65f * power) * size); hot.SetFloat("_Power", power); outer.SetFloat("_Power", power); }
            glow.enabled = power > .02f; glow.color = Color.Lerp(Hue, Color.white, .3f); glow.intensity = power * (22 + 40 * first) * (.8f + .4f * Mathf.PerlinNoise(Time.time * 27, 3)); foreach (var t in trails) t.emitting = burn > .5f && car.speed > 14;
            var a = (Time.time - lit) / .32f; var r = a is > 0 and < 1 && Game.I.cam && !Menu.Open; if (ring.gameObject.activeSelf != r) ring.gameObject.SetActive(r); if (r) { ring.localScale = Vector3.one * Mathf.Lerp(.25f, 2.3f, 1 - (1 - a) * (1 - a)); ringMat.SetColor("_Color", new(Hue.r * 2 + .8f, Hue.g * 2 + .8f, Hue.b * 2 + 1, (1 - a) * .55f)); }
            Rush();
        }
        void Rush()
        {
            if (!rush) { var o = new GameObject("Rush"); Ui.Canvas(o, 4); rush = Ui.Fill(o.transform, "streaks").gameObject.AddComponent<RawImage>(); rush.raycastTarget = false; rush.texture = Texture2D.whiteTexture; rushMat = new Material(Resources.Load<Shader>("Shaders/PMWRush")); rush.material = rushMat; }
            var show = (burn > .01f || Time.time - lit < .5f) && !Menu.Open && !Title.Open; if (rush.enabled != show) rush.enabled = show; if (!show) return; rushMat.SetFloat("_Power", burn * Mathf.Clamp01(.35f + Mathf.Abs(car.speed) / 60)); rushMat.SetFloat("_Kick", Mathf.Clamp01((Time.time - lit) / .45f)); rushMat.SetFloat("_Clock", Time.time); rushMat.SetFloat("_Wide", Screen.width / (float)Mathf.Max(1, Screen.height)); rushMat.SetColor("_Tint", Color.Lerp(Hue, Color.white, .25f));
        }
    }
}
