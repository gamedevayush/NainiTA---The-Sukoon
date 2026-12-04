using System.IO;
using UnityEditor;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>Play tests of the rides through the bridge. Bridge/arg.txt = rope0 | rope1 | t360 | zip | kart | bump.
    /// call RideTest.Go (stand at its point), call RideTest.Use (what E would do), call RideTest.State.</summary>
    public static class RideTest
    {
        static Interactable Find()
        {
            string a = File.ReadAllText("Bridge/arg.txt").Trim();
            foreach (var r in Object.FindObjectsByType<RopewayRide>(FindObjectsSortMode.None)) if (a == "rope" + r.index) return r;
            if (a == "t360") return Object.FindFirstObjectByType<Tower360Ride>();
            if (a == "zip") return Object.FindFirstObjectByType<ZipRide>();
            if (a == "kart") return KartTrack.Instance;
            foreach (var g in Object.FindObjectsByType<RopewayGate>(FindObjectsSortMode.None)) if (g.name.EndsWith(" " + a)) return g;   // gate 0-3
            if (a == "bump") return BumperArena.Instance;
            throw new System.Exception("no ride " + a);
        }

        public static void Go()
        {
            var it = Find(); var p = PlayerController.Instance;
            GameState.AddMoney(5000);
            if (DayNightCycle.Instance) { DayNightCycle.Instance.timeOfDay = 11f; DayNightCycle.Instance.paused = true; }
            Vector3 at = it is RopewayRide r ? (r.rope.AtTopOf(r.index) ? r.doorHigh : r.doorLow) : it.Point;
            if (it is Tower360Ride) at += new Vector3(3.6f, 0.4f, 0f);
            SaveGame.Place(p, at + Vector3.up * 0.2f, p.transform.eulerAngles.y);
            State();
        }

        public static void Use()
        {
            State();
            if (PlayerInteractor.Current) PlayerInteractor.Current.Interact(PlayerController.Instance);
            State();
        }

        /// <summary>On it at once, wherever he stands (someone else may be at the keyboard).</summary>
        public static void Board() { Go(); Find().Interact(PlayerController.Instance); State(); }

        public static void State()
        {
            var it = Find(); var p = PlayerController.Instance; var mm = MissionManager.Instance;
            Debug.Log($"[Nainital] ride {it.name}: at {it.transform.position:F1} point {it.Point:F1} can {it.CanInteract(p)} prompt '{it.Prompt}' | player {p.transform.position:F1} {p.CurrentMode} near '{(PlayerInteractor.Current ? PlayerInteractor.Current.Prompt : "-")}' mission {(mm && mm.Active != null ? "active" : "none")}"
                + (it is RopewayRide r ? $" docked {r.rope.Docked} top {r.rope.AtTopOf(r.index)} low {r.doorLow:F1} high {r.doorHigh:F1}" : ""));
        }
    }
}
