using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.UI;
namespace PMW
{
    /// Esc: the world stops and the paper comes out. Map, garage, settings and save.
    public partial class Menu : MonoBehaviour
    {
        public static bool Open { get; private set; } public static float Rev; public static bool Shopping => Open && I.tab == 1 && Spots.Visiting != ""; public static bool Choosing => Open && I.tab == 2; static Menu I;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Open = false; I = null; }
        class Button { public RectTransform box; public Action press; public Image back; public int page; public Color rest = Color.white; }
        readonly List<Button> buttons = new(); readonly RectTransform[] pages = new RectTransform[5]; readonly Text[] tabs = new Text[5]; int tab, since; RectTransform root; Image shade; static readonly Vector2 Mid = new(.5f, .5f), TL = new(0, 1), BL = new(0, 0), TR = new(1, 1), BR = new(1, 0); static readonly string[] Names = { "MAP", "GARAGE", "SETTINGS", "SAVE", "THE WALL" };
        RectTransform controlsSheet; readonly Text[] controlLabels = new Text[ControlBindings.Actions.Length]; bool controlsOpen; int bindingAction = -1;
        RectTransform saveSheet, saveConfirmSheet; Text saveConfirmHeading, saveConfirmMessage, saveConfirmNote;
        Button saveConfirmOverwrite, saveConfirmCancel; bool saveOpen, saveConfirmOpen; int pendingSaveSlot, saveConfirmSelected;

        public static void Show(int page) { if (!I) { I = new GameObject("Menu").AddComponent<Menu>(); I.Build(); } Open = true; Sound.Play("paper", .7f); I.since = Time.frameCount; Time.timeScale = 0; I.root.gameObject.SetActive(true); I.Turn(page); I.Centre(); }
        public static void Hide() { if (!Open) return; I.typing = false; Open = false; Time.timeScale = 1; Sound.Play("paper", .5f, 1.15f); if (I && I.root) I.root.gameObject.SetActive(false); if (Spots.Visiting != "") Spots.Left(); }
        void OnDestroy() { Open = false; Time.timeScale = 1; }

        Button Press(RectTransform box, int page, Action press, Image back = null) { var b = new Button { box = box, press = press, page = page, back = back, rest = back ? back.color : Color.white }; buttons.Add(b); return b; }
        Text Label(Transform on, string paper, string words, int size, Vector2 anchor, Vector2 at, float turn, float min, int page, Action press, Vector2? pivot = null) { var t = Ui.Strip(on, paper, words, Ui.Anton, size, paper == "black" ? Ui.Paper : Ui.Ink, anchor, at, turn, min, pivot); var i = t.transform.parent.GetComponent<Image>(); Press((RectTransform)i.transform, page, press, i); return t; }

        void Build()
        {
            Ui.Canvas(gameObject, 400); root = Ui.Fill(transform, "All"); shade = Ui.Fill(root, "Shade").gameObject.AddComponent<Image>(); shade.color = new Color(.05f, .045f, .07f, .82f); shade.raycastTarget = false; for (var i = 0; i < pages.Length; i++) pages[i] = Ui.Fill(root, Names[i]);
            Map(pages[0]); Cars(pages[1]); Choices(pages[2]); BuildSaveSheet(pages[3]); Wall(pages[4]);
            var top = Ui.Box(root, "Top", new(.5f, 1), new(0, 0), new(10, 10)); var logo = Ui.Box(root, "Logo", TL, new(120, -62), new(176, 114)).gameObject.AddComponent<RawImage>(); logo.texture = Resources.Load<Texture2D>("Title/logo"); logo.raycastTarget = false; logo.transform.localRotation = Quaternion.Euler(0, 0, 3);
            for (var i = 0; i < tabs.Length; i++) { var k = i; tabs[i] = Label(root, "black", Names[i], 34, TL, new(320 + i * 206, -56), i % 2 == 0 ? -1.5f : 1.5f, 184, -1, () => Turn(k)); }
            Label(root, "yellow", "BACK TO THE STREET", 30, TR, new(-330, -56), -1, 0, -1, Hide); Label(root, "pink", "QUIT", 30, TR, new(-92, -56), 2, 110, -1, Quit);
        }
        void Turn(int page)
        {
            if (Police.Chasing && page == 3) page = 2;
            if (tab != page) Sound.Play("paper", .6f, 1.1f);
            tab = page; controlsOpen = false; saveOpen = page == 3; bindingAction = -1;
            if (controlsSheet) controlsSheet.gameObject.SetActive(false);
            if (saveSheet) saveSheet.gameObject.SetActive(page == 3);
            for (var i = 0; i < pages.Length; i++) if (pages[i]) pages[i].gameObject.SetActive(i == page);
            for (var i = 0; i < tabs.Length; i++)
            {
                var back = tabs[i].transform.parent.GetComponent<Image>();
                back.sprite = Ui.Art(i == page ? "pink" : "black", 14);
                tabs[i].color = i == page ? Ui.Ink : Ui.Paper;
            }
            tabs[3].transform.parent.gameObject.SetActive(!Police.Chasing);
            shade.color = new Color(.05f, .045f, .07f, page == 1 && Spots.Visiting != "" ? 0 : page == 4 ? .95f : .86f);
            if (page == 1) Open_(); if (page == 4) DrawWall();
            if (page == 3) RefreshSaveSheet();
            typing = false;
        }
        static void Quit()
        {
            Hide();
            SaveSystem.AutoSave("MAIN MENU");
            Title.Show();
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
            status = Ui.Strip(page, "black", "-", Ui.Anton, 26, Ui.Acid, new(.5f, 0), new(150, 46), 0); Label(page, "yellow", "+", 36, BR, new(-74, 210), 3, 64, 0, () => Closer(1.5f, Vector2.zero)); Label(page, "yellow", "-", 36, BR, new(-74, 136), -3, 64, 0, () => Closer(1 / 1.5f, Vector2.zero)); Label(page, "pink", "ME", 24, BR, new(-150, 136), 2, 70, 0, Centre);
        }
        void Centre() { centre = World.ToMap(Game.I.player.transform.position); }
        void Closer(float by, Vector2 at) { var before = centre + new Vector2(at.x, -at.y) / zoom; zoom = Mathf.Clamp(zoom * by, Mathf.Max(view.rect.width / World.Size.x, view.rect.height / World.Size.y), 16); centre = before - new Vector2(at.x, -at.y) / zoom; }
        Vector2 On(Vector2 m) => new((m.x - centre.x) * zoom, -(m.y - centre.y) * zoom);
        void Chart(Mouse mouse, Keyboard k)
        {
            var dt = Time.unscaledDeltaTime; var scaled = Mathf.Max(.01f, view.lossyScale.x); RectTransformUtility.ScreenPointToLocalPointInRectangle(view, mouse != null ? mouse.position.ReadValue() : Vector2.zero, null, out var m); m -= view.rect.center; var inside = mouse != null && RectTransformUtility.RectangleContainsScreenPoint(view, mouse.position.ReadValue(), null); foreach (var b in buttons) if (b.page == 0 && Over(b, mouse)) inside = false;
            if (inside) { var wheel = mouse.scroll.ReadValue().y; if (Mathf.Abs(wheel) > .01f) Closer(Mathf.Pow(1.18f, Mathf.Clamp(wheel, -3, 3)), m); if (mouse.leftButton.wasPressedThisFrame) { dragging = true; moved = 0; held = m; } }
            if (dragging) { var d = m - held; held = m; moved += d.magnitude; centre -= new Vector2(d.x, -d.y) / zoom; if (!mouse.leftButton.isPressed) { dragging = false; if (moved < 7) Click(m); } }
            if (k != null) { var pan = new Vector2((k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0), (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0) - (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0)); centre += pan * (900 * dt / zoom); if (k.equalsKey.isPressed) Closer(1 + 1.8f * dt, Vector2.zero); if (k.minusKey.isPressed) Closer(1 - 1.8f * dt, Vector2.zero); if (k.xKey.wasPressedThisFrame) World.Go(null); if (k.tKey.wasPressedThisFrame && World.Waypoint != null) { Hide(); Game.I.Jump(World.ToGame(World.Waypoint.Value)); return; } if (k.cKey.wasPressedThisFrame) Centre(); }
            Closer(1, Vector2.zero); var size = World.Size; var half = view.rect.size / 2 / zoom; centre.x = Mathf.Clamp(centre.x, Mathf.Min(half.x, size.x / 2), Mathf.Max(size.x - half.x, size.x / 2)); centre.y = Mathf.Clamp(centre.y, Mathf.Min(half.y, size.y / 2), Mathf.Max(size.y - half.y, size.y / 2));
            island.uvRect = new Rect((centre.x - half.x) / size.x, 1 - (centre.y + half.y) / size.y, half.x * 2 / size.x, half.y * 2 / size.y);
            // Close up, the streets you can drive today are laid over the painting.
            var c = City.I; Vector2 lo = World.ToMap(new(c.Bounds.xMin - 20, 0, c.Bounds.yMin - 20)), hi = lo + new Vector2(c.Map.width, -c.Map.height) * .5f / World.Metres; streets.rectTransform.anchoredPosition = On((lo + hi) / 2); streets.rectTransform.sizeDelta = new(Mathf.Abs(hi.x - lo.x) * zoom, Mathf.Abs(hi.y - lo.y) * zoom); streets.color = new Color(1, 1, 1, Mathf.InverseLerp(3.2f, 5, zoom));
            under = null; var nearest = 30f; var big = Mathf.Lerp(34, 58, Mathf.InverseLerp(1, 6, zoom)); foreach (var (icon, p) in icons) { var at = On(new(p.x, p.y)); var show = !hidden.Contains(p.kind) && (p.kind != "boss" || Career.Over || Career.At(p) != null) && Mathf.Abs(at.x) < view.rect.width / 2 + 40 && Mathf.Abs(at.y) < view.rect.height / 2 + 40; if (icon.gameObject.activeSelf != show) icon.gameObject.SetActive(show); if (!show) continue; icon.anchoredPosition = at; icon.sizeDelta = Vector2.one * big; icon.localScale = Vector3.one; var d = Vector2.Distance(at, m); if (inside && d < nearest) { nearest = d; under = p; } }
            foreach (var (icon, p) in icons) if (p == under) { icon.localScale = Vector3.one * 1.35f; icon.SetAsLastSibling(); }
            foreach (var (tag, p) in areas) { tag.anchoredPosition = On(new(p.x, p.y)); tag.gameObject.SetActive(zoom < 6); tag.localScale = Vector3.one * Mathf.Lerp(.82f, 1.15f, Mathf.InverseLerp(1, 3, zoom)); }
            you.anchoredPosition = On(World.ToMap(Game.I.player.transform.position)); you.localRotation = Quaternion.Euler(0, 0, -Game.I.player.transform.eulerAngles.y); you.localScale = Vector3.one * (1 + .12f * Mathf.Sin(Time.unscaledTime * 5)); you.SetAsLastSibling(); flag.gameObject.SetActive(World.Waypoint != null); if (World.Waypoint != null) { flag.anchoredPosition = On(World.Waypoint.Value) + new Vector2(0, 22); flag.SetAsLastSibling(); }
            route.points.Clear(); foreach (var p in World.Route) route.points.Add(On(p)); route.width = Mathf.Lerp(7, 14, Mathf.InverseLerp(1, 6, zoom)); route.SetVerticesDirty();
            tip.gameObject.SetActive(under != null); if (under != null) { Ui.Refit(tipText, under.name.ToUpperInvariant()); tip.anchoredPosition = On(new(under.x, under.y)) + new Vector2(0, 52); tip.SetAsLastSibling(); }
            Ui.Refit(status, World.Waypoint != null ? $"{(World.WaypointName ?? "Waypoint").ToUpperInvariant()}   {Options.Far(World.Remaining)}      T  JUMP THERE      X  CLEAR" : "CLICK  SET WAYPOINT      DRAG  MOVE      SCROLL  ZOOM      C  FIND ME      ESC  BACK");
        }
        void Click(Vector2 m) { if (under != null) World.Go(new(under.x, under.y), under.name); else World.Go(centre + new Vector2(m.x, -m.y) / zoom); }

        // ------------------------------------------------------------------ settings
        void Choices(RectTransform whole)
        {
            // Kept narrow, so the look being picked shows live on both sides.
            var page = Ui.Box(whole, "Sheet", Mid, new(-55, 0), new(10, 10)); page.localScale = Vector3.one * .88f; Ui.Pic(page, "panel", Mid, new(0, -40), new(1120, 740), null, 34, -.4f); Ui.Pic(page, "tape", Mid, new(-480, 304), new(170, 40), null, 0, 24); var y = 262f;
            void Row(string name, string[] options, Func<int> get, Action<int> set) { var at = y; y -= 51; Ui.Say(page, name, Ui.Anton, 32, Ui.Paper, Mid, new(-480, at), TextAnchor.MiddleLeft); var t = Ui.Strip(page, "tape", options[Mathf.Clamp(get(), 0, options.Length - 1)].ToUpperInvariant(), Ui.Anton, 27, Ui.Ink, Mid, new(300, at), 0, 300); void Step(int d) { var n = (get() + d + options.Length) % options.Length; set(n); t.text = options[n].ToUpperInvariant(); Options.Apply(); } Label(page, "pink", "<", 27, Mid, new(100, at), 2, 60, 2, () => Step(-1)); Label(page, "pink", ">", 27, Mid, new(500, at), -2, 60, 2, () => Step(1)); }
            Row("SPEEDO & MAP", Skins.Names, () => Options.Skin, v => Options.Skin = v); Row("SOUND", new[] { "Off", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10" }, () => Options.Sound, v => Options.Sound = v); Row("MUSIC", new[] { "Off", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10" }, () => Options.Music, v => Options.Music = v); Row("SPEED IN", new[] { "km/h", "mph" }, () => Options.Miles, v => Options.Miles = v); Row("TRAFFIC", new[] { "None", "Light", "Normal", "Heavy" }, () => Options.Cars, v => Options.Cars = v); Row("MIRROR", new[] { "Off", "On" }, () => Options.Mirror, v => Options.Mirror = v); Row("VIEW", Game.Views, () => Options.Camera, v => Options.Camera = v); Row("MINI MAP", new[] { "Turns with me", "North up" }, () => Options.NorthUp, v => Options.NorthUp = v); Row("CLOCK", new[] { "Day and night", "Always day", "Always sunset", "Always night" }, () => Options.Clock, v => Options.Clock = v); Row("WEATHER", new[] { "Changes", "Clear", "Cloudy", "Rain", "Storm", "Fog" }, () => Options.Weather, v => Options.Weather = v); Row("LOOK", new[] { "Street", "Anime" }, () => Options.Look, v => Options.Look = v); Row("GRAPHICS", new[] { "Fast", "Balanced", "Best" }, () => Options.Quality, v => Options.Quality = v);
            Label(page, "yellow", "CONTROLS", 30, Mid, new(300, y - 12), -2, 220, 2, OpenControls);

            controlsSheet = Ui.Box(page, "ControlsSheet", Mid, Vector2.zero, new(1120, 740)); controlsSheet.SetAsLastSibling(); Ui.Pic(controlsSheet, "panel", Mid, Vector2.zero, new(1120, 740), null, 34, -.4f); Ui.Pic(controlsSheet, "tape", Mid, new(-430, 304), new(170, 40), null, 0, 24);
            Ui.Say(controlsSheet, "CONTROLS", Ui.Anton, 46, Ui.Paper, Mid, new(0, 305));
            var at = 238f;
            for (var i = 0; i < ControlBindings.Actions.Length; i++)
            {
                var action = ControlBindings.Actions[i];
                var rowAt = at - i * 58f;
                Ui.Say(controlsSheet, ControlBindings.Name(action), Ui.Anton, 27, Ui.Paper, Mid, new(-390, rowAt), TextAnchor.MiddleLeft);
                controlLabels[i] = Ui.Strip(controlsSheet, "tape", KeyText(ControlBindings.Get(action)), Ui.Anton, 24, Ui.Ink, Mid, new(120, rowAt), 0, 220);
                var index = i;
                Label(controlsSheet, "pink", "CHANGE", 22, Mid, new(390, rowAt), -2, 150, 2, () => BeginControl(index));
            }
            Label(controlsSheet, "yellow", "RESET", 26, Mid, new(-120, -310), 2, 140, 2, ResetControls);
            Label(controlsSheet, "pink", "BACK", 26, Mid, new(120, -310), -2, 140, 2, CloseControls);
            controlsSheet.gameObject.SetActive(false);
        }

        static string KeyText(UnityEngine.InputSystem.Key key) => key switch
        {
            UnityEngine.InputSystem.Key.LeftShift => "LEFT SHIFT",
            UnityEngine.InputSystem.Key.RightShift => "RIGHT SHIFT",
            UnityEngine.InputSystem.Key.LeftCtrl => "LEFT CTRL",
            UnityEngine.InputSystem.Key.RightCtrl => "RIGHT CTRL",
            UnityEngine.InputSystem.Key.LeftAlt => "LEFT ALT",
            UnityEngine.InputSystem.Key.RightAlt => "RIGHT ALT",
            UnityEngine.InputSystem.Key.UpArrow => "UP ARROW",
            UnityEngine.InputSystem.Key.DownArrow => "DOWN ARROW",
            UnityEngine.InputSystem.Key.LeftArrow => "LEFT ARROW",
            UnityEngine.InputSystem.Key.RightArrow => "RIGHT ARROW",
            _ => key.ToString().ToUpperInvariant()
        };

        void OpenControls() { controlsOpen = true; bindingAction = -1; controlsSheet.gameObject.SetActive(true); controlsSheet.SetAsLastSibling(); }
        void CloseControls() { bindingAction = -1; controlsOpen = false; controlsSheet.gameObject.SetActive(false); RefreshControls(); }
        void BeginControl(int index) { bindingAction = index; controlLabels[index].text = "PRESS A KEY"; controlLabels[index].transform.parent.gameObject.SetActive(true); }
        void ResetControls() { ControlBindings.Reset(); RefreshControls(); bindingAction = -1; }
        void RefreshControls() { for (var i = 0; i < ControlBindings.Actions.Length; i++) controlLabels[i].text = KeyText(ControlBindings.Get(ControlBindings.Actions[i])); }

        void BuildSaveSheet(RectTransform page)
        {
            saveSheet = Ui.Box(page, "SaveSheet", Mid, Vector2.zero, new(1120, 740));
            Ui.Pic(saveSheet, "panel", Mid, Vector2.zero, new(1120, 740), null, 34, -.4f);
            Ui.Say(saveSheet, "SAVE GAME", Ui.Anton, 46, Ui.Paper, Mid, new(0, 305));
            for (var i = 0; i < 5; i++)
            {
                var slot = i + 1;
                var at = 190 - i * 100f;
                Label(saveSheet, "tape", $"SAVE {slot}", 30, Mid, new(-220, at), i % 2 == 0 ? -1 : 1, 220, 3, () => SaveToSlot(slot));
                var meta = Ui.Say(saveSheet, "-", Ui.Typed, 22, Ui.Paper, Mid, new(252, at), TextAnchor.MiddleLeft); ((RectTransform)meta.transform).sizeDelta = new(660, 60);
                meta.name = "SlotMeta" + slot;
            }
            Label(saveSheet, "pink", "BACK", 28, Mid, new(-170, -310), -2, 140, 3, CloseSave); Label(saveSheet, "yellow", "OPEN SAVE FOLDER", 26, Mid, new(130, -310), 2, 300, 3, SaveSystem.ShowFolder);
            saveSheet.gameObject.SetActive(false);

            saveConfirmSheet = Ui.Fill(page, "OverwriteConfirmation");
            var shade = saveConfirmSheet.gameObject.AddComponent<Image>();
            shade.color = new Color(.025f, .02f, .035f, .76f);
            shade.raycastTarget = false;
            var panel = Ui.Pic(saveConfirmSheet, "panel", Mid, Vector2.zero, new(900, 560), null, 34, -1).rectTransform;
            var panelImage = panel.GetComponent<Image>();
            panelImage.color = new Color(.07f, .065f, .09f, .98f);
            panel.gameObject.AddComponent<Shadow>().effectDistance = new(18, -18);
            saveConfirmHeading = Ui.Say(panel, "", Ui.Anton, 50, Ui.Paper, Mid, new(0, 145));
            var divider = Ui.Pic(panel, "yellow", Mid, new(0, 70), new(600, 8), null, 0, -1);
            divider.raycastTarget = false;
            saveConfirmMessage = Ui.Say(panel, "", Ui.Anton, 30, Ui.Paper, Mid, new(0, 10));
            saveConfirmNote = Ui.Say(panel, "", Ui.Anton, 22, new(.94f, .91f, .84f, .72f), Mid, new(0, -60));
            Label(panel, "yellow", "OVERWRITE", 34, Mid, new(-180, -180), -2, 260, 3, ConfirmSaveOverwrite);
            saveConfirmOverwrite = buttons[buttons.Count - 1];
            Label(panel, "pink", "CANCEL", 34, Mid, new(180, -180), 2, 220, 3, CloseSaveConfirmation);
            saveConfirmCancel = buttons[buttons.Count - 1];
            saveConfirmSheet.gameObject.SetActive(false);
        }

        void RefreshSaveSheet()
        {
            for (var i = 1; i <= 5; i++)
            {
                var meta = saveSheet.Find("SlotMeta" + i)?.GetComponent<Text>();
                var save = SaveSystem.ReadSlot(i);
                if (meta) { var l = SaveSystem.Line(save); var cut = l.LastIndexOf("   "); meta.text = cut > 0 ? l[..cut] + "\n" + l[(cut + 3)..] : l; }
            }
        }

        void SaveToSlot(int slot)
        {
            if (Police.Chasing) return;
            if (SaveSystem.SlotExists(slot))
            {
                OpenSaveConfirmation(slot);
                return;
            }
            WriteSaveSlot(slot);
        }

        void OpenSaveConfirmation(int slot)
        {
            pendingSaveSlot = slot;
            saveConfirmSelected = 1;
            saveConfirmHeading.text = $"OVERWRITE SAVE {slot}?";
            saveConfirmMessage.text = $"SAVE {slot} ALREADY EXISTS.";
            saveConfirmNote.text = "OVERWRITING WILL REPLACE THIS SAVE.";
            saveOpen = false;
            saveConfirmOpen = true;
            saveSheet.gameObject.SetActive(false);
            saveConfirmSheet.gameObject.SetActive(true);
        }

        void ConfirmSaveOverwrite()
        {
            var slot = pendingSaveSlot;
            CloseSaveConfirmation();
            WriteSaveSlot(slot);
        }

        void CloseSaveConfirmation()
        {
            saveConfirmOpen = false;
            saveConfirmSheet.gameObject.SetActive(false);
            saveSheet.gameObject.SetActive(true);
            saveOpen = true;
        }

        void WriteSaveSlot(int slot)
        {
            SaveSystem.SaveSlot(slot);
            RefreshSaveSheet();
            Sound.Play("stamp", .7f);
            if (Game.I) Game.I.ResetAutoSaveTimer();
        }
        void CloseSave() => Turn(2);

        bool Over(Button b, Mouse mouse) => mouse != null && b.box.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(b.box, mouse.position.ReadValue(), null);
        void Update()
        {
            if (!Open || Time.frameCount == since) return; var k = Keyboard.current; var mouse = Mouse.current;

            if (controlsOpen)
            {
                if (k != null && k.escapeKey.wasPressedThisFrame)
                {
                    if (bindingAction >= 0) { bindingAction = -1; RefreshControls(); }
                    else CloseControls();
                    return;
                }
                if (k != null && bindingAction >= 0)
                {
                    foreach (var keyControl in k.allKeys)
                    {
                        if (keyControl == null || !keyControl.wasPressedThisFrame) continue;
                        var key = keyControl.keyCode;
                        if (key == UnityEngine.InputSystem.Key.None || key == UnityEngine.InputSystem.Key.Escape) continue;
                        var action = ControlBindings.Actions[bindingAction];
                        for (var i = 0; i < ControlBindings.Actions.Length; i++)
                        {
                            if (i != bindingAction && ControlBindings.Get(ControlBindings.Actions[i]) == key)
                            {
                                controlLabels[bindingAction].text = "IN USE";
                                bindingAction = -1;
                                return;
                            }
                        }
                        ControlBindings.Set(action, key);
                        controlLabels[bindingAction].text = KeyText(key);
                        bindingAction = -1;
                        Sound.Play("tick", .5f);
                        return;
                    }
                }
            }
            if (saveConfirmOpen)
            {
                if (k != null && k.escapeKey.wasPressedThisFrame)
                {
                    CloseSaveConfirmation();
                    return;
                }
                if (k != null)
                {
                    var move = (k.rightArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame ? 1 : 0) -
                               (k.leftArrowKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame ? 1 : 0);
                    if (move != 0) saveConfirmSelected = (saveConfirmSelected + move + 2) % 2;
                    if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
                    {
                        (saveConfirmSelected == 0 ? saveConfirmOverwrite : saveConfirmCancel).press();
                        return;
                    }
                }
                var confirmHot = Over(saveConfirmOverwrite, mouse) ? saveConfirmOverwrite : Over(saveConfirmCancel, mouse) ? saveConfirmCancel : null;
                if (confirmHot != null) saveConfirmSelected = confirmHot == saveConfirmOverwrite ? 0 : 1;
                for (var i = 0; i < 2; i++)
                {
                    var choice = i == 0 ? saveConfirmOverwrite : saveConfirmCancel;
                    var focused = choice == confirmHot || choice == (saveConfirmSelected == 0 ? saveConfirmOverwrite : saveConfirmCancel);
                    var scale = focused ? 1.07f : 1f;
                    choice.box.localScale = Vector3.one * Mathf.Lerp(choice.box.localScale.x, scale, .35f);
                }
                if (confirmHot != null && mouse != null && mouse.leftButton.wasPressedThisFrame)
                {
                    Sound.Play("tick", .5f);
                    confirmHot.press();
                }
                return;
            }
            if (saveOpen)
            {
                if (k != null && k.escapeKey.wasPressedThisFrame) { CloseSave(); return; }
            }

            Button hot = null; foreach (var b in buttons) if ((b.page < 0 || b.page == tab) && Over(b, mouse) && !(controlsOpen && b.page == 2 && !b.box.IsChildOf(controlsSheet))) hot = b;
            foreach (var b in buttons) { if (!b.box || b.page >= 0 && b.page != tab) continue; var s = b == hot ? 1.06f : 1; b.box.localScale = Vector3.one * Mathf.Lerp(b.box.localScale.x, s, .35f); } if (hot != null && mouse.leftButton.wasPressedThisFrame) { Sound.Play("tick", .5f); hot.press(); } if (!Open) return;
            if (controlsOpen || saveOpen) return;
            if (tab == 0) Chart(mouse, k); var was = typing; if (Shopping) Shop(mouse, k); if (k == null || was || typing) return; if (k.escapeKey.wasPressedThisFrame || tab == 0 && k.mKey.wasPressedThisFrame) { Hide(); return; } if (Spots.Visiting != "") return;
            var pageCount = 5; int Skip(int t, int d) => Police.Chasing && t == 3 ? t + d : t;
            if (k.eKey.wasPressedThisFrame) Turn(Skip((tab + 1) % pageCount, 1));
            if (k.qKey.wasPressedThisFrame) Turn(Skip((tab + pageCount - 1) % pageCount, -1));
        }
    }
}
