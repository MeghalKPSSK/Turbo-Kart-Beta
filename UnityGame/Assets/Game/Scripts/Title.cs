using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.UI;
namespace PMW
{
    /// NEVER LIFT: REBELS. The city goes about its day behind the logo until somebody presses Enter.
    public class Title : MonoBehaviour
    {
        public static bool Open { get; private set; } CanvasGroup group; RectTransform logo; Text press; AudioSource music; float born = -1, leaving = -1;
        readonly System.Collections.Generic.List<(RectTransform box, System.Action action, bool enabled)> choices = new();
        readonly RectTransform[] slotBoxes = new RectTransform[5];
        readonly Text[] slotTexts = new Text[5];
        RectTransform loadBackBox;
        bool loading, confirming; int selected;
        RectTransform confirmSheet, confirmPanel;
        Text confirmHeading, confirmMessage, confirmNote;
        bool confirmingLoad;
        readonly RectTransform[] confirmChoiceBoxes = new RectTransform[2];
        readonly Text[] confirmChoiceTexts = new Text[2];
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Open = false; static float Loud => Options.Music / 10f;
        public static void Show()
        {
            Time.timeScale = 0;
            if (Traffic.I) Traffic.I.gameObject.SetActive(false);
            if (!Intro.Playing) AudioListener.pause = true;
            Open = true; var t = new GameObject("Title").AddComponent<Title>(); var c = t.gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 500; var s = t.gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new(1920, 1080); s.matchWidthOrHeight = 1; t.group = t.gameObject.AddComponent<CanvasGroup>();
            var art = Resources.Load<Texture2D>("Title/logo"); var i = new GameObject("Logo").AddComponent<RawImage>(); i.transform.SetParent(t.transform, false); i.texture = art; t.logo = i.rectTransform; t.logo.anchorMin = t.logo.anchorMax = new(0, .5f); t.logo.pivot = new(0, .5f); t.logo.anchoredPosition = new(90, 45); t.logo.sizeDelta = new(760, 760f * art.height / art.width);
            var p = t.press = new GameObject("Press").AddComponent<Text>(); p.transform.SetParent(t.transform, false); p.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); p.fontSize = 32; p.fontStyle = FontStyle.BoldAndItalic; p.text = "ARROWS  SELECT    ENTER  CHOOSE"; p.horizontalOverflow = HorizontalWrapMode.Overflow; p.alignment = TextAnchor.MiddleCenter;             var r = p.rectTransform; r.anchorMin = r.anchorMax = new(.5f, 0); r.anchoredPosition = new(0, 42); r.sizeDelta = new(900, 60); p.gameObject.AddComponent<Shadow>().effectDistance = new(3, -3);
            t.music = t.gameObject.AddComponent<AudioSource>(); t.music.clip = Resources.Load<AudioClip>("Music/theme"); t.music.loop = true; t.music.volume = Loud; t.music.ignoreListenerPause = true;
            t.BuildMenu();
        }
        Text MenuChoice(string words, float y, System.Action action, bool enabled = true)
        {
            var t = Ui.Strip(transform, enabled ? "yellow" : "black", words, Ui.Anton, 34, enabled ? Color.black : new Color(1, 1, 1, .35f), new(.5f, .5f), new(260, y), 0, 360);
            strips.Add(t.rectTransform.parent.gameObject); choices.Add((t.rectTransform.parent as RectTransform, enabled ? action : () => { }, enabled));
            return t;
        }
        readonly System.Collections.Generic.List<GameObject> strips = new();
        void BuildMenu()
        {
            foreach (var o in strips) if (o) Destroy(o); strips.Clear(); foreach (var b in slotBoxes) if (b) Destroy(b.gameObject); choices.Clear();
            MenuChoice("NEW GAME", 190, () => ChooseNew());
            MenuChoice("CONTINUE", 120, () => ChooseContinue(), SaveSystem.AutoExists);
            MenuChoice("LOAD GAME", 50, () => OpenLoadMenu(), SaveSystem.HasManualSave());
            MenuChoice("QUIT GAME", -20, QuitGame);
            selected = SaveSystem.AutoExists ? 1 : 0;
            UpdateChoiceHighlight();

            for (var i = 0; i < 5; i++)
            {
                var slot = i + 1;
                var at = 190 - i * 58;
                var save = SaveSystem.ReadSlot(slot);
                var text = Ui.Strip(transform, save != null ? "yellow" : "black", save != null ? $"{slot}   {SaveSystem.Line(save)}" : $"SAVE {slot}  -  EMPTY", Ui.Anton, 30, save != null ? Color.black : new Color(1, 1, 1, .35f), new(.5f, .5f), new(260, at), 0, 650);
                slotTexts[i] = text;
                slotBoxes[i] = text.rectTransform.parent as RectTransform;
                slotBoxes[i].gameObject.SetActive(false);
            }
            if (!loadBackBox)
            {
                var back = Ui.Strip(transform, "pink", "BACK TO MAIN MENU", Ui.Anton, 30, Ui.Ink, new(.5f, .5f), new(260, -125), 0, 520);
                loadBackBox = back.rectTransform.parent as RectTransform;
            }
            loadBackBox.gameObject.SetActive(false);
        }
        void OpenLoadMenu()
        {
            loading = true;
            foreach (var c in choices) c.box.gameObject.SetActive(false);
            choices.Clear();
            selected = 0;
            for (var i = 0; i < 5; i++)
            {
                var enabled = SaveSystem.ReadSlot(i + 1) != null;
                var box = slotBoxes[i];
                box.gameObject.SetActive(enabled);
                var slot = i + 1;
                if (enabled) choices.Add((box, () => OpenLoadPrompt(slot), true));
            }
            loadBackBox.gameObject.SetActive(true);
            choices.Add((loadBackBox, CloseLoadMenu, true));
            UpdateChoiceHighlight();
        }
        void CloseLoadMenu()
        {
            loading = false;
            foreach (var box in slotBoxes) if (box) box.gameObject.SetActive(false);
            if (loadBackBox) loadBackBox.gameObject.SetActive(false);
            foreach (var c in choices) c.box.gameObject.SetActive(false);
            choices.Clear();
            selected = 0;
            BuildMenu();
        }
        void ChooseNew()
        {
            if (leaving >= 0) return;
            if (SaveSystem.AutoExists) OpenNewGamePrompt();
            else StartNewGame();
        }
        void StartNewGame() { if (Game.I) Game.I.StartNewGame(); leaving = Time.unscaledTime; Open = false; }
        void OpenNewGamePrompt()
        {
            OpenConfirmPrompt(
                "START A NEW\nGAME?",
                "Your current autosave progress\nwill be lost.",
                "Manual save files will remain available.",
                StartNewGame);
        }
        void OpenLoadPrompt(int slot)
        {
            OpenConfirmPrompt(
                $"LOAD SAVE {slot}?",
                SaveSystem.AutoExists
                    ? "Your current autosave progress\nwill be replaced."
                    : "This will start from the\nselected manual save.",
                "The selected manual save will remain available.",
                () => ChooseLoad(slot),
                true);
        }
        void OpenConfirmPrompt(string heading, string message, string note, System.Action confirm, bool load = false)
        {
            confirming = true;
            confirmingLoad = load;
            if (press) press.gameObject.SetActive(false);
            foreach (var c in choices) c.box.gameObject.SetActive(false);
            choices.Clear();
            if (!confirmSheet)
            {
                confirmSheet = Ui.Fill(transform, "NewGameConfirm");
                var shade = confirmSheet.gameObject.AddComponent<Image>();
                shade.color = new Color(.025f, .02f, .035f, .72f);
                shade.raycastTarget = false;

                confirmPanel = Ui.Pic(confirmSheet, "panel", new(1, .5f), new(-390, 0), new(680, 560), null, 34, -1.25f).rectTransform;
                var panelImage = confirmPanel.GetComponent<Image>();
                panelImage.color = new Color(.07f, .065f, .09f, .98f);
                confirmPanel.gameObject.AddComponent<Shadow>().effectDistance = new(18, -18);

                confirmHeading = Ui.Say(confirmPanel, "", Ui.Anton, 50, Ui.Paper, new(.5f, 1), new(0, -88), TextAnchor.MiddleCenter);

                var divider = Ui.Pic(confirmPanel, "yellow", new(.5f, 1), new(0, -205), new(430, 8), null, 0, -1);
                divider.raycastTarget = false;
                confirmMessage = Ui.Say(confirmPanel, "", Ui.Anton, 27, Ui.Paper, new(.5f, 1), new(0, -250), TextAnchor.MiddleCenter);
                confirmNote = Ui.Say(confirmPanel, "", Ui.Anton, 18, new(.94f, .91f, .84f, .72f), new(.5f, 1), new(0, -325), TextAnchor.MiddleCenter);
            }
            confirmHeading.text = heading;
            confirmMessage.text = message;
            confirmNote.text = note;
            confirmSheet.gameObject.SetActive(true);
            confirmPanel.localScale = Vector3.one * .94f;
            AddConfirmChoice(0, "YES", 48, 0, confirm);
            AddConfirmChoice(1, "NO", 48, 1, CloseNewGamePrompt);
            selected = 1;
            UpdateChoiceHighlight();
        }
        void AddConfirmChoice(int index, string words, float y, int side, System.Action action)
        {
            var box = confirmChoiceBoxes[index];
            if (!box)
            {
                var art = index == 0 ? "yellow" : "pink";
                var text = Ui.Strip(confirmPanel, art, words, Ui.Anton, 38, index == 0 ? Color.black : Ui.Paper, new(.5f, 0), new(side == 0 ? -150 : 150, y), side == 0 ? -2 : 2, 220);
                box = text.rectTransform.parent as RectTransform;
                box.name = words + " Button";
                box.gameObject.AddComponent<Shadow>().effectDistance = new(8, -8);
                confirmChoiceBoxes[index] = box;
                confirmChoiceTexts[index] = text;
            }
            box.gameObject.SetActive(true);
            choices.Add((box, action, true));
        }
        void CloseNewGamePrompt()
        {
            confirming = false;
            var returnToLoad = confirmingLoad;
            confirmingLoad = false;
            if (press) press.gameObject.SetActive(true);
            if (confirmSheet) confirmSheet.gameObject.SetActive(false);
            foreach (var c in choices) c.box.gameObject.SetActive(false);
            choices.Clear();
            if (returnToLoad) OpenLoadMenu();
            else { loading = false; BuildMenu(); }
        }
        void ChooseContinue() { if (leaving >= 0 || !Game.I.ContinueFromAutoSave()) return; leaving = Time.unscaledTime; Open = false; }
        void ChooseLoad(int slot) { if (leaving >= 0 || !Game.I.LoadSaveSlot(slot)) return; leaving = Time.unscaledTime; Open = false; }
        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        void Update()
        {
            if (Intro.Playing || !Game.Ready) { group.alpha = 0; return; }
            if (leaving < 0) AudioListener.pause = true;
            var now = Time.unscaledTime;
            if (born < 0) { born = now; group.alpha = 1; if (music.clip) music.Play(); }
            var t = now - born; var slam = 1 + 1.4f * Mathf.Exp(-t * 11); logo.localScale = Vector3.one * slam; var tick = Mathf.Floor(now * 8); logo.localRotation = Quaternion.Euler(0, 0, -2 + (Mathf.PerlinNoise(tick * .7f, 3) - .5f) * 1.6f); press.color = new Color(1, 1, 1, t < .8f ? 0 : .55f + .45f * Mathf.Sign(Mathf.Sin(t * 5)));
            if (leaving >= 0) { var k = (now - leaving) / .7f; group.alpha = 1 - k; music.volume = Loud * (1 - k); if (k >= 1) Destroy(gameObject); return; }
            var key = Keyboard.current;
            if (t > .5f)
            {
                var pad = Gamepad.current; var mouse = Mouse.current;
                if (key != null && key.escapeKey.wasPressedThisFrame || pad != null && pad.buttonEast.wasPressedThisFrame) { if (confirming) { CloseNewGamePrompt(); return; } if (loading) { CloseLoadMenu(); return; } }
                var move = 0; if (key != null) move = (key.downArrowKey.wasPressedThisFrame || key.rightArrowKey.wasPressedThisFrame || key.sKey.wasPressedThisFrame ? 1 : 0) - (key.upArrowKey.wasPressedThisFrame || key.leftArrowKey.wasPressedThisFrame || key.wKey.wasPressedThisFrame ? 1 : 0);
                if (pad != null)
                {
                    if (pad.dpad.down.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame) move = 1; if (pad.dpad.up.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame) move = -1;
                    var push = pad.leftStick.ReadValue(); var lean = Mathf.Abs(push.y) > Mathf.Abs(push.x) ? -push.y : push.x; if (Mathf.Abs(lean) < .35f) pushed = false; else if (!pushed && Mathf.Abs(lean) > .6f) { pushed = true; move = lean > 0 ? 1 : -1; }
                }
                if (move != 0 && choices.Count > 0) { for (var i = 0; i < choices.Count; i++) { selected = (selected + move + choices.Count) % choices.Count; if (choices[selected].enabled) break; } UpdateChoiceHighlight(); }
                if (mouse != null)
                {
                    // The mouse only takes over when it is moved, so a resting one leaves the keys alone.
                    var at = mouse.position.ReadValue(); var stirred = (at - mouseAt).sqrMagnitude > 4; var click = mouse.leftButton.wasPressedThisFrame; if (stirred) mouseAt = at;
                    if (stirred || click) for (var i = 0; i < choices.Count; i++) { var c = choices[i]; if (!c.enabled || !c.box.gameObject.activeInHierarchy || !RectTransformUtility.RectangleContainsScreenPoint(c.box, at, null)) continue; if (selected != i) { selected = i; UpdateChoiceHighlight(); } if (click) { c.action(); return; } break; }
                }
                if (confirmPanel && confirming) confirmPanel.localScale = Vector3.Lerp(confirmPanel.localScale, Vector3.one, Time.unscaledDeltaTime * 8);
                for (var i = 0; i < choices.Count; i++) choices[i].box.localScale = Vector3.Lerp(choices[i].box.localScale, Vector3.one * (i == selected ? 1.07f : 1), Time.unscaledDeltaTime * 10);
                if ((key != null && (key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame || key.spaceKey.wasPressedThisFrame) || pad != null && pad.buttonSouth.wasPressedThisFrame) && selected >= 0 && selected < choices.Count) choices[selected].action();
            }
        }
        bool pushed; Vector2 mouseAt;
        void UpdateChoiceHighlight()
        {
            for (var i = 0; i < choices.Count; i++)
            {
                var image = choices[i].box.GetComponent<Image>();
                var text = choices[i].box.GetComponentInChildren<Text>();
                if (confirming)
                {
                    if (image && choices[i].enabled) image.sprite = Ui.Art(i == 0 ? "yellow" : "pink", 14);
                    if (text && choices[i].enabled) text.color = i == 0 ? Color.black : Ui.Paper;
                }
                else
                {
                    if (image && choices[i].enabled) image.sprite = Ui.Art(i == selected ? "pink" : "yellow", 14);
                    if (text && choices[i].enabled) text.color = Color.black;
                }
            }
        }
        void OnDestroy() => Open = false;
        /// Where the camera sits meanwhile: a slow walk round the car, which stands to the right of the logo.
        static Vector3 lookedAt = Vector3.one * 1e6f; static float arc = 360, mid = 0;
        /// Which way round the car there is room for the camera: the widest stretch with no wall in it.
        static void Room(Vector3 car)
        {
            if ((car - lookedAt).sqrMagnitude < 1) return; lookedAt = car; const int n = 36; var open = new bool[n]; var all = true; for (var i = 0; i < n; i++) { open[i] = !Physics.SphereCast(car + Vector3.up * 1.3f, .35f, Quaternion.Euler(0, i * 360f / n, 0) * Vector3.forward, out _, 7f, ~(1 << 2 | 1 << 5 | 1 << 6 | 1 << 8 | 1 << 9 | 1 << 10), QueryTriggerInteraction.Ignore); all &= open[i]; }
            arc = 360; mid = 0; if (all) return; var best = 0; for (var i = 0; i < n; i++) { if (!open[i] || open[(i + n - 1) % n]) continue; var k = 0; while (k < n && open[(i + k) % n]) k++; if (k > best) { best = k; mid = (i + (k - 1) / 2f) * 360 / n; } } arc = best == 0 ? 360 : Mathf.Max(0, best - 2) * 360f / n;
        }
        static Transform seated; static Vector3 seat;
        public static void Camera(Transform cam, Transform car) { if ((seated != car || (car.position - seat).sqrMagnitude > 1e-4f) && car.TryGetComponent<Vehicle>(out var ride) && ride.Settle()) { seated = car; seat = car.position; } Room(car.position); var now = Time.unscaledTime; var a = arc >= 360 ? now * 9 + 150 : mid + arc / 2 * Mathf.Sin(now * 18 / Mathf.Max(arc, 20)); var at = car.position + Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 6.4f); at.y = City.Height(at.x, at.z) + 1.15f + .35f * Mathf.Sin(now * .17f); cam.position = at; cam.rotation = Quaternion.LookRotation(car.position + Vector3.up * .75f - cam.right * 1.7f - at); }
    }
}
