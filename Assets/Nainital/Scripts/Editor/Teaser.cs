using System.IO;
using UnityEditor;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Naina Horizons teaser clips (owner, 1 Dec 2026: 9:16, a 2 s main menu with the mouse hovering the buttons, then
    /// cinematic and player shots). Bridge:
    ///   call Teaser.BeginMenu   - Play with the main menu, Game view 1080 x 1920
    ///   call Teaser.Begin       - Play straight into the game, Game view 1080 x 1920
    ///   call Teaser.Rec         - arg "name;seconds;menu|clean|hud": Cinematics/teaser/name.mp4
    ///   call Teaser.State
    /// </summary>
    public static class Teaser
    {
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "../Cinematics/teaser"));

        public static void BeginMenu() { PlayTest.BeginMenu(); Portrait(); }
        public static void Begin() { PlayTest.Begin(); Portrait(); }
        public static void Portrait() => PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "Teaser 1080x1920");

        public static void Rec()
        {
            if (!EditorApplication.isPlaying) throw new System.Exception("not playing");
            if (TeaserRecorder.Running) throw new System.Exception("busy: " + TeaserRecorder.Progress);
            var a = File.ReadAllText(Path.Combine(Application.dataPath, "../Bridge/arg.txt")).Trim().Split(';');
            Directory.CreateDirectory(Dir);
            var r = new GameObject("TeaserRecorder").AddComponent<TeaserRecorder>();
            r.file = Path.Combine(Dir, a[0] + ".mp4");
            r.seconds = a.Length > 1 ? float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture) : 4f;
            string mode = a.Length > 2 ? a[2] : "clean";
            r.menuCursor = mode == "menu";
            r.hideHud = mode == "clean";
            r.ffmpeg = CinemaReel.FFmpeg();
            Debug.Log($"[Nainital] teaser: recording {r.file} {r.seconds}s {mode}");
        }

        /// <summary>arg "hour;crowd": the clock stopped at hour; crowd 1 = a busy town (people, groups, traffic) as for
        /// the cinematics, 0 = the game's own numbers.</summary>
        public static void Setup()
        {
            if (!EditorApplication.isPlaying) throw new System.Exception("not playing");
            var a = File.ReadAllText(Path.Combine(Application.dataPath, "../Bridge/arg.txt")).Trim().Split(';');
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            var d = DayNightCycle.Instance;
            if (d) { d.timeOfDay = float.Parse(a[0], ci); d.paused = true; }
            bool busy = a.Length > 1 && a[1] == "1";
            var tm = Object.FindAnyObjectByType<TrafficManager>();
            var pm = PedestrianManager.Instance;
            if (busy)
            {
                if (tm) { tm.maxCars = 30; tm.maxBikes = 16; tm.spawnMin = 15f; tm.spawnMax = 110f; }
                if (pm) { pm.maxPeds = 120; pm.maxBrowsers = 30; pm.spawnMin = 6f; pm.spawnMax = 60f; pm.groupChance = 0.5f; }
            }
            Debug.Log($"[Nainital] teaser: hour {a[0]} busy {busy}");
        }

        static string Arg() => File.ReadAllText(Path.Combine(Application.dataPath, "../Bridge/arg.txt")).Trim();

        /// <summary>arg: cheat words split by ';' (e.g. "LICENCE;GAADI"), as typed in the cheat box.</summary>
        public static void Cheat() { foreach (var c in Arg().Split(';')) CheatCodes.Run(c.Trim()); }

        /// <summary>arg "x;y": the move stick held (walking: direction; driving: steer, throttle).</summary>
        public static void Stick()
        {
            var a = Arg().Split(';');
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            GameInput.TouchMove = new Vector2(float.Parse(a[0], ci), float.Parse(a[1], ci));
        }

        public static void State() => Debug.Log("[Nainital] teaser: busy=" + (TeaserRecorder.Running != null) + " " + TeaserRecorder.Progress);
    }
}
