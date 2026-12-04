using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Chapter 9 - Curiosity (the bible's section B).
    ///   9.1 Second Glimpse - Jassi waits at Pahadi Rasoi, a roadside kitchen opposite the Woodland falls (PahadiRasoi, made
    ///       at run time). They eat; he finds the girl up by the falls with his own eyes, no binoculars; the phone in his
    ///       hand: a photo of someone without asking is not taken, whichever way he chooses.
    ///   9.2 Shadowing - once, from a distance, to know she is real: down the falls' stairs behind her and a boy (Shadowing,
    ///       the meter), then her scooty for a kilometre; at Tallital the boy turns out to be a friend with a girl of his
    ///       own. Jassi calls the following wrong, he promises never again - and one shot shows she has noticed.
    /// Lines: Tools/story/scenes/c9.json.
    /// </summary>
    public static class Chapter9
    {
        const string File = "c9";
        static PlayerController P => StoryKit.P;
        static readonly Vector3 Tallital = new Vector3(829f, 747f, -1104f);

        public static void Build(List<Mission> list)
        {
            StoryKit.Call("s8_2", File, new[] { "call9_a", "call9_b" }, "Agla: Pahadi Rasoi - Woodland jharne ke saamne", "Next: Pahadi Rasoi - opposite the Woodland falls");
            StoryKit.Hours("s9_1", 10f, 17f, "Pahadi Rasoi");
            list.Add(Glimpse());
            list.Add(Follow());
        }

        // ------------------------------------------------------------------ the place (world.json, LandmarkBuilder.Sariyatal)
        static readonly Vector2[] Bypass =
        {
            new Vector2(-2307.8f, -1384.6f), new Vector2(-2314.2f, -1382.9f), new Vector2(-2319.5f, -1383.1f), new Vector2(-2326.6f, -1385.4f),
            new Vector2(-2354.0f, -1399.8f), new Vector2(-2360.3f, -1408.4f), new Vector2(-2364.6f, -1418.6f), new Vector2(-2367.1f, -1436.8f),
        };
        static readonly Vector2[] Highway =
        {
            new Vector2(-2276.4f, -1434.3f), new Vector2(-2314.7f, -1405.3f), new Vector2(-2323.4f, -1404.2f),
            new Vector2(-2332.2f, -1406.1f), new Vector2(-2359.6f, -1421.9f), new Vector2(-2367.1f, -1436.8f),
        };
        /// <summary>The stone stairs from the falls' lower pool down to the gate on the road.</summary>
        static readonly Vector2[] Stairs =
        {
            new Vector2(-2346.4f, -1358.5f), new Vector2(-2346.2f, -1366f), new Vector2(-2348.8f, -1373.5f), new Vector2(-2352.5f, -1380.5f),
            new Vector2(-2355.5f, -1388f), new Vector2(-2357.3f, -1393.5f), new Vector2(-2355.9f, -1396.2f),
        };
        /// <summary>On the stairs between the two pools, above her; and the lower fall.</summary>
        static readonly Vector2 Above = new Vector2(-2356.3f, -1344.1f), Fall = new Vector2(-2349f, -1346.5f);

        /// <summary>The surface at a place of the ravine: the stairs on the ground, never an arch or a roof above them.</summary>
        static Vector3 Ground(Vector2 p)
        {
            var t = Terrain.activeTerrain;
            float y = t ? t.SampleHeight(new Vector3(p.x, 0f, p.y)) + t.transform.position.y : 551f;
            return StoryKit.Floor(new Vector3(p.x, y + 0.6f, p.y));
        }

        static Vector2 XZ(Vector3 p) => new Vector2(p.x, p.z);
        static Vector3 FlatDir(Vector3 d) { d.y = 0f; return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward; }
        static float OffRoad(Vector2 p) => Mathf.Min(Geo.DistanceToPolyline(Bypass, p, false) - 3.5f, Geo.DistanceToPolyline(Highway, p, false) - 3.75f);

        static bool found;
        static Vector3 table, view, herSpot, herUp;

        /// <summary>Where the kitchen's table stands and which way its guest looks: level ground between the two roads from
        /// where she can be seen (a clear line from his seat, the fewest trees in it).</summary>
        public static void Kitchen(out Vector3 at, out Vector3 look) { Site(); at = table; look = view; }
        static Vector3 SeatMine { get { Site(); return table - view * 0.9f; } }
        static Vector3 SeatHis { get { Site(); return table + view * 0.9f; } }

        static void Site()
        {
            if (found) return;
            herSpot = Ground(Stairs[2]);
            herUp = Ground(Stairs[1]);
            table = Ground(new Vector2(-2345f, -1404f));
            view = FlatDir(herSpot - table);
            if (!Terrain.activeTerrain) return;   // the world is not there yet: asked again later
            found = true;
            var trees = TreesHere();
            float best = float.MinValue;
            Vector3 bestAt = table, bestHer = herSpot;
            int stair = 2;
            for (float u = 0f; u <= 1.001f; u += 0.1f)
                for (float v = -0.8f; v <= 0.81f; v += 0.8f)
                {
                    Vector3 at = Ground(Vector2.Lerp(new Vector2(-2349.5f, -1406.5f), new Vector2(-2326f, -1394f), u) + new Vector2(0.465f, -0.885f) * v);
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 her = Ground(Stairs[i]);
                        float k = Rate(at, her, trees);
                        if (k > best) { best = k; bestAt = at; bestHer = her; stair = i; }
                    }
                }
            table = bestAt; herSpot = bestHer;
            herUp = stair > 0 ? Ground(Stairs[stair - 1]) : Ground(Above);
            view = FlatDir(herSpot - table);
            if (best < 0f)
            {
                // the stairs are hidden from everywhere: wherever up that side she can be seen, the furthest; else the road's far edge
                Vector3 eye = table + Vector3.up * 1.2f;
                float far = 0f;
                for (float a = -70f; a <= 70f; a += 10f)
                    for (float r = 14f; r <= 44f; r += 5f)
                    {
                        Vector3 q = table + Quaternion.AngleAxis(a, Vector3.up) * view * r;
                        if (OffRoad(XZ(q)) < 1f) continue;
                        Vector3 g = Ground(XZ(q));
                        if (r <= far || !Shadowing.Sees(eye, g + Vector3.up * 1.5f) || !Shadowing.Sees(eye, g + Vector3.up)) continue;
                        far = r; herSpot = g; herUp = g + FlatDir(g - table) * 1.4f;
                    }
                if (far <= 0f) { herSpot = Ground(new Vector2(-2341f, -1389.6f)); herUp = Ground(new Vector2(-2339.8f, -1389f)); }
                view = FlatDir(herSpot - table);
            }
            Debug.Log($"[Nainital] chapter 9: Pahadi Rasoi at {table:F1}, she at {herSpot:F1} ({StoryKit.Flat(herSpot - table):F0} m, score {best:F0})");
        }

        static float Rate(Vector3 at, Vector3 her, List<Vector4> trees)
        {
            Vector3 f = FlatDir(her - at), r = new Vector3(f.z, 0f, -f.x);
            float lo = at.y, hi = at.y;
            foreach (float x in new[] { -3.5f, 1.7f })
                foreach (float z in new[] { -1.6f, 1.6f })
                {
                    Vector3 q = at + r * x + f * z;
                    if (OffRoad(XZ(q)) < 0.3f) return float.MinValue;
                    float y = Ground(XZ(q)).y;
                    lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
                }
            if (hi - lo > 1.1f) return float.MinValue;
            int solid = ~((1 << 2) | (1 << 4) | (1 << 8) | (1 << 9) | (1 << VehicleFactory.VehicleLayer));
            if (Physics.CheckBox(at - r * 0.9f + Vector3.up * 1.4f, new Vector3(2.6f, 0.7f, 1.5f), Quaternion.LookRotation(f), solid, QueryTriggerInteraction.Ignore)) return float.MinValue;
            Vector3 eye = at - f * 0.9f + Vector3.up * 1.2f;
            if (!Shadowing.Sees(eye, her + Vector3.up * 1.5f)) return -500f - (hi - lo) * 100f;
            float d = StoryKit.Flat(her - at), k = 100f - (hi - lo) * 25f + Mathf.Min(d, 50f) * 0.4f;
            if (Shadowing.Sees(eye, her + Vector3.up)) k += 20f;
            foreach (var t in trees)   // a crown across the line
            {
                Vector3 to = her + Vector3.up * 1.3f - eye, tp = new Vector3(t.x, eye.y, t.z);
                float u = Vector3.Dot(Vector3.ProjectOnPlane(tp - eye, Vector3.up), Vector3.ProjectOnPlane(to, Vector3.up)) / Mathf.Max(1f, Vector3.ProjectOnPlane(to, Vector3.up).sqrMagnitude);
                if (u < 0.06f || u > 0.96f) continue;
                Vector3 c = eye + to * u;
                if (StoryKit.Flat(c - tp) < 1.1f * t.w && c.y > t.y + 1.2f && c.y < t.y + 9f * t.w) k -= 12f;
            }
            return k;
        }

        /// <summary>The trees of the ravine: x, ground, z, scale.</summary>
        static List<Vector4> TreesHere()
        {
            var list = new List<Vector4>();
            var tr = UnityEngine.Object.FindAnyObjectByType<TreeRenderer>();
            var f = tr ? tr.field : null;
            if (!f || f.data == null) return list;
            for (int i = 0; i + 5 < f.data.Length; i += 6)
                if (f.data[i] > -2400f && f.data[i] < -2300f && f.data[i + 2] > -1425f && f.data[i + 2] < -1330f)
                    list.Add(new Vector4(f.data[i], f.data[i + 1], f.data[i + 2], f.data[i + 4]));
            return list;
        }

        // ------------------------------------------------------------------ 9.1 Second Glimpse
        static bool help;

        static Mission Glimpse()
        {
            Site();
            Vector3 side = new Vector3(view.z, 0f, -view.x);
            var m = StoryKit.New("s9_1", "Second Glimpse", StoryKit.Spot(table + side * 3.4f), "Jassi ke saath Pahadi Rasoi pe khaana", "Chhalaava nahi thi wo");
            m.steps.Add(StoryKit.Card("Chapter Nine: Curiosity", "Chapter Nine: Curiosity", File, "n9"));
            m.steps.Add(StoryKit.Do("Jassi ke saamne baitho", Eat, () => SeatMine).Check());
            m.steps.Add(StoryKit.Do("Jharne ki taraf dekho", Look, () => help ? herSpot : (Vector3?)null));
            return m;
        }

        /// <summary>Jassi on his bench, the cook, and - far up by the falls - she with the boy.</summary>
        static StoryNpc Guests(out StoryNpc her)
        {
            PahadiRasoi.Ensure();
            var jassi = StoryKit.Person(File, "jassi", SeatHis, SeatMine);
            StoryKit.Seat(jassi, SeatHis, SeatMine);
            Vector3 side = new Vector3(view.z, 0f, -view.x);
            StoryKit.Person(File, "rasoiya", StoryKit.Floor(table - side * 3.15f + Vector3.up), table);
            her = StoryKit.Person(File, "shreya", herSpot, Ground(Fall));
            StoryKit.Person(File, "ladka", StoryKit.Floor(herSpot + FlatDir(herUp - herSpot) * 1.3f + Vector3.up * 0.8f), herSpot);
            return jassi;
        }

        static IEnumerator Eat(CoStep st)
        {
            help = false;
            Guests(out _);
            yield return StoryKit.Press(SeatMine + Vector3.up * 0.2f, "Baitho", 2.6f);
            StoryKit.SeatPlayer(SeatMine, SeatHis);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) yield return null;
            yield return StoryKit.TalkNow(File, "Pahadi Rasoi, Kaladhungi Road", null, "p1", "p2", "p3",
                "?order", ":dal", "o_dal", ">eaten", ":aloo", "o_aloo", ">eaten", ":raita", "o_raita", ":eaten");
            PlayerStats.Eat(0.5f, 10f);
        }

        /// <summary>He looks up to the falls himself (the camera on her for a moment; after a while a marker helps); then the
        /// shot through his eyes, the talk, the phone.</summary>
        static IEnumerator Look(CoStep st)
        {
            var jassi = Guests(out var her);
            if (P && P.CurrentMode == PlayerController.Mode.Normal && StoryKit.Flat(P.transform.position - SeatMine) < 4f) StoryKit.SeatPlayer(SeatMine, SeatHis);
            float held = 0f;
            bool said = false;
            for (float t = 0f; held < 0.6f && t < 30f; t += Time.deltaTime)
            {
                var cam = Camera.main;
                if (cam && her) held = Vector3.Angle(cam.transform.forward, her.transform.position + Vector3.up * 1.3f - cam.transform.position) < 9f ? held + Time.deltaTime : 0f;
                if (!said && t > 8f) { said = true; if (jassi && !StoryVoice.Speaking) jassi.Bark(File, "look"); }
                help = t > 14f;
                yield return null;
            }
            help = false;
            if (her && P)
            {
                var head = P.Rig ? P.Rig.Head : null;
                Vector3 face = her.transform.position + Vector3.up * 1.25f, eye = head ? head.position : P.transform.position + Vector3.up * 1.2f;
                eye += (face - eye).normalized * 0.4f;
                float near = Mathf.Clamp(Mathf.Atan(3.7f / Mathf.Max(6f, (face - eye).magnitude)) * Mathf.Rad2Deg, 4.5f, 24f);
                yield return new Shots(File, "c9_1_glimpse").Bars(true).Cam(eye, face, 40f).Cam(eye, face, near, 2.2f).Wait(1.5f).Play();
            }
            yield return StoryKit.TalkNow(File, null, null, "g0", "g1", "g2", "g3",
                "?photo", ":take", "ph_take", "ph_sorry", ">up", ":keep", "ph_keep", ":up", "g4", "g5");
        }

        // ------------------------------------------------------------------ 9.2 Shadowing
        static BikeRide hers;
        static StoryRide tailRide;   // Jassi's scooty in 9.2
        static List<Vector3> route;
        static Coroutine chat;

        static Mission Follow()
        {
            var m = StoryKit.New("s9_2", "Shadowing", Vector3.zero, "Bas ek baar, aur door se", "Wo sach mein hai. Ab koi peecha nahi.");
            m.onEnd += ok => { Hush(); Traffic(true); };
            m.steps.Add(StoryKit.Do("Unse door rehkar neeche chalo", OnFoot).Check());
            m.steps.Add(StoryKit.Do("Scooty ke peeche chalo, door se", Tail, () => tailRide != null && tailRide.Alive && !tailRide.Driven ? tailRide.Pos : (Vector3?)null).Check());
            m.steps.Add(StoryKit.Do("", AtTallital).Check());
            return m;
        }

        static void Say(params string[] lines) { Hush(); chat = StoryMissions.Run(StoryKit.Chat(File, lines)); }
        /// <summary>The talk cut off now (a line stopped half way would hold back every later one: StoryVoice.Speaking).</summary>
        static void Hush()
        {
            if (chat == null) return;
            StoryMissions.Stop(chat);
            chat = null;
            StoryVoice.Stop();
        }

        /// <summary>Jassi's whispered warnings (not over a line being spoken).</summary>
        static void Warn(string line)
        {
            var j = StoryNpc.Get("jassi");
            if (j && !StoryVoice.Speaking && !j.Barking) j.Bark(File, line);
        }

        // the hill road without cars while they ride it: her scooty keeps its way and nobody runs into anyone
        static readonly List<GameObject> off = new List<GameObject>();
        static void Traffic(bool on)
        {
            if (on) { foreach (var g in off) if (g) g.SetActive(true); off.Clear(); return; }
            foreach (var t in UnityEngine.Object.FindObjectsByType<TrafficManager>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (t.gameObject.activeSelf) { t.gameObject.SetActive(false); off.Add(t.gameObject); }
        }

        /// <summary>Her scooty at the road by the gate, on the roads' way to Tallital (none: that part is left out).</summary>
        static void HerScooty()
        {
            if (hers) return;
            route = new List<Vector3>();
            if (!RoadRoute.ReadyAny() || !RoadRoute.Find(Ground(new Vector2(-2341f, -1391f)), Tallital, route, 80000) || route.Count < 6)
            {
                Debug.LogWarning($"[Nainital] chapter 9: no way on the roads from Woodland to Tallital ({route.Count} points)");
                return;
            }
            var lib = VehicleLibrary.Instance;
            var e = lib ? (lib.Bike("scooty_family") ?? lib.PickBike(0.4f)) : null;
            if (e == null) return;
            Vector3 d = FlatDir(route[2] - route[0]);
            hers = StoryKit.Keep(BikeRide.Create(e, "Story: her scooty")).GetComponent<BikeRide>();
            hers.Place(StoryWalker.Ground(route[0] + new Vector3(-d.z, 0f, d.x) * 1.6f + Vector3.up * 1.5f), d);
            hers.Park();
        }

        static void PutHim(Vector3 at, Vector3 lookAt)
        {
            Vector3 f = FlatDir(lookAt - at);
            SaveGame.Place(P, at + Vector3.up * 0.1f, Quaternion.LookRotation(f).eulerAngles.y);
            if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SnapBehind();
        }

        /// <summary>From the stairs above, behind them: down to the gate and to her scooty.</summary>
        static IEnumerator OnFoot(CoStep st)
        {
            yield return StoryKit.GetOff();
            StoryNpc her = null, boy = null;
            yield return StoryKit.Black(() =>
            {
                Traffic(false);
                HerScooty();
                Vector3 a = Ground(Stairs[0]), up = Ground(Above);
                her = StoryKit.Person(File, "shreya", a, Ground(Fall));
                boy = StoryKit.Person(File, "ladka", StoryKit.Floor(a + FlatDir(a - Ground(Stairs[1])) * 1.1f + Vector3.up * 0.8f), Ground(Fall));
                PutHim(up, a);
                var jassi = StoryKit.Person(File, "jassi", StoryKit.Floor(up + FlatDir(up - a) * 1.4f + Vector3.up * 0.8f), a);
                if (jassi && P) jassi.Follow(P.transform);
            });
            var way = new List<Vector3>();
            foreach (var q in Stairs) way.Add(Ground(q));
            way.Add(Ground(new Vector2(-2353.3f, -1397.2f)));
            if (hers) way.Add(StoryKit.Floor(hers.transform.position - hers.transform.right * 1.1f + Vector3.up * 0.6f));
            else way.Add(Ground(new Vector2(-2341f, -1391.3f)));
            Say("s1", "s2", "s3", "f1", "f2", "f3");
            StoryKit.OnFoot();   // a follow on foot down the steps: no vehicle
            yield return Shadowing.OnFoot(st, her, boy, way, 9f, Warn);
        }

        /// <summary>The two on her scooty, Jassi's a little behind: a kilometre of the hill road.</summary>
        static IEnumerator Tail(CoStep st)
        {
            HerScooty();
            if (!hers) yield break;
            Traffic(false);
            StoryRide mine = null;
            StoryNpc jassi = null;
            Vector3 back = hers.transform.position - hers.Forward * 17f;
            void Ready()
            {
                var her = StoryKit.Person(File, "shreya", hers.transform.position - hers.transform.right, hers.transform.position);
                var boy = StoryKit.Person(File, "ladka", hers.transform.position - hers.transform.right * 1.4f, hers.transform.position);
                foreach (var (n, seat) in new[] { (her, 0), (boy, 1) })
                    if (n && hers.Parts) { n.enabled = false; hers.Parts.Sit(n.transform, n.rig, seat); }
                tailRide = mine = StoryRide.Scooty("jassi_scooty", back);
                StoryKit.OnlyThis(mine);
            }
            var she = StoryNpc.Get("shreya");
            if (she && P && StoryKit.Flat(she.transform.position - hers.transform.position) < 9f && StoryKit.Flat(P.transform.position - hers.transform.position) < 60f)
            {
                Ready();
                jassi = StoryNpc.Get("jassi");
            }
            else
                yield return StoryKit.Black(() =>
                {
                    Ready();
                    Vector3 at = StoryKit.Spot(mine != null ? mine.Pos : back, 1.6f);
                    PutHim(at, hers.transform.position);
                    jassi = StoryKit.Person(File, "jassi", StoryKit.Spot(at, 1.3f), at);
                });
            if (mine == null) yield break;
            if (jassi && P) jassi.Follow(P.transform);
            Warn("t0");
            var run = hers.GetComponent<RoadRun>();
            if (!run) run = RoadRun.On(hers, route);
            st.progress = null;
            yield return Shadowing.ByScooty(st, run, mine, jassi, 550f, Warn, () => Say("t1", "t2", "t3", "t4", "t5"));
        }

        /// <summary>Tallital: the boy has come to meet another girl. The last shot is hers: she has noticed.</summary>
        static IEnumerator AtTallital(CoStep st)
        {
            Hush();
            StoryVoice.Stop();
            Vector3 there = Vector3.zero, mine = Vector3.zero;
            yield return StoryKit.Later("Thodi der baad, Tallital", "A little later, Tallital", () =>
            {
                if (PlayerBike.Riding) PlayerBike.Riding.ForceExit();
                else if (P && P.Car) P.Car.ForceExit();
                Traffic(true);
                if (hers) UnityEngine.Object.Destroy(hers.gameObject, 0.5f);
                there = StoryKit.Spot(Tallital);
                // a little way off with a clear view of them
                mine = StoryKit.Spot(there, 10f);
                for (float r = 10f; r <= 19f; r += 1.5f)
                {
                    Vector3 q = StoryKit.Spot(there, r);
                    if (!Shadowing.Sees(q + Vector3.up * 1.5f, there + Vector3.up * 1.2f)) continue;
                    mine = q;
                    break;
                }
                Vector3 to = FlatDir(there - mine), right = new Vector3(to.z, 0f, -to.x);
                var her = StoryKit.Person(File, "shreya", there - right * 0.7f, there + to);
                var boy = StoryKit.Person(File, "ladka", there + right * 0.5f, there + right * 1.6f);
                StoryKit.Person(File, "saheli", there + right * 1.7f + to * 0.2f, boy ? boy.transform.position : there);
                PutHim(mine, there);
                StoryKit.Person(File, "jassi", mine + right * 1.0f, mine - right);
                if (her) her.lookRadius = 0f;
            });
            Vector3 dir = FlatDir(there - mine), side = new Vector3(dir.z, 0f, -dir.x);
            Vector3 cam = mine - dir * 1.1f - side * 0.7f + Vector3.up * 1.75f, look = there + Vector3.up * 1.15f;
            float fov = Mathf.Clamp(Mathf.Atan(4.6f / Mathf.Max(6f, StoryKit.Flat(there - cam))) * Mathf.Rad2Deg, 14f, 34f);
            yield return new Shots(File, "c9_2_tallital").Bars(true)
                .Cam(cam, look, fov).Act("ladka", "Wave").Wait(1.0f).Say("e1")
                .On("player", 0.35f, 1.6f, 1.2f, 32f).Say("e2")
                .On("jassi", -0.4f, 1.62f, 1.3f, 34f).Say("e3")
                .On("player", 0.35f, 1.6f, 1.2f, 30f).Say("e4")
                .On("jassi", -0.4f, 1.62f, 1.3f, 32f).Say("e5")
                .Face("shreya", "player").On("shreya", 0.4f, 1.55f, 1.5f, 30f).Wait(0.9f).Act("shreya", "Nod").Wait(1.8f)
                .Play();
        }
    }

    /// <summary>A scene of free shots (chapters 9 and 10): the camera where the code puts it, lines of a scene file spoken over
    /// them, the people as they stand in the world.</summary>
    public class Shots
    {
        readonly string file;
        readonly Cutscene.StoryScript s;

        public Shots(string file, string id)
        {
            this.file = file;
            s = new Cutscene.StoryScript { id = id, playerKey = "Nikhil", playerEn = "Nikhil", skippable = true };
            var src = Cutscene.Load(file);
            if (src != null) s.actors.AddRange(src.actors);   // all of them people of the world (prop): names and colours
        }

        static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
        Shots Add(Cutscene.Step st) { s.steps.Add(st); return this; }

        public Shots Bars(bool on) => Add(new Cutscene.Step { op = "bars", v = on ? "1" : "0" });
        public Shots Wait(float t) => Add(new Cutscene.Step { op = "wait", t = t });
        /// <summary>From `pos` to `look`; t > 0 glides there from the shot before.</summary>
        public Shots Cam(Vector3 pos, Vector3 look, float fov, float t = 0f) => Add(new Cutscene.Step { op = "cam", pos = V(pos), look = V(look), fov = fov, t = t });
        /// <summary>On a person's face, from x to their right, y up, z in front.</summary>
        public Shots On(string who, float x, float y, float z, float fov) => Add(new Cutscene.Step { op = "cam", of = who, pos = new[] { x, y, z }, fov = fov });
        public Shots Act(string who, string gesture) => Add(new Cutscene.Step { op = "anim", who = who, anim = gesture });
        public Shots Face(string who, string at) => Add(new Cutscene.Step { op = "face", who = who, at = at });
        public Shots Hide(string who) => Add(new Cutscene.Step { op = "hide", who = who });
        public Shots Say(string line) { var l = StoryTalk.Line(file, line); return l != null ? Add(l) : this; }

        public IEnumerator Play()
        {
            Add(new Cutscene.Step { op = "bars", v = "0" });
            Add(new Cutscene.Step { op = "end" });
            while (Cutscene.Playing || StoryDirector.Current) yield return null;
            bool done = false;
            if (!Cutscene.Play(s, () => done = true)) yield break;
            while (!done) yield return null;
        }
    }

    /// <summary>
    /// Pahadi Rasoi, the roadside kitchen opposite the Woodland falls: a striped canopy, the counter with its pots and plates,
    /// a table with two benches. It stands there from chapter 9 on while the player is about; before 9.1 Jassi sits at the
    /// table with a "!" over his head.
    /// </summary>
    public class PahadiRasoi : MonoBehaviour
    {
        static PahadiRasoi inst;
        static GameObject built;
        float next;
        bool seated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (inst) return;
            var go = new GameObject("Pahadi Rasoi (story)");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<PahadiRasoi>();
        }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 1f;
            var p = PlayerController.Instance;
            var mm = MissionManager.Instance;
            bool playing = !FrontEnd.Instance || FrontEnd.Instance.Current == FrontEnd.State.Playing;
            if (!p || !mm || !playing || !GameAssets.AtlasMaterial) return;
            if (StoryKit.Flat(p.transform.position - new Vector3(-2345f, 0f, -1404f)) > 400f || !GameState.IsDone("s8_2"))
            {
                if (built && mm.Active == null) { Destroy(built); built = null; }
                Empty();
                return;
            }
            Ensure();
            var m = StoryMissions.Next;
            if (mm.Active != null) { seated = false; return; }   // the mission has him now
            if (m == null || m.id != "s9_1" || !MissionHours.IsOpen(m)) { Empty(); return; }
            if (seated && StoryNpc.Get("jassi")) return;
            Chapter9.Kitchen(out var at, out var view);
            var j = StoryKit.Person("c9", "jassi", at + view * 0.9f, at);
            StoryKit.Seat(j, at + view * 0.9f, at);
            if (j) j.Mark("!");
            seated = true;
        }

        void Empty() { if (seated) { seated = false; StoryNpc.Remove("jassi"); } }

        public static void Ensure()
        {
            if (built || !GameAssets.AtlasMaterial) return;
            Chapter9.Kitchen(out var at, out var view);
            var mb = new MeshBuilder();
            // x to the guest's right, z the way he looks; y from the table's ground
            void B(float x, float y, float z, float w, float h, float d, int pal) => mb.Box(new Vector3(x, y + h * 0.5f, z), new Vector3(w, h, d), Atlas.SolidUV(pal));
            void C(float x, float y, float z, float r0, float r1, float h, int pal) => mb.Cylinder(new Vector3(x, y, z), r0, r1, h, 14, Atlas.SolidUV(pal));
            // the table and its benches
            B(0f, 0.70f, 0f, 1.35f, 0.05f, 0.74f, Pal.WoodLight);
            foreach (float s in new[] { -1f, 1f })
            {
                B(0.55f * s, -0.3f, 0f, 0.08f, 1.0f, 0.5f, Pal.WoodDark);
                B(0f, 0.40f, 0.9f * s, 1.3f, 0.05f, 0.34f, Pal.WoodDark);
                foreach (float x in new[] { -0.5f, 0.5f }) B(x, -0.3f, 0.9f * s, 0.07f, 0.7f, 0.3f, Pal.WoodDark);
                // a thali and a glass before each guest
                C(0.05f * s, 0.75f, 0.2f * s, 0.15f, 0.16f, 0.02f, Pal.StoneGrey);
                C(0.05f * s + 0.05f, 0.77f, 0.2f * s, 0.045f, 0.05f, 0.04f, Pal.Saffron);
                C(0.05f * s - 0.06f, 0.77f, 0.2f * s + 0.03f, 0.045f, 0.05f, 0.04f, Pal.WoodDark);
                C(0.3f, 0.75f, 0.2f * s, 0.035f, 0.04f, 0.11f, Pal.ShirtWhite);
            }
            // the counter on the left: the clay stove, two black pots, a stack of plates, a basket of greens
            B(-2.45f, -0.5f, 0f, 0.6f, 1.4f, 2.7f, Pal.WoodDark);
            B(-2.45f, 0.9f, 0f, 0.72f, 0.05f, 2.85f, Pal.WoodLight);
            C(-2.5f, 0.95f, -0.85f, 0.27f, 0.24f, 0.2f, Pal.Trunk);
            C(-2.5f, 1.15f, -0.85f, 0.19f, 0.24f, 0.22f, Pal.IronBlack);
            C(-2.5f, 0.95f, -0.2f, 0.17f, 0.22f, 0.24f, Pal.IronBlack);
            for (int i = 0; i < 7; i++) C(-2.4f, 0.95f + i * 0.016f, 0.4f, 0.13f, 0.14f, 0.014f, Pal.ShirtWhite);
            C(-2.45f, 0.95f, 0.95f, 0.16f, 0.21f, 0.14f, Pal.WoodLight);
            C(-2.45f, 1.06f, 0.95f, 0.18f, 0.10f, 0.08f, Pal.Grass);
            // the canopy: striped cloth on four poles, boards on both long sides
            for (int i = 0; i < 8; i++) B(-2.68f + i * 0.56f, 2.52f, 0f, 0.56f, 0.04f, 3.3f, i % 2 == 0 ? Pal.Awning : Pal.ShirtWhite);
            foreach (float x in new[] { -2.9f, 1.45f })
                foreach (float z in new[] { -1.55f, 1.55f }) B(x, -0.8f, z, 0.08f, 3.32f, 0.08f, Pal.WoodDark);
            foreach (float s in new[] { -1f, 1f }) B(-0.7f, 2.56f, 1.66f * s, 2.9f, 0.5f, 0.06f, Pal.WoodDark);
            TreeRenderer.ClearBushes(at, 6.5f);
            for (float d = 6f; d < 16f; d += 3f) TreeRenderer.ClearBushes(at + view * d, 3f);   // and the view up to the falls
            built = new GameObject("Pahadi Rasoi");
            built.transform.SetPositionAndRotation(at, Quaternion.LookRotation(view));
            built.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("pahadi rasoi");
            built.AddComponent<MeshRenderer>().sharedMaterial = GameAssets.AtlasMaterial;
            foreach (var (c, size) in new[] { (new Vector3(0f, 0.36f, 0f), new Vector3(1.35f, 0.75f, 0.74f)), (new Vector3(-2.45f, 0.45f, 0f), new Vector3(0.72f, 1.0f, 2.85f)) })
            {
                var bc = built.AddComponent<BoxCollider>();
                bc.center = c; bc.size = size;
            }
            foreach (float s in new[] { -1f, 1f })
            {
                var g = new GameObject("Board");
                g.transform.SetParent(built.transform, false);
                g.transform.localPosition = new Vector3(-0.7f, 2.56f, (1.66f + 0.07f) * s);
                g.transform.localRotation = Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f);
                g.AddComponent<MeshFilter>().sharedMesh = Resources.Load<Mesh>("StoryMeshes/c1_sign_rasoi");
                g.AddComponent<MeshRenderer>().sharedMaterial = GameAssets.AtlasMaterial;
            }
        }
    }
}
