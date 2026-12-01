using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>Keeps a population of AI cars/taxis/buses on the roads around the player (GTA-style).</summary>
    public class TrafficManager : MonoBehaviour
    {
        public RoadNetwork network;
        public Material material;
        public int maxCars = 16;
        public int maxBikes = 8;   // Splendor / scooty riders (TrafficBike), on top of the cars
        public float spawnMin = 70f, spawnMax = 240f, despawn = 320f;

        readonly List<TrafficCar> active = new List<TrafficCar>();
        readonly List<TrafficBike> bikes = new List<TrafficBike>();
        float timer;

        void Start()
        {
            if (Application.isMobilePlatform) { maxCars = Mathf.Min(maxCars, 8); maxBikes = Mathf.Min(maxBikes, 4); }
            // traffic lights where 3+ main roads meet (owner, 23 Nov 2026), found from the network now (no Build World)
            if (network && network.roads != null && network.roads.Length > 0) gameObject.AddComponent<TrafficSignals>().Build(network);
        }

        void Update()
        {
            if (!network || network.roads == null || network.roads.Length == 0) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = 0.5f;
            var cam = Camera.main;
            var p = PlayerController.Instance;
            if (!cam || !p) return;
            Vector3 c = p.transform.position;

            // by the hour (TownClock): a few cars before eight, the evening rush from five to ten
            int target = Mathf.Max(1, Mathf.RoundToInt(maxCars * TownClock.Traffic(TownClock.Hour)) - BusService.Real * 2);   // a timetabled bus = two cars
            bool thinned = false;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var car = active[i];
                if (!car) { active.RemoveAt(i); continue; }
                float d2 = (car.transform.position - c).sqrMagnitude;
                bool far = d2 > despawn * despawn;
                if (!far && !thinned && active.Count > target && d2 > 50f * 50f)   // too many for the hour: one goes, out of sight
                {
                    Vector3 vp = cam.WorldToViewportPoint(car.transform.position);
                    far = vp.z < 0 || vp.x < -0.1f || vp.x > 1.1f || vp.y < -0.1f || vp.y > 1.1f;
                    thinned = far;
                }
                if (far && BusPassenger.Carries(car.gameObject)) far = false;   // the player rides in it
                if (far && AutoRide.Carries(car.gameObject)) far = false;       // (a hired auto too)
                if (far && Napido.Holds(car.gameObject)) far = false;           // a booked ride on its way to him
                if (far)
                {
                    Destroy(car.gameObject);
                    active.RemoveAt(i);
                }
            }
            if (active.Count < target) TrySpawn(c, cam);

            // two-wheelers, by the same hour curve
            int bikeTarget = Mathf.RoundToInt(maxBikes * TownClock.Traffic(TownClock.Hour));
            for (int i = bikes.Count - 1; i >= 0; i--)
            {
                var b = bikes[i];
                if (!b) { bikes.RemoveAt(i); continue; }
                float d2 = (b.transform.position - c).sqrMagnitude;
                bool far = d2 > despawn * despawn;
                if (!far && bikes.Count > bikeTarget && d2 > 50f * 50f)
                {
                    Vector3 vp = cam.WorldToViewportPoint(b.transform.position);
                    far = vp.z < 0 || vp.x < -0.1f || vp.x > 1.1f || vp.y < -0.1f || vp.y > 1.1f;
                }
                if (b.Down && d2 > 120f * 120f) far = true;   // a fallen bike far behind
                if (far) { Destroy(b.gameObject); bikes.RemoveAt(i); }
            }
            if (bikes.Count < bikeTarget) TrySpawnBike(c, cam);
        }

        /// <summary>Something already there - a parked car, a police jeep, a two-wheeler, a person, the player's car: the
        /// distance checks only knew the traffic's own lists, and a car made inside another one is shoved out of it or stays
        /// in it (owner, 22 Nov 2026: "gaadiyan aar paar jaari hain kabhi kabhi").</summary>
        /// <summary>A ride booked on Napido (owner, 29 Nov 2026: "Napido Ride App ... book krne ke baad vo gaadi aajayegi"):
        /// a vehicle of `kind` appears on a road point minD..maxD from `p` (out of the camera's view when it can) and drives
        /// the shortest way to the road point nearest him, where it stands and waits (TrafficCar.FollowRoute; AutoRide takes
        /// him on). Null when no road is near or the library has no such model.</summary>
        public static TrafficCar CallRide(Vector3 p, Napido.Kind kind, float minD = 110f, float maxD = 240f)
        {
            var tm = FindFirstObjectByType<TrafficManager>();
            var lib = VehicleLibrary.Instance;
            if (!tm || !tm.network || tm.network.roads == null || !lib) return null;
            int model = -1;
            CarType type = CarType.Taxi;
            if (kind == Napido.Kind.Tirri || kind == Napido.Kind.Auto)
            {
                string pre = kind == Napido.Kind.Tirri ? "tirri" : "tuktuk";
                for (int k = 0; k < lib.entries.Length; k++)
                {
                    var e = lib.entries[k];
                    if (e != null && e.prefab && e.name != null && e.name.StartsWith(pre)) { model = k; type = e.type; break; }
                }
            }
            else
            {
                type = kind == Napido.Kind.Suv ? CarType.Suv : CarType.Taxi;
                model = lib.Pick(type, Random.value);
            }
            if (model < 0) return null;
            var cam = Camera.main;
            int br = -1, bi = -1, bdir = 0; float bd = float.MaxValue;
            // first choice: on his own road, ~110 m back the way a car comes towards him (a one-way road its own way), so
            // it drives straight up to him (29 Nov 2026 test: one spawned on another road set off away and took a long
            // way round); out of the camera's view if one side is
            bool haveGoal = AutoRide.FindRoad(tm.network, p, out int gr, out int gi, out Vector3 goal);
            if (haveGoal)
            {
                var gp = tm.network.roads[gr].pts;
                int ow = tm.network.roads[gr].oneWay;
                foreach (int way in ow == 0 ? new[] { 1, -1 } : new[] { ow })
                {
                    float acc = 0f; int k = gi;
                    while (acc < minD && k - way >= 1 && k - way <= gp.Length - 2) { acc += Vector3.Distance(gp[k], gp[k - way]); k -= way; }
                    if (acc < 40f || Occupied(gp[k], 3f)) continue;
                    bool seen = false;
                    if (cam) { Vector3 vp = cam.WorldToViewportPoint(gp[k]); seen = vp.z > 0 && vp.x > -0.1f && vp.x < 1.1f && vp.y > -0.1f && vp.y < 1.1f; }
                    float score = (seen ? 1000f : 0f) + Mathf.Abs(acc - minD);
                    if (score < bd) { bd = score; br = gr; bi = k; bdir = way; }
                }
            }
            bd = float.MaxValue;
            for (int pass = 0; pass < 3 && br < 0; pass++)
            {
                // first out of view in the range, then anywhere in it, then nearer
                float lo = pass < 2 ? minD : 25f, hi = pass < 2 ? maxD : minD;
                for (int r = 0; r < tm.network.roads.Length; r++)
                {
                    var pts = tm.network.roads[r].pts;
                    if (pts == null || pts.Length < 6) continue;
                    for (int i = 2; i < pts.Length - 2; i += 2)
                    {
                        float dx = pts[i].x - p.x, dz = pts[i].z - p.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                        if (d < lo || d > hi) continue;
                        float score = Mathf.Abs(d - (lo + hi) * 0.5f);
                        if (score >= bd) continue;
                        if (pass == 0 && cam)
                        {
                            Vector3 vp = cam.WorldToViewportPoint(pts[i]);
                            if (vp.z > 0 && vp.x > -0.1f && vp.x < 1.1f && vp.y > -0.1f && vp.y < 1.1f) continue;
                        }
                        if (Occupied(pts[i], 3f)) continue;
                        bd = score; br = r; bi = i;
                    }
                }
            }
            if (br < 0) return null;
            int paint = Px.CarWhite;
            var go = VehicleFactory.Create(type, paint, tm.material, true, "Napido " + kind, model);
            go.transform.SetParent(tm.transform, true);
            var t = go.AddComponent<TrafficCar>();
            t.type = type;
            var vi = go.GetComponent<VehicleInfo>();
            t.cruise = vi && vi.maxSpeed > 0f ? vi.maxSpeed * 0.85f : 11f;
            var rp = tm.network.roads[br].pts;
            float ahead = (rp[bi + 1] - p).sqrMagnitude, back = (rp[bi - 1] - p).sqrMagnitude;
            t.booked = true;   // empty: the seats are his
            t.Begin(tm.network, br, bi, bdir != 0 ? bdir : ahead < back ? 1 : -1);
            var entry = go.AddComponent<TrafficCarEntry>();
            entry.type = type; entry.paint = paint; entry.model = model; entry.material = tm.material;
            tm.active.Add(t);
            // the way to him
            if (haveGoal)
            {
                var steps = RoadPlanner.Plan(tm.network, t.Road, t.Idx, gr, gi, bdir);
                if (steps != null && steps.Count > 0) t.FollowRoute(steps, goal);
            }
            return t;
        }

        static bool Occupied(Vector3 p, float r) =>
            Physics.CheckSphere(p + Vector3.up * 1.2f, r, (1 << VehicleFactory.VehicleLayer) | (1 << 8) | (1 << 9), QueryTriggerInteraction.Ignore);

        /// <summary>The teaser's cut: up to n cars and n two-wheelers at once round the player (the usual spawn rules).</summary>
        public void Burst(int n)
        {
            var cam = Camera.main;
            var p = PlayerController.Instance;
            if (!cam || !p) return;
            for (int i = 0; i < n; i++) { TrySpawn(p.transform.position, cam); TrySpawnBike(p.transform.position, cam); }
        }

        void TrySpawnBike(Vector3 c, Camera cam)
        {
            var lib = VehicleLibrary.Instance;
            if (!lib || lib.bikes == null || lib.bikes.Length == 0) return;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                int r = Random.Range(0, network.roads.Length);
                var pts = network.roads[r].pts;
                if (pts.Length < 6) continue;
                int i = Random.Range(2, pts.Length - 2);
                Vector3 pos = pts[i];
                float d = Vector3.Distance(pos, c);
                if (d < spawnMin * 0.8f || d > spawnMax) continue;
                Vector3 vp = cam.WorldToViewportPoint(pos);
                if (d < 140f && vp.z > 0 && vp.x > -0.1f && vp.x < 1.1f && vp.y > -0.1f && vp.y < 1.1f) continue;
                bool clear = true;
                foreach (var a in active) if (a && (a.transform.position - pos).sqrMagnitude < 144f) { clear = false; break; }
                if (clear) foreach (var a in bikes) if (a && (a.transform.position - pos).sqrMagnitude < 100f) { clear = false; break; }
                if (!clear || Occupied(pos, 3f)) continue;
                var e = lib.PickBike(Random.value);
                if (e == null) return;
                var go = BikeRide.Create(e, "Traffic " + e.name);
                go.transform.SetParent(transform, true);
                var t = go.AddComponent<TrafficBike>();
                t.cruise = Random.Range(8f, 12f);
                t.Begin(network, r, i, Random.value < 0.5f ? 1 : -1);
                bikes.Add(t);
                return;
            }
        }

        void TrySpawn(Vector3 c, Camera cam)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                int r = Random.Range(0, network.roads.Length);
                var pts = network.roads[r].pts;
                if (pts.Length < 6) continue;
                int i = Random.Range(2, pts.Length - 2);
                Vector3 pos = pts[i];
                float d = Vector3.Distance(pos, c);
                if (d < spawnMin || d > spawnMax) continue;
                Vector3 vp = cam.WorldToViewportPoint(pos);
                if (d < 140f && vp.z > 0 && vp.x > -0.1f && vp.x < 1.1f && vp.y > -0.1f && vp.y < 1.1f) continue; // don't pop in view
                bool clear = true;
                foreach (var a in active) if (a && (a.transform.position - pos).sqrMagnitude < 400f) { clear = false; break; }
                if (!clear || Occupied(pos, 4.5f)) continue;

                // Nainital's roads: mostly white hill taxis, then private cars, goods pickups and tourist coaches
                float roll = Random.value;
                CarType type = roll < 0.36f ? CarType.Taxi : roll < 0.52f ? CarType.Hatchback : roll < 0.64f ? CarType.Sedan : roll < 0.76f ? CarType.Suv
                             : roll < 0.89f ? CarType.Pickup : CarType.Bus;
                if (type == CarType.Bus && (network.roads[r].width < 6f || BusService.Instance)) type = CarType.Taxi;   // the buses run to the timetable now (BusService)
                var lib = VehicleLibrary.Instance;
                if (lib && lib.entries.Length > 0 && !lib.Has(type)) type = CarType.Taxi;
                int model = lib ? lib.Pick(type, Random.value) : -1;
                int paint = type == CarType.Taxi || type == CarType.Bus || type == CarType.Pickup ? Px.CarWhite
                          : VehicleFactory.CarPaints[Random.Range(0, VehicleFactory.CarPaints.Length)];
                // a real car: CarController physics (its own mass), driven by TrafficCar
                var go = VehicleFactory.Create(type, paint, material, true, "Traffic " + type, model);
                go.transform.SetParent(transform, true);
                var t = go.AddComponent<TrafficCar>();
                t.type = type;
                t.cruise = type == CarType.Bus || type == CarType.Pickup ? Random.Range(7f, 9f) : Random.Range(9f, 13f);
                var vi = go.GetComponent<VehicleInfo>();
                if (vi && vi.maxSpeed > 0f) t.cruise = Mathf.Min(t.cruise, vi.maxSpeed * Random.Range(0.75f, 0.9f));   // the auto, the e-rickshaw
                t.Begin(network, r, i, Random.value < 0.5f ? 1 : -1);
                var entry = go.AddComponent<TrafficCarEntry>();   // the player can take it over
                entry.type = type;
                entry.paint = paint;
                entry.model = model;
                entry.material = material;
                if (type == CarType.Bus) go.AddComponent<BusPassenger>();   // and ride in a bus (its passenger door)
                active.Add(t);
                return;
            }
        }
    }
}
