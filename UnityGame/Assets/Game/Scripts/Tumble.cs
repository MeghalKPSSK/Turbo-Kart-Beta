using System.Collections.Generic; using UnityEngine;
namespace PMW
{
    /// Somebody knocked off a bike: the same figure that rides in the races, let go in the pose he sat in, with a body for every limb.
    public class Tumble : MonoBehaviour
    {
        static readonly List<Tumble> all = new(); float till; Rigidbody hips; static Material[] suits;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { all.Clear(); suits = null; }
        /// From this bike, at this speed, pushed this way.
        public static void Off(Transform bike, string id, string who, Vector3 speed, Vector3 push, Color suit, Color lid)
        {
            if (all.Count > 4 && all[0]) { Destroy(all[0].gameObject); all.RemoveAt(0); } var root = new GameObject("thrown rider"); root.transform.SetPositionAndRotation(bike.position, bike.rotation); var r = Rider.Put(root.transform, id, who, 2); var me = root.AddComponent<Tumble>(); all.Add(me); me.till = Time.time + 16;
            foreach (var m in root.GetComponentsInChildren<SkinnedMeshRenderer>()) { var l = m.sharedMaterials; for (var k = 0; k < l.Length; k++) { var q = new Material(l[k]); if (who != "dev_far") q.SetColor("_Color", l[k].name.Contains("Helmet_Shell") ? lid : l[k].name.Contains("Visor") ? new Color(.01f, .01f, .012f) : suit); l[k] = q; } m.sharedMaterials = l; m.updateWhenOffscreen = true; }
            me.hips = r.Loosen(root.transform, speed, push); Sound.Play("tree", .5f, 1.4f, bike.position);
        }
        void OnDestroy() => all.Remove(this);
        void Update() { var p = Game.I ? Game.I.player : null; if (!hips || !p) return; var far = (hips.position - p.transform.position).sqrMagnitude; if (Time.time > till && far > 30 * 30 || Time.time > till + 20 || far > 180 * 180 || hips.position.y < City.Height(hips.position.x, hips.position.z) - 12) Destroy(gameObject); }
    }
}
