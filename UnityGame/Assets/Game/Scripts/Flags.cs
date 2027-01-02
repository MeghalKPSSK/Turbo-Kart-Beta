using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace PMW
{
    /// Flags that fly in the wind outside the places you visit, and flocks of birds crossing the sky.
    public class Flags : MonoBehaviour
    {
        static Mesh cloth, bird; Material feathers; readonly Matrix4x4[] at = new Matrix4x4[27]; readonly Vector3[] home = new Vector3[3]; readonly float[] turn = new float[3];
        static Mesh Cloth { get { if (cloth) return cloth; const int nx = 14, ny = 5; var v = new List<Vector3>(); var u = new List<Vector2>(); var ix = new List<int>(); for (var i = 0; i <= nx; i++) for (var j = 0; j <= ny; j++) { float a = i / (float)nx, b = j / (float)ny; v.Add(new(a, b - .5f, 0)); u.Add(new(a, b)); if (i < nx && j < ny) { var k = i * (ny + 1) + j; ix.AddRange(new[] { k, k + 1, k + ny + 2, k, k + ny + 2, k + ny + 1 }); } } cloth = new Mesh { name = "flag" }; cloth.SetVertices(v); cloth.SetUVs(0, u); cloth.SetTriangles(ix, 0); cloth.bounds = new Bounds(new(.5f, 0, 0), new(2, 2, 1.5f)); return cloth; } }
        static readonly (Color a, Color b)[] dyes = { (new(.80f, .05f, .32f), new(.95f, .80f, .10f)), (new(.05f, .06f, .09f), new(.90f, .88f, .82f)), (new(.06f, .30f, .55f), new(.92f, .90f, .85f)), (new(.30f, .07f, .55f), new(.92f, .90f, .96f)), (new(.05f, .42f, .33f), new(.95f, .62f, .10f)) }; static readonly Material[] mats = new Material[5];
        static Material Dye(int k) { k %= 5; if (mats[k]) return mats[k]; var m = mats[k] = new Material(Resources.Load<Shader>("Shaders/PMWCloth")) { enableInstancing = true, name = "flag " + k }; m.SetColor("_Color", dyes[k].a); m.SetColor("_Second", dyes[k].b); return m; }
        public static void Fly(Transform under, Vector3 top, float wide, float tall, float yaw, int colour) { var g = new GameObject("flag"); g.transform.SetParent(under, false); g.transform.SetPositionAndRotation(top, Quaternion.Euler(0, yaw, 0)); g.transform.localScale = new Vector3(wide, tall, 1); g.AddComponent<MeshFilter>().sharedMesh = Cloth; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Dye(colour); r.shadowCastingMode = ShadowCastingMode.Off; Reach.Add(g, 0, 420); }
        public static void Begin()
        {
            var me = new GameObject("Flags").AddComponent<Flags>(); me.feathers = new Material(Resources.Load<Shader>("Shaders/PMWCloth")) { enableInstancing = true, name = "birds" }; me.feathers.SetFloat("_Bird", 1); me.feathers.SetColor("_Color", new Color(.10f, .10f, .12f));
            bird = new Mesh { name = "bird" }; bird.SetVertices(new List<Vector3> { new(0, 0, .30f), new(0, 0, -.28f), new(-.42f, 0, .10f), new(.42f, 0, .10f), new(-.95f, 0, -.16f), new(.95f, 0, -.16f), new(-.09f, 0, -.48f), new(.09f, 0, -.48f) }); bird.SetUVs(0, new List<Vector2>(new Vector2[8])); bird.SetTriangles(new[] { 0, 1, 2, 0, 3, 1, 2, 1, 4, 3, 5, 1, 1, 7, 6 }, 0); bird.bounds = new Bounds(Vector3.zero, Vector3.one * 3); for (var k = 0; k < 3; k++) me.turn[k] = k * 2.1f;
        }
        void LateUpdate()
        {
            var cam = Camera.main; if (!cam || Menu.Shopping || Sky.Dark > .6f || Sky.Drops > .4f) return; var c = cam.transform.position; for (var k = 0; k < 3; k++)
            {
                if (home[k] == default || new Vector2(home[k].x - c.x, home[k].z - c.z).sqrMagnitude > 420 * 420) { var a = Random.value * 6.28f; home[k] = new Vector3(c.x + Mathf.Cos(a) * 210, Mathf.Max(c.y, City.Height(c.x, c.z)) + 38 + k * 16, c.z + Mathf.Sin(a) * 210); }
                turn[k] += Time.deltaTime * (.16f - k * .03f); var r = 75f + k * 30; for (var i = 0; i < 9; i++) { var t = turn[k] - (i + 1) / 2 * .035f; var off = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 2.3f; var q = r + off; var p = home[k] + new Vector3(Mathf.Cos(t) * q, Mathf.Sin(t * 2.3f + i) * 2, Mathf.Sin(t) * q * .7f); at[k * 9 + i] = Matrix4x4.TRS(p, Quaternion.LookRotation(new Vector3(-Mathf.Sin(t), 0, Mathf.Cos(t) * .7f)) * Quaternion.Euler(0, 0, 16), Vector3.one * (1.1f + i % 3 * .1f)); }
            }
            var rp = new RenderParams(feathers) { camera = cam, shadowCastingMode = ShadowCastingMode.Off, worldBounds = new Bounds(c, Vector3.one * 1400), renderingLayerMask = 1 }; Graphics.RenderMeshInstanced(rp, bird, 0, at, 27);
        }
    }
    public partial class Island
    {
        /// A tall pole with a flag at the mouth of every place with a yard.
        void Colours() { Flags.Begin(); Loose.Begin(); var s = new Sheet(); var root = new GameObject("Flagpoles").transform; root.SetParent(transform, false); var k = 0; foreach (var t in Sites) { var h = YardOf(t); k++; if (h <= 0 || t.kind is "safe" or "fuel") continue; var f = Quaternion.Euler(0, t.turn, 0) * Vector3.forward; var r = new Vector3(f.z, 0, -f.x); foreach (var q in new[] { -1, 1 }) { var p = new Vector3(t.x, t.y, t.z) + r * (q * (h - 1.2f)) + f * (h - 1.5f); if (Clear(p.x, p.z) < 1.5f) continue; p.y = Mathf.Max(t.y, Height(p.x, p.z)); var one = new Sheet(); Drum(one, white, p + Vector3.down * .3f, .07f, 9.3f); Drum(one, city.yellow, p + Vector3.up * 9, .12f, .16f); Drum(one, city.kerb, p + Vector3.down * .3f, .28f, .6f); Reach.Add(one.Build("flagpole", root), 420, 0); Flags.Fly(root, p + Vector3.up * 8.1f, 2.7f, 1.6f, 35, k + (q > 0 ? 2 : 0)); } } }
    }
}
