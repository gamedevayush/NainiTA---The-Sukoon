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
    ///   2.2 Fun at Tower 360 - Pappu at the Adventure Park's go-kart track: a 4-lap race against three karts (KartTrack),
    ///       then a minute in the bumping cars (BumperArena); small prizes (place, bumps). The bible's drone recording is
    ///       left for later (its own risky note). After it both are rides at the park. Lines: Tools/story/scenes/c2_park.json.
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
            list.Add(Park());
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
                GameInput.HoldStill = 0; StoryUI.Ensure().FadeNow(0f);   // a stop cut short (fail / abort)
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
        /// <summary>Owner, 5 Dec 2026: at every point she gets out and walks round the place for 15 s, then comes back and
        /// sits; the player can't walk or drive meanwhile (the camera can look round); fades at the start and the end.
        /// The stop's time does not count against the tour's time limit.</summary>
        const float StopWander = 15f;
        static IEnumerator AtPoint(Point pt)
        {
            float t0 = Time.time;
            GameInput.HoldStill++;
            var ui = StoryUI.Ensure();
            try
            {
                yield return ui.Fade(1f, 0.5f);
                var vp = car ? car.GetComponentInChildren<VehicleParts>() : null;
                Vector3 outAt = car ? car.transform.position : G(pt.at);
                if (tourist && vp && tourSeat > 0)
                {
                    vp.Leave(tourist.transform);
                    tourist.transform.SetParent(null, true);
                    outAt = vp.WayOut(tourSeat, out _);
                    Vector3 look = Vector3.ProjectOnPlane(G(pt.at) - outAt, Vector3.up);   // she looks at the place
                    tourist.Place(outAt, look.sqrMagnitude > 0.01f ? look : Vector3.ProjectOnPlane(car.transform.forward, Vector3.up));
                    tourist.enabled = true;
                }
                yield return ui.Fade(0f, 0.6f);
                ui.Place(Loc.L(pt.key, pt.en), 3.5f);
                yield return StoryVoice.Say(File, pt.line, tourist ? tourist.gameObject : null);
                // a stroll: a few spots on the place's side of the car, within ~10 m, then back to the door
                float end = Time.time + StopWander;
                if (tourist)
                {
                    Vector3 side = Vector3.ProjectOnPlane(G(pt.at) - outAt, Vector3.up);
                    side = side.sqrMagnitude > 0.01f ? side.normalized : (car ? car.transform.right : Vector3.right);
                    Vector3 across = Vector3.Cross(Vector3.up, side);
                    for (int k = 0; Time.time < end - 4f && tourist; k++)
                    {
                        Vector3 to = G(outAt + side * UnityEngine.Random.Range(3f, 8f) + across * UnityEngine.Random.Range(-7f, 7f));
                        bool there = false;
                        tourist.WalkTo(to, () => there = true);
                        float give = Mathf.Min(6f, end - 4f - Time.time);
                        for (float w = 0f; w < give && !there; w += Time.deltaTime) yield return null;
                        for (float w = 0f; w < 1.2f && Time.time < end - 4f; w += Time.deltaTime) yield return null;   // looks around
                    }
                    if (tourist)
                    {
                        bool back = false;
                        tourist.WalkTo(G(outAt), () => back = true);
                        for (float w = 0f; w < 4f && !back; w += Time.deltaTime) yield return null;
                    }
                }
                while (Time.time < end) yield return null;
                yield return ui.Fade(1f, 0.5f);
                vp = car ? car.GetComponentInChildren<VehicleParts>() : null;
                if (tourist && vp && tourSeat > 0) { tourist.enabled = false; vp.Sit(tourist.transform, tourist.rig, tourSeat); }
                yield return ui.Fade(0f, 0.6f);
            }
            finally
            {
                GameInput.HoldStill = Mathf.Max(0, GameInput.HoldStill - 1);
                started += Time.time - t0;   // the stop is not the driver's time
            }
        }

        // ------------------------------------------------------------------ 2.2 Fun at Tower 360
        const string ParkFile = "c2_park";
        // the go-kart track's site (LandmarkBuilder.SnowViewPark.cs: SvKarts, facing SvArch); its counter by the board
        static readonly Vector2 KartsAt = new Vector2(600f, 585f), ArchAt = new Vector2(610f, 560f);
        static StoryNpc pappu;
        static int racePlace, bumps;

        /// <summary>The counter outside the track's tyres, worked out like the builder's site (the marker; the track itself
        /// gives the exact spot once it is loaded).</summary>
        static Vector3 ParkCounter()
        {
            if (KartTrack.Instance) return KartTrack.Instance.Counter;
            Vector2 f = (ArchAt - KartsAt).normalized, r = new Vector2(f.y, -f.x);
            Vector2 c = KartsAt + r * -4f + f * 9.7f;
            return new Vector3(c.x, 0f, c.y);
        }

        static Mission Park()
        {
            var m = new Mission
            {
                id = "s2_2", title = "Fun at Tower 360", story = true, reward = 0, giver = G(ParkCounter()),
                intro = "Adventure Park: go-kart race aur bumping car",
                passNote = "Mazaa aa gaya!",
            };
            m.canBegin = step => KartTrack.Instance && BumperArena.Instance ? null : Loc.L("Adventure Park abhi band hai", "The Adventure Park is closed now");
            m.onBegin = step =>
            {
                StoryRules.NoCombat = true; StoryRules.Apply();
                if (!pappu) pappu = Chapter1.Spawn(ParkFile, "pappu", "m_young_puffer", false, false, ParkCounter(), KartTrack.Instance ? KartTrack.Instance.transform.position - ParkCounter() : Vector3.forward);
            };
            m.onEnd = ok =>
            {
                StoryRules.NoCombat = false; StoryRules.Apply();
                if (KartTrack.Instance) KartTrack.Instance.Abort();
                if (BumperArena.Instance) BumperArena.Instance.Abort();
                StoryNpc.Remove("pappu");
                pappu = null;
            };
            m.steps.Add(new HookStep("", () => Chapter1.Talk(PappuScene(), pappu, 1.8f)) { checkpoint = true });
            var race = new CoStep("Go-kart race: 4 chakkar", Race, () => KartTrack.Instance ? KartTrack.Instance.Counter : (Vector3?)null) { checkpoint = true };
            race.progress = () => KartTrack.Instance ? KartTrack.Instance.Status : "";
            race.progress01 = () => KartTrack.Instance ? KartTrack.Instance.Progress01 : 0f;
            m.steps.Add(race);
            var bump = new CoStep("Bumping car: ek minute", st => Bumping(st, m), () => BumperArena.Instance ? BumperArena.Instance.Gate : (Vector3?)null) { checkpoint = true };
            bump.progress = () => BumperArena.Instance ? BumperArena.Instance.Status : "";
            bump.progress01 = () => BumperArena.Instance ? BumperArena.Instance.Progress01 : 0f;
            m.steps.Add(bump);
            return m;
        }

        static Chapter1.Scene PappuScene()
        {
            var t = new Chapter1.Scene(ParkFile, "c2_2_pappu", 1.8f);
            t.Open("pappu", "Adventure Park, Snow View", "Adventure Park, Snow View");
            t.Say("k_1").Say("nik_k").Say("k_2");
            return t.Close();
        }

        /// <summary>The race: from the counter straight into the kart; the place decides the prize (1st Rs 300, 2nd Rs 150,
        /// 3rd Rs 50). Leaving it (E) fails the step: retry from the race.</summary>
        static IEnumerator Race(CoStep st)
        {
            var kt = KartTrack.Instance;
            if (!kt) { st.fail = Loc.L("Track band hai", "The track is closed"); yield break; }
            while (P && Flat(P.transform.position - kt.Counter) > 5f) yield return null;
            while (P && P.CurrentMode != PlayerController.Mode.Normal) yield return null;
            int place = 0; bool ok = false;
            var ui = StoryUI.Ensure();
            yield return ui.Fade(1f, 0.4f);   // into the kart under black, then the grid fades in
            ui.FadeInSoon(0.7f);
            yield return kt.Run((pl, t, fin) => { place = pl; ok = fin; });
            ui.Dip();
            if (!ok) { st.fail = Loc.L("Race beech mein chhod di", "You left the race"); yield break; }
            racePlace = place;
            yield return StoryVoice.Say(ParkFile, place == 1 ? "k_win" : place == 2 ? "k_second" : "k_lose", pappu ? pappu.gameObject : null);
        }

        /// <summary>The bumping cars: walk to the gap in the rail, Pappu's line, a minute; then the pay - the race's prize
        /// and Rs 10 a bump (at most Rs 150).</summary>
        static IEnumerator Bumping(CoStep st, Mission m)
        {
            var ba = BumperArena.Instance;
            if (!ba) { st.fail = Loc.L("Bumping car band hai", "The bumping cars are closed"); yield break; }
            while (P && Flat(P.transform.position - ba.Gate) > 4f) yield return null;
            if (pappu) pappu.Place(ba.Gate + (ba.Gate - ba.transform.position).normalized * 1.5f, ba.transform.position - ba.Gate);
            yield return StoryVoice.Say(ParkFile, "b_1", pappu ? pappu.gameObject : null);
            while (P && P.CurrentMode != PlayerController.Mode.Normal) yield return null;
            int hits = 0; bool ok = false;
            var ui = StoryUI.Ensure();
            yield return ui.Fade(1f, 0.4f);
            ui.FadeInSoon(0.7f);
            yield return ba.Run((h, fin) => { hits = h; ok = fin; });
            ui.Dip();
            if (!ok) { st.fail = Loc.L("Bumping car beech mein chhod di", "You got out early"); yield break; }
            bumps = hits;
            yield return StoryVoice.Say(ParkFile, hits >= 6 ? "b_end" : "b_soft", pappu ? pappu.gameObject : null);
            int prize = (racePlace == 1 ? 300 : racePlace == 2 ? 150 : racePlace == 3 ? 50 : 0) + Mathf.Min(150, hits * 10);
            m.reward = prize;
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
