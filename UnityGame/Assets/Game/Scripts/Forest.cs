using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace PMW
{
    /// The woods round the forest, lake and ridge trails. Trees near you are whole models, further off simpler ones, and past that the pictures the island already has.
    /// Everything is drawn in batches straight from lists: no game object per tree, nothing made while you drive. What grows underneath is worked out square by square as you come near.
    public class Forest : MonoBehaviour
    {
        /// Air thickens a little among the trees.
        public static float Mist { get { var c = Camera.main; if (!c) return 0; var p = c.transform.position; mist = Mathf.Lerp(mist, Deep(p.x, p.z), 1 - Mathf.Exp(-Time.deltaTime)); return mist; } } static float mist; public static Forest I; public const float Near = 34, Mid = 74, Far = 124; public const int Mud = 11; static byte[] deep; static int nx, nz; static float x0, z0, step;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; deep = null; Lit.Clear(); }
        public static void Load(int w, int h, float x, float z, float s) { var t = Resources.Load<TextAsset>("World/forest"); deep = t ? t.bytes : null; nx = w; nz = h; x0 = x; z0 = z; step = s; }
        /// How deep in the woods a place is, 0 to 1.
        public static float Deep(float x, float z) { if (deep == null) return 0; float u = (x - x0) / step, v = (z - z0) / step; int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v); if (i < 0 || j < 0 || i >= nx - 1 || j >= nz - 1) return 0; u -= i; v -= j; var k = j * nx + i; return Mathf.Lerp(Mathf.Lerp(deep[k], deep[k + 1], u), Mathf.Lerp(deep[k + nx], deep[k + nx + 1], u), v) / 255f; }
        static Texture2D mask; public static Texture2D Mask { get { if (mask || deep == null) return mask; mask = new Texture2D(nx, nz, TextureFormat.R8, false, true) { name = "woods", wrapMode = TextureWrapMode.Clamp }; mask.LoadRawTextureData(deep); mask.Apply(false, true); return mask; } }
        /// Ground that turns to fallen leaves under the trees.
        public static void Floor(Material m) { if (!Mask) return; m.SetTexture("_Height", Art.Tex("forest_floor")); m.SetTexture("_Glow", Mask); m.SetVector("_WoodST", new Vector4(1 / (step * nx), 1 / (step * nz), (-x0 + step / 2) / (step * nx), (-z0 + step / 2) / (step * nz))); }

        // ------------------------------------------------------------------ the roads through it
        public const int Gate = 44; public static bool Wood(Island.Road r) => r.kind == 0 && r.name is "forest trail" or "lake trail" or "ridge trail";
        /// A stretch where the rail is raw planks with hazard stripes: that one breaks, and there is open ground behind it. Gives the side, or 0.
        public static int Loose(Island.Road r, int k) { var j = k - r.start - Gate / 2; if (j < 0 || k > r.start + r.count - 8) return 0; var n = j % Gate; return n < 2 ? (j / Gate) % 2 == 1 ? 1 : -1 : 0; }
        static Material timber, raw, steel, shine, warn; public static Material Timber => timber ? timber : timber = Art.Surface("timber", new Color(.50f, .40f, .31f), 1, .12f, 1); public static Material Raw => raw ? raw : raw = Art.Surface("timber", new Color(1.12f, .98f, .78f), 1, .18f, .7f); public static Material Steel => steel ? steel : steel = Art.Plain("bracket", new Color(.34f, .35f, .37f), .6f, .8f); public static Material Shine => shine ? shine : shine = Art.Plain("reflector", new Color(1, .12f, .05f), .7f, 0, .9f); public static Material Warn => warn ? warn : warn = Art.Plain("hazard", new Color(1, .76f, .05f), .45f);
        static void Bar(Sheet s, Material m, Vector3 a, Vector3 b, float tall, float thick) { var f = (b - a).normalized; var r = Vector3.Cross(Vector3.up, f).normalized * (thick / 2); var u = Vector3.up * (tall / 2); var l = Vector3.Distance(a, b); Vector2 T(float x, float y) => new(y, x); void Q(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float h) => s.Quad(m, p0, p1, p2, p3, T(0, 0), T(0, h), T(l, h), T(l, 0)); Q(a - r - u, a - r + u, b - r + u, b - r - u, tall); Q(b + r - u, b + r + u, a + r + u, a + r - u, tall); Q(a - r + u, a + r + u, b + r + u, b - r + u, thick); Q(a + r - u, a - r - u, b - r - u, b + r - u, thick); s.Quad(m, a + r - u, a + r + u, a - r + u, a - r - u); s.Quad(m, b - r - u, b - r + u, b + r + u, b + r - u); }
        static void Stake(Sheet s, Material m, Vector3 p, Vector3 f, float tall, float half) { var r = Vector3.Cross(Vector3.up, f).normalized * half; f = f.normalized * half; Vector3 d = Vector3.down * .5f, u = Vector3.up * tall; Vector3 a = p - r - f, b = p + r - f, c = p + r + f, e = p - r + f; void Q(Vector3 g, Vector3 h) => s.Quad(m, g + d, g + u, h + u, h + d, new(0, 0), new(0, tall + .5f), new(half * 2, tall + .5f), new(half * 2, 0)); Q(a, b); Q(b, c); Q(c, e); Q(e, a); s.Quad(m, a + u, e + u, c + u, b + u); }
        /// One length of the solid rail: heavy dark timber, steel brackets and a red reflector.
        public static void Rail(Sheet s, Vector3 a, Vector3 b, Vector3 inward) { Bar(s, Timber, a + Vector3.up * .42f, b + Vector3.up * .42f, .24f, .09f); Bar(s, Timber, a + Vector3.up * .84f, b + Vector3.up * .84f, .24f, .09f); for (var i = 0; i < 3; i++) { var p = Vector3.Lerp(a, b, i / 3f) - inward * .13f; var f = b - a; Stake(s, Timber, p, f, 1.08f, .085f); var q = p + inward * .19f; if (i == 0) { s.Quad(Shine, q + Vector3.up * .78f - f.normalized * .05f, q + Vector3.up * .90f - f.normalized * .05f, q + Vector3.up * .90f + f.normalized * .05f, q + Vector3.up * .78f + f.normalized * .05f); s.Quad(Shine, q + Vector3.up * .78f + f.normalized * .05f, q + Vector3.up * .90f + f.normalized * .05f, q + Vector3.up * .90f - f.normalized * .05f, q + Vector3.up * .78f - f.normalized * .05f); } } }

        static Material amber, board; static Material Amber => amber ? amber : amber = Art.Plain("trail lantern", new Color(1, .58f, .16f), .5f, 0, 2.2f); static Material Board => board ? board : board = Art.Plain("trail board", new Color(.05f, .05f, .06f), .5f);
        /// Where the lanterns hang, for the lights that follow you at night.
        public static readonly HashSet<Vector3> Lit = new(); public static void Lanterns(Vector3 p, float reach, List<(Vector3 at, float d)> found) { foreach (var q in Lit) { var d = (q - p).sqrMagnitude; if (d < reach * reach) found.Add((q, Mathf.Sqrt(d))); } }
        /// A lantern on a tall post: one every few lengths, left and right in turn, so the road can be read far ahead in mist and at night.
        public static void Lantern(Sheet s, Vector3 p, Vector3 along, Vector3 inward)
        {
            along.y = 0; along.Normalize(); Stake(s, Timber, p - inward * .16f, along, 2.15f, .075f); var arm = p + Vector3.up * 2.02f; Bar(s, Timber, arm - inward * .2f, arm + inward * .42f, .09f, .07f); var c = arm + inward * .36f - Vector3.up * .30f; Box(s, Amber, c, along, inward, .085f, .13f); Box(s, Steel, c + Vector3.up * .155f, along, inward, .115f, .025f); Box(s, Steel, c - Vector3.up * .15f, along, inward, .10f, .02f);
        }
        static void Box(Sheet s, Material m, Vector3 c, Vector3 f, Vector3 r, float half, float tall) { f *= half; r *= half; var u = Vector3.up * tall; void Q(Vector3 a, Vector3 b) { s.Quad(m, c + a - u, c + a + u, c + b + u, c + b - u); } if (Vector3.Dot(Vector3.Cross(f, r), Vector3.up) < 0) r = -r; Q(-r - f, r - f); Q(r - f, r + f); Q(r + f, -r + f); Q(-r + f, -r - f); s.Quad(m, c + u - r - f, c + u - r + f, c + u + r + f, c + u + r - f); }
        /// A board on the outside of a bend, its arrows pointing the way the road goes.
        public static void Chevron(Sheet s, Vector3 p, Vector3 face, Vector3 go)
        {
            face.y = 0; face.Normalize(); go = Vector3.Cross(Vector3.up, face) * Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, face), go)); Stake(s, Timber, p - go * .62f - face * .07f, go, 1.75f, .06f); Stake(s, Timber, p + go * .62f - face * .07f, go, 1.75f, .06f); var c = p + Vector3.up * 1.45f; void Quad(Material m, Vector3 a, Vector3 b, Vector3 d, Vector3 e) { s.Quad(m, a, b, d, e); s.Quad(m, e, d, b, a); }
            Quad(Board, c - go * .85f - Vector3.up * .28f, c - go * .85f + Vector3.up * .28f, c + go * .85f + Vector3.up * .28f, c + go * .85f - Vector3.up * .28f); var o = face * .02f; for (var i = 0; i < 3; i++) { var x = c + go * (-.56f + i * .5f) + o; Quad(Glowing, x - go * .14f + Vector3.up * .22f, x + go * .06f + Vector3.up * .22f, x + go * .24f, x + go * .04f); Quad(Glowing, x + go * .04f, x + go * .24f, x + go * .06f - Vector3.up * .22f, x - go * .14f - Vector3.up * .22f); }
        }
        static Material glowing; static Material Glowing => glowing ? glowing : glowing = Art.Plain("trail arrow", new Color(1, .72f, .05f), .5f, 0, .55f);
        /// The old fire watch tower: higher than any tree, a warm light at the top, to steer by from the start of the trail.
        public void Tower(Vector3 at)
        {
            var s = new Sheet(); const float tall = 31; float Half(float h) => Mathf.Lerp(3.1f, 1.75f, h / tall); Vector3 C(int i, float h) { var w = Half(h); return at + new Vector3(i is 0 or 3 ? -w : w, h, i < 2 ? -w : w); } for (var i = 0; i < 4; i++) { Bar(s, Timber, C(i, -1.5f), C(i, tall), .30f, .30f); Beam(s, C(i, -1.5f), C(i, tall)); for (var n = 0; n < 7; n++) { float a = n * tall / 7, b = (n + 1) * tall / 7; Bar(s, Timber, C(i, b), C((i + 1) % 4, b), .2f, .12f); Beam(s, C(i, a), C((i + 1) % 4, b), .08f); Beam(s, C((i + 1) % 4, a), C(i, b), .08f); } }
            var top = at + Vector3.up * tall; void Deck(float y, float half, float thick, Material m) => Box(s, m, top + Vector3.up * y, Vector3.forward, Vector3.right, half, thick); Deck(.1f, 2.7f, .1f, Timber); for (var i = 0; i < 4; i++) { Vector3 P(int q, float y, float w) => top + new Vector3(q is 0 or 3 ? -w : w, y, q < 2 ? -w : w); Bar(s, Timber, P(i, 1.15f, 2.6f), P((i + 1) % 4, 1.15f, 2.6f), .1f, .07f); Bar(s, Timber, P(i, .65f, 2.6f), P((i + 1) % 4, .65f, 2.6f), .1f, .07f); Stake(s, Timber, P(i, .2f, 2.6f), Vector3.forward, 1, .06f); Stake(s, Timber, P(i, .2f, 1.7f), Vector3.forward, 2.7f, .09f); Bar(s, Timber, P(i, .75f, 1.7f), P((i + 1) % 4, .75f, 1.7f), 1.1f, .08f); Bar(s, Timber, P(i, 2.75f, 1.7f), P((i + 1) % 4, 2.75f, 1.7f), .35f, .08f); Vector3 a = P(i, 2.9f, 2.5f), b = P((i + 1) % 4, 2.9f, 2.5f), peak = top + Vector3.up * 4.6f; s.Quad(Timber, a, peak, peak, b); s.Quad(Timber, b, peak, peak, a); }
            Box(s, Amber, top + Vector3.up * 1.9f, Vector3.forward, Vector3.right, .5f, .55f); var g = s.Build("watch tower", transform); Reach.Add(g, 1500, 0); var l = new GameObject("beacon").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.position = top + Vector3.up * 1.9f; l.type = LightType.Point; l.range = 26; l.intensity = 30; l.color = new Color(1, .62f, .25f); l.shadows = LightShadows.None; var body = new GameObject("tower solid"); body.transform.SetParent(transform, false); body.transform.position = at + Vector3.up * 3; body.AddComponent<BoxCollider>().size = new(6.4f, 8, 6.4f);
        }
        static void Beam(Sheet s, Vector3 a, Vector3 b, float half = .15f) { var f = (b - a).normalized; var r = Vector3.Cross(f, Mathf.Abs(f.y) > .9f ? Vector3.forward : Vector3.up).normalized * half; var u = Vector3.Cross(r, f).normalized * half; void Q(Vector3 p, Vector3 q) { s.Quad(Timber, a + p, b + p, b + q, a + q, new(0, 0), new(0, Vector3.Distance(a, b)), new(half * 2, Vector3.Distance(a, b)), new(half * 2, 0)); s.Quad(Timber, a + q, b + q, b + p, a + p); } Q(r + u, r - u); Q(r - u, -r - u); Q(-r - u, -r + u); Q(-r + u, r + u); }
        ParticleSystem drift;
        /// Leaves coming down and blowing past: they show the wind when you are still and your speed when you are not.
        void Drifting(Camera cam, float woods) { if (!drift) drift = Fx.Drift(); var p = Game.I.player; var v = p ? p.rb.linearVelocity : Vector3.zero; drift.transform.position = cam.transform.position + new Vector3(v.x, 0, v.z) * .9f + cam.transform.forward * 9 + Vector3.up * 5; var e = drift.emission; e.rateOverTime = woods < .1f || Options.Quality == 0 ? 0 : woods * (16 + v.magnitude * .9f); }
        class Weak { public Vector3 a, b, inward; public GameObject whole, still; public bool down; public readonly List<Rigidbody> bits = new(); public readonly List<(Vector3 p, Quaternion r)> home = new(); } readonly List<Weak> weak = new(); public static IEnumerable<Vector3> Gates { get { if (I) foreach (var w in I.weak) yield return (w.a + w.b) / 2; } }
        public void Breaks(Vector3 a, Vector3 b, Vector3 inward)
        {
            var w = new Weak { a = a, b = b, inward = inward, whole = new GameObject("loose rail") }; w.whole.transform.SetParent(transform, false); weak.Add(w); var f = (b - a).normalized; var len = Vector3.Distance(a, b); var turn = Quaternion.LookRotation(f); var mid = (a + b) / 2;
            void Bit(System.Action<Sheet> draw, Vector3 at, Vector3 size, float mass) { var s = new Sheet(); draw(s); var g = s.Build("plank", w.whole.transform); g.layer = 2; g.transform.SetPositionAndRotation(at, turn); var c = g.AddComponent<BoxCollider>(); c.size = size; c.enabled = false; var rb = g.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.mass = mass; rb.interpolation = RigidbodyInterpolation.Interpolate; w.bits.Add(rb); w.home.Add((at, turn)); g.SetActive(false); }
            for (var half = 0; half < 2; half++) for (var n = 0; n < 2; n++) { var l = len / 2; var at = Vector3.Lerp(a, b, half == 0 ? .25f : .75f) + Vector3.up * (.45f + n * .42f); Bit(s => { Bar(s, Raw, new(0, 0, -l / 2), new(0, 0, l / 2), .26f, .05f); for (var q = -l / 2 + .25f; q < l / 2 - .2f; q += .62f) foreach (var x in new[] { -.029f, .029f }) { float e = x > 0 ? 1 : -1; Vector3 p0 = new(x, -.13f, q), p1 = new(x, .13f, q + .16f), p2 = new(x, .13f, q + .42f), p3 = new(x, -.13f, q + .26f); if (e < 0) s.Quad(Warn, p3, p2, p1, p0); else s.Quad(Warn, p0, p1, p2, p3); } }, at, new(.06f, .26f, l), 9); }
            for (var i = 0; i < 3; i++) { var p = Vector3.Lerp(a, b, i * .5f) - inward * .08f; Bit(s => Stake(s, Raw, Vector3.zero, Vector3.forward, .55f, .05f), p + Vector3.up * .5f, new(.1f, 1f, .1f), 6); }
            w.still = One(w); Reach.Add(w.still, 0, 330);
        }
        /// While it stands a gap rail is one thing to draw, not seven; the planks only come apart when it is hit.
        GameObject One(Weak w)
        {
            var by = new Dictionary<Material, List<CombineInstance>>(); foreach (var b in w.bits) { var f = b.GetComponent<MeshFilter>(); var m = b.GetComponent<MeshRenderer>().sharedMaterials; for (var k = 0; k < m.Length; k++) { if (!by.TryGetValue(m[k], out var l)) by[m[k]] = l = new(); l.Add(new CombineInstance { mesh = f.sharedMesh, subMeshIndex = k, transform = b.transform.localToWorldMatrix }); } }
            var parts = new List<CombineInstance>(); var mats = new List<Material>(); foreach (var (m, l) in by) { var q = new Mesh(); q.CombineMeshes(l.ToArray(), true, true); parts.Add(new CombineInstance { mesh = q, transform = Matrix4x4.identity }); mats.Add(m); } var all = new Mesh { name = "gap rail" }; all.CombineMeshes(parts.ToArray(), false, true); foreach (var q in parts) Destroy(q.mesh);
            var g = new GameObject("gap rail"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = all; g.AddComponent<MeshRenderer>().sharedMaterials = mats.ToArray(); return g;
        }
        void FixedUpdate()
        {
            var g = Game.I; if (!g || !g.player) return; var p = g.player; var at = p.rb.position; var v = p.rb.linearVelocity;
            foreach (var w in weak)
            {
                var c = (w.a + w.b) / 2; var far = (c - at).sqrMagnitude; if (w.down) { if (far > 220 * 220) Mend(w); continue; } if (far > 900) continue; var f = (w.b - w.a); var len = f.magnitude; f /= len; var o = at - w.a; var s = Vector3.Dot(o, f); var out_ = Vector3.Dot(o, w.inward); var half = Mathf.Abs(Vector3.Dot(p.transform.forward, w.inward)) * p.spec.length / 2 + Mathf.Abs(Vector3.Dot(p.transform.right, w.inward)) * p.spec.width / 2; var closing = Vector3.Dot(v, w.inward) * -Mathf.Sign(out_); if (s < -.8f || s > len + .8f || Mathf.Abs(out_) > half + Mathf.Max(0, closing) * .03f || Mathf.Abs(o.y) > 3) continue;
                if (closing < 4) { if (closing > 0) p.rb.linearVelocity -= w.inward * (Vector3.Dot(v, w.inward)); continue; } Smash(w, p, closing);
            }
        }
        void Smash(Weak w, Vehicle p, float hard)
        {
            w.down = true; w.still.SetActive(false); foreach (var b in w.bits) b.gameObject.SetActive(true); var v = p.rb.linearVelocity; var hit = p.rb.position + v.normalized * p.spec.length * .5f; for (var i = 0; i < w.bits.Count; i++) { var b = w.bits[i]; b.isKinematic = false; b.GetComponent<Collider>().enabled = true; var near = Mathf.Clamp01(1.3f - Vector3.Distance(b.position, hit) / 7); b.linearVelocity = v * (.35f + .65f * near) * Random.Range(.7f, 1.15f) + Vector3.up * Random.Range(1.5f, 5.5f) * (.4f + near) + Random.insideUnitSphere * 2; b.angularVelocity = Random.insideUnitSphere * (4 + hard * .5f); }
            p.rb.linearVelocity = v * .93f; p.health = Mathf.Max(0, p.health - hard * .0008f); Game.I.Shake(.45f); Sound.Play("tree", .8f, Random.Range(1.25f, 1.5f), hit); Sound.Hit(hit, hard * .35f); Fx.Leaves(hit + Vector3.up, 24); Stunts.Broke("GATE SMASHED", 100); Police.Breaker(hit + v.normalized * 2, .5f, "GATE");
        }
        void Mend(Weak w) { w.down = false; for (var i = 0; i < w.bits.Count; i++) { var b = w.bits[i]; if (!b.isKinematic) { b.linearVelocity = b.angularVelocity = Vector3.zero; b.isKinematic = true; } b.GetComponent<Collider>().enabled = false; b.transform.SetPositionAndRotation(w.home[i].p, w.home[i].r); b.gameObject.SetActive(false); } w.still.SetActive(true); }

        // ------------------------------------------------------------------ drawing
        class Batch { public Mesh mesh; public Material[] mats; public ShadowCastingMode shade; public readonly Matrix4x4[] at = new Matrix4x4[1023]; public readonly float[] far = new float[1023]; public int n; public Bounds box; }
        readonly Batch[,] tree = new Batch[3, 3]; readonly Batch[] under = new Batch[6]; static readonly string[] Trees = { "forest_pine", "forest_oak", "forest_beech" }, Small = { "forest_fern", "forest_tuft", "forest_bush", "forest_rock", "forest_log", "forest_stump" };
        readonly Dictionary<(int, int), List<int>> cells = new(); const float Cell = 32; struct Thing { public byte kind; public Matrix4x4 m; public Vector3 p; public float size; } readonly Dictionary<(int, int), List<Thing>> floor = new(); readonly Queue<(int, int)> old = new(); readonly Plane[] view = new Plane[6]; readonly List<BoxCollider> solid = new(); readonly List<(float d, Thing t)> close = new(); float solidAt; readonly Transform[] shafts = new Transform[9]; Material shaft; public static int Drawn;
        static Batch Make(string id, ShadowCastingMode s) { var p = Art.Load(id).parts[0]; foreach (var m in p.materials) m.enableInstancing = true; return new Batch { mesh = p.mesh, mats = p.materials, shade = s, box = p.mesh.bounds }; }
        void Awake()
        {
            I = this; for (var k = 0; k < 3; k++) { tree[k, 0] = Make(Trees[k], ShadowCastingMode.Off); tree[k, 1] = Make(Trees[k] + "_far", ShadowCastingMode.On); tree[k, 2] = Make(Trees[k] + "_far", ShadowCastingMode.Off); } for (var k = 0; k < 6; k++) under[k] = Make(Small[k], k > 2 ? ShadowCastingMode.On : ShadowCastingMode.Off);
            for (var i = 0; i < 14; i++) { var g = new GameObject("forest solid"); g.transform.SetParent(transform, false); var c = g.AddComponent<BoxCollider>(); g.SetActive(false); solid.Add(c); }
            shaft = new Material(Resources.Load<Shader>("Shaders/PMWFx")) { name = "sun shaft" }; shaft.SetFloat("_Dst", 1); var t = new Texture2D(64, 128, TextureFormat.RGBA32, true); for (var y = 0; y < 128; y++) for (var x = 0; x < 64; x++) { var u = (x - 31.5f) / 32; var v = y / 127f; var a = Mathf.Pow(Mathf.Clamp01(1 - u * u), 2) * Mathf.SmoothStep(0, 1, v * 2.2f) * Mathf.SmoothStep(0, 1, (1 - v) * 4) * (.75f + .25f * Mathf.Sin(u * 9 + 1)); t.SetPixel(x, y, new Color(1, 1, 1, a)); } t.Apply(); shaft.SetTexture("_MainTex", t);
            for (var i = 0; i < shafts.Length; i++) { var g = GameObject.CreatePrimitive(PrimitiveType.Quad); DestroyImmediate(g.GetComponent<Collider>()); g.name = "shaft"; g.transform.SetParent(transform, false); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = shaft; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; g.SetActive(false); shafts[i] = g.transform; }
        }
        public void Grow(int count) { for (var k = 0; k < count; k++) { if (Island.Kind(k) < 3) continue; var p = Island.Tree(k); var c = (Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell)); if (!cells.TryGetValue(c, out var l)) cells[c] = l = new(); l.Add(k); } }
        bool Seen(Vector3 c, float r) { for (var i = 0; i < 5; i++) if (view[i].GetDistanceToPoint(c) < -r) return false; return true; }
        static uint Hash(int a, int b, int c) { var h = (uint)(a * 374761393 + b * 668265263 + c * 1274126177); h = (h ^ h >> 13) * 1274126177; return h ^ h >> 16; }
        /// Ferns, grass, bushes, rocks, logs and stumps of one square, always the same ones.
        List<Thing> Floor(int cx, int cz)
        {
            if (floor.TryGetValue((cx, cz), out var l)) return l; l = new List<Thing>(160); floor[(cx, cz)] = l; old.Enqueue((cx, cz)); if (old.Count > 60) floor.Remove(old.Dequeue());
            for (var n = 0; n < 210; n++)
            {
                var h = Hash(cx, cz, n); float a = (h & 1023) / 1023f, b = (h >> 10 & 1023) / 1023f, c = (h >> 20 & 1023) / 1023f; var x = (cx + a) * Cell; var z = (cz + b) * Cell; var d = Deep(x, z); if (d < .12f || c > d * 1.5f + .15f) continue; var h2 = Hash(n, cx, cz + 77); var pick = (h2 & 255) / 255f; var kind = pick < .40f ? 0 : pick < .74f ? 1 : pick < .84f ? 2 : pick < .935f ? 3 : pick < .965f ? 4 : 5; var away = Island.Clear(x, z); if (away < (kind > 2 ? 3.4f : 1.9f)) continue;
                var s = ((h2 >> 8 & 255) / 255f * .8f + .65f) * (kind == 3 ? .55f + c * .9f : 1); var turn = (h2 >> 16 & 1023) / 1023f * 360; var y = Island.Height(x, z); var up = Vector3.up; if (kind > 2) { up = new Vector3(Island.Height(x - 1, z) - Island.Height(x + 1, z), 2, Island.Height(x, z - 1) - Island.Height(x, z + 1)).normalized; } var p = new Vector3(x, y - (kind == 3 ? .12f : .03f), z); l.Add(new Thing { kind = (byte)kind, p = p, size = s, m = Matrix4x4.TRS(p, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, turn, 0), Vector3.one * s) });
            }
            return l;
        }
        void LateUpdate()
        {
            Drawn = 0; var cam = Camera.main; if (!cam || Menu.Shopping) return; var me = cam.transform.position; var woods = Deep(me.x, me.z); Shader.SetGlobalFloat("_Woods", woods); if (Island.Out(me.x, me.z) < 20) { foreach (var q in shafts) if (q.gameObject.activeSelf) q.gameObject.SetActive(false); if (drift) { var e = drift.emission; e.rateOverTime = 0; } return; }
            GeometryUtility.CalculateFrustumPlanes(cam, view); foreach (var b in tree) b.n = 0; foreach (var b in under) b.n = 0; int cx = Mathf.FloorToInt(me.x / Cell), cz = Mathf.FloorToInt(me.z / Cell), reach = Mathf.CeilToInt(Far / Cell);
            for (var i = cx - reach; i <= cx + reach; i++) for (var j = cz - reach; j <= cz + reach; j++)
            {
                if (!cells.TryGetValue((i, j), out var l)) continue; var mid = new Vector3((i + .5f) * Cell, me.y, (j + .5f) * Cell); if ((new Vector2(mid.x - me.x, mid.z - me.z)).magnitude > Far + 24) continue;
                foreach (var k in l)
                {
                    var p = Island.Tree(k); float x = p.x - me.x, z = p.z - me.z, d = x * x + z * z; if (d > Far * Far) continue; Island.Shape(k, out var kind, out var size, out var turn); var lod = d < Near * Near ? 0 : d < Mid * Mid ? 1 : 2; if (!Seen(p + Vector3.up * (8 * size), (lod < 2 ? 16 : 11) * size) || Island.I.Gone(k)) continue; var b = tree[kind - 3, lod]; if (b.n < 1023) { b.far[b.n] = d; b.at[b.n++] = Matrix4x4.TRS(p, Quaternion.Euler(0, turn, 0), new Vector3(size, size * (.92f + turn % 7 * .03f), size)); }
                }
            }
            const float low = 52; var r2 = Mathf.CeilToInt(low / Cell); for (var i = cx - r2; i <= cx + r2; i++) for (var j = cz - r2; j <= cz + r2; j++)
            {
                var px = Mathf.Clamp(me.x, i * Cell, (i + 1) * Cell) - me.x; var pz = Mathf.Clamp(me.z, j * Cell, (j + 1) * Cell) - me.z; if (px * px + pz * pz > low * low || Deep((i + .5f) * Cell, (j + .5f) * Cell) < .05f) continue;
                foreach (var t in Floor(i, j)) { var d = Mathf.Sqrt((t.p.x - me.x) * (t.p.x - me.x) + (t.p.z - me.z) * (t.p.z - me.z)); if (d > low || !Seen(t.p, 2.5f)) continue; var b = under[t.kind]; if (b.n >= 1023) continue; var g = Mathf.Clamp01((low - d) / 9); var m = t.m; if (g < 1) for (var c = 0; c < 3; c++) m.SetColumn(c, m.GetColumn(c) * g); b.at[b.n++] = m; }      // they rise out of the ground rather than pop up
            }
            for (var k = 0; k < 3; k++) for (var q = 0; q < 3; q++) if ((Hide & 1 << q) == 0) { var b = tree[k, q]; if (b.n > 1) System.Array.Sort(b.far, b.at, 0, b.n); Draw(b); if (q == 0 && b.n > 0 && (Hide & 16) == 0) Shade(b, tree[k, 1]); } if ((Hide & 8) == 0) foreach (var b in under) Draw(b); if (Time.time > solidAt) { solidAt = Time.time + .2f; Solids(); } Shafts(cam, me, woods); Drifting(cam, woods);
        }
        /// For measuring: 1 near trees, 2 middle, 4 far, 8 undergrowth, 16 their shadows.
        public static int Hide; void OnEnable() => RenderPipelineManager.beginCameraRendering += Step; void OnDisable() => RenderPipelineManager.beginCameraRendering -= Step;
        /// Only your own view swaps the pictures of trees for real ones; the mirror and the reflections keep the pictures all the way in.
        void Step(ScriptableRenderContext c, Camera cam) => Shader.SetGlobalFloat("_CardNear", cam == Camera.main ? Far - 7 : 0);
        void Draw(Batch b) { if (b.n == 0) return; Drawn += b.n; var rp = new RenderParams { camera = Camera.main, layer = 0, renderingLayerMask = 1, shadowCastingMode = (Hide & 16) != 0 ? ShadowCastingMode.Off : b.shade, receiveShadows = true, worldBounds = new Bounds(Camera.main.transform.position, Vector3.one * 320) }; for (var k = 0; k < b.mats.Length; k++) { rp.material = b.mats[k]; Graphics.RenderMeshInstanced(rp, b.mesh, k, b.at, b.n); } }
        /// Near trees throw the shadow of their simpler selves.
        void Shade(Batch where, Batch shape) { var rp = new RenderParams { camera = Camera.main, layer = 0, renderingLayerMask = 1, shadowCastingMode = ShadowCastingMode.ShadowsOnly, worldBounds = new Bounds(Camera.main.transform.position, Vector3.one * 320) }; for (var k = 0; k < shape.mats.Length; k++) { rp.material = shape.mats[k]; Graphics.RenderMeshInstanced(rp, shape.mesh, k, where.at, where.n); } }
        /// The rocks, logs and stumps you could actually hit are solid.
        void Solids()
        {
            close.Clear(); var g = Game.I; if (g && g.player) { var me = g.player.transform.position; int cx = Mathf.FloorToInt(me.x / Cell), cz = Mathf.FloorToInt(me.z / Cell); for (var i = cx - 1; i <= cx + 1; i++) for (var j = cz - 1; j <= cz + 1; j++) if (Deep((i + .5f) * Cell, (j + .5f) * Cell) > .03f) foreach (var t in Floor(i, j)) if (t.kind > 2) { var d = (t.p - me).sqrMagnitude; if (d < 1100) close.Add((d, t)); } close.Sort((a, b) => a.d.CompareTo(b.d)); }
            for (var n = 0; n < solid.Count; n++) { var on = n < close.Count; var c = solid[n]; if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on); if (!on) continue; var t = close[n].t; c.transform.SetPositionAndRotation(t.p, t.m.rotation); var q = t.size; (c.center, c.size) = t.kind == 3 ? (new Vector3(0, .25f, 0) * q, new Vector3(1.3f, .75f, 1.1f) * q) : t.kind == 4 ? (new Vector3(0, .24f, 0) * q, new Vector3(5, .5f, .5f) * q) : (new Vector3(0, .25f, 0) * q, new Vector3(.65f, .6f, .65f) * q); }
        }
        /// Sunlight coming down between the trunks.
        void Shafts(Camera cam, Vector3 me, float woods)
        {
            var sun = RenderSettings.sun; var d = sun ? -sun.transform.forward : Vector3.up; var bright = sun && Options.Quality > 0 ? Mathf.Clamp01(woods * 1.6f - .3f) * Mathf.Clamp01(d.y * 5) * Mathf.Clamp01(sun.intensity) * (1 - Sky.Dark) : 0; shaft.SetColor("_Color", new Color(1, .90f, .68f, .085f * bright)); const float grid = 17; int cx = Mathf.RoundToInt((me.x + cam.transform.forward.x * 22) / grid), cz = Mathf.RoundToInt((me.z + cam.transform.forward.z * 22) / grid);
            for (var n = 0; n < shafts.Length; n++) { int i = cx + n % 3 - 1, j = cz + n / 3 - 1; var h = Hash(i, j, 5); var t = shafts[n]; var x = (i + (h & 255) / 255f - .5f) * grid; var z = (j + (h >> 8 & 255) / 255f - .5f) * grid; var near = new Vector2(x - me.x, z - me.z).magnitude; var on = bright > .02f && near > 7 && near < 46 && (h >> 16 & 7) < 6; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) continue; var foot = new Vector3(x, Island.Height(x, z), z); var long_ = 17f; var c = foot + d * (long_ / 2); var face = Vector3.ProjectOnPlane(c - me, d); t.SetPositionAndRotation(c, Quaternion.LookRotation(face, d)); t.localScale = new Vector3(2.2f + (h >> 20 & 3) * .8f, long_, 1); }
        }
    }
}
