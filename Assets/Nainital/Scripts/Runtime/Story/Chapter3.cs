using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// The way into Chapter 3 and Chapter 3 - The Boat Rescue (the bible's section B; 4 Dec 2026, owner: "tum aage ke missions
    /// bnaao..phir correction baad me krenge").
    ///   2.G Saving Up - Rs 10,000 in hand opens Chapter 3. Never a running mission, so every repeat job stays open meanwhile;
    ///       a new one fills it: cab fares (CabWork, below), with the hotel's taxi or any car he drives.
    ///   3.1 Bad Blood at the Ghat - he walks Rohan from the Flats to the Mallital ghat; Jassi the boatman's taunt (a choice);
    ///       then he overhears Jassi talk about him, from 4-9 m behind.
    ///   3.2 Man Overboard - Jassi falls off his boat about 34 m out; he swims there against the time, takes hold of him and
    ///       tows him back to the ghat. Friends. The boat is one of the ghat's own and goes back to its mooring.
    /// Lines: Tools/story/scenes/c3.json.
    /// </summary>
    public static class Chapter3
    {
        public const string File = "c3";
        /// <summary>The savings that open Chapter 3 (the bible: 20-30 thousand; its section E: less if that turns into a grind).</summary>
        public const int SavingGoal = 10000;
        public const string CabId = "j_cab";

        static PlayerController P => StoryKit.P;

        static readonly Vector3 Flats = new Vector3(45f, 748f, 16f);          // the bandstand on the Flats
        static readonly Vector3 Dock = new Vector3(98.4f, 747f, 47.9f);       // the Mallital boat stand's jetty, its end
        static Vector3 GhatAt => StoryKit.Spot(new Vector3(86.5f, 748.4f, 57.5f));
        static Vector3 JassiAt => StoryKit.Spot(new Vector3(90f, 748.4f, 58.5f));

        public static void Build(List<Mission> list)
        {
            list.Add(SavingUp());
            list.Add(BadBlood());
            list.Add(ManOverboard());

            StoryKit.Hours(CabId, 7f, 22f, "Taxi ki sawari");
            StoryKit.Hours("s3_1", 9f, 18f, "Mallital ghat");
            StoryKit.Hours("s3_2", 7f, 17f, "Mallital ghat");
            StoryKit.Host("s3_1", File, "rohan");
            StoryKit.Host("s3_2", File, "dhanu");
            StoryKit.Call("s2_2", File, new[] { "call_save1", "call_save2" }, "Ab paise jodo: taxi, tourist aur scooty ka kaam", "Now save up: taxi, tourist and scooty work");
            StoryKit.Call("s2_G", File, new[] { "call_ghat1", "call_ghat2" }, "Agla: The Flats, Mallital - ek tourist", "Next: the Flats, Mallital - a tourist");
            StoryKit.Call("s3_1", File, new[] { "call_next" }, "Agla: Mallital ghat", "Next: the Mallital ghat");
            Cutscene.Hooks["c3.fall"] = (c, s) => FallIn(c);
        }

        // ================================================================== 2.G Saving Up
        static Mission SavingUp()
        {
            var m = StoryKit.New("s2_G", "Saving Up", Vector3.zero, "Dus hazaar jud gaye", "Ab ghat pe bada kaam milega");
            m.autoStart = false;   // CabWork begins it once he has the money
            m.canBegin = step => GameState.Money >= SavingGoal ? null : Loc.F("Bachat: Rs {0} / Rs {1}", GameState.Money, SavingGoal);
            m.steps.Add(StoryKit.Do("", st => StoryKit.Chat(File, "save1", "save2")));
            return m;
        }

        // ------------------------------------------------------------------ a cab fare (j_cab)
        static readonly (string key, string en, Vector3 at)[] Places =
        {
            ("DSA Ground", "DSA Ground", new Vector3(15f, 0f, 138f)),
            ("Boat House Club", "Boat House Club", new Vector3(125f, 0f, 59f)),
            ("Naina Devi Temple", "Naina Devi Temple", new Vector3(-56f, 0f, -154f)),
            ("Tallital Bus Stand", "Tallital Bus Stand", new Vector3(877f, 0f, -1192f)),
            ("St. Francis Church", "St. Francis Church", new Vector3(842f, 0f, -765f)),
            ("Nainital Zoo", "Nainital Zoo", new Vector3(1232f, 0f, -1074f)),
            ("BD Pandey Hospital", "BD Pandey Hospital", new Vector3(-150f, 0f, 230f)),
            ("Eco Cave Garden", "Eco Cave Garden", new Vector3(-937f, 0f, 182f)),
            ("Bara Patthar", "Bara Patthar", new Vector3(-1252f, 0f, -126f)),
            ("Raj Bhavan", "Raj Bhavan", new Vector3(188f, 0f, -1815f)),
            ("Snow View", "Snow View", new Vector3(706f, 0f, 582f)),
            ("Lovers Point", "Lovers Point", new Vector3(-1424f, 0f, -378f)),
            ("Sariyatal", "Sariyatal", new Vector3(-2336f, 0f, -1225f)),
            ("Khurpatal", "Khurpatal", new Vector3(-2618f, 0f, -2168f)),
            ("Himalaya Darshan", "Himalaya Darshan", new Vector3(-342f, 0f, 1376f)),
        };

        /// <summary>One fare: the passenger gets into the car he drives, off to their place, paid by the way's length (Rs 500-1,200),
        /// less Rs 100 a knock; a smooth quick ride brings a tip. The next passenger stands near by a little later.</summary>
        public static Mission CabJob(StoryNpc fare, bool female)
        {
            var t = new Trip(fare, female);
            var m = new Mission { id = CabId, title = "Taxi ki sawari", intro = "", story = false, quiet = true };
            m.onBegin = step => { StoryRules.NoCombat = true; StoryRules.Apply(); VehicleDamage.Knocked += t.Hit; };
            m.onEnd = ok =>
            {
                VehicleDamage.Knocked -= t.Hit;
                t.End(ok);
                StoryRules.NoCombat = false; StoryRules.Apply();
                CabWork.Done();
            };
            m.steps.Add(new CoStep("Gaadi mein baitho", t.Run, () => t.Target) { progress = t.Status });
            return m;
        }

        class Trip
        {
            const int PerKnock = 100, Least = 200, Tip = 100;
            readonly StoryNpc n;
            readonly bool female;
            CarController car;
            VehicleParts vp;
            int seat = -1, hits, fare;
            bool riding, hidden;
            float from, par, barkAt;
            string place = "";
            Vector3 stop;

            public Trip(StoryNpc n, bool female) { this.n = n; this.female = female; }

            bool Driving => P && car && P.CurrentMode == PlayerController.Mode.Vehicle && P.Car == car;
            int Pay => Mathf.Max(Least, fare - hits * PerKnock);
            public string Status() => riding ? $"({place}, Rs {Pay})" : "";
            public Vector3? Target => riding ? (Driving || !car ? stop : car.transform.position)
                                             : P && P.CurrentMode == PlayerController.Mode.Vehicle || !CabWork.TaxiAt.HasValue ? (n ? n.transform.position : (Vector3?)null) : CabWork.TaxiAt;

            public void Hit(VehicleDamage d, float dv, Vector3 at)
            {
                if (!riding || !car || !d || d.gameObject != car.gameObject) return;
                hits++;
                if (n && !hidden && Time.time > barkAt) { barkAt = Time.time + 7f; n.Bark(File, female ? "cab_bump_f" : "cab_bump_m"); }
            }

            /// <summary>Where to: a place some 0.5-2.3 km of road away (else the nearest there is).</summary>
            void Pick()
            {
                Vector3 me = n.transform.position;
                var order = new List<(string key, string en, Vector3 at)>(Places);
                for (int i = order.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
                var path = new List<Vector3>();
                float best = float.MaxValue;
                foreach (var p in order)
                {
                    float d = StoryKit.Flat(p.at - me);
                    if (d < 350f || d > 2000f) continue;
                    var s = Chapter2.StopFor(p.at);
                    if (!s.ok || !RoadRoute.Find(me, s.road, path, 40000)) continue;
                    float len = 0f;
                    for (int i = 1; i < path.Count; i++) len += StoryKit.Flat(path[i] - path[i - 1]);
                    if (len < 450f || len >= best) continue;
                    best = len; stop = s.road; place = Loc.L(p.key, p.en);
                    if (len < 2300f) break;
                }
                if (best == float.MaxValue)
                {
                    // out where no place is near: a stretch down the road
                    int k = RoadRoute.SpawnNode(me, 500f, 900f, null);
                    stop = k >= 0 ? RoadRoute.Pos(k) : me;
                    place = Loc.L("Thoda aage", "A little way on");
                    best = 800f;
                }
                fare = Mathf.Clamp(Mathf.RoundToInt((350f + best * 0.5f) / 50f) * 50, 500, 1200);
                par = best / 7f + 30f;
            }

            public IEnumerator Run(CoStep st)
            {
                if (!n) { st.fail = "Sawari chali gayi"; yield break; }
                n.Mark(null);
                n.talk = null;
                n.Bark(File, female ? "cab_ask_f" : "cab_ask_m");
                Pick();
                if (P && P.CurrentMode == PlayerController.Mode.Normal) n.Follow(P.transform);
                float away = 0f;
                while (true)
                {
                    if (!n) { st.fail = "Sawari chali gayi"; yield break; }
                    var c = P && P.CurrentMode == PlayerController.Mode.Vehicle && !P.Boarding ? P.Car : null;
                    if (c && c.Speed < 1.2f && StoryKit.Flat(c.transform.position - n.transform.position) < 13f) { car = c; break; }
                    st.text = c ? "Sawari ke paas gaadi roko" : "Gaadi mein baitho";
                    away = P && StoryKit.Flat(P.transform.position - n.transform.position) > 110f ? away + Time.deltaTime : 0f;
                    if (away > 8f) { st.fail = "Sawari peeche chhoot gayi"; yield break; }
                    yield return null;
                }
                n.Follow(null);
                bool at = false;
                n.WalkTo(StoryKit.Floor(car.transform.position - car.transform.right * 1.9f + Vector3.up * 0.5f), () => at = true);
                for (float w = 0f; w < 4f && !at; w += Time.deltaTime) yield return null;
                if (!n || !car) { st.fail = "Sawari chali gayi"; yield break; }
                GetIn();
                riding = true;
                from = Time.time;
                st.text = "Sawari ko uski jagah chhodo";
                StoryUI.Ensure().Place(place, 3.5f);
                float off = 0f;
                while (true)
                {
                    var dmg = car ? car.GetComponent<VehicleDamage>() : null;
                    if (!car || (dmg && dmg.Wrecked)) { st.fail = "Gaadi toot gayi"; yield break; }
                    if (Driving)
                    {
                        off = 0f;
                        st.text = "Sawari ko uski jagah chhodo";
                        if (StoryKit.Flat(car.transform.position - stop) < 15f && car.Speed < 1f) break;
                    }
                    else
                    {
                        st.text = "Gaadi mein wapas baitho";
                        if ((off += Time.deltaTime) > 30f) { st.fail = "Sawari ko chhod diya"; yield break; }
                    }
                    yield return null;
                }
                bool quick = hits == 0 && Time.time - from < par;
                int pay = Pay + (quick ? Tip : 0);
                GetOut();
                GameState.AddMoney(pay);
                GameEvents.ShowToast(Loc.F(quick ? "Kiraya Rs {0} - tip ke saath!" : "Kiraya: Rs {0}", pay), 3f);
                if (n) n.Bark(File, female ? "cab_end_f" : "cab_end_m");
            }

            void GetIn()
            {
                vp = car.GetComponentInChildren<VehicleParts>();
                seat = -1;
                float z = float.MaxValue;
                if (vp && vp.HasSetup)
                    for (int i = 1; i < vp.SeatCount; i++) if (vp.IsFree(i) && vp.SeatLocal(i).z < z) { z = vp.SeatLocal(i).z; seat = i; }
                if (seat > 0) { n.enabled = false; vp.Sit(n.transform, n.rig, seat); }
                else { hidden = true; n.gameObject.SetActive(false); }   // a car with no seat to show: inside all the same
            }

            void GetOut()
            {
                riding = false;
                if (!n) return;
                Vector3 at = car ? car.transform.position - car.transform.right * 2f : n.transform.position;
                if (seat > 0 && vp) { at = vp.WayOut(seat, out _); vp.Leave(n.transform); }
                n.transform.SetParent(null, true);
                n.gameObject.SetActive(true);
                n.Place(at, car ? -car.transform.right : n.transform.forward);
                n.enabled = true;
                StoryKit.Stand(n);
                seat = -1; hidden = false;
            }

            /// <summary>Over: paid, the passenger walks off and is gone once nobody looks; failed, gone with the job.</summary>
            public void End(bool paid)
            {
                if (!n) return;
                if (seat > 0 || hidden) GetOut();
                n.Follow(null);
                if (!paid) { StoryNpc.Remove(n.id); return; }
                if (car) n.WalkTo(StoryWalker.Ground(n.transform.position + Vector3.ProjectOnPlane(n.transform.position - car.transform.position, Vector3.up).normalized * 9f + Vector3.up * 1.5f));
                n.gameObject.AddComponent<StoryFarewell>().id = n.id;
            }
        }

        // ================================================================== 3.1 Bad Blood at the Ghat
        static Mission BadBlood()
        {
            var m = StoryKit.New("s3_1", "Bad Blood at the Ghat", StoryKit.Spot(Flats, 5f), "Ek tourist ko naav chahiye", "Commission mila - par Jassi naraz hai", 300);
            m.steps.Add(StoryKit.Card("Adhyaay Teen: Naav aur Dosti", "Chapter Three: The Boat Rescue", File, "n3"));
            m.steps.Add(StoryKit.Talk(File, "The Flats, Mallital", Rohan, "r1", "nik_r1").Check());
            m.steps.Add(StoryKit.Walk("Rohan ko Mallital ghat le jaao", GhatAt, 6f, () => new[] { Rohan() }, File, "r_walk1", "nik_walk1", "r_walk2").Check());
            m.steps.Add(StoryKit.Talk(File, "Mallital ghat", JassiWithRohan, "j1", "?taunt", ":chup", "j_chup", ">after", ":rasta", "j_rasta", ">after", ":biz", "j_biz", ":after", "r2", "j2").Check());
            m.steps.Add(StoryKit.Do("Chhupke se suno, Jassi kya keh raha hai", Overhear, () => listenAt).Check());
            return m;
        }

        /// <summary>Rohan where he stands now; after a fail, anew beside the player.</summary>
        static StoryNpc Rohan()
        {
            var n = StoryNpc.Get("rohan");
            Vector3 me = P ? P.transform.position : Flats;
            return StoryKit.Person(File, "rohan", n ? n.transform.position : StoryKit.Spot(me, 1.5f), me);
        }

        static StoryNpc JassiWithRohan()
        {
            var j = StoryKit.Person(File, "jassi", JassiAt, GhatAt);
            StoryKit.Beside(j, Rohan(), -1f);
            return j;
        }

        static Vector3? listenAt;

        /// <summary>Jassi and Dhanu talk a little way off, Jassi's back to him: in reach of the words (4-9 m) the lines come one
        /// after another; too close and Jassi turns round, and it starts again.</summary>
        static IEnumerator Overhear(CoStep st)
        {
            const float tooNear = 3.4f, far = 9.5f;
            Vector3 ghat = GhatAt, at = StoryKit.Spot(new Vector3(73f, 748.4f, 64f));
            Vector3 on = Vector3.ProjectOnPlane(at - ghat, Vector3.up).normalized;
            if (on.sqrMagnitude < 0.5f) on = Vector3.left;
            var r = StoryNpc.Get("rohan");
            if (r) r.WalkTo(StoryKit.Floor(new Vector3(99.8f, 749.5f, 57f)));   // off to his boat
            var j = StoryKit.Person(File, "jassi", at, at + on);
            var dh = StoryKit.Person(File, "dhanu", at + on * 1.25f, at);
            j.lookRadius = dh.lookRadius = 0f;   // they do not notice him
            listenAt = StoryKit.Spot(at - on * 6.5f);

            string[] lines = { "e1", "e2", "e3" };
            int i = 0;
            float close = 0f;
            float D() => P && j ? StoryKit.Flat(P.transform.position - j.transform.position) : far + 1f;
            st.progress01 = () => i / (float)lines.Length;
            st.progress = () => D() < tooNear ? Loc.L("(Zyada paas - dekh lega!)", "(Too close - he'll see you!)")
                              : D() > far ? Loc.L("(Thoda paas jaao)", "(Go a little closer)") : Loc.L("(Sunte raho)", "(Keep listening)");
            while (i < lines.Length)
            {
                if (!j) { st.fail = "Jassi chala gaya"; yield break; }
                float d = D();
                close = d < tooNear ? close + Time.deltaTime : 0f;
                if (close > 1f)
                {
                    j.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(P.transform.position - j.transform.position, Vector3.up).normalized);
                    yield return StoryKit.Say(File, "seen");
                    while (D() < tooNear + 1.5f) yield return null;
                    if (j) j.transform.rotation = Quaternion.LookRotation(on);
                    i = 0; close = 0f;
                }
                else if (d >= tooNear && d <= far)
                {
                    yield return StoryKit.Say(File, lines[i]);
                    if (D() <= far + 1.5f) i++;   // walked off in the middle: that one again
                }
                yield return null;
            }
            yield return StoryKit.Say(File, "nik_e");
        }

        // ================================================================== 3.2 Man Overboard
        const float SwimTime = 70f, TowTime = 80f;
        /// <summary>Tests: the E that takes hold of Jassi.</summary>
        public static bool TestPress;

        static Mission ManOverboard()
        {
            var m = StoryKit.New("s3_2", "Man Overboard", GhatAt, "Jheel mein kuch gadbad hai", "Naya dost: Jassi. Number phone mein save ho gaya");
            m.onEnd += ok => PutBack();
            m.steps.Add(StoryKit.Talk(File, "Mallital ghat", () => StoryKit.Person(File, "dhanu", StoryKit.Spot(GhatAt, 1.5f), GhatAt), "wd1"));
            m.steps.Add(StoryKit.Do("", st => Fall()).Check());
            m.steps.Add(StoryKit.Do("Jheel mein koodo aur Jassi tak tairo", Swim, () => wet).Check());
            m.steps.Add(StoryKit.Do("Jassi ko ghat tak lao", Tow, () => Dock));
            m.steps.Add(StoryKit.Talk(File, null, () => StoryKit.Person(File, "jassi", JassiAt, P ? P.transform.position : GhatAt), "a1", "nik_a1", "a2", "nik_a2", "a3").Check());
            return m;
        }

        // ------------------------------------------------------------------ the boat, taken from the stand and given back
        static BoatController boat;
        static Vector3 boatHome;
        static Quaternion boatTurn;
        static readonly List<BoatController> held = new List<BoatController>();
        static Coroutine bob;
        static float swimWas = -1f;
        static Vector3 wet;          // where Jassi is in the water

        static float Water => LakeArea.Instance ? LakeArea.WaterY : Dock.y - 0.6f;

        /// <summary>One of the ghat's boats out on the open water with Rohan and Neha in it; the others cannot be hired meanwhile
        /// (this is a swim, and E by the jetty must not row off).</summary>
        static void TakeBoat()
        {
            if (boat) return;
            foreach (var b in UnityEngine.Object.FindObjectsByType<BoatController>(FindObjectsSortMode.None))
            {
                if (!b.enabled || BoatController.Driving == b || StoryKit.Flat(b.transform.position - Dock) > 45f) continue;
                held.Add(b);
                if (!boat || b.transform.position.z < boat.transform.position.z) boat = b;   // the outermost one
            }
            foreach (var b in held) b.enabled = false;
            Vector3 to = Dock + Quaternion.Euler(0f, 165f, 0f) * Vector3.forward * 30f;
            foreach (float d in new[] { 34f, 30f, 26f })
            {
                bool ok = false;
                foreach (float deg in new[] { 165f, 180f, 150f, 195f })
                {
                    Vector3 q = Dock + Quaternion.Euler(0f, deg, 0f) * Vector3.forward * d;
                    if (!LakeArea.ContainsInner(q)) continue;
                    to = q; ok = true;
                    break;
                }
                if (ok) break;
            }
            to.y = Water + 0.05f;
            if (!boat) { wet = to; return; }
            boatHome = boat.transform.position;
            boatTurn = boat.transform.rotation;
            Vector3 outward = Vector3.ProjectOnPlane(to - Dock, Vector3.up).normalized;
            boat.transform.SetPositionAndRotation(to, Quaternion.LookRotation(Vector3.Cross(Vector3.up, outward)));   // side on to the ghat
            bob =StoryMissions.Run(Bob(boat.transform, to));
            Aboard("neha", new Vector3(-0.3f, -0.17f, 0.75f), true, false);
            Aboard("rohan", new Vector3(0.3f, -0.17f, 0.75f), true, false);
        }

        static IEnumerator Bob(Transform t, Vector3 at)
        {
            float yaw = t.eulerAngles.y, a = 0f;
            while (t)
            {
                a += Time.deltaTime;
                t.SetPositionAndRotation(new Vector3(at.x, at.y + Mathf.Sin(a * 1.3f) * 0.05f, at.z), Quaternion.Euler(Mathf.Sin(a * 1.1f) * 2f, yaw, Mathf.Sin(a * 0.9f) * 4f));
                yield return null;
            }
        }

        static StoryNpc Aboard(string id, Vector3 local, bool back, bool rows)
        {
            var n = StoryKit.Person(File, id, GhatAt, Dock);   // made on land, then into the boat
            if (!n || !boat) return n;
            n.enabled = false;
            if (n.rig) { n.rig.speed = 0f; n.rig.grounded = true; n.rig.seated = !rows; n.rig.rowing = rows; }
            n.transform.SetParent(boat.transform, false);
            n.transform.localPosition = local;
            n.transform.localRotation = Quaternion.Euler(0f, back ? 180f : 0f, 0f);
            return n;
        }

        /// <summary>The boats hired out again, his swimming as it was. Safe to call at any time.</summary>
        static void PutBack()
        {
            if (swimWas > 0f && P) P.swimSpeed = swimWas;
            swimWas = -1f;
            if (bob != null) StoryMissions.Stop(bob);
            bob = null;
            if (boat) boat.transform.SetPositionAndRotation(boatHome, boatTurn);
            boat = null;
            foreach (var b in held) if (b) b.enabled = true;
            held.Clear();
            if (StoryUI.Instance) StoryUI.Instance.Hint(null, null);
        }

        static float YawTo(Vector3 from, Vector3 to)
        {
            Vector3 d = Vector3.ProjectOnPlane(to - from, Vector3.up);
            return d.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(d).eulerAngles.y : 0f;
        }

        // ------------------------------------------------------------------ he falls
        static IEnumerator Fall()
        {
            TakeBoat();
            if (!boat) yield break;   // no boat at the stand: straight to the swim
            Aboard("jassi", boat.seat ? boat.seat.localPosition : new Vector3(0f, -0.05f, -0.45f), false, true);
            Vector3 b = boat.transform.position;
            wet = b;
            if (P) SaveGame.Place(P, GhatAt + Vector3.up * 0.1f, YawTo(GhatAt, b));
            var s = new C35Shots(File, "c3_2_fall").Open();
            s.At(new Vector3(Dock.x + 2.5f, Water + 2.4f, Dock.z - 1f), b + Vector3.up * 0.7f, 30f).Place("Naini Jheel", "Naini Lake").Light().Wait(1.1f);
            // (the boat's own frame, worked out now: as a scene's prop the people's looks would be put on the boat)
            Vector3 In(float x, float y, float z) => boat.transform.TransformPoint(new Vector3(x, y, z));
            s.At(In(2.9f, 1.25f, 2.0f), In(0f, 0.95f, 0.25f), 40f).Say("w1");
            s.Of("jassi", new Vector3(1.5f, 1.0f, 1.5f), 36f).Say("w2");
            s.At(In(5.0f, 1.6f, -1.6f), In(1.1f, 0.4f, -0.4f), 44f).Call("c3.fall").Say("w3");
            s.Of("player", new Vector3(-0.7f, 1.6f, 2.0f), 40f).Say("nik_w");
            yield return s.Play();
            if (StoryNpc.Get("jassi") && StoryNpc.Get("jassi").transform.parent) Sink();   // (skipped past the fall)
        }

        /// <summary>Over the side, a splash, and he treads water.</summary>
        static IEnumerator FallIn(Cutscene c)
        {
            var j = StoryNpc.Get("jassi");
            if (!j || !boat) yield break;
            Vector3 a = j.transform.position, side = boat.transform.right, to = boat.transform.position + side * 2.1f - boat.transform.forward * 0.4f;
            to.y = Water - 1.35f;
            j.transform.SetParent(null, true);
            if (j.rig) { j.rig.rowing = j.rig.seated = false; j.rig.grounded = false; }
            Quaternion q = j.transform.rotation;
            for (float t = 0f; t < 1f && !c.Skipping; t += Time.unscaledDeltaTime / 0.75f)
            {
                j.transform.position = Vector3.Lerp(a, to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.4f);
                j.transform.rotation = Quaternion.AngleAxis(-65f * t, boat.transform.forward) * q;
                yield return null;
            }
            GameEvents.RaiseSplash(new Vector3(to.x, Water, to.z));
            Sink();
        }

        /// <summary>Jassi in the water beside the boat, afloat.</summary>
        static StoryNpc Sink()
        {
            if (boat) wet = boat.transform.position + boat.transform.right * 2.6f - boat.transform.forward * 0.4f;
            wet.y = Water;
            var j = StoryNpc.Get("jassi");
            if (!j) j = StoryKit.Person(File, "jassi", GhatAt, Dock);
            j.enabled = false;
            j.transform.SetParent(null, true);
            j.transform.SetPositionAndRotation(wet + Vector3.down * 1.35f, Quaternion.Euler(0f, YawTo(wet, Dock), 0f));
            if (j.rig) { j.rig.rowing = j.rig.seated = false; j.rig.swimming = j.rig.grounded = true; j.rig.speed = 0f; }
            return j;
        }

        // ------------------------------------------------------------------ the rescue
        static IEnumerator Swim(CoStep st)
        {
            // after a fail it begins again here: the boat out, Jassi in the water, he on the ghat
            if (!boat && held.Count == 0) TakeBoat();
            var j = Sink();
            if (P && (P.InWater || P.CurrentMode != PlayerController.Mode.Normal || StoryKit.Flat(P.transform.position - GhatAt) > 35f))
            {
                yield return StoryKit.GetOff();
                yield return StoryKit.Black(() => SaveGame.Place(P, GhatAt + Vector3.up * 0.1f, YawTo(GhatAt, wet)));
            }
            var ui = StoryUI.Ensure();
            float left = SwimTime, a = 0f;
            int cries = 0;
            st.progress = () => $"({Mathf.CeilToInt(left)} s)";
            st.progress01 = () => Mathf.Clamp01(left / SwimTime);
            TestPress = false;
            while (true)
            {
                if (!j) j = Sink();
                left -= Time.deltaTime;
                a += Time.deltaTime;
                if (left <= 0f) { ui.Hint(null, null); st.fail = "Der ho gayi - Jassi tak nahi pahunche"; yield break; }
                // he sinks a little lower as the time runs out
                j.transform.position = new Vector3(wet.x + Mathf.Sin(a * 0.7f) * 0.15f, Water - Mathf.Lerp(1.62f, 1.35f, left / SwimTime) + Mathf.Sin(a * 2.3f) * 0.06f, wet.z);
                if (cries == 0 && a > 2.5f) { cries = 1; StoryMissions.Run(StoryKit.Say(File, "help1")); }
                else if (cries == 1 && left < SwimTime * 0.45f) { cries = 2; StoryMissions.Run(StoryKit.Say(File, "help2")); }
                bool near = P && P.InWater && StoryKit.Flat(P.transform.position - j.transform.position) < 2.6f;
                ui.Hint(near ? GameInput.KeyName("E") : null, near ? Loc.L("Jassi ko pakdo", "Grab Jassi") : null);
                if (near)
                {
                    GameInput.AskUse("Pakdo");   // the phone's button
                    if (GameInput.InteractPressed || TestPress) break;
                }
                yield return null;
            }
            TestPress = false;
            ui.Hint(null, null);
        }

        /// <summary>Back to the ghat with Jassi in tow, slower than alone; then both on dry ground behind a short black.</summary>
        static IEnumerator Tow(CoStep st)
        {
            var j = StoryNpc.Get("jassi");
            if (!P || !j) { st.fail = "Jassi haath se chhoot gaya"; yield break; }
            swimWas = P.swimSpeed;
            P.swimSpeed = swimWas * 0.75f;
            StoryMissions.Run(StoryKit.Say(File, "nik_got"));
            float left = TowTime, dry = 0f;
            st.progress = () => $"({Mathf.CeilToInt(left)} s)";
            while (true)
            {
                if (!j) { st.fail = "Jassi haath se chhoot gaya"; yield break; }
                left -= Time.deltaTime;
                if (left <= 0f) { st.fail = "Der ho gayi - kinare tak nahi pahunche"; yield break; }
                var me = P.transform;
                Vector3 at = me.position - me.forward * 0.95f + me.right * 0.35f;
                float k = 1f - Mathf.Exp(-7f * Time.deltaTime);
                j.transform.SetPositionAndRotation(Vector3.Lerp(j.transform.position, at, k), Quaternion.Slerp(j.transform.rotation, me.rotation, k));
                if (j.rig) j.rig.speed = P.Rig ? P.Rig.speed : 0f;
                dry = P.InWater ? 0f : dry + Time.deltaTime;
                if (StoryKit.Flat(me.position - Dock) < 8.5f || dry > 0.5f) break;   // at the jetty, or out of the water anywhere
                yield return null;
            }
            yield return StoryKit.Black(Ashore, 0.6f);
        }

        static void Ashore()
        {
            PutBack();
            Vector3 at = JassiAt, me = at + Vector3.ProjectOnPlane(GhatAt - at, Vector3.up).normalized * 1.7f;
            var j = StoryKit.Person(File, "jassi", at, me);
            if (j && j.rig) j.rig.rowing = false;
            StoryKit.Person(File, "neha", StoryKit.Spot(at, 3f), at);
            StoryKit.Person(File, "rohan", StoryKit.Spot(at, 4.5f), at);
            if (P) SaveGame.Place(P, StoryKit.Floor(me + Vector3.up) + Vector3.up * 0.1f, YawTo(me, at));
            if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SnapBehind();
        }
    }

    /// <summary>
    /// Work for the savings (2.G) and after it: from 2.2 on, between 7 AM and 10 PM, someone with a "?" waits for a cab at a kerb
    /// not far from him, the hotel's taxi standing by unless he has a car. E on them starts the ride; from the car, the horn
    /// calls them over. While 2.G is the story's next, what he has saved shows whenever it grows, and 2.G ends by itself once
    /// he has Chapter3.SavingGoal. The tourist and rental jobs go on as before (Chapter1World).
    /// </summary>
    public class CabWork : MonoBehaviour
    {
        static CabWork inst;
        static int count;
        string id;
        bool female, hail, told;
        float next, fareAt = 20f;
        int money = -1;
        StoryRide taxi;

        static readonly (string look, bool female, bool elder)[] Looks =
        {
            ("m_old_sweater", false, true), ("f_young_denim", true, false), ("m_old_kurta", false, true), ("f_old_salwar", true, true),
            ("m_man_flannel", false, false), ("f_young_hoodie", true, false), ("goan_didi", true, false), ("goan_mistri", false, false),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (inst) return;
            var go = new GameObject("Cab work");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<CabWork>();
        }

        /// <summary>The taxi standing by the passenger (null: none).</summary>
        public static Vector3? TaxiAt => inst && inst.taxi != null && inst.taxi.Alive ? inst.taxi.Pos : (Vector3?)null;

        /// <summary>A ride ended: the next passenger a little later.</summary>
        public static void Done() { if (inst) { inst.id = null; inst.fareAt = Time.time + 8f; } }

        void Take()
        {
            var n = StoryNpc.Get(id);
            var mm = MissionManager.Instance;
            if (n && mm && mm.Active == null) mm.Begin(Chapter3.CabJob(n, female));
        }

        void Drop(float wait)
        {
            if (id != null) StoryNpc.Remove(id);
            id = null; hail = false;
            fareAt = Time.time + wait;
        }

        void Update()
        {
            if (hail && GameInput.HornPressed && !GameInput.UiBlocking) { hail = false; Take(); return; }
            if (Time.time < next) return;
            next = Time.time + 0.5f;
            var mm = MissionManager.Instance;
            var p = PlayerController.Instance;
            bool playing = !FrontEnd.Instance || FrontEnd.Instance.Current == FrontEnd.State.Playing;
            if (!mm || !p || !playing || !GameAssets.AtlasMaterial) return;
            if (!GameState.IsDone("s2_2")) { if (id != null) Drop(20f); return; }
            bool free = mm.Active == null && !Cutscene.Playing && !StoryDirector.Current;
            Savings(mm, p, free);
            if (mm.Active != null && mm.Active.id == Chapter3.CabId) { hail = false; return; }   // riding: the job has them
            Fare(p, free);
        }

        void Savings(MissionManager mm, PlayerController p, bool free)
        {
            var n = StoryMissions.Next;
            if (n == null || n.id != "s2_G") { money = -1; return; }
            int now = GameState.Money;
            if (now >= Chapter3.SavingGoal)
            {
                if (free && !GameInput.UiBlocking && !StoryVoice.Speaking && p.CurrentMode != PlayerController.Mode.Dead) mm.Begin(n);
                return;
            }
            if (money >= 0 && now > money) StoryUI.Ensure().Objective(Loc.F("Bachat: Rs {0} / Rs {1}", now, Chapter3.SavingGoal), 5f);
            money = now;
        }

        void Fare(PlayerController p, bool free)
        {
            var n = id != null ? StoryNpc.Get(id) : null;
            if (!MissionHours.IsOpen(Chapter3.CabId)) { if (id != null) Drop(5f); hail = false; return; }
            if (n && StoryKit.Flat(n.transform.position - p.transform.position) > (free ? 260f : 120f)) { Drop(5f); n = null; }
            if (!n)
            {
                hail = told = false;
                id = null;
                if (free && Time.time > fareAt) Spawn(p);
                return;
            }
            n.Mark(free ? "?" : null);
            n.talkPrompt = "Sawari se baat karo";
            n.talk = free ? (Action)Take : null;
            // beside his car: the horn
            var car = p.CurrentMode == PlayerController.Mode.Vehicle && !p.Boarding ? p.Car : null;
            hail = free && car && car.Speed < 1.5f && StoryKit.Flat(car.transform.position - n.transform.position) < 13f;
            if (hail && !told) { told = true; StoryUI.Ensure().Objective(Loc.L("Horn bajao - sawari baith jayegi", "Sound the horn - the passenger gets in"), 4f); }
            if (!hail) told = false;
        }

        void Spawn(PlayerController p)
        {
            fareAt = Time.time + 4f;   // (no place found: again in a moment)
            if (!RoadRoute.ReadyAny()) return;
            int k = RoadRoute.SpawnNode(p.transform.position, 45f, 170f, Camera.main);
            if (k < 0 || RoadRoute.Width(k) < 3.4f) return;
            var s = Chapter2.StopFor(RoadRoute.Pos(k));
            if (!s.ok) return;
            var w = Looks[UnityEngine.Random.Range(0, Looks.Length)];
            female = w.female;
            id = "cab_fare_" + ++count;
            StoryNpc.Spawn(id, w.look, w.female, w.elder, s.kerb, s.road - s.kerb, "Cab sawari", "Passenger", new Color(0.95f, 0.85f, 0.55f));
            // the hotel's taxi by them, unless he drives or it is here already
            if (p.CurrentMode == PlayerController.Mode.Vehicle) return;
            if (taxi != null && taxi.Alive && StoryKit.Flat(taxi.Pos - s.road) < 60f) return;
            if (taxi != null && taxi.go && !taxi.Driven && StoryKit.Flat(taxi.Pos - p.transform.position) > 90f) Destroy(taxi.go);
            taxi = StoryRide.Car("hotel_taxi_" + count, s.road + s.along * 8f);
        }
    }

    /// <summary>A scene with shots of its own, put together from a scene file's lines; the people are the story's own, where they
    /// stand (chapters 3 and 5).</summary>
    internal sealed class C35Shots
    {
        readonly string file;
        readonly Cutscene.StoryScript s;

        public C35Shots(string file, string id)
        {
            this.file = file;
            s = new Cutscene.StoryScript { id = id, playerKey = "Nikhil", playerEn = "Nikhil", skippable = true };
            var src = Cutscene.Load(file);
            if (src != null)
                foreach (var a in src.actors)
                    s.actors.Add(new Cutscene.ActorDef { name = a.name, nameKey = a.nameKey, nameEn = a.nameEn, color = a.color, prop = true });
        }

        C35Shots Add(Cutscene.Step st) { s.steps.Add(st); return this; }
        static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };

        public C35Shots Open() => Add(new Cutscene.Step { op = "fade", v = "1", t = 0f }).Add(new Cutscene.Step { op = "bars", v = "1" });
        public C35Shots Light(float t = 0.6f) => Add(new Cutscene.Step { op = "fade", v = "0", t = t });
        public C35Shots Dark(float t = 0.6f) => Add(new Cutscene.Step { op = "fade", v = "1", t = t });
        public C35Shots Wait(float t) => Add(new Cutscene.Step { op = "wait", t = t });
        public C35Shots Place(string key, string en) => Add(new Cutscene.Step { op = "placecard", key = key, en = en, t = 3.2f });
        /// <summary>Nikhil is not in it: his body out of sight till the scene ends.</summary>
        public C35Shots WithoutNikhil() => Add(new Cutscene.Step { op = "player", v = "hide" });
        /// <summary>A shot in a person's (or a thing's) own frame: x right, y up, z ahead; looks at the face unless told.</summary>
        public C35Shots Of(string who, Vector3 pos, float fov, Vector3? look = null, float t = 0f) =>
            Add(new Cutscene.Step { op = "cam", of = who, pos = V(pos), look = look.HasValue ? V(look.Value) : null, fov = fov, t = t });
        public C35Shots At(Vector3 pos, Vector3 look, float fov, float t = 0f) =>
            Add(new Cutscene.Step { op = "cam", pos = V(pos), look = V(look), fov = fov, t = t });
        public C35Shots Call(string hook, bool wait = true) => Add(new Cutscene.Step { op = "call", name = hook, wait = wait });

        public C35Shots Say(string line)
        {
            var l = StoryTalk.Line(file, line);
            if (l == null) { Debug.LogWarning($"[Nainital] story: no line '{line}' in {file}"); return this; }
            return Add(l);
        }

        /// <summary>Plays it and waits. `black`: the screen stays black after it (the next card lifts it).</summary>
        public IEnumerator Play(bool black = false)
        {
            while (Cutscene.Playing || StoryDirector.Current) yield return null;
            Add(new Cutscene.Step { op = "bars", v = "0" });
            bool done = false;
            if (Cutscene.Play(s, () => { done = true; if (black) StoryUI.Ensure().FadeNow(1f); }) == null) yield break;
            while (!done) yield return null;
        }
    }
}
