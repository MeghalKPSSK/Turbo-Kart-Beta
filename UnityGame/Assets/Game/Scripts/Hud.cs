using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
namespace PMW
{
    /// The ten looks, from tools/unity/hud/skins.py. Angles run clockwise from straight down; every layer has the gauge's full size.
    public static class Skins
    {
        [Serializable, UnityEngine.Scripting.Preserve] public class Layer { [UnityEngine.Scripting.Preserve] public string art, what; [UnityEngine.Scripting.Preserve] public float start, sweep; [UnityEngine.Scripting.Preserve] public int steps; [UnityEngine.Scripting.Preserve] public bool bar; }
        [Serializable, UnityEngine.Scripting.Preserve] public class Dial { [UnityEngine.Scripting.Preserve] public string what, font, color; [UnityEngine.Scripting.Preserve] public float r, start, sweep; [UnityEngine.Scripting.Preserve] public int size; }
        [Serializable, UnityEngine.Scripting.Preserve] public class Word { [UnityEngine.Scripting.Preserve] public string what, font, color; [UnityEngine.Scripting.Preserve] public int size, align; [UnityEngine.Scripting.Preserve] public float x, y; }
        [Serializable, UnityEngine.Scripting.Preserve] public class Chart { [UnityEngine.Scripting.Preserve] public string frame, hole, tint; [UnityEngine.Scripting.Preserve] public bool round; [UnityEngine.Scripting.Preserve] public float r; }
        [Serializable, UnityEngine.Scripting.Preserve] public class Skin { [UnityEngine.Scripting.Preserve] public string id, name, face, labelFont, labelColor, plate; [UnityEngine.Scripting.Preserve] public float w, h; [UnityEngine.Scripting.Preserve] public int labelSize; [UnityEngine.Scripting.Preserve] public Layer[] fills, needles; [UnityEngine.Scripting.Preserve] public Dial[] dials; [UnityEngine.Scripting.Preserve] public Word[] texts; [UnityEngine.Scripting.Preserve] public Chart map; }
        [Serializable, UnityEngine.Scripting.Preserve] class Book { [UnityEngine.Scripting.Preserve] public Skin[] skins; } static Skin[] all; static string[] names;
        public static Skin[] All => all ??= JsonUtility.FromJson<Book>(Resources.Load<TextAsset>("UI/hud/skins").text).skins;
        public static string[] Names { get { if (names == null) { names = new string[All.Length]; for (var i = 0; i < names.Length; i++) names[i] = All[i].name; } return names; } }
        public static Skin Now => All[Mathf.Clamp(Options.Skin, 0, All.Length - 1)];
        public static Color Hex(string h) { var v = Convert.ToInt32(h.Substring(1), 16); return new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f); }
    }

    /// The speedometer, the mini map and the words on the street, in the look the player picked.
    public class Hud : MonoBehaviour
    {
        const int Bars = 22; static readonly Vector2 Centre = new(196, 212), BL = new(0, 0), BR = new(1, 0), TL = new(0, 1), Mid = new(.5f, .5f);
        Canvas canvas; RectTransform all; int built = -1; Skins.Skin skin; bool rebel;
        // Mini map
        RectTransform window, arrow, north, pin; RawImage plan, land; Line line; Net roads; float guideAt; readonly List<(Vector3 a, Vector3 b, float width, int kind)> near = new(); Color street, main, track; Text area; float scale = 1; readonly List<(RectTransform icon, World.Place place)> icons = new();
        // Gauges
        readonly List<(Image image, Skins.Layer layer)> fills = new(); readonly List<(RectTransform hand, Skins.Layer layer)> hands = new(); readonly List<(Text text, string what)> words = new(); readonly List<(Image image, Color colour)> digits = new();
        // The torn-paper one
        Text speed, gear, unit; readonly List<Image> cops = new(); readonly List<(RectTransform box, Image head, Text number)> foes = new(); readonly Image[] revs = new Image[Bars]; Image gas, gasLost, gasTip; RectTransform can; Text gasSays; float gasWas, gasAt = -9; RectTransform tile, dash; float lastGear, kick; Vector2 dashAt;
        // Words
        Text title, goal, stunt, rep, clock, sky; Image stuntPaper; Color stuntInk, stuntBack; int shown = -1; Image titlePaper, goalPaper; Color titleInk, titleBack, goalBack; CanvasGroup helpGroup; string said = "-"; float titleAt = -9;

        RectTransform mirror; float mirrorAt; void Awake() { canvas = Ui.Canvas(gameObject, 10); Build(); }
        void Build()
        {
            built = Options.Skin * 2 + Options.Miles; skin = Skins.Now; rebel = skin.id == "rebel"; if (all) { all.gameObject.SetActive(false); Destroy(all.gameObject); } icons.Clear(); fills.Clear(); hands.Clear(); words.Clear(); digits.Clear(); all = Ui.Fill(transform, "Hud"); Map(); if (rebel) Torn(); else Gauge();
            goal = Tag(all, "black", Ui.Acid, "-", 28, new(.5f, 1), new(0, -58), -1); goalPaper = goal.transform.parent.GetComponent<Image>(); title = Tag(all, "pink", Ui.Ink, said, rebel ? 58 : 44, new(.5f, 0), new(0, 212), -2.5f, true); titlePaper = title.transform.parent.GetComponent<Image>(); titleInk = title.color; titleBack = titlePaper.color;
            stunt = Tag(all, "yellow", Ui.Ink, "-", rebel ? 40 : 32, new(.5f, 1), new(0, -132), 1.5f, true); stuntPaper = stunt.transform.parent.GetComponent<Image>(); stuntInk = stunt.color; stuntBack = stuntPaper.color; rep = Tag(all, "black", Ui.Paper, "REP 0", rebel ? 26 : 20, new(1, 1), new(-130, -46), 1.5f); shown = -1; clock = Tag(all, rebel ? "paper" : "black", Ui.Ink, "00:00", rebel ? 42 : 32, new(0, 1), new(110, -50), -2, false, 150); sky = Tag(all, "yellow", Ui.Ink, "CLEAR", rebel ? 22 : 18, new(0, 1), new(118, -96), 1.5f);
            mirror = Ui.Box(all, "Mirror", new(.5f, 1), new(0, -84), new(rebel ? 600 : 580, 158)); if (rebel) { mirror.localRotation = Quaternion.Euler(0, 0, -.7f); Ui.Pic(mirror, "panel", Mid, Vector2.zero, new(612, 164), null, 34); } else { var plate = Ui.Pic(mirror, "hud/plate", Mid, Vector2.zero, new(580, 152), null, 14).color = Skins.Hex(skin.plate); } var glass = Ui.Box(mirror, "Glass", Mid, Vector2.zero, new(556, 126)).gameObject.AddComponent<RawImage>(); glass.texture = PMW.Mirror.Picture; glass.uvRect = new(1, .05f, -1, .9f); glass.raycastTarget = false; if (rebel) { Ui.Pic(mirror, "tape", Mid, new(-270, 68), new(110, 28), null, 0, 32); Ui.Pic(mirror, "tape", Mid, new(270, 68), new(110, 28), null, 0, -30); } mirror.SetAsFirstSibling(); mirrorAt = -1;
            var bar = Ui.Box(all, "Help", new(.5f, 0), new(0, 44), new(10, 10)); helpGroup = bar.gameObject.AddComponent<CanvasGroup>(); const string keys = "WASD drive   SPACE drift   W+S+A/D donut   SHIFT nitro   H horn   V view   Z look back   R reset   E enter   M map"; if (rebel) Ui.Strip(bar, "tape", keys, Ui.Typed, 19, Ui.Ink, Mid, Vector2.zero, .6f); else Tag(bar, "", Color.white, keys, 20, Mid, Vector2.zero, 0); helpGroup.alpha = Time.timeSinceLevelLoad > 40 ? 0 : 1;
        }
        /// Words on a label: torn paper for the rebel look, a plain plate for the others.
        Text Tag(Transform on, string paper, Color ink, string text, int size, Vector2 anchor, Vector2 at, float turn, bool marker = false, float min = 0)
        {
            if (rebel) return Ui.Strip(on, paper, text, marker ? Ui.Marker : Ui.Anton, size, ink, anchor, at, turn, min);
            var t = Ui.Strip(on, "hud/plate", text, Ui.F(skin.labelFont), size, Skins.Hex(skin.labelColor), anchor, at, 0, min); var c = Skins.Hex(skin.plate); c.a = .88f; t.transform.parent.GetComponent<Image>().color = c; return t;
        }
        void Map()
        {
            var m = skin.map; var hole = Ui.Pic(all, rebel ? "hole" : "hud/" + m.hole, BL, Centre, rebel ? new(404, 404) : new(400, 400)); hole.color = Ui.Ink; hole.gameObject.AddComponent<Mask>().showMaskGraphic = true; window = Ui.Box(hole.transform, "Turns", Mid, Vector2.zero, new(10, 10));
            var tint = Skins.Hex(m.tint); land = Ui.Box(window, "Land", Mid, Vector2.zero, new(480, 480)).gameObject.AddComponent<RawImage>(); land.texture = Resources.Load<Texture2D>("World/ground"); land.color = new Color(.55f, .55f, .58f) * tint; land.raycastTarget = false; street = (rebel ? new Color(.93f, .91f, .84f) : new Color(.8f, .82f, .85f)) * tint; main = (rebel ? new Color(1, .83f, .25f) : new Color(.98f, .8f, .35f)) * tint; track = new Color(.72f, .56f, .38f) * tint; roads = Ui.Box(window, "Roads", Mid, Vector2.zero, new(10, 10)).gameObject.AddComponent<Net>(); roads.raycastTarget = false;
            plan = Ui.Box(window, "Plan", Mid, Vector2.zero, new(480, 480)).gameObject.AddComponent<RawImage>(); plan.texture = rebel ? City.I.Map : City.I.Plain; plan.color = Skins.Hex(m.tint); plan.raycastTarget = false; line = Ui.Box(window, "Way", Mid, Vector2.zero, new(10, 10)).gameObject.AddComponent<Line>(); line.color = Ui.Pink; line.width = 9; line.raycastTarget = false;
            foreach (var p in World.Places) if (p.here) icons.Add((Ui.Pic(hole.transform, "icons/" + p.kind, Mid, Vector2.zero, new(38, 38)).rectTransform, p));
            cops.Clear(); foes.Clear(); for (var i = 0; i < 8; i++) { var q = Ui.Pic(hole.transform, "map_police", Mid, Vector2.zero, new(46, 46)); Ui.Pic(q.transform, "map_bar", Mid, Vector2.zero, new(46, 46)); cops.Add(q); } for (var i = 0; i < 6; i++) { var q = Ui.Box(hole.transform, "rival", Mid, Vector2.zero, new(10, 10)); Ui.Pic(q, "map_rival", Mid, Vector2.zero, new(40, 40)); var t = Ui.Say(q, "1", Ui.Anton, 24, Color.white, Mid, new(0, 30)); var o = t.gameObject.AddComponent<Outline>(); o.effectColor = Ui.Ink; o.effectDistance = new(2, -2); foes.Add((q, q.GetChild(0).GetComponent<Image>(), t)); } pin = Ui.Pic(hole.transform, "icons/pin", Mid, Vector2.zero, new(46, 46)).rectTransform; arrow = Ui.Pic(hole.transform, "you", Mid, Vector2.zero, new(44, 44)).rectTransform; if (rebel) Ui.Pic(all, "rim", BL, Centre, new(404, 404)); else Ui.Pic(all, "hud/" + m.frame, BL, Centre, new(400, 400));
            north = Tag(all, "yellow", Ui.Ink, "N", rebel ? 20 : 16, BL, Centre, 0, false, rebel ? 38 : 28).transform.parent as RectTransform; area = Tag(all, "pink", Ui.Ink, "NEON DOWNTOWN", rebel ? 26 : skin.labelSize, BL, new(Centre.x, rebel ? 42 : 26), 2.5f, false, rebel ? 200 : 0);
        }
        void Gauge()
        {
            var size = new Vector2(skin.w, skin.h); var box = Ui.Box(all, skin.name, BR, new(-38 - size.x / 2, 34 + size.y / 2), size); Image Whole(string art) => Ui.Pic(box, "hud/" + art, Mid, Vector2.zero, size); Whole(skin.face);
            foreach (var f in skin.fills) { var i = Whole(f.art); i.type = Image.Type.Filled; if (f.bar) { i.fillMethod = Image.FillMethod.Horizontal; i.fillOrigin = 0; } else { i.fillMethod = Image.FillMethod.Radial360; i.fillOrigin = 0; i.fillClockwise = true; i.transform.localRotation = Quaternion.Euler(0, 0, -f.start); } i.fillAmount = 0; fills.Add((i, f)); }
            foreach (var d in skin.dials) { var road = d.what == "speed"; var n = road ? 9 : 8; for (var k = 0; k <= n; k++) { var a = (d.start + d.sweep * k / n) * Mathf.Deg2Rad; Ui.Say(box, (road ? k * (Options.Miles == 1 ? 25 : 40) : k).ToString(), Ui.F(d.font), d.size, Skins.Hex(d.color), Mid, new(-Mathf.Sin(a) * d.r, -Mathf.Cos(a) * d.r)); } }
            foreach (var h in skin.needles) hands.Add((Whole(h.art).rectTransform, h));
            foreach (var t in skin.texts)
            {
                if (t.font == "seg") { for (var k = 0; k < 3; k++) { var i = Ui.Pic(box, "hud/seg0", TL, new(t.x - (k + 1) * t.size * .625f + t.size * .3f, -t.y), new(t.size * .6f, t.size), Skins.Hex(t.color)); digits.Add((i, i.color)); } continue; }
                words.Add((Ui.Say(box, t.what, Ui.F(t.font), t.size, Skins.Hex(t.color), TL, new(t.x + (t.align == 3 ? 5 : t.align == 5 ? -5 : 0), -t.y), (TextAnchor)t.align), t.what));
            }
        }
        /// The nitro: a swipe of paint that burns down. What was just spent or won shows behind it for a moment.
        void Gas(Vehicle p)
        {
            var n = p.nitro; if (n > gasWas + .015f && gasWas > 0) gasAt = Time.time; gasWas = n; float Edge(float v) => .03f + v * .95f; gas.fillAmount = Edge(n); gasLost.fillAmount = Mathf.MoveTowards(Mathf.Max(gasLost.fillAmount, gas.fillAmount), gas.fillAmount, Time.deltaTime * .16f); var beat = Mathf.PingPong(Time.time * 11, 1); var win = Mathf.Clamp01(1 - (Time.time - gasAt) / .45f); var low = n < .12f && !p.nitroOn;
            gas.color = p.nitroOn ? Color.Lerp(Color.Lerp(Nitro.Hue, Color.white, .35f), Color.white, beat * .8f) : low ? Color.Lerp(Ui.Pink, new Color(.35f, .05f, .16f), Mathf.PingPong(Time.time * 2.5f, 1)) : Color.Lerp(n > .985f ? Ui.Acid : Ui.Pink, Color.white, win); gasLost.color = new Color(1, .95f, .85f, p.nitroOn ? .9f : .45f);
            gasTip.rectTransform.anchoredPosition = new(36 - 186 + 372 * Edge(n), -90); gasTip.rectTransform.localScale = Vector3.one * (p.nitroOn ? .8f + beat * .6f : 1 + win); var c = Color.Lerp(Nitro.Hue, Color.white, .45f); gasTip.color = new Color(c.r, c.g, c.b, p.nitroOn ? 1 : win * .8f);
            var kick = p.nitroOn ? new Vector2(Mathf.PerlinNoise(Time.time * 38, 0) - .5f, Mathf.PerlinNoise(0, Time.time * 41) - .5f) * 11 : Vector2.zero; can.anchoredPosition = new Vector2(-206, -62) + kick; can.localRotation = Quaternion.Euler(0, 0, 12 + kick.x * 1.6f + win * 9); can.localScale = Vector3.one * (p.nitroOn ? 1.07f : 1 + win * .22f); Set(gasSays, p.nitroOn || n < .985f ? "" : "FULL SEND"); 
        }
        void Torn()
        {
            dash = Ui.Box(all, "Dash", BR, dashAt = new(-262, 158), new(480, 260)); dash.localRotation = Quaternion.Euler(0, 0, 2.5f); Ui.Pic(dash, "panel", Mid, new(0, -6), new(492, 236), null, 34); Ui.Pic(dash, "tape", Mid, new(-196, 108), new(120, 30), null, 0, 34);
            speed = Ui.Say(dash, "0", Ui.Anton, 136, Ui.Paper, Mid, new(68, -4), TextAnchor.MiddleRight);
            ((RectTransform)speed.transform).sizeDelta = new(260, 150);
            unit = Ui.Say(dash, "KM/H", Ui.Marker, 26, Ui.Acid, Mid, new(-24, -28), TextAnchor.MiddleCenter, -4);
            tile = Ui.Pic(dash, "tile", Mid, new(-176, 48), new(104, 104), null, 0, -7).rectTransform;
            gear = Ui.Say(tile, "1", Ui.Anton, 74, Ui.Ink, Mid, new(0, 2));
            lastGear = -1;
            for (var i = 0; i < Bars; i++) { var t = i / (Bars - 1f); revs[i] = Ui.Pic(dash, "bar", Mid, new(-204 + i * 19.4f, 88 + t * t * 12), new(23, 34 + t * t * 26)); } Ui.Pic(dash, "nos_swipe", Mid, new(36, -90), new(372, 54), new Color(1, 1, 1, .13f)); Image Swipe(Color c) { var q = Ui.Pic(dash, "nos_swipe", Mid, new(36, -90), new(372, 54), c); q.type = Image.Type.Filled; q.fillMethod = Image.FillMethod.Horizontal; return q; } gasLost = Swipe(Ui.Paper); gas = Swipe(Ui.Pink); gasTip = Ui.Pic(dash, "nos_spark", Mid, new(0, -90), new(120, 120), Color.clear); can = Ui.Pic(dash, "nos_can", Mid, new(-206, -62), new(70, 125), null, 0, 12).rectTransform; gasSays = Ui.Say(dash, "", Ui.Marker, 26, Ui.Ink, Mid, new(36, -89), TextAnchor.MiddleCenter, 2);
        }
        public void Say(string t) { said = t.ToUpperInvariant(); Ui.Refit(title, said); titleAt = Time.unscaledTime; }

        static float Part(Skins.Layer l, float v) { v = Mathf.Clamp01(v); return l.steps > 0 ? Mathf.Round(v * l.steps) / l.steps : v; }
        static void Set(Text t, string s) { if (t.text != s) t.text = s; }
        void Turn(Vehicle p, float pace, int now)
        {
            float Value(string w) => w == "rev" ? p.rpm : w == "nitro" ? p.nitro : pace / (Options.Miles == 1 ? 225 : 360);
            foreach (var (i, l) in fills) { var v = Part(l, Value(l.what)); i.fillAmount = l.bar ? l.start + (l.sweep - l.start) * v : v * l.sweep / 360; if (l.what == "nitro") { var beat = Mathf.PingPong(Time.unscaledTime * 9, 1); i.color = p.nitroOn ? Color.Lerp(Color.Lerp(Nitro.Hue, Color.white, .5f), Color.white, beat) : p.nitro < .12f ? new Color(1, 1, 1, .45f + beat * .3f) : Color.white; i.rectTransform.localScale = Vector3.one * (p.nitroOn ? 1 + beat * .018f : 1); } }
            foreach (var (h, l) in hands) h.localRotation = Quaternion.Euler(0, 0, -(l.start + l.sweep * Mathf.Clamp01(Value(l.what))));
            var whole = Mathf.RoundToInt(pace); foreach (var (t, w) in words) switch (w) { case "speed": Set(t, whole.ToString()); break; case "unit": Set(t, Options.Unit); break; case "gear": Set(t, now == 0 ? "R" : now.ToString()); break; case "rpm": Set(t, (Mathf.RoundToInt(p.rpm * 160) * 50).ToString()); break; }
            for (var k = 0; k < digits.Count; k++) { var ten = k == 0 ? 1 : k == 1 ? 10 : 100; var on = k == 0 || whole >= ten; digits[k].image.enabled = on; if (on) digits[k].image.sprite = Ui.Art("hud/seg" + whole / ten % 10); }
        }
        void Shake(Vehicle p, float pace, int now, float dt)
        {
            Set(speed, Mathf.RoundToInt(pace).ToString()); Set(unit, Options.Unit); if (now != lastGear) { lastGear = now; gear.text = now == 0 ? "R" : now.ToString(); kick = 1; } kick = Mathf.MoveTowards(kick, 0, dt * 5); tile.localScale = Vector3.one * (1 + kick * .28f); tile.localRotation = Quaternion.Euler(0, 0, -7 + kick * 14);
            for (var i = 0; i < Bars; i++) { var t = i / (Bars - 1f); var on = t < p.rpm - .02f; revs[i].color = on ? t > .82f ? Ui.Pink : t > .6f ? new Color(1, .56f, .16f) : Ui.Acid : new Color(1, 1, 1, .11f); } Gas(p);
            var tick = Mathf.Floor(Time.time * 14); var rattle = p.nitroOn ? 5 : p.rpm > .95f ? 2 : 0; dash.anchoredPosition = dashAt + new Vector2(Mathf.PerlinNoise(tick, 0) - .5f, Mathf.PerlinNoise(0, tick) - .5f) * rattle;
        }
        /// Pulls a point back onto the map's edge, round or square.
        Vector2 Edge(Vector2 d, float r) { var far = skin.map.round ? d.magnitude : Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)); return far > r ? d * (r / far) : d; }
        /// Puts an icon on the mini map; far ones slide along the rim if they matter.
        void Pin(RectTransform i, Vector3 at, Vector3 me, float metres, bool always, float turn) { var r = skin.map.r; Vector2 d = Quaternion.Euler(0, 0, turn) * new Vector3((at.x - me.x) * r / metres, (at.z - me.z) * r / metres, 0); var show = always || (Edge(d, r) - d).sqrMagnitude < 1; if (i.gameObject.activeSelf != show) i.gameObject.SetActive(show); if (show) i.anchoredPosition = Edge(d, r - 22); }
        void LateUpdate()
        {
            if (built != Options.Skin * 2 + Options.Miles) Build(); var g = Game.I; var p = g.player; if (!p) return; var dt = Time.deltaTime; var me = p.transform.position; var fast = Mathf.Clamp01(Mathf.Abs(p.speed) / 70); var pace = Options.Speed(Mathf.Abs(p.speed)); var now = p.speed < -1 ? 0 : p.gear;
            var up = PMW.Mirror.Up; mirror.gameObject.SetActive(up); var low = up ? 118 : 0f; if (low != mirrorAt) { mirrorAt = low; ((RectTransform)goal.transform.parent).anchoredPosition = new(0, -58 - low); ((RectTransform)stunt.transform.parent).anchoredPosition = new(0, -132 - low); }
            if (rebel) Shake(p, pace, now, dt); else Turn(p, pace, now); var choosing = Menu.Choosing; canvas.sortingOrder = choosing ? 410 : 10;   // while choosing a look, it shows on top of the menu
            // The map looks further ahead the faster we go.
            var metres = Mathf.Lerp(150, 290, fast); scale = Mathf.Lerp(scale, metres, 1 - Mathf.Exp(-2 * dt)); if (scale < 100) scale = metres; var c = City.I; var span = scale * 480 / skin.map.r; var size = new Vector2(span / (c.Map.width * .5f), span / (c.Map.height * .5f)); plan.uvRect = new Rect(c.MapUV(me) - size / 2, size); var whole = World.Size * World.Metres; var spot = World.ToMap(me); var part = new Vector2(span / whole.x, span / whole.y); land.uvRect = new Rect(new Vector2(spot.x / World.Size.x, 1 - spot.y / World.Size.y) - part / 2, part);
            var turn = Options.NorthUp == 1 ? 0 : g.cam.transform.eulerAngles.y; window.localRotation = Quaternion.Euler(0, 0, turn); arrow.localRotation = Quaternion.Euler(0, 0, turn - p.transform.eulerAngles.y); var a = (90 + turn) * Mathf.Deg2Rad; north.anchoredPosition = Centre + Edge(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 400, skin.map.r + (rebel ? 0 : 3));
            if (Time.unscaledTime > guideAt) { guideAt = Time.unscaledTime + .15f; World.Guide(); Island.I.Around(me, scale * 2.1f + 60, near); }
            var k = skin.map.r / scale; Vector2 To(Vector3 w) => new((w.x - me.x) * k, (w.z - me.z) * k); roads.lines.Clear(); foreach (var (from, end, wide, kind) in near) roads.lines.Add((To(from), To(end), Mathf.Max(3, wide * k), kind == 0 ? track : kind >= 4 ? main : street)); roads.SetVerticesDirty();
            line.points.Clear(); if (World.Waypoint != null && World.Way.Count > 1) { var i = Mathf.Min(World.Done, World.Way.Count - 2); line.points.Add(To(World.Beside(me, World.Way[i], World.Way[i + 1]))); for (var n = i + 1; n < World.Way.Count; n++) { var q = To(World.Way[n]); line.points.Add(q); if (q.magnitude > 360) break; } } line.SetVerticesDirty();
            foreach (var (icon, place) in icons) Pin(icon, World.ToGame(new(place.x, place.y)), me, scale, false, turn);
            { var n = 0; foreach (var c_ in Police.Hunting) { if (n >= cops.Count) break; var dot = cops[n]; Pin(dot.rectTransform, c_.transform.position, me, scale, true, turn); dot.transform.localRotation = Quaternion.Euler(0, 0, turn - c_.transform.eulerAngles.y); dot.transform.GetChild(0).GetComponent<Image>().color = (Time.time * 3 + n * .5f) % 1 < .5f ? new Color(1, .1f, .12f) : new Color(.12f, .35f, 1); n++; } for (; n < cops.Count; n++) if (cops[n].gameObject.activeSelf) cops[n].gameObject.SetActive(false); }
            { var n = 0; foreach (var (car, place, boss) in Spots.Others) { if (n >= foes.Count) break; var (box, head, number) = foes[n]; Pin(box, car.transform.position, me, scale, true, turn); head.transform.localRotation = Quaternion.Euler(0, 0, turn - car.transform.eulerAngles.y); head.rectTransform.sizeDelta = Vector2.one * (boss ? 50 : 38); head.color = boss ? new Color(1, .12f, .14f) : new Color(1, .5f, .08f); number.text = place.ToString(); box.SetAsLastSibling(); n++; } for (; n < foes.Count; n++) if (foes[n].box.gameObject.activeSelf) foes[n].box.gameObject.SetActive(false); arrow.SetAsLastSibling(); }
            var to = World.Waypoint; if (to != null) { var at = World.ToGame(to.Value); Pin(pin, at, me, scale, true, turn); if (World.Arrived && !Spots.Running && !g.Parking) { Say("You are here"); World.Go(null); } else Ui.Refit(goal, $"{World.Hint}      {(World.WaypointName ?? "Waypoint").ToUpperInvariant()}  {Options.Far(World.Remaining)}"); } else pin.gameObject.SetActive(false); goalPaper.gameObject.SetActive(World.Waypoint != null && !choosing);
            var st = Stunts.I; if (st) { var live = st.Live != ""; var age = Time.unscaledTime - st.LastAt; var vis = choosing ? 0 : live ? 1 : Mathf.Clamp01(2.6f - age); if (vis > 0) Ui.Refit(stunt, live ? st.Live : st.Last); stuntPaper.color = new Color(stuntBack.r, stuntBack.g, stuntBack.b, stuntBack.a * vis); stunt.color = new Color(stuntInk.r, stuntInk.g, stuntInk.b, vis); stuntPaper.transform.localScale = Vector3.one * (live ? 1 : 1 + .35f * Mathf.Exp(-age * 12)); rep.transform.parent.gameObject.SetActive(!choosing); if (shown != Stunts.Rep) { shown = Stunts.Rep; Ui.Refit(rep, $"REP {shown:N0}"); } }
            Ui.Refit(clock, Sky.Clock, 150); Ui.Refit(sky, Sky.Weather);
            Ui.Refit(area, World.Area(World.ToMap(me)).ToUpperInvariant(), rebel ? 200 : 0); var show = choosing ? 0 : Mathf.Clamp01(2.4f - (Time.unscaledTime - titleAt)); titlePaper.color = new Color(titleBack.r, titleBack.g, titleBack.b, titleBack.a * show); title.color = new Color(titleInk.r, titleInk.g, titleInk.b, show); titlePaper.transform.localScale = Vector3.one * (1 + (rebel ? .5f : .08f) * Mathf.Exp(-(Time.unscaledTime - titleAt) * 14)); if (Time.timeSinceLevelLoad > 40) helpGroup.alpha = Mathf.MoveTowards(helpGroup.alpha, 0, dt); helpGroup.gameObject.SetActive(!choosing);
        }
    }
}
