using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// The person at the wheel: a hoodie, jeans and two real hands. The arms are solved every frame, so the hands stay on the rim as it turns and reach over for the gears.
    public class Driver : MonoBehaviour
    {
        class Arm { public int k; public Vector3 shoulder, elbow, twist, wrist, hold; public Transform upper, fore, half, hand; public Vector3 to; public Quaternion turn; }
        static readonly Vector3 Hub = new(0, -.285f, .5f); static readonly Quaternion Tilt = Quaternion.Euler(20, 0, 0); const float Rim = .172f; readonly Arm[] arms = new Arm[2]; public float Wheel, Reach; public Vector3 Knob; Transform body;
        public static Driver Seat(Transform cabin, Vector3 eye)
        {
            var d = new GameObject("Driver").AddComponent<Driver>(); d.transform.SetParent(cabin, false); d.transform.localPosition = eye; var model = Art.Load("driver"); var names = new[] { "Upper_L", "Fore_L", "Twist_L", "Hand_L", "Upper_R", "Fore_R", "Twist_R", "Hand_R", "Body" }; var bones = new Transform[9]; var bind = new Matrix4x4[9]; for (var i = 0; i < 9; i++) { var b = new GameObject(names[i]).transform; b.SetParent(d.transform, false); b.localPosition = model.places[names[i]]; bones[i] = b; bind[i] = Matrix4x4.Translate(-model.places[names[i]]); } d.body = bones[8];
            foreach (var p in model.parts) { var g = new GameObject(p.name) { layer = 8 }; g.transform.SetParent(d.transform, false); if (p.weights == null) { g.AddComponent<MeshFilter>().sharedMesh = p.mesh; g.AddComponent<MeshRenderer>().sharedMaterials = p.materials; continue; } p.mesh.boneWeights = p.weights; p.mesh.bindposes = bind; var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = p.mesh; r.bones = bones; r.rootBone = d.body; r.sharedMaterials = p.materials; r.updateWhenOffscreen = true; r.localBounds = new Bounds(new(0, -.4f, .3f), Vector3.one * 2.4f); }
            // The arm on the driver's left is the one the model calls L.
            for (var i = 0; i < 2; i++) { var s = i == 0 ? "_L" : "_R"; var o = i * 4; d.arms[i] = new Arm { k = i == 0 ? -1 : 1, shoulder = model.places["Upper" + s], elbow = model.places["Fore" + s], twist = model.places["Twist" + s], wrist = model.places["Hand" + s], hold = Hub + new Vector3(i == 0 ? -Rim : Rim, 0, 0), upper = bones[o], fore = bones[o + 1], half = bones[o + 2], hand = bones[o + 3] }; } return d;
        }
        public void Pose(float dt, Vector3 sway)
        {
            var spin = Tilt * Quaternion.AngleAxis(-Wheel, Vector3.forward) * Quaternion.Inverse(Tilt); body.localPosition = sway * .5f;
            foreach (var a in arms)
            {
                var at = Hub + spin * (a.wrist - Hub); var turn = spin; if (a.k > 0 && Reach > 0) { var over = Quaternion.AngleAxis(82, Vector3.forward) * Quaternion.AngleAxis(-14, Vector3.right); var e = Mathf.SmoothStep(0, 1, Reach); at = Vector3.Lerp(at, Knob - over * (a.hold - a.wrist) + Vector3.up * .012f, e) + new Vector3(.03f, .05f, -.05f) * Mathf.Sin(e * Mathf.PI); turn = Quaternion.Slerp(turn, over, e); }
                var shoulder = a.shoulder + sway; float l1 = (a.elbow - a.shoulder).magnitude, l2 = (a.wrist - a.elbow).magnitude; var d = at - shoulder; var far = Mathf.Min(d.magnitude, (l1 + l2) * .998f); d.Normalize(); var pole = new Vector3(a.k * .55f, -1, -.25f); pole = (pole - d * Vector3.Dot(pole, d)).normalized; var x = (l1 * l1 + far * far - l2 * l2) / (2 * l1 * far); var elbow = shoulder + d * (l1 * x) + pole * (l1 * Mathf.Sqrt(Mathf.Max(0, 1 - x * x)));
                var up = Quaternion.FromToRotation(a.elbow - a.shoulder, elbow - shoulder); var line = (at - elbow).normalized; var fore = Quaternion.FromToRotation(up * (a.wrist - a.elbow), at - elbow) * up; var rest = turn * Quaternion.Inverse(fore); rest.ToAngleAxis(out var ang, out var axis); if (ang > 180) ang -= 360; var along = Mathf.Clamp(ang * Vector3.Dot(axis, line), -100, 100);
                a.upper.localPosition = shoulder; a.upper.localRotation = up; a.fore.localPosition = elbow; a.fore.localRotation = Quaternion.AngleAxis(along * .25f, line) * fore; a.half.localPosition = elbow + line * (a.twist - a.elbow).magnitude; a.half.localRotation = Quaternion.AngleAxis(along * .65f, line) * fore; a.hand.localPosition = elbow + line * l2; a.hand.localRotation = turn;
            }
        }
    }
}
