using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace PMW
{
    /// The people of the city. Walkers keep to the pavements round you; others stand on balconies and roofs, at the docks and on the line for a race.
    /// Nobody gets hurt: whoever a car comes at is out of its way before it arrives.
    public class Crowd : MonoBehaviour
    {
        public enum Doing { Walk, Stand, Phone, Lean, Sit, Cheer }
        sealed class Kind { public Mesh near, far; public Vector4 hip, knee, shoulder, elbow; public float tall; }
        sealed class Fellow { public int who; public Vector3 at; public float yaw, speed, phase, run, lane, s; public Doing doing; public Vector4 dress; public Rect block; public float phase0 = Random.value * 6.28f, turn; public int way; public bool fixed_; public Vector3 home; public float homeYaw; }
        sealed class Lot { public readonly Matrix4x4[] at = new Matrix4x4[Most]; public readonly Vector4[] pose = new Vector4[Most], dress = new Vector4[Most]; public int n; public MaterialPropertyBlock block; }
        const int Most = 120, Walkers = 46; const float Reach_ = 92; static Crowd I; static readonly List<(Vector3 at, float yaw, Doing doing, int who)> posts = new(); static readonly string[] names = { "tee", "hood", "kurta", "anarkali", "denim", "worker" };
        readonly List<Kind> kinds = new(); readonly List<Fellow> walkers = new(), guests = new(); readonly Dictionary<(int, int), List<Fellow>> still = new(); readonly Lot[] near = new Lot[6], far = new Lot[6]; Material mat; int seen; readonly Plane[] view = new Plane[6]; public static int Shown { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; posts.Clear(); Silent = false; Ahead = Vector3.zero; Shown = 0; }
        /// Somebody who stays where they are put. Yaw in degrees; who picks one of the six, or -1 for anyone.
        public static void Put(Vector3 at, float yaw, Doing doing, int who = -1) { if (Silent) return; if (Ahead != Vector3.zero) { at = From + new Vector3(Ahead.z, 0, -Ahead.x) * at.x + Ahead * at.z + Vector3.up * at.y; yaw += Mathf.Atan2(Ahead.x, Ahead.z) * Mathf.Rad2Deg; } posts.Add((at, yaw, doing, who)); }
        /// Set while a building is drawn square and then turned to its street, so its people turn with it.
        public static Vector3 From, Ahead; public static bool Silent, Hidden;
        public static Vector3 Near(Vector3 p, bool high, out float yaw) { var best = 1e9f; Vector3 at = p; yaw = 0; if (!I) return at; if (!high) foreach (var l in I.still.Values) foreach (var f in l) { if (f.at.y > p.y + 4) continue; var d = (f.at - p).sqrMagnitude; if (d < best) { best = d; at = f.at; yaw = f.yaw; } } else foreach (var q in posts) { if (q.at.y < p.y + 9) continue; var d = (q.at - p).sqrMagnitude; if (d < best) { best = d; at = q.at; yaw = q.yaw; } } return at; }
        public static void Begin() => new GameObject("Crowd").AddComponent<Crowd>();
        /// People along both sides of the line while a race gets ready and runs.
        public static void Line(IList<(Vector3 at, float yaw)> where) { if (!I) return; I.guests.Clear(); foreach (var (at, yaw) in where) { var f = I.Make(); f.at = f.home = at; f.yaw = f.homeYaw = yaw; f.doing = Random.value < .8f ? Doing.Cheer : Doing.Phone; f.fixed_ = true; I.guests.Add(f); } }
        public static void Home() { if (I) I.guests.Clear(); }

        static readonly Color[] dyes = { // skin, hair, shoes, then clothes
            new(.52f, .32f, .21f), new(.40f, .23f, .14f), new(.62f, .41f, .29f), new(.28f, .155f, .09f), new(.70f, .49f, .37f), new(.46f, .28f, .18f), new(.016f, .013f, .012f), new(.05f, .03f, .02f), new(.22f, .21f, .20f), new(.75f, .75f, .73f), new(.03f, .03f, .035f), new(.16f, .08f, .04f), new(.45f, .05f, .05f), new(.30f, .28f, .25f),
            new(.55f, .045f, .04f), new(.045f, .10f, .26f), new(.72f, .70f, .64f), new(.60f, .30f, .03f), new(.03f, .16f, .13f), new(.45f, .04f, .22f), new(.62f, .48f, .10f), new(.025f, .028f, .035f), new(.18f, .20f, .22f), new(.10f, .24f, .42f), new(.35f, .13f, .05f), new(.15f, .05f, .24f), new(.50f, .46f, .38f), new(.07f, .09f, .04f), new(.68f, .22f, .16f), new(.14f, .36f, .38f),
            new(.035f, .055f, .11f), new(.06f, .09f, .16f), new(.02f, .02f, .024f), new(.16f, .14f, .11f), new(.09f, .085f, .08f), new(.25f, .22f, .17f) };
        Fellow Make(int who = -1) { var f = new Fellow { who = who >= 0 ? who : Random.Range(0, 5), phase = Random.value * 6.28f, speed = Random.Range(1.05f, 1.6f), lane = Random.Range(2.2f, 4.4f), way = Random.value < .5f ? 1 : -1 }; f.dress = f.who == 5 ? new Vector4(Random.Range(0, 6), new[] { 17, 20, 22, 28, 23 }[Random.Range(0, 5)], 30 + Random.Range(0, 4), 1) : f.who == 2 ? new Vector4(Random.Range(0, 6), Random.value < .6f ? 16 : 26, 16, 2 + 3 * Random.Range(0, 3)) : new Vector4(Random.Range(0, 6), Random.Range(14, 30), Random.Range(30, 36), Random.Range(0, 30)); if (f.who != 2 && (int)f.dress.w % 3 == 2) f.dress.w += 1; return f; }
        void Awake()
        {
            I = this; mat = new Material(Resources.Load<Shader>("Shaders/PMWCrowd")) { enableInstancing = true }; var v = new Vector4[40]; for (var i = 0; i < 40; i++) v[i] = dyes[i % dyes.Length]; mat.SetVectorArray("_Dyes", v);
            for (var k = 0; k < names.Length; k++) { var a = Art.Load("crowd_" + names[k]); var b = Art.Load("crowd_" + names[k] + "_far"); Vector4 P(string n) { var q = a.places[n]; return new(-q.x, q.y, q.z, 0); } foreach (var m in new[] { a.parts[0].mesh, b.parts[0].mesh }) m.bounds = new Bounds(Vector3.up, Vector3.one * 3); kinds.Add(new Kind { near = a.parts[0].mesh, far = b.parts[0].mesh, hip = P("hip"), knee = P("knee"), shoulder = P("shoulder"), elbow = P("elbow"), tall = a.places["top"].y }); near[k] = new Lot(); far[k] = new Lot(); foreach (var l in new[] { near[k], far[k] }) { l.block = new MaterialPropertyBlock(); l.block.SetVector("_Hip", kinds[k].hip); l.block.SetVector("_Knee", kinds[k].knee); l.block.SetVector("_Shoulder", kinds[k].shoulder); l.block.SetVector("_Elbow", kinds[k].elbow); } }
        }
        void Take() { for (; seen < posts.Count; seen++) { var p = posts[seen]; var f = Make(p.who); f.at = f.home = p.at; f.yaw = f.homeYaw = p.yaw; f.doing = p.doing; f.fixed_ = true; if (f.doing == Doing.Walk) { f.lane = 6 + (f.phase * 10 % 9); f.s = Random.Range(-5f, 5f); } var c = (Mathf.FloorToInt(p.at.x / 48), Mathf.FloorToInt(p.at.z / 48)); if (!still.TryGetValue(c, out var l)) still[c] = l = new(); l.Add(f); } }
        void Spot(Fellow f) { var r = f.block; float x0 = r.xMin + f.lane, x1 = r.xMax - f.lane, z0 = r.yMin + f.lane, z1 = r.yMax - f.lane, w = x1 - x0, d = z1 - z0, round = 2 * (w + d); f.s = Mathf.Repeat(f.s, round); var s = f.s; float x, z, yaw; if (s < w) { x = x0 + s; z = z0; yaw = 90; } else if ((s -= w) < d) { x = x1; z = z0 + s; yaw = 0; } else if ((s -= d) < w) { x = x1 - s; z = z1; yaw = -90; } else { s -= w; x = x0; z = z1 - s; yaw = 180; } if (f.way < 0) yaw += 180; f.home = new(x, 0, z); f.homeYaw = yaw; }
        void Update()
        {
            var g = Game.I; if (!g || !g.player || !City.I) return; var cam = g.cam.transform.position; var dt = Time.deltaTime; Take(); var car = g.player.transform.position; var v = g.player.rb ? g.player.rb.linearVelocity : Vector3.zero; v.y = 0;
            // Keep the pavements round you peopled: those left behind turn up again ahead.
            if (City.Near(cam, Reach_)) { var tries = 6; while (walkers.Count < Walkers && tries-- > 0) { var f = Make(); if (Place(f, cam, walkers.Count < 20 && Time.timeSinceLevelLoad < 20 ? 6 : 50)) walkers.Add(f); } }
            for (var i = walkers.Count - 1; i >= 0; i--) { var f = walkers[i]; if ((f.at - cam).sqrMagnitude > 105 * 105) { walkers.RemoveAt(i); continue; } Walk(f, dt, car, v); }
            foreach (var l in near) l.n = 0; foreach (var l in far) l.n = 0; if (Hidden) return; GeometryUtility.CalculateFrustumPlanes(g.cam, view); Shown = 0;
            foreach (var f in walkers) Show(f, cam); foreach (var f in guests) { Stay(f, dt, car, v); Show(f, cam); }
            int cx = Mathf.FloorToInt(cam.x / 48), cz = Mathf.FloorToInt(cam.z / 48); for (var i = cx - 2; i <= cx + 2; i++) for (var j = cz - 2; j <= cz + 2; j++) if (still.TryGetValue((i, j), out var l)) foreach (var f in l) { Stay(f, dt, car, v); Show(f, cam); }
            for (var k = 0; k < kinds.Count; k++) { Draw(near[k], kinds[k].near, true); Draw(far[k], kinds[k].far, false); }
        }
        bool Place(Fellow f, Vector3 cam, float least) { var c = City.I.BlockNear(cam + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(least, Reach_)); if (c == null) return false; f.block = c.Value; f.s = Random.value * 600; if (Random.value < .16f) { f.speed = 0; f.doing = Random.value < .5f ? Doing.Phone : Doing.Stand; } Spot(f); var d = (new Vector2(f.home.x - cam.x, f.home.z - cam.z)).magnitude; if (d < least || d > Reach_) return false; f.at = City.On(f.home.x, f.home.z, City.Kerb); f.yaw = f.homeYaw; return true; }
        /// How far someone has to get out of the way, and to which side; nothing when no car is coming at them.
        static bool Danger(Vector3 at, Vector3 car, Vector3 v, out Vector3 away) { away = default; var speed = v.magnitude; if (speed < 3.5f) return false; var to = at - car; if (Mathf.Abs(to.y) > 3) return false; to.y = 0; var ahead = v / speed; var along = Vector3.Dot(to, ahead); if (along < -2 || along > speed * 1.15f + 4) return false; var side = to - ahead * along; if (side.sqrMagnitude > 3.1f * 3.1f) return false; away = side.sqrMagnitude < .01f ? new Vector3(ahead.z, 0, -ahead.x) : side.normalized; return true; }
        void Walk(Fellow f, float dt, Vector3 car, Vector3 v)
        {
            if (Danger(f.at, car, v, out var away)) { f.run = 1; var p = f.at + away * (dt * Mathf.Max(6.5f, v.magnitude * .28f)); f.at = City.On(p.x, p.z, City.Kerb); f.yaw = Mathf.MoveTowardsAngle(f.yaw, Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg, dt * 900); f.phase += dt * 13; return; }
            f.run = Mathf.MoveTowards(f.run, 0, dt * .5f); if (f.speed > 0) f.s += f.way * f.speed * dt * (1 - f.run); Spot(f); var to = f.home - f.at; to.y = 0; var gap = to.magnitude; if (gap > .25f) { var q = f.at + to / gap * Mathf.Min(gap, dt * (f.speed + 1.2f)); f.at = City.On(q.x, q.z, City.Kerb); } else f.at = City.On(f.home.x, f.home.z, City.Kerb);
            f.yaw = Mathf.MoveTowardsAngle(f.yaw, gap > .6f ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : f.homeYaw + (f.speed > 0 ? 0 : 60), dt * 260); f.phase += dt * (f.speed > 0 || gap > .6f ? 2.9f + f.speed * 1.5f : 1.3f);
        }
        void Stay(Fellow f, float dt, Vector3 car, Vector3 v)
        {
            if (f.doing == Doing.Walk && f.run <= 0) { f.phase += dt * (2.9f + f.speed * 1.5f); f.s += f.way * f.speed * dt; if (Mathf.Abs(f.s) > f.lane) { f.s = Mathf.Sign(f.s) * f.lane; f.way = -f.way; } var q = Quaternion.Euler(0, f.homeYaw, 0) * Vector3.forward; var to_ = f.home + q * f.s; f.at = new(to_.x, City.Height(to_.x, to_.z) + .03f, to_.z); f.yaw = Mathf.MoveTowardsAngle(f.yaw, f.homeYaw + (f.way > 0 ? 0 : 180), dt * 300); if (!Danger(f.at, car, v, out _)) return; }
            f.phase += dt * 1.6f; if (Danger(f.at, car, v, out var away)) { f.run = 1; f.at += away * (dt * Mathf.Max(6.5f, v.magnitude * .28f)); f.yaw = Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg; f.phase += dt * 11; return; }
            if (f.run <= 0) return; f.run = Mathf.MoveTowards(f.run, 0, dt * .4f); var to = f.home - f.at; var gap = to.magnitude; if (gap > .1f) { f.at += to / gap * Mathf.Min(gap, dt * 1.6f); f.yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; f.phase += dt * 4; f.run = Mathf.Max(f.run, .01f); } else { f.at = f.home; f.yaw = f.homeYaw; f.run = 0; }
        }
        void Show(Fellow f, Vector3 cam)
        {
            var d = (f.at - cam).sqrMagnitude; if (d > Reach_ * Reach_) return; var mid = f.at + Vector3.up; var close = d < 26 * 26; foreach (var p in view) if (p.GetDistanceToPoint(mid) < (close ? -6 : -1.4f)) return; var l = (close ? near : far)[f.who]; if (l.n >= Most) return;
            var walking = f.doing == Doing.Walk && f.speed > 0 || f.run > 0; l.at[l.n] = Matrix4x4.TRS(f.at, Quaternion.Euler(0, f.yaw, 0), Vector3.one * (.96f + (f.phase * 7 % 1) * 0 + (f.dress.w % 5) * .018f)); l.pose[l.n] = new Vector4(walking ? 0 : (int)(f.doing == Doing.Walk ? Doing.Stand : f.doing), f.phase, walking ? Mathf.Clamp01(f.run * 1.4f) : 0, Mathf.Floor(Mathf.Repeat(f.phase0 * 13.7f, 7)) + Turn(f)); l.dress[l.n] = f.dress; l.n++; Shown++;
        }
        /// Heads follow a car that comes near, as far as a neck goes; otherwise they look about. 0 to .9, straight ahead in the middle.
        float Turn(Fellow f) { var p = Game.I.player; var to = p.transform.position - f.at; var d = to.magnitude; var want = Mathf.Sin(Time.time * .37f + f.phase0 * 5) * 22; if (d < 24 && p.speed > 5) { var a = Mathf.DeltaAngle(f.yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); if (Mathf.Abs(a) < 120) want = Mathf.Clamp(a, -72, 72); } f.turn = Mathf.MoveTowards(f.turn, want, Time.deltaTime * 210); return .45f + f.turn / 90 * .44f; }
        void Draw(Lot l, Mesh m, bool shade) { if (l.n == 0) return; l.block.SetVectorArray("_Pose", l.pose); l.block.SetVectorArray("_Dress", l.dress); var rp = new RenderParams(mat) { camera = Game.I.cam, matProps = l.block, shadowCastingMode = shade ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, renderingLayerMask = 1, worldBounds = new Bounds(Game.I.cam.transform.position, Vector3.one * 260) }; Graphics.RenderMeshInstanced(rp, m, 0, l.at, l.n); }
    }
}
