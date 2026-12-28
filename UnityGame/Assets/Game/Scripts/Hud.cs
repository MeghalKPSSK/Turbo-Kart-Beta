using UnityEngine; using UnityEngine.UI;
namespace PMW
{
    /// Speed, gear, nitro and the turning mini map.
    public class Hud : MonoBehaviour
    {
        Text speed, gear, unit, street, help, title; float titleAt; Image nitro, revs; RawImage map; RectTransform arrow; Font font; Transform root; Sprite disc, ring, arc, tri;
        public const float MapMetres = 170;
        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); var c = gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; var s = gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 1; root = transform;
            disc = Shape(256, (r, a) => 1 - Mathf.Clamp01((r - .98f) * 60)); ring = Shape(256, (r, a) => Mathf.Clamp01((r - .93f) * 60) * Mathf.Clamp01((.985f - r) * 60)); arc = Shape(512, (r, a) => Mathf.Clamp01((r - .84f) * 90) * Mathf.Clamp01((.97f - r) * 90) * (Mathf.Repeat(a * 48, 1) < .72f ? 1 : 0)); tri = Triangle();
            // Mini map, bottom left
            var m = Img("Map", disc, new Color(.05f, .06f, .08f, .8f), new(0, 0), new(170, 170), new(270, 270)); m.gameObject.AddComponent<Mask>().showMaskGraphic = true; map = new GameObject("Plan").AddComponent<RawImage>(); map.transform.SetParent(m.transform, false); map.rectTransform.sizeDelta = new(400, 400); map.texture = City.I.Map; map.color = new Color(1, 1, 1, .92f);
            Img("Rim", ring, new Color(1, .62f, .2f, .95f), new(0, 0), new(170, 170), new(284, 284)); arrow = Img("You", tri, new Color(1, .55f, .1f), new(0, 0), new(170, 170), new(30, 36)).rectTransform; Label("N", 20, new(0, 0), new(170, 322), TextAnchor.MiddleCenter);
            // Speed, bottom right
            Img("Back", disc, new Color(.03f, .04f, .06f, .62f), new(1, 0), new(-190, 190), new(330, 330)); var dim = Img("RevBack", arc, new Color(1, 1, 1, .14f), new(1, 0), new(-190, 190), new(330, 330)); Fill(dim, .75f); revs = Img("Revs", arc, new Color(1, .62f, .2f), new(1, 0), new(-190, 190), new(330, 330)); Fill(revs, 0); nitro = Img("Nitro", arc, new Color(.3f, .75f, 1), new(1, 0), new(-190, 190), new(262, 262)); Fill(nitro, 0);
            speed = Label("0", 92, new(1, 0), new(-190, 200), TextAnchor.MiddleCenter, FontStyle.BoldAndItalic); unit = Label("KM/H", 20, new(1, 0), new(-190, 142), TextAnchor.MiddleCenter); gear = Label("1", 40, new(1, 0), new(-190, 98), TextAnchor.MiddleCenter, FontStyle.Bold); gear.color = new Color(1, .62f, .2f);
            title = Label("", 64, new(.5f, 0), new(0, 130), TextAnchor.MiddleCenter, FontStyle.BoldAndItalic); help = Label("W A S D  drive     SPACE  handbrake drift     SHIFT  nitro     R  back on the road     C  next car     B  next bike", 22, new(.5f, 0), new(0, 46), TextAnchor.MiddleCenter);
        }
        public void Say(string t) { title.text = t.ToUpperInvariant(); titleAt = Time.time; }
        static void Fill(Image i, float v) { i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Radial360; i.fillOrigin = (int)Image.Origin360.Bottom; i.fillClockwise = true; i.rectTransform.localRotation = Quaternion.Euler(0, 0, -45); i.fillAmount = v; }
        public Image Img(string n, Sprite s, Color c, Vector2 anchor, Vector2 at, Vector2 size) { var i = new GameObject(n).AddComponent<Image>(); i.transform.SetParent(root, false); i.sprite = s; i.color = c; i.raycastTarget = false; var r = i.rectTransform; r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = at; r.sizeDelta = size; return i; }
        public Text Label(string t, int size, Vector2 anchor, Vector2 at, TextAnchor align, FontStyle style = FontStyle.Bold) { var x = new GameObject("Text").AddComponent<Text>(); x.transform.SetParent(root, false); x.font = font; x.text = t; x.fontSize = size; x.fontStyle = style; x.alignment = align; x.horizontalOverflow = HorizontalWrapMode.Overflow; x.verticalOverflow = VerticalWrapMode.Overflow; x.raycastTarget = false; var r = x.rectTransform; r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = at; r.sizeDelta = new(300, size + 10); var s = x.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, .7f); s.effectDistance = new(2, -2); return x; }
        static Sprite Shape(int n, System.Func<float, float, float> f) { var t = new Texture2D(n, n, TextureFormat.RGBA32, true); var p = new Color32[n * n]; for (var y = 0; y < n; y++) for (var x = 0; x < n; x++) { var v = new Vector2(x + .5f, y + .5f) / n * 2 - Vector2.one; p[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(f(v.magnitude, Mathf.Atan2(v.x, -v.y) / 6.2832f + .5f)))); } t.SetPixels32(p); t.Apply(); return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one / 2); }
        static Sprite Triangle() { const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, true); var p = new Color32[n * n]; for (var y = 0; y < n; y++) for (var x = 0; x < n; x++) { float u = Mathf.Abs(x - 31.5f) / 32, v = y / 63f; var a = Mathf.Clamp01(((1 - v) * .9f - u) * 24) * Mathf.Clamp01((v - .22f * (1 - u * 1.4f)) * 24); p[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255)); } t.SetPixels32(p); t.Apply(); return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one / 2); }
        void LateUpdate()
        {
            var g = Game.I; var p = g.player; if (!p) return; speed.text = Mathf.RoundToInt(Mathf.Abs(p.speed) * 3.6f).ToString(); gear.text = p.speed < -1 ? "R" : p.gear.ToString(); revs.fillAmount = p.rpm * .75f; revs.color = p.rpm > .93f ? new Color(1, .2f, .1f) : new Color(1, .62f, .2f); nitro.fillAmount = p.nitro * .75f; nitro.color = p.nitroOn ? Color.white : new Color(.3f, .75f, 1);
            var c = City.I; var uv = c.MapUV(p.transform.position); var size = new Vector2(MapMetres * 2 * 400 / 270 / c.Map.width * 2, MapMetres * 2 * 400 / 270 / c.Map.height * 2); map.uvRect = new Rect(uv - size / 2, size); map.rectTransform.localRotation = Quaternion.Euler(0, 0, g.cam.transform.eulerAngles.y); arrow.localRotation = Quaternion.Euler(0, 0, g.cam.transform.eulerAngles.y - p.transform.eulerAngles.y);
            title.color = new Color(1, 1, 1, Mathf.Clamp01(2.6f - (Time.time - titleAt)));
            if (Time.timeSinceLevelLoad > 14) help.color = Color.Lerp(help.color, Color.clear, Time.deltaTime * 2);
        }
    }
}
