using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Chapter 10 - "Koi Mil Gaya" (the bible's section B).
    ///   10.1 The Address   - Tallital: the girl asks an old man for Shanti Villa, in front of him; Jassi's cab has its fare and
    ///        drives off; he talks to her: the bus, then.
    ///   10.2 Ride to Capitol - to the bus stand with her, two tickets, the bus round the lake, on foot to the Capitol.
    ///   10.3 The Missing Cab - the hotel's cab is gone from its place; she was born here and knew the way all along. She also
    ///        knew who followed her from Woodland: it frightened her, he says sorry; no more following, ask my name.
    ///   10.4 Coffee for Two - Saklee's: the order and what he says change her answers, not the story; the names. Last shot:
    ///        Uncle across the road, then nobody.
    /// Till she says her name the screen calls her "Ladki" (c10.json), then "Shreya" (c10b.json; the same voice).
    /// </summary>
    public static class Chapter10
    {
        const string File = "c10", After = "c10b";
        static PlayerController P => StoryKit.P;

        // the square in front of the old Roadways station; the new bus station's shelter (Chapter1) across the road
        static readonly Vector3 Square = new Vector3(829f, 747f, -1186f);
        static readonly Vector3 BusTo = new Vector3(28f, 750f, 70f);          // the Flats' lake side, 100 m from the Capitol
        static readonly Vector3 Capitol = new Vector3(14f, 748f, -23f), Parking = new Vector3(-28f, 750f, -8f);
        static readonly Vector3 Mallital = new Vector3(15f, 750f, 138f), Cafe = new Vector3(38f, 757f, 142f);

        public static void Build(List<Mission> list)
        {
            StoryKit.Call("s9_2", File, new[] { "call10_a" }, "Agla: Jassi - Tallital, Roadways station ke saamne", "Next: Jassi - Tallital, in front of the Roadways station");
            StoryKit.Hours("s10_1", 9f, 17f, "Jassi ki sawari");
            StoryKit.Host("s10_1", File, "jassi");
            list.Add(Address());
            list.Add(ToCapitol());
            list.Add(MissingCab());
            list.Add(Coffee());
        }

        static Vector3 FlatDir(Vector3 d) { d.y = 0f; return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward; }

        /// <summary>She, where she is when she is with him already (the missions follow one another), else at `at`.</summary>
        static StoryNpc Girl(Vector3 at)
        {
            var n = StoryNpc.Get("shreya");
            if (n && P && StoryKit.Flat(n.transform.position - P.transform.position) < 16f) at = n.transform.position;
            return StoryKit.Person(File, "shreya", at, P ? P.transform.position : at + Vector3.forward);
        }

        // ------------------------------------------------------------------ 10.1 The Address
        static Vector3 HerPlace => StoryKit.Spot(StoryKit.Spot(Square), 7f);

        static Mission Address()
        {
            var m = StoryKit.New("s10_1", "The Address", StoryKit.Spot(Square), "Tallital: Jassi ke saath sawari ka intezaar", "Bus hi sahi!");
            m.steps.Add(StoryKit.Card("Chapter Ten: Koi Mil Gaya", "Chapter Ten: Koi Mil Gaya", File, "n10"));
            m.steps.Add(StoryKit.Do("Jassi ke saath ruko", Overhear, () => StoryKit.Spot(Square)).Check());
            m.steps.Add(StoryKit.Do("Us ladki ki madad karo", Help, () => HerPlace).Check());
            return m;
        }

        static StoryNpc Jassi(StoryNpc her)
        {
            Vector3 at = StoryKit.Spot(Square);
            return StoryKit.Person(File, "jassi", StoryKit.Spot(at, 1.5f), her ? her.transform.position : at);
        }

        /// <summary>She asks the old man a few steps away; he stands there with Jassi and hears every word.</summary>
        static IEnumerator Overhear(CoStep st)
        {
            var her = StoryKit.Person(File, "shreya", HerPlace, Square);
            Vector3 old = StoryKit.Spot(HerPlace, 1.3f);
            var chacha = StoryKit.Person(File, "rohan", old, HerPlace);
            if (her) { her.transform.rotation = Quaternion.LookRotation(FlatDir(old - her.transform.position)); her.lookRadius = 0f; }
            Jassi(her);
            for (float t = 0f; t < 0.8f; t += Time.deltaTime) yield return null;
            yield return StoryKit.Chat(File, "a1", "a2", "a3");
            if (chacha) chacha.WalkTo(StoryKit.Spot(HerPlace, 13f));
            // she looks round - at him
            for (float t = 0f; t < 0.8f && her && P; t += Time.deltaTime)
            {
                her.transform.rotation = Quaternion.Slerp(her.transform.rotation, Quaternion.LookRotation(FlatDir(P.transform.position - her.transform.position)), 1f - Mathf.Exp(-5f * Time.deltaTime));
                yield return null;
            }
            yield return StoryKit.Chat(File, "a4", "a5");
            int pick = 0;
            yield return StoryKit.Ask("Ab kya karoge?", "What will you do?", i => pick = i, ("Jaake madad karo", "Go and help her"), ("Yahin khade raho", "Stay right here"));
            yield return StoryKit.Say(File, pick == 0 ? "a7" : "a6");
        }

        static IEnumerator Help(CoStep st)
        {
            var her = StoryKit.Person(File, "shreya", HerPlace, P ? P.transform.position : Square);
            if (her) { her.lookRadius = 6f; her.Mark("?"); }
            Jassi(her);
            yield return StoryKit.Press(HerPlace, "Baat karo", 2.6f);
            if (her) her.Mark(null);
            yield return StoryKit.TalkNow(File, null, her, "b1", "b2", "b3", "b4", "b5", "b6");
            yield return StoryKit.Black(CabLeaves, 0.2f);
        }

        /// <summary>Jassi's fare has come: his cab pulls out with the two of them and drives off through the town (plain people
        /// in a car of its own: it goes on after the mission and is taken away once nobody looks).</summary>
        static void CabLeaves()
        {
            StoryNpc.Remove("jassi");
            if (!RoadRoute.ReadyAny()) return;
            int k = RoadRoute.Nearest(StoryKit.Spot(Square), 120f);
            if (k < 0) return;
            Vector3 dir = FlatDir(RoadRoute.Heading(k)), at = RoadRoute.Pos(k) + new Vector3(-dir.z, 0f, dir.x) * Mathf.Max(0.8f, RoadRoute.Width(k) * 0.5f - 1.4f);
            var lib = VehicleLibrary.Instance;
            var go = VehicleFactory.Create(CarType.Taxi, Px.CarWhite, PoliceManager.Mat, true, "Story: Jassi's cab", lib ? lib.Pick(CarType.Taxi, 0.3f) : -1);
            Vector3 up = Vector3.up;
            int mask = ~((1 << VehicleFactory.VehicleLayer) | (1 << 8) | (1 << 9) | (1 << 2) | (1 << 4));
            if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out var hit, 9f, mask, QueryTriggerInteraction.Ignore)) { at = hit.point; if (hit.normal.y > 0.8f) up = hit.normal; }
            go.transform.SetPositionAndRotation(at + up * 0.05f, Quaternion.LookRotation(Vector3.ProjectOnPlane(dir, up).normalized, up));
            Physics.SyncTransforms();
            var dmg = go.GetComponent<VehicleDamage>();
            if (dmg) dmg.graceUntil = Time.time + 5f;
            var vp = go.GetComponentInChildren<VehicleParts>();
            if (vp && vp.HasSetup)
            {
                var driver = Cutscene.MakePerson("Jassi at the wheel", "m_dost", false, false, false, out var rig);
                vp.Sit(driver.transform, rig, 0);
                int seat = vp.FreePassengerSeat();
                if (seat > 0)
                {
                    var fare = Cutscene.MakePerson("His fare", "m_old_sweater", false, true, false, out var rig2);
                    vp.Sit(fare.transform, rig2, seat);
                }
            }
            var rd = go.AddComponent<RouteDriver>();
            rd.cruise = 9f;
            rd.Begin();
            rd.SetGoal(Mallital, true);
            go.AddComponent<StoryFarewell>();
        }

        // ------------------------------------------------------------------ 10.2 Ride to Capitol
        static Vector3 Ticket => StoryKit.Spot(Chapter1.BusStop + new Vector3(0.74f, 0f, 0.67f) * 2.5f);

        static Mission ToCapitol()
        {
            var m = StoryKit.New("s10_2", "Ride to Capitol", Vector3.zero, "Bus se Capitol tak, uske saath", "Aadha raasta chup, aadha thand pe");
            m.steps.Add(StoryKit.Walk("Uske saath bus stand chalo", Ticket, 5f, () => new[] { Girl(HerPlace) }, File, "c1", "c2").Check());
            m.steps.Add(StoryKit.Do("Do ticket lo", Tickets, () => Ticket));
            m.steps.Add(StoryKit.Do("", st => StoryBus.Ride(Chapter1.BusStop, BusTo, new[] { Girl(Ticket) }, File, "d1", "d2", "d3", "d4", "d5", "d6")).Check());
            m.steps.Add(StoryKit.Walk("Capitol tak saath chalo", StoryKit.Spot(Capitol), 7f, () => new[] { Girl(BusTo) }, File, "d7", "d8", "d9", "d10").Check());
            return m;
        }

        static IEnumerator Tickets(CoStep st)
        {
            var her = Girl(Ticket);
            if (her && P) her.Follow(P.transform);
            yield return StoryKit.Press(Ticket, "Ticket lo", 3f);
            if (GameState.TrySpend(40)) GameEvents.ShowToast(Loc.L("Capitol ke do ticket le liye", "Two tickets to the Capitol"), 2.5f);
            else yield return StoryKit.Say(File, "c_pay");
            if (her) her.Follow(null);
        }

        // ------------------------------------------------------------------ 10.3 The Missing Cab
        static Mission MissingCab()
        {
            var m = StoryKit.New("s10_3", "The Missing Cab", Vector3.zero, "Capitol ke paas hotel ki cab dhoondho", "Pehle coffee!");
            m.steps.Add(StoryKit.Do("", st => StoryKit.TalkNow(File, "Capitol, Mallital", Girl(StoryKit.Spot(Capitol)), "h1", "h2")).Check());
            m.steps.Add(StoryKit.Do("Parking tak daudo", Bay, () => StoryKit.Spot(Parking)));
            m.steps.Add(StoryKit.Do("Uske paas wapas jao", Truth, () => StoryKit.Spot(Capitol)).Check());
            return m;
        }

        /// <summary>The hotel's place in the parking: white lines, a TAXI post, no cab.</summary>
        static IEnumerator Bay(CoStep st)
        {
            var her = Girl(StoryKit.Spot(Capitol));   // she waits where they talked
            if (her) her.Follow(null);
            Vector3 c = StoryKit.Spot(Parking), f = FlatDir(Capitol - c), r = new Vector3(f.z, 0f, -f.x);
            Vector3 On(Vector3 p) => StoryKit.Floor(p + Vector3.up * 0.6f) + Vector3.up * 0.01f;
            foreach (float x in new[] { -1.3f, 1.3f })
                for (float z = -2f; z <= 2f; z += 1f) StoryKit.Box(On(c + r * x + f * z), new Vector3(0.1f, 0.015f, 1.0f), f, Pal.ShirtWhite);
            for (float x = -0.9f; x <= 0.91f; x += 0.9f) StoryKit.Box(On(c + r * x - f * 2.45f), new Vector3(0.9f, 0.015f, 0.1f), f, Pal.ShirtWhite);
            Vector3 post = On(c - f * 2.9f);
            StoryKit.Box(post, new Vector3(0.07f, 2.1f, 0.07f), f, Pal.IronBlack);
            StoryKit.Box(post + Vector3.up * 1.75f, new Vector3(0.9f, 0.4f, 0.05f), f, Pal.JacketYellow);
            var g = StoryKit.Keep(new GameObject("Taxi board"));
            g.transform.SetPositionAndRotation(post + Vector3.up * 1.95f + f * 0.04f, Quaternion.LookRotation(-f));
            var tm = g.AddComponent<TextMesh>();
            tm.font = HudStyle.Bold;
            g.GetComponent<MeshRenderer>().sharedMaterial = HudStyle.Bold.material;
            tm.text = "TAXI"; tm.fontSize = 80; tm.characterSize = 0.034f; tm.anchor = TextAnchor.MiddleCenter; tm.color = Color.black;

            yield return StoryKit.Press(c, "Cab dekho", 3.2f);
            yield return StoryKit.Say(File, "h3");
        }

        static IEnumerator Truth(CoStep st)
        {
            Vector3 at = StoryKit.Spot(Capitol);
            var her = StoryNpc.Get("shreya");
            her = StoryKit.Person(File, "shreya", her && StoryKit.Flat(her.transform.position - at) < 12f ? her.transform.position : at, Parking);
            while (P && her && StoryKit.Flat(P.transform.position - her.transform.position) > 3.4f) yield return null;
            yield return StoryKit.TalkNow(File, null, her, "h4", "h5", "h6", "h7", "h8", "h9", "h10", "h11", "h12");
        }

        // ------------------------------------------------------------------ 10.4 Coffee for Two
        static readonly List<GameObject> hidden = new List<GameObject>();

        static Mission Coffee()
        {
            var m = StoryKit.New("s10_4", "Coffee for Two", Vector3.zero, "Saklee's mein do coffee", "Kahani abhi baaki hai...");
            m.onEnd += ok =>
            {
                foreach (var g in hidden) if (g) g.SetActive(true);
                hidden.Clear();
                StoryNpc.Remove("uncle");
            };
            m.steps.Add(StoryKit.Do("", Table).Check());
            return m;
        }

        static IEnumerator Table(CoStep st)
        {
            yield return StoryKit.GetOff();
            StoryNpc her = null;
            yield return StoryKit.Later("Thodi der baad, Saklee's", "A little later, Saklee's", () =>
            {
                if (!CafeSeats(out Vector3 mine, out Vector3 hers))
                {
                    Vector3 at = StoryKit.Spot(new Vector3(36f, 750f, 121f));   // the walk across the road from the cafe
                    StoryKit.Table(at, FlatDir(Cafe - at), out mine, out hers);
                }
                her = StoryKit.Person(File, "shreya", hers, mine);
                StoryKit.Seat(her, hers, mine);
                StoryKit.SeatPlayer(mine, hers);
                if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SnapBehind();
            });
            yield return StoryKit.TalkNow(File, "Saklee's, Mall Road", null, "k1",
                "?order", ":two", "o_two", ">served", ":chai", "o_chai", ">served", ":same", "o_same", ":served",
                "?mood", ":nerv", "r_nerv", ">names", ":hon", "r_hon", ">names", ":joke", "r_joke", ":names", "k2", "k3", "k4");
            yield return StoryKit.TalkNow(After, null, null, "q1", "q2", "q3", "q4");
            PlayerStats.Eat(0.15f, 5f);
            yield return LastShot();
        }

        /// <summary>Two chairs of Saklee's across one table, the pair with the most room round it for the camera; whoever sits
        /// there is somewhere else meanwhile. False: the cafe is not in this world, or has no such pair.</summary>
        static bool CafeSeats(out Vector3 mine, out Vector3 hers)
        {
            mine = hers = Vector3.zero;
            RestaurantSeat a = null, b = null;
            float best = float.MinValue;
            foreach (var cafe in Restaurant.All)
            {
                if (!cafe || cafe.seats == null || (cafe.transform.position - Cafe).sqrMagnitude > 45f * 45f || cafe.title == null || !cafe.title.StartsWith("Saklee")) continue;
                foreach (var x in cafe.seats)
                    foreach (var y in cafe.seats)
                    {
                        if (!x || !y || x == y) continue;
                        Vector3 d = y.transform.position - x.transform.position;
                        float gap = StoryKit.Flat(d);
                        if (gap < 0.9f || gap > 2.4f || Mathf.Abs(d.y) > 0.3f) continue;
                        if (Vector3.Dot(x.transform.forward, FlatDir(d)) < 0.75f || Vector3.Dot(y.transform.forward, FlatDir(-d)) < 0.75f) continue;
                        float k = Room(x) + Room(y) - (x.diner ? 0.3f : 0f) - (y.diner ? 0.3f : 0f);
                        if (k > best) { best = k; a = x; b = y; }
                    }
            }
            if (!a) return false;
            foreach (var s in new[] { a, b })
            {
                s.taken = true;
                if (s.diner && s.diner.activeSelf) { s.diner.SetActive(false); hidden.Add(s.diner); }
            }
            mine = a.transform.position - Vector3.up * 0.05f;
            hers = b.transform.position - Vector3.up * 0.05f;
            return true;
        }

        /// <summary>How far it is free behind a chair (up to 1.5 m).</summary>
        static float Room(RestaurantSeat s)
        {
            int mask = ~((1 << 2) | (1 << 4) | (1 << 8) | (1 << 9));
            return Physics.Raycast(s.transform.position + Vector3.up * 1.2f, -s.transform.forward, out var hit, 1.5f, mask, QueryTriggerInteraction.Ignore) ? hit.distance : 1.5f;
        }

        /// <summary>Uncle across the road, smiling; he calls out; nobody there.</summary>
        static IEnumerator LastShot()
        {
            if (!P || !RoadRoute.ReadyAny()) yield break;
            int k = RoadRoute.Nearest(P.transform.position, 160f);   // (the cafe's floor is at the road's height; from above: its roof)
            if (k < 0) yield break;
            Vector3 road = RoadRoute.Pos(k), dir = FlatDir(RoadRoute.Heading(k)), left = new Vector3(-dir.z, 0f, dir.x);
            float half = RoadRoute.Width(k) * 0.5f, side = Vector3.Dot(P.transform.position - road, left) >= 0f ? 1f : -1f;
            // a stretch of the road with a clear line from kerb to kerb
            Vector3 cam = Vector3.zero, there = Vector3.zero;
            bool clear = false;
            foreach (float off in new[] { 0f, 7f, -7f, 14f, -14f, 21f, -21f })
            {
                there = StoryKit.Floor(road + dir * off - left * side * (half + 1.2f) + Vector3.up * 0.8f);
                cam = StoryKit.Floor(road + dir * (off + 2.5f) + left * side * (half - 0.5f) + Vector3.up * 0.8f) + Vector3.up * 1.65f;
                if (Mathf.Abs(there.y - road.y) < 1.5f && Shadowing.Sees(cam, there + Vector3.up * 1.4f) && Shadowing.Sees(cam, there + Vector3.up * 0.7f)) { clear = true; break; }
            }
            if (!clear) yield break;
            var uncle = StoryKit.Person(After, "uncle", there, cam);
            if (!uncle) yield break;
            uncle.lookRadius = 0f;
            yield return null;   // he stands there before the first shot
            Vector3 face = there + Vector3.up * 1.35f;
            yield return new Shots(After, "c10_4_uncle").Bars(true)
                .Cam(cam, face, 34f).Cam(cam + FlatDir(face - cam) * 0.8f, face, 22f, 2.8f).Wait(0.6f)
                .On("player", 0.4f, 1.2f, 1.15f, 34f).Say("q5").Hide("uncle")
                .Cam(cam, face, 34f).Wait(0.8f).Say("q6").Wait(1.0f)
                .Play();
            StoryNpc.Remove("uncle");
        }
    }
}
