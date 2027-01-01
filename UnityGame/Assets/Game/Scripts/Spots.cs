using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.UI;
namespace PMW
{
    /// Everything on the map you drive to: a glowing ring on the road with its sign over it. Roll in, stop, press E. Garages open the workshop, races and deliveries start from here.
    public class Spots : MonoBehaviour
    {
        class Spot { public World.Place place; public Vector3 at; public GameObject body; public Transform sign, ring; public Job job; }
        class Job { public string title, kind; public List<(Vector3 at, string name)> legs = new(); public float length; public float[] times; public int[] pay; }
        public static Spots I; static readonly HashSet<string> Races = new() { "street", "circuit", "drag", "offroad", "boss" }, Loads = new() { "mall", "port" }; readonly List<Spot> all = new(); Spot near; Job run; int leg, hits; float clock, startAt, cardAt = -99, fuelAt = -99, black; bool inside, holdFire, shooting, helped; GameObject gate; Transform gateSign, gateRing;
        Text prompt, about, timer, big, card; Image fade; static Mesh tube, disc, quad; static Texture2D beam, halo, puff;
        /// What kind of place the player is parked in, while its doors are open: "garage", "safe", "cars", "bikes" or nothing.
        public static string Visiting { get; internal set; } = ""; public static bool Running => I && I.run != null; public static string RunKind => I && I.run != null ? I.run.kind : ""; public static bool ClosedEvent => RunKind is "circuit" or "drag"; public static bool Holding => I && (I.run != null && Time.time < I.startAt || I.inside);
        public static int Wins => PlayerPrefs.GetInt("nlr.wins", 0);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; Visiting = ""; tube = disc = quad = null; beam = halo = puff = null; }
        static Color Glow(string kind) => kind switch { "garage" => new(1, .82f, .08f), "safe" => new(.12f, .95f, .75f), "cars" or "bikes" => new(.2f, .55f, 1), "boss" => new(1, .08f, .1f), "photo" => new(.75f, .5f, 1), "fuel" => new(1, .45f, .08f), "mall" or "port" => new(.35f, 1, .3f), _ => new(1, .12f, .5f) };

        void Awake()
        {
            I = this; Ui.Canvas(gameObject, 420); Vector2 low = new(.5f, 0), mid = new(.5f, .5f); fade = Ui.Fill(transform, "Fade").gameObject.AddComponent<Image>(); fade.color = Color.clear; fade.raycastTarget = false;
            prompt = Ui.Strip(transform, "yellow", "-", Ui.Anton, 42, Ui.Ink, low, new(0, 330), -1.2f); about = Ui.Strip(transform, "black", "-", Ui.Typed, 25, Ui.Paper, low, new(0, 268), .5f); timer = Ui.Strip(transform, "pink", "0:00.0", Ui.Anton, 44, Ui.Ink, new(1, 1), new(-26, -152), 1.5f, 190, new(1, .5f)); big = Ui.Say(transform, "3", Ui.Marker, 230, Ui.Acid, mid, new(0, 120)); card = Ui.Strip(transform, "pink", "-", Ui.Marker, 62, Ui.Ink, mid, new(0, 170), -2);
            foreach (var p in World.Places) if (p.kind is "garage" or "safe" or "cars" or "bikes" or "photo" or "fuel" || Races.Contains(p.kind) || Loads.Contains(p.kind)) { var at = On(World.ToGame(new(p.x, p.y))); while (all.Exists(q => (q.at - at).sqrMagnitude < 26 * 26)) at = On(at + new Vector3(0, 0, 30)); var m = World.ToMap(at); p.x = m.x; p.y = m.y; all.Add(new Spot { place = p, at = at }); }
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
        Job Plan(Spot s)
        {
            if (s.job != null) return s.job; var k = s.place.kind; var j = new Job { kind = k, title = s.place.name }; var from = s.at; var seed = 0; foreach (var c in s.place.name) seed = seed * 31 + c & 0xffffff; var used = new HashSet<Spot> { s };
            void Leg(float min, float max) { var l = all.Where(q => !used.Contains(q)).Select(q => (q, d: Flat(q.at, from))).Where(q => q.d > min && q.d < max).OrderBy(q => q.q.place.name).ToList(); if (l.Count == 0) l = all.Where(q => !used.Contains(q)).Select(q => (q, d: Flat(q.at, from))).OrderBy(q => Mathf.Abs(q.d - (min + max) / 2)).Take(2).ToList(); if (l.Count == 0) return; var pick = l[seed++ % l.Count].q; used.Add(pick); j.legs.Add((pick.at, pick.place.name)); from = pick.at; }
            if (k == "drag") { var best = 0f; var end = from; foreach (var dir in new[] { 1, -1 }) { if (Island.Out(from.x, from.z) > 14) { var n = Island.Nearest(from); var r = Island.Roads[Island.Owner(n)]; var d = 0f; while (d < 900 && n + dir >= r.start && n + dir < r.start + r.count) { d += Flat(Island.P[n], Island.P[n + dir]); n += dir; } if (d > best) { best = d; end = Island.P[n]; } } else { var to = On(from + new Vector3(0, 0, dir * 330)); if (Flat(to, from) > best) { best = Flat(to, from); end = to; } } } j.legs.Add((end, "Finish")); }
            else if (k == "circuit") { Leg(400, 1500); Leg(400, 1500); j.legs.Add((s.at, "Finish")); } else if (k == "street") { Leg(500, 1700); Leg(500, 1700); Leg(500, 1700); } else if (k == "offroad") { Leg(600, 2200); Leg(600, 2200); } else if (k == "boss") for (var i = 0; i < 5; i++) Leg(700, 2600); else Leg(900, 3000);
            var way = new List<Vector3>(); var turns = new List<(int, int)>(); var a = s.at; foreach (var (at, _) in j.legs) { way.Clear(); turns.Clear(); Island.I.Way(a, Vector3.zero, at, way, turns); var d = 0f; for (var i = 1; i < way.Count; i++) d += Flat(way[i], way[i - 1]); j.length += Mathf.Max(d, Flat(a, at)); a = at; }
            float L = j.length, n_ = j.legs.Count; j.times = k == "drag" ? new[] { L / 45 + 2, L / 38 + 3, L / 28 + 4 } : k == "boss" ? new[] { L / 40 + 3 * n_, L / 35 + 4 * n_, L / 30 + 5 * n_ } : new[] { L / 35 + 4 * n_, L / 28 + 5 * n_, L / 20 + 6 * n_ }; j.pay = k == "boss" ? new[] { 3000, 2000, 1200 } : k == "drag" ? new[] { 500, 300, 150 } : Loads.Contains(k) ? new[] { 600, 400, 250 } : new[] { 900, 600, 300 }; return s.job = j;
        }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); } static string Clock(float t) => $"{(int)t / 60}:{t % 60:00.0}"; static readonly string[] Medal = { "GOLD", "SILVER", "BRONZE" }; static string Best(Job j) => "nlr.best." + j.kind + "." + j.title;
        (string, string) Words(Spot s)
        {
            var name = s.place.name.ToUpperInvariant(); switch (s.place.kind)
            {
                case "garage": return ($"E   ENTER {name}", "parts, paint, wheels and power"); case "safe": return ($"E   ENTER {name}", "swap your ride, change your clothes"); case "cars": return ($"E   {name}", "pick a car"); case "bikes": return ($"E   {name}", "pick a bike"); case "photo": return ($"E   TAKE THE PICTURE", PlayerPrefs.GetInt("nlr.photo." + s.place.name, 0) == 1 ? "you already have this one" : $"{s.place.name}, +250 REP"); case "fuel": return ("", "");
            }
            var j = Plan(s); if (s.place.kind == "boss" && Wins < 3) return ($"{name}   LOCKED", $"win {3 - Wins} more event{(Wins == 2 ? "" : "s")} and the rebel will talk to you"); var best = PlayerPrefs.GetFloat(Best(j), 0); var what = s.place.kind switch { "street" => "street run", "circuit" => "lap", "drag" => "drag run", "offroad" => "long way round", "boss" => "the rebel's own time", _ => "delivery, mind the bumper" }; return ($"E   {(Loads.Contains(s.place.kind) ? "TAKE THE PARCEL" : "START " + name)}", $"{what}, {Options.Far(j.length)}, gold {Clock(j.times[0])}, up to {j.pay[0]:N0} REP{(best > 0 ? $", your best {Clock(best)}" : "")}");
        }
        void Begin(Spot s)
        {
            var j = Plan(s); if (s.place.kind == "boss" && Wins < 3) { Sound.Play("lost", .5f); return; } run = j; leg = 0; hits = 0; startAt = Time.time + 3.4f; helped = Game.I.Piloting; var t = Game.I.player.transform; var way = new List<Vector3>(); Island.I.Way(s.at, Vector3.zero, j.legs[0].at, way, new List<(int, int)>()); var to = j.legs[0].at - s.at; for (var i = 1; i < way.Count; i++) if (Flat(way[i], s.at) > 14) { to = way[i] - s.at; break; } to.y = 0; Game.I.RunUp(s.at, to.normalized, 0); World.Go(null); Next(); Sound.Play("stamp", .7f); Show(prompt, false); Show(about, false);
        }
        void Next() { var (at, name) = run.legs[leg]; gate.SetActive(true); gate.transform.position = at; World.Go(World.ToMap(at), leg == run.legs.Count - 1 ? "Finish" : $"Checkpoint {leg + 1}"); }
        public static void Drop(string why = null) { if (!Running) return; I.run = null; I.gate.SetActive(false); Show(I.timer, false); I.big.gameObject.SetActive(false); World.Go(null); if (why != null) { I.Say(why); Sound.Play("lost", .6f); } }
        /// A bump while carrying something fragile, or racing for a clean time.
        public static void Bump(float hard) { if (Running && hard > 6 && Loads.Contains(I.run.kind) && Time.time > I.startAt) { I.hits++; if (I.hits >= 5) Drop("PARCEL SMASHED"); } }
        void Say(string words) { Ui.Refit(card, words); cardAt = Time.unscaledTime; }
        void Finish()
        {
            var j = run; var t = clock; var m = System.Array.FindIndex(j.times, x => t <= x); run = null; gate.SetActive(false); Show(timer, false); World.Go(null); if (helped) { SaveSystem.AutoSave("EVENT COMPLETE"); Say($"{Clock(t)}   NO HANDS, NO MEDAL"); return; } var best = PlayerPrefs.GetFloat(Best(j), 0); if (best == 0 || t < best) PlayerPrefs.SetFloat(Best(j), t); if (m < 0) { PlayerPrefs.Save(); SaveSystem.AutoSave("EVENT COMPLETE"); Say($"{Clock(t)}   TOO SLOW"); Sound.Play("lost", .6f); return; }
            var pay = j.pay[m]; if (Loads.Contains(j.kind)) pay = Mathf.RoundToInt(pay * (1 - hits * .15f) / 10) * 10; Stunts.Earn(pay); PlayerPrefs.SetInt("nlr.wins", Wins + 1); PlayerPrefs.Save(); SaveSystem.AutoSave("EVENT COMPLETE"); Say($"{Medal[m]}   {Clock(t)}   +{pay:N0} REP"); Sound.Play("stamp", 1);
        }
        IEnumerator Doors(Spot s)
        {
            inside = true; for (var a = 0f; a < 1; a += Time.unscaledDeltaTime * 4) { black = a; yield return null; } black = 1; Sound.Play("wrench", .6f); Visiting = s.place.kind; Menu.Show(1); yield return null; for (var a = 1f; a > 0; a -= Time.unscaledDeltaTime * 3) { black = a; yield return null; } black = 0; inside = false;
        }
        IEnumerator Snap(Spot s)
        {
            shooting = true; yield return new WaitForEndOfFrame(); yield return new WaitForEndOfFrame(); var dir = System.IO.Path.Combine(Application.persistentDataPath, "Photos"); System.IO.Directory.CreateDirectory(dir); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"{s.place.name} {System.DateTime.Now:yyyy-MM-dd HH-mm-ss}.png")); yield return new WaitForEndOfFrame(); shooting = false; Sound.Play("tick", 1); var key = "nlr.photo." + s.place.name; if (PlayerPrefs.GetInt(key, 0) == 0) { PlayerPrefs.SetInt(key, 1); Stunts.Earn(250); Say("GOT IT   +250 REP"); SaveSystem.AutoSave("PHOTO COMPLETE"); } else Say("ANOTHER ONE FOR THE WALL");
        }
        /// For trying things out: through the doors from anywhere, and on to the grid of the nearest race.
        public static void Open(string kind) { var s = I.all.Find(q => q.place.kind == kind); if (s != null && !I.inside) I.StartCoroutine(I.Doors(s)); }
        public static void Try() { var p = Game.I.player.transform.position; var s = I.all.Where(q => q.place.kind is "street" or "circuit").OrderBy(q => Flat(q.at, p)).First(); if (I.run == null) I.Begin(s); }
        /// Called when the menu shuts: the doors close behind you, and the ring waits until you have driven out of it.
        public static void Left() { Visiting = ""; if (I) I.holdFire = true; }
        /// Points the way to the nearest garage.
        public static void Lead(string kind = "garage") { var p = Game.I.player.transform.position; var s = I.all.Where(q => q.place.kind == kind).OrderBy(q => Flat(q.at, p)).FirstOrDefault(); if (s == null || Running) return; World.Go(World.ToMap(s.at), s.place.name); I.Say(kind == "safe" ? "SAFE HOUSE MARKED" : "GARAGE MARKED"); }

        void Update()
        {
            var g = Game.I; if (!g || !g.player) return; var p = g.player; var me = p.transform.position; var hide = Intro.Playing || Title.Open || Menu.Open; fade.color = new(0, 0, 0, black); var age = Time.unscaledTime - cardAt; Show(card, !hide && age < 3.6f); card.transform.parent.localScale = Vector3.one * (1 + .5f * Mathf.Exp(-age * 12));
            Spot now = null; foreach (var s in all) { var d = Flat(s.at, me); var on = d < 900 && run == null; if (on && !s.body) { (s.body, s.sign, s.ring) = Raise(s.place.kind, Glow(s.place.kind), 11); s.body.transform.position = s.at; } if (s.body && s.body.activeSelf != on) s.body.SetActive(on); if (on) Live(s.sign, s.ring, s.at, 11); if (d < 7 && Mathf.Abs(me.y - s.at.y) < 5) now = s; }
            if (Police.Chasing && now != null && now.place.kind is "garage" or "safe" or "cars" or "bikes" && run == null) { if (now != null) { Ui.Refit(prompt, "NOT WITH THE POLICE BEHIND YOU"); Show(prompt, !hide); Show(about, false); if (!hide) return; } } if (hide) { Show(prompt, false); Show(about, false); Show(timer, false); big.gameObject.SetActive(false); return; } var k = Keyboard.current; var pad = Gamepad.current; if (now == null) holdFire = false;
            if (run != null)
            {
                Live(gateSign, gateRing, gate.transform.position, 9); var left = startAt - Time.time; big.gameObject.SetActive(left > -.7f); if (left > -.7f) { var n = left > 0 ? Mathf.CeilToInt(Mathf.Min(3, left)).ToString() : "GO"; if (big.text != n) { big.text = n; Sound.Play(n == "GO" ? "stamp" : "tick", 1); } } if (g.Piloting) helped = true; clock = Mathf.Max(0, Time.time - startAt); Show(timer, true); var want = System.Array.FindIndex(run.times, x => clock <= x); Ui.Refit(timer, $"{Clock(clock)}   {(want < 0 ? "OVERTIME" : $"{Medal[want]} {Clock(run.times[want])}")}");
                if (left <= 0 && Flat(gate.transform.position, me) < (run.kind == "drag" ? 16 : 13)) { leg++; if (leg == run.legs.Count) Finish(); else { Sound.Play("stamp", .6f, 1.2f); g.hud.Say($"{leg} of {run.legs.Count}"); Next(); } } if (run != null && k != null && k.xKey.wasPressedThisFrame) Drop("RUN DROPPED"); if (run != null && want < 0 && clock > run.times[2] * 1.6f) Drop("TIME'S UP"); return;
            }
            if (now != null && now.place.kind == "fuel") { if (Time.time - fuelAt > 12 && p.nitro < .98f) { fuelAt = Time.time; p.nitro = 1; g.hud.Say("Nitro filled"); Sound.Play("nitro_on", .5f); } now = null; }
            var slow = p.rb.linearVelocity.magnitude < 9; var ask = now != null && !holdFire && !inside; if (ask) { var (a, b) = Words(now); Ui.Refit(prompt, slow ? a : "SLOW DOWN"); Ui.Refit(about, b); } Show(prompt, ask); Show(about, ask); if (!ask || !slow) return;
            if (k != null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) || pad != null && pad.buttonWest.wasPressedThisFrame) { if (now.place.kind is "garage" or "safe" or "cars" or "bikes") StartCoroutine(Doors(now)); else if (now.place.kind == "photo") { if (!shooting) StartCoroutine(Snap(now)); } else Begin(now); }
        }
        void LateUpdate() { if (shooting) { Game.I.hud.gameObject.SetActive(false); Show(prompt, false); Show(about, false); Show(card, false); } }
    }
}
