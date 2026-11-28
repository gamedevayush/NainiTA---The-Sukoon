using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Keeps a sitting story person's feet inside the car (owner, 29 Nov 2026: "appne player ka leg bhi dikhra bhaar"):
    /// the sitting clips reach the feet down to the ground, but a car's floor is a hand above the road and this model is
    /// open underneath, so the shoes showed under the doors. After the animation each lower leg turns about the knee
    /// (backwards, under the seat) just as far as needed to lift the foot above the vehicle's cabin floor. Only while the
    /// person sits upright in the vehicle - lying in the upturned car or out on the road, nothing is changed.
    /// Edit-mode pictures call ApplyAll() after evaluating the timeline.
    /// </summary>
    [DisallowMultipleComponent]
    public class SeatedLegs : MonoBehaviour
    {
        public StoryVehicle vehicle;
        /// <summary>What the last Apply did (tests).</summary>
        [System.NonSerialized] public string last = "";

        void LateUpdate() { if (Application.isPlaying) Apply(); }

        public static void ApplyAll(GameObject root)
        {
            foreach (var s in root.GetComponentsInChildren<SeatedLegs>()) s.Apply();
        }

        public void Apply()
        {
            if (!vehicle) vehicle = GetComponentInParent<StoryVehicle>();
            if (!vehicle) return;
            var vt = vehicle.transform;
            // sitting upright in it: its up and ours agree, the hips well above the floor
            last = "";
            if (Vector3.Dot(transform.up, vt.up) < 0.8f) { last = "not upright"; return; }
            // (the actor's root has a plain Animator of its own - the timeline's Move track; the body's is on Model)
            Animator an = null;
            foreach (var a in GetComponentsInChildren<Animator>()) if (a.isHuman) { an = a; break; }
            if (!an) { last = "no human animator"; return; }
            var hips = an.GetBoneTransform(HumanBodyBones.Hips);
            if (!hips || vt.InverseTransformPoint(hips.position).y < vehicle.cabinFloor + 0.1f) { last = "hips low"; return; }
            float floor = vehicle.cabinFloor + 0.03f;
            last = $"floor {floor:F2}:";
            last += Leg(an.GetBoneTransform(HumanBodyBones.LeftLowerLeg), an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.LeftToes), vt, floor);
            last += Leg(an.GetBoneTransform(HumanBodyBones.RightLowerLeg), an.GetBoneTransform(HumanBodyBones.RightFoot), an.GetBoneTransform(HumanBodyBones.RightToes), vt, floor);
        }

        static string Leg(Transform knee, Transform foot, Transform toes, Transform vt, float floor)
        {
            if (!knee || !foot) return " no bones";
            // the sole: under the lower of the ankle and the toes (the driver's heel is down, his toes up on the pedal)
            float Low() => Mathf.Min(vt.InverseTransformPoint(foot.position).y - 0.07f, toes ? vt.InverseTransformPoint(toes.position).y - 0.04f : 99f);
            float l0 = Low();
            if (l0 >= floor) return $" ok {l0:F2}";
            var axis = vt.right;   // the knee's hinge, across the car: + swings the foot back under the seat, - forward
            var start = knee.rotation;
            // the smaller turn that lifts it, either way (a driver's pedal leg points forward: back would lower it first)
            // back under the seat first (natural for a sitter); forward only if back cannot lift it (the pedal leg)
            foreach (float sgn in new[] { 1f, -1f })
                for (float a = 3f; a <= 105f; a += 3f)
                {
                    knee.rotation = Quaternion.AngleAxis(a * sgn, axis) * start;
                    if (Low() >= floor) return $" {l0:F2}->{Low():F2} at {a * sgn:F0}deg";
                }
            knee.rotation = start;
            return $" {l0:F2}->{Low():F2} NOT enough";
        }
    }
}
