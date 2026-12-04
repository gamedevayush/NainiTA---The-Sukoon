using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// What a story mission lets the player do (owner, 29 Nov 2026: "jab tak is intro mission me hai..tbtk driving, maarna..
    /// even NPC bnd krdo..area utna hi rkho jitne me kaam hai..basically player sirf marker tk hi jaa paaye" and "ye hmesha
    /// yaad rkhna ki kis mission me kitna restrict krna hai"). A mission sets the rules when it begins and clears them when
    /// it ends (Chapter0); each system reads them:
    ///  - NoVehicles: PlayerController.BoardVehicle / BoardBike say no;
    ///  - NoCombat: GameInput reads no attack / kick / block;
    ///  - NoCrowd: the people, traffic, animals, police, incidents and buses are switched off (their managers hold them);
    ///  - KeepFed: hunger stays full (no hunger vignette in the intro);
    ///  - Corridor: the player keeps within `width` of a path (the way to the marker); past it he is put back with a word.
    /// </summary>
    public static class StoryRules
    {
        public static bool NoVehicles, NoCombat, NoCrowd, KeepFed;
        /// <summary>A ride the story offers (Uncle's bike) is allowed though vehicles are off.</summary>
        public static bool AllowRide;
        /// <summary>A skip is offered (Uncle's ride): Esc is held to skip, so it must not open the pause menu.</summary>
        public static bool SkipOffered;
        public static readonly List<Vector3> Corridor = new List<Vector3>();
        public static float CorridorWidth = 7f;
        /// <summary>Story missions after the prologue (4 Dec 2026 audit, owner: "saare restrictions ... check krna hai"):
        /// OnFoot = walking with company (no vehicle at all: they walk); OnlyAllowed = a story drive (only `Allowed`, the
        /// mission's own car / scooty: the others get into that one); FedFloor = hunger kept at or above this (no hunger
        /// blur in a scene; 0 = off).</summary>
        public static bool OnFoot, OnlyAllowed;
        public static float FedFloor;
        public static bool Any => NoVehicles || NoCombat || NoCrowd || KeepFed || OnFoot || OnlyAllowed || FedFloor > 0f || Corridor.Count > 1;

        // ------------------------------------------------------------------ the driving licence (Chapter 1)
        // Owner, 29 Nov 2026 ("DL tak gaadi band"): once the prologue is over he may not drive a car (an auto, a tirri, a
        // bus) before he passes the car test (1.4), nor ride a bike / scooty before the scooty test (1.5). As a passenger
        // (a bus, a boat, an auto with J) he goes anywhere.
        public const string DlCar = "dl_car", DlBike = "dl_bike";
        /// <summary>The one vehicle the story lets him drive though the rules say no (the test car, the test scooty).</summary>
        public static GameObject Allowed;
        /// <summary>Tests: drive anything.</summary>
        public static bool IgnoreDL;
        /// <summary>Dev mode's "drive anything" (DevPanel): no licence and no story lock on vehicles.</summary>
        public static bool DevDrive;
        static float refusedAt;

        /// <summary>He wants to drive `v` (a two-wheeler or not): true = refused, and a word says why.</summary>
        public static bool Refuse(GameObject v, bool twoWheeler)
        {
            if (DevDrive) return false;
            if (Allowed && v && (v == Allowed || v.transform.IsChildOf(Allowed.transform) || Allowed.transform.IsChildOf(v.transform))) return false;
            string why = null;
            if (NoVehicles) why = Loc.L("Abhi gaadi nahi - pehle ye kaam", "No driving yet - finish this first");
            else if (OnFoot) why = Loc.L("Saath mein paidal chal rahe hain - abhi gaadi nahi", "You are walking together - no vehicle now");
            else if (OnlyAllowed && Allowed) why = Loc.L("Mission ki gaadi wahi hai - nishaan dekho", "The mission's vehicle is the marked one");
            else if (!IgnoreDL && GameState.IsDone("s0_2"))
            {
                if (!twoWheeler && !StoryFlags.Has(DlCar))
                    why = Loc.L("Bina DL gaadi nahi - pehle licence banwao (ARTO, Tallital)", "No driving without a licence - get one first (ARTO, Tallital)");
                else if (twoWheeler && !StoryFlags.Has(DlBike))
                    why = StoryFlags.Has(DlCar) ? Loc.L("Scooty ka test abhi baaki hai - tab tak scooty nahi", "The scooty test is still to come - no riding till then")
                                                : Loc.L("Bina DL scooty nahi - pehle licence banwao (ARTO, Tallital)", "No riding without a licence - get one first (ARTO, Tallital)");
            }
            if (why == null) return false;
            if (Time.unscaledTime > refusedAt) { refusedAt = Time.unscaledTime + 1.5f; GameEvents.ShowToast(why, 2.5f); }
            return true;
        }

        /// <summary>The intro's rules: walking only, nobody about, fed, along `path` (empty: anywhere).</summary>
        public static void Intro(IList<Vector3> path, float width)
        {
            NoVehicles = NoCombat = NoCrowd = KeepFed = true;
            Corridor.Clear();
            if (path != null) Corridor.AddRange(path);
            CorridorWidth = width;
            Apply();
        }

        /// <summary>Only the way (a new corridor; the other rules as they are).</summary>
        public static void Way(IList<Vector3> path, float width)
        {
            Corridor.Clear();
            if (path != null) Corridor.AddRange(path);
            CorridorWidth = width;
            Apply();
        }

        public static void Clear()
        {
            NoVehicles = NoCombat = NoCrowd = KeepFed = false;
            AllowRide = SkipOffered = false;
            OnFoot = OnlyAllowed = false; FedFloor = 0f;
            Corridor.Clear();
            Apply();
        }

        static readonly System.Type[] CrowdTypes = { typeof(PedestrianManager), typeof(TrafficManager), typeof(AnimalManager),
                                                      typeof(PoliceManager), typeof(IncidentManager), typeof(BusService) };
        static readonly List<GameObject> switchedOff = new List<GameObject>();

        public static void Apply()
        {
            if (NoCrowd)
            {
                foreach (var t in CrowdTypes)
                    foreach (var o in Object.FindObjectsByType(t, FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                        if (o is Component c && c.gameObject.activeSelf) { c.gameObject.SetActive(false); switchedOff.Add(c.gameObject); }
            }
            else
            {
                foreach (var g in switchedOff) if (g) g.SetActive(true);
                switchedOff.Clear();
            }
            if (Any) Runner.Ensure();
        }

        /// <summary>Keeps the corridor and the hunger, each frame.</summary>
        class Runner : MonoBehaviour
        {
            static Runner inst;
            float toastAt, fedAt;

            public static void Ensure()
            {
                if (inst) return;
                var go = new GameObject("Story Rules");
                DontDestroyOnLoad(go);
                inst = go.AddComponent<Runner>();
            }

            void Update()
            {
                if (!Any) return;
                if (KeepFed && Time.time > fedAt) { fedAt = Time.time + 5f; if (PlayerStats.Hunger01 < 0.99f) PlayerStats.DebugHunger(1f); }
                else if (FedFloor > 0f && Time.time > fedAt) { fedAt = Time.time + 5f; if (PlayerStats.Hunger01 < FedFloor) PlayerStats.DebugHunger(FedFloor); }
                var p = PlayerController.Instance;
                if (Corridor.Count < 2 || !p || GameInput.StoryLock || p.CurrentMode != PlayerController.Mode.Normal) return;
                Vector3 pos = p.transform.position;
                Vector3 best = pos; float bd = float.MaxValue;
                for (int i = 0; i + 1 < Corridor.Count; i++)
                {
                    Vector3 a = Corridor[i], b = Corridor[i + 1], ab = b - a; ab.y = 0f;
                    Vector3 ap = pos - a; ap.y = 0f;
                    float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                    Vector3 c = a + ab * t;
                    float d = new Vector2(pos.x - c.x, pos.z - c.z).magnitude;
                    if (d < bd) { bd = d; best = c; }
                }
                if (bd <= CorridorWidth) return;
                // back to the edge of the way
                Vector3 off = pos - best; off.y = 0f;
                Vector3 to = best + off.normalized * (CorridorWidth - 0.3f);
                to.y = pos.y;
                var cc = p.GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                p.transform.position = to;
                if (cc) cc.enabled = true;
                if (Time.time > toastAt) { toastAt = Time.time + 4f; GameEvents.ShowToast(Loc.L("Abhi bas nishaan ki taraf chalo", "Just head to the marker for now"), 2f); }
            }
        }
    }
}
