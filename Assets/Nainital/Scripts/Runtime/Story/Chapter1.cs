using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Chapter 1 - "Naya Kaam" (owner, 29 Nov 2026: "agla bhi krdo..acche se krna ..limitation restriction pe dhyaan dena";
    /// plan approved "thjesahi hai sab"; docs/STORY.md "Chapter 1"):
    ///   1.1 Rooms for Tourists - Sharma ji of Hotel Jheel Darshan (Upper Mall) gives him work: a tourist at the bus stand
    ///       says what they want, he picks one of three hotels (Pahadi Basera: cheap / Jheel Darshan: lake view / Parivaar
    ///       Inn: for families) and walks them there (they follow; an auto with J takes both). The right hotel pays a
    ///       commission (Rs 200 / 400 / 500); the wrong one: the tourist leaves (the story's first one: try again).
    ///   1.2 Wheels for Hire  - Bunty's Ghumakkad Rentals in front of the Tallital Roadways station: three customers, each
    ///       licence checked (name, photo, valid till: LicenceCard), the right scooty for what they asked (Rs 300 old /
    ///       Rs 600 new / Rs 900 two days); Rs 150 a rental, Rs 100 fine (repeat jobs Rs 500) for an expired licence let through. Then Bunty (bonus tops up to Rs 600):
    ///       "tera khud ka DL hai?"
    ///   1.3 Paperwork        - the ARTO counter by the Tallital traffic post: a token, waiting for the number, the form
    ///       (car AND scooty), Rs 600 fees ("Pehle paise lao" when short: it cannot begin below Rs 600).
    ///   1.4 Car Test / 1.5 Scooty Test - the examiner at the bus stand; the road towards Sariyatal (owner, 29 Nov), a time limit (half as
    ///       long again as a steady drive), a touch meter (3 knocks = fail), off the road = fail, the examiner's words; a
    ///       retest costs Rs 300. Passing unlocks cars (1.4) and two-wheelers (1.5): StoryRules.DlCar / DlBike.
    /// After 1.1 and 1.2 the work repeats (a tourist with "?" at the bus stand, a customer at the stall: Chapter1World).
    /// Rules in every mission: no fighting; driving only the test's own vehicle (the licence lock does the rest); the town
    /// stays alive (people, traffic) - the work is with people.
    /// The talks are code scenes (Cutscene) put together here from named lines of Tools/story/scenes/c1_*.json (built to
    /// Resources/Story with ElevenLabs voices), played face to face where the person stands.
    /// </summary>
    public static class Chapter1
    {
        // ------------------------------------------------------------------ places (world x, z), measured 29 Nov 2026
        public enum Kind { Budget, View, Family }

        public class Hotel
        {
            public string id, key, en;
            public Vector3 front, outDir;
            public int commission;
            public Kind kind;
            public Vector3 Along => new Vector3(-outDir.z, 0f, outDir.x);
            public Vector3 Door => front + outDir * 0.35f;
            /// <summary>Where he brings the tourist (the pavement in front of the door).</summary>
            public Vector3 Stand => front + outDir * 2.2f;
        }

        /// <summary>The three hotels (world.json fronts: the face of the building towards the road).</summary>
        public static readonly Hotel[] Hotels =
        {
            new Hotel { id = "basera", key = "Pahadi Basera", en = "Pahadi Basera", front = new Vector3(916.05f, 0f, -1227.45f), outDir = new Vector3(0.84f, 0f, 0.55f).normalized, commission = 200, kind = Kind.Budget },
            new Hotel { id = "jheel", key = "Jheel Darshan", en = "Jheel Darshan", front = new Vector3(740.3f, 0f, -516.8f), outDir = new Vector3(-0.92f, 0f, -0.40f).normalized, commission = 400, kind = Kind.View },
            new Hotel { id = "parivaar", key = "Parivaar Inn", en = "Parivaar Inn", front = new Vector3(978.3f, 0f, -986.7f), outDir = new Vector3(-0.77f, 0f, -0.63f).normalized, commission = 500, kind = Kind.Family },
        };
        public static Hotel HotelById(string id) { foreach (var h in Hotels) if (h.id == id) return h; return null; }
        static Hotel Jheel => Hotels[1];

        /// <summary>The New Bus Station's shelter: tourists get off here.</summary>
        public static readonly Vector3 BusStop = new Vector3(878.6f, 0f, -1180.6f);
        static readonly Vector3 BusStopFace = new Vector3(0.74f, 0f, 0.67f);
        /// <summary>The Tallital Roadways station's front (Ghumakkad Rentals stands in front of it).</summary>
        public static readonly Vector3 StationFront = new Vector3(820.8f, 0f, -1170.6f), StationOut = new Vector3(0.97f, 0f, 0.22f);
        public static Vector3 StationAlong => new Vector3(-StationOut.z, 0f, StationOut.x);
        /// <summary>The ARTO counter (the building by the Tallital traffic post, facing the Bhawali road).</summary>
        public static readonly Vector3 ArtoFront = new Vector3(838.8f, 0f, -1138.5f), ArtoOut = new Vector3(0.11f, 0f, 0.99f);
        public static Vector3 ArtoAlong => new Vector3(-ArtoOut.z, 0f, ArtoOut.x);
        /// <summary>Where the driving tests start (the Bhawali road between the two bus stations) and head for.</summary>
        public static readonly Vector3 TestStart = new Vector3(896.0f, 0f, -1197.0f);
        /// <summary>Both tests drive towards Sariyatal (owner, 29 Nov 2026: "not khurpatal but sariyatal in both test"), the
        /// shortest way along the roads, shown on the radar (Minimap.FixedRoute).</summary>
        public static readonly Vector3 Sariyatal = new Vector3(-2335.87f, 0f, -1225.22f);

        public static Vector3 SharmaSpot => Jheel.front + Jheel.outDir * 1.3f + Jheel.Along * 1.6f;
        public static Vector3 BuntySpot => StationFront + StationOut * 1.2f + StationAlong * 6.4f;
        public static Vector3 BabuSpot => ArtoFront + ArtoOut * 0.55f;
        public static Vector3 CustomerSpot => StationFront + StationOut * 3.6f + StationAlong * 4.4f;
        public static Vector3 ScootySpot(int i) => StationFront + StationOut * 1.5f + StationAlong * (0.6f + 1.25f * i);
        public static Vector3 TokenSpot => ArtoFront + ArtoOut * 0.9f + ArtoAlong * 1.7f;

        static PlayerController P => PlayerController.Instance;
        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }
        static Vector3 G(Vector3 p) => StoryWalker.Ground(p + Vector3.up * 1.5f);

        // ------------------------------------------------------------------ the people
        public class Person { public string id, look, file; public bool female, elder; }

        public class Tourist : Person { public Kind want; }
        public static readonly Tourist[] Tourists =
        {
            new Tourist { id = "gupta", look = "m_old_sweater", elder = true, want = Kind.Family, file = "c1_tourists" },
            new Tourist { id = "riya", look = "f_young_hoodie", female = true, want = Kind.Budget, file = "c1_tourists" },
            new Tourist { id = "aryan", look = "m_young_puffer", want = Kind.View, file = "c1_tourists" },
            new Tourist { id = "mehra", look = "f_old_salwar", female = true, elder = true, want = Kind.Family, file = "c1_tourists" },
        };

        public class Customer : Person { public string wants; public LicenceCard.Data dl; public bool expired; }
        public const string Today = "29-11-2026";
        public static readonly Customer[] Customers =
        {
            new Customer { id = "kartik", look = "m_boy_hoodie", wants = "old", file = "c1_bunty",
                dl = new LicenceCard.Data { name = "KARTIK BISHT", number = "UK04 20210012345", classes = "MCWG, LMV", validTill = "12-03-2041" } },
            new Customer { id = "pinku", look = "goan_ladka", wants = "new", expired = true, file = "c1_bunty",
                dl = new LicenceCard.Data { name = "PINKU NEGI", number = "UK07 20060045678", classes = "MCWG, LMV", validTill = "18-09-2026" } },
            new Customer { id = "sunita", look = "f_old_saree", female = true, elder = true, wants = "two", file = "c1_bunty",
                dl = new LicenceCard.Data { name = "SUNITA JOSHI", number = "UP14 20150067890", classes = "MCWG", validTill = "02-06-2035" } },
        };

        /// <summary>A story person of a scene file (its name and colour from the file's actors).</summary>
        public static StoryNpc Spawn(string file, string id, string look, bool female, bool elder, Vector3 at, Vector3 face)
        {
            string key = id, en = id; Color col = HudStyle.Marigold;
            var sc = Cutscene.Load(file);
            if (sc != null)
                foreach (var a in sc.actors)
                    if (a.name == id)
                    {
                        key = a.nameKey ?? id; en = a.nameEn ?? key;
                        if (!string.IsNullOrEmpty(a.color) && ColorUtility.TryParseHtmlString(a.color, out var c)) col = c;
                    }
            return StoryNpc.Spawn(id, look, female, elder, at, face, key, en, col);
        }

        // ------------------------------------------------------------------ the chain
        public static void Build(List<Mission> list)
        {
            list.Add(RoomsForTourists());
            list.Add(WheelsForHire());
            list.Add(Paperwork());
            list.Add(DrivingTest(false));
            list.Add(DrivingTest(true));
            Hooks();
        }

        /// <summary>Every Chapter 1 mission's rules: no fighting (the licence lock keeps him off the wheel).</summary>
        static void Rules() { StoryRules.NoCombat = true; StoryRules.Apply(); }
        static void EndRules() { StoryRules.NoCombat = false; StoryRules.Allowed = null; StoryRules.Apply(); }

        static void Hooks()
        {
            Cutscene.Hooks["c1.card"] = (c, s) => { if (cardOf != null) LicenceCard.Show(cardOf.Value); return null; };
            Cutscene.Hooks["c1.cardoff"] = (c, s) => { LicenceCard.Hide(); return null; };
        }
        static LicenceCard.Data? cardOf;

        // ================================================================== 1.1 Rooms for Tourists
        static Mission RoomsForTourists()
        {
            var m = new Mission
            {
                id = "s1_1", title = "Rooms for Tourists", story = true, reward = 500, giver = G(SharmaSpot + Jheel.outDir * 1.6f),
                intro = "Bus stand se tourist ko sahi hotel tak le jaao",
                passNote = "Ab bus stand pe aur tourist milenge - jab chaho kaam karo",
            };
            m.onBegin = step => Rules();
            m.onEnd = ok => { EndRules(); StoryNpc.Remove("gupta"); AutoRide.Companion = null; };
            m.steps.Add(new HookStep("", () => Talk(SharmaMeet(), StoryNpc.Get("sharma"), 1.7f)));
            AddTouristSteps(m, Tourists[0], true);
            return m;
        }

        static Scene SharmaMeet()
        {
            var t = new Scene("c1_sharma", "c1_1_sharma", 1.7f);
            t.Open("sharma", "Hotel Jheel Darshan, Mall Road", "Hotel Jheel Darshan, Mall Road");
            t.Say("meet1").Say("meet2").Say("job1").Say("job2").Say("job3").Say("ok").Say("warn");
            return t.Close();
        }

        /// <summary>A tourist's job as steps: meet at the bus stand (the choice of hotel), walk them there, the arrival.
        /// `story` = the chapter's first (a wrong hotel = try again); else a repeat job (a wrong hotel = no commission).</summary>
        public static void AddTouristSteps(Mission m, Tourist t, bool story, bool talkNow = false)
        {
            StoryNpc tour = null;
            bool talked = false;
            Hotel goal = null;
            float slowAt = -99f, farFor = 0f;

            var meet = new WhenStep("Bus stand pe tourist se baat karo", () => talked, () => tour ? tour.transform.position : (Vector3?)G(BusStop),
                begin: () =>
                {
                    talked = false; goal = null;
                    tour = StoryNpc.Get(t.id);
                    if (!tour) tour = Spawn(t.file, t.id, t.look, t.female, t.elder, BusStop, BusStopFace);
                    tour.Follow(null);
                    tour.Mark("?");
                    tour.talkPrompt = "Tourist se baat karo";
                    void Go() => StoryMissions.Run(Meet(tour, t, story, () =>
                    {
                        goal = HotelById(StoryFlags.Get("c1_hotel"));
                        talked = goal != null;
                    }));
                    tour.talk = Go;
                    if (talkNow) Go();
                }) { checkpoint = true };
            m.steps.Add(meet);

            CoStep guide = null;
            guide = new CoStep("Tourist ko hotel tak le jaao", st => Guide(st, tour, goal, t), () => goal != null ? G(goal.Stand) : (Vector3?)null)
            {
                progress = () => tour && tour.Behind > 15f ? Loc.L("(Tourist peeche reh gaya)", "(The tourist fell behind)") : "",
            };
            m.steps.Add(guide);
            m.steps.Add(new CoStep("", st => Arrive(st, m, tour, goal, t, story)));

            IEnumerator Guide(CoStep st, StoryNpc n, Hotel h, Tourist who)
            {
                n = tour; h = goal;
                if (!n || h == null) { st.fail = "Tourist kho gaya"; yield break; }
                st.text = $"Tourist ko {h.key} le jaao";
                n.Mark(null);
                n.talk = null;
                n.Follow(P ? P.transform : null);
                slowAt = Time.time - 6f; farFor = 0f;
                while (true)
                {
                    if (!n) { st.fail = "Tourist kho gaya"; yield break; }
                    float behind = AutoRide.CompanionSeated ? 0f : n.Behind;
                    if (behind > 26f && Time.time - slowAt > 14f && !Cutscene.Playing) { slowAt = Time.time; n.Bark(who.file, who.id + "_slow"); }
                    farFor = behind > 70f ? farFor + Time.deltaTime : 0f;
                    if (farFor > 6f) { st.fail = "Tourist peeche chhoot gaya"; yield break; }
                    bool there = P && Flat(P.transform.position - h.Stand) < 8f && Flat(n.transform.position - h.Stand) < 10f;
                    if (there && !AutoRide.Riding && P.CurrentMode == PlayerController.Mode.Normal) break;
                    yield return null;
                }
            }
        }

        static IEnumerator Meet(StoryNpc tour, Tourist t, bool story, Action done)
        {
            if (!tour) yield break;
            tour.talk = null;
            StoryFlags.Clear("c1_hotel");
            var s = new Scene(t.file, "c1_1_" + t.id, 1.6f);
            if (story) s.Open(t.id, "Tallital Bus Stand", "Tallital Bus Stand"); else s.Open(t.id);
            s.Say(t.id + "_ask").Choice("hotel").Say("nik_follow");
            yield return Talk(s.Close(), tour, 1.6f);
            done?.Invoke();
        }

        static IEnumerator Arrive(CoStep st, Mission m, StoryNpc tour, Hotel goal, Tourist t, bool story)
        {
            // (the step's captured locals were set by the steps before)
            tour = StoryNpc.Get(t.id);
            goal = HotelById(StoryFlags.Get("c1_hotel"));
            if (!tour || goal == null) { st.fail = "Tourist kho gaya"; yield break; }
            tour.Follow(null);
            bool right = goal.kind == t.want;
            // he turns to the tourist; for the Jheel Darshan, Sharma ji is at his door
            var s = new Scene(t.file, "c1_1_arrive_" + t.id, 1.6f);
            s.Open(t.id);
            s.Say(t.id + (right ? "_ok" : "_wrong"));
            if (right && goal == Jheel && StoryNpc.Get("sharma")) s.SayFrom("c1_sharma", "jheel_ok");
            yield return Talk(s.Close(), tour, 1.6f);
            // in through the door (or off down the road), gone
            Vector3 to = right ? goal.Door - goal.outDir * 0.8f : tour.transform.position + (goal.Along * 18f);
            bool inside = false;
            tour.WalkTo(G(to), () => inside = true);
            for (float w = 0f; w < 8f && !inside; w += Time.deltaTime) yield return null;
            StoryNpc.Remove(t.id);
            if (!right)
            {
                st.fail = story ? "Galat hotel - tourist naraz ho gaya" : "Galat hotel - koi commission nahi";
                yield break;
            }
            if (story) m.reward = goal.commission;
            else
            {
                GameState.AddMoney(goal.commission);
                m.passNote = $"Commission: Rs {goal.commission}";
            }
            GameEvents.ShowToast(Loc.L($"UPI: {goal.key} se Rs {goal.commission} aaye", $"UPI: Rs {goal.commission} from {goal.en}"), 3f);
        }

        /// <summary>A repeat tourist job (after 1.1): a random tourist, a random need.</summary>
        public static Mission TouristJob(Tourist t)
        {
            var m = new Mission { id = "j_tourist", title = "Tourist ko hotel", intro = "", story = false, reward = 0 };
            m.onBegin = step => Rules();
            m.onEnd = ok => { EndRules(); StoryNpc.Remove(t.id); AutoRide.Companion = null; Chapter1World.JobDone(true); };
            AddTouristSteps(m, t, false, true);
            return m;
        }

        // ================================================================== 1.2 Wheels for Hire
        static Mission WheelsForHire()
        {
            var m = new Mission
            {
                id = "s1_2", title = "Wheels for Hire", story = true, reward = 300, giver = G(BuntySpot + StationOut * 2.2f),
                intro = "Bunty ki dukaan: DL check karo, sahi scooty do",
                passNote = "Bunty ka bonus - aur ab DL banwana hai: ARTO, Tallital",
            };
            m.onBegin = step => Rules();
            m.onEnd = ok => { EndRules(); foreach (var c in Customers) StoryNpc.Remove(c.id); LicenceCard.Hide(); };
            m.steps.Add(new HookStep("", () => Talk(BuntyMeet(), StoryNpc.Get("bunty"), 1.8f)) { checkpoint = true });
            foreach (var c in Customers) AddCustomerStep(m, c, true);
            // owner, 29 Nov: no big losses in the intro jobs - Bunty's bonus is at least Rs 300 and tops the player up to
            // the ARTO fee, so 1.3 can always begin straight after (paid by MissionManager on the pass)
            m.steps.Add(new HookStep("", () =>
            {
                m.reward = Mathf.Max(300, Fees - GameState.Money);
                return Talk(BuntyEnd(), StoryNpc.Get("bunty"), 1.8f);
            }));
            return m;
        }

        static Scene BuntyMeet()
        {
            var t = new Scene("c1_bunty", "c1_2_bunty", 1.8f);
            t.Open("bunty", "Ghumakkad Rentals, Tallital", "Ghumakkad Rentals, Tallital");
            t.Say("meet1").Say("meet2").Say("nik_ok").Say("rates").Say("dl").Say("cut");
            return t.Close();
        }

        static Scene BuntyEnd()
        {
            var t = new Scene("c1_bunty", "c1_2_end", 1.8f);
            t.Open("bunty");
            t.Say("end1").Say("end2").Say("nik_nodl").Say("end3");
            return t.Close();
        }

        /// <summary>One customer (owner, 29 Nov 2026: "rental customer bike ki dukaan pe aake thodi puchenge ... usko random bus
        /// stand ya kisi or location pe daaldo ... unko rental shop pe laake chod do..commision apna miljayega"): they wait
        /// about Tallital (the bus stand, by the ARTO, the station road); he finds them, asks what they want, checks the DL,
        /// and walks them to Ghumakkad Rentals; the commission (or the fine) when they are at the stall.</summary>
        public static void AddCustomerStep(Mission m, Customer c, bool story, bool talkNow = false)
        {
            m.steps.Add(new CoStep("Customer dhoondo", st => Serve(st, c, story, talkNow),
                () => serveTo ?? (StoryNpc.Get(c.id) ? StoryNpc.Get(c.id).transform.position : (Vector3?)G(CustomerPlace(c)))));
        }

        /// <summary>Where the step points once the customer is walking with him (the stall); null: at the customer.</summary>
        static Vector3? serveTo;

        /// <summary>Where a customer waits: one of three spots round Tallital, by the customer (so a test finds them again).</summary>
        public static Vector3 CustomerPlace(Customer c)
        {
            int k = Mathf.Abs((c.id ?? "").GetHashCode()) % 3;
            return k == 0 ? BusStop + BusStopFace * 2.5f + new Vector3(-BusStopFace.z, 0f, BusStopFace.x) * 4f
                 : k == 1 ? ArtoFront + ArtoOut * 5f + ArtoAlong * 4f
                 : StationFront + StationOut * 6f + StationAlong * -48f;   // down the station road (at -22 m it was at the stall)
        }

        static IEnumerator Serve(CoStep st, Customer c, bool story, bool talkNow)
        {
            serveTo = null;
            var n = StoryNpc.Get(c.id);
            if (!n)
            {
                Vector3 at = CustomerPlace(c);
                n = Spawn(c.file, c.id, c.look, c.female, c.elder, at, StationFront - at);
            }
            st.text = "Customer dhoondo (Tallital) aur baat karo";
            n.Mark("?");
            n.talkPrompt = "Customer se baat karo";
            bool asked = talkNow;
            n.talk = () => asked = true;
            while (!asked) { if (!n) { st.fail = "Customer chala gaya"; yield break; } yield return null; }
            n.Mark(null); n.talk = null;
            StoryFlags.Clear("c1_dl"); StoryFlags.Clear("c1_scooty");
            var d = c.dl; d.person = n.gameObject; d.today = Today;
            cardOf = d;
            var s = new Scene(c.file, "c1_2_" + c.id, 1.6f);
            s.Open(c.id);
            s.Say(c.id + "_ask");
            s.Label("check").Call("c1.card").Choice("dlcheck", c.expired ? new[] { "bad", "refused" } : new[] { "pick", "valid" });
            if (!c.expired)
            {
                s.Label("valid").Call("c1.cardoff").Say(c.id + "_valid").Goto("check");
                s.Label("pick").Call("c1.cardoff").Label("pickq");
                var go = new[] { "wrong", "wrong", "wrong" };
                go[c.wants == "old" ? 0 : c.wants == "new" ? 1 : 2] = "picked";
                s.Choice("scooty", go);
                s.Label("wrong").Say(c.id + "_wrong_pick").Goto("pickq");
                s.Label("picked").Say(c.id + "_ok").Goto("end");
            }
            else
            {
                s.Label("bad").Call("c1.cardoff").Choice("scooty", "given", "given", "given");
                s.Label("given").Say("pinku_thanks");
                s.Goto("end");
                s.Label("refused").Call("c1.cardoff").Say("pinku_argue").Say("nik_rule").Say("pinku_leave");
            }
            s.Label("end");
            yield return Talk(s.Close(), n, 1.6f);
            LicenceCard.Hide();
            cardOf = null;
            bool rented = StoryFlags.Get("c1_dl") == "ok";
            if (!rented)
            {
                // refused (an expired licence): off on foot; the right call
                GameEvents.ShowToast(Loc.L("Sahi pakda - expired DL pe scooty nahi", "Good catch - no scooty on an expired licence"), 2.5f);
                bool gone = false;
                if (n) n.WalkTo(G(n.transform.position + (n.transform.position - StationFront).normalized * 16f), () => gone = true);
                for (float w = 0f; w < 9f && !gone; w += Time.deltaTime) yield return null;
                StoryNpc.Remove(c.id);
                yield break;
            }
            // to the stall: the customer walks with him
            st.text = "Customer ko Ghumakkad Rentals le jaao";
            serveTo = G(CustomerSpot);
            n.Follow(P ? P.transform : null);
            float far = 0f;
            while (true)
            {
                if (!n) { serveTo = null; st.fail = "Customer chala gaya"; yield break; }
                bool there = P && Flat(P.transform.position - CustomerSpot) < 7f && Flat(n.transform.position - CustomerSpot) < 9f;
                if (there && P.CurrentMode == PlayerController.Mode.Normal) break;
                far = Flat(n.transform.position - (P ? P.transform.position : n.transform.position)) > 70f ? far + Time.deltaTime : 0f;
                if (far > 8f) { serveTo = null; st.fail = "Customer peeche chhoot gaya"; yield break; }
                yield return null;
            }
            serveTo = null;
            n.Follow(null);
            var bunty = StoryNpc.Get("bunty");
            if (!c.expired)
            {
                GameState.AddMoney(150);
                GameEvents.ShowToast(Loc.L("Kiraya hua: Rs 150 tumhare", "Rented: Rs 150 for you"), 2.5f);
            }
            else
            {
                int fine = Mathf.Min(story ? 100 : 500, GameState.Money);   // the intro: a warning-sized cut (owner, 29 Nov)
                if (bunty) bunty.Bark("c1_bunty", story ? "fine_first" : "fine");
                if (fine > 0) GameState.TrySpend(fine);
                GameEvents.ShowToast(Loc.L($"Expired DL pe scooty di: Rs {fine} jurmana", $"A scooty on an expired licence: Rs {fine} fine"), 3f);
            }
            if (n) yield return RideOff(n, c.expired ? "new" : c.wants);
            StoryNpc.Remove(c.id);
        }

        /// <summary>The customer gets on the scooty they took and rides off down the square (it comes back later).</summary>
        static IEnumerator RideOff(StoryNpc n, string which)
        {
            int i = which == "old" ? 0 : which == "new" ? 1 : 2;
            var bike = Chapter1World.Scooty(i);
            if (!bike || !bike.Parts) yield break;
            bool at = false;
            n.WalkTo(G(bike.transform.position + StationOut * 1.0f), () => at = true);
            for (float w = 0f; w < 6f && !at; w += Time.deltaTime) yield return null;
            if (!n) yield break;
            n.enabled = false;
            bike.Parts.Sit(n.transform, n.rig, 0);
            Chapter1World.TakeScooty(i);
            Vector3 aim = bike.transform.position + StationOut * 5f + StationAlong * -30f;
            for (float t = 0f; t < 7f && bike; t += Time.fixedDeltaTime)
            {
                Vector3 target = t < 1.6f ? bike.transform.position + StationOut * 4f : aim;
                bike.Drive(target, Mathf.Min(6f, 1f + t * 2f), Time.fixedDeltaTime);
                yield return new WaitForFixedUpdate();
            }
            if (bike) UnityEngine.Object.Destroy(bike.gameObject);
        }

        /// <summary>A repeat rental job (after 1.2): one customer.</summary>
        public static Mission RentalJob(Customer c)
        {
            var m = new Mission { id = "j_rental", title = "Scooty kiraye pe", intro = "", story = false, reward = 0 };
            m.onBegin = step => Rules();
            m.onEnd = ok => { EndRules(); StoryNpc.Remove(c.id); LicenceCard.Hide(); Chapter1World.JobDone(false); };
            AddCustomerStep(m, c, false, true);   // begun by E on the customer where they wait: the talk starts at once
            return m;
        }

        // ================================================================== 1.3 Paperwork
        const int Fees = 600, Retest = 300;

        static Mission Paperwork()
        {
            var m = new Mission
            {
                id = "s1_3", title = "Paperwork", story = true, reward = 0, giver = G(BabuSpot + ArtoOut * 2.4f),
                intro = "ARTO, Tallital: token, form aur fees (Rs 600)",
                passNote = "Learner licence mil gaya - ab car ka test (Tallital bus stand)",
            };
            m.canBegin = step => GameState.Money < Fees ? $"ARTO ki fees Rs {Fees} hai - pehle kaam karke paise jama karo (hotel / rental)" : null;
            m.onBegin = step => Rules();
            m.onEnd = ok => { EndRules(); if (ok) StoryFlags.Set("c1_ll", "1"); };
            m.steps.Add(new HookStep("", () => Talk(BabuMeet(), StoryNpc.Get("babu"), 2.0f)) { checkpoint = true });
            m.steps.Add(new CoStep("Token lo (machine counter ke paas)", Token, () => G(TokenSpot)));
            bool atCounter = false;
            m.steps.Add(new WhenStep("Counter pe Babu ji ke paas jaao", () => atCounter, () => G(BabuSpot + ArtoOut * 2.4f),
                begin: () =>
                {
                    atCounter = false;
                    var b = StoryNpc.Get("babu");
                    if (b) { b.talkPrompt = "Form bharo"; b.talk = () => { b.talk = null; atCounter = true; }; b.Mark("!"); }
                },
                end: () => { var b = StoryNpc.Get("babu"); if (b) { b.talk = null; b.Mark(null); } }));
            m.steps.Add(new CoStep("", Form));
            return m;
        }

        static Scene BabuMeet()
        {
            var t = new Scene("c1_rto", "c1_3_babu", 2.0f);
            t.Open("babu", "A.R.T.O. Nainital, Tallital", "A.R.T.O. Nainital, Tallital");
            t.Say("babu1").Say("nik_dl").Say("babu2");
            return t.Close();
        }

        /// <summary>The token (47; now serving 44), the numbers called every few seconds; away from the counter when 47 is
        /// called: the number is gone, a new token.</summary>
        static IEnumerator Token(CoStep st)
        {
            // pacing (owner, 29 Nov: "user bore na ho"): ~4 s a number, and a missed number costs one short wait, not the
            // whole queue again (token 48 while 47 is still on: just one call)
            var babu = StoryNpc.Get("babu");
            bool again = false;
            while (true)
            {
                st.text = "Token lo (machine counter ke paas)";
                st.progress01 = null;
                bool got = false;
                Chapter1World.TokenPressed = () => got = true;
                while (!got) yield return null;
                Chapter1World.TokenPressed = null;
                int mine = again ? 48 : 47, first = again ? 47 : 44;
                GameEvents.ShowToast(Loc.L($"Token No. {mine} mila - abhi chal raha hai {first}", $"Token No. {mine} - now serving {first}"), 3f);
                st.text = $"Apna number aane do (Token {mine})";
                int now = first;
                st.progress01 = () => (now - first) / (float)(mine - first);
                st.progress = () => Loc.L($"(Abhi: {now})", $"(Now: {now})");
                if (again)
                {
                    // 48: one short wait, then Babu ji waves him up (no voiced "48" line, so a toast)
                    for (float w = 0f; w < 4f; w += Time.deltaTime) yield return null;
                    now = mine;
                    GameEvents.ShowToast(Loc.L("Token 48 - counter pe aao", "Token 48 - come to the counter"), 2.5f);
                    st.progress = null; st.progress01 = () => 1f; yield break;
                }
                foreach (var line in new[] { "call45", "call46", "call47" })
                {
                    for (float w = 0f; w < 4f; w += Time.deltaTime) yield return null;
                    now++;
                    if (babu) babu.Bark("c1_rto", line);
                }
                for (float w = 0f; w < 2f; w += Time.deltaTime) yield return null;
                again = true;
                st.progress = null;
                if (P && Flat(P.transform.position - BabuSpot) < 28f) { st.progress01 = () => 1f; yield break; }
                if (babu) babu.Bark("c1_rto", "missed");
                GameEvents.ShowToast(Loc.L("Number nikal gaya - naya token lo", "Your number went by - take a new token"), 3f);
            }
        }

        static IEnumerator Form(CoStep st)
        {
            var babu = StoryNpc.Get("babu");
            bool money = GameState.Money >= Fees;
            var t = new Scene("c1_rto", "c1_3_form", 2.0f);
            t.Open("babu");
            t.Say("form").Label("ask").Choice("formpick", "wrong", "wrong", "right");
            t.Label("wrong").Say("form_wrong").Goto("ask");
            t.Label("right").Say("fees");
            if (money) t.Say("pay").Say("done"); else t.Say("nomoney");
            yield return Talk(t.Close(), babu, 2.0f);
            if (!money || !GameState.TrySpend(Fees)) { st.fail = "Fees ke paise kam hain - kaam karke aao"; yield break; }
            GameEvents.ShowToast(Loc.L($"ARTO fees di: Rs {Fees}", $"ARTO fee paid: Rs {Fees}"), 2.5f);
        }

        // ================================================================== 1.4 / 1.5 the driving tests
        /// <summary>One test (bike = the scooty test). The car's first: the examiner's rules; then in, the drive, the end.</summary>
        static Mission DrivingTest(bool bike)
        {
            string id = bike ? "s1_5" : "s1_4", retestFlag = bike ? "c1_retest_bike" : "c1_retest_car";
            var m = new Mission
            {
                id = id, title = bike ? "Scooty Test" : "Car Test", story = true, reward = 0, giver = G(TestStart + Vector3.right * 0.01f),
                intro = bike ? "Scooty ka test: examiner peeche baithenge" : "Car ka test: kuch chhoona nahi, raasta mat chhodna, time pe pahuncho",
                passNote = bike ? "DL mil gaya! Ab car aur scooty dono chala sakte ho" : "Car pass - ab gaadi chala sakte ho. Agla: scooty ka test",
            };
            bool retake = false;   // a retest: the examiner skips the rules he gave last time
            m.canBegin = step =>
            {
                retake = false;
                if (!StoryFlags.Has(retestFlag)) return null;
                if (GameState.Money < Retest) return $"Dobara test ki fees Rs {Retest} - pehle paise jama karo";
                GameState.TrySpend(Retest);
                StoryFlags.Clear(retestFlag);
                retake = true;
                GameEvents.ShowToast(Loc.L($"Test fees di: Rs {Retest}", $"Test fee paid: Rs {Retest}"), 2.5f);
                return null;
            };
            var test = new DriveTest(bike);
            m.onBegin = step => { Rules(); test.Setup(); };
            m.onEnd = ok =>
            {
                if (!ok) StoryFlags.Set(retestFlag, "1");
                test.Cleanup();
                EndRules();
            };
            m.steps.Add(new HookStep("", () => Talk(ExaminerMeet(bike, retake), StoryNpc.Get("examiner"), 1.7f)));
            m.steps.Add(new WhenStep(bike ? "Scooty pe baitho" : "Test car mein baitho", test.Aboard, () => test.VehiclePos, begin: test.ReadyToBoard) { checkpoint = true });
            var drive = new CoStep("Sariyatal ki taraf chalo", test.Drive, () => test.NextPoint) { progress = test.Meter, progress01 = test.Along };
            test.step = drive;
            m.steps.Add(drive);
            m.steps.Add(new CoStep("", st => test.Pass(st)));
            return m;
        }

        static Scene ExaminerMeet(bool bike, bool retake)
        {
            var t = new Scene("c1_test", bike ? "c1_5_examiner" : "c1_4_examiner", 1.7f);
            t.Open("examiner", bike ? null : "Tallital Bus Stand", bike ? null : "Tallital Bus Stand");
            if (bike) t.Say("ex_bike1");
            else if (retake) t.Say("ex3");   // he knows the rules already: straight to the drive
            else t.Say("ex1").Say("ex2").Say("ex3");
            return t.Close();
        }

        /// <summary>A test drive: the vehicle and the examiner at the start, the route along the roads towards Sariyatal (cut
        /// at the test's length), the touch meter, the time, the words.</summary>
        class DriveTest
        {
            readonly bool bike;
            public CoStep step;
            GameObject vehicle;
            CarController car;
            PlayerBike pbike;
            StoryNpc ex;
            readonly List<Vector3> route = new List<Vector3>();
            readonly List<float> routeS = new List<float>();
            float length, along, timeLimit;
            int touches;
            bool seated;
            float lastTouch;
            // held still until he is aboard (owner, 2 Dec 2026: "gaadi hava se girti hai..pehle hi damage hojaata hai..or
            // mission fail"): no damage, no touches, no fall before he has driven a few metres
            bool released;
            float touchFrom;
            Vector3 startPos, spawnAt, spawnDir;
            const int MaxTouches = 3;

            public DriveTest(bool bike) { this.bike = bike; }

            public Vector3? VehiclePos => vehicle ? vehicle.transform.position : (Vector3?)null;
            public Vector3? NextPoint
            {
                get
                {
                    if (route.Count < 2) return null;
                    float s = Mathf.Min(length, along + 140f);
                    return PointAt(s);
                }
            }
            public float Along() => length > 1f ? Mathf.Clamp01(along / length) : -1f;
            public string Meter() => Loc.L($"Takkar: {touches}/{MaxTouches}", $"Touches: {touches}/{MaxTouches}");

            Vector3 PointAt(float s)
            {
                for (int i = 1; i < routeS.Count; i++)
                    if (routeS[i] >= s) { float u = Mathf.InverseLerp(routeS[i - 1], routeS[i], s); return Vector3.Lerp(route[i - 1], route[i], u); }
                return route[route.Count - 1];
            }

            /// <summary>The route (the roads' graph, once it is ready), the vehicle on it, the examiner by it.</summary>
            public void Setup()
            {
                Cleanup();
                touches = 0; along = 0f; seated = false;
                route.Clear(); routeS.Clear();
                var pts = new List<Vector3>();
                // (a winding 3 km+ hill route: the default 9000-point search gave up and the test drove a straight line, 29 Nov)
                bool ready = RoadRoute.ReadyAny();
                if (ready && RoadRoute.Find(G(TestStart), G(Sariyatal), pts, 80000) && pts.Count > 3) route.AddRange(pts);
                else
                {
                    Debug.LogWarning($"[Nainital] chapter 1: no road route to Sariyatal (graph ready {ready}, start node {RoadRoute.Nearest(G(TestStart))}, end node {RoadRoute.Nearest(G(Sariyatal), 400f)})");
                    route.Add(G(TestStart)); route.Add(G(TestStart + (Sariyatal - TestStart).normalized * 900f));
                }
                // the test's length: a few minutes of steady driving
                float want = bike ? 1100f : 1500f, acc = 0f;
                routeS.Add(0f);
                for (int i = 1; i < route.Count; i++)
                {
                    acc += Flat(route[i] - route[i - 1]);
                    routeS.Add(acc);
                    if (acc >= want) { route.RemoveRange(i + 1, route.Count - i - 1); break; }
                }
                length = routeS[routeS.Count - 1];
                float steady = bike ? 7.5f : 8.5f;   // m/s: ~27 / ~31 km/h with the bends
                timeLimit = Mathf.Max(90f, length / steady * 1.5f);
                Vector3 dir = route[Mathf.Min(2, route.Count - 1)] - route[0]; dir.y = 0f; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
                Vector3 left = new Vector3(-dir.z, 0f, dir.x);
                // the ground right under the road point (a short ray from just above the road: the old one started 6 m over
                // the first thing a 40 m ray met), and its slope: the start is on a ~7% hill, and a car set down level
                // sank its uphill end, dropped its downhill end and rolled into a touch before the test began
                Vector3 at = Surface(route[0] + left * 1.8f, route[0].y, out Vector3 up);
                spawnAt = at; spawnDir = dir; released = false; touchFrom = float.MaxValue;
                if (bike)
                {
                    var lib = VehicleLibrary.Instance;
                    var e = lib ? (lib.Bike("scooty_neoretro") ?? lib.PickBike(0.5f)) : null;
                    if (e != null)
                    {
                        vehicle = BikeRide.Create(e, "Story: test scooty");
                        var br = vehicle.GetComponent<BikeRide>();
                        br.Place(at, dir); br.Park();
                        pbike = vehicle.AddComponent<PlayerBike>();
                        br.OnCrash += (p, g) => Crashed();
                        vehicle.GetComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeAll;   // still till he is on
                    }
                }
                else
                {
                    int idx = PoliceManager.ModelIndex("car_hatch_small");
                    vehicle = VehicleFactory.Create(CarType.Hatchback, Px.CarWhite, PoliceManager.Mat, true, "Story: test car", idx);
                    // set down ON the ground, still, and spared the settling bump: it used to drop and dent itself
                    // before the test began (owner, 29 Nov)
                    Vector3 fwd = Vector3.ProjectOnPlane(dir, up).normalized;
                    vehicle.transform.SetPositionAndRotation(at + up * 0.04f, Quaternion.LookRotation(fwd, up));   // along the slope
                    Physics.SyncTransforms();
                    var rb = vehicle.GetComponent<Rigidbody>();
                    if (rb) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; rb.constraints = RigidbodyConstraints.FreezeAll; }
                    var dmg = vehicle.GetComponent<VehicleDamage>();
                    if (dmg) dmg.graceUntil = float.MaxValue;   // until Release
                    car = vehicle.GetComponent<CarController>();
                    VehicleDamage.Knocked += Knocked;
                    CarController.HitPerson += HitPerson;
                }
                StoryRules.Allowed = vehicle;
                // the examiner at the passenger's side (the kerb), facing the road
                ex = StoryNpc.Get("examiner");
                if (!ex) ex = Spawn("c1_test", "examiner", "m_examiner", false, false, at + left * 1.6f + dir * 0.4f, -left);
                else ex.Place(at + left * 1.6f + dir * 0.4f, -left);
                ex.enabled = true;
                Minimap.FixedRoute = route;
                Debug.Log($"[Nainital] chapter 1: {(bike ? "scooty" : "car")} test route {route.Count} points, {length:F0} m, {timeLimit:F0} s");
            }

            public void ReadyToBoard() { if (ex) ex.Mark(null); }

            /// <summary>He is on / in it; the examiner gets in next to (behind) him.</summary>
            public bool Aboard()
            {
                if (!P || !vehicle) return false;
                bool on = bike ? PlayerBike.Riding == pbike && P.CurrentMode == PlayerController.Mode.Bike && !P.Boarding
                               : P.CurrentMode == PlayerController.Mode.Vehicle && P.Car == car && !P.Boarding;
                if (on && !seated && ex)
                {
                    var vp = vehicle.GetComponentInChildren<VehicleParts>();
                    int seat = bike ? 1 : FrontPassenger(vp);
                    if (vp && vp.HasSetup && seat > 0 && seat < vp.SeatCount)
                    {
                        ex.enabled = false;   // (no walking / looking: he sits)
                        vp.Sit(ex.transform, ex.rig, seat);
                        seated = true;
                    }
                }
                bool ready = on && (seated || !ex);
                if (ready && !released) Release();
                return ready;
            }

            /// <summary>He is aboard: the vehicle is free to move; knocks and touches count once it has gone a few metres
            /// (3 s and 3 m: the springs settle and a bump at the start is not the examiner's business).</summary>
            void Release()
            {
                released = true;
                if (!vehicle) return;
                var rb = vehicle.GetComponent<Rigidbody>();
                if (rb) { rb.constraints = RigidbodyConstraints.None; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                var dmg = vehicle.GetComponent<VehicleDamage>();
                if (dmg) dmg.graceUntil = Time.time + 3f;
                touchFrom = Time.time + 3f;
                startPos = vehicle.transform.position;
                Debug.Log($"[Nainital] chapter 1: test {(bike ? "scooty" : "car")} released at {startPos:F2} (spawned {spawnAt:F2})");
            }

            static int FrontPassenger(VehicleParts vp)
            {
                if (!vp || !vp.HasSetup) return -1;
                int best = -1; float z = float.MinValue;
                for (int i = 1; i < vp.SeatCount; i++) if (vp.SeatLocal(i).z > z) { z = vp.SeatLocal(i).z; best = i; }
                return best;
            }

            void Knocked(VehicleDamage d, float dv, Vector3 at) { if (vehicle && d && d.gameObject == vehicle) Touch(); }
            void HitPerson(CarController c, GameObject who) { if (c == car) Touch(); }
            void Crashed()
            {
                if (!vehicle) return;
                // knocked over before the drive really began (standing, being mounted): set it up again, no fail
                if (!released || Time.time < touchFrom || Flat(vehicle.transform.position - startPos) < 3f)
                {
                    var br = vehicle.GetComponent<BikeRide>();
                    if (br) StoryMissions.Run(StandUp(br));
                    return;
                }
                if (step != null && step.fail == null) fell = true;
            }

            IEnumerator StandUp(BikeRide br)
            {
                yield return null;
                if (!br || !br.Crashed) yield break;
                br.Recover();
                if (!released) { br.Place(spawnAt, spawnDir); br.Park(); }
                Debug.Log("[Nainital] chapter 1: the test scooty went over before the drive - stood up again");
            }
            bool fell;

            void Touch()
            {
                if (Time.time - lastTouch < 1.2f) return;
                if (!released || Time.time < touchFrom || (vehicle && Flat(vehicle.transform.position - startPos) < 3f)) return;
                lastTouch = Time.time;
                touches++;
                if (ex && touches < MaxTouches) ex.Bark("c1_test", touches == 1 ? "touch1" : "touch2");
            }

            float Speed => bike ? (vehicle ? vehicle.GetComponent<BikeRide>().Speed : 0f) : car ? car.Speed : 0f;

            /// <summary>The drive: along the route to its end, the examiner watching.</summary>
            public IEnumerator Drive(CoStep st)
            {
                st.timeLimit = timeLimit;
                fell = false;
                float off = 0f, speedAt = -99f, wrongAt = -99f;
                bool half = false, late = false, stopSaid = false, fellSaid = false, speedSaid = false;
                tipAt = Time.time + 6f; tips = 0; tipBends.Clear(); leftSaid = downSaid = upSaid = false;
                var mm = MissionManager.Instance;
                while (true)
                {
                    if (!vehicle) { st.fail = "Test ki gaadi nahi rahi"; yield break; }
                    // he got out / off
                    bool on = bike ? PlayerBike.Riding == pbike : P && P.CurrentMode == PlayerController.Mode.Vehicle && P.Car == car;
                    if (!on && !fell) { st.fail = "Test ke beech gaadi chhod di - fail"; yield break; }
                    Vector3 pos = vehicle.transform.position;
                    // how far along, and how far off the road
                    float best = float.MaxValue, bs = along;
                    for (int i = 1; i < route.Count; i++)
                    {
                        Vector3 a = route[i - 1], b = route[i], ab = b - a; ab.y = 0f;
                        Vector3 ap = pos - a; ap.y = 0f;
                        float u = Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                        float dd = Flat(pos - (a + ab * u));
                        if (dd < best) { best = dd; bs = routeS[i - 1] + (routeS[i] - routeS[i - 1]) * u; }
                    }
                    if (bs > along && bs < along + 60f) along = bs;
                    off = best > 22f ? off + Time.deltaTime : 0f;
                    if (off > 1.5f && Time.time - wrongAt > 6f && ex) { wrongAt = Time.time; ex.Bark("c1_test", "wrong"); }
                    if (off > 6f) { if (ex) ex.Bark("c1_test", "fail_wrong"); yield return Wait(1.8f); st.fail = "Raasta chhod diya - test fail"; yield break; }
                    if (fell)
                    {
                        if (!fellSaid && ex) { fellSaid = true; ex.Bark("c1_test", "fail_fall"); }
                        yield return Wait(2.2f);
                        st.fail = "Scooty gir gayi - test fail";
                        yield break;
                    }
                    if (touches >= MaxTouches) { if (ex) ex.Bark("c1_test", "fail_touch"); yield return Wait(2f); st.fail = $"{MaxTouches} baar takkar - test fail"; yield break; }
                    float kmh = Speed * 3.6f;
                    // once a test (owner, 2 Dec 2026: "speed pe baar baar alert aata hai..ek baar aaye max")
                    if (!speedSaid && kmh > (bike ? 42f : 50f) && ex && !ex.Barking) { speedSaid = true; speedAt = Time.time; ex.Bark("c1_test", "speed"); }
                    Tip(kmh);
                    if (!half && along > length * 0.5f) { half = true; if (ex) ex.Bark("c1_test", "half"); }
                    if (mm && mm.Timed && !late && mm.TimeLeft < timeLimit * 0.25f) { late = true; if (ex) ex.Bark("c1_test", "late"); }
                    if (mm && mm.Timed && mm.TimeLeft < 1.6f && ex && !ex.Barking) ex.Bark("c1_test", "fail_time");
                    float toEnd = Flat(pos - route[route.Count - 1]);
                    if (!stopSaid && (length - along) < 70f) { stopSaid = true; if (ex) ex.Bark("c1_test", "stop"); }
                    if (toEnd < 10f && Speed < 1.0f) break;
                    yield return null;
                }
            }

            static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }

            // ------------------------------------------------------------ the examiner's tips
            // (owner, 2 Dec 2026: "tips bulva skte ho..like sharp mod pe oppeosite side extra leke kaatna type se"): before
            // a sharp bend on the route, on a steep climb / descent, and once early to keep left. At most one every 15 s,
            // never over another line, each bend once, six a test at most.
            float tipAt;
            int tips;
            readonly HashSet<int> tipBends = new HashSet<int>();
            bool leftSaid, downSaid, upSaid;
            const int MaxTips = 6;

            /// <summary>The route's flat heading at distance s.</summary>
            Vector3 DirAt(float s)
            {
                Vector3 a = PointAt(Mathf.Clamp(s - 4f, 0f, length)), b = PointAt(Mathf.Clamp(s + 4f, 0f, length));
                Vector3 d = b - a; d.y = 0f;
                return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.zero;
            }

            void Tip(float kmh)
            {
                if (!ex || ex.Barking || tips >= MaxTips || Time.time < tipAt || route.Count < 3) return;
                if (kmh < 8f) return;   // not while standing or crawling
                string line = null;
                // a sharp bend 25-70 m ahead: the heading turns over 55 degrees within 30 m
                for (float s = along + 25f; s <= Mathf.Min(length - 10f, along + 70f); s += 5f)
                {
                    Vector3 d0 = DirAt(s), d1 = DirAt(s + 30f);
                    if (d0 == Vector3.zero || d1 == Vector3.zero) continue;
                    if (Vector3.Angle(d0, d1) < 55f) continue;
                    int bend = Mathf.RoundToInt(s / 40f);
                    if (tipBends.Contains(bend) || tipBends.Contains(bend - 1) || tipBends.Contains(bend + 1)) break;
                    tipBends.Add(bend);
                    int n = tipBends.Count;
                    line = n == 1 ? "tip_bend" : bike && n == 2 ? "tip_lean" : n == 2 ? "tip_brake" : n == 3 ? "tip_horn" : "tip_bend2";
                    break;
                }
                if (line == null)
                {
                    // the road over the next 60 m: a steep fall or climb (over 9 m)
                    float h0 = PointAt(along).y, h1 = PointAt(Mathf.Min(length, along + 60f)).y;
                    if (!downSaid && h0 - h1 > 9f) { downSaid = true; line = "tip_down"; }
                    else if (!upSaid && h1 - h0 > 9f) { upSaid = true; line = "tip_up"; }
                    else if (!leftSaid && along > 60f) { leftSaid = true; line = "tip_left"; }
                }
                if (line == null) return;
                tips++;
                tipAt = Time.time + 15f;
                ex.Bark("c1_test", line);
            }

            /// <summary>Stopped at the end: out of the vehicle (a short fade), face to face with the examiner, the verdict;
            /// the scooty test ends with Bunty at his stall.</summary>
            public IEnumerator Pass(CoStep st)
            {
                var ui = StoryUI.Ensure();
                yield return ui.Fade(1f, 0.6f);
                Vector3 at = vehicle ? vehicle.transform.position : P.transform.position;
                Vector3 fwd = vehicle ? vehicle.transform.forward : P.transform.forward; fwd.y = 0f; fwd.Normalize();
                Vector3 left = new Vector3(-fwd.z, 0f, fwd.x);
                if (bike && pbike) pbike.ForceExit();
                else if (car) car.ForceExit();
                for (float w = 0f; w < 1.5f && P && P.CurrentMode != PlayerController.Mode.Normal; w += Time.deltaTime) yield return null;
                var vp = vehicle ? vehicle.GetComponentInChildren<VehicleParts>() : null;
                if (ex)
                {
                    if (vp) vp.Leave(ex.transform);
                    ex.transform.SetParent(null, true);
                    ex.enabled = true;
                    ex.Place(at + left * 2.6f + fwd * 1.2f, -left);
                }
                if (P) SaveGame.Place(P, G(at + left * 1.0f + fwd * 1.2f), Quaternion.LookRotation(left).eulerAngles.y);
                StoryFlags.Set(bike ? StoryRules.DlBike : StoryRules.DlCar, "1");
                var t = new Scene("c1_test", bike ? "c1_5_pass" : "c1_4_pass", 1.6f);
                t.Open("examiner");
                t.Say(bike ? "pass_bike" : "pass_car");
                yield return Talk(t.Close(), ex, 1.6f);
                if (bike)
                {
                    // a little later, at the stall: Bunty
                    yield return ui.Fade(1f, 0.5f);
                    Cleanup();
                    var b = StoryNpc.Get("bunty");
                    if (b && P) SaveGame.Place(P, G(BuntySpot + StationOut * 1.8f), Quaternion.LookRotation(-StationOut).eulerAngles.y);
                    var e = new Scene("c1_test", "c1_5_bunty", 1.8f);
                    e.Open("bunty", "Thodi der baad, Ghumakkad Rentals", "A little later, Ghumakkad Rentals");
                    e.Say("bunty_dl").Say("bunty_joke").Say("nik_thanks");
                    yield return Talk(e.Close(), b, 1.8f);
                }
                else Cleanup();
            }

            public void Cleanup()
            {
                VehicleDamage.Knocked -= Knocked;
                CarController.HitPerson -= HitPerson;
                if (P && vehicle)
                {
                    if (bike && pbike && PlayerBike.Riding == pbike) pbike.ForceExit();
                    else if (car && P.Car == car) car.ForceExit();
                }
                if (ex) StoryNpc.Remove("examiner");
                ex = null;
                if (vehicle) UnityEngine.Object.Destroy(vehicle);
                vehicle = null; car = null; pbike = null;
                StoryRules.Allowed = null;
                if (Minimap.FixedRoute == route) Minimap.FixedRoute = null;
            }

            /// <summary>The ground at p's x / z near the height `refY` (the road's): a ray from 2.5 m above it that ignores
            /// vehicles, people, water and triggers; `up` = the ground's normal (the slope). Else the terrain.</summary>
            static Vector3 Surface(Vector3 p, float refY, out Vector3 up)
            {
                int mask = ~((1 << VehicleFactory.VehicleLayer) | (1 << 8) | (1 << 9) | (1 << 2) | (1 << 4));
                if (Physics.Raycast(new Vector3(p.x, refY + 2.5f, p.z), Vector3.down, out var hit, 6f, mask, QueryTriggerInteraction.Ignore))
                {
                    up = hit.normal.y > 0.8f ? hit.normal : Vector3.up;
                    return hit.point;
                }
                var t = Terrain.activeTerrain;
                up = Vector3.up;
                if (t)
                {
                    Vector3 lp = p - t.transform.position;
                    var td = t.terrainData;
                    up = td.GetInterpolatedNormal(lp.x / td.size.x, lp.z / td.size.z);
                    return new Vector3(p.x, t.SampleHeight(p) + t.transform.position.y, p.z);
                }
                return G(p);
            }
        }

        // ================================================================== scenes put together from named lines
        /// <summary>Plays a put-together scene face to face with `npc` (null: where he is) and waits for its end.</summary>
        public static IEnumerator Talk(Scene s, StoryNpc npc, float gap)
        {
            while (Cutscene.Playing || StoryDirector.Current) yield return null;
            bool done = false;
            if (!StoryTalk.Play(npc, s.Script, () => done = true, gap)) { Debug.LogWarning($"[Nainital] chapter 1: scene {s.Script.id} did not start"); yield break; }
            while (!done) yield return null;
        }

        /// <summary>
        /// A code scene made of the lines of a scene file (by name) and the camera framings that go with them: a two-shot to
        /// open (a place's name low on the screen when given), then each line over the listener's shoulder onto the one
        /// who speaks; choices with their branches (labels), hooks (the licence card).
        /// </summary>
        public class Scene
        {
            readonly Cutscene.StoryScript src;
            public readonly Cutscene.StoryScript Script;
            readonly float gap, drop;
            string lastCam;
            static readonly Dictionary<string, Cutscene.StoryScript> files = new Dictionary<string, Cutscene.StoryScript>();

            static Cutscene.StoryScript File(string f)
            {
                if (!files.TryGetValue(f, out var s) || s == null) files[f] = s = Cutscene.Load(f) ?? new Cutscene.StoryScript();
                return s;
            }

            /// <param name="drop">how much lower the cameras are (people who sit: StoryKit)</param>
            public Scene(string file, string id, float gap, float drop = 0f)
            {
                src = File(file);
                this.gap = gap;
                this.drop = drop;
                Script = new Cutscene.StoryScript { id = id, playerKey = "Nikhil", playerEn = "Nikhil", skippable = true };
                AddActors(src);
            }

            void AddActors(Cutscene.StoryScript from)
            {
                foreach (var a in from.actors)
                    if (!Script.actors.Exists(x => x.name == a.name))
                        Script.actors.Add(new Cutscene.ActorDef { name = a.name, nameKey = a.nameKey, nameEn = a.nameEn, color = a.color, prop = true });
            }

            Scene Add(Cutscene.Step s) { Script.steps.Add(s); return this; }

            /// <summary>Black for an instant, the bars, a two-shot of `who` and him from the side, the place's name, the fade in.</summary>
            public Scene Open(string who, string placeKey = null, string placeEn = null)
            {
                Add(new Cutscene.Step { op = "fade", v = "1", t = 0f });
                Add(new Cutscene.Step { op = "bars", v = "1" });
                Add(new Cutscene.Step { op = "cam", of = who, pos = new[] { 2.35f, 1.72f - drop, gap * 0.55f }, look = new[] { -0.25f, 1.45f - drop, gap * 0.55f }, fov = 40f });
                lastCam = "wide";
                if (!string.IsNullOrEmpty(placeKey)) Add(new Cutscene.Step { op = "placecard", key = placeKey, en = placeEn ?? placeKey, t = 3.2f });
                Add(new Cutscene.Step { op = "fade", v = "0", t = 0.6f });
                Add(new Cutscene.Step { op = "wait", t = 0.5f });
                return this;
            }

            public Scene Close()
            {
                Add(new Cutscene.Step { op = "bars", v = "0" });
                return Add(new Cutscene.Step { op = "end" });
            }

            static Cutscene.Step Clone(Cutscene.Step s)
            {
                var c = new Cutscene.Step { op = s.op, who = s.who, name = s.name, key = s.key, en = s.en, voice = s.voice, anim = s.anim, flag = s.flag, t = s.t, def = s.def };
                if (s.opts != null) { c.opts = new List<Cutscene.Opt>(); foreach (var o in s.opts) c.opts.Add(new Cutscene.Opt { key = o.key, en = o.en, v = o.v, go = o.go }); }
                return c;
            }

            static Cutscene.Step Find(Cutscene.StoryScript f, string op, string name)
            {
                foreach (var s in f.steps) if (s.op == op && s.name == name) return s;
                return null;
            }

            /// <summary>The line `name` of this scene's file, with the camera on whoever speaks it.</summary>
            public Scene Say(string name) => SayLine(Find(src, "say", name), name);

            /// <summary>A line from another scene file (Sharma ji at the hotel door in a tourist's scene).</summary>
            public Scene SayFrom(string file, string name)
            {
                var f = File(file);
                AddActors(f);
                return SayLine(Find(f, "say", name), name);
            }

            Scene SayLine(Cutscene.Step s, string name)
            {
                if (s == null) { Debug.LogWarning($"[Nainital] chapter 1: no line '{name}' for {Script.id}"); return this; }
                string who = string.IsNullOrEmpty(s.who) ? null : s.who;
                if (who != null && lastCam != who)
                {
                    // over the listener's shoulder (both cameras on the same side of the line between them)
                    // (people who sit: further out to the side and a little higher, or the listener's back fills the frame)
                    float side = drop > 0f ? 0.86f : 0.48f, up = 1.64f - drop + (drop > 0f ? 0.16f : 0f), back = gap + (drop > 0f ? 0.42f : 0.62f);
                    float[] pos = who == "player" ? new[] { -side, up, back } : new[] { side, up, back };
                    Add(new Cutscene.Step { op = "cam", of = who, pos = pos, fov = 32f });
                    lastCam = who;
                }
                return Add(Clone(s));
            }

            /// <summary>The choice `name` of the file; `go` = where each option leads (labels), in order.</summary>
            public Scene Choice(string name, params string[] go)
            {
                var s = Find(src, "choice", name);
                if (s == null) { Debug.LogWarning($"[Nainital] chapter 1: no choice '{name}' for {Script.id}"); return this; }
                var c = Clone(s);
                if (go != null && c.opts != null) for (int i = 0; i < c.opts.Count && i < go.Length; i++) c.opts[i].go = go[i];
                return Add(c);
            }

            public Scene Label(string n) => Add(new Cutscene.Step { op = "label", name = n });
            public Scene Goto(string n) => Add(new Cutscene.Step { op = "goto", go = n });
            public Scene Call(string hook) => Add(new Cutscene.Step { op = "call", name = hook, wait = true });
        }
    }

    /// <summary>A step run by a coroutine that can fail the mission (a reason in `fail`) or end it (the coroutine ends).</summary>
    public class CoStep : MissionStep
    {
        readonly Func<CoStep, IEnumerator> run;
        readonly Func<Vector3?> target;
        public Func<string> progress;
        public Func<float> progress01;
        public string fail;
        bool done;
        Coroutine co;

        public CoStep(string text, Func<CoStep, IEnumerator> run, Func<Vector3?> target = null) { this.text = text; this.run = run; this.target = target; }
        public override void Begin() { done = false; fail = null; co = StoryMissions.Run(Wrap()); }
        IEnumerator Wrap() { var e = run(this); if (e != null) yield return e; done = true; }
        public override void End() { if (co != null && !done) StoryMissions.Stop(co); co = null; }
        public override bool Done() => done && fail == null;
        public override string Failed => fail;
        public override Vector3? Target => target?.Invoke();
        public override string Progress => progress?.Invoke() ?? "";
        public override float Progress01 => progress01 != null ? progress01() : base.Progress01;
    }
}
