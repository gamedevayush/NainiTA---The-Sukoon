using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// A phone call ~10 s after a story mission passes (owner, 29 Nov 2026: "mission complete ke baad 10 second me call
    /// aaygi ... aise hi mission ke baad agle mission ka thoda sa btaaadena ki kahan jaaan hai"): the phone rings, the
    /// call is picked up by itself, the caller's lines play (voice + subtitle, Resources/Story/c1_calls) while he goes on
    /// playing, then the next mission's place shows as the objective. Lines: Tools/story/scenes/c1_calls.json.
    /// </summary>
    public static class StoryCall
    {
        struct Call { public string[] lines; public string nextKey, nextEn, file; }

        /// <summary>A later chapter's call (StoryKit.Call): its lines are in that chapter's own scene file; no lines = only the
        /// next objective shows.</summary>
        public static void Add(string afterMission, string file, string[] lines, string nextKey, string nextEn) =>
            After[afterMission] = new Call { file = file, lines = lines ?? new string[0], nextKey = nextKey, nextEn = nextEn };

        static readonly Dictionary<string, Call> After = new Dictionary<string, Call>
        {
            ["s0_2"] = new Call { lines = new[] { "s0_2_a", "s0_2_b" }, nextKey = "Agla: Sharma ji - Hotel Jheel Darshan, Upper Mall", nextEn = "Next: Sharma ji - Hotel Jheel Darshan, Upper Mall" },
            ["s1_1"] = new Call { lines = new[] { "s1_1_a", "s1_1_b" }, nextKey = "Agla: Bunty - Ghumakkad Rentals, Tallital", nextEn = "Next: Bunty - Ghumakkad Rentals, Tallital" },
            ["s1_2"] = new Call { lines = new[] { "s1_2_a", "s1_2_b" }, nextKey = "Agla: ARTO, Tallital (fees Rs 600)", nextEn = "Next: the ARTO, Tallital (fee Rs 600)" },
            ["s1_3"] = new Call { lines = new[] { "s1_3_a", "s1_3_b" }, nextKey = "Agla: car ka test - Tallital bus stand", nextEn = "Next: the car test - Tallital bus stand" },
            ["s1_4"] = new Call { lines = new[] { "s1_4_a" }, nextKey = "Agla: scooty ka test - Tallital bus stand", nextEn = "Next: the scooty test - Tallital bus stand" },
            ["s1_5"] = new Call { lines = new[] { "s1_5_a", "s1_5_b" }, nextKey = "Sharma ji ne hotel bulaya hai", nextEn = "Sharma ji wants you at the hotel" },
            ["s2_1"] = new Call { lines = new[] { "s2_1_a", "s2_1_b" }, nextKey = "Agla: Tower 360, Snow View - Adventure Park", nextEn = "Next: Tower 360, Snow View - the Adventure Park" },
        };

        const string Scene = "c1_calls";
        const float Delay = 10f;
        static Coroutine running;

        /// <summary>From StoryMissions.Passed: the call that follows this mission, if it has one.</summary>
        public static void AfterMission(Mission m)
        {
            if (m == null || !After.TryGetValue(m.id, out var c)) return;
            if (running != null) StoryMissions.Stop(running);
            running = StoryMissions.Run(Run(c));
        }

        /// <summary>No call pending (StoryJump: a call about the old next mission would point the wrong way).</summary>
        public static void Cancel() { if (running != null) StoryMissions.Stop(running); running = null; }

        static IEnumerator Run(Call c)
        {
            for (float t = 0f; t < Delay; t += Time.deltaTime) yield return null;
            // not over a scene, a talk or a menu; the next mission not begun yet (else it has told him already)
            var mm = MissionManager.Instance;
            for (float w = 0f; w < 120f; w += Time.deltaTime)
            {
                bool busy = Cutscene.Playing || StoryDirector.Current || StoryVoice.Speaking || GameInput.UiBlocking || GameInput.StoryLock
                            || (StoryUI.Instance && (StoryUI.Instance.Talking || StoryUI.Instance.Choosing));
                if (!busy) break;
                yield return null;
            }
            if (mm && mm.Active != null && mm.Active.story) { running = null; yield break; }
            string file = string.IsNullOrEmpty(c.file) ? Scene : c.file;
            if (c.lines.Length > 0)
            {
                var lead = StoryTalk.Line(file, c.lines[0]);
                string who = lead != null ? Who(file, lead.who) : "";
                // it rings twice, then he picks up
                GameEvents.ShowToast(Loc.L($"Phone baj raha hai - {who}", $"Phone ringing - {who}"), 2.6f);
                if (!UiSfx.Ring(2.6f)) StoryVoice.Play(Ring(), 0.55f);
                for (float t = 0f; t < 2.6f; t += Time.deltaTime) yield return null;
            }
            foreach (var l in c.lines)
            {
                yield return StoryVoice.Say(file, l, null, Loc.L("Call: ", "Call: "));
                for (float t = 0f; t < 0.3f; t += Time.deltaTime) yield return null;
            }
            // with its hours (MissionHours, 2 Dec 2026): he knows when the next one can begin
            string obj = Loc.L(c.nextKey, c.nextEn), hrs = MissionHours.Hours(StoryMissions.Next);
            if (hrs.Length > 0) obj += "  (" + hrs + ")";
            StoryUI.Ensure().Objective(obj, 7f);
            running = null;
        }

        static string Who(string file, string actor)
        {
            var sc = Cutscene.Load(file);
            if (sc != null) foreach (var a in sc.actors) if (a.name == actor) return Loc.L(a.nameKey ?? a.name, a.nameEn ?? a.nameKey ?? a.name);
            return actor;
        }

        static AudioClip ring;
        /// <summary>A phone's ring made here (no clip in the project): two bursts of a 440 + 480 Hz trill.</summary>
        static AudioClip Ring()
        {
            if (ring) return ring;
            const int rate = 22050;
            float len = 2.4f;
            var d = new float[(int)(rate * len)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)rate;
                float burst = t % 1.2f;
                if (burst > 0.8f) continue;
                float trill = Mathf.Repeat(t * 20f, 1f) < 0.5f ? 1f : 0.55f;
                float env = Mathf.Clamp01(burst * 40f) * Mathf.Clamp01((0.8f - burst) * 40f);
                d[i] = 0.35f * env * trill * (Mathf.Sin(2f * Mathf.PI * 440f * t) + Mathf.Sin(2f * Mathf.PI * 480f * t)) * 0.5f;
            }
            ring = AudioClip.Create("phone ring", d.Length, 1, rate, false);
            ring.SetData(d, 0);
            return ring;
        }
    }
}
