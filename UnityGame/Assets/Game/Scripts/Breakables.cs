using System.Collections.Generic;
using UnityEngine;
namespace PMW
{
    /// Lamp posts and trees. A nudge makes them shiver; a hard enough hit takes them down, and they are back up when nobody is looking.
    public class Breakables : MonoBehaviour
    {
        class Post { public Transform t; public Collider col; public bool lamp, bin, sign, down; public int layer; public float need, size, shiver, since; public Vector3 at; public Quaternion rest; public Rigidbody rb; public Collider loose; }
        static Breakables I; readonly Dictionary<(int, int), List<Post>> cells = new(); readonly List<Post> busy = new(); static Mesh lampMesh; static Material[] lampMats; const float Cell = 20;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; lampMesh = null; lampMats = null; binMesh = null; }
        static Breakables Me => I ? I : I = new GameObject("Breakables").AddComponent<Breakables>();
        void Add(Post p) { var k = (Mathf.FloorToInt(p.at.x / Cell), Mathf.FloorToInt(p.at.z / Cell)); if (!cells.TryGetValue(k, out var l)) cells[k] = l = new(); l.Add(p); }

        /// A street lamp whose arm reaches out over the road.
        public static void Lamp(Vector3 at, Vector3 arm)
        {
            var c = City.I; if (!lampMesh) { var s = new Sheet(); s.Box(c.PoleMat, new(-.09f, 0, -.09f), new(.09f, 7.5f, .09f)); s.Box(c.PoleMat, new(-.2f, 0, -.2f), new(.2f, .8f, .2f)); s.Box(c.PoleMat, new(-.05f, 7.4f, -.05f), new(.05f, 7.5f, 2.4f)); s.Box(c.PoleMat, new(-.3f, 7.42f, 1.9f), new(.3f, 7.56f, 2.7f)); s.Box(c.lamp, new(-.23f, 7.395f, 1.98f), new(.23f, 7.425f, 2.62f)); lampMesh = s.Mesh(out lampMats); }
            var g = new GameObject("lamp") { layer = 6 }; g.transform.SetParent(Me.transform, false); arm.y = 0; g.transform.SetPositionAndRotation(at, Quaternion.LookRotation(arm)); g.AddComponent<MeshFilter>().sharedMesh = lampMesh; g.AddComponent<MeshRenderer>().sharedMaterials = lampMats; var b = g.AddComponent<BoxCollider>(); b.center = new(0, 2, 0); b.size = new(.26f, 4, .26f);
            Me.Add(new Post { t = g.transform, col = b, lamp = true, need = 4.5f, size = 1, at = at, rest = g.transform.rotation });
        }
        /// A traffic light comes down like any other post. Built where it stands, so its shape is first moved on to its own foot.
        public static void Signal(GameObject g, Vector3 foot)
        {
            var m = g.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; for (var i = 0; i < v.Length; i++) v[i] -= foot; m.vertices = v; m.RecalculateBounds(); g.transform.position = foot; var b = g.AddComponent<BoxCollider>(); b.center = new(0, 2, 0); b.size = new(.24f, 4, .24f); Me.Add(new Post { t = g.transform, col = b, lamp = true, sign = true, layer = g.layer, need = 4.5f, size = 1, at = foot, rest = Quaternion.identity });
        }
        static Mesh binMesh; static Material[] binMats;
        public static void Bin(Vector3 at)
        {
            if (!binMesh) { var s = new Sheet(); s.Box(City.I.PoleMat, new(-.28f, 0, -.28f), new(.28f, .92f, .28f)); s.Box(City.I.PoleMat, new(-.31f, .92f, -.31f), new(.31f, 1, .31f)); binMesh = s.Mesh(out binMats); }
            var g = new GameObject("bin") { layer = 6 }; g.transform.SetParent(Me.transform, false); g.transform.position = at; g.AddComponent<MeshFilter>().sharedMesh = binMesh; g.AddComponent<MeshRenderer>().sharedMaterials = binMats; var b = g.AddComponent<BoxCollider>(); b.center = new(0, .5f, 0); b.size = new(.56f, 1, .56f); Me.Add(new Post { t = g.transform, col = b, lamp = true, bin = true, need = 4, size = 1, at = at, rest = Quaternion.identity });
        }
        /// A street tree with its own model. Some are young enough to go over, some are not.
        public static void Tree(Transform t, float size) { var b = t.gameObject.AddComponent<BoxCollider>(); b.center = new(0, 1.5f / size, 0); b.size = new Vector3(.35f, 3, .35f) / size; Me.Add(new Post { t = t, col = b, need = Need(t.position, size), size = size, at = t.position, rest = t.rotation }); }
        /// The speed, in metres a second, that fells a tree: two in three go somewhere between 55 and 130 km/h, the rest never.
        public static float Need(Vector3 at, float size) { var h = Mathf.Repeat(Mathf.Sin(at.x * 12.9898f + at.z * 78.233f) * 43758.547f, 1); return h > .68f ? 1e9f : 15 + h * 30; }

        /// The heads of the lamp posts still standing round here.
        public static void Lamps(Vector3 p, float reach, List<(Vector3 at, float d)> found) { if (!I) return; int a = Mathf.FloorToInt(p.x / Cell), b = Mathf.FloorToInt(p.z / Cell), n = Mathf.CeilToInt(reach / Cell); for (var i = a - n; i <= a + n; i++) for (var j = b - n; j <= b + n; j++) if (I.cells.TryGetValue((i, j), out var l)) foreach (var s in l) if (s.lamp && !s.bin && !s.sign && !s.down) { var d = Vector3.Distance(s.at, p); if (d < reach) found.Add((s.at + s.rest * Vector3.forward * 2.3f + Vector3.up * 7.3f, d)); } }
        public static bool Nearest(Vector3 p, out Vector3 at, out Vector3 arm) { at = arm = default; var best = 1e9f; foreach (var l in Me.cells.Values) foreach (var s in l) if (s.lamp && !s.bin && !s.sign && !s.down) { var d = (s.at - p).sqrMagnitude; if (d > 400 && d < best) { best = d; at = s.at; arm = s.rest * Vector3.forward; } } return best < 1e8f; }
        /// Is the car about to run into something standing here, and how hard?
        static bool Meets(Vehicle p, Vector3 at, float r, out float hard)
        {
            hard = 0; var v = p.rb.linearVelocity; var to = at - p.rb.position; if (Mathf.Abs(to.y) > 3.5f) return false; to.y = 0; var l = Quaternion.Inverse(p.rb.rotation) * to; var lv = Quaternion.Inverse(p.rb.rotation) * v * (Loose.Exact ? Time.fixedDeltaTime * 1.25f : .035f); float x0 = Mathf.Min(l.x, l.x - lv.x), x1 = Mathf.Max(l.x, l.x - lv.x), z0 = Mathf.Min(l.z, l.z - lv.z), z1 = Mathf.Max(l.z, l.z - lv.z), w = p.spec.width / 2 + r, d = p.spec.length / 2 + r; if (x1 < -w || x0 > w || z1 < -d || z0 > d) return false; if (Loose.Exact) { var near = new Vector2(Mathf.Max(0, Mathf.Max(x0, -x1) - p.spec.width / 2), Mathf.Max(0, Mathf.Max(z0, -z1) - p.spec.length / 2)); /* the corners of a car are round */ if (near.magnitude > r) return false; var nose = Mathf.Min(Mathf.Abs(z0), Mathf.Abs(z1)) - (p.spec.length / 2 - .45f); if (nose > 0 && Mathf.Min(Mathf.Abs(x0), Mathf.Abs(x1)) > p.spec.width / 2 - .45f * nose / .45f + r) return false; }
            v.y = 0; hard = Vector3.Dot(v, to.normalized); if (Mathf.Abs(l.x) < w * .8f) hard = Mathf.Max(hard, Mathf.Abs(Vector3.Dot(v, p.transform.forward)) * (Mathf.Sign(l.z) == Mathf.Sign(p.speed) ? 1 : 0)); return hard > 1;
        }
        void FixedUpdate()
        {
            var g = Game.I; if (!g || !g.player) return; var p = g.player; var me = p.rb.position; int a = Mathf.FloorToInt(me.x / Cell), b = Mathf.FloorToInt(me.z / Cell);
            for (var i = a - 1; i <= a + 1; i++) for (var j = b - 1; j <= b + 1; j++) if (cells.TryGetValue((i, j), out var l)) foreach (var s in l) if (!s.down && Meets(p, s.at, !Loose.Exact ? .22f : s.bin ? .29f : s.lamp ? .13f : .17f, out var hard)) { if (hard > s.need) Fell(p, s, hard); else if (hard > 3 && s.shiver < .05f) { s.shiver = Mathf.Min(1, hard / 12); s.since = Time.time; if (!busy.Contains(s)) busy.Add(s); if (!s.lamp) Fx.Leaves(s.at + Vector3.up * 2.5f, 8); } }
            if (Island.I) Island.I.Strike(p, (Vector3 at, out float hard) => Meets(p, at, .3f, out hard));
        }
        public static float Gap;
        void Fell(Vehicle p, Post s, float hard)
        {
            { var o = Quaternion.Inverse(p.rb.rotation) * (s.at - p.rb.position); Gap = new Vector2(Mathf.Max(0, Mathf.Abs(o.x) - p.spec.width / 2), Mathf.Max(0, Mathf.Abs(o.z) - p.spec.length / 2)).magnitude; }
            var v = p.rb.linearVelocity; s.down = true; s.col.enabled = false; s.t.gameObject.layer = 2; s.rb = s.bin ? Topple(s.t.gameObject, v * 1.7f, hard * 1.6f, Loose.Of("bin").mass, 1, .3f, out s.loose) : Topple(s.t.gameObject, v, hard, s.lamp ? Loose.Of("lamp").mass : Loose.Of("tree").mass, s.lamp ? 7.4f : 5 / s.size, s.lamp ? .12f : .3f / s.size, out s.loose); if (!busy.Contains(s)) busy.Add(s); if (s.bin) { p.rb.linearVelocity *= .98f; Game.I.Shake(.12f); Fx.Sparks(s.at + Vector3.up * .5f, Vector3.up, 6); Sound.Play("bin", .8f, Random.Range(.9f, 1.1f), s.at); Stunts.Broke("BIN", 30); } else Impact(p, s.at, hard, s.lamp); s.loose.sharedMaterial = Loose.Skin(s.bin ? "bin" : s.lamp ? "lamp" : "tree");
        }
        /// What the crash does to the car, and what it looks like.
        public static void Impact(Vehicle p, Vector3 at, float hard, bool lamp)
        {
            var v = p.rb.linearVelocity; p.rb.linearVelocity = v * (lamp ? .96f : .62f); p.rb.angularVelocity += Vector3.up * Random.Range(-.5f, .5f) * (lamp ? .15f : 1); p.health = Mathf.Max(0, p.health - hard * (lamp ? .0005f : .004f)); Game.I.Shake(lamp ? .25f : .85f); var n = -v.normalized + Vector3.up; Sound.Play(lamp ? "lamp" : "tree", .95f, Random.Range(.9f, 1.08f), at); Sound.Hit(at, hard * .6f); if (lamp) Fx.Sparks(at + Vector3.up * .6f, n, 45); else { Fx.Leaves(at + Vector3.up * 3, 70); Fx.Sparks(at + Vector3.up * .4f, n, 6); }
            Stunts.Smash(lamp); Police.Breaker(at + (v.sqrMagnitude > 1 ? v.normalized * 3 : Vector3.zero), lamp ? .5f : .75f, lamp ? "LAMP POST" : "TREE");
        }
        public static Rigidbody Topple(GameObject g, Vector3 v, float hard, float mass, float tall, float thick, out Collider c)
        {
            var k = g.GetComponent<CapsuleCollider>(); if (!k) k = g.AddComponent<CapsuleCollider>(); k.direction = 1; k.height = tall; k.radius = thick; k.center = new(0, tall / 2 + thick, 0); k.enabled = true; c = k;
            var rb = g.GetComponent<Rigidbody>(); if (!rb) rb = g.AddComponent<Rigidbody>(); rb.isKinematic = false; rb.detectCollisions = true; rb.position = g.transform.position; rb.rotation = g.transform.rotation; rb.mass = mass; rb.angularDamping = .7f; rb.linearDamping = .15f; rb.interpolation = RigidbodyInterpolation.Interpolate; v.y = 0; rb.linearVelocity = v * .42f + Vector3.up * Mathf.Min(4.5f, hard * .09f); rb.angularVelocity = Vector3.Cross(Vector3.up, -v.normalized) * Mathf.Min(4, 1 + hard * .06f); return rb;
        }
        internal static void Rest(Rigidbody rb, Collider loose) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; rb.isKinematic = true; rb.detectCollisions = false; loose.enabled = false; }
        void Update()
        {
            for (var n = busy.Count - 1; n >= 0; n--)
            {
                var s = busy[n]; if (!s.down) { var t = Time.time - s.since; s.t.rotation = Quaternion.AngleAxis(Mathf.Sin(t * 26) * s.shiver * 4 * Mathf.Exp(-t * 4), s.rest * Vector3.right) * s.rest; if (t > 1.5f) { s.t.rotation = s.rest; s.shiver = 0; busy.RemoveAt(n); } continue; }
                if (!Game.I.player || (s.at - Game.I.player.transform.position).sqrMagnitude < 300 * 300) continue; Rest(s.rb, s.loose); s.t.SetPositionAndRotation(s.at, s.rest); s.t.gameObject.layer = s.sign ? s.layer : s.lamp ? 6 : 0; s.col.enabled = true; s.down = false; s.shiver = 0; busy.RemoveAt(n);
            }
        }
        public delegate bool Test(Vector3 at, out float hard);
    }
}
