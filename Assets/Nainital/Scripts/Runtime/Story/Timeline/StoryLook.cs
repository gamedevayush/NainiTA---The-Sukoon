using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// A story person turns the head to whom they talk to (owner, 29 Nov 2026: "nurse or doctor ka head rotation camera ki
    /// taraf kro..like they are actually talking"): after the animation the neck turns (the head with it) towards the target - the
    /// camera (the hospital is seen through Nikhil's eyes) or another actor's head (Uncle and the landlord look at Nikhil) -
    /// within a natural range, easing in. The face's direction is taken from the first pose it sees (idle, facing ahead).
    /// Edit-mode pictures call ApplyAll after evaluating the timeline.
    /// </summary>
    [DisallowMultipleComponent]
    public class StoryLook : MonoBehaviour
    {
        [Tooltip("Look at the camera (else at the actor named below)")]
        public bool atCamera = true;
        public string atActor = "";
        /// <summary>A person in the world (Chapter 1's conversations, the people who look at him as he comes): their head;
        /// set, it wins over the two above.</summary>
        [System.NonSerialized] public Transform target;
        [Range(0f, 1f)] public float weight = 1f;
        public float maxAngle = 60f;

        Vector3 localFace; bool faceKnown;
        Transform head, neck;
        float shown;

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            Apply(Camera.main, Time.unscaledDeltaTime);
        }

        /// <summary>The look of a person in the world (added when missing), aimed at `at` (null: ahead).</summary>
        public static StoryLook For(GameObject person, Transform at, float weight = 1f)
        {
            if (!person) return null;
            var s = person.GetComponent<StoryLook>();
            if (!s) { s = person.AddComponent<StoryLook>(); s.atCamera = false; }
            s.target = at; s.weight = weight;
            return s;
        }

        /// <summary>Someone's head (a human Animator's), else 1.6 m over their feet.</summary>
        public static Vector3 HeadOf(Transform t)
        {
            foreach (var an in t.GetComponentsInChildren<Animator>())
                if (an.isHuman) { var h = an.GetBoneTransform(HumanBodyBones.Head); if (h) return h.position + Vector3.up * 0.05f; }
            return t.position + Vector3.up * 1.6f;
        }

        public static void ApplyAll(GameObject root, Camera cam)
        {
            foreach (var s in root.GetComponentsInChildren<StoryLook>()) s.Apply(cam, 1f);
        }

        public void Apply(Camera cam, float dt)
        {
            if (!head)
            {
                foreach (var an in GetComponentsInChildren<Animator>())
                    if (an.isHuman) { head = an.GetBoneTransform(HumanBodyBones.Head); neck = an.GetBoneTransform(HumanBodyBones.Neck); break; }
                if (!head) return;
            }
            if (!faceKnown) { localFace = Quaternion.Inverse(head.rotation) * transform.forward; faceKnown = true; }
            Vector3? target = null;
            if (this.target) target = HeadOf(this.target);
            else if (atCamera) { if (cam) target = cam.transform.position; }
            else if (!string.IsNullOrEmpty(atActor) && transform.parent)
                foreach (var a in transform.parent.GetComponentsInChildren<StoryActor>())
                    if (a.actorName == atActor)
                    {
                        foreach (var an in a.GetComponentsInChildren<Animator>())
                            if (an.isHuman) { var h = an.GetBoneTransform(HumanBodyBones.Head); if (h) target = h.position; break; }
                        break;
                    }
            Vector3 face = head.rotation * localFace;
            Vector3 want = target.HasValue ? target.Value - head.position : face;
            float ang = Vector3.Angle(face, want);
            bool can = target.HasValue && want.sqrMagnitude > 0.01f && ang < maxAngle * 1.6f;
            shown = dt >= 1f ? (can ? 1f : 0f) : Mathf.MoveTowards(shown, can ? 1f : 0f, dt * 2.5f);
            if (shown <= 0.001f) return;
            var turn = Quaternion.FromToRotation(face, want);
            // no further than the range, a part in the neck and the rest in the head
            turn = Quaternion.RotateTowards(Quaternion.identity, turn, maxAngle);
            var t = Quaternion.Slerp(Quaternion.identity, turn, shown * weight);
            // all of it in the neck: the head keeps its pose on the neck, so nothing inside the face slides apart (turning
            // the head bone alone pulled the lips - half on the neck - off the teeth)
            if (neck) neck.rotation = t * neck.rotation;
            else head.rotation = t * head.rotation;
        }
    }
}
