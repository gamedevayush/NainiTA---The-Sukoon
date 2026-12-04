using UnityEngine;

namespace Nainital
{
    /// <summary>The Adventure Park's and the ropeway's detailed models (owner, 4 Dec 2026, from his photos):
    /// Tools/rides/make_rides.py -> Rides/Resources/Rides/*.fbx; materials by RideModels (editor).</summary>
    public static class RideModel
    {
        /// <summary>The model under `parent` (its "Body" parts in `body` when given), or null when it is missing.</summary>
        public static GameObject Make(string name, Transform parent, Color? body = null)
        {
            var prefab = Resources.Load<GameObject>("Rides/" + name);
            if (!prefab) return null;
            var go = Object.Instantiate(prefab, parent, false);
            go.name = "Model";
            if (body.HasValue)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        if (!ms[i] || !ms[i].name.EndsWith("_Body")) continue;
                        var b = new MaterialPropertyBlock();
                        b.SetColor("_BaseColor", body.Value);
                        r.SetPropertyBlock(b, i);
                    }
                }
            return go;
        }

        /// <summary>A sitter's root over the cushion's top: the hips sit VehicleSeats.HipAboveRoot over the root and
        /// NominalButt over the cushion.</summary>
        public const float Root = HumanoidRig.NominalButt - VehicleSeats.HipAboveRoot;

        /// <summary>The seated player's hands on the wheel and feet on the pedals (`on`'s space, the right side; x mirrored
        /// for the left). PlayerController.ExitMount lets go.</summary>
        public static void Hold(PlayerController p, Transform on, Vector3 hand, Vector3 foot)
        {
            var ik = p.GetComponent<HandIK>();
            if (!ik) ik = p.gameObject.AddComponent<HandIK>();
            ik.vehicle = on;
            ik.maxBend = 5f;
            ik.weight = 1f;
            ik.left = Point(on, "Hand L", new Vector3(-hand.x, hand.y, hand.z));
            ik.right = Point(on, "Hand R", hand);
            ik.footLeft = Point(on, "Foot L", new Vector3(-foot.x, foot.y, foot.z));
            ik.footRight = Point(on, "Foot R", foot);
            ik.enabled = true;
        }

        static Transform Point(Transform on, string name, Vector3 at)
        {
            var t = on.Find(name);
            if (!t) { t = new GameObject(name).transform; t.SetParent(on, false); }
            t.localPosition = at;
            return t;
        }

        /// <summary>No ride while a mission runs (2.2 runs the karts and the bumping cars itself).</summary>
        public static bool Busy { get { var mm = MissionManager.Instance; return mm && mm.Active != null; } }

        /// <summary>Metres on the level from the player (far when there is none).</summary>
        public static float PlayerDistance(Vector3 p)
        {
            var pc = PlayerController.Instance;
            if (!pc) return 9999f;
            Vector3 d = pc.transform.position - p; d.y = 0f;
            return d.magnitude;
        }
    }
}
