using System;
using System.Collections;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// The go-kart track at Snow View's Adventure Park (the bible's 2.2 "Fun at Tower 360": a race of laps against the
    /// clock; Chapter2.cs runs it as a mission, after that it is a ride for Rs 150 at the counter). The builder puts this
    /// at the track's site (LandmarkBuilder.SnowViewPark.cs GoKartTrack: the concrete yard 30 x 17 m, tyre walls round it,
    /// an island of tyres down the middle); its local frame is the yard's: x along it, z across, y = 0 the concrete.
    /// Four karts are made here at start and wait on the grid. A race: the player in one (Mode.Mount, the car's pedals on
    /// the phone), three others driven round the island at their own pace, 4 laps; arcade driving on the flat yard (no
    /// rigid bodies): a kart corners only as hard as its grip allows (it slides and scrubs speed past it), the tyres push
    /// it back and take the speed it hit them with, karts push each other apart.
    /// </summary>
    public class KartTrack : Interactable
    {
        public static KartTrack Instance { get; private set; }
        /// <summary>The track whose kart the player sits in now (PlayerInteractor: E there leaves the race).</summary>
        public static KartTrack Driving { get; private set; }

        /// <summary>Tests only (PlayTest.AutoRides): the player's kart drives itself on the racing line like the others.</summary>
        public static bool TestAuto;

        public const int Fee = 150, Laps = 4, Karts = 4;
        public const float OpenFrom = 10f, OpenTo = 19f;   // the Adventure Park's hours (game hours)

        // the yard (GoKartTrack): half length / width, the tyre wall's inner face from the edge, the island
        const float HalfL = 15f, HalfW = 8.5f, WallIn = 0.84f, IslandX = 8f, IslandR = 0.34f, EndZ = 1.54f;
        const float Lane = 4f, KartR = 0.72f, Grip = 9f;   // the racing line's offset from the island; grip in m/s^2
        static readonly float Lp = 4f * IslandX + 2f * Mathf.PI * Lane;   // one lap along the line (~57 m)
        const float LineS = 6.25f;                                          // the chequered line (x -1.75 on the top straight)

        class Kart
        {
            public Transform t, seat;
            public Vector2 p;               // yard metres: x along, y = the yard's z
            public float yaw, v;            // degrees (0 = +z), m/s along its facing (back: < 0)
            public float prog, sPrev;       // metres along the line, unwrapped
            public bool player, done;
            public float vmax, vCorner, lane;
            public int place;
            public AudioSource engine;
        }

        readonly Kart[] karts = new Kart[Karts];
        static readonly Vector2[] Grid = { new Vector2(-5f, 6.3f), new Vector2(-7.2f, 6.3f), new Vector2(-5f, 4.5f), new Vector2(-7.2f, 4.5f) };
        static readonly int[] Colours = { Pal.BoatGreen, Pal.BoatBlue, Pal.JacketRed, Pal.BoatYellow };
        static readonly Color[] Paint = { new Color(0.05f, 0.4f, 0.22f), new Color(0.06f, 0.42f, 0.8f), new Color(0.78f, 0.08f, 0.06f), new Color(0.93f, 0.66f, 0.06f) };
        const int Mine = 3;   // the player starts at the back of the grid

        public enum State { Idle, Countdown, Racing, Finished }
        public State Now { get; private set; }
        public int Place { get; private set; }
        public float RaceTime { get; private set; }
        float startAt;
        int finished;
        bool quit;
        Vector3 counter;

        /// <summary>Where the attendant's counter is (outside the tyres by the board; the mission's giver).</summary>
        public Vector3 Counter => counter;

        public override Vector3 Point => Driving == this ? transform.position : counter;
        public override string Prompt => Driving == this ? Loc.L("Race chhodo", "Leave the race") : Loc.F("Go-kart race (Rs {0})", Fee);
        public override bool CanInteract(PlayerController p) => Driving == this || (Now == State.Idle && !Busy());

        static bool Busy() { var mm = MissionManager.Instance; return mm && mm.Active != null; }
        public static bool Open { get { float h = TownClock.Hour; return h >= OpenFrom && h < OpenTo; } }

        protected override void OnEnable() { base.OnEnable(); Instance = this; }
        protected override void OnDisable() { base.OnDisable(); if (Instance == this) Instance = null; }

        void Start()
        {
            radius = 2.2f;
            Vector3 c = transform.TransformPoint(new Vector3(-4f, 0f, HalfW + 1.2f));
            counter = Physics.Raycast(c + Vector3.up * 4f, Vector3.down, out var hit, 12f, ~((1 << 8) | (1 << 9) | (1 << 2)), QueryTriggerInteraction.Ignore) ? hit.point : c;
            for (int i = 0; i < Karts; i++) karts[i] = MakeKart(i);
            ResetGrid();
        }

        // ------------------------------------------------------------------ the race
        public override void Interact(PlayerController p)
        {
            if (Driving == this) { quit = true; return; }
            if (!Open) { GameEvents.ShowToast(Loc.L("Adventure Park band hai (10 AM - 7 PM)", "The Adventure Park is closed (10 AM - 7 PM)"), 3f); return; }
            if (!GameState.TrySpend(Fee)) { GameEvents.ShowToast(Loc.F("Race ke liye Rs {0} chahiye", Fee), 2.5f); return; }
            StartCoroutine(Run((place, t, ok) =>
            {
                if (!ok) return;
                int prize = place == 1 ? 200 : place == 2 ? 100 : 0;
                if (prize > 0) GameState.AddMoney(prize);
                GameEvents.ShowToast(prize > 0 ? Loc.F("Number {0}! Inaam Rs {1}", place, prize) : Loc.F("Number {0} - agli baar!", place), 3f);
            }));
        }

        /// <summary>One race with the player in a kart: the countdown, 4 laps, his place. done(place, seconds, finished):
        /// finished false = he left it (E, the menu, knocked out).</summary>
        public IEnumerator Run(Action<int, float, bool> done)
        {
            var p = PlayerController.Instance;
            if (!p || Now != State.Idle || p.CurrentMode != PlayerController.Mode.Normal) { done?.Invoke(0, 0f, false); yield break; }
            quit = false;
            ResetGrid();
            var me = karts[Mine];
            me.player = true;
            Driving = this;
            p.EnterMount(me.seat, me.t);
            RideModel.Hold(p, me.t, new Vector3(0.17f, 0.58f, 0.12f), new Vector3(0.2f, 0.2f, 0.5f));
            Engines(true);
            Now = State.Countdown;
            var ui = StoryUI.Ensure();
            for (int n = 3; n >= 1 && !quit; n--)
            {
                ui.Place(n.ToString(), 0.8f);
                Beep(1f);
                for (float w = 0f; w < 1f && !quit; w += Time.deltaTime) yield return null;
            }
            if (!quit) { ui.Place(Loc.L("CHALO!", "GO!"), 0.9f); Beep(1.6f); }
            Now = State.Racing;
            startAt = Time.time;
            while (!quit && !me.done)
            {
                if (p.CurrentMode != PlayerController.Mode.Mount || Driving != this) quit = true;
                yield return null;
            }
            RaceTime = Time.time - startAt;
            Place = quit ? 0 : me.place;
            Now = State.Finished;
            if (!quit)
            {
                GameEvents.ShowToast(Loc.F("Race khatam: number {0} - {1} s", Place, RaceTime.ToString("0.0")), 3f);
                for (float w = 0f; w < 2f; w += Time.deltaTime) yield return null;   // coast over the line
            }
            Leave(p);
            done?.Invoke(Place, RaceTime, !quit);
        }

        /// <summary>The mission ended under him (failed, the menu): out of the kart, the karts back on the grid.</summary>
        public void Abort()
        {
            if (Now == State.Idle) return;
            quit = true;
            Leave(PlayerController.Instance);
        }

        /// <summary>Knocked out or arrested in the kart (PlayerController): off at once.</summary>
        public void ForceExit() => Abort();

        void Leave(PlayerController p)
        {
            if (Driving == this)
            {
                Driving = null;
                if (p && p.CurrentMode == PlayerController.Mode.Mount) p.ExitMount(counter + Vector3.up * 0.2f);
            }
            Engines(false);
            Now = State.Idle;
            ResetGrid();
        }

        void ResetGrid()
        {
            finished = 0;
            for (int i = 0; i < Karts; i++)
            {
                var k = karts[i];
                if (k == null) continue;
                k.p = Grid[i]; k.yaw = 90f; k.v = 0f; k.done = false; k.place = 0; k.player = false;
                k.sPrev = S(k.p); k.prog = k.sPrev;
                // the others' pace: each a little different (the player's kart: 8 m/s, corners as his hands allow)
                k.vmax = i == Mine ? 8f : 6.6f + i * 0.4f;
                k.vCorner = 5.0f + i * 0.3f;
                k.lane = i == 0 ? -0.9f : i == 1 ? 0.3f : 1.2f;
                Pose(k);
            }
        }

        // ------------------------------------------------------------------ driving
        void Update()
        {
            if (Now == State.Idle) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            bool go = Now != State.Countdown;
            var me = karts[Mine];
            foreach (var k in karts)
            {
                float throttle = 0f, steer = 0f;
                if (go && !k.done)
                {
                    if (k.player)
                    {
                        if (Now == State.Racing)
                        {
                            if (TestAuto) Ai(k, me, out throttle, out steer);
                            else { Vector2 mv = GameInput.UiBlocking ? Vector2.zero : GameInput.Move; throttle = mv.y; steer = mv.x; }
                        }
                    }
                    else Ai(k, me, out throttle, out steer);
                }
                Drive(k, throttle, steer, dt);
            }
            Collide(dt);
            foreach (var k in karts)
            {
                Follow(k);
                if (!k.done && Now == State.Racing && k.prog >= LineS + Laps * Lp) { k.done = true; k.place = ++finished; }
                Pose(k);
            }
        }

        void Drive(Kart k, float throttle, float steer, float dt)
        {
            if (throttle > 0.05f) k.v = Mathf.MoveTowards(k.v, k.vmax * throttle, (k.v < 0f ? 10f : 5f) * dt);
            else if (throttle < -0.05f) k.v = k.v > 0.1f ? Mathf.MoveTowards(k.v, 0f, 10f * -throttle * dt) : Mathf.MoveTowards(k.v, -2.5f, 3f * dt);
            else k.v = Mathf.MoveTowards(k.v, 0f, (k.done ? 3f : 1.5f) * dt);
            float speed = Mathf.Abs(k.v);
            float rate = steer * Mathf.Lerp(150f, 105f, speed / 8f) * Mathf.Clamp01(speed / 2f) * Mathf.Sign(k.v);
            float maxRate = Grip / Mathf.Max(1f, speed) * Mathf.Rad2Deg;   // past the tyres' grip it slides wide and scrubs
            if (Mathf.Abs(rate) > maxRate) { rate = Mathf.Sign(rate) * maxRate; k.v = Mathf.MoveTowards(k.v, 0f, 2.5f * dt); }
            k.yaw += rate * dt;
            float r = k.yaw * Mathf.Deg2Rad;
            k.p += new Vector2(Mathf.Sin(r), Mathf.Cos(r)) * k.v * dt;
            if (k.engine) k.engine.pitch = 0.75f + 0.9f * Mathf.Clamp01(speed / 8f);
        }

        /// <summary>The others: follow the line round the island in their own lane, slower in the turns, a little
        /// faster when far behind him and a little slower when far ahead (a race, not a procession).</summary>
        void Ai(Kart k, Kart me, out float throttle, out float steer)
        {
            float s = Mathf.Repeat(k.prog, Lp);
            PathAt(s + 3.2f + Mathf.Abs(k.v) * 0.25f, out Vector2 tp, out Vector2 th);
            tp += new Vector2(-th.y, th.x) * k.lane;
            Vector2 to = tp - k.p;
            float want = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
            steer = Mathf.Clamp(Mathf.DeltaAngle(k.yaw, want) / 35f, -1f, 1f);
            float gap = k.prog - me.prog, band = gap > 15f ? 0.94f : gap < -15f ? 1.07f : 1f;
            float vt = (InTurn(s + 2.5f) ? k.vCorner : k.vmax) * band;
            throttle = k.v < vt - 0.2f ? 1f : k.v > vt + 0.6f ? -0.5f : 0.15f;
        }

        void Collide(float dt)
        {
            float lx = HalfL - WallIn - KartR, lz = HalfW - WallIn - KartR;
            foreach (var k in karts)
            {
                Vector2 n = Vector2.zero;
                if (k.p.x > lx) { k.p.x = lx; n += Vector2.left; } else if (k.p.x < -lx) { k.p.x = -lx; n += Vector2.right; }
                if (k.p.y > lz) { k.p.y = lz; n += Vector2.down; } else if (k.p.y < -lz) { k.p.y = -lz; n += Vector2.up; }
                n += PushOff(ref k.p, new Vector2(-IslandX, 0f), new Vector2(IslandX, 0f));
                n += PushOff(ref k.p, new Vector2(-IslandX, -EndZ), new Vector2(-IslandX, EndZ));
                n += PushOff(ref k.p, new Vector2(IslandX, -EndZ), new Vector2(IslandX, EndZ));
                if (n == Vector2.zero) continue;
                // the speed into the tyres goes; sliding along them only rubs
                float r = k.yaw * Mathf.Deg2Rad;
                Vector2 vel = new Vector2(Mathf.Sin(r), Mathf.Cos(r)) * k.v;
                float into = -Vector2.Dot(vel, n.normalized);
                if (into > 0f)
                {
                    k.v -= Mathf.Sign(k.v) * Mathf.Min(Mathf.Abs(k.v), into * 1.3f);
                    if (into > 2f) Thud(k, into);
                }
                k.v *= 1f - 1.2f * dt;
            }
            for (int i = 0; i < Karts; i++)
                for (int j = i + 1; j < Karts; j++)
                {
                    var a = karts[i]; var b = karts[j];
                    Vector2 d = b.p - a.p;
                    float dist = d.magnitude;
                    if (dist >= 2f * KartR || dist < 1e-4f) continue;
                    Vector2 n = d / dist;
                    float push = (2f * KartR - dist) * 0.5f;
                    a.p -= n * push; b.p += n * push;
                    // the one driving into the other loses most
                    Vector2 va = Dir(a) * a.v, vb = Dir(b) * b.v;
                    float closing = Vector2.Dot(va - vb, n);
                    if (closing > 0f)
                    {
                        a.v -= Mathf.Sign(a.v) * Mathf.Min(Mathf.Abs(a.v), closing * 0.6f * Mathf.Max(0f, Vector2.Dot(Dir(a) * Mathf.Sign(a.v), n)));
                        b.v += closing * 0.25f * Mathf.Max(0f, Vector2.Dot(Dir(b), n));
                        if (closing > 1.5f) Thud(a, closing);
                    }
                }
        }

        static Vector2 Dir(Kart k) { float r = k.yaw * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(r), Mathf.Cos(r)); }

        /// <summary>Out of a tyre row from a to b (radius IslandR + the kart's); the push's direction (zero: clear).</summary>
        static Vector2 PushOff(ref Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            Vector2 c = a + ab * t, d = p - c;
            float r = IslandR + KartR, m = d.magnitude;
            if (m >= r) return Vector2.zero;
            Vector2 n = m > 1e-4f ? d / m : Vector2.up;
            p = c + n * r;
            return n;
        }

        // ------------------------------------------------------------------ the line round the island
        /// <summary>Metres along the racing line (0 = the top straight's start at x -8) for a point of the yard.</summary>
        static float S(Vector2 p)
        {
            float pr = Mathf.PI * Lane;
            if (p.x > IslandX) return 2f * IslandX + (Mathf.PI * 0.5f - Mathf.Atan2(p.y, p.x - IslandX)) * Lane;
            if (p.x < -IslandX)
            {
                float th = Mathf.Atan2(p.y, p.x + IslandX);
                if (th > 0f) th -= 2f * Mathf.PI;
                return 4f * IslandX + pr + (-Mathf.PI * 0.5f - th) * Lane;
            }
            return p.y >= 0f ? p.x + IslandX : 2f * IslandX + pr + (IslandX - p.x);
        }

        /// <summary>The line's point and heading s metres along it: the top straight +x, the far turn, back along the
        /// bottom, the near turn.</summary>
        static void PathAt(float s, out Vector2 pos, out Vector2 dir)
        {
            s = Mathf.Repeat(s, Lp);
            float pr = Mathf.PI * Lane, a = 2f * IslandX;
            if (s < a) { pos = new Vector2(-IslandX + s, Lane); dir = Vector2.right; return; }
            s -= a;
            if (s < pr) { float th = Mathf.PI * 0.5f - s / Lane; pos = new Vector2(IslandX + Lane * Mathf.Cos(th), Lane * Mathf.Sin(th)); dir = new Vector2(Mathf.Sin(th), -Mathf.Cos(th)); return; }
            s -= pr;
            if (s < a) { pos = new Vector2(IslandX - s, -Lane); dir = Vector2.left; return; }
            s -= a;
            float t2 = -Mathf.PI * 0.5f - s / Lane;
            pos = new Vector2(-IslandX + Lane * Mathf.Cos(t2), Lane * Mathf.Sin(t2));
            dir = new Vector2(Mathf.Sin(t2), -Mathf.Cos(t2));
        }

        static bool InTurn(float s)
        {
            s = Mathf.Repeat(s, Lp);
            float a = 2f * IslandX, pr = Mathf.PI * Lane;
            return (s >= a && s < a + pr) || s >= 2f * a + pr;
        }

        void Follow(Kart k)
        {
            float s = S(k.p), d = s - k.sPrev;
            if (d > Lp * 0.5f) d -= Lp; else if (d < -Lp * 0.5f) d += Lp;
            k.prog += d;
            k.sPrev = s;
        }

        int PlaceOf(Kart me)
        {
            if (me.done) return me.place;
            int n = 1;
            foreach (var k in karts) if (k != me && (k.done || k.prog > me.prog)) n++;
            return n;
        }

        // ------------------------------------------------------------------ what the mission shows
        /// <summary>"Lap 2/4  Place 3/4  41.2 s" while racing.</summary>
        public string Status
        {
            get
            {
                if (Now == State.Idle) return "";
                var me = karts[Mine];
                int lap = Mathf.Clamp(Mathf.FloorToInt((me.prog - LineS) / Lp) + 1, 1, Laps);
                float t = Now == State.Countdown ? 0f : Now == State.Finished ? RaceTime : Time.time - startAt;
                int pl = PlaceOf(me);
                return Loc.L($"Chakkar {lap}/{Laps}  Number {pl}/{Karts}  {t:0.0} s", $"Lap {lap}/{Laps}  Place {pl}/{Karts}  {t:0.0} s");
            }
        }

        public float Progress01
        {
            get
            {
                if (Now == State.Idle) return 0f;
                var me = karts[Mine];
                return Mathf.Clamp01((me.prog - S(Grid[Mine])) / (LineS + Laps * Lp - S(Grid[Mine])));
            }
        }

        // ------------------------------------------------------------------ the karts
        void Pose(Kart k)
        {
            if (!k.t) return;
            k.t.position = transform.TransformPoint(new Vector3(k.p.x, 0.02f, k.p.y));
            k.t.rotation = transform.rotation * Quaternion.Euler(0f, k.yaw, 0f);
        }

        Kart MakeKart(int i)
        {
            var k = new Kart();
            k.t = new GameObject("Kart " + (i + 1)).transform;
            k.t.SetParent(transform, false);
            var model = RideModel.Make("kart", k.t, Paint[i]);
            if (model) foreach (Transform c in model.GetComponentsInChildren<Transform>(true)) if (c.name.StartsWith("Num")) c.gameObject.SetActive(c.name == "Num" + (i + 1));
            var mb = new MeshBuilder();
            Vector2 body = Atlas.SolidUV(Colours[i]), tyre = Atlas.SolidUV(Pal.IronBlack), steel = Atlas.SolidUV(Pal.StoneGrey), white = Atlas.SolidUV(Pal.ShirtWhite);
            mb.Box(new Vector3(0f, 0.16f, 0f), new Vector3(0.95f, 0.1f, 1.65f), steel);                // the frame
            mb.Box(new Vector3(0f, 0.28f, 0.64f), new Vector3(0.8f, 0.2f, 0.42f), body);              // the nose
            mb.Box(new Vector3(0f, 0.26f, -0.74f), new Vector3(1.02f, 0.16f, 0.18f), body);           // the rear bumper
            foreach (float sx in new[] { -0.5f, 0.5f }) mb.Box(new Vector3(sx, 0.25f, 0f), new Vector3(0.12f, 0.14f, 0.9f), body);   // the side pods
            mb.Box(new Vector3(0f, 0.38f, -0.2f), new Vector3(0.46f, 0.1f, 0.46f), tyre);             // the seat
            mb.Box(new Vector3(0f, 0.62f, -0.43f), new Vector3(0.46f, 0.44f, 0.08f), tyre);           // its back
            mb.Limb(new Vector3(0f, 0.3f, 0.44f), new Vector3(0f, 0.56f, 0.24f), 0.02f, 0.02f, 4, steel, false);   // the column
            mb.Limb(new Vector3(-0.15f, 0.57f, 0.23f), new Vector3(0.15f, 0.57f, 0.23f), 0.025f, 0.025f, 5, tyre, true);   // the wheel's grip
            foreach (float wx in new[] { -0.55f, 0.55f })
                foreach (float wz in new[] { -0.6f, 0.58f })
                    mb.Limb(new Vector3(wx - 0.08f, 0.15f, wz), new Vector3(wx + 0.08f, 0.15f, wz), 0.15f, 0.15f, 10, tyre, true);
            mb.Box(new Vector3(0f, 0.36f, 0.86f), new Vector3(0.3f, 0.12f, 0.02f), white);            // the number board
            var go = new GameObject("Body");
            go.transform.SetParent(k.t, false);
            go.SetActive(!model);   // the old boxes, if the model is missing
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("Kart");
            go.AddComponent<MeshRenderer>().sharedMaterial = GameAssets.AtlasMaterial;
            k.seat = new GameObject("Seat").transform;
            k.seat.SetParent(k.t, false);
            k.seat.localPosition = new Vector3(0f, 0.23f + RideModel.Root, -0.22f);
            if (i != Mine) RideModel.Passenger(k.t, k.seat.localPosition, Quaternion.identity, i + 20);   // a driver in every other kart (owner, 5 Dec 2026)
            var src = k.t.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.loop = true; src.spatialBlend = 1f; src.minDistance = 3f; src.maxDistance = 45f;
            src.rolloffMode = AudioRolloffMode.Linear;
            k.engine = src;
            return k;
        }

        void Engines(bool on)
        {
            var am = AudioManager.Instance;
            var clip = am ? am.Clip("veh/eng_bike") : null;
            foreach (var k in karts)
            {
                if (!k.engine) continue;
                if (!on || !clip) { k.engine.Stop(); continue; }
                k.engine.clip = clip;
                k.engine.volume = (k.player ? 0.5f : 0.3f) * GameSettings.Master;
                k.engine.spatialBlend = k.player ? 0.4f : 1f;
                k.engine.Play();
            }
        }

        void Thud(Kart k, float speed)
        {
            var am = AudioManager.Instance;
            if (am) am.PlayAt(am.Clip("kick_1"), k.t.position + Vector3.up * 0.3f, Mathf.Clamp01(speed / 6f) * 0.8f, UnityEngine.Random.Range(0.8f, 1f), 40f);
        }

        void Beep(float pitch)
        {
            var am = AudioManager.Instance;
            if (am) am.PlayAt(am.Clip("click"), counter + Vector3.up * 1.5f, 0.9f, pitch, 60f);
        }
    }
}
