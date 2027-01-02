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
        /// What this machine, as built, does on the road: the same sums the wheels use, added up. Top speed in metres a second, seconds to 100, sideways g, and how much of a blow it shrugs off.
        public (float top, float sprint, float turn, float tough) Measure()
        {
            float v = 0, t = 0, to = 0; const float dt = .02f; while (t < 90) { var x = v / (Top * 1.108f); var k = Mathf.Clamp01(v / 38); var tyre = Grip * (1 + .32f * k * k * (3 - 2 * k)) * .85f * Vehicle.G; var a = Mathf.Min(tyre, Accel * (x < 1 ? 1 - Mathf.Pow(x, 2.2f) : 0) - .012f * Vehicle.G) - .1f * Accel * v * v / (Top * Top) - .02f * v; if (a < .06f) break; v += a * dt; t += dt; if (to == 0 && v >= 27.78f) to = t; }
            var q = Mathf.Clamp01(30 / 38f); return (v, to, Grip * (1 + .32f * q * q * (3 - 2 * q)) * .92f * Vehicle.G / 9.81f, Mathf.Clamp01((armor + up[4]) * .045f));
        }
        public Spec Copy() { var c = (Spec)MemberwiseClone(); c.up = (int[])up.Clone(); return c; } public float TurnBase => bike ? 2.13f : wheelbase;
        public static readonly Dictionary<string, Spec> All = new() {
            ["car_apex_gp"] = Car("car_apex_gp", "Apex GT", 2.235f, 0.866f, 0.395f, 4.1f, 2.06f, 1.47f, 5, 4, 4, 3, 0xff7a24), ["car_vector_gp"] = Car("car_vector_gp", "Vector RS", 2.352f, 0.885f, 0.351f, 4.3f, 2.07f, 1.47f, 4, 5, 5, 3, 0x138e7a),
            ["car_emberline_gp"] = Car("car_emberline_gp", "Emberline V8", 2.684f, 0.862f, 0.392f, 4.82f, 2.08f, 1.46f, 4, 5, 5, 4, 0xe1a333), ["car_northstar_gp"] = Car("car_northstar_gp", "Northstar S", 2.519f, 0.857f, 0.354f, 4.56f, 2.12f, 1.18f, 5, 4, 4, 4, 0x176bdb),
            ["car_kitsune"] = Car("car_kitsune", "Kitsune R", 2.481f, 0.842f, 0.347f, 4.5f, 2.0f, 1.37f, 4, 5, 5, 3, 0xe8e6df), ["car_regent"] = Car("car_regent", "Regent S8", 2.914f, 0.827f, 0.392f, 5.02f, 2.0f, 1.54f, 5, 4, 3, 5, 0x1c2026),
            ["car_bastion"] = Car("car_bastion", "Bastion XR", 2.904f, 0.911f, 0.429f, 4.9f, 2.18f, 1.76f, 3, 4, 3, 6, 0x3d4a3a), ["car_brigand"] = Car("car_brigand", "Brigand 71", 2.835f, 0.889f, 0.374f, 4.95f, 2.13f, 1.44f, 4, 5, 2, 5, 0x7a1420),
            ["car_pip"] = Car("car_pip", "Pip GTi", 2.051f, 0.815f, 0.393f, 3.74f, 1.91f, 1.85f, 3, 4, 5, 2, 0xd8b016), ["car_tempest"] = Car("car_tempest", "Tempest LM", 2.632f, 0.795f, 0.328f, 4.6f, 1.98f, 1.17f, 6, 5, 4, 2, 0xb3122a),
            ["car_halcyon"] = Car("car_halcyon", "Halcyon GT", 2.683f, 0.879f, 0.374f, 4.72f, 2.1f, 1.32f, 5, 5, 4, 3, 0x2f5d50), ["car_norden"] = Car("car_norden", "Norden RX", 2.784f, 0.797f, 0.357f, 4.72f, 1.91f, 1.53f, 4, 5, 5, 4, 0x1b4fae),
            ["car_rebel_gtr"] = Car("car_rebel_gtr", "Rebel GTR", 2.573f, 0.867f, 0.366f, 4.66f, 2.08f, 1.4f, 6, 6, 5, 4, 0x2a5cff),
            ["car_meridian"] = Car("car_meridian", "Meridian 750", 2.581f, 0.798f, 0.319f, 4.56f, 1.99f, 1.12f, 7, 7, 6, 3, 0xff6a00),
            ["bike_vector"] = Bike("bike_vector", "Vector Trackbike", 1.42f, .31f, 5, 5, 4, 2, 0xc01818), ["bike_solstice"] = Bike("bike_solstice", "Solstice Endurance", 1.45f, .31f, 5, 4, 4, 3, 0xe4e4de), ["bike_wasp"] = Bike("bike_wasp", "Wasp 300", 1.36f, .30f, 3, 4, 6, 2, 0xe6b800), ["bike_phantasm"] = Bike("bike_phantasm", "Phantasm E1", 1.47f, .315f, 6, 5, 4, 2, 0x2a2f86),
            ["bike_nightjar"] = Bike("bike_nightjar", "Nightjar", 1.41f, .31f, 4, 5, 5, 3, 0x4a14b0), ["bike_magpie"] = Bike("bike_magpie", "Magpie Cafe", 1.43f, .31f, 4, 4, 4, 3, 0x1f4d3a), ["bike_driftwood"] = Bike("bike_driftwood", "Driftwood Scrambler", 1.46f, .33f, 3, 4, 5, 4, 0xb06a1c), ["bike_goliath"] = Bike("bike_goliath", "Goliath", 1.66f, .325f, 4, 5, 2, 5, 0x111317) };
    }

    /// A chassis on four ray-cast springs with a friction-limited tyre model, a held-angle handbrake drift and nitro.
    /// Player, police and rivals all drive the same car through the public inputs.
    public class Vehicle : MonoBehaviour
    {
        public const float G = 13; public Spec spec; public Rigidbody rb; public float throttle, brake, steerInput; public bool handbrake, boost, hold;
        [System.NonSerialized] public float speed, lateral, slip, nitro = .5f, rpm, driftBlend, health = 1, airTime, steerAngle; public bool nitroOn, drifting, braking, reversing; public int gear = 1, grounded; /* spinning on the spot: gas, brake and a direction together */ [System.NonSerialized] public float donut; float donutWay = 1; readonly Vector3[] rolled = new Vector3[4]; bool billow; /* what each tyre stands on: 1 is plain road */ readonly float[] under_ = { 1, 1, 1, 1 }; int feel; [System.NonSerialized] public float pooled; public float Turning => courseRate; public float Feel(int i) => under_[i]; public Material body; public List<Transform> wheels = new(); public Transform visual;
        public bool npc; /* how deep in somebody's wake, 0 to 1 */ [System.NonSerialized] public float draft; public System.Action<Collision, float> Hit; readonly Vector3[] mount = new Vector3[4]; readonly float[] spring = new float[4], spin = new float[4], loads = new float[4]; readonly RaycastHit[] hits = new RaycastHit[4]; readonly bool[] on = new bool[4]; readonly TrailRenderer[] marks = new TrailRenderer[4]; ParticleSystem smoke, dust, engineSmoke; Nitro flame; public Color smokeColour = new(.86f,.82f,.78f); readonly System.Collections.Generic.HashSet<string> shed = new(); readonly System.Collections.Generic.Dictionary<string,(Vector3 pos,Vector3 scale)> straight = new(); float bent; float dirt; readonly List<Skin> crumple = new(); bool sectional; class Skin { public MeshFilter mf; public Mesh mesh; public Vector3[] orig, normal, v, n; }; public bool offRoad; public float offRoadMix, mudMix; public float Hold => Sky.Grip * (1 - (.20f + .10f * Sky.Soak) * mudMix); ParticleSystem spray;
        float steer, driftSlip, course, courseRate, nitroTime, stiff, damp, rest = .42f, restAt; Vector3 lastV; static int world; float leanX, leanZ;
        public float Top => spec.Top; float Boost => 1.17f + .012f * spec.up[3];

        public static Vehicle Create(Spec spec, Vector3 at, Quaternion turn, Color paint, int livery = 0, Color? second = null, string model = null, bool npc = false)
        {
            var go = new GameObject(spec.name); go.transform.SetPositionAndRotation(at, turn); var v = go.AddComponent<Vehicle>(); v.spec = spec; v.npc = npc; v.Setup(paint, livery, second, model ?? spec.id); return v;
        }
        void Setup(Color paint, int livery, Color? second, string model)
        {
            world = ~(1 << 2 | 1 << 8 | 1 << 9 | 1 << Loose.Layer); gameObject.layer = npc ? 9 : 8; var s = spec; float pm = s.mass / 4, w = 2 * Mathf.PI * (s.bike ? 1.9f : 1.65f); stiff = pm * w * w; damp = 2 * .58f * Mathf.Sqrt(stiff * pm); restAt = rest - pm * G / stiff;
            for (var i = 0; i < 4; i++) { mount[i] = new Vector3((i % 2 == 0 ? 1 : -1) * s.track, s.radius + restAt, (i < 2 ? 1 : -1) * s.wheelbase / 2); spring[i] = restAt; }
            rb = gameObject.AddComponent<Rigidbody>(); rb.mass = s.mass; rb.useGravity = false; rb.linearDamping = .02f; rb.angularDamping = .9f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.maxAngularVelocity = 12; rb.sleepThreshold = 0;
            var grip = new PhysicsMaterial { dynamicFriction = .18f, staticFriction = .18f, bounciness = .12f, frictionCombine = PhysicsMaterialCombine.Minimum }; void Box(Vector3 size, Vector3 c) { var b = gameObject.AddComponent<BoxCollider>(); b.size = size; b.center = c; b.material = grip; }
            if (s.bike) { Box(new(.62f, .55f, s.length), new(0, .6f, 0)); Box(new(.55f, .85f, .9f), new(0, 1.25f, -.15f)); } else { Box(new(s.width - .1f, .5f, s.length - .1f), new(0, .52f, 0)); Box(new(s.width * .76f, s.roof - .7f, s.length * .45f), new(0, (s.roof + .74f) / 2, -.15f)); } float il = s.bike ? 3.3f : s.length, iw = s.bike ? 1.16f : s.width; rb.automaticCenterOfMass = false; rb.centerOfMass = new(0, .42f, 0); rb.automaticInertiaTensor = false; rb.inertiaTensor = new(s.mass * (il * il / 12 + .08f) * 1.1f, s.mass * (il * il + iw * iw) / 12 * .78f, s.mass * (iw * iw + 1) / 12 * 1.2f); rb.inertiaTensorRotation = Quaternion.identity;
            body = Art.Body(model, paint, second, livery); visual = Art.Build(model, transform, wheels, body, npc ? 9 : 8).transform; wheels.Sort((a, b) => Order(a).CompareTo(Order(b))); foreach (var t in wheels) { hub.Add(t.localPosition.y); trackAt.Add(Mathf.Abs(t.localPosition.x)); } rider = visual.GetComponentInChildren<Rider>(); sectional = visual.Find("Frame"); if (npc && sectional && Art.Has("kit_" + model)) Art.Parts("kit_" + model, visual, n => n is "hood_" || n.EndsWith("_stock"), m => m.name.Contains(":CarBody") ? body : null, 9); if (npc) Distant.Make(this, model, visual, body); Effects(); lastV = Vector3.zero;
        }
        readonly List<float> trackAt = new(); float drop, camber, wide;
        // Each visual part's rest position (its .bytes pivot; origin for older models).
        // Lean rotates parts about the car origin, so position must rotate with it or
        // pivot-offset panels (bonnet/doors/bumpers/wing) would detach in corners.
        readonly Dictionary<Transform, Vector3> partBase = new();
        Vector3 PartBase(Transform t) { if (!partBase.TryGetValue(t, out var b)) partBase[t] = b = t.localPosition; return b; }
        /// Ride height, camber and how far out the wheels stand. Looks only: the springs do not know.
        public void Stance(float down, float lean, float out_) { drop = down; camber = lean; wide = out_; if (spec.bike) return; for (var i = 0; i < wheels.Count && i < 4; i++) { wheels[i].localPosition = new Vector3((i % 2 == 0 ? 1 : -1) * (trackAt[i] + wide), wheels[i].localPosition.y, wheels[i].localPosition.z); wheels[i].localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? 1 : -1) * camber); } for (var i = 0; i < visual.childCount; i++) { var t = visual.GetChild(i); if (!wheels.Contains(t)) t.localPosition = PartBase(t) + new Vector3(0, drop, 0); } }
        public void Colours(Color tyre, Color fire) { smokeColour = tyre; var m = smoke.main; tyre.a = 1; m.startColor = tyre; var r = smoke.GetComponent<ParticleSystemRenderer>(); r.material = new Material(r.material); r.material.SetColor("_Color", new Color(1, 1, 1, .42f)); foreach (var t in marks) if (t) { t.material = new Material(t.material); var c = Color.Lerp(new Color(.02f,.02f,.02f), smokeColour, .55f); c.a = .8f; t.material.SetColor("_Color", c); t.startColor = c; t.endColor = new Color(c.r, c.g, c.b, 0); } flame.Tint(fire); }
        public float Damage => 1 - health; public int RepairCost => Damage < .005f ? 0 : Mathf.Max(50, Mathf.CeilToInt(Damage * 3000 / 10f) * 10);
        /// Visual damage stages: bent/loose kit parts, then parts shed as debris. Garage.Fit rebuilds the kit, so repair is clean.
        public void ApplyDamageVisual()
        {
            Gather(); if (sectional) { Panels(); return; } bent = Damage; foreach (var gone in shed) Cave(gone.Split('_')[0]); var kit = visual ? visual.Find("Kit") : null; if (!kit) return;
            foreach (Transform part in kit)
            {
                var n = part.name; if (shed.Contains(n)) { part.gameObject.SetActive(false); Cave(n.Split('_')[0]); continue; }
                float amt = n.StartsWith("front") || n.StartsWith("rear") ? Mathf.Clamp01((bent - .08f) / .5f) : n.StartsWith("wing") || n.StartsWith("hood") ? Mathf.Clamp01((bent - .3f) / .5f) : Mathf.Clamp01((bent - .45f) / .5f);
                if (!straight.ContainsKey(n)) straight[n] = (part.localPosition, part.localScale);
                if (amt <= 0) continue;
                part.localRotation = Quaternion.Euler(amt * 7, amt * 5, amt * 9);
                part.localPosition = straight[n].pos + new Vector3(amt * .05f, -amt * .06f, (n.StartsWith("front") ? -1 : 1) * amt * .09f);
                part.localScale = Vector3.Scale(straight[n].scale, new Vector3(1, 1 - amt * .18f, 1 - amt * .12f));
            }
            body.SetFloat("_Dirt", Mathf.Max(dirt, bent * .8f));
        }
        // ------------------------------------------------------------------ what it has been through, so that a loaded game shows the same dents
        readonly List<(Vector3 at, Vector3 n, float hit)> blows = new(); const int Kept = 24; static readonly System.Globalization.CultureInfo Plain_ = System.Globalization.CultureInfo.InvariantCulture;
        void Remember(Vector3 point, Vector3 normal, float hit) { blows.Add((transform.InverseTransformPoint(point), transform.InverseTransformDirection(normal), hit)); if (blows.Count <= Kept) return; var least = 0; for (var i = 1; i < blows.Count; i++) if (blows[i].hit < blows[least].hit) least = i; blows.RemoveAt(least); }
        /// Blows, then the panels that are gone, then how loose the others are.
        public string Scars()
        {
            if (Damage < .005f) return ""; string N(float x) => x.ToString("0.##", Plain_); var b = new List<string>(); foreach (var (at, n, hit) in blows) b.Add($"{N(at.x)},{N(at.y)},{N(at.z)},{N(n.x)},{N(n.y)},{N(n.z)},{N(hit)}"); var s = new List<string>(); foreach (var (k, v) in strain) if (!shed.Contains(k)) s.Add($"{k}={N(v)}");
            return string.Join(";", b) + "|" + string.Join(";", shed) + "|" + string.Join(";", s) + "|" + N(bentTo);
        }
        /// The same dents again, without the noise. The health is set by whoever calls this.
        public void Scar(string was)
        {
            if (string.IsNullOrEmpty(was)) return; var part = was.Split('|'); if (part.Length < 4) return; float F(string x) => float.TryParse(x, System.Globalization.NumberStyles.Float, Plain_, out var v) ? v : 0; Gather(); bentTo = F(part[3]);
            foreach (var n in part[1].Split(';')) if (n != "") shed.Add(n); foreach (var q in part[2].Split(';')) { var e = q.IndexOf('='); if (e > 0) strain[q[..e]] = F(q[(e + 1)..]); }
            foreach (var b in part[0].Split(';')) { var x = b.Split(','); if (x.Length < 7 || blows.Count >= Kept) continue; var at = new Vector3(F(x[0]), F(x[1]), F(x[2])); var n = new Vector3(F(x[3]), F(x[4]), F(x[5])); var hit = Mathf.Clamp(F(x[6]), 0, 120); blows.Add((at, n, hit)); Crumple(transform.TransformPoint(at), transform.TransformDirection(n), hit); } ApplyDamageVisual();
        }
        /// For a moment after a big shunt: thrown, but not over the rooftops.
        float tameTill, tameTop, tameUp; public void Tame(float seconds, float top, float up) { tameTill = Time.time + seconds; tameTop = top; tameUp = up; }
        void Tamed() { if (Time.time > tameTill || rb.isKinematic) return; var v = rb.linearVelocity; var h = new Vector3(v.x, 0, v.z); if (h.sqrMagnitude > tameTop * tameTop) h = h.normalized * tameTop; rb.linearVelocity = new(h.x, Mathf.Min(v.y, tameUp), h.z); rb.angularVelocity = Vector3.ClampMagnitude(rb.angularVelocity, 5); }
        readonly System.Collections.Generic.HashSet<string> caved = new();
        /// Finished: it lifts, spins, throws its loose panels and smokes where it stops.
        public void Wreck(Vector3 from, float hard)
        {
            health = 0; hold = true; throttle = brake = 0; boost = false; var away = rb.worldCenterOfMass - from; away.y = 0; away = away.sqrMagnitude > .1f ? away.normalized : transform.forward; var k = Mathf.Clamp(hard / 18, .7f, 1.5f); rb.linearVelocity += away * (4.5f * k) + Vector3.up * (4.2f * k); var side = Mathf.Sign(Vector3.Dot(transform.right, away)); rb.angularVelocity += Vector3.up * (side * 3.2f * k) - transform.forward * (side * 2.6f * k); Fx.Sparks(transform.position + Vector3.up * .7f, Vector3.up, 48);
            if (!sectional || !npc) { for (var i = 0; i < 3; i++) ShedPart(); return; } var n = 0; for (var i = visual.childCount - 1; i >= 0 && n < 5; i--) { var t = visual.GetChild(i); if (!(t.name is "hood_" or "front_stock" or "wing_stock" or "Mirror_L" or "Mirror_R") || t.name == "front_stock" && Random.value < .4f) continue; Throw(t); n++; }
        }
        void Throw(Transform part)
        {
            var g = part.gameObject; foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.forceRenderingOff = false; var b = new Bounds(part.position, Vector3.zero); var first = true; foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { if (first) { b = r.localBounds; first = false; } } part.SetParent(null, true); g.layer = 2; var c = g.AddComponent<BoxCollider>(); c.center = b.center; c.size = Vector3.Max(b.size, new Vector3(.12f, .08f, .12f)); var q = g.AddComponent<Rigidbody>(); q.mass = 9; q.linearVelocity = rb.linearVelocity * .7f + Vector3.up * Random.Range(3f, 6f) + transform.right * Random.Range(-3f, 3f); q.angularVelocity = Random.insideUnitSphere * 9; Destroy(g, 14);
        }
        /// A shed part leaves the car for real: the actual part is detached (no clone left behind),
        /// the factory shape under it is caved in and a dark cavity shows where it was. Bonnet off = bonnetless.
        void ShedPart()
        {
            if (sectional) return; var kit = visual ? visual.Find("Kit") : null; if (!kit) return;
            string[] order = { "wing", "front", "rear", "hood", "skirt", "arch", "roof", "exh" };
            foreach (var want in order) foreach (Transform part in kit)
            {
                if (!part.name.StartsWith(want) || shed.Contains(part.name) || !part.gameObject.activeSelf) continue;
                shed.Add(part.name); var debris = part.gameObject; debris.name = part.name + " debris"; debris.layer = 2;
                debris.transform.SetParent(null, true);
                var rb2 = debris.AddComponent<Rigidbody>(); rb2.mass = 8; rb2.linearVelocity = rb.linearVelocity * .55f + Vector3.up * 2.2f + transform.right * Random.Range(-1.5f, 1.5f); rb2.angularVelocity = Random.insideUnitSphere * 6;
                var col = debris.AddComponent<BoxCollider>(); var b = new Bounds(debris.transform.position, Vector3.zero); foreach (var r in debris.GetComponentsInChildren<MeshRenderer>()) b.Encapsulate(r.bounds); col.center = debris.transform.InverseTransformPoint(b.center); col.size = Vector3.Max(b.size, new Vector3(.3f, .12f, .3f));
                Destroy(debris, 14); Cave(want); return;
            }
            // No bolt-on part fitted (factory bonnet/bumper moulded into the body): cave that region in instead.
            foreach (var want in new[] { "hood", "front", "rear" }) if (!shed.Contains(want)) { shed.Add(want); Cave(want); return; }
        }
        /// Push the body vertices where the part was down/inward and lay a dark cavity plate in the hole,
        /// so a shed bonnet/bumper reads as missing, not as a second copy still on the car.
        void Cave(string want)
        {
            if (!caved.Add(want) || !visual) return;
            foreach (Transform c in visual) if (c.name.EndsWith("_Aero") && c.name.ToLower().Contains(want)) c.gameObject.SetActive(false);
            float L = spec.length, W = spec.width;
            Vector3 at = want == "hood" ? new(0, spec.roof * .72f, L * .30f) : want == "front" ? new(0, .42f, L * .50f) : want == "rear" ? new(0, .48f, -L * .50f) : want == "wing" ? new(0, spec.roof * .92f, -L * .46f) : new(0, .3f, 0);
            Vector3 size = want == "hood" ? new(W * .78f, .10f, L * .34f) : want == "front" || want == "rear" ? new(W * .92f, .5f, .12f) : new(W * .7f, .08f, .4f);
            if (want == "hood" || want == "front" || want == "rear")
                foreach (var k in crumple) { var (mf, mesh, orig) = (k.mf, k.mesh, k.orig); if (!mf) continue; var verts = k.v; var touched = false;
                    for (var i = 0; i < verts.Length; i++) { var v = mf.transform.TransformPoint(orig[i]); var local = visual.InverseTransformPoint(v);
                        bool inside = want == "hood" ? Mathf.Abs(local.x) < W * .40f && local.z > L * .12f && local.z < L * .48f && local.y > spec.roof * .55f
                            : want == "front" ? local.z > L * .42f && local.y < .85f : local.z < -L * .42f && local.y < .9f;
                        if (!inside) continue; var push = want == "hood" ? new Vector3(0, -.30f, -.06f) : new Vector3(0, -.05f, want == "front" ? -.34f : .34f);
                        verts[i] = mf.transform.InverseTransformPoint(visual.TransformPoint(local + push)); touched = true; }
                    if (touched) { mesh.vertices = verts; mesh.RecalculateNormals(); mesh.RecalculateBounds(); } }
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(plate.GetComponent<Collider>()); plate.name = "cavity_" + want; plate.layer = 8;
            plate.transform.SetParent(visual, false); plate.transform.localPosition = at; plate.transform.localScale = size;
            if (want == "hood") plate.transform.localRotation = Quaternion.Euler(7, 0, 0);
            var mr = plate.GetComponent<MeshRenderer>(); mr.sharedMaterial = Art.Plain("cavity", new Color(.035f, .035f, .04f), .25f, .3f); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Engine block / inner structure hints in the hole so it does not read as a flat black slab.
            if (want == "hood") for (var i = 0; i < 3; i++) { var lump = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(lump.GetComponent<Collider>()); lump.name = "engine"; lump.layer = 8; lump.transform.SetParent(plate.transform, false); lump.transform.localPosition = new((i - 1) * .34f, .55f, (i % 2) * .3f - .15f); lump.transform.localScale = new(.30f, .8f, .34f); lump.GetComponent<MeshRenderer>().sharedMaterial = Art.Plain("engine", new Color(.16f, .16f, .18f), .45f, .8f); }
        }
        void Uncave() { caved.Clear(); if (!visual) return; for (var i = visual.childCount - 1; i >= 0; i--) { var c = visual.GetChild(i); if (c.name.StartsWith("cavity_")) { c.gameObject.SetActive(false); Destroy(c.gameObject); } } }

        /// Body crumpling: every panel gets its own copy of its mesh, and only the ones near a blow are touched.
        void Gather()
        {
            if (npc || !visual) return; crumple.RemoveAll(k => !k.mf);
            foreach (var mf in visual.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh || crumple.Exists(k => k.mf == mf)) continue; var skip = false; for (var q = mf.transform; q && q != visual; q = q.parent) if (wheels.Contains(q) || q.name is "Rider" or "gone" or "rim" || q.name.StartsWith("cavity_")) skip = true; if (skip) continue;
                var mesh = Instantiate(mf.sharedMesh); mesh.MarkDynamic(); mf.sharedMesh = mesh; var k = new Skin { mf = mf, mesh = mesh, orig = mesh.vertices, normal = mesh.normals }; k.v = (Vector3[])k.orig.Clone(); k.n = (Vector3[])k.normal.Clone(); crumple.Add(k);
            }
        }
        void Crumple(Vector3 point, Vector3 normal, float hit)
        {
            var depth = Mathf.Min(.30f, (hit - 3) * .020f); if (depth <= .01f) return; var radius = Mathf.Clamp(.75f + hit * .045f, .8f, 1.5f);
            foreach (var k in crumple)
            {
                if (!k.mf || !k.mf.gameObject.activeInHierarchy) continue; var at = k.mf.transform.InverseTransformPoint(point); if (k.mesh.bounds.SqrDistance(at) > radius * radius) continue; var dir = k.mf.transform.InverseTransformDirection(normal).normalized; if (Vector3.Dot(dir, at - new Vector3(0, at.y, 0)) > 0) dir = -dir; var touched = false; var wide = radius * radius;
                for (var i = 0; i < k.v.Length; i++)
                {
                    var away = k.v[i] - at; var d2 = away.sqrMagnitude; if (d2 > wide) continue; var d = Mathf.Sqrt(d2); var u = 1 - d / radius; var f = u * u * (3 - 2 * u); var o = k.orig[i]; float h = Mathf.Sin(o.x * 9.1f + o.y * 6.7f + o.z * 11.3f), h2 = Mathf.Sin(o.x * 12.3f - o.y * 8.1f + o.z * 7.9f);
                    var want = k.v[i] + dir * (depth * f * (1 + h * .30f)) + new Vector3(h2, h, -h2) * (depth * .06f * f); var off = want - o; var most = .16f + .10f * f; if (off.sqrMagnitude > most * most) want = o + off.normalized * most; k.v[i] = want;
                    var tilt = 6 * u * (1 - u) / radius * depth; k.n[i] = (k.n[i] + away / Mathf.Max(d, .01f) * (tilt * Vector3.Dot(dir, k.n[i])) + new Vector3(h, h2, h) * (depth * f * .5f)).normalized; touched = true;
                }
                if (touched) { k.mesh.vertices = k.v; k.mesh.normals = k.n; k.mesh.RecalculateBounds(); }
            }
        }
        void Uncrumple(float fraction) { foreach (var k in crumple) { if (!k.mf) continue; for (var i = 0; i < k.v.Length; i++) { k.v[i] = Vector3.Lerp(k.v[i], k.orig[i], fraction); k.n[i] = Vector3.Lerp(k.n[i], k.normal[i], fraction).normalized; } k.mesh.vertices = k.v; k.mesh.normals = k.n; k.mesh.RecalculateBounds(); } }

        // ------------------------------------------------------------------ panels: the one that is hit takes the strain, works loose and goes
        static readonly string[] Bolted = { "front", "rear", "hood", "skirt", "wing", "exh", "roof", "arch", "Door_L", "Door_R", "Mirror_L", "Mirror_R", "Boot" };
        static float Weak(string n) => n.StartsWith("Mirror") ? 3.2f : n is "wing" or "skirt" or "roof" or "exh" ? 1.3f : n is "front" or "rear" ? 1.05f : n is "hood" or "Boot" ? .8f : .6f;
        readonly Dictionary<string, float> strain = new();
        IEnumerable<Transform> Of(string panel) { foreach (Transform c in visual) if (c.name == panel) yield return c; var kit = visual.Find("Kit"); if (kit) foreach (Transform c in kit) if (c.name.StartsWith(panel + "_")) yield return c; }
        /// Shows every panel as it now is: bolted on, hanging or gone.
        void Panels()
        {
            foreach (var n in Bolted)
            {
                var s = strain.TryGetValue(n, out var q) ? q : 0; var gone = shed.Contains(n);
                foreach (var t in Of(n))
                {
                    t.gameObject.SetActive(!gone); if (gone || t.parent == visual) continue; var k = Mathf.Clamp01((s - .35f) / .65f); if (k <= 0) { t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; continue; }
                    float L = spec.length / 2, W = spec.width / 2; var side = bentTo < 0 ? -1 : 1; var (at, turn) = n switch { "hood" => (new Vector3(0, .85f, L * .46f), Quaternion.Euler(-9 * k, 0, 2 * k * side)), "front" => (new Vector3(-W * side, .5f, L * .78f), Quaternion.Euler(2 * k, 2 * k * side, -5 * k * side)), "rear" => (new Vector3(-W * side, .5f, -L * .8f), Quaternion.Euler(-2 * k, -2 * k * side, -5 * k * side)), "wing" => (new Vector3(W * .4f * side, .85f, -L * .88f), Quaternion.Euler(0, 3 * k * side, 11 * k * side)), _ => (new Vector3(0, .3f, 0), Quaternion.Euler(0, 0, 1.5f * k * side)) };
                    t.localRotation = turn; t.localPosition = at - turn * at;
                }
            }
            body.SetFloat("_Dirt", Mathf.Max(dirt, Damage * .5f)); if (body.GetFloat("_Shape") > 0) body.SetFloat("_Shape", Mathf.Clamp(1 - Damage * 1.4f, .02f, 1)); /* dents must show */
        }
        float bentTo;
        void Strain(Vector3 point, float hit, float armour)
        {
            var at = visual.InverseTransformPoint(point); bentTo = at.x; var reach = .25f + hit * .022f;
            foreach (var n in Bolted)
            {
                if (shed.Contains(n)) continue; var near = 9f; foreach (var t in Of(n)) { var f = t.GetComponent<MeshFilter>(); if (f && f.sharedMesh && t.gameObject.activeSelf) near = Mathf.Min(near, Mathf.Sqrt(f.sharedMesh.bounds.SqrDistance(t.InverseTransformPoint(point)))); } if (near > reach) continue;
                strain.TryGetValue(n, out var s); s += (hit - 3) * .026f * Weak(n) * armour * (1 - near / reach * .7f); strain[n] = s; if (s >= 1) Shed(n);
            }
            Panels();
        }
        /// The panel itself comes away, with a back to it, and leaves what was behind it on show.
        void Shed(string n)
        {
            var all = new List<Transform>(Of(n)); all.RemoveAll(t => !t.gameObject.activeSelf || !t.GetComponent<MeshFilter>()); if (all.Count == 0) return; shed.Add(n); var mid = Vector3.zero; foreach (var t in all) mid += t.GetComponent<MeshRenderer>().bounds.center; mid /= all.Count; var junk = new GameObject(n + " debris") { layer = 2 }; junk.transform.SetPositionAndRotation(mid, visual.rotation); var box = new Bounds(); var first = true;
            foreach (var t in all)
            {
                var c = new GameObject(t.name) { layer = 2 }; c.transform.SetPositionAndRotation(t.position, t.rotation); c.transform.SetParent(junk.transform, true); var mesh = Backed(t.GetComponent<MeshFilter>().sharedMesh); c.AddComponent<MeshFilter>().sharedMesh = mesh; var mats = new List<Material>(t.GetComponent<MeshRenderer>().sharedMaterials) { Art.Plain("panelback", new Color(.05f, .05f, .055f), .3f, .2f) }; c.AddComponent<MeshRenderer>().sharedMaterials = mats.ToArray();
                var b = mesh.bounds; foreach (var q in new[] { b.min, b.max }) { var p = junk.transform.InverseTransformPoint(t.TransformPoint(q)); if (first) { box = new Bounds(p, Vector3.zero); first = false; } else box.Encapsulate(p); } Destroy(mesh, 15);
            }
            var col = junk.AddComponent<BoxCollider>(); col.center = box.center; col.size = Vector3.Max(box.size * .9f, new Vector3(.1f, .06f, .1f)); var r = junk.AddComponent<Rigidbody>(); r.mass = 9; var outward = (mid - transform.position); outward.y = 0; r.linearVelocity = rb.linearVelocity * .6f + Vector3.up * Random.Range(2.5f, 4.5f) + outward.normalized * Random.Range(1.5f, 3.5f); r.angularVelocity = Random.insideUnitSphere * 7; Destroy(junk, 14); Fx.Sparks(mid, Vector3.up, 24);
        }
        static Mesh Backed(Mesh m) { var b = Instantiate(m); var tris = new List<int>(); for (var i = 0; i < m.subMeshCount; i++) tris.AddRange(m.GetTriangles(i)); for (var i = 0; i < tris.Count; i += 3) (tris[i], tris[i + 1]) = (tris[i + 1], tris[i]); b.subMeshCount = m.subMeshCount + 1; b.SetTriangles(tris, m.subMeshCount); return b; }
        public void Repair(float fraction = 1) { health = Mathf.Clamp01(health + Damage * Mathf.Clamp01(fraction)); if (fraction >= 1) blows.Clear(); else for (var i = 0; i < blows.Count; i++) blows[i] = (blows[i].at, blows[i].n, 3 + (blows[i].hit - 3) * (1 - Mathf.Clamp01(fraction))); Uncrumple(Mathf.Clamp01(fraction)); if (health > .995f) { health = 1; dirt = 0; shed.Clear(); strain.Clear(); straight.Clear(); Uncave(); if (sectional) Panels(); } }
        public void Pipes(Transform kit) => flame.Pipes(kit);
        /// A flash from the pipe when it bangs on the overrun.
        public void Pop() { if (flame && !nitroOn) flame.Pop(); }
        static int Order(Transform t) => (t.localPosition.z > 0 ? 0 : 2) + (t.localPosition.x > 0 ? 0 : 1);
        void Effects()
        {
            var rubber = Fx.Mat("skid", new Color(.02f, .02f, .02f, .75f), false); for (var i = 2; i < 4; i++) { var t = new GameObject("skid").AddComponent<TrailRenderer>(); t.transform.SetParent(transform, false); t.transform.localRotation = Quaternion.Euler(90, 0, 0); t.alignment = LineAlignment.TransformZ; t.time = 9; t.widthMultiplier = .24f; t.minVertexDistance = .35f; t.material = rubber; t.emitting = false; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; marks[i] = t; }
            smoke = Fx.Smoke(transform, new Vector3(0, .2f, -spec.wheelbase / 2)); dust = Fx.Dust(transform, new Vector3(0, .15f, -spec.wheelbase / 2)); engineSmoke = Fx.Smoke(transform, new Vector3(0, .75f, spec.length / 2 - .5f)); { var m = engineSmoke.main; m.startColor = new Color(.16f,.16f,.17f,.8f); m.startSize = new(.35f,.8f); } if (!npc) flame = Nitro.On(this);
        }
        /// Sets the car down on its wheels at once, for whenever time is stopped and it cannot drop onto its springs by itself. False if there is no ground there yet.
        public bool Settle()
        {
            Physics.SyncTransforms(); var turn = Quaternion.Euler(0, transform.eulerAngles.y, 0); var at = transform.position; var h = new Vector3[4];
            for (var i = 0; i < 4; i++) { var m = at + turn * new Vector3(mount[i].x, 0, mount[i].z); if (!Physics.Raycast(m + Vector3.up * 1.2f, Vector3.down, out var hit, 4f, world, QueryTriggerInteraction.Ignore) || hit.normal.y < .5f) return false; h[i] = hit.point; }
            var along = h[0] + h[1] - h[2] - h[3]; var across = h[0] + h[2] - h[1] - h[3]; var up = Vector3.Cross(along, across).normalized; if (up.y < 0) up = -up; at.y = (h[0].y + h[1].y + h[2].y + h[3].y) / 4;
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.ProjectOnPlane(turn * Vector3.forward, up), up)); rb.position = transform.position; rb.rotation = transform.rotation; for (var i = 0; i < 4; i++) spring[i] = restAt; return true;
        }
        public void Place(Vector3 p, Quaternion q, float v = 0) { transform.SetPositionAndRotation(p, q); rb.position = p; rb.rotation = q; rb.linearVelocity = q * Vector3.forward * v; rb.angularVelocity = Vector3.zero; steer = driftBlend = driftSlip = 0; lastV = rb.linearVelocity; foreach (var m in marks) m?.Clear(); }

        public float GripAt(float v) { var t = Mathf.Clamp01(v / 38); var x = Mathf.Min(1.3f, v / Top); return spec.Grip * G * (1 + .32f * t * t * (3 - 2 * t)) * (1 + .45f * x * x) * Hold; }
        void FixedUpdate()
        {
            Tamed(); float dt = Time.fixedDeltaTime; Vector3 up = transform.up, f = transform.forward, right = transform.right, v = rb.linearVelocity; float m = spec.mass; rb.AddForce(Vector3.down * G, ForceMode.Acceleration); lastV = v;
            speed = Vector3.Dot(v, f); lateral = Vector3.Dot(v, right); var abs = v.magnitude; var flat = new Vector2(v.x, v.z).magnitude; slip = flat > 6 && speed > 0 ? Mathf.Atan2(lateral, Mathf.Max(.1f, speed)) : 0;
            // What the driver wants.
            float drive = 0, stop = 0; reversing = false; if (brake > .05f && throttle > .05f) stop = brake; else if (brake > .05f) { if (speed > 1.2f) stop = brake; else { drive = -brake; reversing = true; } } else if (throttle > .05f) { if (speed < -1.2f) stop = throttle; else drive = throttle; } if (hold) { drive = 0; stop = 1; } else if (drive == 0 && stop == 0 && !boost && Mathf.Abs(speed) < 1.2f) stop = .4f; // parked cars stay parked
            var spun = !npc && !spec.bike && !hold && throttle > .05f && brake > .05f && Mathf.Abs(steerInput) > .3f && grounded >= 3 && flat < (donut > .2f ? 13 : 9) && up.y > .9f; if (spun) { donutWay = Mathf.Sign(steerInput); stop = 0; drive = 0; } donut = Mathf.MoveTowards(donut, spun ? 1 : 0, dt * (spun ? 2.6f : 3.4f)); braking = stop > .05f && (hold || brake > .05f || throttle > .05f);
            var want = boost && nitro > .002f && stop < .05f && !reversing && speed > -1 && !hold; if (want && !nitroOn) nitroTime = 0; nitroOn = want; if (want) { nitro = Mathf.Max(0, nitro - (.25f - .016f * spec.up[3]) * dt); nitroTime += dt; drive = 1; } else nitro = Mathf.Min(1, nitro + dt * (drifting ? .05f : speed > 25 ? .022f : .008f));
            var intent = handbrake && flat > 11 && speed > 0 && grounded >= 2; driftBlend += ((intent ? 1 : 0) - driftBlend) * Mathf.Min(1, (spec.bike ? (intent ? 5 : 3) : intent ? 7 : 4.5f) * dt); if (driftBlend < .004f) driftBlend = 0; var dr = driftBlend;
            var c = Mathf.Atan2(v.x, v.z); if (flat > 4) { var d = Mathf.Repeat(c - course + Mathf.PI, 2 * Mathf.PI) - Mathf.PI; courseRate += (Mathf.Clamp(d / dt, -4, 4) - courseRate) * Mathf.Min(1, dt * 30); } else courseRate *= .9f; course = c;
            var goal = Mathf.Clamp(steerInput, -1, 1); steer = Mathf.MoveTowards(steer, goal, (Mathf.Abs(goal) > Mathf.Abs(steer) ? 7.5f : 11) / (1 + abs / 70) * dt); steerAngle = steer * spec.Steer * Mathf.Max(.14f, 1 / (1 + Mathf.Pow(abs / 34, 1.5f))) * (1 + .18f * dr);
            var force = m * spec.Accel; var engine = 0f; if (drive > 0) { var x = Mathf.Max(0, speed) / (Top * 1.108f * (1 + .05f * draft) * (nitroOn ? Boost : 1)); engine = force * drive * (x < 1 ? 1 - Mathf.Pow(x, 2.2f) : 0) * (nitroOn ? (1.55f + .06f * spec.up[3]) * (1 + .35f * Mathf.Exp(-nitroTime / .45f)) : 1); } else if (drive < 0) { var x = Mathf.Max(0, -speed) / 15; engine = force * .5f * drive * (x < 1 ? 1 - x * x : 0); } engine *= 1 - donut;
            // Springs.
            grounded = 0; float load = 0; System.Array.Clear(loads, 0, loads.Length); var n = Vector3.zero; float lo = 1e9f, hi = -1e9f;
            for (var i = 0; i < 4; i++)
            {
                var p = transform.TransformPoint(mount[i]); on[i] = Physics.Raycast(p + up * .25f, -up, out hits[i], rest + .1f + spec.radius + .25f, world, QueryTriggerInteraction.Ignore) && hits[i].normal.y > .25f; if (!on[i]) { spring[i] = Mathf.Lerp(spring[i], rest + .1f, dt * 9); continue; }
                var len = Mathf.Max(.02f, hits[i].distance - .25f - spec.radius); var pv = rb.GetPointVelocity(hits[i].point); var facing = Vector3.Dot(hits[i].normal, up); var rate = facing > .85f ? -Vector3.Dot(pv, hits[i].normal) / facing : -Vector3.Dot(pv, up); var k = damp * (rate > 1.8f ? 1 + Mathf.Min(4, (rate - 1.8f) / 1.8f) : 1);
                var F = Mathf.Clamp(stiff * (rest - len) + k * rate + (len < .1f ? stiff * 20 * (.1f - len) : 0), 0, m / 4 * G * 15); spring[i] = len; loads[i] = F; load += F; rb.AddForceAtPosition(up * F, hits[i].point); grounded++; n += hits[i].normal; lo = Mathf.Min(lo, hits[i].point.y); hi = Mathf.Max(hi, hits[i].point.y);
            }
            if (mudMix > .02f || offRoadMix > .02f) for (var i = 0; i < 4; i++) { if (!on[i] || spec.bike && (i & 1) == 1) { rolled[i] = default; continue; } var at = hits[i].point; if (spec.bike) at -= right * mount[i].x; if (rolled[i] != default) { var muddy = hits[i].collider && hits[i].collider.gameObject.layer == Forest.Mud; Tread.Roll(rolled[i], at, spec.bike ? .2f : .32f, muddy ? .6f : 1, muddy ? .34f + donut * .2f : .05f); } rolled[i] = at; } else System.Array.Clear(rolled, 0, 4);
            if (!npc) { feel = feel + 1 & 3; if (on[feel]) { var g = Tread.Under(hits[feel].point, hits[feel].collider, flat, out var wet_); under_[feel] = Mathf.Lerp(under_[feel], g, .5f); pooled = Mathf.Lerp(pooled, wet_, .15f); } if (pooled > .2f && flat > 6) rb.AddForce(-v * (m * .10f * pooled * Mathf.Min(1, flat / 30))); }
            // Tyres.
            var com = rb.worldCenterOfMass; var gt = Mathf.Clamp01(abs / 38); var stick = 1 + .32f * gt * gt * (3 - 2 * gt); var scrub = 0f; var travel = abs > .5f ? v / abs : Vector3.zero; var stopF = stop * m * 28; var wm = m / 4; var ahead = Quaternion.AngleAxis(steerAngle * Mathf.Rad2Deg, up) * f;
            for (var i = 0; i < 4; i++)
            {
                if (!on[i]) continue; var no = hits[i].normal; var h = Vector3.ProjectOnPlane(i < 2 ? ahead : f, no).normalized; var side = Vector3.Cross(no, h); var pv = rb.GetPointVelocity(hits[i].point); float vl = Vector3.Dot(pv, h), vs = Vector3.Dot(pv, side); var rear = i > 1; spin[i] += (vl / spec.radius + (rear ? donut * 46 : 0)) * Mathf.Rad2Deg * dt;
                var a = Mathf.Atan2(vs, Mathf.Abs(vl) + 2); var fade = Mathf.Clamp01((Mathf.Abs(a) - .28f) / .5f) * (1 - .8f * dr); var limit = Hold * spec.Grip * stick * (rear ? 1 - dr * .45f : 1 + dr * .3f) * (1 - .2f * fade) * loads[i] * (1 - .92f * donut) * under_[i]; var share = loads[i] / Mathf.Max(1, load);
                var lf = engine * share; if (stopF > 0) lf -= Mathf.Sign(vl) * Mathf.Min(stopF * share, Mathf.Abs(vl) * wm / dt); if (handbrake && rear) lf -= Mathf.Sign(vl) * Mathf.Min(m * 19 * (.35f - .26f * dr) * share, Mathf.Abs(vl) * wm / dt * .5f); lf -= .012f * loads[i] * Mathf.Clamp(vl, -1, 1);
                lf = Mathf.Sign(lf) * Mathf.Min(Mathf.Abs(lf), limit * (lf * vl < 0 ? 1.05f : .85f)); var ls = Mathf.Clamp(-vs * wm / .045f * .9f, -1e6f, 1e6f); var cap = Mathf.Sqrt(Mathf.Max(0, limit * limit - lf * lf)); ls = Mathf.Clamp(ls, -cap, cap);
                rb.AddForceAtPosition(h * lf + side * ls, hits[i].point + up * Vector3.Dot(com - hits[i].point, up)); scrub += ls * Vector3.Dot(side, travel);
            }
            if (scrub < 0 && abs > 4) rb.AddForce(travel * -scrub * (dr > 0 ? .9f * dr : handbrake ? 0 : .72f * Mathf.Clamp01((.5f - Mathf.Abs(slip)) / .4f)));
            rb.AddForce(-v * abs * (.1f * force / (Top * Top) * (1 - .6f * draft))); if (grounded > 0) rb.AddForce(-up * (.45f * m * G / (Top * Top)) * abs * abs);
            // Balance and steering help.
            var w = rb.angularVelocity; var yaw = Vector3.Dot(w, up);
            if (grounded >= 2)
            {
                var flatness = 1 - Mathf.Clamp01((hi - lo - .35f) / .8f); var share = grounded / 4f; var roll = w - up * yaw; rb.AddTorque((Vector3.Cross(up, n.normalized) * (70 * flatness * share) - roll * (11 * (.4f + .6f * flatness) * share)) * m * .9f);
                var most = GripAt(Mathf.Abs(speed)) * .92f / Mathf.Max(8, Mathf.Abs(speed)); var target = Mathf.Clamp(speed * Mathf.Tan(steerAngle) / spec.TurnBase, -most, most); var beta = flat > 6 ? Mathf.Atan2(lateral, Mathf.Max(2, speed)) : 0; var hold_ = intent ? -Mathf.Clamp(steer * 1.3f, -1, 1) * (spec.bike ? .42f : .5f) * Mathf.Clamp((flat - 8) / 14, .35f, 1) : 0; driftSlip = Mathf.MoveTowards(driftSlip, hold_, 2.4f * dt);
                float servo, turn; if (dr > 0) { servo = dr; turn = courseRate + Mathf.Clamp(3.4f * (beta - driftSlip), -1.5f, 1.5f); } else { driftSlip = 0; servo = Mathf.Clamp01((Mathf.Abs(beta) - .14f) / .2f); turn = courseRate + 3.2f * beta; }
                rb.AddTorque(up * Mathf.Clamp((target - yaw) * 3.8f, -14, 14) * (1 - servo) * (1 - donut) * share * rb.inertiaTensor.y); if (servo > .001f && donut < .01f) rb.angularVelocity += up * ((Mathf.Clamp(turn, -2.8f, 2.8f) - yaw) * (1 - Mathf.Exp(-90 * dt)) * servo * share);
                if (donut > .01f)      // round its own nose: the tail slides, the car goes where its nose is not pointing
                {
                    rb.angularVelocity += up * ((donutWay * 2.6f - yaw) * (1 - Mathf.Exp(-9 * dt)) * donut * share); var to = Quaternion.AngleAxis(-donutWay * 58, up) * f * 5.2f; rb.AddForce(Vector3.ClampMagnitude(Vector3.ProjectOnPlane(to - v, up) * 5, 13) * (m * donut * share));
                }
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
            var goal = At(gear); if (gear == 1 && gas > .05f) goal = Mathf.Max(goal, .3f + .28f * gas); if (hold || grounded == 0) goal = Mathf.Max(hold ? 0 : goal, .12f + .86f * gas); goal = Mathf.Clamp(Mathf.Max(goal, donut * .93f), .1f, 1); rpm += (goal - rpm) * Mathf.Min(1, dt * (goal > rpm ? 16 : changing > 0 ? 19 : 8));
        }
        void Update()
        {
            var dt = Time.deltaTime; if (spec.bike) Lean(dt); else { for (var i = 0; i < wheels.Count && i < 4; i++) { wheels[i].localPosition = new Vector3((i % 2 == 0 ? 1 : -1) * (trackAt[i] + wide), mount[i].y - spring[i], wheels[i].localPosition.z); wheels[i].localRotation = Quaternion.Euler(0, i < 2 ? steerAngle * Mathf.Rad2Deg : 0, (i % 2 == 0 ? 1 : -1) * camber) * Quaternion.Euler(spin[i] % 360, 0, 0); }
            var a = transform.InverseTransformDirection(rb.linearVelocity - before) / Mathf.Max(dt, .002f); before = rb.linearVelocity; leanX = Mathf.Lerp(leanX, Mathf.Clamp(a.z * -.18f, -3, 3), dt * 5); leanZ = Mathf.Lerp(leanZ, Mathf.Clamp(a.x * .2f, -4, 4), dt * 5); if (visual.childCount > 0) for (var i = 0; i < visual.childCount; i++) { var t = visual.GetChild(i); if (!wheels.Contains(t)) { t.localRotation = Quaternion.Euler(leanX, 0, leanZ); t.localPosition = t.localRotation * PartBase(t) + new Vector3(0, drop, 0); } } }
            var skid = grounded >= 2 && (Mathf.Abs(slip) > .14f && Mathf.Abs(speed) > 6 || handbrake && Mathf.Abs(speed) > 3.5f || donut > .25f); for (var i = 2; i < 4; i++) { marks[i].emitting = (skid || mudMix > .6f && Mathf.Abs(speed) > 2) && on[i] && (!spec.bike || i == 2); if (on[i]) marks[i].transform.position = hits[i].point + hits[i].normal * .02f - (spec.bike ? transform.right * (mount[i].x) : Vector3.zero); } var e = smoke.emission; var big = donut > .25f; if (big != billow) { billow = big; var sm = smoke.main; sm.startSize = big ? new(1.5f, 2.9f) : new(.8f, 1.5f); sm.startLifetime = big ? new(1.2f, 2.6f) : new(.8f, 1.7f); sm.startSpeed = big ? new(1, 3.2f) : new(.4f, 1.6f); sm.gravityModifier = big ? -.07f : -.03f; var light_ = Color.Lerp(smokeColour, new Color(.8f, .8f, .8f), big ? .45f : 0); light_.a = 1; sm.startColor = light_; } e.rateOverTime = skid && !offRoad && mudMix < .4f ? (donut > .25f ? 95 : handbrake ? 90 : 60) : 0; var es = engineSmoke.emission; es.rateOverTime = health < .45f ? Mathf.Lerp(6, 42, (.45f - health) / .45f) : 0; body.SetFloat("_Tail", braking ? 9 : 1.4f);
            var soil = 0; for (var i = 0; i < 4; i++) if (on[i] && hits[i].collider && hits[i].collider.gameObject.layer == Island.Soil) soil++; var wet = 0; for (var i = 0; i < 4; i++) if (on[i] && hits[i].collider && hits[i].collider.gameObject.layer == Forest.Mud) wet++; mudMix = Mathf.MoveTowards(mudMix, grounded > 0 ? wet / (float)grounded : mudMix, dt * 4); if (!spray && mudMix > 0 && !npc) spray = Fx.Mud(transform, new Vector3(0, .15f, -spec.wheelbase / 2 - .2f), spec.bike ? .25f : 1.5f); if (spray) { var se = spray.emission; var pace = Mathf.Abs(speed); se.rateOverTime = mudMix > .3f && grounded > 0 && pace > 4 ? Mathf.Min(150, pace * 4.5f + (Mathf.Abs(slip) > .1f ? 50 : 0)) : 0; } if (mudMix > .3f && Mathf.Abs(speed) > 4) { dirt = Mathf.Min(1, dirt + Mathf.Abs(speed) * dt * .0024f); body.SetFloat("_Dirt", dirt); } offRoad = soil >= 2; var surface = grounded > 0 ? soil / (float)grounded : offRoadMix; offRoadMix = Mathf.MoveTowards(offRoadMix, surface, dt * 4); var fast = Mathf.Abs(speed); var u = dust.emission; if (!npc) { Gust.Blow(dust, 4); Gust.Blow(smoke, 3); } u.rateOverTime = offRoad && fast > 5 ? Mathf.Min(70, fast * 1.6f + (skid ? 25 : 0)) : 0; if (offRoad && fast > 5) { dirt = Mathf.Min(1, dirt + fast * dt * .0011f); body.SetFloat("_Dirt", dirt); }
        }
        readonly List<float> hub = new(); [System.NonSerialized] public Rider rider; float bank, rode, bumpy;
        /// A bike leans until the corner and gravity balance; the rider hangs off a little further.
        void Lean(float dt)
        {
            for (var w = 0; w < wheels.Count && w < 2; w++) { var i = w * 2; wheels[w].localPosition = new Vector3(0, hub[w] + restAt - (spring[i] + spring[i + 1]) / 2, wheels[w].localPosition.z); wheels[w].localRotation = Quaternion.Euler(0, w == 0 ? steerAngle * Mathf.Rad2Deg : 0, 0) * Quaternion.Euler(spin[i] % 360, 0, 0); }
            var flat = new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude; var pull = grounded > 0 ? courseRate * flat : 0; var want = -Mathf.Clamp(Mathf.Atan(pull / G) * Mathf.Rad2Deg * 1.08f + steer * 5 * Mathf.Clamp01(flat / 10), -54, 54); bank = Mathf.Lerp(bank, want, 1 - Mathf.Exp(-7.5f * dt));
            var a = Vector3.Dot(rb.linearVelocity - before, transform.forward) / Mathf.Max(dt, .002f); before = rb.linearVelocity; leanX = Mathf.Lerp(leanX, Mathf.Clamp(a * -.22f, -4.5f, 3.5f), dt * 5); visual.localRotation = Quaternion.Euler(leanX, 0, bank + fell * 78); if (fell > 0 && Time.time > upAt) { fell = Mathf.MoveTowards(fell, 0, dt * 2.5f); if (fell <= 0 && rider) { rider.gameObject.SetActive(true); hold = false; } } else if (upAt > Time.time) { fell = Mathf.MoveTowards(fell, 1, dt * 3.5f); hold = true; } if (rider) { var up = rb.linearVelocity.y; bumpy = Mathf.Lerp(bumpy, Mathf.Clamp((up - rode) / Mathf.Max(dt, .002f) / G, -2, 2), dt * 18); rode = up; rider.Ride(dt, flat, Mathf.Clamp01(throttle + (nitroOn ? 1 : 0)), braking ? Mathf.Max(brake, handbrake ? .6f : 0) : 0, bank, steerAngle * Mathf.Rad2Deg, bumpy, grounded == 0); }
        }
        float fell, upAt;
        /// Another rider in the race, hit hard: off he comes, and it costs him four seconds to get going again.
        void Unseat(Collision c, float hit) { if (!npc || !spec.bike || !rider || !rider.gameObject.activeSelf || hit < 5 || upAt > Time.time) return; var by = c.collider.GetComponentInParent<Vehicle>(); if (!by) return; upAt = Time.time + 3.6f; Tumble.Off(visual, spec.id, "dev_far", rb.linearVelocity * .8f, Vector3.up * 2.4f + (rb.position - by.rb.position).normalized * 1.5f, Color.white, Color.white); rider.gameObject.SetActive(false); }
        Vector3 before; void OnCollisionEnter(Collision c) { if (c.rigidbody && c.rigidbody.gameObject.layer == Loose.Layer) { Loose.Knocked(c); return; } Unseat(c, c.relativeVelocity.magnitude); var hit = c.relativeVelocity.magnitude * Mathf.Abs(Vector3.Dot(c.relativeVelocity.normalized, c.GetContact(0).normal)); if (hit > 3) { var before = Damage; var armour = 1 - Mathf.Clamp01((spec.armor + spec.up[4]) * .045f); health = Mathf.Max(0, health - (hit - 3) * .0075f * armour); Fx.Sparks(c.GetContact(0).point, c.GetContact(0).normal, (int)Mathf.Min(48, hit * 2.4f)); if (!npc) { Remember(c.GetContact(0).point, c.GetContact(0).normal, hit); Crumple(c.GetContact(0).point, c.GetContact(0).normal, hit); if (sectional) Strain(c.GetContact(0).point, hit, armour); else ApplyDamageVisual(); foreach (var t in new[] { .38f, .58f, .78f }) if (before < t && Damage >= t) ShedPart(); } } Hit?.Invoke(c, hit); }
        void OnCollisionStay(Collision c) { rubbing = Mathf.Max(rubbing, c.relativeVelocity.magnitude); if (c.relativeVelocity.magnitude > 9 && Random.value < .4f) Fx.Sparks(c.GetContact(0).point, c.GetContact(0).normal, 2); }
    }

    public static class Fx
    {
        static ParticleSystem sparks; static readonly Dictionary<string, Material> mats = new(); static Texture2D puff; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { mats.Clear(); sparks = null; leaves = null; puff = null; }
        static Texture2D Puff() { if (puff) return puff; puff = new Texture2D(64, 64, TextureFormat.RGBA32, true); for (var y = 0; y < 64; y++) for (var x = 0; x < 64; x++) { var r = new Vector2(x - 31.5f, y - 31.5f).magnitude / 32; var n = .7f + .3f * Mathf.PerlinNoise(x * .13f, y * .13f); puff.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(Mathf.Pow(Mathf.Clamp01(1 - r), 1.4f) * n))); } puff.Apply(); return puff; }
        public static Material Mat(string key, Color c, bool add, bool soft = false) { if (mats.TryGetValue(key, out var m)) return m; m = new Material(Resources.Load<Shader>("Shaders/PMWFx")); m.SetColor("_Color", c); if (soft) m.SetTexture("_MainTex", Puff()); m.SetFloat("_Dst", add ? 1 : 10); return mats[key] = m; }
        static Material Cloud(string key, Color c) { if (mats.TryGetValue(key, out var m)) return m; m = new Material(Resources.Load<Shader>("Shaders/PMWSmoke")); m.SetColor("_Color", c); m.SetTexture("_MainTex", Puff()); return mats[key] = m; }
        static ParticleSystem Make(string n, Transform t, Vector3 at, Material m) { var g = new GameObject(n); g.transform.SetParent(t, false); g.transform.localPosition = at; var p = g.AddComponent<ParticleSystem>(); p.Stop(); var r = g.GetComponent<ParticleSystemRenderer>(); r.material = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return p; }
        public static ParticleSystem Smoke(Transform t, Vector3 at)
        {
            var p = Make("smoke", t, at, Cloud("smoke", new Color(.86f, .82f, .78f, .3f))); Haze.Add(p); var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = new(.8f, 1.7f); m.startSpeed = new(.4f, 1.6f); m.startSize = new(.8f, 1.5f); m.startRotation = new(0, 6.28f); m.maxParticles = 300; m.gravityModifier = -.03f; var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new(1.7f, .1f, .3f);
            var z = p.sizeOverLifetime; z.enabled = true; z.size = new(1, AnimationCurve.EaseInOut(0, .5f, 1, 3)); var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(0, 1) }); c.color = g; var e = p.emission; e.rateOverTime = 0; p.Play(); return p;
        }
        public static ParticleSystem Dust(Transform t, Vector3 at)
        {
            var p = Smoke(t, at); var r = p.GetComponent<ParticleSystemRenderer>(); r.material = Cloud("dust", new Color(.62f, .52f, .38f, .34f)); var m = p.main; m.startLifetime = new(1, 2.4f); m.startSize = new(1, 2.2f); m.startSpeed = new(.6f, 2.4f); m.gravityModifier = -.015f; return p;
        }
        /// Lumps and drops of mud thrown up behind the wheels.
        public static ParticleSystem Mud(Transform t, Vector3 at, float wide)
        {
            var p = Make("mud", t, at, Mat("mud", new Color(.17f, .11f, .07f, .95f), false, true)); var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = new(.35f, .95f); m.startSpeed = new(2.5f, 7); m.startSize = new(.035f, .15f); m.maxParticles = 220; m.gravityModifier = 1.15f; var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new(wide, .1f, .2f); s.rotation = new Vector3(-145, 0, 0); var v = p.inheritVelocity; v.enabled = true; v.mode = ParticleSystemInheritVelocityMode.Initial; v.curveMultiplier = .45f; var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .7f), new GradientAlphaKey(0, 1) }); c.color = g; var e = p.emission; e.rateOverTime = 0; p.Play(); return p;
        }
        static ParticleSystem leaves;
        public static void Leaves(Vector3 at, int count)
        {
            if (!leaves) { leaves = Make("leaves", null, Vector3.zero, Mat("leaf", new Color(.3f, .4f, .12f, 1), false, true)); var m = leaves.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = .22f; m.maxParticles = 500; m.startLifetime = new(1.2f, 3.4f); m.startSize = new(.07f, .2f); m.startRotation = new(0, 6.28f); var e = leaves.emission; e.enabled = false; var o = leaves.rotationOverLifetime; o.enabled = true; o.z = new(-4, 4); var d = leaves.limitVelocityOverLifetime; d.enabled = true; d.dampen = .08f; d.limit = 2; leaves.Play(); }
            for (var i = 0; i < count; i++) leaves.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * 1.8f, velocity = Random.insideUnitSphere * 5 + Vector3.up * 2, startColor = Color.Lerp(new Color(.7f, 1, .5f), new Color(1.6f, 1.2f, .5f), Random.value) }, 1);
        }
        public static ParticleSystem Drift()
        {
            var p = Make("drifting leaves", null, Vector3.zero, Mat("leaf", new Color(.3f, .4f, .12f, 1), false, true)); var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = new(3, 6); m.startSpeed = 0; m.startSize = new(.05f, .13f); m.startRotation = new(0, 6.28f); m.gravityModifier = .035f; m.maxParticles = 260; m.startColor = new ParticleSystem.MinMaxGradient(new Color(.9f, 1.05f, .5f), new Color(1.9f, 1.05f, .35f)); var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new(34, 8, 34); var o = p.rotationOverLifetime; o.enabled = true; o.z = new(-3, 3); var n = p.noise; n.enabled = true; n.strength = .9f; n.frequency = .22f; var w = p.velocityOverLifetime; w.enabled = true; w.space = ParticleSystemSimulationSpace.World; w.x = new(.5f, 1.7f); w.y = new(-.9f, -.3f); w.z = new(.1f, .9f); var e = p.emission; e.rateOverTime = 0; p.Play(); return p;
        }
        /// Specks drifting in the air round the camera; they only show where the light is.
        public static void Motes(Transform cam)
        {
            var p = Make("motes", cam, new Vector3(0, 1, 9), Mat("mote", new Color(1, .95f, .8f, .22f), true, true)); var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = new(3, 7); m.startSpeed = new(.05f, .4f); m.startSize = new(.015f, .05f); m.maxParticles = 220; var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new(26, 9, 24); var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .3f), new GradientAlphaKey(0, 1) }); c.color = g; var e = p.emission; e.rateOverTime = 42; p.Play();
        }
        public static void Sparks(Vector3 at, Vector3 n, int count)
        {
            if (!sparks) { sparks = Make("sparks", null, Vector3.zero, Mat("spark", new Color(9, 4, 1.2f, 1), true, true)); var m = sparks.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = 1.4f; m.maxParticles = 600; m.startLifetime = new(.2f, .6f); m.startSize = new(.03f, .07f); var e = sparks.emission; e.enabled = false; var r = sparks.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .05f; r.lengthScale = 1.5f; sparks.Play(); }
            for (var i = 0; i < count; i++) sparks.Emit(new ParticleSystem.EmitParams { position = at, velocity = (n + Random.insideUnitSphere) * Random.Range(3f, 11) }, 1);
        }
    }
}
