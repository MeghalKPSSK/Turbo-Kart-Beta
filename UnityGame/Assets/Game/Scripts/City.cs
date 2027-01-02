using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// The open city: a street grid over gentle hills, built block by block. Everything drivable follows Height().
    public partial class City : MonoBehaviour
    {
        public static City I; public const float Lane = 3.7f, Walk = 5.2f, Kerb = .15f; const float Bay = 1 / 28f;
        // Block sizes and road widths, west to east and south to north. Wide roads are avenues.
        static readonly float[] BlockX = { 91, 77, 105, 84, 126, 84, 98, 77 }, BlockZ = { 84, 112, 77, 98, 84, 119, 84 };
        static readonly float[] RoadX = { 22, 15, 15, 22, 15, 15, 22, 15, 22 }, RoadZ = { 22, 15, 22, 15, 15, 22, 15, 22 };
        static readonly string[] TreeKinds = { "tree_round", "tree_tall", "tree_island" };
        public float[] rx, rz; public int NX => rx.Length; public int NZ => rz.Length; public Rect Bounds; System.Random random;
        internal Material red0, asphalt, pavement, kerb, roof, grass, white, yellow, trim, pole, lamp, metal, red; readonly Material[] stop = new Material[4], slow = new Material[4], go = new Material[4]; Material hood; internal Material[] shops; Material[] awnings, signs; Material dark; internal readonly Dictionary<string, Material> fronts = new();
        public readonly List<Vector3> Lamps = new(); public readonly List<(string kind, string name, Vector3 at)> Sites = new(); public Texture2D Plain, Map; public Material PoleMat => pole;

        /// Level with the hills in town and just round it, then the island's own land.
        public static float Height(float x, float z) => Island.Out(x, z) < 74 ? Hills(x, z) : Island.Height(x, z);
        public static float Hills(float x, float z) => 9 + 4.2f * Mathf.Sin(x / 165f + 1) * Mathf.Cos(z / 190f) + 2.4f * Mathf.Sin((x + z * .6f) / 118f) + 1.4f * Mathf.Cos((x - z) / 74f);
        public static Vector3 On(float x, float z, float up = 0) => new(x, Height(x, z) + up, z);
        public float WidthX(int i) => RoadX[i]; public float WidthZ(int j) => RoadZ[j];
        readonly HashSet<(int side, int line)> open = new();
        public Vector3 Clamp(Vector3 p) => new(Mathf.Clamp(p.x, Bounds.xMin, Bounds.xMax), 0, Mathf.Clamp(p.z, Bounds.yMin, Bounds.yMax));
        static int Near(float[] lines, float v) { var best = 0; for (var i = 1; i < lines.Length; i++) if (Mathf.Abs(lines[i] - v) < Mathf.Abs(lines[best] - v)) best = i; return best; }
        static int Below(float[] lines, float v) { var k = 0; while (k + 2 < lines.Length && lines[k + 1] <= v) k++; return k; }
        /// The nearest point on a street, and the two crossings that street runs between.
        internal (Vector3 at, bool north, int line, Vector2Int a, Vector2Int b) Street(Vector3 p)
        {
            p = Clamp(p); int i = Near(rx, p.x), j = Near(rz, p.z); if (Mathf.Abs(rx[i] - p.x) < Mathf.Abs(rz[j] - p.z)) { var k = Below(rz, p.z); return (new(rx[i], 0, p.z), true, i, new(i, k), new(i, k + 1)); } var m = Below(rx, p.x); return (new(p.x, 0, rz[j]), false, j, new(m, j), new(m + 1, j));
        }
        public Vector3 Node(int i, int j) => On(rx[i], rz[j]);
        public float R(float a, float b) => a + (float)random.NextDouble() * (b - a); int R(int n) => random.Next(n);

        public System.Collections.IEnumerator Generate(bool night) => Generate(night, 2005);
        public System.Collections.IEnumerator Generate(bool night, int seed)
        {
            I = this; random = new System.Random(seed); Lay(RoadX, BlockX, out rx); Lay(RoadZ, BlockZ, out rz); Bounds = Rect.MinMaxRect(rx[0], rz[0], rx[^1], rz[^1]); Island.Load(Bounds); yield return null; open.Clear(); Grass.Clear(); foreach (var g in Island.Gates) open.Add((g.side, g.line)); red0 = Art.Plain("kerbred", new Color(.75f, .07f, .05f), .3f); red0.SetFloat("_Bias", -2);
            asphalt = Art.Surface("asphalt", new Color(.52f, .53f, .56f), .24f, .3f, .8f, .8f, .9f); yield return null; pavement = Art.Surface("pavement", new Color(.86f, .83f, .8f), .3f, .22f, 1, .4f); kerb = Art.Surface("concrete", new Color(.8f, .78f, .74f), .5f, .2f, .5f); roof = Art.Surface("concrete", new Color(.4f, .39f, .38f), .2f, .1f, .6f); yield return null; grass = Art.Surface("grass", new Color(.52f, .62f, .4f), .3f, .08f, 1, .6f);
            white = Art.Plain("white", new Color(.8f, .79f, .75f), .3f); yellow = Art.Plain("yellow", new Color(.85f, .6f, .14f), .3f); foreach (var m in new[] { white, yellow }) m.SetFloat("_Bias", -2);
            trim = Art.Plain("trim", new Color(.72f, .68f, .6f), .2f); pole = Art.Plain("pole", new Color(.09f, .1f, .11f), .5f, .6f); metal = Art.Plain("metal", new Color(.55f, .56f, .58f), .6f, .8f); lamp = Art.Plain("lamp", new Color(1, .84f, .6f), .5f, 0, night ? 9 : .4f); red = Art.Plain("sigred", new Color(1, .08f, .04f), .5f, 0, 5); for (var k = 0; k < 4; k++) { stop[k] = Art.Plain("stop" + k, new Color(1, .08f, .04f), .5f, 0, 5); slow[k] = Art.Plain("slow" + k, new Color(1, .55f, .04f), .5f, 0, 4); go[k] = Art.Plain("go" + k, new Color(.1f, 1, .45f), .5f, 0, 4); } hood = Art.Plain("signal hood", new Color(.75f, .58f, .06f), .35f);
            yield return null; shops = new[] { Art.Front("shops0", night ? 2.4f : .42f), Art.Front("shops1", night ? 2.4f : .42f) };
            awnings = new[] { Art.Plain("awning", new Color(.45f, .1f, .12f), .15f), Art.Plain("awning", new Color(.06f, .32f, .34f), .15f), Art.Plain("awning", new Color(.1f, .16f, .38f), .15f), Art.Plain("awning", new Color(.62f, .42f, .1f), .15f), Art.Plain("awning", new Color(.14f, .34f, .18f), .15f), Art.Plain("awning", new Color(.36f, .14f, .3f), .15f), Art.Plain("awning", new Color(.72f, .68f, .6f), .15f) };
            signs = new[] { Art.Plain("sign", new Color(1, .25f, .3f), .4f, 0, .55f), Art.Plain("sign", new Color(.2f, .8f, 1), .4f, 0, .55f), Art.Plain("sign", new Color(1, .62f, .15f), .4f, 0, .55f), Art.Plain("sign", new Color(.3f, 1, .55f), .4f, 0, .55f), Art.Plain("sign", new Color(1, .35f, .85f), .4f, 0, .55f), Art.Plain("sign", new Color(.95f, .9f, .8f), .4f, 0, .4f) };
            yield return null; dark = Art.Plain("recess", new Color(.05f, .06f, .08f), .85f, .25f); foreach (var f in new[] { "f_brick", "f_brown", "f_stone", "f_plaster", "f_office", "f_glass" }) { fronts[f] = Art.Front(f, night ? 1.7f : .1f); var g = f == "f_glass"; fronts[f+"1"] = Art.Front(f, night ? 1.7f : .1f, g ? new Color(1.0f,1.35f,1.45f) : new Color(1.12f,.97f,.82f)); fronts[f+"2"] = Art.Front(f, night ? 1.7f : .1f, g ? new Color(1.15f,1.35f,1.6f) : new Color(.90f,.97f,1.10f)); fronts[f+"3"] = Art.Front(f, night ? 1.7f : .1f, g ? new Color(1.7f,1.45f,1.2f) : new Color(.74f,.76f,.80f)); }
            for (var i = -1; i < NX; i++) for (var j = -1; j < NZ; j++) { Block(i, j); yield return null; }
            for (var i = 0; i < NX; i++) { for (var j = 0; j < NZ; j++) Crossing(i, j); yield return null; }
            Bridges(); yield return null; DrawMap(); yield return null; yield return new GameObject("Island").AddComponent<Island>().Generate(this);
        }
        static void Lay(float[] roads, float[] blocks, out float[] at) { at = new float[roads.Length]; for (var i = 1; i < roads.Length; i++) at[i] = at[i - 1] + roads[i - 1] / 2 + blocks[i - 1] + roads[i] / 2; var mid = at[^1] / 2; for (var i = 0; i < at.Length; i++) at[i] -= mid; }

        // ------------------------------------------------------------------ one block and the road round it
        void Block(int i, int j)
        {
            bool outX = i < 0 || i >= NX - 1, outZ = j < 0 || j >= NZ - 1; const float deep = 58;
            float x0 = i < 0 ? rx[0] - RoadX[0] / 2 - deep : rx[i] + RoadX[i] / 2, x1 = i < 0 ? rx[0] - RoadX[0] / 2 : i >= NX - 1 ? x0 + deep : rx[i + 1] - RoadX[i + 1] / 2;
            float z0 = j < 0 ? rz[0] - RoadZ[0] / 2 - deep : rz[j] + RoadZ[j] / 2, z1 = j < 0 ? rz[0] - RoadZ[0] / 2 : j >= NZ - 1 ? z0 + deep : rz[j + 1] - RoadZ[j + 1] / 2;
            // Edge blocks close the city off, so they run through where a side street would have left it.
            // Streets with a road waiting outside stay open.
            if (outZ && !outX) { var side = j < 0 ? 1 : 0; x0 = rx[i] + (open.Contains((side, i)) ? RoadX[i] / 2 : 0); x1 = rx[i + 1] - (open.Contains((side, i + 1)) ? RoadX[i + 1] / 2 : 0); } if (outX && !outZ) { var side = i < 0 ? 3 : 2; z0 = rz[j] + (open.Contains((side, j)) ? RoadZ[j] / 2 : 0); z1 = rz[j + 1] - (open.Contains((side, j + 1)) ? RoadZ[j + 1] / 2 : 0); }
            if (outX && outZ) { x0 = i < 0 ? rx[0] - RoadX[0] / 2 - deep : rx[^1]; x1 = i < 0 ? rx[0] : rx[^1] + RoadX[^1] / 2 + deep; }
            var area = Rect.MinMaxRect(x0, z0, x1, z1); var root = new GameObject($"Block {i},{j}").transform; root.SetParent(transform, false);
            var ground = new Sheet(); if (!outX && !outZ) Road(ground, i, j); if (!outX && !outZ) { var w = new Sheet(); for (var k = 0; k < 13; k++) { var north = R(2) == 0; var size = R(1.6f, 3.6f); var cell = R(8); if (cell == 5) size = 1.5f; var c = north ? new Vector2(rx[i] + R(-RoadX[i] / 2 + 2, RoadX[i] / 2 - 2), R(z0, z1)) : new Vector2(R(x0, x1), rz[j] + R(-RoadZ[j] / 2 + 2, RoadZ[j] / 2 - 2)); float hx = size / 2, hz = cell == 4 ? size * 1.6f : hx; if (!north) (hx, hz) = (hz, hx); Island.Wear(w, On(c.x - hx, c.y - hz, .016f), On(c.x - hx, c.y + hz, .016f), On(c.x + hx, c.y + hz, .016f), On(c.x + hx, c.y - hz, .016f), cell); } Reach.Add(w.Build("Wear", root, false), 0, 170); }
            var site = outX || outZ ? 0 : i == 1 && j == 5 ? 1 : i == 5 && j == 2 ? 2 : i == 3 && j == 1 ? 3 : 0; var park = !outX && !outZ && ((i == 4 && j == 3) || site == 1); Slab(ground, area, outX || outZ ? .01f : 5.5f, park);
            var g = ground.Build("Ground", root); g.AddComponent<MeshCollider>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; g.isStatic = true; Reach.Add(g, 520, 0);
            var b = new Sheet(); fine = new Sheet(); if (site == 1) Ground(b, area, root); else if (site == 2) Hospital(b, area, root); else if (site == 3) School(b, area, root); else if (park) { Park(area, root); Grass.Lawn(Rect.MinMaxRect(area.xMin + Walk + .2f, area.yMin + Walk + .2f, area.xMax - Walk - .2f, area.yMax - Walk - .2f)); Fence(b, root, Rect.MinMaxRect(area.xMin + Walk, area.yMin + Walk, area.xMax - Walk, area.yMax - Walk), 4); Sites.Add(("photo", "Elmwood Park", On(area.center.x, area.center.y))); } else Fill(b, area, i, j, outX || outZ, root); if (!b.Empty) Reach.Add(b.Build("Buildings", root), 520, 0); if (!fine.Empty) fine.Build("Details", root, false).layer = Fine;
            if (!(outX && outZ)) Street(area, i, j, root, outX, outZ);
        }
        void Road(Sheet s, int i, int j)
        {
            // Asphalt from the middle of one road to the middle of the next, under the block as well.
            float x0 = rx[i], x1 = rx[i + 1], z0 = rz[j], z1 = rz[j + 1]; if (i == 0) x0 -= RoadX[0] / 2; if (j == 0) z0 -= RoadZ[0] / 2; if (i == NX - 2) x1 += RoadX[^1] / 2; if (j == NZ - 2) z1 += RoadZ[^1] / 2;
            int nx = Mathf.CeilToInt((x1 - x0) / 5), nz = Mathf.CeilToInt((z1 - z0) / 5); var id = new int[nx + 1, nz + 1];
            for (var a = 0; a <= nx; a++) for (var c = 0; c <= nz; c++) { float x = Mathf.Lerp(x0, x1, a / (float)nx), z = Mathf.Lerp(z0, z1, c / (float)nz); id[a, c] = s.Vertex(On(x, z), Up(x, z), new Vector2(x, z)); }
            for (var a = 0; a < nx; a++) for (var c = 0; c < nz; c++) { s.Tri(asphalt, id[a, c], id[a, c + 1], id[a + 1, c + 1]); s.Tri(asphalt, id[a, c], id[a + 1, c + 1], id[a + 1, c]); }
        }
        static Vector3 Up(float x, float z) => new Vector3(Height(x - 1, z) - Height(x + 1, z), 2, Height(x, z - 1) - Height(x, z + 1)).normalized;
        void Slab(Sheet s, Rect r, float round, bool park)
        {
            // A rounded rectangle: the corner squares of a grid are bent into quarter circles.
            var gx = Steps(r.xMin, r.xMax, round); var gz = Steps(r.yMin, r.yMax, round); int nx = gx.Count, nz = gz.Count; var p = new Vector2[nx, nz]; var id = new int[nx, nz];
            for (var a = 0; a < nx; a++) for (var c = 0; c < nz; c++)
            {
                float x = gx[a], z = gz[c], u = x < r.xMin + round ? (x - r.xMin - round) / round : x > r.xMax - round ? (x - r.xMax + round) / round : 0, v = z < r.yMin + round ? (z - r.yMin - round) / round : z > r.yMax - round ? (z - r.yMax + round) / round : 0;
                if (u != 0 && v != 0) { x += (u * Mathf.Sqrt(1 - v * v / 2) - u) * round; z += (v * Mathf.Sqrt(1 - u * u / 2) - v) * round; } p[a, c] = new Vector2(x, z); id[a, c] = s.Vertex(On(x, z, Kerb), Up(x, z), new Vector2(x, z));
            }
            for (var a = 0; a < nx - 1; a++) for (var c = 0; c < nz - 1; c++) { var mid = new Vector2((gx[a] + gx[a + 1]) / 2, (gz[c] + gz[c + 1]) / 2); var inside = mid.x > r.xMin + Walk && mid.x < r.xMax - Walk && mid.y > r.yMin + Walk && mid.y < r.yMax - Walk; var m = park && inside ? grass : pavement; s.Tri(m, id[a, c], id[a, c + 1], id[a + 1, c + 1]); s.Tri(m, id[a, c], id[a + 1, c + 1], id[a + 1, c]); }
            void Edge(Vector2 a, Vector2 b)
            {
                (a, b) = (b, a); var d = (b - a).normalized; var o = new Vector2(d.y, -d.x); Vector3 at = On(a.x, a.y, Kerb + .006f), bt = On(b.x, b.y, Kerb + .006f); Vector2 ai = a - o * .32f, bi = b - o * .32f; float u = Vector2.Distance(a, b);
                s.Quad(kerb, On(a.x, a.y, -.1f), at, bt, On(b.x, b.y, -.1f), new(0, 0), new(0, .5f), new(u, .5f), new(u, 0)); s.Quad(kerb, at, On(ai.x, ai.y, Kerb + .006f), On(bi.x, bi.y, Kerb + .006f), bt, new(0, 0), new(0, .6f), new(u, .6f), new(u, 0));
            }
            for (var a = 0; a < nx - 1; a++) { Edge(p[a + 1, 0], p[a, 0]); Edge(p[a, nz - 1], p[a + 1, nz - 1]); } for (var c = 0; c < nz - 1; c++) { Edge(p[0, c], p[0, c + 1]); Edge(p[nx - 1, c + 1], p[nx - 1, c]); }
        }
        static List<float> Steps(float a, float b, float round)
        {
            var l = new List<float>(); var q = round > 1 ? 5 : 1; for (var i = 0; i < q; i++) l.Add(a + round * i / q); var inner = new List<float> { a + round, a + Mathf.Max(Walk, round + .3f) }; float s = inner[1], e = b - Mathf.Max(Walk, round + .3f); var n = Mathf.Max(1, Mathf.RoundToInt((e - s) / 7)); for (var i = 1; i <= n; i++) inner.Add(Mathf.Lerp(s, e, i / (float)n)); l.AddRange(inner);
            for (var i = 0; i <= q; i++) l.Add(b - round + round * i / q); return l;
        }

        // ------------------------------------------------------------------ buildings
        void Fill(Sheet s, Rect r, int i, int j, bool edge, Transform root)
        {
            var c = new Vector2((r.center.x - Bounds.center.x) / Bounds.width, (r.center.y - Bounds.center.y) / Bounds.height); var core = 1 - Mathf.Clamp01(c.magnitude * 1.9f);
            var inner = Rect.MinMaxRect(r.xMin + (edge && i < 0 ? 0 : Walk), r.yMin + (edge && j < 0 ? 0 : Walk), r.xMax - (edge && i >= NX - 1 ? 0 : Walk), r.yMax - (edge && j >= NZ - 1 ? 0 : Walk)); if (edge && (i >= 0 && i < NX - 1)) { inner.xMin = r.xMin; inner.xMax = r.xMax; } if (edge && (j >= 0 && j < NZ - 1)) { inner.yMin = r.yMin; inner.yMax = r.yMax; }
            // Rows along the south and north sides, then what is left of the east and west ones.
            var depth = Mathf.Min(21, inner.height / 2 - 2); Row(s, root, inner.xMin, inner.xMax, inner.yMin, depth, true, 1, core); Row(s, root, inner.xMin, inner.xMax, inner.yMax, depth, true, -1, core);
            // The yard in the middle of a block: a lawn with a path across it, trees and benches.
            if (!edge) { var side_ = Mathf.Min(21, inner.width / 2 - 2); var yard = Rect.MinMaxRect(inner.xMin + side_ + .2f, inner.yMin + depth + .2f, inner.xMax - side_ - .2f, inner.yMax - depth - .2f); if (yard.width > 9 && yard.height > 9) { var dice = random; random = new System.Random(i * 31 + j); Grass.Lawn(Rect.MinMaxRect(yard.xMin, yard.yMin, yard.center.x - 1.2f, yard.yMax)); Grass.Lawn(Rect.MinMaxRect(yard.center.x + 1.2f, yard.yMin, yard.xMax, yard.yMax)); const int cut = 6; foreach (var q in new[] { -1, 1 }) for (var a = 0; a < cut; a++) for (var b = 0; b < cut; b++) { float x0 = Mathf.Lerp(q < 0 ? yard.xMin : yard.center.x + 1.2f, q < 0 ? yard.center.x - 1.2f : yard.xMax, a / (float)cut), x1 = Mathf.Lerp(q < 0 ? yard.xMin : yard.center.x + 1.2f, q < 0 ? yard.center.x - 1.2f : yard.xMax, (a + 1f) / cut), z0 = Mathf.Lerp(yard.yMin, yard.yMax, b / (float)cut), z1 = Mathf.Lerp(yard.yMin, yard.yMax, (b + 1f) / cut); const float up = Kerb + .05f; s.Quad(grass, On(x0, z0, up), On(x0, z1, up), On(x1, z1, up), On(x1, z0, up), new(x0, z0), new(x0, z1), new(x1, z1), new(x1, z0)); }
                foreach (var (a, b) in new[] { (-.3f, -.3f), (.3f, .28f), (.32f, -.3f) }) Tree(On(yard.center.x + yard.width * a, yard.center.y + yard.height * b, Kerb), root, .62f); foreach (var b in new[] { -.25f, .25f }) { var p = On(yard.center.x + 1.9f, yard.center.y + yard.height * b, Kerb); s.Box(trim, p + new Vector3(-.25f, .38f, -.85f), p + new Vector3(.25f, .46f, .85f)); s.Box(trim, p + new Vector3(.2f, .46f, -.85f), p + new Vector3(.27f, .9f, .85f)); s.Box(pole, p + new Vector3(-.2f, 0, -.7f), p + new Vector3(.2f, .38f, -.6f)); s.Box(pole, p + new Vector3(-.2f, 0, .6f), p + new Vector3(.2f, .38f, .7f)); } random = dice; } }
            // The slits between one row's backs and the next row's side, and whole lanes through thin blocks, are shut with iron gates.
            var lane = inner.height - depth * 2 <= 14; foreach (var x in new[] { inner.xMin + .6f, inner.xMax - .6f }) if (lane) Grille(s, root, new(x, inner.yMin + depth - 5), new(x, inner.yMax - depth + 5)); else { Grille(s, root, new(x, inner.yMin + depth - 5), new(x, inner.yMin + depth + .4f)); Grille(s, root, new(x, inner.yMax - depth - .4f), new(x, inner.yMax - depth + 5)); }
            if (i < 0 || i >= NX - 1) if (j < 0 || j >= NZ - 1) { float x = i < 0 ? inner.xMax : inner.xMin, z = j < 0 ? inner.yMax : inner.yMin, ex = i < 0 ? r.xMax : r.xMin, ez = j < 0 ? r.yMax : r.yMin; var (kx, kz) = (i < 0 ? 1 : -1, j < 0 ? 1 : -1); Grille(s, root, new(x - kx * .4f, z - kz * .6f), new(ex + kx * .4f, z - kz * .6f)); var face = i < 0 ? rx[0] - RoadX[0] / 2 - Walk : rx[^1] + RoadX[^1] / 2 + Walk; Grille(s, root, new(face - kx * .6f, z - kz * .4f), new(face - kx * .6f, (j < 0 ? rz[0] : rz[^1]) + kz * .4f)); }
            var side = Mathf.Min(21, inner.width / 2 - 2); if (inner.height - depth * 2 > 14) { Row(s, root, inner.yMin + depth, inner.yMax - depth, inner.xMin, side, false, 1, core); Row(s, root, inner.yMin + depth, inner.yMax - depth, inner.xMax, side, false, -1, core); }
        }
        /// An iron gate across a gap between two houses.
        void Grille(Sheet s, Transform root, Vector2 a, Vector2 b)
        {
            var len = Vector2.Distance(a, b); if (len < .3f) return; var n = Mathf.Max(2, Mathf.RoundToInt(len / .16f)); var lo = Mathf.Min(Height(a.x, a.y), Height(b.x, b.y)) + Kerb; var hi = Mathf.Max(Height(a.x, a.y), Height(b.x, b.y)) + Kerb + 2.2f; for (var k = 0; k <= n; k++) { var p = Vector2.Lerp(a, b, k / (float)n); var t = k % 12 == 0 ? .04f : .012f; s.Box(pole, new(p.x - t, lo - .1f, p.y - t), new(p.x + t, hi + (k % 12 == 0 ? .1f : .14f), p.y + t)); }
            foreach (var h in new[] { lo + .18f, hi - .25f, hi - .05f }) s.Box(pole, new(Mathf.Min(a.x, b.x) - .022f, h, Mathf.Min(a.y, b.y) - .022f), new(Mathf.Max(a.x, b.x) + .022f, h + .05f, Mathf.Max(a.y, b.y) + .022f));
            var g = new GameObject("fence"); g.transform.SetParent(root, false); var c = g.AddComponent<BoxCollider>(); c.center = new((a.x + b.x) / 2, (lo + hi) / 2 + .3f, (a.y + b.y) / 2); c.size = new(Mathf.Abs(a.x - b.x) + .3f, hi - lo + 1.4f, Mathf.Abs(a.y - b.y) + .3f);
        }
        void Row(Sheet s, Transform root, float a, float b, float line, float depth, bool alongX, int into, float core)
        {
            var at = a; while (at < b - 6)
            {
                var w = 3.5f * (4 + R(5)); if (b - at - w < 10.5f) w = b - at; float d = depth - R(0, 3); var floors = core > .45f ? 7 + R(12) : core > .2f ? 4 + R(6) : 3 + R(4); if (core > .55f && R(5) == 0) floors += 12 + R(10); var h = 4.6f + floors * 3.5f;
                var jit = R(4) == 0 ? R(.6f, 1.5f) : 0; var line2 = line + into * jit; d -= jit; // occasional forecourt breaks the street wall
                var box = alongX ? Rect.MinMaxRect(at, into > 0 ? line2 : line2 - d, at + w, into > 0 ? line2 + d : line2) : Rect.MinMaxRect(into > 0 ? line2 : line2 - d, at, into > 0 ? line2 + d : line2, at + w);
                Tower(s, root, box, h, core, alongX ? (into > 0 ? 0 : 2) : (into > 0 ? 3 : 1)); at += w;
            }
        }
        /// Everything on a front too small to matter from afar goes in here; the camera leaves that layer out beyond 260 m.
        Sheet fine = new(); public const int Fine = 12;
        void Tower(Sheet s, Transform root, Rect r, float h, float core, int front = 0)
        {
            var name = h > 48 ? (R(3) > 0 ? "f_glass" : "f_office") : core > .4f ? new[] { "f_stone", "f_office", "f_brick", "f_glass" }[R(4)] : new[] { "f_brick", "f_brown", "f_stone", "f_plaster", "f_brick" }[R(5)]; var variant = R(4); var m = variant == 0 ? fronts[name] : fronts[name + variant];
            var y = Mathf.Min(Mathf.Min(Height(r.xMin, r.yMin), Height(r.xMax, r.yMin)), Mathf.Min(Height(r.xMin, r.yMax), Height(r.xMax, r.yMax))) - .2f; var street = Mathf.Max(Mathf.Max(Height(r.xMin, r.yMin), Height(r.xMax, r.yMin)), Mathf.Max(Height(r.xMin, r.yMax), Height(r.xMax, r.yMax))) + Kerb; var first = street + 4.6f; var top = y + h;
            var shop = shops[R(2)]; float su = R(8) / 8f, ou = R(8) / 8f, ov = R(8) / 8f;
            bool glassy = name is "f_glass" or "f_office", home = name is "f_brick" or "f_brown" or "f_plaster";
            // Per-building tint (vertex colour, so no new materials): no two neighbours weather the same.
            var tint = new Color(R(.84f, 1.06f), R(.84f, 1.03f), R(.84f, 1.06f));
            if (glassy) tint = new Color(tint.r * .94f, tint.g * .99f, tint.b * 1.07f);
            var stone = StoneOf(r, glassy); Color Stone(float k) => new(tint.r * stone.r * k, tint.g * stone.g * k, tint.b * stone.b * k, 1);
            Color Shade(float k) => new(tint.r * k, tint.g * k, tint.b * k, 1);
            int acLeft = 10, balLeft = home && h < 42 ? 6 : 0;
            void BoxAt(Vector2 c, Vector2 d, Vector2 o, float along, float outD, float y0, float y1, Material mat, Color tc = default)
            { var half = new Vector2(Mathf.Abs(d.x) * along + Mathf.Abs(o.x) * outD, Mathf.Abs(d.y) * along + Mathf.Abs(o.y) * outD) / 2; fine.Box(mat, new(c.x - half.x, y0, c.y - half.y), new(c.x + half.x, y1, c.y + half.y), .25f, true, tc); }
            void Ledge(Rect rr, float yy, float o, float t, float k = .92f) => s.Box(glassy ? pole : trim, new Vector3(rr.xMin - o, yy, rr.yMin - o), new Vector3(rr.xMax + o, yy + t, rr.yMax + o), .25f, true, Stone(k));
            // One wall: recessed shopfront with piers/awnings/signs at street level, then facade cells
            // carrying baked AO (dark at the foot, under the cornice, at the corners) and bay variation.
            void Side(Vector2 a, Vector2 b, float y0, float y1, bool ground, int detail)
            {
                var d = (b - a).normalized; var o = new Vector2(d.y, -d.x); var len = Vector2.Distance(a, b);
                Vector2 At(float dist, float outD) => a + d * dist + o * outD;
                Vector3 Pt(float dist, float yy, float outD) { var q = At(dist, outD); return new(q.x, yy, q.y); }
                if (ground)
                {
                    s.Quad(trim, Pt(0, y, .02f), Pt(0, street, .02f), Pt(len, street, .02f), Pt(len, y, .02f), new(0, y), new(0, street), new(len, street), new(len, y), Stone(.55f), Stone(.72f), Stone(.72f), Stone(.55f)); // plinth, contact-dark at the pavement
                    s.Quad(shop, Pt(0, street, -.55f), Pt(0, first, -.55f), Pt(len, first, -.55f), Pt(len, street, -.55f), new(su, .004f), new(su, 1), new(su + len / 56, 1), new(su + len / 56, .004f), Shade(.82f), Shade(.95f), Shade(.95f), Shade(.82f)); // shop glass set back behind the piers
                    s.Quad(trim, Pt(0, first, -.55f), Pt(0, first, .05f), Pt(len, first, .05f), Pt(len, first, -.55f), new(0, 0), new(0, .6f), new(len, .6f), new(len, 0), Stone(.5f), Stone(.5f), Stone(.5f), Stone(.5f)); // soffit over the recess
                    for (var dist = 0f; dist < len - .1f; dist += 7)
                    {
                        var seg = Mathf.Min(7f, len - dist);
                        BoxAt(At(dist, -.1f), d, o, .8f, .75f, street, first, trim, Stone(.78f)); // pier between shops
                        BoxAt(At(dist + seg / 2, -.48f), d, o, .16f, .2f, street, first - 1.05f, pole); // mullion in front of the glass
                        if (detail == 2 && !glassy && R(10) < 6) // real sloped awning under the painted sign
                        {
                            var aw = awnings[R(awnings.Length)]; float x0 = dist + .45f, x1 = dist + seg - .45f;
                            fine.Quad(aw, Pt(x0, street + 3.2f, .05f), Pt(x1, street + 3.2f, .05f), Pt(x1, street + 2.58f, 1.55f), Pt(x0, street + 2.58f, 1.55f), new(0, 0), new(seg, 0), new(seg, 1), new(0, 1), Shade(1), Shade(1), Shade(.92f), Shade(.92f));
                            fine.Quad(aw, Pt(x0, street + 2.58f, 1.55f), Pt(x1, street + 2.58f, 1.55f), Pt(x1, street + 3.2f, .05f), Pt(x0, street + 3.2f, .05f), new(0, 0), new(seg, 0), new(seg, 1), new(0, 1), Shade(.45f), Shade(.45f), Shade(.45f), Shade(.45f)); // shaded underside
                            fine.Quad(aw, Pt(x0, street + 2.58f, 1.55f), Pt(x0, street + 2.2f, 1.55f), Pt(x1, street + 2.2f, 1.55f), Pt(x1, street + 2.58f, 1.55f), new(0, 0), new(0, .4f), new(seg, .4f), new(seg, 0), Shade(.85f), Shade(.85f), Shade(.85f), Shade(.85f)); // valance
                        }
                        if (detail == 2 && R(10) < 3) BoxAt(At(dist + .5f, .8f), d, o, .14f, 1.5f, street + 2.75f, street + 4.35f, signs[R(signs.Length)]); // blade sign sticking out over the pavement
                    }
                    BoxAt(At(len, -.1f), d, o, .8f, .75f, street, first, trim, Stone(.78f));
                }
                var ys = new List<float> { y0 }; if (ground && y1 > y0 + 3.4f) ys.Add(y0 + 3.2f);
                for (var yy = y0 + 7; yy < y1 - 1.8f; yy += 7) ys.Add(yy);
                if (y1 > y0 + 2) ys.Add(y1 - 1.5f); ys.Add(y1);
                float Ao(float yy, bool bottom)
                {
                    var k = 1f;
                    if (ground && yy < first + 3.2f) k *= Mathf.Lerp(.55f, 1, Mathf.Clamp01((yy - first) / 3.2f));
                    if (!ground && yy < y0 + 2) k *= Mathf.Lerp(.8f, 1, Mathf.Clamp01((yy - y0) / 2));
                    if (yy > y1 - 1.5f) k *= Mathf.Lerp(1, .72f, Mathf.Clamp01((yy - (y1 - 1.5f)) / 1.5f));
                    if (bottom && yy > y0 + .1f) k *= .9f;
                    return k;
                }
                for (var row = 0; row + 1 < ys.Count; row++)
                    for (var dist = 0f; dist < len - .05f; dist += 7)
                    {
                        var e = Mathf.Min(len, dist + 7); var jk = R(.93f, 1.04f);
                        Color C(float yy, bool bottom, float edge) => Shade(jk * Ao(yy, bottom) * edge);
                        s.Quad(m, Pt(dist, ys[row], 0), Pt(dist, ys[row + 1], 0), Pt(e, ys[row + 1], 0), Pt(e, ys[row], 0),
                            new(ou + dist * Bay, ov + (ys[row] - first) * Bay), new(ou + dist * Bay, ov + (ys[row + 1] - first) * Bay), new(ou + e * Bay, ov + (ys[row + 1] - first) * Bay), new(ou + e * Bay, ov + (ys[row] - first) * Bay),
                            C(ys[row], true, dist == 0 ? .8f : 1), C(ys[row + 1], false, dist == 0 ? .8f : 1), C(ys[row + 1], false, e >= len - .05f ? .8f : 1), C(ys[row], true, e >= len - .05f ? .8f : 1));
                    }
                if (glassy) for (var dist = 3.5f; dist < len - .5f; dist += name == "f_glass" && h > 40 ? 3.5f : 7f) BoxAt(At(dist, .1f), d, o, .3f, .44f, y0, y1, pole, Shade(.9f)); // fins: shadow lines down a glass slab
                for (var yy = y0 + (ground ? 3.5f : 0); yy < y1 - 2.2f && yy < street + 27; yy += 3.5f)
                    for (var dist = 1.75f; dist < len - .8f; dist += 3.5f)
                    {
                        if (balLeft > 0 && detail > 0 && R(10) == 0) // balcony: slab and rails, real silhouette
                        {
                            balLeft--;
                            BoxAt(At(dist, .58f), d, o, 2.7f, 1.16f, yy - .18f, yy, trim, Stone(.88f));
                            BoxAt(At(dist, 1.13f), d, o, 2.7f, .07f, yy, yy + .95f, pole);
                            BoxAt(At(dist - 1.32f, .58f), d, o, .07f, 1.16f, yy, yy + .95f, pole);
                            BoxAt(At(dist + 1.32f, .58f), d, o, .07f, 1.16f, yy, yy + .95f, pole);
                        }
                        else if (acLeft > 0 && R(100) < (glassy ? 4 : detail == 0 ? 7 : 15)) // AC unit under a window, with its grime streak
                        {
                            acLeft--; var g = R(.75f, 1.05f);
                            BoxAt(At(dist, .2f), d, o, .95f, .4f, yy + .32f, yy + 1.0f, metal, new Color(g, g, g * 1.02f, 1));
                            fine.Quad(dark, Pt(dist - .38f, yy + .4f, .41f), Pt(dist - .38f, yy + .92f, .41f), Pt(dist + .38f, yy + .92f, .41f), Pt(dist + .38f, yy + .4f, .41f));
                            fine.Quad(trim, Pt(dist - .26f, yy - .85f, .015f), Pt(dist - .26f, yy + .32f, .015f), Pt(dist + .26f, yy + .32f, .015f), Pt(dist + .26f, yy - .85f, .015f), new(0, 0), new(0, 1), new(1, 1), new(1, 0), Stone(.42f), Stone(.55f), Stone(.55f), Stone(.42f));
                        }
                    }
            }
            void Wall(Rect rr, float y0, float y1, bool ground)
            {
                int Detail(int side) => side == front ? 2 : side == (front + 2) % 4 ? (ground ? 0 : 1) : 1;
                Side(new(rr.xMin, rr.yMin), new(rr.xMax, rr.yMin), y0, y1, ground, Detail(0));
                Side(new(rr.xMax, rr.yMin), new(rr.xMax, rr.yMax), y0, y1, ground, Detail(1));
                Side(new(rr.xMax, rr.yMax), new(rr.xMin, rr.yMax), y0, y1, ground, Detail(2));
                Side(new(rr.xMin, rr.yMax), new(rr.xMin, rr.yMin), y0, y1, ground, Detail(3));
                foreach (var cx in new[] { rr.xMin, rr.xMax }) foreach (var cz in new[] { rr.yMin, rr.yMax }) s.Box(glassy ? pole : trim, new Vector3(cx - .24f, y0, cz - .24f), new Vector3(cx + .24f, y1, cz + .24f), .25f, true, Stone(.9f)); // corner pilasters
            }
            void Roof(Rect rr, float yy, bool terrace)
            {
                s.Quad(roof, new(rr.xMin, yy, rr.yMin), new(rr.xMin, yy, rr.yMax), new(rr.xMax, yy, rr.yMax), new(rr.xMax, yy, rr.yMin), new(0, 0), new(0, rr.height), new(rr.width, rr.height), new(rr.width, 0), Shade(.72f), Shade(.72f), Shade(.72f), Shade(.72f));
                var ph = R(.85f, 1.45f); // parapet with a cap that catches the light
                foreach (var q in new[] { Rect.MinMaxRect(rr.xMin, rr.yMin, rr.xMax, rr.yMin + .34f), Rect.MinMaxRect(rr.xMin, rr.yMax - .34f, rr.xMax, rr.yMax), Rect.MinMaxRect(rr.xMin, rr.yMin, rr.xMin + .34f, rr.yMax), Rect.MinMaxRect(rr.xMax - .34f, rr.yMin, rr.xMax, rr.yMax) })
                { s.Box(roof, new(q.xMin, yy, q.yMin), new(q.xMax, yy + ph, q.yMax), .25f, true, Shade(.8f)); s.Box(trim, new(q.xMin - .13f, yy + ph, q.yMin - .13f), new(q.xMax + .13f, yy + ph + .16f, q.yMax + .13f), .25f, true, Stone(.98f)); }
                if (terrace) return; // setback terrace: parapet and slab are the detail, clutter stays on the real roof
                for (var k = 1 + R(3); k > 0; k--) // HVAC boxes with dark fan tops
                {
                    float w = R(2, 5), dep = R(2, 4), x = R(rr.xMin + 1, Mathf.Max(rr.xMin + 1.1f, rr.xMax - w - 1)), z = R(rr.yMin + 1, Mathf.Max(rr.yMin + 1.1f, rr.yMax - dep - 1)), hh = R(1.2f, 2.6f); taken.Add(new Rect(x - .3f, z - .3f, w + .6f, dep + .6f));
                    s.Box(metal, new(x, yy, z), new(x + w, yy + hh, z + dep), .25f, true, Shade(R(.7f, .95f)));
                    s.Quad(dark, new(x + .3f, yy + hh + .02f, z + .3f), new(x + .3f, yy + hh + .02f, z + dep - .3f), new(x + w - .3f, yy + hh + .02f, z + dep - .3f), new(x + w - .3f, yy + hh + .02f, z + .3f));
                }
                if (R(10) < 4) // stair bulkhead with a door
                {
                    float x = R(rr.xMin + 1, Mathf.Max(rr.xMin + 1.1f, rr.xMax - 4.5f)), z = R(rr.yMin + 1, Mathf.Max(rr.yMin + 1.1f, rr.yMax - 4));
                    taken.Add(new Rect(x - .3f, z - .9f, 4, 4.2f)); s.Box(trim, new(x, yy, z), new(x + 3.4f, yy + 2.7f, z + 3), .25f, true, Stone(.85f));
                    s.Quad(dark, new(x + 1.2f, yy, z - .02f), new(x + 1.2f, yy + 2.1f, z - .02f), new(x + 2.2f, yy + 2.1f, z - .02f), new(x + 2.2f, yy, z - .02f));
                    s.Box(roof, new(x - .2f, yy + 2.7f, z - .2f), new(x + 3.6f, yy + 2.95f, z + 3.2f), .25f, true, Shade(.75f));
                }
                if (h < 48 && R(10) < 3 && rr.width > 12 && rr.height > 12) // water tank on legs, cone roof
                {
                    var c = new Vector3(R(rr.xMin + 3.5f, rr.xMax - 3.5f), yy, R(rr.yMin + 3.5f, rr.yMax - 3.5f)); taken.Add(new Rect(c.x - 2, c.z - 2, 4, 4));
                    foreach (var dx in new[] { -1.2f, 1.2f }) foreach (var dz in new[] { -1.2f, 1.2f }) s.Box(pole, new(c.x + dx - .09f, yy, c.z + dz - .09f), new(c.x + dx + .09f, yy + 1.5f, c.z + dz + .09f));
                    Cyl(s, c, 1.75f, yy + 1.5f, yy + 4.3f, trim, Stone(.62f), true);
                }
                else if (R(10) < 4) Cyl(s, new Vector3(R(rr.xMin + 2, Mathf.Max(rr.xMin + 2.1f, rr.xMax - 2)), yy, R(rr.yMin + 2, Mathf.Max(rr.yMin + 2.1f, rr.yMax - 2))), R(.45f, .8f), yy, yy + R(.9f, 1.7f), metal, Shade(.85f), false); // vent stack
                if (R(10) < 3) // railing just inside the parapet
                {
                    float x0 = rr.xMin + .8f, x1 = rr.xMax - .8f, z0 = rr.yMin + .8f, z1 = rr.yMax - .8f;
                    for (var x = x0; x <= x1; x += 3) { fine.Box(pole, new(x - .04f, yy, z0 - .04f), new(x + .04f, yy + 1, z0 + .04f)); fine.Box(pole, new(x - .04f, yy, z1 - .04f), new(x + .04f, yy + 1, z1 + .04f)); }
                    for (var z = z0; z <= z1; z += 3) { fine.Box(pole, new(x0 - .04f, yy, z - .04f), new(x0 + .04f, yy + 1, z + .04f)); fine.Box(pole, new(x1 - .04f, yy, z - .04f), new(x1 + .04f, yy + 1, z + .04f)); }
                    fine.Box(pole, new(x0, yy + .95f, z0 - .04f), new(x1, yy + 1.03f, z0 + .04f)); fine.Box(pole, new(x0, yy + .95f, z1 - .04f), new(x1, yy + 1.03f, z1 + .04f));
                    fine.Box(pole, new(x0 - .04f, yy + .95f, z0), new(x0 + .04f, yy + 1.03f, z1)); fine.Box(pole, new(x1 - .04f, yy + .95f, z0), new(x1 + .04f, yy + 1.03f, z1));
                }
                if (h > 60) // antenna with crossbars and a warning light
                {
                    var c = rr.center;
                    s.Box(pole, new(c.x - .14f, yy, c.y - .14f), new(c.x + .14f, yy + 15, c.y + .14f));
                    foreach (var ay in new[] { 6f, 10f, 13f }) s.Box(pole, new(c.x - 1.4f, yy + ay, c.y - .05f), new(c.x + 1.4f, yy + ay + .1f, c.y + .05f));
                    s.Box(red, new(c.x - .24f, yy + 15, c.y - .24f), new(c.x + .24f, yy + 15.5f, c.y + .24f));
                }
            }
            // Massing: tall buildings step back to a smaller upper tier over a terrace, instead of one slab to the sky.
            var tiered = h > 32 && R(3) > 0; var breakY = top; var upper = r;
            if (tiered)
            {
                breakY = first + Mathf.Round(h * R(.42f, .62f) / 3.5f) * 3.5f; if (breakY > top - 10.5f) breakY = top - 10.5f;
                var ins = R(1.7f, 3.4f); upper = Rect.MinMaxRect(r.xMin + ins, r.yMin + ins, r.xMax - ins, r.yMax - ins);
            }
            taken.Clear(); var spire = Spire(root, r, core); Sheet keep = s, keepFine = fine;
            if (spire)      // the first floors stand as they did and carry a skyscraper; what stood above is still thrown for, into nothing, so the rest of the city keeps its dice
            {
                var f1 = first + Mathf.Max(7, Mathf.Floor(Mathf.Min(breakY - first, 17.5f) / 3.5f) * 3.5f); var dice = random; int ac = acLeft, bal = balLeft; random = new System.Random(Dice(r)); Wall(r, first, f1, true); Ledge(r, first - .2f, .3f, .32f, 1); Ledge(r, f1 - .55f, .48f, .42f, .95f); Roof(r, f1, true); random = dice; acLeft = ac; balLeft = bal;
                Skyscraper(s, r, f1 + .05f, first, name, tint); s = new Sheet(); fine = new Sheet();
            }
            Wall(r, first, breakY, true);
            Ledge(r, first - .2f, .3f, .32f, 1); // fascia over the shopfronts
            var step = home || name == "f_stone" ? 7f : 10.5f;
            for (var yy = first + step; yy < breakY - 2.5f; yy += step) fine.Box(glassy ? pole : trim, new Vector3(r.xMin - .15f, yy, r.yMin - .15f), new Vector3(r.xMax + .15f, yy + .2f, r.yMax + .15f), .25f, true, Stone(.86f)); // string courses
            if (tiered)
            {
                Ledge(r, breakY - .55f, .48f, .42f, .95f); Ledge(r, breakY - .14f, .28f, .28f, 1); // stepped cornice at the setback
                Roof(r, breakY, true);
                Wall(upper, breakY, top, false);
                for (var yy = breakY + step; yy < top - 2.5f; yy += step) fine.Box(glassy ? pole : trim, new Vector3(upper.xMin - .15f, yy, upper.yMin - .15f), new Vector3(upper.xMax + .15f, yy + .2f, upper.yMax + .15f), .25f, true, Stone(.86f));
            }
            var crown = tiered ? upper : r;
            Ledge(crown, top - .62f, .52f, .44f, .95f); Ledge(crown, top - .18f, .3f, .3f, 1); // main cornice
            Roof(crown, top, false);
            if (spire) { s = keep; fine = keepFine; } else Character(s, r, upper, street, first, breakY, top, name, m, tint, stone, front, tiered, ou, ov);
            var box = new GameObject("wall") { isStatic = true }; box.transform.SetParent(root, false); var col = box.AddComponent<BoxCollider>(); col.center = new(r.center.x, y + 20, r.center.y); col.size = new(r.width, 40, r.height);
        }
        /// A low-poly cylinder (tanks, vents) merged into the same sheet.
        void Cyl(Sheet s, Vector3 c, float r, float y0, float y1, Material mat, Color tint, bool cone)
        {
            const int n = 10; var rim = new int[n];
            for (var k = 0; k < n; k++)
            {
                float a0 = k * Mathf.PI * 2 / n, a1 = (k + 1) * Mathf.PI * 2 / n;
                Vector3 P(float a, float yy) => new(c.x + Mathf.Cos(a) * r, yy, c.z + Mathf.Sin(a) * r);
                s.Quad(mat, P(a0, y0), P(a0, y1), P(a1, y1), P(a1, y0), new(k * .4f, 0), new(k * .4f, (y1 - y0) * .25f), new((k + 1) * .4f, (y1 - y0) * .25f), new((k + 1) * .4f, 0), tint, tint, tint, tint);
                rim[k] = s.Vertex(P(a0, y1), cone ? new Vector3(Mathf.Cos(a0) * .6f, .8f, Mathf.Sin(a0) * .6f).normalized : Vector3.up, new(Mathf.Cos(a0) * .5f + .5f, Mathf.Sin(a0) * .5f + .5f), tint);
            }
            var apex = s.Vertex(new(c.x, cone ? y1 + r * .75f : y1, c.z), Vector3.up, new(.5f, .5f), tint);
            for (var k = 0; k < n; k++) s.Out(mat, apex, rim[k], rim[(k + 1) % n]);
        }

        // ------------------------------------------------------------------ street furniture and paint
        static readonly int Props = 6;
        void Street(Rect r, int i, int j, Transform root, bool outX, bool outZ)
        {
            var s = new Sheet(); void Line(Material m, Vector2 a, Vector2 b, float w)
            {
                var d = (b - a).normalized; var o = new Vector2(d.y, -d.x) * w / 2; var n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 5)); for (var k = 0; k < n; k++) { Vector2 p = Vector2.Lerp(a, b, k / (float)n), q = Vector2.Lerp(a, b, (k + 1f) / n); s.Quad(m, On(p.x - o.x, p.y - o.y, .012f), On(q.x - o.x, q.y - o.y, .012f), On(q.x + o.x, q.y + o.y, .012f), On(p.x + o.x, p.y + o.y, .012f)); }
            }
            void Mark(float w, System.Func<float, float, Vector2> at, float a, float b, int side)
            {   // the half of the road that belongs to this block: centre line, lane dashes, edge line
                Line(yellow, at(a, side * .16f), at(b, side * .16f), .12f); for (var l = Lane; l < w / 2 - 2.5f; l += Lane) for (var t = a + 2; t < b - 3; t += 9) Line(white, at(t, side * l), at(t + 3, side * l), .13f); Line(white, at(a, side * (w / 2 - .45f)), at(b, side * (w / 2 - .45f)), .11f);
            }
            if (!outX) { if (j + 1 < NZ && !outZ || j < 0) { var jj = j + 1; float o = 0; for (var side = -1; side <= 1; side += 2) Mark(RoadZ[jj], (t, l) => new(t, rz[jj] + l + o), rx[i] + RoadX[i] / 2 + 6, rx[i + 1] - RoadX[i + 1] / 2 - 6, side); } }
            if (!outZ) { if (i + 1 < NX && !outX || i < 0) { var ii = i + 1; for (var side = -1; side <= 1; side += 2) Mark(RoadX[ii], (t, l) => new(rx[ii] + l, t), rz[j] + RoadZ[j] / 2 + 6, rz[j + 1] - RoadZ[j + 1] / 2 - 6, side); } }
            if (!s.Empty) Reach.Add(s.Build("Paint", root, false), 0, 380);
            var f = new Sheet(); var trees = new List<Vector3>();
            void Along(Vector2 a, Vector2 b, Vector2 inn)
            {
                var len = Vector2.Distance(a, b); var d = (b - a) / len; var k = 0; for (var t = 9f; t < len - 7; t += 13, k++)
                {
                    var p = a + d * t + inn * 1.1f; var bin = k % 3 == 2 && R(2) == 0; if (k % 2 == 0) LampPost(f, p, -inn); else if (bin) Breakables.Bin(On(p.x, p.y, Kerb)); else trees.Add(On(p.x + inn.x * .3f, p.y + inn.y * .3f, Kerb));
                    if (k % 4 == 2) for (var c = 0; c < 3; c++) { var v = a + d * (t + 6.5f) + inn * (1.0f + c * 1.5f); var at = On(v.x, v.y, Kerb); if (c == 1) { f.Box(kerb, at - new Vector3(.34f, .2f, .34f), at + new Vector3(.34f, .6f, .34f), .5f); Stuff(); Ball(f, leaf, at + Vector3.up * .7f, .4f, .46f, Color.white); } else Cyl(f, at, .09f, at.y - .2f, at.y + .95f, pole, Color.white, false); Solid(root, at + Vector3.up * .5f, new(c == 1 ? .68f : .2f, 1.2f, c == 1 ? .68f : .2f)); }
                }
            }
            if (!outX || !outZ) { Vector2 sw = new(r.xMin, r.yMin), nw = new(r.xMin, r.yMax), se = new(r.xMax, r.yMin), ne = new(r.xMax, r.yMax); if (!(outZ && j < 0) && !outX) Along(sw, se, Vector2.up); if (!(outZ && j >= NZ - 1) && !outX) Along(nw, ne, Vector2.down); if (!(outX && i < 0) && !outZ) Along(sw, nw, Vector2.right); if (!(outX && i >= NX - 1) && !outZ) Along(se, ne, Vector2.left); }
            void LampPost(Sheet q, Vector2 p, Vector2 to) { var b = On(p.x, p.y, Kerb); Lamps.Add(b + new Vector3(to.x * 2.2f, 7.3f, to.y * 2.2f)); Breakables.Lamp(b, new(to.x, 0, to.y)); }
            if (!f.Empty) f.Build("Furniture", root).layer = Props; foreach (var t in trees) Tree(t, root, .55f);
        }
        static void Solid(Transform root, Vector3 at, Vector3 size) { var g = new GameObject("post") { isStatic = true }; g.transform.SetParent(root, false); var c = g.AddComponent<BoxCollider>(); c.center = at; c.size = size; }
        void Tree(Vector3 at, Transform root, float size)
        {
            var kind = TreeKinds[R(3)]; var near = Art.Build(kind, root); var far = Art.Build(kind + "_far", near.transform); near.transform.localPosition = at; near.transform.localRotation = Quaternion.Euler(R(-2.5f,2.5f), R(0f, 360), R(-2.5f,2.5f)); var sc = size * R(.85f, 1.25f); near.transform.localScale = new Vector3(sc*R(.85f,1.15f), sc*R(.9f,1.3f), sc*R(.85f,1.15f));
            // Per-tree canopy colour variation (property block, no material clones): L-system trees shouldn't all be one green.
            var tint = Color.Lerp(new Color(.72f,.95f,.55f), new Color(1.15f,1.05f,.62f), (float)random.NextDouble()); var block = new MaterialPropertyBlock(); block.SetColor("_Color", tint); foreach(var rend in near.GetComponentsInChildren<Renderer>()) rend.SetPropertyBlock(block);
            near.transform.SetParent(root, true); var lod = near.AddComponent<LODGroup>(); var flat = Island.CardFor(kind, near.transform).GetComponent<Renderer>(); lod.SetLODs(new[] { new LOD(.5f, new Renderer[] { near.transform.GetChild(0).GetComponent<Renderer>() }), new LOD(.16f, far.GetComponentsInChildren<Renderer>()), new LOD(.012f, new[] { flat }) }); lod.RecalculateBounds(); Breakables.Tree(near.transform, near.transform.localScale.x);
        }
        // ------------------------------------------------------------------ places people need
        Material Flat(string key, float r, float g, float b, float smooth = .3f) => Art.Plain(key, new Color(r, g, b), smooth);
        void Fence(Sheet s, Transform root, Rect r, float gate) { foreach (var (a, b) in new[] { (new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax)), (new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax)), (new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax)), (new Vector2(r.xMin, r.yMin), new Vector2(r.center.x - gate, r.yMin)), (new Vector2(r.center.x + gate, r.yMin), new Vector2(r.xMax, r.yMin)) }) { var n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(a, b) / 4)); for (var k = 0; k <= n; k++) { var p = Vector2.Lerp(a, b, k / (float)n); var at = On(p.x, p.y, Kerb); s.Box(pole, at - new Vector3(.05f, 0, .05f), at + new Vector3(.05f, 1.7f, .05f)); if (k == n) continue; var q = Vector2.Lerp(a, b, (k + 1f) / n); var to = On(q.x, q.y, Kerb); foreach (var h in new[] { .35f, .95f, 1.6f }) s.Quad(pole, at + Vector3.up * (h - .04f), at + Vector3.up * h, to + Vector3.up * h, to + Vector3.up * (h - .04f)); foreach (var h in new[] { .35f, .95f, 1.6f }) s.Quad(pole, to + Vector3.up * (h - .04f), to + Vector3.up * h, at + Vector3.up * h, at + Vector3.up * (h - .04f)); } var mid = (a + b) / 2; Solid(root, On(mid.x, mid.y, 1), new(Mathf.Max(.2f, Mathf.Abs(b.x - a.x)), 3, Mathf.Max(.2f, Mathf.Abs(b.y - a.y)))); } }
        /// A building on level ground: windows m above a plain foot, with a flat roof.
        void House(Sheet s, Transform root, Rect r, float h, Material m, float ground) { var foot = ground - 3; var top = ground + h; var tint = new Color(R(.88f, 1.03f), R(.88f, 1.01f), R(.88f, 1.03f), 1); s.Box(trim, new(r.xMin - .1f, foot, r.yMin - .1f), new(r.xMax + .1f, ground + .7f, r.yMax + .1f), .25f, false, tint * .7f); s.Box(m, new(r.xMin, ground + .7f, r.yMin), new(r.xMax, top, r.yMax), Bay, false, tint); s.Box(trim, new(r.xMin - .45f, top - .5f, r.yMin - .45f), new(r.xMax + .45f, top - .08f, r.yMax + .45f), .25f, true, tint * .95f); s.Box(trim, new(r.xMin - .3f, top, r.yMin - .3f), new(r.xMax + .3f, top + .7f, r.yMax + .3f), .25f, true, tint); s.Box(roof, new(r.xMin + .3f, top + .5f, r.yMin + .3f), new(r.xMax - .3f, top + .72f, r.yMax - .3f), .25f, true, tint * .75f); s.Box(metal, new(r.center.x - 2, top + .7f, r.center.y - 1.5f), new(r.center.x + 2, top + 2.2f, r.center.y + 1.5f), .25f, true, tint * .85f); Solid(root, new(r.center.x, ground + h / 2, r.center.y), new(r.width, h + 6, r.height)); }
        /// A flat shape laid on the ground, following the hills.
        void Lay(Sheet s, Material m, Rect r, float up) { int nx = Mathf.CeilToInt(r.width / 5), nz = Mathf.CeilToInt(r.height / 5); for (var a = 0; a < nx; a++) for (var b = 0; b < nz; b++) { float x0 = Mathf.Lerp(r.xMin, r.xMax, a / (float)nx), x1 = Mathf.Lerp(r.xMin, r.xMax, (a + 1f) / nx), z0 = Mathf.Lerp(r.yMin, r.yMax, b / (float)nz), z1 = Mathf.Lerp(r.yMin, r.yMax, (b + 1f) / nz); s.Quad(m, On(x0, z0, up), On(x0, z1, up), On(x1, z1, up), On(x1, z0, up), new(x0, z0), new(x0, z1), new(x1, z1), new(x1, z0)); } }
        static Rect Mid(Rect r, float w, float h, float dx = 0, float dz = 0) => new(r.center.x - w / 2 + dx, r.center.y - h / 2 + dz, w, h);
        void Board(Sheet s, Material face, Vector3 at, float w, float h) { s.Box(pole, at + new Vector3(-w / 2 + .2f, 0, -.08f), at + new Vector3(-w / 2 + .4f, 1.4f, .08f)); s.Box(pole, at + new Vector3(w / 2 - .4f, 0, -.08f), at + new Vector3(w / 2 - .2f, 1.4f, .08f)); s.Box(face, at + new Vector3(-w / 2, 1.3f, -.12f), at + new Vector3(w / 2, 1.3f + h, .12f)); }

        internal void Hospital(Sheet s, Rect r, Transform root)
        {
            var white = Flat("hospital", .9f, .92f, .93f); var cross = Art.Plain("cross", new Color(.9f, .04f, .07f), .4f, 0, 1.2f); var y = Height(r.center.x, r.center.y) + Kerb + .4f; var plaster = fronts["f_plaster"]; float w = r.width - 26, d = r.height - 34; House(s, root, Mid(r, w * .62f, d * .55f, 0, d * .18f), 26, plaster, y); House(s, root, Mid(r, w * .24f, d * .8f, -w * .38f, d * .05f), 15, plaster, y); House(s, root, Mid(r, w * .24f, d * .8f, w * .38f, d * .05f), 15, plaster, y);
            var front = r.center.y + d * .18f - d * .275f; foreach (var (cx, cy, k) in new[] { (r.center.x, y + 21, 2.6f), (r.center.x, y + 6, 1f) }) { var z = front - (k > 2 ? .35f : 6.3f); s.Box(white, new(cx - 1.7f * k, cy - 1.7f * k, z), new(cx + 1.7f * k, cy + 1.7f * k, z + .3f)); s.Box(cross, new(cx - .42f * k, cy - 1.3f * k, z - .12f), new(cx + .42f * k, cy + 1.3f * k, z)); s.Box(cross, new(cx - 1.3f * k, cy - .42f * k, z - .12f), new(cx + 1.3f * k, cy + .42f * k, z)); }
            s.Box(white, new(r.center.x - 9, y + 3.8f, front - 6), new(r.center.x + 9, y + 4.4f, front)); foreach (var sx in new[] { -8.5f, 8.2f }) s.Box(metal, new(r.center.x + sx, y - 2, front - 5.8f), new(r.center.x + sx + .3f, y + 3.8f, front - 5.5f));   // where the ambulances pull in
            var pad = new Vector3(r.center.x, y + 26.8f, r.center.y + d * .18f); s.Box(asphalt, pad - new Vector3(8, 0, 8), pad + new Vector3(8, .35f, 8)); foreach (var q in new[] { -2.4f, 1.8f }) s.Box(this.white, pad + new Vector3(q, .35f, -3), pad + new Vector3(q + .6f, .39f, 3)); s.Box(this.white, pad + new Vector3(-2, .35f, -.3f), pad + new Vector3(2, .39f, .3f));
            Lay(s, asphalt, Rect.MinMaxRect(r.xMin + Walk, r.yMin + Walk, r.xMax - Walk, front - 1), Kerb + .03f); for (var x = r.xMin + 12; x < r.xMax - 12; x += 3.2f) if (Mathf.Abs(x - r.center.x) > 11) s.Quad(this.white, On(x, r.yMin + 8, Kerb + .05f), On(x, r.yMin + 13, Kerb + .05f), On(x + .14f, r.yMin + 13, Kerb + .05f), On(x + .14f, r.yMin + 8, Kerb + .05f)); Sites.Add(("hospital", "Elmwood Hospital", On(r.center.x, r.yMin - 4)));
        }
        internal void School(Sheet s, Rect r, Transform root)
        {
            var y = Height(r.center.x, r.center.y) + Kerb + .4f; float w = r.width - 24, d = r.height - 24; var brick = fronts["f_brick"]; House(s, root, Mid(r, w * .9f, 15, 0, d / 2 - 9), 12, brick, y); House(s, root, Mid(r, 15, d * .55f, -w / 2 + 12, d * .08f), 12, brick, y); House(s, root, Mid(r, 11, 11, 0, d / 2 - 14), 18, brick, y);
            var face = Flat("clock", .95f, .94f, .88f); var z = r.center.y + d / 2 - 14 - 5.5f; s.Box(face, new(r.center.x - 1.6f, y + 13.6f, z - .15f), new(r.center.x + 1.6f, y + 16.8f, z)); s.Box(pole, new(r.center.x - .1f, y + 15.2f, z - .22f), new(r.center.x + .1f, y + 16.5f, z - .15f)); s.Box(pole, new(r.center.x - .1f, y + 15.1f, z - .22f), new(r.center.x + .9f, y + 15.3f, z - .15f));
            Lay(s, Flat("yard", .42f, .36f, .33f, .15f), Rect.MinMaxRect(r.xMin + Walk + 2, r.yMin + Walk + 2, r.xMax - Walk - 2, r.yMax - Walk - 2), Kerb + .03f); var court = Mid(r, 26, 15, w * .16f, -d * .12f); Lay(s, Flat("court", .1f, .32f, .42f, .25f), court, Kerb + .05f); foreach (var sx in new[] { -1, 1 }) { var at = On(court.center.x + sx * 13.5f, court.center.y, Kerb); s.Box(pole, at - new Vector3(.08f, 0, .08f), at + new Vector3(.08f, 3.4f, .08f)); s.Box(face, at + new Vector3(-sx * .5f - .05f, 2.7f, -.9f), at + new Vector3(-sx * .5f + .05f, 3.9f, .9f)); s.Box(Flat("hoop", 1, .35f, .1f), at + new Vector3(-sx * .8f - .25f, 3, -.25f), at + new Vector3(-sx * .8f + .25f, 3.05f, .25f)); }
            Fence(s, root, Rect.MinMaxRect(r.xMin + Walk, r.yMin + Walk, r.xMax - Walk, r.yMax - Walk), 5); Board(s, Art.Plain("schoolsign", new Color(.95f, .75f, .1f), .4f), On(r.center.x + 11, r.yMin + 3.4f, Kerb), 5, 1.5f); var bus = Art.Build("traffic_bus", root, null, Art.Body("traffic_bus", new Color(.98f, .68f, .06f))); bus.transform.SetPositionAndRotation(On(r.center.x + w * .3f, r.yMin + Walk + 7, Kerb), Quaternion.Euler(0, 90, 0)); Solid(root, bus.transform.position + Vector3.up * 1.5f, new(9, 3, 2.6f)); Sites.Add(("school", "Meridian High School", On(r.center.x, r.yMin - 4)));
        }
        internal void Ground(Sheet s, Rect r, Transform root)
        {
            var turf = new[] { Flat("turf0", .16f, .42f, .13f, .1f), Flat("turf1", .2f, .5f, .16f, .1f) }; float w = Mathf.Min(r.width, r.height) - 44, l = Mathf.Max(r.width, r.height) - 40; var tall = r.height > r.width; if (!tall) (w, l) = (r.height - 44, r.width - 40); Rect At(float a, float b, float c, float d) => tall ? Rect.MinMaxRect(r.center.x + a, r.center.y + b, r.center.x + c, r.center.y + d) : Rect.MinMaxRect(r.center.x + b, r.center.y + a, r.center.x + d, r.center.y + c);
            Lay(s, Flat("track", .55f, .2f, .14f, .12f), At(-w / 2 - 6, -l / 2 - 6, w / 2 + 6, l / 2 + 6), Kerb + .04f); for (var k = 0; k < 10; k++) Lay(s, turf[k % 2], At(-w / 2, -l / 2 + l * k / 10, w / 2, -l / 2 + l * (k + 1) / 10), Kerb + .07f);
            void Mark(float a, float b, float c, float d) => Lay(s, white, At(Mathf.Min(a, c), Mathf.Min(b, d), Mathf.Max(a, c), Mathf.Max(b, d)), Kerb + .1f); float e = w / 2 - 1.5f, f = l / 2 - 1.5f, t = .13f; Mark(-e, -f, e, -f + t); Mark(-e, f - t, e, f); Mark(-e, -f, -e + t, f); Mark(e - t, -f, e, f); Mark(-e, -t / 2, e, t / 2); foreach (var q in new[] { -1, 1 }) { Mark(-9, q * f, -9 + t, q * (f - 9)); Mark(9 - t, q * f, 9, q * (f - 9)); Mark(-9, q * (f - 9), 9, q * (f - 9 + t)); }
            for (var k = 0; k < 28; k++) { float a0 = k / 28f * 6.2832f, a1 = (k + 1) / 28f * 6.2832f; Vector3 C(float a, float q) => On(r.center.x + Mathf.Cos(a) * q, r.center.y + Mathf.Sin(a) * q, Kerb + .1f); s.Quad(white, C(a1, 5.87f), C(a1, 6), C(a0, 6), C(a0, 5.87f)); }
            foreach (var q in new[] { -1, 1 }) { Vector3 G(float a, float up) { var p = At(a, q * f, a, q * f); return On(p.x, p.y, up); } foreach (var a in new[] { -3.6f, 3.6f }) { s.Box(white, G(a, 0) - new Vector3(.07f, 0, .07f), G(a, 0) + new Vector3(.07f, 2.6f, .07f)); Solid(root, G(a, 1.2f), new(.2f, 2.6f, .2f)); } var lo = Vector3.Min(G(-3.6f, 2.5f), G(3.6f, 2.5f)) - Vector3.one * .07f; var hi = Vector3.Max(G(-3.6f, 2.5f), G(3.6f, 2.5f)) + Vector3.one * .07f; s.Box(white, lo, hi); }
            // Stands down both sides, and lights at the corners.
            var seats = new[] { Flat("seat0", .85f, .1f, .16f), Flat("seat1", .12f, .3f, .7f) }; foreach (var q in new[] { -1, 1 }) for (var k = 0; k < 6; k++) { float a = q * (w / 2 + 7.5f + k * .9f), b = q * (w / 2 + 8.4f + k * .9f); var p = At(Mathf.Min(a, b), -l * .34f, Mathf.Max(a, b), l * .34f); var y = Height(p.center.x, p.center.y) + Kerb; s.Box(trim, new(p.xMin, y - 2, p.yMin), new(p.xMax, y + .45f + k * .45f, p.yMax)); s.Box(seats[k % 2], new(p.xMin + .1f, y + .45f + k * .45f, p.yMin + .3f), new(p.xMax - .1f, y + .72f + k * .45f, p.yMax - .3f)); if (k == 3) Solid(root, new(p.center.x, y + 1.5f, p.center.y), new(p.width + 4, 3, p.height + 0)); }
            foreach (var qa in new[] { -1, 1 }) foreach (var qb in new[] { -1, 1 }) { var p = At(qa * (w / 2 + 8), qb * (l / 2 + 5), qa * (w / 2 + 8), qb * (l / 2 + 5)); var at = On(p.x, p.y, Kerb); s.Box(pole, at - new Vector3(.2f, 0, .2f), at + new Vector3(.2f, 17, .2f)); s.Box(metal, at + new Vector3(-1.8f, 16, -.25f), at + new Vector3(1.8f, 18.4f, .25f)); Solid(root, at + Vector3.up * 2, new(.5f, 4, .5f)); }
            for (var k = 0; k < 10; k++) { var x = R(r.xMin + 4, r.xMax - 4); Tree(On(x, k % 2 == 0 ? r.yMin + 4.5f : r.yMax - 4.5f, Kerb), root, .6f); } Sites.Add(("ground", "Rebels Ground", On(r.center.x, r.center.y)));
        }
        void Park(Rect r, Transform root) { for (var k = 0; k < 26; k++) { float x = R(r.xMin + 9, r.xMax - 9), z = R(r.yMin + 9, r.yMax - 9); Tree(On(x, z, Kerb), root, R(.7f, 1.1f)); } }

        void Crossing(int i, int j)
        {
            Sheet s = new(), s2 = new(); float x = rx[i], z = rz[j], w = RoadX[i] / 2, d = RoadZ[j] / 2;
            void Zebra(Vector2 c, Vector2 along, float half) { var o = new Vector2(-along.y, along.x); for (var t = -half + 1; t < half - .8f; t += 1.25f) { Vector2 a = c + along * t, p = a - o * 1.5f, q = a + o * 1.5f, e = along * .3f; s.Quad(white, On(p.x - e.x, p.y - e.y, .012f), On(q.x - e.x, q.y - e.y, .012f), On(q.x + e.x, q.y + e.y, .012f), On(p.x + e.x, p.y + e.y, .012f)); } }
            if (j < NZ - 1) Zebra(new(x, z + d + 3.4f), Vector2.right, w); if (j > 0) Zebra(new(x, z - d - 3.4f), Vector2.right, w); if (i < NX - 1) Zebra(new(x + w + 3.4f, z), Vector2.down, d); if (i > 0) Zebra(new(x - w - 3.4f, z), Vector2.down, d); s.Build($"Crossing {i},{j}", transform, false);
            // Signals for every way in: a post on the far corner with an arm out over the lanes, and a line to stop at.
            var f = new Sheet(); var root = new GameObject("Signals").transform; root.SetParent(transform, false); foreach (var (dx, dz) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) })
            {
                if (i - dx < 0 || i - dx >= NX || j - dz < 0 || j - dz >= NZ) continue; Vector3 way = new(dx, 0, dz), right = new(dz, 0, -dx); var mine = dz != 0 ? w : d; var cross = dz != 0 ? d : w; var big = mine >= 10; var set = (i + j) % 2 * 2 + (dz != 0 ? 0 : 1);
                { var c = new Vector2(x, z) - new Vector2(dx, dz) * (cross + 5.5f) + new Vector2(dz, -dx) * (mine * .5f); Vector2 e = new Vector2(dz, -dx) * (mine * .5f - .25f), b = new Vector2(dx, dz) * .22f; Vector3 P(Vector2 q) => On(q.x, q.y, .013f); s2.Quad(white, P(c - e - b), P(c - e + b), P(c + e + b), P(c + e - b)); }
                var foot = On(x + way.x * (cross + 1.3f) + right.x * (mine + 1.3f), z + way.z * (cross + 1.3f) + right.z * (mine + 1.3f), Kerb); var tall = big ? 6.3f : 5.2f; void Bar(Vector3 a, Vector3 b, float r) => f.Box(pole, Vector3.Min(a, b) - Vector3.one * r, Vector3.Max(a, b) + Vector3.one * r); Bar(foot, foot + Vector3.up * tall, .08f); var reach = mine * (big ? .95f : .75f) + 1.3f; var tip = foot + Vector3.up * tall - right * reach; Bar(foot + Vector3.up * tall, tip, .055f);
                void Head(Vector3 top) { Vector3 side = right * .21f, back = way * .13f; void Face(Material m, float r, float y, float o) { var c = top + Vector3.up * y - way * (.13f + o); const int n = 10; var hub = f.Vertex(c, -way, default); var ring = new int[n]; for (var k = 0; k < n; k++) { var a = k * Mathf.PI * 2 / n; ring[k] = f.Vertex(c + (right * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * r, -way, default); } for (var k = 0; k < n; k++) f.Out(m, hub, ring[k], ring[(k + 1) % n]); } f.Box(hood, Vector3.Min(top - side - back, top + side + back) + Vector3.down * 1.18f, Vector3.Max(top - side - back, top + side + back)); for (var k = 0; k < 3; k++) { var y = -.21f - k * .38f; Face(pole, .175f, y, .004f); Face(k == 0 ? stop[set] : k == 1 ? slow[set] : go[set], .145f, y, .010f); var lid = top + Vector3.up * (y + .17f) - way * .24f; f.Box(pole, Vector3.Min(lid - right * .16f - way * .11f, lid + right * .16f + way * .11f), Vector3.Max(lid - right * .16f - way * .11f, lid + right * .16f + way * .11f) + Vector3.up * .02f); } }
                Head(tip + right * .25f + Vector3.up * .35f); if (big) Head(tip + right * (reach * .45f) + Vector3.up * .35f); Head(foot + Vector3.up * 3.6f - way * .22f); Solid(root, foot + Vector3.up * 2, new(.24f, 4, .24f));
            }
            Reach.Add(s2.Build($"Lines {i},{j}", transform, false), 0, 420); if (!f.Empty) f.Build("Lights", root, false).layer = Props;
        }
        /// Lights the lamps: 0 go, 1 get ready to stop, 2 stop. Even and odd junctions, each for the north-south road and the other.
        public void Signals() { for (var k = 0; k < 4; k++) { var c = Traffic.Light(k / 2, 0, k % 2 == 0); stop[k].SetColor("_Emit", new Color(1, .06f, .03f, c == 2 ? -7 : -.02f)); slow[k].SetColor("_Emit", new Color(1, .5f, .03f, c == 1 ? -6 : -.02f)); go[k].SetColor("_Emit", new Color(.1f, 1, .45f, c == 0 ? -5 : -.02f)); } }
        /// Evening: windows, shops and street lamps come on.
        public void Glow(float n) { lamp.SetColor("_Emit", new Color(1, .84f, .6f, -Mathf.Lerp(.4f, 11, n))); foreach (var m in shops) m.SetColor("_Emit", new Color(1, 1, 1, Mathf.Lerp(.42f, 1.35f, n))); foreach (var m in fronts.Values) m.SetColor("_Emit", new Color(1, 1, 1, Mathf.Lerp(.1f, .85f, n))); Signs(n); }
        // A plan of the streets for the mini map: one pixel is half a metre.
        void DrawMap() { Map = Draw(new(238, 231, 214, 255), new(38, 34, 46, 255), new(12, 11, 16, 255), new(255, 212, 64, 255)); Plain = Draw(new(205, 210, 216, 255), new(38, 43, 51, 255), new(24, 28, 34, 255), new(250, 205, 90, 255)); }
        Texture2D Draw(Color32 road, Color32 block, Color32 rim, Color32 wide)
        {
            int w = Mathf.CeilToInt(Bounds.width + 40) * 2, h = Mathf.CeilToInt(Bounds.height + 40) * 2; var map = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 }; var px = new Color32[w * h];
            var ix = new byte[w]; var iz = new byte[h]; for (var a = 0; a < w; a++) for (var i = 0; i < NX; i++) { var d = Mathf.Abs(Bounds.xMin - 20 + a * .5f - rx[i]) - RoadX[i] / 2; if (d < 0) ix[a] = (byte)(RoadX[i] > 20 ? 3 : 2); else if (d < 1.5f && ix[a] == 0) ix[a] = 1; } for (var b = 0; b < h; b++) for (var j = 0; j < NZ; j++) { var d = Mathf.Abs(Bounds.yMin - 20 + b * .5f - rz[j]) - RoadZ[j] / 2; if (d < 0) iz[b] = (byte)(RoadZ[j] > 20 ? 3 : 2); else if (d < 1.5f && iz[b] == 0) iz[b] = 1; }
            for (var b = 0; b < h; b++) for (var a = 0; a < w; a++) { float x = Bounds.xMin - 20 + a * .5f, z = Bounds.yMin - 20 + b * .5f; var inside = x > Bounds.xMin - 11 && x < Bounds.xMax + 11 && z > Bounds.yMin - 11 && z < Bounds.yMax + 11; var v = Mathf.Max(ix[a], iz[b]); px[b * w + a] = !inside ? new Color32(0, 0, 0, 0) : v == 0 ? block : v == 3 ? wide : v == 2 ? road : rim; } map.SetPixels32(px); map.Apply(); return map;
        }
        public Vector2 MapUV(Vector3 p) => new((p.x - Bounds.xMin + 20) / (Map.width * .5f), (p.z - Bounds.yMin + 20) / (Map.height * .5f));
    }
}
