using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
namespace PMW
{
    /// Hands the engine's sound to Unity. Lives on its own object because the audio thread calls it.
    public class MotorOut : MonoBehaviour { public Motor motor; void OnAudioFilterRead(float[] data, int channels) { var m = motor; if (m == null) System.Array.Clear(data, 0, data.Length); else m.Render(data, channels); } }

    /// Everything you hear while driving: your engine (Motor.cs), tyres, road, wind, nitro, scrapes, crashes, your horn, and where you are.
    public class Sound : MonoBehaviour
    {
        public static Sound I; static readonly Dictionary<string, AudioClip> clips = new(); public static float Master => Options.Sound / 10f; public static bool Horning { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; clips.Clear(); Horning = false; }
        public static AudioClip Clip(string n) { if (clips.TryGetValue(n, out var c) && c) return c; c = Resources.Load<AudioClip>("Sounds/" + n); if (!c) Debug.LogWarning("[pmw] no sound " + n); return clips[n] = c; }

        MotorOut engine; AudioSource road, gravel, squelch, wind, squeal, scrub, nitro, scrape, horn, city, country, night, sea, birds; readonly List<AudioSource> shots = new(); int shot; AudioLowPassFilter glass; Vehicle seen; float hitAt = -9, air, fall, blip, coast, coastAt, rubbed; int gear; bool nos, off; string hornNow; int note, pops;
        public static string EngineOf(string id) => id switch { "car_apex_gp" => "flat8", "car_northstar_gp" => "v12", "car_tempest" => "v10", "car_emberline_gp" or "car_brigand" or "car_bastion" or "car_regent" => "v8", "car_kitsune" or "car_halcyon" => "six", "bike_vector" or "bike_solstice" or "bike_phantasm" => "bike4", "bike_goliath" => "vtwin", "bike_wasp" => "single", _ => id.StartsWith("bike") ? "twin" : "four" };

        void Awake()
        {
            I = this; var e = new GameObject("Engine"); e.transform.SetParent(transform, false); var s = e.AddComponent<AudioSource>(); s.clip = AudioClip.Create("silence", AudioSettings.outputSampleRate, 2, AudioSettings.outputSampleRate, false); s.loop = true; s.spatialBlend = 0; s.priority = 0; engine = e.AddComponent<MotorOut>(); s.Play();
            var o = new GameObject("Outside"); o.transform.SetParent(transform, false); AudioSource Loop(string clip, Transform parent = null) { var a = (parent ? parent : o.transform).gameObject.AddComponent<AudioSource>(); a.clip = Clip(clip); a.loop = true; a.spatialBlend = 0; a.volume = 0; a.priority = 20; a.time = 0; a.Play(); return a; }
            road = Loop("road"); var terrain = new GameObject("Terrain"); terrain.transform.SetParent(transform, false); gravel = Loop("gravel", terrain.transform); squelch = Loop("mud"); terrain.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1800; wind = Loop("wind"); squeal = Loop("squeal"); scrub = Loop("scrub"); nitro = Loop("nitro"); scrape = Loop("scrape"); horn = Loop("horn_car"); city = Loop("city"); country = Loop("country"); night = Loop("night"); sea = Loop("sea"); birds = Loop("forest"); glass = o.AddComponent<AudioLowPassFilter>(); glass.cutoffFrequency = 22000;
            for (var i = 0; i < 14; i++) { var a = new GameObject("shot").AddComponent<AudioSource>(); a.transform.SetParent(transform, false); a.playOnAwake = false; a.dopplerLevel = 0; a.minDistance = 7; a.maxDistance = 260; a.priority = 60; shots.Add(a); }
        }
        /// A sound at a place in the world, or, with no place, right here on the paper.
        public static void Play(string clip, float volume = 1, float pitch = 1, Vector3? at = null) { if (!I || Master <= 0) return; var a = I.shots[I.shot = (I.shot + 1) % I.shots.Count]; a.Stop(); a.clip = Clip(clip); if (!a.clip) return; a.spatialBlend = at == null ? 0 : 1; if (at != null) a.transform.position = at.Value; a.volume = Mathf.Clamp01(volume) * Master; a.pitch = pitch; a.Play(); }
        public static void Hit(Vector3 at, float hard, bool soft = false) { if (!I || hard < 1.5f || Time.time - I.hitAt < (hard > 9 ? .06f : .14f)) return; I.hitAt = Time.time; var k = hard > 15 ? 3 : hard > 6 ? 2 : 1; Play(soft ? "land" : "crash" + k, k == 1 ? .25f + hard * .09f : Mathf.Clamp(hard / (k == 2 ? 13 : 20), .55f, 1), Random.Range(.88f, 1.12f), at); /* a big one is three things at once: the blow, glass, and what falls off afterwards */ if (soft) return; if (hard > 9) Play(Random.Range(0, 3) switch { 0 => "glass", 1 => "glass2", _ => "glass3" }, Mathf.Clamp01(hard / 20), Random.Range(.85f, 1.2f), at); if (hard > 7) Play("debris", Mathf.Clamp01(hard / 24), Random.Range(.8f, 1.15f), at); }
        static void To(AudioSource a, float volume, float pitch, float dt, float quick = 9) { a.volume = Mathf.Lerp(a.volume, Mathf.Clamp01(volume) * Master, 1 - Mathf.Exp(-quick * dt)); a.pitch = Mathf.Lerp(a.pitch, pitch, 1 - Mathf.Exp(-quick * dt)); }

        void Update()
        {
            var g = Game.I; if (!g || !g.player) return; var p = g.player; var dt = Mathf.Min(.05f, Time.unscaledDeltaTime); var inside = g.Inside && !Menu.Open; var quiet = Title.Open || Intro.Playing; var stopped = Menu.Open || quiet;
            if (p != seen || note != Garage.Note(p.spec.id)) { seen = p; note = Garage.Note(p.spec.id); engine.motor = new Motor(Motor.Tuned(Motor.Of(EngineOf(p.spec.id)), note), AudioSettings.outputSampleRate); gear = p.gear; air = 0; off = false; }
            var m = engine.motor; var kind = Motor.Of(EngineOf(p.spec.id));
            if (m.Pops != pops) { pops = m.Pops; p.Pop(); }
            var gas = p.reversing ? p.brake : p.nitroOn ? 1 : p.hold ? 0 : p.throttle; if (p.gear < gear && !stopped) blip = .16f; if (p.gear != gear) { if (!stopped) Play("shift", inside ? .6f : .3f, Random.Range(.92f, 1.08f)); gear = p.gear; }
            blip -= dt;
            if (Menu.Shopping) { m.Rpm = kind.idle + Menu.Rev * (kind.red - kind.idle) * .8f; m.Load = Menu.Rev; m.Cut = false; m.Volume = .5f * Master; } else { m.Rpm = Mathf.Max(kind.idle, p.rpm * kind.red); m.Load = blip > 0 ? .7f : gas; m.Cut = p.shifting && gas > .1f && blip <= 0 || p.rpm > .985f && Time.time * 21 % 1 < .5f; m.Volume = stopped ? 0 : .72f * Master; }
            m.Cabin = inside && !p.spec.bike ? .8f : 0; glass.cutoffFrequency = Mathf.Lerp(glass.cutoffFrequency, inside && !p.spec.bike ? 1500 : 22000, dt * 9);
            var on = stopped ? 0f : 1; var v = p.rb.linearVelocity.magnitude; var fast = Mathf.Clamp01(v / 75); var down = p.grounded >= 2 ? 1f : 0; var terrainMix = p.offRoadMix; var firm = down * (1 - terrainMix);
            To(road, on * down * (1 - terrainMix) * fast * .5f, .7f + fast * .7f, dt); To(gravel, on * down * terrainMix * Mathf.Clamp01(v / 22) * .35f, .62f + Mathf.Clamp01(v / 40) * .28f, dt); To(squelch, on * down * p.mudMix * Mathf.Clamp01(v / 16) * .5f, .75f + Mathf.Clamp01(v / 40) * .5f, dt); To(wind, on * fast * fast * (p.spec.bike ? .85f : .5f), .75f + fast * .6f, dt);
            var slide = v > 6 ? Mathf.Clamp01((Mathf.Abs(p.slip) - .1f) / .3f) : 0; if (p.handbrake && v > 7) slide = Mathf.Max(slide, .45f); if (p.braking && v > 17) slide = Mathf.Max(slide, .22f * p.brake); slide = Mathf.Max(slide * Mathf.Clamp01(v / 14), p.donut * .9f); To(squeal, on * firm * slide * .62f, .84f + .2f * fast + .14f * slide, dt, 13); To(scrub, on * firm * Mathf.Max(slide * .55f, Mathf.Clamp01(Mathf.Abs(p.steerAngle) * fast * 3) * .25f), .85f + fast * .3f, dt, 11);
            To(nitro, p.nitroOn ? on * .6f : 0, .9f + fast * .3f, dt, 14); if (p.nitroOn && !nos && !stopped) Play("nitro_on", .6f); nos = p.nitroOn; rubbed = p.rubbing > 0 ? p.rubbing : Mathf.MoveTowards(rubbed, 0, dt * 60); To(scrape, on * Mathf.Clamp01(rubbed / 28) * .8f, .8f + Mathf.Clamp01(rubbed / 45) * .5f, dt, 18); p.rubbing = 0;
            // Landing: louder the harder it comes down.
            if (p.grounded == 0) { air = p.airTime; fall = Mathf.Max(0, -p.rb.linearVelocity.y); } else if (air > 0) { if (air > .28f && !stopped) Play("land", Mathf.Clamp01(.25f + fall * .1f), Random.Range(.9f, 1.08f)); air = 0; }
            var k = Keyboard.current; var pad = Gamepad.current; Horning = !stopped && (k != null && ControlBindings.IsPressed(k, ControlAction.Horn) || pad != null && pad.leftStickButton.isPressed); var want = Garage.Horn(p.spec.id); if (hornNow != want) { hornNow = want; horn.clip = Clip(want); horn.Play(); }
            horn.pitch = 1; horn.volume = Mathf.MoveTowards(horn.volume, Horning ? .55f * Master : 0, dt * 14);
            // Where we are: the town hums, the fields have birds, the coast has waves. Speed covers it all.
            if (Time.unscaledTime > coastAt) { coastAt = Time.unscaledTime + .4f; var at = p.transform.position; var wet = 0; for (var i = 0; i < 12; i++) { var a = i * 30 * Mathf.Deg2Rad; var r = 60 + i % 3 * 70; if (City.Height(at.x + Mathf.Cos(a) * r, at.z + Mathf.Sin(a) * r) < -.4f) wet++; } coast = Mathf.Clamp01(wet / 4f); }
            var here = p.transform.position; var out_ = Mathf.Clamp01((Island.Out(here.x, here.z) - 20) / 250); var calm = (Menu.Open ? .5f : 1) * (Intro.Playing ? 0 : 1) * (1 - fast * .75f); To(city, calm * (1 - out_) * .5f, 1, dt, 2); var woods = Forest.Deep(here.x, here.z); To(country, calm * out_ * .6f * (1 - coast * .5f) * (1 - woods * .8f) * (1 - Sky.Dark) * (1 - Sky.Drops), 1, dt, 2); To(night, calm * (.25f + .75f * out_) * .5f * Sky.Dark * (1 - Sky.Drops), 1, dt, 2); To(birds, calm * woods * .9f * (1 - Sky.Dark * .55f) * (1 - Sky.Drops * .6f), Mathf.Lerp(1, .8f, Sky.Dark), dt, 2); To(sea, calm * coast * .6f, 1, dt, 2);
        }
    }
}
