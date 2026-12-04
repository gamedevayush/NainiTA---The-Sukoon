using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// A bus ride of a mission (4.5, 5.1, 10.2): black, he and his company on seats next to each other in a bus on the road
    /// by `from`, light; the bus drives its way to `to` (TrafficCar on a planned route, like BusTour), the lines play
    /// (held Esc / Skip cuts them short); a few seconds of the road, black, and everyone stands near `to`. No long ride to sit through.
    /// </summary>
    public static class StoryBus
    {
        public static IEnumerator Ride(Vector3 from, Vector3 to, StoryNpc[] with, string file, params string[] chat)
        {
            var p = StoryKit.P;
            if (!p) yield break;
            with = with ?? new StoryNpc[0];
            yield return StoryKit.GetOff();
            var ui = StoryUI.Ensure();
            yield return ui.Fade(1f, 0.5f);
            var go = Make(from, to);
            if (go)
            {
                StoryKit.Keep(go);
                var seat = go.AddComponent<BusPassenger>();
                Physics.SyncTransforms();
                if (seat.SeatNow(p, 1))
                {
                    var vp = go.GetComponent<VehicleParts>();
                    foreach (var n in with) SeatBy(vp, p, n);
                }
                else { Object.Destroy(go); go = null; }
            }
            for (float t = 0f; t < 2.2f; t += Time.unscaledDeltaTime) yield return null;   // it is rolling when the light comes: clear of the walls by the stop
            yield return ui.Fade(0f, 0.6f);
            ui.SkipRequested = false;
            ui.SkipAllowed = true;
            StoryRules.SkipOffered = true;
            for (float t = 0f; t < 1.5f && !ui.SkipRequested; t += Time.deltaTime) yield return null;
            if (file != null && chat != null && chat.Length > 0 && !ui.SkipRequested)
            {
                bool over = false;
                var talk = StoryMissions.Run(Lines(file, chat, () => over = true));
                while (!over && !ui.SkipRequested) yield return null;
                if (!over) { StoryMissions.Stop(talk); StoryVoice.Stop(); }
            }
            for (float t = 0f; t < 4f && !ui.SkipRequested; t += Time.deltaTime) yield return null;   // a little more of the road
            ui.SkipAllowed = ui.SkipRequested = false;
            StoryRules.SkipOffered = false;
            yield return ui.Fade(1f, 0.6f);
            Vector3 at = StoryKit.Spot(to);
            if (go)
            {
                var vp = go.GetComponent<VehicleParts>();
                foreach (var n in with) if (n && vp) { vp.Leave(n.transform); n.transform.SetParent(null, true); n.enabled = true; StoryKit.Stand(n); }
                BusPassenger.Evict(go);
                Object.Destroy(go);
            }
            SaveGame.Place(p, at + Vector3.up * 0.1f, p.transform.eulerAngles.y);
            for (int i = 0; i < with.Length; i++)
                if (with[i]) with[i].Place(StoryKit.Spot(at, 1.4f + i * 1.1f), at - with[i].transform.position);
            if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SnapBehind();
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime) yield return null;
            yield return ui.Fade(0f, 0.6f);
        }

        static IEnumerator Lines(string file, string[] chat, System.Action over) { yield return StoryKit.Chat(file, chat); over(); }

        /// <summary>The free seat nearest to his.</summary>
        static void SeatBy(VehicleParts vp, PlayerController p, StoryNpc n)
        {
            if (!n || !vp || !vp.HasSetup) return;
            int his = vp.SeatOf(p.transform), best = -1;
            float bd = float.MaxValue;
            for (int i = 1; i < vp.SeatCount; i++)
            {
                if (!vp.IsFree(i)) continue;
                float d = his >= 0 ? (vp.SeatLocal(i) - vp.SeatLocal(his)).sqrMagnitude : i;
                if (d < bd) { bd = d; best = i; }
            }
            if (best < 1) return;
            n.Follow(null);
            n.enabled = false;
            vp.Sit(n.transform, n.rig, best);
        }

        static GameObject Make(Vector3 from, Vector3 to)
        {
            var tm = Object.FindAnyObjectByType<TrafficManager>();
            if (!tm || !tm.network || tm.network.roads == null) return null;
            var net = tm.network;
            if (!Nearest(net, from, out int r0, out int i0) || !Nearest(net, to, out int r1, out int i1)) return null;
            var steps = RoadPlanner.Plan(net, r0, i0, r1, i1);
            if (steps == null || steps.Count == 0) { Debug.LogWarning($"[Nainital] story bus: no way from {from:F0} to {to:F0}"); return null; }
            var lib = VehicleLibrary.Instance;
            var go = VehicleFactory.Create(CarType.Bus, Px.CarWhite, tm.material, true, "Story bus", lib ? lib.Pick(CarType.Bus, 0.3f) : -1);
            go.transform.SetParent(tm.transform, true);
            var t = go.AddComponent<TrafficCar>();
            t.type = CarType.Bus;
            t.cruise = 10f;
            t.Begin(net, r0, i0, steps[0].d);
            t.FollowRoute(steps, net.roads[r1].pts[i1]);
            return go;
        }

        /// <summary>The road point nearest to `p` on a road a bus fits on.</summary>
        static bool Nearest(RoadNetwork net, Vector3 p, out int road, out int idx)
        {
            road = idx = -1;
            float best = float.MaxValue;
            for (int r = 0; r < net.roads.Length; r++)
            {
                var q = net.roads[r];
                if (q.width < 4.5f || q.pts.Length < 3) continue;
                for (int i = 1; i < q.pts.Length - 1; i++)
                {
                    float dx = q.pts[i].x - p.x, dz = q.pts[i].z - p.z, d = dx * dx + dz * dz;
                    if (d < best) { best = d; road = r; idx = i; }
                }
            }
            return road >= 0;
        }
    }
}
