using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// The line of a whole race, laid out once: a point every three metres, how sharply it bends there and how wide the road is.
    public class Course
    {
        public const float Step = 3; public Vector3[] p, d; public float[] bend, wide; public int n; public float Length => n * Step; public float lap; public bool loop;
        public static Course Lay(List<Vector3> way, int laps = 1, bool loop = false)
        {
            var q = new List<Vector3> { way[0] }; var at = way[0]; for (var i = 1; i < way.Count; i++) { var to = way[i]; while (Flat(at, to) >= Step) { at = Vector3.MoveTowards(at, to, Step * Vector3.Distance(at, to) / Mathf.Max(.01f, Flat(at, to))); q.Add(at); } }
            for (var pass = 0; pass < 5; pass++) { var was = q.ToArray(); for (var i = loop ? 0 : 1; i < (loop ? q.Count : q.Count - 1); i++) q[i] = (was[(i - 1 + was.Length) % was.Length] + was[i] * 2 + was[(i + 1) % was.Length]) / 4; }
            var one = q.Count; var c = new Course { lap = one * Step, loop = loop, n = one * laps + (loop ? 4 : 0) }; c.p = new Vector3[c.n]; c.d = new Vector3[c.n]; c.bend = new float[c.n]; c.wide = new float[c.n]; for (var i = 0; i < c.n; i++) c.p[i] = q[i % one];
            for (var i = 0; i < c.n; i++) { var a = c.p[Mathf.Max(0, i - 1)]; var b = c.p[Mathf.Min(c.n - 1, i + 1)]; var f = b - a; f.y = 0; c.d[i] = f.sqrMagnitude > .01f ? f.normalized : i > 0 ? c.d[i - 1] : Vector3.forward; var w = 13f; if (i % 4 == 0 || i == 0) { if (Island.Out(c.p[i].x, c.p[i].z) > 14) w = Island.Roads[Island.Owner(Island.Nearest(c.p[i]))].width; } else w = c.wide[i - 1]; c.wide[i] = w; }
            for (var i = 2; i < c.n - 2; i++) c.bend[i] = Vector3.Angle(c.d[i - 2], c.d[i + 2]) * Mathf.Deg2Rad / (4 * Step); return c;
        }
        public static float Flat(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return Mathf.Sqrt(x * x + z * z); }
        /// Where on the line somebody is, looking only near where they last were.
        public int Find(Vector3 me, int was, int ahead = 24) { var best = 1e9f; var at = was; for (var i = Mathf.Max(0, was - 6); i < Mathf.Min(n, was + ahead); i++) { var f = (p[i] - me).sqrMagnitude; if (f < best) { best = f; at = i; } } return at; }
        public Vector3 Side(int k) => new(d[k].z, 0, -d[k].x);
        /// The fastest this point and everything after it can be taken.
        public float Pace(int k, float grip, float brake) { var v = 99f; for (var i = k; i < Mathf.Min(n, k + 62); i++) { if (bend[i] < .002f) continue; var ok = grip / bend[i]; v = Mathf.Min(v, Mathf.Sqrt(ok + 2 * brake * Mathf.Max(0, (i - k - 1) * Step))); } return Mathf.Max(6, v); }
    }

    /// Somebody else in the race. Drives the same car by the same rules as the player.
    public class Racer
    {
        public Vehicle car; public string name; public float skill, finish = -1, hits; /* cameras passed, and the speeds they saw added up */ public int cams; public float total; public int at; public bool gone; readonly Course c; float off, want, stuck, backing, thinkAt; int tries, began; float lane; public float Done => at * Course.Step;
        public Racer(Course course, string ride, string name, float skill, int start, float side, Color? paint = null, int livery = 0)
        {
            c = course; this.name = name; this.skill = skill; at = Mathf.Clamp(start, 0, c.n - 1); off = want = lane = side; began = at; var s = Spec.All[ride].Copy(); var up = Mathf.Clamp(Mathf.RoundToInt((skill - .7f) * 11), 0, 4); s.up = new[] { up, up, up, 2, 2 }; s.name = name; var turn = Quaternion.LookRotation(c.d[at]); var to = c.p[at] + c.Side(at) * side; to.y = City.Height(to.x, to.z) + .35f; if (to.y < c.p[at].y - 2) to.y = c.p[at].y + .35f; car = Vehicle.Create(s, to, turn, paint ?? s.paint, livery, null, null, true); car.hold = true;
            car.Hit += (q, hard) => { if (hard > 4) { Sound.Hit(q.GetContact(0).point, hard); var t = q.collider.GetComponentInParent<TrafficCar>(); if (t) t.Loosen(); if (Game.I && q.collider.GetComponentInParent<Vehicle>() == Game.I.player) hits += hard; } };
        }
        /// The hole in the air behind a fast car: strongest right on its tail, gone by eight lengths, and only if you are going its way.
        static float Wake(Vehicle v, Vehicle ahead) { if (!ahead || ahead == v) return 0; var r = ahead.transform.position - v.transform.position; var f = v.transform.forward; var z = Vector3.Dot(r, f); if (z < 3 || z > 36 || v.speed < 24 || ahead.speed < 20 || Vector3.Dot(f, ahead.transform.forward) < .9f) return 0; var x = Mathf.Abs(Vector3.Dot(r, v.transform.right)); return Mathf.Clamp01(1.5f - x / 1.6f) * Mathf.Clamp01((36 - z) / 20); }
        static float tow, towAt; static void Player(List<Racer> all, float dt) { var p = Game.I.player; var best = 0f; foreach (var q in all) if (q.car && !q.gone) best = Mathf.Max(best, Wake(p, q.car)); p.draft = Mathf.MoveTowards(p.draft, best, dt * 1.6f); tow = p.draft > .6f ? tow + dt : 0; if (tow > 1.6f && Time.time > towAt) { towAt = Time.time + 9; tow = 0; Stunts.Broke("SLIPSTREAM", 50); } }
        float holdLine, holdNext;
        public void Leave() { gone = true; if (car) Object.Destroy(car.gameObject); }
        /// lead: how many metres this one is ahead of the player; a little is given and taken so that a race stays one.
        public void Drive(float dt, float lead, List<Racer> all)
        {
            if (!car || gone) return; var v = car; var t = v.transform; var me = t.position; var speed = v.speed; v.hold = false; at = c.Find(me, at); var away = Course.Flat(me, c.p[at]);
            if (finish >= 0) { v.throttle = 0; v.boost = false; v.brake = speed > 2 ? .5f : 0; v.steerInput = 0; v.hold = speed < 2; return; }
            if (all.Count > 0 && all[0] == this) Player(all, dt); var wake = Wake(v, Game.I.player); foreach (var q in all) if (q != this && q.car && !q.gone) wake = Mathf.Max(wake, Wake(v, q.car)); v.draft = Mathf.MoveTowards(v.draft, wake, dt * 1.6f); var mood = lead > 0 ? Mathf.Lerp(1, .84f, Mathf.InverseLerp(25, 190, lead)) : Mathf.Lerp(1, 1.12f, Mathf.InverseLerp(20, 200, -lead)); var hand = v.spec.Grip * 13 * v.Hold * Mathf.Lerp(.5f, .78f, Mathf.InverseLerp(.7f, 1.02f, skill)) * mood; var pace = Mathf.Min(c.Pace(at, hand, 7.5f * v.Hold), v.Top * 1.1f * Mathf.Lerp(.82f, 1, Mathf.InverseLerp(.7f, 1, skill)) * mood);
            // Round whatever is in the way: traffic, the police, the others and the player.
            if (Time.time > thinkAt)
            {
                thinkAt = Time.time + .12f; var room = Mathf.Max(1.2f, c.wide[at] / 2 - 1.5f); var near = 1e9f; var go = Mathf.Clamp(want, -room, room); void See(Vector3 o, Vector3 ov, float wide, float len)
                {
                    var r = o - me; if (Mathf.Abs(r.y) > 4) return; var z = Vector3.Dot(r, t.forward); var closing = speed - Vector3.Dot(ov, t.forward); if (z < 1 || z > 12 + Mathf.Max(0, closing) * 1.9f + speed * .15f || closing < .5f) return; var k = Mathf.Min(c.n - 1, at + Mathf.RoundToInt(z / Course.Step)); var x = Vector3.Dot(o - c.p[k], c.Side(k)); if (Mathf.Abs(x - off) > (wide + v.spec.width) / 2 + .7f || z > near) return; near = z;
                    var gap = (wide + v.spec.width) / 2 + 1; float a = x - gap, b = x + gap; var left = a > -room - .6f; var right = b < room + .6f; go = left && right ? Mathf.Abs(a - off) < Mathf.Abs(b - off) ? a : b : left ? a : right ? b : off; if (z < 7 + len / 2 && closing > 4) pace = Mathf.Min(pace, speed - 2); }
                if (Traffic.I) foreach (var q in Traffic.I.cars) if (q.gameObject.activeSelf && (q.transform.position - me).sqrMagnitude < 130 * 130) See(q.transform.position, q.transform.forward * q.speed, q.width, q.length);
                foreach (var q in all) if (q != this && q.car && !q.gone) See(q.car.transform.position, q.car.rb.linearVelocity, q.car.spec.width, q.car.spec.length); var p = Game.I.player; See(p.transform.position, p.rb.linearVelocity, p.spec.width, p.spec.length); foreach (var q in Police.Cars) See(q.transform.position, q.rb.linearVelocity, q.spec.width, q.spec.length);
                // A good driver covers his line once when you close on him, then has to leave it open: never a wall.
                if (near > 1e8f && skill > .8f && lead is > 4 and < 24 && at > began + 30 && p.speed > speed + .5f && Time.time > holdNext) { holdLine = Time.time + 1.5f; holdNext = Time.time + Mathf.Lerp(9, 5, skill); } if (near > 1e8f && Time.time < holdLine) { var k = c.Find(p.transform.position, at, 8); var x = Vector3.Dot(p.transform.position - c.p[k], c.Side(k)); go = Mathf.Clamp(x, off - 2.4f, off + 2.4f); near = 0; }
                if (near > 1e8f) { if (at < began + 26) go = lane; else /* nothing ahead: drift back to the inside of what is coming */ { var turn = 0f; for (var i = at + 4; i < Mathf.Min(c.n - 1, at + 22); i++) turn += Vector3.Dot(c.d[i + 1] - c.d[i], c.Side(i)); go = Mathf.Clamp(turn * 2.2f, -1, 1) * room * .5f; } } want = Mathf.Clamp(go, -room, room);
            }
            off = Mathf.MoveTowards(off, want, dt * Mathf.Clamp(speed * .14f, .8f, 4.5f)); var look = Mathf.Clamp(5 + Mathf.Abs(speed) * .42f, 6, 26); var f = at + look / Course.Step; var g = Mathf.Min((int)f, c.n - 2); var aim = Vector3.Lerp(c.p[g] + c.Side(g) * off, c.p[g + 1] + c.Side(g + 1) * off, f - (int)f); var l = t.InverseTransformPoint(aim); var far = Mathf.Max(3, new Vector2(l.x, l.z).magnitude); var bear = Mathf.Atan2(l.x, l.z);
            var most = v.spec.Steer * Mathf.Max(.14f, 1 / (1 + Mathf.Pow(Mathf.Abs(speed) / 34, 1.5f))); var s = Mathf.Abs(bear) > 1.35f ? Mathf.Sign(bear) : Mathf.Clamp(Mathf.Atan(2 * Mathf.Sin(bear) / far * v.spec.TurnBase) / most, -1, 1); if (Mathf.Abs(bear) > .5f) pace = Mathf.Min(pace, Mathf.Lerp(12, 6, Mathf.Abs(bear) - .5f));
            if (Time.time < backing) { v.throttle = 0; v.brake = 1; v.steerInput = -s; v.boost = v.handbrake = false; return; }
            if (Mathf.Abs(speed) > 2) { stuck = 0; if (speed > 12) tries = 0; } else if ((stuck += dt) > 1.4f) { stuck = 0; if (++tries > 2 || away > 16) Back(); else backing = Time.time + 1.2f; } if (away > 34 || t.up.y < .2f && (stuck += dt) > 1 || me.y < c.p[at].y - 12) Back();
            v.steerInput = s; v.handbrake = false; v.throttle = speed < pace ? Mathf.Clamp((pace - speed) * .5f + .2f, 0, 1) : 0; v.brake = speed > pace + .8f ? Mathf.Clamp((speed - pace) * .24f, .1f, 1) : 0; v.boost = Mathf.Abs(bear) < .12f && speed < pace - 9 && speed > 15 && (lead < 30 || v.nitro > .8f); if (lead < -60) v.nitro = Mathf.Max(v.nitro, .4f);
        }
        void Back() { tries = 0; stuck = 0; var k = Mathf.Min(c.n - 1, at + 2); var to = c.p[k]; to.y = Mathf.Max(to.y, City.Height(to.x, to.z)) + .4f; car.Place(to, Quaternion.LookRotation(c.d[k]), 9); off = want = 0; }
    }
}
