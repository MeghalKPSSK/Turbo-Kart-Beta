using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.UI; using UnityEngine.Video;
namespace PMW
{
    /// The studio intros (tools/unity/intro/punk.py): Lunara Studios, then The Phoenix Dragon Games.
    /// Any key or click jumps to the second one, and again into the game.
    public class Intro : MonoBehaviour
    {
        public static bool Playing { get; private set; } /* the film is running, so the machine may get on with other work */ public static bool Rolling { get; private set; } const double Second = 16 * 60 / 190.0; VideoPlayer video; RawImage screen; RenderTexture target; float started = -1, wait;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Playing = Rolling = false;
        public static void Play()
        {
            var clip = Resources.Load<VideoClip>("Intro/StudioIntros"); if (!clip) return; Playing = true; var i = new GameObject("Intro").AddComponent<Intro>(); var c = i.gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 1000;
            RawImage Full(string n) { var r = new GameObject(n).AddComponent<RawImage>(); r.transform.SetParent(i.transform, false); r.rectTransform.anchorMin = Vector2.zero; r.rectTransform.anchorMax = Vector2.one; r.rectTransform.offsetMin = r.rectTransform.offsetMax = Vector2.zero; return r; }
            Full("Black").color = Color.black; i.target = new RenderTexture(1920, 1080, 0); i.screen = Full("Picture"); i.screen.texture = i.target; i.screen.color = Color.clear; var f = i.screen.gameObject.AddComponent<AspectRatioFitter>(); f.aspectMode = AspectRatioFitter.AspectMode.FitInParent; f.aspectRatio = 16 / 9f;
            var v = i.video = i.gameObject.AddComponent<VideoPlayer>(); v.playOnAwake = false; v.clip = clip; v.renderMode = VideoRenderMode.RenderTexture; v.targetTexture = i.target; v.audioOutputMode = VideoAudioOutputMode.Direct; v.loopPointReached += _ => i.End(); v.prepareCompleted += p => { p.Play(); i.started = Time.unscaledTime; }; v.errorReceived += (_, m) => { Debug.LogWarning("[pmw] intro: " + m); i.End(); }; v.Prepare();
        }
        void Update()
        {
            /* a frame that hangs while something loads is not the film being late */ wait += Mathf.Min(.1f, Time.unscaledDeltaTime); if (started < 0) { if (wait > 15) { Debug.LogWarning("[pmw] intro: never got ready"); End(); } return; } if (video.frame > 0) { screen.color = Color.white; Rolling = true; } else if (Time.unscaledTime - started > 8) { End(); return; } if (Time.unscaledTime - started < .4f) return;
            var press = Keyboard.current?.anyKey.wasPressedThisFrame == true || Mouse.current?.leftButton.wasPressedThisFrame == true || Gamepad.current?.buttonSouth.wasPressedThisFrame == true; if (!press) return; if (video.time < Second - .2) video.time = Second; else End();
        }
        void End() { if (!Playing) return; Debug.Log($"[pmw] intro ended at {video.time:0.0} of {video.length:0.0}s"); Playing = Rolling = false; Destroy(gameObject); }
        void OnDestroy() { Playing = Rolling = false; if (target) target.Release(); }
    }
}
