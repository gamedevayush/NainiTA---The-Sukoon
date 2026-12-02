using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Chapter 2 - Learn the City (the bible's section B; design: docs/STORY.md "2.1 Sightseeing Rounds", 29 Nov 2026).
    ///   2.1 Sightseeing Rounds - Sharma ji gives Nikhil the hotel's taxi (once, low on petrol: the pump first); Mrs. Bansal
    ///       waits at the Mallital boat point and picks the 6-point (Rs 1,200) or the 12-point (Rs 2,200) package; at every
    ///       point the car stops, she gets out, says her line, gets back in; then back to the boat point and paid: less
    ///       Rs 100 a knock, Rs 300 over the time; the car wrecked = fail. Lines: Tools/story/scenes/c2_tour.json.
    /// </summary>
    public static class Chapter2
    {
        struct Point { public string key, en, line; public Vector3 at; }

        static readonly Point[] City =
        {
            new Point { key = "Naina Devi Temple", en = "Naina Devi Temple", line = "p_naina", at = new Vector3(-56f, 0f, -154f) },
            new Point { key = "Snow View", en = "Snow View", line = "p_snow", at = new Vector3(706f, 0f, 582f) },
            new Point { key = "Tiffin Top", en = "Tiffin Top", line = "p_tiffin", at = new Vector3(-431f, 0f, -762f) },
            new Point { key = "Raj Bhavan", en = "Raj Bhavan", line = "p_raj", at = new Vector3(188f, 0f, -1815f) },
            new Point { key = "Nainital Zoo", en = "Nainital Zoo", line = "p_zoo", at = new Vector3(1232f, 0f, -1074f) },
            new Point { key = "Tower 360", en = "Tower 360", line = "p_tower", at = new Vector3(550f, 0f, 593f) },
        };
        static readonly Point[] Far =
        {
            new Point { key = "Eco Cave Garden", en = "Eco Cave Garden", line = "p_eco", at = new Vector3(-937f, 0f, 182f) },
            new Point { key = "Lovers Point", en = "Lovers Point", line = "p_lovers", at = new Vector3(-1424f, 0f, -378f) },
            new Point { key = "Land's End", en = "Land's End", line = "p_lands", at = new Vector3(-1576f, 0f, -1082f) },
            new Point { key = "Khurpatal View Point", en = "Khurpatal View Point", line = "p_khview", at = new Vector3(-1853f, 0f, -1150f) },
            new Point { key = "Sariyatal", en = "Sariyatal", line = "p_sariya", at = new Vector3(-2336f, 0f, -1225f) },
            new Point { key = "Khurpatal", en = "Khurpatal", line = "p_khur", at = new Vector3(-2591f, 0f, -1975f) },
        };

        /// <summary>The Mallital boat point's road: where Mrs. Bansal waits and where the tour ends.</summary>
        public static readonly Vector3 Pickup = new Vector3(51f, 0f, 37f);
        const int Pay6 = 1200, Pay12 = 2200, PerKnock = 100, LatePenalty = 300;
        const float Time6 = 12f * 60f, Time12 = 25f * 60f;
        const string File = "c2_tour";

        static PlayerController P => PlayerController.Instance;
        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }
        static Vector3 G(Vector3 p) => StoryWalker.Ground(p + Vector3.up * 1.5f);

        // ------------------------------------------------------------------ stops on the road
        /// <summary>Where the car stops for a place and where its passenger stands.</summary>
        public struct RoadStop { public Vector3 road, kerb, along; public bool ok; }

        /// <summary>The stop for a place (owner, 2 Dec 2026: "cab ya ride mission me customer ko road pe rkho..naina devi ya
        /// kisi bhi spot ke andr gaadi leke thodi na jayenge...nearest road se uthe vo"): the drivable road's point nearest
        /// the place (RoadRoute over the place's GROUND height - with y = 0 a hill place found no road, or only the lowest,
        /// and the stop fell inside the place itself), and the kerb on the place's side of it; the other kerb when that
        /// side drops away or climbs (a valley road, a wall), else the road's own edge.</summary>
        public static RoadStop StopFor(Vector3 place)
        {
            Vector3 gp = G(place);
            var r = new RoadStop { road = gp, kerb = gp, along = Vector3.forward };
            if (!RoadRoute.ReadyAny()) return r;
            int k = RoadRoute.Nearest(gp, 600f);
            if (k < 0) return r;
            Vector3 rp = RoadRoute.Pos(k), dir = RoadRoute.Heading(k);
            Vector3 left = new Vector3(-dir.z, 0f, dir.x);
            float half = RoadRoute.Width(k) * 0.5f;
            Vector3 to = gp - rp; to.y = 0f;
            float side = to.magnitude < half || Vector3.Dot(to, left) >= 0f ? 1f : -1f;   // on the road itself: the left kerb
            Vector3 kerb = rp + left * side * Mathf.Max(0.5f, half - 0.6f);
            foreach (float sd in new[] { side, -side })
            {
                Vector3 c = rp + left * sd * (half + 1.1f);
                if (Physics.Raycast(c + Vector3.up * 2f, Vector3.down, out var hit, 6f, StoryWalker.GroundMask, QueryTriggerInteraction.Ignore)
                    && Mathf.Abs(hit.point.y - rp.y) < 1.2f)
                { kerb = hit.point; break; }
            }
            r.road = rp; r.kerb = kerb; r.along = dir; r.ok = true;
            return r;
        }

        static RoadStop pickStop;
        /// <summary>The pick-up's stop: the road nearest the boat point (the boat point itself is ~80 m from any road).</summary>
        static RoadStop PickStop()
        {
            if (!pickStop.ok) pickStop = StopFor(Pickup);
            return pickStop;
        }

        static readonly Dictionary<string, RoadStop> stops = new Dictionary<string, RoadStop>();
        static RoadStop StopOf(Point pt)
        {
            if (stops.TryGetValue(pt.key, out var s) && s.ok) return s;
            s = StopFor(pt.at);
            stops[pt.key] = s;
            if (s.ok) Debug.Log($"[Nainital] chapter 2: stop for {pt.key}: road {s.road:F1}, kerb {s.kerb:F1}, {Flat(s.road - G(pt.at)):F0} m from the place");
            return s;
        }

        public static void Build(List<Mission> list)
        {
            list.Add(Sightseeing());
        }

        // ------------------------------------------------------------------ 2.1 Sightseeing Rounds
        static GameObject car;
        static StoryNpc tourist;
        static int tourSeat = -1, knocks;
        static bool twelve;
        static float started;
        static readonly List<Point> left = new List<Point>();

        static Mission Sightseeing()
        {
            var m = new Mission
            {
                id = "s2_1", title = "Sightseeing Rounds", story = true, reward = 0, giver = G(Chapter1.SharmaSpot + Chapter1.Hotels[1].outDir * 1.6f),
                intro = "Sharma ji ki gaadi: tourists ko Nainital ghumao",
                passNote = "Tour poora hua",
            };
            m.canBegin = step => StoryFlags.Has(StoryRules.DlCar) || GameState.IsDone("s1_4") ? null : Loc.L("Pehle car ka licence chahiye", "You need the car licence first");
            m.onBegin = step => { StoryRules.NoCombat = true; StoryRules.Apply(); VehicleDamage.Knocked += Knocked; };
            m.onEnd = ok =>
            {
                VehicleDamage.Knocked -= Knocked;
                StoryRules.NoCombat = false; StoryRules.Allowed = null; StoryRules.Apply();
                if (tourist) { if (car) { var vp = car.GetComponentInChildren<VehicleParts>(); if (vp) vp.Leave(tourist.transform); } StoryNpc.Remove("bansal"); }
                tourist = null; tourSeat = -1;
                Minimap.FixedRoute = null;
                if (!ok && car) { UnityEngine.Object.Destroy(car); car = null; }   // passed: the car stays his to use
            };
            m.steps.Add(new HookStep("", () => Chapter1.Talk(SharmaScene(), StoryNpc.Get("sharma"), 1.8f)) { checkpoint = true });
            m.steps.Add(new WhenStep("Hotel ki gaadi mein baitho", () => P && car && P.CurrentMode == PlayerController.Mode.Vehicle && P.Car && P.Car.gameObject == car,
                () => car ? car.transform.position : (Vector3?)null, begin: SpawnCar));
            m.steps.Add(new CoStep("Petrol bharwao (pump)", Fuel, NearestPump));
            m.steps.Add(new CoStep("Mallital boat point pe Mrs. Bansal ko lo", Meet, () => PickStop().road) { checkpoint = true });
            // the marker and the GPS go to the road's stop, never into the place (2 Dec 2026)
            var tour = new CoStep("Tour", Tour, () => left.Count > 0 ? StopOf(left[0]).road : (Vector3?)null);
            tour.progress = () => Loc.L($"(Jagah {Total - left.Count + 1}/{Total})  Takkar: {knocks}", $"(Stop {Total - left.Count + 1}/{Total})  Knocks: {knocks}");
            tour.progress01 = () => Total > 0 ? (Total - left.Count) / (float)Total : 0f;
            m.steps.Add(tour);
            m.steps.Add(new CoStep("Mrs. Bansal ko wapas boat point chhodo", st => Back(st, m), () => PickStop().road));
            return m;
        }

        static int Total => twelve ? City.Length + Far.Length : City.Length;

        static Chapter1.Scene SharmaScene()
        {
            var t = new Chapter1.Scene(File, "c2_1_sharma", 1.8f);
            t.Open("sharma", "Hotel Jheel Darshan", "Hotel Jheel Darshan");
            t.Say("s2_1").Say("s2_2").Say("nik_s2").Say("s2_3").Say("s2_4");
            return t.Close();
        }

        /// <summary>The hotel's taxi at the road by the hotel, facing along it, 5 L in the tank.</summary>
        static void SpawnCar()
        {
            if (car) return;
            Vector3 at = G(Chapter1.SharmaSpot), dir = Vector3.forward;
            if (RoadRoute.ReadyAny())
            {
                int k = RoadRoute.Nearest(at, 60f);
                if (k >= 0) { dir = RoadRoute.Heading(k); dir.y = 0f; dir.Normalize(); at = RoadRoute.Pos(k) + new Vector3(-dir.z, 0f, dir.x) * 2.2f; }
            }
            var lib = VehicleLibrary.Instance;
            int model = lib ? lib.Pick(CarType.Taxi, 0.3f) : -1;
            car = VehicleFactory.Create(CarType.Taxi, Px.CarWhite, PoliceManager.Mat, true, "Story: tour car", model);
            int mask = ~((1 << VehicleFactory.VehicleLayer) | (1 << 8) | (1 << 9));
            if (Physics.Raycast(at + Vector3.up * 6f, Vector3.down, out var hit, 12f, mask, QueryTriggerInteraction.Ignore)) at = hit.point;
            car.transform.SetPositionAndRotation(at + Vector3.up * 0.05f, Quaternion.LookRotation(dir));
            Physics.SyncTransforms();
            var dmg = car.GetComponent<VehicleDamage>();
            if (dmg) dmg.graceUntil = Time.time + 4f;
            var fuel = VehicleFuel.For(car.transform);
            if (fuel) fuel.litres = Mathf.Min(fuel.capacity, 5f);
            StoryRules.Allowed = car;
            Debug.Log($"[Nainital] chapter 2: the tour car at {at:F1}");
        }

        static void Knocked(VehicleDamage d, float dv, Vector3 at)
        {
            if (!car || !d || d.gameObject != car) return;
            knocks++;
            GameEvents.ShowToast(Loc.L($"Takkar! ({knocks}) - Rs {PerKnock} kam milenge", $"Knock! ({knocks}) - Rs {PerKnock} less"), 2f);
        }

        static Vector3? NearestPump()
        {
            Vector3 from = P ? P.transform.position : Vector3.zero;
            FuelStation best = null; float bd = float.MaxValue;
            foreach (var f in FuelStation.All) { if (!f) continue; float d = Flat(f.transform.position - from); if (d < bd) { bd = d; best = f; } }
            return best ? best.transform.position : (Vector3?)null;
        }

        /// <summary>Petrol for the tour: done when the tank is over 60% (it starts at 5 L: the pump is part of the job).</summary>
        static IEnumerator Fuel(CoStep st)
        {
            while (true)
            {
                if (!car) { st.fail = "Gaadi nahi rahi"; yield break; }
                var f = VehicleFuel.For(car.transform);
                if (!f || f.electric || f.Fraction >= 0.6f) yield break;
                st.progress01 = () => f ? f.Fraction / 0.6f : 0f;
                yield return null;
            }
        }

        /// <summary>At the boat point: she comes to the car, picks the package (talk from the car, no walking about), gets in.</summary>
        static IEnumerator Meet(CoStep st)
        {
            // she waits on the kerb of the road nearest the boat point, facing the road (2 Dec 2026)
            var ps = PickStop();
            tourist = StoryNpc.Get("bansal");
            if (!tourist) tourist = Chapter1.Spawn(File, "bansal", "f_mummy", true, false, ps.kerb, Vector3.ProjectOnPlane(ps.road - ps.kerb, Vector3.up));
            while (true)
            {
                if (!car) { st.fail = "Gaadi nahi rahi"; yield break; }
                var cc = car.GetComponent<CarController>();
                bool there = Flat(car.transform.position - ps.road) < 14f && cc && cc.Speed < 1f && P && P.Car == cc;
                if (there) break;
                yield return null;
            }
            tourist.Mark(null);
            // she walks to the car's side; then the talk through the window
            bool at = false;
            Vector3 side = car.transform.position - car.transform.right * 2.0f;
            tourist.WalkTo(G(side), () => at = true);
            for (float w = 0f; w < 6f && !at; w += Time.deltaTime) yield return null;
            yield return StoryVoice.Say(File, "b_ask", tourist.gameObject);
            int got = -1;
            GameInput.UiBlocking = true;
            yield return StoryUI.Ensure().Choose(new[]
            {
                Loc.L($"Chhe jagah - Rs {Pay6} (shehar)", $"Six places - Rs {Pay6} (the town)"),
                Loc.L($"Baarah jagah - Rs {Pay12} (shehar + Khurpatal)", $"Twelve places - Rs {Pay12} (town + Khurpatal)"),
            }, k => got = k, 20f, 0, Loc.L("Package chuno", "Pick the package"));
            GameInput.UiBlocking = false;
            twelve = got == 1;
            yield return StoryVoice.Say(File, twelve ? "b_12" : "b_6", tourist.gameObject);
            // in at the back
            var vp = car.GetComponentInChildren<VehicleParts>();
            tourSeat = -1;
            if (vp && vp.HasSetup)
            {
                int best = -1; float z = float.MaxValue;
                for (int i = 1; i < vp.SeatCount; i++) if (vp.IsFree(i) && vp.SeatLocal(i).z < z) { z = vp.SeatLocal(i).z; best = i; }
                tourSeat = best;
            }
            if (tourSeat > 0) { tourist.enabled = false; vp.Sit(tourist.transform, tourist.rig, tourSeat); }
            yield return StoryVoice.Say(File, "b_go", tourist.gameObject);
            left.Clear();
            left.AddRange(City);
            if (twelve) left.AddRange(Far);
            knocks = 0;
            started = Time.time;
            SortLeft();
        }

        /// <summary>The nearest point first (the GPS takes him there).</summary>
        static void SortLeft()
        {
            Vector3 from = car ? car.transform.position : PickStop().road;
            left.Sort((a, b) => Flat(StopOf(a).road - from).CompareTo(Flat(StopOf(b).road - from)));
        }

        static IEnumerator Tour(CoStep st)
        {
            while (left.Count > 0)
            {
                if (!car) { st.fail = "Gaadi nahi rahi"; yield break; }
                var dmg = car.GetComponent<VehicleDamage>();
                if (dmg && dmg.Wrecked) { st.fail = "Gaadi toot gayi - tour fail"; yield break; }
                var cc = car.GetComponent<CarController>();
                var pt = left[0];
                Vector3 stop = StopOf(pt).road;
                bool there = Flat(car.transform.position - stop) < 30f && cc && cc.Speed < 1f && P && P.Car == cc;
                if (there)
                {
                    yield return AtPoint(pt);
                    left.RemoveAt(0);
                    SortLeft();
                    continue;
                }
                yield return null;
            }
        }

        /// <summary>A stop: she gets out by the car, the place's name, her line, a few seconds, back in.</summary>
        static IEnumerator AtPoint(Point pt)
        {
            StoryUI.Ensure().Place(Loc.L(pt.key, pt.en), 3.5f);
            var vp = car ? car.GetComponentInChildren<VehicleParts>() : null;
            if (tourist && vp && tourSeat > 0)
            {
                vp.Leave(tourist.transform);
                tourist.transform.SetParent(null, true);
                Vector3 outAt = vp.WayOut(tourSeat, out _);
                Vector3 look = Vector3.ProjectOnPlane(G(pt.at) - outAt, Vector3.up);   // she looks at the place
                tourist.Place(outAt, look.sqrMagnitude > 0.01f ? look : Vector3.ProjectOnPlane(car.transform.forward, Vector3.up));
                tourist.enabled = true;
            }
            yield return StoryVoice.Say(File, pt.line, tourist ? tourist.gameObject : null);
            for (float w = 0f; w < 2.5f; w += Time.deltaTime) yield return null;
            if (tourist && vp && tourSeat > 0) { tourist.enabled = false; vp.Sit(tourist.transform, tourist.rig, tourSeat); }
        }

        static IEnumerator Back(CoStep st, Mission m)
        {
            while (true)
            {
                if (!car) { st.fail = "Gaadi nahi rahi"; yield break; }
                var cc = car.GetComponent<CarController>();
                if (Flat(car.transform.position - PickStop().road) < 18f && cc && cc.Speed < 1f && P && P.Car == cc) break;
                yield return null;
            }
            int pay = twelve ? Pay12 : Pay6;
            bool late = Time.time - started > (twelve ? Time12 : Time6);
            var vp = car.GetComponentInChildren<VehicleParts>();
            if (tourist && vp && tourSeat > 0)
            {
                vp.Leave(tourist.transform);
                tourist.transform.SetParent(null, true);
                tourist.Place(vp.WayOut(tourSeat, out _), -car.transform.right);
                tourist.enabled = true;
                tourSeat = -1;
            }
            if (knocks > 0) { pay -= knocks * PerKnock; yield return StoryVoice.Say(File, "b_dent", tourist ? tourist.gameObject : null); }
            if (late) { pay -= LatePenalty; yield return StoryVoice.Say(File, "b_late", tourist ? tourist.gameObject : null); }
            yield return StoryVoice.Say(File, "b_end", tourist ? tourist.gameObject : null);
            pay = Mathf.Max(200, pay);
            m.reward = pay;
            GameEvents.ShowToast(Loc.L($"UPI: Mrs. Bansal se Rs {pay} aaye", $"UPI: Rs {pay} from Mrs. Bansal"), 3f);
            if (tourist)
            {
                bool gone = false;
                tourist.WalkTo(G(tourist.transform.position + (tourist.transform.position - car.transform.position).normalized * 12f), () => gone = true);
                for (float w = 0f; w < 6f && !gone; w += Time.deltaTime) yield return null;
            }
        }
    }
}
