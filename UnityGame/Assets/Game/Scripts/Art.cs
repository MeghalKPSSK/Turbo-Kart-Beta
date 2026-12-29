using System; using System.Collections.Generic; using System.Text; using UnityEngine;
namespace PMW
{
    /// Materials and models. Models come from Blender through tools/unity/export_models.py.
    public static class Art
    {
        [Serializable] class MatInfo { public string name, map; public float[] color; public float metal, rough; public bool cut; }
        [Serializable] class Part { public string name, wheel; public float[] pivot; public int verts, indices; public int[] subs; }
        [Serializable] class Header { public Part[] parts; public MatInfo[] materials; }
        public class ModelPart { public Mesh mesh; public Material[] materials; public string name, wheel; public Vector3 pivot; }
        public class Model { public List<ModelPart> parts = new(); }

        static readonly Dictionary<string, Model> models = new(); static readonly Dictionary<string, Material> materials = new(); static Shader lit;
        public static Shader Lit => lit ? lit : lit = Resources.Load<Shader>("Shaders/PMWLit");
        public static Texture2D Tex(string n) => Resources.Load<Texture2D>("Textures/" + n);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { models.Clear(); materials.Clear(); lit = null; }

        public static Material Plain(string key, Color c, float smooth = .4f, float metal = 0, float emit = 0)
        {
            if (materials.TryGetValue(key, out var m)) return m;
            m = new Material(Lit) { name = key, enableInstancing = true }; m.SetColor("_Color", c); m.SetFloat("_Smooth", smooth); m.SetFloat("_Metal", metal);
            if (emit > 0) m.SetColor("_Emit", new Color(c.r, c.g, c.b, -emit)); return materials[key] = m;
        }
        public static Material Surface(string set, Color tint, float scale, float smooth, float bump = 1, float macro = 0, float wet = 0)
        {
            var key = set + tint; if (materials.TryGetValue(key, out var m)) return m;
            m = new Material(Lit) { name = key, enableInstancing = true }; m.SetTexture("_MainTex", Tex(set + "_diff")); m.SetTexture("_Bump", Tex(set + "_nor_gl")); m.SetFloat("_BumpAmount", bump);
            m.SetColor("_Color", tint); m.SetFloat("_Scale", scale); m.SetFloat("_Smooth", smooth); m.SetFloat("_Macro", macro); m.SetFloat("_Wet", wet); return materials[key] = m;
        }
        public static Material Front(string name, float glow)
        {
            if (materials.TryGetValue(name, out var m)) return m;
            m = new Material(Lit) { name = name, enableInstancing = true }; m.SetTexture("_MainTex", Tex(name)); m.SetTexture("_Glow", Tex(name + "_glow")); m.SetFloat("_UseAlpha", 1); if (name.StartsWith("f_")) { m.SetTexture("_Bump", Tex(name + "_nor_gl")); m.SetFloat("_BumpAmount", .9f); m.SetTexture("_Height", Tex(name + "_h")); m.SetFloat("_Parallax", .2f); } m.SetColor("_Emit", new Color(1, 1, 1, glow)); return materials[name] = m;
        }

        public static Model Load(string id)
        {
            if (models.TryGetValue(id, out var model)) return model;
            var data = Resources.Load<TextAsset>("Models/" + id).bytes; var cut = Array.IndexOf(data, (byte)'\n'); var head = JsonUtility.FromJson<Header>(Encoding.UTF8.GetString(data, 0, cut)); var at = cut + 1; model = new Model();
            foreach (var p in head.parts)
            {
                var f = new float[p.verts * 10]; Buffer.BlockCopy(data, at, f, 0, f.Length * 4); at += f.Length * 4; var ix = new int[p.indices]; Buffer.BlockCopy(data, at, ix, 0, ix.Length * 4); at += ix.Length * 4; for (var i = 0; i < ix.Length; i += 3) (ix[i + 1], ix[i + 2]) = (ix[i + 2], ix[i + 1]); // Unity's front faces turn the other way
                Vector3[] v = new Vector3[p.verts], n = new Vector3[p.verts]; Vector2[] a = new Vector2[p.verts], b = new Vector2[p.verts];
                for (int i = 0, k = 0; i < p.verts; i++, k += 10) { v[i] = new Vector3(f[k], f[k + 1], f[k + 2]); n[i] = new Vector3(f[k + 3], f[k + 4], f[k + 5]); a[i] = new Vector2(f[k + 6], f[k + 7]); b[i] = new Vector2(f[k + 8], f[k + 9]); }
                var mesh = new Mesh { name = id + "/" + p.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, normals = n, uv = a, uv2 = b, subMeshCount = p.subs.Length / 2 }; var mats = new Material[p.subs.Length / 2]; var start = 0;
                for (var s = 0; s < mats.Length; s++) { var count = p.subs[s * 2 + 1]; mesh.SetTriangles(ix, start, count, s); start += count; mats[s] = For(id, head.materials[p.subs[s * 2]]); }
                mesh.RecalculateBounds(); model.parts.Add(new ModelPart { mesh = mesh, materials = mats, name = p.name, wheel = p.wheel, pivot = new Vector3(p.pivot[0], p.pivot[1], p.pivot[2]) });
            }
            return models[id] = model;
        }
        static Material For(string id, MatInfo i)
        {
            var key = id + ":" + i.name + i.map; if (materials.TryGetValue(key, out var m)) return m; m = new Material(Lit) { name = key, enableInstancing = true };
            if (i.name == "CarBody") { m.SetFloat("_Kind", 1); m.SetTexture("_MainTex", Tex(id)); m.SetTexture("_Glow", Tex(id + "_glow")); m.SetFloat("_Tail", 1); m.SetFloat("_Head", 2.5f); }
            else if (i.map != "") { m.SetTexture("_MainTex", Tex(i.map)); m.SetFloat("_Smooth", .15f); if (i.map.Contains("leaves") || i.map.Contains("branches")) { m.SetFloat("_Cut", .4f); m.SetFloat("_Cull", 0); m.SetColor("_Color", new Color(1.1f, 1.02f, .78f)); } }
            else
            {
                var c = new Color(i.color[0], i.color[1], i.color[2]).gamma; m.SetColor("_Color", c); m.SetFloat("_Metal", i.metal); m.SetFloat("_Smooth", 1 - i.rough);
                if (i.name == "Lamp_Head") m.SetColor("_Emit", new Color(1, .94f, .82f, -3)); if (i.name == "Lamp_Tail") m.SetColor("_Emit", new Color(1, .04f, .02f, -2));
            }
            return materials[key] = m;
        }

        /// A model as game objects. Wheels hang from their own pivots so they can steer and spin.
        public static GameObject Build(string id, Transform parent, List<Transform> wheels = null, Material body = null, int layer = 0)
        {
            var root = new GameObject(id) { layer = layer }; root.transform.SetParent(parent, false);
            foreach (var p in Load(id).parts)
            {
                var at = root.transform; var go = new GameObject(p.name) { layer = layer };
                if (p.wheel != "") { var pivot = new GameObject(p.wheel).transform; pivot.SetParent(root.transform, false); pivot.localPosition = p.pivot; at = pivot; wheels?.Add(pivot); }
                go.transform.SetParent(at, false); go.AddComponent<MeshFilter>().sharedMesh = p.mesh; var mats = (Material[])p.materials.Clone(); if (body) for (var k = 0; k < mats.Length; k++) if (mats[k].name.Contains(":CarBody") || mats[k].name.Contains(":VehiclePaint")) mats[k] = body;
                go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            }
            return root;
        }
        public static Material Body(string id, Color paint, Color? second = null, int livery = 0, float matte = 0)
        {
            Material source = null; foreach (var p in Load(id).parts) foreach (var m in p.materials) if (m.name.Contains(":CarBody") || m.name.Contains(":VehiclePaint")) source = m;
            var b = new Material(source); b.SetColor("_Paint", paint); if (!source.name.Contains("CarBody")) b.SetColor("_Color", paint); b.SetColor("_Paint2", second ?? Color.white); b.SetFloat("_Livery", livery); b.SetFloat("_Matte", matte); return b;
        }
    }

    /// Collects quads and triangles by material and turns them into one mesh.
    public class Sheet
    {
        readonly List<Vector3> v = new(), n = new(); readonly List<Vector2> t = new(); readonly Dictionary<Material, List<int>> sub = new();
        List<int> Of(Material m) { if (!sub.TryGetValue(m, out var l)) sub[m] = l = new List<int>(); return l; }
        public int Vertex(Vector3 p, Vector3 normal, Vector2 uv) { v.Add(p); n.Add(normal); t.Add(uv); return v.Count - 1; }
        public void Tri(Material m, int a, int b, int c) { var l = Of(m); l.Add(a); l.Add(b); l.Add(c); }
        /// The same, turned whichever way its corners' normals say is out.
        public void Out(Material m, int a, int b, int c) { if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), n[a] + n[b] + n[c]) < 0) Tri(m, a, c, b); else Tri(m, a, b, c); }
        /// Corners in clockwise order as seen from outside.
        public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        { var no = Vector3.Cross(b - a, c - a).normalized; int i = Vertex(a, no, ua), j = Vertex(b, no, ub), k = Vertex(c, no, uc), l = Vertex(d, no, ud); Tri(m, i, j, k); Tri(m, i, k, l); }
        public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Quad(m, a, b, c, d, new(0, 0), new(0, 1), new(1, 1), new(1, 0));
        public void Box(Material m, Vector3 lo, Vector3 hi, float scale = .25f, bool top = true)
        {
            Vector3 P(float x, float y, float z) => new(x, y, z); float w = (hi.x - lo.x) * scale, h = (hi.y - lo.y) * scale, d = (hi.z - lo.z) * scale;
            Quad(m, P(lo.x, lo.y, lo.z), P(lo.x, hi.y, lo.z), P(hi.x, hi.y, lo.z), P(hi.x, lo.y, lo.z), new(0, 0), new(0, h), new(w, h), new(w, 0)); Quad(m, P(hi.x, lo.y, hi.z), P(hi.x, hi.y, hi.z), P(lo.x, hi.y, hi.z), P(lo.x, lo.y, hi.z), new(0, 0), new(0, h), new(w, h), new(w, 0));
            Quad(m, P(lo.x, lo.y, hi.z), P(lo.x, hi.y, hi.z), P(lo.x, hi.y, lo.z), P(lo.x, lo.y, lo.z), new(0, 0), new(0, h), new(d, h), new(d, 0)); Quad(m, P(hi.x, lo.y, lo.z), P(hi.x, hi.y, lo.z), P(hi.x, hi.y, hi.z), P(hi.x, lo.y, hi.z), new(0, 0), new(0, h), new(d, h), new(d, 0));
            if (top) Quad(m, P(lo.x, hi.y, lo.z), P(lo.x, hi.y, hi.z), P(hi.x, hi.y, hi.z), P(hi.x, hi.y, lo.z), new(0, 0), new(0, d), new(w, d), new(w, 0));
        }
        public bool Empty => v.Count == 0;
        public Mesh Mesh(out Material[] mats)
        {
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, t); m.subMeshCount = sub.Count; mats = new Material[sub.Count]; var i = 0;
            foreach (var (k, l) in sub) { mats[i] = k; m.SetTriangles(l, i++); } m.RecalculateBounds(); return m;
        }
        public GameObject Build(string name, Transform parent, bool shadows = true)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = Mesh(out var mats); var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = mats;
            if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return go;
        }
    }
}
