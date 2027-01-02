using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// While a race with a route is on, every other way in or out is shut: a wall across the mouth of each road the route passes. It all goes when the race is over.
    /// Whoever still finds a way off is told once, then put back where he left.
    public static class Cordon
    {
        const int Layer = 13; class Shut { public Vector3 at, away; public float half; } static readonly List<Shut> all = new(); static GameObject root; static Course line; static Material red, white, lamp; static float off, lookAt; static bool told; static int was;
        public static bool On => root; public static int Count => all.Count; public static IEnumerable<(Vector3 at, Vector3 away, float half)> Walls { get { foreach (var s in all) yield return (s.at, s.away, s.half); } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { all.Clear(); root = null; line = null; red = white = lamp = glow = null; arrows = null; rails.Clear(); }
        public static void Close(Course c)
        {
            Open(); line = c; root = new GameObject("Cordon"); Physics.IgnoreLayerCollision(Layer, 9, true); off = 0; told = false; was = 0; if (!red) { red = Art.Plain("cordon red", new Color(.62f, .03f, .03f), .35f); white = Art.Plain("cordon white", new Color(.80f, .79f, .76f), .35f); lamp = Art.Plain("cordon lamp", new Color(1, .42f, .03f), .5f, 0, 3.2f); }
            foreach (var (at, away, half) in Island.I.Mouths(c)) Wall(at, away, half); if (!c.loop) Rails(c);
            Debug.Log($"[pmw] route closed: {all.Count} side roads shut");
        }
        public static void Open() { if (root) Object.Destroy(root); root = null; line = null; all.Clear(); foreach (var (m, _) in rails) if (m) { var f = m.GetComponent<MeshFilter>(); if (f) Object.Destroy(f.sharedMesh); } rails.Clear(); }
        /// Concrete blocks in red and white from wall to wall, lamps on top, and boards that point the way the race goes.
        static void Wall(Vector3 at, Vector3 away, float half)
        {
            away.y = 0; away.Normalize(); all.Add(new Shut { at = at, away = away, half = half }); var s = new Sheet(); var n = Mathf.Max(2, Mathf.CeilToInt(half * 2 / 2.1f)); var w = half * 2 / n; var turn = Quaternion.LookRotation(away); var right = turn * Vector3.right;
            for (var i = 0; i < n; i++)
            {
                var x = -half + (i + .5f) * w; var p = at + right * x; var y = Mathf.Max(0, Mathf.Min(1.2f, City.Height(p.x, p.z) - at.y)); var m = i % 2 == 0 ? red : white; s.Box(m, new(x - w / 2 + .02f, y - 1, -.30f), new(x + w / 2 - .02f, y + .38f, .30f)); s.Box(m, new(x - w / 2 + .02f, y + .38f, -.16f), new(x + w / 2 - .02f, y + 1.05f, .16f)); if (i % 2 == 0) s.Box(lamp, new(x - .09f, y + 1.05f, -.09f), new(x + .09f, y + 1.27f, .09f));
            }
            // Which way the race goes here, for the arrows.
            var k = 0; var best = 1e9f; for (var i = 0; i < line.n; i++) { var d = (line.p[i] - at).sqrMagnitude; if (d < best) { best = d; k = i; } } var go = Quaternion.Inverse(turn) * line.d[Mathf.Min(line.n - 1, k + 3)]; var boards = Mathf.Clamp(Mathf.RoundToInt(half / 3.2f), 1, 4);
            for (var i = 0; i < boards; i++) Forest.Chevron(s, new Vector3((i + .5f - boards / 2f) * half * 1.7f / boards, .1f, .24f), Vector3.back, go.x >= 0 ? Vector3.right : Vector3.left);
            var g = s.Build("shut road", root.transform); g.transform.SetPositionAndRotation(at, turn); var c = new GameObject("shut") { layer = Layer }; c.transform.SetParent(g.transform, false); var b = c.AddComponent<BoxCollider>(); b.center = new(0, 2.5f, 0); b.size = new(half * 2 + 1, 8, .7f); b.material = new PhysicsMaterial { dynamicFriction = .1f, staticFriction = .1f, bounciness = .15f, frictionCombine = PhysicsMaterialCombine.Minimum };
        }
        // ------------------------------------------------------------------ the light along the kerbs
        static Material glow; static Texture2D arrows; static readonly List<(GameObject g, Vector3 mid)> rails = new(); public static int RailCount => rails.Count;
        /// How far from the middle of the line the road ends at this point: in town it is the width of the street it runs along.
        static float Half(Course c, int k)
        {
            var p = c.p[k]; if (Island.Out(p.x, p.z) > 14) return c.wide[k] / 2; var t = City.I; var best = 7.5f; if (Mathf.Abs(c.d[k].z) > Mathf.Abs(c.d[k].x)) { var near = 1e9f; for (var i = 0; i < t.NX; i++) { var d = Mathf.Abs(t.rx[i] - p.x); if (d < near) { near = d; best = t.WidthX(i) / 2; } } } else { var near = 1e9f; for (var j = 0; j < t.NZ; j++) { var d = Mathf.Abs(t.rz[j] - p.z); if (d < near) { near = d; best = t.WidthZ(j) / 2; } } } return best;
        }
        /// A wall of light on both kerbs all along the route. You see through it, you slide along it, and behind it stand the lamp posts that used to end your race. Left open wherever the route itself comes through.
        static void Rails(Course c)
        {
            if (!arrows)
            {
                arrows = new Texture2D(128, 64, TextureFormat.RGBA32, true) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp }; for (var y = 0; y < 64; y++) for (var x = 0; x < 128; x++) { float v = (y + .5f) / 64, u = (x + .5f) / 128; var bend = Mathf.Repeat(u + Mathf.Abs(v - .5f) * .42f, 1); var arrow = Mathf.SmoothStep(0, 1, Mathf.Clamp01((.10f - Mathf.Abs(bend - .5f)) * 22)) * Mathf.Clamp01((.34f - Mathf.Abs(v - .5f)) * 14); var line = Mathf.Exp(-Mathf.Pow((v - .05f) / .035f, 2)) + .55f * Mathf.Exp(-Mathf.Pow((v - .95f) / .03f, 2)); arrows.SetPixel(x, y, new(1, 1, 1, Mathf.Clamp01(.055f * (1 - v) + .05f + arrow * .34f + line * .8f))); } arrows.Apply();
                glow = new Material(Resources.Load<Shader>("Shaders/PMWFx")) { name = "route light" }; glow.SetTexture("_MainTex", arrows); glow.SetColor("_Color", new Color(.35f, 1.35f, 1.7f, .62f)); glow.SetFloat("_Dst", 1);
            }
            var half = new float[c.n]; for (var k = 0; k < c.n; k++) half[k] = Half(c, k) + .55f; var skin = new PhysicsMaterial { dynamicFriction = 0, staticFriction = 0, bounciness = .05f, frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum };
            // Which bits of the route lie near each other, so that no wall ever stands across it.
            const float cell = 30; var grid = new Dictionary<(int, int), List<int>>(); (int, int) At(Vector3 p) => (Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.z / cell)); for (var k = 0; k < c.n; k++) { var q = At(c.p[k]); if (!grid.TryGetValue(q, out var l)) grid[q] = l = new(); l.Add(k); }
            bool Free(Vector3 p) { var (i, j) = At(p); for (var a = -1; a <= 1; a++) for (var b = -1; b <= 1; b++) if (grid.TryGetValue((i + a, j + b), out var l)) foreach (var k in l) if (Mathf.Abs(c.p[k].y - p.y) < 5 && Course.Flat(c.p[k], p) < half[k] - .25f) return false; return true; }
            foreach (var side in new[] { -1, 1 })
            {
                var run = new List<Vector3>(); var last = Vector3.zero; for (var k = 0; k < c.n; k++)
                {
                    var p = c.p[k] + c.Side(k) * (side * half[k]); var h = City.Height(p.x, p.z); p.y = Mathf.Abs(h - c.p[k].y) < 1.6f ? h : c.p[k].y; var step = run.Count > 0 ? p - last : c.d[k]; var ok = Free(p) && (run.Count == 0 || Vector3.Dot(step, c.d[k]) > .2f && Mathf.Abs(step.y) < 1.5f && step.sqrMagnitude < 120);
                    if (!ok) { Rail(run, side, skin); run.Clear(); if (!Free(p)) continue; } run.Add(p); last = p; if (run.Count >= 60) { Rail(run, side, skin); run.Clear(); run.Add(p); }
                }
                Rail(run, side, skin);
            }
        }
        static void Rail(List<Vector3> run, int side, PhysicsMaterial skin)
        {
            if (run.Count < 3) return; var n = run.Count; const float tall = 1.25f; var v = new List<Vector3>(); var u = new List<Vector2>(); var col = new List<Color>(); var ix = new List<int>(); var along = 0f; var mid = Vector3.zero;
            for (var k = 0; k < n; k++) { if (k > 0) along += Course.Flat(run[k], run[k - 1]); mid += run[k]; var end = Mathf.Clamp01(Mathf.Min(k, n - 1 - k) / 2f + .15f); var c = new Color(1, 1, 1, n >= 60 ? 1 : end); v.Add(run[k] + Vector3.up * .04f); v.Add(run[k] + Vector3.up * tall); u.Add(new(along / 4.2f, 0)); u.Add(new(along / 4.2f, 1)); col.Add(c); col.Add(c); if (k > 0) { var a = k * 2 - 2; ix.Add(a); ix.Add(a + 1); ix.Add(a + 3); ix.Add(a); ix.Add(a + 3); ix.Add(a + 2); } }
            var m = new Mesh { name = "route light" }; m.SetVertices(v); m.SetUVs(0, u); m.SetColors(col); m.SetTriangles(ix, 0); m.RecalculateBounds(); var g = new GameObject("route light"); g.transform.SetParent(root.transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = glow; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; rails.Add((g, mid / n));
            // What you slide along: one smooth face towards the road and a thick back, so nothing gets through at speed.
            var hv = new List<Vector3>(); var hi = new List<int>(); for (var k = 0; k < n; k++) { var f = run[Mathf.Min(n - 1, k + 1)] - run[Mathf.Max(0, k - 1)]; f.y = 0; f.Normalize(); var o = new Vector3(f.z, 0, -f.x) * (side * .9f); hv.Add(run[k] + Vector3.down * .6f); hv.Add(run[k] + Vector3.up * 5); hv.Add(run[k] + o + Vector3.up * 5); hv.Add(run[k] + o + Vector3.down * .6f); if (k == 0) continue; var a = k * 4 - 4; void Q(int p, int q, int s_, int t) { if (side < 0) { hi.Add(p); hi.Add(q); hi.Add(s_); hi.Add(p); hi.Add(s_); hi.Add(t); } else { hi.Add(p); hi.Add(s_); hi.Add(q); hi.Add(p); hi.Add(t); hi.Add(s_); } } Q(a, a + 1, a + 5, a + 4); Q(a + 1, a + 2, a + 6, a + 5); Q(a + 2, a + 3, a + 7, a + 6); }
            var w = new Mesh { name = "route wall" }; w.SetVertices(hv); w.SetTriangles(hi, 0); w.RecalculateBounds(); var s = new GameObject("route wall") { layer = Layer }; s.transform.SetParent(root.transform, false); var b = s.AddComponent<MeshCollider>(); b.sharedMesh = w; b.sharedMaterial = skin;
        }
        /// The arrows run the way the race goes, and only the stretch round you is drawn.
        static void Shine(Vector3 me) { foreach (var (g, mid) in rails) { var on = (mid - me).sqrMagnitude < 420 * 420; if (g.activeSelf != on) g.SetActive(on); } }

        /// For traffic: a driver coming up to a shut road from outside waits; anything about to drive out through one is taken off the road where nobody sees it.
        public static bool Ahead(Vector3 at, Vector3 f, float reach, out bool leaving) { leaving = false; foreach (var s in all) { var o = s.at - at; if (o.sqrMagnitude > 1600) continue; var z = Vector3.Dot(o, s.away); var go = Vector3.Dot(f, s.away); if (Mathf.Abs(go) < .4f || z * go < 0 || Mathf.Abs(z) > reach || Mathf.Abs(Vector3.Dot(o, new Vector3(s.away.z, 0, -s.away.x))) > s.half + 2) continue; leaving = go > 0; return true; } return false; }
        /// Called all through the race.
        public static void Watch(int mine, bool racing)
        {
            if (!On || Time.time < lookAt) return; lookAt = Time.time + .2f; var p = Game.I.player; var me = p.transform.position; Shine(me); if (!racing) { was = mine; off = 0; return; } var best = 1e9f; var at = was; for (var i = Mathf.Max(0, was - 30); i < Mathf.Min(line.n, was + 60); i++) { var d = Course.Flat(line.p[i], me); if (d < best) { best = d; at = i; } }
            if (best < line.wide[at] / 2 + 20) { was = at; off = 0; told = false; return; } off += .2f; if (off > .8f && !told) { told = true; Game.I.hud.Say("Stay on the route"); Sound.Play("tick", 1); } if (off < 3.4f) return;
            off = 0; told = false; p.Place(line.p[was] + Vector3.up * .5f, Quaternion.LookRotation(line.d[was]), 0); Game.I.hud.Say("Back on the route"); Sound.Play("stamp", .7f);
        }
    }
}
