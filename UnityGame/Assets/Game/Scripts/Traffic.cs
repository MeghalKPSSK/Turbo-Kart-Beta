using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// Everyday drivers. They keep to their lanes on rails until something hits them; then they are loose metal like the rest of us.
    public class Traffic : MonoBehaviour
    {
        public static Traffic I; public int Count = 52; public readonly List<TrafficCar> cars = new(); readonly Plane[] frustum = new Plane[6]; float next;
        static readonly (string id, int share)[] Fleet = { ("traffic_sedan", 9), ("traffic_hatch", 7), ("traffic_van", 4), ("traffic_truck", 2), ("traffic_bus", 2), ("car_regent", 1), ("car_bastion", 2), ("car_pip", 1) };
        static readonly Color[] Paints = { new(.86f, .86f, .84f), new(.55f, .57f, .6f), new(.1f, .11f, .12f), new(.32f, .34f, .37f), new(.5f, .06f, .06f), new(.08f, .17f, .36f), new(.75f, .72f, .62f), new(.13f, .27f, .2f), new(.62f, .4f, .16f) };

        void Awake()
        {
            I = this; var bag = new List<string>(); foreach (var (id, share) in Fleet) for (var k = 0; k < share; k++) bag.Add(id);
            for (var k = 0; k < Count; k++)
            {
                var id = bag[k % bag.Count]; var paint = id == "traffic_bus" ? new Color(.78f, .2f, .12f) : Paints[Random.Range(0, Paints.Length)];
                var c = new GameObject(id).AddComponent<TrafficCar>(); c.transform.SetParent(transform, false); c.Setup(id, paint); c.gameObject.SetActive(false); cars.Add(c);
            }
        }

        // ------------------------------------------------------------------ signals: each junction gives way to one road at a time
        const float Turn = 9;
        public static bool Go(int i, int j, bool north) { var t = Time.time / Turn + ((i + j) % 2) * 1f; return t % 1 < .78f && (int)t % 2 == 0 == north; }

        void Update()
        {
            City.I.Signals(Go(0, 0, true), Go(1, 0, true)); if (Time.time < next) return; next = Time.time + .05f; var p = Game.I.player; if (!p) return; var here = p.transform.position; GeometryUtility.CalculateFrustumPlanes(Game.I.cam, frustum);
            var most = Options.Fleet; var out_ = 0; foreach (var c in cars)
            {
                if (out_++ >= most) { if (c.gameObject.activeSelf && !Seen(c.transform.position)) c.gameObject.SetActive(false); continue; }
                if (c.gameObject.activeSelf) { var d = Vector3.Distance(c.transform.position, here); if (d > (c.Open ? 420 : 240) || ((c.Finished || c.Stale) && (d > 120 || !Seen(c.transform.position)))) c.gameObject.SetActive(false); else continue; }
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
            foreach (var o in cars) if (o != c && o.gameObject.activeSelf && (o.transform.position - c.Spot).sqrMagnitude < 14 * 14) return false;
            c.gameObject.SetActive(true); c.Settle(); return true;
        }
    }

    public class TrafficCar : MonoBehaviour
    {
        public float speed, length, width; public bool loose; public Rigidbody rb; readonly List<Transform> wheels = new(); float radius, mass, cruise, s, whole, looseAt, waiting, spin; int gi, gj, di, dj, lane; bool turning; Vector2 a, b, c, slide; float changed; static int made; readonly int turnOrder = made++;
        public Vector3 Spot { get { if (Open) return Rail(s); var p = At(s); return City.On(p.x, p.y, .02f); } }
        // Outside town a car runs along one of the island's roads until it ends.
        int road = -1, sign; bool over; public bool Open => road >= 0;
        public bool Join(int point, int way, int inLane) { road = Island.Owner(point); sign = way; lane = inLane; over = false; turning = false; slide = Vector2.zero; var r = Island.Roads[road]; whole = (r.count - 1) * r.step; s = (point - r.start) * r.step; if (sign < 0) s = whole - s; if (r.kind != 4) lane = 0; return whole - s > 120; }
        Vector3 Rail(float d) { var r = Island.Roads[road]; var f = Mathf.Clamp((sign > 0 ? d : whole - d) / r.step, 0, r.count - 1.001f); var i = (int)f; Vector3 a = Island.P[r.start + i], b = Island.P[r.start + i + 1], w = (b - a) * sign; return Vector3.Lerp(a, b, f - i) + new Vector3(w.z, 0, -w.x).normalized * (r.kind == 4 ? lane == 0 ? 2.1f : 6.1f : r.width * .24f) + Vector3.up * .06f; } public bool Stale => waiting > 7; public bool Finished => over || loose && Time.time - looseAt > 9;

        public void Setup(string id, Color paint)
        {
            gameObject.layer = 9; Art.Build(id, transform, wheels, Art.Body(id, paint), 9); var box = new Bounds(); foreach (var p in Art.Load(id).parts) if (p.wheel == "") box.Encapsulate(p.mesh.bounds); else radius = p.pivot.y; length = box.size.z; width = Mathf.Min(box.size.x, 2.5f);
            mass = id == "traffic_bus" ? 6500 : id == "traffic_truck" ? 4800 : id == "traffic_van" ? 1900 : 1250; rb = gameObject.AddComponent<Rigidbody>(); rb.mass = mass; rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
            var hull = gameObject.AddComponent<BoxCollider>(); hull.center = new(0, box.max.y * .5f + .08f, box.center.z); hull.size = new(width - .06f, box.max.y - .1f, length - .06f); hull.material = new PhysicsMaterial { dynamicFriction = .45f, staticFriction = .5f, bounciness = .1f };
        }

        // ------------------------------------------------------------------ the road ahead
        Vector2 Node(int i, int j) => new(City.I.rx[i], City.I.rz[j]);
        float Half(int i, int j, int x) => (x != 0 ? City.I.WidthX(i) : City.I.WidthZ(j)) / 2 + 5.5f;
        Vector2 Side(int x, int z) => new Vector2(z, -x) * (lane == 0 ? 1.95f : 5.5f);
        public bool Join(int i, int j, int x, int z, int inLane, float along) { road = -1; over = false; lane = inLane; di = x; dj = z; gi = i + x; gj = j + z; Straight(i, j); s = whole * Mathf.Clamp(along, .05f, .85f); return whole > 20; }
        void Straight(int i, int j) { var d = new Vector2(di, dj); a = Node(i, j) + d * Half(i, j, di) + Side(di, dj); b = Node(gi, gj) - d * Half(gi, gj, di) + Side(di, dj); c = (a + b) / 2; whole = Vector2.Distance(a, b); turning = false; s = 0; }
        void Corner()
        {
            // Straight on, right or left; never back, never off the map.
            int bi = 0, bj = 0; var found = 0; for (var k = 0; k < 4; k++) { int x = k == 0 ? di : k == 1 ? dj : k == 2 ? -dj : di, z = k == 0 ? dj : k == 1 ? -di : k == 2 ? di : dj; if (gi + x < 0 || gi + x >= City.I.NX || gj + z < 0 || gj + z >= City.I.NZ) continue; found++; if (Random.Range(0, found) == 0) { bi = x; bj = z; } }
            var straight = bi == di && bj == dj; int i = gi, j = gj; a = b; di = bi; dj = bj; gi = i + di; gj = j + dj; var end = Node(i, j) + new Vector2(di, dj) * Half(i, j, di) + Side(di, dj); c = straight ? (a + end) / 2 : di != 0 ? new Vector2(a.x, end.y) : new Vector2(end.x, a.y); b = end; whole = 0; var last = a; for (var k = 1; k <= 8; k++) { var q = Curve(k / 8f); whole += Vector2.Distance(last, q); last = q; } turning = true; s = 0;
        }
        Vector2 Curve(float t) => (1 - t) * (1 - t) * a + 2 * t * (1 - t) * c + t * t * b;
        Vector2 At(float d) { var t = Mathf.Clamp01(d / Mathf.Max(.01f, whole)); return (turning ? Curve(t) : Vector2.Lerp(a, b, t)) + slide; }
        void Swap() { var old = Side(di, dj); lane = 1 - lane; var now = Side(di, dj); a += now - old; b += now - old; c += now - old; slide += old - now; changed = Time.time; }
        Vector2 Heading() { var t = Mathf.Clamp01(s / Mathf.Max(.01f, whole)); return (turning ? 2 * (1 - t) * (c - a) + 2 * t * (b - c) : b - a).normalized; }

        public void Settle() { loose = false; rb.isKinematic = true; slide = Vector2.zero; changed = 0; cruise = Random.Range(11f, 15.5f) * (mass > 4000 ? .8f : 1) * (Open ? Island.Roads[road].kind == 4 ? 1.7f : 1.15f : 1); speed = cruise * .7f; waiting = 0; Pose(out var p, out var q); transform.SetPositionAndRotation(p, q); rb.position = p; rb.rotation = q; }
        void Pose(out Vector3 p, out Quaternion q) { if (Open) { p = Rail(s); var w = Rail(s + 2) - Rail(s - 2); q = w.sqrMagnitude > .01f ? Quaternion.LookRotation(w) : rb.rotation; return; } var x = At(s); var h = Heading(); p = City.On(x.x, x.y, .02f); var f = City.On(x.x + h.x * 1.3f, x.y + h.y * 1.3f, .02f) - City.On(x.x - h.x * 1.3f, x.y - h.y * 1.3f, .02f); var r = new Vector2(h.y, -h.x); var side = City.On(x.x + r.x, x.y + r.y) - City.On(x.x - r.x, x.y - r.y); q = Quaternion.LookRotation(f, Vector3.Cross(f, side)); }

        void FixedUpdate()
        {
            if (loose || over) return; var dt = Time.fixedDeltaTime; var me = Game.I.player; Vector3 at = rb.position, f = rb.rotation * Vector3.forward, r = rb.rotation * Vector3.right; var want = turning ? Mathf.Min(cruise, 7.5f) : cruise;
            // The light, and the corner after it.
            if (!turning && !Open) { var left = whole - s; want = Mathf.Min(want, Mathf.Sqrt(49 + 2 * 3 * left)); if (!Traffic.Go(gi, gj, dj != 0) && left < 30 && left > speed * speed / 18) want = Mathf.Min(want, Mathf.Sqrt(2 * 3.2f * Mathf.Max(0, left - .8f))); }
            // Follow whoever is ahead going the same way. Crossing cars settle it by who is nearer the middle, never both waiting; oncoming ones have their own side.
            Rigidbody block = null; slide = Vector2.MoveTowards(slide, Vector2.zero, Mathf.Min(speed, 9) * .28f * dt);
            void Mind(Rigidbody who, Vector3 v, float len, float wide, bool obstacle, bool mine)
            {
                var o = who.position - at; float z = Vector3.Dot(o, f), x = Vector3.Dot(o, r); if (z < 0 || z > 34 || Mathf.Abs(x) > (width + wide) / 2 + (obstacle ? .45f : .2f)) return; var same = Vector3.Dot(who.rotation * Vector3.forward, f);
                if (!obstacle && same < -.4f) return; if (!obstacle && same < .6f && mine) return;
                var gap = z - ((same > .6f || same < -.6f ? len : wide) + length) / 2 - 1.8f; var limit = Mathf.Max(0, Vector3.Dot(v, f)) + Mathf.Max(0, gap) * .7f; if (limit < want) { want = limit; block = who; }
            }
            foreach (var o in Traffic.I.cars) if (o != this && o.gameObject.activeSelf && (o.rb.position - at).sqrMagnitude < 1300) Mind(o.rb, o.loose ? o.rb.linearVelocity : o.transform.forward * o.speed, o.length, o.width, o.loose, turning && !o.turning || turning == o.turning && turnOrder < o.turnOrder);
            if (me) { Mind(me.rb, me.rb.linearVelocity, me.spec.length, me.spec.width, true, false); Brace(me.rb, me.spec.length, me.spec.width, at, f, r); if (loose) return; }
            // Do not enter a junction that is still full, and go round a wreck or a parked player when the other lane is free.
            waiting = speed < .5f && block ? waiting + dt : Mathf.Max(0, waiting - dt * 3);
            if (waiting > 1.6f && !turning && !Open && Time.time - changed > 3 && whole - s > 8 && Clear(at, f, r)) { Swap(); waiting = 0; }
            if (waiting > 9) { want = 4; if (waiting > 12) waiting = 0; }
            speed = Mathf.MoveTowards(speed, want, (want > speed ? 3.2f : 9) * dt); s += speed * dt; if (s >= whole && Open) { over = true; return; } if (s >= whole) { var over = s - whole; if (turning) { int i = gi - di, j = gj - dj; Straight(i, j); } else Corner(); s = over; }
            Pose(out var p, out var q); rb.MovePosition(p); rb.MoveRotation(q);
        }
        bool Clear(Vector3 at, Vector3 f, Vector3 r)
        {
            var over = lane == 0 ? 3.55f : -3.55f; bool Free(Vector3 p, float len) { var o = p - at; return Mathf.Abs(Vector3.Dot(o, r) - over) > 2.2f || Vector3.Dot(o, f) > 18 + len || Vector3.Dot(o, f) < -14; }
            foreach (var o in Traffic.I.cars) if (o != this && o.gameObject.activeSelf && !Free(o.rb.position, 0)) return false; var me = Game.I.player; return !me || Free(me.rb.position, 0);
        }
        /// Let go of the rails just before a hit lands, so it lands on a real car and not on a wall.
        void Brace(Rigidbody other, float len, float wide, Vector3 at, Vector3 f, Vector3 r)
        {
            var o = other.position - at; if (o.sqrMagnitude > 200) return; var v = other.linearVelocity - f * speed; if (v.sqrMagnitude < 9) return; var n = o + v * .05f; var reach = Mathf.Max(len, wide) / 2; float ox = Mathf.Min(Mathf.Abs(Vector3.Dot(o, r)), Mathf.Abs(Vector3.Dot(n, r))), oz = Mathf.Min(Mathf.Abs(Vector3.Dot(o, f)), Mathf.Abs(Vector3.Dot(n, f)));
            var align = Mathf.Abs(Vector3.Dot(other.rotation * Vector3.forward, f)); float hx = Mathf.Lerp(reach, wide / 2, align), hz = Mathf.Lerp(wide / 2, reach, align); if (ox < width / 2 + hx + .25f && oz < length / 2 + hz + .25f && Mathf.Abs(o.y) < 3) Loosen();
        }
        public void Loosen() { if (loose) return; loose = true; looseAt = Time.time; rb.isKinematic = false; rb.linearVelocity = rb.rotation * Vector3.forward * speed; rb.angularVelocity = Vector3.zero; rb.linearDamping = .15f; rb.angularDamping = .8f; }
        void Update() { spin += (loose ? Vector3.Dot(rb.linearVelocity, transform.forward) : speed) / Mathf.Max(.2f, radius) * Mathf.Rad2Deg * Time.deltaTime; foreach (var w in wheels) w.localRotation = Quaternion.Euler(spin % 360, 0, 0); }
    }
}
