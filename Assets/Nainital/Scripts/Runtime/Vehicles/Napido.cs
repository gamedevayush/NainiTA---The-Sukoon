using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Napido, the phone's ride app (owner, 29 Nov 2026: "Napido Ride App pe koisi bhi ride book krskega..pick point and drop
    /// point select krke pricing aajeygi alag alag gaadio ko..phir book krne ke baad vo gaadi aajayegi...betho..or vo chod
    /// degi..and paise cut (either UPI before or after)"). The pick-up is where he stands; the drop is a place from the list
    /// (or the mission's place). Each kind has its seats and its rate; the booked vehicle appears out of sight, drives the
    /// shortest way to the road by him (TrafficManager.CallRide) and waits; walking up to it seats him (and a story
    /// companion when there is room), then AutoRide drives him there the shortest way (the radio on R). Paid by UPI at
    /// booking or on arrival. The page: Phone "napido".
    /// </summary>
    public class Napido : MonoBehaviour
    {
        public enum Kind { Tirri, Auto, Cab, Suv }
        public enum State { None, Coming, Waiting, Riding }

        public struct Rate { public string key, en; public int seats, flag, perKm; public float kmh; }
        /// <summary>Tirri 1 seat, auto 3, cab 4, SUV 6; the flag fall and the rate a km (Rs).</summary>
        public static readonly Rate[] Rates =
        {
            new Rate { key = "Tirri (e-rickshaw)", en = "Tirri (e-rickshaw)", seats = 1, flag = 20, perKm = 10, kmh = 20f },
            new Rate { key = "Auto", en = "Auto", seats = 3, flag = 30, perKm = 15, kmh = 28f },
            new Rate { key = "Cab", en = "Cab", seats = 4, flag = 60, perKm = 22, kmh = 35f },
            new Rate { key = "SUV", en = "SUV", seats = 6, flag = 90, perKm = 30, kmh = 35f },
        };

        public static Napido Instance { get; private set; }
        public static Napido Ensure()
        {
            if (Instance) return Instance;
            var go = new GameObject("Napido");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<Napido>();
            return Instance;
        }

        public State Current { get; private set; }
        /// <summary>`go` is the ride booked (coming or waiting): nobody takes it off the road (TrafficManager).</summary>
        public static bool Holds(GameObject go) => Instance && Instance.Current != State.None && Instance.Car && Instance.Car.gameObject == go;
        public Kind Booked { get; private set; }
        public string DestName { get; private set; } = "";
        public int Fare { get; private set; }
        public bool Paid { get; private set; }
        public TrafficCar Car { get; private set; }
        Vector3 dest, pickup;
        float since;

        /// <summary>Km of road from a to b: the hills wind, a third longer than the crow flies.</summary>
        public static float Km(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b) * 1.35f / 1000f; }
        public static int FareFor(Kind k, float km) { var r = Rates[(int)k]; return Mathf.Max(r.flag, Mathf.RoundToInt((r.flag + r.perKm * km) / 5f) * 5); }
        /// <summary>Minutes on the way (its speed, the town's bends).</summary>
        public static int Minutes(Kind k, float km) => Mathf.Max(1, Mathf.RoundToInt(km / Rates[(int)k].kmh * 60f));

        /// <summary>The places the drop can be: the mission's place first (when far), the house, then the town's.</summary>
        public static List<(string key, string en, Vector3 at)> Places(Vector3 from)
        {
            var list = new List<(string, string, Vector3)>();
            var mm = MissionManager.Instance;
            var mt = mm ? mm.CurrentTarget : null;
            if (mt.HasValue && Flat(mt.Value - from) > 120f) list.Add(("Mission ki jagah", "The mission's place", mt.Value));
            if (GameState.IsDone("s0_2") && Flat(Chapter0.HouseFront - from) > 120f) list.Add(("Ghar (Zoo Road)", "Home (Zoo Road)", Chapter0.HouseFront));
            var lt = FindFirstObjectByType<LocationTracker>();
            if (lt && lt.names != null)
                foreach (var n in Town)
                    for (int i = 0; i < lt.names.Length; i++)
                        if (lt.names[i] == n && Flat(lt.centers[i] - from) > 150f) { list.Add((n, n, lt.centers[i])); break; }
            // the bus lines' stops that are not on the tracker's list (Sariyatal, Khurpatal...)
            foreach (var l in BusLines.All)
                foreach (var st in l.stops)
                {
                    if (st.edge) continue;
                    var at = new Vector3(st.at.x, 0f, st.at.y);
                    if (Flat(at - from) < 150f || list.Exists(x => x.Item1 == st.name)) continue;
                    list.Add((st.name, st.name, at));
                }
            return list;
        }

        static readonly string[] Town = { "Mallital", "Tallital", "Mall Road", "Snow View", "Naina Devi Temple", "Bara Bazar", "Sukhatal", "Ayarpatta" };

        /// <summary>Book a ride to `to`. paidNow: UPI now (refunded if it falls through). Null when booked, else why not.</summary>
        public string Book(Kind kind, Vector3 to, string name, bool paidNow, int companions = 0)
        {
            var p = PlayerController.Instance;
            if (!p) return Loc.L("Abhi nahi", "Not now");
            if (Current != State.None) return Loc.L("Ek ride pehle se booked hai", "A ride is booked already");
            if (p.CurrentMode != PlayerController.Mode.Normal) return Loc.L("Pehle gaadi se utro", "Get off the vehicle first");
            if (Rates[(int)kind].seats < 1 + companions) return Loc.L($"{Loc.T(Rates[(int)kind].key)} mein itni seat nahi", $"Not enough seats in a {Rates[(int)kind].en}");
            float km = Km(p.transform.position, to);
            int fare = FareFor(kind, km);
            if (paidNow && !GameState.TrySpend(fare)) return Loc.L($"Rs {fare} nahi hain - pahunch ke dena chuno", $"You don't have Rs {fare} - choose pay on arrival");
            var car = TrafficManager.CallRide(p.transform.position, kind);
            if (!car)
            {
                if (paidNow) GameState.AddMoney(fare);
                return Loc.L("Yahan koi gaadi nahi mil rahi - sadak ke paas jao", "No vehicle near - go nearer a road");
            }
            Booked = kind; dest = to; DestName = name; Fare = fare; Paid = paidNow; Car = car;
            pickup = p.transform.position; since = 0f;
            Current = State.Coming;
            Debug.Log($"[Nainital] napido: {kind} to {name}, Rs {fare}{(paidNow ? " (UPI)" : "")}, coming from {Vector3.Distance(car.transform.position, pickup):F0} m");
            return null;
        }

        /// <summary>Called off (before he got in): the UPI money back, the vehicle goes on its way.</summary>
        public void Cancel()
        {
            if (Current == State.None || Current == State.Riding) return;
            if (Paid) { GameState.AddMoney(Fare); GameEvents.ShowToast(Loc.L($"Ride cancel - Rs {Fare} wapas", $"Ride cancelled - Rs {Fare} refunded"), 2.5f); }
            else GameEvents.ShowToast(Loc.L("Ride cancel", "Ride cancelled"), 2f);
            if (Car) { Car.EndRoute(); Car.GoOn(); }
            Clear();
        }

        void Clear() { Current = State.None; Car = null; Paid = false; Fare = 0; DestName = ""; }

        /// <summary>Seconds till it is there (a guess from the way left at its speed).</summary>
        public float Eta => Car ? Flat(Car.transform.position - pickup) * 1.3f / Mathf.Max(4f, Car.cruise) : 0f;

        void Update()
        {
            if (Current == State.None || Current == State.Riding) return;
            var p = PlayerController.Instance;
            since += Time.deltaTime;
            if (!Car || Car.Wrecked || !p) { FellThrough(Loc.L("Driver ne ride cancel kar di", "The driver cancelled the ride")); return; }
            if (Current == State.Coming)
            {
                bool near = Flat(Car.transform.position - pickup) < 14f;
                if ((Car.Arrived || near) && Car.Speed < 1f || near && since > 4f)
                {
                    Car.StopForBoarding(180f);
                    Current = State.Waiting;
                    since = 0f;
                    GameEvents.ShowToast(Loc.L($"Napido: {Loc.T(Rates[(int)Booked].key)} pahunch gaya - gaadi ke paas jao", $"Napido: your {Rates[(int)Booked].en} is here - walk up to it"), 3.5f);
                }
                else if (since > 240f) FellThrough(Loc.L("Driver nahi pahunch paaya - ride cancel", "The driver couldn't make it - ride cancelled"));
                return;
            }
            // waiting at the kerb: he walks up and is seated (a phone has no J: walking up is enough)
            Car.StopForBoarding(5f);
            if (since > 150f) { FellThrough(Loc.L("Driver ruk ke chala gaya - ride cancel", "The driver waited and left - ride cancelled")); return; }
            if (p.CurrentMode == PlayerController.Mode.Normal && !p.Boarding && Flat(Car.transform.position - p.transform.position) < 3.8f)
            {
                var car = Car;
                if (AutoRide.StartBooked(car, dest, Fare, Paid, (ok, boarded) =>
                {
                    if (!boarded) { FellThrough(Loc.L("Ride nahi ho paayi", "The ride didn't happen")); return; }   // (the UPI money back)
                    if (ok) GameEvents.ShowToast(Loc.L($"Napido: {DestName} pahunch gaye", $"Napido: you're at {Loc.T(DestName)}"), 2.5f);
                    Clear();
                }))
                    Current = State.Riding;
            }
        }

        void FellThrough(string why)
        {
            if (Paid) { GameState.AddMoney(Fare); why += Loc.L($" (Rs {Fare} wapas)", $" (Rs {Fare} refunded)"); }
            GameEvents.ShowToast(why, 3f);
            if (Car) { Car.EndRoute(); Car.GoOn(); }
            Clear();
        }

        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }
    }
}
