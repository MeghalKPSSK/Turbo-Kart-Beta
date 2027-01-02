using System; using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// The whole island on paper (tools/unity/world): its roads and places, in pixels of the design map.
    public static class World
    {
        [Serializable, UnityEngine.Scripting.Preserve] public class Place { [UnityEngine.Scripting.Preserve] public string kind, name; [UnityEngine.Scripting.Preserve] public float x, y; [NonSerialized] public bool here; }
        [Serializable, UnityEngine.Scripting.Preserve] public class Road { [UnityEngine.Scripting.Preserve] public string kind, name; [UnityEngine.Scripting.Preserve] public float[] points; }
        [Serializable, UnityEngine.Scripting.Preserve] class Data { [UnityEngine.Scripting.Preserve] public int width, height; [UnityEngine.Scripting.Preserve] public float metresPerPixel, cityX, cityY; [UnityEngine.Scripting.Preserve] public Place[] places; [UnityEngine.Scripting.Preserve] public Road[] roads; }
        static Data data; static List<Place> all; public static Vector2? Waypoint; public static string WaypointName; public static readonly List<Vector2> Route = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { data = null; all = null; Waypoint = null; Way.Clear(); turns.Clear(); Route.Clear(); Options.Reset(); }
        static Data D => data ??= JsonUtility.FromJson<Data>(Resources.Load<TextAsset>("World/world").text);
        public static Vector2 Size => new(D.width, D.height); public static float Metres => D.metresPerPixel; public static Vector2 CityAt => new(D.cityX, D.cityY);
        /// Between the game's metres and the map. The streets that exist today sit in the middle of Neon Downtown.
        public static Vector2 ToMap(Vector3 p) { var c = City.I.Bounds.center; return new(D.cityX + (p.x - c.x) / Metres, D.cityY - (p.z - c.y) / Metres); }
        public static Vector3 ToGame(Vector2 m) { var c = City.I.Bounds.center; return new((m.x - D.cityX) * Metres + c.x, 0, (D.cityY - m.y) * Metres + c.y); }
        public static List<Place> Places { get { if (all == null) { all = new(D.places); foreach (var p in all) p.here = p.kind != "area"; foreach (var (kind, name, at) in City.I.Sites) { var m = ToMap(at); all.Add(new Place { kind = kind, name = name, x = m.x, y = m.y, here = true }); } } return all; } }
        public static string Area(Vector2 m) { var best = "Neon Downtown"; var near = 1e9f; foreach (var p in Places) if (p.kind == "area") { var d = (new Vector2(p.x, p.y) - m).sqrMagnitude; if (d < near) { near = d; best = p.name; } } return best; }

        /// The way from the car to the marker, along streets and roads, and the turns on it.
        public static readonly List<Vector3> Way = new(); static readonly List<(int at, int side)> turns = new(); static readonly List<float> run = new(); static int done; static float againAt; static Vector3 goal; static bool fixed_; public static int Done => done;
        public static void Go(Vector2? to, string name = null) { Waypoint = to; WaypointName = name; if (to == null) { Way.Clear(); turns.Clear(); Route.Clear(); return; } goal = ToGame(to.Value); fixed_ = false; Plan(); }
        /// Along this line and no other: round a race track.
        public static void Follow(List<Vector3> way, string name) {
            Waypoint = ToMap(way[^1]); WaypointName = name; goal = way[^1]; fixed_ = true; Way.Clear(); Way.AddRange(way); turns.Clear(); Sum();
            for (var i = 2; i < way.Count - 3; i++) { Vector3 a = way[i] - way[i - 2], b = way[i + 3] - way[i + 1]; a.y = b.y = 0; var turn = Vector3.SignedAngle(a, b, Vector3.up); if (Mathf.Abs(turn) > 48) { turns.Add((i, turn > 0 ? 1 : -1)); i += 5; } }
        }
        static void Sum() { done = 0; againAt = Time.unscaledTime + 1.5f; run.Clear(); var d = 0f; for (var i = 0; i < Way.Count; i++) { if (i > 0) d += Flat(Way[i], Way[i - 1]); run.Add(d); } Route.Clear(); turns.RemoveAll(t => t.at >= Way.Count); var last = -99f; for (var i = 0; i < Way.Count; i++) if (i == Way.Count - 1 || run[i] - last > 30) { last = run[i]; Route.Add(ToMap(Way[i])); } }
        static void Plan()
        {
            var t = Game.I.player.transform; Island.I.Way(t.position, t.forward, goal, Way, turns); Sum();
        }
        static float Flat(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return Mathf.Sqrt(x * x + z * z); }
        /// Keeps up with the car, and thinks again when it leaves the way.
        public static void Guide()
        {
            if (Waypoint == null || !Game.I.player || Way.Count == 0) return; var me = Game.I.player.transform.position; var best = 1e9f; var at = done; for (var i = Mathf.Max(0, done - 4); i < Mathf.Min(Way.Count - 1, done + 40); i++) { var d = Flat(me, Beside(me, Way[i], Way[i + 1])); if (d < best - .01f) { best = d; at = i; } } done = at; if (best > 38 && !fixed_ && Time.unscaledTime > againAt) Plan();
        }
        public static Vector3 Beside(Vector3 p, Vector3 a, Vector3 b) { var d = b - a; var t = Mathf.Clamp01(((p.x - a.x) * d.x + (p.z - a.z) * d.z) / Mathf.Max(.01f, d.x * d.x + d.z * d.z)); return a + d * t; }
        static float Gone { get { if (Way.Count < 2) return 0; var i = Mathf.Min(done, Way.Count - 2); return run[i] + Flat(Way[i], Beside(Game.I.player.transform.position, Way[i], Way[i + 1])); } }
        /// What to do next, in words.
        public static string Hint
        {
            get
            {
                if (Way.Count < 2) return ""; var i = Mathf.Min(done, Way.Count - 2); var f = Game.I.player.transform.forward; var a = Way[i + 1] - Way[i]; a.y = 0; if (f.x * a.x + f.z * a.z < -.5f * a.magnitude && Mathf.Abs(Game.I.player.speed) < 40) return "TURN AROUND"; var gone = Gone;
                foreach (var t in turns) { var left = run[t.at] - gone; if (left < -8) continue; var side = t.side > 0 ? "RIGHT" : "LEFT"; return left < 35 ? $"TURN {side} NOW" : $"{side} IN {Options.Far(left)}"; } return "KEEP GOING";
            }
        }
        public static float Remaining => Waypoint == null || Way.Count < 2 ? 0 : Mathf.Max(0, run[^1] - Gone);
        public static bool Arrived { get { if (Waypoint == null) return false; var me = Game.I.player.transform.position; return Flat(goal, me) < 28 || Way.Count > 1 && Remaining < 22; } }
    }

    /// What the player chose in the menu, kept between games.
    public static class Options
    {
        const string SkinOrderVersionKey = "nlr.skin-order-version";
        static bool skinOrderChecked;
        static int Get(string k, int d) => PlayerPrefs.GetInt("nlr." + k, d); static void Set(string k, int v) { PlayerPrefs.SetInt("nlr." + k, v); PlayerPrefs.Save(); }
        internal static void Reset() => skinOrderChecked = false;
        static void MigrateSkinOrder()
        {
            if (skinOrderChecked) return;
            skinOrderChecked = true;
            if (PlayerPrefs.GetInt(SkinOrderVersionKey, 0) != 0) return;
            const string key = "nlr.skin";
            if (PlayerPrefs.HasKey(key))
            {
                var stored = PlayerPrefs.GetString(key, null);
                var oldIndex = stored == null ? PlayerPrefs.GetInt(key, -1)
                    : int.TryParse(stored, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var parsed) ? parsed : -1;
                if (oldIndex is >= 0 and <= 9) PlayerPrefs.SetInt(key, oldIndex == 9 ? 0 : oldIndex + 1);
            }
            PlayerPrefs.SetInt(SkinOrderVersionKey, 1);
            PlayerPrefs.Save();
        }
        public static int Sound { get => Get("sound", 8); set => Set("sound", value); } public static int Mirror { get => Get("mirror", 1); set => Set("mirror", value); } public static int Music { get => Get("music", 6); set => Set("music", value); } public static int Miles { get => Get("miles", 0); set => Set("miles", value); } public static int Cars { get => Get("traffic", 2); set => Set("traffic", value); }
        public static int Camera { get => Get("camera", 1); set => Set("camera", value); } public static int NorthUp { get => Get("north", 0); set => Set("north", value); } public static int Skin { get { MigrateSkinOrder(); return Get("skin", 0); } set { MigrateSkinOrder(); Set("skin", value); } } public static int Quality { get => Get("quality", 2); set => Set("quality", value); }
        public static int Look { get => Get("look", 0); set => Set("look", value); } public static int Clock { get => Get("clock", 0); set => Set("clock", value); } public static int Weather { get => Get("weather", 0); set => Set("weather", value); }
        public static float Speed(float mps) => mps * (Miles == 1 ? 2.23694f : 3.6f); public static string Unit => Miles == 1 ? "MPH" : "KM/H";
        public static string Far(float metres) => Miles == 1 ? (metres < 400 ? $"{Mathf.RoundToInt(metres * 1.09361f / 10) * 10} YD" : $"{metres / 1609.34f:0.0} MI") : metres < 1000 ? $"{Mathf.RoundToInt(metres / 10) * 10} M" : $"{metres / 1000:0.0} KM";
        public static float Back => new[] { .8f, 1, 1.35f }[Mathf.Clamp(Camera, 0, 2)]; public static int Fleet => new[] { 0, 18, 38, 52 }[Cars];
        // Sharpness: Balanced is native resolution, Best supersamples a little; below native, FSR upscaling (with its sharpening pass) replaces the soft bilinear upscale. MSAA 4x on Balanced/Best keeps paint/glass edges crisp without SMAA having to blur them.
        public static float Scale => new[] { .8f, 1, 1 }[Mathf.Clamp(Quality, 0, 2)];
        /// The upscaler costs 2 to 3 ms even when there is nothing to enlarge, so it only runs below full size; at full size PMWAir does the sharpening.
        public static UnityEngine.Rendering.Universal.UpscalingFilterSelection Filter(float scale) { var full = scale > .995f; Shader.SetGlobalFloat("_Crisp", full ? 1 : 0); return full ? UnityEngine.Rendering.Universal.UpscalingFilterSelection.Linear : UnityEngine.Rendering.Universal.UpscalingFilterSelection.FSR; }
        /// Very dense screens are drawn at most 2560 wide and left to the system to enlarge: the last step to full density costs a third more and shows almost nothing.
        static void Fit()
        {
#if !UNITY_EDITOR
            var d = Display.main; int w = d.systemWidth, h = d.systemHeight; if (!Screen.fullScreen || w <= 2560) return;
            // A Mac with a notch keeps the strip beside it for itself, so the real shape is the one the system first gave the game; until that is known, a close guess.
            if (Screen.width > 2560) PlayerPrefs.SetFloat($"nlr.shape.{w}", Screen.height / (float)Screen.width); var shape = PlayerPrefs.GetFloat($"nlr.shape.{w}", w / (float)h < 1.56f ? 1846f / 2940 : h / (float)w);
            var to = Mathf.RoundToInt(2560 * shape); if (Screen.width != 2560 || Screen.height != to) Screen.SetResolution(2560, to, FullScreenMode.FullScreenWindow);
#endif
        }
        public static void Apply() { Fit(); Shader.SetGlobalFloat("_Toon", Look); if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset rp) { var q = Mathf.Clamp(Quality, 0, 2); rp.renderScale = Scale * Perf.Cut; rp.msaaSampleCount = new[] { 2, 4, 4 }[q]; rp.supportsCameraOpaqueTexture = false; /* nothing reads it */ rp.upscalingFilter = Filter(rp.renderScale); rp.fsrOverrideSharpness = true; rp.fsrSharpness = .85f; rp.shadowDistance = new[] { 80, 120, 150 }[q]; } }
    }

    public enum ControlAction
    {
        Accelerate,
        Brake,
        SteerLeft,
        SteerRight,
        Handbrake,
        Nitro,
        Recover,
        Camera,
        Horn,
        SlowTime
    }

    public static class ControlBindings
    {
        public static readonly ControlAction[] Actions =
        {
            ControlAction.Accelerate, ControlAction.Brake, ControlAction.SteerLeft, ControlAction.SteerRight,
            ControlAction.Handbrake, ControlAction.Nitro, ControlAction.Recover, ControlAction.Camera, ControlAction.Horn, ControlAction.SlowTime
        };

        static readonly UnityEngine.InputSystem.Key[] Defaults =
        {
            UnityEngine.InputSystem.Key.W, UnityEngine.InputSystem.Key.S,
            UnityEngine.InputSystem.Key.A, UnityEngine.InputSystem.Key.D,
            UnityEngine.InputSystem.Key.Space, UnityEngine.InputSystem.Key.LeftShift,
            UnityEngine.InputSystem.Key.R, UnityEngine.InputSystem.Key.V, UnityEngine.InputSystem.Key.H, UnityEngine.InputSystem.Key.F
        };

        public static UnityEngine.InputSystem.Key Get(ControlAction action)
        {
            var i = (int)action;
            var value = PlayerPrefs.GetString("nlr.control." + action, Defaults[i].ToString());
            return System.Enum.TryParse<UnityEngine.InputSystem.Key>(value, out var key) ? key : Defaults[i];
        }

        public static void Set(ControlAction action, UnityEngine.InputSystem.Key key)
        {
            PlayerPrefs.SetString("nlr.control." + action, key.ToString());
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            foreach (var action in Actions) Set(action, Defaults[(int)action]);
        }

        public static bool IsPressed(UnityEngine.InputSystem.Keyboard keyboard, ControlAction action)
        {
            if (keyboard == null) return false;
            var key = keyboard[Get(action)];
            return key != null && key.isPressed;
        }

        public static string Name(ControlAction action) => action switch
        {
            ControlAction.Accelerate => "ACCELERATE",
            ControlAction.Brake => "BRAKE / REVERSE",
            ControlAction.SteerLeft => "STEER LEFT",
            ControlAction.SteerRight => "STEER RIGHT",
            ControlAction.Handbrake => "HANDBRAKE",
            ControlAction.Nitro => "NITRO",
            ControlAction.Recover => "RECOVER",
            ControlAction.Camera => "CHANGE CAMERA",
            ControlAction.Horn => "HORN", ControlAction.SlowTime => "SPEEDBREAKER",
            _ => action.ToString().ToUpperInvariant()
        };
    }
}
