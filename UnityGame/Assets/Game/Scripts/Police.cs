using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
namespace PMW
{
    /// The law. Patrols mix with the traffic; break a rule where one can see and the chase is on: heat goes up, more of them come, the bounty climbs. Stop and you are busted; lose them, lie low, and the bounty is yours.
    public class Police : MonoBehaviour
    {
        class Cop { public Vehicle car; public Bar bar; public bool block, wrecked; public float sees, stuck, backing, side, planAt, down, hits, again, rammed = -99; public readonly List<Vector3> way = new(); public readonly List<(int at, int side)> turns = new(); public int at; public AudioSource siren; public bool fast; }
        /// The lights on the roof.
        public class Bar { public Material red, blue; public Light lamp; public void Flash(float t, bool on) { var a = on && t % .5f < .25f && t % .125f < .085f; var b = on && t % .5f >= .25f && t % .125f < .085f; red.SetColor("_Emit", new Color(1, .03f, .03f, a ? -16 : -.05f)); blue.SetColor("_Emit", new Color(.05f, .18f, 1, b ? -20 : -.05f)); if (lamp) { lamp.enabled = a || b; lamp.color = a ? new Color(1, .06f, .05f) : new Color(.08f, .2f, 1); } } }
        public static Police I; public static bool Chasing => I && I.on; public static IEnumerable<Vehicle> Cars { get { if (I) foreach (var c in I.cops) if (c.car) yield return c.car; } } public static IEnumerable<Vehicle> Hunting { get { if (I) foreach (var c in I.cops) if (c.car && !c.wrecked) yield return c.car; } } public static bool Hiding => I && I.hiding; public static int Level => I ? I.level : 0; public static IEnumerable<Vector3> Seen { get { if (I) foreach (var c in I.cops) if (c.car) yield return c.car.transform.position; } }
        readonly List<Cop> cops = new(); bool on, hiding; int level; float heat, bounty, shown, since, lostFor, coolLeft, coolAll, bust, sendAt, blockAt, checkAt, wrongFor, freeAt, saidAt; Vector3 last; readonly Dictionary<string, float> told = new(); (int i, int j) box = (-1, -1); Vehicle seenCar;
        Text units, badge, money, word, total, fine; Image needle, busted, evade, edgeL, edgeR, stamp; RectTransform panel, big; float stampAt = -99; static readonly int[] Many = { 0, 1, 2, 3, 4, 6 };
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => I = null;
        public static int Bounty => PlayerPrefs.GetInt("nlr.bounty", 0);

        void Awake()
        {
            I = this; Ui.Canvas(gameObject, 14); Vector2 low = new(.5f, 0), mid = new(.5f, .5f); Image Edge(string n, float x, Color c) { var i = Ui.Pic(transform, "nos_spark", new(x, .5f), Vector2.zero, new(900, 2300), c); i.name = n; return i; } edgeL = Edge("red", 0, Color.clear); edgeR = Edge("blue", 1, Color.clear);
            panel = Ui.Box(transform, "Chase", low, new(0, 82), new(760, 150)); panel.localScale = Vector3.one * .84f; Ui.Pic(panel, "panel", mid, Vector2.zero, new(780, 148), null, 34, .4f); Ui.Pic(panel, "tape", mid, new(-352, 66), new(120, 30), null, 0, 28); var tile = Ui.Pic(panel, "tile", mid, new(-306, -2), new(104, 104), Ui.Pink, 0, -5); badge = Ui.Say(tile.transform, "1", Ui.Anton, 62, Ui.Ink, mid, new(0, -7)); Ui.Say(tile.transform, "HEAT", Ui.Marker, 18, Ui.Ink, mid, new(0, 33));
            Ui.Say(panel, "BUSTED", Ui.Anton, 24, new Color(1, .25f, .25f), mid, new(-196, -40)); Ui.Say(panel, "EVADE", Ui.Anton, 24, Ui.Mint, mid, new(118, -40)); Ui.Pic(panel, "nos_swipe", mid, new(-40, -4), new(420, 40), new Color(1, 1, 1, .14f)); Image Half(Color c, int from) { var q = Ui.Pic(panel, "nos_swipe", mid, new(-40, -4), new(420, 40), c); q.type = Image.Type.Filled; q.fillMethod = Image.FillMethod.Horizontal; q.fillOrigin = from; q.fillAmount = 0; return q; } busted = Half(new Color(1, .16f, .16f), 0); evade = Half(Ui.Mint, 1); needle = Ui.Pic(panel, "bar", mid, new(-40, -4), new(16, 54), Ui.Paper);
            word = Ui.Say(panel, "IN PURSUIT", Ui.Marker, 26, Ui.Acid, mid, new(-40, 40)); money = Ui.Say(panel, "0", Ui.Anton, 46, Ui.Paper, mid, new(276, 4)); Ui.Say(panel, "BOUNTY", Ui.Marker, 20, Ui.Pink, mid, new(276, 42)); units = Ui.Say(panel, "1 UNIT", Ui.Typed, 20, Ui.Paper, mid, new(276, -40)); total = Ui.Strip(transform, "pink", "BOUNTY 0", Ui.Anton, 22, Ui.Ink, new(1, 1), new(-130, -92), -1.2f);
            big = Ui.Box(transform, "Stamp", new(.5f, 1), new(0, -150), new(10, 10)); stamp = Ui.Pic(big, "pink", mid, Vector2.zero, new(520, 130), null, 14, -1); fine = Ui.Say(big, "BUSTED", Ui.Marker, 72, Ui.Ink, mid, new(0, 2), TextAnchor.MiddleCenter, -1); big.gameObject.SetActive(false); panel.gameObject.SetActive(false);
        }
        /// The bar on the roof, white doors and the word on them. Works on a patrol car in traffic and on the ones that give chase.
        public static Bar Dress(Transform shell, float roof, float width, int layer)
        {
            var s = new Sheet(); Material black = Art.Plain("bar base", new Color(.03f, .03f, .035f), .5f); var b = new Bar { red = new Material(Art.Plain("bar red", new Color(.5f, .02f, .02f), .8f, 0, .1f)), blue = new Material(Art.Plain("bar blue", new Color(.02f, .06f, .5f), .8f, 0, .1f)) }; s.Box(black, new(-.56f, roof - .03f, -.42f), new(.56f, roof + .035f, -.16f)); s.Box(b.red, new(-.55f, roof + .035f, -.40f), new(-.10f, roof + .125f, -.18f)); s.Box(b.blue, new(.10f, roof + .035f, -.40f), new(.55f, roof + .125f, -.18f)); s.Box(black, new(-.10f, roof + .035f, -.38f), new(.10f, roof + .11f, -.20f)); s.Build("light bar", shell, false).layer = layer;
            foreach (var side in new[] { -1, 1 }) { var c = new GameObject("door", typeof(RectTransform)) { layer = layer }; c.transform.SetParent(shell, false); c.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace; var r = (RectTransform)c.transform; r.sizeDelta = new(1100, 260); r.localScale = Vector3.one * .00115f; r.localPosition = new(side * (width / 2 + .004f), .74f, -.05f); r.localRotation = Quaternion.Euler(0, -90 * side, 0) * Quaternion.Euler(7, 0, 0); var t = Ui.Say(r, "POLICE", Ui.Anton, 210, new Color(.03f, .04f, .09f), new(.5f, .5f), Vector2.zero); t.gameObject.layer = layer; } return b;
        }

        // ------------------------------------------------------------------ the rules
        static float Limit(Vector3 p, out bool two) { two = false; if (Island.Out(p.x, p.z) < 15) return 90; var r = Island.Roads[Island.Owner(Island.Nearest(p))]; two = r.kind == 4; return r.kind switch { 4 => 170, 3 => 110, 2 => 120, 1 => 100, _ => 0 }; }
        /// Something was broken: a rule, a lamp post, somebody's door. It only counts if one of them saw it.
        public static void Offence(string what, int worth, float again = 7) { if (I && !Spots.ClosedEvent) I.Tell(what, worth, again); }
        void Tell(string what, int worth, float again, string kind = null)
        {
            if (Time.time < freeAt || Title.Open || Story.On || told.TryGetValue(kind ?? what, out var t) && Time.time - t < again) return; var p = Game.I.player; if (!p) return; told[kind ?? what] = Time.time; if (on) { bounty += worth * (1 + level * .25f); heat += worth / 5200f; if (Time.time > saidAt) { saidAt = Time.time + 2.2f; Game.I.hud.Say($"{what}  +{Mathf.RoundToInt(worth * (1 + level * .25f)):N0}"); } if (hiding && Witness(p, 60) != null) Found(); return; }
            var by = Witness(p, 80); if (by == null) return; Begin(by, what, worth);
        }
        static bool Clear(Vector3 a, Vector3 b) { const int mask = ~(1 << 2 | 1 << 8 | 1 << 9 | 1 << 6 | 1 << 10 | 1 << 5); return !Physics.Linecast(a + Vector3.up * 1.3f, b + Vector3.up * 1.3f, mask) || !Physics.Linecast(a + Vector3.up * 4.5f, b + Vector3.up * 2.5f, mask); }
        TrafficCar Witness(Vehicle p, float reach) { TrafficCar best = null; var near = reach * reach; if (Traffic.I) foreach (var c in Traffic.I.cars) if (c.police && c.gameObject.activeSelf && !c.loose) { var d = (c.transform.position - p.transform.position).sqrMagnitude; if (d < near && Clear(c.transform.position, p.transform.position)) { near = d; best = c; } } return best; }
        void Watch(Vehicle p)
        {
            if (Time.time < checkAt) return; var dt = .1f; checkAt = Time.time + dt; var at = p.transform.position; var v = Mathf.Abs(p.speed) * 3.6f; var limit = Limit(at, out var two); if (limit > 0 && v > limit * 1.2f + 10) Tell($"{Mathf.RoundToInt(Options.Speed(Mathf.Abs(p.speed)))} in a {Mathf.RoundToInt(limit / 3.6f * Options.Speed(1))} zone", Mathf.RoundToInt(200 + (v - limit) * 4), 12, "speeding");
            var town = Island.Out(at.x, at.z) < 4; var c = City.I; Game.I.Nearest(at, out var i, out var j); var dx = Mathf.Abs(at.x - c.rx[i]); var dz = Mathf.Abs(at.z - c.rz[j]); var f = p.transform.forward; var north = Mathf.Abs(f.z) > Mathf.Abs(f.x);
            if (town && dx < c.WidthX(i) / 2 + 1 && dz < c.WidthZ(j) / 2 + 1) { if (box != (i, j)) { box = (i, j); if (Traffic.Light(i, j, north) == 2 && Traffic.Light(i, j, north, 1.3f) == 2 && v > 18 && p.speed > 0) Tell("Jumped a red light", 350, 5); } } else box = (-1, -1);
            var wrong = false; if (v > 45) { if (town && box.i < 0) { var right = north ? (at.x - c.rx[i]) * Mathf.Sign(f.z) : -(at.z - c.rz[j]) * Mathf.Sign(f.x); wrong = Mathf.Max(Mathf.Abs(f.x), Mathf.Abs(f.z)) > .9f && right < -1.4f && right > -9 && (north ? dx : dz) < 10; } else if (!town && Island.Out(at.x, at.z) > 15) { var n = Island.Nearest(at); var way = Island.Along(n); var r = Island.Roads[Island.Owner(n)]; var side = Vector3.Dot(at - Island.P[n], new Vector3(way.z, 0, -way.x)) * Mathf.Sign(Vector3.Dot(way, f)); wrong = r.kind is 1 or 2 or 3 or 4 && Mathf.Abs(Vector3.Dot(way, f)) > .85f && side < -1.6f && side > -r.width / 2; } } wrongFor = wrong ? wrongFor + dt : 0; if (wrongFor > 1.6f) { wrongFor = 0; Tell("Wrong side of the road", 300, 10); }
        }
        /// The player's car touched something with somebody in it.
        public static void Bump(Collision c, float hard) { if (!I || hard < 3 || Spots.ClosedEvent) return; var t = c.collider.GetComponentInParent<TrafficCar>(); if (t) { Offence(t.police ? "Rammed a patrol car" : t.bike ? "Knocked a rider off" : "Hit and run", t.police ? 1200 : 600, 4); if (t.police && I.on && !t.gameObject.activeSelf && I.cops.Count > 0) I.Ram(I.cops[^1], hard); return; } var v = c.collider.GetComponentInParent<Vehicle>(); if (v && v.npc) foreach (var q in I.cops) if (q.car == v && hard > 5) { I.Ram(q, hard); Offence("Rammed the police", Mathf.RoundToInt(hard * 40), 2.5f); } }
#if UNITY_EDITOR
        /// For trying a takedown: one of theirs just ahead on the long street, at night or by day, and you coming up fast behind it.
        public static void Dummy() { var p = Game.I.player; var turn = Quaternion.Euler(0, -90, 0); p.Place(new Vector3(146, 14.6f, -798), turn, 36); if (!I.on) { I.on = true; I.hiding = false; I.heat = 1; I.level = 1; I.bounty = 0; I.since = Time.time; I.blockAt = I.sendAt = Time.time + 60; I.last = p.transform.position; } I.Send(new Vector3(146 - 46, 14.7f, -798), Quaternion.Euler(0, 20, 0), 0, true); }
#endif
        /// How much more each of theirs can take than a plain patrol car. That one needs three or four proper rams.
        static float Tough(Cop c) => c.car.spec.id switch { "car_bastion" => 1.8f, "car_tempest" => 1.3f, _ => 1 }; int downs; float downAt = -99;
        /// Your car against one of theirs: it is shoved aside, and it counts.
        void Ram(Cop c, float hard)
        {
            if (c.wrecked || !c.car) return; var p = Game.I.player; var push = c.car.rb.worldCenterOfMass - p.rb.worldCenterOfMass; push.y = 0; push.Normalize(); var heavy = Mathf.Clamp(p.spec.mass / c.car.spec.mass, .35f, 1.5f); c.car.rb.linearVelocity += push * (hard * .2f * heavy); c.car.rb.angularVelocity += Vector3.up * (Mathf.Sign(Vector3.Dot(Vector3.Cross(p.transform.forward, push), Vector3.up)) * Mathf.Min(1.8f, hard * .08f) * heavy);
            if (Time.time < c.again) return; c.again = Time.time + .55f; c.rammed = Time.time; Hurt(c, Mathf.Lerp(.14f, .33f, Mathf.InverseLerp(4, 17, hard)) * (p.nitroOn ? 1.15f : 1) * Mathf.Lerp(.7f, 1, heavy), p.transform.position, hard, null);
        }
        /// "with" is what finished it, when it was not you directly: a wall you pushed it into, a post you dropped in front of it.
        void Hurt(Cop c, float much, Vector3 from, float hard, string with)
        {
            if (c.wrecked || !c.car) return; c.hits += much / Tough(c); if (c.hits >= 1) { Takedown(c, from, Mathf.Max(hard, 12)); if (with != null) { Stunts.Broke(with + " TAKEDOWN", 200); Game.I.hud.Say($"{with} took it out"); } return; } if (Time.time > saidAt) { saidAt = Time.time + 1.2f; Game.I.hud.Say($"{(with != null ? with + "!  " : "")}Patrol car {Mathf.RoundToInt(c.hits * 100)}% wrecked"); }
        }
        struct Trap { public Vector3 at; public float till, much; public string what; } readonly List<Trap> traps = new();
        /// Something heavy just came down: for a moment, any of theirs that drives into it pays for it.
        public static void Breaker(Vector3 at, float much, string what) { if (I && I.on) I.traps.Add(new Trap { at = at, till = Time.time + 3.2f, much = much, what = what }); }
        void Snares() { for (var i = traps.Count - 1; i >= 0; i--) { var t = traps[i]; if (Time.time > t.till) { traps.RemoveAt(i); continue; } foreach (var c in cops) if (c.car && !c.wrecked && (c.car.transform.position - t.at).sqrMagnitude < 5.5f * 5.5f) { traps.RemoveAt(i); c.car.rb.linearVelocity *= .45f; c.car.rb.angularVelocity += Vector3.up * Random.Range(-1.6f, 1.6f); Sound.Hit(c.car.transform.position, 16); Fx.Sparks(c.car.transform.position + Vector3.up * .5f, Vector3.up, 24); Hurt(c, t.much, t.at, 14, t.what); break; } } }
        void Takedown(Cop c, Vector3 from, float hard)
        {
            if (c.wrecked) return; c.wrecked = true; c.backing = Time.time + 9; c.car.Wreck(from, hard); downs = Time.time - downAt < 9 ? downs + 1 : 1; downAt = Time.time; var worth = (c.car.spec.id == "car_bastion" ? 2200 : c.car.spec.id == "car_tempest" ? 1800 : 1200) * level * downs; bounty += worth; heat += .16f; Stunts.Earn(40 * level * downs); Stamp(downs > 1 ? $"TAKEDOWN x{downs}" : "TAKEDOWN", Ui.Acid); Game.I.hud.Say($"Police {(c.car.spec.id == "car_bastion" ? "heavy" : "car")} down  +{worth:N0}"); saidAt = Time.time + 2.5f; Game.I.Freeze(.45f); Game.I.Shake(1.1f); Sound.Hit(c.car.transform.position, 24);
        }

        // ------------------------------------------------------------------ the chase
        void Begin(TrafficCar by, string what, int worth)
        {
            on = true; hiding = false; heat = 1 + Mathf.Min(1.5f, Bounty / 120000f); level = 1; bounty = worth; shown = 0; since = Time.time; lostFor = bust = 0; blockAt = Time.time + 24; sendAt = Time.time + 5; last = Game.I.player.transform.position; var t = by.transform; Send(t.position + Vector3.up * .15f, t.rotation, by.speed); by.gameObject.SetActive(false); Game.I.hud.Say(what); Sound.Play("radio", .8f); saidAt = Time.time + 2.5f;
        }
        Cop Send(Vector3 at, Quaternion turn, float speed, bool block = false)
        {
            var id = level >= 4 && cops.Count % 3 == 1 ? "car_tempest" : level >= 3 && cops.Count % 2 == 1 ? "car_bastion" : "car_regent"; var s = Spec.All[id].Copy(); s.up = new[] { Mathf.Min(4, level), Mathf.Min(4, 1 + level), Mathf.Min(4, 1 + level), 2, 3 }; s.speed = Mathf.Max(s.speed, 5); s.name = "police"; var v = Vehicle.Create(s, at, turn, new Color(.035f, .045f, .085f), 4, new Color(.86f, .87f, .88f), null, true); if (speed > 0) v.Place(at, turn, speed); var c = new Cop { car = v, block = block, side = (cops.Count % 3 - 1) * 1.7f, bar = Dress(v.visual, s.roof, s.width, 9) };
            var l = new GameObject("flasher").AddComponent<Light>(); l.transform.SetParent(v.transform, false); l.transform.localPosition = new(0, s.roof + .5f, -.3f); l.type = LightType.Point; l.range = 15; l.intensity = 26; l.shadows = LightShadows.None; c.bar.lamp = l; var a = v.gameObject.AddComponent<AudioSource>(); a.clip = Sound.Clip("siren"); a.loop = true; a.spatialBlend = 1; a.minDistance = 9; a.maxDistance = 330; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = .8f; a.priority = 40; a.volume = 0; a.time = Random.value * 5; a.Play(); c.siren = a; v.Hit += (q, hard) => { if (hard > 4) { var mine = q.collider.GetComponentInParent<Vehicle>() == Game.I.player; if (!mine && hard > 6) { var yours = Time.time - c.rammed < 3.5f; if (yours || !on) Hurt(c, Mathf.Clamp01(hard / 20) * (yours ? .5f : .12f), q.GetContact(0).point, hard, yours ? q.collider.GetComponentInParent<TrafficCar>() ? "TRAFFIC" : q.collider.GetComponentInParent<Vehicle>() ? "PILE-UP" : "WALL" : null); } Sound.Hit(q.GetContact(0).point, hard); var tc = q.collider.GetComponentInParent<TrafficCar>(); if (tc) tc.Loosen(); } }; cops.Add(c); return c;
        }
        /// For trying things out: somebody saw that.
        public static void Test() { Vector3 at = default, way = default; if (I && !I.on && (I.Road(Game.I.player, 60, false, out at, out way) || I.Road(Game.I.player, 60, true, out at, out way))) { I.on = true; I.hiding = false; I.heat = 1; I.level = 1; I.bounty = 500; I.lostFor = I.bust = 0; I.blockAt = Time.time + 24; I.sendAt = Time.time + 4; I.Send(at + new Vector3(-way.z, 0, way.x) * 2.2f, Quaternion.LookRotation(-way), 14); } else if (I && I.on) I.heat += 1; }
        /// An event that begins with the law already behind you.
        public static void Start(int heat)
        {
            if (!I) return; if (I.on) { I.heat = Mathf.Max(I.heat, heat); return; } var p = Game.I.player; I.on = true; I.hiding = false; I.heat = heat; I.level = Mathf.Clamp(heat, 1, 5); I.bounty = 400 * heat; I.shown = 0; I.since = Time.time; I.lostFor = I.bust = 0; I.blockAt = Time.time + 20; I.sendAt = Time.time + 2.5f; I.last = p.transform.position; I.freeAt = 0; Sound.Play("radio", .8f); Game.I.hud.Say("Here they come");
            if (I.Road(p, 130, false, out var at, out var way) || I.Road(p, 110, true, out at, out way)) { var f = Vector3.Dot(p.transform.position - at, way) > 0 ? way : -way; I.Send(at + new Vector3(f.z, 0, -f.x) * 2.2f + Vector3.up * .2f, Quaternion.LookRotation(f), 20); }
        }
        void Found() { hiding = false; lostFor = 0; Game.I.hud.Say("They've seen you"); Sound.Play("radio", .7f); }
        /// Somewhere on the road, out of sight: ahead of the player to cut them off, or behind.
        bool Road(Vehicle p, float far, bool ahead, out Vector3 at, out Vector3 way)
        {
            var here = p.transform.position; var f = p.rb.linearVelocity.magnitude > 5 ? p.rb.linearVelocity.normalized : p.transform.forward; if (!ahead) f = -f; at = way = default; if (Island.Out(here.x, here.z) < 15)
            {
                var c = City.I; Game.I.Nearest(here, out var i, out var j); var north = Mathf.Abs(f.z) > Mathf.Abs(f.x); at = north ? new(c.rx[i], 0, here.z + Mathf.Sign(f.z) * far) : new(here.x + Mathf.Sign(f.x) * far, 0, c.rz[j]); if (!c.Bounds.Contains(new Vector2(at.x, at.z))) return false; way = north ? new(0, 0, Mathf.Sign(f.z)) : new(Mathf.Sign(f.x), 0, 0); at = City.On(at.x, at.z, .3f); return true;
            }
            var n = Island.Nearest(here); var r = Island.Roads[Island.Owner(n)]; if (r.kind == 0) return false; var d = Vector3.Dot(Island.Along(n), f) > 0 ? 1 : -1; n += d * Mathf.RoundToInt(far / Mathf.Max(1, r.step)); if (n < r.start + 2 || n > r.start + r.count - 3) return false; at = Island.P[n] + Vector3.up * .4f; way = Island.Along(n) * d; way.y = 0; way.Normalize(); return true;
        }
        bool Shown(Vector3 at) { var v = Game.I.cam.WorldToViewportPoint(at + Vector3.up); return v.z > 0 && v.x > -.05f && v.x < 1.05f && v.y > 0 && v.y < 1 && Clear(Game.I.cam.transform.position, at); }
        void Drop(Cop c) { if (c.car) Destroy(c.car.gameObject); cops.Remove(c); }
        /// A loaded or new game starts with nobody after you.
        public static void Forget() { if (I && I.on) I.Over(); }
        void Over() { for (var i = cops.Count - 1; i >= 0; i--) Drop(cops[i]); on = hiding = false; level = 0; freeAt = Time.time + 9; panel.gameObject.SetActive(false); }
        void Stamp(string words, Color paper) { fine.text = words; stamp.color = paper; stampAt = Time.unscaledTime; Sound.Play("stamp", 1, .7f); }

        void Update()
        {
            var g = Game.I; if (!g || !g.player) return; var p = g.player; var hide = Menu.Open || Title.Open || Intro.Playing || Story.On; panel.gameObject.SetActive(on && !hide); total.transform.parent.gameObject.SetActive(!hide && Bounty > 0); if (!hide) Ui.Refit(total, $"BOUNTY {Bounty:N0}"); var since_ = Time.unscaledTime - stampAt; big.gameObject.SetActive(since_ < 1.25f && !hide); big.localScale = Vector3.one * (1 + .4f * Mathf.Exp(-since_ * 10));
            var close = 0f; if (on) foreach (var c in cops) if (c.car && !c.wrecked) close = Mathf.Max(close, Mathf.InverseLerp(70, 12, Vector3.Distance(c.car.transform.position, p.transform.position))); var beat = Time.time % .6f < .3f; edgeL.color = new Color(1, .05f, .08f, hide ? 0 : close * (beat ? .30f : .05f)); edgeR.color = new Color(.05f, .2f, 1, hide ? 0 : close * (beat ? .05f : .34f)); if (hide) { foreach (var c in cops) if (c.siren) c.siren.volume = 0; return; }
            Watch(p); if (!on) return; var dt = Time.deltaTime; var me = p.transform.position;
            if (!hiding) { heat += dt / 62; bounty += dt * 38 * level; } var was = level; level = Mathf.Clamp(Mathf.FloorToInt(heat), 1, 5); if (level > was && was > 0) { g.hud.Say($"Heat {level}"); Sound.Play("radio", .8f); }
            // Who can see the car, and who is close enough to stop it.
            var seen = false; var near = 999f; var alive = 0; foreach (var c in cops) { if (!c.wrecked && !c.block) alive++; if (!c.car || c.wrecked) continue; var d = Vector3.Distance(c.car.transform.position, me); near = Mathf.Min(near, d); if (Time.time > c.sees) { c.sees = Time.time + .25f; c.fast = d < 24 || d < 120 && Clear(c.car.transform.position, me); } if (c.fast) seen = true; } if (seen) { last = me; if (hiding) Found(); lostFor = 0; } else lostFor += dt;
            if (!hiding && lostFor > 3.2f) { hiding = true; coolAll = coolLeft = 9 + level * 4; g.hud.Say("You lost them. Lie low"); }
            if (hiding) { coolLeft -= dt * (p.rb.linearVelocity.magnitude < 4 ? 1.5f : 1); if (coolLeft <= 0) { var won = Mathf.RoundToInt(bounty / 10) * 10; PlayerPrefs.SetInt("nlr.bounty", Bounty + won); Stunts.Earn(Mathf.RoundToInt(won / 80f) * 10); PlayerPrefs.Save(); Stamp("EVADED", Ui.Mint); g.hud.Say($"Bounty +{won:N0}   REP +{Mathf.RoundToInt(won / 80f) * 10:N0}"); Over(); Career.Banked(won); Spots.Evaded(); SaveSystem.AutoSave("PURSUIT EVADED"); return; } }
            bust = Mathf.Clamp01(bust + dt * (near < 9.5f && p.rb.linearVelocity.magnitude < 3 ? .34f : -.5f)); if (bust >= 1) { Busted(p); return; }
            if (Time.time > sendAt && alive < Many[level] && !hiding) { sendAt = Time.time + 5.5f; if (Road(p, Random.Range(110f, 170f), Random.value < .4f, out var at, out var way) && !Shown(at)) { var fw = Vector3.Dot(way, p.transform.forward) > 0 && Random.value < .5f ? way : -way; if (Vector3.Dot(me - at, fw) < 0) fw = -fw; Send(at + new Vector3(fw.z, 0, -fw.x) * 2.4f, Quaternion.LookRotation(fw), 18); } }
            if (level >= 3 && Time.time > blockAt && !hiding && p.speed > 14) { blockAt = Time.time + 30 - level * 2; if (Road(p, 175, true, out var at, out var way) && !Shown(at)) { var r = new Vector3(way.z, 0, -way.x); var gap = Random.Range(-1, 2); for (var k = -1; k <= 1; k++) if (k != gap || level < 4) if (k != 0 || level > 3) Send(at + r * (k * 5.1f), Quaternion.LookRotation(r * (k <= 0 ? 1 : -1) + way * .25f), 0, true); g.hud.Say("Roadblock ahead"); Sound.Play("radio", .8f); } }
            Snares(); for (var i = 0; i < cops.Count;) { var c = cops[i]; Run(c, p, me, dt); if (i < cops.Count && ReferenceEquals(cops[i], c)) i++; }
            shown = Mathf.Lerp(shown, bounty, dt * 5); badge.text = level.ToString(); money.text = $"{Mathf.RoundToInt(shown / 10) * 10:N0}"; units.text = $"{alive} {(alive == 1 ? "UNIT" : "UNITS")}"; busted.fillAmount = bust * .5f; var away = hiding ? 1 - coolLeft / coolAll : Mathf.Clamp01(lostFor / 3.2f) * .3f; evade.fillAmount = away * .5f; needle.rectTransform.anchoredPosition = new(-40 + 210 * (bust > .01f ? -1 + bust : 1 - away) * (bust > .01f || away > 0 ? 1 : 0), -4); word.text = bust > .15f ? "MOVE!" : hiding ? "LIE LOW" : near < 60 ? "IN PURSUIT" : "LOSE THEM"; word.color = bust > .15f ? Time.time % .3f < .15f ? Color.white : new Color(1, .2f, .2f) : hiding ? Ui.Mint : Ui.Acid;
        }
        void Busted(Vehicle p) { var pay = Mathf.Min(Stunts.Rep, 150 + Mathf.RoundToInt(bounty / 200) * 10); Stunts.Spend(pay); Stamp("BUSTED", new Color(1, .22f, .22f)); Game.I.hud.Say(pay > 0 ? $"Fined {pay:N0} REP" : "Let off with a warning"); Spots.Drop(); Over(); p.rb.linearVelocity = Vector3.zero; Game.I.Hold(2.6f); }

        // ------------------------------------------------------------------ driving after you
        void Run(Cop c, Vehicle p, Vector3 me, float dt)
        {
            var v = c.car; if (!v) { cops.Remove(c); return; } var t = v.transform; var at = t.position; var to = me - at; to.y = 0; var far = to.magnitude; c.bar.Flash(Time.time + c.side, !c.wrecked); var quick = far < 45; if (c.siren.clip != Sound.Clip(quick ? "siren_fast" : "siren") && Random.value < .02f) { c.siren.clip = Sound.Clip(quick ? "siren_fast" : "siren"); c.siren.Play(); } c.siren.volume = Mathf.MoveTowards(c.siren.volume, c.wrecked || c.block && far > 90 ? 0 : (hiding ? .25f : .5f) * Sound.Master, dt);
            c.down = t.up.y < .5f ? c.down + dt : 0; if (!c.wrecked && c.down > 1.2f) Takedown(c, at - t.right, 8); if (c.wrecked) { if (Time.time > c.backing && far > 60 && !Shown(at)) Drop(c); return; }
            if (far > 330 || far > 210 && !Shown(at)) { if (c.block || hiding) { Drop(c); return; } if (Road(p, Random.Range(100f, 140f), Random.value < .3f, out var q, out var w) && !Shown(q)) { if (Vector3.Dot(me - q, w) < 0) w = -w; v.Place(q + new Vector3(w.z, 0, -w.x) * 2.2f, Quaternion.LookRotation(w), Mathf.Clamp(p.speed, 15, 45)); c.way.Clear(); } return; }
            if (c.block) { v.hold = true; if (far < 22 && Vector3.Dot(to, p.rb.linearVelocity) > 0 || p.rb.linearVelocity.magnitude < 4 && far < 40) { c.block = false; v.hold = false; } return; } v.hold = false;
            // In sight: go for where it will be. Out of sight: along the roads to where it was last seen.
            var goal = hiding ? last : me; var speed = v.speed; Vector3 aim; float pace; if (c.fast && !hiding) { var lead = Mathf.Clamp(far / 40, 0, 1.1f); aim = me + p.rb.linearVelocity * lead + p.transform.right * (far < 30 ? c.side * (level >= 2 ? 1 : 1.6f) : c.side) + (far < 14 && level >= 2 ? p.transform.forward * (c.side == 0 ? 0 : 1.5f) : Vector3.zero); pace = p.rb.linearVelocity.magnitude < 4 && far < 13 ? Mathf.Max(0, far - 6.5f) * .6f : p.rb.linearVelocity.magnitude + Mathf.Clamp(far * .35f, 3, 24); }
            else
            {
                if (Time.time > c.planAt || c.way.Count < 2) { c.planAt = Time.time + 1.1f + Random.value * .4f; Island.I.Way(at, t.forward, goal, c.way, c.turns); c.at = 0; } if (c.way.Count < 2) { aim = goal; pace = 15; } else { var best = 1e9f; for (var i = c.at; i < Mathf.Min(c.way.Count - 1, c.at + 14); i++) { var d = (World.Beside(at, c.way[i], c.way[i + 1]) - at); d.y = 0; if (d.sqrMagnitude < best) { best = d.sqrMagnitude; c.at = i; } } Vector3 Ahead(float d) { var q = World.Beside(at, c.way[c.at], c.way[c.at + 1]); for (var i = c.at + 1; i < c.way.Count; i++) { var l = Vector3.Distance(q, c.way[i]); if (l >= d) return Vector3.Lerp(q, c.way[i], d / l); d -= l; q = c.way[i]; } return c.way[^1]; } aim = Ahead(7 + speed * .5f); var on_ = Ahead(16 + speed * 1.35f) - aim; var bend = Vector3.Angle(aim - at, on_); pace = hiding ? Mathf.Lerp(24, 8, bend / 70) : Mathf.Lerp(52, 10, bend / 65); if (hiding && (goal - at).magnitude < 25) pace = 4; }
            }
            foreach (var o in cops) if (o != c && o.car) { var d = at - o.car.transform.position; d.y = 0; if (d.sqrMagnitude < 30 && d.sqrMagnitude > .1f) aim += d.normalized * (5.5f - d.magnitude); } if (Traffic.I) foreach (var o in Traffic.I.cars) if (o.gameObject.activeSelf && far > 12) { var l = t.InverseTransformPoint(o.transform.position); if (l.z > 0 && l.z < 8 + speed * .8f && Mathf.Abs(l.x) < 2.3f) { aim += t.right * (l.x > 0 ? -1 : 1) * 3.4f; if (l.z < 6 + speed * .3f && Mathf.Abs(l.x) < 1.6f) pace = Mathf.Min(pace, Mathf.Max(8, o.speed + 4)); } }
            var a = t.InverseTransformPoint(aim); var reach = Mathf.Max(3, new Vector2(a.x, a.z).magnitude); var bear = Mathf.Atan2(a.x, a.z); var most = v.spec.Steer * Mathf.Max(.14f, 1 / (1 + Mathf.Pow(Mathf.Abs(speed) / 34, 1.5f))); var s = Mathf.Abs(bear) > 1.3f ? Mathf.Sign(bear) : Mathf.Clamp(Mathf.Atan(2 * Mathf.Sin(bear) / reach * v.spec.TurnBase) / most, -1, 1); if (Mathf.Abs(bear) > .45f) pace = Mathf.Min(pace, Mathf.Lerp(20, 8, Mathf.Abs(bear) - .45f));
            if (Time.time < c.backing) { v.throttle = 0; v.brake = 1; v.steerInput = -s; v.boost = v.handbrake = false; return; } if (Mathf.Abs(speed) > 1.5f || pace < 2 || far < 9 && p.rb.linearVelocity.magnitude < 3) c.stuck = 0; else if ((c.stuck += dt) > 1.3f) { c.stuck = 0; c.backing = Time.time + 1.3f; }
            v.steerInput = s; v.handbrake = Mathf.Abs(bear) > 1.1f && speed > 13; v.throttle = speed < pace ? 1 : 0; v.brake = speed > pace + 3 && speed > 2 ? Mathf.Clamp01((speed - pace) * .16f) : 0; v.boost = far > 55 && Mathf.Abs(bear) < .2f && speed < pace - 4; if (v.boost) v.nitro = Mathf.Max(v.nitro, .5f);
        }
    }
}
