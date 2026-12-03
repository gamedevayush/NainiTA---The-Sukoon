using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Mall Road's shops you walk into (owner, 3 Dec 2026: "nainital waale me jaise tumne interiors bnaaye the kuch..aise hi
    /// 90% mall road ki dukaano bhi krna hai"; then "tum theek krdo sab, perfect krdo"). The nine eateries
    /// (LandmarkBuilder.Eateries.cs) are rooms in their houses that you walk straight into; the shops now are too - not a
    /// room up in the sky you are carried to (a first try that day put one 320 m over each shop and teleported the player).
    /// <para>How: the house loop (WorldBuilder.BuildBuildings) builds an Upper Mall shop house as before - same call, same
    /// random draws - and keeps only what stands above its ground floor (<see cref="TryHollow"/>); its ground floor is built
    /// here. MallShopDressing cuts each front into ~4 m units as before; a unit of such a house that is not a shutter gets
    /// a room behind its front (<see cref="AddUnit"/>): as deep as the house allows before it meets another house of the
    /// data (the generated rows overlap), floor level with the step, its own walls, ceiling, light and goods by the kind of
    /// shop on its board, a counter with the shopkeeper behind it (MallShopKeeper), the shop's goods to buy (Shop) or, for
    /// a cafe or dhaba, tables to sit and order at (Restaurant). Glass fronts get real glass with the door open.</para>
    /// <para>Light: every surface carries its room's light baked into the vertex colour (Shaders/InteriorLit.shader), so
    /// the shops read lit by day and night, near and far, with no real light each; one real light in a room only while the
    /// camera is at or in it (InteriorZone), for the people inside.</para>
    /// <para>The plan is saved to Generated/mall_shops.json; Nainital > Mall Road shops: rebuild in place rebuilds the
    /// rooms from it without a Build World (seconds).</para>
    /// </summary>
    public static class MallShops
    {
        const string PlanPath = WorldBuilder.Gen + "/mall_shops.json";
        const string BankPath = WorldBuilder.Gen + "/MallShops.asset";
        const string AtlasPath = WorldBuilder.Gen + "/Materials/M_Atlas.mat";
        public const string RootName = "Mall Road shops (walk-in)";
        /// <summary>A room less deep than this behind its front stays a shutter (another house of the data stands there).</summary>
        internal const float MinDepth = 1.9f;
        const float FloorH = BuildingKit.FloorH;

        // ================================================================== the plan
        [System.Serializable]
        public class House
        {
            public int id, levels, wall, plinth;
            public float cx, cz, w, d, yaw, streetY, yBase, yTop;
            public float fx, fy, fz;            // the front as BuildingKit.ShopFront gave it (dressing finds the house by it)
            public bool dressed;
            public float floorY = float.NaN, headerTop = float.NaN;
        }

        [System.Serializable]
        public class Unit
        {
            public int house, kind, board, face, seed;
            public string name;
            public float cx, cy, cz, nx, nz, uw, H, ceil, depth, doorX;
            public bool glass;
            public float fu, fv, su, sv;        // the name's letters: face and side colours (atlas uv), as on the board outside
            public float[] panes;               // glass fronts: the glazed panes (x0, x1 pairs along the front)
        }

        [System.Serializable]
        public class Closed
        {
            public int house;
            public float cx, cy, cz, nx, nz, uw;
            public bool bare;                   // no front was dressed here (two fronts on one line): a plain wall
        }

        [System.Serializable]
        class Plan
        {
            public List<House> houses = new List<House>();
            public List<Unit> units = new List<Unit>();
            public List<Closed> closed = new List<Closed>();
        }

        static readonly Dictionary<int, House> houses = new Dictionary<int, House>();
        static readonly Dictionary<int, (Vector2 c, float w, float d, float yaw)> standing = new Dictionary<int, (Vector2, float, float, float)>();
        static readonly List<Vector2[]> obstacles = new List<Vector2[]>();
        static MeshBuilder tempCol = new MeshBuilder();
        static GameObject tempGo;
        static Plan plan = new Plan();
        static int shutByOverlap, bareUnits;

        internal static int HollowCount => houses.Count;

        internal static void Reset()
        {
            houses.Clear();
            standing.Clear();
            obstacles.Clear();
            tempCol = new MeshBuilder();
            tempGo = null;
            plan = new Plan();
            shutByOverlap = bareUnits = 0;
            shutDepths.Clear();
        }

        // ================================================================== before the house loop
        static readonly HashSet<int> dupSkip = new HashSet<int>();
        internal static bool IsDuplicateSkip(int id) => dupSkip.Contains(id);

        /// <summary>
        /// One house where the data has two on one spot (3 Dec 2026 audit: 18 of the 26 shut fronts had another house of the
        /// data standing over the front itself - the satellite footprints of Overture and Google's Open Buildings both there,
        /// the room behind found no depth). Near Upper Mall, of two houses whose rectangles share 45 % or more of the
        /// smaller one, the smaller is left out (in the house loop, after its random picks are drawn, so the rest of the town
        /// stays as it was). An eatery's house and the houses its plan already left out are not touched.
        /// </summary>
        internal static void PlanDuplicates(WorldCtx ctx)
        {
            dupSkip.Clear();
            var h = ctx.world.houses;
            var near = new List<(int id, Vector2 c, float w, float d, Vector2 r, Vector2 f)>();
            for (int i = 0; i + 8 < h.Length; i += 9)
            {
                var c = new Vector2(h[i], h[i + 1]);
                int id = i / 9;
                if (!WorldBuilder.OnUpperMall(ctx, c, 30f) || LandmarkBuilder.IsEateryHouse(id) || LandmarkBuilder.IsEaterySkip(id)) continue;
                Quaternion q = Quaternion.Euler(0f, h[i + 4], 0f);
                Vector3 r = q * Vector3.right, f = q * Vector3.forward;
                near.Add((id, c, h[i + 2], h[i + 3], new Vector2(r.x, r.z), new Vector2(f.x, f.z)));
            }
            bool Inside((int id, Vector2 c, float w, float d, Vector2 r, Vector2 f) b, Vector2 p)
            {
                Vector2 l = p - b.c;
                return Mathf.Abs(Vector2.Dot(l, b.r)) < b.w * 0.5f && Mathf.Abs(Vector2.Dot(l, b.f)) < b.d * 0.5f;
            }
            var pairs = new List<string>();
            for (int a = 0; a < near.Count; a++)
                for (int b = a + 1; b < near.Count; b++)
                {
                    var A = near[a]; var B = near[b];
                    float ra = Mathf.Sqrt(A.w * A.w + A.d * A.d) * 0.5f, rb = Mathf.Sqrt(B.w * B.w + B.d * B.d) * 0.5f;
                    if ((A.c - B.c).sqrMagnitude > (ra + rb) * (ra + rb)) continue;
                    var small = A.w * A.d <= B.w * B.d ? A : B;
                    var big = small.id == A.id ? B : A;
                    if (dupSkip.Contains(small.id) || dupSkip.Contains(big.id)) continue;
                    int inside = 0, all = 0;
                    for (float u = -0.45f; u <= 0.451f; u += 0.1f)
                        for (float v = -0.45f; v <= 0.451f; v += 0.1f)
                        {
                            all++;
                            if (Inside(big, small.c + small.r * (u * small.w) + small.f * (v * small.d))) inside++;
                        }
                    if (inside < all * 0.45f) continue;
                    dupSkip.Add(small.id);
                    pairs.Add($"#{small.id} ({small.w:F1} x {small.d:F1}) in #{big.id} {100 * inside / all}%");
                }
            Debug.Log($"[Nainital] Mall shops plan: {dupSkip.Count} houses of the data left out on the same spot as a bigger one near Upper Mall ({near.Count} there): {string.Join("; ", pairs)}");
        }

        // ================================================================== the house loop
        /// <summary>Every house of the data that stands near Upper Mall (rooms stop where another one begins).</summary>
        internal static void NoteHouse(WorldCtx ctx, int id, Vector2 c, float w, float d, float yaw)
        {
            if (WorldBuilder.OnUpperMall(ctx, c, 60f)) standing[id] = (c, w, d, yaw);
        }

        internal static void ForgetHouse(int id) => standing.Remove(id);

        /// <summary>An OSM footprint built near Upper Mall.</summary>
        internal static void NoteObstacle(WorldCtx ctx, Vector2[] poly)
        {
            if (poly.Length >= 3 && WorldBuilder.OnUpperMall(ctx, poly[0], 60f)) obstacles.Add(poly);
        }

        /// <summary>
        /// From the house loop, in place of BuildingKit.House for an ordinary house: an Upper Mall shop house is built the
        /// same way (same call, so the shared random sequence and its shop front stay as they were) into a scratch
        /// builder, and only what stands above the ground floor is kept; its collider likewise (until the Mall step a
        /// stand-in fills the ground floor, so the steps between see a solid house). Returns false for any other house.
        /// </summary>
        internal static bool TryHollow(WorldCtx ctx, int id, Vector2 c, float w, float d, float yaw, int levels, float gMin, float gMax,
                                       BuildingKit.Style st, MeshBuilder mb, MeshBuilder col)
        {
            if (!st.shop || w < 3.4f || d < 5.2f) return false;
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 F3 = q * Vector3.forward;
            float streetY = gMax - 0.25f;
            Vector2 fm = c + new Vector2(F3.x, F3.z) * (d * 0.5f);
            Vector3 front = new Vector3(fm.x, streetY + 2.75f, fm.y) + F3 * 0.62f;   // BuildingKit.House's ShopFront
            if (!WorldBuilder.OnUpperMall(ctx, new Vector2(front.x, front.z), 9f)) return false;

            var full = new MeshBuilder();
            BuildingKit.House(full, new MeshBuilder(), c, w, d, yaw, levels, gMin, gMax, st, ctx.rng);
            float cut = streetY + FloorH + 0.015f, yBase = gMin - 0.6f, yTop = streetY + levels * FloorH;
            KeepAbove(full, mb, cut);
            // the sunshade slab along the front at the first floor (FacadeWall puts one on every floor line)
            if (levels >= 2)
                mb.Box(new Vector3(fm.x, streetY + FloorH - 0.05f, fm.y) + F3 * 0.3f, new Vector3(w, 0.12f, 0.6f), Quaternion.LookRotation(F3), Atlas.WallSolid(st.wall));
            // colliders: above ColTop as before; below it a stand-in now, the rooms' own pieces in the Mall step
            float colTop = Mathf.Min(yTop, ColTop(streetY));
            if (yTop - colTop > 0.05f) col.Box(new Vector3(c.x, (yTop + colTop) * 0.5f, c.y), new Vector3(w, yTop - colTop, d), q, Vector2.zero);
            tempCol.Box(new Vector3(c.x, (yBase + colTop) * 0.5f, c.y), new Vector3(w, colTop - yBase, d), q, Vector2.zero);
            houses[id] = new House
            {
                id = id, levels = levels, wall = st.wall, plinth = (id * 7 + 3) % 3,
                cx = c.x, cz = c.y, w = w, d = d, yaw = yaw, streetY = streetY, yBase = yBase, yTop = yTop,
                fx = front.x, fy = front.y, fz = front.z,
            };
            return true;
        }

        /// <summary>The house loop's collider of a hollow house starts here (a room's ceiling may reach above the first
        /// floor's line when the road stands higher than the house; the Mall step fills in up to it).</summary>
        static float ColTop(float streetY) => streetY + FloorH + 2.6f;

        /// <summary>Copies the triangles of `src` that reach above `cut` into `dst`.</summary>
        static void KeepAbove(MeshBuilder src, MeshBuilder dst, float cut)
        {
            var map = new int[src.V.Count];
            for (int i = 0; i < map.Length; i++) map[i] = -1;
            for (int t = 0; t + 2 < src.T.Count; t += 3)
            {
                int a = src.T[t], b = src.T[t + 1], e = src.T[t + 2];
                if (Mathf.Max(src.V[a].y, Mathf.Max(src.V[b].y, src.V[e].y)) <= cut) continue;
                foreach (int v in new[] { a, b, e })
                {
                    if (map[v] < 0)
                    {
                        map[v] = dst.V.Count;
                        dst.V.Add(src.V[v]);
                        dst.N.Add(src.N[v]);
                        dst.UV.Add(src.UV[v]);
                        if (dst.C.Count > 0) dst.C.Add(default);
                    }
                    dst.T.Add(map[v]);
                }
            }
        }

        /// <summary>After the house loop: the stand-in collider for the hollow ground floors (the Mall step removes it).</summary>
        internal static void AfterBuildings(WorldCtx ctx, Transform parent)
        {
            if (tempCol.VertexCount > 0) tempGo = ctx.MeshObject("Mall shop ground floors (stand-in until the Mall step)", parent, null, null, tempCol);
            Debug.Log($"[Nainital] Mall shops: {houses.Count} Upper Mall shop houses built from the first floor up, {standing.Count} houses and {obstacles.Count} footprints round them");
        }

        // ================================================================== the dressing (WorldBuilder.MallShopDressing)
        internal static House HouseAtFront(Vector3 pos)
        {
            foreach (var h in houses.Values)
                if ((h.fx - pos.x) * (h.fx - pos.x) + (h.fz - pos.z) * (h.fz - pos.z) < 0.01f) return h;
            return null;
        }

        internal static void BeginDressing()
        {
            if (tempGo) Object.DestroyImmediate(tempGo);
            tempGo = null;
            Physics.SyncTransforms();
        }

        /// <summary>How deep a room behind this unit can go: to 1.6 m short of the house's back (the hill's slope stays
        /// inside the house), and only until another house of the data or a footprint begins.</summary>
        internal static float FreeDepth(House h, Vector3 c, Vector3 nrm, Vector3 along, float uw)
        {
            float maxD = Mathf.Min(h.d - 1.6f, 8.5f);
            for (float z = 0.25f; z <= maxD + 0.001f; z += 0.25f)
                for (int k = 0; k < 5; k++)
                {
                    float x = Mathf.Lerp(-uw * 0.5f + 0.15f, uw * 0.5f - 0.15f, k / 4f);
                    Vector3 p = c + along * x - nrm * z;
                    if (Blocked(h.id, new Vector2(p.x, p.z)) || Solid(p)) return z - 0.3f;
                }
            return maxD;
        }

        static readonly Collider[] probeHits = new Collider[8];

        /// <summary>Anything solid standing there from knee to head height (the town's colliders: the street-wall infill
        /// shops, G.O.A.N. houses and landmarks are not in the data's rectangles; 3 Dec, Hotel Snow View had a neighbour's
        /// windowed wall through its room). The hollow houses' ground floors are empty by now; the ground is not counted.</summary>
        static bool Solid(Vector3 floorPoint)
        {
            int mask = ~((1 << 2) | (1 << 4) | (1 << 8) | (1 << 9) | (1 << VehicleFactory.VehicleLayer));
            int n = Physics.OverlapBoxNonAlloc(floorPoint + Vector3.up * 1.2f, new Vector3(0.12f, 0.7f, 0.12f), probeHits, Quaternion.identity, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!(probeHits[i] is TerrainCollider)) return true;
            return false;
        }

        static bool Blocked(int self, Vector2 p)
        {
            foreach (var kv in standing)
            {
                if (kv.Key == self) continue;
                var (c, w, d, yaw) = kv.Value;
                Vector2 l = p - c;
                if (l.sqrMagnitude > 900f) continue;
                Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                Vector3 r = q * Vector3.right, f = q * Vector3.forward;
                if (Mathf.Abs(l.x * r.x + l.y * r.z) < w * 0.5f - 0.05f && Mathf.Abs(l.x * f.x + l.y * f.z) < d * 0.5f - 0.05f) return true;
            }
            foreach (var poly in obstacles)
                if ((poly[0] - p).sqrMagnitude < 2500f && Geo.PointInPolygon(poly, p)) return true;
            return false;
        }

        static readonly List<float> shutDepths = new List<float>();
        internal static void NoteShutByOverlap(float depth) { shutByOverlap++; shutDepths.Add(depth); }

        internal static void AddUnit(House h, int kind, string name, int board, Glyph3D.Face face, Vector2 front, Vector2 side, Vector3 c, Vector3 nrm, float uw,
                                     float H, float houseFloor, float depth, bool glass, float doorX, List<float> panes)
        {
            Touch(h, c.y, H);
            // under the first floor; a house with floors above may give a low shop a little more (its room reaches into
            // the floor above, hidden by the walls there); a one-storey house never (the room would come up into its roof)
            float lim = houseFloor + FloorH - 0.05f - c.y;
            float ceil = h.levels >= 2 ? Mathf.Clamp(lim, Mathf.Max(H + 0.3f, 2.55f), 3.3f) : Mathf.Clamp(lim, H + 0.05f, 3.3f);
            plan.units.Add(new Unit
            {
                house = h.id, kind = kind, name = name, board = board, face = (int)face, fu = front.x, fv = front.y, su = side.x, sv = side.y,
                seed = Mathf.Abs(Mathf.RoundToInt(c.x * 31.7f) * 7919 ^ Mathf.RoundToInt(c.z * 17.3f)),
                cx = c.x, cy = c.y, cz = c.z, nx = nrm.x, nz = nrm.z, uw = uw, H = H, ceil = ceil, depth = Mathf.Min(depth, MaxDepthFor(kind)),
                glass = glass, doorX = doorX, panes = panes != null ? panes.ToArray() : new float[0],
            });
        }

        internal static void AddClosed(House h, Vector3 c, Vector3 nrm, float uw, float H, bool bare)
        {
            Touch(h, c.y, H);
            if (bare) bareUnits++;
            plan.closed.Add(new Closed { house = h.id, cx = c.x, cy = c.y, cz = c.z, nx = nrm.x, nz = nrm.z, uw = uw, bare = bare });
        }

        static void Touch(House h, float floorY, float H)
        {
            h.dressed = true;
            h.floorY = float.IsNaN(h.floorY) ? floorY : Mathf.Max(h.floorY, floorY);
            float top = floorY + H + 0.32f;
            h.headerTop = float.IsNaN(h.headerTop) ? top : Mathf.Min(h.headerTop, top);
        }

        static float MaxDepthFor(int kind) => Atlas.RoomIsEatery(kind) || Atlas.RoomIsHotel(kind) ? 8.5f : 7f;

        /// <summary>After the dressing: every room, the hollow houses' ground floors, the hill dug out under the rooms, the
        /// plan saved for the quick rebuild.</summary>
        internal static void EndDressing(WorldCtx ctx, Transform parent)
        {
            plan.houses = new List<House>(houses.Values);
            var t0 = System.DateTime.Now;
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(AtlasPath);
            Build(plan, parent, atlas ? atlas : ctx.mats.atlas);
            File.WriteAllText(PlanPath, JsonUtility.ToJson(plan));
            int walk = plan.units.Count, shut = plan.closed.Count;
            var kinds = new Dictionary<int, int>();
            foreach (var u in plan.units) kinds[Family(u.kind)] = kinds.TryGetValue(Family(u.kind), out int n) ? n + 1 : 1;
            int undressed = 0;
            foreach (var h in plan.houses) if (!h.dressed) undressed++;
            Debug.Log($"[Nainital] Mall shops: {walk} walk-in of {walk + shut} units on {plan.houses.Count} houses ({100f * walk / Mathf.Max(1, walk + shut):F0}%); " +
                      $"{shut} shut ({shutByOverlap} for another house behind the front, {bareUnits} plain walls), {undressed} houses with no front dressed; " +
                      $"families clothes {Get(kinds, 0)}, goods {Get(kinds, 1)}, chemist/optical/mobile {Get(kinds, 2)}, bank/travel {Get(kinds, 3)}, hotel {Get(kinds, 4)}, " +
                      $"sweets/bakery {Get(kinds, 5)}, cafes/restaurants {Get(kinds, 6)}; {(System.DateTime.Now - t0).TotalSeconds:F1}s");
            shutDepths.Sort();
            Debug.Log("[Nainital] Mall shops: depth free behind the fronts shut for another house: " + string.Join(" ", shutDepths.ConvertAll(x => x.ToString("F1"))));
        }

        static int Get(Dictionary<int, int> d, int k) => d.TryGetValue(k, out int v) ? v : 0;

        /// <summary>
        /// A step at the end of Build World, after "Ground under the roads" (which banks the ground up beside every road
        /// and undid a dig made in the Mall step: 34 rooms had the hill in them, 3 Dec). The hill comes out from under the
        /// rooms: every height sample inside a hollow house's footprint goes below its lowest room floor, and so does one
        /// inside another building beside it (both hidden in houses). The ground is a grid of 1.46 m, so a sample just
        /// outside a side wall still slopes into the end room: open ground there (not a road) is cut level with the floor,
        /// 1.6 m out at most - a side passage, as hill houses have. The rooms stop 1.6 m short of the back, so the slope up
        /// behind stays inside the house.
        /// </summary>
        internal static void DigLate(WorldCtx ctx)
        {
            if (plan == null || plan.units.Count == 0) return;
            var td = ctx.terrain.terrainData;
            int res = td.heightmapResolution;
            Vector3 size = td.size, tp = ctx.terrain.transform.position;
            float sx = size.x / (res - 1), sz = size.z / (res - 1);
            var roads = WorldBuilder.Clearance(ctx);
            var floorOf = new Dictionary<int, float>();
            var deepest = new Dictionary<int, float>();
            foreach (var u in plan.units)
            {
                floorOf[u.house] = floorOf.TryGetValue(u.house, out float f) ? Mathf.Min(f, u.cy) : u.cy;
                deepest[u.house] = deepest.TryGetValue(u.house, out float dd) ? Mathf.Max(dd, u.depth) : u.depth;
            }
            int houses = 0, samples = 0;
            float most = 0f;
            const float Margin = 1.6f;
            foreach (var h in plan.houses)
            {
                if (!floorOf.TryGetValue(h.id, out float floor)) continue;
                float deep = floor - 0.4f, shelf = floor - 0.05f;
                Quaternion q = Quaternion.Euler(0f, h.yaw, 0f);
                Vector3 r3 = q * Vector3.right, f3 = q * Vector3.forward;
                Vector2 c = new Vector2(h.cx, h.cz), R = new Vector2(r3.x, r3.z), F = new Vector2(f3.x, f3.z);
                float hw = h.w * 0.5f, hd = h.d * 0.5f, roomsTo = hd - deepest[h.id] - 0.6f;
                float ext = Mathf.Sqrt((hw + Margin) * (hw + Margin) + (hd + Margin) * (hd + Margin));
                int x0 = Mathf.Clamp(Mathf.FloorToInt((c.x - ext - tp.x) / sx), 0, res - 1), x1 = Mathf.Clamp(Mathf.CeilToInt((c.x + ext - tp.x) / sx), 0, res - 1);
                int z0 = Mathf.Clamp(Mathf.FloorToInt((c.y - ext - tp.z) / sz), 0, res - 1), z1 = Mathf.Clamp(Mathf.CeilToInt((c.y + ext - tp.z) / sz), 0, res - 1);
                int w = x1 - x0 + 1, hgt = z1 - z0 + 1;
                if (w < 2 || hgt < 2) continue;
                var hs = td.GetHeights(x0, z0, w, hgt);
                bool changed = false;
                for (int zi = 0; zi < hgt; zi++)
                    for (int xi = 0; xi < w; xi++)
                    {
                        var p = new Vector2(tp.x + (x0 + xi) * sx, tp.z + (z0 + zi) * sz);
                        Vector2 l = p - c;
                        float lx = Vector2.Dot(l, R), lz = Vector2.Dot(l, F);   // lz > 0 towards the front
                        float target;
                        if (Mathf.Abs(lx) < hw - 0.05f && Mathf.Abs(lz) < hd - 0.05f) target = deep;
                        else if (Mathf.Abs(lx) < hw + Margin && lz < hd - 0.3f && lz > roomsTo && Mathf.Abs(lz) < hd + Margin)
                        {
                            if (Blocked(h.id, p)) target = deep;                 // under the house beside it
                            else if (!roads.Blocked(p, 0.6f)) target = shelf;    // open ground beside the rooms
                            else continue;
                        }
                        else continue;
                        float y = tp.y + hs[zi, xi] * size.y;
                        if (y <= target) continue;
                        most = Mathf.Max(most, y - target);
                        hs[zi, xi] = Mathf.Clamp01((target - tp.y) / size.y);
                        changed = true;
                        samples++;
                    }
                if (changed) { td.SetHeights(x0, z0, hs); houses++; }
            }
            Debug.Log($"[Nainital] Mall shops: the hill out from under the rooms of {houses} houses ({samples} samples, at most {most:F1} m)");
        }

        // ================================================================== the quick rebuild
        [MenuItem("Nainital/Mall Road shops: rebuild in place (quick look)", priority = 31)]
        public static void RebuildInPlace()
        {
            if (!File.Exists(PlanPath)) { Debug.LogError("[Nainital] Mall shops: no " + PlanPath + " - run Build World once"); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != WorldBuilder.ScenePath) scene = EditorSceneManager.OpenScene(WorldBuilder.ScenePath);
            var p = JsonUtility.FromJson<Plan>(File.ReadAllText(PlanPath));
            var old = GameObject.Find(RootName);
            Transform parent = old ? old.transform.parent : null;
            if (old) Object.DestroyImmediate(old);
            Build(p, parent, AssetDatabase.LoadAssetAtPath<Material>(AtlasPath));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Nainital] Mall shops: rebuilt in place, {p.units.Count} rooms");
        }

        // ================================================================== building from the plan
        enum M { Paint, Plain, Gloss, Metal, Cloth, Planks, Tiles1, Tiles2, Concrete, Stone, Letters, Glass, Glow, Count }
        const int Baked = (int)M.Glass;   // the materials before Glass carry the baked room light

        static Material[] mats;
        static AssetBank bank;

        sealed class Kit
        {
            public readonly MeshBuilder[] mb = new MeshBuilder[(int)M.Count];
            public readonly MeshBuilder col = new MeshBuilder(), shell = new MeshBuilder();
            public Kit() { for (int i = 0; i < mb.Length; i++) mb[i] = new MeshBuilder(); }
        }

        static void Build(Plan p, Transform parent, Material atlas)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(BankPath)) AssetDatabase.DeleteAsset(BankPath);
            bank = ScriptableObject.CreateInstance<AssetBank>();
            AssetDatabase.CreateAsset(bank, BankPath);
            MakeMaterials(atlas);
            var root = new GameObject(RootName).transform;
            if (parent) root.SetParent(parent, false);
            var roomsRoot = new GameObject("Rooms").transform;
            roomsRoot.SetParent(root, false);
            roofsRoot = new GameObject("Rain roofs").transform;
            roofsRoot.SetParent(root, false);
            var kits = new Dictionary<Vector2Int, Kit>();
            Kit KitAt(float x, float z)
            {
                var key = new Vector2Int(Mathf.FloorToInt(x / 45f), Mathf.FloorToInt(z / 45f));
                if (!kits.TryGetValue(key, out var k)) kits[key] = k = new Kit();
                return k;
            }
            var byId = new Dictionary<int, House>();
            foreach (var h in p.houses) byId[h.id] = h;

            // the upper edge of each house's ground floor: above its highest room ceiling
            var upper = new Dictionary<int, float>();
            foreach (var h in p.houses) upper[h.id] = h.streetY + FloorH + 0.015f;
            foreach (var u in p.units) if (byId.ContainsKey(u.house)) upper[u.house] = Mathf.Max(upper[u.house], u.cy + u.ceil + 0.12f);

            foreach (var h in p.houses) HouseShell(h, upper[h.id], p, KitAt(h.cx, h.cz), atlas);
            foreach (var cl in p.closed)
                if (byId.TryGetValue(cl.house, out var h)) ClosedUnit(cl, h, upper[h.id], KitAt(h.cx, h.cz));
            int rooms = 0;
            foreach (var u in p.units)
            {
                if (!byId.TryGetValue(u.house, out var h)) continue;
                var room = new Room(u, h, upper[h.id], KitAt(u.cx, u.cz), roomsRoot);
                room.Make();
                rooms++;
            }

            var meshes = new GameObject("Meshes").transform;
            meshes.SetParent(root, false);
            foreach (var kv in kits)
            {
                string tag = kv.Key.x + "," + kv.Key.y;
                EmitRooms(kv.Value, "Mall shop rooms " + tag, meshes);
                if (kv.Value.shell.VertexCount > 0)
                {
                    var go = Obj("Mall shop ground floors " + tag, meshes, kv.Value.shell, new[] { atlas }, true);
                    go.isStatic = true;
                }
                if (kv.Value.col.VertexCount > 0)
                {
                    var cgo = new GameObject("Mall shop colliders " + tag);
                    cgo.transform.SetParent(meshes, false);
                    cgo.AddComponent<MeshCollider>().sharedMesh = Save(kv.Value.col.ToMesh("Mall shop colliders " + tag));
                }
            }
            AssetDatabase.SaveAssets();
        }

        static Mesh Save(Mesh m)
        {
            AssetDatabase.AddObjectToAsset(m, bank);
            return m;
        }

        static GameObject Obj(string name, Transform parent, MeshBuilder mb, Material[] mm, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Save(mb.ToMesh(name));
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mm;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        /// <summary>One renderer per map cell, one submesh per material; culled when small on screen.</summary>
        static void EmitRooms(Kit k, string name, Transform parent)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var c = new List<Color32>();
            var subs = new List<List<int>>();
            var used = new List<Material>();
            for (int m = 0; m < (int)M.Count; m++)
            {
                var b = k.mb[m];
                if (b.VertexCount == 0) continue;
                while (b.C.Count < b.V.Count) b.C.Add(new Color32(255, 255, 255, 0));
                int off = v.Count;
                v.AddRange(b.V); n.AddRange(b.N); uv.AddRange(b.UV); c.AddRange(b.C);
                var t = new List<int>(b.T.Count);
                foreach (int i in b.T) t.Add(i + off);
                subs.Add(t);
                used.Add(mats[m]);
            }
            if (v.Count == 0) return;
            var mesh = new Mesh { name = name };
            if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetColors(c);
            mesh.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Save(mesh);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = used.ToArray();
            r.shadowCastingMode = ShadowCastingMode.Off;
            var lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.018f, new Renderer[] { r }) });
            lod.RecalculateBounds();
        }

        // ------------------------------------------------------------------ the hollow houses' ground floors
        static void HouseShell(House h, float upperBottom, Plan p, Kit k, Material atlas)
        {
            Quaternion q = Quaternion.Euler(0f, h.yaw, 0f);
            Vector3 F3 = q * Vector3.forward, R3 = q * Vector3.right;
            Vector2 c = new Vector2(h.cx, h.cz);
            Vector2 R = new Vector2(R3.x, R3.z) * (h.w * 0.5f), F = new Vector2(F3.x, F3.z) * (h.d * 0.5f);
            Vector2 fl = c - R + F, fr = c + R + F, br = c + R - F, bl = c - R - F;
            var st = new BuildingKit.Style { wall = h.wall, shop = false, litChance = 0.45f };
            var rng = new System.Random(h.id * 7919 + 11);
            float top = h.streetY + FloorH;
            // sides and back as BuildingKit builds them (windows with a room behind on the ground floor), the plinths
            BuildingKit.FacadeWall(k.shell, fr, br, h.yBase, top, h.streetY, R3, st, rng, false);
            BuildingKit.FacadeWall(k.shell, br, bl, h.yBase, top, h.streetY, -F3, st, rng, false);
            BuildingKit.FacadeWall(k.shell, bl, fl, h.yBase, top, h.streetY, -R3, st, rng, false);
            int plinth = h.plinth == 0 ? Atlas.MatStone : h.plinth == 1 ? Atlas.MatConcrete : Atlas.MatDarkStone;
            BuildingKit.WallFoot(k.shell, fr, br, R3, h.yBase, h.streetY, plinth, false);
            BuildingKit.WallFoot(k.shell, br, bl, -F3, h.yBase, h.streetY, plinth, false);
            BuildingKit.WallFoot(k.shell, bl, fl, -R3, h.yBase, h.streetY, plinth, false);
            Vector2 wallUV = Atlas.WallSolid(h.wall);
            Vector3 L3(Vector2 v, float y) => new Vector3(v.x, y, v.y);
            if (!h.dressed)
            {
                // no front of it was dressed (it stood behind another one): its ground floor closed, as an ordinary house's
                BuildingKit.FacadeWall(k.shell, fl, fr, h.yBase, top, h.streetY, F3, st, rng, true);
            }
            else
            {
                // the front between the shop fronts' headers and the first floor, and from the foot up to the step
                float bandLo = h.headerTop - 0.02f, bandHi = Mathf.Max(top, upperBottom) + 0.02f;
                if (bandHi - bandLo > 0.02f)
                    k.shell.Quad(L3(fl, bandLo) + F3 * 0.015f, L3(fr, bandLo) + F3 * 0.015f, L3(fr, bandHi) + F3 * 0.015f, L3(fl, bandHi) + F3 * 0.015f, wallUV, F3);
                float foot = h.floorY - 0.05f;
                if (foot - h.yBase > 0.02f)
                    k.shell.Quad(L3(fl, h.yBase) + F3 * 0.01f, L3(fr, h.yBase) + F3 * 0.01f, L3(fr, foot) + F3 * 0.01f, L3(fl, foot) + F3 * 0.01f,
                                 new Rect(Atlas.MaterialUV(plinth), Vector2.zero), F3);
            }
            // colliders: the floors above up to where the house loop's collider starts, then whatever of the ground floor
            // the rooms leave
            float colTop = Mathf.Min(h.yTop, ColTop(h.streetY));
            if (colTop - upperBottom > 0.02f)
                k.col.Box(L3(c, (upperBottom + colTop) * 0.5f), new Vector3(h.w, colTop - upperBottom, h.d), q, Vector2.zero);
            var spans = new List<(float a, float b)>();
            Vector3 fm = L3(c + F, 0f);
            foreach (var u in p.units) if (u.house == h.id) spans.Add(SpanOf(u.cx, u.cz, u.uw, fm, R3));
            foreach (var cl in p.closed) if (cl.house == h.id) spans.Add(SpanOf(cl.cx, cl.cz, cl.uw, fm, R3));
            spans.Sort((x, y) => x.a.CompareTo(y.a));
            float at = -h.w * 0.5f;
            void Solid(float a, float b)
            {
                if (b - a < 0.005f) return;
                Vector3 mid = fm + R3 * ((a + b) * 0.5f) - F3 * (h.d * 0.5f);
                k.col.Box(new Vector3(mid.x, (h.yBase + upperBottom) * 0.5f, mid.z), new Vector3(b - a, upperBottom - h.yBase, h.d), q, Vector2.zero);
            }
            foreach (var s in spans) { Solid(at, s.a); at = Mathf.Max(at, s.b); }
            Solid(at, h.w * 0.5f);
            // a roof the rain stops on (it falls through the town's roofs; WeatherSystem's drops collide with this layer only)
            var rain = new GameObject("Rain roof (shop house " + h.id + ")") { layer = VehicleFactory.VehicleLayer };
            rain.transform.SetParent(roofsRoot, false);
            rain.transform.SetPositionAndRotation(L3(c, upperBottom + 0.2f), q);
            rain.AddComponent<BoxCollider>().size = new Vector3(h.w, 0.3f, h.d);
        }

        static Transform roofsRoot;

        static (float a, float b) SpanOf(float x, float z, float uw, Vector3 fm, Vector3 R3)
        {
            float m = Vector3.Dot(new Vector3(x, 0f, z) - new Vector3(fm.x, 0f, fm.z), R3);
            return (m - uw * 0.5f, m + uw * 0.5f);
        }

        /// <summary>A unit with no room: solid behind its front; a plain wall where no front was dressed.</summary>
        static void ClosedUnit(Closed cl, House h, float upperBottom, Kit k)
        {
            Vector3 nrm = new Vector3(cl.nx, 0f, cl.nz), along = Vector3.Cross(Vector3.up, nrm);
            Vector3 c = new Vector3(cl.cx, cl.cy, cl.cz);
            Quaternion q = Quaternion.LookRotation(-nrm);
            Vector3 mid = c - nrm * (h.d * 0.5f);
            k.col.Box(new Vector3(mid.x, (h.yBase + upperBottom) * 0.5f, mid.z), new Vector3(cl.uw, upperBottom - h.yBase, h.d), q, Vector2.zero);
            if (cl.bare)
            {
                Vector3 a = c - along * (cl.uw * 0.5f) + nrm * 0.012f, b = c + along * (cl.uw * 0.5f) + nrm * 0.012f;
                float lo = h.yBase, hi = upperBottom + 0.02f;
                k.shell.Quad(new Vector3(a.x, lo, a.z), new Vector3(b.x, lo, b.z), new Vector3(b.x, hi, b.z), new Vector3(a.x, hi, a.z), Atlas.WallSolid(h.wall), nrm);
            }
        }

        // ------------------------------------------------------------------ materials
        static void MakeMaterials(Material atlas)
        {
            mats = new Material[(int)M.Count];
            mats[(int)M.Paint] = IntMat("Paint", null, "white_rough_plaster", 0.12f, 0f, 0.45f);
            mats[(int)M.Plain] = IntMat("Plain", null, null, 0.28f, 0f, 0f);
            mats[(int)M.Gloss] = IntMat("Gloss", null, null, 0.8f, 0f, 0f);
            mats[(int)M.Metal] = IntMat("Metal", null, null, 0.66f, 0.85f, 0f);
            mats[(int)M.Cloth] = IntMat("Cloth", null, "plastered_wall_04", 0.05f, 0f, 0.35f);
            mats[(int)M.Planks] = IntMat("Planks", "brown_planks_04", "brown_planks_04", 0.32f, 0f, 1f);
            mats[(int)M.Tiles1] = IntMat("Tiles1", null, null, 0.85f, 0f, 0f, TileTexture(1));
            mats[(int)M.Tiles2] = IntMat("Tiles2", null, null, 0.85f, 0f, 0f, TileTexture(2));
            mats[(int)M.Concrete] = IntMat("Concrete", "concrete_floor_worn_001", "concrete_floor_worn_001", 0.2f, 0f, 1f);
            mats[(int)M.Stone] = IntMat("Stone", "old_stone_wall", "old_stone_wall", 0.1f, 0f, 1f);
            mats[(int)M.Letters] = IntMat("Letters", null, null, 0.35f, 0f, 0f, atlas ? atlas.GetTexture("_BaseMap") : null);
            mats[(int)M.Glass] = GlassMat();
            mats[(int)M.Glow] = GlowMat();
            AssetDatabase.SaveAssets();
        }

        /// <summary>The room light's colour and strength (the baked light in the vertex alpha times this, times 2).</summary>
        static readonly Color RoomLight = new Color(1f, 0.9f, 0.76f) * 0.85f;

        static Material IntMat(string key, string albedo, string normal, float smooth, float metal, float bump, Texture tex = null)
        {
            string path = WorldBuilder.Gen + "/M_Shop" + key + ".mat";
            var shader = Shader.Find("Nainital/InteriorLit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            else if (shader) m.shader = shader;
            const string dir = "Assets/Nainital/Data/PBR/";
            if (albedo != null) tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + albedo + "_albedo.png");
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_OcclusionStrength", 0.45f);
            m.SetColor("_EmissionColor", RoomLight);
            if (albedo != null || key.StartsWith("Tiles")) { m.SetFloat("_SmoothnessTextureChannel", 1f); m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"); }
            else { m.SetFloat("_SmoothnessTextureChannel", 0f); m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"); }
            if (normal != null)
            {
                string np = dir + normal + "_normal.png";
                var imp = AssetImporter.GetAtPath(np) as TextureImporter;
                if (imp && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
                var nt = AssetDatabase.LoadAssetAtPath<Texture2D>(np);
                if (nt) { m.SetTexture("_BumpMap", nt); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); }
            }
            else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Neutral floor tiles (tinted per room): 1 a checkerboard of 0.3 m, 2 square 0.6 m tiles with grout; a little
        /// tone per tile, glossy tiles, dull grout (smoothness in the alpha).</summary>
        static Texture2D TileTexture(int kind)
        {
            string path = WorldBuilder.Gen + "/T_ShopTiles" + kind + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (old) return old;
            const int N = 256;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "T_ShopTiles" + kind };
            var px = new Color[N * N];
            var rnd = new System.Random(kind * 131 + 7);
            int cells = kind == 1 ? 2 : 4, cs = N / cells;
            var tone = new float[cells * cells];
            for (int i = 0; i < tone.Length; i++) tone[i] = 0.94f + (float)rnd.NextDouble() * 0.08f;
            Color a = new Color(0.93f, 0.92f, 0.9f), b = kind == 1 ? new Color(0.16f, 0.16f, 0.17f) : new Color(0.86f, 0.85f, 0.82f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int tx = x / cs, ty = y / cs, lx = x % cs, ly = y % cs;
                    Color c = kind == 1 ? (((tx + ty) & 1) == 0 ? a : b) : ((tx * 7 + ty * 3) % 5 == 0 ? b : a);
                    c *= tone[ty * cells + tx];
                    float nz = (Mathf.PerlinNoise(x * 0.07f, y * 0.07f) - 0.5f) * 0.05f;
                    c += new Color(nz, nz, nz, 0f);
                    bool grout = lx < 2 || ly < 2;
                    if (grout) c = kind == 1 ? c * 0.85f : new Color(0.56f, 0.55f, 0.52f);
                    c.a = grout ? 0.1f : 0.65f;
                    px[y * N + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply(true);
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        static Material GlassMat()
        {
            string path = WorldBuilder.Gen + "/M_ShopGlass.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.SetColor("_BaseColor", new Color(0.72f, 0.82f, 0.84f, 0.08f));   // (0.14 / 0.95: the sky's reflection washed the shops out by day)
            m.SetFloat("_Smoothness", 0.86f);
            m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material GlowMat()
        {
            string path = WorldBuilder.Gen + "/M_ShopGlow.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            var c = new Color(1f, 0.96f, 0.88f);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.5f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * 2.6f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ what each kind sells
        /// <summary>0 clothes, 1 goods on shelves, 2 chemist / optician / phones, 3 bank / travel desk, 4 hotel, 5 sweets /
        /// bakery, 6 cafes and restaurants (you sit and order).</summary>
        static int Family(int kind)
        {
            switch (kind)
            {
                case Atlas.RoomShawls: case Atlas.RoomWoollens: case Atlas.RoomFashion: case Atlas.RoomEthnic: return 0;
                case Atlas.RoomGiftGallery: case Atlas.RoomSouvenir: case Atlas.RoomTibetanCraft: case Atlas.RoomCandles:
                case Atlas.RoomBags: case Atlas.RoomFootwear: case Atlas.RoomLocalProduce: case Atlas.RoomBooks: return 1;
                case Atlas.RoomPharmacy: case Atlas.RoomOptical: case Atlas.RoomMobile: return 2;
                case Atlas.RoomBank: case Atlas.RoomTravel: return 3;
                case Atlas.RoomHotelDesk: case Atlas.RoomHotelHeritage: return 4;
                case Atlas.RoomBakery: case Atlas.RoomSweets: return 5;
                default: return 6;
            }
        }

        static string[] GoodsFor(int kind)
        {
            switch (kind)
            {
                case Atlas.RoomShawls: case Atlas.RoomWoollens: return new[] { "wool_shawl", "wool_sweater", "wool_muffler", "wool_gloves", "wool_socks", "wool_blanket" };
                case Atlas.RoomFashion: return new[] { "outfit_maroon", "outfit_mustard", "outfit_olive", "outfit_winter", "outfit_pahadi" };
                case Atlas.RoomEthnic: return new[] { "outfit_pahadi", "wool_shawl", "outfit_maroon", "wool_muffler" };
                case Atlas.RoomGiftGallery: case Atlas.RoomSouvenir: return new[] { "souv_snowglobe", "souv_boat", "souv_magnet", "toy_monkey", "toy_ropeway", "souv_bell" };
                case Atlas.RoomTibetanCraft: return new[] { "souv_bell", "souv_boat", "souv_magnet", "wool_shawl" };
                case Atlas.RoomCandles: return new[] { "candle_rose", "candle_jar", "candle_lake", "candle_set" };
                case Atlas.RoomBags: return new[] { "umbrella_black", "umbrella_rainbow", "umbrella_raincoat", "bag_backpack" };
                case Atlas.RoomFootwear: return new[] { "gym_shoes", "bag_backpack", "gym_bottle", "gym_mat", "gym_dumbbells" };
                case Atlas.RoomLocalProduce: return new[] { "fruit_apples", "fruit_basket", "now_banana", "now_peach", "sweet_balmithai" };
                case Atlas.RoomBooks: return new[] { "book_corbett", "book_trek", "book_comics", "book_diary" };
                case Atlas.RoomPharmacy: return new[] { "med_firstaid", "med_balm", "med_vicks", "now_painkiller", "now_ors" };
                case Atlas.RoomMobile: return new[] { "svc_recharge_small", "svc_recharge_big", "gadget_earphones", "gadget_powerbank", "gadget_cover" };
                case Atlas.RoomBakery: return new[] { "bakery_plumcake", "bakery_cookies", "bakery_bread", "now_patties", "now_pastry" };
                case Atlas.RoomSweets: return new[] { "sweet_balmithai", "sweet_singori", "now_balmithai", "now_jalebi" };
            }
            return null;
        }

        static string[] Menu(int kind)
        {
            switch (kind)
            {
                case Atlas.RoomCafe: return new[] { "meal_coffee", "meal_sandwich", "meal_pastry", "meal_shake", "meal_maggi" };
                case Atlas.RoomIceCream: return new[] { "meal_icecream", "meal_softy", "meal_shake", "meal_waffle" };
                case Atlas.RoomFastFood: return new[] { "meal_burger", "meal_fries", "meal_pizza", "meal_shake", "meal_momos" };
                case Atlas.RoomRestTibetan: return new[] { "meal_momos", "meal_thukpa", "meal_maggi", "meal_chai" };
                case Atlas.RoomRestPunjabi: return new[] { "meal_thali", "meal_paratha", "meal_chole", "meal_rajma", "meal_dalmakhani", "meal_chai" };
                case Atlas.RoomRestMulti: return new[] { "meal_paneer", "meal_biryani", "meal_pizza", "meal_pasta", "meal_chai" };
                default: return new[] { "meal_thali", "meal_paratha", "meal_pakode", "meal_bhatt", "meal_chai" };
            }
        }

        static Color Hx(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        static float S01(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        // ================================================================== one room
        sealed class Room
        {
            readonly Unit u;
            readonly House h;
            readonly Kit k;
            readonly System.Random r;
            readonly Vector3 O, X, Z, N;
            readonly Quaternion q;
            readonly float hw, D, Hc, upperBottom;
            readonly int fam;
            readonly int[] start = new int[(int)M.Count];
            readonly List<(Vector3 p, float i, float rad)> lamps = new List<(Vector3, float, float)>();
            readonly Transform root;
            float aisle;
            int side;            // the counter's side (+1 / -1 along X): away from the door
            int dside;           // the side a glass front's door is on (0: open front or the door in the middle)
            /// <summary>Nothing stands on the door's side nearer the front than this (3 Dec: 64 of 102 doorways were blocked
            /// by the shelves, rails and tables along that wall).</summary>
            const float DoorZ = 1.5f;
            Vector3 keeper;      // where the shopkeeper stands
            Vector3 till;        // the counter's customer side (the Shop to buy from)
            float cx0, cx1, czc; // the counter's ends along x and its middle in z

            public Room(Unit unit, House house, float upper, Kit kit, Transform parent)
            {
                u = unit; h = house; k = kit; upperBottom = upper;
                r = new System.Random(u.seed);
                N = new Vector3(u.nx, 0f, u.nz).normalized;
                X = Vector3.Cross(Vector3.up, N);
                Z = -N;
                O = new Vector3(u.cx, u.cy, u.cz);
                q = Quaternion.LookRotation(Z);
                hw = u.uw * 0.5f - 0.1f;
                D = u.depth;
                Hc = u.ceil;
                fam = Family(u.kind);
                for (int m = 0; m < start.Length; m++) start[m] = k.mb[m].VertexCount;
                root = new GameObject("Shop " + u.name).transform;
                root.SetParent(parent, false);
                root.SetPositionAndRotation(O, q);
                aisle = u.glass ? Mathf.Clamp(u.doorX, -hw + 0.6f, hw - 0.6f) : 0f;
                side = aisle > 0.05f ? -1 : aisle < -0.05f ? 1 : ((u.seed & 1) == 0 ? 1 : -1);
                dside = u.glass && Mathf.Abs(aisle) > 0.3f ? (aisle > 0f ? 1 : -1) : 0;
            }

            // ---- primitives, in the room's frame: x across (X), y up, z in from the front (Z)
            Vector3 P(float x, float y, float z) => O + X * x + Vector3.up * y + Z * z;
            MeshBuilder B(M m) => k.mb[(int)m];

            void Fill(MeshBuilder mb, int from, Color t)
            {
                var c = (Color32)t;
                c.a = 0;
                while (mb.C.Count < from) mb.C.Add(new Color32(255, 255, 255, 0));
                while (mb.C.Count < mb.V.Count) mb.C.Add(c);
            }

            void BoxW(M m, Vector3 c, Vector3 s, Quaternion rot, Color t, float rep = 1f)
            {
                var mb = B(m);
                int s0 = mb.VertexCount;
                Vector3 hh = s * 0.5f, x = rot * Vector3.right * hh.x, y = rot * Vector3.up * hh.y, z = rot * Vector3.forward * hh.z;
                Rect R(float a, float b) => new Rect(0f, 0f, a / rep, b / rep);
                mb.Quad(c + z - x - y, c + z + x - y, c + z + x + y, c + z - x + y, R(s.x, s.y), z);
                mb.Quad(c - z + x - y, c - z - x - y, c - z - x + y, c - z + x + y, R(s.x, s.y), -z);
                mb.Quad(c + x + z - y, c + x - z - y, c + x - z + y, c + x + z + y, R(s.z, s.y), x);
                mb.Quad(c - x - z - y, c - x + z - y, c - x + z + y, c - x - z + y, R(s.z, s.y), -x);
                mb.Quad(c + y - x - z, c + y + x - z, c + y + x + z, c + y - x + z, R(s.x, s.z), y);
                mb.Quad(c - y - x + z, c - y + x + z, c - y + x - z, c - y - x - z, R(s.x, s.z), -y);
                Fill(mb, s0, t);
            }

            /// <summary>A box from its local centre (x, y, z) and size along x, y, z.</summary>
            void Box(M m, float x, float y, float z, float sx, float sy, float sz, Color t, float rep = 1f) =>
                BoxW(m, P(x, y, z), new Vector3(sx, sy, sz), q, t, rep);

            void Cyl(M m, Vector3 b, float r0, float r1, float ht, int seg, Color t, bool cap = true)
            {
                var mb = B(m);
                int s0 = mb.VertexCount;
                mb.Cylinder(b, r0, r1, ht, seg, Vector2.zero, cap, false);
                Fill(mb, s0, t);
            }

            void Sph(M m, Vector3 c, Vector3 radii, Color t, int seg = 8, int rings = 5)
            {
                var mb = B(m);
                int s0 = mb.VertexCount;
                mb.Sphere(c, radii, seg, rings, Vector2.zero);
                Fill(mb, s0, t);
            }

            void Lmb(M m, Vector3 a, Vector3 b, float rad, Color t, int seg = 5)
            {
                var mb = B(m);
                int s0 = mb.VertexCount;
                mb.Limb(a, b, rad, rad, seg, Vector2.zero, true);
                Fill(mb, s0, t);
            }

            void Col(float x, float y, float z, float sx, float sy, float sz) => k.col.Box(P(x, y, z), new Vector3(sx, sy, sz), q, Vector2.zero);

            void Lamp(float x, float y, float z, float i = 1f, float rad = 2.3f) => lamps.Add((P(x, y, z), i, rad));

            Color Pick(Color[] p) => p[r.Next(p.Length)];
            float Rf(float a, float b) => a + (float)r.NextDouble() * (b - a);
            Color Vary(Color c, float amt = 0.06f) { float f = 1f + Rf(-amt, amt); return new Color(c.r * f, c.g * f, c.b * f, 1f); }

            // ================================================================== the room
            public void Make()
            {
                Shell();
                switch (fam)
                {
                    case 0: Clothes(); break;
                    case 1: Goods(); break;
                    case 2: Counters(); break;
                    case 3: Office(); break;
                    case 4: Hotel(); break;
                    case 5: SweetShop(); break;
                    default: Dining(); break;
                }
                NameBoard();
                Lights();
                Bake();
                People();
                Shutter();
            }

            /// <summary>A rolling shutter over the whole front, down at night (owner, 3 Dec 2026 night: "11 pm se 11:30 pm tk
            /// dukaain bnd sab"; ShopShutter, TownClock): outside the glass, its collider only while it is down.</summary>
            void Shutter()
            {
                var sgo = new GameObject("Shutter " + u.name);
                sgo.transform.SetParent(root, true);
                sgo.transform.SetPositionAndRotation(P(0f, 0f, -0.2f), Quaternion.LookRotation(N));
                var sh = sgo.AddComponent<ShopShutter>();
                sh.width = u.uw - 0.02f;
                sh.height = u.H;
                sh.depthInside = D;
                sh.material = WorldBuilder.ShutterMaterial();
                sh.hoursFrom = root;
            }

            static readonly Color White = new Color(0.95f, 0.94f, 0.91f), Cream = Hx("EFE6D2"), WoodTint = new Color(0.85f, 0.74f, 0.62f),
                                  DarkWood = new Color(0.42f, 0.3f, 0.22f), Steel = new Color(0.75f, 0.76f, 0.78f), Black = new Color(0.08f, 0.08f, 0.08f);

            // ---- floor, walls, ceiling, the lintel over the opening, skirting; the colliders of the room
            M floorM, backM = M.Paint;
            Color floorT, wallT, backT, ceilT = White;
            float floorRep = 2f;

            void Finishes()
            {
                floorM = M.Tiles2; floorT = Hx("E8E2D6"); floorRep = 2.4f; wallT = Cream;
                switch (fam)
                {
                    case 0:
                        if (u.kind == Atlas.RoomWoollens || u.kind == Atlas.RoomShawls) { floorM = M.Planks; floorT = WoodTint; floorRep = 2f; backM = M.Planks; backT = Hx("C9AE92"); }
                        wallT = Pick(new[] { Hx("F1E7D6"), Hx("EADFCB"), Hx("E9E3DA"), Hx("F2E2D0") });
                        break;
                    case 1:
                        wallT = Pick(new[] { Hx("F0E4C8"), Hx("E8D7BA"), Hx("EDE3D3"), Hx("DCE6DA"), Hx("F2DCC2") });
                        if (u.kind == Atlas.RoomTibetanCraft) { wallT = Hx("9E3B2C"); floorM = M.Planks; floorT = WoodTint; floorRep = 2f; }
                        if (u.kind == Atlas.RoomBooks) { floorM = M.Planks; floorT = WoodTint; floorRep = 2f; }
                        if (u.kind == Atlas.RoomLocalProduce) { floorM = M.Concrete; floorT = Hx("C8C2B8"); floorRep = 3f; backM = M.Stone; backT = Hx("D8CFC2"); }
                        if (u.kind == Atlas.RoomCandles) { backM = M.Stone; backT = Hx("CFC3B2"); }
                        break;
                    case 2:
                        floorT = Hx("F2F2F0");
                        wallT = u.kind == Atlas.RoomPharmacy ? Hx("E7F1EA") : u.kind == Atlas.RoomOptical ? Hx("F1F1EF") : Hx("E6EBF2");
                        break;
                    case 3:
                        floorT = Hx("D8D8D4");
                        wallT = u.kind == Atlas.RoomBank ? Hx("EFE9DC") : Hx("E3ECF0");
                        break;
                    case 4:
                        if (u.kind == Atlas.RoomHotelHeritage) { floorM = M.Tiles1; floorT = Hx("E4DCCB"); floorRep = 0.6f; wallT = Hx("E9D9B8"); }
                        else { floorM = M.Planks; floorT = Hx("B08E70"); floorRep = 2f; wallT = Hx("EFE8DA"); }
                        break;
                    case 5:
                        if (r.Next(2) == 0) { floorM = M.Tiles1; floorT = Hx("F4EFE6"); floorRep = 0.6f; }
                        wallT = Pick(new[] { Hx("F6E7B8"), Hx("F3D9D0"), Hx("E8F0DA"), Hx("F5E8D6") });
                        break;
                    default:
                        switch (u.kind)
                        {
                            case Atlas.RoomCafe: floorM = M.Planks; floorT = WoodTint; floorRep = 2f; wallT = Pick(new[] { Hx("EDE3D3"), Hx("D9CDB8") }); backM = M.Stone; backT = Hx("D8CFC2"); break;
                            case Atlas.RoomFastFood: wallT = Pick(new[] { Hx("F5D04A"), Hx("E8E8E4") }); floorT = Hx("D6D6D2"); break;
                            case Atlas.RoomIceCream: wallT = Pick(new[] { Hx("CDEBDD"), Hx("F7D9E3"), Hx("FFF1C9") }); floorM = M.Tiles1; floorT = Hx("F7F3EF"); floorRep = 0.6f; break;
                            case Atlas.RoomRestTibetan: wallT = Hx("E9C46A"); floorM = M.Planks; floorT = WoodTint; floorRep = 2f; break;
                            case Atlas.RoomRestPunjabi: wallT = Hx("E9C98A"); floorT = Hx("D8C8A8"); break;
                            default: wallT = Pick(new[] { Hx("EADBC3"), Hx("DCE5D3"), Hx("F0E0C6") }); break;
                        }
                        break;
                }
                if (backM == M.Paint) backT = wallT;
            }

            void Shell()
            {
                Finishes();
                float W = 2f * hw, half = u.uw * 0.5f;
                // floor (its top 1 cm over the step's: the threshold outside meets it), walls, back, ceiling
                Box(floorM, 0f, -0.04f, D * 0.5f, W, 0.1f, D, floorT, floorRep);
                foreach (int s in new[] { -1, 1 })
                {
                    Box(M.Paint, s * (hw + 0.05f), Hc * 0.5f, D * 0.5f, 0.1f, Hc, D, wallT, 2f);
                    Box(M.Plain, s * (hw - 0.006f), 0.05f, D * 0.5f, 0.012f, 0.1f, D, Color.Lerp(wallT, Black, 0.55f));   // skirting
                }
                Box(backM, 0f, Hc * 0.5f, D + 0.06f, W + 0.2f, Hc, 0.12f, backT, backM == M.Stone ? 2.5f : 2f);
                Box(M.Plain, 0f, 0.05f, D - 0.006f, W, 0.1f, 0.012f, Color.Lerp(backT, Black, 0.55f));
                Box(M.Paint, 0f, Hc + 0.05f, D * 0.5f, W + 0.2f, 0.1f, D + 0.12f, ceilT, 2f);
                if (Hc - u.H > 0.02f) Box(M.Paint, 0f, (u.H + Hc) * 0.5f, 0.08f, W, Hc - u.H, 0.16f, wallT, 2f);
                // a cornice where the walls meet the ceiling
                foreach (int s in new[] { -1, 1 }) Box(M.Plain, s * (hw - 0.03f), Hc - 0.04f, D * 0.5f, 0.06f, 0.08f, D, White);
                Box(M.Plain, 0f, Hc - 0.04f, D - 0.03f, W, 0.08f, 0.06f, White);

                float yb = h.yBase - u.cy;
                yb = Mathf.Min(yb, -0.3f);
                Col(0f, yb * 0.5f, (D + 0.12f) * 0.5f, u.uw, -yb, D + 0.12f);                         // under the floor
                foreach (int s in new[] { -1, 1 }) Col(s * (half - 0.05f), Hc * 0.5f, D * 0.5f, 0.1f, Hc, D);
                float top = upperBottom - u.cy;
                Col(0f, (Hc + top) * 0.5f, (D + 0.12f) * 0.5f, u.uw, top - Hc, D + 0.12f);         // over the ceiling
                if (Hc - u.H > 0.02f) Col(0f, (u.H + Hc) * 0.5f, 0.08f, u.uw, Hc - u.H, 0.16f);   // over the opening
                float behind = h.d - D - 0.12f;
                if (behind > 0.01f) Col(0f, (yb + top) * 0.5f, D + 0.12f + behind * 0.5f, u.uw, top - yb, behind);
                Col(0f, Hc * 0.5f, D + 0.06f, u.uw, Hc, 0.12f);
                // glass panes in the front (the door's pane stays open)
                if (u.panes != null)
                    for (int i = 0; i + 1 < u.panes.Length; i += 2)
                    {
                        float a = u.panes[i], b = u.panes[i + 1], top2 = u.H - 0.5f;
                        BoxW(M.Glass, P((a + b) * 0.5f, (0.42f + top2) * 0.5f, -0.09f), new Vector3(b - a, top2 - 0.42f, 0.012f), q, Color.white);
                        Col((a + b) * 0.5f, u.H * 0.5f, -0.09f, b - a, u.H, 0.1f);
                    }
            }

            // ---- shelving: a run of shelves along a wall, its back to the wall; items placed by `fill` on each shelf
            /// <summary>a, b: floor points along the wall at the shelves' back; out: into the room.</summary>
            void Shelves(Vector3 a, Vector3 b, Vector3 outDir, float depth, float top, int rows, System.Action<Vector3, Vector3, Vector3, float, float, int> fill,
                         Color wood, bool planks = true)
            {
                Vector3 run = b - a;
                float len = run.magnitude;
                if (len < 0.5f) return;
                run /= len;
                var rot = Quaternion.LookRotation(outDir);
                M fm = planks ? M.Planks : M.Plain;
                Vector3 mid = (a + b) * 0.5f + outDir * (depth * 0.5f);
                BoxW(fm, mid + Vector3.up * (top * 0.5f) - outDir * (depth * 0.5f - 0.01f), new Vector3(len, top, 0.02f), rot, Color.Lerp(wood, Black, 0.15f), 1.5f);   // back board
                int bays = Mathf.Max(1, Mathf.RoundToInt(len / 0.9f));
                for (int i = 0; i <= bays; i++)
                    BoxW(fm, a + run * (len * i / bays) + outDir * (depth * 0.5f) + Vector3.up * (top * 0.5f), new Vector3(0.035f, top, depth), rot, wood, 1.5f);
                float y0 = 0.12f, gap = (top - y0) / rows;
                BoxW(fm, mid + Vector3.up * 0.06f, new Vector3(len, 0.12f, depth), rot, Color.Lerp(wood, Black, 0.25f), 1.5f);   // plinth
                for (int row = 0; row <= rows; row++)
                {
                    float y = y0 + row * gap;
                    BoxW(fm, mid + Vector3.up * (y + 0.012f), new Vector3(len, 0.025f, depth), rot, wood, 1.5f);
                    if (row < rows && fill != null)
                        for (int i = 0; i < bays; i++)
                        {
                            Vector3 s = a + run * (len * i / bays + 0.04f) + outDir * (depth * 0.5f) + Vector3.up * (y + 0.025f);
                            fill(s, run, outDir, len / bays - 0.08f, gap - 0.06f, row);
                        }
                }
                Vector3 cc = mid + Vector3.up * (top * 0.5f);
                k.col.Box(cc, new Vector3(len, top, depth), rot, Vector2.zero);
            }

            void SideShelves(float z0, float z1, float depth, float top, int rows, System.Action<Vector3, Vector3, Vector3, float, float, int> fill, Color wood,
                             int which = 0, bool planks = true)
            {
                foreach (int s in new[] { -1, 1 })
                {
                    if (which != 0 && s != which) continue;
                    float zs = s == dside ? Mathf.Max(z0, DoorZ) : z0;
                    if (z1 - zs < 0.6f) continue;
                    Shelves(P(s * hw, 0f, zs), P(s * hw, 0f, z1), -X * s, depth, top, rows, fill, wood, planks);
                }
            }

            void BackShelves(float x0, float x1, float depth, float top, int rows, System.Action<Vector3, Vector3, Vector3, float, float, int> fill, Color wood, bool planks = true) =>
                Shelves(P(x0, 0f, D), P(x1, 0f, D), -Z, depth, top, rows, fill, wood, planks);

            // ---- items on a shelf: s the shelf's front-to-back middle at the run's start, run along it, o out of it
            void Stacks(Vector3 s, Vector3 run, Vector3 o, float len, float hAv, int row, Color[] pal)
            {
                var rot = Quaternion.LookRotation(o);
                for (float x = 0.2f; x < len - 0.15f; x += 0.42f)
                {
                    int n = Mathf.Clamp(Mathf.FloorToInt(hAv / 0.06f) - r.Next(2), 2, 7);
                    Color c = Pick(pal);
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 p = s + run * (x + Rf(-0.02f, 0.02f)) + Vector3.up * (0.03f + i * 0.058f) + o * Rf(-0.02f, 0.03f);
                        BoxW(M.Cloth, p, new Vector3(0.36f, 0.052f, 0.3f), rot * Quaternion.Euler(0f, Rf(-3f, 3f), 0f), Vary(c, 0.08f), 0.6f);
                    }
                }
            }

            void Books(Vector3 s, Vector3 run, Vector3 o, float len, float hAv, int row)
            {
                var rot = Quaternion.LookRotation(o);
                Color[] spines = { Hx("8E2A2A"), Hx("1F3A5F"), Hx("2E5E3E"), Hx("C9A227"), Hx("EDE6D6"), Hx("4A2F27"), Hx("6B4E9B"), Hx("D86E2C"), Hx("222222") };
                float x = 0.02f;
                while (x < len - 0.03f)
                {
                    float bw = Rf(0.022f, 0.055f), bh = Mathf.Min(hAv - 0.02f, Rf(0.17f, 0.29f)), bd = Rf(0.15f, 0.21f);
                    if (r.Next(14) == 0) { x += 0.08f; continue; }   // a gap
                    BoxW(r.Next(3) == 0 ? M.Gloss : M.Plain, s + run * (x + bw * 0.5f) + Vector3.up * (bh * 0.5f) + o * (0.11f - bd * 0.5f), new Vector3(bw, bh, bd), rot, Pick(spines));
                    x += bw + 0.002f;
                }
            }

            void Jars(Vector3 s, Vector3 run, Vector3 o, float len, float hAv, Color[] fills, bool bottles = false)
            {
                for (float x = 0.08f; x < len - 0.05f; x += bottles ? 0.1f : 0.14f)
                {
                    Vector3 p = s + run * x + o * Rf(-0.05f, 0.05f);
                    Color f = Pick(fills);
                    if (bottles)
                    {
                        float bh = Mathf.Min(hAv - 0.06f, Rf(0.2f, 0.26f));
                        Cyl(M.Gloss, p, 0.035f, 0.035f, bh * 0.7f, 10, f);
                        Cyl(M.Gloss, p + Vector3.up * bh * 0.7f, 0.035f, 0.014f, bh * 0.15f, 10, f);
                        Cyl(M.Plain, p + Vector3.up * bh * 0.85f, 0.016f, 0.016f, bh * 0.12f, 8, Pick(new[] { Hx("C9A227"), Black, Hx("8E2A2A") }));
                    }
                    else
                    {
                        float jh = Mathf.Min(hAv - 0.05f, Rf(0.12f, 0.17f));
                        Cyl(M.Gloss, p, 0.05f, 0.05f, jh, 12, f);
                        Cyl(M.Metal, p + Vector3.up * jh, 0.052f, 0.052f, 0.025f, 12, Pick(new[] { Hx("C9A227"), Hx("B8B8B8"), Hx("8E2A2A") }));
                        BoxW(M.Plain, p + Vector3.up * (jh * 0.5f) + o * 0.05f, new Vector3(0.07f, jh * 0.45f, 0.004f), Quaternion.LookRotation(o), Pick(new[] { White, Hx("F4E3B1") }));   // label
                    }
                }
            }

            void Boxes(Vector3 s, Vector3 run, Vector3 o, float len, float hAv, Color[] pal, float bw, float bh, float bd, bool ribbon = false)
            {
                var rot = Quaternion.LookRotation(o);
                for (float x = bw * 0.5f + 0.02f; x < len - bw * 0.5f; x += bw + Rf(0.01f, 0.05f))
                {
                    int n = Mathf.Max(1, Mathf.Min(3, Mathf.FloorToInt(hAv / (bh + 0.005f))));
                    n = 1 + r.Next(n);
                    for (int i = 0; i < n; i++)
                    {
                        Color c = Pick(pal);
                        Vector3 p = s + run * x + Vector3.up * (bh * 0.5f + i * bh) + o * Rf(-0.02f, 0.02f);
                        BoxW(M.Plain, p, new Vector3(bw, bh - 0.004f, bd), rot * Quaternion.Euler(0f, Rf(-4f, 4f), 0f), c);
                        if (ribbon) BoxW(M.Gloss, p, new Vector3(0.02f, bh, bd + 0.004f), rot, Hx("C9A227"));
                        else BoxW(M.Plain, p + o * (bd * 0.5f) + Vector3.up * (bh * 0.15f), new Vector3(bw * 0.7f, bh * 0.3f, 0.004f), rot, Color.Lerp(c, White, 0.6f));
                    }
                }
            }

            void Mugs(Vector3 s, Vector3 run, Vector3 o, float len)
            {
                Color[] pal = { White, Hx("1F3A5F"), Hx("8E2A2A"), Hx("2E5E3E"), Hx("F2B705") };
                for (float x = 0.08f; x < len - 0.06f; x += 0.13f)
                {
                    Vector3 p = s + run * x + o * Rf(-0.04f, 0.04f);
                    Color c = Pick(pal);
                    Cyl(M.Gloss, p, 0.042f, 0.045f, 0.1f, 12, c);
                    Lmb(M.Gloss, p + run * 0.045f + Vector3.up * 0.075f, p + run * 0.075f + Vector3.up * 0.055f, 0.008f, c, 4);
                    Lmb(M.Gloss, p + run * 0.075f + Vector3.up * 0.055f, p + run * 0.045f + Vector3.up * 0.025f, 0.008f, c, 4);
                }
            }

            void Figurines(Vector3 s, Vector3 run, Vector3 o, float len, float hAv)
            {
                for (float x = 0.08f; x < len - 0.05f; x += Rf(0.12f, 0.18f))
                {
                    Vector3 p = s + run * x + o * Rf(-0.05f, 0.04f);
                    switch (r.Next(4))
                    {
                        case 0:   // a snow globe
                            Cyl(M.Planks, p, 0.05f, 0.045f, 0.035f, 12, DarkWood);
                            Sph(M.Glass, p + Vector3.up * 0.09f, Vector3.one * 0.055f, Color.white, 12, 8);
                            Sph(M.Plain, p + Vector3.up * 0.07f, new Vector3(0.025f, 0.03f, 0.025f), Pick(new[] { Hx("2E5E3E"), Hx("8E2A2A") }));
                            break;
                        case 1:   // a wooden boat (the lake's)
                            BoxW(M.Planks, p + Vector3.up * 0.025f, new Vector3(0.16f, 0.04f, 0.05f), Quaternion.LookRotation(o), Pick(new[] { Hx("C8202A"), Hx("1D4E9E"), Hx("F2B705") }), 0.3f);
                            Lmb(M.Plain, p + Vector3.up * 0.045f, p + Vector3.up * 0.15f, 0.004f, DarkWood, 4);
                            break;
                        case 2:   // a little figure
                            Color c = Pick(new[] { Hx("C9A227"), Hx("EDE6D6"), Hx("8E5A3C"), Hx("2E5E3E") });
                            Cyl(M.Gloss, p, 0.035f, 0.025f, 0.09f, 10, c);
                            Sph(M.Gloss, p + Vector3.up * 0.115f, Vector3.one * 0.028f, c);
                            break;
                        default:  // a gift box
                            BoxW(M.Plain, p + Vector3.up * 0.045f, new Vector3(0.09f, 0.09f, 0.09f), Quaternion.LookRotation(o) * Quaternion.Euler(0f, Rf(-15f, 15f), 0f),
                                 Pick(new[] { Hx("C8202A"), Hx("1D4E9E"), Hx("2E8B57"), Hx("7B2D8E") }));
                            break;
                    }
                }
            }

            void Candles(Vector3 s, Vector3 run, Vector3 o, float len, float hAv)
            {
                Color[] wax = { Hx("F4E7D3"), Hx("C8202A"), Hx("F2B705"), Hx("7B2D8E"), Hx("2E8B57"), Hx("E85D8A"), Hx("1D4E9E") };
                for (float x = 0.06f; x < len - 0.04f; x += Rf(0.09f, 0.14f))
                {
                    Vector3 p = s + run * x + o * Rf(-0.06f, 0.05f);
                    float ch = Mathf.Min(hAv - 0.04f, Rf(0.06f, 0.22f)), rad = Rf(0.025f, 0.05f);
                    if (r.Next(4) == 0)
                    {
                        Cyl(M.Glass, p, rad + 0.01f, rad + 0.01f, ch, 12, Color.white, false);
                        Cyl(M.Plain, p, rad, rad, ch * 0.6f, 12, Pick(wax));
                    }
                    else
                    {
                        Cyl(M.Plain, p, rad, rad, ch, 12, Pick(wax));
                        Lmb(M.Plain, p + Vector3.up * ch, p + Vector3.up * (ch + 0.015f), 0.002f, Black, 3);
                    }
                }
            }

            void Bowls(Vector3 s, Vector3 run, Vector3 o, float len, float hAv)
            {
                Color brass = Hx("B8913A");
                for (float x = 0.09f; x < len - 0.07f; x += Rf(0.15f, 0.2f))
                {
                    Vector3 p = s + run * x + o * Rf(-0.04f, 0.04f);
                    if (r.Next(3) == 0)
                    {   // a prayer wheel
                        Lmb(M.Planks, p, p + Vector3.up * 0.06f, 0.012f, DarkWood);
                        Cyl(M.Metal, p + Vector3.up * 0.06f, 0.04f, 0.04f, 0.08f, 12, brass);
                        Sph(M.Metal, p + Vector3.up * 0.15f, Vector3.one * 0.015f, brass);
                    }
                    else
                    {   // a singing bowl, open
                        float rad = Rf(0.05f, 0.08f);
                        Cyl(M.Metal, p, rad * 0.6f, rad, rad * 0.75f, 16, brass, false);
                        Cyl(M.Metal, p + Vector3.up * 0.002f, rad * 0.55f, rad * 0.55f, 0.004f, 16, Color.Lerp(brass, Black, 0.3f));
                    }
                }
            }

            void Fruit(Vector3 s, Vector3 run, Vector3 o, float len)
            {
                for (float x = 0.16f; x < len - 0.14f; x += 0.34f)
                {
                    Vector3 p = s + run * x;
                    BoxW(M.Planks, p + Vector3.up * 0.05f, new Vector3(0.3f, 0.1f, 0.24f), Quaternion.LookRotation(o), WoodTint, 0.6f);
                    Color f = Pick(new[] { Hx("B3202A"), Hx("D9781E"), Hx("7FA33A"), Hx("E2B33A") });
                    for (int i = 0; i < 9; i++)
                        Sph(M.Gloss, p + run * Rf(-0.11f, 0.11f) + o * Rf(-0.08f, 0.08f) + Vector3.up * Rf(0.1f, 0.14f), Vector3.one * Rf(0.033f, 0.04f), Vary(f, 0.1f), 7, 5);
                }
            }

            void Shoes(Vector3 s, Vector3 run, Vector3 o, float len)
            {
                Color[] uppers = { Hx("3A2A20"), Black, White, Hx("8E2A2A"), Hx("1F3A5F"), Hx("6B6B6B"), Hx("C9A227") };
                var rot = Quaternion.LookRotation(o) * Quaternion.Euler(-12f, 0f, 0f);   // tilted towards the aisle
                for (float x = 0.12f; x < len - 0.1f; x += 0.24f)
                {
                    Color c = Pick(uppers);
                    foreach (float dx in new[] { -0.05f, 0.05f })
                    {
                        Vector3 p = s + run * (x + dx) + Vector3.up * 0.03f;
                        BoxW(M.Plain, p, new Vector3(0.085f, 0.025f, 0.26f), rot, Black);
                        BoxW(M.Gloss, p + Vector3.up * 0.04f - o * 0.03f, new Vector3(0.08f, 0.06f, 0.18f), rot, c);
                        Sph(M.Gloss, p + Vector3.up * 0.03f + o * 0.08f, new Vector3(0.04f, 0.03f, 0.06f), c, 8, 4);
                    }
                }
            }

            void Bags(Vector3 s, Vector3 run, Vector3 o, float len, float hAv)
            {
                Color[] pal = { Hx("3A2A20"), Black, Hx("8E2A2A"), Hx("1F3A5F"), Hx("C9A227"), Hx("6B4E9B"), Hx("2E5E3E") };
                var rot = Quaternion.LookRotation(o);
                for (float x = 0.16f; x < len - 0.14f; x += 0.3f)
                {
                    Color c = Pick(pal);
                    float bh = Mathf.Min(hAv - 0.1f, Rf(0.16f, 0.26f));
                    Vector3 p = s + run * x + Vector3.up * (bh * 0.5f);
                    BoxW(M.Cloth, p, new Vector3(0.24f, bh, 0.11f), rot, c, 0.4f);
                    Lmb(M.Plain, p + Vector3.up * (bh * 0.5f) - run * 0.07f, p + Vector3.up * (bh * 0.5f + 0.08f), 0.008f, Color.Lerp(c, Black, 0.3f), 4);
                    Lmb(M.Plain, p + Vector3.up * (bh * 0.5f + 0.08f), p + Vector3.up * (bh * 0.5f) + run * 0.07f, 0.008f, Color.Lerp(c, Black, 0.3f), 4);
                }
            }

            void Medicines(Vector3 s, Vector3 run, Vector3 o, float len, float hAv)
            {
                Color[] pal = { White, Hx("D6E8F5"), Hx("E5F2E0"), Hx("F7E3E3"), Hx("FFF1C9"), Hx("E0E0E0") };
                Boxes(s, run, o, len, Mathf.Min(hAv, 0.24f), pal, 0.07f, Rf(0.08f, 0.12f), 0.11f);
            }

            void Phones(Vector3 s, Vector3 run, Vector3 o, float len)
            {
                var rot = Quaternion.LookRotation(o) * Quaternion.Euler(-70f, 0f, 0f);
                for (float x = 0.08f; x < len - 0.06f; x += 0.12f)
                {
                    Vector3 p = s + run * x + Vector3.up * 0.06f;
                    BoxW(M.Gloss, p, new Vector3(0.075f, 0.15f, 0.009f), rot, Pick(new[] { Black, Hx("D8D8DC"), Hx("1F3A5F"), Hx("C9A227") }));
                    BoxW(M.Glow, p + rot * Vector3.forward * 0.005f, new Vector3(0.065f, 0.135f, 0.002f), rot, Color.white);
                    BoxW(M.Plain, p - Vector3.up * 0.055f - o * 0.02f, new Vector3(0.05f, 0.012f, 0.06f), Quaternion.LookRotation(o), White);
                }
            }

            void Specs(Vector3 s, Vector3 run, Vector3 o, float len)
            {
                var rot = Quaternion.LookRotation(o) * Quaternion.Euler(-20f, 0f, 0f);
                Color[] frames = { Black, Hx("8E5A3C"), Hx("C9A227"), Hx("1F3A5F"), Hx("8E2A2A") };
                for (float x = 0.09f; x < len - 0.07f; x += 0.17f)
                {
                    Vector3 p = s + run * x + Vector3.up * 0.04f + o * 0.02f;
                    Color c = Pick(frames);
                    foreach (float dx in new[] { -0.032f, 0.032f })
                    {
                        Vector3 e = p + run * dx;
                        BoxW(M.Gloss, e + Vector3.up * 0.017f, new Vector3(0.05f, 0.005f, 0.005f), rot, c);
                        BoxW(M.Gloss, e - Vector3.up * 0.017f, new Vector3(0.05f, 0.005f, 0.005f), rot, c);
                        BoxW(M.Gloss, e + run * 0.025f, new Vector3(0.005f, 0.035f, 0.005f), rot, c);
                        BoxW(M.Gloss, e - run * 0.025f, new Vector3(0.005f, 0.035f, 0.005f), rot, c);
                        BoxW(M.Glass, e, new Vector3(0.046f, 0.03f, 0.002f), rot, Color.white);
                    }
                    BoxW(M.Gloss, p + Vector3.up * 0.012f, new Vector3(0.016f, 0.005f, 0.005f), rot, c);
                    BoxW(M.Plain, p - Vector3.up * 0.035f, new Vector3(0.14f, 0.012f, 0.06f), Quaternion.LookRotation(o), White);
                }
            }

            void Sweets(Vector3 s, Vector3 run, Vector3 o, float len, bool bakery)
            {
                var rot = Quaternion.LookRotation(o);
                for (float x = 0.17f; x < len - 0.15f; x += 0.34f)
                {
                    Vector3 p = s + run * x;
                    BoxW(M.Metal, p + Vector3.up * 0.008f, new Vector3(0.3f, 0.016f, 0.26f), rot, Steel);
                    Color[] pal = bakery ? new[] { Hx("C98B4B"), Hx("F2DDB3"), Hx("5A3424"), Hx("F2B8C6"), Hx("E8C77A") }
                                         : new[] { Hx("F2B705"), Hx("F4E7D3"), Hx("E8A35C"), Hx("A6C48A"), Hx("F7D57A"), Hx("D9A55B") };
                    Color c = Pick(pal);
                    int kind = r.Next(3);
                    for (int i = 0; i < 3; i++)
                        for (int j = 0; j < 3; j++)
                        {
                            Vector3 e = p + run * ((i - 1) * 0.085f) + o * ((j - 1) * 0.07f) + Vector3.up * 0.016f;
                            if (bakery && kind == 0) { Cyl(M.Plain, e, 0.038f, 0.034f, 0.045f, 10, c); Cyl(M.Gloss, e + Vector3.up * 0.045f, 0.035f, 0.02f, 0.015f, 10, Hx("F7F0E6")); }
                            else if (kind == 1) Sph(M.Gloss, e + Vector3.up * 0.026f, Vector3.one * 0.026f, Vary(c, 0.05f), 8, 5);
                            else BoxW(M.Plain, e + Vector3.up * 0.015f, new Vector3(0.06f, 0.03f, 0.05f), rot, Vary(c, 0.05f));
                        }
                }
            }

            // ---- furniture
            void Counter(float x0, float x1, float zc, float depth, float height, Color body, bool glass)
            {
                float len = x1 - x0, cx = (x0 + x1) * 0.5f;
                if (len < 0.4f) return;
                if (glass)
                {
                    Box(M.Planks, cx, 0.25f, zc, len, 0.5f, depth, body, 1.5f);
                    Box(M.Glass, cx, (0.5f + height) * 0.5f, zc, len - 0.04f, height - 0.52f, depth - 0.04f, Color.white);
                    foreach (int s in new[] { -1, 1 }) Box(M.Metal, cx + s * (len * 0.5f - 0.015f), (0.5f + height) * 0.5f, zc, 0.03f, height - 0.5f, depth, Steel);
                    Box(M.Glass, cx, height - 0.01f, zc, len, 0.02f, depth, Color.white);
                    Box(M.Plain, cx, 0.72f, zc, len - 0.08f, 0.015f, depth - 0.08f, White);   // a shelf inside
                }
                else
                {
                    Box(M.Planks, cx, height * 0.5f - 0.02f, zc, len, height - 0.04f, depth, body, 1.5f);
                    Box(M.Gloss, cx, height - 0.02f, zc - 0.02f, len + 0.05f, 0.04f, depth + 0.06f, Hx("2B2B2B"));
                    for (float x = x0 + 0.45f; x < x1 - 0.2f; x += 0.45f) Box(M.Plain, x, height * 0.5f, zc - depth * 0.5f - 0.002f, 0.02f, height - 0.2f, 0.006f, Color.Lerp(body, Black, 0.4f));
                }
                Col(cx, height * 0.5f, zc, len, height, depth);
                // the till and a card machine at the end by the aisle
                float tx = side > 0 ? x0 + 0.3f : x1 - 0.3f;
                Box(M.Gloss, tx, height + 0.09f, zc + 0.05f, 0.3f, 0.16f, 0.22f, Hx("2B2B2B"));
                BoxW(M.Glow, P(tx, height + 0.2f, zc + 0.02f), new Vector3(0.22f, 0.12f, 0.01f), q * Quaternion.Euler(-15f, 0f, 0f), Color.white);
                Box(M.Gloss, tx - side * 0.3f, height + 0.04f, zc - 0.05f, 0.08f, 0.06f, 0.15f, Hx("1F3A5F"));
                keeper = P(cx, 0.02f, Mathf.Min(zc + depth * 0.5f + 0.32f, D - 0.25f));
                till = P(tx, 0.9f, zc - depth * 0.5f - 0.35f);
                cx0 = x0; cx1 = x1; czc = zc;
            }

            /// <summary>The usual counter across the back on the side away from the door; returns its z.</summary>
            float BackCounter(float depth, bool glass, Color body, float height = 0.95f, float shelvesBehind = 0.36f)
            {
                float zc = Mathf.Max(D - shelvesBehind - 0.55f - depth * 0.5f, Mathf.Min(1.15f, D - depth * 0.5f - 0.35f));
                float len = Mathf.Clamp(2f * hw - 1.1f, 1f, 2.8f);
                float x0 = side > 0 ? hw - len - 0.05f : -hw + 0.05f;
                Counter(x0, x0 + len, zc, depth, height, body, glass);
                return zc;
            }

            void Chair(Vector3 at, Vector3 face, Color wood, Color seat)
            {
                var fq = Quaternion.LookRotation(face);
                Vector3 L(float x, float y, float z) => at + fq * new Vector3(x, y, z);
                foreach (float sx in new[] { -0.18f, 0.18f })
                    foreach (float sz in new[] { -0.18f, 0.18f })
                        BoxW(M.Planks, L(sx, 0.22f, sz), new Vector3(0.035f, 0.44f, 0.035f), fq, wood, 0.5f);
                BoxW(M.Cloth, L(0f, 0.465f, 0f), new Vector3(0.42f, 0.05f, 0.42f), fq, seat, 0.4f);
                foreach (float sx in new[] { -0.18f, 0.18f }) BoxW(M.Planks, L(sx, 0.7f, -0.19f), new Vector3(0.035f, 0.5f, 0.035f), fq, wood, 0.5f);
                BoxW(M.Planks, L(0f, 0.9f, -0.19f), new Vector3(0.4f, 0.08f, 0.03f), fq, wood, 0.5f);
                BoxW(M.Planks, L(0f, 0.66f, -0.19f), new Vector3(0.4f, 0.05f, 0.025f), fq, wood, 0.5f);
            }

            void Table(Vector3 at, float sx, float sz, Color top, bool wood)
            {
                BoxW(wood ? M.Planks : M.Gloss, at + Vector3.up * 0.74f, new Vector3(sx, 0.04f, sz), q, top, 1f);
                Cyl(M.Metal, at, 0.22f, 0.2f, 0.03f, 16, Hx("1A1A1A"));
                Cyl(M.Metal, at + Vector3.up * 0.03f, 0.035f, 0.035f, 0.69f, 8, Hx("1A1A1A"));
                k.col.Box(at + Vector3.up * 0.38f, new Vector3(sx, 0.76f, sz), q, Vector2.zero);
            }

            void Picture(Vector3 at, Vector3 face, float w, float ht, Color c1, Color c2)
            {
                var rot = Quaternion.LookRotation(face);
                BoxW(M.Plain, at, new Vector3(w, ht, 0.03f), rot, Hx("1C1712"));
                BoxW(M.Plain, at + face * 0.012f, new Vector3(w - 0.05f, ht - 0.05f, 0.012f), rot, Hx("EEE9DF"));
                BoxW(M.Plain, at + face * 0.02f + Vector3.up * (ht * 0.12f), new Vector3(w - 0.14f, ht * 0.5f, 0.01f), rot, c1);
                BoxW(M.Plain, at + face * 0.02f - Vector3.up * (ht * 0.25f), new Vector3(w - 0.14f, ht * 0.25f, 0.01f), rot, c2);
            }

            void Plant(Vector3 at, float scale)
            {
                Cyl(M.Plain, at, 0.15f * scale, 0.19f * scale, 0.36f * scale, 12, Hx("9C5A3C"));
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 2.4f, rad = (0.06f + (float)r.NextDouble() * 0.1f) * scale;
                    Sph(M.Cloth, at + new Vector3(Mathf.Cos(a) * rad, (0.5f + i * 0.08f) * scale, Mathf.Sin(a) * rad), new Vector3(0.17f, 0.13f, 0.17f) * scale * (1.1f - i * 0.06f),
                        i % 2 == 0 ? Hx("2E5E2A") : Hx("3F7A33"), 8, 5);
                }
            }

            void Mirror(Vector3 at, Vector3 face, float w, float ht)
            {
                var rot = Quaternion.LookRotation(face);
                BoxW(M.Planks, at, new Vector3(w + 0.08f, ht + 0.08f, 0.03f), rot, DarkWood, 0.5f);
                BoxW(M.Metal, at + face * 0.017f, new Vector3(w, ht, 0.005f), rot, new Color(0.9f, 0.92f, 0.94f));
            }

            void Fan(float x, float z)
            {
                Lmb(M.Metal, P(x, Hc, z), P(x, Hc - 0.3f, z), 0.014f, Steel);
                Cyl(M.Metal, P(x, Hc - 0.36f, z), 0.09f, 0.08f, 0.09f, 12, Hx("6B5A48"));
                for (int b = 0; b < 3; b++)
                {
                    var bq = q * Quaternion.Euler(0f, b * 120f + 20f, 0f);
                    BoxW(M.Plain, P(x, Hc - 0.33f, z) + bq * Vector3.forward * 0.42f, new Vector3(0.12f, 0.012f, 0.6f), bq, Hx("6B5A48"));
                }
            }

            void Flags(float y, float z0, float z1)
            {
                Color[] five = { Hx("1D4E9E"), White, Hx("C8202A"), Hx("2E8B57"), Hx("F2B705") };
                for (float z = z0; z < z1; z += 0.95f)
                {
                    Vector3 a = P(-hw + 0.05f, y, z), b = P(hw - 0.05f, y - 0.12f, z + 0.3f);
                    Lmb(M.Plain, a, b, 0.003f, Hx("777777"), 3);
                    int n = Mathf.Max(3, Mathf.RoundToInt((b - a).magnitude / 0.2f));
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 p = Vector3.Lerp(a, b, (i + 0.5f) / n) - Vector3.up * (0.09f + 0.04f * Mathf.Sin(i * 1.3f));
                        BoxW(M.Cloth, p, new Vector3(0.15f, 0.17f, 0.004f), Quaternion.LookRotation(Z), five[i % 5], 0.3f);
                    }
                }
            }

            // ================================================================== the kinds
            float CounterZ() => BackCounter(0.55f, false, DarkWood);

            void Clothes()
            {
                bool wool = u.kind == Atlas.RoomWoollens || u.kind == Atlas.RoomShawls;
                Color[] pal = u.kind == Atlas.RoomShawls ? new[] { Hx("7A1E22"), Hx("C9A227"), Hx("2F4A6B"), Hx("6B3E26"), Hx("EDE3D0"), Hx("3F5E3A"), Hx("A04A6B") }
                            : wool ? new[] { Hx("7A1E22"), Hx("4B5A3A"), Hx("2F4A6B"), Hx("8A8A8A"), Hx("EDE3D0"), Hx("C9A227"), Hx("5A3A2A") }
                            : u.kind == Atlas.RoomEthnic ? new[] { Hx("C8202A"), Hx("F2B705"), Hx("E85D8A"), Hx("2E8B57"), Hx("1D4E9E"), Hx("F4E7D3"), Hx("7B2D8E") }
                            : new[] { Hx("1F3A5F"), Hx("2B2B2B"), Hx("EDE6D6"), Hx("8E2A2A"), Hx("6B6B6B"), Hx("3A5A8A"), Hx("C9A227") };
                bool backShelves = D >= 2.7f;
                float zc = backShelves ? BackCounter(0.55f, true, DarkWood) : CounterZ();
                float zEnd = zc - 0.62f, top = Mathf.Min(Hc - 0.55f, 2.2f);
                if (backShelves) BackShelves(-hw + 0.05f, hw - 0.05f, 0.34f, top, 5, (s, run, o, len, hAv, row) => Stacks(s, run, o, len, hAv, row, pal), WoodTint);
                if (wool || 2f * hw < 3.2f)
                    SideShelves(0.35f, zEnd, 0.45f, top, 5, (s, run, o, len, hAv, row) => Stacks(s, run, o, len, hAv, row, pal), WoodTint);
                else
                {
                    // one wall of folded stacks, the other a rail of hanging clothes
                    SideShelves(0.35f, zEnd, 0.45f, top, 5, (s, run, o, len, hAv, row) => Stacks(s, run, o, len, hAv, row, pal), WoodTint, side);
                    Rail(-side, 0.4f, zEnd, pal, u.kind == Atlas.RoomEthnic);
                }
                // a table of stacks down the middle, or a mirror by the door
                if (2f * hw >= 3.3f && zEnd - 1.6f > 1.0f)
                {
                    float z0 = 1.6f, z1 = zEnd - 0.2f, tx = aisle > 0 ? -0.35f : 0.35f;
                    if (!u.glass) tx = 0f;
                    Box(M.Planks, tx, 0.72f, (z0 + z1) * 0.5f, 0.75f, 0.04f, z1 - z0, WoodTint, 1.5f);
                    Box(M.Planks, tx, 0.35f, (z0 + z1) * 0.5f, 0.68f, 0.7f, z1 - z0 - 0.1f, Color.Lerp(WoodTint, Black, 0.2f), 1.5f);
                    Col(tx, 0.37f, (z0 + z1) * 0.5f, 0.75f, 0.74f, z1 - z0);
                    Stacks(P(tx - 0.0f, 0.74f, z0 + 0.05f) - X * 0.0f, Z, -X, z1 - z0 - 0.1f, 0.35f, 0, pal);
                }
                Mirror(P(side * (hw - 0.02f), 1.35f, Mathf.Max(0.3f, zEnd + 0.15f)), -X * side, 0.45f, 1.5f);
                if (u.kind == Atlas.RoomShawls && zEnd > 1.6f && 2f * hw >= 2.9f)
                {   // a stand by the door with shawls hung over its bar, their checks and borders showing
                    float sx = (aisle >= 0f ? -1f : 1f) * 0.15f + (u.glass ? -aisle * 0.4f : 0f), sz = 0.75f;
                    foreach (float dz in new[] { -0.32f, 0.32f }) Lmb(M.Metal, P(sx, 0f, sz + dz), P(sx, 1.55f, sz + dz), 0.012f, Steel);
                    Lmb(M.Metal, P(sx, 1.55f, sz - 0.34f), P(sx, 1.55f, sz + 0.34f), 0.012f, Steel);
                    var rot = Quaternion.LookRotation(X);
                    for (int i = 0; i < 3; i++)
                    {
                        Color a = Pick(pal), b = Pick(pal);
                        float z = sz - 0.2f + i * 0.2f, off = (i - 1) * 0.012f;
                        BoxW(M.Cloth, P(sx + off, 1.12f, z), new Vector3(0.008f, 0.86f, 0.19f), rot, a, 0.4f);
                        BoxW(M.Cloth, P(sx + off, 0.74f, z), new Vector3(0.012f, 0.06f, 0.19f), rot, b, 0.4f);   // the border
                    }
                    Col(sx, 0.8f, sz, 0.3f, 1.6f, 0.7f);
                }
            }

            /// <summary>A rail along the wall at `s` with hanging clothes (kurtas when long).</summary>
            void Rail(int s, float z0, float z1, Color[] pal, bool longOnes)
            {
                if (s == dside) z0 = Mathf.Max(z0, DoorZ);
                if (z1 - z0 < 0.6f) return;
                float x = s * (hw - 0.32f), y = longOnes ? 1.75f : 1.65f;
                Lmb(M.Metal, P(x, y, z0), P(x, y, z1), 0.012f, Steel);
                foreach (float z in new[] { z0, z1 }) Lmb(M.Metal, P(x, y, z), P(s * hw, y, z), 0.01f, Steel);
                // each garment hangs across the rail, its edge to the aisle, a few cm from the next (as on a shop's wall rail)
                var rot = q;
                for (float z = z0 + 0.06f; z < z1 - 0.05f; z += Rf(0.06f, 0.09f))
                {
                    Color c = Pick(pal);
                    float len = longOnes ? Rf(0.9f, 1.05f) : Rf(0.62f, 0.75f);
                    Vector3 top = P(x, y - 0.1f, z);
                    Lmb(M.Metal, P(x, y + 0.01f, z), top, 0.004f, Steel, 3);
                    BoxW(M.Cloth, top - Vector3.up * 0.03f, new Vector3(0.46f, 0.06f, 0.035f), rot, c, 0.5f);                // shoulders
                    BoxW(M.Cloth, top - Vector3.up * (len * 0.5f + 0.05f), new Vector3(0.42f, len, 0.03f), rot, Vary(c, 0.04f), 0.5f);   // body
                }
                k.col.Box(P(x, y * 0.5f + 0.2f, (z0 + z1) * 0.5f), new Vector3(0.5f, y - 0.2f, z1 - z0), q, Vector2.zero);
            }

            void Goods()
            {
                bool backShelves = D >= 2.7f;
                float zc = backShelves ? BackCounter(0.55f, u.kind != Atlas.RoomLocalProduce, DarkWood) : CounterZ();
                float zEnd = zc - 0.62f, top = Mathf.Min(Hc - 0.55f, 2.15f);
                System.Action<Vector3, Vector3, Vector3, float, float, int> fill;
                Color wood = WoodTint;
                switch (u.kind)
                {
                    case Atlas.RoomBooks: fill = (s, run, o, len, hAv, row) => Books(s, run, o, len, hAv, row); wood = DarkWood; break;
                    case Atlas.RoomCandles: fill = (s, run, o, len, hAv, row) => Candles(s, run, o, len, hAv); break;
                    case Atlas.RoomTibetanCraft: fill = (s, run, o, len, hAv, row) => { if (row % 2 == 0) Bowls(s, run, o, len, hAv); else Figurines(s, run, o, len, hAv); }; wood = DarkWood; break;
                    case Atlas.RoomBags: fill = (s, run, o, len, hAv, row) => Bags(s, run, o, len, hAv); break;
                    case Atlas.RoomFootwear: fill = (s, run, o, len, hAv, row) => { if (row == 0) Boxes(s, run, o, len, hAv, new[] { Hx("C49A6C"), Hx("A87D52"), Hx("2B2B2B"), Hx("F2F2F2") }, 0.3f, 0.11f, 0.2f); else Shoes(s, run, o, len); }; break;
                    case Atlas.RoomLocalProduce: fill = (s, run, o, len, hAv, row) => { if (row == 0) Fruit(s, run, o, len); else Jars(s, run, o, len, hAv, new[] { Hx("C9732E"), Hx("E2C46B"), Hx("7A2E22"), Hx("B3202A"), Hx("4E6B3A"), Hx("D9A55B") }, row == 3); }; wood = DarkWood; break;
                    default: fill = (s, run, o, len, hAv, row) => { if (row % 3 == 0) Mugs(s, run, o, len); else if (row % 3 == 1) Figurines(s, run, o, len, hAv); else Boxes(s, run, o, len, hAv, new[] { Hx("C8202A"), Hx("1D4E9E"), Hx("2E8B57"), Hx("7B2D8E"), Hx("F2B705") }, 0.12f, 0.1f, 0.12f, true); }; break;
                }
                if (backShelves) BackShelves(-hw + 0.05f, hw - 0.05f, 0.34f, top, 5, fill, wood);
                SideShelves(0.35f, zEnd, 0.42f, top, 5, fill, wood);
                float W = 2f * hw;
                if (u.kind == Atlas.RoomFootwear && W >= 3f && zEnd - 1.6f > 0.9f)
                {   // a bench to try them on
                    float z0 = 1.6f, z1 = Mathf.Min(zEnd - 0.2f, 3.6f);
                    Box(M.Cloth, 0f, 0.42f, (z0 + z1) * 0.5f, 0.45f, 0.08f, z1 - z0, Hx("7A1E22"), 0.5f);
                    Box(M.Planks, 0f, 0.19f, (z0 + z1) * 0.5f, 0.4f, 0.38f, z1 - z0 - 0.06f, DarkWood);
                    Col(0f, 0.23f, (z0 + z1) * 0.5f, 0.45f, 0.46f, z1 - z0);
                }
                else if (W >= 3.3f && zEnd - 1.6f > 0.9f && u.kind != Atlas.RoomBooks)
                {   // a low island of shelves down the middle
                    float z0 = 1.6f, z1 = zEnd - 0.25f, x = u.glass ? (aisle > 0 ? -0.4f : 0.4f) : 0f;
                    Shelves(P(x, 0f, z0), P(x, 0f, z1), X, 0.28f, 1.15f, 2, fill, wood);
                    Shelves(P(x, 0f, z1), P(x, 0f, z0), -X, 0.28f, 1.15f, 2, fill, wood);
                }
                if (u.kind == Atlas.RoomLocalProduce && zEnd > 1.2f)
                {   // sacks of rajma and dal by the door
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 p = P(side * (hw - 0.75f), 0f, 0.5f + i * 0.42f);
                        if (i * 0.42f + 0.7f > zEnd) break;
                        BoxW(M.Cloth, p + Vector3.up * 0.2f, new Vector3(0.36f, 0.4f, 0.34f), q, Hx("C8B48A"), 0.5f);
                        Sph(M.Plain, p + Vector3.up * 0.4f, new Vector3(0.15f, 0.05f, 0.14f), Pick(new[] { Hx("7A2E22"), Hx("E2C46B"), Hx("D9A55B"), Hx("4E3A2A") }), 8, 4);
                        k.col.Box(p + Vector3.up * 0.2f, new Vector3(0.36f, 0.4f, 0.34f), q, Vector2.zero);
                    }
                }
                if (u.kind == Atlas.RoomTibetanCraft) Flags(Hc - 0.15f, 0.6f, D - 0.6f);
                if (u.kind == Atlas.RoomBags && D > 2.4f)
                {   // an umbrella stand by the door (on the side away from it)
                    Vector3 p = P(side * (hw - 0.3f), 0f, 0.35f);
                    Cyl(M.Metal, p, 0.17f, 0.17f, 0.5f, 14, Hx("2B2B2B"), false);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 1.05f;
                        Vector3 b = p + new Vector3(Mathf.Cos(a) * 0.08f, 0.05f, Mathf.Sin(a) * 0.08f);
                        Cyl(M.Cloth, b, 0.012f, 0.05f, 0.75f, 8, Pick(new[] { Black, Hx("1F3A5F"), Hx("C8202A"), Hx("2E8B57"), Hx("F2B705") }));
                        Lmb(M.Plain, b + Vector3.up * 0.75f, b + Vector3.up * 0.9f, 0.012f, DarkWood);
                    }
                    k.col.Box(p + Vector3.up * 0.25f, new Vector3(0.36f, 0.5f, 0.36f), q, Vector2.zero);
                }
                if (u.kind == Atlas.RoomTibetanCraft || u.kind == Atlas.RoomGiftGallery)
                    for (int i = 0; i < 2 && 0.8f + i * 1.2f < zEnd; i++)
                        Picture(P(side * (hw - 0.02f), top + 0.25f, 0.9f + i * 1.2f), -X * side, 0.5f, 0.35f, Hx("C8202A"), Hx("1D4E9E"));
            }

            void Counters()
            {
                float W = 2f * hw;
                float zc = BackCounter(0.55f, true, u.kind == Atlas.RoomPharmacy ? White : Hx("2B2B2B"), 0.98f, D >= 2.7f ? 0.36f : 0f);
                float zEnd = zc - 0.62f, top = Mathf.Min(Hc - 0.55f, 2.2f);
                if (u.kind == Atlas.RoomPharmacy)
                {
                    if (D >= 2.7f) BackShelves(-hw + 0.05f, hw - 0.05f, 0.34f, top, 6, (s, run, o, len, hAv, row) => Medicines(s, run, o, len, hAv), White, false);
                    SideShelves(0.35f, zEnd, 0.36f, top, 6, (s, run, o, len, hAv, row) => Medicines(s, run, o, len, hAv), White, 0, false);
                    // the green cross, a fridge in the corner, a weighing machine by the door
                    Vector3 cc = P(-side * (hw - 0.02f), Mathf.Min(Hc - 0.4f, top + 0.2f), Mathf.Max(0.6f, zEnd * 0.5f));
                    BoxW(M.Glow, cc, new Vector3(0.36f, 0.12f, 0.02f), Quaternion.LookRotation(X * side), Color.white);
                    BoxW(M.Gloss, cc + X * side * 0.012f, new Vector3(0.34f, 0.1f, 0.012f), Quaternion.LookRotation(X * side), Hx("1E9E4A"));
                    BoxW(M.Gloss, cc + X * side * 0.012f, new Vector3(0.1f, 0.34f, 0.012f), Quaternion.LookRotation(X * side), Hx("1E9E4A"));
                    if (zEnd > 2.3f)
                    {   // a coin-in weighing machine on the side away from the counter, past the doorway
                        float wx = -side * (hw - 0.62f), wz = DoorZ + 0.15f;
                        Box(M.Plain, wx, 0.06f, wz, 0.32f, 0.08f, 0.32f, Hx("1F3A5F"));
                        Box(M.Metal, wx, 0.6f, wz + 0.13f, 0.05f, 1.0f, 0.05f, Steel);
                        Box(M.Plain, wx, 1.15f, wz + 0.13f, 0.28f, 0.28f, 0.08f, Hx("C8202A"));
                        Box(M.Glow, wx, 1.17f, wz + 0.085f, 0.14f, 0.08f, 0.01f, Color.white);
                        Col(wx, 0.6f, wz + 0.05f, 0.34f, 1.2f, 0.34f);
                    }
                }
                else if (u.kind == Atlas.RoomOptical)
                {
                    if (D >= 2.7f) BackShelves(-hw + 0.05f, hw - 0.05f, 0.24f, top, 5, (s, run, o, len, hAv, row) => Specs(s, run, o, len), White, false);
                    SideShelves(0.35f, zEnd, 0.26f, top, 6, (s, run, o, len, hAv, row) => Specs(s, run, o, len), White, 0, false);
                    // two glass tables with a mirror each down the middle, an eye chart on the wall
                    if (W >= 3.2f && zEnd - 1.6f > 0.8f)
                        for (float z = 1.7f; z < zEnd - 0.5f; z += 1.4f)
                        {
                            Box(M.Glass, 0f, 0.75f, z, 0.9f, 0.02f, 0.6f, Color.white);
                            Box(M.Metal, 0f, 0.37f, z, 0.06f, 0.74f, 0.06f, Steel);
                            Col(0f, 0.38f, z, 0.9f, 0.76f, 0.6f);
                            BoxW(M.Metal, P(0f, 0.95f, z), new Vector3(0.22f, 0.3f, 0.01f), q * Quaternion.Euler(0f, 90f, 0f), new Color(0.9f, 0.92f, 0.94f));
                        }
                    Vector3 ec = P(-side * (hw - 0.02f), 1.55f, Mathf.Max(0.5f, zEnd + 0.1f));
                    var er = Quaternion.LookRotation(X * side);
                    BoxW(M.Plain, ec, new Vector3(0.42f, 0.6f, 0.012f), er, White);
                    string[] lines = { "E", "F P", "T O Z", "L P E D" };
                    for (int i = 0; i < lines.Length; i++)
                    {
                        var mb = B(M.Letters);
                        int s0 = mb.VertexCount;
                        Glyph3D.Write(mb, lines[i], Glyph3D.Face.Block, ec + X * side * 0.008f + Vector3.up * (0.2f - i * 0.13f), X * side, 0.09f - i * 0.015f, 0.004f, 0.36f,
                                      Atlas.SolidUV(Pal.IronBlack), Atlas.SolidUV(Pal.IronBlack));
                        Fill(mb, s0, Color.white);
                    }
                }
                else
                {   // phones
                    if (D >= 2.7f) BackShelves(-hw + 0.05f, hw - 0.05f, 0.3f, top, 5, (s, run, o, len, hAv, row) => Boxes(s, run, o, len, hAv, new[] { Hx("2B2B2B"), White, Hx("1D4E9E"), Hx("C8202A") }, 0.1f, 0.14f, 0.05f), White, false);
                    SideShelves(0.35f, zEnd, 0.3f, top, 5, (s, run, o, len, hAv, row) => { if (row == 2) Phones(s, run, o, len); else Boxes(s, run, o, len, hAv, new[] { Hx("2B2B2B"), White, Hx("1D4E9E"), Hx("F2B705"), Hx("2E8B57") }, 0.09f, 0.15f, 0.04f); }, White, 0, false);
                    // phones on show under the counter's glass, a poster on the wall
                    if (cx1 - cx0 > 0.5f) Phones(P(cx0 + 0.05f, 0.67f, czc + 0.02f), X, -Z, cx1 - cx0 - 0.1f);
                    Picture(P(-side * (hw - 0.02f), 1.75f, Mathf.Max(0.6f, zEnd * 0.5f)), X * side, 0.8f, 0.55f, Hx("1D4E9E"), Hx("F2B705"));
                }
            }

            void Office()
            {
                float W = 2f * hw;
                if (u.kind == Atlas.RoomBank)
                {
                    // the teller counter across the room with glass over it, desks behind, chairs to wait on, an ATM by the door
                    float zc = Mathf.Clamp(D * 0.55f, 1.4f, D - 1.1f);
                    Box(M.Planks, 0f, 0.52f, zc, W, 1.04f, 0.5f, Hx("6B4A32"), 1.5f);
                    Box(M.Gloss, 0f, 1.06f, zc - 0.03f, W, 0.04f, 0.58f, Hx("DAD2C4"));
                    Col(0f, 0.55f, zc, W, 1.1f, 0.5f);
                    int wins = Mathf.Max(1, Mathf.RoundToInt(W / 1.6f));
                    for (int i = 0; i <= wins; i++) Box(M.Metal, -hw + W * i / wins, 1.5f, zc, 0.04f, 0.9f, 0.04f, Steel);
                    for (int i = 0; i < wins; i++)
                    {
                        float x = -hw + W * (i + 0.5f) / wins;
                        BoxW(M.Glass, P(x, 1.6f, zc), new Vector3(W / wins - 0.06f, 0.7f, 0.012f), q, Color.white);
                        Box(M.Plain, x, 1.12f, zc - 0.05f, 0.3f, 0.06f, 0.012f, Hx("1F3A5F"));
                        if (zc + 1.0f < D) { Box(M.Planks, x, 0.74f, zc + 0.65f, 1.0f, 0.04f, 0.55f, WoodTint); Box(M.Gloss, x, 0.95f, zc + 0.75f, 0.42f, 0.28f, 0.03f, Hx("1A1A1A")); Col(x, 0.38f, zc + 0.65f, 1.0f, 0.76f, 0.55f); }
                    }
                    Col(0f, 1.5f, zc, W, 0.9f, 0.08f);
                    keeper = P(-hw + W * 0.5f / wins, 0.02f, Mathf.Min(zc + 0.45f, D - 0.25f));
                    till = P(-hw + W * 0.5f / wins, 0.9f, zc - 0.6f);
                    for (float z = 0.6f; z < zc - 0.7f; z += 0.55f) Chair(P(side * (hw - 0.35f), 0f, z), -X * side, Hx("444444"), Hx("1F3A5F"));
                    if (zc > 3.0f)
                    {   // the ATM past the doorway
                        Vector3 a = P(-side * (hw - 0.45f), 0f, DoorZ + 0.45f);
                        BoxW(M.Metal, a + Vector3.up * 0.9f, new Vector3(0.7f, 1.8f, 0.6f), Quaternion.LookRotation(X * side), Hx("C8202A"));
                        BoxW(M.Glow, a + Vector3.up * 1.35f + X * side * 0.305f, new Vector3(0.3f, 0.22f, 0.01f), Quaternion.LookRotation(X * side), Color.white);
                        k.col.Box(a + Vector3.up * 0.9f, new Vector3(0.6f, 1.8f, 0.7f), q, Vector2.zero);
                    }
                }
                else
                {
                    // a travel desk or two, chairs both sides, mountain posters, a brochure rack
                    float zc = Mathf.Clamp(D - 1.3f, 1.2f, D - 0.8f);
                    float dw = Mathf.Min(W - 0.6f, 1.6f);
                    Box(M.Planks, 0f, 0.74f, zc, dw, 0.04f, 0.75f, WoodTint);
                    Box(M.Planks, 0f, 0.37f, zc + 0.3f, dw - 0.05f, 0.7f, 0.04f, Color.Lerp(WoodTint, Black, 0.2f));
                    Col(0f, 0.38f, zc, dw, 0.76f, 0.75f);
                    Box(M.Gloss, 0f, 0.98f, zc + 0.2f, 0.48f, 0.3f, 0.03f, Hx("1A1A1A"));
                    BoxW(M.Glow, P(0f, 0.98f, zc + 0.18f), new Vector3(0.44f, 0.26f, 0.005f), Quaternion.LookRotation(-Z), Color.white);
                    Chair(P(0f, 0f, zc + 0.65f), -Z, Hx("333333"), Hx("2B2B2B"));
                    if (zc - 0.6f > 1.0f) foreach (float x in new[] { -0.4f, 0.4f }) Chair(P(x, 0f, zc - 0.6f), Z, Hx("333333"), Hx("1F3A5F"));
                    keeper = P(0f, 0.02f, Mathf.Min(zc + 0.6f, D - 0.25f));
                    till = P(0f, 0.9f, zc - 0.55f);
                    Color[] sky = { Hx("4A7FB5"), Hx("6FA0C8"), Hx("D9781E") }, hill = { Hx("2E5E3E"), Hx("EDE6D6"), Hx("4E6B3A") };
                    for (int i = 0; i < 3; i++)
                    {
                        float z = 0.7f + i * 1.1f;
                        if (z > D - 0.6f) break;
                        foreach (int s in new[] { -1, 1 }) Picture(P(s * (hw - 0.02f), 1.6f, z), -X * s, 0.7f, 0.5f, sky[(i + (s > 0 ? 1 : 0)) % 3], hill[i % 3]);
                    }
                    if (D > 2.4f)
                    {   // the rack of folders by the door
                        Vector3 a = P(side * (hw - 0.2f), 0f, 0.4f);
                        BoxW(M.Metal, a + Vector3.up * 0.75f, new Vector3(0.4f, 1.5f, 0.25f), Quaternion.LookRotation(-X * side), Hx("333333"));
                        for (int i = 0; i < 4; i++)
                            BoxW(M.Gloss, a + Vector3.up * (0.4f + i * 0.3f) - X * side * 0.13f, new Vector3(0.34f, 0.22f, 0.012f), Quaternion.LookRotation(-X * side) * Quaternion.Euler(-12f, 0f, 0f),
                                 Pick(new[] { Hx("1D4E9E"), Hx("2E8B57"), Hx("F2B705"), Hx("C8202A") }));
                        k.col.Box(a + Vector3.up * 0.75f, new Vector3(0.4f, 1.5f, 0.25f), q, Vector2.zero);
                    }
                }
                if (D > 2.2f) Plant(P(-side * (hw - 0.3f), 0f, D - 0.35f), 1f);
            }

            void Hotel()
            {
                float W = 2f * hw;
                bool heritage = u.kind == Atlas.RoomHotelHeritage;
                Color wood = heritage ? Hx("5A3A22") : Hx("7A5A40");
                float zc = Mathf.Clamp(D - 1.1f, 1.2f, D - 0.7f), len = Mathf.Min(W - 0.8f, 2.6f);
                float x0 = side > 0 ? hw - len - 0.05f : -hw + 0.05f;
                Box(M.Planks, x0 + len * 0.5f, 0.52f, zc, len, 1.04f, 0.6f, wood, 1.5f);
                Box(M.Gloss, x0 + len * 0.5f, 1.06f, zc - 0.03f, len + 0.06f, 0.04f, 0.68f, heritage ? Hx("2A1D14") : Hx("E6E1D6"));
                for (float x = x0 + 0.3f; x < x0 + len - 0.2f; x += 0.5f) Box(M.Planks, x, 0.55f, zc - 0.302f, 0.36f, 0.8f, 0.01f, Color.Lerp(wood, Black, 0.25f));
                Col(x0 + len * 0.5f, 0.55f, zc, len, 1.1f, 0.6f);
                Cyl(M.Metal, P(x0 + 0.3f, 1.08f, zc - 0.15f), 0.04f, 0.03f, 0.04f, 12, Hx("C9A227"));   // the bell
                keeper = P(x0 + len * 0.5f, 0.02f, Mathf.Min(zc + 0.6f, D - 0.25f));
                till = P(x0 + len * 0.3f, 0.9f, zc - 0.65f);
                // the key board behind the desk
                Vector3 kb = P(x0 + len * 0.5f, 1.6f, D - 0.02f);
                BoxW(M.Planks, kb, new Vector3(Mathf.Min(len, 1.5f), 0.7f, 0.03f), Quaternion.LookRotation(-Z), wood, 0.6f);
                for (int i = 0; i < 12; i++)
                    Box(M.Metal, x0 + len * 0.5f + (i % 6 - 2.5f) * 0.2f, 1.75f - (i / 6) * 0.3f, D - 0.05f, 0.03f, 0.1f, 0.01f, Hx("C9A227"));
                // the carpet from the door, a sofa and a low table on the other side, a plant, pictures
                Box(M.Cloth, aisle * 0.5f, 0.012f, zc * 0.5f, Mathf.Min(1.2f, W - 0.6f), 0.012f, zc - 0.5f, heritage ? Hx("7A1E22") : Hx("6B6B6B"), 0.5f);
                float sofaZ = dside == -side ? DoorZ : 0.5f;
                if (W >= 3f && Mathf.Min(zc - 0.4f, sofaZ + 2.1f) - sofaZ > 0.9f)
                {
                    float sx = -side * (hw - 0.45f), z0 = sofaZ, z1 = Mathf.Min(zc - 0.4f, sofaZ + 2.1f);
                    Box(M.Cloth, sx, 0.24f, (z0 + z1) * 0.5f, 0.75f, 0.42f, z1 - z0, heritage ? Hx("7A1E22") : Hx("2F4A6B"), 0.5f);
                    Box(M.Cloth, sx - side * 0.0f + (-side) * 0.3f, 0.62f, (z0 + z1) * 0.5f, 0.18f, 0.42f, z1 - z0, heritage ? Hx("5E1418") : Hx("243A55"), 0.5f);
                    Col(sx, 0.4f, (z0 + z1) * 0.5f, 0.75f, 0.8f, z1 - z0);
                    Box(M.Planks, sx + side * 0.7f, 0.42f, (z0 + z1) * 0.5f, 0.5f, 0.04f, Mathf.Min(0.9f, z1 - z0), wood);
                    Box(M.Planks, sx + side * 0.7f, 0.2f, (z0 + z1) * 0.5f, 0.42f, 0.4f, Mathf.Min(0.8f, z1 - z0 - 0.1f), Color.Lerp(wood, Black, 0.3f));
                    Col(sx + side * 0.7f, 0.22f, (z0 + z1) * 0.5f, 0.5f, 0.44f, Mathf.Min(0.9f, z1 - z0));
                }
                Plant(P(side * (hw - 0.3f), 0f, 0.4f), 1.1f);
                foreach (int s in new[] { -1, 1 }) Picture(P(s * (hw - 0.02f), 1.7f, Mathf.Max(0.8f, zc * 0.5f)), -X * s, 0.6f, 0.45f, Hx("8A6A2E"), Hx("2F4A2A"));
                if (heritage)
                {   // a wooden dado all round and a chandelier
                    foreach (int s in new[] { -1, 1 }) Box(M.Planks, s * (hw - 0.012f), 0.5f, D * 0.5f, 0.02f, 1.0f, D, Hx("8A6448"), 1.5f);
                    Vector3 ch = P(0f, Hc - 0.55f, zc * 0.5f);
                    Lmb(M.Metal, ch + Vector3.up * 0.55f, ch, 0.01f, Hx("C9A227"));
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f;
                        Vector3 arm = ch + new Vector3(Mathf.Cos(a) * 0.3f, 0f, Mathf.Sin(a) * 0.3f);
                        Lmb(M.Metal, ch, arm, 0.008f, Hx("C9A227"), 4);
                        BoxW(M.Glow, arm + Vector3.up * 0.05f, new Vector3(0.03f, 0.08f, 0.03f), Quaternion.identity, Color.white);
                    }
                    Lamp(0f, Hc - 0.6f, zc * 0.5f, 0.8f, 2.6f);
                }
            }

            void SweetShop()
            {
                bool bakery = u.kind == Atlas.RoomBakery;
                float zc = BackCounter(0.6f, true, bakery ? Hx("5A3A22") : Hx("C9A227"), 1.0f, D >= 2.7f ? 0.36f : 0f);
                float zEnd = zc - 0.65f, top = Mathf.Min(Hc - 0.55f, 2.15f);
                // glass cases of sweets / cakes down one side
                if (zEnd - 0.4f > 0.6f)
                {
                    float x = side * (hw - 0.35f), z0 = 0.4f, z1 = zEnd;
                    Box(M.Plain, x, 0.3f, (z0 + z1) * 0.5f, 0.6f, 0.6f, z1 - z0, bakery ? Hx("5A3A22") : Hx("F4E7D3"));
                    Box(M.Glass, x, 0.82f, (z0 + z1) * 0.5f, 0.58f, 0.44f, z1 - z0 - 0.02f, Color.white);
                    Box(M.Glass, x, 1.05f, (z0 + z1) * 0.5f, 0.6f, 0.02f, z1 - z0, Color.white);
                    Col(x, 0.53f, (z0 + z1) * 0.5f, 0.6f, 1.06f, z1 - z0);
                    Sweets(P(x, 0.62f, z0 + 0.05f), Z, -X * side, z1 - z0 - 0.1f, bakery);
                    Lamp(x, 1.0f, (z0 + z1) * 0.5f, 0.35f, 0.8f);
                }
                if (D >= 2.7f)
                    BackShelves(-hw + 0.05f, hw - 0.05f, 0.34f, top, 4, (s, run, o, len, hAv, row) =>
                        Boxes(s, run, o, len, hAv, bakery ? new[] { Hx("C49A6C"), Hx("F2F2F2"), Hx("C8202A"), Hx("1D4E9E") } : new[] { Hx("C8202A"), Hx("C9A227"), Hx("F2B705"), Hx("E85D8A") },
                              0.22f, 0.07f, 0.2f, !bakery), WoodTint);
                // the other wall: shelves of tins / boxes, or a mirror strip
                SideShelves(0.4f, zEnd, 0.34f, top, 4, (s, run, o, len, hAv, row) =>
                    { if (bakery && row == 1) Jars(s, run, o, len, hAv, new[] { Hx("C98B4B"), Hx("5A3424"), Hx("F2DDB3") }); else Boxes(s, run, o, len, hAv, new[] { Hx("C8202A"), Hx("C9A227"), Hx("F2F2F2"), Hx("2E8B57") }, 0.2f, 0.08f, 0.18f, true); },
                    WoodTint, -side);
                // a scale on the counter by the till
                float sx = Mathf.Lerp(cx0, cx1, side > 0 ? 0.55f : 0.45f);
                Box(M.Metal, sx, 1.03f, czc, 0.26f, 0.06f, 0.26f, Steel);
                Cyl(M.Metal, P(sx, 1.06f, czc), 0.11f, 0.12f, 0.02f, 16, Steel);
            }

            void Dining()
            {
                float W = 2f * hw;
                int kind = u.kind;
                Color wood = kind == Atlas.RoomFastFood ? Hx("C8202A") : kind == Atlas.RoomIceCream ? Hx("F2B8C6") : kind == Atlas.RoomCafe ? Hx("6F7C6C") : Hx("4A2E1C");
                Color top = kind == Atlas.RoomFastFood || kind == Atlas.RoomIceCream ? Hx("F4F4F2") : WoodTint;
                Color seatC = kind == Atlas.RoomRestPunjabi ? Hx("7A1E22") : kind == Atlas.RoomRestTibetan ? Hx("C8202A") : kind == Atlas.RoomCafe ? Hx("D49A2E") : Hx("2F4A6B");
                // the counter at the back on the far side, the kitchen door beside it
                float zc = Mathf.Max(D - 0.95f, Mathf.Min(1.4f, D - 0.6f));
                float len = Mathf.Clamp(W * 0.55f, 1.0f, 2.4f);
                float x0 = side > 0 ? hw - len - 0.05f : -hw + 0.05f;
                Counter(x0, x0 + len, zc, 0.55f, 1.0f, kind == Atlas.RoomFastFood ? Hx("1A1A1A") : Hx("5A3A22"), kind == Atlas.RoomIceCream);
                float kx = side > 0 ? x0 - 0.55f : x0 + len + 0.55f;
                if (Mathf.Abs(kx) < hw - 0.4f)
                {
                    Box(M.Plain, kx, 1.05f, D - 0.01f, 0.85f, 2.1f, 0.02f, Hx("1A1A1A"));
                    Box(M.Planks, kx, 2.13f, D - 0.03f, 1.0f, 0.07f, 0.05f, DarkWood);
                    Box(M.Cloth, kx, 1.85f, D - 0.04f, 0.8f, 0.45f, 0.01f, kind == Atlas.RoomRestTibetan ? Hx("1D4E9E") : Hx("C8202A"), 0.5f);
                }
                // what stands on the counter by kind
                float cx = x0 + len * 0.5f;
                switch (kind)
                {
                    case Atlas.RoomCafe:
                        Box(M.Metal, cx + 0.25f, 1.24f, zc + 0.05f, 0.55f, 0.42f, 0.4f, Steel);
                        Box(M.Gloss, cx + 0.25f, 1.46f, zc + 0.05f, 0.57f, 0.04f, 0.42f, Black);
                        for (int i = 0; i < 4; i++) Cyl(M.Gloss, P(cx - 0.35f + (i % 2) * 0.1f, 1.02f + (i / 2) * 0.08f, zc), 0.04f, 0.035f, 0.075f, 10, White);
                        break;
                    case Atlas.RoomRestTibetan:
                        for (int i = 0; i < 3; i++) Cyl(M.Metal, P(cx + 0.3f, 1.02f + i * 0.13f, zc + 0.05f), 0.19f, 0.19f, 0.12f, 16, Steel);
                        Flags(Hc - 0.15f, 0.5f, D - 0.6f);
                        break;
                    case Atlas.RoomRestPunjabi:
                        if (D > 3f) Cyl(M.Plain, P(cx, 0f, D - 0.35f) + X * 0f, 0.34f, 0.28f, 0.85f, 18, Hx("9C5A3C"));
                        for (int i = 0; i < 4; i++) Cyl(M.Metal, P(cx - 0.4f + i * 0.2f, 1.02f, zc - 0.05f), 0.08f, 0.1f, 0.12f, 12, Hx("B87333"), false);
                        break;
                    case Atlas.RoomFastFood:
                        for (int i = 0; i < 3; i++)
                        {
                            float mx = cx - len * 0.33f + i * len * 0.33f;
                            BoxW(M.Glow, P(mx, Hc - 0.45f, D - 0.03f), new Vector3(len * 0.3f, 0.5f, 0.02f), Quaternion.LookRotation(-Z), Color.white);
                            BoxW(M.Gloss, P(mx, Hc - 0.45f, D - 0.045f), new Vector3(len * 0.3f - 0.04f, 0.46f, 0.005f), Quaternion.LookRotation(-Z), i == 1 ? Hx("F2B705") : Hx("C8202A"));
                        }
                        break;
                    case Atlas.RoomIceCream:
                        Color[] flav = { Hx("F7E6C4"), Hx("5A3424"), Hx("F2B8C6"), Hx("A6C48A"), Hx("F7D57A"), Hx("B3263A") };
                        for (int i = 0; i < 6; i++) Box(M.Gloss, x0 + 0.25f + i * (len - 0.5f) / 5f, 0.9f, zc, 0.18f, 0.06f, 0.2f, flav[i]);
                        break;
                }
                // tables: one column along the wall away from the door, two in a wide room; chairs facing each other in z
                var rest = root.gameObject.AddComponent<Restaurant>();
                rest.title = u.name;
                rest.menu = Menu(kind);
                rest.populateRange = 16f;
                var kitchen = new GameObject("Kitchen").transform;
                kitchen.SetParent(root, true);
                kitchen.position = P(Mathf.Clamp(kx, -hw + 0.4f, hw - 0.4f), 0.05f, zc - 0.5f);
                rest.kitchen = kitchen;
                var seats = new List<RestaurantSeat>();
                void Seat(Vector3 pos, Vector3 face, Vector3 tableTop)
                {
                    var sgo = new GameObject("Seat " + (seats.Count + 1));
                    sgo.transform.SetParent(root, true);
                    sgo.transform.SetPositionAndRotation(pos + Vector3.up * 0.05f, Quaternion.LookRotation(face));
                    var s = sgo.AddComponent<RestaurantSeat>();
                    s.restaurant = rest;
                    s.index = seats.Count;
                    s.radius = 0.9f;
                    var tt = new GameObject("Table").transform;
                    tt.SetParent(sgo.transform, true);
                    tt.position = tableTop;
                    s.table = tt;
                    seats.Add(s);
                }
                var cols = new List<float>();
                if (W >= 3.5f) { cols.Add(-hw + 0.5f); cols.Add(hw - 0.5f); }
                else cols.Add(aisle >= 0f ? -hw + 0.5f : hw - 0.5f);
                float zMax = zc - 0.75f;
                foreach (float x in cols)
                    for (float z = dside != 0 && Mathf.Sign(x) == dside ? DoorZ + 0.3f : 0.95f; z + 0.55f <= zMax && seats.Count < 12; z += 1.65f)
                    {
                        Vector3 tc = P(x, 0f, z + 0.27f);
                        Table(tc, 0.75f, 0.6f, top, kind != Atlas.RoomFastFood && kind != Atlas.RoomIceCream);
                        Vector3 tt = tc + Vector3.up * 0.76f;
                        Vector3 c1 = P(x, 0f, z - 0.25f), c2 = P(x, 0f, z + 0.79f);
                        if (z - 0.25f > 0.25f) { Chair(c1, Z, wood, seatC); Seat(c1, Z, tt); }
                        Chair(c2, -Z, wood, seatC); Seat(c2, -Z, tt);
                        if (kind == Atlas.RoomCafe || kind == Atlas.RoomIceCream) Pendant(x, z + 0.27f);
                    }
                rest.seats = seats.ToArray();
                // pictures, a fan, a plant by the door
                for (int i = 0; i < 3; i++)
                {
                    float z = 0.8f + i * 1.3f;
                    if (z > zMax) break;
                    foreach (int s in new[] { -1, 1 }) Picture(P(s * (hw - 0.02f), 1.75f, z), -X * s, 0.5f, 0.38f, Pick(new[] { Hx("C0892E"), Hx("7A1E22"), Hx("2E5A7A"), Hx("3F6B3A") }), Pick(new[] { Hx("EDE6D6"), Hx("D9C38A") }));
                }
                if (kind == Atlas.RoomRestFamily || kind == Atlas.RoomRestPunjabi || kind == Atlas.RoomRestMulti) Fan(0f, Mathf.Min(1.6f, zMax * 0.5f));
                if (D > 2.4f && !u.glass) Plant(P(aisle >= 0f ? hw - 0.3f : -hw + 0.3f, 0f, 0.35f), 0.9f);
            }

            void Pendant(float x, float z)
            {
                Vector3 b = P(x, Hc - 0.75f, z);
                Lmb(M.Plain, P(x, Hc, z), b + Vector3.up * 0.12f, 0.005f, Black, 3);
                Cyl(M.Metal, b - Vector3.up * 0.05f, 0.16f, 0.05f, 0.18f, 14, u.kind == Atlas.RoomCafe ? Hx("2B2B2B") : Hx("F2B8C6"), false);
                Sph(M.Glow, b - Vector3.up * 0.02f, Vector3.one * 0.045f, Color.white);
                lamps.Add((b - Vector3.up * 0.1f, 0.7f, 1.5f));
            }

            // ---- the name on the back wall, the lights, the bake
            void NameBoard()
            {
                float bw = Mathf.Min(2f * hw - 0.5f, 2.4f), by = Hc - 0.3f;
                if (bw < 0.8f) return;
                var mb = B(M.Letters);
                int s0 = mb.VertexCount;
                var rot = Quaternion.LookRotation(-Z);
                mb.Box(P(0f, by, D - 0.025f), new Vector3(bw, 0.36f, 0.03f), rot, Atlas.SolidUV(u.board));
                Glyph3D.Write(mb, u.name, (Glyph3D.Face)u.face, P(0f, by, D - 0.045f), -Z, 0.16f, 0.02f, bw - 0.25f, new Vector2(u.fu, u.fv), new Vector2(u.su, u.sv));
                Fill(mb, s0, Color.white);
            }

            void Lights()
            {
                // tube lights along the room (two rows in a wide one), each a glowing tube in a white fitting
                float W = 2f * hw;
                int n = Mathf.Max(1, Mathf.RoundToInt(D / 2.3f));
                float[] xs = W >= 3.6f ? new[] { -W * 0.22f, W * 0.22f } : new[] { 0f };
                foreach (float x in xs)
                    for (int i = 0; i < n; i++)
                    {
                        float z = D * (i + 0.5f) / n;
                        Box(M.Plain, x, Hc - 0.025f, z, 0.1f, 0.03f, 1.25f, White);
                        BoxW(M.Glow, P(x, Hc - 0.05f, z), new Vector3(0.035f, 0.035f, 1.18f), q, Color.white);
                        Lamp(x, Hc - 0.12f, z, xs.Length > 1 ? 0.85f : 1.1f, 2.4f);
                    }
                // the real light (people in the room), on only while the camera is at or in it
                var lg = new GameObject("Shop light").AddComponent<Light>();
                lg.transform.SetParent(root, true);
                lg.transform.position = P(0f, Hc - 0.3f, D * 0.5f);
                lg.type = LightType.Point;
                lg.color = new Color(1f, 0.93f, 0.82f);
                lg.range = Mathf.Max(W, D) * 0.9f + 1.5f;
                lg.intensity = 1.6f;
                lg.shadows = LightShadows.None;
                lg.enabled = false;
                var zone = new GameObject("Inside " + u.name).AddComponent<InteriorZone>();
                zone.transform.SetParent(root, true);
                zone.transform.SetPositionAndRotation(P(0f, 0f, D * 0.5f), q);
                zone.size = new Vector3(W, Hc, D);
                zone.lights = new[] { lg };
                zone.wakeDistance = Mathf.Max(W, D) * 0.5f + 2.5f;
                zone.echo = false;
            }

            void Bake()
            {
                for (int m = 0; m < Baked; m++)
                {
                    var mb = k.mb[m];
                    while (mb.C.Count < mb.V.Count) mb.C.Add(new Color32(255, 255, 255, 0));
                    for (int i = start[m]; i < mb.V.Count; i++)
                    {
                        Vector3 v = mb.V[i], n = mb.N[i], d0 = v - O;
                        float lx = Vector3.Dot(d0, X), ly = d0.y, lz = Vector3.Dot(d0, Z);
                        float L = 0.12f;
                        foreach (var lamp in lamps)
                        {
                            Vector3 to = lamp.p - v;
                            float dist = Mathf.Max(to.magnitude, 0.05f);
                            float wrap = Mathf.Clamp01((Vector3.Dot(n, to / dist) + 0.3f) / 1.3f);
                            L += lamp.i * wrap / (1f + dist * dist / (lamp.rad * lamp.rad));
                        }
                        // the street's light in at the front
                        L += 0.18f * (1f - S01(lz / 2.5f)) * Mathf.Clamp01(0.5f - 0.5f * Vector3.Dot(n, Z));
                        float wall = Mathf.Min(hw - Mathf.Abs(lx), D - lz);
                        float ao = Mathf.Lerp(0.6f, 1f, S01(wall / 0.6f));
                        if (n.y < 0.7f) ao *= Mathf.Lerp(0.7f, 1f, S01(ly / 0.5f));            // low down on the walls and things
                        if (n.y > -0.7f) ao *= Mathf.Lerp(0.82f, 1f, S01((Hc - ly) / 0.35f));  // up under the ceiling
                        L *= ao;
                        var c = mb.C[i];
                        c.a = (byte)Mathf.Clamp(Mathf.RoundToInt(L / 1.6f * 255f), 0, 255);
                        mb.C[i] = c;
                    }
                }
            }

            void People()
            {
                if (keeper == Vector3.zero) keeper = P(0f, 0.02f, Mathf.Max(0.5f, D - 0.4f));
                var kp = new GameObject("Shopkeeper spot");
                kp.transform.SetParent(root, true);
                kp.transform.SetPositionAndRotation(keeper, Quaternion.LookRotation(-Z));
                kp.AddComponent<MallShopKeeper>().hoursFrom = root;
                var goods = GoodsFor(u.kind);
                if (goods != null)
                {
                    var sgo = new GameObject("Buy at " + u.name);
                    sgo.transform.SetParent(root, true);
                    sgo.transform.position = till == Vector3.zero ? P(0f, 0.9f, Mathf.Max(0.4f, D - 1.6f)) : till;
                    var shop = sgo.AddComponent<Shop>();
                    shop.shopName = u.name;
                    shop.place = "Mall Road";
                    shop.items = goods;
                    shop.radius = 1.5f;
                    shop.hoursFrom = root;
                }
            }
        }
    }
}
