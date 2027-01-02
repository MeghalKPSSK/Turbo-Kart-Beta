using System; using System.Collections.Generic; using System.Text; using UnityEngine;
namespace PMW
{
    /// Materials and models. Models come from Blender through tools/unity/export_models.py.
    public static class Art
    {
        [Serializable, UnityEngine.Scripting.Preserve] class MatInfo { [UnityEngine.Scripting.Preserve] public string name, map; [UnityEngine.Scripting.Preserve] public float[] color; [UnityEngine.Scripting.Preserve] public float metal, rough; [UnityEngine.Scripting.Preserve] public bool cut; }
        [Serializable, UnityEngine.Scripting.Preserve] class Part { [UnityEngine.Scripting.Preserve] public string name, wheel; [UnityEngine.Scripting.Preserve] public float[] pivot; [UnityEngine.Scripting.Preserve] public int verts, indices; [UnityEngine.Scripting.Preserve] public int[] subs; [UnityEngine.Scripting.Preserve] public bool skin; }
        [Serializable, UnityEngine.Scripting.Preserve] class Joint { [UnityEngine.Scripting.Preserve] public string name; [UnityEngine.Scripting.Preserve] public float[] at; }
        [Serializable, UnityEngine.Scripting.Preserve] class Header { [UnityEngine.Scripting.Preserve] public Part[] parts; [UnityEngine.Scripting.Preserve] public MatInfo[] materials; [UnityEngine.Scripting.Preserve] public Joint[] bones; }
        public class ModelPart { public Mesh mesh; public Material[] materials; public string name, wheel; public Vector3 pivot; public BoneWeight[] weights; }
        public class Model { public List<ModelPart> parts = new(); public Dictionary<string, Vector3> places = new(); public List<Vector3> joints = new(); }

        static readonly Dictionary<string, Model> models = new(); static readonly Dictionary<string, Material> materials = new(); static Shader lit;
        public static Shader Lit => lit ? lit : lit = Resources.Load<Shader>("Shaders/PMWLit");
        /// Every texture, sharpened once on first load: full anisotropic filtering, trilinear mips, and a -0.5 mip bias so detail holds a step further away instead of going soft/toy-like. (ImportRules sets the same for future imports; this covers textures already imported.)
        public static Texture2D Tex(string n) { var t = Resources.Load<Texture2D>("Textures/" + n); if (t && t.anisoLevel < 16) { t.anisoLevel = 16; t.filterMode = FilterMode.Trilinear; t.mipMapBias = -.5f; } return t; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { models.Clear(); materials.Clear(); lit = null; red = null; }

        public static Material Plain(string key, Color c, float smooth = .4f, float metal = 0, float emit = 0)
        {
            key = key + c + smooth + metal + emit; if (materials.TryGetValue(key, out var m)) return m;
            m = new Material(Lit) { name = key, enableInstancing = true }; m.SetColor("_Color", c); m.SetFloat("_Smooth", smooth); m.SetFloat("_Metal", metal);
            if (emit > 0) m.SetColor("_Emit", new Color(c.r, c.g, c.b, -emit)); return materials[key] = m;
        }
        public static Material Surface(string set, Color tint, float scale, float smooth, float bump = 1, float macro = 0, float wet = 0)
        {
            var key = set + tint + scale + smooth + bump + macro + wet; if (materials.TryGetValue(key, out var m)) return m;
            m = new Material(Lit) { name = key, enableInstancing = true }; m.SetTexture("_MainTex", Tex(set + "_diff")); m.SetTexture("_Bump", Tex(set + "_nor_gl")); m.SetFloat("_BumpAmount", bump);
            m.SetColor("_Color", tint); m.SetFloat("_Scale", scale); m.SetFloat("_Smooth", smooth); m.SetFloat("_Macro", macro); m.SetFloat("_Wet", wet); return materials[key] = m;
        }
        public static Material Front(string name, float glow, Color? tint = null)
        {
            var key = name + glow + tint; if (materials.TryGetValue(key, out var m)) return m;
            // PBR facade: roughness/metal by type, normal + parallax depth, macro noise variation so repeats don't read as wallpaper.
            m = new Material(Lit) { name = key, enableInstancing = true }; m.SetTexture("_MainTex", Tex(name)); m.SetTexture("_Glow", Tex(name + "_glow")); m.SetFloat("_UseAlpha", 1); m.EnableKeyword("_COAT"); if (tint.HasValue) m.SetColor("_Color", tint.Value);
            m.SetFloat("_Smooth", name.Contains("glass") ? .94f : name.Contains("office") ? .66f : .42f); m.SetFloat("_Metal", name.Contains("glass") ? .35f : .06f); m.SetFloat("_Macro", .55f); if (name.StartsWith("f_")) m.SetFloat("_Facade", 1);
            if (name.StartsWith("f_")) { m.SetTexture("_Bump", Tex(name + "_nor_gl")); m.SetFloat("_BumpAmount", 1.6f); m.SetTexture("_Height", Tex(name + "_h")); m.SetFloat("_Parallax", .7f); } m.SetColor("_Emit", new Color(1, 1, 1, glow)); return materials[key] = m;
        }

        public static Model Load(string id)
        {
            if (models.TryGetValue(id, out var model)) return model;
            var data = Resources.Load<TextAsset>("Models/" + id).bytes; var cut = Array.IndexOf(data, (byte)'\n'); var head = JsonUtility.FromJson<Header>(Encoding.UTF8.GetString(data, 0, cut)); var at = cut + 1; model = new Model(); if (head.bones != null) foreach (var j in head.bones) { var q = new Vector3(j.at[0], j.at[1], j.at[2]); model.places[j.name] = q; model.joints.Add(q); }
            foreach (var p in head.parts)
            {
                var f = new float[p.verts * 10]; Buffer.BlockCopy(data, at, f, 0, f.Length * 4); at += f.Length * 4; var ix = new int[p.indices]; Buffer.BlockCopy(data, at, ix, 0, ix.Length * 4); at += ix.Length * 4; for (var i = 0; i < ix.Length; i += 3) (ix[i + 1], ix[i + 2]) = (ix[i + 2], ix[i + 1]); // Unity's front faces turn the other way
                Vector3[] v = new Vector3[p.verts], n = new Vector3[p.verts]; Vector2[] a = new Vector2[p.verts], b = new Vector2[p.verts];
                for (int i = 0, k = 0; i < p.verts; i++, k += 10) { v[i] = new Vector3(f[k], f[k + 1], f[k + 2]); n[i] = new Vector3(f[k + 3], f[k + 4], f[k + 5]); a[i] = new Vector2(f[k + 6], f[k + 7]); b[i] = new Vector2(f[k + 8], f[k + 9]); }
                var mesh = new Mesh { name = id + "/" + p.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, normals = n, uv = a, uv2 = b, subMeshCount = p.subs.Length / 2 }; var mats = new Material[p.subs.Length / 2]; var start = 0;
                for (var s = 0; s < mats.Length; s++) { var count = p.subs[s * 2 + 1]; mesh.SetTriangles(ix, start, count, s); start += count; mats[s] = For(id, head.materials[p.subs[s * 2]]); }
                BoneWeight[] hold = null; if (p.skin) { var w = new float[p.verts * 8]; Buffer.BlockCopy(data, at, w, 0, w.Length * 4); at += w.Length * 4; hold = new BoneWeight[p.verts]; for (int i = 0, k = 0; i < p.verts; i++, k += 8) hold[i] = new BoneWeight { boneIndex0 = (int)w[k], boneIndex1 = (int)w[k + 1], boneIndex2 = (int)w[k + 2], boneIndex3 = (int)w[k + 3], weight0 = w[k + 4], weight1 = w[k + 5], weight2 = w[k + 6], weight3 = w[k + 7] }; }
                if (p.wheel == "" && (p.pivot[0] != 0 || p.pivot[1] != 0 || p.pivot[2] != 0)) { var at3 = new Vector3[p.verts]; Array.Fill(at3, new Vector3(p.pivot[0], p.pivot[1], p.pivot[2])); mesh.SetUVs(2, at3); }   // a door knows where on the car it hangs, so stripes run straight across it
                mesh.RecalculateBounds(); model.parts.Add(new ModelPart { weights = hold, mesh = mesh, materials = mats, name = p.name, wheel = p.wheel, pivot = new Vector3(p.pivot[0], p.pivot[1], p.pivot[2]) });
            }
            return models[id] = model;
        }
        static Material For(string id, MatInfo i)
        {
            var key = id + ":" + i.name + i.map; if (materials.TryGetValue(key, out var m)) return m; m = new Material(Lit) { name = key, enableInstancing = true };
            var tint = new Color(i.color[0], i.color[1], i.color[2]).gamma; if (Cloth(m, i.name, tint)) return materials[key] = m;
            if (i.name == "Hero") { m.SetTexture("_MainTex", Tex(i.map)); m.SetTexture("_Bump", Tex(i.map + "_nor_gl")); m.SetFloat("_BumpAmount", 1); m.SetFloat("_UseAlpha", .3f); var wear = Tex(i.map + "_wear"); if (wear) { var none = new Color(0, 0, 0, 0); m.SetTexture("_Area", wear); m.SetFloat("_Dress", i.map == "hero_dev" ? .0491f : .0126f); m.SetFloat("_Dress2", .0122f); m.SetColor("_Paint", none); m.SetColor("_Paint2", none); m.SetColor("_Film", none); } return materials[key] = m; }
            if (i.name == "CarBody") { m.SetFloat("_Kind", 1); m.EnableKeyword("_COAT"); if (id.StartsWith("kit_")) id = id[4..]; m.SetTexture("_MainTex", Tex(id)); m.SetFloat("_Line", i.map == "cut" || Tex(id) && Tex(id).width <= 512 ? 1 : 0); m.SetTexture("_Glow", Tex(id + "_glow")); m.SetFloat("_Tail", 1); m.SetFloat("_Head", 2.5f); var shape = Tex(id + "_shape"); if (shape) { m.SetTexture("_Bump", shape); m.SetFloat("_Shape", 1); } }
            else if (i.map != "") { m.SetTexture("_MainTex", Tex(i.map)); m.SetFloat("_Smooth", .15f); if (i.map.Contains("leaves") || i.map.Contains("branches")) { m.SetFloat("_Cut", .4f); m.EnableKeyword("_CUTOUT"); m.renderQueue = 2450; m.SetFloat("_Cull", 0); m.SetColor("_Color", new Color(1.1f, 1.02f, .78f)); } if (i.map.StartsWith("forest_")) { m.SetFloat("_Baked", .85f); var col = new Color(i.color[0], i.color[1], i.color[2]); m.SetColor("_Color", col); if (i.map.Contains("leaves")) m.SetFloat("_Soft", 1); else { m.SetTexture("_Bump", Tex(i.map + "_nor_gl")); m.SetFloat("_BumpAmount", Tex(i.map + "_nor_gl") ? 1.2f : 0); } } }
            else
            {
                var c = new Color(i.color[0], i.color[1], i.color[2]).gamma; m.SetColor("_Color", c); m.SetFloat("_Metal", i.metal); m.SetFloat("_Smooth", 1 - i.rough); if (i.name == "VehiclePaint") { m.SetFloat("_Clear", 1); m.EnableKeyword("_COAT"); }   // bike/bus/traffic paint gets the same clearcoat cars have
                if (i.name == "Lamp_Head") m.SetColor("_Emit", new Color(1, .94f, .82f, -3)); if (i.name == "Lamp_Tail") m.SetColor("_Emit", new Color(1, .04f, .02f, -2));
            }
            return materials[key] = m;
        }

        static void Wear(Material m, string set, Color c, float scale, float bump, float smooth, float baked = 0, float metal = 0) { m.SetTexture("_Bump", Tex(set + "_nor_gl")); m.SetFloat("_BumpAmount", bump); m.SetFloat("_Scale", scale); m.SetFloat("_Smooth", smooth); m.SetFloat("_Baked", baked); m.SetFloat("_Metal", metal); m.SetColor("_Color", c); }
        /// What people, cabins and add-on parts are made of. Cloth is mapped in metres, except where it follows the pattern it was cut from.
        static bool Cloth(Material m, string n, Color c)
        {
            switch (n)
            {
                case "Cabin_Lining": Wear(m, "knit", c, 5, .5f, .08f, 1); return true; case "Cabin_Soft": Wear(m, "leather", c, 6, .45f, .3f, 1); return true; case "Cabin_Leather": Wear(m, "leather", c, 4, .7f, .42f, 1); return true; case "Cabin_Grip": Wear(m, "leather", c, 11, .8f, .4f); return true; case "Cabin_Metal": Wear(m, "knit", c, 1, 0, .68f, .6f, .85f); return true;
                case "Top_Cloth": Wear(m, "knit", c, 74, .55f, .06f); return true; case "Top_Rib": Wear(m, "knit", c, 5, .8f, .06f); return true; case "Jeans_Cloth": Wear(m, "denim", c, 88, .7f, .08f); m.SetTexture("_MainTex", Tex("denim_diff")); return true;
                case "Skin": Wear(m, "skin", c, 3, .35f, .42f); m.SetTexture("_MainTex", Tex("skin_diff")); m.SetFloat("_Skin", 1); return true; case "Shoe_Upper": Wear(m, "knit", c, 7, .6f, .15f); return true; case "Shoe_Sole": Wear(m, "leather", c, 9, .3f, .25f); return true; case "Helmet_Shell": Wear(m, "leather", c, 3, 0, .62f); return true; case "Helmet_Visor": Wear(m, "leather", c, 3, 0, .97f, 0, .75f); return true;
                case "Kit_Carbon": Wear(m, "weave", new Color(.30f, .30f, .32f), 22, .16f, .9f, 0, .3f); m.SetTexture("_MainTex", Tex("weave_diff")); return true; case "Kit_Steel": case "Kit_Alloy": case "Kit_Dish": case "Kit_Bolt": m.SetColor("_Color", c); m.SetFloat("_Metal", .92f); m.SetFloat("_Smooth", n == "Kit_Dish" ? .88f : .72f); return true; case "Kit_Burnt": m.SetColor("_Color", c); m.SetFloat("_Metal", .95f); m.SetFloat("_Smooth", .8f); m.SetFloat("_Burnt", 1); return true;
                case "Kit_Light": m.SetColor("_Color", c); m.SetColor("_Emit", new Color(1, .95f, .85f, -5)); return true; case "Kit_Paint": m.SetFloat("_Kind", 1); m.EnableKeyword("_COAT"); m.SetTexture("_MainTex", Red); m.SetTexture("_Glow", Texture2D.blackTexture); return true;
            }
            return false;
        }
        static Texture2D red; static Texture2D Red { get { if (red) return red; red = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); red.SetPixels32(new[] { new Color32(255, 0, 0, 255), new Color32(255, 0, 0, 255), new Color32(255, 0, 0, 255), new Color32(255, 0, 0, 255) }); red.Apply(); return red; } }
        /// Adds chosen parts of a model under a parent, with `swap` having the last word on each material.
        public static void Parts(string id, Transform parent, Func<string, bool> want, Func<Material, Material> swap, int layer)
        {
            foreach (var p in Load(id).parts) if (want(p.name)) { var go = new GameObject(p.name) { layer = layer }; go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = p.mesh; var mats = (Material[])p.materials.Clone(); for (var k = 0; k < mats.Length; k++) mats[k] = swap(mats[k]) ?? mats[k]; go.AddComponent<MeshRenderer>().sharedMaterials = mats; }
        }
        public static bool Has(string id) => Resources.Load<TextAsset>("Models/" + id);
        /// A model as game objects. Wheels hang from their own pivots so they can steer and spin.
        public static GameObject Build(string id, Transform parent, List<Transform> wheels = null, Material body = null, int layer = 0)
        {
            var root = new GameObject(id) { layer = layer }; root.transform.SetParent(parent, false);
            foreach (var p in Load(id).parts)
            {
                var at = root.transform; var go = new GameObject(p.name) { layer = layer };
                if (p.wheel != "") { var pivot = new GameObject(p.wheel).transform; pivot.SetParent(root.transform, false); pivot.localPosition = p.pivot; at = pivot; wheels?.Add(pivot); }
                go.transform.SetParent(at, false); if (p.wheel == "") go.transform.localPosition = p.pivot; go.AddComponent<MeshFilter>().sharedMesh = p.mesh; var mats = (Material[])p.materials.Clone(); if (body) for (var k = 0; k < mats.Length; k++) if (mats[k].name.Contains(":CarBody") || mats[k].name.Contains(":VehiclePaint")) mats[k] = body;
                go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            }
            if (id.StartsWith("bike_")) Rider.Put(root.transform, id, "dev", layer);   // bikes are Dev's
            return root;
        }
        public static Material Body(string id, Color paint, Color? second = null, int livery = 0, float matte = 0)
        {
            Material source = null; foreach (var p in Load(id).parts) foreach (var m in p.materials) if (m.name.Contains(":CarBody") || m.name.Contains(":VehiclePaint")) source = m;
            var b = new Material(source); b.SetColor("_Paint", paint); if (!source.name.Contains("CarBody")) b.SetColor("_Color", paint); b.SetColor("_Paint2", second ?? Color.white); b.SetFloat("_Livery", livery); b.SetFloat("_Matte", matte); b.SetFloat("_Clear", 1); b.EnableKeyword("_COAT"); return b;   // _Clear: clearcoat for VehiclePaint (bikes/bus/traffic), which unlike CarBody had none and read as flat toy plastic
        }
    }

    /// Collects quads and triangles by material and turns them into one mesh.
    public class Sheet
    {
        readonly List<Vector3> v = new(), n = new(); readonly List<Vector2> t = new(); readonly List<Color> col = new(); readonly Dictionary<Material, List<int>> sub = new();
        List<int> Of(Material m) { if (!sub.TryGetValue(m, out var l)) sub[m] = l = new List<int>(); return l; }
        public int Count => v.Count; public void Dye(int from, Color c) { for (var i = from; i < col.Count; i++) col[i] = c; }
        /// Turns everything added since a count, and moves it: x goes along right, z along ahead.
        public void Place(int from, Vector3 at, Vector3 right, Vector3 ahead) { for (var i = from; i < v.Count; i++) { var p = v[i]; v[i] = at + right * p.x + ahead * p.z + Vector3.up * p.y; var q = n[i]; n[i] = right * q.x + ahead * q.z + Vector3.up * q.y; } }
        public int Vertex(Vector3 p, Vector3 normal, Vector2 uv, Color c = default) { v.Add(p); n.Add(normal); t.Add(uv); col.Add(c == default ? Color.white : c); return v.Count - 1; }
        public void Tri(Material m, int a, int b, int c) { var l = Of(m); l.Add(a); l.Add(b); l.Add(c); }
        /// The same, turned whichever way its corners' normals say is out.
        public void Out(Material m, int a, int b, int c) { if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), n[a] + n[b] + n[c]) < 0) Tri(m, a, c, b); else Tri(m, a, b, c); }
        /// Corners in clockwise order as seen from outside.
        public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        { var no = Vector3.Cross(b - a, c - a).normalized; int i = Vertex(a, no, ua), j = Vertex(b, no, ub), k = Vertex(c, no, uc), l = Vertex(d, no, ud); Tri(m, i, j, k); Tri(m, i, k, l); }
        public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Quad(m, a, b, c, d, new(0, 0), new(0, 1), new(1, 1), new(1, 0));
        public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color ca, Color cb, Color cc, Color cd)
        { var no = Vector3.Cross(b - a, c - a).normalized; int i = Vertex(a, no, ua, ca), j = Vertex(b, no, ub, cb), k = Vertex(c, no, uc, cc), l = Vertex(d, no, ud, cd); Tri(m, i, j, k); Tri(m, i, k, l); }
        public void Box(Material m, Vector3 lo, Vector3 hi, float scale = .25f, bool top = true, Color tint = default)
        {
            Vector3 P(float x, float y, float z) => new(x, y, z); float w = (hi.x - lo.x) * scale, h = (hi.y - lo.y) * scale, d = (hi.z - lo.z) * scale;
            Quad(m, P(lo.x, lo.y, lo.z), P(lo.x, hi.y, lo.z), P(hi.x, hi.y, lo.z), P(hi.x, lo.y, lo.z), new(0, 0), new(0, h), new(w, h), new(w, 0), tint, tint, tint, tint); Quad(m, P(hi.x, lo.y, hi.z), P(hi.x, hi.y, hi.z), P(lo.x, hi.y, hi.z), P(lo.x, lo.y, hi.z), new(0, 0), new(0, h), new(w, h), new(w, 0), tint, tint, tint, tint);
            Quad(m, P(lo.x, lo.y, hi.z), P(lo.x, hi.y, hi.z), P(lo.x, hi.y, lo.z), P(lo.x, lo.y, lo.z), new(0, 0), new(0, h), new(d, h), new(d, 0)); Quad(m, P(hi.x, lo.y, lo.z), P(hi.x, hi.y, lo.z), P(hi.x, hi.y, hi.z), P(hi.x, lo.y, hi.z), new(0, 0), new(0, h), new(d, h), new(d, 0));
            if (top) Quad(m, P(lo.x, hi.y, lo.z), P(lo.x, hi.y, hi.z), P(hi.x, hi.y, hi.z), P(hi.x, hi.y, lo.z), new(0, 0), new(0, d), new(w, d), new(w, 0), tint, tint, tint, tint);
        }
        public bool Empty => v.Count == 0;
        public Mesh Mesh(out Material[] mats)
        {
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, t); m.SetColors(col); m.subMeshCount = sub.Count; mats = new Material[sub.Count]; var i = 0;
            foreach (var (k, l) in sub) { mats[i] = k; m.SetTriangles(l, i++); } m.RecalculateBounds(); return m;
        }
        public GameObject Build(string name, Transform parent, bool shadows = true)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = Mesh(out var mats); var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = mats;
            if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return go;
        }
    }
}
