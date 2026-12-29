using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// What a machine can do. The numbers are the ones the browser game was tuned with.
    public class Spec
    {
        public string id, name; public bool bike; public float mass = 1000, wheelbase, track, radius, length, width, roof, speed = 3, accel = 3, handling = 3, armor = 3; public Color paint; public int[] up = new int[5]; // speed accel handling nitro armour
        public float Top => (bike ? 62 : 64) + 4 * (speed - 3) + 2 * up[0]; public float Accel => (bike ? 13.5f : 10.2f) + (bike ? 1.4f : 1.3f) * (accel - 3) + .82f * up[1]; public float Grip => (bike ? 1.3f : 1.34f) + .075f * (handling - 3) + .054f * up[2]; public float Steer => (bike ? .6f : .5f) + .02f * (handling - 3) + .012f * up[2];
        static Spec Car(string id, string name, float wb, float tr, float r, float l, float w, float roof, float s, float a, float h, float ar, uint c) => new() { id = id, name = name, wheelbase = wb, track = tr, radius = r, length = l, width = w, roof = roof, speed = s, accel = a, handling = h, armor = ar, paint = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255) };
        /// Bikes stand on four narrow contact points, so they never topple, and lean only to the eye. They steer like the longer machine the handling was tuned on.
        static Spec Bike(string id, string name, float wb, float r, float s, float a, float h, float ar, uint c) => new() { id = id, name = name, bike = true, mass = 460, wheelbase = wb * 1.07f, track = .3f, radius = r * 1.07f, length = wb * 1.07f + .68f, width = .8f, roof = 1.75f, speed = s, accel = a, handling = h, armor = ar, paint = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255) };
        public float TurnBase => bike ? 2.13f : wheelbase;
        public static readonly Dictionary<string, Spec> All = new() {
            ["car_apex_gp"] = Car("car_apex_gp", "Apex GT", 2.66f, .795f, .345f, 4.52f, 1.93f, 1.17f, 5, 4, 4, 3, 0xff7a24), ["car_vector_gp"] = Car("car_vector_gp", "Vector RS", 2.56f, .795f, .33f, 4.11f, 1.91f, 1.42f, 4, 5, 5, 3, 0x138e7a),
            ["car_emberline_gp"] = Car("car_emberline_gp", "Emberline V8", 2.84f, .8f, .355f, 4.82f, 1.96f, 1.33f, 4, 5, 5, 4, 0xe1a333), ["car_northstar_gp"] = Car("car_northstar_gp", "Northstar S", 2.7f, .815f, .35f, 4.56f, 2, 1.01f, 5, 4, 4, 4, 0x176bdb),
            ["car_kitsune"] = Car("car_kitsune", "Kitsune R", 2.62f, .805f, .338f, 4.5f, 1.92f, 1.31f, 4, 5, 5, 3, 0xe8e6df), ["car_regent"] = Car("car_regent", "Regent S8", 2.92f, .815f, .36f, 4.95f, 1.93f, 1.42f, 5, 4, 3, 5, 0x1c2026),
            ["car_bastion"] = Car("car_bastion", "Bastion XR", 2.96f, .83f, .395f, 4.88f, 2.02f, 1.72f, 3, 4, 3, 6, 0x3d4a3a), ["car_brigand"] = Car("car_brigand", "Brigand 71", 2.76f, .785f, .35f, 4.78f, 1.9f, 1.3f, 4, 5, 2, 5, 0x7a1420),
            ["car_pip"] = Car("car_pip", "Pip GTi", 2.42f, .725f, .302f, 3.74f, 1.74f, 1.4f, 3, 4, 5, 2, 0xd8b016), ["car_tempest"] = Car("car_tempest", "Tempest LM", 2.56f, .815f, .345f, 4.36f, 2, 1.09f, 6, 5, 4, 2, 0xb3122a),
            ["car_halcyon"] = Car("car_halcyon", "Halcyon GT", 2.8f, .81f, .36f, 4.7f, 1.95f, 1.26f, 5, 5, 4, 3, 0x2f5d50), ["car_norden"] = Car("car_norden", "Norden RX", 2.58f, .8f, .335f, 4.4f, 1.88f, 1.44f, 4, 5, 5, 4, 0x1b4fae),
            ["bike_vector"] = Bike("bike_vector", "Vector Trackbike", 1.42f, .31f, 5, 5, 4, 2, 0xc01818), ["bike_solstice"] = Bike("bike_solstice", "Solstice Endurance", 1.45f, .31f, 5, 4, 4, 3, 0xe4e4de), ["bike_wasp"] = Bike("bike_wasp", "Wasp 300", 1.36f, .30f, 3, 4, 6, 2, 0xe6b800), ["bike_phantasm"] = Bike("bike_phantasm", "Phantasm E1", 1.47f, .315f, 6, 5, 4, 2, 0x2a2f86),
            ["bike_nightjar"] = Bike("bike_nightjar", "Nightjar", 1.41f, .31f, 4, 5, 5, 3, 0xd0461a), ["bike_magpie"] = Bike("bike_magpie", "Magpie Cafe", 1.43f, .31f, 4, 4, 4, 3, 0x1f4d3a), ["bike_driftwood"] = Bike("bike_driftwood", "Driftwood Scrambler", 1.46f, .33f, 3, 4, 5, 4, 0xb06a1c), ["bike_goliath"] = Bike("bike_goliath", "Goliath", 1.66f, .325f, 4, 5, 2, 5, 0x111317) };
    }

    /// A chassis on four ray-cast springs with a friction-limited tyre model, a held-angle handbrake drift and nitro.
    /// Player, police and rivals all drive the same car through the public inputs.
    public class Vehicle : MonoBehaviour
    {
        public const float G = 13; public Spec spec; public Rigidbody rb; public float throttle, brake, steerInput; public bool handbrake, boost, hold;
        [System.NonSerialized] public float speed, lateral, slip, nitro = .5f, rpm, driftBlend, health = 1, airTime, steerAngle; public bool nitroOn, drifting, braking, reversing; public int gear = 1, grounded; public Material body; public List<Transform> wheels = new(); public Transform visual;
        public System.Action<Collision, float> Hit; readonly Vector3[] mount = new Vector3[4]; readonly float[] spring = new float[4], spin = new float[4]; readonly RaycastHit[] hits = new RaycastHit[4]; readonly bool[] on = new bool[4]; readonly TrailRenderer[] marks = new TrailRenderer[4]; ParticleSystem smoke, flame, dust; float dirt; public bool offRoad;
        float steer, driftSlip, course, courseRate, nitroTime, stiff, damp, rest = .42f, restAt; Vector3 lastV; static int world; float leanX, leanZ;
        float Top => spec.Top; float Boost => 1.17f + .012f * spec.up[3];

        public static Vehicle Create(Spec spec, Vector3 at, Quaternion turn, Color paint, int livery = 0, Color? second = null, string model = null)
        {
            var go = new GameObject(spec.name); go.transform.SetPositionAndRotation(at, turn); var v = go.AddComponent<Vehicle>(); v.spec = spec; v.Setup(paint, livery, second, model ?? spec.id); return v;
        }
        void Setup(Color paint, int livery, Color? second, string model)
        {
            world = ~(1 << 2 | 1 << 8 | 1 << 9); gameObject.layer = 8; var s = spec; float pm = s.mass / 4, w = 2 * Mathf.PI * (s.bike ? 1.9f : 1.65f); stiff = pm * w * w; damp = 2 * .58f * Mathf.Sqrt(stiff * pm); restAt = rest - pm * G / stiff;
            for (var i = 0; i < 4; i++) { mount[i] = new Vector3((i % 2 == 0 ? 1 : -1) * s.track, s.radius + restAt, (i < 2 ? 1 : -1) * s.wheelbase / 2); spring[i] = restAt; }
            rb = gameObject.AddComponent<Rigidbody>(); rb.mass = s.mass; rb.useGravity = false; rb.linearDamping = .02f; rb.angularDamping = .9f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.maxAngularVelocity = 12; rb.sleepThreshold = 0;
            var grip = new PhysicsMaterial { dynamicFriction = .18f, staticFriction = .18f, bounciness = .12f, frictionCombine = PhysicsMaterialCombine.Minimum }; void Box(Vector3 size, Vector3 c) { var b = gameObject.AddComponent<BoxCollider>(); b.size = size; b.center = c; b.material = grip; }
            if (s.bike) { Box(new(.62f, .55f, s.length), new(0, .6f, 0)); Box(new(.55f, .85f, .9f), new(0, 1.25f, -.15f)); } else { Box(new(s.width - .1f, .5f, s.length - .1f), new(0, .52f, 0)); Box(new(s.width * .76f, s.roof - .7f, s.length * .45f), new(0, (s.roof + .74f) / 2, -.15f)); } float il = s.bike ? 3.3f : s.length, iw = s.bike ? 1.16f : s.width; rb.automaticCenterOfMass = false; rb.centerOfMass = new(0, .42f, 0); rb.automaticInertiaTensor = false; rb.inertiaTensor = new(s.mass * (il * il / 12 + .08f) * 1.1f, s.mass * (il * il + iw * iw) / 12 * .78f, s.mass * (iw * iw + 1) / 12 * 1.2f); rb.inertiaTensorRotation = Quaternion.identity;
            body = Art.Body(model, paint, second, livery); visual = Art.Build(model, transform, wheels, body, 8).transform; wheels.Sort((a, b) => Order(a).CompareTo(Order(b))); foreach (var t in wheels) { hub.Add(t.localPosition.y); trackAt.Add(Mathf.Abs(t.localPosition.x)); } rider = visual.Find("Rider"); Effects(); lastV = Vector3.zero;
        }
        readonly List<float> trackAt = new(); float drop, camber, wide;
        /// Ride height, camber and how far out the wheels stand. Looks only: the springs do not know.
        public void Stance(float down, float lean, float out_) { drop = down; camber = lean; wide = out_; if (spec.bike) return; for (var i = 0; i < wheels.Count && i < 4; i++) { wheels[i].localPosition = new Vector3((i % 2 == 0 ? 1 : -1) * (trackAt[i] + wide), wheels[i].localPosition.y, wheels[i].localPosition.z); wheels[i].localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? 1 : -1) * camber); } for (var i = 0; i < visual.childCount; i++) { var t = visual.GetChild(i); if (!wheels.Contains(t)) t.localPosition = new Vector3(0, drop, 0); } }
        public void Colours(Color tyre, Color fire) { var m = smoke.main; tyre.a = 1; m.startColor = tyre; var f = flame.main; f.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(fire, Color.white, .1f)); }
        /// A flash from the pipe when it bangs on the overrun.
        public void Pop() { if (flame && !nitroOn) flame.Emit(5); }
        static int Order(Transform t) => (t.localPosition.z > 0 ? 0 : 2) + (t.localPosition.x > 0 ? 0 : 1);
        void Effects()
        {
            var rubber = Fx.Mat("skid", new Color(.02f, .02f, .02f, .75f), false); for (var i = 2; i < 4; i++) { var t = new GameObject("skid").AddComponent<TrailRenderer>(); t.transform.SetParent(transform, false); t.transform.localRotation = Quaternion.Euler(90, 0, 0); t.alignment = LineAlignment.TransformZ; t.time = 9; t.widthMultiplier = .24f; t.minVertexDistance = .35f; t.material = rubber; t.emitting = false; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; marks[i] = t; }
            smoke = Fx.Smoke(transform, new Vector3(0, .2f, -spec.wheelbase / 2)); dust = Fx.Dust(transform, new Vector3(0, .15f, -spec.wheelbase / 2)); flame = Fx.Flame(transform, new Vector3(0, .38f, -spec.length / 2 - .05f));
        }
        public void Place(Vector3 p, Quaternion q, float v = 0) { transform.SetPositionAndRotation(p, q); rb.position = p; rb.rotation = q; rb.linearVelocity = q * Vector3.forward * v; rb.angularVelocity = Vector3.zero; steer = driftBlend = driftSlip = 0; lastV = rb.linearVelocity; foreach (var m in marks) m?.Clear(); }

        public float GripAt(float v) { var t = Mathf.Clamp01(v / 38); var x = Mathf.Min(1.3f, v / Top); return spec.Grip * G * (1 + .32f * t * t * (3 - 2 * t)) * (1 + .45f * x * x); }
        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime; Vector3 up = transform.up, f = transform.forward, right = transform.right, v = rb.linearVelocity; float m = spec.mass; rb.AddForce(Vector3.down * G, ForceMode.Acceleration); lastV = v;
            speed = Vector3.Dot(v, f); lateral = Vector3.Dot(v, right); var abs = v.magnitude; var flat = new Vector2(v.x, v.z).magnitude; slip = flat > 6 && speed > 0 ? Mathf.Atan2(lateral, Mathf.Max(.1f, speed)) : 0;
            // What the driver wants.
            float drive = 0, stop = 0; reversing = false; if (brake > .05f && throttle > .05f) stop = brake; else if (brake > .05f) { if (speed > 1.2f) stop = brake; else { drive = -brake; reversing = true; } } else if (throttle > .05f) { if (speed < -1.2f) stop = throttle; else drive = throttle; } if (hold) { drive = 0; stop = 1; } else if (drive == 0 && stop == 0 && !boost && Mathf.Abs(speed) < 1.2f) stop = .4f; // parked cars stay parked
            braking = stop > .05f && (hold || brake > .05f || throttle > .05f);
            var want = boost && nitro > .002f && stop < .05f && !reversing && speed > -1 && !hold; if (want && !nitroOn) nitroTime = 0; nitroOn = want; if (want) { nitro = Mathf.Max(0, nitro - (.25f - .016f * spec.up[3]) * dt); nitroTime += dt; drive = 1; } else nitro = Mathf.Min(1, nitro + dt * (drifting ? .05f : speed > 25 ? .022f : .008f));
            var intent = handbrake && flat > 11 && speed > 0 && grounded >= 2; driftBlend += ((intent ? 1 : 0) - driftBlend) * Mathf.Min(1, (spec.bike ? (intent ? 5 : 3) : intent ? 7 : 4.5f) * dt); if (driftBlend < .004f) driftBlend = 0; var dr = driftBlend;
            var c = Mathf.Atan2(v.x, v.z); if (flat > 4) { var d = Mathf.Repeat(c - course + Mathf.PI, 2 * Mathf.PI) - Mathf.PI; courseRate += (Mathf.Clamp(d / dt, -4, 4) - courseRate) * Mathf.Min(1, dt * 30); } else courseRate *= .9f; course = c;
            var goal = Mathf.Clamp(steerInput, -1, 1); steer = Mathf.MoveTowards(steer, goal, (Mathf.Abs(goal) > Mathf.Abs(steer) ? 7.5f : 11) / (1 + abs / 70) * dt); steerAngle = steer * spec.Steer * Mathf.Max(.14f, 1 / (1 + Mathf.Pow(abs / 34, 1.5f))) * (1 + .18f * dr);
            var force = m * spec.Accel; var engine = 0f; if (drive > 0) { var x = Mathf.Max(0, speed) / (Top * 1.108f * (nitroOn ? Boost : 1)); engine = force * drive * (x < 1 ? 1 - Mathf.Pow(x, 2.2f) : 0) * (nitroOn ? (1.55f + .06f * spec.up[3]) * (1 + .35f * Mathf.Exp(-nitroTime / .45f)) : 1); } else if (drive < 0) { var x = Mathf.Max(0, -speed) / 15; engine = force * .5f * drive * (x < 1 ? 1 - x * x : 0); }
            // Springs.
            grounded = 0; float load = 0; var loads = new float[4]; var n = Vector3.zero; float lo = 1e9f, hi = -1e9f;
            for (var i = 0; i < 4; i++)
            {
                var p = transform.TransformPoint(mount[i]); on[i] = Physics.Raycast(p + up * .25f, -up, out hits[i], rest + .1f + spec.radius + .25f, world, QueryTriggerInteraction.Ignore) && hits[i].normal.y > .25f; if (!on[i]) { spring[i] = Mathf.Lerp(spring[i], rest + .1f, dt * 9); continue; }
                var len = Mathf.Max(.02f, hits[i].distance - .25f - spec.radius); var pv = rb.GetPointVelocity(hits[i].point); var facing = Vector3.Dot(hits[i].normal, up); var rate = facing > .85f ? -Vector3.Dot(pv, hits[i].normal) / facing : -Vector3.Dot(pv, up); var k = damp * (rate > 1.8f ? 1 + Mathf.Min(4, (rate - 1.8f) / 1.8f) : 1);
                var F = Mathf.Clamp(stiff * (rest - len) + k * rate + (len < .1f ? stiff * 20 * (.1f - len) : 0), 0, m / 4 * G * 15); spring[i] = len; loads[i] = F; load += F; rb.AddForceAtPosition(up * F, hits[i].point); grounded++; n += hits[i].normal; lo = Mathf.Min(lo, hits[i].point.y); hi = Mathf.Max(hi, hits[i].point.y);
            }
            // Tyres.
            var com = rb.worldCenterOfMass; var gt = Mathf.Clamp01(abs / 38); var stick = 1 + .32f * gt * gt * (3 - 2 * gt); var scrub = 0f; var travel = abs > .5f ? v / abs : Vector3.zero; var stopF = stop * m * 19; var wm = m / 4; var ahead = Quaternion.AngleAxis(steerAngle * Mathf.Rad2Deg, up) * f;
            for (var i = 0; i < 4; i++)
            {
                if (!on[i]) continue; var no = hits[i].normal; var h = Vector3.ProjectOnPlane(i < 2 ? ahead : f, no).normalized; var side = Vector3.Cross(no, h); var pv = rb.GetPointVelocity(hits[i].point); float vl = Vector3.Dot(pv, h), vs = Vector3.Dot(pv, side); var rear = i > 1; spin[i] += vl / spec.radius * Mathf.Rad2Deg * dt;
                var a = Mathf.Atan2(vs, Mathf.Abs(vl) + 2); var fade = Mathf.Clamp01((Mathf.Abs(a) - .28f) / .5f) * (1 - .8f * dr); var limit = spec.Grip * stick * (rear ? 1 - dr * .45f : 1 + dr * .3f) * (1 - .2f * fade) * loads[i]; var share = loads[i] / Mathf.Max(1, load);
                var lf = engine * share; if (stopF > 0) lf -= Mathf.Sign(vl) * Mathf.Min(stopF * share, Mathf.Abs(vl) * wm / dt); if (handbrake && rear) lf -= Mathf.Sign(vl) * Mathf.Min(m * 19 * (.35f - .26f * dr) * share, Mathf.Abs(vl) * wm / dt * .5f); lf -= .012f * loads[i] * Mathf.Clamp(vl, -1, 1);
                lf = Mathf.Sign(lf) * Mathf.Min(Mathf.Abs(lf), limit * (lf * vl < 0 ? 1.05f : .85f)); var ls = Mathf.Clamp(-vs * wm / .045f * .9f, -1e6f, 1e6f); var cap = Mathf.Sqrt(Mathf.Max(0, limit * limit - lf * lf)); ls = Mathf.Clamp(ls, -cap, cap);
                rb.AddForceAtPosition(h * lf + side * ls, hits[i].point + up * Vector3.Dot(com - hits[i].point, up)); scrub += ls * Vector3.Dot(side, travel);
            }
            if (scrub < 0 && abs > 4) rb.AddForce(travel * -scrub * (dr > 0 ? .9f * dr : handbrake ? 0 : .72f * Mathf.Clamp01((.5f - Mathf.Abs(slip)) / .4f)));
            rb.AddForce(-v * abs * (.1f * force / (Top * Top))); if (grounded > 0) rb.AddForce(-up * (.45f * m * G / (Top * Top)) * abs * abs);
            // Balance and steering help.
            var w = rb.angularVelocity; var yaw = Vector3.Dot(w, up);
            if (grounded >= 2)
            {
                var flatness = 1 - Mathf.Clamp01((hi - lo - .35f) / .8f); var share = grounded / 4f; var roll = w - up * yaw; rb.AddTorque((Vector3.Cross(up, n.normalized) * (70 * flatness * share) - roll * (11 * (.4f + .6f * flatness) * share)) * m * .9f);
                var most = GripAt(Mathf.Abs(speed)) * .92f / Mathf.Max(8, Mathf.Abs(speed)); var target = Mathf.Clamp(speed * Mathf.Tan(steerAngle) / spec.TurnBase, -most, most); var beta = flat > 6 ? Mathf.Atan2(lateral, Mathf.Max(2, speed)) : 0; var hold_ = intent ? -Mathf.Clamp(steer * 1.3f, -1, 1) * (spec.bike ? .42f : .5f) * Mathf.Clamp((flat - 8) / 14, .35f, 1) : 0; driftSlip = Mathf.MoveTowards(driftSlip, hold_, 2.4f * dt);
                float servo, turn; if (dr > 0) { servo = dr; turn = courseRate + Mathf.Clamp(3.4f * (beta - driftSlip), -1.5f, 1.5f); } else { driftSlip = 0; servo = Mathf.Clamp01((Mathf.Abs(beta) - .14f) / .2f); turn = courseRate + 3.2f * beta; }
                rb.AddTorque(up * Mathf.Clamp((target - yaw) * 3.8f, -14, 14) * (1 - servo) * share * rb.inertiaTensor.y); if (servo > .001f) rb.angularVelocity += up * ((Mathf.Clamp(turn, -2.8f, 2.8f) - yaw) * (1 - Mathf.Exp(-90 * dt)) * servo * share);
                if (intent && dr > .05f) rb.AddForce(new Vector3(v.z, 0, -v.x) / flat * (m * (spec.bike ? .5f : 1) * G * Mathf.Abs(steer) * dr * Mathf.Clamp01((flat - 10) / 12) * Mathf.Sign(steer) * share));
            }
            else if (grounded == 0 && abs > 3) rb.AddTorque((Vector3.Cross(up, Vector3.up) * 5 + right * (Vector3.Dot(Vector3.Cross(f, v / abs), right) * 2.2f) - w * 2.2f) * m * .9f);
            if (up.y < .82f) rb.AddTorque(Vector3.Cross(up, Vector3.up) * ((.82f - up.y) * 16 * m));
            airTime = grounded == 0 ? airTime + dt : 0; drifting = Mathf.Abs(slip) > .2f && flat > 13 && grounded >= 2; Gears(dt);
        }
        // Six gears that behave: they pull to the limiter flat out, change early when you are easy on it, and drop back when you brake.
        static readonly float[] Ratio = { .2f, .33f, .48f, .65f, .83f, 1.05f }; float changing, held; public bool shifting => changing > 0; [System.NonSerialized] public float rubbing;
        void Gears(float dt)
        {
            var pace = Mathf.Abs(speed) / (Top * 1.03f * (nitroOn ? Boost : 1)); float At(int g) => pace / Ratio[g - 1]; var gas = nitroOn ? 1 : reversing ? brake : throttle; changing -= dt; held -= dt; if (reversing || speed < -1) gear = 1;
            else if (changing <= 0 && held <= 0 && grounded > 0) { if (gear < 6 && At(gear) > (gas > .1f ? .64f + .33f * gas : 1.02f)) { gear++; changing = spec.bike ? .08f : .13f; held = .35f; } else if (gear > 1 && At(gear - 1) < .42f + .36f * gas) { gear--; changing = .17f; held = .22f; } }
            var goal = At(gear); if (gear == 1 && gas > .05f) goal = Mathf.Max(goal, .3f + .28f * gas); if (hold || grounded == 0) goal = Mathf.Max(hold ? 0 : goal, .12f + .86f * gas); goal = Mathf.Clamp(goal, .1f, 1); rpm += (goal - rpm) * Mathf.Min(1, dt * (goal > rpm ? 16 : changing > 0 ? 19 : 8));
        }
        void Update()
        {
            var dt = Time.deltaTime; if (spec.bike) Lean(dt); else { for (var i = 0; i < wheels.Count && i < 4; i++) { wheels[i].localPosition = new Vector3((i % 2 == 0 ? 1 : -1) * (trackAt[i] + wide), mount[i].y - spring[i], wheels[i].localPosition.z); wheels[i].localRotation = Quaternion.Euler(0, i < 2 ? steerAngle * Mathf.Rad2Deg : 0, (i % 2 == 0 ? 1 : -1) * camber) * Quaternion.Euler(spin[i] % 360, 0, 0); }
            var a = transform.InverseTransformDirection(rb.linearVelocity - before) / Mathf.Max(dt, .002f); before = rb.linearVelocity; leanX = Mathf.Lerp(leanX, Mathf.Clamp(a.z * -.18f, -3, 3), dt * 5); leanZ = Mathf.Lerp(leanZ, Mathf.Clamp(a.x * .2f, -4, 4), dt * 5); if (visual.childCount > 0) for (var i = 0; i < visual.childCount; i++) { var t = visual.GetChild(i); if (!wheels.Contains(t)) { t.localRotation = Quaternion.Euler(leanX, 0, leanZ); t.localPosition = new Vector3(0, drop, 0); } } }
            var skid = grounded >= 2 && (Mathf.Abs(slip) > .17f && Mathf.Abs(speed) > 8 || handbrake && speed > 6); for (var i = 2; i < 4; i++) { marks[i].emitting = skid && on[i] && (!spec.bike || i == 2); if (on[i]) marks[i].transform.position = hits[i].point + hits[i].normal * .02f - (spec.bike ? transform.right * (mount[i].x) : Vector3.zero); } var e = smoke.emission; e.rateOverTime = skid && !offRoad ? 46 : 0; var q = flame.emission; q.rateOverTime = nitroOn ? 90 : 0; body.SetFloat("_Tail", braking ? 9 : 1.4f);
            var soil = 0; for (var i = 0; i < 4; i++) if (on[i] && hits[i].collider && hits[i].collider.gameObject.layer == Island.Soil) soil++; offRoad = soil >= 2; var fast = Mathf.Abs(speed); var u = dust.emission; u.rateOverTime = offRoad && fast > 5 ? Mathf.Min(70, fast * 1.6f + (skid ? 25 : 0)) : 0; if (offRoad && fast > 5) { dirt = Mathf.Min(1, dirt + fast * dt * .0011f); body.SetFloat("_Dirt", dirt); }
        }
        readonly List<float> hub = new(); Transform rider; float bank;
        /// A bike leans until the corner and gravity balance; the rider hangs off a little further.
        void Lean(float dt)
        {
            for (var w = 0; w < wheels.Count && w < 2; w++) { var i = w * 2; wheels[w].localPosition = new Vector3(0, hub[w] + restAt - (spring[i] + spring[i + 1]) / 2, wheels[w].localPosition.z); wheels[w].localRotation = Quaternion.Euler(0, w == 0 ? steerAngle * Mathf.Rad2Deg : 0, 0) * Quaternion.Euler(spin[i] % 360, 0, 0); }
            var flat = new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude; var pull = grounded > 0 ? courseRate * flat : 0; var want = -Mathf.Clamp(Mathf.Atan(pull / G) * Mathf.Rad2Deg * 1.08f + steer * 5 * Mathf.Clamp01(flat / 10), -54, 54); bank = Mathf.Lerp(bank, want, 1 - Mathf.Exp(-7.5f * dt));
            var a = Vector3.Dot(rb.linearVelocity - before, transform.forward) / Mathf.Max(dt, .002f); before = rb.linearVelocity; leanX = Mathf.Lerp(leanX, Mathf.Clamp(a * -.22f, -4.5f, 3.5f), dt * 5); visual.localRotation = Quaternion.Euler(leanX, 0, bank); if (rider) rider.localRotation = Quaternion.Euler(0, 0, bank * .11f);
        }
        Vector3 before; void OnCollisionEnter(Collision c) { var hit = c.relativeVelocity.magnitude * Mathf.Abs(Vector3.Dot(c.relativeVelocity.normalized, c.GetContact(0).normal)); if (hit > 3) { health = Mathf.Max(0, health - (hit - 3) * .006f); Fx.Sparks(c.GetContact(0).point, c.GetContact(0).normal, (int)Mathf.Min(40, hit * 2)); } Hit?.Invoke(c, hit); }
        void OnCollisionStay(Collision c) { rubbing = Mathf.Max(rubbing, c.relativeVelocity.magnitude); if (c.relativeVelocity.magnitude > 9 && Random.value < .4f) Fx.Sparks(c.GetContact(0).point, c.GetContact(0).normal, 2); }
    }

    public static class Fx
    {
        static ParticleSystem sparks; static readonly Dictionary<string, Material> mats = new(); static Texture2D puff; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { mats.Clear(); sparks = null; leaves = null; puff = null; }
        static Texture2D Puff() { if (puff) return puff; puff = new Texture2D(64, 64, TextureFormat.RGBA32, true); for (var y = 0; y < 64; y++) for (var x = 0; x < 64; x++) { var r = new Vector2(x - 31.5f, y - 31.5f).magnitude / 32; var n = .7f + .3f * Mathf.PerlinNoise(x * .13f, y * .13f); puff.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(Mathf.Pow(Mathf.Clamp01(1 - r), 1.4f) * n))); } puff.Apply(); return puff; }
        public static Material Mat(string key, Color c, bool add, bool soft = false) { if (mats.TryGetValue(key, out var m)) return m; m = new Material(Resources.Load<Shader>("Shaders/PMWFx")); m.SetColor("_Color", c); if (soft) m.SetTexture("_MainTex", Puff()); m.SetFloat("_Dst", add ? 1 : 10); return mats[key] = m; }
        static ParticleSystem Make(string n, Transform t, Vector3 at, Material m) { var g = new GameObject(n); g.transform.SetParent(t, false); g.transform.localPosition = at; var p = g.AddComponent<ParticleSystem>(); p.Stop(); var r = g.GetComponent<ParticleSystemRenderer>(); r.material = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return p; }
        public static ParticleSystem Smoke(Transform t, Vector3 at)
        {
            var p = Make("smoke", t, at, Mat("smoke", new Color(.86f, .82f, .78f, .3f), false, true)); var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = new(.8f, 1.7f); m.startSpeed = new(.4f, 1.6f); m.startSize = new(.8f, 1.5f); m.startRotation = new(0, 6.28f); m.maxParticles = 300; m.gravityModifier = -.03f; var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new(1.7f, .1f, .3f);
            var z = p.sizeOverLifetime; z.enabled = true; z.size = new(1, AnimationCurve.EaseInOut(0, .5f, 1, 3)); var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(0, 1) }); c.color = g; var e = p.emission; e.rateOverTime = 0; p.Play(); return p;
        }
        public static ParticleSystem Dust(Transform t, Vector3 at)
        {
            var p = Smoke(t, at); var r = p.GetComponent<ParticleSystemRenderer>(); r.material = Mat("dust", new Color(.62f, .52f, .38f, .34f), false, true); var m = p.main; m.startLifetime = new(1, 2.4f); m.startSize = new(1, 2.2f); m.startSpeed = new(.6f, 2.4f); m.gravityModifier = -.015f; return p;
        }
        static ParticleSystem leaves;
        public static void Leaves(Vector3 at, int count)
        {
            if (!leaves) { leaves = Make("leaves", null, Vector3.zero, Mat("leaf", new Color(.3f, .4f, .12f, 1), false, true)); var m = leaves.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = .22f; m.maxParticles = 500; m.startLifetime = new(1.2f, 3.4f); m.startSize = new(.07f, .2f); m.startRotation = new(0, 6.28f); var e = leaves.emission; e.enabled = false; var o = leaves.rotationOverLifetime; o.enabled = true; o.z = new(-4, 4); var d = leaves.limitVelocityOverLifetime; d.enabled = true; d.dampen = .08f; d.limit = 2; leaves.Play(); }
            for (var i = 0; i < count; i++) leaves.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * 1.8f, velocity = Random.insideUnitSphere * 5 + Vector3.up * 2, startColor = Color.Lerp(new Color(.7f, 1, .5f), new Color(1.6f, 1.2f, .5f), Random.value) }, 1);
        }
        /// Specks drifting in the air round the camera; they only show where the light is.
        public static void Motes(Transform cam)
        {
            var p = Make("motes", cam, new Vector3(0, 1, 9), Mat("mote", new Color(1, .95f, .8f, .22f), true, true)); var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = new(3, 7); m.startSpeed = new(.05f, .4f); m.startSize = new(.015f, .05f); m.maxParticles = 220; var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new(26, 9, 24); var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .3f), new GradientAlphaKey(0, 1) }); c.color = g; var e = p.emission; e.rateOverTime = 42; p.Play();
        }
        public static ParticleSystem Flame(Transform t, Vector3 at)
        {
            var p = Make("nitro", t, at, Mat("nitro", new Color(1.2f, 2.6f, 7, 1), true, true)); p.transform.localRotation = Quaternion.Euler(0, 180, 0); var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.Local; m.startLifetime = new(.05f, .13f); m.startSpeed = 11; m.startSize = new(.16f, .3f); m.maxParticles = 120; var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new(1.05f, .04f, .02f); var z = p.sizeOverLifetime; z.enabled = true; z.size = new(1, AnimationCurve.Linear(0, 1, 1, .1f)); var e = p.emission; e.rateOverTime = 0; p.Play(); return p;
        }
        public static void Sparks(Vector3 at, Vector3 n, int count)
        {
            if (!sparks) { sparks = Make("sparks", null, Vector3.zero, Mat("spark", new Color(9, 4, 1.2f, 1), true, true)); var m = sparks.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = 1.4f; m.maxParticles = 600; m.startLifetime = new(.2f, .6f); m.startSize = new(.03f, .07f); var e = sparks.emission; e.enabled = false; var r = sparks.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .05f; r.lengthScale = 1.5f; sparks.Play(); }
            for (var i = 0; i < count; i++) sparks.Emit(new ParticleSystem.EmitParams { position = at, velocity = (n + Random.insideUnitSphere) * Random.Range(3f, 11) }, 1);
        }
    }
}
