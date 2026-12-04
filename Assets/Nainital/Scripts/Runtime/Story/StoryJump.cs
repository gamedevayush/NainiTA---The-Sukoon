using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Start the story from a chosen mission (owner, 4 Dec 2026: "editor me or phone testing ... dono me custom mission set
    /// krne ka option aaye..mtlb uske aage se shuru hoga"). The DEV panel's "MISSION SE SHURU" (phone and desktop) and the
    /// editor's Nainital > Test: mission se shuru window. It:
    ///   - marks every story mission before it passed and forgets it and every later one,
    ///   - sets what the passed ones leave for the later ones (learner licence, car / scooty licence) and clears the rest,
    ///   - tops the money up to at least Rs 2,000 + the skipped missions' rewards (fees, retests),
    ///   - moves the clock into the mission's hours (MissionHours) when it is closed,
    ///   - puts the player by its yellow marker, facing it (press E there); a mission with no marker begins by itself.
    /// It changes the save in play (the editor's window takes it back after Play: TestSave).
    /// </summary>
    public static class StoryJump
    {
        static string requested;

        /// <summary>What a passed mission leaves behind that a later one reads (StoryFlags).</summary>
        static readonly Dictionary<string, string[]> Leaves = new Dictionary<string, string[]>
        {
            ["s1_3"] = new[] { "c1_ll" },
            ["s1_4"] = new[] { StoryRules.DlCar },
            ["s1_5"] = new[] { StoryRules.DlBike },
        };
        /// <summary>Flags a mission sets while it is still to be passed (a failed test's retest fee): gone on a jump.</summary>
        static readonly string[] Pending = { "c1_retest_car", "c1_retest_bike" };

        /// <summary>"s2_2" -> "2.2", "s0_0b" -> "0.0b".</summary>
        public static string Label(string id) =>
            id != null && id.Length > 1 && id[0] == 's' && char.IsDigit(id[1]) ? id.Substring(1).Replace('_', '.') : id;

        /// <summary>The chapter's number ("0", "1", "2").</summary>
        public static string Chapter(string id)
        {
            int u = id != null && id.Length > 1 && id[0] == 's' ? id.IndexOf('_') : -1;
            return u > 1 ? id.Substring(1, u - 1) : "-";   // ("10" too)
        }

        /// <summary>The editor asks before Play: done once the game is playing (StoryMissions.Update -> Tick).</summary>
        public static void Request(string id) => requested = id;

        /// <summary>StoryMissions.Update, once the game is playing and the missions are built. True when it jumped.</summary>
        internal static bool Tick()
        {
            if (string.IsNullOrEmpty(requested)) return false;
            if (!PlayerController.Instance || !MissionManager.Instance) return false;
            string id = requested; requested = null;
            string why = To(id);
            if (why != null) GameEvents.ShowToast(why, 4f);
            return true;
        }

        /// <summary>Jump now. Null when done, else why not.</summary>
        public static string To(string id)
        {
            var chain = StoryMissions.Chain;
            int k = -1;
            for (int i = 0; i < chain.Count; i++) if (chain[i].id == id) { k = i; break; }
            if (k < 0) return "No story mission " + id;
            var p = PlayerController.Instance;
            var mm = MissionManager.Instance;
            if (!p || !mm) return "The game is not running";
            if (p.CurrentMode != PlayerController.Mode.Normal) return Loc.L("Pehle gaadi / sawari se utro, phir mission chuno", "Get off the vehicle first, then pick the mission");

            // whatever runs now stops
            if (mm.Active != null) mm.Abort();
            Cutscene.StopAll();
            if (StoryDirector.Current) StoryDirector.Current.StopNow();
            StoryDirector.HoldBlackUntil = 0f;
            if (StoryUI.Instance) StoryUI.Instance.StartCoroutine(StoryUI.Instance.Fade(0f, 0.3f));
            StoryCall.Cancel();
            StoryMissions.ClearPending();

            // the story up to it
            int money = 2000;
            for (int i = 0; i < chain.Count; i++)
            {
                var m = chain[i];
                bool before = i < k;
                if (before) { GameState.MarkDone(m.id); money += Mathf.Max(0, m.reward); }
                else GameState.UnmarkDone(m.id);
                if (Leaves.TryGetValue(m.id, out var flags))
                    foreach (var f in flags) { if (before) StoryFlags.Set(f, "1"); else StoryFlags.Clear(f); }
            }
            foreach (var f in Pending) StoryFlags.Clear(f);
            if (GameState.Money < money) GameState.AddMoney(money - GameState.Money);

            var target = chain[k];
            // inside its hours
            var d = DayNightCycle.Instance;
            if (d && !MissionHours.IsOpen(target) && MissionHours.TryWindow(target.id, out float from, out _))
            {
                d.timeOfDay = Mathf.Repeat(from + 0.25f, 24f);
                d.Apply();
            }

            string label = Label(target.id) + " " + Loc.T(target.title);
            if (target.giver == Vector3.zero || target.autoStart)
            {
                StoryMissions.BeginSoon(target, 0.5f);
                Debug.Log($"[Nainital] story jump: {target.id} begins (done before it: {k})");
                return null;
            }
            // by its marker, on ground at the marker's own level, facing it
            Vector3 g = target.giver, at = g;
            for (int a = 0; a < 8; a++)
            {
                float r = a * Mathf.PI / 4f;
                Vector3 q = StoryWalker.Ground(g + new Vector3(Mathf.Cos(r), 0f, Mathf.Sin(r)) * 1.8f + Vector3.up * 1.5f);
                if (Mathf.Abs(q.y - g.y) < 0.5f) { at = q; break; }
            }
            Vector3 look = g - at; look.y = 0f;
            SaveGame.Place(p, at + Vector3.up * 0.1f, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look).eulerAngles.y : p.transform.eulerAngles.y);
            if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SnapBehind();
            StoryUI.Ensure().Objective(Loc.L("Mission se shuru: " + label + " - peele marker pe E dabao", "Starting from mission " + label + " - press E at the yellow marker"), 7f);
            Debug.Log($"[Nainital] story jump: at {target.id}'s marker {g:F1} (done before it: {k}, money {GameState.Money})");
            return null;
        }
    }
}
