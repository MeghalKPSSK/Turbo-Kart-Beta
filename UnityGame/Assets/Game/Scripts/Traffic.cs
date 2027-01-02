using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// Everyday drivers. They keep to their lanes on rails until something hits them; then they are loose metal like the rest of us.
    public class Traffic : MonoBehaviour
    {
        public static Traffic I; public int Count = 52; public readonly List<TrafficCar> cars = new(); readonly Plane[] frustum = new Plane[6]; float next;
        static readonly (string id, int share)[] Fleet = { ("traffic_sedan", 6), ("traffic_hatch", 5), ("traffic_suv", 5), ("traffic_estate", 3), ("traffic_pickup", 3), ("traffic_van", 3), ("taxi", 3), ("traffic_truck", 2), ("traffic_bus", 2), ("traffic_bike_magpie", 2), ("courier", 2), ("traffic_bike_driftwood", 2), ("traffic_bike_wasp", 2), ("traffic_bike_nightjar", 2), ("traffic_bike_goliath", 1), ("police", 4), ("car_regent", 1), ("car_bastion", 1), ("car_halcyon", 1) };
        static readonly Color[] Paints = { new(.86f, .86f, .84f), new(.55f, .57f, .6f), new(.1f, .11f, .12f), new(.32f, .34f, .37f), new(.5f, .06f, .06f), new(.08f, .17f, .36f), new(.75f, .72f, .62f), new(.13f, .27f, .2f), new(.62f, .4f, .16f) };

        void Awake()
        {
            I = this; var bag = new List<string>(); foreach (var (id, share) in Fleet) for (var k = 0; k < share; k++) bag.Add(id); { var l = new List<(float at, string id)>(); for (var k = 0; k < bag.Count; k++) l.Add((k * .618034f % 1, bag[k])); l.Sort((a, b) => a.at.CompareTo(b.at)); for (var k = 0; k < bag.Count; k++) bag[k] = l[k].id; }   // well mixed, however few are out
            for (var k = 0; k < Count; k++)
            {
                var id = bag[k % bag.Count]; var paint = id == "traffic_bus" ? new Color(.70f, .10f, .09f) : id == "taxi" ? new Color(.95f, .62f, .04f) : id == "courier" ? new Color(.86f, .12f, .32f) : id == "traffic_van" && k % 2 == 0 ? new Color(.86f, .86f, .84f) : Paints[Random.Range(0, Paints.Length)];
                var c = new GameObject(id).AddComponent<TrafficCar>(); c.transform.SetParent(transform, false); c.Setup(id, paint); c.gameObject.SetActive(false); cars.Add(c);
            }
        }

        // ------------------------------------------------------------------ signals: each junction gives way to one road at a time
        const float Turn = 13;
        /// 0 go, 1 get ready to stop, 2 stop.
        public static int Light(int i, int j, bool north, float ago = 0) { var t = (Time.time - ago) / Turn + (i + j) % 2; if ((int)t % 2 == 0 != north) return 2; t %= 1; return t < .74f ? 0 : t < .87f ? 1 : 2; }
        public static bool Go(int i, int j, bool north) => Light(i, j, north) == 0;

        void Update()
        {
            if (Spots.ClosedEvent) { foreach (var c in cars) if (c.gameObject.activeSelf) c.gameObject.SetActive(false); return; }
            City.I.Signals(); if (Time.time < next) return; next = Time.time + .05f; var p = Game.I.player; if (!p) return; var here = p.transform.position; GeometryUtility.CalculateFrustumPlanes(Game.I.cam, frustum);
            var most = Spots.Racing ? Mathf.Min(7, Options.Fleet) : Options.Fleet; var out_ = 0; foreach (var c in cars)
            {
                if (out_++ >= most) { if (c.gameObject.activeSelf && !Seen(c.transform.position)) c.gameObject.SetActive(false); continue; }
                if (c.gameObject.activeSelf) { var d = Vector3.Distance(c.transform.position, here); if (Cordon.On && !c.loose && Cordon.Ahead(c.transform.position, c.transform.forward, 16, out var leaving) && leaving && (d > 55 || !Seen(c.transform.position))) { c.gameObject.SetActive(false); continue; } c.Shade(d < 70); if (d > (c.Open ? 420 : 240) || ((c.Finished || c.Stale) && (d > 120 || !Seen(c.transform.position))) || c.Wreck) c.gameObject.SetActive(false); else continue; }
                for (var tries = 0; tries < 4; tries++) if (Place(c, here)) break; break;
            }
        }
        bool Seen(Vector3 at) => GeometryUtility.TestPlanesAABB(frustum, new Bounds(at + Vector3.up, Vector3.one * 5));
        bool Place(TrafficCar c, Vector3 here)
        {
            if (Island.Out(here.x, here.z) > 70)
            {
                var k = Island.I.Somewhere(here, 70, 400); if (k < 0 || !c.Join(k, Random.value < .5f ? 1 : -1, Random.Range(0, 2))) return false; var far = Vector3.Distance(c.Spot, here); if (far < 60 || far < 260 && Time.timeSinceLevelLoad > 3 && Seen(c.Spot)) return false; foreach (var o in cars) if (o != c && o.gameObject.activeSelf && (o.transform.position - c.Spot).sqrMagnitude < 30 * 30) return false; c.gameObject.SetActive(true); c.Settle(); return true;
            }
            var city = City.I; int i = Random.Range(0, city.NX), j = Random.Range(0, city.NZ); int di = 0, dj = 0; if (Random.value < .5f) di = Random.value < .5f ? 1 : -1; else dj = Random.value < .5f ? 1 : -1;
            // Half of them join the street the player is on, or the one crossing it next.
            if (Random.value < .45f) { var f = Game.I.player.transform.forward; Game.I.Nearest(here + f * 30, out var pi, out var pj); var along = Random.value < .7f; if (Mathf.Abs(f.z) > Mathf.Abs(f.x) == along) { i = pi; j = Mathf.Clamp(pj + Random.Range(-2, 3), 0, city.NZ - 1); di = 0; dj = Random.value < .5f ? 1 : -1; } else { j = pj; i = Mathf.Clamp(pi + Random.Range(-2, 3), 0, city.NX - 1); dj = 0; di = Random.value < .5f ? 1 : -1; } }
            if (i + di < 0 || i + di >= city.NX || j + dj < 0 || j + dj >= city.NZ) return false; if (!c.Join(i, j, di, dj, Random.Range(0, 2), Random.value)) return false;
            var d = Vector3.Distance(c.Spot, here); if (d < 45 || d > 220 || (d < 150 && Time.timeSinceLevelLoad > 3 && Seen(c.Spot))) return false;
            Vector3 playerForward = Game.I.player.transform.forward; playerForward.y = 0; playerForward.Normalize();
            Vector3 spawnOffset = c.Spot - here; spawnOffset.y = 0;
            float ahead = Vector3.Dot(spawnOffset, playerForward);
            float side = Mathf.Abs(Vector3.Dot(spawnOffset, Game.I.player.transform.right));
            if (ahead > 0f && ahead < 82f && side < 7.5f) return false;
            foreach (var o in cars) if (o != c && o.gameObject.activeSelf && (o.transform.position - c.Spot).sqrMagnitude < 14 * 14) return false;
            c.gameObject.SetActive(true); c.Settle(); return true;
        }
    }

    public class TrafficCar : MonoBehaviour
    {
        public float speed, length, width; public bool loose, bike, police; Police.Bar bar; float bias; bool slips; readonly List<Material> tails = new(); public Rigidbody rb; readonly List<Transform> wheels = new(); float radius, mass, cruise, s, whole, looseAt, waiting, spin; int gi, gj, di, dj, lane; bool turning; Vector2 a, b, c, slide; float changed; static int made; readonly int turnOrder = made++;
        public Vector3 Spot { get { if (Open) return Rail(s); var p = At(s); return City.On(p.x, p.y, .02f); } }
        // Outside town a car runs along one of the island's roads until it ends.
        int road = -1, sign; bool over; public bool Open => road >= 0;
        public bool Join(int point, int way, int inLane) { road = Island.Owner(point); sign = way; lane = inLane; over = false; turning = false; slide = Vector2.zero; var r = Island.Roads[road]; whole = (r.count - 1) * r.step; s = (point - r.start) * r.step; if (sign < 0) s = whole - s; if (r.kind != 4) lane = 0; off = Keep(lane); shift = Vector3.zero; return whole - s > 60; }
        public static int Passes, Left, Entered, Turned; GameObject distant; bool close = true;
        static readonly Dictionary<string, (Mesh mesh, Material[] mats)> whole_ = new();
        /// The whole car in one piece, wheels and all, for when it is too far off to see them turn.
        static string Far(string id) => Art.Has("far_" + id) ? "far_" + id : id;
        static (Mesh mesh, Material[] mats) Whole(string id)
        {
            if (whole_.TryGetValue(id, out var w) && w.mesh) return w; var by = new Dictionary<Material, List<CombineInstance>>(); foreach (var p in Art.Load(Far(id)).parts) for (var k = 0; k < p.materials.Length; k++) { if (!by.TryGetValue(p.materials[k], out var l)) by[p.materials[k]] = l = new(); l.Add(new CombineInstance { mesh = p.mesh, subMeshIndex = k, transform = Matrix4x4.Translate(p.wheel != "" ? p.pivot : Vector3.zero) }); }
            var parts = new List<CombineInstance>(); var mats = new List<Material>(); foreach (var (m, l) in by) { var q = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; q.CombineMeshes(l.ToArray(), true, true); parts.Add(new CombineInstance { mesh = q, transform = Matrix4x4.identity }); mats.Add(m); } var all = new Mesh { name = id + " whole", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; all.CombineMeshes(parts.ToArray(), false, true); foreach (var q in parts) Object.Destroy(q.mesh); return whole_[id] = (all, mats.ToArray());
        }
        static readonly Dictionary<string, Mesh> solid = new(); static Mesh Solid(string id) { if (solid.TryGetValue(id, out var m) && m) return m; var from = Whole(id).mesh; m = new Mesh { name = id + " shade", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; var l = new CombineInstance[from.subMeshCount]; for (var k = 0; k < l.Length; k++) l[k] = new CombineInstance { mesh = from, subMeshIndex = k, transform = Matrix4x4.identity }; m.CombineMeshes(l, true, true); return solid[id] = m; }
        /// Near: every part, with shadows and lights. Far: one piece.
        public void Shade(bool on) { if (on == close) return; close = on; shell.gameObject.SetActive(on); distant.SetActive(!on); }
        public bool Wreck => loose && Time.time - looseAt > 26;   // towed away
        public bool Stale => waiting > 7; public bool Finished => over || loose && Time.time - looseAt > 18;
        float Keep(int l) { var r = Island.Roads[road]; return r.kind == 4 ? slips ? 4.1f : (l == 0 ? 2.1f : 6.1f) + bias : r.width * .24f + bias * .5f; }
        /// A point along the road being driven, on this car's side of it; before the start it runs straight on back.
        Vector3 Rail(float d) { var r = Island.Roads[road]; var f = Mathf.Min((sign > 0 ? d : whole - d) / r.step, r.count - 1.001f); if (sign < 0) f = Mathf.Max(0, f); var i = Mathf.Clamp((int)f, 0, r.count - 2); Vector3 a = Island.P[r.start + i], b = Island.P[r.start + i + 1], w = (b - a) * sign; return Vector3.LerpUnclamped(a, b, f - i) + new Vector3(w.z, 0, -w.x).normalized * off + Vector3.up * .06f; }
        static readonly List<int> links = new(); static readonly List<(int point, int way)> onward = new();
        /// The road has ended: carry on along one it meets, or into the city if this was a way in.
        bool Onward()
        {
            var r = Island.Roads[road]; var end = sign > 0 ? r.start + r.count - 1 : r.start; var here = transform.position; if (sign < 0) foreach (var g in Island.Gates) if (g.road == road) { EnterCity(g); Entered++; return true; }
            Island.Links(end, links); onward.Clear(); foreach (var o in links) { var q = Island.Roads[Island.Owner(o)]; if (q.kind == 0 || q.kind == 5) continue; if (q.start + q.count - 1 - o > 8) onward.Add((o, 1)); if (o - q.start > 8) onward.Add((o, -1)); } if (onward.Count == 0) return false;
            var (p, way) = onward[Random.Range(0, onward.Count)]; road = Island.Owner(p); sign = way; var n = Island.Roads[road]; whole = (n.count - 1) * n.step; s = (p - n.start) * n.step; if (sign < 0) s = whole - s; if (n.kind != 4) lane = 0; off = Keep(lane); s += 3; shift = here + Lead - Rail(s); Turned++; return true;
        }
        void EnterCity(Island.Gate g) { var c_ = City.I; int i = g.side < 2 ? g.line : g.side == 2 ? c_.NX - 1 : 0, j = g.side >= 2 ? g.line : g.side == 0 ? c_.NZ - 1 : 0; road = -1; gi = i; gj = j; di = g.side == 2 ? -1 : g.side == 3 ? 1 : 0; dj = g.side == 0 ? -1 : g.side == 1 ? 1 : 0; lane = 0; var p = transform.position; a = new(p.x, p.z); b = Node(gi, gj) - new Vector2(di, dj) * Half(gi, gj, di) + Side(di, dj); c = (a + b) / 2; whole = Mathf.Max(.5f, Vector2.Distance(a, b)); turning = false; s = 0; slide = Vector2.zero; shift = Vector3.zero; }
        /// Out of the city, if there is a road waiting straight ahead.
        bool LeaveCity() { var side = dj > 0 ? 0 : dj < 0 ? 1 : di > 0 ? 2 : 3; var line = dj != 0 ? gi : gj; foreach (var g in Island.Gates) if (g.side == side && g.line == line) { if (dj > 0 && gj != City.I.NZ - 1 || dj < 0 && gj != 0 || di > 0 && gi != City.I.NX - 1 || di < 0 && gi != 0) return false; var here = transform.position; road = g.road; sign = 1; var r = Island.Roads[road]; whole = (r.count - 1) * r.step; if (r.kind != 4) lane = 0; off = Keep(lane); s = -Vector2.Distance(new(here.x, here.z), new(Island.P[r.start].x, Island.P[r.start].z)); shift = here + Lead - Rail(s); shift.y = 0; turning = false; Left++; return true; } return false; }
        // What it looks like from behind: lean, lights, dirt.
        float drifted, off, signalUntil, nextMove, lastSpeed, slowing, pitch, roll, yawRate, angry, honkAt; int signal; Vector3 shift; Transform shell; Material paint, farPaint; GameObject blinkL, blinkR; AudioSource horn, hum; string voice; float humAt; static Mesh lens; bool fresh;
        void Honk(float patience) { if (Time.time < honkAt || !horn) return; honkAt = Time.time + patience; horn.pitch = 1 + (turnOrder % 7 - 3) * .05f; horn.clip = Sound.Clip(voice); horn.time = Random.Range(0, .3f); horn.volume = .8f * Sound.Master; horn.Play(); horn.SetScheduledEndTime(AudioSettings.dspTime + Random.Range(.22f, .9f)); }
        /// Is there room to move across to this side?
        bool Room(float to, Vector3 at, Vector3 f, Vector3 r)
        {
            var over = to - off; bool Free(Vector3 p, Vector3 v, float len) { var o = p - at; float x = Vector3.Dot(o, r) - over, z = Vector3.Dot(o, f), closing = Vector3.Dot(v, f) - speed; return Mathf.Abs(x) > 2.4f || z > 14 + len + Mathf.Max(0, -closing) * 2.5f || z < -(9 + len / 2 + Mathf.Max(0, closing) * 3); }
            foreach (var o in Traffic.I.cars) if (o != this && o.gameObject.activeSelf && (o.rb.position - at).sqrMagnitude < 6400 && !Free(o.rb.position, o.loose ? o.rb.linearVelocity : o.transform.forward * o.speed, o.length)) return false; var me = Game.I.player; return !me || Free(me.rb.position, me.rb.linearVelocity, me.spec.length);
        }
        bool Gated() { foreach (var g in Island.Gates) if (g.road == road) return true; return false; }
        // Drivers are people: some dawdle, some are late for work, and all of them would rather not be hit.
        public static int Dodged, Yielded, Rejoined; int mood; float give, giveGoal, giveUntil, scared, noticeAt, nerve = 1; float easing;
        public void Toot() { if (Random.value < .8f) Honk(3); }
        void Notice(Vehicle me, Vector3 at, Vector3 f, Vector3 r)
        {
            if (Time.time > giveUntil) giveGoal = 0;
            if (Time.time < noticeAt) return;
            noticeAt = Time.time + .06f;

            Vector3 offset = me.rb.position - at; offset.y = 0;
            float distance = offset.magnitude;
            if (distance > 110f) return;
            Vector3 playerVelocity = me.rb.linearVelocity; playerVelocity.y = 0;
            Vector3 trafficVelocity = f * speed;
            Vector3 relativeVelocity = playerVelocity - trafficVelocity;
            relativeVelocity.y = 0;
            float z = Vector3.Dot(offset, f);
            float x = Vector3.Dot(offset, r);
            float sameDirection = Vector3.Dot(me.transform.forward, f);

            // A horn from behind is a request to make room, not permission to teleport lanes.
            float closing = -Vector3.Dot(relativeVelocity, offset.normalized), arrives = closing > .5f ? distance / closing : 99f;
            if (Sound.Horning && arrives > 2.6f && z < 0f && z > -48f && Mathf.Abs(x) < 5f && sameDirection > .65f && Time.time > giveUntil)
            {
                giveUntil = Time.time + 3f;
                bool moved = false;
                if (Open && Island.Roads[road].kind == 4 && lane == 0 && Room(Keep(1), at, f, r))
                { lane = 1; Signal(1); nextMove = Time.time + 7f; moved = true; }
                else if (!Open && !turning && whole - s > 15f && Time.time - changed > 2f && Clear(at, f, r))
                { Swap(); Signal(lane == 0 ? 1 : -1); moved = true; }
                if (!moved) giveGoal = lane == 0 && !Open ? .45f : .8f;
                Yielded++;
                if (mood == 2 && Random.value < .25f) Honk(4f);
            }

            // Closest-point prediction catches fast approaches and converging trajectories.
            float vv = relativeVelocity.sqrMagnitude;
            if (vv < 1f || Time.time < scared) return;
            float t = Mathf.Clamp(-Vector3.Dot(offset, relativeVelocity) / vv, 0f, 2.2f);
            Vector3 closest = offset + relativeVelocity * t;
            float lateral = Vector3.Dot(closest, r);
            float longitudinal = Vector3.Dot(closest, f);
            float safeSide = (width + me.spec.width) * .5f + .9f;
            float safeFront = (length + me.spec.length) * .5f + 2.5f;
            bool collisionRisk = t > .08f && Mathf.Abs(lateral) < safeSide && Mathf.Abs(longitudinal) < safeFront;
            if (!collisionRisk || Random.value > nerve) return;
            scared = Time.time + 1.4f; giveUntil = Time.time + 1.2f; Dodged++; Honk(1.5f);
            // You can only thread traffic that you can read. Somebody coming up from behind is left to find the way round: no swerve, no braking in front of them.
            if (z < 0f && sameDirection > .3f || t < .55f) { giveGoal = 0; scared = Time.time + .5f; return; }
            // Head on: ease off and keep to the near side of the lane, unless that is where they are heading. Across the front: brake in a straight line.
            giveGoal = sameDirection < -.3f && lateral < .6f && !(Open && Island.Roads[road].kind == 4) ? .8f : .01f;
        }
        /// Shaken but still running: back on to the road and off again.
        bool Rejoin()
        {
            if (rb.linearVelocity.sqrMagnitude > 1.5f || !bike && transform.up.y < .93f) return false; var me = Game.I.player; if (me && (me.rb.position - rb.position).sqrMagnitude < 30) return false; var here = rb.position; var f = transform.forward; f.y = 0; if (f.sqrMagnitude < .05f) return false; f.Normalize();
            if (Island.Out(here.x, here.z) > 14)
            {
                var n = Island.Nearest(here); var way = Island.Along(n); way.y = 0; way.Normalize(); var d = Vector3.Dot(way, f); if (Mathf.Abs(d) < .5f || !Join(n, d > 0 ? 1 : -1, 1)) return false; shift = here + Lead - Rail(s); if (shift.sqrMagnitude > 90) { road = -1; return false; }
            }
            else
            {
                var c_ = City.I; var north = Mathf.Abs(f.z) > Mathf.Abs(f.x); if (Mathf.Max(Mathf.Abs(f.z), Mathf.Abs(f.x)) < .8f) return false; int x = north ? 0 : (int)Mathf.Sign(f.x), z = north ? (int)Mathf.Sign(f.z) : 0; Game.I.Nearest(here, out var i, out var j); if (north ? (here.z - c_.rz[j]) * z < 0 : (here.x - c_.rx[i]) * x < 0) { i -= x; j -= z; } if (i < 0 || j < 0 || i + x < 0 || i + x >= c_.NX || j + z < 0 || j + z >= c_.NZ || i >= c_.NX || j >= c_.NZ) return false;
                var right = north ? (here.x - c_.rx[i]) * z : -(here.z - c_.rz[j]) * x; if (right < -1 || right > 9 || !Join(i, j, x, z, right > 3.7f ? 1 : 0, .5f)) return false; s = Vector2.Dot(new Vector2(here.x, here.z) - a, (b - a).normalized); if (s < 1 || s > whole - 3) return false; slide = Vector2.zero; slide = new Vector2(here.x + Lead.x, here.z + Lead.z) - At(s);
            }
            loose = false; rb.isKinematic = true; speed = 0; waiting = 0; signal = 0; easing = Time.time + 2.5f; Rejoined++; return true;
        }
        void Signal(int way) { signal = way; signalUntil = Time.time + 3; }

        static readonly Color[] Tops = { new(.10f, .10f, .12f), new(.45f, .08f, .08f), new(.75f, .72f, .66f), new(.10f, .20f, .34f), new(.28f, .32f, .20f), new(.85f, .55f, .10f), new(.40f, .40f, .43f) }, Lids = { new(.03f, .03f, .035f), new(.85f, .85f, .83f), new(.65f, .06f, .06f), new(.08f, .16f, .45f), new(.9f, .55f, .05f), new(.16f, .30f, .24f) }, Legs = { new(.16f, .22f, .34f), new(.06f, .06f, .07f), new(.36f, .32f, .25f), new(.25f, .30f, .38f) };
        public void Setup(string id, Color paint)
        {
            var kind = id; police = id == "police"; id = police ? "car_regent" : id == "taxi" ? "traffic_sedan" : id == "courier" ? "traffic_bike_magpie" : id; bike = id.StartsWith("traffic_bike"); Art_ = id; slips = bike && turnOrder % 5 < 3 && kind != "traffic_bike_goliath"; bias = bike ? Random.Range(-.5f, .7f) : Random.Range(-.16f, .16f);
            var two = id == "traffic_bus" || id == "traffic_truck" ? 2 : 0; Color? second = kind == "traffic_bus" ? new Color(.88f, .82f, .68f) : new Color(.86f, .87f, .86f); gameObject.layer = 9; this.paint = police ? Art.Body(id, new Color(.035f, .045f, .085f), new Color(.86f, .87f, .88f), 4) : Art.Body(id, paint, second, two); this.paint.SetFloat("_Dirt", Random.Range(.08f, 1) * Random.Range(.3f, 1)); farPaint = this.paint; if (Far(id) != id) { farPaint = police ? Art.Body(Far(id), new Color(.035f, .045f, .085f), new Color(.86f, .87f, .88f), 4) : Art.Body(Far(id), paint, second, two); farPaint.SetFloat("_Dirt", this.paint.GetFloat("_Dirt")); } shell = Art.Build(id, transform, wheels, this.paint, 9).transform; if (shell.Find("Frame") && Art.Has("kit_" + id)) Art.Parts("kit_" + id, shell, n => n is "hood_" || n.EndsWith("_stock"), m => m.name.Contains(":CarBody") ? this.paint : null, 9);   // cars that come apart keep bonnet, bumpers and skirts in their kit
            var box = new Bounds(); foreach (var p in Art.Load(id).parts) if (p.wheel == "") box.Encapsulate(p.mesh.bounds); else radius = p.pivot.y; length = box.size.z; var track = 0f; foreach (var p in Art.Load(id).parts) if (p.wheel != "") track = Mathf.Max(track, Mathf.Abs(p.pivot.x)); width = bike ? .74f : Mathf.Min(box.size.x, track * 2 + .28f);   // mirrors don't count
            // Its own brake lights, and for riders their own clothes.
            var own = new Dictionary<Material, Material>(); Material Mine(Material m)
            {
                if (own.TryGetValue(m, out var q)) return q; Color? c = null; if (bike) c = m.name.Contains(":Top_Cloth") ? kind == "courier" ? new Color(.86f, .12f, .32f) : Tops[turnOrder * 3 % Tops.Length] : m.name.Contains(":Top_Rib") ? Tops[turnOrder * 3 % Tops.Length] * .7f : m.name.Contains(":Helmet_Shell") ? Lids[turnOrder * 5 % Lids.Length] : m.name.Contains(":Jeans") ? Legs[turnOrder % Legs.Length] : null;
                var lamp = m.name.Contains(":Lamp_Tail"); if (c == null && !lamp) return own[m] = m; q = new Material(m) { name = m.name }; if (c != null) q.SetColor("_Color", c.Value); if (lamp) tails.Add(q); return own[m] = q;
            }
            foreach (var r in shell.GetComponentsInChildren<MeshRenderer>(true)) { var l = r.sharedMaterials; for (var k = 0; k < l.Length; k++) l[k] = Mine(l[k]); r.sharedMaterials = l; }
            if (police) { bar = Police.Dress(shell, box.max.y - .01f, 1.93f, 9); bar.Flash(0, false); }
            if (kind == "taxi" || kind == "courier") { var sh = new Sheet(); Material black = Art.Plain("taxi black", new Color(.03f, .03f, .035f), .4f), bright = Art.Plain("taxi sign", new Color(1, .74f, .12f), .5f, 0, 2.2f), pink = Art.Plain("courier", new Color(.86f, .10f, .30f), .35f); if (kind == "taxi") { var y = Art.Load(id).places.TryGetValue("Roof", out var top) ? top.y - .015f : box.max.y - .02f; sh.Box(black, new(-.34f, y - .03f, -.52f), new(.34f, y + .02f, -.30f)); sh.Box(bright, new(-.31f, y + .02f, -.49f), new(.31f, y + .17f, -.33f)); for (var k = 0; k < 6; k++) sh.Box(black, new(-.31f + k * .1033f, y + (k % 2 == 0 ? .02f : .05f), -.495f), new(-.258f + k * .1033f, y + (k % 2 == 0 ? .05f : .08f), -.325f)); } else { sh.Box(pink, new(-.23f, .93f, -1.02f), new(.23f, 1.36f, -.58f)); sh.Box(black, new(-.24f, 1.36f, -1.03f), new(.24f, 1.39f, -.57f)); sh.Box(black, new(-.20f, .90f, -.98f), new(.20f, .93f, -.62f)); } sh.Build("extra", shell, false).layer = 9; }
            mass = id == "traffic_bus" ? 6500 : id == "traffic_truck" ? 4800 : id == "traffic_van" || id == "traffic_pickup" ? 1900 : bike ? 290 : 1300; rb = gameObject.AddComponent<Rigidbody>(); rb.mass = mass; rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
            var hull = gameObject.AddComponent<BoxCollider>(); hull.center = new(0, box.max.y * .5f + .015f, box.center.z); hull.size = new(width - .06f, box.max.y - .02f, length - .06f); hull.material = new PhysicsMaterial { dynamicFriction = .45f, staticFriction = .5f, bounciness = .1f };
            var amber = Art.Plain("amber", new Color(1, .42f, .03f), .5f, 0, 7); GameObject Blink(int q) { var sh = new Sheet(); if (bike) { sh.Box(amber, new(q * .16f - .035f, .86f, .40f), new(q * .16f + .035f, .91f, .48f)); sh.Box(amber, new(q * .12f - .03f, .72f, box.min.z + .06f), new(q * .12f + .03f, .765f, box.min.z + .13f)); var o = sh.Build("blinker", shell, false); o.layer = 9; o.SetActive(false); return o; } var spots = Art.Load(id).places; if (spots.TryGetValue("BlinkF", out var bf) && spots.TryGetValue("BlinkR", out var br)) { var h = new Vector3(.055f, .022f, .03f); foreach (var e in new[] { bf, br }) { var m = new Vector3(e.x * q, e.y, e.z - Mathf.Sign(e.z) * .012f); sh.Box(amber, m - h, m + h); } var l = sh.Build("blinker", shell, false); l.layer = 9; l.SetActive(false); return l; } float x = q * (width / 2 - .14f), front = box.max.z - .12f, back = box.min.z + .05f, y = Mathf.Clamp(box.max.y * .46f, .6f, 1); sh.Box(amber, new(x - .09f, y - .05f, front - .05f), new(x + .09f, y + .05f, front + .06f)); sh.Box(amber, new(x - .09f, y + .02f, back - .07f), new(x + .09f, y + .12f, back + .05f)); var g = sh.Build("blinker", shell, false); g.layer = 9; g.SetActive(false); return g; } blinkL = Blink(-1); blinkR = Blink(1);
            distant = new GameObject("far") { layer = 9 }; distant.transform.SetParent(transform, false); { var (mesh, mats) = Whole(id); distant.AddComponent<MeshFilter>().sharedMesh = mesh; var mine = (Material[])mats.Clone(); for (var k = 0; k < mine.Length; k++) if (mine[k].name.Contains(":CarBody") || mine[k].name.Contains(":VehiclePaint")) mine[k] = farPaint; else mine[k] = Mine(mine[k]); var r = distant.AddComponent<MeshRenderer>(); r.sharedMaterials = mine; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } distant.SetActive(false);
            foreach (var r in shell.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; { var g = new GameObject("shade") { layer = 9 }; g.transform.SetParent(shell, false); g.AddComponent<MeshFilter>().sharedMesh = Solid(id); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = this.paint; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; }
            AudioSource Ear(float near, float far) { var a = gameObject.AddComponent<AudioSource>(); a.spatialBlend = 1; a.minDistance = near; a.maxDistance = far; a.rolloffMode = AudioRolloffMode.Linear; a.playOnAwake = false; a.loop = true; a.priority = 140; return a; } horn = Ear(8, 150); hum = Ear(3, 62); voice = bike ? "horn_small" : id == "traffic_truck" || id == "traffic_bus" ? "horn_truck" : id == "traffic_hatch" || id == "car_pip" ? "horn_small" : made % 2 == 0 ? "horn_car" : "horn_deep"; hum.clip = Sound.Clip(bike ? kind == "traffic_bike_goliath" ? "hum_v8" : "hum_small" : id == "traffic_truck" || id == "traffic_bus" ? "hum_diesel" : id == "car_brigand" || id == "car_halcyon" ? "hum_v8" : "hum_small"); hum.dopplerLevel = 1.3f;
        }

        // ------------------------------------------------------------------ the road ahead
        Vector2 Node(int i, int j) => new(City.I.rx[i], City.I.rz[j]);
        float Half(int i, int j, int x) => (x != 0 ? City.I.WidthX(i) : City.I.WidthZ(j)) / 2 + 5.5f;
        Vector2 Side(int x, int z) => new Vector2(z, -x) * (slips ? 3.75f : (lane == 0 ? 1.95f : 5.5f) + bias);
        public bool Join(int i, int j, int x, int z, int inLane, float along) { road = -1; over = false; lane = inLane; di = x; dj = z; gi = i + x; gj = j + z; Straight(i, j); s = whole * Mathf.Clamp(along, .05f, .85f); return whole > 20; }
        void Straight(int i, int j) { var d = new Vector2(di, dj); a = Node(i, j) + d * Half(i, j, di) + Side(di, dj); b = Node(gi, gj) - d * Half(gi, gj, di) + Side(di, dj); c = (a + b) / 2; whole = Vector2.Distance(a, b); turning = false; s = 0; }
        void Corner()
        {
            // Prefer continuing straight. Turns are less frequent and are chosen only when the exit exists.
            var exits = new List<(int x, int z, float weight)>();
            int[,] dirs = { { di, dj }, { dj, -di }, { -dj, di } };
            for (int k = 0; k < 3; k++)
            {
                int x = dirs[k, 0], z = dirs[k, 1];
                if (gi + x < 0 || gi + x >= City.I.NX || gj + z < 0 || gj + z >= City.I.NZ) continue;
                exits.Add((x, z, k == 0 ? 0.78f : mass > 4000 ? .02f : 0.11f)); // a bus takes the corner only when it has to
            }
            int bi = di, bj = dj;
            float totalWeight = 0f;
            foreach (var exit in exits) totalWeight += exit.weight;
            float pick = Random.value * Mathf.Max(.001f, totalWeight);
            foreach (var exit in exits) { pick -= exit.weight; if (pick <= 0f) { bi = exit.x; bj = exit.z; break; } }
            var straight = bi == di && bj == dj; if (!straight) Signal(bi == dj && bj == -di ? 1 : -1); int i = gi, j = gj; a = b; di = bi; dj = bj; gi = i + di; gj = j + dj; var end = Node(i, j) + new Vector2(di, dj) * Half(i, j, di) + Side(di, dj); c = straight ? (a + end) / 2 : di != 0 ? new Vector2(a.x, end.y) : new Vector2(end.x, a.y); b = end; whole = 0; var last = a; for (var k = 1; k <= 8; k++) { var q = Curve(k / 8f); whole += Vector2.Distance(last, q); last = q; } turning = true; s = 0;
        }
        Vector2 Curve(float t) => (1 - t) * (1 - t) * a + 2 * t * (1 - t) * c + t * t * b;
        Vector2 At(float d) { var t = Mathf.Clamp01(d / Mathf.Max(.01f, whole)); return (turning ? Curve(t) : Vector2.Lerp(a, b, t)) + slide; }
        void Swap() { var old = Side(di, dj); lane = 1 - lane; var now = Side(di, dj); a += now - old; b += now - old; c += now - old; slide += old - now; changed = Time.time; }
        Vector2 Heading() { var t = Mathf.Clamp01(s / Mathf.Max(.01f, whole)); return (turning ? 2 * (1 - t) * (c - a) + 2 * t * (b - c) : b - a).normalized; }

        public void Settle() { if (thrown) { thrown = false; var seat = Sitting(shell); if (seat) seat.gameObject.SetActive(true); var d = shell.Find("shade"); if (d) d.gameObject.SetActive(true); } loose = false; rb.isKinematic = true; slide = Vector2.zero; changed = 0; var who = Random.value; mood = who < .22f ? 0 : who < .75f ? 1 : 2; nerve = mood == 0 ? .6f : .88f; give = giveGoal = scared = 0; cruise = (mood == 0 ? Random.Range(8.5f, 11) : mood == 1 ? Random.Range(11.5f, 14.5f) : Random.Range(15f, 18.5f)) * (mass > 4000 ? .8f : bike ? 1.15f : 1) * (Open ? Island.Roads[road].kind == 4 ? 1.7f : 1.15f : 1); speed = cruise * .7f; waiting = 0; fresh = true; signal = 0; angry = 0; nextMove = Time.time + Random.Range(2f, 9); Pose(out var p, out var q); Steer(ref p, ref q, true); fresh = false; transform.SetPositionAndRotation(p, q); rb.position = p; rb.rotation = q; }
        void Pose(out Vector3 p, out Quaternion q) { if (Open) { p = Rail(s) + shift; var w = Rail(s + 2.2f) - Rail(s - 2.2f); w += new Vector3(w.z, 0, -w.x).normalized * drifted; if (w.sqrMagnitude < .01f) { q = rb.rotation; return; } q = Quaternion.LookRotation(w); if (!fresh) q = Quaternion.Slerp(rb.rotation, q, 1 - Mathf.Exp(-7 * Time.fixedDeltaTime)); return; } var x = At(s); var h = Heading(); p = City.On(x.x, x.y, .02f); var f = City.On(x.x + h.x * 1.3f, x.y + h.y * 1.3f, .02f) - City.On(x.x - h.x * 1.3f, x.y - h.y * 1.3f, .02f); var r = new Vector2(h.y, -h.x); var side = City.On(x.x + r.x, x.y + r.y) - City.On(x.x - r.x, x.y - r.y); q = Quaternion.LookRotation(f, Vector3.Cross(f, side)); if (!fresh) { var lean = Vector2.Dot(slide - lastSlide, new Vector2(h.y, -h.x)) / Time.fixedDeltaTime; lastSlide = slide; swing = Mathf.Lerp(swing, Mathf.Clamp(lean / Mathf.Max(5, speed), -.3f, .3f) * Mathf.Rad2Deg, .12f); q *= Quaternion.Euler(0, swing, 0); if (Time.time < easing) q = Quaternion.Slerp(rb.rotation, q, 1 - Mathf.Exp(-3 * Time.fixedDeltaTime)); } else { lastSlide = slide; swing = 0; } }

        /// The front wheels go where the road goes, the back ones are pulled along behind them: a long bus swings round a corner instead of spinning on the spot.
        Vector3 Lead => bike ? Vector3.zero : transform.forward * (length * .29f); Vector3 rear; void Steer(ref Vector3 p, ref Quaternion q, bool now)
        {
            if (bike) return; var wheelbase = length * .58f; var up = q * Vector3.up; if (now || !loose && (rear - p).sqrMagnitude is var far && (far > wheelbase * wheelbase * 2.6f || far < wheelbase * wheelbase * .2f)) rear = p - (now ? q : rb.rotation) * Vector3.forward * wheelbase;
            var d = Vector3.ProjectOnPlane(p - rear, up); if (d.sqrMagnitude < .01f) return; d.Normalize(); rear = p - d * wheelbase; q = Quaternion.LookRotation(d, up); p -= d * (wheelbase * .5f);
        }

        // At a city junction, let the vehicle already closest to the conflict point go first.
        // A stable turnOrder tie-break prevents two cars from making the same decision differently.
        bool JunctionBlocked(Vector3 at)
        {
            if (Open || turning || whole - s > 19f) return false;
            Vector2 node = Node(gi, gj);
            Vector3 center = City.On(node.x, node.y, .02f);
            float myDistance = Vector3.Distance(at, center);
            foreach (var other in Traffic.I.cars)
            {
                if (other == this || !other.gameObject.activeSelf || other.loose || other.over || other.Open) continue;
                Vector3 op = other.rb.position;
                if (Mathf.Abs(op.y - center.y) > 3f) continue;
                float otherDistance = Vector3.Distance(op, center);
                if (otherDistance > 12f) continue;
                // A car inside the junction has priority; otherwise the nearer approach wins.
                if (other.turning || otherDistance < myDistance - .65f ||
                    (Mathf.Abs(otherDistance - myDistance) <= .65f && other.turnOrder < turnOrder))
                    return true;
            }
            return false;
        }

        void FixedUpdate()
        {
            var dt = Time.fixedDeltaTime; if (bike && loose && !thrown && Time.time - looseAt < 3 && ((rb.linearVelocity - let).magnitude > 2.4f || transform.up.y < .7f)) Throw(); if (loose && !over && !thrown && Time.time - looseAt > 4 + turnOrder % 5 && Time.time > noticeAt) { noticeAt = Time.time + .5f; if (!Rejoin()) return; } if (loose && !bike && Time.time - struck < 1.2f) { /* shunted, not launched */ var v = rb.linearVelocity; var h_ = Vector3.ClampMagnitude(new Vector3(v.x, 0, v.z), 24); rb.linearVelocity = new(h_.x, Mathf.Min(v.y, 2.8f), h_.z); } if (loose || over) return; var me = Game.I.player; Vector3 at = rb.position, f = rb.rotation * Vector3.forward, r = rb.rotation * Vector3.right; if (me) Notice(me, at, f, r); give = Mathf.MoveTowards(give, giveGoal, (Time.time < scared ? 3.4f : .9f) * Mathf.Clamp01(speed / 4) * dt); var want = turning ? Mathf.Min(cruise, mass > 4000 ? 4.6f : 7.5f) : cruise; if (Cordon.On && Cordon.Ahead(at, f, 11, out var leaving) && !leaving) want = 0;
            if (Open)
            {
                shift = Vector3.MoveTowards(shift, Vector3.zero, Mathf.Max(3, speed * .32f) * dt); var aim = Keep(lane) + give; var now = Mathf.MoveTowards(off, aim, (Time.time < scared ? 3.4f : Mathf.Clamp(speed * .11f, .5f, 2.3f)) * Mathf.Clamp01(Mathf.Abs(aim - off) * 1.2f + .25f) * dt); drifted = (now - off) / dt / Mathf.Max(5, speed) * 4.4f; off = now;
                var look = 10 + speed * 1.3f; Vector3 d0 = Rail(s + 2) - Rail(s), d1 = Rail(s + look + 2) - Rail(s + look); var bend = Vector3.Angle(d0, d1) * Mathf.Deg2Rad / look; if (bend > .002f) want = Mathf.Min(want, Mathf.Max(6, Mathf.Sqrt(4.6f / bend))); var rest = whole - s; want = Mathf.Min(want, Mathf.Sqrt(40 + 2 * 2.6f * Mathf.Max(0, rest)));
            }
            // The light, and the corner after it.
            if (!turning && !Open)
            {
                var left = whole - s;
                want = Mathf.Min(want, Mathf.Sqrt(49 + 2 * 3 * left));
                var light = Traffic.Light(gi, gj, dj != 0);
                if (light > 0 && left < 34 && left > speed * speed / (light == 1 ? 9 : 14) - .5f)
                    want = Mathf.Min(want, Mathf.Sqrt(2 * 3.2f * Mathf.Max(0, left - .8f)));
                if (JunctionBlocked(at) && left < 19f)
                    want = Mathf.Min(want, Mathf.Sqrt(2 * 4.2f * Mathf.Max(0f, left - 2.2f)));
            }
            // Follow whoever is ahead going the same way. Crossing cars settle it by who is nearer the middle, never both waiting; oncoming ones have their own side.
            Rigidbody block = null; { var h = Heading(); slide = Vector2.MoveTowards(slide, Open ? Vector2.zero : new Vector2(h.y, -h.x) * give, (Time.time < scared ? 3.4f : Mathf.Min(speed, 9) * .28f) * dt); } if (Time.time < scared && giveGoal != 0) want = Mathf.Min(want, Mathf.Max(2, cruise * .45f));
            void Mind(Rigidbody who, Vector3 v, float len, float wide, bool obstacle, bool mine)
            {
                var o = who.position - at; float z = Vector3.Dot(o, f), x = Vector3.Dot(o, r); if (obstacle && who != me?.rb && z > 0 && z < 26 && Mathf.Abs(x) < 8) want = Mathf.Min(want, 7); if (z < 0 || z > 34 || Mathf.Abs(x) > (width + wide) / 2 + (obstacle ? .45f : .2f)) return; var same = Vector3.Dot(who.rotation * Vector3.forward, f);
                if (!obstacle && same < -.4f) return; if (!obstacle && same < .6f && mine) return;
                var gap = z - ((same > .6f || same < -.6f ? len : wide) + length) / 2 - 1.8f; var limit = Mathf.Max(0, Vector3.Dot(v, f)) + Mathf.Max(0, gap - (mood == 0 ? 2.5f : 0)) * (mood == 2 ? .95f : .7f); if (limit < want) { want = limit; block = who; }
            }
            foreach (var o in Traffic.I.cars) if (o != this && o.gameObject.activeSelf && (o.rb.position - at).sqrMagnitude < 1300) Mind(o.rb, o.loose ? o.rb.linearVelocity : o.transform.forward * o.speed, o.length, o.width, o.loose, turning && !o.turning || turning == o.turning && turnOrder < o.turnOrder);
            if (me) { Mind(me.rb, me.rb.linearVelocity, me.spec.length, me.spec.width, true, false); Brace(me.rb, me.spec.length, me.spec.width, at, f, r); if (loose) return; } if (Police.Chasing) foreach (var cop in Police.Cars) { Mind(cop.rb, cop.rb.linearVelocity, cop.spec.length, cop.spec.width, true, false); Brace(cop.rb, cop.spec.length, cop.spec.width, at, f, r); if (loose) return; }
            if (Open && Island.Roads[road].kind == 4 && Time.time > nextMove)
            {
                // Keep right; pull out to pass somebody slower; come back when there is room.
                if (lane == 1 && block && want < cruise - 1.5f && Room(Keep(0), at, f, r)) { lane = 0; Signal(-1); nextMove = Time.time + 5; Passes++; } else if (lane == 0 && Room(Keep(1), at, f, r)) { lane = 1; Signal(1); nextMove = Time.time + 6; } else nextMove = Time.time + .4f;
            }
            if (block && me && block == me.rb && speed < 3 && cruise > 5) { angry += dt; if (angry > 1.8f) Honk(Random.Range(2.5f, 6)); } else angry = Mathf.Max(0, angry - dt);
            // Do not enter a junction that is still full, and go round a wreck or a parked player when the other lane is free.
            waiting = speed < .5f && block ? waiting + dt : Mathf.Max(0, waiting - dt * 3);
            if (waiting > 1.6f && !turning && !Open && Time.time - changed > 3 && whole - s > 8 && Clear(at, f, r)) { Swap(); waiting = 0; }
            // In a hurry, stuck behind a slow one, and the other lane is free.
            if (mood == 2 && !turning && !Open && block && block != me?.rb && want < cruise - 2.5f && speed > 3 && Time.time - changed > 4 && whole - s > 28 && Clear(at, f, r)) { Signal(lane == 0 ? 1 : -1); Swap(); Passes++; }
            if (waiting > 9) { want = 4; if (waiting > 12) waiting = 0; }
            float acceleration = mood == 0 ? 2.3f : mood == 1 ? 3.1f : 3.8f;
            float braking = mood == 0 ? 7.5f : mood == 1 ? 9f : 10.5f;
            speed = Mathf.MoveTowards(speed, want, (want > speed ? acceleration : braking) * dt);
            s += speed * dt; if (Open && s >= whole - (sign < 0 && s > whole - 8 && Gated() ? 7 : 0)) { if (!Onward()) { over = true; return; } } if (s >= whole) { var over = s - whole; if (turning) { int i = gi - di, j = gj - dj; Straight(i, j); } else if (Random.value < .75f && LeaveCity()) { over = 0; } else Corner(); if (!Open) s = over; }
            Pose(out var p, out var q); Steer(ref p, ref q, false); rb.MovePosition(p); rb.MoveRotation(q);
        }
        bool Clear(Vector3 at, Vector3 f, Vector3 r)
        {
            float targetOffset = lane == 0 ? 3.55f : -3.55f;
            bool Free(Vector3 p, Vector3 velocity, float len, float wide)
            {
                Vector3 delta = p - at;
                float lateral = Vector3.Dot(delta, r) - targetOffset;
                float longitudinal = Vector3.Dot(delta, f);
                if (Mathf.Abs(lateral) > (width + wide) * .5f + .8f) return true;
                float relativeLongitudinalSpeed = Vector3.Dot(velocity - f * speed, f);
                float frontGap = 17f + (length + len) * .5f + Mathf.Max(0f, -relativeLongitudinalSpeed) * 1.1f;
                float rearGap = 13f + (length + len) * .5f + Mathf.Max(0f, relativeLongitudinalSpeed) * 1.3f;
                return longitudinal > frontGap || longitudinal < -rearGap;
            }
            foreach (var other in Traffic.I.cars)
                if (other != this && other.gameObject.activeSelf && !Free(other.rb.position, other.loose ? other.rb.linearVelocity : other.transform.forward * other.speed, other.length, other.width)) return false;
            var player = Game.I.player;
            return !player || Free(player.rb.position, player.rb.linearVelocity * 1f + (Vector3.Dot(player.rb.linearVelocity, f) > speed ? f * (Vector3.Dot(player.rb.linearVelocity, f) - speed) : Vector3.zero) /* twice the room for whoever comes fast from behind */, player.spec.length, player.spec.width);
        }
        /// Let go of the rails just before a hit lands, so it lands on a real car and not on a wall.
        void Brace(Rigidbody other, float len, float wide, Vector3 at, Vector3 f, Vector3 r)
        {
            var o = other.position - at; if (o.sqrMagnitude > 200) return; var v = other.linearVelocity - f * speed; if (v.sqrMagnitude < 9) return; var n = o + v * .05f; var reach = Mathf.Max(len, wide) / 2; float ox = Mathf.Min(Mathf.Abs(Vector3.Dot(o, r)), Mathf.Abs(Vector3.Dot(n, r))), oz = Mathf.Min(Mathf.Abs(Vector3.Dot(o, f)), Mathf.Abs(Vector3.Dot(n, f)));
            var align = Mathf.Abs(Vector3.Dot(other.rotation * Vector3.forward, f)); float hx = Mathf.Lerp(reach, wide / 2, align), hz = Mathf.Lerp(wide / 2, reach, align); if (ox < width / 2 + hx + .25f && oz < length / 2 + hz + .25f && Mathf.Abs(o.y) < 3) Loosen();
        }
        public void Loosen() { if (loose) return; Honk(.5f); loose = true; looseAt = Time.time; rb.isKinematic = false; rb.linearVelocity = let = rb.rotation * Vector3.forward * speed; rb.angularVelocity = Vector3.zero; struck = Time.time; rb.linearDamping = .15f; rb.angularDamping = .8f; }
        float struck; bool thrown; Vector3 let; Transform Sitting(Transform t) { foreach (var q in t.GetComponentsInChildren<Transform>(true)) if (q.name == "Rider") return q; return null; }
        /// The rider does not stay on a bike that has been hit: he goes his own way and it slides on without him.
        void Throw()
        {
            thrown = true; var s = Sitting(shell); if (s) s.gameObject.SetActive(false); var d = shell.Find("shade"); if (d) d.gameObject.SetActive(false); var v = rb.linearVelocity; var side = Vector3.Cross(Vector3.up, transform.forward) * (Random.value < .5f ? 1 : -1); Tumble.Off(transform, "bike_" + Art_[(Art_.LastIndexOf('_') + 1)..], "rider_far", Vector3.Lerp(let, v, .55f), Vector3.up * Random.Range(1.6f, 3.2f) + side * Random.Range(.4f, 1.6f), Tops[turnOrder * 3 % Tops.Length] * .9f, Lids[turnOrder * 5 % Lids.Length]);
            rb.angularVelocity += transform.forward * (Random.value < .5f ? 3.5f : -3.5f) + Vector3.up * Random.Range(-2f, 2); rb.centerOfMass = new(0, .45f, 0); rb.angularDamping = .5f;
        }
        string Art_;
        void Update()
        {
            var dt = Time.deltaTime; if (dt <= 0) return; var pace = loose ? Vector3.Dot(rb.linearVelocity, transform.forward) : speed; spin += pace / Mathf.Max(.2f, radius) * Mathf.Rad2Deg * dt;
            if (Time.time > humAt) { humAt = Time.time + .25f; var near = (transform.position - Game.I.cam.transform.position).sqrMagnitude < 64 * 64 && !(loose && Time.time - looseAt > 2); if (near != hum.isPlaying) { if (near) { hum.time = Random.value * 1.5f; hum.Play(); } else hum.Stop(); } } if (hum.isPlaying) { hum.volume = (.35f + Mathf.Clamp01(pace / 25) * .65f) * .7f * Sound.Master; hum.pitch = (bike ? .62f : 0) + .72f + Mathf.Repeat(Mathf.Max(0, pace) / 9.5f, 1) * .3f + Mathf.Clamp01(pace / 40) * .25f; }
            var a_ = (pace - lastSpeed) / dt; lastSpeed = pace; slowing = Mathf.Lerp(slowing, a_, dt * 6); var turn = Mathf.DeltaAngle(heading, transform.eulerAngles.y) / dt; heading = transform.eulerAngles.y; yawRate = Mathf.Lerp(yawRate, Mathf.Clamp(turn, -90, 90), dt * 6);
            // The body leans on its springs and shivers over the surface; the front wheels point where it is going.
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(-slowing * .42f, -2.2f, 3), dt * 5); roll = Mathf.Lerp(roll, bike ? -Mathf.Clamp(Mathf.Atan(yawRate * Mathf.Deg2Rad * pace / 9.8f) * Mathf.Rad2Deg * 1.1f, -38, 38) - (pace < .6f && !loose ? 5 : 0) : Mathf.Clamp(yawRate * pace * .0042f, -3.4f, 3.4f), dt * 4); var rough = Mathf.Min(1, pace / 14); shell.localRotation = Quaternion.Euler(pitch + (Mathf.PerlinNoise(Time.time * 7, turnOrder) - .5f) * .7f * rough, 0, roll + (Mathf.PerlinNoise(turnOrder, Time.time * 6) - .5f) * .8f * rough);
            var steer = pace > 1 ? Mathf.Clamp(yawRate * Mathf.Deg2Rad * 2.7f / pace * Mathf.Rad2Deg, -32, 32) : 0; foreach (var w in wheels) w.localRotation = Quaternion.Euler(0, w.localPosition.z > 0 ? steer : 0, 0) * Quaternion.Euler(spin % 360, 0, 0);
            if (!loose) { var k = slowing < -1.1f || pace < .4f ? 9 : 1.1f; if (k != lampAt) { lampAt = k; paint.SetFloat("_Tail", k); farPaint.SetFloat("_Tail", k); foreach (var m in tails) m.SetColor("_Emit", new Color(1, .04f, .02f, -(k > 5 ? 9 : 2))); } } var on = Time.time * 1.5f % 1 < .55f; var hazard = loose && Time.time - looseAt > .6f; if (signal != 0 && Time.time > signalUntil) signal = 0; var l = on && (hazard || signal < 0); var r = on && (hazard || signal > 0); if (blinkL.activeSelf != l) blinkL.SetActive(l); if (blinkR.activeSelf != r) blinkR.SetActive(r);
        }
        float heading, swing, lampAt; Vector2 lastSlide;
    }
}
