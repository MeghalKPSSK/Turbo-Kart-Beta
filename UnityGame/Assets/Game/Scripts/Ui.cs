using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
namespace PMW
{
    /// Paper, tape and stickers: everything on screen is put together from these.
    public static class Ui
    {
        static readonly Dictionary<string, Sprite> sprites = new(); static readonly Dictionary<string, Font> fonts = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { sprites.Clear(); fonts.Clear(); }
        public static readonly Color Pink = new(1, .18f, .5f), Acid = new(.96f, .93f, .19f), Paper = new(.94f, .91f, .84f), Ink = new(.07f, .063f, .086f), Mint = new(.18f, .83f, .75f);
        public static Font Anton => F("anton"); public static Font Marker => F("permanent-marker"); public static Font Typed => F("special-elite");
        public static Font F(string n) { if (fonts.TryGetValue(n, out var f) && f) return f; f = Resources.Load<Font>("Fonts/" + n); return fonts[n] = f ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        /// border: how many pixels of torn edge keep their size when the paper is stretched.
        public static Sprite Art(string n, int border = 0) { if (sprites.TryGetValue(n, out var s) && s) return s; var t = Resources.Load<Texture2D>("UI/" + n); if (!t) { Debug.LogWarning("[pmw] no picture " + n); t = Texture2D.whiteTexture; border = 0; } return sprites[n] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect, Vector4.one * border); }

        public static Canvas Canvas(GameObject on, int order) { var c = on.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order; var s = on.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new(1920, 1080); s.matchWidthOrHeight = 1; return c; }
        public static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 at, Vector2 size, Vector2? pivot = null) { var g = new GameObject(name, typeof(RectTransform)); g.transform.SetParent(parent, false); var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = anchor; r.pivot = pivot ?? new(.5f, .5f); r.anchoredPosition = at; r.sizeDelta = size; return r; }
        public static RectTransform Fill(Transform parent, string name) { var r = Box(parent, name, Vector2.zero, Vector2.zero, Vector2.zero); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
        public static Image Pic(Transform parent, string art, Vector2 anchor, Vector2 at, Vector2 size, Color? tint = null, int border = 0, float turn = 0, Vector2? pivot = null) { var r = Box(parent, art, anchor, at, size, pivot); r.localRotation = Quaternion.Euler(0, 0, turn); var i = r.gameObject.AddComponent<Image>(); i.sprite = Art(art, border); i.type = border > 0 ? Image.Type.Sliced : Image.Type.Simple; i.color = tint ?? Color.white; i.raycastTarget = false; return i; }
        public static Text Say(Transform parent, string words, Font font, int size, Color colour, Vector2 anchor, Vector2 at, TextAnchor align = TextAnchor.MiddleCenter, float turn = 0) { var r = Box(parent, "Text", anchor, at, new(10, 10)); r.localRotation = Quaternion.Euler(0, 0, turn); var t = r.gameObject.AddComponent<Text>(); t.font = font; t.fontSize = size; t.text = words; t.color = colour; t.alignment = align; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false; return t; }
        /// A strip of paper with words on it, as wide as the words.
        public static Text Strip(Transform parent, string paper, string words, Font font, int size, Color ink, Vector2 anchor, Vector2 at, float turn = 0, float minWidth = 0, Vector2? pivot = null) { var width = Mathf.Max(minWidth, Width(words, font, size) + size * 1.5f); var i = Pic(parent, paper, anchor, at, new(width, size * 1.75f), null, 14, turn, pivot); return Say(i.transform, words, font, size, ink, new(.5f, .5f), new(0, size * .04f)); }
        public static float Width(string words, Font font, int size) { font.RequestCharactersInTexture(words, size); var w = 0f; foreach (var c in words) if (font.GetCharacterInfo(c, out var k, size)) w += k.advance; return w; }
        public static void Refit(Text t, string words, float min = 0) { if (t.text == words) return; t.text = words; var r = (RectTransform)t.transform.parent; r.sizeDelta = new(Mathf.Max(min, Width(words, t.font, t.fontSize) + t.fontSize * 1.5f), r.sizeDelta.y); }
    }

    /// Many short lines at once, each with its own width and colour: the roads on the mini map.
    [RequireComponent(typeof(CanvasRenderer))] public class Net : MaskableGraphic
    {
        public readonly List<(Vector2 a, Vector2 b, float width, Color colour)> lines = new();
        protected override void OnPopulateMesh(VertexHelper h) { h.Clear(); foreach (var (a, b, w, c) in lines) { if (h.currentVertCount > 60000) break; Vector2 d = (b - a).normalized * w / 2, o = new(-d.y, d.x), p = a - d * .4f, q = b + d * .4f; var n = h.currentVertCount; h.AddVert(p - o, c, Vector2.zero); h.AddVert(p + o, c, Vector2.zero); h.AddVert(q + o, c, Vector2.zero); h.AddVert(q - o, c, Vector2.zero); h.AddTriangle(n, n + 1, n + 2); h.AddTriangle(n, n + 2, n + 3); } }
    }

    /// A line through points, for routes on the map.
    [RequireComponent(typeof(CanvasRenderer))] public class Line : MaskableGraphic
    {
        public readonly List<Vector2> points = new(); public float width = 6;
        protected override void OnPopulateMesh(VertexHelper h)
        {
            h.Clear(); for (var i = 0; i + 1 < points.Count; i++) { Vector2 a = points[i], b = points[i + 1], d = (b - a).normalized * width / 2, o = new(-d.y, d.x); a -= d * .5f; b += d * .5f; var n = h.currentVertCount; h.AddVert(a - o, color, Vector2.zero); h.AddVert(a + o, color, Vector2.zero); h.AddVert(b + o, color, Vector2.zero); h.AddVert(b - o, color, Vector2.zero); h.AddTriangle(n, n + 1, n + 2); h.AddTriangle(n, n + 2, n + 3); }
        }
    }
}
