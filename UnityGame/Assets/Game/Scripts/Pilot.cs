using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// Hands off the wheel. It reads the road ahead as a line of points in its own lane, slows for what the line does, for lights and for people, goes round slow ones, and backs out of trouble.
    public class Pilot
    {
        const float Step = 3; const int Most = 64; readonly Vector3[] mid = new Vector3[Most + 6], line = new Vector3[Most], dir = new Vector3[Most]; int n; public readonly bool Roam; int lane, tries; float off = 2, thinkAt, movedAt, backUntil, backWay, laneAt = -9, waitFrom = -1; bool town; Island.Road road;
        public Pilot(bool roam) { Roam = roam; movedAt = Time.time; }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
        /// Lays the points out from where the car is, a little behind it included, with the corners rounded off.
        bool Lay(Vector3 me)
        {
            var way = World.Way; if (way.Count < 2) return false; int at = Mathf.Clamp(World.Done, 0, way.Count - 2), pick = at; var best = 1e9f; for (var i = at; i < Mathf.Min(way.Count - 1, at + 12); i++) { var d = Flat(me, World.Beside(me, way[i], way[i + 1])); if (d < best - .01f) { best = d; pick = i; } } at = pick; var p = World.Beside(me, way[at], way[at + 1]);
            { var q = p; var i = at; for (var k = 1; k >= 0; k--) { var left = Step; while (left > 0) { var d = Vector3.Distance(q, way[i]); if (d >= left) { q = Vector3.MoveTowards(q, way[i], left); left = 0; } else { left -= d; q = way[i]; if (--i < 0) { i = 0; q -= (way[1] - way[0]).normalized * left; left = 0; } } } mid[k] = q; } }
            mid[2] = p; var m = 3; { var q = p; var i = at + 1; while (m < Most + 4) { var left = Step; while (left > 0 && i < way.Count) { var d = Vector3.Distance(q, way[i]); if (d >= left) { q = Vector3.MoveTowards(q, way[i], left); left = 0; } else { left -= d; q = way[i]; i++; } } mid[m++] = q; if (i >= way.Count) break; } }
            n = Mathf.Max(2, m - 4); for (var k = 0; k < n; k++) line[k] = m > k + 4 ? (mid[k] + mid[k + 1] * 2 + mid[k + 2] * 2 + mid[k + 3] * 2 + mid[k + 4]) / 8 : mid[Mathf.Min(m - 1, k + 2)];
            for (var k = 0; k < n; k++) { var d = line[Mathf.Min(n - 1, k + 1)] - line[Mathf.Max(0, k - 1)]; d.y = 0; dir[k] = d.sqrMagnitude > .01f ? d.normalized : k > 0 ? dir[k - 1] : (way[at + 1] - way[at]).normalized; } return true;
        }
        float Aside(int l) => town ? l == 0 ? 2 : 5.4f : road != null && road.kind == 4 ? l == 0 ? 2.1f : 6.1f : road != null ? road.width * .24f : 2; bool Two => town || road != null && road.kind == 4;
        /// How fast somebody `ahead` in this lane lets us go, and how far off they are.
        float Lead(Vehicle me, float aside, out float gap)
        {
            var v = 99f; gap = 999; foreach (var c in Traffic.I.cars)
            {
                if (!c.gameObject.activeSelf) continue; var o = c.rb.position; if ((o - me.rb.position).sqrMagnitude > 90 * 90 || Mathf.Abs(o.y - me.rb.position.y) > 5) continue; int k = -1; var near = 1e9f; for (var i = 0; i < n; i++) { var d = (line[i] - o).sqrMagnitude; if (d < near) { near = d; k = i; } } if (k <= 0 || k == n - 1 && near > 60) continue;
                var r = new Vector3(dir[k].z, 0, -dir[k].x); var x = Vector3.Dot(o - line[k], r) - aside; var head = Vector3.Dot(c.transform.forward, dir[k]); var wide = Mathf.Lerp(c.length, c.width, Mathf.Abs(head)); if (Mathf.Abs(x) > (wide + me.spec.width) / 2 + .35f) continue; var z = k * Step + Vector3.Dot(o - line[k], dir[k]) - (Mathf.Lerp(c.width, c.length, Mathf.Abs(head)) + me.spec.length) / 2; if (z < -1.5f) continue;
                var pace = Mathf.Max(0, Vector3.Dot(c.loose ? c.rb.linearVelocity : c.transform.forward * c.speed, dir[k])); var may = Mathf.Sqrt(pace * pace + 2 * 4.2f * Mathf.Max(0, z - 3.2f)); if (may < v) { v = may; gap = z; }
            }
            return v;
        }
        bool Free(Vehicle me, float aside) { var t = me.transform; var r = new Vector3(dir[0].z, 0, -dir[0].x); foreach (var c in Traffic.I.cars) { if (!c.gameObject.activeSelf) continue; var o = c.rb.position - t.position; var z = Vector3.Dot(o, dir[0]); if (z > 16 || z < -14 - Mathf.Max(0, c.speed - me.speed) * 2.5f) continue; if (Mathf.Abs(Vector3.Dot(c.rb.position - line[0], r) - aside) < (c.width + me.spec.width) / 2 + .5f) return false; } return true; }
        /// True once it has parked where it was going.
        public bool Drive(Vehicle p, ref float a, ref float b, ref float s)
        {
            var t = p.transform; var here = t.position; var speed = p.speed; if (!Lay(here)) return false; var race = Spots.Running; var rest = World.Remaining; var stopping = !Roam && !race; var now = Time.time;
            if (now > thinkAt) { thinkAt = now + .35f; town = Island.Out(here.x, here.z) < 15; road = town ? null : Island.Roads[Island.Owner(Island.Nearest(here))]; if (!Two) lane = 0; }
            if (stopping && (rest < .8f || rest < 3 && Mathf.Abs(speed) < .35f)) { a = b = s = 0; return true; }
            var cruise = race ? 62 : town ? 18.5f : road == null ? 20 : road.kind switch { 4 => 42, 3 => 25, 2 => 29, 0 => 15, 5 => 40, _ => 21 };
            // Lanes: move over for a clear run, not for the sake of it.
            var lead = Lead(p, off, out var gap); if (Two && now - laneAt > 2.5f && lead < cruise * .8f && gap < 40 && rest > 60) { var other = Aside(1 - lane); if (Lead(p, other, out _) > lead + 3 && Free(p, other)) { lane = 1 - lane; laneAt = now; } }
            var want = Aside(lane); off = Mathf.MoveTowards(off, want, Time.deltaTime * Mathf.Clamp(speed * .13f, .6f, 2.6f)); float Off(int k) => stopping ? off * Mathf.Clamp01((rest - k * Step - 6) / 22) : off;
            var v = Mathf.Min(cruise, lead); var hard = race ? 8.5f : 5.2f; var stop = race ? 7f : 4.4f;
            for (var k = 1; k < n - 1; k++) { var turn = Vector3.Angle(dir[k - 1], dir[k + 1]) * Mathf.Deg2Rad / (2 * Step); if (turn < .003f) continue; var ok = Mathf.Max(5, Mathf.Sqrt(hard / turn)); v = Mathf.Min(v, Mathf.Sqrt(ok * ok + 2 * stop * Mathf.Max(0, (k - 2) * Step))); } if (stopping) v = Mathf.Min(v, Mathf.Sqrt(2 * 2.1f * Mathf.Max(.06f, rest - .35f)));
            // The lights are for us as well, unless there is a clock running.
            var red = false; if (town && !race)
            {
                var c = City.I; var d = dir[0]; var north = Mathf.Abs(d.z) > Mathf.Abs(d.x); if (Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.z)) > .96f) { Game.I.Nearest(here, out var i, out var j); for (var q = 0; q < 2; q++) { var left = north ? (c.rz[j] - here.z) * Mathf.Sign(d.z) - c.WidthZ(j) / 2 : (c.rx[i] - here.x) * Mathf.Sign(d.x) - c.WidthX(i) / 2; if (left < 3.5f) { if (north) j += (int)Mathf.Sign(d.z); else i += (int)Mathf.Sign(d.x); if (i < 0 || j < 0 || i >= c.NX || j >= c.NZ) break; continue; } if (left < 60 && left < rest && !Traffic.Go(i, j, north) && left - 6.5f > speed * speed / 14 - .6f) { red = left < 22; v = Mathf.Min(v, Mathf.Sqrt(2 * 4.2f * Mathf.Max(0, left - 6.8f))); } break; } }
            }
            // Point the nose at a spot on the line; the wheel angle that takes it there follows from the car's own geometry.
            var look = Mathf.Clamp(5 + Mathf.Abs(speed) * .48f, 6, 27); var f = Mathf.Min(look / Step, n - 1.001f); var g = (int)f; Vector3 At(int k) => line[k] + new Vector3(dir[k].z, 0, -dir[k].x) * Off(k); var aim = Vector3.Lerp(At(g), At(Mathf.Min(n - 1, g + 1)), f - g); var l = t.InverseTransformPoint(aim); var far = Mathf.Max(3, new Vector2(l.x, l.z).magnitude); var bear = Mathf.Atan2(l.x, l.z);
            var most = p.spec.Steer * Mathf.Max(.14f, 1 / (1 + Mathf.Pow(Mathf.Abs(speed) / 34, 1.5f))); s = Mathf.Abs(bear) > 1.35f ? Mathf.Sign(bear) : Mathf.Clamp(Mathf.Atan(2 * Mathf.Sin(bear) / far * p.spec.TurnBase) / most, -1, 1); if (Mathf.Abs(bear) > .5f) v = Mathf.Min(v, Mathf.Lerp(9, 5, (Mathf.Abs(bear) - .5f) * 1.2f));
            // Nose against something: back out the other way. Three goes, then start again from the road.
            if (now < backUntil) { a = 0; b = .8f; s = -backWay; return false; }
            var queue = gap < 9 && lead < 3; if (Mathf.Abs(speed) > 1.2f || red || p.hold) { movedAt = now; if (speed > 9) tries = 0; } if (!queue) waitFrom = now; else if (now - waitFrom < 14) movedAt = Mathf.Max(movedAt, now - 1);
            if (now - movedAt > 1.8f) { movedAt = now + 1; if (++tries > 3) { tries = 0; var k = Mathf.Min(n - 2, 5); Game.I.RunUp(At(k), dir[k], 4); } else { backUntil = now + 1.5f; backWay = bear >= 0 ? 1 : -1; } }
            a = speed < v ? Mathf.Clamp((v - speed) * .4f + .15f, 0, 1) : 0; b = speed > v + (rest < 30 ? .25f : .8f) && speed > 1.3f ? Mathf.Clamp((speed - v) * .22f, .08f, 1) : 0; return false;
        }
    }
}
