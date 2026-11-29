using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Riding a bus as a passenger (owner, 22 Nov 2026: "bus me as passenger bethne ka bhi rkho"): E at its door - a moving
    /// traffic bus pulls up for him first - he walks up, climbs in and sits on a free passenger seat of the setup; the bus
    /// goes on along its way (TrafficCar drives it), the camera on the bus. E again: off at the door when it stands, a jump
    /// as a ragdoll when it moves (PlayerController.BailOut: "speed me kisi bhi vehicle se exit ... ragdoll").
    /// On every traffic bus (TrafficManager) and the bus of TrafficBusTest. The driver's way in stays TrafficCarEntry's.
    /// </summary>
    public class BusPassenger : Interactable
    {
        public static BusPassenger Riding { get; private set; }

        /// <summary>The player rides in `go` (nobody may destroy it under him: TrafficManager, TrafficCar.Leave).</summary>
        public static bool Carries(GameObject go) => Riding && go && Riding.gameObject == go;

        /// <summary>Off `go` at once if he rides in it (it is about to go away).</summary>
        public static void Evict(GameObject go) { if (Carries(go)) Riding.ForceExit(); }

        VehicleParts vp;
        Rigidbody rb;
        TrafficCar traffic;
        PlayerController rider, asker;
        int seat = -1;
        float waitT = -1f;
        // the fare (owner, 29 Nov 2026: "bus ka kiraya basic sa hoga..Kilometre ke hisaab se..jahan se li or jahan tk
        // gya"): Rs 10 + Rs 3 a km of the way ridden, paid as he gets off (what he has, at most)
        float ridden;
        Vector3 lastPos;
        public const int FareBase = 10, FarePerKm = 3;
        public static int FareFor(float metres) => Mathf.Max(FareBase, Mathf.RoundToInt(FareBase + FarePerKm * metres / 1000f));

        void Awake()
        {
            vp = GetComponent<VehicleParts>();
            rb = GetComponent<Rigidbody>();
            traffic = GetComponent<TrafficCar>();
            radius = 3f;
        }

        float Speed => rb ? new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude : 0f;
        bool Waiting => waitT >= 0f;

        public override string Prompt => rider ? "Bus se utro" : Waiting ? "Bus ruk rahi hai..." : "Bus mein sawari karo";

        /// <summary>The passenger door: the way in of the first passenger seat (the setup's), else the bus's left side ahead
        /// of the middle (Indian buses: the door on the left, the driver on the right).</summary>
        public override Vector3 Point
        {
            get
            {
                if (!vp) vp = GetComponent<VehicleParts>();
                if (vp && vp.HasSetup && vp.SeatCount > 1) return vp.EntryWorld(1);
                var info = GetComponent<VehicleInfo>();
                float w = info ? info.width : 2.4f, l = info ? info.length : 9.6f;
                return transform.TransformPoint(new Vector3(-(w * 0.5f + 0.3f), 0.5f, l * 0.25f));
            }
        }

        public override bool CanInteract(PlayerController p) =>
            !rider && !Riding && !Waiting && CarController.Driving == null && vp && vp.HasSetup && (!traffic || !traffic.Wrecked) && vp.FreePassengerSeat() >= 0;

        public override void Interact(PlayerController p)
        {
            if (!p || p.Boarding || p.Ragdolled) return;
            if (rider == p) { GetOff(); return; }
            if (!CanInteract(p)) return;
            if (Speed > 0.6f && traffic)
            {
                // moving: the driver pulls up for him, then he climbs in (Update)
                traffic.StopForBoarding(14f);
                asker = p;
                waitT = 0f;
                GameEvents.ShowToast("Bus ruk rahi hai... phir chadhoge", 2f);
                return;
            }
            Board(p);
        }

        void Update()
        {
            if (Waiting)
            {
                waitT += Time.deltaTime;
                if (!asker || waitT > 14f || (asker.transform.position - Point).sqrMagnitude > 14f * 14f) waitT = -1f;   // he walked off / it never stopped
                else if (Speed < 0.4f) { waitT = -1f; Board(asker); }
            }
            if (rider)
            {
                Vector3 d = transform.position - lastPos; d.y = 0f;
                if (d.magnitude < 50f) ridden += d.magnitude;   // (not a teleport)
                lastPos = transform.position;
            }
            // gone another way (died, the menu, the police): the seat is free again
            if (rider && rider.CurrentMode != PlayerController.Mode.Mount && !rider.Boarding) Release();
        }

        void Board(PlayerController p)
        {
            int s = vp.FreePassengerSeat();
            if (s < 0) { GameEvents.ShowToast("Bus bhari hai", 1.6f); return; }
            seat = s;
            rider = p;
            Riding = this;
            ridden = 0f; lastPos = transform.position;
            if (traffic) traffic.StopForBoarding(4f);   // it waits while he climbs in
            p.BoardPassenger(vp, seat);
            BusRadio.On(gameObject);   // its radio: the player's own bus.mp3
            BusDecor.On(gameObject);   // and its inside dressed: LED strips, garland, fringe
            GameEvents.ShowToast("Sawari: E - utro (chalti bus se kooda to chot lagegi)", 3f);
        }

        /// <summary>The back-most free seat on the left (the door's side; the driver sits on the right), the window one of
        /// its row: where the owner asked to sit (23 Nov 2026: "mujhe left side bethaao peeche"). -1: none.</summary>
        public int BackLeftSeat()
        {
            if (!vp || !vp.HasSetup) return -1;
            float driverX = vp.SeatLocal(0).x;
            int best = -1;
            float bs = float.MaxValue;
            for (int i = 1; i < vp.SeatCount; i++)
            {
                if (!vp.IsFree(i)) continue;
                Vector3 s = vp.SeatLocal(i);
                if (Mathf.Abs(s.x) < 0.2f || Mathf.Sign(s.x) == Mathf.Sign(driverX)) continue;
                float score = s.z - Mathf.Abs(s.x) * 0.05f;
                if (score < bs) { bs = score; best = i; }
            }
            return best;
        }

        /// <summary>The free window seat on the left (the door's side) in row `rowFromBack` (0 = the last row); -1: none.</summary>
        public int LeftSeatInRow(int rowFromBack)
        {
            if (!vp || !vp.HasSetup) return -1;
            float driverX = vp.SeatLocal(0).x;
            int best = -1;
            float bx = -1f;
            for (int i = 1; i < vp.SeatCount; i++)
            {
                if (!vp.IsFree(i) || vp.RowFromBack(i) != rowFromBack) continue;
                Vector3 s = vp.SeatLocal(i);
                if (Mathf.Abs(s.x) < 0.2f || Mathf.Sign(s.x) == Mathf.Sign(driverX)) continue;
                if (Mathf.Abs(s.x) > bx) { bx = Mathf.Abs(s.x); best = i; }
            }
            return best;
        }

        /// <summary>Straight onto a passenger seat, no walk (TrafficBusTest, BusTour start with him aboard). row >= 0: the left
        /// window seat of that row from the back (owner, 23 Nov 2026: "mujhe second last rkhna" = row 1), else the back-most
        /// on the left.</summary>
        public bool SeatNow(PlayerController p, int row = -1)
        {
            if (!p || !vp || !vp.HasSetup || Riding) return false;
            int s = row >= 0 ? LeftSeatInRow(row) : BackLeftSeat();
            if (s < 0) s = vp.FreePassengerSeat();
            if (s < 0) return false;
            seat = s;
            rider = p;
            Riding = this;
            ridden = 0f; lastPos = transform.position;
            p.SitPassenger(vp, seat);
            BusRadio.On(gameObject);
            BusDecor.On(gameObject);
            return true;
        }

        void GetOff()
        {
            var p = rider;
            Vector3 at = vp.WayOut(seat, out _) + Vector3.up * 0.1f;
            Vector3 v = rb ? rb.linearVelocity : Vector3.zero;
            Release();
            if (new Vector3(v.x, 0f, v.z).magnitude > PlayerController.BailSpeed) p.BailOut(at, v, at - transform.position);
            else
            {
                if (traffic) traffic.StopForBoarding(3f);   // it waits while he steps down
                p.AlightPassenger(vp, at);
            }
        }

        /// <summary>Off at once (he died, the police took him, the bus is going away).</summary>
        public void ForceExit()
        {
            var p = rider;
            if (!p) return;
            Vector3 at = vp ? vp.WayOut(seat, out _) : transform.position - transform.right * 2f;
            Release();
            if (vp) vp.Leave(p.transform);
            p.ExitMount(at + Vector3.up * 0.1f);
        }

        void Release()
        {
            if (rider && ridden > 40f)
            {
                int fare = Mathf.Min(FareFor(ridden), GameState.Money);
                if (fare > 0 && GameState.TrySpend(fare))
                    GameEvents.ShowToast(Loc.L($"Bus ka kiraya: Rs {fare} ({ridden / 1000f:F1} km)", $"Bus fare: Rs {fare} ({ridden / 1000f:F1} km)"), 2.5f);
            }
            ridden = 0f;
            rider = null;
            seat = -1;
            if (Riding == this) Riding = null;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Riding == this) Riding = null;
        }
    }
}
