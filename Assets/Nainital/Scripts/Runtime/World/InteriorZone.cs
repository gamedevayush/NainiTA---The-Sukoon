using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// The inside of a building you walk into (owner, 23 Nov 2026, the game parlour: "interior me day time me walls kyun
    /// chmak rhi hai? ... interior hai to day and night both me same hi hoga na? light hogi bhi to gate pe ...upar lights
    /// theek lgaai hain..but neeche tk jaada light aari nhi hai"). The sky's ambient light reaches everywhere in Unity, through
    /// walls too; while the camera is inside this box (local space, `size`), DayNightCycle turns the ambient down to a
    /// room's (InteriorDim), so the room looks the same at noon and at midnight, lit by its own lamps. Its own lamps
    /// (`lights`, real lights set by the builder) burn day and night, switched on only while the camera is within
    /// `wakeDistance` (no cost elsewhere).
    /// </summary>
    public class InteriorZone : MonoBehaviour
    {
        public Vector3 size = new Vector3(10f, 5f, 10f);
        public Light[] lights;
        public float wakeDistance = 60f;
        /// <summary>A reverb zone the size of the room. Off for the Mall Road shops (MallShops.cs, 3 Dec 2026): a hundred
        /// small rooms in a row need no echo each.</summary>
        public bool echo = true;

        static int insideFrame = -10;
        /// <summary>The camera was inside some interior this frame or the last.</summary>
        public static bool CameraInside => Time.frameCount - insideFrame <= 1;

        bool lit = true;
        // the shop's shutter, if it has one (ShopShutter in this box): its lamps go out while it is down (4 Dec play test:
        // they burned all night behind it and threw a bright spot onto the closed shutter)
        ShopShutter shutter;
        bool lookedForShutter;

        ShopShutter FindShutter()
        {
            foreach (var s in FindObjectsByType<ShopShutter>(FindObjectsSortMode.None))
            {
                Vector3 l = transform.InverseTransformPoint(s.transform.position);
                if (Mathf.Abs(l.x) < size.x * 0.5f + 1f && Mathf.Abs(l.z) < size.z * 0.5f + 1f && l.y > -1f && l.y < size.y) return s;
            }
            return null;
        }

        void Start()
        {
            if (!echo) return;
            // the room's echo (owner, 23 Nov: "reverb"): a reverb zone the size of the room. (Not `GetComponent ?? Add`: a
            // missing component is Unity's fake null in the editor, `??` kept it and every eatery threw
            // MissingComponentException there, 3 Dec)
            var zone = gameObject.GetComponent<AudioReverbZone>();
            if (!zone) zone = gameObject.AddComponent<AudioReverbZone>();
            zone.reverbPreset = AudioReverbPreset.Room;
            zone.minDistance = Mathf.Min(size.x, size.z) * 0.45f;
            zone.maxDistance = Mathf.Max(size.x, size.z) * 0.55f + 2f;
        }

        void Update()
        {
            var cam = Camera.main;
            if (!cam) return;
            Vector3 l = transform.InverseTransformPoint(cam.transform.position);
            if (Mathf.Abs(l.x) < size.x * 0.5f && Mathf.Abs(l.z) < size.z * 0.5f && l.y > -0.5f && l.y < size.y) insideFrame = Time.frameCount;
            bool near = (cam.transform.position - transform.position).sqrMagnitude < wakeDistance * wakeDistance;
            if (near && !lookedForShutter) { lookedForShutter = true; shutter = FindShutter(); }
            bool on = near && !(shutter && shutter.Down > 0.98f);
            if (on != lit && lights != null)
            {
                lit = on;
                foreach (var lt in lights) if (lt) lt.enabled = on;
            }
        }
    }
}
