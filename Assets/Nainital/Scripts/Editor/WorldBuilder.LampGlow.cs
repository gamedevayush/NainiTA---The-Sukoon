using System.Collections.Generic;
using UnityEngine;

namespace Nainital.EditorTools
{
    public static partial class WorldBuilder
    {
        /// <summary>Lamp posts round the popular places that have none yet (temples, viewpoints, gardens, the bazaars),
        /// so every place people go to at night is lit (user, 2026-11-11).</summary>
        static void BuildLandmarkLamps(WorldCtx ctx)
        {
            var parent = new GameObject("Landmark Lights").transform;
            parent.SetParent(ctx.worldRoot, false);
            var mb = new MeshBuilder();
            var col = new MeshBuilder();
            var existing = new List<Vector3>(ctx.lampHeads);
            int made = 0;
            Physics.SyncTransforms();
            foreach (var kv in ctx.landmarkSites)
            {
                Vector3 c = kv.Value;
                if (ctx.InLake(new Vector2(c.x, c.z))) continue;
                bool lit = false;
                foreach (var e in existing) if ((new Vector2(e.x - c.x, e.z - c.z)).sqrMagnitude < 22f * 22f) { lit = true; break; }
                if (lit) continue;
                for (int k = 0; k < 4; k++)
                {
                    float a = k * Mathf.PI * 0.5f + 0.4f;
                    Vector2 q = new Vector2(c.x + Mathf.Cos(a) * 11f, c.z + Mathf.Sin(a) * 11f);
                    if (ctx.InLake(q)) continue;
                    float y = ctx.H(q);
                    if (Physics.Raycast(new Vector3(q.x, y + 25f, q.y), Vector3.down, out var hit, 40f, ~((1 << 8) | (1 << 9) | (1 << 2) | (1 << 10)), QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider is not TerrainCollider && hit.point.y > y + 2.5f) continue;   // a roof: no lamp post there
                        y = hit.point.y;
                    }
                    var basePos = new Vector3(q.x, y, q.y);
                    var rot = Quaternion.LookRotation(new Vector3(c.x - q.x, 0f, c.z - q.y).normalized);
                    using (PropKit.At(mb, basePos, rot))
                    {
                        Vector3 bulb = PropKit.RoadLamp(mb);
                        ctx.lampHeads.Add(basePos + rot * bulb);
                    }
                    col.Box(basePos + Vector3.up * 2.8f, new Vector3(0.25f, 5.6f, 0.25f), Vector2.zero);
                    made++;
                }
            }
            ctx.MeshObject("Landmark lamps", parent, mb, ctx.mats.atlas, col);
            Debug.Log($"[Nainital] landmark lamps: {made}");
        }

        static Material lampGlowMat;

        /// <summary>Sodium or white LED for each lamp (about a third LED, as in the town now), the same every build.</summary>
        static Color[] LampColors(List<Vector3> heads)
        {
            var c = new Color[heads.Count];
            for (int i = 0; i < heads.Count; i++)
            {
                uint h = (uint)(Mathf.RoundToInt(heads[i].x * 7f) * 73856093 ^ Mathf.RoundToInt(heads[i].z * 7f) * 19349663);
                c[i] = (h % 100) < 35 ? new Color(0.92f, 0.96f, 1f) : new Color(1f, 0.70f, 0.38f);
            }
            return c;
        }

        /// <summary>A light just outside every shop front at its sign board: warm or cool white, on all night.</summary>
        static void ShopLights(WorldCtx ctx, out Vector3[] pos, out Color[] col)
        {
            var p = new List<Vector3>();
            var c = new List<Color>();
            foreach (var (front, n, width) in ctx.shopFronts)
            {
                Vector3 nf = new Vector3(n.x, 0f, n.z).normalized;
                p.Add(front + nf * 0.7f - Vector3.up * 0.35f);
                uint h = (uint)(Mathf.RoundToInt(front.x * 5f) * 83492791 ^ Mathf.RoundToInt(front.z * 5f) * 2654435761u);
                c.Add((h % 100) < 45 ? new Color(0.9f, 0.95f, 1f) : new Color(1f, 0.86f, 0.62f));
            }
            pos = p.ToArray();
            col = c.ToArray();
        }

        /// <summary>A halo round every lamp bulb and every shop light (Shaders/LampGlow), in meshes of 250 m cells; the light
        /// on the ground comes from the real pooled lights (LampManager), which follow every rise and fall of a road.</summary>
        static void BuildLampGlow(WorldCtx ctx, Transform parent, Color[] lampCol, Vector3[] shopPos, Color[] shopCol)
        {
            var sh = Shader.Find("Nainital/LampGlow");
            if (!sh) { Debug.LogWarning("[Nainital] LampGlow shader missing"); return; }
            string mp = Gen + "/M_LampGlow.mat";
            lampGlowMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (!lampGlowMat) { lampGlowMat = new Material(sh) { name = "M_LampGlow" }; UnityEditor.AssetDatabase.CreateAsset(lampGlowMat, mp); }
            lampGlowMat.shader = sh;

            var cells = new Dictionary<Vector2Int, (List<Vector3> v, List<Color> c, List<Vector2> uv, List<Vector2> uv2, List<int> t)>();
            void Halo(Vector3 at, Color col, float size, float farFrom = 0f)
            {
                var key = new Vector2Int(Mathf.FloorToInt(at.x / 250f), Mathf.FloorToInt(at.z / 250f));
                if (!cells.TryGetValue(key, out var m)) { m = (new List<Vector3>(), new List<Color>(), new List<Vector2>(), new List<Vector2>(), new List<int>()); cells[key] = m; }
                int b = m.v.Count;
                for (int k = 0; k < 4; k++) { m.v.Add(at); m.c.Add(col); m.uv2.Add(new Vector2(size, farFrom)); }
                m.uv.Add(new Vector2(0, 0)); m.uv.Add(new Vector2(1, 0)); m.uv.Add(new Vector2(1, 1)); m.uv.Add(new Vector2(0, 1));
                m.t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            // Lake streaks (user, 2026-11-14, night photos of the lake: "lake pe light reflection aisi chahiye"): every light
            // within 45 m of the water throws a long thin band across it towards the viewer. Built from the light's foot at
            // water level; the band runs under the bank (hidden by the ground) and comes out where the water starts.
            int streaks = 0;
            void Streak(Vector3 light, Color col, float width)
            {
                Vector2 q = new Vector2(light.x, light.z);
                if (ctx.InLake(q)) return;
                float dl = ctx.LakeDistance(q);
                if (dl > 45f) return;
                float h = Mathf.Max(1f, light.y - ctx.lakeY);   // the shader works the streak's length out from this and the camera
                // it starts where the water starts (the shore point nearest the light, half a metre out), not under the
                // light: a lamp on Upper Mall stands 20 m back and its streak was lost under the bank
                Vector2 shore = NearestOnLakeEdge(ctx, q);
                Vector2 into = (shore - q).sqrMagnitude > 0.01f ? (shore - q).normalized : (ctx.lakeCenter - shore).normalized;
                Vector2 s0 = shore + into * 0.5f;
                if (!ctx.InLake(s0)) s0 = shore + (ctx.lakeCenter - shore).normalized * 0.8f;
                var at = new Vector3(s0.x, ctx.lakeY + 0.03f, s0.y);
                var key = new Vector2Int(Mathf.FloorToInt(at.x / 250f), Mathf.FloorToInt(at.z / 250f));
                if (!cells.TryGetValue(key, out var m)) { m = (new List<Vector3>(), new List<Color>(), new List<Vector2>(), new List<Vector2>(), new List<int>()); cells[key] = m; }
                int b = m.v.Count;
                for (int k = 0; k < 4; k++) { m.v.Add(at); m.c.Add(col); m.uv2.Add(new Vector2(-h, width)); }
                m.uv.Add(new Vector2(0, 0)); m.uv.Add(new Vector2(1, 0)); m.uv.Add(new Vector2(1, 1)); m.uv.Add(new Vector2(0, 1));
                m.t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                streaks++;
            }
            for (int i = 0; i < ctx.lampHeads.Count; i++)
            {
                Color c = i < lampCol.Length ? lampCol[i] : new Color(1f, 0.7f, 0.38f);
                Halo(ctx.lampHeads[i], new Color(c.r * 3f, c.g * 2.8f, c.b * 2.6f, 1f), 0.9f);
                Streak(ctx.lampHeads[i], new Color(c.r * 1.6f, c.g * 1.45f, c.b * 1.3f, 1f), 0.55f);
            }
            for (int i = 0; i < shopPos.Length; i++)
            {
                Color c = shopCol[i];
                Halo(shopPos[i] + Vector3.up * 0.25f, new Color(c.r * 1.8f, c.g * 1.8f, c.b * 1.8f, 1f), 0.45f);
                if ((i & 1) == 0) Streak(shopPos[i], new Color(c.r, c.g, c.b, 0.8f), 0.4f);   // every other one: the shops sit in rows
            }
            // the bulbs by the doors: a small warm halo each (no lake streak: they are small)
            foreach (var pl in ctx.porchLights) Halo(pl, new Color(2.2f, 1.6f, 0.95f, 1f), 0.28f);
            // the houses' lit windows from far off (owner, 3 Dec 2026, night photos from Naina / Cheena Peak: the whole bowl
            // glitters with warm points): a point a little in front of some windows, one storey at a time, shown only past
            // ~180 m (Shaders/LampGlow: uv2.y) where the real lit windows are a pixel or less. Mostly warm, some white
            // tubes / LEDs. The shader keeps the hour's share lit (as NainitalRooms.hlsl), so after midnight most go dark.
            int windowDots = 0;
            foreach (var hb in HouseBoxes)
            {
                uint hs = (uint)(Mathf.RoundToInt(hb.c.x * 7.1f) * 73856093 ^ Mathf.RoundToInt(hb.c.y * 5.3f) * 19349663);
                float Rnd() { hs ^= hs << 13; hs ^= hs >> 17; hs ^= hs << 5; return (hs & 0xFFFFFF) / 16777216f; }
                Quaternion q = Quaternion.Euler(0f, hb.yaw, 0f);
                int floors = Mathf.Clamp(hb.levels, 1, 6);
                bool big = hb.w * hb.d > 70f;
                for (int k = 0; k < floors; k++)
                    for (int side = 0; side < (big ? 2 : 1); side++)
                    {
                        if (Rnd() > 0.7f) continue;
                        int face = (int)(Rnd() * 4f) & 3;
                        bool alongW = (face & 1) == 0;
                        float half = alongW ? hb.d * 0.5f : hb.w * 0.5f, span = alongW ? hb.w : hb.d;
                        Vector3 n = q * (face == 0 ? Vector3.forward : face == 1 ? Vector3.right : face == 2 ? Vector3.back : Vector3.left);
                        Vector3 t = q * (alongW ? Vector3.right : Vector3.forward);
                        Vector3 at = new Vector3(hb.c.x, hb.street + k * BuildingKit.FloorH + 1.55f, hb.c.y) + n * (half + 0.35f) + t * ((Rnd() - 0.5f) * span * 0.7f);
                        float r = Rnd();
                        Color c = r < 0.72f ? new Color(2.4f, 1.62f, 0.86f, 1f) : r < 0.93f ? new Color(2.1f, 1.95f, 1.6f, 1f) : new Color(1.6f, 1.9f, 2.3f, 1f);
                        Halo(at, c * Mathf.Lerp(0.75f, 1.15f, Rnd()), 0.45f, 180f);
                        windowDots++;
                    }
            }
            Debug.Log($"[Nainital] far window lights: {windowDots} on {HouseBoxes.Count} houses");
            var root = new GameObject("Lamp glow (night)").transform;
            root.SetParent(parent, false);
            int idx = 0;
            foreach (var kv in cells)
            {
                var mesh = new Mesh { name = "LampGlow_" + kv.Key.x + "_" + kv.Key.y, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(kv.Value.v);
                mesh.SetColors(kv.Value.c);
                mesh.SetUVs(0, kv.Value.uv);
                mesh.SetUVs(1, kv.Value.uv2);
                mesh.SetTriangles(kv.Value.t, 0);
                mesh.RecalculateBounds();
                var bnd = mesh.bounds;
                bnd.Expand(streaks > 0 ? 600f : 4f);   // the billboards (and the lake streaks, which reach most of the way to the camera) go past their points
                mesh.bounds = bnd;
                string path = Gen + "/" + mesh.name + ".asset";
                if (System.IO.File.Exists(path)) UnityEditor.AssetDatabase.DeleteAsset(path);
                UnityEditor.AssetDatabase.CreateAsset(mesh, path);
                var go = new GameObject(mesh.name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = lampGlowMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                idx++;
            }
            Debug.Log($"[Nainital] lamp glow: {ctx.lampHeads.Count} lamp halos, {shopPos.Length} shop lights, {ctx.porchLights.Count} porch bulbs, {streaks} lake streaks, {idx} meshes");
        }
    }
}
