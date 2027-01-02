using UnityEngine;
namespace PMW
{
    /// The music while you drive. One set of tracks at a time, every track in a set the same length and started on the same sample, so they can be brought in and out as the race changes.
    /// Races: drums and bass from the lights, guitars and dhol once you are in the fight, the tune when you lead or the end is near. Chases: the second track from two stars. Otherwise the city at its own pace.
    public class Music : MonoBehaviour
    {
        sealed class Set { public string name; public AudioSource[] s; public float[] v; public float loud; }
        static Music I; static bool inRace; static int turn; Set now, old; string wanted = ""; float wantedFor, rest, told; AudioLowPassFilter cover; bool rolling; readonly float[] to = new float[3];
        public static string Playing => I && I.now != null ? I.now.name : "";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; inRace = false; }
        public static void Begin() { var g = new GameObject("Music"); g.SetActive(false); I = g.AddComponent<Music>(); g.AddComponent<AudioSource>().playOnAwake = false; /* the filter will not go on without one */ I.cover = g.AddComponent<AudioLowPassFilter>(); I.cover.cutoffFrequency = 22000; g.SetActive(true); }

        Set Load(string name)
        {
            var names = name == "cruise" ? new[] { "cruise" } : name == "chase" ? new[] { "chase_1", "chase_2" } : new[] { name + "_1", name + "_2", name + "_3" }; var q = new Set { name = name, s = new AudioSource[names.Length], v = new float[names.Length] };
            for (var i = 0; i < names.Length; i++) { var a = q.s[i] = gameObject.AddComponent<AudioSource>(); a.clip = Resources.Load<AudioClip>("Music/" + names[i]); a.loop = true; a.playOnAwake = false; a.spatialBlend = 0; a.volume = 0; a.priority = 1; a.ignoreListenerPause = true; if (!a.clip) Debug.LogWarning("[pmw] no music " + names[i]); }
            Together(q, .15); return q;
        }
        static void Together(Set q, double wait) { var at = AudioSettings.dspTime + wait; foreach (var a in q.s) { a.Stop(); a.time = 0; if (a.clip) a.PlayScheduled(at); } }
        static void Drop(Set q) { foreach (var a in q.s) { var c = a.clip; a.Stop(); Destroy(a); if (c) Resources.UnloadAsset(c); } }

        static string Want()
        {
            if (Title.Open || Intro.Playing) return "";
            if (Police.Chasing) return "chase";
            if (Spots.Running) { if (!inRace) { inRace = true; turn = 1 - PlayerPrefs.GetInt("nlr.music.turn", 1); PlayerPrefs.SetInt("nlr.music.turn", turn); } return turn == 0 ? "race_a" : "race_b"; }     // the two take turns, race to race
            inRace = false;
            return "cruise";
        }
        void Update()
        {
            if (!Game.I || !Game.I.player) return; var dt = Mathf.Min(.05f, Time.unscaledDeltaTime); var w = Want(); wantedFor = w == wanted ? wantedFor + dt : 0; wanted = w;
            // A moment's patience, so a chase that ends as it starts does not flip the record twice.
            if (wantedFor > .35f && (now == null ? "" : now.name) != w && old == null && (w != "cruise" || (rest -= dt) < 0)) { old = now; now = w == "" ? null : Load(w); rolling = false; rest = 2.5f; }
            if (w != "cruise") rest = 2.5f;
            if (Application.isEditor && now != null && Time.unscaledTime > told) { told = Time.unscaledTime + 10; var say = ""; foreach (var a in now.s) say += $" {a.isPlaying} {a.volume:0.00} at {a.time:0.00}"; Debug.Log($"[music] {now.name}{say}"); }
            to[0] = 1; to[1] = to[2] = 0; var dull = 22000f;
            if (now != null && now.name.StartsWith("race"))
            {
                var show = Spots.ToGo > 0; if (!show && !rolling) { rolling = true; Together(now, .02); for (var i = 0; i < now.v.Length; i++) now.v[i] = i < 2 ? 1 : 0; }
                if (show) { rolling = false; dull = Mathf.Lerp(3800, 700, Mathf.Clamp01(Spots.ToGo / 6)); } else { var end = Spots.Share > .78f; to[1] = Spots.Place <= Mathf.Max(3, Spots.Field * .6f) || end ? 1 : .45f; to[2] = Spots.Place == 1 || end ? 1 : Spots.Place <= 3 ? .55f : 0; }
            }
            else if (now != null && now.name == "chase") { to[1] = Police.Hiding ? 0 : Police.Level >= 2 ? 1 : .4f; if (Police.Hiding) { to[0] = .55f; dull = 1300; } }
            if (Menu.Open) dull = Mathf.Min(dull, 1600);
            cover.cutoffFrequency = Mathf.Lerp(cover.cutoffFrequency, dull, 1 - Mathf.Exp(-(dull > cover.cutoffFrequency ? 9 : 4) * dt));
            var loud = Options.Music / 10f * (now != null && now.name == "cruise" ? .42f : .62f) * (Story.Busy ? .45f : 1) * (Menu.Open ? .7f : 1);
            if (now != null) { now.loud = Mathf.MoveTowards(now.loud, loud, dt * .9f); for (var i = 0; i < now.s.Length; i++) { now.v[i] = Mathf.MoveTowards(now.v[i], to[i], dt * (to[i] > now.v[i] ? 1.1f : .5f)); now.s[i].volume = now.v[i] * now.loud; } }
            if (old != null) { old.loud -= dt * .8f; for (var i = 0; i < old.s.Length; i++) old.s[i].volume = old.v[i] * Mathf.Max(0, old.loud); if (old.loud <= 0) { Drop(old); old = null; } }
        }
    }
}
