using System; using System.Collections; using System.Collections.Generic; using System.Text; using UnityEngine;
namespace PMW
{
    /// The island round the city, baked by tools/unity/world/bake_island.py. Land, roads and houses go up tile by tile;
    /// only the tiles round the player are solid.
    public partial class Island : MonoBehaviour
    {
        [Serializable, UnityEngine.Scripting.Preserve] public class Road { [UnityEngine.Scripting.Preserve] public int kind, start, count; [UnityEngine.Scripting.Preserve] public string name; [UnityEngine.Scripting.Preserve] public float width; [NonSerialized] public float step; }   // 0 trail, 1 street, 2 coast, 3 mountain, 4 highway, 5 circuit
        [Serializable, UnityEngine.Scripting.Preserve] public class Gate { [UnityEngine.Scripting.Preserve] public int side, line, road; }
        [Serializable, UnityEngine.Scripting.Preserve] public class Site { [UnityEngine.Scripting.Preserve] public string kind, name; [UnityEngine.Scripting.Preserve] public float x, y, z, turn, size; [UnityEngine.Scripting.Preserve] public int road; }
        [Serializable, UnityEngine.Scripting.Preserve] class Head { [UnityEngine.Scripting.Preserve] public int width, height, points, joins, buildings, trees; [UnityEngine.Scripting.Preserve] public float x0, z0, step; [UnityEngine.Scripting.Preserve] public Road[] roads; [UnityEngine.Scripting.Preserve] public Gate[] gates; [UnityEngine.Scripting.Preserve] public Site[] sites; }
        public static Island I; static Head head; static ushort[] land; public static Vector3[] P; static int[] joins; static float[] houses, trees; static byte[] flag; static int[] owner; static float halfX, halfZ;
        public static Road[] Roads => head.roads; public static Gate[] Gates => head.gates; public static Site[] Sites => head.sites; public static int Owner(int k) => owner[k];
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; head = null; land = null; }

        public static void Load(Rect city)
        {
            halfX = city.width / 2; halfZ = city.height / 2; if (head != null) return; var d = Resources.Load<TextAsset>("World/island").bytes; var cut = Array.IndexOf(d, (byte)'\n'); head = JsonUtility.FromJson<Head>(Encoding.UTF8.GetString(d, 0, cut)); var at = cut + 1;
            var n = head.width * head.height; land = new ushort[n]; Buffer.BlockCopy(d, at, land, 0, n * 2); at += (n + n % 2) * 2; float[] F(int c) { var f = new float[c]; Buffer.BlockCopy(d, at, f, 0, c * 4); at += c * 4; return f; }
            var p = F(head.points * 3); P = new Vector3[head.points]; for (var i = 0; i < P.Length; i++) P[i] = new(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]); joins = new int[head.joins * 2]; Buffer.BlockCopy(d, at, joins, 0, joins.Length * 4); at += joins.Length * 4; houses = F(head.buildings * 10); trees = F(head.trees * 4); flag = new byte[head.points]; Buffer.BlockCopy(d, at, flag, 0, flag.Length); Forest.Load(head.width, head.height, head.x0, head.z0, head.step);
            owner = new int[P.Length]; for (var r = 0; r < Roads.Length; r++) { var q = Roads[r]; var len = 0f; for (var k = q.start; k < q.start + q.count; k++) { owner[k] = r; if (k > q.start) len += Vector3.Distance(P[k], P[k - 1]); } q.step = len / Mathf.Max(1, q.count - 1); }
        }
        /// How far outside the city's streets a place is.
        public static float Out(float x, float z) { float a = Mathf.Max(Mathf.Abs(x) - halfX, 0), b = Mathf.Max(Mathf.Abs(z) - halfZ, 0); return a == 0 ? b : b == 0 ? a : Mathf.Sqrt(a * a + b * b); }
        static float Cell(int i, int j) => land[Mathf.Clamp(j, 0, head.height - 1) * head.width + Mathf.Clamp(i, 0, head.width - 1)] * .01f - 60;
        public static float Height(float x, float z) { float u = (x - head.x0) / head.step, v = (z - head.z0) / head.step; int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v); u -= i; v -= j; return Mathf.Lerp(Mathf.Lerp(Cell(i, j), Cell(i + 1, j), u), Mathf.Lerp(Cell(i, j + 1), Cell(i + 1, j + 1), u), v); }
        public static int Nearest(Vector3 p) { var best = 0; var near = 1e18f; for (var i = 0; i < P.Length; i++) { float x = P[i].x - p.x, z = P[i].z - p.z, d = x * x + z * z; if (d < near) { near = d; best = i; } } return best; }
        /// Which way the road runs at one of its points.
        public static Vector3 Along(int k) { var r = Roads[owner[k]]; int a = Mathf.Max(k - 1, r.start), b = Mathf.Min(k + 1, r.start + r.count - 1); return (P[b] - P[a]).normalized; }

        // ------------------------------------------------------------------ tiles
        public const int Soil = 10; const int Cells = 50; class Tile { public int i, j; public Vector3 mid; public GameObject far, near, hard, wood; public bool built, wet; public Sheet fence; public UnityEngine.Mesh hemmed; public readonly List<int> roads = new(), houses = new(), trees = new(), sites = new(); }
        Tile[,] tiles; int TX, TZ; float Size => Cells * head.step; static Material wornMat; public static Material Worn { get { if (!wornMat) { wornMat = new Material(Resources.Load<Shader>("Shaders/PMWDecal")); wornMat.SetTexture("_MainTex", Art.Tex("road_decals")); } return wornMat; } }
        Forest woods; Material mud; Material worn, ground, sea, dirt, gravel, asphalt, tile, wall; Material[] cards, paints, tins; City city; static readonly string[] Kinds = { "tree_round", "tree_tall", "tree_island", "forest_pine", "forest_oak", "forest_beech" }; static readonly float[] Tall = { 4.19f, 7.45f, 4.07f, 19.4f, 14.01f, 11.22f }, Grow = { 1.9f, 1.6f, 1.9f, .95f, .95f, 1 };
        readonly List<CapsuleCollider> trunks = new(); readonly List<(Transform t, int kind)> real = new(); readonly List<Tile> round = new(9); readonly int[] realUsed = new int[3]; float lookAt; readonly List<(float d, int k)> close = new();

        public IEnumerator Generate(City c)
        {
            I = this; city = c; asphalt = c.asphalt; yield return null; woods = new GameObject("Forest").AddComponent<Forest>(); woods.Grow(head.trees); yield return null; ground = new Material(Art.Surface("grass", Color.white, .3f, .08f, 1)) { name = "land" }; ground.SetFloat("_Land", 1); ground.SetTexture("_Area", Resources.Load<Texture2D>("World/ground")); float w = World.Size.x, h = World.Size.y, m = World.Metres; ground.SetVector("_AreaST", new Vector4(1 / (m * w), 1 / (m * h), World.CityAt.x / w, 1 - World.CityAt.y / h));
            yield return null; Forest.Floor(ground); mud = new Material(Art.Lit) { name = "mud road" }; mud.SetTexture("_MainTex", Art.Tex("forest_mud")); mud.SetTexture("_Bump", Art.Tex("forest_mud_nor_gl")); mud.SetFloat("_BumpAmount", 1.5f); mud.SetFloat("_UseAlpha", .3f); mud.SetFloat("_Mud", 1); mud.SetTexture("_Area", Resources.Load<Texture2D>("World/ground")); mud.SetVector("_AreaST", ground.GetVector("_AreaST")); Forest.Floor(mud); Grass.Begin(ground); sea = new Material(Resources.Load<Shader>("Shaders/PMWWater")); sea.SetTexture("_Bump", Art.Tex("waves_nor_gl")); worn = Worn; dirt = Art.Surface("concrete", new Color(.62f, .47f, .32f), .3f, .1f, 1, .6f); gravel = Art.Surface("concrete", new Color(.5f, .47f, .42f), .5f, .1f, 1, .3f); tile = Art.Surface("rooftile", new Color(.86f, .36f, .22f), .8f, .22f, 1.3f); Trades(); Survey(); wall = Art.Surface("plaster", new Color(.92f, .88f, .8f), .25f, .2f, .5f);
            yield return null; paints = new Material[5]; tins = new Material[6]; for (var k = 0; k < 6; k++) tins[k] = Art.Surface("corrugated", new[] { new Color(.62f, .16f, .1f), new(.1f, .3f, .5f), new(.72f, .6f, .16f), new(.16f, .4f, .27f), new(.8f, .8f, .78f), new(.75f, .36f, .1f) }[k] * 1.25f, .8f, .42f, 1.2f); for (var k = 0; k < 5; k++) paints[k] = Art.Surface("plaster", new[] { new Color(.95f, .9f, .8f), new(.9f, .72f, .58f), new(.72f, .8f, .84f), new(.94f, .84f, .6f), new(.8f, .55f, .45f) }[k], .25f, .2f, .5f);
            yield return null; cards = Cards;
            yield return null; TX = Mathf.CeilToInt((head.width - 1f) / Cells); TZ = Mathf.CeilToInt((head.height - 1f) / Cells); tiles = new Tile[TX, TZ]; for (var i = 0; i < TX; i++) for (var j = 0; j < TZ; j++) { var t = tiles[i, j] = new Tile { i = i, j = j, mid = new(head.x0 + (i + .5f) * Size, 0, head.z0 + (j + .5f) * Size), wet = true }; for (var a = 0; a <= Cells && t.wet; a += 2) for (var b = 0; b <= Cells; b += 2) if (Cell(i * Cells + a, j * Cells + b) > -3) { t.wet = false; break; } }
            yield return null; foreach (var r in Roads) for (var k = r.start; k < r.start + r.count - 1; k++) At((P[k] + P[k + 1]) / 2).roads.Add(k); for (var k = 0; k < head.buildings; k++) At(new(houses[k * 10], 0, houses[k * 10 + 1])).houses.Add(k); for (var k = 0; k < head.trees; k++) At(new(trees[k * 4], 0, trees[k * 4 + 2])).trees.Add(k); for (var k = 0; k < Sites.Length; k++) At(new(Sites[k].x, 0, Sites[k].z)).sites.Add(k);
            yield return null; var s = new Sheet(); const float far = 30000; s.Quad(sea, new(-far, 0, -far), new(-far, 0, far), new(far, 0, far), new(far, 0, -far), new(-far, -far), new(-far, far), new(far, far), new(far, -far)); s.Build("Sea", transform, false); yield return null; Graph(); yield return null; Ramps(); yield return null; Watch(); yield return null; Landmarks(); yield return null; Colours(); yield return null; foreach (var t in Round(Vector3.zero, 1)) { Raise(t); Firm(t); yield return null; } yield return null; StartCoroutine(Rest()); StartCoroutine(Trim()); yield return null; Folk();
        }
        Tile At(Vector3 p) => tiles[Mathf.Clamp(Mathf.FloorToInt((p.x - head.x0) / Size), 0, TX - 1), Mathf.Clamp(Mathf.FloorToInt((p.z - head.z0) / Size), 0, TZ - 1)];
        List<Tile> Round(Vector3 p, int n) { round.Clear(); var c = At(p); for (var r = 0; r <= n; r++) for (var i = c.i - r; i <= c.i + r; i++) for (var j = c.j - r; j <= c.j + r; j++) if (Mathf.Max(Mathf.Abs(i - c.i), Mathf.Abs(j - c.j)) == r && i >= 0 && j >= 0 && i < TX && j < TZ) round.Add(tiles[i, j]); return round; }
        /// The rest of the island goes up a little every frame, nearest first, while the intro and the title play.
        IEnumerator Rest()
        {
            yield return null; var all = new List<Tile>(); foreach (var t in tiles) if (!t.built) all.Add(t); var clock = new System.Diagnostics.Stopwatch();
            while (all.Count > 0) { clock.Restart(); var me = Game.I && Game.I.player ? Game.I.player.transform.position : Vector3.zero; all.Sort((a, b) => (b.mid - me).sqrMagnitude.CompareTo((a.mid - me).sqrMagnitude)); var most = Intro.Playing ? 3 : Title.Open || Menu.Open ? 14 : 4; while (all.Count > 0 && clock.ElapsedMilliseconds < most) { var t = all[^1]; all.RemoveAt(all.Count - 1); if (!t.built) Raise(t); } yield return null; }
            Debug.Log($"[pmw] island up in {Time.realtimeSinceStartup:0.0}s");
        }
        void Update()
        {
            if (!Game.I || !Game.I.player) return; var me = Game.I.player.transform.position; var mine = At(me); if (!mine.hard) { Raise(mine); Firm(mine); } if (Time.unscaledTime < lookAt) return; lookAt = Time.unscaledTime + .15f;
            foreach (var t in Round(me + Game.I.player.rb.linearVelocity * 2, 1)) if (!t.hard) { Raise(t); Firm(t); break; }
            foreach (var t in tiles) { var d = Mathf.Max(Mathf.Abs(t.mid.x - me.x), Mathf.Abs(t.mid.z - me.z)) / Size; if (d > 2.6f && t.hard) { Destroy(t.near.GetComponent<MeshFilter>().sharedMesh); Destroy(t.near); Destroy(t.hard); t.near = t.hard = null; if (t.far) t.far.SetActive(true); } if (t.wood) { var on = d < 4; if (t.wood.activeSelf != on) t.wood.SetActive(on); } }
            Trunks(me); Regrow(me);
        }
        /// The trees you could hit are solid, and the closest few are the real thing rather than a picture.
        public void Pictures(bool on) { foreach (var t in tiles) if (t.wood) t.wood.GetComponent<MeshRenderer>().enabled = on; }
        void Trunks(Vector3 me)
        {
            close.Clear(); if (Out(me.x, me.z) > 20) foreach (var t in Round(me, 1)) if (Mathf.Abs(t.mid.x - me.x) < Size / 2 + 70 && Mathf.Abs(t.mid.z - me.z) < Size / 2 + 70) foreach (var k in t.trees) { if (fallen.ContainsKey(k)) continue; float x = trees[k * 4] - me.x, z = trees[k * 4 + 2] - me.z, d = x * x + z * z; if (d < 4900) close.Add((d, k)); } close.Sort((a, b) => a.d.CompareTo(b.d));
            while (trunks.Count < 40) { var g = new GameObject("trunk"); g.transform.SetParent(transform, false); var c = g.AddComponent<CapsuleCollider>(); c.radius = .32f; c.height = 6; c.center = new(0, 2, 0); trunks.Add(c); }
            for (var n = 0; n < trunks.Count; n++) { var on = n < close.Count; if (trunks[n].gameObject.activeSelf != on) trunks[n].gameObject.SetActive(on); if (on) { var p = Tree(close[n].k); if (trunks[n].transform.position != p) trunks[n].transform.position = p; } }
            if (real.Count == 0) for (var n = 0; n < 24; n++) { var g = Art.Build(Kinds[n % 3] + "_far", transform, null, null, 6); g.SetActive(false); real.Add((g.transform, n % 3)); }
            System.Array.Clear(realUsed, 0, realUsed.Length); for (var n = 0; n < Mathf.Min(close.Count, 40); n++) { var k = close[n].k; Shape(k, out var kind, out var size, out var turn); if (kind > 2 || realUsed[kind] >= 8) continue; var g = real[realUsed[kind]++ * 3 + kind].t; g.gameObject.SetActive(true); g.SetPositionAndRotation(Tree(k), Quaternion.Euler(0, turn, 0)); g.localScale = Vector3.one * size; } for (var kind = 0; kind < 3; kind++) for (var n = realUsed[kind]; n < 8; n++) real[n * 3 + kind].t.gameObject.SetActive(false);
        }
        // ------------------------------------------------------------------ trees that come down
        const int MaxFallenTreePool = 12; readonly Dictionary<int, GameObject> fallen = new(); readonly List<(int kind, GameObject tree)> treePool = new(); readonly List<int> back = new();
        public void Strike(Vehicle p, Breakables.Test meets)
        {
            for (var n = 0; n < close.Count && n < 24; n++) { var k = close[n].k; if (fallen.ContainsKey(k)) continue; var at = Tree(k); if (!meets(at, out var hard) || hard < Breakables.Need(at, 1)) continue; Fell(p, k, at, hard); return; }
        }
        void Fell(Vehicle p, int k, Vector3 at, float hard)
        {
            Shape(k, out var kind, out var size, out var turn); foreach (var c in trunks) if ((c.transform.position - at).sqrMagnitude < .1f) c.gameObject.SetActive(false); foreach (var (t, _) in real) if ((t.position - at).sqrMagnitude < .1f) t.gameObject.SetActive(false); Hide(k, true);
            GameObject g = null; for (var i = treePool.Count - 1; i >= 0; i--) if (treePool[i].kind == kind) { g = treePool[i].tree; treePool.RemoveAt(i); break; } if (!g) g = Art.Build(Kinds[kind] + (kind > 2 ? "" : "_far"), transform, null, null, 2); else g.SetActive(true);
            g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, turn, 0)); g.transform.localScale = Vector3.one * size; Breakables.Topple(g, p.rb.linearVelocity, hard, 300, 5 / size, .3f / size, out _); fallen[k] = g; Breakables.Impact(p, at, hard, false);
        }
        /// Folds a tree's picture away, or puts it back.
        void Hide(int k, bool gone) { var t = At(new(trees[k * 4], 0, trees[k * 4 + 2])); if (!t.wood) return; var m = t.wood.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; var i = t.trees.IndexOf(k) * 16; if (gone) { for (var q = 0; q < 16; q++) v[i + q] = Vector3.zero + Vector3.down * 90; } else { var s = new Sheet(); Card(s, k); var w = s.Mesh(out _); w.vertices.CopyTo(v, i); Destroy(w); } m.vertices = v; }
        void Regrow(Vector3 me) { if (fallen.Count == 0) return; back.Clear(); foreach (var (k, _) in fallen) if ((Tree(k) - me).sqrMagnitude > 350 * 350) back.Add(k); foreach (var k in back) { var g = fallen[k]; Shape(k, out var kind, out _, out _); Breakables.Rest(g.GetComponent<Rigidbody>(), g.GetComponent<CapsuleCollider>()); g.SetActive(false); if (treePool.Count < MaxFallenTreePool) treePool.Add((kind, g)); else Destroy(g); fallen.Remove(k); Hide(k, false); } }
        public static Vector3 Tree(int k) => new(trees[k * 4], trees[k * 4 + 1] - .1f, trees[k * 4 + 2]);
        public static int Kind(int k) => Mathf.Clamp((int)trees[k * 4 + 3], 0, 5); public bool Gone(int k) => fallen.Count > 0 && fallen.ContainsKey(k);
        public static void Shape(int k, out int kind, out float size, out float turn) { var v = trees[k * 4 + 3]; kind = Mathf.Clamp((int)v, 0, 5); var f = v - kind; size = Grow[kind] * (.75f + f * .6f); turn = f * 3600 % 360; }

        // ------------------------------------------------------------------ land
        Mesh Land(Tile t, int step)
        {
            int n = Cells / step + 1; var v = new List<Vector3>(n * n + n * 4); var nor = new List<Vector3>(v.Capacity); var uv = new List<Vector2>(v.Capacity); var ix = new List<int>(n * n * 6); int i0 = t.i * Cells, j0 = t.j * Cells; var g = head.step;
            float Y(int i, int j, float x, float z) { var o = Out(x, z); return Cell(i, j) - (o < 60 ? 1.4f : o < 82 ? .12f : 0); }
            for (var a = 0; a < n; a++) for (var b = 0; b < n; b++) { int i = i0 + a * step, j = j0 + b * step; float x = head.x0 + i * g, z = head.z0 + j * g; v.Add(new(x, Y(i, j, x, z), z)); nor.Add(new Vector3(Cell(i - step, j) - Cell(i + step, j), 2 * g * step, Cell(i, j - step) - Cell(i, j + step)).normalized); uv.Add(new(x, z)); }
            for (var a = 0; a < n - 1; a++) for (var b = 0; b < n - 1; b++) { int p = a * n + b, q = p + n; ix.Add(p); ix.Add(p + 1); ix.Add(q + 1); ix.Add(p); ix.Add(q + 1); ix.Add(q); }
            void Hem(int from, int by) { for (var k = 0; k < n; k++) { var s = from + k * by; v.Add(v[s] + Vector3.down * 9); nor.Add(nor[s]); uv.Add(uv[s]); if (k == 0) continue; int c = v.Count - 1, d = c - 1, e = s - by; ix.Add(e); ix.Add(s); ix.Add(c); ix.Add(e); ix.Add(c); ix.Add(d); ix.Add(e); ix.Add(c); ix.Add(s); ix.Add(e); ix.Add(d); ix.Add(c); } } Hem(0, 1); Hem((n - 1) * n, 1); Hem(0, n); Hem(n - 1, n);
            var m = new Mesh { name = $"land {t.i},{t.j}" }; m.SetVertices(v); m.SetNormals(nor); m.SetUVs(0, uv); m.SetTriangles(ix, 0); m.RecalculateBounds(); return m;
        }
        GameObject Show(string name, Mesh m, Material mat, bool shadows) { var g = new GameObject(name); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g; }

        /// Everything there is to see on a tile, once.
        void Raise(Tile t)
        {
            if (t.built) return; t.built = true; if (!t.wet) t.far = Show($"Far {t.i},{t.j}", Land(t, 2), ground, false);
            if (t.roads.Count > 0) { var s = new Sheet(); foreach (var k in t.roads) Stretch(s, k); Reach.Add(s.Build($"Roads {t.i},{t.j}", transform), 420, 0); }
            if (t.houses.Count > 0) { var s = new Sheet(); foreach (var k in t.houses) House(s, k); Reach.Add(s.Build($"Houses {t.i},{t.j}", transform), 620, 0); }
            foreach (var k in t.sites) Place(Sites[k]);
            if (t.roads.Count > 0 || t.sites.Count > 0) { var s = new Sheet(); t.fence = new Sheet(); foreach (var k in t.roads) Hem(s, t.fence, k); foreach (var k in t.sites) Round_(s, t.fence, Sites[k]); if (!s.Empty) Reach.Add(s.Build($"Fences {t.i},{t.j}", transform), 0, 230); else t.fence = null; }
            if (t.trees.Count > 0) { var s = new Sheet(); foreach (var k in t.trees) Card(s, k); t.wood = s.Build($"Trees {t.i},{t.j}", transform); }
        }
        /// Makes a tile solid, and its land fine.
        void Firm(Tile t)
        {
            var m = Land(t, 1); t.near = Show($"Near {t.i},{t.j}", m, ground, true); t.near.layer = Soil; t.near.AddComponent<MeshCollider>().sharedMesh = m; if (t.far) t.far.SetActive(false); t.hard = new GameObject($"Solid {t.i},{t.j}"); t.hard.transform.SetParent(transform, false);
            if (t.roads.Count > 0) { var s = new Sheet(); foreach (var k in t.roads) Bed(s, k); var q = s.Mesh(out _); t.hard.AddComponent<MeshCollider>().sharedMesh = q; if (t.roads.Exists(k => Forest.Wood(Roads[owner[k]]))) { s = new Sheet(); foreach (var k in t.roads) if (Forest.Wood(Roads[owner[k]])) Bed(s, k, true); var g = new GameObject("mud") { layer = Forest.Mud }; g.transform.SetParent(t.hard.transform, false); g.AddComponent<MeshCollider>().sharedMesh = s.Mesh(out _); } }
            if (t.fence != null && !t.fence.Empty) { var g = new GameObject("fence"); g.transform.SetParent(t.hard.transform, false); if (!t.hemmed) t.hemmed = t.fence.Mesh(out _); g.AddComponent<MeshCollider>().sharedMesh = t.hemmed; }
            foreach (var k in t.houses) { var o = k * 10; var kind = (int)houses[o + 6]; var h = kind == 3 ? 5 : houses[o + 5]; var g = new GameObject("house"); g.transform.SetParent(t.hard.transform, false); g.transform.SetPositionAndRotation(new(houses[o], houses[o + 8] + h / 2, houses[o + 1]), Quaternion.Euler(0, houses[o + 2] * Mathf.Rad2Deg, 0)); g.AddComponent<BoxCollider>().size = new(houses[o + 3], h + 4, houses[o + 4]); }
        }
        static Material[] cardMats; static readonly Mesh[] cardMesh = new Mesh[6];
        static Material[] Cards { get { if (cardMats != null && cardMats[0]) return cardMats; cardMats = new Material[6]; for (var k = 0; k < 6; k++) { var m = cardMats[k] = new Material(Art.Lit) { name = "card" + k }; m.SetTexture("_MainTex", Art.Tex("card_" + Kinds[k])); m.SetFloat("_Cut", .4f); m.EnableKeyword("_CUTOUT"); m.renderQueue = 2450; m.SetFloat("_Smooth", .1f); m.SetColor("_Color", k > 2 ? Color.white : new Color(1.05f, 1, .82f)); if (k > 2) { m.SetFloat("_Near", Forest.Far - 7); m.SetFloat("_Soft", 1); } } return cardMats; } }
        /// One tree's picture on its own, for trees that have a model but are far off.
        public static GameObject CardFor(string kind, Transform parent)
        {
            var i = System.Array.IndexOf(Kinds, kind); if (!cardMesh[i]) { var s = new Sheet(); var u = Vector3.up * Tall[i]; for (var q = 0; q < 2; q++) { var d = Quaternion.Euler(0, q * 90, 0) * Vector3.right * (Tall[i] / 2); for (var back = 0; back < 2; back++) { if (back == 1) d = -d; int a = s.Vertex(-d, Vector3.up, new(0, 0)), b = s.Vertex(-d + u, Vector3.up, new(0, 1)), c = s.Vertex(d + u, Vector3.up, new(1, 1)), e = s.Vertex(d, Vector3.up, new(1, 0)); s.Tri(Cards[i], a, b, c); s.Tri(Cards[i], a, c, e); } } cardMesh[i] = s.Mesh(out _); }
            var g = new GameObject("card"); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = cardMesh[i]; g.AddComponent<MeshRenderer>().sharedMaterial = Cards[i]; return g;
        }
        void Card(Sheet s, int k)
        {
            Shape(k, out var kind, out var size, out var turn); var p = Tree(k); var h = Tall[kind] * size; for (var q = 0; q < 2; q++) { var d = Quaternion.Euler(0, turn + q * 90, 0) * Vector3.right * (h / 2); var u = Vector3.up * h; for (var back = 0; back < 2; back++) { if (back == 1) d = -d; int a = s.Vertex(p - d, Vector3.up, new(0, 0)), b = s.Vertex(p - d + u, Vector3.up, new(0, 1)), c = s.Vertex(p + d + u, Vector3.up, new(1, 1)), e = s.Vertex(p + d, Vector3.up, new(1, 0)); s.Tri(cards[kind], a, b, c); s.Tri(cards[kind], a, c, e); } }
        }

        // ------------------------------------------------------------------ roads
        static float Lift(int kind) => .02f + kind * .018f;
        /// A point across the road at one of its points. Where it meets the city it takes on the city's own slope.
        Vector3 Edge(int k, float across, float up = 0) { var f = Along(k); var p = P[k] + new Vector3(f.z, 0, -f.x).normalized * across; var o = Out(p.x, p.z); var w = Mathf.Clamp01((130 - o) / 50); if (w > 0) p.y = Mathf.Lerp(p.y, City.Hills(p.x, p.z), w * w * (3 - 2 * w)); p.y += up + Lift(Roads[owner[k]].kind); return p; }
        static void Strip(Sheet s, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) => s.Quad(m, a, b, c, d, new(a.x, a.z), new(b.x, b.z), new(c.x, c.z), new(d.x, d.z));
        const float Verge = 9;   // how far the shoulder takes to meet the grass: long and flat, so it is never a ramp
        /// No other road touching this stretch.
        static bool Free(int k) => (flag[k] & flag[k + 1] & 1) != 0;
        /// Does this side of a muddy road have a rail here? Everywhere, but for bridges, which have their own, and the mouths of other roads and of places that open on to it.
        static bool Railed(int k, int q)
        {
            var r = Roads[owner[k]]; if (!Forest.Wood(r) || k >= r.start + r.count - 1 || (flag[k] & 2) != 0) return false; var e = q * (r.width / 2 + RailAt);
            for (var n = 0; n < 2; n++) { var p = I.Edge(k + n, e); if (Others(p.x, p.z, k) < 1.1f || Yard_(p.x, p.z, .3f) || Apron(p, -Aside(k, q))) return false; } return true;
        }
        /// Clearance from every road but this stretch of this one.
        static float Others(float x, float z, int me) { var best = 1e9f; foreach (var k in I.At(new(x, 0, z)).roads) { if (owner[k] == owner[me] && Mathf.Abs(k - me) < 8) continue; var a = P[k]; var b = P[k + 1]; float ex = b.x - a.x, ez = b.z - a.z, t = Mathf.Clamp01(((x - a.x) * ex + (z - a.z) * ez) / (ex * ex + ez * ez)), dx = x - a.x - ex * t, dz = z - a.z - ez * t; best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz) - Roads[owner[k]].width / 2); } return best; }
        const float RailAt = 1.45f; static Vector3 Aside(int k, int side) { var f = Along(k); return new Vector3(f.z, 0, -f.x).normalized * -side; }
        /// How far a place is from the edge of the nearest road, near enough for planting.
        public static float Clear(float x, float z) { var best = 1e9f; if (I) foreach (var k in I.At(new(x, 0, z)).roads) { var a = P[k]; var b = P[k + 1]; float ex = b.x - a.x, ez = b.z - a.z, t = Mathf.Clamp01(((x - a.x) * ex + (z - a.z) * ez) / (ex * ex + ez * ez)), dx = x - a.x - ex * t, dz = z - a.z - ez * t; best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz) - Roads[owner[k]].width / 2); } return best; }
        void Bed(Sheet s, int k, bool wood = false)
        {
            var r = Roads[owner[k]]; if (Forest.Wood(r) != wood) return; if (wood) for (var q = -1; q <= 1; q += 2) { if (!Railed(k, q)) continue; var e = q * (r.width / 2 + RailAt); Vector3 a = Edge(k, e, -.6f), b = Edge(k + 1, e, -.6f), u = Vector3.up * 1.95f; s.Quad(asphalt, a, a + u, b + u, b); s.Quad(asphalt, b, b + u, a + u, a); } var w = r.width / 2; var j = k + 1; Strip(s, asphalt, Edge(k, -w), Edge(j, -w), Edge(j, w), Edge(k, w)); if ((flag[k] & 18) == 16) { var y = Free(k) ? .1f : -.07f; const float o = 6.5f; for (var q = -1; q <= 1; q += 2) { Vector3 p0 = Edge(k, q * (w + o), y), p1 = Edge(j, q * (w + o), y), p2 = Edge(j, q * (w + o + Verge), y - .36f), p3 = Edge(k, q * (w + o + Verge), y - .36f); if (q > 0) Strip(s, asphalt, p0, p1, p2, p3); else Strip(s, asphalt, p1, p0, p3, p2); } Strip(s, asphalt, Edge(k, -w - o, y), Edge(j, -w - o, y), Edge(j, -w - .15f, y), Edge(k, -w - .15f, y)); Strip(s, asphalt, Edge(k, w + .15f, y), Edge(j, w + .15f, y), Edge(j, w + o, y), Edge(k, w + o, y)); Strip(s, asphalt, Edge(k, -w - .15f, y), Edge(j, -w - .15f, y), Edge(j, -w), Edge(k, -w)); Strip(s, asphalt, Edge(k, w), Edge(j, w), Edge(j, w + .15f, y), Edge(k, w + .15f, y)); } else if ((flag[k] & 2) == 0) { Strip(s, asphalt, Edge(k, -w - Verge, -.26f), Edge(j, -w - Verge, -.26f), Edge(j, -w), Edge(k, -w)); Strip(s, asphalt, Edge(k, w), Edge(j, w), Edge(j, w + Verge, -.26f), Edge(k, w + Verge, -.26f)); }
            for (var q = 0; q < 2; q++) if ((flag[k] & flag[j] & (q == 0 ? 4 : 8)) != 0) { var e = (q == 0 ? -1 : 1) * (w + .3f); Vector3 a = Edge(k, e, -.5f), b = Edge(j, e, -.5f), u = Vector3.up * 1.7f; s.Quad(asphalt, a, a + u, b + u, b); s.Quad(asphalt, b, b + u, a + u, a); }
        }
        /// Mud: worn into ruts, with its edges lost in the leaves, and a rail where the trees come close.
        void Muddy(Sheet s, int k)
        {
            var r = Roads[owner[k]]; var w = r.width / 2; var j = k + 1; float v0 = (k - r.start) * r.step / 8.6f, v1 = v0 + r.step / 8.6f; var at = new[] { -w - 1.9f, -w + .1f, -2.1f, -1.55f, -.9f, 0, .9f, 1.55f, 2.1f, w - .1f, w + 1.9f }; var up = new[] { -.05f, .01f, .03f, -.045f, .02f, .05f, .02f, -.045f, .03f, .01f, -.05f }; var row = new int[22];
            for (var i = 0; i < 11; i++) { var edge = i is 0 or 10 ? 0 : 1f; for (var e = 0; e < 2; e++) { var q = e == 0 ? k : j; row[i * 2 + e] = s.Vertex(Edge(q, at[i], up[i]), Rise(q), new(.5f + at[i] / 8.6f, e == 0 ? v0 : v1), new Color(1, 1, 1, edge > 0 ? 1 : .004f)); } } for (var i = 0; i < 10; i++) { int a = row[i * 2], b = row[i * 2 + 1], c = row[i * 2 + 3], d = row[i * 2 + 2]; s.Tri(mud, a, b, c); s.Tri(mud, a, c, d); }
            var dip = -.26f * 1.9f / Verge; for (var q = -1; q <= 1; q += 2) { Vector3 p0 = Edge(k, q * (w + 1.9f), -.05f), p1 = Edge(j, q * (w + 1.9f), -.05f), p2 = Edge(j, q * (w + Verge), -.26f), p3 = Edge(k, q * (w + Verge), -.26f); if (q > 0) Strip(s, ground, p0, p1, p2, p3); else Strip(s, ground, p1, p0, p3, p2); }
            for (var q = -1; q <= 1; q += 2) { if (!Railed(k, q)) continue; var e = q * (w + RailAt); Vector3 a = Edge(k, e, dip), b = Edge(j, e, dip); Forest.Rail(s, a, b, Aside(k, q)); }
            Signs(s, k, dip);
        }
        /// How wet the mud is here, by the picture on it.
        public float Mire(Vector3 p) { var best = 1e9f; float u = 0, v = 0; foreach (var k in At(p).roads) { var r = Roads[owner[k]]; if (!Forest.Wood(r)) continue; var a = P[k]; var b = P[k + 1]; float ex = b.x - a.x, ez = b.z - a.z, l = ex * ex + ez * ez, t = Mathf.Clamp01(((p.x - a.x) * ex + (p.z - a.z) * ez) / l), dx = p.x - a.x - ex * t, dz = p.z - a.z - ez * t, d = dx * dx + dz * dz; if (d >= best) continue; best = d; var side = (dx * ez - dz * ex) / Mathf.Sqrt(l); u = .5f + side / 8.6f; v = (k - r.start + t) * r.step / 8.6f; } return best < 1e8f ? Tread.Mire(u, v) : 0; }
        /// The watch tower stands by the forest trail, where the fewest trees have to give way.
        void Watch()
        {
            var r = System.Array.Find(Roads, q => q.name == "forest trail"); if (r == null) return; var near = World.ToGame(new(1122, 103)); var best = -1f; Vector3 at = default; for (var k = r.start + 4; k < r.start + r.count - 4; k++) { if (Flat(P[k], near) > 170) continue; for (var q = -1; q <= 1; q += 2) { var p = Edge(k, q * (r.width / 2 + 15)); p.y = Height(p.x, p.z); if (Clear(p.x, p.z) < 9) continue; var room = 30f; foreach (var t in Round(p, 1)) foreach (var w in t.trees) room = Mathf.Min(room, Flat(Tree(w), p)); if (room > best) { best = room; at = p; } } } if (best > 0) { woods.Tower(at); Debug.Log($"[pmw] watch tower at {at}, nearest tree {best:0.0} m"); }
        }
        /// Lanterns in turn on either side of a woodland road, and arrows round the outside of its bends.
        void Signs(Sheet s, int k, float dip)
        {
            var r = Roads[owner[k]]; if (k < r.start + 3 || k > r.start + r.count - 5 || Forest.Deep(P[k].x, P[k].z) < .1f || !Free(k)) return; var w = r.width / 2; var n = k - r.start; if (n % 4 == 0) { var q = n % 8 == 0 ? 1 : -1; if (Forest.Loose(r, k) != q && Forest.Loose(r, k - 1) != q) { var post = Edge(k, q * (w + RailAt + .32f), dip); Forest.Lantern(s, post, Along(k), Aside(k, q)); Forest.Lit.Add(post + Aside(k, q) * .5f + Vector3.up * 4.8f); } }
            Vector3 a = P[k] - P[k - 2], b = P[k + 3] - P[k + 1]; a.y = b.y = 0; var turn = Vector3.SignedAngle(a, b, Vector3.up); if (Mathf.Abs(turn) > 15 && n % 2 == 0) { var q = turn > 0 ? -1 : 1; if (Forest.Loose(r, k) == q || Forest.Loose(r, k - 1) == q) return; var at = Edge(k, q * (w + RailAt + .75f), dip); var bisect = (Aside(k, q) - Along(k) * .55f).normalized; Forest.Chevron(s, at, bisect, b); var back = (Aside(k, q) + Along(k) * .55f).normalized; Forest.Chevron(s, at + Along(k) * 2.1f, back, -a); }
        }
        void Stretch(Sheet s, int k)
        {
            if (Forest.Wood(Roads[owner[k]]) && (flag[k] & 2) == 0) { Muddy(s, k); return; } var r = Roads[owner[k]]; var w = r.width / 2; var j = k + 1; var top = r.kind == 0 ? dirt : asphalt; Vector3 a = Edge(k, -w), b = Edge(j, -w), c = Edge(j, w), d = Edge(k, w), up = Vector3.Cross(b - a, d - a).normalized; Smooth(top, a, b, c, d, Rise(k), Rise(j)); var bridge = (flag[k] & 2) != 0; var side = r.kind == 0 ? dirt : gravel;
            void Smooth(Material m, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 n0, Vector3 n1) { int q0 = s.Vertex(p0, n0, new(p0.x, p0.z)), q1 = s.Vertex(p1, n1, new(p1.x, p1.z)), q2 = s.Vertex(p2, n1, new(p2.x, p2.z)), q3 = s.Vertex(p3, n0, new(p3.x, p3.z)); s.Tri(m, q0, q1, q2); s.Tri(m, q0, q2, q3); }
            if (bridge) { var u = Vector3.down * 1.3f; s.Quad(city.kerb, a + u, b + u, b, a); s.Quad(city.kerb, d, c, c + u, d + u); s.Quad(city.kerb, d + u, c + u, b + u, a + u); s.Quad(city.kerb, a, b, b + u, a + u); s.Quad(city.kerb, d + u, c + u, c, d); if ((k - r.start) % 5 == 0) { var g = Height(P[k].x, P[k].z); Block(s, city.kerb, new(P[k].x, 0, P[k].z), Along(k), w * .7f, .9f, Mathf.Min(g, 0) - 3, P[k].y - 1); } }
            else if ((flag[k] & 16) != 0 && !Free(k)) { Strip(s, asphalt, Edge(k, -w - 7, -.09f), Edge(j, -w - 7, -.09f), Edge(j, -w, -.05f), Edge(k, -w, -.05f)); Strip(s, asphalt, Edge(k, w, -.05f), Edge(j, w, -.05f), Edge(j, w + 7, -.09f), Edge(k, w + 7, -.09f)); }
            else if ((flag[k] & 16) != 0) { const float walk = 6.5f; Vector3 u = Vector3.up * .1f; for (var q = -1; q <= 1; q += 2) { Vector3 p0 = Edge(k, q * w), p1 = Edge(j, q * w), p2 = Edge(j, q * (w + walk)), p3 = Edge(k, q * (w + walk)), d0 = Edge(k, q * (w + walk + 5), -.12f), d1 = Edge(j, q * (w + walk + 5), -.12f); if (q < 0) { (p0, p1, p2, p3) = (p1, p0, p3, p2); (d0, d1) = (d1, d0); } s.Quad(city.kerb, p1, p0, p0 + u, p1 + u); s.Quad(city.kerb, p0, p1, p1 + u, p0 + u); Strip(s, city.pavement, p0 + u, p1 + u, p2 + u, p3 + u); Strip(s, ground, p3 + u, p2 + u, d1, d0); } if (k % 3 == 0 && (flag[k] & 1) != 0) for (var q = -1; q <= 1; q += 2) { var foot = Edge(k, q * (w + 1)); Breakables.Lamp(foot, Edge(k, 0) - foot); } }
            else { if (Free(k) && (k - r.start) % (r.kind == 4 ? 5 : 9) == 0 && r.kind is > 0 and < 5) { var q = (k - r.start) / (r.kind == 4 ? 5 : 9) % 2 * 2 - 1; var foot = Edge(k, q * (w + 1.1f), -.1f); Breakables.Lamp(foot, Edge(k, 0) - foot); } const float grit = 2.2f; var dip = -.26f * grit / Verge; Vector3 l0 = Edge(k, -w - grit, dip), l1 = Edge(j, -w - grit, dip), r0 = Edge(k, w + grit, dip), r1 = Edge(j, w + grit, dip); Strip(s, side, l0, l1, b, a); Strip(s, side, d, c, r1, r0); Strip(s, ground, Edge(k, -w - Verge, -.26f), Edge(j, -w - Verge, -.26f), l1, l0); Strip(s, ground, r0, r1, Edge(j, w + Verge, -.26f), Edge(k, w + Verge, -.26f)); }
            var paint = (flag[k] & flag[j] & 1) != 0; void Line(Material m, float x, float wide, float t0 = 0, float t1 = 1) { Vector3 p = Edge(k, x - wide / 2, .012f), q = Edge(j, x - wide / 2, .012f), e = Edge(j, x + wide / 2, .012f), f = Edge(k, x + wide / 2, .012f); s.Quad(m, Vector3.Lerp(p, q, t0), Vector3.Lerp(p, q, t1), Vector3.Lerp(f, e, t1), Vector3.Lerp(f, e, t0)); }
            if (paint && r.kind > 0)
            {
                if (r.kind == 5) { for (var q = -1; q <= 1; q += 2) for (var n = 0; n < 4; n++) Line((k * 4 + n) % 2 == 0 ? city.red0 : city.white, q * (w - .5f), 1, n / 4f, (n + 1) / 4f); if (k % 2 == 0) Line(city.white, 0, .14f, 0, .5f); }
                else { Line(city.white, -w + .45f, .15f); Line(city.white, w - .45f, .15f); if (r.kind == 1) Line(city.yellow, 0, .16f, 0, .45f); else { Line(city.yellow, -.16f, .13f); Line(city.yellow, .16f, .13f); } if (r.kind == 4) { Line(city.white, -w / 2, .14f, 0, .4f); Line(city.white, w / 2, .14f, 0, .4f); } }
            }
            // Wear: cracks, patches, oil, and rubber where people brake for a junction.
            if (r.kind > 0 && !bridge)
            {
                var h = (k * 7919 + 13) % 101; if (h < 42 || !paint) { var cell = !paint ? k % 2 == 0 ? 4 : h % 4 : h < 5 ? (flag[k] & 16) != 0 ? 5 : 3 : new[] { 0, 1, 2, 3, 6, 7, 0, 7 }[h % 8]; float wide = cell == 4 ? 2.1f : cell == 5 ? 1.5f : 2.6f + h % 5 * .5f, mid = ((h * 37) % 100 / 100f - .5f) * (r.width - wide - 1), t1 = cell == 4 ? 1 : wide / Mathf.Max(6, r.step); Wear(s, Vector3.Lerp(Edge(k, mid - wide / 2, .015f), Edge(j, mid - wide / 2, .015f), 0), Vector3.Lerp(Edge(k, mid - wide / 2, .015f), Edge(j, mid - wide / 2, .015f), t1), Vector3.Lerp(Edge(k, mid + wide / 2, .015f), Edge(j, mid + wide / 2, .015f), t1), Edge(k, mid + wide / 2, .015f), cell); }
            }
            for (var q = 0; q < 2; q++) if ((flag[k] & flag[j] & (q == 0 ? 4 : 8)) != 0) { var e = (q == 0 ? -1 : 1) * (w + .3f); Vector3 p = Edge(k, e), n = Edge(j, e), lo = Vector3.up * .42f, hi = Vector3.up * .82f; for (var beam = 0; beam < 2; beam++) { lo = Vector3.up * (.34f + beam * .34f); hi = lo + Vector3.up * .24f; s.Quad(city.metal, p + lo, p + hi, n + hi, n + lo); s.Quad(city.metal, n + lo, n + hi, p + hi, p + lo); } for (var t = 0; t < 2; t++) { var o = Vector3.Lerp(p, n, t * .5f); s.Box(city.pole, o - new Vector3(.06f, .3f, .06f), o + new Vector3(.06f, .96f, .06f)); } }
        }
        /// One of the eight kinds of road wear, on four corners.
        public static void Wear(Sheet s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, int cell) { float u = cell % 4 * .25f + .004f, v = cell < 4 ? .504f : .004f; s.Quad(Worn, a, b, c, d, new(u, v), new(u, v + .492f), new(u + .242f, v + .492f), new(u + .242f, v)); }

        // ------------------------------------------------------------------ ramps, out where there is room to land
        public readonly List<(Vector3 at, Vector3 way)> Launch = new();
        /// A tree near here that can be felled, for trying it out.
        public bool Victim(Vector3 p, out Vector3 at, out Vector3 way) { at = way = default; var best = 1e9f; foreach (var t in Round(p, 1)) foreach (var k in t.trees) { var q = Tree(k); var d = (q - p).sqrMagnitude; if (d > 900 && d < best && !fallen.ContainsKey(k) && Breakables.Need(q, 1) < 28) for (var a = 0; a < 12; a++) { var w = Quaternion.Euler(0, a * 30, 0) * Vector3.forward; var clear = true; foreach (var o in t.trees) if (o != k) { var e = Tree(o) - q; float z = Vector3.Dot(e, w), x = e.x * w.z - e.z * w.x; if (z > -34 && z < 30 && Mathf.Abs(x) < 4) { clear = false; break; } } var b = q - w * 28; if (clear && Mathf.Abs(Height(b.x, b.z) - q.y) < 2) { best = d; at = q; way = w; break; } } } return best < 1e8f; }
        void Ramps()
        {
            var made = 0; var last = Vector3.one * 1e6f; var s = new Sheet(); Material a = Art.Plain("gantry2", Ui.Acid, .4f), b = Art.Plain("gantry0", Ui.Ink, .4f), wood = Art.Surface("concrete", new Color(.55f, .4f, .26f), .4f, .2f, .6f);
            foreach (var r in Roads)
            {
                if (r.kind != 0 && r.kind != 4 && r.kind != 2) continue; for (var k = r.start + 14; k < r.start + r.count - 16 && made < 34; k++)
                {
                    if (Out(P[k].x, P[k].z) < 500 || (P[k] - last).sqrMagnitude < 800 * 800 || (flag[k] & 31) != 1) continue; var f = P[k + 6] - P[k]; f.y = 0; f.Normalize(); var n = new Vector3(f.z, 0, -f.x); var at = P[k] + n * (r.width / 2 + 17); var good = true; var y = Height(at.x, at.z);
                    for (var d = -40f; d <= 130 && good; d += 10) for (var e = -4; e <= 4 && good; e += 4) { var q = at + f * d + n * e; var h = Height(q.x, q.z) - y; if (h < 1.5f && Height(q.x, q.z) < 1 || Mathf.Abs(h) > (d < 16 ? 1.1f : 1.2f + d * .06f)) good = false; } if (!good) continue;
                    foreach (var t in Round(at, 1)) { foreach (var w in t.trees) { var o = Tree(w) - at; float z = Vector3.Dot(o, f), x = Vector3.Dot(o, n); if (Mathf.Abs(x) < 7 && z > -40 && z < 110) { good = false; break; } } foreach (var w in t.houses) if ((new Vector3(houses[w * 10], at.y, houses[w * 10 + 1]) - at).sqrMagnitude < 130 * 130) { good = false; break; } if (!good) break; } if (!good) continue;
                    foreach (var w in Sites) if ((new Vector3(w.x, at.y, w.z) - at).sqrMagnitude < 130 * 130) good = false; if (!good) continue;
                    made++; last = P[k]; const float half = 3.6f, len = 15, tall = 2.7f; Vector3 C(float x, float z, float up) { var q = at + n * x + f * (z - len); q.y = Height(q.x, q.z) + up; return q; } const int parts = 10; for (var i = 0; i < parts; i++) { float z0 = len * i / parts, z1 = len * (i + 1) / parts, h0 = tall * Mathf.Pow(i / (float)parts, 1.55f) - (i == 0 ? .15f : 0), h1 = tall * Mathf.Pow((i + 1f) / parts, 1.55f); s.Quad(i % 2 == 0 ? b : a, C(-half, z0, h0), C(-half, z1, h1), C(half, z1, h1), C(half, z0, h0)); s.Quad(wood, C(-half, z1, -1), C(-half, z1, h1), C(-half, z0, h0), C(-half, z0, -1)); s.Quad(wood, C(half, z0, -1), C(half, z0, h0), C(half, z1, h1), C(half, z1, -1)); }
                    s.Quad(wood, C(half, len, -1), C(half, len, tall), C(-half, len, tall), C(-half, len, -1)); city.Sites.Add(("ramp", $"Stunt ramp {made}", at)); Launch.Add((at, f));
                }
            }
            if (!s.Empty) { var g = s.Build("Ramps", transform); g.AddComponent<MeshCollider>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; } Debug.Log($"[pmw] {made} ramps");
        }
        Vector3 Rise(int k) { var f = Along(k); return Vector3.Cross(f, new Vector3(f.z, 0, -f.x)).normalized; }

        // ------------------------------------------------------------------ buildings
        /// A box turned to face any way: half its width, half its depth, bottom and top.
        Color wash = Color.white;       // what colour this building's stone is
        void Block(Sheet s, Material m, Vector3 at, Vector3 face, float hw, float hd, float y0, float y1, float scale = .25f, bool lid = true, float u0 = 0)
        {
            var from = m == city.trim && wash != Color.white ? s.Count : -1;
            face.y = 0; face.Normalize(); var r = new Vector3(face.z, 0, -face.x); Vector3 C(float a, float b, float y) => new(at.x + r.x * a * hw + face.x * b * hd, y, at.z + r.z * a * hw + face.z * b * hd); var h = (y1 - y0) * scale;
            void Side(float a0, float b0, float a1, float b1, float len) { len *= scale; s.Quad(m, C(a0, b0, y0), C(a0, b0, y1), C(a1, b1, y1), C(a1, b1, y0), new(u0, 0), new(u0, h), new(u0 + len, h), new(u0 + len, 0)); } Side(1, 1, -1, 1, hw * 2); Side(-1, 1, -1, -1, hd * 2); Side(-1, -1, 1, -1, hw * 2); Side(1, -1, 1, 1, hd * 2);
            if (lid) s.Quad(m, C(-1, -1, y1), C(-1, 1, y1), C(1, 1, y1), C(1, -1, y1), new(0, 0), new(0, hd * 2 * scale), new(hw * 2 * scale, hd * 2 * scale), new(hw * 2 * scale, 0));
            if (from >= 0) s.Dye(from, wash);
        }
        /// The shop windows along the bottom of a building.
        void Shops(Sheet s, Material m, Vector3 at, Vector3 face, float hw, float hd, float y0, float y1, float u) { face.y = 0; face.Normalize(); var r = new Vector3(face.z, 0, -face.x); Vector3 C(float a, float b, float y) => new(at.x + r.x * a * hw + face.x * b * hd, y, at.z + r.z * a * hw + face.z * b * hd); void Side(float a0, float b0, float a1, float b1, float len) { var n = Mathf.Max(1, Mathf.RoundToInt(len / 5.5f)); var first = Mathf.RoundToInt(u * 8) + (b0 > 0 ? 0 : 3); for (var k = 0; k < n; k++) { float t0 = k / (float)n, t1 = (k + 1f) / n, v = (first + k * 3) % 8 / 8f + .0012f, w = v + .1226f; Vector3 P(float t, float y) => C(Mathf.Lerp(a0, a1, t), Mathf.Lerp(b0, b1, t), y); s.Quad(m, P(t0, y0), P(t0, y1), P(t1, y1), P(t1, y0), new(v, .004f), new(v, .996f), new(w, .996f), new(w, .004f)); } } Side(1, 1, -1, 1, hw * 2); Side(-1, 1, -1, -1, hd * 2); Side(-1, -1, 1, -1, hw * 2); Side(1, -1, 1, 1, hd * 2); }
        void Gable(Sheet s, Material m, Material end, Vector3 at, Vector3 face, float hw, float hd, float y, float rise)
        {
            face.y = 0; face.Normalize(); var r = new Vector3(face.z, 0, -face.x); Vector3 C(float a, float b, float yy) => new(at.x + r.x * a * hw + face.x * b * hd, yy, at.z + r.z * a * hw + face.z * b * hd); const float o = 1.08f; var low = y - .15f; float len = hw * 2, up = Mathf.Sqrt(hd * hd + rise * rise);
            s.Quad(m, C(o, o, low), C(o, 0, y + rise), C(-o, 0, y + rise), C(-o, o, low), new(0, 0), new(0, up), new(len, up), new(len, 0)); s.Quad(m, C(-o, -o, low), C(-o, 0, y + rise), C(o, 0, y + rise), C(o, -o, low), new(0, 0), new(0, up), new(len, up), new(len, 0));
            for (var q = -1; q <= 1; q += 2) { Vector3 a = C(q, -q, y), b = C(q, 0, y + rise * .97f), c = C(q, q, y), n = r * q; int i = s.Vertex(a, n, new(0, 0)), j = s.Vertex(b, n, new(hd, rise)), l = s.Vertex(c, n, new(hd * 2, 0)); if (q > 0) s.Tri(end, i, j, l); else s.Tri(end, i, j, l); }
        }

        // ------------------------------------------------------------------ places
        Material Sticker(string kind) { var key = "sticker_" + kind; var m = Art.Plain(key, Color.white, .2f); if (m.GetFloat("_Cut") == 0) { m.SetTexture("_MainTex", Resources.Load<Texture2D>("UI/icons/" + kind)); m.SetFloat("_Cut", .5f); m.EnableKeyword("_CUTOUT"); m.SetFloat("_Cull", 0); } return m; }
        void Sign(Sheet s, Vector3 p, Vector3 f, string kind, float y0, float size, bool post = true) { var r = new Vector3(f.z, 0, -f.x) * size / 2; if (post) s.Box(city.pole, p + new Vector3(-.12f, -1, -.12f), p + new Vector3(.12f, y0 + size * .5f, .12f)); var a = p + Vector3.up * y0; var u = Vector3.up * size; for (var q = -1; q <= 1; q += 2) { var o = f * (.16f * q); var e = r * q; s.Quad(Sticker(kind), a + o + e, a + o + e + u, a + o - e + u, a + o - e); } }
        void Place(Site t)
        {
            var p = new Vector3(t.x, t.y, t.z); var f = Quaternion.Euler(0, t.turn, 0) * Vector3.forward; var r = new Vector3(f.z, 0, -f.x); var s = new Sheet(); var root = new GameObject(t.name).transform; root.SetParent(transform, false); var y = p.y; var z = t.size;
            void Hard(Vector3 at, float hw, float h, float hd) { var g = new GameObject("wall"); g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(new(at.x, y + h / 2, at.z), Quaternion.LookRotation(f)); g.AddComponent<BoxCollider>().size = new(hw * 2, h, hd * 2); }
            void Yard(float k) => Block(s, city.pavement, p, f, z * k, z * k, y - 1, y + .06f, .25f); void Hall(Material m, float hw, float hd, float h, float back, float scale = 1 / 28f) { var at = p - f * back; Block(s, city.trim, at, f, hw + .1f, hd + .1f, y - 1, y + .5f); Block(s, m, at, f, hw, hd, y + .5f, y + h, scale, false); Block(s, city.trim, at, f, hw + .3f, hd + .3f, y + h, y + h + .7f); Fit(s, at, f, hw, hd, y, h, t.kind is "garage" or "cars" or "bikes" or "mall" ? city.pole : city.trim, t.name.Length); Hard(at, hw, h, hd); }
            void Doors(Material m, int n, float wide, float h, float back, float hd) { for (var k = 0; k < n; k++) Block(s, m, p - f * (back - hd - .04f) + r * ((k - (n - 1) / 2f) * wide * 1.25f), f, wide / 2, .08f, y + .1f, y + h); }
            switch (t.kind)
            {
                case "street": case "circuit": case "drag": case "offroad": case "boss":
                    break;
                case "hospital": case "school": case "university": case "ground":
                    var n = city.Sites.Count; var box = t.kind == "ground" ? new Rect(p.x - 42, p.z - 55, 84, 110) : new Rect(p.x - 43, p.z - 43, 86, 86); if (t.kind == "hospital") city.Hospital(s, box, root); else if (t.kind == "ground") city.Ground(s, box, root); else city.School(s, box, root); city.Sites.RemoveRange(n, city.Sites.Count - n); Sign(s, p + f * (z - 6) + r * 12, f, t.kind, 5, 2.4f); break;
                case "fuel": Yard(.66f); Hall(wall, 7, 4.5f, 4.4f, z * .4f, .25f); Doors(city.fronts["f_glass"], 3, 3.4f, 3, z * .4f, 4.5f); var top = Art.Plain("fuel", new Color(.95f, .72f, .05f), .5f); for (var q = -1; q <= 1; q += 2) { Block(s, city.metal, p + r * (6 * q) + f * 3, f, .25f, .25f, y, y + 5); Block(s, tins[0], p + r * (6 * q) + f * 5.5f, f, .45f, .7f, y, y + 1.7f); Block(s, tins[0], p + r * (6 * q) + f * .5f, f, .45f, .7f, y, y + 1.7f); Hard(p + r * (6 * q) + f * 3, .5f, 3, 3.3f); } Block(s, top, p + f * 3, f, 10, 6, y + 5, y + 5.9f); Sign(s, p + f * (z * .62f) + r * 13, f, t.kind, 6, 2.8f); break;
                case "police": case "fire": Yard(.66f); Hall(t.kind == "fire" ? city.fronts["f_brick"] : city.fronts["f_stone"], 16, 8, 9.5f, z * .3f); Block(s, Art.Plain("band" + t.kind, t.kind == "fire" ? new Color(.8f, .06f, .05f) : new Color(.08f, .2f, .75f), .5f), p - f * (z * .3f), f, 16.15f, 8.15f, y + 4.4f, y + 5.4f); Doors(t.kind == "fire" ? tins[0] : city.fronts["f_glass"], t.kind == "fire" ? 4 : 3, 4.6f, 4, z * .3f, 8); Sign(s, p + f * (z * .62f) + r * 14, f, t.kind, 5.5f, 2.8f); break;
                case "garage": case "cars": case "bikes": Yard(.66f); var back = z * .3f; Hall(t.kind == "garage" ? tins[4] : city.fronts["f_glass"], z * .55f, 6.5f, 6.5f, back); Block(s, Art.Plain("band" + t.kind, t.kind == "garage" ? Ui.Acid : t.kind == "cars" ? Ui.Pink : Ui.Mint, .5f), p - f * back, f, z * .55f + .15f, 6.65f, y + 5.2f, y + 6.3f); if (t.kind == "garage") Doors(city.pole, 3, 4.4f, 4, back, 6.5f); else { var stock = t.kind == "cars" ? new[] { "car_kitsune", "car_tempest", "car_brigand" } : new[] { "bike_vector", "bike_nightjar", "bike_wasp" }; for (var q = 0; q < 3; q++) { var g = Art.Build(stock[q], root); g.transform.SetPositionAndRotation(p + r * ((q - 1) * 6) + f * 4 + Vector3.up * .08f, Quaternion.LookRotation(f + r * .5f)); Hard(p + r * ((q - 1) * 6) + f * 4, .9f, 1.4f, 1.6f); } } Sign(s, p + f * (z * .62f) + r * (z * .5f), f, t.kind, 5.5f, 2.8f); break;
                case "mall": Yard(.68f); Hall(wall, 28, 11, 12, z * .32f, .25f); Shops(s, city.shops[0], p - f * (z * .32f), f, 28.1f, 11.1f, y + .1f, y + 4.7f, 0); Block(s, Art.Plain("bandmall", Ui.Pink, .5f), p - f * (z * .32f), f, 28.2f, 11.2f, y + 5, y + 6); Sign(s, p - f * (z * .32f - 11.4f), f, t.kind, 7, 4, false); Sign(s, p + f * (z * .6f) + r * 20, f, t.kind, 6, 3); break;
                case "safe": Yard(.6f); Hall(city.fronts["f_brick"], 7, 5, 6.5f, 4); Gable(s, tile, city.trim, p - f * 4, f, 7, 5, y + 7, 2.6f); Doors(Art.Plain("safedoor", Ui.Mint, .5f), 1, 3.4f, 3, 4, 5); Sign(s, p + f * (z * .6f) + r * 8, f, t.kind, 4.5f, 2.2f); break;
                case "port": Yard(.66f); Port(s, p, f, r, z, Hard); Sign(s, p + f * (z * .62f) + r * 18, f, t.kind, 6, 3); break;
                default: Yard(.6f); if (t.name.Contains("Light") || t.name.Contains("Tower")) { var neon = t.name.Contains("Neon"); for (var q = 0; q < 7; q++) Block(s, neon ? q % 2 == 0 ? Art.Plain("neon0", Ui.Pink, .5f, 0, 2) : city.fronts["f_glass"] : q % 2 == 0 ? city.white : tins[0], p - f * 3, f, 2.6f - q * .15f, 2.6f - q * .15f, y + q * 4, y + q * 4 + 4, .1f); Block(s, city.lamp, p - f * 3, f, 1.2f, 1.2f, y + 28, y + 30); Hard(p - f * 3, 2.6f, 28, 2.6f); } else { Block(s, city.pole, p - f * 4, f, 3, 2, y, y + 2.4f); Block(s, city.pavement, p - f * 4, f, 3.6f, 2.6f, y + 2.4f, y + 2.6f); Hard(p - f * 4, 3, 2.6f, 2); } Sign(s, p + r * 5, f, t.kind, 3.5f, 2); break;
            }
            if (!s.Empty) Reach.Add(s.Build("Built", root), 480, 2600); Reach.Under(root, 0, 190, "Built");   // the bikes, riders and parked cars of a place are only for those who go there
        }

        // ------------------------------------------------------------------ the way from anywhere to anywhere
        struct Leg { public int to, a, b; public float len; }       // a and b: points along a road, or -1 for a straight line
        readonly List<Vector3> node = new(); readonly List<List<Leg>> legs = new(); readonly List<(int point, int node)>[] onRoad = new List<(int, int)>[1024]; int cityNodes;
        void Graph()
        {
            node.Clear(); legs.Clear(); int Add(Vector3 p) { node.Add(p); legs.Add(new()); return node.Count - 1; } void Tie(int a, int b, float len, int p, int q) { legs[a].Add(new Leg { to = b, len = len, a = p, b = q }); legs[b].Add(new Leg { to = a, len = len, a = q, b = p }); }
            for (var i = 0; i < city.NX; i++) for (var j = 0; j < city.NZ; j++) Add(city.Node(i, j)); cityNodes = node.Count; int N(int i, int j) => i * city.NZ + j; for (var i = 0; i < city.NX; i++) for (var j = 0; j < city.NZ; j++) { if (i > 0) Tie(N(i - 1, j), N(i, j), city.rx[i] - city.rx[i - 1], -1, -1); if (j > 0) Tie(N(i, j - 1), N(i, j), city.rz[j] - city.rz[j - 1], -1, -1); }
            var at = new Dictionary<int, int>(); var on = new SortedSet<int>[Roads.Length]; for (var r = 0; r < Roads.Length; r++) on[r] = new() { Roads[r].start, Roads[r].start + Roads[r].count - 1 }; foreach (var k in joins) on[owner[k]].Add(k);
            for (var r = 0; r < Roads.Length; r++) { var list = onRoad[r] = new(); var last = -1; foreach (var k in on[r]) { at[k] = Add(P[k]); list.Add((k, at[k])); if (last >= 0) Tie(at[last], at[k], (k - last) * Roads[r].step * (Roads[r].kind == 0 ? 1.7f : Roads[r].kind == 4 ? .85f : 1), last, k); last = k; } }
            for (var k = 0; k < joins.Length; k += 2) Tie(at[joins[k]], at[joins[k + 1]], Vector3.Distance(P[joins[k]], P[joins[k + 1]]) + 2, -1, -1); foreach (var g in Gates) { int i = g.side < 2 ? g.line : g.side == 2 ? city.NX - 1 : 0, j = g.side >= 2 ? g.line : g.side == 0 ? city.NZ - 1 : 0; var s = Roads[g.road].start; Tie(at[s], N(i, j), Vector3.Distance(P[s], city.Node(i, j)), -1, -1); }
        }
        /// Where a place touches the network: the point on the road, and the ways off along it.
        (Vector3 at, int point, int street, List<Leg> ways) Touch(Vector3 p)
        {
            var w = new List<Leg>(); if (Out(p.x, p.z) < 25) { var s = city.Street(p); foreach (var q in new[] { s.a, s.b }) w.Add(new Leg { to = q.x * city.NZ + q.y, len = Flat(s.at, city.Node(q.x, q.y)), a = -1, b = -1 }); return (City.On(s.at.x, s.at.z), -1, s.north ? s.line : 100 + s.line, w); }
            var k = Nearest(p); var list = onRoad[owner[k]]; int lo = -1, hi = -1; foreach (var e in list) { if (e.point <= k) lo = e.node; if (e.point >= k && hi < 0) { hi = e.node; w.Add(new Leg { to = hi, len = (e.point - k) * Roads[owner[k]].step, a = k, b = e.point }); } } for (var q = list.Count - 1; q >= 0; q--) if (list[q].point < k) { w.Add(new Leg { to = list[q].node, len = (k - list[q].point) * Roads[owner[k]].step, a = k, b = list[q].point }); break; } return (P[k], k, -1, w);
        }
        /// Where to shut the roads off a race's route: for every way that leaves it, the first place clear of the route, how far across, and which way is out.
        public List<(Vector3 at, Vector3 away, float half)> Mouths(Course c)
        {
            var found = new List<(Vector3, Vector3, float)>(); var seen = new HashSet<int>(); var todo = new Queue<int>(); var bins = new Dictionary<(int, int), List<int>>(); const float B = 40; for (var i = 0; i < c.n; i += 2) { var q = (Mathf.FloorToInt(c.p[i].x / B), Mathf.FloorToInt(c.p[i].z / B)); if (!bins.TryGetValue(q, out var l)) bins[q] = l = new(); l.Add(i); }
            float Off(Vector3 p, out int near) { var best = 79f; near = -1; int x = Mathf.FloorToInt(p.x / B), z = Mathf.FloorToInt(p.z / B); for (var i = x - 2; i <= x + 2; i++) for (var j = z - 2; j <= z + 2; j++) if (bins.TryGetValue((i, j), out var l)) foreach (var k in l) { var d = Flat(c.p[k], p); if (d < best) { best = d; near = k; } } return best; }
            for (var i = 0; i < node.Count; i++) if (Off(node[i], out _) < (i < cityNodes ? 12 : 26) && seen.Add(i)) todo.Enqueue(i);
            while (todo.Count > 0 && found.Count < 160)
            {
                var n = todo.Dequeue(); foreach (var l in legs[n])
                {
                    var open = false; var step = l.a >= 0 ? (l.b > l.a ? 1 : -1) : 0; var k = l.a; var from = node[n]; var to = node[l.to]; var along = l.a >= 0 ? 0 : Flat(from, to); var gone = 0f; var town = n < cityNodes || l.to < cityNodes; var was = from;
                    for (var d = 4f; d < 420; d += 2)
                    {
                        Vector3 p, f; float half; if (l.a >= 0) { while (k != l.b && gone + Flat(P[k], P[k + step]) < d) { gone += Flat(P[k], P[k + step]); k += step; } if (k == l.b) break; var r = Roads[owner[k]]; f = (P[k + step] - P[k]); f.y = 0; f.Normalize(); p = Vector3.MoveTowards(P[k], P[k + step], d - gone); half = r.width / 2 + ((flag[k] & 16) != 0 ? 6.8f : 1.4f); if (r.kind == 0 && d < 40 && !(Railed(Mathf.Min(k, k + step), 1) && Railed(Mathf.Min(k, k + step), -1))) { if (Off(p, out _) < 60) { was = p; continue; } } }
                        else { if (d > along - 3) break; p = Vector3.Lerp(from, to, d / along); f = (to - from); f.y = 0; f.Normalize(); half = 11 + 5.4f; if (Out(p.x, p.z) < 1) { p = City.On(p.x, p.z); var north = Mathf.Abs(f.z) > Mathf.Abs(f.x); var s = city.Street(p); half = (s.north ? city.WidthX(s.line) : city.WidthZ(s.line)) / 2 + City.Walk + .2f; if (s.north != north) continue; } }
                        var side = new Vector3(f.z, 0, -f.x); var clear = true; for (var q = -1; q <= 1 && clear; q++) { var off = Off(p + side * (half * q), out var near); if (near < 0) continue; var room = Mathf.Max(c.wide[near] / 2, n < cityNodes ? 11 : 0) + 3.5f; if (near <= 2) room = Mathf.Max(room, 26); if (near >= c.n - 4) room = 78; if (off < room) clear = false; }
                        if (clear) { found.Add((p, f, half)); open = true; break; }
                    }
                    if (!open && seen.Add(l.to)) todo.Enqueue(l.to);
                }
            }
            for (var i = found.Count - 1; i > 0; i--) for (var j = 0; j < i; j++) if (Flat(found[i].Item1, found[j].Item1) < 5) { found.RemoveAt(i); break; } return found;
        }
        static float Flat(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return Mathf.Sqrt(x * x + z * z); }
        public void Way(Vector3 from, Vector3 facing, Vector3 to, List<Vector3> way, List<(int at, int side)> turns)
        {
            way.Clear(); turns.Clear(); var s = Touch(from); var e = Touch(to); way.Add(s.at); void Run(int a, int b) { if (a < 0) return; for (var k = a; k != b; k += b > a ? 1 : -1) way.Add(P[k]); way.Add(P[b]); }
            float Back(Leg l) { var a = l.a >= 0 ? (l.b == l.a ? Vector3.zero : P[l.a + (l.b > l.a ? 1 : -1)] - P[l.a]) : node[l.to] - s.at; return l.len > 14 && a.sqrMagnitude > 1 && Vector3.Dot(a.normalized, facing) < -.3f ? 90 : 0; }
            var direct = s.point >= 0 && e.point >= 0 && owner[s.point] == owner[e.point]; if (direct) foreach (var q in onRoad[owner[s.point]]) if (q.point > Mathf.Min(s.point, e.point) && q.point < Mathf.Max(s.point, e.point)) direct = false; if (direct) { Run(s.point, e.point); if (Flat(e.at, to) < 110) way.Add(to); return; } if (s.street >= 0 && s.street == e.street) { way.Add(e.at); if (Flat(e.at, to) < 60) way.Add(to); return; }
            var far = new float[node.Count]; var prev = new (int from, Leg leg)[node.Count]; Array.Fill(far, 1e9f); var open = new SortedSet<(float, int)>(); foreach (var l in s.ways) { var d = l.len + Back(l); if (d < far[l.to]) { open.Remove((far[l.to], l.to)); far[l.to] = d; prev[l.to] = (-1, l); open.Add((d, l.to)); } }
            while (open.Count > 0) { var (d, i) = open.Min; open.Remove((d, i)); foreach (var l in legs[i]) if (d + l.len < far[l.to]) { open.Remove((far[l.to], l.to)); far[l.to] = d + l.len; prev[l.to] = (i, l); open.Add((far[l.to], l.to)); } }
            var best = 1e9f; Leg end = default; foreach (var l in e.ways) if (far[l.to] + l.len < best) { best = far[l.to] + l.len; end = l; } if (best > 9e8f) { way.Add(e.at); return; }
            var path = new List<Leg>(); for (var i = end.to; i >= 0; i = prev[i].from) path.Add(prev[i].leg); path.Reverse(); var corners = new List<int>(); foreach (var l in path) { if (l.a >= 0) Run(l.a, l.b); way.Add(node[l.to]); corners.Add(way.Count - 1); } if (end.a >= 0) Run(end.b, end.a); way.Add(e.at); if (Flat(e.at, to) < 110) way.Add(to);
            // Tidy, keeping track of where the junctions went; then a turn is a junction where the way bends.
            var clean = new List<Vector3>(); var marks = new HashSet<int>(); var c = 0; for (var i = 0; i < way.Count; i++) { if (clean.Count == 0 || Flat(clean[^1], way[i]) > .8f) clean.Add(way[i]); while (c < corners.Count && corners[c] == i) { marks.Add(clean.Count - 1); c++; } } way.Clear(); way.AddRange(clean);
            Vector3 Step(int i, int d) { var j = i; while (j + d >= 0 && j + d < way.Count && Flat(way[j], way[i]) < 22) j += d; return (way[j] - way[i]) * d; } var held = -1; foreach (var i in marks) { if (i == 0 || i >= way.Count - 1) continue; Vector3 a = Step(i, -1), b = Step(i, 1); a.y = b.y = 0; if (a.sqrMagnitude < 1 || b.sqrMagnitude < 1 || Vector3.Angle(a, b) < 33) continue; if (held >= 0 && Flat(way[held], way[i]) < 30) continue; held = i; turns.Add((i, a.z * b.x - a.x * b.z > 0 ? 1 : -1)); } turns.Sort((x, y) => x.at.CompareTo(y.at));
        }
        /// Other roads touching this end of a road: the point to join each at.
        public static void Links(int end, List<int> into) { into.Clear(); var r = owner[end]; for (var i = 0; i < joins.Length; i++) { var o = joins[i ^ 1]; if (owner[joins[i]] == r && Mathf.Abs(joins[i] - end) <= 4 && owner[o] != r) into.Add(o); } }
        /// The stretches of road round a point, for the mini map.
        public void Around(Vector3 p, float reach, List<(Vector3 a, Vector3 b, float width, int kind)> into) { into.Clear(); foreach (var t in Round(p, 1)) foreach (var k in t.roads) if (Mathf.Abs(P[k].x - p.x) < reach && Mathf.Abs(P[k].z - p.z) < reach) into.Add((P[k], P[k + 1], Roads[owner[k]].width, Roads[owner[k]].kind)); }
        /// A random stretch of proper road between two distances, for traffic to join.
        public int Somewhere(Vector3 p, float near, float far) { Tile t = null; var n = 0; foreach (var q in Round(p, 1)) if (q.roads.Count > 0 && UnityEngine.Random.Range(0, ++n) == 0) t = q; if (t == null) return -1; var k = t.roads[UnityEngine.Random.Range(0, t.roads.Count)]; var kind = Roads[owner[k]].kind; var d = Flat(P[k], p); return kind == 0 || kind == 5 || d < near || d > far || Out(P[k].x, P[k].z) < 90 ? -1 : k; }
    }
}
