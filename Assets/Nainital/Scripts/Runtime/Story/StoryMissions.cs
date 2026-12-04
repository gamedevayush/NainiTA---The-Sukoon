using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// The story's chain of missions (owner, 26 Nov 2026: "doc waale missions bnaane shuru kro" - exactly as
    /// docs/Nainital_Story_Mission_Bible.docx section B lists them; decisions and status: docs/STORY.md). Each chapter's
    /// file adds its missions in the bible's order (Chapter0.cs ...); MissionManager runs them. Only the first mission
    /// not yet passed is open: its marker shows, or, when it follows straight on (autoStart), it begins by itself a moment
    /// after the one before passes. A New Game begins the prologue at once. Added by MissionManager at runtime.
    /// </summary>
    public class StoryMissions : MonoBehaviour
    {
        public static StoryMissions Instance { get; private set; }
        static readonly List<Mission> chain = new List<Mission>();
        static Mission pending;
        static float pendingAt;
        static bool newGame, checkedContinue;

        void Awake() => Instance = this;

        public static Coroutine Run(IEnumerator e) => Instance && e != null ? Instance.StartCoroutine(e) : null;
        public static void Stop(Coroutine c) { if (Instance && c != null) Instance.StopCoroutine(c); }

        /// <summary>MissionManager's catalogue: every chapter's missions, in order.</summary>
        public static void Build(List<Mission> into)
        {
            chain.Clear();
            Chapter0.Build(chain);
            Chapter1.Build(chain);
            Chapter2.Build(chain);
            Chapter3.Build(chain);   // with 2.G Saving Up
            Chapter4.Build(chain);
            Chapter5.Build(chain);
            Chapter6.Build(chain);    // 6.1, 6.2
            Chapter6b.Build(chain);   // 6.3 - 6.7
            Chapter7.Build(chain);
            Chapter8.Build(chain);
            Chapter9.Build(chain);
            Chapter10.Build(chain);
            into.AddRange(chain);
            Debug.Log($"[Nainital] story: {chain.Count} missions, next = {(Next != null ? Next.id : "none")}");
        }

        /// <summary>Every story mission in order (StoryJump, the DEV panel, the editor's mission window).</summary>
        public static IReadOnlyList<Mission> Chain => chain;

        /// <summary>Begin this one a moment from now (StoryJump: a mission that has no marker of its own).</summary>
        public static void BeginSoon(Mission m, float delay) { pending = m; pendingAt = Time.time + delay; }

        /// <summary>Forget a mission waiting to begin by itself.</summary>
        public static void ClearPending() { pending = null; newGame = false; checkedContinue = true; }

        /// <summary>The first story mission not passed yet (null: all done).</summary>
        public static Mission Next
        {
            get { foreach (var m in chain) if (!GameState.IsDone(m.id)) return m; return null; }
        }

        public static bool IsNext(Mission m) => m != null && m == Next;

        /// <summary>A save slot was loaded: look again for a run of scenes to carry on with (as at a Continue).</summary>
        public static void Resume() { newGame = false; checkedContinue = false; pending = null; }

        /// <summary>A new game: the prologue starts as soon as the menu has gone.</summary>
        public static void NewGame()
        {
            newGame = true;
            StoryFlags.ResetAll();
        }

        /// <summary>MissionManager: one passed. The next one begins by itself if it follows straight on.</summary>
        public static void Passed(Mission m)
        {
            var n = Next;
            if (n != null && n.autoStart) { pending = n; pendingAt = Time.time + (m.quiet ? 0.1f : 1.2f); }
            StoryCall.AfterMission(m);   // ~10 s later a call says where the next one is (owner, 29 Nov 2026)
        }

        void Update()
        {
            var mm = MissionManager.Instance;
            if (!mm || chain.Count == 0) return;
            bool playing = !FrontEnd.Instance || FrontEnd.Instance.Current == FrontEnd.State.Playing;
            if (!playing) return;
            if (StoryJump.Tick()) return;   // a start from a chosen mission (DEV panel / the editor's window)
            if (newGame)
            {
                newGame = false;
                checkedContinue = true;
                pending = chain[0]; pendingAt = Time.time + 0.4f;
            }
            else if (!checkedContinue)
            {
                // a saved game in the middle of a run of scenes (no marker of their own): carry on with the next one
                checkedContinue = true;
                var n = Next;
                if (n != null && n.autoStart && n != chain[0]) { pending = n; pendingAt = Time.time + 1.5f; }
            }
            // a scene that ended black waits for the next one; if none comes, the black lifts
            if (StoryDirector.HoldBlackUntil > 0f && !StoryDirector.Current && Time.unscaledTime > StoryDirector.HoldBlackUntil)
            {
                StoryDirector.HoldBlackUntil = 0f;
                if (StoryUI.Instance) StoryUI.Instance.StartCoroutine(StoryUI.Instance.Fade(0f, 1f));
            }
            if (pending != null && Time.time >= pendingAt && mm.Active == null && !Cutscene.Playing && !StoryDirector.Current)
            {
                var m = pending; pending = null;
                if (!GameState.IsDone(m.id)) mm.Begin(m);
            }
        }
    }
}
