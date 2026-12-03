using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Checks and pictures of the Mall Road shops you walk into (MallShops.cs). Batch: <c>call MallShopsCheck.Audit</c>
    /// (Logs/mallshops_audit.txt: can a person walk from the road into every room, does the ground or anything of another
    /// house come into a room) and <c>call MallShopsCheck.Shots</c> (Shots/mallshops/: rooms of every kind from inside and
    /// from the road, day and night).
    /// </summary>
    public static class MallShopsCheck
    {
        [System.Serializable] class Unit { public int kind; public string name; public float cx, cy, cz, nx, nz, uw, H, ceil, depth, doorX; public bool glass; }
        [System.Serializable] class Plan { public List<Unit> units = new List<Unit>(); }

        static Plan Load()
        {
            string path = WorldBuilder.Gen + "/mall_shops.json";
            if (!File.Exists(path)) { Debug.LogError("[Nainital] no " + path); return null; }
            if (EditorSceneManager.GetActiveScene().path != WorldBuilder.ScenePath) EditorSceneManager.OpenScene(WorldBuilder.ScenePath);
            Physics.SyncTransforms();
            return JsonUtility.FromJson<Plan>(File.ReadAllText(path));
        }

        static int Family(int k) =>
            k >= Atlas.RoomShawls && k <= Atlas.RoomEthnic ? 0 :
            k == Atlas.RoomPharmacy || k == Atlas.RoomOptical || k == Atlas.RoomMobile ? 2 :
            k == Atlas.RoomBank || k == Atlas.RoomTravel ? 3 :
            Atlas.RoomIsHotel(k) ? 4 :
            k == Atlas.RoomBakery || k == Atlas.RoomSweets ? 5 :
            Atlas.RoomIsEatery(k) ? 6 : 1;

        public static void Audit()
        {
            var p = Load();
            if (p == null) return;
            var sb = new StringBuilder();
            int blocked = 0, ground = 0, foreign = 0;
            float worstGround = 0f;
            var foreignNames = new Dictionary<string, int>();
            var terrain = Terrain.activeTerrain ? Terrain.activeTerrain : Object.FindAnyObjectByType<Terrain>();
            int mask = ~((1 << 2) | (1 << 4) | (1 << 8) | (1 << 9) | (1 << VehicleFactory.VehicleLayer));
            foreach (var u in p.units)
            {
                Vector3 n = new Vector3(u.nx, 0f, u.nz).normalized, X = Vector3.Cross(Vector3.up, n), Z = -n, O = new Vector3(u.cx, u.cy, u.cz);
                Vector3 P(float x, float y, float z) => O + X * x + Vector3.up * y + Z * z;
                float hw = u.uw * 0.5f - 0.1f, aisle = u.glass ? Mathf.Clamp(u.doorX, -hw + 0.6f, hw - 0.6f) : 0f;
                // a person (0.3 m round, 1.7 m tall) from the step outside to a metre in
                bool ok = true;
                string by = "";
                for (float z = -0.6f; z <= Mathf.Min(1.0f, u.depth - 1.6f) + 0.001f; z += 0.2f)
                {
                    Vector3 a = P(aisle, 0.35f, z), b = P(aisle, 1.65f, z);
                    foreach (var c in Physics.OverlapCapsule(a, b, 0.28f, mask, QueryTriggerInteraction.Ignore))
                    {
                        ok = false;
                        by = (c is TerrainCollider ? "the ground" : c.name) + $" at z {z:F1}";
                        break;
                    }
                    if (!ok) break;
                }
                if (!ok) { blocked++; sb.AppendLine($"BLOCKED door: {u.name} kind {u.kind} at {O.x:F1},{O.y:F2},{O.z:F1} aisle {aisle:F2} depth {u.depth:F1} by {by}"); }
                // the ground under the floor
                float most = 0f;
                for (float x = -hw + 0.1f; x <= hw - 0.1f; x += 0.35f)
                    for (float z = 0.1f; z <= u.depth - 0.1f; z += 0.35f)
                    {
                        Vector3 q = P(x, 0f, z);
                        if (terrain) most = Mathf.Max(most, terrain.SampleHeight(q) + terrain.transform.position.y - (u.cy + 0.01f));
                    }
                if (most > 0.01f) { ground++; worstGround = Mathf.Max(worstGround, most); sb.AppendLine($"GROUND {most:F2} m over the floor: {u.name} at {O.x:F1},{O.z:F1}"); }
                // anything that is not the room's own (other houses, lamps, signs) inside it
                var box = new Vector3(hw - 0.25f, (u.ceil - 0.4f) * 0.5f, (u.depth - 0.5f) * 0.5f);
                if (box.x > 0.05f && box.z > 0.05f)
                    foreach (var c in Physics.OverlapBox(P(0f, u.ceil * 0.5f, u.depth * 0.5f), box, Quaternion.LookRotation(Z), mask, QueryTriggerInteraction.Ignore))
                    {
                        if (c is TerrainCollider || c.name.StartsWith("Mall shop colliders")) continue;
                        foreign++;
                        string key = c.name.Length > 40 ? c.name.Substring(0, 40) : c.name;
                        foreignNames[key] = foreignNames.TryGetValue(key, out int k) ? k + 1 : 1;
                        sb.AppendLine($"FOREIGN '{c.name}' in {u.name} at {O.x:F1},{O.z:F1}");
                    }
            }
            var head = new StringBuilder();
            head.AppendLine($"rooms {p.units.Count}; doors blocked {blocked}; ground over the floor in {ground} (worst {worstGround:F2} m); foreign colliders inside {foreign}");
            foreach (var kv in foreignNames) head.AppendLine($"  foreign: {kv.Key} x{kv.Value}");
            File.WriteAllText("Logs/mallshops_audit.txt", head.ToString() + sb.ToString());
            Debug.Log("[Nainital] Mall shops audit: " + head.ToString().Replace("\n", " | "));
        }

        public static void Shots()
        {
            var p = Load();
            if (p == null) return;
            Directory.CreateDirectory("Shots/mallshops");
            var inv = CultureInfo.InvariantCulture;
            var specs = new List<string>();
            void Add(string name, Vector3 a, Vector3 b, float hour) =>
                specs.Add(string.Format(inv, "mallshops/{0};{1},{2},{3};{4},{5},{6};{7}", name, a.x, a.y, a.z, b.x, b.y, b.z, hour));
            // per family the two deepest rooms, and the narrowest room of all
            var picked = new List<Unit>();
            for (int f = 0; f <= 6; f++)
            {
                var list = p.units.FindAll(u => Family(u.kind) == f);
                list.Sort((a, b) => b.depth.CompareTo(a.depth));
                for (int i = 0; i < list.Count && i < 2; i++) picked.Add(list[i * Mathf.Max(1, list.Count / 3)]);
            }
            Unit narrow = null;
            foreach (var u in p.units) if (narrow == null || u.uw < narrow.uw) narrow = u;
            if (narrow != null && !picked.Contains(narrow)) picked.Add(narrow);
            int idx = 0;
            foreach (var u in picked)
            {
                Vector3 n = new Vector3(u.nx, 0f, u.nz).normalized, X = Vector3.Cross(Vector3.up, n), O = new Vector3(u.cx, u.cy, u.cz);
                float hw = u.uw * 0.5f - 0.1f, aisle = u.glass ? Mathf.Clamp(u.doorX, -hw + 0.6f, hw - 0.6f) : 0f;
                string tag = $"{idx:D2}_f{Family(u.kind)}_k{u.kind}";
                Add(tag + "_in", O + X * aisle + Vector3.up * 1.55f - n * 0.3f, O + Vector3.up * 1.15f - n * u.depth, 11f);
                Add(tag + "_out", O + n * 4.5f + Vector3.up * 1.7f + X * 0.8f, O + Vector3.up * 1.2f - n * 1.2f, 11f);
                if (idx % 3 == 0) Add(tag + "_night", O + n * 6f + Vector3.up * 1.8f + X * 2.5f, O + Vector3.up * 1.3f - n * 1f, 21f);
                idx++;
            }
            // two long views down the Mall's shops, day and night
            if (p.units.Count > 10)
            {
                var u = p.units[p.units.Count / 2];
                Vector3 n = new Vector3(u.nx, 0f, u.nz).normalized, X = Vector3.Cross(Vector3.up, n), O = new Vector3(u.cx, u.cy, u.cz);
                Add("90_street_day", O + n * 7f + X * 14f + Vector3.up * 2f, O - X * 6f + Vector3.up * 1.5f, 11f);
                Add("91_street_night", O + n * 7f + X * 14f + Vector3.up * 2f, O - X * 6f + Vector3.up * 1.5f, 21f);
            }
            PreviewCapture.Only = new[] { "-" };
            PreviewCapture.Custom = string.Join("|", specs);
            try { PreviewCapture.Capture(); } finally { PreviewCapture.Only = null; PreviewCapture.Custom = null; }
            Debug.Log($"[Nainital] Mall shops: {specs.Count} shots in Shots/mallshops");
        }
    }
}
