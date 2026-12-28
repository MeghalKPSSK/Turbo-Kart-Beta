using System; using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// The whole island on paper (tools/unity/world): its roads and places, in pixels of the design map.
    public static class World
    {
        [Serializable] public class Place { public string kind, name; public float x, y; [NonSerialized] public bool here; }
        [Serializable] public class Road { public string kind, name; public float[] points; }
        [Serializable] class Data { public int width, height; public float metresPerPixel, cityX, cityY; public Place[] places; public Road[] roads; }
        static Data data; static List<Place> all; static Vector2[] node; static List<(int to, float far)>[] links; public static Vector2? Waypoint; public static string WaypointName; public static readonly List<Vector2> Route = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { data = null; all = null; node = null; links = null; Waypoint = null; Route.Clear(); }
        static Data D => data ??= JsonUtility.FromJson<Data>(Resources.Load<TextAsset>("World/world").text);
        public static Vector2 Size => new(D.width, D.height); public static float Metres => D.metresPerPixel;
        /// Between the game's metres and the map. The streets that exist today sit in the middle of Metro Central.
        public static Vector2 ToMap(Vector3 p) { var c = City.I.Bounds.center; return new(D.cityX + (p.x - c.x) / Metres, D.cityY - (p.z - c.y) / Metres); }
        public static Vector3 ToGame(Vector2 m) { var c = City.I.Bounds.center; return new((m.x - D.cityX) * Metres + c.x, 0, (D.cityY - m.y) * Metres + c.y); }
        public static List<Place> Places { get { if (all == null) { all = new(D.places); foreach (var (kind, name, at) in City.I.Sites) { var m = ToMap(at); all.Add(new Place { kind = kind, name = name, x = m.x, y = m.y, here = true }); } } return all; } }
        public static string Area(Vector2 m) { var best = "Metro Central"; var near = 1e9f; foreach (var p in Places) if (p.kind == "area") { var d = (new Vector2(p.x, p.y) - m).sqrMagnitude; if (d < near) { near = d; best = p.name; } } return best; }

        static void Graph()
        {
            if (node != null) return; var at = new List<Vector2>(); var road = new List<int>(); var l = new List<List<(int, float)>>(); var k = 0;
            foreach (var r in D.roads) { for (var i = 0; i + 1 < r.points.Length; i += 2) { at.Add(new(r.points[i], r.points[i + 1])); road.Add(k); l.Add(new()); if (i > 0) { int a = at.Count - 2, b = at.Count - 1; var d = Vector2.Distance(at[a], at[b]); l[a].Add((b, d)); l[b].Add((a, d)); } } k++; }
            for (var a = 0; a < at.Count; a++) for (var b = a + 1; b < at.Count; b++) if (road[a] != road[b]) { var d = (at[a] - at[b]).sqrMagnitude; if (d < 49) { d = Mathf.Sqrt(d) + 1; l[a].Add((b, d)); l[b].Add((a, d)); } }
            node = at.ToArray(); links = l.ToArray();
        }
        static int Nearest(Vector2 p) { var best = 0; var near = 1e9f; for (var i = 0; i < node.Length; i++) { var d = (node[i] - p).sqrMagnitude; if (d < near) { near = d; best = i; } } return best; }
        public static void Go(Vector2? to, string name = null) { Waypoint = to; WaypointName = name; Reroute(); }
        /// Shortest way along the roads from the player to the waypoint.
        public static void Reroute()
        {
            Route.Clear(); if (Waypoint == null || !Game.I.player) return; Graph(); var me = ToMap(Game.I.player.transform.position); int a = Nearest(me), b = Nearest(Waypoint.Value); var far = new float[node.Length]; var from = new int[node.Length]; Array.Fill(far, 1e9f); far[a] = 0; from[a] = -1; var open = new SortedSet<(float, int)> { (0, a) };
            while (open.Count > 0) { var (d, i) = open.Min; open.Remove((d, i)); if (i == b) break; foreach (var (to, len) in links[i]) if (d + len < far[to]) { open.Remove((far[to], to)); far[to] = d + len; from[to] = i; open.Add((far[to], to)); } }
            Route.Add(Waypoint.Value); if (far[b] < 1e8f) for (var i = b; i >= 0; i = from[i]) Route.Add(node[i]); Route.Add(me); Route.Reverse();
        }
        public static float Remaining { get { if (Waypoint == null) return 0; var me = ToMap(Game.I.player.transform.position); if (Route.Count < 3) return Vector2.Distance(me, Waypoint.Value) * Metres; var sum = 0f; for (var i = 1; i < Route.Count; i++) sum += Vector2.Distance(Route[i - 1], Route[i]); return Mathf.Max(sum, Vector2.Distance(me, Waypoint.Value)) * Metres; } }
    }

    /// What the player chose in the menu, kept between games.
    public static class Options
    {
        static int Get(string k, int d) => PlayerPrefs.GetInt("nlr." + k, d); static void Set(string k, int v) { PlayerPrefs.SetInt("nlr." + k, v); PlayerPrefs.Save(); }
        public static int Music { get => Get("music", 6); set => Set("music", value); } public static int Miles { get => Get("miles", 0); set => Set("miles", value); } public static int Cars { get => Get("traffic", 2); set => Set("traffic", value); }
        public static int Camera { get => Get("camera", 1); set => Set("camera", value); } public static int NorthUp { get => Get("north", 0); set => Set("north", value); } public static int Skin { get => Get("skin", 0); set => Set("skin", value); } public static int Quality { get => Get("quality", 2); set => Set("quality", value); }
        public static float Speed(float mps) => mps * (Miles == 1 ? 2.23694f : 3.6f); public static string Unit => Miles == 1 ? "MPH" : "KM/H";
        public static string Far(float metres) => Miles == 1 ? (metres < 400 ? $"{Mathf.RoundToInt(metres * 1.09361f / 10) * 10} YD" : $"{metres / 1609.34f:0.0} MI") : metres < 1000 ? $"{Mathf.RoundToInt(metres / 10) * 10} M" : $"{metres / 1000:0.0} KM";
        public static float Back => new[] { .8f, 1, 1.35f }[Camera]; public static int Fleet => new[] { 0, 18, 38, 52 }[Cars];
        public static void Apply() { if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset rp) { rp.renderScale = new[] { .67f, .85f, 1 }[Quality]; rp.shadowDistance = new[] { 80, 130, 170 }[Quality]; } }
    }
}
