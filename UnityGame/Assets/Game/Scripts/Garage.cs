using System; using System.Collections.Generic; using System.Linq; using UnityEngine;
namespace PMW
{
    /// What has been done to each machine, saved as you go, and the fitting of it. The parts themselves come from tools/unity/build_kits.py and build_bike_kits.py.
    public static class Garage
    {
        /// One thing you can change. Kit slots offer the parts that exist for the machine; the others have fixed choices.
        public class Slot { public string id, group, name; public (string key, string label)[] options; public bool kit, colour, car = true, bike = true, level, text; public float yaw = 40, pitch = 9, dist = 1, high = .55f, along; }
        public static readonly string[] Groups = { "RIDES", "REPAIR", "BODY", "WHEELS", "PAINT", "EXTRAS", "POWER", "YOU" };
        static (string, string)[] O(string s) => s.Split(',').Select(x => x.Split('=')).Select(x => (x[0], x[1])).ToArray();
        public static readonly Slot[] Slots = {
            new() { id = "front", group = "BODY", name = "FRONT BUMPER", kit = true, bike = false, options = O("stock=Factory,street=Street,race=Race splitter"), yaw = 28, pitch = 7, dist = .82f, along = 1.1f, high = .4f }, new() { id = "hood", group = "BODY", name = "BONNET", kit = true, bike = false, options = O("=Factory,carbon=Carbon,vent=Vented,scoop=Scoop,ram=Twin ram,cowl=Cowl,blower=Blower"), yaw = 26, pitch = 24, dist = .8f, along = 1.1f, high = .8f },
            new() { id = "skirt", group = "BODY", name = "SIDE SKIRTS", kit = true, bike = false, options = O("stock=Factory,street=Street,blade=Blades"), yaw = 72, pitch = 5, dist = .85f, high = .35f }, new() { id = "arch", group = "BODY", name = "ARCHES", kit = true, bike = false, options = O("=Factory,flare=Flared,bolt=Bolt-on wide"), yaw = 58, pitch = 7, dist = .86f, high = .45f },
            new() { id = "rear", group = "BODY", name = "REAR BUMPER", kit = true, bike = false, options = O("stock=Factory,street=Street,race=Race diffuser"), yaw = 205, pitch = 6, dist = .82f, along = -1.1f, high = .4f }, new() { id = "wing", group = "BODY", name = "SPOILER", kit = true, bike = false, options = O("stock=Factory,=None,lip=Lip,duck=Ducktail,gt=GT wing,swan=Swan neck,drag=Drag wing"), yaw = 214, pitch = 14, dist = .9f, along = -.9f, high = .9f },
            new() { id = "roof", group = "BODY", name = "ROOF", kit = true, bike = false, options = O("=Clean,scoop=Scoop,fins=Vortex fins,rack=Light bar"), yaw = 35, pitch = 22, dist = .86f, high = 1.1f }, new() { id = "exh", group = "BODY", name = "EXHAUST", kit = true, options = O("stock=Factory,single=Big bore,quad=Quad,centre=Centre twin,side=Side pipes,stub=Stubby,gp=Under-seat twins,long=Long pipe,titan=Burnt titanium"), yaw = 208, pitch = 5, dist = .74f, along = -1.1f, high = .4f },
            new() { id = "skin", group = "BODY", name = "PARTS FINISH", bike = false, options = O("paint=Body colour,carbon=Carbon"), yaw = 35, pitch = 14 },
            new() { id = "screen", group = "BODY", name = "SCREEN", kit = true, car = false, options = O("stock=Factory,=None,race=Race shell,fly=Fly screen,tall=Touring"), yaw = 40, pitch = 9, dist = .8f, along = .4f, high = 1.05f }, new() { id = "fender", group = "BODY", name = "FRONT MUDGUARD", kit = true, car = false, options = O("stock=Factory,race=Carbon shorty,=None"), yaw = 62, pitch = 4, dist = .7f, along = .65f, high = .5f },
            new() { id = "tail", group = "BODY", name = "TAIL", kit = true, car = false, options = O("=Factory,hump=Race hump,bags=Saddlebags"), yaw = 215, pitch = 13, dist = .78f, along = -.5f, high = .85f }, new() { id = "guard", group = "BODY", name = "PROTECTION", kit = true, car = false, options = O("=None,bobbins=Sliders,bars=Crash bars"), yaw = 70, pitch = 4, dist = .75f, high = .55f },
            new() { id = "rim", group = "WHEELS", name = "RIMS", options = O("=Factory,five=Five,split=Split five,ten=Ten,blade=Blades,mono=Tri-spoke,mesh=Mesh,dish=Deep dish,turbo=Turbo disc"), yaw = 74, pitch = 3, dist = .66f, along = 1.2f, high = .36f }, new() { id = "rimcol", group = "WHEELS", name = "RIM COLOUR", colour = true, yaw = 74, pitch = 3, dist = .66f, along = 1.2f, high = .36f },
            new() { id = "caliper", group = "WHEELS", name = "BRAKE CALIPERS", colour = true, yaw = 74, pitch = 3, dist = .6f, along = 1.2f, high = .36f }, new() { id = "stance", group = "WHEELS", name = "RIDE HEIGHT", bike = false, options = O("0=Factory,1=Lowered,2=Slammed,3=Raised"), yaw = 82, pitch = 3, dist = .95f, high = .45f }, new() { id = "camber", group = "WHEELS", name = "CAMBER", bike = false, options = O("0=Straight,1=A little,2=Stance"), yaw = 14, pitch = 3, dist = .85f, along = .8f, high = .4f }, new() { id = "width", group = "WHEELS", name = "TRACK WIDTH", bike = false, options = O("0=Factory,1=Flush,2=Wide"), yaw = 190, pitch = 4, dist = .85f, along = -.8f, high = .4f },
            new() { id = "paint", group = "PAINT", name = "COLOUR", colour = true, yaw = 38, pitch = 11 }, new() { id = "finish", group = "PAINT", name = "FINISH", options = O("0=Gloss,1=Matte,2=Metallic,3=Pearl"), yaw = 34, pitch = 13 }, new() { id = "livery", group = "PAINT", name = "STRIPES", bike = false, options = O("0=None,1=Twin stripes,2=Two-tone,3=Slashes"), yaw = 42, pitch = 16 }, new() { id = "second", group = "PAINT", name = "SECOND COLOUR", colour = true, yaw = 42, pitch = 16 }, new() { id = "film", group = "PAINT", name = "WINDOW FILM", bike = false, options = O("0=Black,1=Smoke,2=Blue,3=Amber,4=Red,5=Chrome"), yaw = 52, pitch = 9, high = .9f },
            new() { id = "glow", group = "EXTRAS", name = "UNDERGLOW", colour = true, yaw = 52, pitch = 6 }, new() { id = "lamp", group = "EXTRAS", name = "HEADLIGHTS", options = O("0=White,1=Yellow,2=Ice blue,3=Purple,4=Green,5=Red"), bike = false, yaw = 16, pitch = 6, dist = .85f, along = .8f }, new() { id = "smoke", group = "EXTRAS", name = "TYRE SMOKE", colour = true, yaw = 205, pitch = 7 }, new() { id = "flame", group = "EXTRAS", name = "NITRO FLAME", colour = true, yaw = 200, pitch = 6, along = -.8f, dist = .85f },
            new() { id = "repair", group = "REPAIR", name = "REPAIR", options = O("fix=Repair"), yaw = 40, pitch = 10 }, new() { id = "horn", group = "EXTRAS", name = "HORN", options = O("horn_rebel=Rebel,horn_car=City,horn_deep=Saloon,horn_small=Beep,horn_truck=Truck,horn_bike=Scooter"), yaw = 30 }, new() { id = "note", group = "EXTRAS", name = "EXHAUST SOUND", options = O("0=Factory,1=Sport,2=Straight pipe,3=Quiet"), yaw = 204, pitch = 5, along = -.8f, dist = .85f, high = .4f }, new() { id = "plate", group = "EXTRAS", name = "NUMBER PLATE", text = true, bike = false, yaw = 180, pitch = 5, dist = .62f, along = -1.4f, high = .5f },
            new() { id = "up1", group = "POWER", name = "ENGINE", level = true, yaw = 30, pitch = 14 }, new() { id = "up0", group = "POWER", name = "TOP SPEED", level = true, yaw = 40 }, new() { id = "up2", group = "POWER", name = "TYRES", level = true, yaw = 74, pitch = 3, dist = .7f, along = 1.2f, high = .36f }, new() { id = "up3", group = "POWER", name = "NITRO", level = true, yaw = 205, pitch = 6 }, new() { id = "up4", group = "POWER", name = "ARMOUR", level = true, yaw = 60 },
            new() { id = "top", group = "YOU", name = "JACKET", colour = true, yaw = 62, high = 1.28f }, new() { id = "jeans", group = "YOU", name = "TROUSERS", colour = true, yaw = 62, high = .72f }, new() { id = "tone", group = "YOU", name = "SKIN", options = O("0=Deep,1=Brown,2=Tan,3=Light,4=Fair"), yaw = 62, high = 1.66f }, new() { id = "lid", group = "YOU", name = "HELMET", bike = true, colour = true, yaw = 30, high = 1.2f } };
        public static readonly string[] Levels = { "Factory", "Street", "Race", "Pro", "Rebel" }; public static readonly int[] Prices = { 0, 600, 1500, 3500, 7000 };
        public static readonly Color[] Paints = new[] { "ff7a24", "d8232a", "7a0f1c", "ff2e80", "f2b9c6", "7b2fbe", "3a1d6e", "1b3fae", "1f8fe0", "7fd3f2", "12b3a6", "0f6b52", "37b24a", "b6e021", "ffd21f", "e0a51e", "8a5a2b", "d9cbb0", "f4f3ee", "b9bdc2", "6d7278", "3a3d42", "101114", "" }.Where(x => x != "").Select(Hex).ToArray();
        static Color Hex(string h) => Skins.Hex("#" + h);

        public const string DefaultRide = "car_northstar_gp";
        // Cars deleted 31 Dec 2026: migrate anyone who owned/selected one to the default ride and drop their build data.
        static readonly string[] RemovedRides = { "car_piccolo", "car_umbra", "car_ronin_rx", "car_orbit", "car_rallye_e8", "car_rallye_s9", "car_ronin_fd", "car_venom" };
        public static string SelectedRide
        {
            get
            {
                var id = PlayerPrefs.GetString("nlr.ride", DefaultRide);
                if (Spec.All.ContainsKey(id)) return id;
                foreach (var gone in RemovedRides) { PlayerPrefs.DeleteKey("nlr.build." + gone); builds.Remove(gone); }
                PlayerPrefs.SetString("nlr.ride", DefaultRide); PlayerPrefs.Save();
                return DefaultRide;
            }
        }
        public static void SelectRide(string id)
        {
            if (!Spec.All.ContainsKey(id)) id = DefaultRide;
            PlayerPrefs.SetString("nlr.ride", id);
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------------ what has been picked
        static readonly Dictionary<string, Dictionary<string, string>> builds = new(); static Texture2D puff;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { builds.Clear(); puff = null; }
        /// Clothes go with you, everything else with the machine.
        static string Owner(string id, string slot) => slot is "top" or "jeans" or "tone" or "lid" ? "me" : id;
        static Dictionary<string, string> Of(string id) { if (builds.TryGetValue(id, out var b)) return b; b = new(); foreach (var p in PlayerPrefs.GetString("nlr.build." + id, Factory(id)).Split(';')) { var i = p.IndexOf('='); if (i > 0) b[p[..i]] = p[(i + 1)..]; } return builds[id] = b; }
        /// How a machine leaves the factory. The Northstar is the hero's: purple over white.
        static string Factory(string id) => id == DefaultRide ? "paint=4a1a8f;second=f2f1ec;livery=2;rimcol=16161a;caliper=c81e1e" : "";
        public static string Get(string id, string slot, string otherwise = "") => Of(Owner(id, slot)).TryGetValue(slot, out var v) ? v : otherwise;
        public static void Set(string id, string slot, string value) { var o = Owner(id, slot); Of(o)[slot] = value; PlayerPrefs.SetString("nlr.build." + o, string.Join(";", Of(o).Select(p => p.Key + "=" + p.Value))); PlayerPrefs.Save(); }
        static int Int(string id, string slot, int d = 0) => int.TryParse(Get(id, slot), out var v) ? v : d;
        static Color? Tint(string id, string slot) { var v = Get(id, slot); return v.Length == 6 ? Hex(v) : null; }
        public static string Key(Color c) { Color32 k = c; return $"{k.r:x2}{k.g:x2}{k.b:x2}"; }
        /// The choices this machine really has for a slot.
        public static List<(string key, string label)> Choices(Slot s, string id) { if (!s.kit) return s.options.ToList(); if (!Art.Has("kit_" + id)) return new(); var have = new HashSet<string>(Art.Load("kit_" + id).parts.Select(p => p.name)); var l = s.options.Where(o => o.key == "" || have.Contains(s.id + "_" + o.key)).ToList(); return l.Count > 1 ? l : new(); }
        public static string Current(Slot s, string id) { var c = Choices(s, id); var v = Get(id, s.id, c.Count > 0 ? c[0].key : ""); return c.Exists(o => o.key == v) ? v : c.Count > 0 ? c[0].key : ""; }
        public static int Level(string id, string slot) => Int(id, slot); public static int Owned(string id, string slot) => Int(id, slot + "own");
        public static string Horn(string id) => id.StartsWith("bike") ? Get(id, "horn", "horn_bike") : Get(id, "horn", "horn_rebel"); public static int Note(string id) => Int(id, "note"); public static Color Paint(string id) => Tint(id, "paint") ?? Spec.All[id].paint;
        public static string Plate(string id) => Get(id, "plate", "REBEL");
        public static readonly Color[] LampColours = { new(1,.94f,.84f), new(1,.78f,.18f), new(.55f,.8f,1), new(.7f,.35f,1), new(.35f,1,.45f), new(1,.15f,.1f) };
        public static Color LampColour(string id) => LampColours[Mathf.Clamp(Int(id, "lamp"), 0, 5)];
        public static void Forget() => builds.Clear();

        // ------------------------------------------------------------------ fitting it
        /// Puts everything on the machine. Safe to call again after any change.
        public static void Fit(Vehicle v)
        {
            var id = v.spec.id; var bike = v.spec.bike; var body = v.body; var old = v.visual.Find("Kit"); if (old) { old.name = "gone"; old.gameObject.SetActive(false); UnityEngine.Object.Destroy(old.gameObject); } for (var i = 0; i < 5; i++) v.spec.up[i] = Int(id, "up" + i);
            Color paint = Paint(id), second = Tint(id, "second") ?? new Color(.95f, .95f, .93f); var finish = Int(id, "finish"); void Coat(Material m) { m.SetColor("_Paint", paint); m.SetColor("_Paint2", finish == 3 && !Tint(id, "second").HasValue ? Color.HSVToRGB(Mathf.Repeat(Hue(paint) + .42f, 1), .8f, .9f) : second); m.SetFloat("_Livery", Int(id, "livery")); m.SetFloat("_Matte", finish == 1 ? 1 : 0); m.SetFloat("_Flake", finish >= 2 ? 1 : 0); m.SetFloat("_Pearl", finish == 3 ? .85f : 0); }
            Coat(body); if (bike) { body.SetColor("_Color", paint); body.SetFloat("_Smooth", finish == 1 ? .25f : .84f); body.SetFloat("_Metal", finish >= 2 ? .75f : .25f); }
            body.SetColor("_Film", new[] { Color.black, new Color(.10f, .10f, .11f), new Color(.02f, .10f, .34f), new Color(.45f, .20f, .02f), new Color(.36f, .02f, .04f), new Color(.55f, .56f, .58f) }[Mathf.Clamp(Int(id, "film"), 0, 5)]); body.SetColor("_Lamp", LampColour(id));
            // Bolt-on parts. The factory's own trim is one of the choices, so the piece moulded with the car goes.
            var kit = new GameObject("Kit") { layer = 8 }.transform; kit.SetParent(v.visual, false); if (Art.Has("kit_" + id))
            {
                foreach (Transform c in v.visual) if (c.name.EndsWith("_Aero")) c.gameObject.SetActive(false); var want = new HashSet<string>(Slots.Where(s => s.kit).Select(s => s.id + "_" + Current(s, id))); if (Art.Load("kit_" + id).parts.Exists(p => p.name == "hood_")) want.Add("hood_"); Material coat = null; var carbon = Get(id, "skin") == "carbon";
                Art.Parts("kit_" + id, kit, want.Contains, m => { if (m.name.Contains(":VehiclePaint") || m.name.Contains(":CarBody")) return body; if (!m.name.Contains(":Kit_Paint")) return null; if (carbon) return Carbon(id); if (!coat) { coat = new Material(m); Coat(coat); } return coat; }, 8);
                if (Current(Slots.First(q => q.id == "hood"), id) == "carbon") { var skin = kit.Find("hood_"); if (skin) { var r = skin.GetComponent<MeshRenderer>(); var l = r.sharedMaterials; for (var k = 0; k < l.Length; k++) if (l[k] == body) l[k] = Carbon(id); r.sharedMaterials = l; } }
            }
            v.Pipes(kit); Wheels(v, id); v.Stance(new[] { 0, -.030f, -.055f, .055f }[Mathf.Clamp(Int(id, "stance"), 0, 3)], new[] { 0, 2.6f, 6 }[Mathf.Clamp(Int(id, "camber"), 0, 2)], new[] { 0, .020f, .045f }[Mathf.Clamp(Int(id, "width"), 0, 2)] + (Current(Slots.First(s => s.id == "arch"), id) == "bolt" ? .022f : 0)); v.Colours(Tint(id, "smoke") ?? new Color(.86f, .82f, .78f), Tint(id, "flame") ?? new Color(.25f, .5f, 1));
            if (!bike) Tag(kit, id); Glow(kit, v, Tint(id, "glow")); Clothe(id, bike); v.ApplyDamageVisual();
        }
        static float Hue(Color c) { Color.RGBToHSV(c, out var h, out _, out _); return h; }
        static Material Carbon(string id) { foreach (var p in Art.Load("kit_" + id).parts) foreach (var m in p.materials) if (m.name.Contains(":Kit_Carbon")) return m; return null; }
        static readonly Dictionary<string, Mesh> bare = new();
        /// Rims: the model's own are taken out of the wheel and the chosen ones scaled to the same hole.
        static void Wheels(Vehicle v, string id)
        {
            var rim = Get(id, "rim"); var colour = Tint(id, "rimcol"); var caliper = Tint(id, "caliper"); var parts = Art.Load(id).parts;
            foreach (var pivot in v.wheels)
            {
                var part = parts.Find(p => p.wheel == pivot.name); if (part == null) continue; var r = pivot.GetChild(0).GetComponent<MeshRenderer>(); var f = r.GetComponent<MeshFilter>(); for (var i = pivot.childCount - 1; i > 0; i--) { pivot.GetChild(i).gameObject.SetActive(false); UnityEngine.Object.Destroy(pivot.GetChild(i).gameObject); }
                var at = Array.FindIndex(part.materials, m => m.name.Contains(":Wheel_Alloy")); var mats = (Material[])part.materials.Clone(); for (var k = 0; k < mats.Length; k++) { if (k == at && colour != null) mats[k] = Metal(mats[k], colour.Value); if (caliper != null && mats[k].name.Contains(":Brake_Caliper")) { mats[k] = new Material(mats[k]); mats[k].SetColor("_Color", caliper.Value); } } r.sharedMaterials = mats; f.sharedMesh = part.mesh; if (rim == "" || at < 0) continue;
                var key = id + part.name; Vector3 lo = Vector3.one * 9, hi = -lo; var q = part.mesh.vertices; foreach (var i in part.mesh.GetTriangles(at)) { lo = Vector3.Min(lo, q[i]); hi = Vector3.Max(hi, q[i]); } var R = Mathf.Max(hi.y, hi.z); var side = v.spec.bike || pivot.localPosition.x >= 0 ? 1 : -1;
                // Chosen rim must be the face you see: factory alloy comes out, brake disc/caliper shrink
                // to 68% and tuck inboard behind the spokes instead of overshadowing the rim.
                if (!bare.TryGetValue(key, out var b) || !b) { b = UnityEngine.Object.Instantiate(part.mesh); b.SetTriangles(new int[0], at);
                    var verts = b.vertices; var tucked = new System.Collections.Generic.HashSet<int>();
                    for (var sub = 0; sub < part.materials.Length; sub++) if (part.materials[sub].name.Contains("Brake")) foreach (var vi in part.mesh.GetTriangles(sub)) if (tucked.Add(vi)) { var vv = verts[vi]; vv.y *= .68f; vv.z *= .68f; vv.x = (lo.x + hi.x) / 2 + (vv.x - (lo.x + hi.x) / 2) * .55f - side * .035f; verts[vi] = vv; }
                    b.vertices = verts; b.RecalculateBounds(); bare[key] = b; }
                f.sharedMesh = b;
                var g = new GameObject("rim").transform; g.SetParent(pivot, false); g.localPosition = new((lo.x + hi.x) / 2 + side * .028f, 0, 0); g.localScale = new(side * Mathf.Max(.05f, (hi.x - lo.x) * .82f), R * 1.03f, R * 1.03f); Art.Parts("rims", g, n => n == "rim_" + rim, m => Metal(m, colour ?? new Color(.72f, .74f, .78f)), 8); if (v.spec.bike) { var o = UnityEngine.Object.Instantiate(g.gameObject, pivot).transform; o.localScale = Vector3.Scale(g.localScale, new(-1, 1, 1)); o.localPosition = new(g.localPosition.x - side * .056f, 0, 0); }
            }
        }
        static Material Metal(Material m, Color c) { m = new Material(m); m.SetColor("_Color", c); var dark = c.maxColorComponent < .3f; m.SetFloat("_Metal", dark ? .6f : .85f); m.SetFloat("_Smooth", .9f); return m; }
        static void Tag(Transform kit, string id)
        {
            var at = Art.Has("kit_" + id) && Art.Load("kit_" + id).places.TryGetValue("Plate", out var p) ? p : Vector3.zero; if (at == Vector3.zero) return; var c = new GameObject("plate", typeof(RectTransform)) { layer = 8 }; c.transform.SetParent(kit, false); c.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace; var r = (RectTransform)c.transform; r.sizeDelta = new(520, 112); r.localScale = Vector3.one * .001f; r.localPosition = at;
            var back = Ui.Fill(r, "back").gameObject.AddComponent<UnityEngine.UI.Image>(); back.color = new Color(.92f, .91f, .86f); var t = Ui.Say(r, Plate(id), Ui.Anton, 84, Ui.Ink, new(.5f, .5f), new(0, -2)); t.transform.localScale = new(1.15f, 1, 1); foreach (Transform q in c.transform) q.gameObject.layer = 8;
        }
        static void Glow(Transform kit, Vehicle v, Color? c)
        {
            // Underglow hangs off the chassis root, NOT the leaning body kit, so it stays flat and lit all round in a turn.
            foreach(var n in new[]{"glow","glowlight"}){ var old=v.transform.Find(n); if(old){ old.gameObject.SetActive(false); UnityEngine.Object.Destroy(old.gameObject); } }
            if (c == null) return; var s = v.spec; var g = GameObject.CreatePrimitive(PrimitiveType.Quad); UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = "glow"; g.layer = 8; g.transform.SetParent(v.transform, false); g.transform.localPosition = new(0, .025f, 0); g.transform.localRotation = Quaternion.Euler(90, 0, 0); g.transform.localScale = new(s.width * 1.95f, s.length * 1.28f, 1); var m = new Material(Resources.Load<Shader>("Shaders/PMWFx")); if (!puff) { puff = new Texture2D(128, 128, TextureFormat.RGBA32, true); for (var y = 0; y < 128; y++) for (var x = 0; x < 128; x++) { var d = new Vector2(x - 63.5f, y - 63.5f).magnitude / 64f; puff.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - d), 1.35f))); } puff.Apply(); } m.SetTexture("_MainTex", puff); m.SetColor("_Color", new Color(c.Value.r * .85f, c.Value.g * .85f, c.Value.b * .85f, 1)); m.SetFloat("_Dst", 1); var q = g.GetComponent<MeshRenderer>(); q.sharedMaterial = m; q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; q.receiveShadows = false;
            var l = new GameObject("glowlight").AddComponent<Light>(); l.transform.SetParent(v.transform, false); l.transform.localPosition = new(0, .28f, 0); l.type = LightType.Point; l.range = 3.6f; l.intensity = 2.1f; l.color = c.Value; l.shadows = LightShadows.None;
        }
        public static readonly Color[] Tones = { new(.24f, .135f, .085f), new(.42f, .25f, .165f), new(.58f, .38f, .27f), new(.72f, .52f, .40f), new(.82f, .64f, .54f) };
        /// The hoodie, jeans and hands, in the cabin and on the bikes alike.
        static void Dye(Material m)
        {
            Color On_(Color? c) { if (c == null) return new Color(0, 0, 0, 0); var q = c.Value; q.a = 1; return q; } m.SetColor("_Paint", On_(Tint("me", "top"))); m.SetColor("_Paint2", On_(Tint("me", "jeans")));
            var skin = new Color(0, 0, 0, 0); if (Get("me", "tone") != "") { Color a = Tones[Mathf.Clamp(Int("me", "tone", 1), 0, 4)], b = Tones[1]; /* the sheet is painted brown */ skin = new Color(a.r / b.r, a.g / b.g, a.b / b.b, 1); } m.SetColor("_Film", skin);
        }
        static void Clothe(string id, bool bike) { foreach (var who in new[] { "stand_arjun", "hero_dev" }) if (Art.Has(who)) foreach (var p in Art.Load(who).parts) foreach (var m in p.materials) if (m.name.Contains(":Hero")) Dye(m); void On(string model) { if (!Art.Has(model)) return; foreach (var p in Art.Load(model).parts) foreach (var m in p.materials) { var c = m.name.Contains(":Top_") ? Tint("me", "top") : m.name.Contains(":Jeans") ? Tint("me", "jeans") : m.name.Contains(":Skin") ? Tones[Mathf.Clamp(Int("me", "tone", 1), 0, 4)] : m.name.Contains(":Helmet_Shell") ? Tint("me", "lid") : null; if (c != null) m.SetColor("_Color", m.name.Contains(":Skin") ? c.Value : m.name.Contains(":Jeans") ? Color.Lerp(c.Value, Color.white, .1f) : c.Value * .85f); } } On("hero_dev"); On("driver"); }
    }
}
