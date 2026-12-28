using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
namespace PMW
{
    /// Speed on torn paper, spray-paint revs and nitro, and a round window on the streets.
    public class Hud : MonoBehaviour
    {
        const int Bars = 22; Text speed, gear, unit, area, title, goal, help; readonly Image[] revs = new Image[Bars], nitro = new Image[12]; RectTransform tile, dash, window, arrow, north, pin; Image titlePaper, goalPaper; CanvasGroup helpGroup; RawImage plan; float titleAt = -9, scale = 1, lastGear, kick; Vector2 dashAt; readonly List<(RectTransform icon, World.Place place)> icons = new();
        void Awake()
        {
            Ui.Canvas(gameObject, 10); var root = transform; Vector2 bl = new(0, 0), br = new(1, 0), mid = new(.5f, .5f);
            // Mini map
            var hole = Ui.Pic(root, "hole", bl, new(196, 208), new(330, 330)); hole.color = Ui.Ink; hole.gameObject.AddComponent<Mask>().showMaskGraphic = true; window = Ui.Box(hole.transform, "Turns", mid, Vector2.zero, new(10, 10));
            plan = Ui.Box(window, "Plan", mid, Vector2.zero, new(400, 400)).gameObject.AddComponent<RawImage>(); plan.texture = City.I.Map; plan.raycastTarget = false;
            foreach (var p in World.Places) if (p.here) icons.Add((Ui.Pic(window, "icons/" + p.kind, mid, Vector2.zero, new(38, 38)).rectTransform, p));
            pin = Ui.Pic(window, "icons/pin", mid, Vector2.zero, new(46, 46)).rectTransform; arrow = Ui.Pic(hole.transform, "you", mid, Vector2.zero, new(44, 44)).rectTransform;
            Ui.Pic(root, "rim", bl, new(196, 208), new(404, 404)); north = Ui.Strip(root, "yellow", "N", Ui.Anton, 20, Ui.Ink, bl, new(196, 372), 0, 38).transform.parent as RectTransform; area = Ui.Strip(root, "pink", "METRO CENTRAL", Ui.Anton, 26, Ui.Ink, bl, new(200, 38), 2.5f, 200);
            // Speed
            dash = Ui.Box(root, "Dash", br, dashAt = new(-262, 158), new(480, 260)); dash.localRotation = Quaternion.Euler(0, 0, 2.5f); Ui.Pic(dash, "panel", mid, new(0, -6), new(492, 236), null, 60); Ui.Pic(dash, "tape", mid, new(-196, 108), new(120, 30), null, 0, 34);
            speed = Ui.Say(dash, "0", Ui.Anton, 136, Ui.Paper, mid, new(98, -4), TextAnchor.MiddleRight); unit = Ui.Say(dash, "KM/H", Ui.Marker, 28, Ui.Acid, mid, new(152, -34), TextAnchor.MiddleCenter, -4);
            tile = Ui.Pic(dash, "tile", mid, new(-172, -8), new(116, 116), null, 0, -7).rectTransform; gear = Ui.Say(tile, "1", Ui.Anton, 74, Ui.Ink, mid, new(0, 2));
            for (var i = 0; i < Bars; i++) { var t = i / (Bars - 1f); revs[i] = Ui.Pic(dash, "bar", mid, new(-204 + i * 19.4f, 88 + t * t * 12), new(23, 34 + t * t * 26)); }
            for (var i = 0; i < nitro.Length; i++) nitro[i] = Ui.Pic(dash, "bar", mid, new(-84 + i * 25f, -88), new(30, 24)); Ui.Say(dash, "NITRO", Ui.Marker, 22, Ui.Pink, mid, new(-158, -88), TextAnchor.MiddleCenter, 3);
            // Words
            goal = Ui.Strip(root, "black", "-", Ui.Anton, 28, Ui.Acid, new(.5f, 1), new(0, -58), -1); goalPaper = goal.transform.parent.GetComponent<Image>(); title = Ui.Strip(root, "pink", "-", Ui.Marker, 58, Ui.Ink, new(.5f, 0), new(0, 170), -2.5f); titlePaper = title.transform.parent.GetComponent<Image>();
            var bar = Ui.Box(root, "Help", new(.5f, 0), new(0, 44), new(10, 10)); helpGroup = bar.gameObject.AddComponent<CanvasGroup>(); help = Ui.Strip(bar, "tape", "W A S D  drive    SPACE  drift    SHIFT  nitro    R  back on road    M  map    ESC  menu", Ui.Typed, 24, Ui.Ink, mid, Vector2.zero, .6f);
        }
        public void Say(string t) { Ui.Refit(title, t.ToUpperInvariant()); titleAt = Time.unscaledTime; }
        /// Puts an icon on the mini map; far ones slide along the rim if they matter.
        void Pin(RectTransform i, Vector3 at, Vector3 me, float metres, bool always, float turn) { var d = new Vector2(at.x - me.x, at.z - me.z) * (165 / metres); var show = always || d.magnitude < 160; if (i.gameObject.activeSelf != show) i.gameObject.SetActive(show); if (!show) return; i.anchoredPosition = d.magnitude > 142 ? d.normalized * 142 : d; i.localRotation = Quaternion.Euler(0, 0, -turn); }
        void LateUpdate()
        {
            var g = Game.I; var p = g.player; if (!p) return; var dt = Time.deltaTime; var me = p.transform.position; var fast = Mathf.Clamp01(Mathf.Abs(p.speed) / 70);
            speed.text = Mathf.RoundToInt(Options.Speed(Mathf.Abs(p.speed))).ToString(); unit.text = Options.Unit; var now = p.speed < -1 ? 0 : p.gear; if (now != lastGear) { lastGear = now; gear.text = now == 0 ? "R" : now.ToString(); kick = 1; } kick = Mathf.MoveTowards(kick, 0, dt * 5); tile.localScale = Vector3.one * (1 + kick * .28f); tile.localRotation = Quaternion.Euler(0, 0, -7 + kick * 14);
            for (var i = 0; i < Bars; i++) { var t = i / (Bars - 1f); var on = t < p.rpm - .02f; revs[i].color = on ? t > .82f ? Ui.Pink : t > .6f ? new Color(1, .56f, .16f) : Ui.Acid : new Color(1, 1, 1, .11f); }
            for (var i = 0; i < nitro.Length; i++) nitro[i].color = (i + .5f) / nitro.Length < p.nitro ? p.nitroOn ? Color.Lerp(Ui.Pink, Color.white, Mathf.PingPong(Time.time * 9 + i * .3f, 1)) : Ui.Pink : new Color(1, 1, 1, .1f);
            var tick = Mathf.Floor(Time.time * 14); var rattle = p.nitroOn ? 5 : p.rpm > .95f ? 2 : 0; dash.anchoredPosition = dashAt + new Vector2(Mathf.PerlinNoise(tick, 0) - .5f, Mathf.PerlinNoise(0, tick) - .5f) * rattle;
            // The map looks further ahead the faster we go.
            var metres = Mathf.Lerp(150, 290, fast); scale = Mathf.Lerp(scale, metres, 1 - Mathf.Exp(-2 * dt)); if (scale < 100) scale = metres; var c = City.I; var span = scale * 2 * 400 / 330; var size = new Vector2(span / (c.Map.width * .5f), span / (c.Map.height * .5f)); plan.uvRect = new Rect(c.MapUV(me) - size / 2, size);
            var turn = Options.NorthUp == 1 ? 0 : g.cam.transform.eulerAngles.y; window.localRotation = Quaternion.Euler(0, 0, turn); arrow.localRotation = Quaternion.Euler(0, 0, turn - p.transform.eulerAngles.y); var a = (90 + turn) * Mathf.Deg2Rad; north.anchoredPosition = new Vector2(196, 208) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 164;
            foreach (var (icon, place) in icons) Pin(icon, World.ToGame(new(place.x, place.y)), me, scale, false, turn);
            var to = World.Waypoint; if (to != null) { var at = World.ToGame(to.Value); Pin(pin, at, me, scale, true, turn); if (new Vector2(at.x - me.x, at.z - me.z).magnitude < 25) { Say("You are here"); World.Go(null); } else Ui.Refit(goal, $"{(World.WaypointName ?? "Waypoint").ToUpperInvariant()}   {Options.Far(World.Remaining)}"); } else pin.gameObject.SetActive(false); goalPaper.gameObject.SetActive(World.Waypoint != null);
            Ui.Refit(area, World.Area(World.ToMap(me)).ToUpperInvariant(), 200);
            var show = Mathf.Clamp01(2.4f - (Time.unscaledTime - titleAt)); titlePaper.color = new Color(1, 1, 1, show); title.color = new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, show); titlePaper.transform.localScale = Vector3.one * (1 + .5f * Mathf.Exp(-(Time.unscaledTime - titleAt) * 14)); if (Time.timeSinceLevelLoad > 40) helpGroup.alpha = Mathf.MoveTowards(helpGroup.alpha, 0, dt);
        }
    }
}
