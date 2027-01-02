using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace PMW
{
    /// Grass round the camera: one tuft of solid blades, drawn many times. Wild in the woods, worn and short along the verges, sparse at the edge of the mud, clipped in the parks and on the green roofs.
    /// Where it grows is worked out a square at a time as you come near, and squares out of sight or far off are never sent to be drawn.
    public class Grass : MonoBehaviour
    {
        sealed class Patch { public Matrix4x4[] wild, lawn; public float low, high; } const float Cell = 8; static Grass I; public static bool Hide; public static int Drawn;
        readonly Dictionary<(int, int), Patch> patches = new(); readonly Queue<(int, int)> old = new(); readonly Plane[] view = new Plane[6]; Mesh near, far; Material wild, lawn; static readonly List<Rect> lawns = new(); static readonly Dictionary<(int, int), List<Vector3>> beds = new(); readonly List<Matrix4x4> a = new(), b = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; lawns.Clear(); beds.Clear(); Hide = false; }
        public static float Reach => new[] { 0, 34, 52 }[Mathf.Clamp(Options.Quality, 0, 2)];
        public static void Clear() { lawns.Clear(); beds.Clear(); }
        public static void Lawn(Rect r) => lawns.Add(r);
        /// Grass in a planter or on a roof: a strip of it, half as wide and long as given.
        public static void Bed(float x, float y, float z, float w, float d) { if (Crowd.Silent) return; var n = Mathf.Min(60, Mathf.CeilToInt(w * d * 4 * 9)); for (var k = 0; k < n; k++) { var h = Hash(k, Mathf.RoundToInt(x * 10), Mathf.RoundToInt(z * 10)); var p = new Vector3(x + ((h & 1023) / 511.5f - 1) * w, y, z + ((h >> 10 & 1023) / 511.5f - 1) * d); if (Crowd.Ahead != Vector3.zero) p = Crowd.From + new Vector3(Crowd.Ahead.z, 0, -Crowd.Ahead.x) * p.x + Crowd.Ahead * p.z + Vector3.up * p.y; var c = (Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell)); if (!beds.TryGetValue(c, out var l)) beds[c] = l = new(); l.Add(p); } }
        public static void Begin(Material land) { var g = new GameObject("Grass").AddComponent<Grass>(); I = g; var s = Resources.Load<Shader>("Shaders/PMWGrass"); g.wild = new Material(s) { enableInstancing = true, name = "grass" }; g.wild.SetTexture("_Area", land.GetTexture("_Area")); g.wild.SetVector("_AreaST", land.GetVector("_AreaST")); if (Forest.Mask) g.wild.SetTexture("_Woods_", Forest.Mask); g.wild.SetVector("_WoodST", land.GetVector("_WoodST")); g.lawn = new Material(s) { enableInstancing = true, name = "lawn" }; g.lawn.SetFloat("_Lawn", 1); g.near = Tuft(9, 1); g.far = Tuft(4, 1.9f); }
        static uint Hash(int a, int b, int c) { var h = (uint)(a * 374761393 + b * 668265263 + c * 1274126177); h = (h ^ h >> 13) * 1274126177; return h ^ h >> 16; }
        /// Blades in a loose ring, each three triangles: two corners at the foot, two half way and the tip.
        static Mesh Tuft(int blades, float wide)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var ix = new List<int>(); for (var k = 0; k < blades; k++) { float q = k * 2.4f, r = .34f * Mathf.Sqrt((k + .5f) / blades), h = .72f + (k * 37 % 11) / 11f * .42f, w = .019f * wide * (.8f + (k * 17 % 7) / 7f * .5f), t = q * 1.7f; var at = new Vector3(Mathf.Cos(q) * r, 0, Mathf.Sin(q) * r); var x = new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)) * w; var root = new Vector3(at.x, (k * 53 % 19) / 19f, at.z); var c = v.Count; void P(Vector3 p, float s, float y) { v.Add(p); n.Add(root); u.Add(new(s, y)); } P(at - x, 0, 0); P(at + x, 1, 0); P(at - x * .78f + Vector3.up * h * .5f, 0, .5f); P(at + x * .78f + Vector3.up * h * .5f, 1, .5f); P(at + Vector3.up * h, .5f, 1); foreach (var i in new[] { 0, 2, 1, 1, 2, 3, 2, 4, 3 }) ix.Add(c + i); }
            var m = new Mesh { name = "tuft" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(ix, 0); m.bounds = new Bounds(Vector3.up * .5f, Vector3.one * 3); return m;
        }
        Patch Plant(int cx, int cz)
        {
            a.Clear(); b.Clear(); var low = 1e9f; var high = -1e9f; float x0 = cx * Cell, z0 = cz * Cell; var mid = new Vector2(x0 + Cell / 2, z0 + Cell / 2); var town = Island.Out(mid.x, mid.y) < 24;
            void Add(List<Matrix4x4> l, Vector3 p, uint h, float size, float tall) { var turn = (h >> 12 & 255) / 255f * 360; l.Add(Matrix4x4.TRS(p, Quaternion.Euler(0, turn, 0), new Vector3(size, tall, size))); low = Mathf.Min(low, p.y); high = Mathf.Max(high, p.y); }
            if (town) { foreach (var r in lawns) if (r.Overlaps(new Rect(x0, z0, Cell, Cell))) for (var k = 0; k < 330; k++) { var h = Hash(cx, cz, k); float x = x0 + (h & 1023) / 1023f * Cell, z = z0 + (h >> 10 & 1023) / 1023f * Cell; if (!r.Contains(new Vector2(x, z))) continue; Add(b, City.On(x, z, City.Kerb - .01f), h * 31, .8f + (h >> 20 & 15) / 40f, .10f + (h >> 24 & 15) / 15f * .05f); } }
            else if (Island.I.Turf(mid.x, mid.y, Cell, out var bare) && !bare) for (var k = 0; k < 340; k++)
            {
                var h = Hash(cx, cz, k); float x = x0 + (h & 1023) / 1023f * Cell, z = z0 + (h >> 10 & 1023) / 1023f * Cell, luck = (h >> 20 & 1023) / 1023f; var room = Island.I.Room(x, z, out var wood, out var paved, out var bank, out var half); var ridge = wood && room < .55f - half && luck < .5f; var least = paved ? 7.4f : wood ? 1.0f : 1.5f; if (room < least && !ridge) continue; var y = Mathf.Max(Island.Height(x, z), bank); if (y < .9f) continue; var h0 = Island.Height(x, z); float sx = Island.Height(x + .8f, z) - h0, sz = Island.Height(x, z + .8f) - h0; if (sx * sx + sz * sz > .36f) continue;
                var deep = Forest.Deep(x, z); var clump = Mathf.PerlinNoise(x * .16f + 90, z * .16f + 40); var edge = Mathf.Clamp01((room - least) / (wood ? 3 : 6)); var thick = Mathf.Lerp(.16f, 1, edge) * Mathf.Lerp(Mathf.Lerp(.75f, 1, clump), Mathf.Clamp01(clump * 2 - .35f), deep); if (!ridge && luck > thick) continue;      // worn beside the road, in drifts under the trees
                var tall = Mathf.Lerp(.11f, Mathf.Lerp(.34f, .60f, deep) * (.6f + clump * .8f), edge); if (ridge) { tall = .08f + luck * .08f; y = bank + .28f; } Add(a, new Vector3(x, y - .02f, z), h * 31, .9f + luck * .5f, tall * (.8f + (h >> 7 & 31) / 31f * .4f));
            }
            if (beds.TryGetValue((cx, cz), out var bed)) { var k = 0; foreach (var p in bed) { var h = Hash(cx, k++, cz); Add(b, p, h, .35f, .16f + (h >> 20 & 31) / 31f * .16f); } }
            return new Patch { wild = a.Count > 0 ? a.ToArray() : null, lawn = b.Count > 0 ? b.ToArray() : null, low = low, high = high };
        }
        void LateUpdate()
        {
            Drawn = 0; var g = Game.I; var cam = Camera.main; var reach = Reach; if (Hide || reach < 1 || !g || !g.player || !cam || !Island.I || Menu.Shopping) return; var me = cam.transform.position; var car = g.player.transform.position; Shader.SetGlobalVector("_GrassCar", new Vector4(car.x, car.y - .3f, car.z, 1)); Shader.SetGlobalVector("_GrassGust", new Vector4(.55f, 0, 0, 0)); Shader.SetGlobalFloat("_GrassFar", reach);
            GeometryUtility.CalculateFrustumPlanes(cam, view); int cx = Mathf.FloorToInt(me.x / Cell), cz = Mathf.FloorToInt(me.z / Cell), n = Mathf.CeilToInt(reach / Cell); var make = patches.Count < 60 ? 8 : 2; var rp = new RenderParams { camera = cam, layer = 0, renderingLayerMask = 1, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, worldBounds = new Bounds(me, Vector3.one * 200) };
            for (var ring = 0; ring <= n; ring++) for (var i = -ring; i <= ring; i++) for (var j = -ring; j <= ring; j++)
            {
                if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) != ring) continue; var k = (cx + i, cz + j); float dx = Mathf.Max(0, Mathf.Max(k.Item1 * Cell - me.x, me.x - (k.Item1 + 1) * Cell)), dz = Mathf.Max(0, Mathf.Max(k.Item2 * Cell - me.z, me.z - (k.Item2 + 1) * Cell)), d = Mathf.Sqrt(dx * dx + dz * dz); if (d > reach) continue;
                if (!patches.TryGetValue(k, out var p)) { if (make-- <= 0) continue; p = patches[k] = Plant(k.Item1, k.Item2); old.Enqueue(k); if (old.Count > 620) patches.Remove(old.Dequeue()); } if (p.wild == null && p.lawn == null) continue;
                var c = new Vector3((k.Item1 + .5f) * Cell, (p.low + p.high) / 2, (k.Item2 + .5f) * Cell); var r = 6.2f + (p.high - p.low) / 2; var seen = true; for (var q = 0; q < 5; q++) if (view[q].GetDistanceToPoint(c) < -r) { seen = false; break; } if (!seen || p.low > me.y + reach) continue; var mesh = d < 15 ? near : far;
                if (p.wild != null) { rp.material = wild; Graphics.RenderMeshInstanced(rp, mesh, 0, p.wild, p.wild.Length); Drawn += p.wild.Length; } if (p.lawn != null) { rp.material = lawn; Graphics.RenderMeshInstanced(rp, mesh, 0, p.lawn, p.lawn.Length); Drawn += p.lawn.Length; }
            }
        }
    }
    public partial class Island
    {
        /// How far a place is from the nearest road's edge, and what kind of road that is.
        public float Room(float x, float z, out bool wood, out bool paved, out float bank, out float half) { var best = 1e9f; var which = -1; var level = 0f; foreach (var k in At(new(x, 0, z)).roads) { var a = P[k]; var b = P[k + 1]; float ex = b.x - a.x, ez = b.z - a.z, t = Mathf.Clamp01(((x - a.x) * ex + (z - a.z) * ez) / (ex * ex + ez * ez)), dx = x - a.x - ex * t, dz = z - a.z - ez * t, d = Mathf.Sqrt(dx * dx + dz * dz) - Roads[owner[k]].width / 2; if (d < best) { best = d; which = k; level = Mathf.Lerp(a.y, b.y, t) + Lift(Roads[owner[k]].kind); } } wood = which >= 0 && Forest.Wood(Roads[owner[which]]); paved = which >= 0 && Paved(which); half = which >= 0 ? Roads[owner[which]].width / 2 : 0; bank = best < 9 ? level - .26f * best / 9 : paved && best < 15.5f ? level + .1f - .36f * (best - 6.5f) / 9 : -99; if (best > .5f && (Inside(x, z, .35f) || Yard_(x, z, 1))) return -1; return best; }
        /// Whether anything can grow in a square at all.
        public bool Turf(float x, float z, float cell, out bool bare) { bare = Height(x, z) < .5f; return !bare; }
    }
}
