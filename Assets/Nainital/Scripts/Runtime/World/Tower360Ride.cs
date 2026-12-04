using UnityEngine;

namespace Nainital
{
    /// <summary>Snow View's "360" tower ride: the ring of seats waits at the foot, climbs the mast turning slowly all the way
    /// round, holds at the top for the view, and comes down. Since 5 Dec 2026 you ride it (owner: "saare me jhoolna enable
    /// kro"): E at the ring, Rs 200, the seat nearest to you. With you near it comes down and waits.</summary>
    public class Tower360Ride : Interactable
    {
        public static Tower360Ride Riding { get; private set; }

        public float bottom = 0.6f, top = 30f, cycle = 100f, turn = 36f;   // metres; (cycle: before 5 Dec); seconds per full turn
        public float offset;
        const int Fee = 200, Seats = 12;
        const float UpTime = 24f, HoldTime = 14f, DownTime = 18f, IdleWait = 15f, RingDrop = 0.55f;

        enum Phase { Down, Up, Hold, Fall }
        Phase phase;
        float t, spin, from = 1f;
        Vector3 home;
        Transform seat;
        PlayerController rider;
        Vector3 boardedAt;

        void Start()
        {
            home = transform.localPosition;
            radius = 5f;
            t = -offset;
            var ring = RideModel.Make("ring360", transform);
            if (ring)
            {
                foreach (var r in GetComponentsInChildren<Renderer>(true)) if (!r.transform.IsChildOf(ring.transform)) r.enabled = false;
                ring.transform.localPosition = Vector3.down * RingDrop;
            }
            seat = new GameObject("Seat").transform;
            seat.SetParent(transform, false);
            if (ring) foreach (int k in Taken) RideModel.Passenger(transform, SeatAt(k), Quaternion.Euler(0f, k * 360f / Seats, 0f), k + 10);
        }

        static readonly int[] Taken = { 1, 2, 5, 8, 9 };   // the seats the others sit in
        static Vector3 SeatAt(int k) => Quaternion.Euler(0f, k * 360f / Seats, 0f) * new Vector3(0f, 0.58f + RideModel.Root - RingDrop, 2.42f);

        Vector3 Foot => transform.parent ? transform.parent.TransformPoint(home) : home;
        public override Vector3 Point => Foot;
        public override string Prompt => rider ? Loc.L("Jhoole se utro", "Get off the ride") : Loc.F("Tower 360 pe baitho (Rs {0})", Fee);
        public override bool CanInteract(PlayerController p) => rider ? rider == p : phase == Phase.Down;

        public override void Interact(PlayerController p)
        {
            if (rider)
            {
                if (phase == Phase.Down) Leave();
                else GameEvents.ShowToast(Loc.L("Neeche aane do, phir utarna", "Wait till it is down"), 2f);
                return;
            }
            if (RideModel.Busy) { GameEvents.ShowToast(Loc.L("Pehle mission poora karo", "Finish the mission first"), 2.5f); return; }
            if (!GameState.TrySpend(Fee)) { GameEvents.ShowToast(Loc.F("Ticket ke liye Rs {0} chahiye", Fee), 2.5f); return; }
            boardedAt = p.transform.position;
            Vector3 l = transform.InverseTransformPoint(p.transform.position);
            float a = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, best = 999f;
            int at = 0;
            for (int k = 0; k < Seats; k++)
            {
                float d = Mathf.Abs(Mathf.DeltaAngle(a, k * 360f / Seats));
                // a free seat with nobody between him and the camera (it looks from the seat before)
                if (d < best && System.Array.IndexOf(Taken, k) < 0 && System.Array.IndexOf(Taken, (k + Seats - 1) % Seats) < 0) { best = d; at = k; }
            }
            seat.localRotation = Quaternion.Euler(0f, at * 360f / Seats, 0f);
            seat.localPosition = SeatAt(at);
            rider = p;
            Riding = this;
            t = IdleWait - 3f;   // a moment to settle in
            p.EnterMount(seat, seat);
            if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SetOverride(seat, 6f, 9f, 72f);
            if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.seeThrough = true;   // beside the ring: him, the others and the valley
            GameEvents.ShowToast(Loc.L("Kas ke baitho - poora Nainital dikhega!", "Hold tight - all of Nainital from up there!"), 3f);
        }

        void Leave()
        {
            var r = rider;
            rider = null; Riding = null;
            if (r) r.ExitMount(boardedAt + Vector3.up * 0.1f);
        }

        void Update()
        {
            if (rider && rider.CurrentMode != PlayerController.Mode.Mount) { rider = null; Riding = null; }   // knocked out, the menu
            float dt = Time.deltaTime, near = rider ? 999f : RideModel.PlayerDistance(Foot);
            t += dt;
            float h = 0f;
            switch (phase)
            {
                case Phase.Down:
                    if (!rider && near < 14f) t = Mathf.Min(t, IdleWait - 4f);   // he is at it: it waits for him
                    if (t >= IdleWait) Go(Phase.Up);
                    break;
                case Phase.Up:
                    h = Mathf.SmoothStep(0f, 1f, t / UpTime);
                    if (near < 30f) { from = h; Go(Phase.Fall); }
                    else if (t >= UpTime) Go(Phase.Hold);
                    break;
                case Phase.Hold:
                    h = 1f;
                    if (t >= HoldTime || near < 30f) { from = 1f; Go(Phase.Fall); }
                    break;
                case Phase.Fall:
                    if (near < 30f) t += dt * 2f;   // called down
                    h = from * (1f - Mathf.SmoothStep(0f, 1f, t / DownTime));
                    if (t >= DownTime) { h = 0f; Go(Phase.Down); if (rider) { Place(0f); Leave(); GameEvents.ShowToast(Loc.L("Maza aaya?", "Enjoyed it?"), 2f); } }
                    break;
            }
            if (phase != Phase.Down) spin = Mathf.Repeat(spin + dt * 360f / turn, 360f);
            Place(h);
        }

        void Go(Phase p) { phase = p; t = 0f; }

        void Place(float h)
        {
            transform.localPosition = home + Vector3.up * Mathf.Lerp(bottom, top, h);
            transform.localRotation = Quaternion.Euler(0f, spin, 0f);
        }
    }
}
