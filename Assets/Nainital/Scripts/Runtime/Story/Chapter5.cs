using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Chapter 5 - The Khurpatal Trip (the bible's section B; 4 Dec 2026).
    ///   5.1 Khurpatal Getaway - Jassi, his Himanshi and Nikhil by bus to Khurpatal: where he sits, skipping stones, tea by the
    ///       water; Himanshi is too friendly, twice by message. His answers (flags c5_seat, c5_msg1, c5_tea, c5_msg2) change
    ///       nothing in the story, only who he is.
    ///   5.2 Caught - the evening before, Nikhil not there: Jassi reads her messages at the ghat. In the morning Nikhil comes to
    ///       help, carries three life jackets and gets cold answers.
    /// Lines: Tools/story/scenes/c5.json.
    /// </summary>
    public static class Chapter5
    {
        const string File = "c5";
        static PlayerController P => StoryKit.P;

        static readonly Vector3 BusStop = new Vector3(15f, 750f, 138f);   // DSA / Naina Devi gate, on the Mall Road
        static Vector3 StopAt => StoryKit.Spot(new Vector3(17f, 750f, 128f));
        static Vector3 GhatAt => StoryKit.Spot(new Vector3(86.5f, 748.4f, 57.5f));
        static Vector3 JassiAt => StoryKit.Spot(new Vector3(90f, 748.4f, 58.5f));

        // Khurpatal's lake (world.json "Kurpa Tal"): points just out of the water on its south shore, the way up from it
        const float LakeY = 396.2f;
        static readonly Vector3 LakeMiddle = new Vector3(-2591f, LakeY, -1985f), Up = new Vector3(0.4f, 0f, -0.92f);
        static Vector3 ShoreA => Dry(new Vector3(-2581f, LakeY, -2103f));
        static Vector3 ShoreB => Dry(new Vector3(-2544f, LakeY, -2080f));
        static Vector3 ShoreC => Dry(new Vector3(-2519f, LakeY, -2072f));

        /// <summary>Open ground there, above the water (StoryKit.Spot knows only the big lake).</summary>
        static Vector3 Dry(Vector3 p)
        {
            Vector3 at = p;
            for (int i = 0; i < 8; i++)
            {
                at = StoryKit.Spot(p + Up * (i * 3f));
                if (at.y > LakeY + 0.25f) break;
            }
            return at;
        }

        public static void Build(List<Mission> list)
        {
            list.Add(Getaway());
            list.Add(Caught());
            StoryKit.Hours("s5_1", 7f, 15f, "Khurpatal ki bus");
            StoryKit.Hours("s5_2", 7f, 16f, "Mallital ghat");
            StoryKit.Host("s5_1", File, "jassi");
            StoryKit.Host("s5_2", File, "jassi");
            StoryKit.Call("s4_6", File, new[] { "call1" }, "Agla: bus stop, DSA ground, Mallital", "Next: the bus stop, DSA ground, Mallital");
            StoryKit.Call("s5_1", File, new[] { "call2" }, "Agla: Jassi - Mallital ghat", "Next: Jassi - the Mallital ghat");
            Cutscene.Hooks["c5.away"] = (c, s) => Walks(false);
            Cutscene.Hooks["c5.back"] = (c, s) => Walks(true);
        }

        static StoryNpc Jassi(Vector3 at, Vector3 look) => StoryKit.Person(File, "jassi", at, look);
        static StoryNpc Himanshi(Vector3 at, Vector3 look) => StoryKit.Person(File, "himanshi", at, look);

        /// <summary>The two where they are now; after a fail, anew beside him.</summary>
        static StoryNpc[] Both()
        {
            Vector3 me = P ? P.transform.position : StopAt;
            var j = StoryNpc.Get("jassi");
            var h = StoryNpc.Get("himanshi");
            return new[] { Jassi(j ? j.transform.position : StoryKit.Spot(me, 1.6f), me), Himanshi(h ? h.transform.position : StoryKit.Spot(me, 3f), me) };
        }

        static float YawTo(Vector3 from, Vector3 to)
        {
            Vector3 d = Vector3.ProjectOnPlane(to - from, Vector3.up);
            return d.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(d).eulerAngles.y : 0f;
        }

        // ================================================================== 5.1 Khurpatal Getaway
        static Mission Getaway()
        {
            var m = StoryKit.New("s5_1", "Khurpatal Getaway", StopAt, "Jassi, Himanshi aur Khurpatal", "Jassi khush hai. Himanshi ke message... ajeeb hain");
            m.steps.Add(StoryKit.Card("Adhyaay Paanch: Khurpatal", "Chapter Five: The Khurpatal Trip", File, "n5"));
            m.steps.Add(StoryKit.Talk(File, "Bus stop, Mallital", () =>
            {
                var j = Jassi(StoryKit.Spot(StopAt, 1.5f), StopAt);
                StoryKit.Beside(j, Himanshi(j.transform.position, StopAt), 1f);
                return j;
            }, "k1", "k2", "k3", "k4", "?seat", ":him", "ks_him", ">go", ":jas", "ks_jassi", ">go", ":alone", "ks_alone", ":go").Check());
            m.steps.Add(StoryKit.Do("", BusThere).Check());
            m.steps.Add(StoryKit.Walk("Jheel ke kinare chalo", ShoreB, 5f, Both, File, "l1", "l2", "l3").Check());
            m.steps.Add(StoryKit.Do("Nishaan bhar jaaye tab patthar phenko", Stones, () => ShoreB).Check());
            m.steps.Add(StoryKit.Do("", st => Message("Himanshi ka message: tumhari smile bahut cute hai", "Message from Himanshi: you have a really cute smile", "c5_msg1",
                new[] { "", "saaf", "jassi" }, new[] { "r1_no", "r1_clear", "r1_jassi" },
                ("Jawab mat do", "Don't answer"), ("Ye theek nahi hai, Himanshi", "This isn't right, Himanshi"), ("Jassi bahut accha ladka hai", "Jassi is a really good guy"))));
            m.steps.Add(StoryKit.Walk("Chai ke liye baitho", ShoreC, 5f, Both).Check());
            m.steps.Add(StoryKit.Do("", Tea).Check());
            m.steps.Add(StoryKit.Do("", Evening).Check());
            return m;
        }

        static IEnumerator BusThere(CoStep st)
        {
            var two = Both();
            yield return StoryBus.Ride(Chapter2.StopFor(BusStop).road, ShoreA, two, File, "b1", "b2", "b3", "b4", "b5", "b6");
        }

        /// <summary>Skipping stones: the tracker's bar swings, E throws with what it shows; three tries.</summary>
        static IEnumerator Stones(CoStep st)
        {
            Both();
            Vector3 edge = ShoreB;
            float t = 0f;
            int best = 0;
            st.progress01 = () => Mathf.PingPong(t * 0.85f, 1f);
            for (int i = 0; i < 3; i++)
            {
                int left = 3 - i;
                st.progress = () => Loc.F("({0} mauke)", left);
                yield return null;
                while (true)
                {
                    t += Time.deltaTime;
                    if (P && P.CurrentMode == PlayerController.Mode.Normal && StoryKit.Flat(P.transform.position - edge) < 7f)
                    {
                        GameInput.AskUse("Phenko");   // the phone's button
                        if (GameInput.InteractPressed) break;
                    }
                    yield return null;
                }
                int hops = 1 + Mathf.RoundToInt(Mathf.PingPong(t * 0.85f, 1f) * 5f);
                best = Mathf.Max(best, hops);
                yield return Throw(hops);
                GameEvents.ShowToast(Loc.F("{0} tappe!", hops), 1.6f);
            }
            st.progress01 = null;
            st.progress = null;
            yield return StoryKit.Say(File, best >= 4 ? "s_good" : "s_bad");
            if (best >= 4) yield return StoryKit.Say(File, "s_him");
        }

        static IEnumerator Throw(int hops)
        {
            if (!P) yield break;
            Vector3 dir = Vector3.ProjectOnPlane(LakeMiddle - P.transform.position, Vector3.up).normalized;
            SaveGame.Place(P, P.transform.position, Quaternion.LookRotation(dir).eulerAngles.y);
            if (P.Rig) P.Rig.PlayGesture("Cross");
            var stone = StoryKit.Box(P.transform.position + Vector3.up * 1.2f, new Vector3(0.13f, 0.05f, 0.11f), dir, Pal.StoneGrey);
            Vector3 a = stone.transform.position, b = P.transform.position + dir * 11f;
            b.y = LakeY;
            float step = 5f, high = 0.5f;
            for (int i = 0; i <= hops; i++)
            {
                float time = i == 0 ? 0.55f : 0.34f;
                for (float k = 0f; k < 1f; k += Time.deltaTime / time)
                {
                    if (!stone) yield break;
                    stone.transform.position = Vector3.Lerp(a, b, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * (i == 0 ? 0.15f : high));
                    yield return null;
                }
                GameEvents.RaiseSplash(b);
                a = b;
                b = a + dir * step;
                step *= 0.8f; high *= 0.75f;
            }
            if (stone) UnityEngine.Object.Destroy(stone);
        }

        /// <summary>Her message on his phone, his answer, and what she makes of it (she is right there the first time).</summary>
        static IEnumerator Message(string key, string en, string flag, string[] values, string[] lines, params (string key, string en)[] options)
        {
            yield return null;
            Haptics.Selection();
            if (AudioManager.Instance) AudioManager.Instance.Click();
            int got = 0;
            yield return StoryKit.Ask(key, en, i => got = i, options);
            StoryFlags.Set(flag, string.IsNullOrEmpty(values[got]) ? "chup" : values[got]);
            if (lines != null && !string.IsNullOrEmpty(lines[got])) yield return StoryKit.Say(File, lines[got]);
        }

        /// <summary>Jassi goes for tea; she moves closer; a straight answer, a way out, or another subject.</summary>
        static IEnumerator Tea(CoStep st)
        {
            var two = Both();
            var j = two[0];
            var h = two[1];
            Vector3 face = Vector3.ProjectOnPlane(LakeMiddle - ShoreC, Vector3.up).normalized, side = new Vector3(face.z, 0f, -face.x);
            yield return StoryKit.Say(File, "t1");
            Vector3 stall = StoryKit.Spot(ShoreC - face * 11f);
            yield return StoryKit.Black(() =>
            {
                StoryKit.Table(ShoreC, side, out var a, out var b);
                StoryKit.SeatPlayer(a, b);
                StoryKit.Seat(h, b, a);
            });
            if (j) j.WalkTo(stall);
            yield return StoryKit.TalkNow(File, null, h, "t2", "?tea", ":friend", "t_friend", ">end2", ":help", "t_help", ">end2", ":lake", "t_lake", ":end2");
            bool back = false;
            if (j) j.WalkTo(StoryKit.Spot(ShoreC, 1.8f), () => back = true);
            for (float w = 0f; w < 7f && !back; w += Time.deltaTime) yield return null;
            yield return StoryKit.Say(File, "t3");   // (he gets up behind the next card: in front of him is the table)
        }

        static IEnumerator Evening(CoStep st)
        {
            StoryNpc j = null;
            yield return StoryKit.Later("Shaam ko, Mallital", "That evening, Mallital", () =>
            {
                if (P && P.CurrentMode == PlayerController.Mode.Seated) P.StandUp();
                StoryNpc.Remove("himanshi");
                StoryKit.Clock(17.1f);
                j = Jassi(StoryKit.Spot(StopAt, 1.5f), StopAt);
                if (P) SaveGame.Place(P, StopAt + Vector3.up * 0.1f, YawTo(StopAt, j.transform.position));
                if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SnapBehind();
            });
            yield return StoryKit.TalkNow(File, null, j, "z1", "z2");
            if (j) j.WalkTo(StoryKit.Spot(StopAt, 14f));
            for (float w = 0f; w < 2.5f; w += Time.deltaTime) yield return null;
            yield return Message("Himanshi ka message: aaj accha laga, Jassi ko mat batana", "Message from Himanshi: today was nice, don't tell Jassi", "c5_msg2",
                new[] { "saaf", "", "sach" }, null,
                ("Mujhe message mat karo", "Don't message me"), ("Phone jeb mein rakh lo", "Put the phone away"), ("Ye baat tum khud Jassi ko batao", "Tell Jassi this yourself"));
            yield return StoryKit.Say(File, "z3");
        }

        // ================================================================== 5.2 Caught
        static Mission Caught()
        {
            var m = StoryKit.New("s5_2", "Caught", GhatAt, "Jassi ka haath bataao", "Jassi badla-badla sa hai");
            m.onEnd += ok => { if (P && P.Rig) P.Rig.carrying = false; };
            m.steps.Add(StoryKit.Do("", TheMessages));
            m.steps.Add(StoryKit.Talk(File, "Mallital ghat", () => Jassi(JassiAt, GhatAt), "d1", "d2", "d3", "d4").Check());
            m.steps.Add(StoryKit.Do("Life jacket Jassi ke paas pahunchao", Jackets, () => aim).Check());
            m.steps.Add(StoryKit.Talk(File, null, () => Jassi(JassiAt, P ? P.transform.position : GhatAt), "d8", "d9").Check());
            return m;
        }

        static StoryNpc her;
        static Vector3 herAt, herTea;

        /// <summary>The evening before, at the ghat's bench: she leaves him her phone. Nikhil is not there - his body is out of
        /// sight for the scene, and he stands behind her meanwhile so that no head turns to an empty place.</summary>
        static IEnumerator TheMessages(CoStep st)
        {
            float hour = DayNightCycle.Instance ? DayNightCycle.Instance.timeOfDay : 9f;
            Vector3 was = P ? P.transform.position : GhatAt;
            float yaw = P ? P.transform.eulerAngles.y : 0f;
            StoryNpc j = null;
            yield return StoryKit.Later("Kal shaam, isi ghat pe", "Yesterday evening, at this same ghat", () =>
            {
                StoryKit.Clock(17.1f);
                StoryUI.Ensure().FadeNow(1f);   // the scene itself brings the light up
                Vector3 seat, ahead;
                var b = NearBench();
                if (b) { seat = b.seat.position + Vector3.down * 0.05f; ahead = Vector3.ProjectOnPlane(b.seat.forward, Vector3.up).normalized; }
                else
                {
                    ahead = Vector3.back;   // the lake lies south of the ghat
                    StoryKit.Table(JassiAt, new Vector3(1f, 0f, 0f), out seat, out _);
                }
                Vector3 right = new Vector3(ahead.z, 0f, -ahead.x);
                j = Jassi(seat, seat + ahead);
                StoryKit.Seat(j, seat, seat + ahead);
                herAt = seat + right * 1.25f + ahead * 0.35f;
                herTea = StoryKit.Spot(seat - ahead * 9f);
                her = Himanshi(herAt, seat);
                her.transform.position = StoryKit.Floor(herAt + Vector3.up * 0.5f);
                if (P) SaveGame.Place(P, StoryKit.Floor(herAt + right * 0.8f + Vector3.up * 0.5f) + Vector3.up * 0.1f, YawTo(herAt, seat));
            });
            var s = new C35Shots(File, "c5_2_caught").Open().WithoutNikhil();
            s.Of("jassi", new Vector3(-2.1f, 1.45f, 2.7f), 40f, new Vector3(0.55f, 1.0f, 0.1f)).Place("Mallital ghat", "The Mallital ghat").Light().Wait(0.7f);
            s.Say("c1");
            s.Of("himanshi", new Vector3(0.45f, 1.5f, 1.9f), 34f).Say("c2").Call("c5.away", false);
            s.Of("jassi", new Vector3(0.7f, 1.2f, 1.7f), 32f).Wait(1.4f).Say("c3");
            s.Of("jassi", new Vector3(0.35f, 1.25f, 1.05f), 28f, null, 1.2f).Say("c4").Wait(0.9f);
            s.Call("c5.back").Of("himanshi", new Vector3(0.5f, 1.5f, 1.9f), 34f).Say("c5");
            s.Of("jassi", new Vector3(0.7f, 1.2f, 1.7f), 32f).Say("c6").Wait(0.5f).Dark(0.7f);
            yield return s.Play(true);
            yield return StoryKit.Later("Agli subah", "The next morning", () =>
            {
                StoryKit.Clock(hour);
                StoryUI.Ensure().FadeNow(0f);
                StoryNpc.Remove("himanshi");
                her = null;
                Jassi(JassiAt, GhatAt);
                if (P) SaveGame.Place(P, was + Vector3.up * 0.1f, yaw);
                if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SnapBehind();
            });
        }

        /// <summary>She goes for the tea / comes back with it (the scene's calls).</summary>
        static IEnumerator Walks(bool back)
        {
            if (!her) yield break;
            bool there = false;
            her.WalkTo(back ? StoryKit.Floor(herAt + Vector3.up * 0.5f) : herTea, () => there = true);
            for (float w = 0f; w < (back ? 5f : 8f) && !there; w += Time.unscaledDeltaTime)
            {
                if (Cutscene.Current && Cutscene.Current.Skipping) break;
                yield return null;
            }
        }

        static Bench NearBench()
        {
            Bench best = null;
            float bd = 22f;
            foreach (var b in UnityEngine.Object.FindObjectsByType<Bench>(FindObjectsSortMode.None))
            {
                float d = StoryKit.Flat(b.transform.position - new Vector3(89.7f, 0f, 55.5f));
                if (b.seat && d < bd) { bd = d; best = b; }
            }
            return best;
        }

        static Vector3? aim;

        /// <summary>Three life jackets lie about the ghat; one at a time to Jassi, a colder answer each time.</summary>
        static IEnumerator Jackets(CoStep st)
        {
            var j = Jassi(JassiAt, GhatAt);
            Vector3[] at = { StoryKit.Spot(new Vector3(109f, 748.6f, 70f)), StoryKit.Spot(new Vector3(88f, 748.6f, 70f)), StoryKit.Spot(new Vector3(99f, 748.6f, 76f)) };
            string[] cold = { "d5", "d6", "d7" };
            var lying = new GameObject[at.Length];
            for (int i = 0; i < at.Length; i++) lying[i] = StoryKit.Box(at[i], new Vector3(0.44f, 0.16f, 0.52f), Vector3.right, Pal.SareeOrange);
            int done = 0;
            st.progress = () => $"({done}/{at.Length})";
            st.progress01 = () => done / (float)at.Length;
            Vector3 pile = j.transform.position + j.transform.right * 0.9f;
            for (int i = 0; i < at.Length; i++)
            {
                aim = at[i];
                yield return StoryKit.Press(at[i], "Life jacket uthao");
                var box = lying[i];
                if (P && box)
                {
                    box.transform.SetParent(P.transform, false);
                    box.transform.localPosition = new Vector3(0f, 1.0f, 0.42f);
                    box.transform.localRotation = Quaternion.identity;
                    if (P.Rig) P.Rig.carrying = true;
                }
                aim = j ? j.transform.position : JassiAt;
                yield return StoryKit.Press(aim.Value, "Jacket rakho", 2.6f);
                if (box)
                {
                    box.transform.SetParent(null, true);
                    box.transform.SetPositionAndRotation(StoryKit.Floor(pile + Vector3.up * 0.5f) + Vector3.up * (0.17f * i), Quaternion.Euler(0f, 18f * i, 0f));
                }
                if (P && P.Rig) P.Rig.carrying = false;
                done++;
                yield return StoryKit.Say(File, cold[i]);
            }
            aim = null;
        }
    }
}
