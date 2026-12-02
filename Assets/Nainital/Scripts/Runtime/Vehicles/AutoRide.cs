using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// A ride as a passenger in an auto or the tirri e-rickshaw (owner, 29 Nov 2026: "hotel door ho to tirri ya auto me
    /// bethne ka option dedo... tirri chlaane ka E dedo..or bhethne ka J... mission me drive bnd hai..but waise normally
    /// dono enabled rhenge"): E takes the wheel (TrafficCarEntry, off in a mission / before the DL: StoryRules), J by one
    /// rides it. Where to: the mission's target when there is one, else one of four places to pick. The fare (Rs 30 +
    /// Rs 15 a km) is paid on arrival; J on the way gets him off where it stops. A story companion (the tourist he takes to
    /// a hotel: `Companion`) gets in and out with him. The traffic driver keeps driving (TrafficCar.FollowRoute on the
    /// roads' planner) and goes back to his lane after.
    /// </summary>
    public class AutoRide : MonoBehaviour
    {
        public static AutoRide Instance { get; private set; }
        /// <summary>The player rides in a hired auto now.</summary>
        public static bool Riding => Instance && Instance.car;
        /// <summary>He rides in `go` (TrafficManager must not take it away).</summary>
        public static bool Carries(GameObject go) => Riding && go && Instance.car.gameObject == go;
        /// <summary>Someone who comes along (a story's tourist), and their rig; null: alone.</summary>
        public static GameObject Companion;
        public static HumanoidRig CompanionRig;
        /// <summary>The companion is sitting in the auto now (their walker waits).</summary>
        public static bool CompanionSeated { get; private set; }
        /// <summary>Called when he arrives (the place, the fare paid).</summary>
        public static event System.Action<Vector3, int> Arrived;

        TrafficCar car;
        VehicleParts vp;
        int seat = -1, compSeat = -1, fare;
        bool busy, leave, prepaid;
        float hintAt, callHintAt;
        System.Action<bool, bool> bookedDone;   // (arrived, got in at all)
        static readonly string[] Places = { "Mallital", "Tallital", "Mall Road", "Snow View" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance) return;
            var go = new GameObject("Auto ride");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AutoRide>();
        }

        public static bool IsAuto(TrafficCar t)
        {
            if (!t) return false;
            var vi = t.GetComponent<VehicleInfo>();
            string m = vi ? vi.model ?? "" : "";
            return m.StartsWith("tirri") || m.StartsWith("tuktuk");
        }

        /// <summary>The nearest auto / tirri within r that can take him (a free back seat, not wrecked).</summary>
        public static TrafficCar Nearest(Vector3 p, float r)
        {
            TrafficCar best = null; float bd = r * r;
            foreach (var t in FindObjectsByType<TrafficCar>(FindObjectsSortMode.None))
            {
                if (!IsAuto(t) || t.Wrecked) continue;
                var v = t.GetComponent<VehicleParts>();
                if (!v || !v.HasSetup || v.FreePassengerSeat() < 0) continue;
                float d = (t.transform.position - p).sqrMagnitude;
                if (d < bd) { bd = d; best = t; }
            }
            return best;
        }

        void Update()
        {
            var p = PlayerController.Instance;
            if (!p || busy) return;
            if (car)
            {
                if (GameInput.RidePressed) leave = true;
                return;
            }
            if (p.CurrentMode != PlayerController.Mode.Normal || p.Boarding || GameInput.StoryLock || GameInput.UiBlocking) return;
            var t = Nearest(p.transform.position, 6f);
            if (t && t.Speed < 3f) GameInput.AskRide();   // the phone's Sawari button
            if (t && Time.time > hintAt && t.Speed < 3f)
            {
                hintAt = Time.time + 20f;
                GameEvents.ShowToast(GameInput.TouchUI ? Loc.L("Sawari button - auto mein baitho", "Sawari button - ride in the auto")
                                                       : Loc.L("J - auto mein baitho (sawari)", "J - ride in the auto"), 2.5f);
            }
            if (GameInput.RidePressed && t) StartCoroutine(Hire(p, t));
            else if (!t && Time.time > callHintAt && FarTarget(p) && (!Napido.Instance || Napido.Instance.Current == Napido.State.None))
            {
                // a far mission place on foot: book a ride (owner, 29 Nov 2026: no hard-coded autos - "book krstke hain ka
                // suggestion aayega")
                callHintAt = Time.time + 75f;
                GameEvents.ShowToast((GameInput.TouchUI ? Loc.L("Door hai - phone kholo, Napido se ride book karo", "It's far - open the phone and book a ride on Napido")
                                                       : Loc.L("Door hai - phone (T) pe Napido se ride book karo", "It's far - book a ride on Napido (phone: T)")), 3.5f);
            }
        }

        static bool FarTarget(PlayerController p)
        {
            var mm = MissionManager.Instance;
            var mt = mm ? mm.CurrentTarget : null;
            return mt.HasValue && Flat(mt.Value - p.transform.position) > 200f;
        }

        /// <summary>A Napido ride: he gets into `t` (it waits at the kerb), it takes him to `dest`; the fare is paid
        /// already (UPI on booking) or on arrival. `done(true)` when he got there, false when it fell through.</summary>
        public static bool StartBooked(TrafficCar t, Vector3 dest, int fare, bool paidAlready, System.Action<bool, bool> done)
        {
            var p = PlayerController.Instance;
            if (!Instance || !p || !t || Instance.busy || Instance.car) return false;
            Instance.bookedDone = done;
            Instance.StartCoroutine(Instance.Hire(p, t, dest, fare, paidAlready));
            return true;
        }

        IEnumerator Hire(PlayerController p, TrafficCar t, Vector3? booked = null, int bookedFare = -1, bool paidAlready = false)
        {
            busy = true;
            bool arrived = false, boarded = false;
            prepaid = paidAlready;
            try
            {
                // where to
                Vector3? dest = booked;
                var mm = MissionManager.Instance;
                var mt = mm ? mm.CurrentTarget : null;
                if (!dest.HasValue && mt.HasValue && Flat(mt.Value - p.transform.position) > 60f) dest = mt;
                if (!dest.HasValue)
                {
                    var lt = FindFirstObjectByType<LocationTracker>();
                    var names = new List<string>(); var at = new List<Vector3>();
                    if (lt && lt.names != null)
                        foreach (var n in Places)
                            for (int i = 0; i < lt.names.Length; i++)
                                if (lt.names[i] == n && Flat(lt.centers[i] - p.transform.position) > 150f) { names.Add(Loc.T(n)); at.Add(lt.centers[i]); break; }
                    if (names.Count == 0) { GameEvents.ShowToast(Loc.L("Auto: kahan jaana hai? Naksha pe nishaan lagao", "Auto: where to? Mark the map"), 2.5f); yield break; }
                    t.StopForBoarding(12f);
                    int got = -1;
                    GameInput.UiBlocking = true;
                    yield return StoryUI.Ensure().Choose(names, i => got = i, 0f, 0, Loc.L("Kahan chalein?", "Where to?"));
                    GameInput.UiBlocking = false;
                    if (got < 0 || got >= at.Count) yield break;
                    dest = at[got];
                }
                // the roads there, and what it costs
                var net = t.net;
                if (!net || !FindRoad(net, dest.Value, out int gr, out int gi, out Vector3 goal)) { GameEvents.ShowToast(Loc.L("Auto: wahan ka rasta nahi mila", "Auto: no road there"), 2f); yield break; }
                var steps = RoadPlanner.Plan(net, t.Road, t.Idx, gr, gi, 0);
                if (steps == null || steps.Count == 0) { GameEvents.ShowToast(Loc.L("Auto: wahan ka rasta nahi mila", "Auto: no road there"), 2f); yield break; }
                float km = Flat(goal - t.transform.position) * 1.35f / 1000f;   // (the roads wind: a third longer than the crow flies)
                fare = bookedFare >= 0 ? bookedFare : Mathf.Max(30, Mathf.RoundToInt((30f + 15f * km) / 5f) * 5);
                if (!prepaid && GameState.Money < fare && mm && mm.Active != null && mm.Active.story) fare = Mathf.Max(0, GameState.Money);   // the story never strands him for a fare
                if (!prepaid && GameState.Money < fare) { GameEvents.ShowToast(Loc.L($"Kiraya Rs {fare} - itne paise nahi hain", $"Fare Rs {fare} - not enough money"), 2.5f); yield break; }
                // it pulls up, he gets in at the back (his companion too)
                t.StopForBoarding(15f);
                for (float w = 0f; w < 6f && t.Speed > 0.5f; w += Time.deltaTime) yield return null;
                vp = t.GetComponent<VehicleParts>();
                seat = vp ? vp.FreePassengerSeat() : -1;
                if (seat < 0) { GameEvents.ShowToast(Loc.L("Auto bhara hai", "The auto is full"), 1.6f); t.GoOn(); yield break; }
                if (Companion && Companion.activeInHierarchy)
                {
                    // two seats or none: his companion is never left on the kerb (29 Nov 2026)
                    int free = 0;
                    for (int i = 1; i < vp.SeatCount; i++) if (vp.IsFree(i)) free++;
                    if (free < 2) { GameEvents.ShowToast(Loc.L("Isme do log nahi baith sakte - badi gaadi lo", "No room for two here - take a bigger one"), 2.5f); t.GoOn(); yield break; }
                }
                p.BoardPassenger(vp, seat);
                for (float w = 0f; w < 8f && (p.Boarding || p.CurrentMode != PlayerController.Mode.Mount); w += Time.deltaTime) yield return null;
                if (p.CurrentMode != PlayerController.Mode.Mount) { t.GoOn(); yield break; }
                if (Companion && Companion.activeInHierarchy)
                {
                    compSeat = vp.FreePassengerSeat();
                    if (compSeat >= 0) { vp.Sit(Companion.transform, CompanionRig, compSeat); CompanionSeated = true; }
                }
                car = t;
                boarded = true;
                leave = false;
                if (GameInput.TouchUI)
                    GameEvents.ShowToast(prepaid ? Loc.L("Sawari shuru - UPI se paid. Radio button: gaane, Utro: beech mein utro", "Ride on - paid by UPI. Radio: next station, Utro: get off on the way")
                                                 : Loc.L($"Sawari: Rs {fare} - Radio button: gaane, Utro: beech mein utro", $"Ride: Rs {fare} - Radio: next station, Utro: get off on the way"), 3f);
                else
                GameEvents.ShowToast(prepaid ? Loc.L("Sawari shuru - UPI se paid. R: radio, J: beech mein utro", "Ride on - paid by UPI. R: radio, J: get off on the way")
                                             : Loc.L($"Sawari: Rs {fare} - R: radio, J: beech mein utro", $"Ride: Rs {fare} - R: radio, J: get off on the way"), 3f);
                t.FollowRoute(steps, goal);
                t.GoOn();
                busy = false;
                // on the way
                float ride = 0f;
                while (car && !car.Wrecked && p.CurrentMode == PlayerController.Mode.Mount && !(car.Arrived && car.Speed < 0.5f) && !leave && ride < 600f)
                {
                    ride += Time.deltaTime;
                    yield return null;
                }
                busy = true;
                arrived = car && !leave && car.Arrived;
                if (car && leave) { car.StopForBoarding(6f); for (float w = 0f; w < 5f && car.Speed > 0.5f; w += Time.deltaTime) yield return null; }
                GetOff(p);
            }
            finally
            {
                busy = false; GameInput.UiBlocking = false; prepaid = false;
                var d = bookedDone; bookedDone = null;
                d?.Invoke(arrived, boarded);
            }
        }

        void GetOff(PlayerController p)
        {
            var t = car;
            car = null;
            hintAt = Time.time + 20f;   // no "J - ride in the auto" for the one he has just got out of
            if (!t) return;
            Vector3 at = vp ? vp.WayOut(seat, out _) : t.transform.position - t.transform.right * 1.6f;
            if (p && p.CurrentMode == PlayerController.Mode.Mount) p.AlightPassenger(vp, at);
            if (Companion && CompanionSeated && vp)
            {
                vp.Leave(Companion.transform);
                Companion.transform.SetParent(null, true);
                Vector3 c = compSeat >= 0 ? vp.WayOut(compSeat, out _) : at + t.transform.forward * 0.8f;
                // both back seats of an auto get out on the same side: the companion a step behind him, not in him
                // (29 Nov 2026: they stood one inside the other)
                if (Flat(c - at) < 0.9f) c = at - Vector3.ProjectOnPlane(t.transform.forward, Vector3.up).normalized * 1.0f;
                Companion.transform.position = StoryWalker.Ground(c + Vector3.up * 1.5f);
                Companion.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(-t.transform.right, Vector3.up));
            }
            CompanionSeated = false;
            // the fare (on the way: the part ridden - at least the flag fall)
            int paid = prepaid ? 0 : Mathf.Min(fare, GameState.Money);
            if (paid > 0) GameState.TrySpend(paid);
            GameEvents.ShowToast(prepaid ? Loc.L("Pahunch gaye - kiraya UPI se pehle hi diya tha", "There - the fare was paid by UPI")
                                         : Loc.L($"Kiraya diya: Rs {paid}", $"Fare paid: Rs {paid}"), 2.2f);
            t.EndRoute();
            t.StopForBoarding(3f);
            Arrived?.Invoke(at, paid);
            seat = compSeat = -1;
        }

        /// <summary>The road point nearest `p` (for the planner) within 120 m.</summary>
        public static bool FindRoad(RoadNetwork net, Vector3 p, out int road, out int idx, out Vector3 at)
        {
            road = idx = -1; at = p;
            float bd = 120f * 120f;
            for (int r = 0; r < net.roads.Length; r++)
            {
                var pts = net.roads[r].pts;
                if (pts == null) continue;
                for (int i = 0; i < pts.Length; i++)
                {
                    float d = (pts[i].x - p.x) * (pts[i].x - p.x) + (pts[i].z - p.z) * (pts[i].z - p.z);
                    if (d < bd) { bd = d; road = r; idx = i; at = pts[i]; }
                }
            }
            return road >= 0;
        }

        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }
    }
}
