using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.UI;
namespace PMW
{
    /// People talking. A scene stops the car, brings the black bars in and walks the camera round it; the radio speaks over the driving. Now and then there is something to decide.
    public class Story : MonoBehaviour
    {
        class Item { public string who, line; public bool scene; public Action then; public (string a, string b, Action<int> pick)? ask; }
        static Story I; readonly List<Item> queue = new(); Item now; float until, began, bars, turn; int shot, pick; Image top, low; Text who, line, hint, radioWho, radioLine, optA, optB; RectTransform radio, face; RawImage portrait; AudioSource voice; static readonly Vector2 Mid = new(.5f, .5f), Low = new(.5f, 0), TL = new(0, 1);
        /// True while a scene has the screen.
        public static bool On => I && (I.now != null && I.now.scene || I.queue.Count > 0 && I.queue[0].scene && I.Clear); public static bool Busy => I && (I.now != null || I.queue.Count > 0);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => I = null;
        static Story Me { get { if (!I) { I = new GameObject("Story").AddComponent<Story>(); I.Build(); } return I; } }
        static IEnumerable<(string who, string line)> Split(string text) { foreach (var l in text.Split('\n')) { var q = l.Trim(); var i = q.IndexOf(':'); if (i > 0) yield return (q[..i], q[(i + 1)..].Trim()); } }
        public static void Scene(string text, Action then = null) { var m = Me; Item last = null; foreach (var (w, l) in Split(text)) { last = new Item { who = w, line = l, scene = true }; m.queue.Add(last); } if (last != null) last.then = then; else then?.Invoke(); }
        public static void Radio(string text) { var m = Me; foreach (var (w, l) in Split(text)) if (m.queue.Count < 9) m.queue.Add(new Item { who = w, line = l }); }
        /// Two ways to go. 0 is the first.
        public static void Ask(string question, string a, string b, Action<int> pick) => Me.queue.Add(new Item { who = "", line = question, scene = true, ask = (a, b, pick) });
        public static void Forget() { if (!I) return; I.queue.Clear(); I.now = null; I.voice.Stop(); }
        bool Clear => !Menu.Open && !Title.Open && !Intro.Playing && !Police.Chasing && !Spots.Running;
        public static string Key(string s) { uint h = 2166136261; foreach (var c in s) h = (h ^ c) * 16777619; return h.ToString("x8"); }

        void Build()
        {
            Ui.Canvas(gameObject, 440); Image Bar(float y) { var r = Ui.Box(transform, "bar", new(.5f, y), Vector2.zero, new(6000, 150), new(.5f, y)); var i = r.gameObject.AddComponent<Image>(); i.color = Color.black; i.raycastTarget = false; return i; } top = Bar(1); low = Bar(0);
            who = Ui.Strip(transform, "pink", "-", Ui.Marker, 34, Ui.Ink, Low, new(0, 262), -1.5f); line = Ui.Strip(transform, "black", "-", Ui.Typed, 34, Ui.Paper, Low, new(0, 196), .2f); hint = Ui.Say(transform, "SPACE  next      ENTER  skip the scene", Ui.Typed, 20, new(1, 1, 1, .55f), Low, new(0, 46));
            optA = Ui.Strip(transform, "yellow", "-", Ui.Anton, 40, Ui.Ink, Mid, new(-330, -60), -1, 520); optB = Ui.Strip(transform, "black", "-", Ui.Anton, 40, Ui.Paper, Mid, new(330, -60), 1, 520); radio = Ui.Box(transform, "Radio", TL, new(0, 0), new(10, 10)); radioWho = Ui.Strip(radio, "pink", "-", Ui.Marker, 24, Ui.Ink, TL, new(60, -232), -1.5f, 0, new(0, .5f)); radioLine = Ui.Strip(radio, "black", "-", Ui.Typed, 24, Ui.Paper, TL, new(60, -280), .2f, 0, new(0, .5f));
            voice = gameObject.AddComponent<AudioSource>(); voice.playOnAwake = false; voice.spatialBlend = 0; voice.priority = 0; Hide();
        }
        static void Put(Text t, bool on) { var g = t.transform.parent.gameObject; if (g.activeSelf != on) g.SetActive(on); }
        void Hide() { Put(who, false); Put(line, false); Put(optA, false); Put(optB, false); Put(radioWho, false); Put(radioLine, false); hint.gameObject.SetActive(false); }
        static string Wrap(string s, int width) { var o = ""; var n = 0; foreach (var w in s.Split(' ')) { if (n + w.Length > width && n > 0) { o += "\n"; n = 0; } else if (n > 0) { o += " "; n++; } o += w; n += w.Length; } return o; }
        void Fill(Text t, string s, int width) { var l = Wrap(s, width).Split('\n'); t.text = string.Join("\n", l); var w = 0f; foreach (var q in l) w = Mathf.Max(w, Ui.Width(q, t.font, t.fontSize)); ((RectTransform)t.transform.parent).sizeDelta = new(w + t.fontSize * 1.7f, t.fontSize * (1.15f * l.Length + .7f)); }
        void Next()
        {
            now = queue[0]; queue.RemoveAt(0); began = Time.unscaledTime; var s = now; Hide(); voice.Stop(); var long_ = 1.3f + s.line.Length * .058f; var clip = s.ask == null ? Resources.Load<AudioClip>("Voice/" + Key(s.who + ":" + s.line)) : null;
#if UNITY_EDITOR
            Debug.Log(clip ? $"[voice] {s.who} {clip.length:0.0} s" : $"[voice] none for {s.who}: {s.line}");
#endif
            if (clip && Options.Sound > 0) { voice.clip = clip; voice.volume = Options.Sound / 8f; voice.Play(); long_ = Mathf.Max(.8f, clip.length - .15f); } until = began + long_;
            if (s.ask is { } q) { pick = 0; Fill(line, s.line, 64); Put(line, true); Ui.Refit(optA, "1   " + q.a, 520); Ui.Refit(optB, "2   " + q.b, 520); Put(optA, true); Put(optB, true); hint.text = "LEFT / RIGHT  choose      ENTER  decide"; hint.gameObject.SetActive(true); until = 1e9f; return; }
            if (s.scene) { shot++; Ui.Refit(who, s.who); Fill(line, s.line, 62); Put(who, true); Put(line, true); hint.text = "SPACE  next      ENTER  skip the scene"; hint.gameObject.SetActive(true); } else { Ui.Refit(radioWho, s.who); Fill(radioLine, s.line, 44); var h = ((RectTransform)radioLine.transform.parent).sizeDelta.y; ((RectTransform)radioLine.transform.parent).anchoredPosition = new(60, -254 - h / 2); Put(radioWho, true); Put(radioLine, true); Sound.Play("radio", .35f); }
        }
        void Done() { var t = now?.then; now = null; Hide(); voice.Stop(); t?.Invoke(); }
        void Update()
        {
            var hide = Menu.Open || Title.Open || Intro.Playing; GetComponent<Canvas>().enabled = !hide; if (hide) { if (voice.isPlaying) voice.Pause(); if (now != null) until += Time.unscaledDeltaTime; return; } voice.UnPause();
            bars = Mathf.MoveTowards(bars, On ? 1 : 0, Time.unscaledDeltaTime * 2.5f); var e = Mathf.SmoothStep(0, 1, bars); top.rectTransform.anchoredPosition = new(0, 155 * (1 - e)); low.rectTransform.anchoredPosition = new(0, -155 * (1 - e));
            if (now == null) { if (queue.Count > 0 && (!queue[0].scene || Clear)) Next(); return; } var k = Keyboard.current; var g = Gamepad.current;
            if (now.ask is { } q)
            {
                if (k != null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame || k.digit1Key.wasPressedThisFrame) || g != null && g.dpad.left.wasPressedThisFrame) pick = 0; if (k != null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame || k.digit2Key.wasPressedThisFrame) || g != null && g.dpad.right.wasPressedThisFrame) pick = 1;
                void Mark(Text t, bool on) { var i = t.transform.parent.GetComponent<Image>(); i.sprite = Ui.Art(on ? "yellow" : "black", 14); t.color = on ? Ui.Ink : Ui.Paper; i.transform.localScale = Vector3.one * (on ? 1.08f : 1); } Mark(optA, pick == 0); Mark(optB, pick == 1); if (Time.unscaledTime - began > .5f && (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) || g != null && g.buttonSouth.wasPressedThisFrame)) { var n = pick; now = null; Hide(); Sound.Play("stamp", .8f); q.pick(n); } return;
            }
            if (now.scene && Time.unscaledTime - began > .25f) { if (k != null && k.enterKey.wasPressedThisFrame || g != null && g.buttonEast.wasPressedThisFrame) { var then = now.then; while (then == null && queue.Count > 0 && queue[0].scene && queue[0].ask == null) { then = queue[0].then; queue.RemoveAt(0); } now.then = then; Done(); return; } if (k != null && k.spaceKey.wasPressedThisFrame || g != null && g.buttonSouth.wasPressedThisFrame) { Done(); return; } }
            if (Time.unscaledTime > until) Done();
        }
        /// Low and close round the car, a new place for each line.
        public static void Camera(Camera cam, Transform t, bool bike)
        {
            var q = new[] { 32f, 205f, 318f, 100f, 15f, 250f }; var m = Me; var n = m.shot % q.Length; var a = (q[n] + (Time.unscaledTime - m.began) * 3.5f) * Mathf.Deg2Rad; var far = (n % 2 == 0 ? 5.1f : 6.6f) * (bike ? .72f : 1); var pivot = t.position + Vector3.up * .85f; var to = t.rotation * new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * far; to.y = n % 3 == 0 ? .25f : .9f; if (Physics.SphereCast(pivot, .25f, to.normalized, out var h, to.magnitude, ~(1 << 8 | 1 << 2 | 1 << 9))) to = to.normalized * Mathf.Max(1.8f, h.distance);
            cam.transform.position = pivot + to; cam.transform.rotation = Quaternion.LookRotation(pivot - Vector3.up * .25f - cam.transform.position); cam.fieldOfView = 40; cam.nearClipPlane = .1f;
        }
    }
}
