using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// While a race with a route is on, every other way in or out is shut: a wall across the mouth of each road the route passes. It all goes when the race is over.
    /// Whoever still finds a way off is told once, then put back where he left.
    public static class Cordon
    {
        const int Layer = 13; class Shut { public Vector3 at, away; public float half; } static readonly List<Shut> all = new(); static GameObject root; static Course line; static Material red, white, lamp; static float off, lookAt; static bool told; static int was;
        public static bool On => root; public static int Count => all.Count; public static IEnumerable<(Vector3 at, Vector3 away, float half)> Walls { get { foreach (var s in all) yield return (s.at, s.away, s.half); } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { all.Clear(); root = null; line = null; red = white = lamp = null; }
        public static void Close(Course c)
        {
            Open(); line = c; root = new GameObject("Cordon"); Physics.IgnoreLayerCollision(Layer, 9, true); off = 0; told = false; was = 0; if (!red) { red = Art.Plain("cordon red", new Color(.62f, .03f, .03f), .35f); white = Art.Plain("cordon white", new Color(.80f, .79f, .76f), .35f); lamp = Art.Plain("cordon lamp", new Color(1, .42f, .03f), .5f, 0, 3.2f); }
            foreach (var (at, away, half) in Island.I.Mouths(c)) Wall(at, away, half);
            Debug.Log($"[pmw] route closed: {all.Count} side roads shut");
        }
        public static void Open() { if (root) Object.Destroy(root); root = null; line = null; all.Clear(); }
        /// Concrete blocks in red and white from wall to wall, lamps on top, and boards that point the way the race goes.
        static void Wall(Vector3 at, Vector3 away, float half)
        {
            away.y = 0; away.Normalize(); all.Add(new Shut { at = at, away = away, half = half }); var s = new Sheet(); var n = Mathf.Max(2, Mathf.CeilToInt(half * 2 / 2.1f)); var w = half * 2 / n; var turn = Quaternion.LookRotation(away); var right = turn * Vector3.right;
            for (var i = 0; i < n; i++)
            {
                var x = -half + (i + .5f) * w; var p = at + right * x; var y = Mathf.Max(0, Mathf.Min(1.2f, City.Height(p.x, p.z) - at.y)); var m = i % 2 == 0 ? red : white; s.Box(m, new(x - w / 2 + .02f, y - 1, -.30f), new(x + w / 2 - .02f, y + .38f, .30f)); s.Box(m, new(x - w / 2 + .02f, y + .38f, -.16f), new(x + w / 2 - .02f, y + 1.05f, .16f)); if (i % 2 == 0) s.Box(lamp, new(x - .09f, y + 1.05f, -.09f), new(x + .09f, y + 1.27f, .09f));
            }
            // Which way the race goes here, for the arrows.
            var k = 0; var best = 1e9f; for (var i = 0; i < line.n; i++) { var d = (line.p[i] - at).sqrMagnitude; if (d < best) { best = d; k = i; } } var go = Quaternion.Inverse(turn) * line.d[Mathf.Min(line.n - 1, k + 3)]; var boards = Mathf.Clamp(Mathf.RoundToInt(half / 3.2f), 1, 4);
            for (var i = 0; i < boards; i++) Forest.Chevron(s, new Vector3((i + .5f - boards / 2f) * half * 1.7f / boards, .1f, .24f), Vector3.back, go.x >= 0 ? Vector3.right : Vector3.left);
            var g = s.Build("shut road", root.transform); g.transform.SetPositionAndRotation(at, turn); var c = new GameObject("shut") { layer = Layer }; c.transform.SetParent(g.transform, false); var b = c.AddComponent<BoxCollider>(); b.center = new(0, 2.5f, 0); b.size = new(half * 2 + 1, 8, .7f); b.material = new PhysicsMaterial { dynamicFriction = .1f, staticFriction = .1f, bounciness = .15f, frictionCombine = PhysicsMaterialCombine.Minimum };
        }
        /// For traffic: a driver coming up to a shut road from outside waits; anything about to drive out through one is taken off the road where nobody sees it.
        public static bool Ahead(Vector3 at, Vector3 f, float reach, out bool leaving) { leaving = false; foreach (var s in all) { var o = s.at - at; if (o.sqrMagnitude > 1600) continue; var z = Vector3.Dot(o, s.away); var go = Vector3.Dot(f, s.away); if (Mathf.Abs(go) < .4f || z * go < 0 || Mathf.Abs(z) > reach || Mathf.Abs(Vector3.Dot(o, new Vector3(s.away.z, 0, -s.away.x))) > s.half + 2) continue; leaving = go > 0; return true; } return false; }
        /// Called all through the race.
        public static void Watch(int mine, bool racing)
        {
            if (!On || Time.time < lookAt) return; lookAt = Time.time + .2f; var p = Game.I.player; var me = p.transform.position; if (!racing) { was = mine; off = 0; return; } var best = 1e9f; var at = was; for (var i = Mathf.Max(0, was - 30); i < Mathf.Min(line.n, was + 60); i++) { var d = Course.Flat(line.p[i], me); if (d < best) { best = d; at = i; } }
            if (best < line.wide[at] / 2 + 20) { was = at; off = 0; told = false; return; } off += .2f; if (off > .8f && !told) { told = true; Game.I.hud.Say("Stay on the route"); Sound.Play("tick", 1); } if (off < 3.4f) return;
            off = 0; told = false; p.Place(line.p[was] + Vector3.up * .5f, Quaternion.LookRotation(line.d[was]), 0); Game.I.hud.Say("Back on the route"); Sound.Play("stamp", .7f);
        }
    }
}
