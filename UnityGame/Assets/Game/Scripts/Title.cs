using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.UI;
namespace PMW
{
    /// NEVER LIFT: REBELS. The city goes about its day behind the logo until somebody presses Enter.
    public class Title : MonoBehaviour
    {
        public static bool Open { get; private set; } CanvasGroup group; RectTransform logo; Text press; AudioSource music; float born = -1, leaving = -1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Open = false; static float Loud => Options.Music / 10f;
        public static void Show()
        {
            Open = true; var t = new GameObject("Title").AddComponent<Title>(); var c = t.gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 500; var s = t.gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new(1920, 1080); s.matchWidthOrHeight = 1; t.group = t.gameObject.AddComponent<CanvasGroup>();
            var art = Resources.Load<Texture2D>("Title/logo"); var i = new GameObject("Logo").AddComponent<RawImage>(); i.transform.SetParent(t.transform, false); i.texture = art; t.logo = i.rectTransform; t.logo.anchorMin = t.logo.anchorMax = new(0, .5f); t.logo.pivot = new(0, .5f); t.logo.anchoredPosition = new(110, 60); t.logo.sizeDelta = new(860, 860f * art.height / art.width);
            var p = t.press = new GameObject("Press").AddComponent<Text>(); p.transform.SetParent(t.transform, false); p.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); p.fontSize = 40; p.fontStyle = FontStyle.BoldAndItalic; p.text = "PRESS ENTER"; p.horizontalOverflow = HorizontalWrapMode.Overflow; p.alignment = TextAnchor.MiddleCenter; var r = p.rectTransform; r.anchorMin = r.anchorMax = new(0, .5f); r.anchoredPosition = new(540, -330); r.sizeDelta = new(600, 60); p.gameObject.AddComponent<Shadow>().effectDistance = new(3, -3);
            t.music = t.gameObject.AddComponent<AudioSource>(); t.music.clip = Resources.Load<AudioClip>("Music/theme"); t.music.loop = true; t.music.volume = Loud;
        }
        void Update()
        {
            if (Intro.Playing) { group.alpha = 0; return; } if (born < 0) { born = Time.time; group.alpha = 1; if (music.clip) music.Play(); }
            var t = Time.time - born; var slam = 1 + 1.4f * Mathf.Exp(-t * 11); logo.localScale = Vector3.one * slam; var tick = Mathf.Floor(Time.time * 8); logo.localRotation = Quaternion.Euler(0, 0, -2 + (Mathf.PerlinNoise(tick * .7f, 3) - .5f) * 1.6f); press.color = new Color(1, 1, 1, t < .8f ? 0 : .55f + .45f * Mathf.Sign(Mathf.Sin(t * 5)));
            if (leaving >= 0) { var k = (Time.time - leaving) / .7f; group.alpha = 1 - k; music.volume = Loud * (1 - k); if (k >= 1) Destroy(gameObject); return; }
            var key = Keyboard.current; if (t > .5f && (key?.enterKey.wasPressedThisFrame == true || key?.numpadEnterKey.wasPressedThisFrame == true || key?.spaceKey.wasPressedThisFrame == true || Mouse.current?.leftButton.wasPressedThisFrame == true || Gamepad.current?.buttonSouth.wasPressedThisFrame == true)) { leaving = Time.time; Open = false; }
        }
        void OnDestroy() => Open = false;
        /// Where the camera sits meanwhile: a slow walk round the car, which stands to the right of the logo.
        public static void Camera(Transform cam, Transform car) { var a = Time.time * 9 + 150; var at = car.position + Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 6.4f); at.y = City.Height(at.x, at.z) + 1.15f + .35f * Mathf.Sin(Time.time * .17f); cam.position = at; cam.rotation = Quaternion.LookRotation(car.position + Vector3.up * .75f - cam.right * 1.7f - at); }
    }
}
