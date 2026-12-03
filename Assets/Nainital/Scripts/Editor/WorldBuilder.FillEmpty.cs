using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// The town's empty ground filled (owner, 3 Dec: "jo areas khaali hai, usme bushes ya kachra wgera add krdo..bahut
    /// khaali khaali hai"). Round the lake, on every bit of open ground - no tree near, no building, wall, road or water,
    /// not a cliff - bushes go in clumps (TreeField type 7, GPU instanced; marked by a yaw of 1000+ so a re-run replaces
    /// them), and along the road edges and the foot of walls the litter of a hill town: plastic bags, chips packets,
    /// bottles, cups, cardboard, dry leaves (mesh chunks on the atlas, no colliders, no shadows).
    /// Runs on the built scene (menu) and as a Build World step after the Street View road.
    /// </summary>
    public static partial class WorldBuilder
    {
        const float FillRadius = 1300f, FillStep = 2.6f;
        const float MarkYaw = 1000f;

        [MenuItem("Nainital/Fill empty ground (bushes + litter)", priority = 42)]
        public static void FillEmptyGroundMenu()
        {
            var world = JsonUtility.FromJson<WorldJson>(System.IO.File.ReadAllText(Root + "/Data/world.json"));
            FixWorldData(world);
            FillEmptyGround(new WorldCtx { world = world });
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        /// <summary>The road surfaces carry no colliders: the roads come from the map data (Clearance: the roads; the
        /// footways, steps and paths are listed here, 1.2 m each side).</summary>
        public static void FillEmptyGround(WorldCtx ctx)
        {
            var roads = new RoadClearance(ctx);
            var paths = new List<(Vector2 a, Vector2 b)>();
            var pathGrid = new Dictionary<long, List<int>>();
            long PKey(Vector2 p) => ((long)Mathf.FloorToInt(p.x / 16f) << 32) ^ (uint)Mathf.FloorToInt(p.y / 16f);
            foreach (var r in ctx.world.roads)
            {
                if (!NotRoads.Contains(r.kind)) continue;
                var line = Geo.ToPoints(r.pts);
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    paths.Add((line[i], line[i + 1]));
                    Vector2 mn = Vector2.Min(line[i], line[i + 1]) - Vector2.one * 3f, mx = Vector2.Max(line[i], line[i + 1]) + Vector2.one * 3f;
                    for (int gx = Mathf.FloorToInt(mn.x / 16f); gx <= Mathf.FloorToInt(mx.x / 16f); gx++)
                        for (int gz = Mathf.FloorToInt(mn.y / 16f); gz <= Mathf.FloorToInt(mx.y / 16f); gz++)
                        {
                            long k = ((long)gx << 32) ^ (uint)gz;
                            if (!pathGrid.TryGetValue(k, out var l)) pathGrid[k] = l = new List<int>();
                            l.Add(paths.Count - 1);
                        }
                }
            }
            bool OnPath(Vector2 p, float half)
            {
                if (!pathGrid.TryGetValue(PKey(p), out var l)) return false;
                foreach (int i in l)
                {
                    var (a, b) = paths[i];
                    Vector2 ab = b - a;
                    float u = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                    if ((p - (a + ab * u)).sqrMagnitude < half * half) return true;
                }
                return false;
            }
            var terrain = Terrain.activeTerrain;
            var field = AssetDatabase.LoadAssetAtPath<TreeField>(Gen + "/TreeField.asset");
            var lakeGo = GameObject.Find("Naini Lake");
            if (!terrain || !field || field.data == null || !lakeGo) { Debug.LogWarning("[Nainital] fill empty: no terrain / TreeField / Naini Lake"); return; }

            // the lakes: bounds of every water renderer (Naini and the small lakes)
            var lakes = new List<Bounds>();
            foreach (var name in new[] { "Naini Lake", "Small lakes (Sariyatal, Khurpatal ...)" })
            {
                var g = GameObject.Find(name);
                if (g) foreach (var r in g.GetComponentsInChildren<Renderer>()) lakes.Add(r.bounds);
            }
            Vector3 lc = Center(lakeGo);
            bool InWater(Vector3 p)
            {
                foreach (var b in lakes)
                    if (p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z && p.y < b.max.y + 0.6f) return true;
                return false;
            }

            // drop the bushes of an earlier run; grid the trees that stand
            var data = new List<float>(field.data.Length);
            int removed = 0;
            for (int i = 0; i + 5 < field.data.Length; i += 6)
            {
                if (field.data[i + 3] == 7 && field.data[i + 5] >= MarkYaw) { removed++; continue; }
                for (int k = 0; k < 6; k++) data.Add(field.data[i + k]);
            }
            // the trees that stand: only their own trunk's ground is kept clear (2.5 m; a 3x3 of 4 m cells left 8 m bare
            // round every tree on the first look)
            var trees = new Dictionary<long, List<Vector2>>();
            long Cell(float x, float z) => ((long)Mathf.FloorToInt(x / 4f) << 32) ^ (uint)Mathf.FloorToInt(z / 4f);
            for (int i = 0; i + 5 < data.Count; i += 6)
            {
                long k = Cell(data[i], data[i + 2]);
                if (!trees.TryGetValue(k, out var l)) trees[k] = l = new List<Vector2>();
                l.Add(new Vector2(data[i], data[i + 2]));
            }
            bool NearTree(float x, float z, float r = 2.5f)
            {
                var p = new Vector2(x, z);
                int reach = Mathf.CeilToInt(r / 4f);
                for (int dx = -reach; dx <= reach; dx++) for (int dz = -reach; dz <= reach; dz++)
                    if (trees.TryGetValue(Cell(x + dx * 4f, z + dz * 4f), out var l))
                        foreach (var t in l) if ((t - p).sqrMagnitude < r * r) return true;
                return false;
            }

            var old = GameObject.Find("Litter (fill empty ground)");
            if (old) Object.DestroyImmediate(old);
            var litterRoot = new GameObject("Litter (fill empty ground)").transform;
            litterRoot.gameObject.isStatic = true;

            var rng = new System.Random(3122026);
            int mask = ~((1 << 8) | (1 << 9) | (1 << 2) | (1 << 10) | (1 << 4));
            var hits = new Collider[16];
            bool Solid(Vector3 p, float r)
            {
                int n = Physics.OverlapSphereNonAlloc(p, r, hits, mask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++) if (!(hits[i] is TerrainCollider)) return true;
                return false;
            }

            var tiles = new Dictionary<long, MeshBuilder>();
            MeshBuilder Tile(Vector3 p)
            {
                long key = ((long)Mathf.FloorToInt(p.x / 200f) << 32) ^ (uint)Mathf.FloorToInt(p.z / 200f);
                if (!tiles.TryGetValue(key, out var mb)) tiles[key] = mb = new MeshBuilder();
                return mb;
            }

            int bushes = 0, litter = 0, empty = 0;
            float y0 = terrain.transform.position.y;
            for (float x = lc.x - FillRadius; x <= lc.x + FillRadius; x += FillStep)
                for (float z = lc.z - FillRadius; z <= lc.z + FillRadius; z += FillStep)
                {
                    float px = x + (float)(rng.NextDouble() - 0.5) * FillStep, pz = z + (float)(rng.NextDouble() - 0.5) * FillStep;
                    if ((new Vector2(px - lc.x, pz - lc.z)).sqrMagnitude > FillRadius * FillRadius) continue;
                    var p = new Vector3(px, terrain.SampleHeight(new Vector3(px, 0f, pz)) + y0, pz);
                    if (InWater(p) || NearTree(px, pz)) continue;
                    Vector3 tp = terrain.transform.InverseTransformPoint(p);
                    var tn = terrain.terrainData.GetInterpolatedNormal(tp.x / terrain.terrainData.size.x, tp.z / terrain.terrainData.size.z);
                    if (tn.y < 0.72f) continue;                                       // cliffs and steep cuts stay bare
                    var p2 = new Vector2(px, pz);
                    bool onRoad = roads.Blocked(p2, 0f) || OnPath(p2, 1.2f);
                    // litter lies in the gutter too: the road's last 0.7 m and 2.5 m beyond
                    bool roadEdge = roads.Blocked(p2, 2.5f) && !roads.Blocked(p2, -0.7f);
                    if (onRoad && !roadEdge) continue;
                    if (Solid(p + Vector3.up * 0.9f, 1.1f)) continue;                 // a building, a wall, a prop
                    empty++;
                    bool road = roadEdge || roads.Blocked(p2, 3.2f) || OnPath(p2, 3f);
                    bool wall = !road && Solid(p + Vector3.up * 1.0f, 2.6f);
                    bool bushOk = !roads.Blocked(p2, 1.3f) && !OnPath(p2, 1.8f);

                    // bushes: clumps on the open ground, a thinner line by roads and walls
                    double chance = road ? 0.14 : wall ? 0.34 : 0.30;   // first look (3 Dec): 0.10/0.22/0.16 still read bare
                    if (NearTree(px, pz, 6f)) chance *= 0.3;            // under the forest: a little undergrowth, not 200k bushes
                    if (bushOk && rng.NextDouble() < chance)
                    {
                        int clump = 1 + (rng.NextDouble() < 0.45 ? 1 : 0) + (rng.NextDouble() < 0.2 ? 1 : 0);
                        for (int k = 0; k < clump; k++)
                        {
                            Vector3 q = p + new Vector3((float)(rng.NextDouble() - 0.5) * 2.2f, 0f, (float)(rng.NextDouble() - 0.5) * 2.2f) * (k == 0 ? 0f : 1f);
                            q.y = terrain.SampleHeight(q) + y0;
                            var q2 = new Vector2(q.x, q.z);
                            if (k > 0 && (Solid(q + Vector3.up * 0.8f, 0.7f) || roads.Blocked(q2, 1.3f) || OnPath(q2, 1.8f) || InWater(q))) continue;
                            float sc = 0.45f + (float)rng.NextDouble() * 0.65f;
                            data.Add(q.x); data.Add(q.y - 0.12f * sc); data.Add(q.z);
                            data.Add(7); data.Add(sc); data.Add(MarkYaw + (float)rng.NextDouble() * 360f);
                            bushes++;
                        }
                    }
                    // litter: by the roads and the walls, a little on open ground
                    // weeds and stones on the bare earth (cheap: a few cards each, in the litter chunks)
                    if (rng.NextDouble() < (road ? 0.3 : 0.28))
                    {
                        int tufts = 2 + rng.Next(4);
                        for (int k = 0; k < tufts; k++)
                        {
                            Vector3 q = p + new Vector3((float)(rng.NextDouble() - 0.5) * 2.6f, 0f, (float)(rng.NextDouble() - 0.5) * 2.6f);
                            q.y = terrain.SampleHeight(q) + y0;
                            var q2 = new Vector2(q.x, q.z);
                            if (roads.Blocked(q2, 0.2f) || OnPath(q2, 1.2f) || InWater(q)) continue;
                            Weed(Tile(q), q, rng);
                        }
                    }
                    double lchance = road ? 0.55 : wall ? 0.4 : 0.1;
                    int pieces = rng.NextDouble() < lchance ? 1 + rng.Next(road ? 4 : 2) : 0;
                    for (int k = 0; k < pieces; k++)
                    {
                        Vector3 q = p + new Vector3((float)(rng.NextDouble() - 0.5) * 2.4f, 0f, (float)(rng.NextDouble() - 0.5) * 2.4f);
                        q.y = terrain.SampleHeight(q) + y0;
                        var q2 = new Vector2(q.x, q.z);
                        if (roads.Blocked(q2, -0.7f) || InWater(q)) continue;   // not out in the lane where the wheels go
                        Litter(Tile(q), q, tn, rng);
                        litter++;
                    }
                }

            field.data = data.ToArray();
            EditorUtility.SetDirty(field);
            var tr = Object.FindAnyObjectByType<TreeRenderer>();
            if (tr) { tr.enabled = false; tr.enabled = true; tr.gameObject.name = "Forest (" + field.Count + " trees and bushes, GPU instanced)"; }

            var bank = AssetDatabase.LoadAssetAtPath<AssetBank>(Gen + "/WorldMeshes.asset");
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/Materials/M_Atlas.mat");
            int ti = 0;
            foreach (var kv in tiles)
            {
                if (kv.Value.VertexCount == 0) continue;
                var mesh = kv.Value.ToMesh("Litter_" + ti);
                if (bank) AssetDatabase.AddObjectToAsset(mesh, bank);
                var go = new GameObject("Litter " + ti++);
                go.transform.SetParent(litterRoot, false);
                go.isStatic = true;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = atlas;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Nainital] fill empty ground: {empty} empty spots in {FillRadius} m of the lake, {bushes} bushes ({removed} of an earlier run replaced), {litter} pieces of litter in {ti} chunks");
        }

        static Vector3 Center(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return g.transform.position;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b.center;
        }

        /// <summary>A tuft of wild grass and weeds (three crossed blade cards, green or dry), now and then a stone.</summary>
        static void Weed(MeshBuilder mb, Vector3 p, System.Random rng)
        {
            mb.M = Matrix4x4.TRS(p, Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f), Vector3.one);
            if (rng.NextDouble() < 0.18)
            {
                float s = 0.08f + (float)rng.NextDouble() * 0.16f;
                mb.Sphere(new Vector3(0f, s * 0.25f, 0f), new Vector3(s * 1.3f, s * 0.7f, s), 6, 3, Atlas.SolidUV(rng.NextDouble() < 0.5 ? Pal.StoneGrey : Pal.Concrete));
            }
            else
            {
                Vector2 c = Atlas.ExtraUV(rng.NextDouble() < 0.65 ? Px.GrassBlade : Px.GrassDry);
                // six thin blades leaning out from the root (three wide cards read as paper tents on the first look)
                float h = 0.25f + (float)rng.NextDouble() * 0.35f;
                for (int k = 0; k < 12; k++)   // 6 thin ones read as stray hairs: 12, a little wider, from a wider root
                {
                    float a = k * Mathf.PI / 6f + (float)rng.NextDouble() * 0.4f;
                    Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 side = Vector3.Cross(Vector3.up, outDir) * 0.045f;
                    Vector3 root = outDir * (0.04f + (float)rng.NextDouble() * 0.08f);
                    Vector3 tip = outDir * (0.12f + (float)rng.NextDouble() * 0.2f) + Vector3.up * h * (0.6f + (float)rng.NextDouble() * 0.4f);
                    mb.Tri(root - side, root + side, tip, c, c, c, Vector3.Cross(side, tip - root));
                    mb.Tri(root + side, root - side, tip, c, c, c, -Vector3.Cross(side, tip - root));
                }
            }
            mb.M = Matrix4x4.identity;
        }

        /// <summary>One piece of litter lying on the ground at p (ground normal n).</summary>
        static void Litter(MeshBuilder mb, Vector3 p, Vector3 n, System.Random rng)
        {
            float yaw = (float)rng.NextDouble() * 360f;
            var rot = Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0f, yaw, 0f);
            mb.M = Matrix4x4.TRS(p, rot, Vector3.one);
            Vector2 Ex(int i) => Atlas.ExtraUV(i);
            Vector2 So(int i) => Atlas.SolidUV(i);
            double r = rng.NextDouble();
            if (r < 0.26)        // a plastic bag, crumpled: white, black, blue or pink
            {
                var c = new[] { Ex(Px.FlagWhite), So(Pal.JacketBlack), Ex(Px.FlagBlue), So(Pal.SareePink), Ex(Px.FlagWhite) }[rng.Next(5)];
                float s = 0.14f + (float)rng.NextDouble() * 0.12f;
                mb.Sphere(new Vector3(0f, s * 0.3f, 0f), new Vector3(s * 1.3f, s * 0.6f, s), 6, 3, c);
                mb.Sphere(new Vector3(s * 0.7f, s * 0.2f, s * 0.3f), new Vector3(s * 0.6f, s * 0.35f, s * 0.5f), 5, 3, c);
            }
            else if (r < 0.48)   // a chips / biscuit packet: a flat pillow, bright
            {
                var c = new[] { Ex(Px.FlagYellow), Ex(Px.FlagRed), Ex(Px.CarSilver), Ex(Px.FlagGreen), Ex(Px.FlagBlue) }[rng.Next(5)];
                mb.Box(new Vector3(0f, 0.015f, 0f), new Vector3(0.2f, 0.025f, 0.28f), Quaternion.Euler(0f, 0f, (float)rng.NextDouble() * 8f), c);
            }
            else if (r < 0.64)   // a bottle on its side: clear-ish or green
            {
                var c = rng.NextDouble() < 0.6 ? Ex(Px.CarSilver) : Ex(Px.CarGreen);
                mb.Limb(new Vector3(-0.12f, 0.04f, 0f), new Vector3(0.1f, 0.04f, 0f), 0.04f, 0.04f, 6, c);
                mb.Limb(new Vector3(0.1f, 0.04f, 0f), new Vector3(0.17f, 0.035f, 0f), 0.04f, 0.014f, 6, c);
                mb.Limb(new Vector3(0.17f, 0.035f, 0f), new Vector3(0.2f, 0.035f, 0f), 0.015f, 0.015f, 5, Ex(rng.NextDouble() < 0.5 ? Px.FlagBlue : Px.FlagRed));
            }
            else if (r < 0.74)   // a paper tea cup, squashed
            {
                mb.Cylinder(new Vector3(0f, 0f, 0f), 0.035f, 0.045f, 0.06f, 6, Ex(Px.FlagWhite), true);
            }
            else if (r < 0.86)   // a piece of cardboard / newspaper
            {
                var c = rng.NextDouble() < 0.6 ? So(Pal.PantsKhaki) : Ex(Px.BusWhite);
                mb.Box(new Vector3(0f, 0.008f, 0f), new Vector3(0.25f + (float)rng.NextDouble() * 0.25f, 0.012f, 0.2f + (float)rng.NextDouble() * 0.2f), c);
            }
            else                 // a heap of dry leaves and twigs
            {
                for (int k = 0; k < 6; k++)
                {
                    var o = new Vector3((float)(rng.NextDouble() - 0.5) * 0.5f, 0.01f, (float)(rng.NextDouble() - 0.5) * 0.5f);
                    mb.Box(o, new Vector3(0.09f, 0.01f, 0.05f), Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f), Ex(Px.GrassDry));
                }
                mb.Sphere(new Vector3(0f, 0.02f, 0f), new Vector3(0.28f, 0.06f, 0.24f), 6, 3, So(Pal.Trunk));
            }
            mb.M = Matrix4x4.identity;
        }
    }
}
