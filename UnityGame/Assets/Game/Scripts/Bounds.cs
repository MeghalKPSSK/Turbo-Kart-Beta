using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// Where the town stops you. Along the back of every pavement, wherever no building closes the street, stands something you can see and cannot drive through:
    /// railings and planters in town, stone walls in the old quarter, hedges on the hill and among the rich, wire on concrete at the docks, steel sheets in the works.
    public partial class Island
    {
        const float Walk_ = 6.5f, Line_ = Walk_ + .2f, Look = 9f, Cell_ = 40; readonly Dictionary<(int, int), List<int>> near_ = new(); Material hedge, wire, stone_;
        void Survey() {
#if UNITY_EDITOR
            Spans.Clear();
#endif
            near_.Clear(); for (var k = 0; k < houses.Length / 10; k++) { var o = k * 10; float x = houses[o], z = houses[o + 1], m = Mathf.Sqrt(houses[o + 3] * houses[o + 3] + houses[o + 4] * houses[o + 4]) / 2 + .5f; for (var i = Mathf.FloorToInt((x - m) / Cell_); i <= Mathf.FloorToInt((x + m) / Cell_); i++) for (var j = Mathf.FloorToInt((z - m) / Cell_); j <= Mathf.FloorToInt((z + m) / Cell_); j++) { if (!near_.TryGetValue((i, j), out var l)) near_[(i, j)] = l = new(); l.Add(k); } } hedge = Art.Surface("grass", new Color(.26f, .40f, .18f), 1.5f, .1f, 1.3f, .4f); wire = Art.Plain("fence wire", new Color(.34f, .36f, .38f), .5f, .6f); stone_ = Art.Surface("plaster", new Color(.66f, .60f, .50f), .5f, .15f, 1.2f, .6f); }
        bool Inside(float x, float z, float pad) { if (!near_.TryGetValue((Mathf.FloorToInt(x / Cell_), Mathf.FloorToInt(z / Cell_)), out var l)) return false; foreach (var k in l) { var o = k * 10; float dx = x - houses[o], dz = z - houses[o + 1], a = houses[o + 2], s = Mathf.Sin(a), c = Mathf.Cos(a); if (Mathf.Abs(dx * c - dz * s) < houses[o + 3] / 2 + pad && Mathf.Abs(dx * s + dz * c) < houses[o + 4] / 2 + pad) return true; } return false; }
        static float YardOf(Site t) => t.kind switch { "street" or "circuit" or "drag" or "offroad" or "boss" => 0, "hospital" or "school" or "university" or "ground" => 46, "mall" => t.size * .68f, "safe" => t.size * .6f, "garage" or "cars" or "bikes" or "fuel" or "police" or "fire" or "port" => t.size * .66f, _ => t.size * .6f };
        static bool Yard_(float x, float z, float pad) { foreach (var t in Sites) { var h = YardOf(t); if (h <= 0) continue; float dx = x - t.x, dz = z - t.z; if (dx * dx + dz * dz > (h + 30) * (h + 30) * 2) continue; float s = Mathf.Sin(t.turn * Mathf.Deg2Rad), c = Mathf.Cos(t.turn * Mathf.Deg2Rad), a = dx * c - dz * s, b = dx * s + dz * c; if (Mathf.Abs(a) < h + pad && b > -h - pad && b < h + pad) return true; } return false; }
        /// The mouth of a place's yard: between its two side walls, on the side it opens to. Open places without walls keep a wide mouth.
        static bool Apron(Vector3 p, Vector3 o) { foreach (var t in Sites) { var h = YardOf(t); if (h <= 0) continue; float dx = p.x - t.x, dz = p.z - t.z; if (dx * dx + dz * dz > (h + 30) * (h + 30) * 2) continue; if (t.kind is "hospital" or "school" or "university" or "ground") { if (Yard_(p.x + o.x * 7, p.z + o.z * 7, .5f)) return true; continue; } float s = Mathf.Sin(t.turn * Mathf.Deg2Rad), c = Mathf.Cos(t.turn * Mathf.Deg2Rad), a = dx * c - dz * s, b = dx * s + dz * c; if (Mathf.Abs(a) < h + .2f && b > h - 1 && b < h + 24 && -(o.x * s + o.z * c) > .2f) return true; } return false; }
        bool Paved(int k) => (flag[k] & 18) == 16 && !Forest.Wood(Roads[owner[k]]);
        /// What is behind the pavement at a place along a stretch: -1 a way through (another road, a forecourt), 0 to 9 that many metres to a wall, 99 nothing.
        float Behind(int k, int q, float t)
        {
            var w = Roads[owner[k]].width / 2; var p = Vector3.Lerp(Edge(k, q * (w + Line_)), Edge(k + 1, q * (w + Line_)), t); if (Out(p.x, p.z) < 12) return -1; if (Clear(p.x, p.z) < Walk_ - .15f) return -1;
            var o = -Aside(k, q); if (Yard_(p.x + o.x, p.z + o.z, 1) || Apron(p, o)) return -1; for (var d = 0f; d < Look; d += .45f) if (Inside(p.x + o.x * d, p.z + o.z * d, .05f)) return d; return 99;
        }
        void Hem(Sheet s, Sheet hard, int k)
        {
            var r = Roads[owner[k]]; if (k >= r.start + r.count - 1 || !Paved(k)) return; var w = r.width / 2; var len = Vector3.Distance(P[k], P[k + 1]); var n = Mathf.Max(1, Mathf.RoundToInt(len / 2.2f)); var what = At_(P[k]);
            for (var q = -1; q <= 1; q += 2)
            {
                Vector3 a = Edge(k, q * (w + Line_), .1f), b = Edge(k + 1, q * (w + Line_), .1f); var o = -Aside(k, q); var was = k > r.start && Paved(k - 1) ? Behind(k - 1, q, 1 - .5f / n) : -1f;
                for (var i = 0; i < n; i++)
                {
                    var now = Behind(k, q, (i + .5f) / n); Vector3 p = Vector3.Lerp(a, b, i / (float)n), e = Vector3.Lerp(a, b, (i + 1f) / n);
                    // Where the line of walls steps back from the pavement, the fence turns in to meet them.
                    if (now == 99 && was >= .5f && was < Look || was == 99 && now >= .5f && now < Look) { var d = (now == 99 ? was : now) + .25f; var m = p + o * d; m.y = Mathf.Max(City.Height(m.x, m.z) + .05f, p.y - .6f); Bar_(s, hard, p, m, what, i + k, true); } was = now; if (now == 99) { Bar_(s, hard, p, e, what, i + k * n, i == 0);
#if UNITY_EDITOR
                        Spans.Add(((p + e) / 2, o));
#endif
                    }
                }
                // A row of posts across the pavement now and then: room for people, not for a car.
                if ((k - r.start) % 4 == 2 && Free(k) && Clear(a.x, a.z) > Walk_ - .15f && !Yard_(a.x, a.z, 4)) for (var c = 0; c < 4; c++) { var at = Edge(k, q * (w + 1.0f + c * 1.55f), .1f); Post(s, hard, at, Along(k), what, c == 1 || c == 2); }
            }
        }
        void Hard_(Sheet hard, Vector3 a, Vector3 b, float half, float tall) { half = Mathf.Max(half, .45f); tall = Mathf.Max(tall, 3.2f);      // a car at full speed rides up over the kerb: taller than it looks
            var f = b - a; f.y = 0; if (f.sqrMagnitude < .01f) return; f.Normalize(); tall += .8f;     /* a car that rears up as it hits still stays this side */ var x = new Vector3(f.z, 0, -f.x) * half; a -= f * .12f; b += f * .12f; Vector3 d = Vector3.down * .7f, u = Vector3.up * tall; void Q(Vector3 p, Vector3 e) => hard.Quad(asphalt, p + d, p + u, e + u, e + d); Q(a + x, b + x); Q(b - x, a - x); Q(b + x, b - x); Q(a - x, a + x); hard.Quad(asphalt, a - x + u, b - x + u, b + x + u, a + x + u); }
        void Post(Sheet s, Sheet hard, Vector3 p, Vector3 f, Quarter what, bool tub)
        {
            f.y = 0; f.Normalize(); var r = new Vector3(f.z, 0, -f.x) * .2f; Hard_(hard, p - r, p + r, .2f, 1.1f); if (tub && what is Quarter.Town or Quarter.Rich or Quarter.Hill) { Block(s, city.kerb, p, f, .34f, .34f, p.y - .2f, p.y + .62f); city.Bush(s, hedge, p + Vector3.up * .72f, .40f, .48f); return; }
            if (what == Quarter.Old) { Drum(s, stone_, p + Vector3.down * .2f, .17f, 1.0f); Drum(s, stone_, p + Vector3.up * .78f, .22f, .1f); } else if (what is Quarter.Docks or Quarter.Works) { Drum(s, city.yellow, p + Vector3.down * .2f, .15f, 1.15f); Drum(s, iron, p + Vector3.up * .55f, .16f, .16f); } else { Drum(s, iron, p + Vector3.down * .2f, .09f, 1.1f); Drum(s, white, p + Vector3.up * .68f, .095f, .09f); }
        }
        /// One length of whatever closes the street here, with something solid of the same shape inside it.
        void Bar_(Sheet s, Sheet hard, Vector3 a, Vector3 b, Quarter what, int n, bool first)
        {
            var f = b - a; f.y = 0; var len = f.magnitude; if (len < .15f) return; f /= len; var mid = (a + b) / 2; var lo = Mathf.Min(a.y, b.y); n = Mathf.Abs(n); void B(Material m, Vector3 c, float wide, float along, float y0, float y1) => Block(s, m, c, f, wide, along, y0, y1, .5f); Vector3 U(Vector3 p, float h) => p + Vector3.up * h;
            switch (what)
            {
                case Quarter.Old:
                    B(stone_, mid, .2f, len / 2 + .03f, lo - .5f, lo + .92f); B(city.trim, mid, .26f, len / 2 + .05f, lo + .92f, lo + 1.03f); if (n % 4 == 0) { B(stone_, a, .3f, .3f, a.y - .5f, a.y + 1.22f); B(city.trim, a, .36f, .36f, a.y + 1.22f, a.y + 1.34f); Drum(s, city.trim, U(a, 1.34f), .17f, .2f); } Hard_(hard, a, b, .22f, 1.25f); break;
                case Quarter.Hill: case Quarter.Rich:
                    B(city.trim, mid, .3f, len / 2 + .03f, lo - .5f, lo + .32f); B(hedge, mid, .32f, len / 2 + .05f, lo + .3f, lo + 1.02f); for (var i = 0; i < 3; i++) { var c = Vector3.Lerp(a, b, (i + .5f) / 3); city.Bush(s, hedge, new(c.x, lo + 1.0f, c.z), .44f + (n * 7 + i * 3) % 5 * .03f, .24f + (n * 5 + i) % 4 * .05f); } Hard_(hard, a, b, .36f, 1.25f); break;
                case Quarter.Docks:
                    B(city.kerb, mid, .28f, len / 2 - .02f, lo - .4f, lo + .32f); B(city.kerb, mid, .14f, len / 2 - .02f, lo + .32f, lo + .86f); if (n % 2 == 0) B(city.yellow, mid, .145f, len / 2 - .3f, lo + .6f, lo + .74f); Strut(s, wire, U(a, .8f), U(a, 2.35f), .035f); foreach (var h in new[] { 1.15f, 1.7f, 2.3f }) Strut(s, wire, U(a, h), U(b, h), .018f); for (var i = 0; i < 4; i++) { Vector3 p = Vector3.Lerp(a, b, i / 4f), e = Vector3.Lerp(a, b, (i + 1) / 4f); Strut(s, wire, U(p, .88f), U(e, 2.3f), .007f); Strut(s, wire, U(p, 2.3f), U(e, .88f), .007f); } Hard_(hard, a, b, .26f, 1.7f); break;
                case Quarter.Works:
                    Block(s, tins[(n / 9) % 6], mid, f, .035f, len / 2 + .01f, lo - .2f, lo + 2.05f, .8f); B(iron, a, .06f, .06f, a.y - .2f, a.y + 2.15f); B(city.kerb, mid, .2f, len / 2, lo - .4f, lo + .18f); Hard_(hard, a, b, .2f, 1.8f); break;
                default:
                    if (n % 6 == 3) { B(city.kerb, mid, .42f, len / 2 - .12f, lo - .4f, lo + .62f); B(hedge, mid, .36f, len / 2 - .18f, lo + .55f, lo + .68f); for (var i = 0; i < 3; i++) { var c = Vector3.Lerp(a, b, (i + .5f) / 3); city.Bush(s, hedge, new(c.x, lo + .78f, c.z), .42f, .46f + (n + i) % 3 * .08f); } Hard_(hard, a, b, .42f, 1.15f); break; }
                    B(city.kerb, mid, .13f, len / 2 + .02f, lo - .4f, lo + .14f); Strut(s, iron, U(a, -.1f), U(a, 1.12f), .045f); Strut(s, iron, U(a, 1.08f), U(b, 1.08f), .04f); Strut(s, iron, U(a, .26f), U(b, .26f), .025f); for (var i = 1; i < 8; i++) { var p = Vector3.Lerp(a, b, i / 8f); Strut(s, iron, U(p, .26f), U(p, 1.06f), .012f); } Hard_(hard, a, b, .14f, 1.2f); break;
            }
        }
        /// The back and sides of a place's yard, so its forecourt leads nowhere else.
        void Round_(Sheet s, Sheet hard, Site t)
        {
            var h = YardOf(t); if (h <= 0 || t.kind is "hospital" or "school" or "university" or "ground") return; if (!Town(new(t.x, t.y, t.z))) return; var f = Quaternion.Euler(0, t.turn, 0) * Vector3.forward; var r = new Vector3(f.z, 0, -f.x); var c = new Vector3(t.x, t.y, t.z); var what = At_(c); Vector3 G(float a, float b) { var p = c + r * a + f * b; p.y = Mathf.Abs(a) <= h + .3f && Mathf.Abs(b) <= h + .3f ? t.y + .06f : City.Height(p.x, p.z) + .05f; return p; }
            void Run(Vector2 a, Vector2 b) { var n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(a, b) / 2.2f)); for (var i = 0; i < n; i++) { var p = Vector2.Lerp(a, b, i / (float)n); var e = Vector2.Lerp(a, b, (i + 1f) / n); Vector3 x = G(p.x, p.y), y = G(e.x, e.y), m = (x + y) / 2; if (Clear(m.x, m.z) < Walk_ + .1f || Inside(m.x, m.z, .1f)) continue; Bar_(s, hard, x, y, what, i, i == 0); } }
            var z = h + .15f; Run(new(-z, -z), new(z, -z)); foreach (var q in new[] { -1, 1 }) Run(new(q * z, -z), new(q * z, z + 24));
        }
        /// Is there a street of houses here? Out in the country nothing is fenced.
        bool Town(Vector3 p) { var n = 0; for (var i = -1; i <= 1; i++) for (var j = -1; j <= 1; j++) if (near_.TryGetValue((Mathf.FloorToInt(p.x / Cell_) + i, Mathf.FloorToInt(p.z / Cell_) + j), out var l)) n += l.Count; return n > 2; }
#if UNITY_EDITOR
        /// Lets a car's width of water run from where you are, and writes down and draws where it gets to: grey road and pavement, red anywhere it should not be.
        public static readonly List<(Vector3 at, Vector3 way)> Spans = new();
        /// Throws the car at the fences nearest to it, straight on and aslant, slow and flat out, and counts how often it ends up on the far side.
        public static System.Collections.IEnumerator Ram()
        {
            var car = Game.I.player; var me = car.transform.position; var l = new List<(Vector3 at, Vector3 way)>(Spans); l.Sort((a, b) => (a.at - me).sqrMagnitude.CompareTo((b.at - me).sqrMagnitude)); int tries = 0, through = 0, stuck = 0; var say = "";
            for (var k = 0; k < Mathf.Min(16, l.Count); k++) foreach (var (speed, slant) in new[] { (12f, 0f), (35f, 0f), (75f, 0f), (75f, 40f) })
            {
                var (at, way) = l[(k * 7) % Mathf.Min(l.Count, 112)]; var d = Quaternion.Euler(0, slant, 0) * way; var back = Mathf.Min(speed * .25f + 5, 16); var from = at - d * back; from.y = at.y + .5f; car.Place(from, Quaternion.LookRotation(d)); yield return new WaitForFixedUpdate(); car.rb.linearVelocity = d * speed; var end = Time.time + back / speed + .9f; while (Time.time < end) { car.throttle = 1; yield return new WaitForFixedUpdate(); }
                tries++; var off = Vector3.Dot(car.transform.position - at, way); var where = car.transform.position; if (off > .6f && I.Clear_(where.x, where.z) > Walk_ + .3f && !Yard_(where.x, where.z, 1)) {     // round the end of a fence on to the next road is fair
                    through++; say += $" THROUGH at {at} {speed * 3.6f:0} km/h slant {slant}: {off:0.0} m"; }
            }
            say = $"[ram] near {me}: {tries} hits at 43 to 270 km/h, {through} got through.{say}"; Debug.Log(say); System.IO.File.AppendAllText("Logs/flood.txt", say + "\n");
        }
        /// The same test at every road out of the middle of town, in the middle itself, and at the doors of the places you drive into.
        public static System.Collections.IEnumerator Tour()
        {
            var car = Game.I.player; var go = new List<Vector3>(); foreach (var g in Gates) { var r = Roads[g.road]; go.Add(P[r.start + Mathf.Min(5, r.count - 1)]); } go.Add(City.On(City.I.rx[4], City.I.rz[3])); go.Add(City.On(City.I.rx[2], City.I.rz[5])); foreach (var kind in new[] { "garage", "safe", "cars", "police", "fuel", "mall", "port" }) { var p = World.Places.Find(q => q.kind == kind); if (p != null) go.Add(Spots.On(World.ToGame(new(p.x, p.y)))); }
            foreach (var at in go) { car.Place(at + Vector3.up * .4f, car.transform.rotation); for (var k = 0; k < 220; k++) yield return null; var say = Both(car.transform.position, 130); Debug.Log(say); System.IO.File.AppendAllText("Logs/flood.txt", say + "\n"); } System.IO.File.AppendAllText("Logs/flood.txt", "tour done\n");
        }
        public static string Both(Vector3 from, int half) { var l = new List<GameObject>(); foreach (var c in I.GetComponentsInChildren<MeshCollider>()) if (c.name == "fence") l.Add(c.gameObject); foreach (var g in l) g.SetActive(false); Physics.SyncTransforms(); var a = Flood(from, half, "before"); foreach (var g in l) g.SetActive(true); Physics.SyncTransforms(); return a + "   WITH FENCES " + Flood(from, half, "after"); }
        public static string Flood(Vector3 from, int half, string tag)
        {
            var n = half * 2; var shut = new bool[n, n]; var y = new float[n, n]; var off = new bool[n, n]; var mask = ~(1 << 2 | 1 << 5 | 1 << 6 | 1 << 8 | 1 << 9 | 1 << Soil); for (var i = 0; i < n; i++) for (var j = 0; j < n; j++) { float x = from.x - half + i, z = from.z - half + j; var h = City.Height(x, z); if (Physics.Raycast(new(x, h + 1.6f, z), Vector3.down, out var q, 4, ~(1 << 2 | 1 << 5 | 1 << 6 | 1 << 8 | 1 << 9))) h = q.point.y; y[i, j] = h; off[i, j] = Out(x, z) > 2 ? I.Clear_(x, z) > Walk_ + 1.2f && !Yard_(x, z, 2) && Out(x, z) > 11 + 6.5f : City.I.OffRoad(x, z); shut[i, j] = Physics.CheckSphere(new(x, h + 1.12f, z), .9f, mask, QueryTriggerInteraction.Ignore); }
            var got = new bool[n, n]; var todo = new Queue<(int, int)>(); got[half, half] = true; todo.Enqueue((half, half)); while (todo.Count > 0) { var (i, j) = todo.Dequeue(); foreach (var (a, b) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { int p = i + a, r = j + b; if (p < 0 || r < 0 || p >= n || r >= n || got[p, r] || shut[p, r] || Mathf.Abs(y[p, r] - y[i, j]) > .6f) continue; got[p, r] = true; todo.Enqueue((p, r)); } }
            int road = 0, bad = 0; var t = new Texture2D(n, n); for (var i = 0; i < n; i++) for (var j = 0; j < n; j++) { var g = got[i, j]; if (g) { if (off[i, j]) bad++; else road++; } t.SetPixel(i, j, g ? off[i, j] ? new Color(.95f, .1f, .1f) : new Color(.72f, .72f, .74f) : shut[i, j] ? new Color(.08f, .1f, .16f) : off[i, j] ? new Color(.16f, .34f, .18f) : new Color(.45f, .45f, .2f)); } t.Apply(); System.IO.File.WriteAllBytes($"Logs/flood_{tag}_{Mathf.RoundToInt(from.x)}_{Mathf.RoundToInt(from.z)}.png", t.EncodeToPNG()); return $"[flood] at {from} {road} m2 of road and yard reached, {bad} m2 beyond it";
        }
        float Clear_(float x, float z) => Clear(x, z);
#endif
    }
    public partial class City
    {
        internal void Bush(Sheet s, Material m, Vector3 c, float r, float tall) => Ball(s, m, c, r, tall, Color.white);
        public bool OffRoad(float x, float z) { var r = BlockNear(new(x, 0, z)); return r != null && x > r.Value.xMin + Walk && x < r.Value.xMax - Walk && z > r.Value.yMin + Walk && z < r.Value.yMax - Walk; }
    }
}
