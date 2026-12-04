using System.Collections;
using System.Linq;
using UnityEngine;

namespace Nainital
{
    /// <summary>The ropeway stations' ENTRY (owner, 5 Dec 2026: "ropeway se jaa kyun nhi paare", "gondola ride bhi krdo"): E at the
    /// door takes you up to the platform, E at the stairs' head takes you out again; whoever arrives is let out at the door.
    /// Made by the cabin when the scene loads; the station's frame comes from the cabins' doors (RopewayStation.cs: the doors
    /// at z 1 on the deck, the ENTRY at z -9, +z toward the other station).</summary>
    public class RopewayGate : Interactable
    {
        const float Deck = 4.3f, Back = -9f;
        static readonly RopewayGate[] gates = new RopewayGate[4];   // low out, low up, high out, high up
        static bool busy;

        bool up;            // on the platform
        Vector3 to;
        float yaw;

        public static void Make()
        {
            var c = FindObjectsByType<RopewayRide>(FindObjectsSortMode.None).OrderBy(r => r.index).ToArray();
            if (gates[0] || c.Length < 2 || c[0].doorLow == Vector3.zero) return;
            Vector3 low = (c[0].doorLow + c[1].doorLow) * 0.5f, high = (c[0].doorHigh + c[1].doorHigh) * 0.5f;
            Station(0, low, high - low);
            Station(2, high, low - high);
        }

        static void Station(int i, Vector3 doors, Vector3 ahead)
        {
            ahead.y = 0f;
            var q = Quaternion.LookRotation(ahead.normalized);
            Vector3 o = doors - q * Vector3.forward + Vector3.down * (Deck + 0.05f);
            Vector3 outside = o + q * new Vector3(0f, 0f, Back - 2.2f), deck = o + q * new Vector3(0f, Deck + 0.1f, 3.1f), stairs = o + q * new Vector3(4.4f, Deck + 0.1f, 0.4f);
            if (Physics.Raycast(outside + Vector3.up * 2.2f, Vector3.down, out var hit, 12f, ~((1 << 8) | (1 << 9) | (1 << 2)), QueryTriggerInteraction.Ignore)) outside = hit.point;
            gates[i] = One(i, outside, deck, q.eulerAngles.y, false);
            gates[i + 1] = One(i + 1, stairs, outside, q.eulerAngles.y + 180f, true);
        }

        static RopewayGate One(int i, Vector3 at, Vector3 to, float yaw, bool up)
        {
            var g = new GameObject("Ropeway gate " + i).AddComponent<RopewayGate>();
            g.transform.position = at;
            g.to = to; g.yaw = yaw; g.up = up;
            g.radius = up ? 1.8f : 3.2f;
            return g;
        }

        public override string Prompt => up ? Loc.L("Station se bahar jao", "Leave the station") : Loc.L("Ropeway station mein jao", "Go up to the ropeway");
        public override bool CanInteract(PlayerController p) => !busy && p.CurrentMode == PlayerController.Mode.Normal;
        public override void Interact(PlayerController p) => StartCoroutine(Go(p));

        /// <summary>Out at the door of the station (arrived by cabin).</summary>
        public static void Out(PlayerController p, bool top)
        {
            var g = gates[top ? 3 : 1];
            if (g) g.StartCoroutine(g.Go(p));
        }

        IEnumerator Go(PlayerController p)
        {
            if (busy) yield break;
            busy = true;
            var ui = StoryUI.Ensure();
            yield return ui.Fade(1f, 0.25f);
            if (p && p.CurrentMode == PlayerController.Mode.Normal)
            {
                SaveGame.Place(p, to + Vector3.up * 0.1f, yaw);
                if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SnapBehind();
                if (!up) GameEvents.ShowToast(Loc.L("Cabin aate hi uske paas E dabao", "When the cabin is in, press E beside it"), 3.5f);
            }
            yield return ui.Fade(0f, 0.35f);
            busy = false;
        }

        protected override void OnDisable() { base.OnDisable(); busy = false; }
    }
}
