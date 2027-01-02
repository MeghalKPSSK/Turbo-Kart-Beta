using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// Whoever sits on a bike: his own body with his own weight, held to the machine only by his hands, feet and seat.
    /// He lies down with speed, sits up into the wind under braking, slides off the inside of a corner with his knee out, keeps his head level, rises over bumps and puts a foot down when he stops.
    /// The sums are worked out in tools/unity/people/ride.py, where they can be looked at.
    public class Rider : MonoBehaviour
    {
        static readonly string[] Mid = { "Hips", "Spine", "Chest", "Neck", "Head" }, Limb = { "Shoulder", "Upper", "Fore", "Twist", "Hand", "Thigh", "Shin", "Foot" };
        const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Skull = 4, Shoulder = 5, Upper = 6, Fore = 7, Twist = 8, Hand = 9, Thigh = 10, Shin = 11, Foot = 12, Side = 8;
        /// Where each bike wants his hands (both ends of the right grip), feet and seat, as in people/bikes.json.
        public class Seat { public Vector3 g0, g1; public Vector2 peg, seat; public float lean, deep, back; public bool low; }
        static Seat S(float x0, float y0, float z0, float x1, float y1, float z1, float py, float pz, float sy, float sz, string style) { const float k = 1.07f; var q = style switch { "tuck" => (46f, 1f, -.05f), "half" => (30f, 1f, -.03f), "sit" => (10f, .6f, 0f), _ => (8f, .4f, .06f) }; return new Seat { g0 = new Vector3(x0, y0, z0) * k, g1 = new Vector3(x1, y1, z1) * k, peg = new Vector2(py, pz) * k, seat = new Vector2(sy, sz) * k, lean = q.Item1, deep = q.Item2, back = q.Item3, low = style == "low" }; }
        static readonly Dictionary<string, Seat> Bikes = new()
        {
            ["vector"] = S(.2381f, .8766f, .3673f, .3427f, .8766f, .3206f, .3832f, -.3187f, .7972f, -.3037f, "tuck"), ["solstice"] = S(.2332f, .8187f, .3280f, .3356f, .8187f, .2813f, .3271f, -.3308f, .7140f, -.2944f, "half"), ["wasp"] = S(.3022f, 1.0963f, .3925f, .4350f, 1.0963f, .3458f, .3215f, -.1617f, .8804f, -.2028f, "half"), ["phantasm"] = S(.2603f, .7832f, .3449f, .3747f, .7832f, .2981f, .2907f, -.3785f, .7112f, -.3150f, "tuck"),
            ["nightjar"] = S(.265f, .806f, .428f, .3645f, .806f, .377f, .345f, -.13f, .765f, -.29f, "half"), ["magpie"] = S(.3201f, .8664f, .3626f, .4608f, .8664f, .3159f, .3234f, -.3402f, .7150f, -.3318f, "half"), ["driftwood"] = S(.2905f, .9804f, .3467f, .4182f, .9804f, .3000f, .3411f, -.1710f, .7766f, -.2374f, "sit"), ["goliath"] = S(.3386f, 1.0000f, .4187f, .4874f, 1.0000f, .3720f, .3579f, .2757f, .6850f, -.3336f, "low"),
        };
        readonly Vector3[] J = new Vector3[21], P = new Vector3[21]; readonly Quaternion[] R = new Quaternion[21]; readonly Transform[] bones = new Transform[21]; readonly Vector3[] fist = new Vector3[2], toe = new Vector3[2], eye = new Vector3[1]; Seat on;
        /// Where his eyes are, in the bike's own space.
        public Vector3 Eye => P[Skull] + R[Skull] * (eye[0] - J[Skull]);
        public static Rider Put(Transform bike, string id, string who, int layer)
        {
            var go = new GameObject("Rider") { layer = layer }; go.transform.SetParent(bike, false); var me = go.AddComponent<Rider>(); var cut = id.LastIndexOf('_'); me.on = Bikes.TryGetValue(id[(cut + 1)..], out var s) ? s : Bikes["magpie"]; var model = Art.Load("hero_" + who); var bind = new Matrix4x4[21]; var hang = new GameObject("bones").transform; hang.SetParent(go.transform, false);
            for (var i = 0; i < 21; i++) { var n = i < 5 ? Mid[i] : Limb[(i - 5) % Side] + (i < 13 ? "_L" : "_R"); me.J[i] = model.places[n]; var b = new GameObject(n).transform; b.SetParent(hang, false); me.bones[i] = b; bind[i] = Matrix4x4.Translate(-me.J[i]); } for (var k = 0; k < 2; k++) { me.fist[k] = model.places[k == 0 ? "Fist_L" : "Fist_R"]; me.toe[k] = model.places[k == 0 ? "Toe_L" : "Toe_R"]; } me.eye[0] = model.places["Eye"];
            foreach (var p in model.parts) { var g = new GameObject(p.name) { layer = layer }; g.transform.SetParent(go.transform, false); p.mesh.boneWeights = p.weights; p.mesh.bindposes = bind; var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = p.mesh; r.bones = me.bones; r.sharedMaterials = p.materials; r.quality = SkinQuality.Bone4; r.rootBone = me.bones[Spine]; r.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.2f); r.skinnedMotionVectors = false; }
            me.Pose(0, 0, 0, 0, 0, 0, 0); return me;
        }
        /// Lets go of the bike: eleven bodies joined at the joints, falling from the pose he was in. Gives back the hips.
        public Rigidbody Loosen(Transform root, Vector3 speed, Vector3 push)
        {
            var at = new Dictionary<int, Rigidbody>(); var solid = new List<Collider>(); var grip = new PhysicsMaterial { dynamicFriction = .55f, staticFriction = .6f, bounciness = .05f };
            void Limb_(int bone, Vector3 end, float r, float mass, int to, float bend, params int[] with)
            {
                var g = new GameObject("limb " + bone) { layer = 2 }; g.transform.SetParent(root, true); g.transform.SetPositionAndRotation(bones[bone].position, bones[bone].rotation); var b = g.AddComponent<Rigidbody>(); b.mass = mass; b.linearDamping = .12f; b.angularDamping = .9f; b.interpolation = RigidbodyInterpolation.Interpolate; b.maxAngularVelocity = 18; b.solverIterations = 12; bones[bone].SetParent(g.transform, true); foreach (var w in with) bones[w].SetParent(g.transform, true);
                var line = end - J[bone]; var c = new GameObject("flesh") { layer = 2 }; c.transform.SetParent(g.transform, false); c.transform.localPosition = line / 2; c.transform.localRotation = Quaternion.FromToRotation(Vector3.up, line.normalized); var k = c.AddComponent<CapsuleCollider>(); k.radius = r; k.height = line.magnitude + r * 1.6f; k.material = grip; solid.Add(k); at[bone] = b; b.linearVelocity = speed + push * (to < 0 ? 1 : .9f + .25f * Random.value); b.angularVelocity = Random.insideUnitSphere * 4;
                if (to < 0) return; var j = g.AddComponent<CharacterJoint>(); j.connectedBody = at[to]; j.anchor = Vector3.zero; j.axis = Vector3.right; j.swingAxis = Vector3.forward; j.lowTwistLimit = new SoftJointLimit { limit = -bend }; j.highTwistLimit = new SoftJointLimit { limit = bend }; j.swing1Limit = new SoftJointLimit { limit = bend * .5f }; j.swing2Limit = new SoftJointLimit { limit = bend * .5f }; j.enableProjection = true; j.enablePreprocessing = false;
            }
            Limb_(Hips, J[Hips] + Vector3.up * .08f, .14f, 14, -1, 0); Limb_(Spine, J[Neck], .15f, 24, Hips, 30, Chest, Neck, Shoulder, Shoulder + Side); Limb_(Skull, J[Skull] + Vector3.up * .16f, .13f, 6, Spine, 35);
            for (var s = 0; s < 2; s++) { var o = s * Side; Limb_(Upper + o, J[Fore + o], .05f, 3, Spine, 80); Limb_(Fore + o, fist[s], .045f, 2.5f, Upper + o, 70, Twist + o, Hand + o); Limb_(Thigh + o, J[Shin + o], .075f, 8, Hips, 65); Limb_(Shin + o, J[Foot + o], .055f, 4.5f, Thigh + o, 70, Foot + o); }
            for (var a = 0; a < solid.Count; a++) for (var b = a + 1; b < solid.Count; b++) Physics.IgnoreCollision(solid[a], solid[b]); enabled = false; return at[Hips];
        }
        // ------------------------------------------------------------------ his own movement
        struct Sway { public float x, v; public void To(float want, float hz, float calm, float dt) { var w = 6.2832f * hz; for (var left = Mathf.Min(dt, .1f); left > 0; left -= .01f) { var h = Mathf.Min(left, .01f); v += (w * w * (want - x) - 2 * calm * w * v) * h; x += v * h; } } }
        Sway tuck, brake, hang, rise, foot; float steerNow; 
        /// bank in degrees as the bike leans (+ left), steer in degrees, bump is how hard the road pushes up (g).
        public void Ride(float dt, float speed, float gas, float stop, float bank, float steer, float bump, bool air)
        {
            if (dt <= 0) return; var fast = Mathf.InverseLerp(14, 62, speed); var still = 1 - Mathf.InverseLerp(.6f, 3.2f, speed); var off = Mathf.Clamp(-bank / 40, -1, 1) * Mathf.InverseLerp(6, 20, speed); off = Mathf.Sign(off) * Mathf.SmoothStep(0, 1, Mathf.Abs(off));
            tuck.To(air ? .1f : fast * Mathf.Lerp(.45f, 1, gas) * (1 - stop) * (1 - .55f * Mathf.Abs(off)), 1.0f, .9f, dt); brake.To(stop * Mathf.InverseLerp(4, 16, speed), 1.9f, .72f, dt); hang.To(off, 1.25f, .78f, dt);      // the legs carry him across a beat behind the bike
            rise.To(air ? .13f : Mathf.Clamp(-bump * .035f, -.03f, .07f), 2.3f, .42f, dt); foot.To(still, 1.5f, 1, dt); steerNow = Mathf.Lerp(steerNow, steer, 1 - Mathf.Exp(-14 * dt));
            Pose(Mathf.Clamp01(tuck.x), Mathf.Clamp(brake.x, -.15f, 1.15f), Mathf.Clamp(hang.x, -1.1f, 1.1f), bank, Mathf.Clamp(rise.x, -.05f, .2f), steerNow, Mathf.Clamp01(foot.x));
        }
        static Quaternion Between(Vector3 a0, Vector3 b0, Vector3 a1, Vector3 b1) => Quaternion.LookRotation(a1, b1) * Quaternion.Inverse(Quaternion.LookRotation(a0, b0));
        static void Bend(Vector3 a, ref Vector3 c, float l1, float l2, ref Vector3 pole, out Vector3 mid) { var d = c - a; var far = Mathf.Min(d.magnitude, (l1 + l2) * .997f); d.Normalize(); pole = (pole - d * Vector3.Dot(pole, d)).normalized; var x = (l1 * l1 + far * far - l2 * l2) / (2 * l1 * far); mid = a + d * (l1 * x) + pole * (l1 * Mathf.Sqrt(Mathf.Max(0, 1 - x * x))); c = a + d * far; }
        void Back(float pitch, float h, float level) { R[Hips] = Quaternion.Euler(pitch * .50f, h * 9, -h * 7); R[Spine] = Quaternion.Euler(pitch * .72f, h * 7, -h * 11); R[Chest] = Quaternion.Euler(pitch * .95f, h * 5, -h * 15); P[Spine] = P[Hips] + R[Hips] * (J[Spine] - J[Hips]); P[Chest] = P[Spine] + R[Spine] * (J[Chest] - J[Spine]); }
        float Arms(float h, float down, float steer)
        {
            var most = 0f; var turn = Quaternion.Euler(0, steer * .8f, 0);
            for (var i = 0; i < 2; i++)
            {
                var o = i * Side; var k = i == 0 ? -1 : 1; var m = new Vector3(k, 1, 1); var bar = Vector3.Scale(on.g0 * .45f + on.g1 * .55f, m); var along = turn * Vector3.Scale(on.g0 - on.g1, m).normalized; var pin = new Vector3(0, bar.y, .30f); bar = pin + turn * (bar - pin);
                P[Shoulder + o] = P[Chest] + R[Chest] * (J[Shoulder + o] - J[Chest]); var free = R[Chest] * (J[Upper + o] - J[Shoulder + o]); var to = (bar - P[Shoulder + o] - free).normalized; var want = (free.normalized + to * .32f).normalized; var ahead = R[Chest] * Vector3.forward; R[Shoulder + o] = Between(free, ahead, want, ahead) * R[Chest]; var a = P[Upper + o] = P[Shoulder + o] + want * free.magnitude;
                var arm0 = (fist[i] - J[Hand + o]).normalized; var thumb0 = (Vector3.forward - arm0 * arm0.z).normalized; var f = bar - (a + new Vector3(k * .10f, -.16f, -.02f)); f = (f - along * Vector3.Dot(f, along)).normalized; var hand = Between(arm0, thumb0, f, along); var wrist = bar - hand * (fist[i] - J[Hand + o]); var aim = wrist; float l1 = (J[Fore + o] - J[Upper + o]).magnitude, l2 = (J[Hand + o] - J[Fore + o]).magnitude; var inside = Mathf.Max(0, h * k);
                var pole = new Vector3(k * (.85f + .5f * inside + .25f * down), -.75f + .25f * down, -.35f); Bend(a, ref wrist, l1, l2, ref pole, out var e); most = Mathf.Max(most, (aim - wrist).magnitude); R[Upper + o] = Between(J[Fore + o] - J[Upper + o], Vector3.back, e - a, pole); var fore = Between(J[Hand + o] - J[Fore + o], Vector3.back, wrist - e, pole); var line = (wrist - e).normalized;
                var q = hand * Quaternion.Inverse(fore); q.ToAngleAxis(out var ang, out var axis); if (ang > 180) ang -= 360; var t = Mathf.Clamp(ang * Vector3.Dot(axis, line), -110, 110); P[Fore + o] = e; R[Fore + o] = Quaternion.AngleAxis(t * .25f, line) * fore; P[Twist + o] = e + line * (J[Twist + o] - J[Fore + o]).magnitude; R[Twist + o] = Quaternion.AngleAxis(t * .7f, line) * fore; P[Hand + o] = wrist; R[Hand + o] = hand;
            }
            return most;
        }
        public void Pose(float tuck, float brake, float h, float bank, float rise, float steer, float stand)
        {
            var a = Mathf.Abs(h); var down = tuck * on.deep; var pitch = on.lean + (62 - on.lean) * Mathf.Max(down, .30f * a * on.deep) - 16 * brake; P[Hips] = new Vector3(h * .125f - stand * .03f, on.seat.x + .115f + rise - .018f * a, on.seat.y + on.back - .05f * down + .06f * brake + .03f * a + rise * .25f); Back(pitch, h, 0);
            for (var n = 0; n < 5; n++) { var s = Arms(h, down, steer); if (s < .004f) break; pitch += Mathf.Min(12, s * 95); P[Hips].z += s * .25f; Back(pitch, h, 0); }      // a bar out of reach brings the shoulders down to it
            var level = -bank * .62f; R[Skull] = Quaternion.Euler(Mathf.Min(pitch * .28f, 16) + 4 * brake, h * 20 + steer * .5f, level); R[Neck] = Quaternion.Euler(pitch * .66f, h * 11, (-h * 15 + level) / 2); P[Neck] = P[Chest] + R[Chest] * (J[Neck] - J[Chest]); P[Skull] = P[Neck] + R[Neck] * (J[Skull] - J[Neck]);
            for (var i = 0; i < 2; i++)
            {
                var o = i * Side; var k = i == 0 ? -1 : 1; var A = P[Thigh + o] = P[Hips] + R[Hips] * (J[Thigh + o] - J[Hips]); float inside = Mathf.Max(0, h * k), outside = Mathf.Max(0, -h * k), put = i == 0 ? stand : 0; var at = new Vector3(k * (on.low ? .24f : .205f), on.peg.x + .012f, on.peg.y); var toe0 = toe[i] - J[Foot + o]; toe0.y = 0; var ball = new Vector3(toe[i].x, .012f, toe[i].z - .035f);
                var dir = Quaternion.Euler((on.low ? -8 : 24) + 8 * inside, k * (8 + 20 * inside), 0); var F = Between(toe0, Vector3.up, dir * Vector3.forward, Quaternion.Euler(0, 0, -k * 10 * inside) * Vector3.up); var pole = new Vector3(k * (.30f + 1.35f * inside - .10f * outside), .55f - .75f * inside, 1);
                if (put > 0) { at = Vector3.Lerp(at, new Vector3(k * .40f, .012f, on.seat.y + .30f), put) + Vector3.up * (.10f * Mathf.Sin(put * Mathf.PI)); F = Quaternion.Slerp(F, Between(toe0, Vector3.up, new Vector3(k * .18f, 0, 1), Vector3.up), put); pole = Vector3.Lerp(pole, new Vector3(k * .25f, .1f, 1), put); }
                var ankle = at + F * (J[Foot + o] - ball); Bend(A, ref ankle, (J[Shin + o] - J[Thigh + o]).magnitude, (J[Foot + o] - J[Shin + o]).magnitude, ref pole, out var knee); R[Thigh + o] = Between(J[Shin + o] - J[Thigh + o], Vector3.forward, knee - A, pole); P[Shin + o] = knee; R[Shin + o] = Between(J[Foot + o] - J[Shin + o], Vector3.forward, ankle - knee, pole); P[Foot + o] = ankle; R[Foot + o] = F;
            }
            for (var i = 0; i < 21; i++) bones[i].SetLocalPositionAndRotation(P[i], R[i]);
        }
    }
}
