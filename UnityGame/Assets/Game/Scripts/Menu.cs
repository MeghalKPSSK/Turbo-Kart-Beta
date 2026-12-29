using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.UI;
namespace PMW
{
    /// Esc: the world stops and the paper comes out. Map, garage, settings.
    public class Menu : MonoBehaviour
    {
        public static bool Open { get; private set; } public static float Rev; public static bool Garage => Open && I.tab == 1; public static bool Choosing => Open && I.tab == 2; static Menu I;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Open = false; I = null; dressed.Clear(); }
        class Button { public RectTransform box; public Action press; public Image back; public int page; public Color rest = Color.white; }
        readonly List<Button> buttons = new(); readonly RectTransform[] pages = new RectTransform[3]; readonly Text[] tabs = new Text[3]; int tab, since; RectTransform root; Image shade; static readonly Vector2 Mid = new(.5f, .5f), TL = new(0, 1), BL = new(0, 0), TR = new(1, 1), BR = new(1, 0); static readonly string[] Names = { "MAP", "GARAGE", "SETTINGS" };

        public static void Show(int page) { if (!I) { I = new GameObject("Menu").AddComponent<Menu>(); I.Build(); } Open = true; Sound.Play("paper", .7f); I.since = Time.frameCount; Time.timeScale = 0; I.root.gameObject.SetActive(true); I.Turn(page); I.Centre(); }
        public static void Hide() { if (!Open) return; Open = false; Time.timeScale = 1; Sound.Play("paper", .5f, 1.15f); if (I && I.root) I.root.gameObject.SetActive(false); }
        void OnDestroy() { Open = false; Time.timeScale = 1; }

        Button Press(RectTransform box, int page, Action press, Image back = null) { var b = new Button { box = box, press = press, page = page, back = back, rest = back ? back.color : Color.white }; buttons.Add(b); return b; }
        Text Label(Transform on, string paper, string words, int size, Vector2 anchor, Vector2 at, float turn, float min, int page, Action press, Vector2? pivot = null) { var t = Ui.Strip(on, paper, words, Ui.Anton, size, paper == "black" ? Ui.Paper : Ui.Ink, anchor, at, turn, min, pivot); var i = t.transform.parent.GetComponent<Image>(); Press((RectTransform)i.transform, page, press, i); return t; }

        void Build()
        {
            Ui.Canvas(gameObject, 400); root = Ui.Fill(transform, "All"); shade = Ui.Fill(root, "Shade").gameObject.AddComponent<Image>(); shade.color = new Color(.05f, .045f, .07f, .82f); shade.raycastTarget = false; for (var i = 0; i < 3; i++) pages[i] = Ui.Fill(root, Names[i]); Map(pages[0]); Cars(pages[1]); Choices(pages[2]);
            var top = Ui.Box(root, "Top", new(.5f, 1), new(0, 0), new(10, 10)); var logo = Ui.Box(root, "Logo", TL, new(120, -62), new(176, 114)).gameObject.AddComponent<RawImage>(); logo.texture = Resources.Load<Texture2D>("Title/logo"); logo.raycastTarget = false; logo.transform.localRotation = Quaternion.Euler(0, 0, 3);
            for (var i = 0; i < 3; i++) { var k = i; tabs[i] = Label(root, "black", Names[i], 40, TL, new(340 + i * 250, -56), i % 2 == 0 ? -1.5f : 1.5f, 220, -1, () => Turn(k)); } Label(root, "yellow", "BACK TO THE STREET", 30, TR, new(-330, -56), -1, 0, -1, Hide); Label(root, "pink", "QUIT", 30, TR, new(-92, -56), 2, 110, -1, Quit);
        }
        void Turn(int page) { if (tab != page) Sound.Play("paper", .6f, 1.1f); tab = page; for (var i = 0; i < 3; i++) { pages[i].gameObject.SetActive(i == page); var back = tabs[i].transform.parent.GetComponent<Image>(); back.sprite = Ui.Art(i == page ? "pink" : "black", 14); tabs[i].color = i == page ? Ui.Ink : Ui.Paper; } shade.color = new Color(.05f, .045f, .07f, page == 1 ? 0 : .86f); if (page == 1) Refresh(); }
        static void Quit()
        {
            Hide();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ the map
        static readonly (string kind, string name)[] Legend = { ("street", "Street race"), ("circuit", "Circuit"), ("drag", "Drag race"), ("offroad", "Off-road"), ("boss", "Rebel boss"), ("police", "Police"), ("garage", "Garage"), ("cars", "Car dealer"), ("bikes", "Bike dealer"), ("safe", "Safe house"), ("hospital", "Hospital"), ("school", "School"), ("university", "University"), ("ground", "Sports ground"), ("fire", "Fire station"), ("fuel", "Fuel"), ("mall", "Shops"), ("photo", "Photo spot"), ("port", "Port"), ("ramp", "Stunt ramp") };
        RawImage island, streets; RectTransform view, you, flag, tip; Text tipText, status; Line route; readonly List<(RectTransform icon, World.Place place)> icons = new(); readonly List<(RectTransform tag, World.Place place)> areas = new(); readonly HashSet<string> hidden = new(); readonly Dictionary<string, CanvasGroup> keys = new(); Vector2 centre; float zoom = 1.4f; Vector2 held; bool dragging; float moved; World.Place under;
        void Map(RectTransform page)
        {
            view = Ui.Fill(page, "View"); view.offsetMin = new(330, 86); view.offsetMax = new(-34, -118); view.gameObject.AddComponent<RectMask2D>(); island = Ui.Fill(view, "Island").gameObject.AddComponent<RawImage>(); island.texture = Resources.Load<Texture2D>("World/island"); island.raycastTarget = false; streets = Ui.Box(view, "Streets", Mid, Vector2.zero, new(10, 10)).gameObject.AddComponent<RawImage>(); streets.texture = City.I.Map; streets.raycastTarget = false;
            route = Ui.Box(view, "Route", Mid, Vector2.zero, new(10, 10)).gameObject.AddComponent<Line>(); route.color = Ui.Pink; route.raycastTarget = false;
            foreach (var p in World.Places) if (p.kind == "area") { var r = Ui.Box(view, p.name, Mid, Vector2.zero, new(10, 10)); Ui.Strip(r, "black", p.name.ToUpperInvariant(), Ui.Anton, 26, Ui.Paper, Mid, Vector2.zero, -1.5f); areas.Add((r, p)); }
            foreach (var p in World.Places) if (p.kind != "area") icons.Add((Ui.Pic(view, "icons/" + p.kind, Mid, Vector2.zero, new(44, 44)).rectTransform, p));
            flag = Ui.Pic(view, "icons/pin", Mid, Vector2.zero, new(60, 60)).rectTransform; you = Ui.Pic(view, "you", Mid, Vector2.zero, new(58, 58)).rectTransform; tip = Ui.Box(view, "Tip", Mid, Vector2.zero, new(10, 10)); tipText = Ui.Strip(tip, "yellow", "-", Ui.Anton, 24, Ui.Ink, Mid, Vector2.zero, -1);
            var frame = Ui.Pic(page, "panel", TL, new(172, -560), new(300, 868), null, 34, .6f); Ui.Pic(page, "tape", TL, new(172, -128), new(130, 32), null, 0, -4); Ui.Say(page, "click to show or hide", Ui.Typed, 17, new(1, 1, 1, .6f), TL, new(172, -166));
            for (var i = 0; i < Legend.Length; i++) { var (kind, name) = Legend[i]; var row = Ui.Box(page, name, TL, new(172, -198 - i * 40), new(270, 38)); Ui.Pic(row, "icons/" + kind, new(0, .5f), new(28, 0), new(40, 40)); Ui.Say(row, name.ToUpperInvariant(), Ui.Anton, 22, Ui.Paper, new(0, .5f), new(62, 0), TextAnchor.MiddleLeft); keys[kind] = row.gameObject.AddComponent<CanvasGroup>(); Press(row, 0, () => { if (!hidden.Add(kind)) hidden.Remove(kind); keys[kind].alpha = hidden.Contains(kind) ? .3f : 1; }); }
            status = Ui.Strip(page, "black", "-", Ui.Anton, 26, Ui.Acid, new(.5f, 0), new(150, 46), 0); Label(page, "yellow", "+", 36, BR, new(-74, 210), 3, 64, 0, () => Zoom(1.5f, Vector2.zero)); Label(page, "yellow", "-", 36, BR, new(-74, 136), -3, 64, 0, () => Zoom(1 / 1.5f, Vector2.zero)); Label(page, "pink", "ME", 24, BR, new(-150, 136), 2, 70, 0, Centre);
        }
        void Centre() { centre = World.ToMap(Game.I.player.transform.position); }
        void Zoom(float by, Vector2 at) { var before = centre + new Vector2(at.x, -at.y) / zoom; zoom = Mathf.Clamp(zoom * by, Mathf.Max(view.rect.width / World.Size.x, view.rect.height / World.Size.y), 16); centre = before - new Vector2(at.x, -at.y) / zoom; }
        Vector2 On(Vector2 m) => new((m.x - centre.x) * zoom, -(m.y - centre.y) * zoom);
        void Chart(Mouse mouse, Keyboard k)
        {
            var dt = Time.unscaledDeltaTime; var scaled = Mathf.Max(.01f, view.lossyScale.x); RectTransformUtility.ScreenPointToLocalPointInRectangle(view, mouse != null ? mouse.position.ReadValue() : Vector2.zero, null, out var m); m -= view.rect.center; var inside = mouse != null && RectTransformUtility.RectangleContainsScreenPoint(view, mouse.position.ReadValue(), null); foreach (var b in buttons) if (b.page == 0 && Over(b, mouse)) inside = false;
            if (inside) { var wheel = mouse.scroll.ReadValue().y; if (Mathf.Abs(wheel) > .01f) Zoom(Mathf.Pow(1.18f, Mathf.Clamp(wheel, -3, 3)), m); if (mouse.leftButton.wasPressedThisFrame) { dragging = true; moved = 0; held = m; } }
            if (dragging) { var d = m - held; held = m; moved += d.magnitude; centre -= new Vector2(d.x, -d.y) / zoom; if (!mouse.leftButton.isPressed) { dragging = false; if (moved < 7) Click(m); } }
            if (k != null) { var pan = new Vector2((k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0), (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0) - (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0)); centre += pan * (900 * dt / zoom); if (k.equalsKey.isPressed) Zoom(1 + 1.8f * dt, Vector2.zero); if (k.minusKey.isPressed) Zoom(1 - 1.8f * dt, Vector2.zero); if (k.xKey.wasPressedThisFrame) World.Go(null); if (k.tKey.wasPressedThisFrame && World.Waypoint != null) { Hide(); Game.I.Jump(World.ToGame(World.Waypoint.Value)); return; } if (k.cKey.wasPressedThisFrame) Centre(); }
            Zoom(1, Vector2.zero); var size = World.Size; var half = view.rect.size / 2 / zoom; centre.x = Mathf.Clamp(centre.x, Mathf.Min(half.x, size.x / 2), Mathf.Max(size.x - half.x, size.x / 2)); centre.y = Mathf.Clamp(centre.y, Mathf.Min(half.y, size.y / 2), Mathf.Max(size.y - half.y, size.y / 2));
            island.uvRect = new Rect((centre.x - half.x) / size.x, 1 - (centre.y + half.y) / size.y, half.x * 2 / size.x, half.y * 2 / size.y);
            // Close up, the streets you can drive today are laid over the painting.
            var c = City.I; Vector2 lo = World.ToMap(new(c.Bounds.xMin - 20, 0, c.Bounds.yMin - 20)), hi = lo + new Vector2(c.Map.width, -c.Map.height) * .5f / World.Metres; streets.rectTransform.anchoredPosition = On((lo + hi) / 2); streets.rectTransform.sizeDelta = new(Mathf.Abs(hi.x - lo.x) * zoom, Mathf.Abs(hi.y - lo.y) * zoom); streets.color = new Color(1, 1, 1, Mathf.InverseLerp(3.2f, 5, zoom));
            under = null; var nearest = 30f; var big = Mathf.Lerp(34, 58, Mathf.InverseLerp(1, 6, zoom)); foreach (var (icon, p) in icons) { var at = On(new(p.x, p.y)); var show = !hidden.Contains(p.kind) && Mathf.Abs(at.x) < view.rect.width / 2 + 40 && Mathf.Abs(at.y) < view.rect.height / 2 + 40; if (icon.gameObject.activeSelf != show) icon.gameObject.SetActive(show); if (!show) continue; icon.anchoredPosition = at; icon.sizeDelta = Vector2.one * big; icon.localScale = Vector3.one; var d = Vector2.Distance(at, m); if (inside && d < nearest) { nearest = d; under = p; } }
            foreach (var (icon, p) in icons) if (p == under) { icon.localScale = Vector3.one * 1.35f; icon.SetAsLastSibling(); }
            foreach (var (tag, p) in areas) { tag.anchoredPosition = On(new(p.x, p.y)); tag.gameObject.SetActive(zoom < 6); tag.localScale = Vector3.one * Mathf.Lerp(.82f, 1.15f, Mathf.InverseLerp(1, 3, zoom)); }
            you.anchoredPosition = On(World.ToMap(Game.I.player.transform.position)); you.localRotation = Quaternion.Euler(0, 0, -Game.I.player.transform.eulerAngles.y); you.localScale = Vector3.one * (1 + .12f * Mathf.Sin(Time.unscaledTime * 5)); you.SetAsLastSibling(); flag.gameObject.SetActive(World.Waypoint != null); if (World.Waypoint != null) { flag.anchoredPosition = On(World.Waypoint.Value) + new Vector2(0, 22); flag.SetAsLastSibling(); }
            route.points.Clear(); foreach (var p in World.Route) route.points.Add(On(p)); route.width = Mathf.Lerp(7, 14, Mathf.InverseLerp(1, 6, zoom)); route.SetVerticesDirty();
            tip.gameObject.SetActive(under != null); if (under != null) { Ui.Refit(tipText, under.name.ToUpperInvariant() + (under.kind is "street" or "circuit" or "drag" or "offroad" or "boss" ? "  ·  RACE COMING SOON" : "")); tip.anchoredPosition = On(new(under.x, under.y)) + new Vector2(0, 52); tip.SetAsLastSibling(); }
            Ui.Refit(status, World.Waypoint != null ? $"{(World.WaypointName ?? "Waypoint").ToUpperInvariant()}   {Options.Far(World.Remaining)}      T  JUMP THERE      X  CLEAR" : "CLICK  SET WAYPOINT      DRAG  MOVE      SCROLL  ZOOM      C  FIND ME      ESC  BACK");
        }
        void Click(Vector2 m) { if (under != null) World.Go(new(under.x, under.y), under.name); else World.Go(centre + new Vector2(m.x, -m.y) / zoom); }

        // ------------------------------------------------------------------ the garage: the real thing, parked behind the paper
        static readonly Color[] Paints = { new(1, .48f, .14f), new(.75f, .05f, .08f), new(.95f, .8f, .1f), new(.07f, .56f, .48f), new(.1f, .42f, .86f), new(.32f, .1f, .55f), new(1, .18f, .5f), new(.9f, .9f, .88f), new(.45f, .47f, .5f), new(.05f, .05f, .06f) };
        readonly Dictionary<string, (Text words, Image back)> machines = new(); static readonly Dictionary<string, (Color paint, int stripes)> dressed = new(); readonly Image[][] stats = new Image[4][]; Text machine, kind;
        void Cars(RectTransform page)
        {
            Ui.Pic(page, "panel", TL, new(300, -560), new(560, 850), null, 34, .5f); Ui.Say(page, "CARS", Ui.Marker, 34, Ui.Pink, TL, new(172, -180), TextAnchor.MiddleCenter, 2); Ui.Say(page, "BIKES", Ui.Marker, 34, Ui.Pink, TL, new(432, -180), TextAnchor.MiddleCenter, -2); int a = 0, b = 0;
            foreach (var s in Spec.All.Values) { var id = s.id; var at = new Vector2(s.bike ? 432 : 172, -236 - (s.bike ? b++ : a++) * 58); var t = Label(page, "black", s.name.ToUpperInvariant(), 23, TL, at, 0, 244, 1, () => Pick(id)); machines[id] = (t, t.transform.parent.GetComponent<Image>()); }
            machine = Ui.Strip(page, "pink", "-", Ui.Marker, 60, Ui.Ink, BR, new(-60, 330), -2, 0, new(1, .5f)); kind = Ui.Strip(page, "tape", "-", Ui.Typed, 24, Ui.Ink, BR, new(-90, 266), 1, 0, new(1, .5f)); Ui.Pic(page, "panel", BR, new(-330, 132), new(580, 216), null, 34, -.5f); var names = new[] { "SPEED", "PUSH", "GRIP", "TOUGH" };
            for (var i = 0; i < 4; i++) { Ui.Say(page, names[i], Ui.Anton, 24, Ui.Paper, BR, new(-590, 198 - i * 42), TextAnchor.MiddleLeft); stats[i] = new Image[12]; for (var n = 0; n < 12; n++) stats[i][n] = Ui.Pic(page, "bar", BR, new(-470 + n * 33, 198 - i * 42), new(38, 28)); }
            for (var i = 0; i < Paints.Length; i++) { var c = Paints[i]; var spot = Ui.Pic(page, "tile", BL, new(690 + i * 62, 120), new(56, 56), c, 0, i % 2 * 8 - 4); spot.sprite = Ui.Art("bar"); Press(spot.rectTransform, 1, () => Paint(c), spot); } Ui.Say(page, "PAINT", Ui.Marker, 28, Ui.Acid, BL, new(690, 176), TextAnchor.MiddleCenter, 3); Label(page, "yellow", "CHANGE STRIPES", 26, BL, new(790, 56), -1, 0, 1, Stripe);
        }
        void Pick(string id) { var t = Game.I.player.transform; Game.I.Drive(id, t.position, t.rotation); Dress(); Refresh(); }
        public static void Dress() { var p = Game.I.player; if (!dressed.TryGetValue(p.spec.id, out var d)) return; p.body.SetColor("_Paint", d.paint); if (p.spec.bike) p.body.SetColor("_Color", d.paint); p.body.SetFloat("_Livery", d.stripes); }
        (Color paint, int stripes) Now() { var p = Game.I.player; return dressed.TryGetValue(p.spec.id, out var d) ? d : (p.spec.paint, 0); }
        void Paint(Color c) { dressed[Game.I.player.spec.id] = (c, Now().stripes); Dress(); } void Stripe() { if (Game.I.player.spec.bike) return; var d = Now(); dressed[Game.I.player.spec.id] = (d.paint, (d.stripes + 1) % 4); Dress(); }
        void Refresh() { var s = Game.I.player.spec; foreach (var (id, m) in machines) { m.back.sprite = Ui.Art(id == s.id ? "yellow" : "black", 14); m.words.color = id == s.id ? Ui.Ink : Ui.Paper; } Ui.Refit(machine, s.name.ToUpperInvariant()); Ui.Refit(kind, s.bike ? "motorcycle" : "car"); var v = new[] { s.speed, s.accel, s.handling, s.armor }; for (var i = 0; i < 4; i++) for (var n = 0; n < 12; n++) stats[i][n].color = n < v[i] * 2 ? i % 2 == 0 ? Ui.Acid : Ui.Pink : new Color(1, 1, 1, .12f); }

        // ------------------------------------------------------------------ settings
        void Choices(RectTransform whole)
        {
            // Kept narrow, so the look being picked shows live on both sides.
            var page = Ui.Box(whole, "Sheet", Mid, new(-55, 0), new(10, 10)); page.localScale = Vector3.one * .88f; Ui.Pic(page, "panel", Mid, new(0, -40), new(1120, 700), null, 34, -.4f); Ui.Pic(page, "tape", Mid, new(-480, 304), new(170, 40), null, 0, 24); var y = 238f;
            void Row(string name, string[] options, Func<int> get, Action<int> set) { var at = y; y -= 64; Ui.Say(page, name, Ui.Anton, 32, Ui.Paper, Mid, new(-480, at), TextAnchor.MiddleLeft); var t = Ui.Strip(page, "tape", options[Mathf.Clamp(get(), 0, options.Length - 1)].ToUpperInvariant(), Ui.Anton, 27, Ui.Ink, Mid, new(300, at), 0, 300); void Step(int d) { var n = (get() + d + options.Length) % options.Length; set(n); t.text = options[n].ToUpperInvariant(); Options.Apply(); } Label(page, "pink", "<", 27, Mid, new(100, at), 2, 60, 2, () => Step(-1)); Label(page, "pink", ">", 27, Mid, new(500, at), -2, 60, 2, () => Step(1)); }
            Row("SPEEDO & MAP", Skins.Names, () => Options.Skin, v => Options.Skin = v); Row("SOUND", new[] { "Off", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10" }, () => Options.Sound, v => Options.Sound = v); Row("MUSIC", new[] { "Off", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10" }, () => Options.Music, v => Options.Music = v); Row("SPEED IN", new[] { "km/h", "mph" }, () => Options.Miles, v => Options.Miles = v); Row("TRAFFIC", new[] { "None", "Light", "Normal", "Heavy" }, () => Options.Cars, v => Options.Cars = v); Row("MIRROR", new[] { "Off", "On" }, () => Options.Mirror, v => Options.Mirror = v); Row("VIEW", Game.Views, () => Options.Camera, v => Options.Camera = v); Row("MINI MAP", new[] { "Turns with me", "North up" }, () => Options.NorthUp, v => Options.NorthUp = v); Row("GRAPHICS", new[] { "Fast", "Balanced", "Best" }, () => Options.Quality, v => Options.Quality = v);
        }

        bool Over(Button b, Mouse mouse) => mouse != null && b.box.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(b.box, mouse.position.ReadValue(), null);
        void Update()
        {
            if (!Open || Time.frameCount == since) return; var k = Keyboard.current; var mouse = Mouse.current; Button hot = null; foreach (var b in buttons) if ((b.page < 0 || b.page == tab) && Over(b, mouse)) hot = b;
            foreach (var b in buttons) { if (b.page >= 0 && b.page != tab) continue; var s = b == hot ? 1.06f : 1; b.box.localScale = Vector3.one * Mathf.Lerp(b.box.localScale.x, s, .35f); } if (hot != null && mouse.leftButton.wasPressedThisFrame) { Sound.Play("tick", .5f); hot.press(); } if (!Open) return;
            if (tab == 0) Chart(mouse, k); if (k == null) return; if (k.escapeKey.wasPressedThisFrame || tab == 0 && k.mKey.wasPressedThisFrame) { Hide(); return; } if (k.eKey.wasPressedThisFrame) Turn((tab + 1) % 3); if (k.qKey.wasPressedThisFrame) Turn((tab + 2) % 3);
        }
        /// The camera while the garage is open.
        public static void Look(Transform cam, Transform car, bool bike) { var a = Time.unscaledTime * 14; var at = car.position + Quaternion.Euler(0, a, 0) * new Vector3(0, 0, bike ? 4.6f : 6.8f); at.y = Mathf.Max(car.position.y, City.Height(at.x, at.z)) + 1.5f; cam.position = at; cam.rotation = Quaternion.LookRotation(car.position + Vector3.up * .55f - at); cam.position += cam.right * -.9f; }
    }
}
