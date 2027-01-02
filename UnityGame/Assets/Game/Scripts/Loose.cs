using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// Things that stand about and can be driven into: each with a body of its own true shape, its own weight, slide and bounce. Nothing moves until it is touched.
    public class Loose : MonoBehaviour
    {
        public struct Stuff { public float mass, slide, bounce, drag; } public const int Layer = 14; public static bool Exact = true; static Loose I;
        static readonly Dictionary<string, Stuff> table = new()
        {   //                         kilograms    friction      bounce        turning down
            ["cone"] = new() { mass = 3.2f, slide = .75f, bounce = .28f, drag = .25f }, ["box"] = new() { mass = 14, slide = .55f, bounce = .05f, drag = .2f }, ["tyre"] = new() { mass = 9, slide = .95f, bounce = .58f, drag = .15f }, ["drum"] = new() { mass = 26, slide = .42f, bounce = .18f, drag = .1f },
            ["barrier"] = new() { mass = 38, slide = .62f, bounce = .08f, drag = .2f }, ["bin"] = new() { mass = 18, slide = .5f, bounce = .22f, drag = .15f }, ["lamp"] = new() { mass = 90, slide = .5f, bounce = .1f, drag = .7f }, ["tree"] = new() { mass = 260, slide = .8f, bounce = .02f, drag = .7f },
        };
        static readonly Dictionary<string, PhysicsMaterial> skins = new(); static readonly Dictionary<string, (Mesh mesh, Material[] mats)> shapes = new(); sealed class Heap { public Vector3 at; public float yaw; public int kind; public GameObject up; } readonly List<Heap> heaps = new(); float lookAt;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; skins.Clear(); shapes.Clear(); Exact = true; }
        public static Stuff Of(string kind) => table[kind];
        public static PhysicsMaterial Skin(string kind) { if (skins.TryGetValue(kind, out var m) && m) return m; var s = table[kind]; return skins[kind] = new PhysicsMaterial(kind) { dynamicFriction = s.slide, staticFriction = s.slide * 1.15f, bounciness = s.bounce, frictionCombine = PhysicsMaterialCombine.Average, bounceCombine = PhysicsMaterialCombine.Maximum }; }
        /// A heap in the yard of every garage, dealer, pump and port, put up when you come near.
        public static void Begin() { I = new GameObject("Loose").AddComponent<Loose>(); var n = 0; foreach (var t in Island.Sites) { if (t.kind is not ("garage" or "port" or "cars" or "bikes" or "fuel" or "police")) continue; var h = Island.Yard(t); if (h <= 6) continue; var f = Quaternion.Euler(0, t.turn, 0) * Vector3.forward; var r = new Vector3(f.z, 0, -f.x); foreach (var q in new[] { -1, 1 }) I.heaps.Add(new Heap { at = new Vector3(t.x, t.y, t.z) + r * (q * (h - 3.4f)) + f * (h * .35f), yaw = t.turn, kind = n++ }); } }
        void Update()
        {
            if (Time.time < lookAt || !Game.I || !Game.I.player) return; lookAt = Time.time + .5f; var me = Game.I.player.transform.position;
            foreach (var h in heaps) { var d = (h.at - me).sqrMagnitude; if (!h.up && d < 110 * 110) h.up = Heave(h); else if (h.up && d > 190 * 190) { Destroy(h.up); h.up = null; } }
        }
        static GameObject Heave(Heap h)
        {
            var g = new GameObject("heap"); var turn = Quaternion.Euler(0, h.yaw, 0); void Put(string kind, float x, float y, float z, float yaw = 0) { var p = h.at + turn * new Vector3(x, 0, z); if (!Physics.Raycast(p + Vector3.up * 3, Vector3.down, out var hit, 8, ~(1 << 2 | 1 << 8 | 1 << 9 | 1 << Layer), QueryTriggerInteraction.Ignore)) return; One(kind, hit.point + Vector3.up * (y + .01f), turn * Quaternion.Euler(0, yaw, 0), g.transform); }
            switch (h.kind % 4)
            {
                case 0: for (var k = 0; k < 4; k++) Put("cone", k * 1.5f - 2.2f, 0, -2.5f); for (var k = 0; k < 3; k++) Put("tyre", 0, k * .215f, 0); Put("tyre", .75f, 0, .1f); Put("tyre", .78f, .215f, .08f); break;
                case 1: Put("drum", 0, 0, 0); Put("drum", .68f, 0, .08f); Put("drum", .3f, 0, .64f); Put("box", -1.3f, 0, .2f, 8); Put("box", -1.25f, .525f, .22f, 20); Put("box", -1.95f, 0, .1f, -6); break;
                case 2: Put("barrier", -1.1f, 0, 0); Put("barrier", 1.1f, 0, .05f, 4); Put("cone", -2.7f, 0, 0); Put("cone", 2.7f, 0, 0); Put("cone", 0, 0, -1.4f); break;
                default: for (var k = 0; k < 3; k++) Put("box", k * .62f - .6f, 0, 0, k * 5); Put("box", -.3f, .525f, 0, 4); Put("box", .33f, .525f, .03f, -3); Put("box", 0, 1.05f, 0, 12); Put("tyre", 1.9f, 0, 0); Put("cone", -1.9f, 0, .4f); break;
            }
            return g;
        }
        static void One(string kind, Vector3 at, Quaternion turn, Transform under)
        {
            var (mesh, mats) = Shape(kind); var g = new GameObject(kind) { layer = Layer }; g.transform.SetParent(under, false); g.transform.SetPositionAndRotation(at, turn); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterials = mats; var s = table[kind]; var skin = Skin(kind);
            BoxCollider Box(Vector3 mid, Vector3 size) { var b = g.AddComponent<BoxCollider>(); b.center = mid; b.size = size; b.sharedMaterial = skin; return b; }
            if (kind == "box") Box(new(0, .26f, 0), new(.58f, .52f, .58f)); else if (kind == "barrier") { Box(new(0, .78f, 0), new(1.9f, .36f, .06f)); foreach (var q in new[] { -.78f, .78f }) { Box(new(q, .48f, 0), new(.06f, .96f, .06f)); Box(new(q, .03f, 0), new(.08f, .06f, .62f)); } }
            else { var c = g.AddComponent<MeshCollider>(); c.sharedMesh = mesh; c.convex = true; c.sharedMaterial = skin; }      // the hull of what you see
            var rb = g.AddComponent<Rigidbody>(); rb.mass = s.mass; rb.linearDamping = .05f; rb.angularDamping = s.drag; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; rb.maxAngularVelocity = 30; rb.Sleep();
        }
        static (Mesh, Material[]) Shape(string kind)
        {
            if (shapes.TryGetValue(kind, out var q) && q.mesh) return q; var s = new Sheet(); Material M(string n, Color c, float shine = .35f) => Art.Plain("loose " + n, c, shine);
            void Turned(Material m, float[] r, float[] y, int n = 16) { for (var k = 0; k + 1 < r.Length; k++) for (var i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 P(float t, int e) => new(Mathf.Cos(t) * r[e], y[e], Mathf.Sin(t) * r[e]); s.Quad(m, P(a, k), P(a, k + 1), P(b, k + 1), P(b, k)); } }
            switch (kind)
            {
                case "cone": { var o = M("orange", new Color(.85f, .17f, .02f)); var w = M("white", new Color(.82f, .82f, .80f)); s.Box(M("black", new Color(.03f, .03f, .03f)), new(-.19f, 0, -.19f), new(.19f, .035f, .19f)); Turned(o, new[] { .145f, .112f }, new[] { .035f, .22f }); Turned(w, new[] { .112f, .085f }, new[] { .22f, .36f }); Turned(o, new[] { .085f, .030f, 0 }, new[] { .36f, .68f, .68f }); break; }
                case "box": { var c = M("card", new Color(.42f, .28f, .15f), .1f); s.Box(c, new(-.29f, 0, -.29f), new(.29f, .52f, .29f)); s.Box(M("strap", new Color(.68f, .56f, .36f), .4f), new(-.04f, -.001f, -.292f), new(.04f, .522f, .292f)); break; }
                case "tyre": Turned(M("rubber", new Color(.025f, .025f, .028f), .3f), new[] { .19f, .30f, .335f, .335f, .30f, .19f, .175f, .19f }, new[] { .005f, 0, .03f, .18f, .21f, .205f, .105f, .005f }, 20); break;
                case "drum": { var b = M("drum", new Color(.05f, .16f, .34f), .55f); Turned(b, new[] { 0, .285f, .285f, .297f, .297f, .285f, .285f, .297f, .297f, .285f, .285f, 0 }, new[] { 0f, 0, .29f, .295f, .315f, .32f, .56f, .565f, .585f, .59f, .88f, .88f }, 18); break; }
                default: { var w = M("white", new Color(.82f, .82f, .80f)); var r = M("red", new Color(.66f, .03f, .03f)); for (var k = 0; k < 6; k++) s.Box(k % 2 == 0 ? r : w, new(-.95f + k * .3167f, .60f, -.03f), new(-.95f + (k + 1) * .3167f, .96f, .03f)); var leg = M("leg", new Color(.25f, .26f, .28f), .5f); foreach (var x in new[] { -.78f, .78f }) { s.Box(leg, new(x - .03f, 0, -.029f), new(x + .03f, .60f, .029f)); s.Box(leg, new(x - .04f, 0, -.31f), new(x + .04f, .06f, .31f)); } break; }
            }
            var mesh = s.Mesh(out var mats); return shapes[kind] = (mesh, mats);
        }
        #if UNITY_EDITOR
        public static Vector3 Heap_(int n, out Vector3 f) { var h = I.heaps.Find(q => q.kind % 4 == n); f = Quaternion.Euler(0, h.yaw, 0) * Vector3.forward; return h.at; } public static Transform Up(int n) { var h = I.heaps.Find(q => q.kind % 4 == n); return h.up ? h.up.transform : null; }
#endif
        public static float Touched; static float heard; public static void Knocked(Collision c) { Touched = Time.time; var v = c.relativeVelocity.magnitude; if (v < 1.5f || Time.time < heard) return; heard = Time.time + .07f; var n = c.rigidbody.name; Sound.Play(n is "drum" ? "bin" : n is "box" or "tyre" ? "tree" : "bin", Mathf.Clamp01(.15f + v * .03f), n == "cone" ? 1.5f : n == "tyre" ? .7f : n == "box" ? 1.3f : .9f, c.GetContact(0).point); if (v > 9) Stunts.Broke(n.ToUpperInvariant(), 10); }
    }
    public partial class Island { public static float Yard(Site t) => YardOf(t); }
}
