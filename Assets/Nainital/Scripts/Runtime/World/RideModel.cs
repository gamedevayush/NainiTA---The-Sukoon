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

        static readonly string[] Riders = { "m_young_puffer", "f_young_denim", "m_man_flannel", "f_young_hoodie" };

        /// <summary>A townsperson sitting on a ride (`at` = its root: cushion + Root).</summary>
        public static GameObject Passenger(Transform parent, Vector3 at, Quaternion rot, int seed)
        {
            var lib = CharacterLibrary.Instance;
            if (!lib) return null;
            var look = lib.Find(Riders[seed % Riders.Length]);   // (the crowd's porters sat there with their bundles)
            if (look == null) return null;
            var go = new GameObject("Rider") { layer = 9 };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = rot;
            go.SetActive(false);
            var rig = go.AddComponent<HumanoidRig>();
            CharacterLibrary.Apply(look, rig, null);
            rig.female = look.Female;
            rig.material = GameAssets.AtlasMaterial;
            go.SetActive(true);
            rig.seated = true;
            return go;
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
