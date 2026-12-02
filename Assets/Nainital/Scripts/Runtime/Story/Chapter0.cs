using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Chapter 0 - Prologue "Akela Safar" (docs/Nainital_Story_Mission_Bible.docx, B. Chapter 0; docs/STORY.md):
    ///   0.0  The Last Trip  - the family's car on the Haldwani - Nainital highway (owner, 26 Nov 2026: "crash haldwani
    ///        nainital road pe krna"), the talk, the car from the wrong side, the crash at the valley's edge, the fire, the
    ///        QTE out through the broken glass, the ambulance and the police.
    ///   0.0b Sirens         - his eyes in the ambulance: blur, the lights, the site falling behind through the back window.
    ///   0.0c Waking Up      - the hospital room, the nurse, the doctor.
    ///   0.1  A New Start    - a few days later on the Mall Road: the basics (walk, run, camera, map, phone), to the lake.
    ///   0.2  A Roof Over My Head - the Uncle at the lake, follow him towards the Zoo Road house, the landlord, Uncle gone,
    ///        sleep = save.
    /// The scenes are Unity Timelines in Assets/Nainital/Scenes/Story_C0.unity (owner, 26 Nov 2026: "timeline pe shift
    /// krdo"), first made by Editor/StoryTimelineBaker from the places and the motion below, then edited by hand. This file
    /// holds the missions, the tutorial checks, Uncle's walk, and the highway / ground helpers the baker uses.
    /// </summary>
    public static class Chapter0
    {
        public const string Scene = "Story_C0";

        // ------------------------------------------------------------------ places (world x, z), measured 26 Nov 2026
        public static readonly Vector3 HighwayStart = new Vector3(150f, 0f, -3240f);   // the map's edge on the Haldwani highway
        public static readonly Vector3 Bend = new Vector3(267.1f, 0f, -3034.3f);       // the bend: a ~46 m drop on the left going up
        public static readonly Vector3 HighwayFar = new Vector3(16f, 0f, -2354f);      // further up towards Nainital
        public static readonly Vector3 MallStart = new Vector3(833.0f, 0f, -895.8f);   // Lower Mall, ~160 m from Tallital
        public static readonly Vector3 UncleSpot = new Vector3(804.1f, 0f, -742.9f);   // Lower Mall by the lake, ~315 m from Tallital
        public static readonly Vector3 HouseFront = new Vector3(1233.0f, 0f, -1255.3f);   // the Zoo Road house's front at the road (build log)
        public const float Lane = 2.0f;   // a lane's middle from the highway's (8 m wide)

        // Uncle's walk (26 Nov 2026): the house's only way in is the Zoo Road from the Snow View Road, ~800 m from any point
        // by the lake - too long to follow. He walks the first ~290 m (up the Upper Mall, the hairpin onto the Snow View
        // Road towards the Zoo Road), then the scene cuts to the house. Shortest walk on world.json's roads and paths
        // (centre lines, x / z pairs); StartWalk keeps him to the side of the road.
        static readonly float[] WalkXZ = {
            804.1f, -742.9f, 811.4f, -737.9f, 809.3f, -728.3f, 807.7f, -720.5f, 805.1f, -708.9f, 803.3f, -701.1f, 801.5f, -693.4f,
            799.5f, -685.7f, 797.4f, -678.0f, 794.4f, -668.4f, 792.2f, -662.7f, 789.2f, -655.4f, 786.2f, -648.0f, 783.3f, -640.6f,
            785.0f, -635.1f, 801.2f, -665.4f, 817.4f, -695.8f, 827.6f, -718.0f, 832.7f, -729.1f, 837.4f, -736.8f, 860.2f, -763.0f,
            880.2f, -788.9f };

        // ------------------------------------------------------------------ the chain
        public static void Build(List<Mission> list)
        {
            var m0 = new Mission { id = "s0_0", title = "The Last Trip", intro = "", story = true, quiet = true, giver = StoryWalker.Ground(MallStart + new Vector3(2f, 0f, 3f)) };
            m0.steps.Add(new TimelineStep(Scene, "c0_0_trip") { checkpoint = true });
            // the intro's rules (owner, 29 Nov 2026): nobody about, no vehicles, no fighting, fed - till the chapter ends
            m0.onBegin = _ => StoryRules.Intro(null, 0f);
            list.Add(m0);

            var m1 = new Mission { id = "s0_0b", title = "Sirens", story = true, quiet = true, autoStart = true };
            m1.steps.Add(new TimelineStep(Scene, "c0_0b_sirens") { checkpoint = true });
            m1.onBegin = _ => StoryRules.Intro(null, 0f);   // (each mission of the chapter, also when a save resumes there)
            list.Add(m1);

            var m2 = new Mission { id = "s0_0c", title = "Waking Up", story = true, quiet = true, autoStart = true };
            m2.steps.Add(new TimelineStep(Scene, "c0_0c_hospital") { checkpoint = true });
            m2.onBegin = _ => StoryRules.Intro(null, 0f);
            list.Add(m2);

            var m3 = new Mission { id = "s0_1", title = "A New Start", story = true, autoStart = true,
                intro = "Naya shehar, nayi shuruaat. Chalna-phirna seekho aur jheel ke kinare jaao." };
            // only the Lower Mall from where he stands to the lake's railing: the road's route, 7 m either side
            m3.onBegin = _ => { StoryRules.Intro(null, 0f); StoryMissions.Run(IntroWay()); };
            m3.steps.Add(new TimelineStep(Scene, "c0_1_newstart") { checkpoint = true });
            float ran = 0f, looked = 0f, held = 0f;
            bool mapSeen = false, phoneSeen = false;
            // one key at a time in the middle of the screen (owner, 29 Nov 2026: "WASD me ek ek krke mid screen pe btaao")
            void Key(string key, string touch, string what, System.Func<bool> pressed)
            {
                m3.steps.Add(new WhenStep(what, () => (held = pressed() ? held + Time.deltaTime : Mathf.Max(0f, held - Time.deltaTime * 0.5f)) > 0.7f,
                    begin: () => { held = 0f; StoryUI.Ensure().Hint(GameInput.TouchUI ? touch : key, Loc.T(what)); },
                    end: () => StoryUI.Ensure().Hint(null, null)));
            }
            Key("W", "^", "Aage chalo", () => GameInput.Move.y > 0.5f);
            Key("S", "v", "Peeche chalo", () => GameInput.Move.y < -0.5f);
            Key("A", "<", "Baayein chalo", () => GameInput.Move.x < -0.5f);
            Key("D", ">", "Daayein chalo", () => GameInput.Move.x > 0.5f);
            m3.steps.Add(new WhenStep("Daudo: Shift dabaake rakho", () => (ran += Speed() > 4.6f ? Time.deltaTime : 0f) > 1.2f,
                begin: () => { ran = 0f; lastPos = P ? P.transform.position : Vector3.zero; StoryUI.Ensure().Hint(GameInput.KeyName("SHIFT"), Loc.T(GameInput.TouchUI ? "Daudo: Run button dabaake rakho" : "Daudo: dabaake rakho")); },
                end: () => StoryUI.Ensure().Hint(null, null)));
            m3.steps.Add(new WhenStep("Camera ghumao: mouse (ya screen pe ungli)", () => (looked += Mathf.Abs(GameInput.Look.x) + Mathf.Abs(GameInput.Look.y)) > 140f,
                begin: () => { looked = 0f; StoryUI.Ensure().Hint(GameInput.TouchUI ? "DRAG" : "MOUSE", Loc.T(GameInput.TouchUI ? "Camera ghumao: screen ke daayein ungli ghisao" : "Camera ghumao")); },
                end: () => StoryUI.Ensure().Hint(null, null)));
            m3.steps.Add(new WhenStep("Naksha kholo aur band karo: M", () => { if (Minimap.BigMapOpen) mapSeen = true; return mapSeen && !Minimap.BigMapOpen; },
                begin: () => { mapSeen = false; StoryUI.Ensure().Hint(GameInput.KeyName("M"), Loc.T(GameInput.TouchUI ? "Upar map button se naksha kholo, phir band karo" : "Naksha kholo, phir band karo")); }, end: () => StoryUI.Ensure().Hint(null, null)));
            m3.steps.Add(new WhenStep("Phone kholo aur band karo: T", () => { if (Phone.IsOpen) phoneSeen = true; return phoneSeen && !Phone.IsOpen; },
                begin: () => { phoneSeen = false; StoryUI.Ensure().Hint(GameInput.KeyName("T"), Loc.T(GameInput.TouchUI ? "Upar phone button se phone kholo, phir band karo (X)" : "Phone kholo, phir band karo")); }, end: () => StoryUI.Ensure().Hint(null, null)));
            m3.steps.Add(new GoToStep("Jheel ke kinare jaao", StoryWalker.Ground(UncleSpot), 5f));
            list.Add(m3);

            var m4 = new Mission { id = "s0_2", title = "A Roof Over My Head", story = true, autoStart = true, giver = StoryWalker.Ground(UncleSpot),
                intro = "", passNote = "Ghar mil gaya - bistar pe sone se game save hota hai" };
            m4.onBegin = _ => StoryRules.Intro(null, 0f);
            m4.steps.Add(new TimelineStep(Scene, "c0_2_uncle") { checkpoint = true });
            // 29 Nov 2026 (owner: "uncle bike pe lejaaye ghr tk. and proper road se..not wierd route...and bethne ka option
            // dena"; on foot Uncle went through things and up over the road): Uncle waits on his bike at the road, the
            // player gets on behind him (E), Uncle rides the roads towards the Zoo Road, then the house
            m4.steps.Add(new HookStep("", RideReady));
            bool asked = false;
            m4.steps.Add(new WhenStep("Uncle ke peeche bike pe baitho", () => SitBehind(ref asked), () => uncleBike ? uncleBike.transform.position : (Vector3?)null,
                begin: () => { asked = false; StoryUI.Ensure().Hint(GameInput.TouchUI ? Loc.L("BAITHO", "GET ON") : "E", Loc.T(GameInput.TouchUI ? "Bike ke paas jao, Baitho button dabao" : "Uncle ke peeche baitho")); },
                end: () => StoryUI.Ensure().Hint(null, null)));
            m4.steps.Add(new HookStep("", Ride));
            m4.steps.Add(new TimelineStep(Scene, "c0_2_house"));
            m4.steps.Add(new HookStep("", () => { StoryRules.Way(new List<Vector3> { StoryWalker.Ground(HouseFront), Bed() ?? StoryWalker.Ground(HouseFront) }, 12f); return null; }));
            m4.steps.Add(new WhenStep("Ghar ke andar bistar pe so jao (save)", () => HouseBed.SleepCount > sleeps, () => Bed(),
                begin: () => sleeps = HouseBed.SleepCount));
            m4.onEnd = ok => { StopWalk(); EndRide(); StoryRules.Clear(); };   // the chapter's end: the town opens up
            list.Add(m4);
        }

        /// <summary>The intro's corridor once the road graph is ready (a straight line could cut across a bend of the road).</summary>
        static IEnumerator IntroWay()
        {
            for (float w = 0f; w < 20f; w += 0.5f)
            {
                var pts = new List<Vector3>();
                if (RoadRoute.ReadyAny() && RoadRoute.Find(StoryWalker.Ground(MallStart), StoryWalker.Ground(UncleSpot), pts) && pts.Count > 1)
                { StoryRules.Way(pts, 7f); Debug.Log($"[Nainital] chapter 0: the intro's way {pts.Count} points"); yield break; }
                yield return new WaitForSecondsRealtime(0.5f);
            }
            Debug.LogWarning("[Nainital] chapter 0: no road route for the intro's way - left open");
        }

        /// <summary>The way along the roads from a to b (RoadRoute), else the straight line: the intro's corridor.</summary>
        static List<Vector3> WayTo(Vector3 a, Vector3 b)
        {
            var pts = new List<Vector3>();
            if (!(RoadRoute.ReadyAny() && RoadRoute.Find(StoryWalker.Ground(a), StoryWalker.Ground(b), pts) && pts.Count > 1))
            { pts.Clear(); pts.Add(StoryWalker.Ground(a)); pts.Add(StoryWalker.Ground(b)); }
            return pts;
        }

        static int sleeps;
        static Vector3 lastPos;
        static PlayerController P => PlayerController.Instance;
        public static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }
        static float Speed()
        {
            if (!P || Time.deltaTime <= 0f) return 0f;
            Vector3 p = P.transform.position;
            float v = Flat(p - lastPos) / Time.deltaTime;
            lastPos = p;
            return v;
        }
        static Vector3? Bed() { var b = Object.FindAnyObjectByType<HouseBed>(); return b ? b.transform.position : (Vector3?)null; }

        // ------------------------------------------------------------------ the highway (the baker draws the drive with these)
        public static readonly List<Vector3> Route = new List<Vector3>();
        public static readonly List<float> RouteS = new List<float>();
        public static float BendS { get; private set; }
        public static float ImpactS => BendS - 12f;
        public static float RouteLength => RouteS.Count > 0 ? RouteS[RouteS.Count - 1] : 0f;

        /// <summary>The highway's centre line from the map's edge up past the bend (RoadRoute; its Nearest counts height
        /// too, so the ends are put on the ground first).</summary>
        public static bool BuildRoute()
        {
            Route.Clear(); RouteS.Clear();
            bool ok = RoadRoute.ReadyAny() && RoadRoute.Find(StoryWalker.Ground(HighwayStart), StoryWalker.Ground(HighwayFar), Route) && Route.Count > 4;
            if (!ok)
            {
                Debug.LogWarning("[Nainital] chapter 0: no road route on the highway, a straight line instead");
                Route.Clear();
                for (int i = 0; i <= 40; i++) Route.Add(StoryWalker.Ground(Vector3.Lerp(HighwayStart, HighwayFar, i / 40f)));
            }
            float acc = 0f;
            for (int i = 0; i < Route.Count; i++) { if (i > 0) acc += Flat(Route[i] - Route[i - 1]); RouteS.Add(acc); }
            float bd = float.MaxValue;
            BendS = 0f;
            for (int i = 0; i < Route.Count; i++) { float d = Flat(Route[i] - Bend); if (d < bd) { bd = d; BendS = RouteS[i]; } }
            Debug.Log($"[Nainital] chapter 0: highway route {Route.Count} points, {acc:F0} m, the bend at {BendS:F0} m");
            return ok;
        }

        public static void Sample(float s, out Vector3 p, out Vector3 tan)
        {
            s = Mathf.Clamp(s, 0f, RouteLength);
            int i = 1;
            while (i < RouteS.Count - 1 && RouteS[i] < s) i++;
            float a = RouteS[i - 1], b = RouteS[i];
            float u = b > a ? (s - a) / (b - a) : 0f;
            p = Vector3.Lerp(Route[i - 1], Route[i], u);
            tan = Route[i] - Route[i - 1]; tan.y = 0f;
            if (i + 1 < Route.Count) { Vector3 t2 = Route[i + 1] - Route[i]; t2.y = 0f; tan = Vector3.Lerp(tan.normalized, t2.normalized, u); }
            tan = tan.sqrMagnitude > 1e-6f ? tan.normalized : Vector3.forward;
        }

        public static Vector3 LeftOf(Vector3 tan) => new Vector3(-tan.z, 0f, tan.x);

        /// <summary>A vehicle on the route at s, `lateral` metres to the left of the way up (negative: right), turned
        /// `yaw` degrees from the way up (180: coming down), sat on the ground under its four tyres.</summary>
        public static void PlaceOnRoute(GameObject car, float s, float lateral, float yaw)
        {
            if (!car) return;
            Sample(s, out var p, out var tan);
            Vector3 c = p + LeftOf(tan) * lateral;
            Vector3 fwd = Quaternion.AngleAxis(yaw, Vector3.up) * tan;
            Vector3 f = StoryWalker.Ground(c + fwd * 1.3f), r = StoryWalker.Ground(c - fwd * 1.3f);
            Vector3 dir = f - r;
            car.transform.SetPositionAndRotation((f + r) * 0.5f, Quaternion.LookRotation(dir.sqrMagnitude > 1e-4f ? dir.normalized : fwd, Vector3.up));
            SitOnGround(car);
        }

        /// <summary>The car on its four tyres: turned to the plane under its wheels and lowered / raised till the tyres touch
        /// (a slope, the road's camber; the model's pivot is not always at the tyres' bottom).</summary>
        public static void SitOnGround(GameObject car, float extraPitch = 0f, float extraRoll = 0f)
        {
            var vp = car ? car.GetComponentInChildren<VehicleParts>() : null;
            if (!vp) return;
            var hub = vp.SuspensionPoints();
            float wr = Mathf.Max(0.2f, vp.wheelRadius);
            var tr = vp.transform;
            var g = new Vector3[4];
            for (int i = 0; i < 4; i++) g[i] = StoryWalker.Ground(tr.TransformPoint(hub[i] - Vector3.up * wr) + Vector3.up * 1.5f);
            Vector3 fwd = (g[0] + g[1]) * 0.5f - (g[2] + g[3]) * 0.5f, right = (g[1] + g[3]) * 0.5f - (g[0] + g[2]) * 0.5f;
            if (fwd.sqrMagnitude < 1e-4f || right.sqrMagnitude < 1e-4f) return;
            Vector3 up = Vector3.Cross(fwd, right).normalized;
            car.transform.rotation = Quaternion.LookRotation(fwd.normalized, up) * Quaternion.Euler(extraPitch, 0f, extraRoll);
            float dy = 0f;
            for (int i = 0; i < 4; i++) dy += g[i].y - tr.TransformPoint(hub[i] - Vector3.up * wr).y;
            car.transform.position += Vector3.up * (dy / 4f);
        }

        /// <summary>Which way the lake is from a point (its nearest edge).</summary>
        public static Vector3 TowardLake(Vector3 p)
        {
            var la = LakeArea.Instance ? LakeArea.Instance : Object.FindAnyObjectByType<LakeArea>();
            if (!la || la.innerOutline == null || la.innerOutline.Length < 3) return Vector3.right;
            Vector2 q = new Vector2(p.x, p.z), best = q; float bd = float.MaxValue;
            var o = la.innerOutline;
            for (int i = 0; i < o.Length; i++)
            {
                Vector2 a = o[i], b = o[(i + 1) % o.Length], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                Vector2 c = a + ab * t;
                float d = (c - q).sqrMagnitude;
                if (d < bd) { bd = d; best = c; }
            }
            Vector3 dir = new Vector3(best.x - p.x, 0f, best.y - p.z);
            return dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.right;
        }

        // ------------------------------------------------------------------ 0.2: Uncle's bike (29 Nov 2026)
        static BikeRide uncleBike;
        /// <summary>Tests: an E press by the bike (StoryTest.GetOnBike).</summary>
        public static bool TestPress;
        public static Transform UncleBike => uncleBike ? uncleBike.transform : null;
        static GameObject uncleRider;
        static List<Vector3> rideWay;
        const float RideSpeed = 9f;

        /// <summary>Uncle on his bike at the road's left edge by the lake, facing the way to the house (the roads' route).</summary>
        static IEnumerator RideReady()
        {
            EndRide();
            var lib = VehicleLibrary.Instance;
            var e = lib ? (lib.Bike("bike_commuter125") ?? lib.PickBike(0.5f)) : null;
            if (e == null) { Debug.LogWarning("[Nainital] chapter 0: no bike in the library"); yield break; }
            // the roads' route, never a straight line (29 Nov 2026: just after a start the road graph was not ready yet,
            // the way came out as 2 points through the houses): wait for it, try again
            rideWay = null;
            for (float w = 0f; w < 20f; w += 0.5f)
            {
                var pts = new List<Vector3>();
                if (RoadRoute.ReadyAny() && RoadRoute.Find(StoryWalker.Ground(UncleSpot), StoryWalker.Ground(HouseFront), pts) && pts.Count > 4) { rideWay = pts; break; }
                yield return new WaitForSecondsRealtime(0.5f);
            }
            if (rideWay == null) { Debug.LogWarning("[Nainital] chapter 0: no road route to the house"); rideWay = WayTo(UncleSpot, HouseFront); }
            Vector3 dir = rideWay.Count > 1 ? rideWay[Mathf.Min(2, rideWay.Count - 1)] - rideWay[0] : Vector3.forward; dir.y = 0f;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward;
            Vector3 at = StoryWalker.Ground(rideWay[0] + LeftOf(dir) * 1.6f + Vector3.up * 2f);
            var go = BikeRide.Create(e, "Story: Uncle's bike");
            uncleBike = go.GetComponent<BikeRide>();
            uncleBike.Place(at, dir);
            uncleBike.Park();
            uncleRider = Cutscene.MakePerson("Story: Uncle riding", "m_uncle", false, true, false, out var rig);
            if (uncleBike.Parts) uncleBike.Parts.Sit(uncleRider.transform, rig, 0);
            else { uncleRider.transform.SetParent(uncleBike.model, false); uncleRider.transform.localPosition = uncleBike.SeatLocal; }
            StoryRules.AllowRide = true;
            // only the way from the railing to the bike
            StoryRules.Way(new List<Vector3> { StoryWalker.Ground(UncleSpot), at }, 6f);
            float len = 0f; for (int i = 1; i < rideWay.Count; i++) len += Flat(rideWay[i] - rideWay[i - 1]);
            Debug.Log($"[Nainital] chapter 0: Uncle's bike at {at:F0}, the ride {rideWay.Count} points, {len:F0} m on the roads");
            yield break;
        }

        /// <summary>The player's E by the bike puts him on its back seat; done once he sits there.</summary>
        static bool SitBehind(ref bool asked)
        {
            if (!P || !uncleBike) return false;
            if (P.CurrentMode == PlayerController.Mode.Mount && !P.Boarding) return true;
            if (!asked && Flat(P.transform.position - uncleBike.transform.position) < 3f) GameInput.AskUse("Baitho");   // the phone's button
            if (!asked && (GameInput.InteractPressed || TestPress) && Flat(P.transform.position - uncleBike.transform.position) < 3f)
            {
                asked = true;
                if (uncleBike.Parts && uncleBike.Parts.SeatCount > 1) P.BoardPassenger(uncleBike.Parts, 1);
                else asked = false;
            }
            return false;
        }

        /// <summary>Uncle rides the roads all the way and stops at the road outside the house (owner, 29 Nov 2026: "bike
        /// properly us ghr ke bhaar hi ruke..ye yaad rkhna"): the bike steers for a point ahead on the way, keeping left,
        /// slows over the last 25 m and stands. The engine is heard (its pitch with the speed). The ride is long, so it can be
        /// skipped (hold Esc / Tab, "jo pahucne se 2 second pehle krdega sbkuch"): a short fade and the bike is ~2 s from
        /// the house, riding on to stop there. Then the screen goes dark and he gets off.</summary>
        static IEnumerator Ride()
        {
            if (!uncleBike || rideWay == null || rideWay.Count < 2) yield break;
            StoryRules.Corridor.Clear();
            var ui = StoryUI.Ensure();
            // the way's length from its start to each point (how far there is still to go)
            var S = new float[rideWay.Count];
            for (int k = 1; k < rideWay.Count; k++) S[k] = S[k - 1] + Flat(rideWay[k] - rideWay[k - 1]);
            float total = S[S.Length - 1];
            Vector3 KeepLeft(int k)
            {
                Vector3 d = rideWay[Mathf.Min(k + 1, rideWay.Count - 1)] - rideWay[Mathf.Max(0, k - 1)]; d.y = 0f;
                return rideWay[k] + (d.sqrMagnitude > 1e-4f ? LeftOf(d.normalized) * 1.4f : Vector3.zero);
            }
            // the engine
            var eng = uncleBike.gameObject.AddComponent<AudioSource>();
            eng.clip = Resources.Load<AudioClip>("Audio/veh/eng_bike");
            eng.loop = true; eng.spatialBlend = 0.6f; eng.minDistance = 4f; eng.maxDistance = 80f; eng.dopplerLevel = 0f;
            eng.volume = 0.75f * GameSettings.Master; eng.pitch = 0.7f;
            if (eng.clip) eng.Play();
            ui.SkipAllowed = true; ui.SkipRequested = false;
            StoryRules.SkipOffered = true;
            // they talk on the way (owner, 29 Nov 2026: GTA-style talk on the ride, then his three questions)
            talkCut = false; talking = true;
            var talk = StoryMissions.Run(RideTalk());
            int i = 1;
            float t = 0f, still = 0f;
            while (uncleBike)
            {
                Vector3 pos = uncleBike.transform.position;
                while (i < rideWay.Count - 1 && Flat(rideWay[i] - pos) < 7f) i++;
                float left = total - S[i] + Flat(rideWay[i] - pos);
                if (ui.SkipRequested)
                {
                    ui.SkipRequested = false;
                    if (left > 30f)
                    {
                        // to ~2 s (20 m) before the stop, behind a short fade (the talk is skipped with it)
                        talkCut = true; StoryMissions.Stop(talk); StoryVoice.Stop(); EndChoice(); talking = false;
                        yield return ui.Fade(1f, 0.35f);
                        int k = S.Length - 1;
                        while (k > 1 && total - S[k] < 20f) k--;
                        Vector3 d = rideWay[Mathf.Min(k + 1, rideWay.Count - 1)] - rideWay[k]; d.y = 0f;
                        uncleBike.Place(StoryWalker.Ground(KeepLeft(k) + Vector3.up * 2f), d.sqrMagnitude > 1e-4f ? d.normalized : uncleBike.Forward);
                        i = Mathf.Min(k + 1, rideWay.Count - 1);
                        yield return ui.Fade(0f, 0.35f);
                        continue;
                    }
                }
                bool last = i >= rideWay.Count - 1;
                float want = left < 25f ? Mathf.Lerp(0f, RideSpeed, Mathf.Clamp01((left - 2f) / 23f)) : Mathf.Min(RideSpeed, 1.5f + t * 2.2f);
                uncleBike.Drive(last ? KeepLeft(rideWay.Count - 1) : KeepLeft(i), want, Time.fixedDeltaTime);
                if (eng) eng.pitch = Mathf.Lerp(eng.pitch, 0.7f + Mathf.Clamp01(uncleBike.Speed / RideSpeed) * 0.6f, Time.fixedDeltaTime * 3f);
                t += Time.fixedDeltaTime;
                // there: standing at the road outside the house
                if (left < 4f && uncleBike.Speed < 0.4f) { if ((still += Time.fixedDeltaTime) > 0.8f) break; }
                if (t > total / 3f + 60f) break;   // (a safety net: never ride for ever)
                yield return new WaitForFixedUpdate();
            }
            ui.SkipAllowed = false; ui.SkipRequested = false;
            StoryRules.SkipOffered = false;
            // a question asked is answered in full before they get off (he waits on the bike, at most 40 s)
            for (float w = 0f; w < 40f && talking && !talkCut; w += Time.deltaTime) yield return null;
            StoryMissions.Stop(talk); StoryVoice.Stop(); EndChoice(); talking = false;
            Debug.Log($"[Nainital] chapter 0: Uncle's bike stopped at {(uncleBike ? uncleBike.transform.position : Vector3.zero):F1}, {t:F0} s");
            yield return ui.Fade(1f, 0.9f);
            if (P && uncleBike && uncleBike.Parts) { uncleBike.Parts.Leave(P.transform); P.AlightPassenger(uncleBike.Parts, StoryWalker.Ground(HouseFront)); }
            yield return new WaitForSecondsRealtime(1.6f);
            EndRide();
            StoryRules.AllowRide = false;
        }

        // ------------------------------------------------------------------ 0.2: the talk on the bike (29 Nov 2026)
        static bool talking, talkCut, choosing;
        const string RideScene = "c0_2_ride";

        /// <summary>Uncle and Nikhil talk on the way: Nainital, the work there, "you can always stay in that house"; then his
        /// three questions (how far is the house / who are you / how do you know about mummy-papa), each answered in full
        /// before the next choice. Lines: Tools/story/scenes/c0_2_ride.json.</summary>
        static IEnumerator RideTalk()
        {
            var mouth = uncleRider;
            IEnumerator Gap(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }
            yield return Gap(3f);
            foreach (var l in new[] { "ride1", "ride2", "ride3", "ride4", "ride5", "ride6", "ride7" })
            {
                var who = StoryTalk.Line(RideScene, l);
                yield return StoryVoice.Say(RideScene, l, who != null && who.who == "uncle" ? mouth : null);
                yield return Gap(0.6f);
            }
            var left = new List<(string q, string a, string key, string en)>
            {
                ("q_far", "a_far", "Aapka ghar kitna door hai?", "How far is your house?"),
                ("q_who", "a_who", "Aap kaun hain?", "Who are you?"),
                ("q_parents", "a_parents", "Aapko mere mummy-papa ke baare mein kaise pata?", "How do you know about my mummy and papa?"),
            };
            while (left.Count > 0)
            {
                var opts = new List<string>();
                foreach (var o in left) opts.Add(Loc.L(o.key, o.en));
                int got = -1;
                choosing = true;
                GameInput.UiBlocking = true;
                yield return StoryUI.Ensure().Choose(opts, k => got = k, 14f, 0, Loc.L("Uncle se poochho", "Ask Uncle"));
                GameInput.UiBlocking = false;
                choosing = false;
                if (got < 0 || got >= left.Count) got = 0;
                var pick = left[got];
                left.RemoveAt(got);
                yield return StoryVoice.Say(RideScene, pick.q);
                yield return Gap(0.4f);
                yield return StoryVoice.Say(RideScene, pick.a, mouth);
                yield return Gap(0.8f);
            }
            yield return StoryVoice.Say(RideScene, "ride_end", mouth);
            talking = false;
            // the rest of the way is quiet: say it can be skipped (the ride is ~3 min; owner: "user bore na ho")
            GameEvents.ShowToast(GameInput.TouchUI ? Loc.L("Ghar tak skip karna ho to upar-daayein Skip ko dabaye rakho", "Hold Skip (top right) to skip to the house")
                                                   : Loc.L("Ghar tak skip karna ho to Esc dabaye rakho", "Hold Esc to skip to the house"), 4f);
        }

        static void EndChoice()
        {
            if (!choosing) return;
            choosing = false;
            GameInput.UiBlocking = false;
            var ui = StoryUI.Instance;
            if (ui) ui.CancelChoice();
        }

        static void EndRide()
        {
            if (uncleRider) Object.Destroy(uncleRider);
            if (uncleBike) Object.Destroy(uncleBike.gameObject);
            uncleRider = null; uncleBike = null;
        }

        // ------------------------------------------------------------------ 0.2: Uncle's walk (before 29 Nov 2026)
        static StoryWalker walker;

        static IEnumerator StartWalk()
        {
            StopWalk();
            var go = Cutscene.MakePerson("Story: Uncle", "m_uncle", false, true, false, out var rig);
            walker = go.AddComponent<StoryWalker>();
            walker.rig = rig;
            walker.follower = P ? P.transform : null;
            walker.speed = 1.6f;
            // from where the lake scene left him (its StoryActor "uncle"), else the spot by the railing
            Vector3 start = StoryDirector.LastPoses.TryGetValue("uncle", out var up) ? up.position : StoryWalker.Ground(UncleSpot);
            var pts = new List<Vector3>();
            for (int i = 0; i + 1 < WalkXZ.Length; i += 2) pts.Add(new Vector3(WalkXZ[i], 0f, WalkXZ[i + 1]));
            var path = new List<Vector3> { start };
            for (int i = 0; i < pts.Count; i++)
            {
                // 1.6 m left of the centre line (the side of the road; a hairpin's corner keeps its own point)
                Vector3 a = pts[Mathf.Max(0, i - 1)], b = pts[Mathf.Min(pts.Count - 1, i + 1)];
                Vector3 t = b - a; t.y = 0f;
                Vector3 off = t.sqrMagnitude > 1e-4f && i > 0 && i < pts.Count - 1 ? LeftOf(t.normalized) * 1.6f : Vector3.zero;
                path.Add(StoryWalker.Ground(pts[i] + off));
            }
            walker.path = path;
            Vector3 dir = path[1] - start; dir.y = 0f;
            go.transform.SetPositionAndRotation(start, Quaternion.LookRotation(dir.sqrMagnitude > 1e-4f ? dir : Vector3.forward));
            float len = 0f; for (int i = 1; i < path.Count; i++) len += Flat(path[i] - path[i - 1]);
            Debug.Log($"[Nainital] chapter 0: Uncle walks {path.Count} points, {len:F0} m towards the Zoo Road");
            yield break;
        }

        static void StopWalk()
        {
            if (walker) Object.Destroy(walker.gameObject);
            walker = null;
        }
    }
}
