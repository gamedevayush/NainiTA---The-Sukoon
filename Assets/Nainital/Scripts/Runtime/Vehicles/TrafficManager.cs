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
        static bool Occupied(Vector3 p, float r) =>
            Physics.CheckSphere(p + Vector3.up * 1.2f, r, (1 << VehicleFactory.VehicleLayer) | (1 << 8) | (1 << 9), QueryTriggerInteraction.Ignore);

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
