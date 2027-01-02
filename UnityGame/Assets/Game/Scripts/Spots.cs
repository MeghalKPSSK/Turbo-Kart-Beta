using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.UI;
namespace PMW
{
    /// Everything on the map you drive to: a glowing ring on the road with its sign over it. Roll in, stop, press E. Garages open the workshop, races and deliveries start from here.
    public class Spots : MonoBehaviour
    {
        class Spot { public World.Place place; public string shown; public Vector3 at; public GameObject body; public Transform sign, ring; public Job job; }
        class Job { public string title, kind, mode = "run", story; public List<(Vector3 at, string name)> legs = new(); public List<int> marks = new(); public float length; public float[] times; public int[] pay; public Course course; public readonly List<(string ride, string name, float skill)> foes = new(); public int laps = 1, heat, made = -1, target; public bool closed, bikes; public float hour = -1; public Sky.Kind? sky; public Career.Rival rival; }
        public static Spots I; static readonly HashSet<string> Races = new() { "street", "circuit", "drag", "offroad", "boss" }, Loads = new() { "mall", "port" }; readonly List<Spot> all = new(); Spot near; Job run; int leg, hits; float clock, startAt, cardAt = -99, fuelAt = -99, black; bool inside, holdFire, shooting, helped, heated; float quietTill; int shown; GameObject gate; Transform gateSign, gateRing;
        Text prompt, about, timer, big, card; Image fade; static Mesh tube, disc, quad; static Texture2D beam, halo, puff;
        /// What kind of place the player is parked in, while its doors are open: "garage", "safe", "cars", "bikes" or nothing.
        public static string Visiting { get; internal set; } = ""; public static bool Running => I && I.run != null; public static string RunKind => I && I.run != null ? I.run.kind : ""; public static bool ClosedEvent => I && I.run != null && I.run.closed; public static bool Holding => Story.On || I && (I.run != null && Time.time < I.startAt || I.inside);
        public static int Wins => PlayerPrefs.GetInt("nlr.wins", 0);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; Visiting = ""; tube = disc = quad = null; beam = halo = puff = null; }
        static Color Glow(string kind) => kind switch { "garage" => new(1, .82f, .08f), "safe" => new(.12f, .95f, .75f), "cars" or "bikes" => new(.2f, .55f, 1), "boss" => new(1, .08f, .1f), "photo" => new(.75f, .5f, 1), "fuel" => new(1, .45f, .08f), "mall" or "port" => new(.35f, 1, .3f), "police" => new(.1f, .25f, 1), _ => new(1, .12f, .5f) };

        void Awake()
        {
            I = this; Ui.Canvas(gameObject, 420); Vector2 low = new(.5f, 0), mid = new(.5f, .5f); fade = Ui.Fill(transform, "Fade").gameObject.AddComponent<Image>(); fade.color = Color.clear; fade.raycastTarget = false;
            prompt = Ui.Strip(transform, "yellow", "-", Ui.Anton, 42, Ui.Ink, low, new(0, 330), -1.2f); about = Ui.Strip(transform, "black", "-", Ui.Typed, 25, Ui.Paper, low, new(0, 268), .5f); timer = Ui.Strip(transform, "pink", "0:00.0", Ui.Anton, 44, Ui.Ink, new(1, 1), new(-26, -152), 1.5f, 190, new(1, .5f)); big = Ui.Say(transform, "3", Ui.Marker, 230, Ui.Acid, mid, new(0, 120)); card = Ui.Strip(transform, "pink", "-", Ui.Marker, 62, Ui.Ink, mid, new(0, 170), -2);
            foreach (var p in World.Places) if (p.kind is "garage" or "safe" or "cars" or "bikes" or "photo" or "fuel" or "police" || Races.Contains(p.kind) || Loads.Contains(p.kind)) { var at = On(World.ToGame(new(p.x, p.y))); while (all.Exists(q => (q.at - at).sqrMagnitude < 26 * 26)) at = On(at + new Vector3(0, 0, 30)); var m = World.ToMap(at); p.x = m.x; p.y = m.y; all.Add(new Spot { place = p, at = at }); }
            (gate, gateSign, gateRing) = Raise("pin", new(1, .12f, .5f), 9); gate.SetActive(false); Show(prompt, false); Show(about, false); Show(timer, false); Show(card, false); big.gameObject.SetActive(false); Debug.Log($"[pmw] {all.Count} glowing spots");
        }
        static void Show(Text t, bool on) { if (t.transform.parent.gameObject.activeSelf != on) t.transform.parent.gameObject.SetActive(on); }
        /// The nearest bit of drivable road, in its right-hand lane, clear of the crossings in town.
        public static Vector3 On(Vector3 p)
        {
            if (Island.Out(p.x, p.z) > 14) { var n = Island.Nearest(p); var w = Island.Along(n); var side = new Vector3(w.z, 0, -w.x).normalized; if (Vector3.Dot(p - Island.P[n], side) < 0) side = -side; var o = Island.P[n] + side * 3.4f; o.y = Mathf.Max(Island.P[n].y, City.Height(o.x, o.z)); return o; }
            var c = City.I; Game.I.Nearest(p, out var i, out var j); if (Mathf.Abs(c.rx[i] - p.x) < Mathf.Abs(c.rz[j] - p.z)) { var z = Mathf.Abs(p.z - c.rz[j]) < 26 ? c.rz[j] + (p.z >= c.rz[j] ? 26 : -26) : p.z; return City.On(c.rx[i] + (p.x >= c.rx[i] ? 5.2f : -5.2f), z); } var x = Mathf.Abs(p.x - c.rx[i]) < 26 ? c.rx[i] + (p.x >= c.rx[i] ? 26 : -26) : p.x; return City.On(x, c.rz[j] + (p.z >= c.rz[j] ? 5.2f : -5.2f));
        }

        // ------------------------------------------------------------------ the glow
        static void Shapes()
        {
            if (tube) return; 
            Mesh Flat(string name, Vector3 a, Vector3 b) { var m = new Mesh { name = name }; m.SetVertices(new List<Vector3> { -a - b, -a + b, a + b, a - b }); m.SetUVs(0, new List<Vector2> { new(0, 0), new(0, 1), new(1, 1), new(1, 0) }); m.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white }); m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); m.RecalculateBounds(); return m; }
            disc = Flat("ring", Vector3.right, Vector3.forward); quad = Flat("sign", Vector3.right, Vector3.up); tube = Flat("beam", Vector3.right, Vector3.up * .5f); { var v = tube.vertices; for (var k = 0; k < v.Length; k++) v[k].y += .5f; tube.vertices = v; tube.RecalculateBounds(); } beam = new Texture2D(64, 128, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; for (var y = 0; y < 128; y++) for (var x = 0; x < 64; x++) { var q = Mathf.Abs(x - 31.5f) / 32; beam.SetPixel(x, y, new(1, 1, 1, (Mathf.Exp(-q * q * 9) * .34f + Mathf.Exp(-q * q * 90) * .30f) * Mathf.Clamp01(1.02f - q) * Mathf.Pow(1 - y / 127f, 1.9f))); } beam.Apply();
            halo = new Texture2D(256, 256, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; puff = new Texture2D(64, 64, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; for (var y = 0; y < 256; y++) for (var x = 0; x < 256; x++) { var r = new Vector2(x - 127.5f, y - 127.5f).magnitude / 128; var a = Mathf.Exp(-Mathf.Pow((r - .86f) / .045f, 2)) + .45f * Mathf.Exp(-Mathf.Pow((r - .70f) / .02f, 2)) + (r < .86f ? .16f * r : 0); halo.SetPixel(x, y, new(1, 1, 1, r > .99f ? 0 : Mathf.Clamp01(a))); } halo.Apply(); for (var y = 0; y < 64; y++) for (var x = 0; x < 64; x++) puff.SetPixel(x, y, new(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - new Vector2(x - 31.5f, y - 31.5f).magnitude / 32), 2.2f))); puff.Apply();
        }
        (GameObject, Transform, Transform) Raise(string icon, Color c, float wide)
        {
            Shapes(); var g = new GameObject("spot " + icon) { layer = 2 }; Transform Part(string name, Mesh m, Texture t, Color k, float add, Transform on, int order) { var o = new GameObject(name) { layer = 2 }; o.transform.SetParent(on, false); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); var q = new Material(Resources.Load<Shader>("Shaders/PMWFx")); q.SetTexture("_MainTex", t); q.SetColor("_Color", k); q.SetFloat("_Dst", add); q.renderQueue = 3000 + order; r.sharedMaterial = q; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return o.transform; }
            var hot = new Color(c.r * 2.4f, c.g * 2.4f, c.b * 2.4f, 1); var b = Part("beam", tube, beam, new Color(c.r * 1.5f, c.g * 1.5f, c.b * 1.5f, 1), 1, g.transform, 1); b.localScale = new(wide * .62f, 46, 1); var ring = Part("ring", disc, halo, hot, 1, g.transform, 2); ring.localScale = new(wide * .62f, 1, wide * .62f); ring.localPosition = new(0, .14f, 0);
            var sign = new GameObject("sign").transform; sign.SetParent(g.transform, false); var back = Part("halo", quad, puff, new(c.r * 1.8f, c.g * 1.8f, c.b * 1.8f, .85f), 1, sign, 3); back.localScale = Vector3.one * 1.9f; Part("icon", quad, Resources.Load<Texture2D>("UI/icons/" + icon), new(1.15f, 1.15f, 1.15f, 1), 10, sign, 4); return (g, sign, ring);
        }
        static void Live(Transform sign, Transform ring, Vector3 at, float wide) { var cam = Game.I.cam.transform; var far = Vector3.Distance(cam.position, at); var size = Mathf.Clamp(far * .034f, 1.05f, 13); sign.position = at + Vector3.up * (3.1f + size + Mathf.Sin(Time.time * 1.8f) * .16f); sign.rotation = Quaternion.LookRotation(sign.position - cam.position); sign.localScale = Vector3.one * size; var shaft = sign.parent.Find("beam"); var flat = at - cam.position; flat.y = 0; if (shaft && flat.sqrMagnitude > .1f) shaft.rotation = Quaternion.LookRotation(flat); ring.localScale = Vector3.one * wide * .62f * (1 + .06f * Mathf.Sin(Time.time * 3.4f)); var up = Vector3.up; if (Mathf.Abs(City.Height(at.x, at.z) - at.y) < 1.2f) up = new Vector3(City.Height(at.x - 4, at.z) - City.Height(at.x + 4, at.z), 8, City.Height(at.x, at.z - 4) - City.Height(at.x, at.z + 4)).normalized; ring.localRotation = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, Time.time * 20, 0); }

        // ------------------------------------------------------------------ jobs
        static string Mode(World.Place p) => p.kind switch { "street" => p.name switch { "Metro Pillars Run" => "escape", "Old Town Slashes" => "drift", _ => "sprint" }, "circuit" => (Career.Down + (p.name == "Island Circuit" ? 1 : 0)) % 2 == 0 ? "circuit" : "knock", "drag" => "drag", "police" => "evade", _ => Loads.Contains(p.kind) ? "load" : "run" };
        static Vector3 Spot_(string name) { var s = I.all.Find(q => q.place.name == name); if (s != null) return s.at; var p = World.Places.Find(q => q.name == name); if (p == null) { Debug.LogError("[pmw] no place called " + name); return I.all[0].at; } return On(World.ToGame(new(p.x, p.y))); }
        Job Plan(Spot s)
        {
            var tale = Career.At(s.place); if (s.job != null && s.job.made == Career.Down && s.job.story == tale) return s.job; var k = s.place.kind; var j = new Job { kind = k, title = s.place.name, made = Career.Down, story = tale, mode = Mode(s.place) }; var from = s.at; var seed = Career.Down; foreach (var c in s.place.name) seed = seed * 31 + c & 0xffffff; var used = new HashSet<Spot> { s };
            void Leg(float min, float max) { var l = all.Where(q => !used.Contains(q) && q.place.kind != "police").Select(q => (q, d: Flat(q.at, from))).Where(q => q.d > min && q.d < max).OrderBy(q => q.q.place.name).ToList(); if (l.Count == 0) l = all.Where(q => !used.Contains(q)).Select(q => (q, d: Flat(q.at, from))).OrderBy(q => Mathf.Abs(q.d - (min + max) / 2)).Take(2).ToList(); if (l.Count == 0) return; var pick = l[seed++ % l.Count].q; used.Add(pick); j.legs.Add((pick.at, pick.place.name)); from = pick.at; }
            void To(params string[] names) { foreach (var n in names) j.legs.Add((Spot_(n), n)); } void Strip() { var best = 0f; var end = from; foreach (var dir in new[] { 1, -1 }) { if (Island.Out(from.x, from.z) > 14) { var n = Island.Nearest(from); var r = Island.Roads[Island.Owner(n)]; var d = 0f; while (d < 900 && n + dir >= r.start && n + dir < r.start + r.count) { d += Flat(Island.P[n], Island.P[n + dir]); n += dir; } if (d > best) { best = d; end = Island.P[n]; } } else { var to = On(from + new Vector3(0, 0, dir * 330)); if (Flat(to, from) > best) { best = Flat(to, from); end = to; } } } j.legs.Add((end, "Finish")); }
            // What it is, and who else is in it.
            if (tale == "boss")
            {
                var r = Career.Now; j.rival = r; j.title = r.name; j.mode = r.mode; j.laps = r.laps; j.closed = r.closed; j.heat = r.no == 1 && Career.Flag("ghost") == 1 ? 3 : r.heat; j.hour = r.hour; j.sky = r.sky; j.foes.Add((r.ride, r.name, r.skill)); if (j.mode != "circuit") To(r.legs); j.pay = new[] { 1500 + 500 * (10 - r.no), 0, 0 };
            }
            else if (tale == "rescue") { j.title = "The ambush"; j.hour = 20.5f; j.sky = Sky.Kind.Rain; if (rescue) { j.mode = "run"; To("Harbour Police", "Old Town Point", "Old Town Hospital"); } else { j.mode = "sprint"; j.foes.Add(("car_bastion", "THE LIFT", .9f)); To("South Highway Fuel", "Industrial Fuel", "Industrial Strip"); } j.pay = new[] { 2500, 2500, 2500 }; }
            else if (tale == "father") { j.title = "Father's route"; j.mode = "ghost"; j.closed = true; j.laps = 2; j.hour = 6.1f; j.sky = Sky.Kind.Clear; j.pay = new[] { 3000, 3000, 3000 }; }
            else if (tale == "gauntlet") { j.title = "The gauntlet"; j.mode = "knock"; j.closed = true; j.laps = 3; j.hour = 23; j.foes.Add(("car_kitsune", "YUKI", .95f)); j.foes.Add(("car_brigand", "TOMAS", .92f)); j.foes.Add(("car_vector_gp", "SANA", .9f)); To("Ria's Cars", "Port Vardhan General", "Neon Mile"); j.pay = new[] { 4000, 0, 0 }; }
            else if (tale == "dev") { j.title = "Dev's race"; j.mode = "sprint"; j.bikes = true; Leg(600, 1700); Leg(500, 1700); Leg(500, 1700); j.foes.AddRange(Career.Crowd(3, seed + Career.DevWins * 3, true)); j.pay = new[] { 1200, 0, 0 }; }
            else
            {
                switch (j.mode)
                {
                    case "sprint": Leg(500, 1700); Leg(500, 1700); Leg(500, 1700); j.foes.AddRange(Career.Crowd(3, seed, Game.I.player.spec.bike)); break; case "escape": Leg(600, 1900); Leg(500, 1700); Leg(500, 1700); j.foes.AddRange(Career.Crowd(2, seed, Game.I.player.spec.bike)); j.heat = Mathf.Clamp(1 + Career.Down / 3, 1, 4); break;
                    case "circuit": j.laps = 2; j.closed = true; j.foes.AddRange(Career.Crowd(3, seed, Game.I.player.spec.bike)); break; case "knock": j.laps = 3; j.closed = true; j.foes.AddRange(Career.Crowd(3, seed, Game.I.player.spec.bike)); break; case "drag": Strip(); j.closed = true; j.foes.AddRange(Career.Crowd(1, seed, Game.I.player.spec.bike)); break;
                    case "drift": Leg(400, 1300); Leg(400, 1300); Leg(300, 1300); j.target = 900 + 260 * Mathf.Min(8, Career.Down); break; case "evade": j.heat = Mathf.Clamp(1 + Career.Down / 2, 1, 5); break; case "load": Leg(900, 3000); break; default: if (k == "offroad") { Leg(600, 2200); Leg(600, 2200); } else for (var i = 0; i < 5; i++) Leg(700, 2600); break;
                }
                j.pay = j.mode switch { "drag" => new[] { 500, 0, 0 }, "load" => new[] { 600, 400, 250 }, "evade" => new[] { 300, 300, 300 }, "run" when k == "boss" => new[] { 3000, 2000, 1200 }, "run" => new[] { 900, 600, 300 }, "drift" => new[] { 900, 900, 900 }, _ => new[] { 800 + 120 * Career.Down, 0, 0 } };
            }
            // The line it follows: round the track, or along the streets from one marker to the next.
            void Build()
            {
                j.marks.Clear();
                var way = new List<Vector3>(); var part = new List<Vector3>(); var turns = new List<(int, int)>(); var a = s.at; var round = new List<(Vector3, string)>(j.legs); if (j.laps > 1) { round.Add((s.at, "Line")); j.legs.Clear(); for (var l = 0; l < j.laps; l++) j.legs.AddRange(round); } var face = Vector3.zero; for (var l = 0; l < j.legs.Count; l++) { var at = j.legs[l].at; part.Clear(); turns.Clear(); Island.I.Way(a, face, at, part, turns); /* in and straight back out again is no race: the marker moves to where the two ways part */ if (l > 0) { while (way.Count > 2 && part.Count > 2 && Flat(way[^2], part[1]) < 9) { way.RemoveAt(way.Count - 1); part.RemoveAt(0); } j.legs[l - 1] = (way[^1], j.legs[l - 1].name); } foreach (var q in part) if (way.Count == 0 || Flat(way[^1], q) > .5f) way.Add(q); if (way.Count > 1) face = (way[^1] - way[^2]).normalized; a = at; }
                if (way.Count < 2) way.Add(way[0] + Vector3.forward * 20); j.course = Course.Lay(way); j.course.lap = j.course.Length / j.laps; var from_ = 0; foreach (var (at, _) in j.legs) { var best = 1e9f; var n = from_; for (var i = from_; i < j.course.n; i++) { var d = Flat(j.course.p[i], at); if (d < best - 1) { best = d; n = i; } else if (d > best + 500 && best < 25) break; } j.marks.Add(n); from_ = n; } for (var i = j.legs.Count - 2; i >= 0; i--) if (j.marks[i] < 40 || j.marks[i + 1] - j.marks[i] < 25) { j.legs.RemoveAt(i); j.marks.RemoveAt(i); } j.length = j.course.Length;
            }
            if (j.mode is "circuit" or "ghost" || tale == null && k == "circuit") Ring(s, j); else if (j.legs.Count > 0) { Build(); for (var n = 0; n < 5 && j.length < 3200 && (tale == null || tale == "dev") && (j.mode == "sprint" || j.mode == "escape"); n++) { Leg(600, 1900); Build(); } }
            float L = j.length, n_ = j.legs.Count; j.times = tale == null && k == "boss" ? new[] { L / 40 + 3 * n_, L / 35 + 4 * n_, L / 30 + 5 * n_ } : j.mode == "drift" ? new[] { L / 13, L / 13, L / 13 + .1f } : tale == "rescue" ? new[] { L / 34, L / 29, L / 25 + 8 } : new[] { L / 35 + 4 * n_, L / 28 + 5 * n_, L / 20 + 6 * n_ }; return s.job = j;
        }
        bool rescue = true;
        /// A lap of the real circuit nearest the sign, four markers to a lap.
        void Ring(Spot s, Job j)
        {
            var best = 1e9f; var at = 0; Island.Road ring = null; foreach (var r in Island.Roads) if (r.kind == 5) for (var i = r.start; i < r.start + r.count; i++) { var d = Flat(Island.P[i], s.at); if (d < best) { best = d; at = i; ring = r; } } var n = ring.count; var way = new List<Vector3>(); if (Flat(Island.P[ring.start], Island.P[ring.start + n - 1]) < 2) n--; for (var i = 0; i <= n; i++) way.Add(Island.P[ring.start + (at - ring.start + i) % n]);
            j.course = Course.Lay(way, j.laps, true); j.length = j.course.Length; var one = Mathf.RoundToInt(j.course.lap / Course.Step); for (var l = 0; l < j.laps; l++) for (var q = 1; q <= 4; q++) { var i = Mathf.Min(j.course.n - 1, l * one + one * q / 4); j.marks.Add(i); j.legs.Add((j.course.p[i], q == 4 ? "Line" : $"Marker {q}")); }
        }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); } static string Clock(float t) => $"{(int)t / 60}:{t % 60:00.0}"; static readonly string[] Medal = { "GOLD", "SILVER", "BRONZE" }; static string Best(Job j) => "nlr.best." + j.kind + "." + j.title;
        static string What(Job j) => j.mode switch { "sprint" => $"street race, traffic on, {j.foes.Count + 1} {(j.bikes ? "bikes" : "drivers")}", "escape" => $"race with the police after you, heat {j.heat}. Win it while you run", "circuit" => $"{j.laps} laps, closed track: no traffic, no police", "knock" => $"knockout, closed track: last through each lap is out", "drag" => "drag race, closed road", "drift" => $"drift {j.target:N0} points before the clock runs out", "evade" => $"heat {j.heat}. Lose the police", "load" => "delivery, mind the bumper", "ghost" => "his last lap. Follow the white car", "duel" => "harbour to the island, at dawn", _ => j.kind == "boss" ? "the long way round the city" : "against the clock" };
        (string, string) Words(Spot s)
        {
            var name = s.place.name.ToUpperInvariant(); var tale = Career.At(s.place); if (tale == null) switch (s.place.kind)
            {
                case "garage": return ($"E   ENTER {name}", "parts, paint, wheels and power"); case "safe": return ($"E   ENTER {name}", Career.Over ? "swap your ride, or swap who is driving" : "swap your ride, change your clothes"); case "cars": return ($"E   {name}", "see what you have won"); case "bikes": return ($"E   {name}", Career.Over && Career.Dev ? "pick a bike" : Career.Down == 0 ? "bikes only. Somebody here knows you" : "Dev's place. No race on tonight"); case "photo": return ($"E   TAKE THE PICTURE", PlayerPrefs.GetInt("nlr.photo." + s.place.name, 0) == 1 ? "you already have this one" : $"{s.place.name}, +250 REP"); case "fuel": return ("", "");
            }
            var j = Plan(s); if (j.rival != null) return ($"E   RACE {j.rival.name}, NUMBER {j.rival.no}", What(j)); if (tale == "dev") return ("E   RIDE AS DEV", What(j)); if (tale != null) return ($"E   {j.title.ToUpperInvariant()}", tale == "rescue" ? "Dev is down" : What(j));
            var best = PlayerPrefs.GetFloat(Best(j), 0); var timed = j.mode is "run" or "load"; var done = !timed && j.mode != "evade" && Career.Did(s.place.name); return ($"E   {(j.mode == "load" ? "TAKE THE PARCEL" : j.mode == "evade" ? "WAKE THE POLICE" : "START " + name)}", $"{What(j)}{(j.length > 0 ? ", " + Options.Far(j.length) : "")}{(timed ? $", gold {Clock(j.times[0])}{(best > 0 ? $", your best {Clock(best)}" : "")}" : "")}, {(done ? j.pay[0] / 2 : j.pay[0]):N0} REP{(done ? ", already counted" : "")}");
        }
        readonly List<Racer> field = new(); readonly List<(Racer r, float at)> gone = new(); Spot from; int mine, rank, lapNow, told, drifted; float againAt = -99, leadSaid; Racer ghost; float ghostAt; string wasRide;
#if UNITY_EDITOR
        float noteAt;
#endif
        void Begin(Spot s)
        {
            var tale = Career.At(s.place); if (s.place.kind == "bikes" && tale == null) { Sound.Play("lost", .5f); return; } if (s.place.kind == "boss" && tale == null && !Career.Over) return; from = s; World.Go(null); Show(prompt, false); Show(about, false); inside = true;
            void Go() { inside = false; Start_(s); }
            if (tale == "boss") Story.Scene(Career.Now.meet, Go); else if (tale == "rescue") { Story.Scene(Script.Ambush); Story.Ask("Dev is bleeding at the docks. The car that hit him is getting away.", "REACH DEV", "CATCH THE CAR", n => { rescue = n == 0; s.job = null; Career.Judge(n == 0 ? 2 : -2); Go(); }); } else if (tale == "father") Story.Scene(Script.Route, Go); else if (tale == "gauntlet") Story.Scene(Script.Gauntlet, Go); else if (tale == "dev") Story.Scene(Script.DevStart[Career.DevWins % Script.DevStart.Length], Go); else Go();
        }
        void Start_(Spot s)
        {
            var j = Plan(s); var g = Game.I; if (j.bikes && !g.player.spec.bike) { wasRide = g.player.spec.id; var n = PlayerPrefs.GetString("nlr.s.bike", "bike_nightjar"); g.Drive(Spec.All.ContainsKey(n) ? n : "bike_nightjar", s.at + Vector3.up * .3f, g.player.transform.rotation); Garage.SelectRide(wasRide); }
            run = j; leg = 0; hits = 0; mine = 0; rank = j.foes.Count + 1; lapNow = 0; told = 0; drifted = 0; leadSaid = 0; lost = false; startAt = Time.time + 6.1f; shown = -1; helped = g.Piloting && !Perf.Testing; foreach (var (r, _) in gone) r.Leave(); gone.Clear(); field.Clear(); if (j.sky != null) Sky.Turn(j.sky.Value, true); if (j.hour >= 0 && Options.Clock == 0) Sky.Hour = j.hour;
            if (j.course != null)
            {
                var c = j.course; var wide = Mathf.Clamp(c.wide[3] / 2 - 2.2f, 1.9f, 3.4f); var alone = j.foes.Count < 2; var k = Mathf.Min(2, c.n - 1); var ahead = c.p[Mathf.Min(c.n - 1, k + 7)] - c.p[k]; ahead.y = 0; ahead = ahead.sqrMagnitude > 1 ? ahead.normalized : c.d[k]; for (var i = 0; i <= Mathf.Min(12, c.n - 1); i++) c.d[i] = ahead; var at = c.p[k] + c.Side(k) * wide; g.RunUp(at, ahead, 0); if (c.p[k].y > City.Height(at.x, at.z) + 1.5f) g.player.Place(new Vector3(at.x, c.p[k].y + .4f, at.z), Quaternion.LookRotation(c.d[k])); if (Traffic.I) foreach (var q in Traffic.I.cars) if (q.gameObject.activeSelf && Flat(q.transform.position, at + c.d[k] * 60) < 120) q.gameObject.SetActive(false);
                for (var i = 0; i < j.foes.Count; i++) { var (ride, name, skill) = j.foes[i]; field.Add(new Racer(c, ride, name, skill, alone ? k : 2 + (i + 1) / 2 * 3, (alone ? -1 : i % 2 == 0 ? -1 : 1) * wide, ride == "car_meridian" ? new Color(.012f, .012f, .016f) : null)); }
                if (j.mode == "ghost") { ghost = new Racer(c, "car_northstar_gp", "RAJAN", 1, 8, 0, new Color(.95f, .95f, .97f)); foreach (var b in ghost.car.GetComponentsInChildren<Collider>()) b.enabled = false; ghost.car.rb.interpolation = RigidbodyInterpolation.None; ghost.car.rb.isKinematic = true; ghost.car.enabled = false; ghostAt = 8 * Course.Step; }
            }
            if (j.course == null) { var t_ = g.player.transform; var way = t_.forward; var to = s.at; if (Island.Out(to.x, to.z) > 14) { way = Island.Along(Island.Nearest(to)); } else { g.Nearest(to, out var ci, out var cj); way = Mathf.Abs(City.I.rx[ci] - to.x) < Mathf.Abs(City.I.rz[cj] - to.z) ? Vector3.forward * (to.x >= City.I.rx[ci] ? 1 : -1) : Vector3.right * (to.z >= City.I.rz[cj] ? -1 : 1); } g.RunUp(to, way, 0); } g.Settle(); if (!Perf.Testing) g.HandsOn(); if (j.legs.Count > 0) Next(); else gate.SetActive(false); Sound.Play("stamp", .7f); if (j.mode == "evade") Story.Radio(Script.Heat[Random.Range(0, Script.Heat.Length)]);
        }
        void Next() { var (at, name) = run.legs[leg]; gate.SetActive(true); gate.transform.position = at; var last = leg == run.legs.Count - 1; var say = last ? "Finish" : name is "Line" ? "Line" : $"Checkpoint {leg + 1}"; if (run.course != null) { var way = new List<Vector3>(); for (var i = leg == 0 ? 0 : run.marks[leg - 1]; i <= run.marks[leg]; i += 3) way.Add(run.course.p[i]); way.Add(at); if (!last) { var end = Mathf.Min(run.marks[leg] + 40, run.course.n - 1); for (var i = run.marks[leg] + 3; i <= end; i += 3) way.Add(run.course.p[i]); } World.Follow(way, say); } else World.Go(World.ToMap(at), say); }
        bool lost;
        void Clean() { gate.SetActive(false); Show(timer, false); big.gameObject.SetActive(false); World.Go(null); foreach (var r in field) { if (r.finish < 0) r.finish = clock; gone.Add((r, Time.time + 6)); } field.Clear(); if (ghost != null) { ghost.Leave(); ghost = null; } }
        public static void Drop(string why = null) { if (!Running) return; var j = I.run; I.run = null; I.Clean(); if (why != null) { I.Say(why); Sound.Play("lost", .6f); } I.Home(j, 1.6f); I.againAt = Time.unscaledTime + 12; }
        /// A new or loaded game: nobody is at the door and nothing is half done.
        public static void Calm() { if (!I) return; I.StopAllCoroutines(); I.inside = I.shooting = false; I.black = 0; I.wasRide = null; I.againAt = -99; I.from = null; foreach (var (r, _) in I.gone) r.Leave(); I.gone.Clear(); foreach (var s in I.all) s.job = null; }
        /// The police gave up, or were shaken off.
        public static void Evaded() { if (Running && I.run.mode == "evade") { I.clock = Time.time - I.startAt; I.Won(0, 1); } else if (UnityEngine.Random.value < .5f) Story.Radio(Script.Away[UnityEngine.Random.Range(0, Script.Away.Length)]); }
        public static void Drifted(float points) { if (Running && I.run.mode == "drift" && Time.time > I.startAt) I.drifted += Mathf.RoundToInt(points / 10) * 10; }
        /// After one of Dev's races the car is where it was left.
        void Home(Job j, float wait) { if (j.bikes && wasRide != null && !(Career.Over && Career.Dev)) StartCoroutine(Swap(wait)); } IEnumerator Swap(float wait) { var ride = wasRide; wasRide = null; var to = from; inside = true; yield return new WaitForSeconds(wait); for (var a = 0f; a < 1; a += Time.unscaledDeltaTime * 3) { black = a; yield return null; } black = 1; var g = Game.I; Police.Forget(); g.Drive(ride, to.at + Vector3.up * .3f, g.player.transform.rotation); g.Jump(to.at); holdFire = true; yield return null; for (var a = 1f; a > 0; a -= Time.unscaledDeltaTime * 2) { black = a; yield return null; } black = 0; inside = false; SaveSystem.AutoSave("DEV'S RACE"); }
        /// A bump while carrying something fragile, or racing for a clean time.
        public static void Bump(float hard) { if (Running && hard > 6 && Loads.Contains(I.run.kind) && I.run.story == null && Time.time > I.startAt) { I.hits++; if (I.hits >= 5) Drop("PARCEL SMASHED"); } }
        void Say(string words) { Ui.Refit(card, words); cardAt = Time.unscaledTime; }
        static string One(string[] l) => l[Random.Range(0, l.Length)];
        void Fail(string why) { Drop(why); if (Random.value < .6f) Story.Radio(One(Script.Lost)); SaveSystem.AutoSave("EVENT OVER"); }
        void Finish()
        {
            var j = run; var t = clock; if (j.foes.Count > 0 && j.mode != "knock") { var place = 1 + field.Count(r => r.finish >= 0); if (place > 1) { Fail($"{place}{(place == 2 ? "ND" : place == 3 ? "RD" : "TH")}   ONLY THE WIN COUNTS"); return; } Won(0, 1); return; }
            if (j.mode == "drift") { if (drifted < j.target) Fail($"{drifted:N0} OF {j.target:N0}   NOT ENOUGH"); else Won(0, 1); return; } if (j.mode == "ghost") { Won(0, 1); return; }
            var m = System.Array.FindIndex(j.times, x => t <= x); if (helped) { Clean(); run = null; SaveSystem.AutoSave("EVENT COMPLETE"); Say($"{Clock(t)}   NO HANDS, NO MEDAL"); return; } if (j.story == null) { var best = PlayerPrefs.GetFloat(Best(j), 0); if (best == 0 || t < best) PlayerPrefs.SetFloat(Best(j), t); } if (m < 0) { Fail($"{Clock(t)}   TOO SLOW"); return; } Won(m, j.mode == "load" ? 1 - hits * .15f : 1);
        }
        void Won(int m, float share)
        {
            var j = run; run = null; var t = clock; Clean(); againAt = -99; if (helped) { Say("NO HANDS, NO WIN"); Home(j, 1.6f); return; } var again = j.story == null && j.mode is not "run" and not "load" and not "evade" && Career.Did(j.title); var pay = Mathf.RoundToInt(j.pay[m] * share * (again ? .5f : 1) / 10) * 10; Stunts.Earn(pay); PlayerPrefs.SetInt("nlr.wins", Wins + 1); Sound.Play("stamp", 1);
            var head = j.mode switch { "run" or "load" => Medal[m], "evade" => "CLEAN AWAY", "knock" => "LAST ONE STANDING", "drift" => $"{drifted:N0} POINTS", "ghost" => "HIS LINE. YOUR HANDS", _ => j.rival != null ? "TAKEN DOWN" : "FIRST" }; Say($"{head}   {(j.mode == "drift" || j.mode == "evade" ? "" : Clock(t) + "   ")}+{pay:N0} REP");
            switch (j.story)
            {
                case "boss": Police.Forget(); Fallen(j.rival, false); break; case "dev": Career.DevWon(); Story.Radio(One(Script.DevWin)); Home(j, 3.2f); break;
                case "rescue": Career.Finished("rescue"); Story.Scene(rescue ? Script.Saved : Script.Chased); break; case "father": Career.Finished("father"); Story.Scene(Script.RouteEnd); break; case "gauntlet": Career.Finished("gauntlet"); Story.Scene(Script.GauntletEnd); break;
                default: if (j.mode is "load" or "evade") Career.SideDone(); else if (!again) Career.RaceWon(j.title); if (Random.value < .45f) Story.Radio(One(Script.Won)); break;
            }
            PlayerPrefs.Save(); SaveSystem.AutoSave("EVENT COMPLETE");
        }
        /// A rival is beaten: their words, what it opens, and now and then a choice.
        void Fallen(Career.Rival r, bool crashed)
        {
            void Tell() { var car = Spec.All[r.ride].name.ToUpperInvariant(); var step = System.Array.IndexOf(Career.LevelNeeds, Career.Down); Say($"{car} IS YOURS"); Story.Radio($"DELL: Number {r.no} is down! The {Spec.All[r.ride].name} is waiting in your safe house, Rebel.{(Career.Down == 2 ? " And you've got nitro now. Shift!" : "")}{(step > 0 ? $" {Garage.Levels[step]} parts are on the shelf too." : "")}"); SaveSystem.AutoSave($"{r.name} DOWN"); }
            if (r.no == 1) { Career.Flag("end", crashed ? 2 : 1); Career.Judge(crashed ? -5 : 5); Career.Fell(); Story.Scene(crashed ? Script.Crash : Script.Clean, () => { Tell(); Story.Radio(Script.Free); }); SaveSystem.AutoSave("THE END"); return; }
            if (r.no == 7) { Career.Fell(); Story.Ask("Yuki holds out the keys to her Kitsune.", "TAKE HER CAR", "LEAVE HER THE KEYS", n => { Career.Judge(n == 0 ? -1 : 1); if (n == 0) Stunts.Earn(1500); Story.Scene((n == 0 ? Script.YukiTake : Script.YukiLeave) + "\n" + r.after, Tell); }); return; }
            if (r.no == 2) { Career.Fell(); Story.Scene(Script.GhostAfter); Story.Ask("The Ghost takes off his mask. He is Dev's brother.", "SPARE HIM", "TAKE EVERYTHING", n => { Career.Judge(n == 0 ? 3 : -3); Career.Flag("ghost", n == 0 ? 1 : 2); if (n == 1) Stunts.Earn(4000); Story.Scene(n == 0 ? Script.GhostSpared : Script.GhostShamed); Story.Scene(Script.Reveal, Tell); }); return; }
            Career.Fell(); Story.Scene(r.after, Tell);
        }
        void Race(Vehicle p, Vector3 me)
        {
            var j = run; var c = j.course; if (c == null) return; var dt = Time.deltaTime; var left = startAt - Time.time; mine = c.Find(me, mine, 30); if (left > 0) { foreach (var r in field) { r.car.hold = true; r.car.throttle = 0; } return; }
            var my = mine * Course.Step; foreach (var r in field) { if (r.gone) continue; r.Drive(dt, r.Done - my, field); if (r.finish < 0 && r.at >= c.n - 3) { r.finish = clock; if (j.mode != "knock") Game.I.hud.Say($"{r.name} finished"); } } var was = rank; rank = 1 + field.Count(r => !r.gone && (r.finish >= 0 || r.Done > my)); if (rank == 1 && was > 1 && clock > 6 && Time.time > leadSaid) { leadSaid = Time.time + 60; Story.Radio("DELL: REBEL TAKES THE LEAD!"); }
#if UNITY_EDITOR
            if (Time.time > noteAt) { noteAt = Time.time + 5; System.IO.File.AppendAllText("Logs/race.txt", $"{j.title} {j.mode} {clock:0} s  me {my:0} of {c.Length:0} at {Game.I.player.speed * 3.6f:0} place {rank}  {(ghost != null ? $"ghost {ghostAt:0} {ghost.car.transform.position} " : "")}{string.Join("  ", field.Select(r => $"{r.name} {r.Done:0} at {r.car.speed * 3.6f:0} off {Flat(r.car.transform.position, c.p[r.at]):0.0}"))}\n"); }
#endif
            var first = field.Where(r => r.finish >= 0).Select(r => r.finish).DefaultIfEmpty(1e9f).Min(); if (j.mode != "knock" && clock > first + 40) { Fail("TOO FAR BEHIND"); return; }
            if (j.mode == "knock")
            {
                var end = (lapNow + 1) * c.lap - 9; var inIt = field.Where(r => !r.gone).ToList(); var over = inIt.Count(r => r.Done >= end) + (my >= end ? 1 : 0); if (over >= inIt.Count && inIt.Count > 0) { lapNow++; if (my < end) { Fail("LAST THROUGH. YOU'RE OUT"); return; } var last = inIt.OrderBy(r => r.Done).First(); last.gone = false; field.Remove(last); last.finish = clock; gone.Add((last, Time.time + 5)); Say($"{last.name} IS OUT"); Sound.Play("stamp", .9f); if (field.Count == 0) { Won(0, 1); return; } }
            }
            if (ghost != null) { var k = Mathf.Min(c.n - 2, (int)(ghostAt / Course.Step)); var gap = ghostAt - my; var v = c.Pace(k, 11.5f, 8) * (gap > 70 ? .55f : gap < 18 ? 1.15f : 1); ghostAt += Mathf.Min(62, v) * Mathf.Clamp01((clock + .5f) / 6) * dt; var f = ghostAt / Course.Step - k; var at = Vector3.Lerp(c.p[k], c.p[k + 1], f); var turn = Quaternion.LookRotation(Vector3.Slerp(c.d[k], c.d[k + 1], f) + Vector3.up * ((c.p[k + 1].y - c.p[k].y) / Course.Step)); ghost.car.transform.SetPositionAndRotation(at, turn); if (told < 3 && my > c.Length * (.18f + .27f * told)) Story.Radio(Script.Lap[told++]); if (ghostAt > c.Length * .95f) { ghost.Leave(); ghost = null; Story.Radio("RAJAN: Boys... don't lift."); } }
            if (j.mode == "duel") { var far = my / c.Length; if (told < Script.Duel.Length && far > .1f + .11f * told) { Story.Radio(Script.Duel[told++]); } if (far > .82f && told < 90) { told = 90; Story.Radio(Script.LastCorner); } var v = field.Count > 0 ? field[0] : null; if (v != null && v.hits > 60 && far > .55f) { v.car.Wreck(me, 26); Game.I.Freeze(.5f); Game.I.Shake(1.2f); Career.Flag("end", 2); var r = j.rival; Say("CRASHED OUT"); run = null; field.Clear(); gone.Add((v, Time.time + 14)); Clean(); Stunts.Earn(j.pay[0]); StartCoroutine(After(3.5f, () => Fallen(r, true))); } }
        }
        static IEnumerator After(float s, System.Action then) { yield return new WaitForSeconds(s); then(); }
        /// For the music: seconds to the start, your place, how many race and how much of it is behind you.
        public static float ToGo => I && I.run != null && I.run.course != null ? I.startAt - Time.time : 0; public static int Place => I ? I.rank : 1; public static int Field => I ? I.field.Count + 1 : 1; public static float Share => I && I.run != null && I.run.course != null ? I.mine / (float)I.run.course.n : 0; public static string Called => I && I.run != null ? I.run.title ?? "" : "";
        public static bool Racing => I && I.run != null && I.run.mode != "evade";
        /// Before the lights: everybody on the grid is shown, from far and from close, then the camera comes home behind you.
        public static bool Parade => I && I.run != null && I.run.course != null && I.startAt - Time.time > 1.15f;
        public static void Show_(Camera cam)
        {
            var me = Game.I.player; var cars = new List<(Vehicle v, string name)>(); foreach (var r in I.field) if (r.car) cars.Add((r.car, r.name)); if (I.ghost != null) cars.Add((I.ghost.car, "RAJAN VARDHAN")); cars.Add((me, I.run.bikes || Career.Over && Career.Dev ? "DEV RAO" : "ARJUN VARDHAN")); var gone_ = 6.1f - (I.startAt - Time.time); const float all = 4.95f, far = 1.15f; var c = I.run.course; var mid = Vector3.zero; foreach (var (v, _) in cars) mid += v.transform.position; mid /= cars.Count; var f = c.d[2]; var r_ = c.Side(2);
            void Put(Vector3 at, Vector3 look, float fov) { var g = City.Height(at.x, at.z) + .22f; if (at.y < g && g - at.y < 6) at.y = g; cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at)); cam.fieldOfView = fov; cam.nearClipPlane = .08f; }
            if (gone_ < far) { var t = gone_ / far; Put(mid + f * Mathf.Lerp(24, 17, t) + r_ * Mathf.Lerp(-7, -3, t) + Vector3.up * Mathf.Lerp(5.5f, 2.2f, t), mid + Vector3.up * .6f, 42); Name(-1, null); return; }
            var each = (all - far) / cars.Count; var n = Mathf.Min(cars.Count - 1, (int)((gone_ - far) / each)); var k = (gone_ - far) / each - n; var (car, name) = cars[n]; var q = car.transform; var len = car.spec.length / 2; var close = n % 2 == 0; var side = Vector3.Dot(q.position - c.p[car == me ? 2 : 3], r_) > 0 ? -1f : 1f; Vector3 P(float x, float y, float z) => q.position + q.right * x + Vector3.up * y + q.forward * z;
            if (close) Put(P(side * Mathf.Lerp(3.1f, 2.5f, k), .5f, len + Mathf.Lerp(3.2f, 2.3f, k)), P(0, .6f, len * .2f), 44); else Put(P(side * Mathf.Lerp(3.4f, 2.9f, k), Mathf.Lerp(.9f, 1.3f, k), Mathf.Lerp(-len - 1.2f, .4f, k)), P(0, .6f, .3f), 46); Name(n, $"{name}   {Spec.All[car.spec.id].name.ToUpperInvariant()}");
        }
        static void Name(int n, string words) { if (n == I.shown) return; I.shown = n; Show(I.prompt, words != null); if (words != null) { Ui.Refit(I.prompt, words); Sound.Play("paper", .5f, 1.2f); } }
        /// Where the others are, for the mini map.
        public static IEnumerable<(Vehicle car, int place, bool boss)> Others { get { if (!I || I.run == null) yield break; var my = I.mine * Course.Step; foreach (var r in I.field) if (r.car && !r.gone) yield return (r.car, 1 + (my > r.Done && r.finish < 0 ? 1 : 0) + I.field.Count(q => q != r && !q.gone && (q.finish >= 0 && (r.finish < 0 || q.finish < r.finish) || r.finish < 0 && q.Done > r.Done)), I.run.rival != null); if (I.ghost != null) yield return (I.ghost.car, 1, true); } }
        IEnumerator Doors(Spot s)
        {
            inside = true; for (var a = 0f; a < 1; a += Time.unscaledDeltaTime * 4) { black = a; yield return null; } black = 1; Sound.Play("wrench", .6f); Visiting = s.place.kind; Menu.Show(1); yield return null; for (var a = 1f; a > 0; a -= Time.unscaledDeltaTime * 3) { black = a; yield return null; } black = 0; inside = false;
        }
        IEnumerator Snap(Spot s)
        {
            shooting = true; yield return new WaitForEndOfFrame(); yield return new WaitForEndOfFrame(); var dir = System.IO.Path.Combine(Application.persistentDataPath, "Photos"); System.IO.Directory.CreateDirectory(dir); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"{s.place.name} {System.DateTime.Now:yyyy-MM-dd HH-mm-ss}.png")); yield return new WaitForEndOfFrame(); shooting = false; Sound.Play("tick", 1); var key = "nlr.photo." + s.place.name; if (PlayerPrefs.GetInt(key, 0) == 0) { PlayerPrefs.SetInt(key, 1); Stunts.Earn(250); Say("GOT IT   +250 REP"); SaveSystem.AutoSave("PHOTO COMPLETE"); } else Say("ANOTHER ONE FOR THE WALL");
        }
#if UNITY_EDITOR
        /// How long everything is, for all ten names.
        public static void Lengths() { var was = Career.Down; for (var d = Career.Down; d < 10; d++) { var r = Career.Now; foreach (var s in I.all) if (Races.Contains(s.place.kind) && s.place.kind != "boss") { var j = I.Plan(s); System.IO.File.AppendAllText("Logs/race.txt", $"  {d} {j.title} {j.mode} {j.length:0} m, {j.legs.Count} markers\n"); } Career.Skip(); foreach (var m in r.missions) { var q = I.all.Find(x => x.place.name == Career.MissionPlace(m)); var j = I.Plan(q); System.IO.File.AppendAllText("Logs/race.txt", $"  {d} MISSION {j.title} {j.length:0} m\n"); Career.Finished(m); } var b = I.Plan(I.all.Find(x => x.place.name == r.place)); System.IO.File.AppendAllText("Logs/race.txt", $"  {d} RIVAL {b.title} {b.mode} {b.length:0} m  {string.Join(" > ", b.legs.Select(l => l.name))}\n"); Career.Fell(); } }
#endif
        /// For trying things out: through the doors from anywhere, and on to the grid of the nearest race.
        public static void Open(string kind) { var s = I.all.Find(q => q.place.kind == kind); if (s != null && !I.inside) I.StartCoroutine(I.Doors(s)); }
        public static void Try() { var p = Game.I.player.transform.position; var s = I.all.Where(q => q.place.kind is "street" or "circuit").OrderBy(q => Flat(q.at, p)).First(); if (I.run == null) I.Begin(s); }
        /// Called when the menu shuts: the doors close behind you, and the ring waits until you have driven out of it.
        public static void Left() { Visiting = ""; if (I) I.holdFire = true; }
        public static void Goto(string name) { var s = I.all.Find(q => q.place.name == name || q.place.kind == name); if (s == null || I.run != null) return; Game.I.Jump(s.at); Game.I.player.Place(s.at + Vector3.up * .3f, Game.I.player.transform.rotation); I.holdFire = false; }
        /// One after another, every kind of event that can be started.
        static int visit; public static void Visit() { var l = new[] { "Dockside Dash", "Old Town Slashes", "Metro Pillars Run", "Rajan Vardhan Circuit", "Island Circuit", "Industrial Strip", "Causeway Drag", "Port Vardhan Police HQ", "Neon Mall", "Nightjar Bikes", "Lakeside Sprint" }; Goto(l[visit++ % l.Length]); }
        public static void Ace() { if (!Running) return; if (I.run.mode == "drift") I.drifted = 9999; if (I.run.mode == "duel" && UnityEngine.InputSystem.Keyboard.current.shiftKey.isPressed) { I.field[0].hits = 99; I.mine = I.run.course.n * 3 / 4; I.startAt = Time.time - 1; var at = I.run.course.p[I.mine]; Game.I.player.Place(at + Vector3.up * .4f, Quaternion.LookRotation(I.run.course.d[I.mine]), 20); return; } I.Won(0, 1); }
        /// Points the way to the next thing the ladder asks for.
        public static void Seek(string what)
        {
            if (!I || Running) return; var p = Game.I.player.transform.position; Spot s = null; if (what == "boss") s = I.all.Find(q => q.place.name == Career.Now?.place); else if (what == "mission") { var m = Career.Now?.missions.FirstOrDefault(q => !Career.MissionDone(q)); if (m != null) s = I.all.Find(q => q.place.name == Career.MissionPlace(m)); } else if (what == "dev") s = I.all.Where(q => q.place.kind == "bikes").OrderBy(q => Flat(q.at, p)).FirstOrDefault();
            else if (what == "race") s = (Career.Down == 0 && Career.Won == 0 ? I.all.Find(q => q.place.name == "Dockside Dash") : null) ?? I.all.Where(q => q.place.kind is "street" or "circuit" or "drag" or "offroad" && !Career.Did(q.place.name) && Career.At(q.place) == null).OrderBy(q => Flat(q.at, p)).FirstOrDefault(); else s = I.all.Where(q => q.place.kind is "police" or "mall" or "port").OrderBy(q => Flat(q.at, p)).FirstOrDefault(); if (s == null) return; World.Go(World.ToMap(s.at), s.place.name); I.Say($"{s.place.name.ToUpperInvariant()} MARKED");
        }
        /// Points the way to the nearest garage.
        public static void Lead(string kind = "garage") { var p = Game.I.player.transform.position; var s = I.all.Where(q => q.place.kind == kind).OrderBy(q => Flat(q.at, p)).FirstOrDefault(); if (s == null || Running) return; World.Go(World.ToMap(s.at), s.place.name); I.Say(kind == "safe" ? "SAFE HOUSE MARKED" : "GARAGE MARKED"); }

        void Update()
        {
            var g = Game.I; if (!g || !g.player) return; var p = g.player; var me = p.transform.position; var hide = Intro.Playing || Title.Open || Menu.Open || Story.On; if (hide) quietTill = Time.unscaledTime + .5f; fade.color = new(0, 0, 0, black); var age = Time.unscaledTime - cardAt; Show(card, !hide && age < 3.6f); card.transform.parent.localScale = Vector3.one * (1 + .5f * Mathf.Exp(-age * 12));
            Spot now = null; for (var i = gone.Count - 1; i >= 0; i--) { var (r, at) = gone[i]; if (Time.time > at) { r.Leave(); gone.RemoveAt(i); } else r.Drive(Time.deltaTime, 0, field); } foreach (var s in all) { var d = Flat(s.at, me); var kind = Career.At(s.place) != null ? "boss" : s.place.kind; var on = d < 900 && run == null && !Story.On && !(s.place.kind == "boss" && kind == "boss" && Career.At(s.place) == null && !Career.Over); if (on && s.body && s.shown != kind) { Destroy(s.body); s.body = null; } if (on && !s.body) { s.shown = kind; (s.body, s.sign, s.ring) = Raise(kind, Glow(kind), 11); s.body.transform.position = s.at; } if (s.body && s.body.activeSelf != on) s.body.SetActive(on); if (on) Live(s.sign, s.ring, s.at, 11); if (on && d < 7 && Mathf.Abs(me.y - s.at.y) < 5) now = s; }
            if (Police.Chasing && now != null && now.place.kind is "garage" or "safe" or "cars" or "bikes" && run == null) { if (now != null) { Ui.Refit(prompt, "NOT WITH THE POLICE BEHIND YOU"); Show(prompt, !hide); Show(about, false); if (!hide) return; } } if (hide) { Show(prompt, false); Show(about, false); Show(timer, false); big.gameObject.SetActive(false); return; } var k = Keyboard.current; var pad = Gamepad.current; if (now == null) holdFire = false;
            if (run != null)
            {
                Live(gateSign, gateRing, gate.transform.position, 9); var left = startAt - Time.time; big.gameObject.SetActive(left > -.7f); if (left > -.7f) { var n = left > 0 ? Mathf.CeilToInt(Mathf.Min(5, left)).ToString() : "GO"; if (big.text != n) { big.text = n; Sound.Play(n == "GO" ? "stamp" : "tick", 1); } } if (g.Piloting && !Perf.Testing) helped = true; clock = Mathf.Max(0, Time.time - startAt); if (run.heat > 0 && !heated && left <= 0) { heated = true; Police.Start(run.heat); } if (left > 0) heated = false; if (!Parade && shown != -2) { shown = -2; Show(prompt, false); } Race(p, me); if (run == null) return; Show(timer, !Parade); var timed = run.mode is "run" or "load"; var want = timed ? System.Array.FindIndex(run.times, x => clock <= x) : 0; var lap = run.laps > 1 && run.course != null ? $"LAP {Mathf.Min(run.laps, 1 + (int)(mine * Course.Step / run.course.lap))}/{run.laps}   " : "";
                Ui.Refit(timer, run.mode switch { "run" or "load" => $"{Clock(clock)}   {(want < 0 ? "OVERTIME" : $"{Medal[want]} {Clock(run.times[want])}")}", "drift" => $"{drifted:N0} / {run.target:N0}   {Clock(Mathf.Max(0, run.times[0] - clock))}", "evade" => "LOSE THE POLICE", "ghost" => $"{lap}FOLLOW HIM", _ => $"{lap}{rank}/{field.Count + 1}   {Clock(clock)}" }); if (run.mode == "drift" && clock > run.times[0]) { Finish(); return; }
                if (left <= 0 && run.legs.Count > 0 && Flat(gate.transform.position, me) < (run.mode is "drag" or "circuit" or "ghost" ? 18 : 14)) { mine = Mathf.Max(mine, run.marks[leg]); leg++; if (leg == run.legs.Count) { if (run.mode == "knock") gate.SetActive(false); else Finish(); } else { Sound.Play("stamp", .6f, 1.2f); g.hud.Say($"{leg} of {run.legs.Count}"); Next(); } } if (run != null && k != null && k.xKey.wasPressedThisFrame) Drop("RUN DROPPED"); if (run != null && want < 0 && clock > run.times[2] * (run.story == "rescue" ? 1 : 1.6f)) Fail("TIME'S UP"); return;
            }
            if (now == null && from != null && Time.unscaledTime < againAt && !inside && !Police.Chasing) { Ui.Refit(prompt, "ENTER   TRY AGAIN"); Show(prompt, true); Show(about, false); if (k != null && k.enterKey.wasPressedThisFrame && Time.unscaledTime > quietTill) { againAt = -99; var s = from; Begin(s); } return; }
            if (now != null && now.place.kind == "fuel") { if (Time.time - fuelAt > 12 && p.nitro < .98f) { fuelAt = Time.time; p.nitro = 1; g.hud.Say("Nitro filled"); Sound.Play("nitro_on", .5f); } now = null; }
            var slow = p.rb.linearVelocity.magnitude < 9; var ask = now != null && !holdFire && !inside; if (ask) { var (a, b) = Words(now); Ui.Refit(prompt, slow ? a : "SLOW DOWN"); Ui.Refit(about, b); } Show(prompt, ask); Show(about, ask); if (!ask || !slow || Time.unscaledTime < quietTill) return;
            if (k != null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) || pad != null && pad.buttonWest.wasPressedThisFrame) { if (now.place.kind is "garage" or "safe" or "cars" && Career.At(now.place) == null || now.place.kind == "bikes" && Career.Over && Career.Dev && Career.At(now.place) == null) StartCoroutine(Doors(now)); else if (now.place.kind == "photo") { if (!shooting) StartCoroutine(Snap(now)); } else Begin(now); }
        }
        void LateUpdate() { if (shooting) { Game.I.hud.gameObject.SetActive(false); Show(prompt, false); Show(about, false); Show(card, false); } }
    }
}
