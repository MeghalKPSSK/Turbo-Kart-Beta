using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// Rep for driving like you mean it: air, drifts, near misses, flat-out runs and smashing things. Chain them and they multiply.
    public class Stunts : MonoBehaviour
    {
        public static Stunts I; public static int Rep => I ? I.rep : 0; public string Live { get; private set; } = ""; public string Last { get; private set; } = ""; public float LastAt { get; private set; } = -9; public int Chain => Time.time < until ? chain : 1;
        int rep, chain = 1; float until, air, drift, driftGap, flat, crashAt = -9, topAir; Vector3 left; Vehicle seen; readonly Dictionary<TrafficCar, float> passed = new(); readonly List<(TrafficCar c, float at, float gap)> close = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => I = null;
        void Awake() { I = this; rep = PlayerPrefs.GetInt("nlr.rep", 0); }
        /// After a save is loaded or a new game begun: what it says counts.
        public static void Reload() { if (!I) return; I.rep = PlayerPrefs.GetInt("nlr.rep", 0); I.chain = 1; I.until = 0; }
        void OnDestroy() => PlayerPrefs.Save();

        void Bank(string what, float points)
        {
            if (what == "DRIFT") Spots.Drifted(points); if (Time.time < until) chain = Mathf.Min(5, chain + 1); else chain = 1; until = Time.time + 5; var n = Mathf.RoundToInt(points / 10) * 10 * chain; if (n < 10) return; rep += n; PlayerPrefs.SetInt("nlr.rep", rep); Last = $"{what}  +{n}{(chain > 1 ? $"   x{chain}" : "")}"; LastAt = Time.unscaledTime; Sound.Play("stamp", .4f, .9f + chain * .08f); var p = Game.I.player; p.nitro = Mathf.Min(1, p.nitro + n / 2200f);
        }
        public static void Earn(int n) { if (!I || n <= 0) return; I.rep += n; PlayerPrefs.SetInt("nlr.rep", I.rep); PlayerPrefs.Save(); }
        public static bool Spend(int n) { if (!I || I.rep < n) return false; I.rep -= n; PlayerPrefs.SetInt("nlr.rep", I.rep); PlayerPrefs.Save(); return true; }
        public static void Smash(bool lamp) { Police.Offence("Wrecking the place", 150, 5); if (I) I.Bank(lamp ? "LAMP DOWN" : "TIMBER", lamp ? 60 : 120); }
        /// Smaller things broken on the way: bins, trail gates, a patrol car caught by what you knocked down.
        public static void Broke(string what, int worth) { if (I) I.Bank(what, worth); }
        /// A proper crash ends the chain and whatever was being built up.
        public static void Crash(float hard) { if (!I || hard < 8) return; I.crashAt = Time.time; I.close.Clear(); I.drift = 0; I.flat = 0; if (Time.time < I.until && I.chain > 1) { I.Last = "CHAIN LOST"; Sound.Play("lost", .5f); I.LastAt = Time.unscaledTime; } I.until = 0; I.chain = 1; }

        void FixedUpdate()
        {
            var p = Game.I ? Game.I.player : null; if (!p || p.hold) return; var dt = Time.fixedDeltaTime; if (p != seen) { seen = p; air = drift = flat = 0; } Live = ""; var v = p.rb.linearVelocity; var here = p.rb.position; var speed = v.magnitude;
            // Air counts when all the wheels are off, and only if you land on them.
            if (p.airTime > 0) { if (air == 0) left = here; air = p.airTime; topAir = air; if (air > .45f) Live = $"AIR  {air:0.0} S   {Options.Far(Flat(here, left))}"; }
            else if (air > 0) { if (p.grounded >= 2 || p.airTime == 0) { var far = Flat(here, left); if (air > .6f && far > 12 && p.transform.up.y > .6f) Bank(air > 1.8f ? "HUGE AIR" : "BIG AIR", air * 130 + far * 1.6f); air = 0; } }
            if (p.drifting) { drift += Mathf.Abs(p.slip) * speed * dt * 9; driftGap = 0; if (drift > 40) Live = $"DRIFT  {Mathf.RoundToInt(drift / 10) * 10}"; } else if (drift > 0 && (driftGap += dt) > .45f) { if (drift > 90 && Time.time - crashAt > 1) Bank("DRIFT", drift); drift = 0; }
            if (speed > p.spec.Top * .93f) { if ((flat += dt) > 5) { flat = 0; Bank("FLAT OUT", 150); } } else flat = 0;
            Pass(p, v, speed);
        }
        void Pass(Vehicle p, Vector3 v, float speed)
        {
            for (var n = close.Count - 1; n >= 0; n--) if (Time.time - close[n].at > .4f) { if (!close[n].c.loose && Time.time - crashAt > 1) close[n].c.Toot(); Bank(close[n].gap < .45f ? "PAINT SWAP CLOSE" : "NEAR MISS", close[n].gap < .45f ? 120 : 70); close.RemoveAt(n); } if (speed < 17 || !Traffic.I) return;
            foreach (var c in Traffic.I.cars)
            {
                if (!c.gameObject.activeSelf || c.loose) continue; var o = c.rb.position - p.rb.position; if (o.sqrMagnitude > 90) continue; var l = Quaternion.Inverse(p.rb.rotation) * o; if (Mathf.Abs(l.z) > (c.length + p.spec.length) / 2 || Mathf.Abs(l.y) > 2) continue; var gap = Mathf.Abs(l.x) - (c.width + p.spec.width) / 2; if (gap < .02f || gap > 1.15f || (v - c.transform.forward * c.speed).magnitude < 13) continue;
                if (passed.TryGetValue(c, out var t) && Time.time - t < 5) continue; passed[c] = Time.time; close.Add((c, Time.time, gap));
            }
        }
        static float Flat(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return Mathf.Sqrt(x * x + z * z); }
    }
}
