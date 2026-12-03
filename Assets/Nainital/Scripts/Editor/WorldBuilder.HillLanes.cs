using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// The lanes and stairs up to the houses no mapped road reaches (owner, 3 Dec 2026: "mall road ke upper road ke upar
    /// jo terrain hai till peak..usme bhi roads realistics krdo...same thandi sadak ke upr"; "houses joined to roads";
    /// "exstiing ko disturb na krna"; evening: "jahan road bnd krrhe ho na..wahan se baaki ghro ke liye ek bike chlaane
    /// layak ptli road bnaa dena").
    /// Tools/roads/hill_lanes.py draws them over the real slope into Data/extra_roads.json: "lane" = a cement lane a bike
    /// goes up (2-3 m), "steps" = a stair where no lane can climb. They are NOT added to world.json's roads, so nothing
    /// built from those (traffic, lamps, walls, shops, signs, the road ground) changes:
    /// - in the Roads step, after the roads' own ground is set, the ground under each way is set to its smoothed line
    ///   (samples under a mapped road are left to the road) with two bank rings, and the way is painted into the road
    ///   mask (lanes: the grey cement channel; stairs: grey pavers under the treads) - the houses, built after, stand on it;
    /// - trees, rocks and grass keep off them (BuildTrees, FillGrassMask);
    /// - on the final ground, the stairs get real treads and risers with a collider (BuildHillStairs).
    /// </summary>
    public static partial class WorldBuilder
    {
        [Serializable] class ExtraWay { public string name, kind, area; public float width; public int serves; public float[] pts; }
        [Serializable] class ExtraWays { public ExtraWay[] roads; }

        /// <summary>Every lane and stair as built: centre line every ~1.5 m, half width, a stair or not.</summary>
        internal static readonly List<(Vector2[] line, float half, bool steps)> HillWays = new List<(Vector2[], float, bool)>();
        static Dictionary<long, List<(int w, int s)>> hillWayGrid;
        const float HillCell = 16f;

        static void LoadHillWays()
        {
            HillWays.Clear();
            hillWayGrid = new Dictionary<long, List<(int, int)>>();
            string path = Root + "/Data/extra_roads.json";
            if (!File.Exists(path)) { Debug.Log("[Nainital] hill lanes: no Data/extra_roads.json"); return; }
            var data = JsonUtility.FromJson<ExtraWays>(File.ReadAllText(path));
            if (data?.roads == null) return;
            foreach (var w in data.roads)
            {
                if (w.pts == null || w.pts.Length < 4) continue;
                var line = Resample(Geo.ToPoints(w.pts), 1.5f, false).ToArray();
                if (line.Length < 2) continue;
                int wi = HillWays.Count;
                float half = Mathf.Max(0.8f, w.width * 0.5f);
                HillWays.Add((line, half, w.kind == "steps"));
                for (int s = 0; s + 1 < line.Length; s++)
                {
                    Vector2 mn = Vector2.Min(line[s], line[s + 1]) - Vector2.one * (half + 2f), mx = Vector2.Max(line[s], line[s + 1]) + Vector2.one * (half + 2f);
                    for (int x = Mathf.FloorToInt(mn.x / HillCell); x <= Mathf.FloorToInt(mx.x / HillCell); x++)
                        for (int z = Mathf.FloorToInt(mn.y / HillCell); z <= Mathf.FloorToInt(mx.y / HillCell); z++)
                        {
                            long k = ((long)x << 32) ^ (uint)z;
                            if (!hillWayGrid.TryGetValue(k, out var l)) hillWayGrid[k] = l = new List<(int, int)>();
                            l.Add((wi, s));
                        }
                }
            }
        }

        /// <summary>Is p on a hill lane or stair (within its half width + pad)? pad up to 2 m.</summary>
        internal static bool OnHillWay(Vector2 p, float pad)
        {
            if (hillWayGrid == null || hillWayGrid.Count == 0) return false;
            long k = ((long)Mathf.FloorToInt(p.x / HillCell) << 32) ^ (uint)Mathf.FloorToInt(p.y / HillCell);
            if (!hillWayGrid.TryGetValue(k, out var l)) return false;
            foreach (var (w, s) in l)
            {
                var (line, half, _) = HillWays[w];
                Vector2 a = line[s], ab = line[s + 1] - a;
                float u = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                float r = half + pad;
                if ((p - (a + ab * u)).sqrMagnitude < r * r) return true;
            }
            return false;
        }

        static float[] SmoothLine(float[] g, int rad)
        {
            var o = new float[g.Length];
            for (int i = 0; i < g.Length; i++)
            {
                float s = 0f, ws = 0f;
                for (int j = Mathf.Max(0, i - rad); j <= Mathf.Min(g.Length - 1, i + rad); j++) { float w = rad + 1 - Mathf.Abs(i - j); s += g[j] * w; ws += w; }
                o[i] = s / ws;
            }
            // the ends stay on the ground they join (a road's surface, set just before, or a house's door)
            for (int e = 0; e < Mathf.Min(3, g.Length); e++)
            {
                float k = 1f - e / 3f;
                o[e] = Mathf.Lerp(o[e], g[e], k);
                o[g.Length - 1 - e] = Mathf.Lerp(o[g.Length - 1 - e], g[g.Length - 1 - e], k);
            }
            return o;
        }

        /// <summary>The Roads step, after the roads' own ground: the ground under the lanes and stairs, and their paint.</summary>
        static void BuildHillLanes(WorldCtx ctx)
        {
            LoadHillWays();
            if (HillWays.Count == 0) return;
            var t = ctx.terrain;
            var td = t.terrainData;
            int res = td.heightmapResolution;
            var h = td.GetHeights(0, 0, res, res);
            Vector3 tp = t.transform.position, sz = td.size;
            float sx = (res - 1) / sz.x, sz2 = (res - 1) / sz.z;
            var sum = new float[res * res];
            var cnt = new ushort[res * res];
            var roads = Clearance(ctx);   // the mapped roads keep their own ground
            var roadSample = new Dictionary<int, bool>();
            bool OnRoad(int xi, int zi)
            {
                int k = zi * res + xi;
                if (!roadSample.TryGetValue(k, out bool on)) roadSample[k] = on = roads.Blocked(new Vector2(tp.x + xi / sx, tp.z + zi / sz2), 0.3f);
                return on;
            }
            int bx0 = res, bz0 = res, bx1 = -1, bz1 = -1, kept = 0;

            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - tp.x) * sx));
                int x1 = Mathf.Min(res - 1, Mathf.CeilToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - tp.x) * sx));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - tp.z) * sz2));
                int z1 = Mathf.Min(res - 1, Mathf.CeilToInt((Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - tp.z) * sz2));
                float den = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                if (Mathf.Abs(den) < 1e-6f) return;
                for (int zi = z0; zi <= z1; zi++)
                    for (int xi = x0; xi <= x1; xi++)
                    {
                        float px = tp.x + xi / sx, pz = tp.z + zi / sz2;
                        float w1 = ((b.z - c.z) * (px - c.x) + (c.x - b.x) * (pz - c.z)) / den;
                        float w2 = ((c.z - a.z) * (px - c.x) + (a.x - c.x) * (pz - c.z)) / den;
                        float w3 = 1f - w1 - w2;
                        if (w1 < -1e-4f || w2 < -1e-4f || w3 < -1e-4f) continue;
                        int k = zi * res + xi;
                        if (cnt[k] == ushort.MaxValue) continue;
                        if (OnRoad(xi, zi)) { kept++; continue; }
                        sum[k] += (w1 * a.y + w2 * b.y + w3 * c.y - tp.y) / sz.y;
                        cnt[k]++;
                        if (xi < bx0) bx0 = xi; if (xi > bx1) bx1 = xi;
                        if (zi < bz0) bz0 = zi; if (zi > bz1) bz1 = zi;
                    }
            }

            var lanePaint = new MeshBuilder();
            var stairPaint = new MeshBuilder();
            float laneLen = 0f, stairLen = 0f;
            foreach (var (line, half, steps) in HillWays)
            {
                int n = line.Length;
                var g = new float[n];
                for (int i = 0; i < n; i++) g[i] = ctx.H(line[i]);
                var s = SmoothLine(g, steps ? 2 : 4);   // a lane: even over +-6 m (a bike), a stair: +-3 m
                var mb = steps ? stairPaint : lanePaint;
                Vector3 pl = default, pr = default;
                for (int i = 0; i < n; i++)
                {
                    Vector2 tan = (line[Mathf.Min(i + 1, n - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
                    Vector2 nrm = new Vector2(-tan.y, tan.x);
                    Vector2 l = line[i] + nrm * half, r = line[i] - nrm * half;
                    Vector3 L = new Vector3(l.x, s[i], l.y), R = new Vector3(r.x, s[i], r.y);
                    if (i > 0)
                    {
                        Tri(pl, pr, R); Tri(pl, R, L);
                        mb.Quad(pl, pr, R, L, new Rect(0f, 0f, 1f, 1f), Vector3.up);
                        float d = Vector2.Distance(line[i - 1], line[i]);
                        if (steps) stairLen += d; else laneLen += d;
                    }
                    pl = L; pr = R;
                }
            }

            int set = 0, banked = 0;
            if (bx1 >= 0)
            {
                var delta = new float[res * res];
                var ring = new byte[res * res];
                for (int zi = bz0; zi <= bz1; zi++)
                    for (int xi = bx0; xi <= bx1; xi++)
                    {
                        int k = zi * res + xi;
                        if (cnt[k] == 0) continue;
                        float nv = Mathf.Clamp01(sum[k] / cnt[k]);
                        delta[k] = nv - h[zi, xi];
                        h[zi, xi] = nv;
                        ring[k] = 1;
                        set++;
                    }
                for (int pass = 0; pass < 2; pass++)
                {
                    byte from = (byte)(pass + 1), to = (byte)(pass + 2);
                    float f = pass == 0 ? 0.6f : 0.25f;
                    int gx0 = Mathf.Max(1, bx0 - 2), gx1 = Mathf.Min(res - 2, bx1 + 2), gz0 = Mathf.Max(1, bz0 - 2), gz1 = Mathf.Min(res - 2, bz1 + 2);
                    var add = new List<(int k, float d)>();
                    for (int zi = gz0; zi <= gz1; zi++)
                        for (int xi = gx0; xi <= gx1; xi++)
                        {
                            int k = zi * res + xi;
                            if (ring[k] != 0) continue;
                            float sd = 0f; int c = 0;
                            for (int dz = -1; dz <= 1; dz++)
                                for (int dx = -1; dx <= 1; dx++)
                                {
                                    int q = k + dz * res + dx;
                                    if (ring[q] == from) { sd += pass == 0 ? delta[q] : delta[q] / 0.6f; c++; }
                                }
                            if (c == 0 || OnRoad(xi, zi)) continue;
                            add.Add((k, sd / c));
                        }
                    foreach (var (k, d) in add)
                    {
                        int zi = k / res, xi = k % res;
                        h[zi, xi] = Mathf.Clamp01(h[zi, xi] + d * f);
                        delta[k] = d * f;
                        ring[k] = to;
                        banked++;
                    }
                }
                td.SetHeights(0, 0, h);
                UnityEditor.EditorUtility.SetDirty(td);
            }
            PaintRoadSurface(lanePaint, ChAsphalt);     // grey cement, like the DSA road
            PaintRoadSurface(stairPaint, ChGreyPaver);  // under the treads
            int nSteps = 0; foreach (var w in HillWays) if (w.steps) nSteps++;
            Debug.Log($"[Nainital] hill lanes: {HillWays.Count - nSteps} lanes {laneLen / 1000f:F1} km, {nSteps} stairs {stairLen / 1000f:F1} km; ground: {set} samples set, {banked} banked, {kept} left to the mapped roads");
        }

        /// <summary>Treads and risers on the final ground, each tread level with the ground at its upper edge, so the
        /// smoothed slope under them never shows through; a riser of 0.17 m where it is gentle, up to ~0.28 m on the
        /// steepest. A collider each (the player steps up them); 250 m pieces.</summary>
        static void BuildHillStairs(WorldCtx ctx)
        {
            if (HillWays.Count == 0) return;
            var parent = new GameObject("Hill lanes: stairs").transform;
            parent.SetParent(ctx.worldRoot, false);
            // lifted: the scan at 0.86 read almost black on the treads in the first build's shots (3 Dec)
            var mat = PhotoMaterial("concrete_floor_worn_001", "M_HillStairs", new Color(1.45f, 1.42f, 1.36f), 0.2f) ?? ctx.mats.paver;
            var chunks = new Dictionary<Vector2Int, MeshBuilder>();
            MeshBuilder Chunk(Vector2 p)
            {
                var key = new Vector2Int(Mathf.FloorToInt(p.x / 250f), Mathf.FloorToInt(p.y / 250f));
                if (!chunks.TryGetValue(key, out var mb)) chunks[key] = mb = new MeshBuilder();
                return mb;
            }
            int treads = 0, tallRisers = 0;
            float maxRise = 0f;
            const float Step = 0.25f;
            foreach (var (line, half, steps) in HillWays)
            {
                if (!steps) continue;
                var dense = Resample(line, Step, false);
                int n = dense.Count;
                if (n < 3) continue;
                var gh = new float[n];
                for (int i = 0; i < n; i++) gh[i] = ctx.H(dense[i]);
                int a = 0;
                while (a < n - 1)
                {
                    int look = Mathf.Min(n - 1, a + 4);
                    float grade = Mathf.Abs(gh[look] - gh[a]) / Mathf.Max(Step, (look - a) * Step);
                    float tread = Mathf.Clamp(0.17f / Mathf.Max(grade, 0.05f), 0.28f, 1.2f);
                    int b = Mathf.Min(n - 1, a + Mathf.Max(1, Mathf.RoundToInt(tread / Step)));
                    // where the ground jumps (a bank, a wall's foot) a shorter tread, so no riser stands over ~0.3 m (the first
                    // build, 3 Dec: one of 0.93 m)
                    while (b > a + 1 && Mathf.Abs(gh[b] - gh[a]) > 0.3f) b--;
                    if (Mathf.Abs(gh[b] - gh[a]) > 0.35f) tallRisers++;
                    Vector2 pa = dense[a], pb = dense[b];
                    Vector2 dir = pb - pa;
                    if (dir.sqrMagnitude < 1e-4f) { a = b; continue; }
                    dir.Normalize();
                    Vector2 nrm = new Vector2(-dir.y, dir.x);
                    bool up = gh[b] >= gh[a];
                    float top = Mathf.Max(gh[a], gh[b]) + 0.03f;
                    float low = Mathf.Min(gh[a], gh[b]);
                    maxRise = Mathf.Max(maxRise, top - low);
                    float side = Mathf.Min(Mathf.Min(ctx.H(pa + nrm * half), ctx.H(pa - nrm * half)), Mathf.Min(ctx.H(pb + nrm * half), ctx.H(pb - nrm * half)));
                    float bottom = Mathf.Min(low, side) - 0.25f;
                    var mb = Chunk(pa);
                    Vector3 V(Vector2 p, float y) => new Vector3(p.x, y, p.y);
                    Vector2 aL = pa + nrm * half, aR = pa - nrm * half, bL = pb + nrm * half, bR = pb - nrm * half;
                    float len = Vector2.Distance(pa, pb), w = half * 2f;
                    // the tread (world-scale uvs), the riser on the low end, the two sides
                    mb.Quad(V(aR, top), V(bR, top), V(bL, top), V(aL, top), new Rect(0f, 0f, w, len), Vector3.up);
                    Vector2 rl = up ? aL : bL, rr = up ? aR : bR;
                    Vector3 face = up ? new Vector3(-dir.x, 0f, -dir.y) : new Vector3(dir.x, 0f, dir.y);
                    mb.Quad(V(rr, bottom), V(rl, bottom), V(rl, top), V(rr, top), new Rect(0f, 0f, w, top - bottom), face);
                    mb.Quad(V(aL, bottom), V(bL, bottom), V(bL, top), V(aL, top), new Rect(0f, 0f, len, top - bottom), new Vector3(nrm.x, 0f, nrm.y));
                    mb.Quad(V(bR, bottom), V(aR, bottom), V(aR, top), V(bR, top), new Rect(0f, 0f, len, top - bottom), new Vector3(-nrm.x, 0f, -nrm.y));
                    treads++;
                    a = b;
                }
            }
            int pieces = 0;
            foreach (var kv in chunks)
            {
                ctx.MeshObject($"Stairs {kv.Key.x},{kv.Key.y}", parent, kv.Value, mat, null, false, true);
                pieces++;
            }
            Debug.Log($"[Nainital] hill stairs: {treads} treads in {pieces} pieces, highest riser {maxRise:F2} m, {tallRisers} over 0.35 m (the ground jumps within 0.25 m there)");
        }

        /// <summary>Trees and rocks off the lanes and stairs (entries of 6 floats: x, y, z, type, scale, yaw).</summary>
        static int DropOffHillWays(List<float> data)
        {
            if (HillWays.Count == 0) return 0;
            var o = new List<float>(data.Count);
            int dropped = 0;
            for (int i = 0; i + 5 < data.Count; i += 6)
            {
                if (OnHillWay(new Vector2(data[i], data[i + 2]), 0.8f)) { dropped++; continue; }
                for (int k = 0; k < 6; k++) o.Add(data[i + k]);
            }
            data.Clear();
            data.AddRange(o);
            return dropped;
        }

        /// <summary>A trodden earth path stays off the paved roads: no dirt painted over a carriageway where the path
        /// meets it, and none where it runs right beside one for 30 m or more (Street View, 3 Dec 2026: the bridleway's
        /// last ~200 m at Barapathar and the south path's end lie along Kaladhungi Road / the Haldwani road, and painted
        /// a strip of earth along the highway - owner: "kuch highways ko kaccha road krdiya").</summary>
        static bool[] DirtKeep(WorldCtx ctx, List<Vector2> path)
        {
            var c = Clearance(ctx);
            int n = path.Count;
            var keep = new bool[n];
            var near = new bool[n];
            for (int i = 0; i < n; i++)
            {
                keep[i] = !c.Blocked(path[i], 1.0f);
                near[i] = c.Blocked(path[i], 12f);
            }
            for (int i = 0; i < n;)
            {
                if (!near[i]) { i++; continue; }
                int j = i;
                while (j < n && near[j]) j++;
                if ((j - i) * 2f >= 30f) for (int k = i; k < j; k++) keep[k] = false;
                i = j;
            }
            return keep;
        }
    }
}
