using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Plays story missions by itself in Play mode (4 Dec 2026): it starts each one (StoryJump), goes where the step points,
    /// gets into the story's vehicles and puts them at their stop, presses what asks for E, picks an answer, skips the talk,
    /// and writes what happened to Logs/storybot.txt: every step with its seconds, the warnings and errors met, PASS / FAIL /
    /// STUCK. It finds missing lines, steps that never end and exceptions; how a mission feels is for a person to judge.
    /// Bridge: call PlayTest.Begin, then call StoryBot.Run (arg.txt: ids, or empty = everything from s2_G on); StoryBot.Report.
    /// </summary>
    public static class StoryBot
    {
        static readonly string LogPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/storybot.txt"));
        static readonly Queue<string> todo = new Queue<string>();
        static readonly HashSet<string> seen = new HashSet<string>();
        static string cur, summary = "";
        static int step, fails, pick;
        static double begun, stepAt, next, spokeAt;
        const double Stuck = 75, Limit = 420;

        public static void Run()
        {
            if (!EditorApplication.isPlaying) throw new System.Exception("not playing: call PlayTest.Begin first");
            string arg = "";
            try { arg = File.ReadAllText(Path.Combine(Application.dataPath, "../Bridge/arg.txt")).Trim(); } catch { }
            todo.Clear();
            bool from = false;
            foreach (var m in StoryMissions.Chain)
            {
                if (m.id == "s2_G") from = true;
                if (arg.Length == 0 ? from : System.Array.IndexOf(arg.Split(' ', ','), m.id) >= 0) todo.Enqueue(m.id);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            File.WriteAllText(LogPath, $"story bot {System.DateTime.Now:HH:mm:ss}: {todo.Count} missions\n");
            summary = ""; cur = null;
            Stop();
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
            Debug.Log($"[Nainital] story bot: {todo.Count} missions -> {LogPath}");
        }

        public static void Stop()
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
        }

        public static void Report() => Debug.Log($"[Nainital] story bot: now {cur ?? "-"} step {step}, left {todo.Count}\n{summary}");

        static void W(string s) { try { File.AppendAllText(LogPath, s + "\n"); } catch { } }

        static void OnLog(string msg, string stack, LogType type)
        {
            if (cur == null) return;
            bool bad = type == LogType.Error || type == LogType.Exception;
            if (!bad && !(type == LogType.Warning && msg.StartsWith("[Nainital]"))) return;
            if (!seen.Add(cur + msg)) return;
            string at = "";
            if (bad) foreach (var l in stack.Split('\n')) if (l.Contains("Nainital")) { at = "  <- " + l.Trim(); break; }
            W($"    {(bad ? "ERROR" : "warn")}: {msg.Split('\n')[0]}{at}");
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) { Stop(); return; }
            double now = EditorApplication.timeSinceStartup;
            if (now < next) return;
            next = now + 0.2;
            var mm = MissionManager.Instance;
            var p = PlayerController.Instance;
            if (!mm || !p || StoryMissions.Chain.Count == 0) return;
            if (cur == null)
            {
                if (todo.Count == 0) { Stop(); W("done\n" + summary); Debug.Log("[Nainital] story bot done\n" + summary); return; }
                if (p.CurrentMode != PlayerController.Mode.Normal) { StoryMissions.Run(StoryKit.GetOff()); next = now + 2; return; }
                cur = todo.Dequeue();
                fails = 0; step = -1; begun = stepAt = now;
                string why = StoryJump.To(cur);
                W($"{cur}: " + (why ?? "start"));
                if (why != null) { End("NOT STARTED " + why); return; }
                next = now + 2;
                return;
            }
            var m = mm.Active;
            if (GameState.IsDone(cur)) { End($"PASS {now - begun:F0} s" + (fails > 0 ? $" ({fails} retries)" : "")); return; }
            if (now - begun > Limit) { End("TIME LIMIT at step " + step); return; }
            if (m == null || m.id != cur)
            {
                // not begun yet (a marker mission), or between a fail and its retry
                if (m == null && now - stepAt > 5)
                {
                    stepAt = now;
                    if (++fails > 4) { End("FAILS AGAIN AND AGAIN"); return; }
                    foreach (var x in StoryMissions.Chain) if (x.id == cur) { mm.Begin(x); break; }
                }
                Skip();
                return;
            }
            if (mm.StepIndex != step)
            {
                if (step >= 0) W($"  step {step} done in {now - stepAt:F0} s");
                step = mm.StepIndex; stepAt = now;
                W($"  step {step + 1}/{m.steps.Count}: {mm.Step?.text}");
            }
            if (now - stepAt > Stuck) { End($"STUCK at step {step + 1}/{m.steps.Count} '{mm.Step?.text}' target {mm.CurrentTarget} player {p.transform.position:F0} mode {p.CurrentMode}"); return; }
            Skip();
            if (Cutscene.Playing || StoryDirector.Current || p.Boarding || GameInput.UiBlocking) return;
            Act(mm, p);
        }

        static void End(string result)
        {
            W($"  => {result}");
            summary += $"{cur}: {result}\n";
            var mm = MissionManager.Instance;
            if (mm.Active != null) mm.Abort();
            Cutscene.StopAll();
            StoryMissions.ClearPending();
            StoryCall.Cancel();
            cur = null;
            next = EditorApplication.timeSinceStartup + 2;
        }

        /// <summary>The talk flies past, a question gets an answer (another one each time).</summary>
        static void Skip()
        {
            var ui = StoryUI.Instance;
            double now = EditorApplication.timeSinceStartup;
            if (ui && ui.Choosing) { StoryUI.TestPick = pick++ % 3; return; }
            StoryUI.TestPresses = 5;
            if (ui && (Cutscene.Playing || ui.SkipAllowed)) ui.SkipRequested = true;
            if (!StoryVoice.Speaking) spokeAt = now;
            else if (now - spokeAt > 0.8) { StoryVoice.Stop(); spokeAt = now; }
        }

        static void Act(MissionManager mm, PlayerController p)
        {
            if (GameInput.UseAsked(out _)) GameInput.TouchInteract = true;
            // anything of the story that can be pressed or talked to close by
            foreach (var b in Object.FindObjectsByType<StoryButton>(FindObjectsSortMode.None))
                if (b.press != null && (b.can == null || b.can()) && StoryKit.Flat(b.transform.position - p.transform.position) < b.radius + 1f) { b.press(); return; }
            foreach (var n in new List<StoryNpc>(StoryNpc.All.Values))
                if (n && n.talk != null && people(n) && StoryKit.Flat(n.transform.position - p.transform.position) < 5f) { n.talk(); return; }
            var t = mm.CurrentTarget;
            if (!t.HasValue) return;
            Vector3 to = t.Value;
            switch (p.CurrentMode)
            {
                case PlayerController.Mode.Vehicle:
                    if (p.Car && StoryKit.Flat(p.Car.transform.position - to) > 8f) Put(p.Car.GetComponent<Rigidbody>(), to);
                    return;
                case PlayerController.Mode.Bike:
                    if (PlayerBike.Riding && StoryKit.Flat(PlayerBike.Riding.transform.position - to) > 8f)
                        PlayerBike.Riding.Bike.Place(StoryWalker.Ground(to + Vector3.up * 1.5f), PlayerBike.Riding.Bike.Forward);
                    return;
                case PlayerController.Mode.Boat:
                    if (BoatController.Driving && StoryKit.Flat(BoatController.Driving.transform.position - to) > 2f)
                        BoatController.Driving.transform.position = new Vector3(to.x, BoatController.Driving.transform.position.y, to.z);
                    return;
                case PlayerController.Mode.Normal: break;
                default: return;
            }
            // a story vehicle at the target: in
            foreach (var b in Object.FindObjectsByType<PlayerBike>(FindObjectsSortMode.None))
                if (b.name.StartsWith("Story") && StoryKit.Flat(b.transform.position - to) < 4f) { Near(p, b.transform.position); if (b.CanInteract(p)) b.Interact(p); return; }
            foreach (var c in Object.FindObjectsByType<CarController>(FindObjectsSortMode.None))
                if (c.name.StartsWith("Story") && StoryKit.Flat(c.transform.position - to) < 5f) { Near(p, c.Point); if (c.CanInteract(p)) c.Interact(p); return; }
            if (StoryKit.Flat(p.transform.position - to) > 2.2f)
            {
                if (LakeArea.Contains(to) && to.y < LakeArea.WaterY + 0.3f) SaveGame.Place(p, new Vector3(to.x, LakeArea.WaterY - 1.3f, to.z), p.transform.eulerAngles.y);
                else Near(p, to);
            }

            bool people(StoryNpc n) => n.id != "sharma" && n.id != "bunty" && n.id != "babu";
        }

        static void Near(PlayerController p, Vector3 at)
        {
            Vector3 f = StoryKit.Floor(at);
            SaveGame.Place(p, f + Vector3.up * 0.15f, p.transform.eulerAngles.y);
        }

        static void Put(Rigidbody rb, Vector3 at)
        {
            if (!rb) return;
            Vector3 g = StoryWalker.Ground(at + Vector3.up * 1.5f);
            rb.position = g + Vector3.up * 0.6f;
            rb.transform.position = rb.position;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}
