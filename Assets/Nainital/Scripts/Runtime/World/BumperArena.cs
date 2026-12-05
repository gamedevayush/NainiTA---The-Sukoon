using System;
using System.Collections;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// The bumping cars at Snow View's Adventure Park (the bible's 2.2 "Fun at Tower 360"; Chapter2.cs runs the first go
    /// as part of the mission, after that it is a ride for Rs 100 at the gap in the fence). The builder puts this at the
    /// arena's site (LandmarkBuilder.SnowViewPark.cs BumperCars: a steel floor 13 x 9 m, 0.16 m up, a red-and-yellow rail
    /// round it, a net under the tin roof); its local frame is the floor's. Six cars are made here at start. A go: one
    /// minute, the player in one, five others wandering and now and then going for him; the cars slide (little side
    /// grip), turn on the spot, and bounce off each other and off the rail. His hits - him driving into another car hard
    /// enough - are counted.
    /// </summary>
    public class BumperArena : Interactable
    {
        public static BumperArena Instance { get; private set; }
        /// <summary>The arena whose car the player sits in now (PlayerInteractor: E there gets him out).</summary>
        public static BumperArena Driving { get; private set; }

        /// <summary>Tests only (PlayTest.AutoRides): the player's car goes for the nearest other car by itself.</summary>
        public static bool TestAuto;

        public const int Fee = 100, Cars = 6;
        public const float Seconds = 60f;
        const float HalfL = 6.5f, HalfW = 4.5f, Floor = 0.16f, CarR = 0.95f, VMax = 3.4f, Accel = 3.2f;

        class Car
        {
            public Transform t, seat;
            public Vector2 p, v;            // floor metres (x, the floor's z), m/s
            public float yaw;               // degrees
            public bool player;
            public Vector2 aim;
            public float think;
            public float lastHit;
            public float back, backSteer;   // seconds left backing off after a knock (AI and the test autopilot), its twist
            public float stuck;             // seconds pushing at full throttle without moving
            public bool Driven => !player || TestAuto;
        }

        readonly Car[] cars = new Car[Cars];
        static readonly int[] Colours = { Pal.JacketRed, Pal.BoatBlue, Pal.BoatYellow, Pal.BoatGreen, Pal.SareePink, Pal.JacketBlue };
        static readonly Vector2[] Start0 =
        {
            new Vector2(-4.3f, -2.2f), new Vector2(0f, -2.4f), new Vector2(4.3f, -2.2f),
            new Vector2(-4.3f, 2.0f), new Vector2(4.3f, 2.0f), new Vector2(0f, 2.3f),
        };
        static readonly Color[] Paint = { new Color(0.8f, 0.08f, 0.07f), new Color(0.07f, 0.35f, 0.8f), new Color(0.95f, 0.7f, 0.07f), new Color(0.08f, 0.5f, 0.28f), new Color(0.85f, 0.25f, 0.5f), new Color(0.1f, 0.6f, 0.75f) };
        const int Mine = 5;   // by the gap in the rail

        public bool Running { get; private set; }
        public int Hits { get; private set; }
        float endsAt;
        bool quit;
        Vector3 gate;

        /// <summary>Outside the gap in the rail (the ride's counter; the mission's target for this part).</summary>
        public Vector3 Gate => gate;

        public override Vector3 Point => Driving == this ? transform.position : gate;
        public override string Prompt => Driving == this ? Loc.L("Bumping car se utro", "Get out of the bumping car") : Loc.F("Bumping car (Rs {0})", Fee);
        public override bool CanInteract(PlayerController p) => Driving == this || (!Running && !Busy());
        static bool Busy() { var mm = MissionManager.Instance; return mm && mm.Active != null; }

        protected override void OnEnable() { base.OnEnable(); Instance = this; }
        protected override void OnDisable() { base.OnDisable(); if (Instance == this) Instance = null; }

        void Start()
        {
            radius = 2.2f;
            Vector3 g = transform.TransformPoint(new Vector3(0f, 0f, HalfW + 1.4f));
            gate = Physics.Raycast(g + Vector3.up * 4f, Vector3.down, out var hit, 12f, ~((1 << 8) | (1 << 9) | (1 << 2)), QueryTriggerInteraction.Ignore) ? hit.point : g;
            var rng = new System.Random(5);
            for (int i = 0; i < Cars; i++)
            {
                cars[i] = MakeCar(i);
                cars[i].p = Start0[i];
                cars[i].yaw = (float)rng.NextDouble() * 360f;
                Pose(cars[i]);
            }
        }

        public override void Interact(PlayerController p)
        {
            if (Driving == this) { quit = true; return; }
            if (!KartTrack.Open) { GameEvents.ShowToast(Loc.L("Adventure Park band hai (10 AM - 7 PM)", "The Adventure Park is closed (10 AM - 7 PM)"), 3f); return; }
            if (!GameState.TrySpend(Fee)) { GameEvents.ShowToast(Loc.F("Bumping car ke liye Rs {0} chahiye", Fee), 2.5f); return; }
            StartCoroutine(Run((hits, ok) => { if (ok) GameEvents.ShowToast(Loc.F("Bumping car khatam - {0} takkar!", hits), 3f); }));
        }

        /// <summary>One minute in a car: done(hits, finished); finished false = he got out early or was taken out.</summary>
        public IEnumerator Run(Action<int, bool> done)
        {
            var p = PlayerController.Instance;
            if (!p || Running || p.CurrentMode != PlayerController.Mode.Normal) { done?.Invoke(0, false); yield break; }
            quit = false;
            Hits = 0;
            foreach (var c in cars) { c.player = false; c.v = Vector2.zero; c.think = 0f; }
            var me = cars[Mine];
            me.player = true;
            me.p = Start0[Mine]; me.yaw = 180f;   // facing into the floor from the gap
            Pose(me);
            Driving = this;
            p.EnterMount(me.seat, me.t);
            RideModel.Hold(p, me.t, new Vector3(0.18f, 0.8f, -0.04f), new Vector3(0.14f, 0.43f, 0.2f));
            if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.seeThrough = true;
            Running = true;
            endsAt = Time.time + Seconds;
            StoryUI.Ensure().Place(Loc.L("Takkar maaro!", "Bump them!"), 1.2f);
            while (!quit && Time.time < endsAt)
            {
                if (p.CurrentMode != PlayerController.Mode.Mount || Driving != this) quit = true;
                yield return null;
            }
            bool ok = !quit;
            Leave(p);
            done?.Invoke(Hits, ok);
        }

        public void Abort() { if (Running) { quit = true; Leave(PlayerController.Instance); } }
        public void ForceExit() => Abort();

        void Leave(PlayerController p)
        {
            if (Driving == this)
            {
                Driving = null;
                if (p && p.CurrentMode == PlayerController.Mode.Mount) p.ExitMount(gate + Vector3.up * 0.2f);
            }
            Running = false;
            foreach (var c in cars) { c.player = false; c.v = Vector2.zero; }
        }

        public string Status => Running ? Loc.L($"Takkar: {Hits}   {Mathf.CeilToInt(Mathf.Max(0f, endsAt - Time.time))} s bache", $"Bumps: {Hits}   {Mathf.CeilToInt(Mathf.Max(0f, endsAt - Time.time))} s left") : "";
        public float Progress01 => Running ? Mathf.Clamp01(1f - (endsAt - Time.time) / Seconds) : 0f;

        // ------------------------------------------------------------------ the floor
        void Update()
        {
            if (!Running) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            var me = cars[Mine];
            foreach (var c in cars)
            {
                float throttle, steer;
                // after a knock (or stuck in a pile-up) the others back out with a twist, then pick a new aim: hit, back
                // off, go again - without it all six piled onto the player and pushed there, and no bump ever counted
                if (c.Driven && c.back > 0f) { c.back -= dt; throttle = -0.8f; steer = c.backSteer; }
                else if (c.player && TestAuto) Chase(c, out throttle, out steer);
                else if (c.player) { Vector2 mv = GameInput.UiBlocking ? Vector2.zero : GameInput.Move; throttle = mv.y; steer = mv.x; }
                else Wander(c, me, dt, out throttle, out steer);
                if (c.Driven && c.back <= 0f)
                {
                    c.stuck = throttle > 0.5f && c.v.sqrMagnitude < 0.16f ? c.stuck + dt : 0f;
                    if (c.stuck > 0.7f) BackOff(c);
                }
                // turns on the spot; pushes along its facing; the side slips (little grip), so it slides after a knock
                c.yaw += steer * 120f * dt;
                Vector2 f = Fwd(c), side = new Vector2(f.y, -f.x);
                c.v += f * throttle * Accel * dt;
                float vf = Vector2.Dot(c.v, f), vs = Vector2.Dot(c.v, side);
                vs *= Mathf.Exp(-2.5f * dt);
                if (Mathf.Abs(throttle) < 0.05f) vf *= Mathf.Exp(-0.8f * dt);
                vf = Mathf.Clamp(vf, -VMax * 0.6f, VMax);
                c.v = f * vf + side * vs;
                c.p += c.v * dt;
            }
            for (int i = 0; i < Cars; i++)
                for (int j = i + 1; j < Cars; j++) Bump(cars[i], cars[j]);
            foreach (var c in cars) { Rail(c); Pose(c); }
        }

        static Vector2 Fwd(Car c) { float r = c.yaw * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(r), Mathf.Cos(r)); }

        static void BackOff(Car c)
        {
            c.back = UnityEngine.Random.Range(0.45f, 0.8f);
            c.backSteer = UnityEngine.Random.value < 0.5f ? -0.8f : 0.8f;
            c.stuck = 0f;
            c.think = 0f;   // a new aim once backed out
        }

        /// <summary>TestAuto: full throttle at the nearest other car.</summary>
        void Chase(Car me, out float throttle, out float steer)
        {
            Car best = null;
            foreach (var c in cars) if (c != me && (best == null || (c.p - me.p).sqrMagnitude < (best.p - me.p).sqrMagnitude)) best = c;
            Vector2 to = best != null ? best.p - me.p : -me.p;
            float err = Mathf.DeltaAngle(me.yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg);
            steer = Mathf.Clamp(err / 30f, -1f, 1f);
            throttle = Mathf.Abs(err) < 60f ? 1f : 0.3f;
        }

        /// <summary>The others: drive to a point on the floor, a new one every few seconds or once there; one in three
        /// goes for the player instead.</summary>
        static void Wander(Car c, Car me, float dt, out float throttle, out float steer)
        {
            c.think -= dt;
            if (c.think <= 0f || (c.aim - c.p).sqrMagnitude < 1.5f)
            {
                c.think = UnityEngine.Random.Range(2f, 4f);
                c.aim = UnityEngine.Random.value < 0.35f ? me.p : new Vector2(UnityEngine.Random.Range(-HalfL + 1.5f, HalfL - 1.5f), UnityEngine.Random.Range(-HalfW + 1.5f, HalfW - 1.5f));
            }
            Vector2 to = c.aim - c.p;
            float want = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, err = Mathf.DeltaAngle(c.yaw, want);
            steer = Mathf.Clamp(err / 40f, -1f, 1f);
            throttle = Mathf.Abs(err) < 70f ? 0.85f : 0.2f;
        }

        void Bump(Car a, Car b)
        {
            Vector2 d = b.p - a.p;
            float dist = d.magnitude;
            if (dist >= 2f * CarR || dist < 1e-4f) return;
            Vector2 n = d / dist;
            float push = (2f * CarR - dist) * 0.5f;
            a.p -= n * push; b.p += n * push;
            float closing = Vector2.Dot(a.v - b.v, n);
            if (closing <= 0f) return;
            // his hit: he drove into the other one (his speed towards it is read BEFORE the bounce: after it a full-speed
            // knock on a car standing still leaves him an eighth of it, and almost no hit counted - 4 Dec play test)
            Car mine = a.player ? a : b.player ? b : null;
            if (mine != null && Time.time - mine.lastHit > 0.6f && closing > 1.1f && Vector2.Dot(mine.v, mine == a ? n : -n) > 0.8f)
            {
                mine.lastHit = Time.time;
                Hits++;
            }
            // rubber rings: a bounce (restitution 0.75), a spin for the one hit off-centre
            float j = closing * (1f + 0.75f) * 0.5f;
            a.v -= n * j; b.v += n * j;
            b.yaw += Vector2.SignedAngle(Fwd(b), n) * 0.15f;
            if (closing > 0.6f)
            {
                Thud((a.t.position + b.t.position) * 0.5f, closing);
                if (a.Driven) BackOff(a);
                if (b.Driven) BackOff(b);
            }
        }

        void Rail(Car c)
        {
            float lx = HalfL - CarR, lz = HalfW - CarR;
            bool hit = false;
            if (c.p.x > lx) { c.p.x = lx; if (c.v.x > 0f) { hit |= c.v.x > 0.8f; c.v.x = -c.v.x * 0.5f; } }
            else if (c.p.x < -lx) { c.p.x = -lx; if (c.v.x < 0f) { hit |= c.v.x < -0.8f; c.v.x = -c.v.x * 0.5f; } }
            if (c.p.y > lz) { c.p.y = lz; if (c.v.y > 0f) { hit |= c.v.y > 0.8f; c.v.y = -c.v.y * 0.5f; } }
            else if (c.p.y < -lz) { c.p.y = -lz; if (c.v.y < 0f) { hit |= c.v.y < -0.8f; c.v.y = -c.v.y * 0.5f; } }
            if (hit) Thud(c.t.position, c.v.magnitude + 1f);
        }

        void Pose(Car c)
        {
            c.t.position = transform.TransformPoint(new Vector3(c.p.x, Floor, c.p.y));
            c.t.rotation = transform.rotation * Quaternion.Euler(0f, c.yaw, 0f);
        }

        Car MakeCar(int i)
        {
            var c = new Car();
            c.t = new GameObject("Bumping car " + (i + 1)).transform;
            c.t.SetParent(transform, false);
            var model = RideModel.Make("bumpcar", c.t, Paint[i]);
            var mb = new MeshBuilder();
            Vector2 body = Atlas.SolidUV(Colours[i]), dark = Atlas.SolidUV(Pal.IronBlack), steel = Atlas.SolidUV(Pal.StoneGrey);
            mb.Cylinder(Vector3.zero, 0.95f, 0.95f, 0.3f, 16, dark, true);                       // the rubber ring
            mb.Box(new Vector3(0f, 0.45f, 0.05f), new Vector3(1.2f, 0.45f, 1.5f), body);         // the tub
            mb.Box(new Vector3(0f, 0.8f, -0.45f), new Vector3(1.1f, 0.55f, 0.2f), body);         // the back
            mb.Box(new Vector3(0f, 0.55f, -0.05f), new Vector3(0.6f, 0.08f, 0.5f), dark);        // the seat
            mb.Limb(new Vector3(0f, 0.6f, 0.5f), new Vector3(0f, 0.85f, 0.32f), 0.025f, 0.025f, 4, steel, false);   // the column
            mb.Limb(new Vector3(-0.17f, 0.86f, 0.31f), new Vector3(0.17f, 0.86f, 0.31f), 0.03f, 0.03f, 5, dark, true);
            mb.Limb(new Vector3(0f, 1.0f, -0.55f), new Vector3(0f, 3.4f, -0.55f), 0.025f, 0.025f, 4, dark, false);   // the pole to the net
            var go = new GameObject("Body");
            go.transform.SetParent(c.t, false);
            go.SetActive(!model);   // the old boxes, if the model is missing
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("Bumping car");
            go.AddComponent<MeshRenderer>().sharedMaterial = GameAssets.AtlasMaterial;
            c.seat = new GameObject("Seat").transform;
            c.seat.SetParent(c.t, false);
            c.seat.localPosition = new Vector3(0f, 0.53f + RideModel.Root, -0.3f);
            if (i != Mine) RideModel.Passenger(c.t, c.seat.localPosition, Quaternion.identity, i + 30);   // someone in every other car (owner, 5 Dec 2026)
            return c;
        }

        static void Thud(Vector3 at, float speed)
        {
            var am = AudioManager.Instance;
            if (am) am.PlayAt(am.Clip("kick_1"), at + Vector3.up * 0.4f, Mathf.Clamp01(speed / 3f) * 0.7f, UnityEngine.Random.Range(0.7f, 0.9f), 35f);
        }
    }
}
