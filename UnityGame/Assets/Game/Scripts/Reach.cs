using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// How far each thing is worth drawing. Close by it is itself; further off a whole block becomes one plain shape in its own average colours, drawn in one go; beyond that it is not drawn at all.
    public class Reach : MonoBehaviour
    {
        class Thing { public Renderer near, far; public Bounds box; public float plain, end; public int state = -1; }
        static Reach me; readonly List<Thing> all = new(); int at; static Material flat; static readonly Dictionary<Material, Color> mean = new(); static Texture2D dot; float spent;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { me = null; flat = null; mean.Clear(); }
        static Reach I { get { if (!me) me = new GameObject("Reach").AddComponent<Reach>(); return me; } }
        /// plain: where the simple shape takes over (0: never). end: where it stops being drawn (0: never).
        public static void Add(GameObject g, float plain, float end) { if (g && g.TryGetComponent<Renderer>(out var r)) I.all.Add(new Thing { near = r, box = r.bounds, plain = plain, end = end }); }
        /// Everything under here except what has its own rule.
        public static void Under(Transform root, float plain, float end, string except = null) { foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true)) if (r.name != except) I.all.Add(new Thing { near = r, box = r.bounds, plain = plain, end = end }); }
        void Update()
        {
            var c = Camera.main; if (!c || all.Count == 0) return; var p = c.transform.position; var n = Mathf.Min(all.Count, state0 ? all.Count : Mathf.Max(60, all.Count / 12)); state0 = false; spent = 0;
            while (n-- > 0)
            {
                if (at >= all.Count) at = 0; var t = all[at]; if (!t.near) { if (t.far) Destroy(t.far.gameObject); all[at] = all[^1]; all.RemoveAt(all.Count - 1); if (all.Count == 0) return; continue; } at++;
                var d = Mathf.Sqrt(t.box.SqrDistance(p)); var slack = t.state <= 0 ? 1 : .93f; var s = t.end > 0 && d > t.end * (t.state == 2 ? .93f : 1) ? 2 : t.plain > 0 && d > t.plain * slack ? 1 : 0; if (s == t.state) continue;
                if (s == 1 && !t.far) { if (spent > .0015f) continue; var began = Time.realtimeSinceStartup; t.far = Plain(t.near); spent += Time.realtimeSinceStartup - began; if (!t.far) { t.plain = 0; continue; } }
                t.state = s; t.near.enabled = s == 0; if (t.far) t.far.enabled = s == 1;
            }
        }
        bool state0 = true;
        static Renderer Plain(Renderer r)
        {
            if (!r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh || !f.sharedMesh.isReadable) return null; var m = f.sharedMesh; var mats = r.sharedMaterials; var col = m.colors; if (col.Length != m.vertexCount) { col = new Color[m.vertexCount]; System.Array.Fill(col, Color.white); } var ix = new List<int>(); var done = new bool[col.Length];
            for (var k = 0; k < m.subMeshCount && k < mats.Length; k++) { var q = m.GetIndices(k); var c = Mean(mats[k]); foreach (var i in q) { if (done[i]) continue; done[i] = true; col[i] = new Color(col[i].r * c.r, col[i].g * c.g, col[i].b * c.b, 1); } ix.AddRange(q); }
#if UNITY_EDITOR
            { var sum = Vector3.zero; foreach (var q in col) sum += new Vector3(q.r, q.g, q.b); sum /= Mathf.Max(1, col.Length); if (sum.y > .5f || float.IsNaN(sum.y)) { var say = ""; for (var k = 0; k < mats.Length && k < 8; k++) say += $" {(mats[k] ? mats[k].name : "none")}={(mats[k] ? Mean(mats[k]) : Color.clear)}"; Debug.Log($"[reach] pale {r.name} {sum} {m.vertexCount} vertices{say}"); } }
#endif
            var o = new Mesh { name = m.name + " plain", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; o.SetVertices(m.vertices); o.SetNormals(m.normals); o.SetColors(col); o.SetTriangles(ix, 0); o.RecalculateBounds(); o.UploadMeshData(true);
            if (!flat) { flat = new Material(Art.Lit) { name = "plain", enableInstancing = true }; flat.SetTexture("_MainTex", Texture2D.whiteTexture); flat.SetColor("_Color", Color.white); flat.SetFloat("_Smooth", .25f); flat.SetFloat("_Metal", 0); }
            var g = new GameObject(r.name + " plain") { layer = r.gameObject.layer }; g.transform.SetParent(r.transform, false); g.AddComponent<MeshFilter>().sharedMesh = o; var w = g.AddComponent<MeshRenderer>(); w.sharedMaterial = flat; w.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return w;
        }
        /// What colour a surface is from far away.
        static Color Mean(Material m)
        {
            if (!m) return Color.gray; if (mean.TryGetValue(m, out var c)) return c; c = Color.white; var t = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            if (t) { var rt = RenderTexture.GetTemporary(1, 1, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear); var was = RenderTexture.active; Graphics.Blit(t, rt); RenderTexture.active = rt; if (!dot) dot = new Texture2D(1, 1, TextureFormat.RGBAFloat, false, true); dot.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); dot.Apply(); c = dot.GetPixel(0, 0); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); }
            if (m.HasProperty("_Color")) c *= m.GetColor("_Color").linear; return mean[m] = c;
        }
    }
}
namespace PMW
{
    /// Police and rivals: beyond 55 m the whole car is one light shape wearing the same paint.
    public class Distant : MonoBehaviour
    {
        Vehicle car; MeshRenderer[] near; GameObject far; Material coat, body; bool away; float next;
        public static void Make(Vehicle v, string model, Transform visual, Material body)
        {
            if (!Art.Has("far_" + model)) return; var d = v.gameObject.AddComponent<Distant>(); d.car = v; d.body = body; d.near = visual.GetComponentsInChildren<MeshRenderer>(true); var p = Art.Load("far_" + model).parts[0]; d.far = new GameObject("far") { layer = 9 }; d.far.transform.SetParent(v.transform, false); d.far.AddComponent<MeshFilter>().sharedMesh = p.mesh;
            var mats = (Material[])p.materials.Clone(); for (var i = 0; i < mats.Length; i++) if (mats[i].name.Contains(":CarBody")) { d.coat = new Material(body); d.coat.SetTexture("_MainTex", mats[i].GetTexture("_MainTex")); d.coat.SetTexture("_Glow", mats[i].GetTexture("_Glow")); mats[i] = d.coat; } d.far.AddComponent<MeshRenderer>().sharedMaterials = mats; d.far.SetActive(false); d.next = Time.time + Random.value * .3f;
        }
        void LateUpdate()
        {
            if (Time.time < next) return; next = Time.time + .25f; var c = Camera.main; if (!c) return; var reach = away ? 50f : 55f; var want = (c.transform.position - transform.position).sqrMagnitude > reach * reach && car.Damage < .05f;
            if (away && coat) { coat.SetFloat("_Tail", body.GetFloat("_Tail")); coat.SetFloat("_Dirt", body.GetFloat("_Dirt")); } if (want == away) return; away = want; far.SetActive(want); foreach (var r in near) if (r) r.forceRenderingOff = want;
        }
        void OnDestroy() { if (coat) Destroy(coat); }
    }
}
