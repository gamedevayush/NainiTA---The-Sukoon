using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Plays the story by real input in Play mode (5 Dec 2026): unlike StoryBot it never teleports or jumps a mission.
    /// Each frame it feeds GameInput's touch statics as a player's thumb would: the stick towards the step's target
    /// (camera-relative on foot, steer + gas in a car / on a bike / in a boat), Use when the game asks for it, a tap
    /// through unvoiced talk after its reading time, an answer for a question, and a short back-off when stuck.
    /// Log: Logs/storypilot.txt (each step with its seconds, warnings/errors, PASS / STUCK).
    /// Bridge: call PlayTest.Begin (+ PlayTest.NewGame for chapter 0), then call StoryPilot.Run (arg.txt: the mission ids
    /// to play, e.g. "s0_0 s0_0b"; empty = whatever comes next until stopped); StoryPilot.Report; StoryPilot.Stop.
    /// </summary>
    public static class StoryPilot
    {
        static readonly string LogPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/storypilot.txt"));
        static readonly HashSet<string> wanted = new HashSet<string>(), seen = new HashSet<string>();
        static string cur, summary = "";
        static int step = -2, pick;
        static double begun, stepAt, tapAt, lineAt, stuckCheck, backOffUntil, missionWait;
        static Vector3 lastPos;
        static float side = 1f;
        static int wayN, wayAt; static Vector3 way0;
        public static bool Active { get; private set; }

        public static void Run()
        {
            if (!EditorApplication.isPlaying) throw new System.Exception("not playing: call PlayTest.Begin first");
            string arg = "";
            try { arg = File.ReadAllText(Path.Combine(Application.dataPath, "../Bridge/arg.txt")).Trim(); } catch { }
            wanted.Clear();
            foreach (var s in arg.Split(' ', ',', '\n')) if (s.Trim().Length > 0) wanted.Add(s.Trim());
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            File.AppendAllText(LogPath, $"\n== story pilot {System.DateTime.Now:HH:mm:ss}: {(wanted.Count == 0 ? "all" : arg)} (lang {(Loc.Hindi ? "hi" : "en")}, touch {GameInput.TouchUI})\n");
            summary = ""; cur = null; step = -2;
            Stop();
            Active = true;
            Application.targetFrameRate = 30; QualitySettings.vSyncCount = 0;   // (the owner's PC: the editor must not take the whole GPU)
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
        }

        public static void Stop()
        {
            Active = false;
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            GameInput.TouchMove = Vector2.zero; GameInput.TouchRun = false; GameInput.TouchJumpHeld = false;
        }

        public static void Report() => Debug.Log($"[Nainital] story pilot: now {cur ?? "-"} step {step + 1}\n{summary}");

        static void W(string s) { try { File.AppendAllText(LogPath, s + "\n"); } catch { } }

        static void OnLog(string msg, string stack, LogType type)
        {
            bool bad = type == LogType.Error || type == LogType.Exception;
            if (!bad && !(type == LogType.Warning && msg.StartsWith("[Nainital]"))) return;
            if (!seen.Add((cur ?? "") + msg)) return;
            string at = "";
            if (bad) foreach (var l in stack.Split('\n')) if (l.Contains("Nainital")) { at = "  <- " + l.Trim(); break; }
            W($"    {(bad ? "ERROR" : "warn")}: {msg.Split('\n')[0]}{at}");
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) { Stop(); return; }
            double now = EditorApplication.timeSinceStartup;
            var mm = MissionManager.Instance;
            var p = PlayerController.Instance;
            if (!mm || !p) return;
            Talk(now);
            var m = mm.Active;
            // a mission passed
            if (cur != null && GameState.IsDone(cur))
            {
                W($"  => PASS {now - begun:F0} s"); summary += $"{cur}: PASS {now - begun:F0} s\n";
                if (wanted.Remove(cur) && wanted.Count == 0 && cur != null) { cur = null; Stop(); W("done"); Debug.Log("[Nainital] story pilot done\n" + summary); return; }
                cur = null;
            }
            if (m != null && m.id != cur && StoryMissions.Chain is IReadOnlyList<Mission> ch && Contains(ch, m.id))
            {
                cur = m.id; step = -2; begun = now; missionWait = now;
                W($"{cur}: {m.title}");
            }
            if (m == null)
            {
                // a marker mission: walk to the next story mission's giver and press Use there
                Release();
                var next = StoryMissions.Next;
                if (next == null) return;
                if (wanted.Count > 0 && !wanted.Contains(next.id)) { if (now - missionWait > 5) { missionWait = now; W($"  next is {next.id}, not asked: stopping"); Stop(); } return; }
                foreach (var g in Object.FindObjectsByType<MissionGiver>(FindObjectsSortMode.None))
                    if (g.mission == next) { Drive(p, g.transform.position, now); if (GameInput.UseAsked(out _) && now - tapAt > 0.6) { GameInput.TouchInteract = true; tapAt = now; } return; }
                return;
            }
            if (mm.StepIndex != step)
            {
                if (step >= 0) W($"  step {step + 1} done in {now - stepAt:F0} s");
                step = mm.StepIndex; stepAt = now; stuckCheck = now; lastPos = Pos(p);
                W($"  step {step + 1}/{m.steps.Count}: {mm.Step?.text}");
            }
            if (now - stepAt > 60 && (int)(now - stepAt) % 60 == 0 && seen.Add($"{cur}{step}{(int)(now - stepAt)}"))
                W($"    slow: {now - stepAt:F0} s on step {step + 1}, target {mm.CurrentTarget}, at {Pos(p):F0}, mode {p.CurrentMode}, move {GameInput.Move} touch {GameInput.TouchMove} ui {GameInput.UiBlocking} hold {GameInput.HoldStill} lock {GameInput.StoryLock} cut {Cutscene.Playing} dir {(bool)StoryDirector.Current} board {p.Boarding} way {StoryRules.Corridor.Count}");
            if (Phone.IsOpen && now - tapAt > 2.0) { Phone.Toggle(); tapAt = now; return; }   // the phone's X (it blocks the game while open)
            if (Cutscene.Playing || StoryDirector.Current || p.Boarding || GameInput.UiBlocking || GameInput.HoldStill > 0) { Release(); return; }
            if (GameInput.UseAsked(out _) && now - tapAt > 0.6) { GameInput.TouchInteract = true; tapAt = now; }
            MiniGames(now);
            if (Tutorial(mm.Step?.text ?? "", now)) return;
            var t = mm.CurrentTarget;
            if (!t.HasValue) { Release(); return; }
            Drive(p, t.Value, now);
        }

        static bool Contains(IReadOnlyList<Mission> ch, string id) { foreach (var x in ch) if (x.id == id) return true; return false; }

        // ------------------------------------------------------------------ talk: voiced lines play out, unvoiced get a tap
        static void Talk(double now)
        {
            var ui = StoryUI.Instance;
            if (!ui) return;
            if (ui.Choosing) { if (now - lineAt > 1.5) { StoryUI.TestPick = pick++ % 2; lineAt = now; } return; }
            if (StoryVoice.Speaking) { lineAt = now; return; }
            if (now - lineAt > 3.0) { StoryUI.TestAdvance = true; StoryUI.TestPresses = 1; lineAt = now; }
        }

        // ------------------------------------------------------------------ mini-games: taps a player would make
        static void MiniGames(double now)
        {
            // a QTE / pressing game: ~7 taps a second
            if (now - tapAt > 0.14 && (cur == "s3_2")) { Chapter3.TestPress = true; tapAt = now; }
            Binoculars.Auto = cur == "s7_1" || cur == "s8_2";
            Chapter6.AutoDodge = cur == "s6_1";
        }

        // ------------------------------------------------------------------ 0.1's lesson: one control at a time
        static bool Tutorial(string s, double now)
        {
            switch (s)
            {
                case "Aage chalo": GameInput.TouchMove = new Vector2(0f, 1f); return true;
                case "Peeche chalo": GameInput.TouchMove = new Vector2(0f, -1f); return true;
                case "Baayein chalo": GameInput.TouchMove = new Vector2(-1f, 0f); return true;
                case "Daayein chalo": GameInput.TouchMove = new Vector2(1f, 0f); return true;
                case "Daudo: Shift dabaake rakho": GameInput.TouchMove = new Vector2(0f, 1f); GameInput.TouchRun = true; return true;
                case "Camera ghumao: mouse (ya screen pe ungli)": Release(); GameInput.TouchLookPixels = new Vector2(40f, 0f); return true;
                case "Naksha kholo aur band karo: M": Release(); if (now - tapAt > 2.0) { GameInput.TouchMap = true; tapAt = now; } return true;
                case "Phone kholo aur band karo: T": Release(); if (now - tapAt > 2.0) { Phone.Toggle(); tapAt = now; } return true;   // (T key / Icon_Phone)
            }
            return false;
        }

        // ------------------------------------------------------------------ the stick
        static Vector3 Pos(PlayerController p)
        {
            if (p.Car) return p.Car.transform.position;
            if (PlayerBike.Riding) return PlayerBike.Riding.transform.position;
            if (BoatController.Driving) return BoatController.Driving.transform.position;
            return p.transform.position;
        }

        static void Release() { GameInput.TouchMove = Vector2.zero; GameInput.TouchRun = false; }

        static void Drive(PlayerController p, Vector3 to, double now)
        {
            Vector3 at = Pos(p);
            // the story's own way (StoryRules.Way / Intro corridor): along it, point by point, to its end, then the target
            var way = StoryRules.Corridor;
            if (way.Count > 1 && StoryKit.Flat(to - way[way.Count - 1]) < 25f)
            {
                int best = 0; float bd = float.MaxValue;
                for (int i = 0; i < way.Count; i++) { float q = StoryKit.Flat(way[i] - at); if (q < bd) { bd = q; best = i; } }
                // through it in order: from the point nearest where the way began, never jumping ahead to a later point that
                // happens to be closer (a bed upstairs is "close" from under the house)
                if (way.Count != wayN || way[0] != way0) { wayN = way.Count; way0 = way[0]; wayAt = best; }
                int aim = wayAt;
                while (aim < way.Count && StoryKit.Flat(way[aim] - at) < 4f) aim++;   // (the points can be a metre or two apart)
                wayAt = aim;
                if (aim < way.Count && StoryKit.Flat(to - at) > 4f) to = way[aim];
            }
            Vector3 d = to - at; d.y = 0f;
            float dist = d.magnitude;
            bool vehicle = p.CurrentMode == PlayerController.Mode.Vehicle || p.CurrentMode == PlayerController.Mode.Bike || p.CurrentMode == PlayerController.Mode.Boat;
            if (dist < (vehicle ? 5f : 1.4f)) { Release(); if (vehicle) GameInput.TouchJumpHeld = true; return; }
            GameInput.TouchJumpHeld = false;
            // stuck: hardly moved in 4 s -> back off and to one side for 1.5 s
            if (now - stuckCheck > 4)
            {
                if ((at - lastPos).magnitude < 1.2f) { backOffUntil = now + 1.5; side = -side; }
                stuckCheck = now; lastPos = at;
            }
            if (!vehicle)
            {
                var cam = Camera.main;
                Vector3 f = cam ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized : Vector3.forward;
                Vector3 r = new Vector3(f.z, 0f, -f.x);
                Vector3 n = d / dist;
                Vector2 mv = new Vector2(Vector3.Dot(n, r), Vector3.Dot(n, f));
                if (now < backOffUntil) { mv = new Vector2(side, -0.3f); GameInput.TouchJump = true; }
                GameInput.TouchMove = mv.normalized;
                GameInput.TouchRun = dist > 12f;
                return;
            }
            Transform tr = p.Car ? p.Car.transform : PlayerBike.Riding ? PlayerBike.Riding.transform : BoatController.Driving ? BoatController.Driving.transform : p.transform;
            float ang = Vector3.SignedAngle(Vector3.ProjectOnPlane(tr.forward, Vector3.up), d, Vector3.up);
            float steer = Mathf.Clamp(ang / 35f, -1f, 1f);
            float gas = Mathf.Abs(ang) > 100f ? 0.4f : dist < 25f ? 0.45f : 0.8f;
            if (now < backOffUntil) { steer = -steer * side; gas = -0.8f; }
            GameInput.TouchMove = new Vector2(steer, gas);
        }
    }
}
