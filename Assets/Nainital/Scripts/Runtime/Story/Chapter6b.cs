using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Chapter 6, its second half - Picking Up the Pieces (the bible's 6.3-6.7: five missions in which the talk between
    /// Nikhil and Jassi comes back; the bible left their list open, so it is made here, 4 Dec 2026):
    ///   6.3 Two Cups of Tea   - Uncle's advice: two teas from the stall to Jassi by the water (a choice); Himanshi has left
    ///                           town; a quiet cab ride to the church with the chatty Vermas.
    ///   6.4 Wrong Left        - Nikhil rows the Vermas (a stand's boat, Jassi aboard, coaching badly): two stops and back.
    ///   6.5 Where Is Golu?    - the Vermas' grandson is lost: Dhanu, Bunty, Sharma ji each know a bit; found, walked back.
    ///   6.6 Caught in the Rain- the Vermas are stuck on the lake: row out and back in gusts and rain, against the clock.
    ///   6.7 Like Before       - the Vermas' bus: across town in time; then Maggi by the lake, and it is all right again.
    /// Jassi's complaints about Himanshi go from raw (6.3) to the charger she took (6.6). Lines: Tools/story/scenes/c6b.json.
    /// </summary>
    public static class Chapter6b
    {
        const string F = "c6b";
        static PlayerController P => StoryKit.P;

        // ------------------------------------------------------------------ places
        static readonly Vector3 Ghat = new Vector3(86.5f, 748.4f, 57.5f), Dock = new Vector3(98.4f, 747f, 47.9f);   // the Mallital boat stand and its jetty
        static readonly Vector3 TeaStall = new Vector3(122.6f, 748.6f, 59.7f);   // the momo and tea stall by it
        static readonly Vector3 Band = new Vector3(45f, 748f, 16f);              // the bandstand on the Flats
        static readonly Vector3 MaggiPoint = new Vector3(24f, 748f, -21f);       // Chai & Maggi Point, by the Capitol
        static readonly Vector3 Church = new Vector3(797f, 748f, -737f);         // Lower Mall below St. Francis Church (the one-way goes this way)
        static readonly Vector3 BusStand = new Vector3(877f, 748f, -1192f);
        // on the lake (all well inside it: 68-90 m from the shore)
        static readonly Vector3 PhotoStop = new Vector3(135f, 746.4f, -25f), FarStop = new Vector3(95f, 746.4f, -80f), Stuck = new Vector3(150f, 746.4f, -45f);

        const int Fare = 100;             // what the stand's boats cost (BoatController): Jassi's treat in these missions
        const float StormTime = 150f, BusTime = 240f;

        public static void Build(List<Mission> list)
        {
            list.Add(TwoCups());
            list.Add(WrongLeft());
            list.Add(WhereIsGolu());
            list.Add(CaughtInTheRain());
            list.Add(LikeBefore());

            StoryKit.Hours("s6_3", 7f, 13f, "Mallital ghat");
            StoryKit.Hours("s6_4", 9f, 17f, "Mallital ghat");
            StoryKit.Hours("s6_5", 10f, 18f, "The Flats");
            StoryKit.Hours("s6_6", 10f, 18f, "Mallital ghat");
            StoryKit.Hours("s6_7", 8f, 18f, "Verma ji");

            StoryKit.Call("s6_2", F, new[] { "call_3a", "call_3b" }, "Agla: Jassi - Mallital ghat", "Next: Jassi - the Mallital ghat");
            StoryKit.Call("s6_3", F, new[] { "call_4" }, "Agla: naav ki sawari - Mallital ghat", "Next: a boat ride - the Mallital ghat");
            StoryKit.Call("s6_4", F, new[] { "call_5" }, "Agla: Golu - Bandstand, The Flats", "Next: Golu - the Bandstand, The Flats");
            StoryKit.Call("s6_5", F, new[] { "call_6" }, "Agla: toofaan - Mallital ghat", "Next: a storm - the Mallital ghat");
            StoryKit.Call("s6_6", F, new[] { "call_7" }, "Agla: Verma ji ki bus - Mallital", "Next: Verma ji's bus - Mallital");

            // (6.5-6.7 begin a few steps from where the one before ended, with the same people about: a host would jump there
            // before his eyes - only the marker waits)
            StoryKit.Host("s6_3", F, "dhanu");
            StoryKit.Host("s6_4", F, "jassi");
        }

        /// <summary>Bunty and Sharma ji belong to their shop and hotel: once out of sight they are back there (Chapter1World).</summary>
        static void SendHome(string id)
        {
            var n = StoryNpc.Get(id);
            if (n && !n.GetComponent<StoryFarewell>()) n.gameObject.AddComponent<StoryFarewell>().id = id;
        }

        // ------------------------------------------------------------------ people
        /// <summary>The Vermas share their ids (their voices) with the cab's strangers of 2.G: a stranger makes room first.</summary>
        static void NoStranger(string id)
        {
            var n = StoryNpc.Get(id);
            if (!n) return;
            if ((id == "rohan" && n.nameKey != "Verma ji") || (id == "neha" && n.nameKey != "Mrs. Verma")) StoryNpc.Remove(id);
        }

        /// <summary>The person, put at `at`.</summary>
        static StoryNpc Put(string id, Vector3 at, Vector3 look) { NoStranger(id); return StoryKit.Person(F, id, at, look); }

        /// <summary>The person where they are now; made at `at` when they are not there (a retry).</summary>
        static StoryNpc Who(string id, Vector3 at, Vector3 look)
        {
            NoStranger(id);
            var n = StoryNpc.Get(id);
            return n ? n : StoryKit.Person(F, id, at, look);
        }

        static void Turn(StoryNpc n, Vector3 to)
        {
            if (!n) return;
            Vector3 d = to - n.transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) n.transform.rotation = Quaternion.LookRotation(d);
        }

        /// <summary>Jassi at the ghat with the Vermas beside him, facing whoever stands at the marker.</summary>
        static StoryNpc GhatParty()
        {
            var j = Put("jassi", StoryKit.Spot(Ghat, 2f), StoryKit.Spot(Ghat));
            StoryKit.Beside(j, Put("rohan", StoryKit.Spot(Ghat, 4f), Ghat), 1f);
            StoryKit.Beside(j, Put("neha", StoryKit.Spot(Ghat, 5f), Ghat), -1f);
            return j;
        }

        // a talk that runs on beside the play, cut when the next one starts or the mission ends
        static Coroutine talk;
        static void Aside(params string[] lines) { StoryMissions.Stop(talk); talk = StoryMissions.Run(StoryKit.Chat(F, lines)); }
        static void Hush() { if (talk == null) return; StoryMissions.Stop(talk); talk = null; StoryVoice.Stop(); }

        static string Clock(float s) { int t = Mathf.Max(0, Mathf.CeilToInt(s)); return $"{t / 60}:{t % 60:00}"; }

        // ------------------------------------------------------------------ 6.3 Two Cups of Tea
        static Vector3 ByWater => StoryKit.Spot(new Vector3(90f, 747f, 57f));

        static Mission TwoCups()
        {
            var m = StoryKit.New("s6_3", "Two Cups of Tea", StoryKit.Spot(Ghat), "Jassi ghat pe akela baitha hai. Khaali haath mat jaana.", "Himanshi chali gayi. Par chai pi li gayi.", 500);
            m.onEnd += ok => Hush();
            m.steps.Add(StoryKit.Talk(F, "Mallital ghat", () => Put("dhanu", StoryKit.Spot(Ghat, 2f), StoryKit.Spot(Ghat)), "d1", "nik_d1", "d2").Check());
            m.steps.Add(StoryKit.Do("Do cutting chai lo", BuyTea, () => StoryKit.Spot(TeaStall, 1.5f)));
            m.steps.Add(StoryKit.Do("Chai Jassi ko do", GiveTea, () => ByWater));
            m.steps.Add(StoryKit.Drive("Verma ji ko church tak chhodo", () => StoryRide.Car("tea cab", Ghat), Church, CabParty, F,
                "v1", "v2", "v3", "v4", "v5", "v6", "v7").Check());
            m.steps.Add(StoryKit.Talk(F, "St. Francis Church", () =>
            {
                var s = Chapter2.StopFor(Church);
                var v = Put("rohan", s.kerb, s.road);
                StoryKit.Beside(v, Put("jassi", s.kerb + s.along * 1.5f, s.road), 1f);
                return v;
            }, "v8", "v9"));
            return m;
        }

        static GameObject cup;

        static IEnumerator BuyTea(CoStep st)
        {
            Put("jassi", ByWater, Stuck);   // at the edge, his back to the ghat
            yield return StoryKit.Press(StoryKit.Spot(TeaStall, 1.5f), "Do cutting chai lo");
            bool paid = GameState.TrySpend(40);
            GameEvents.ShowToast(paid ? Loc.L("Do garam chai mil gayi", "Two hot teas in hand") : Loc.L("Paise kal de dena - do chai mil gayi", "Pay tomorrow - two teas in hand"), 2.5f);
            var hand = P && P.Rig ? P.Rig.RightHand : null;
            if (hand)
            {
                cup = StoryKit.Box(hand.position, new Vector3(0.06f, 0.08f, 0.06f), P.transform.forward, Pal.ShirtWhite);
                cup.transform.SetParent(hand, true);
            }
        }

        static IEnumerator GiveTea(CoStep st)
        {
            var j = Who("jassi", ByWater, Stuck);
            yield return StoryKit.Press(j.transform.position, "Chai do", 2.6f);
            if (cup) UnityEngine.Object.Destroy(cup);
            if (P) Turn(j, P.transform.position);   // he turns round (the talk would else put Nikhil on his lake side)
            yield return StoryKit.TalkNow(F, null, j, "p1", "p2", "?sit", ":quiet", "s_quiet", ">on", ":talk", "s_talk", ":on", "p3", "p4", "p5");
            // both by the cab
            yield return StoryKit.Black(() =>
            {
                var s = Chapter2.StopFor(Ghat);
                if (P) SaveGame.Place(P, s.kerb - s.along * 2f + Vector3.up * 0.1f, Quaternion.LookRotation(s.along).eulerAngles.y);
                StoryRide.Car("tea cab", Ghat);   // behind the black, not popping in at the next step
                Put("jassi", s.kerb, s.road);
                CabParty();
            });
        }

        static StoryNpc[] CabParty()
        {
            var s = Chapter2.StopFor(Ghat);
            return new[] { Who("jassi", s.kerb, s.road), Who("rohan", s.kerb + s.along * 1.4f, s.road), Who("neha", s.kerb + s.along * 2.6f, s.road) };
        }

        // ------------------------------------------------------------------ the stand's boats (6.4, 6.6)
        static BoatController[] boats = new BoatController[0];
        static BoatController boat, adrift;
        static bool lent;       // the boat's fare put in his pocket till he pays it by sitting down
        static Vector3 goal;
        static readonly List<(StoryNpc n, int place)> crew = new List<(StoryNpc, int)>();
        /// <summary>On a boat, from its middle: behind the rower, the front bench's left and right.</summary>
        static readonly Vector3[] Places = { new Vector3(0f, -0.05f, -1.3f), new Vector3(-0.28f, -0.05f, 0.78f), new Vector3(0.28f, -0.05f, 0.78f) };

        static void SitIn(BoatController b, StoryNpc n, int place)
        {
            if (!b || !n) return;
            n.Follow(null);
            n.enabled = false;   // (no walking, no turning: he sits)
            n.transform.SetParent(b.transform, false);
            n.transform.localPosition = Places[place];
            n.transform.localRotation = Quaternion.Euler(0f, place == 0 ? 0f : 180f, 0f);   // the front bench faces the rower
            if (n.rig) { n.rig.seated = true; n.rig.speed = 0f; n.rig.grounded = true; }
        }

        static void Off(StoryNpc n, Vector3 at, Vector3 look)
        {
            if (!n) return;
            n.transform.SetParent(null, true);
            if (n.rig) n.rig.seated = false;
            n.enabled = true;
            n.Place(at, look - at);
        }

        /// <summary>The start of a rowing step (a first try or a retry): he is on land, the stand's boats are found.</summary>
        static void AtTheStand()
        {
            if (P && P.CurrentMode == PlayerController.Mode.Boat)
            {
                if (BoatController.Driving) BoatController.Driving.ForceExit();
                P.ExitBoat(StoryKit.Spot(Ghat) + Vector3.up * 0.1f);
            }
            boat = null;
            crew.Clear();
            var all = new List<BoatController>(UnityEngine.Object.FindObjectsByType<BoatController>(FindObjectsSortMode.None));
            all.Sort((a, b) => StoryKit.Flat(a.transform.position - Dock).CompareTo(StoryKit.Flat(b.transform.position - Dock)));
            if (all.Count > 4) all.RemoveRange(4, all.Count - 4);   // the Mallital stand's own
            boats = all.ToArray();
        }

        /// <summary>The mission is over: the boats are the stand's again, an unspent fare goes back.</summary>
        static void BoatsHome()
        {
            Hush();
            if (lent) { lent = false; GameState.TrySpend(Fare); }
            if (adrift) adrift.enabled = true;   // it drifts back to its mooring
            adrift = null; boat = null;
            crew.Clear();
        }

        static Vector3? RowTarget()
        {
            if (boat && P && P.CurrentMode == PlayerController.Mode.Boat) return goal;
            return boats.Length > 0 && boats[0] ? boats[0].transform.position : Dock;
        }

        /// <summary>He is rowing (any boat of the stand: the others sit in the one he takes). Not yet, or off again at the
        /// jetty: the step says so, and the fare is lent once more.</summary>
        static bool Rowing(CoStep st, string text)
        {
            var d = BoatController.Driving;
            if (d && P && P.CurrentMode == PlayerController.Mode.Boat)
            {
                lent = false;
                if (d != boat) { boat = d; foreach (var c in crew) SitIn(d, c.n, c.place); }
                st.text = text;
                return true;
            }
            if (!lent) { lent = true; GameState.AddMoney(Fare); }
            st.text = "Naav mein baitho";
            return false;
        }

        /// <summary>Rows to `to` and stops there. `each` runs every frame on the water; a text from it fails the mission.</summary>
        static IEnumerator RowTo(CoStep st, string text, Vector3 to, Func<string> each = null)
        {
            goal = to;
            bool home = to == Dock, rowed = false;
            while (true)
            {
                // got off at the jetty by himself on the way back: that is there
                if (home && rowed && P && P.CurrentMode == PlayerController.Mode.Normal && StoryKit.Flat(P.transform.position - Dock) < 25f) yield break;
                if (Rowing(st, text))
                {
                    rowed = true;
                    string why = each?.Invoke();
                    if (why != null) { st.fail = why; yield break; }
                    if (StoryKit.Flat(boat.transform.position - to) < (home ? 11f : 9f))
                    {
                        if (boat.Speed < 1.3f) yield break;
                        st.text = "Yahan ruko";
                    }
                }
                yield return null;
            }
        }

        /// <summary>Everyone off the boat and onto the ghat, behind a short black.</summary>
        static IEnumerator Ashore()
        {
            yield return StoryKit.Black(() =>
            {
                Vector3 land = StoryKit.Spot(Ghat);
                if (P && P.CurrentMode == PlayerController.Mode.Boat)
                {
                    if (BoatController.Driving) BoatController.Driving.ForceExit();
                    P.ExitBoat(land + Vector3.up * 0.1f);
                }
                for (int i = 0; i < crew.Count; i++) Off(crew[i].n, StoryKit.Spot(Ghat, 2f + 1.5f * i), land);
                crew.Clear();
                boat = null;
            });
        }

        // ------------------------------------------------------------------ 6.4 Wrong Left
        static Mission WrongLeft()
        {
            var m = StoryKit.New("s6_4", "Wrong Left", StoryKit.Spot(Ghat), "Verma ji ko naav mein ghumao. Jassi sikhayega.", "Naav bhi seedhi chali, dosti bhi", 400);
            m.onEnd += ok => BoatsHome();
            m.steps.Add(StoryKit.Talk(F, "Mallital ghat", GhatParty, "o1", "o2", "o3", "o4").Check());
            m.steps.Add(StoryKit.Do("Naav mein baitho", RowTour, RowTarget).Check());
            m.steps.Add(StoryKit.Talk(F, null, () => Put("jassi", StoryKit.Spot(Ghat, 2f), StoryKit.Spot(Ghat)), "e1", "e2", "e3", "e4", "e5", "e6"));
            return m;
        }

        static IEnumerator RowTour(CoStep st)
        {
            AtTheStand();
            crew.Add((Who("jassi", StoryKit.Spot(Ghat, 2f), Dock), 0));
            crew.Add((Who("rohan", StoryKit.Spot(Ghat, 4f), Dock), 1));
            crew.Add((Who("neha", StoryKit.Spot(Ghat, 5f), Dock), 2));
            coached = 0; coachAt = Time.time + 8f; turning = 0f;
            yield return RowTo(st, "Beech jheel tak naav chalao", PhotoStop, Coach);
            Hush();
            yield return StoryKit.Chat(F, "s1", "s2");
            yield return RowTo(st, "Naina Devi ke nazare tak chalo", FarStop, Coach);
            Hush();
            yield return StoryKit.Chat(F, "s3", "s4", "s5");
            yield return RowTo(st, "Wapas jetty pe aao", Dock, Coach);
            Hush();
            yield return Ashore();
        }

        // Jassi's lessons: he speaks up when the boat turns, and is wrong every time
        static int coached;
        static float coachAt, turning;

        static string Coach()
        {
            turning = Mathf.Abs(GameInput.Move.x) > 0.5f ? turning + Time.deltaTime : 0f;
            if (turning < 0.5f || Time.time < coachAt || StoryVoice.Speaking || coached > 2) return null;
            coachAt = Time.time + 13f;
            coached++;
            if (coached == 1) Aside("k1", "k1n"); else Aside(coached == 2 ? "k2" : "k3");
            return null;
        }

        // ------------------------------------------------------------------ 6.5 Where Is Golu?
        static Vector3 ByBand => StoryKit.Spot(Band, 2f);

        static Mission WhereIsGolu()
        {
            var m = StoryKit.New("s6_5", "Where Is Golu?", ByBand, "Laal topi waala bachcha kho gaya. Logon se poochho.", "Golu mil gaya, munh mein momo ke saath", 300);
            m.onEnd += ok => { Hush(); SendHome("bunty"); SendHome("sharma"); };
            m.steps.Add(StoryKit.Talk(F, "Bandstand, The Flats", BandParty, "m1", "m2", "m3", "m4").Check());
            m.steps.Add(Clue("Ghat ki taraf Dhanu ko dhoondo", "dhanu", new Vector3(82f, 748f, 46f), "c1").Check());
            m.steps.Add(Clue("Scooty waale Bunty ko dhoondo", "bunty", new Vector3(18f, 748f, 44f), "c2").Check());
            m.steps.Add(Clue("Akhbaar waale Sharma ji ko dhoondo", "sharma", new Vector3(8f, 748f, 4f), "c3").Check());
            m.steps.Add(StoryKit.Do("Golu ko Capitol ke paas dhoondo", FindGolu, () => Time.time > hintAt ? StoryKit.Spot(MaggiPoint, 2f) : (Vector3?)null).Check());
            m.steps.Add(StoryKit.Walk("Golu ko dadi ke paas le jaao", ByBand, 6f, () => new[]
            {
                Who("golu", StoryKit.Spot(MaggiPoint, 2f), Band), Who("jassi", StoryKit.Spot(MaggiPoint, 4f), Band),
            }, F, "w1", "w2", "w3").Check());
            m.steps.Add(StoryKit.Talk(F, null, BandEnd, "e7", "e8", "e9"));
            return m;
        }

        static StoryNpc BandParty()
        {
            var n = Put("neha", StoryKit.Spot(Band, 3.5f), ByBand);
            StoryKit.Beside(n, Put("rohan", StoryKit.Spot(Band, 5f), ByBand), 1f);
            StoryKit.Beside(n, Put("jassi", StoryKit.Spot(Band, 6f), ByBand), -1f);
            return n;
        }

        static StoryNpc BandEnd()
        {
            var n = Put("neha", StoryKit.Spot(Band, 3.5f), ByBand);
            StoryKit.Beside(n, Who("golu", StoryKit.Spot(Band, 5f), ByBand), 1f);
            StoryKit.Beside(n, Who("jassi", StoryKit.Spot(Band, 6f), ByBand), -1f);
            return n;
        }

        static float hintAt;   // the light-beam shows only after a while: first he looks for them himself

        /// <summary>One person who saw the boy: find them (no beam for 14 s), ask, hear where to look next. Jassi comes along.</summary>
        static CoStep Clue(string text, string id, Vector3 near, string line)
        {
            Vector3 At() => StoryKit.Spot(near);
            IEnumerator Run(CoStep st)
            {
                hintAt = Time.time + 14f;
                var n = Put(id, At(), Band);
                n.Mark("?");
                var j = Who("jassi", StoryKit.Spot(Band, 6f), Band);
                j.Follow(P ? P.transform : null);
                yield return StoryKit.Press(n.transform.position, "Golu ke baare mein poochho", 2.8f);
                n.Mark(null);
                if (P) Turn(n, P.transform.position);
                yield return StoryKit.Say(F, line);
            }
            return StoryKit.Do(text, Run, () => Time.time > hintAt ? At() : (Vector3?)null);
        }

        static IEnumerator FindGolu(CoStep st)
        {
            hintAt = Time.time + 14f;
            var g = Put("golu", StoryKit.Spot(MaggiPoint, 2f), MaggiPoint);
            var j = Who("jassi", StoryKit.Spot(Band, 6f), Band);
            j.Follow(P ? P.transform : null);
            yield return StoryKit.Press(g.transform.position, "Golu ko bulao", 2.8f);
            if (P) Turn(g, P.transform.position);
            yield return StoryKit.Chat(F, "f1", "f2");
        }

        // ------------------------------------------------------------------ 6.6 Caught in the Rain
        static Mission CaughtInTheRain()
        {
            var m = StoryKit.New("s6_6", "Caught in the Rain", StoryKit.Spot(Ghat), "Toofaan aa gaya. Jheel mein phanse logon ko laao.", "Aaj sab wapas aa gaye", 600);
            m.onBegin += step => StoryKit.Weather(WeatherSystem.Kind.Rain);
            m.onEnd += ok =>
            {
                BoatsHome();
                if (ok && WeatherSystem.Instance) WeatherSystem.Instance.Set(WeatherSystem.Kind.Cloudy);   // the storm is over with them home
            };
            m.steps.Add(StoryKit.Talk(F, "Mallital ghat", () => Put("jassi", StoryKit.Spot(Ghat, 2f), StoryKit.Spot(Ghat)), "r1", "r2", "r3", "r4", "r5").Check());
            m.steps.Add(StoryKit.Do("Naav mein baitho", Storm, RowTarget).Check());
            m.steps.Add(StoryKit.Talk(F, null, GhatParty, "h1", "h2", "h3", "h4"));
            return m;
        }

        static IEnumerator Storm(CoStep st)
        {
            AtTheStand();
            crew.Add((Who("jassi", StoryKit.Spot(Ghat, 2f), Dock), 0));
            // the Vermas' boat, out in the middle without its oars
            StoryNpc v = Put("rohan", StoryKit.Spot(Ghat, 4f), Dock), n = Put("neha", StoryKit.Spot(Ghat, 5f), Dock);
            adrift = boats.Length > 1 ? boats[boats.Length - 1] : null;
            if (adrift)
            {
                adrift.enabled = false;
                adrift.transform.position = new Vector3(Stuck.x, LakeArea.WaterY + 0.05f, Stuck.z);
                SitIn(adrift, v, 1);
                SitIn(adrift, n, 2);
            }
            // an own clock (a step's timeLimit would run on into the talk after it)
            float left = StormTime, gustAt = 0f, thunderAt = Time.time + 5f;
            bool said = false;
            Vector3 gust = Vector3.zero;
            st.progress = () => Clock(left);
            string Weather()
            {
                left -= Time.deltaTime;
                if (!said) { said = true; Aside("g1", "g2"); }
                if (Time.time > gustAt)   // the wind pushes the boat off its way, now here, now there
                {
                    gustAt = Time.time + UnityEngine.Random.Range(4f, 8f);
                    gust = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * UnityEngine.Random.Range(0.4f, 1.1f);
                }
                Vector3 next = boat.transform.position + gust * Time.deltaTime;
                if (LakeArea.ContainsInner(next)) boat.transform.position = next;
                if (adrift) adrift.transform.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.7f) * 6f, 40f, Mathf.Sin(Time.time * 1.3f) * 8f);
                if (Time.time > thunderAt) { thunderAt = Time.time + UnityEngine.Random.Range(9f, 16f); if (AudioManager.Instance) AudioManager.Instance.Thunder(); }
                return left <= 0f ? "Der ho gayi - police ki naav pehle pahunch gayi" : null;
            }

            yield return RowTo(st, "Phansi naav tak pahuncho", Stuck, Weather);
            if (st.fail != null) yield break;
            Hush();
            yield return StoryKit.Black(() =>
            {
                SitIn(boat, v, 1); SitIn(boat, n, 2);
                crew.Add((v, 1)); crew.Add((n, 2));
                if (adrift) adrift.enabled = true;
                adrift = null;
            });
            Aside("g3", "g4", "g5");
            yield return RowTo(st, "Sabko jetty tak wapas laao", Dock, Weather);
            if (st.fail != null) yield break;
            st.progress = null;
            yield return Ashore();
        }

        // ------------------------------------------------------------------ 6.7 Like Before
        static StoryRide rush;
        static Vector3 busStop;

        static Mission LikeBefore()
        {
            var m = StoryKit.New("s6_7", "Like Before", StoryKit.Spot(Ghat, 4f), "Verma ji ki bus chhootne waali hai", "Jassi aur Nikhil - pehle jaise", 700);
            m.onEnd += ok => { Hush(); rush = null; };
            m.steps.Add(StoryKit.Talk(F, "Mallital", () =>
            {
                StoryRide.Car("bus run", Ghat);   // behind the scene's opening black
                var n = Put("neha", StoryKit.Spot(Ghat, 6f), StoryKit.Spot(Ghat, 4f));
                StoryKit.Beside(n, Put("rohan", StoryKit.Spot(Ghat, 7f), Ghat), 1f);
                StoryKit.Beside(n, Put("jassi", StoryKit.Spot(Ghat, 8f), Ghat), -1f);
                return n;
            }, "t1", "t2", "t3", "t4").Check());
            m.steps.Add(StoryKit.Do("Gaadi mein baitho", Rush, () => rush == null ? (Vector3?)null : rush.Driven ? busStop : rush.Pos).Check());
            m.steps.Add(StoryKit.Talk(F, "Tallital Bus Stand", () =>
            {
                var s = Chapter2.StopFor(BusStand);
                var v = Put("rohan", s.kerb, s.road);
                StoryKit.Beside(v, Put("neha", s.kerb + s.along * 1.3f, s.road), 1f);
                StoryKit.Beside(v, Put("jassi", s.kerb - s.along * 1.3f, s.road), -1f);
                return v;
            }, "b1", "b2", "b3").Check());
            m.steps.Add(StoryKit.Do("", Maggi));
            return m;
        }

        /// <summary>Mallital to the bus stand with the Vermas and Jassi, before the bus leaves (its own clock, running only
        /// while he drives).</summary>
        static IEnumerator Rush(CoStep st)
        {
            rush = StoryRide.Car("bus run", Ghat);
            StoryKit.OnlyThis(rush);   // the three get into this one
            busStop = Chapter2.StopFor(BusStand).road;
            var s = Chapter2.StopFor(Ghat);
            var party = new[]
            {
                Put("jassi", s.kerb, s.road), Put("rohan", s.kerb + s.along * 1.4f, s.road), Put("neha", s.kerb + s.along * 2.6f, s.road),
            };
            float left = BusTime;
            bool aboard = false, said = false, late = false;
            st.progress = () => Clock(left);
            while (true)
            {
                if (rush == null || !rush.Alive) { st.fail = "Gaadi nahi rahi"; yield break; }
                if (rush.Driven)
                {
                    if (!aboard) { aboard = true; foreach (var n in party) rush.Board(n); }
                    if (!said) { said = true; Aside("u1", "u2", "u3", "u4", "u5"); }
                    st.text = "Bus chhootne se pehle bus stand pahuncho";
                    left -= Time.deltaTime;
                    if (left <= 0f) { st.fail = "Bus chhoot gayi"; yield break; }
                    if (!late && left < 60f && !StoryVoice.Speaking) { late = true; Aside("u_late"); }
                    if (StoryKit.Flat(rush.Pos - busStop) < 16f && rush.Speed < 1.2f) break;
                }
                else
                {
                    if (aboard) { aboard = false; foreach (var n in party) rush.Leave(n); }
                    st.text = "Gaadi mein baitho";
                }
                yield return null;
            }
            Hush();
            st.progress = null;
            foreach (var n in party) rush.Leave(n);
        }

        /// <summary>Back at Mallital, the two of them over a plate at Chai and Maggi Point.</summary>
        static IEnumerator Maggi(CoStep st)
        {
            yield return StoryKit.GetOff();
            yield return StoryKit.Later("Thodi der baad, Mallital", "A little later, Mallital", () =>
            {
                StoryNpc.Remove("rohan");
                StoryNpc.Remove("neha");
                StoryKit.Table(StoryKit.Spot(MaggiPoint, 3f), Stuck - MaggiPoint, out Vector3 a, out Vector3 b);
                StoryKit.Seat(Who("jassi", a, b), a, b);
                StoryKit.SeatPlayer(b, a);
            });
            yield return StoryKit.TalkNow(F, null, null, "q1", "q2", "q3", "q4", "q5", "e4", "q7", "e6");
            if (P) P.StandUp();
            var j = StoryNpc.Get("jassi");
            if (j && j.rig) j.rig.seated = false;
        }
    }
}
