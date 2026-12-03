using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Baked bounce light with Adaptive Probe Volumes (owner, 3 Dec 2026: "kya poori lights bake nhi hoskti? for best
    /// graphics ... phone pe lag na ho"). Lightmaps are out: a day-night cycle (baked light is one hour's), a 6 km map
    /// (gigabytes of lightmaps; the iPhone app sits near its 3 GB), a rebake on every Build World, and trees, people and
    /// cars cannot take a lightmap. Probes instead: no lightmap UVs, moving things read them too, and two scenarios blend
    /// at runtime (Runtime/World/ProbeLighting.cs):
    ///   Day   - the late-morning sun's light bounced off the ground and walls (only the bounce: the sun's direct light
    ///           stays real-time; baked as a Mixed light, indirect only)
    ///   Night - every street lamp's, shop front's and accent light's bounce, and the moon's
    /// The sky is not in either: sky occlusion bakes how much sky each probe sees, and the live ambient (DayNightCycle,
    /// weather) is put through it at runtime, so lanes between tall houses get less sky than an open ghat.
    /// Probe spacing: 3 m along Mall Road and the Flats only (a whole-map bake ran the 16 GB PC out of memory, 3 Dec);
    /// elsewhere the live ambient as before.
    /// PC pipeline asset only (Assets/Settings/PC_RPAsset): the phone keeps the old ambient (memory, frame time).
    /// Run after Build World: bridge / batch "call ProbeGI.Bake" (both scenarios, ~tens of minutes on the GTX 1060).
    /// </summary>
    public static class ProbeGI
    {
        const string Gen = "Assets/Nainital/Generated";
        const string SetPath = Gen + "/ProbeGI_Set.asset", LightingPath = Gen + "/ProbeGI.lighting";
        public const string Day = "Day", Night = "Night";

        // Mall Road (Upper Mall Road from world.json in ~135 m pieces): centre x, z and the heading (deg)
        static readonly Vector3[] MallSegments =
        {
            new Vector3(147f, 83f, 118f), new Vector3(259f, 9f, 129f), new Vector3(367f, -67f, 121f), new Vector3(469f, -150f, 136f),
            new Vector3(556f, -252f, 143f), new Vector3(639f, -357f, 141f), new Vector3(709f, -470f, 155f), new Vector3(763f, -594f, 157f),
            new Vector3(806f, -722f, 166f), new Vector3(836f, -854f, 168f), new Vector3(858f, -983f, 173f),
        };

        // Only where the player is close to the walls (3 Dec 2026): the first bake took the whole map - some 3.5M probes,
        // the 6 km terrain and every house - ran Unity up to 36 GB on the 16 GB PC, crashed it and took the PC's Wi-Fi
        // and editor down with it. Now Mall Road and the Flats only (owner: "choti bake krdo"), and `test` bakes one
        // Mall Road piece to measure first. Outside the boxes the shaders fall back to the live ambient, as before.
        [MenuItem("Nainital/GI: bake probe lighting (Mall Road + Flats)")]
        public static void Bake() => BakeArea(false);

        [MenuItem("Nainital/GI: bake probe lighting (test: one Mall Road piece)")]
        public static void BakeTest() => BakeArea(true);

        /// <summary>Takes the probe bake out of the scene again (3 Dec 2026, the test piece: with APV on, everything outside
        /// the baked boxes lost the sky's light - the terrain at night went black, Tallital's road and the Capitol turned
        /// brown by day - because those renderers get no ambient probe under APV; covering the whole map is the bake that
        /// ran the PC out of memory. So APV stays off): the volumes, the per-scene data, ProbeLighting, the GI flags the
        /// bake set, its lighting settings and data. Run with the PC pipeline asset back on the legacy light probes
        /// (Assets/Settings/PC_RPAsset.asset, m_LightProbeSystem 0).</summary>
        [MenuItem("Nainital/GI: remove the probe bake from the scene")]
        public static void Remove()
        {
            var scene = EditorSceneManager.OpenScene(WorldBuilder.ScenePath);
            int objs = 0, flags = 0, recv = 0;
            var root = GameObject.Find("Probe GI");
            if (root) { UnityEngine.Object.DestroyImmediate(root); objs++; }
            foreach (var d in UnityEngine.Object.FindObjectsByType<ProbeVolumePerSceneData>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var go = d.gameObject;
                if (go.GetComponents<Component>().Length <= 2) UnityEngine.Object.DestroyImmediate(go); else UnityEngine.Object.DestroyImmediate(d);
                objs++;
            }
            foreach (var pl in UnityEngine.Object.FindObjectsByType<ProbeLighting>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { UnityEngine.Object.DestroyImmediate(pl); objs++; }
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var f = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
                if ((f & StaticEditorFlags.ContributeGI) != 0) { GameObjectUtility.SetStaticEditorFlags(r.gameObject, f & ~StaticEditorFlags.ContributeGI); flags++; }
                if (r.receiveGI == ReceiveGI.LightProbes) { r.receiveGI = ReceiveGI.Lightmaps; recv++; }   // the builders never set it: the default
            }
            foreach (var t in UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var f = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                if ((f & StaticEditorFlags.ContributeGI) != 0) { GameObjectUtility.SetStaticEditorFlags(t.gameObject, f & ~StaticEditorFlags.ContributeGI); flags++; }
            }
            Lightmapping.Clear();
            RestoreBuiltinLightingData();   // not ClearLightingDataAsset: with none at all the ambient was black too (3 Dec)
            // the scene's own lighting settings before the bake (guid from git HEAD)
            var was = AssetDatabase.LoadAssetAtPath<LightingSettings>(AssetDatabase.GUIDToAssetPath("ca2935b38deaac64aab1a4bfaebb8c1b"));
            if (was) Lightmapping.lightingSettings = was;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            foreach (var p in new[] { "Assets/Nainital/Scenes/Nainital", SetPath, LightingPath })
                if (AssetDatabase.IsValidFolder(p) || AssetDatabase.LoadMainAssetAtPath(p)) AssetDatabase.DeleteAsset(p);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Nainital] GI removed: {objs} objects / components, {flags} GI flags, {recv} renderers back to the default; lighting settings {(was ? was.name : "(none found)")}; pipeline {GraphicsSettings.currentRenderPipeline?.name}");
        }

        static void BakeArea(bool test)
        {
            var t0 = DateTime.Now;
            // bake under the PC quality level (its pipeline asset has APV); batch mode may be on the phone's
            int pcQ = Array.IndexOf(QualitySettings.names, "PC");
            if (pcQ >= 0) QualitySettings.SetQualityLevel(pcQ, true);
            EnableInPipeline();
            var scene = EditorSceneManager.OpenScene(WorldBuilder.ScenePath);
            var area = Setup(scene, test, out int contributors);
            var set = BakingSet(scene);
            var dn = UnityEngine.Object.FindAnyObjectByType<DayNightCycle>();
            var lm = UnityEngine.Object.FindAnyObjectByType<LampManager>();
            var sun = dn ? dn.sun : null;
            if (!sun) { Debug.LogError("[Nainital] GI: no sun in the scene"); return; }

            // the sky out of the scenarios (sky occlusion handles it at runtime): black ambient while baking
            var amb = (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.ambientIntensity);
            var sunWas = (sun.transform.rotation, sun.intensity, sun.color, sun.lightmapBakeType, sun.shadows, sun.enabled);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientSkyColor = Color.black;

            var standIns = TerrainStandIns(area);
            try
            {
            foreach (var sc in new[] { Day, Night })
            {
                var temp = new List<GameObject>();
                try
                {
                    sun.enabled = true;
                    sun.lightmapBakeType = LightmapBakeType.Mixed;   // indirect only (LightingSettings.mixedBakeMode)
                    sun.shadows = LightShadows.Soft;
                    if (sc == Day)
                    {
                        sun.transform.rotation = Quaternion.Euler(50f, -15f, 0f);   // late morning, from the south-south-east
                        sun.intensity = 1.8f;
                        sun.color = new Color(1f, 0.96f, 0.88f);
                    }
                    else
                    {
                        sun.transform.rotation = Quaternion.Euler(58f, 120f, 0f);   // the moon
                        sun.intensity = 0.27f;
                        sun.color = new Color(0.5f, 0.58f, 0.85f);
                        if (lm) temp = NightLights(lm, area);
                    }
                    SetScenario(set, sc);
                    var tb = DateTime.Now;
                    bool ok = Lightmapping.Bake();
                    Debug.Log($"[Nainital] GI: scenario {sc} baked={ok} in {(DateTime.Now - tb).TotalMinutes:F1} min ({temp.Count} night lights)");
                }
                finally
                {
                    foreach (var g in temp) if (g) UnityEngine.Object.DestroyImmediate(g);
                    sun.transform.rotation = sunWas.rotation;
                    sun.intensity = sunWas.intensity;
                    sun.color = sunWas.color;
                    sun.lightmapBakeType = sunWas.lightmapBakeType;
                    sun.shadows = sunWas.shadows;
                    sun.enabled = sunWas.enabled;
                }
            }
            }
            finally
            {
                foreach (var o in standIns) if (o) UnityEngine.Object.DestroyImmediate(o);
            }
            RenderSettings.ambientMode = amb.ambientMode;
            RenderSettings.ambientSkyColor = amb.ambientSkyColor;
            RenderSettings.ambientEquatorColor = amb.ambientEquatorColor;
            RenderSettings.ambientGroundColor = amb.ambientGroundColor;
            RenderSettings.ambientIntensity = amb.ambientIntensity;
            SetScenario(set, Day);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            RestoreBuiltinLightingData();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Nainital] GI: probes {ProbeCount()}, pipeline {GraphicsSettings.currentRenderPipeline?.name}");
            Debug.Log($"[Nainital] GI: done{(test ? " (test piece)" : "")} in {(DateTime.Now - t0).TotalMinutes:F1} min, {contributors} renderers contribute; set {SetPath}");
        }

        /// <summary>The bake writes a LightingData asset for the scene whose environment (the ambient probe) is baked from the
        /// black ambient of the bake (the sky is kept out of the scenarios). With it the day-night cycle's live ambient
        /// reached nothing any more - Tallital's road went black at night, the Capitol brown by day (3 Dec 2026 test). APV
        /// keeps its own data (the baking set, ProbeVolumePerSceneData), so the scene goes back to the built-in empty
        /// lighting data it had before (unity_builtin_extra 20201).</summary>
        static void RestoreBuiltinLightingData()
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Resources/unity_builtin_extra"))
                if (o is LightingDataAsset lda && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(lda, out string _, out long id) && id == 20201)
                {
                    Lightmapping.lightingDataAsset = lda;
                    Debug.Log("[Nainital] GI: the scene's lighting data is the built-in one again");
                    return;
                }
            Debug.LogWarning("[Nainital] GI: built-in lighting data not found - set m_LightingDataAsset back to {fileID: 20201, guid: 0000000000000000f000000000000000, type: 0} by hand");
        }

        /// <summary>The PC pipeline asset: APV on, L1, day/night scenarios blended, the medium memory budget (High kept a
        /// 534 MB pool for one Mall Road piece). The phone's asset is left on the old light probes.</summary>
        public static void EnableInPipeline()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.StartsWith("Assets/")) continue;
                bool pc = path.ToLowerInvariant().Contains("pc_");
                var so = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(path));
                so.FindProperty("m_LightProbeSystem").intValue = pc ? 1 : 0;   // 1 = Adaptive Probe Volumes
                if (pc)
                {
                    so.FindProperty("m_ProbeVolumeSHBands").intValue = 1;                    // L1
                    so.FindProperty("m_SupportProbeVolumeScenarios").boolValue = true;
                    so.FindProperty("m_SupportProbeVolumeScenarioBlending").boolValue = true;
                    so.FindProperty("m_ProbeVolumeMemoryBudget").intValue = 1024;            // Medium
                    so.FindProperty("m_ProbeVolumeBlendingMemoryBudget").intValue = 256;     // Medium
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log($"[Nainital] GI: {path} light probe system = {(pc ? "APV" : "legacy")}");
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Volumes, which renderers take part, the runtime blender. Returns the world box the volumes fill (all of
        /// Mall Road and the Flats, or the test piece).</summary>
        public static Bounds Setup(UnityEngine.SceneManagement.Scene scene, bool test, out int n)
        {
            var oldRoot = GameObject.Find("Probe GI");
            if (oldRoot) UnityEngine.Object.DestroyImmediate(oldRoot);
            var root = new GameObject("Probe GI").transform;
            float lakeY = 746.4f;
            var dn = UnityEngine.Object.FindAnyObjectByType<DayNightCycle>();
            if (dn) lakeY = dn.valleyHeight;

            ProbeVolume Vol(string name, Vector3 c, Vector3 size, float yaw, int finest, ProbeVolume.Mode mode)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.transform.SetPositionAndRotation(c, Quaternion.Euler(0f, yaw, 0f));
                var pv = go.AddComponent<ProbeVolume>();
                pv.mode = mode;
                pv.size = size;
                pv.overridesSubdivLevels = true;
                pv.lowestSubdivLevelOverride = finest;   // 0 = 3 m between probes, 1 = 9 m, 2 = 27 m
                pv.highestSubdivLevelOverride = 6;
                pv.overrideRendererFilters = true;
                pv.minRendererVolumeSize = 1f;          // small props do not pull the probes in
                return pv;
            }
            // Mall Road in ~135 m pieces and the Flats with the bazaar edge, 3 m between probes by the walls (no whole-map or
            // town-bowl volume any more: see BakeArea)
            var area = new Bounds();
            bool any = false;
            void Box(string name, Vector3 c, Vector3 size, float yaw)
            {
                Vol(name, c, size, yaw, 0, ProbeVolume.Mode.Local);
                float cs = Mathf.Abs(Mathf.Cos(yaw * Mathf.Deg2Rad)), sn = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad));
                var b = new Bounds(c, new Vector3(cs * size.x + sn * size.z, size.y, sn * size.x + cs * size.z));
                if (any) area.Encapsulate(b); else { area = b; any = true; }
            }
            int k = 0;
            foreach (var s in MallSegments)
            {
                k++;
                if (test && k != 2) continue;   // the test: the piece by Machaan and New Nanak (the before / after shots stand there)
                Box("Mall Road " + k + " (3 m)", new Vector3(s.x, lakeY + 18f, s.y), new Vector3(70f, 50f, 150f), s.z);
            }
            if (!test) Box("Mallital Flats + bazaar (3 m)", new Vector3(40f, lakeY + 25f, 170f), new Vector3(170f, 60f, 140f), 0f);

            if (dn && !dn.GetComponent<ProbeLighting>()) dn.gameObject.AddComponent<ProbeLighting>();

            // who takes part: the built world's solid surfaces (houses, walls, ground meshes, landmarks) within 40 m of the
            // boxes; not people, vehicles, water, glass, glow cards, text or the foliage (440k trees: they would make the
            // bake crawl). The terrain is a stand-in (TerrainStandIns).
            var near = area;
            near.Expand(new Vector3(80f, 400f, 80f));
            n = 0;
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var go = r.gameObject;
                var flags = GameObjectUtility.GetStaticEditorFlags(go);
                bool take = Takes(r) && near.Intersects(r.bounds);
                var want = take ? flags | StaticEditorFlags.ContributeGI : flags & ~StaticEditorFlags.ContributeGI;
                if (want != flags) GameObjectUtility.SetStaticEditorFlags(go, want);
                if (take) { r.receiveGI = ReceiveGI.LightProbes; n++; }
            }
            // the terrain itself stays out: a mesh stand-in takes its place while baking (TerrainStandIns)
            foreach (var t in UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None))
            {
                var flags = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                if ((flags & StaticEditorFlags.ContributeGI) != 0)
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags & ~StaticEditorFlags.ContributeGI);
            }
            Debug.Log($"[Nainital] GI: volumes set{(test ? " (test piece)" : "")}, area {area.size.x:F0} x {area.size.z:F0} m, {n} renderers contribute");
            return area;
        }

        static bool Takes(MeshRenderer r)
        {
            int layer = r.gameObject.layer;
            if (layer == ProjectSetup.PlayerLayer || layer == ProjectSetup.CharacterLayer || layer == VehicleFactory.VehicleLayer || layer == 4) return false;
            if (r.bounds.size.magnitude < 1.5f) return false;
            var m = r.sharedMaterial;
            if (!m || !m.shader) return false;
            string s = m.shader.name;
            if (s.Contains("Foliage") || s.Contains("LampGlow") || s.Contains("Water") || s.Contains("Glass") || s.Contains("Text3D")
                || s.Contains("Particle") || s.Contains("Sky") || s.Contains("FarRidges") || s.Contains("Unlit")) return false;
            if (m.renderQueue >= 2450) return false;   // cut-out and transparent things
            return true;
        }

        static List<GameObject> NightLights(LampManager lm, Bounds area)
        {
            var made = new List<GameObject>();
            var reach = area;
            reach.Expand(new Vector3(60f, 200f, 60f));   // a lamp just outside still lights the edge of the box
            Light Make(Vector3 at, Color c, float range, float intensity, bool spot)
            {
                if (!reach.Contains(at)) return null;
                var go = new GameObject("GI bake light");   // no DontSave: the bake may skip hidden objects; removed after
                var l = go.AddComponent<Light>();
                l.type = spot ? LightType.Spot : LightType.Point;
                l.lightmapBakeType = LightmapBakeType.Mixed;
                l.color = c;
                l.range = range;
                l.intensity = intensity;
                l.shadows = LightShadows.Soft;
                if (spot)
                {
                    l.spotAngle = lm.lampCone;
                    l.innerSpotAngle = lm.lampInnerCone;
                    go.transform.SetPositionAndRotation(at + Vector3.down * 0.18f, Quaternion.LookRotation(Vector3.down, Vector3.forward));
                }
                else go.transform.position = at;
                made.Add(go);
                return l;
            }
            if (lm.lampHeads != null)
                for (int i = 0; i < lm.lampHeads.Length; i++)
                    Make(lm.lampHeads[i], lm.lampColors != null && i < lm.lampColors.Length ? lm.lampColors[i] : lm.color, lm.lampRange, lm.lampIntensity, true);
            if (lm.shopLights != null)
                for (int i = 0; i < lm.shopLights.Length; i++)
                    Make(lm.shopLights[i], lm.shopColors != null && i < lm.shopColors.Length ? lm.shopColors[i] : new Color(1f, 0.88f, 0.7f), lm.shopRange, lm.shopIntensity, false);
            if (lm.accentLights != null)
                for (int i = 0; i < lm.accentLights.Length; i++)
                {
                    var rg = lm.accentRanges != null && i < lm.accentRanges.Length ? lm.accentRanges[i] : new Vector2(6f, 8f);
                    Make(lm.accentLights[i], lm.accentColors != null && i < lm.accentColors.Length ? lm.accentColors[i] : lm.color, rg.x, rg.y, false);
                }
            return made;
        }

        // ------------------------------------------------------------------ the terrain's stand-in
        // APV traces its own rays (virtual offset, sky occlusion) through a BVH it builds on the GPU, and it turns a terrain
        // into a mesh of every height sample: 4097 x 4097 = 33M triangles, "Can't allocate a GraphicsBuffer bigger than
        // 2.0GB", and the whole bake stopped (3 Dec 2026). So the terrain takes no part in the bake; a mesh copy of it does:
        // every 2nd height sample (2.9 m) over the town's bowl, every 8th (11.7 m) beyond, cut in 187 m tiles, each tile
        // with a 12 m skirt round its edge so the seams between fine and coarse tiles do not let the sky through. It is
        // coloured from the terrain's layer weights and the painted roads (the bounce takes the ground's colour), made
        // just before the bake and deleted after; nothing of it is saved. Since the small bake (3 Dec): fine only within
        // 150 m of the baked boxes, every 16th sample (23 m) beyond - only the far hills' outline against the sky.
        static List<GameObject> TerrainStandIns(Bounds area)
        {
            var FineArea = new Rect(area.min.x - 150f, area.min.z - 150f, area.size.x + 300f, area.size.z + 300f);
            var made = new List<GameObject>();
            foreach (var t in UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None))
            {
                var td = t.terrainData;
                if (!td) continue;
                int res = td.heightmapResolution;
                var hs = td.GetHeights(0, 0, res, res);
                Vector3 size = td.size, org = t.transform.position;
                float cellX = size.x / (res - 1), cellZ = size.z / (res - 1);
                var mat = StandInMaterial(t, org, size);
                const int Tile = 128;
                const float Skirt = 12f;
                int tiles = (res - 1) / Tile;
                long tris = 0;
                for (int tz = 0; tz < tiles; tz++)
                {
                    var v = new List<Vector3>();
                    var uv = new List<Vector2>();
                    var idx = new List<int>();
                    Vector3 P(int hx, int hz) => new Vector3(org.x + hx * cellX, org.y + hs[hz, hx] * size.y, org.z + hz * cellZ);
                    void Add(Vector3 p)
                    {
                        v.Add(p);
                        uv.Add(new Vector2((p.x - org.x) / size.x, (p.z - org.z) / size.z));
                    }
                    for (int tx = 0; tx < tiles; tx++)
                    {
                        int x0 = tx * Tile, z0 = tz * Tile;
                        var r = new Rect(org.x + x0 * cellX, org.z + z0 * cellZ, Tile * cellX, Tile * cellZ);
                        int step = r.Overlaps(FineArea) ? 2 : 16;
                        int n = Tile / step + 1, b = v.Count;
                        for (int j = 0; j < n; j++)
                            for (int i = 0; i < n; i++)
                                Add(P(x0 + i * step, z0 + j * step));
                        for (int j = 0; j < n - 1; j++)
                            for (int i = 0; i < n - 1; i++)
                            {
                                int a = b + j * n + i, a1 = a + 1, c = a + n, c1 = c + 1;
                                idx.Add(a); idx.Add(c); idx.Add(a1);      // clockwise seen from above
                                idx.Add(a1); idx.Add(c); idx.Add(c1);
                            }
                        // the skirt: down from each edge, both faces (a ray may come at it from either side)
                        void Edge(Func<int, int> at)
                        {
                            for (int i = 0; i < n - 1; i++)
                            {
                                int p0 = at(i), p1 = at(i + 1), s = v.Count;
                                Add(v[p0] + Vector3.down * Skirt);
                                Add(v[p1] + Vector3.down * Skirt);
                                idx.Add(p0); idx.Add(p1); idx.Add(s);
                                idx.Add(p1); idx.Add(s + 1); idx.Add(s);
                                idx.Add(p0); idx.Add(s); idx.Add(p1);
                                idx.Add(p1); idx.Add(s); idx.Add(s + 1);
                            }
                        }
                        Edge(i => b + i);                       // south
                        Edge(i => b + (n - 1) * n + i);         // north
                        Edge(i => b + i * n);                   // west
                        Edge(i => b + i * n + n - 1);           // east
                    }
                    var mesh = new Mesh { name = "GI terrain stand-in " + tz, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    mesh.SetVertices(v);
                    mesh.SetUVs(0, uv);
                    mesh.SetTriangles(idx, 0);
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    tris += idx.Count / 3;
                    var go = new GameObject("GI terrain stand-in " + tz);
                    go.layer = t.gameObject.layer;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = ShadowCastingMode.TwoSided;
                    mr.receiveGI = ReceiveGI.LightProbes;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI);
                    made.Add(go);
                }
                Debug.Log($"[Nainital] GI: terrain stand-in {made.Count} meshes, {tris / 1e6:F2}M triangles (terrain {res}x{res})");
            }
            return made;
        }

        /// <summary>A plain lit material whose colour map is the terrain's look from far off: the layers by their weights,
        /// then the painted roads over them (1024 x 1024 over the whole terrain).</summary>
        static Material StandInMaterial(Terrain t, Vector3 org, Vector3 size)
        {
            const int N = 1024;
            var td = t.terrainData;
            var layers = td.terrainLayers;
            var layerCol = new Color[layers.Length];
            for (int k = 0; k < layers.Length; k++)
            {
                var L = layers[k];
                var c = L ? MeanColour(L.diffuseTexture) : new Color(0.35f, 0.35f, 0.3f);
                if (L) c *= (Color)L.diffuseRemapMax;
                layerCol[k] = c;
            }
            var weights = new Color[td.alphamapTextureCount][];
            for (int a = 0; a < weights.Length; a++) weights[a] = ReadBlit(td.GetAlphamapTexture(a), N, N, false);

            var roads = UnityEngine.Object.FindAnyObjectByType<TerrainRoads>();
            Color[] mask = null;
            Color[] roadCol = null;
            int mN = 2048;
            if (roads && roads.mask)
            {
                mask = ReadBlit(roads.mask, mN, mN, false);
                var paver = MeanColour(roads.paver);
                roadCol = new[] { MeanColour(roads.asphalt), MeanColour(roads.concrete), paver * roads.greyTint, paver * roads.redTint };
            }
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int i = y * N + x;
                    Color c = Color.black;
                    float wsum = 0f;
                    for (int k = 0; k < layers.Length; k++)
                    {
                        float w = weights[k / 4][i][k % 4];
                        c += layerCol[k] * w;
                        wsum += w;
                    }
                    c = wsum > 0.01f ? c / wsum : layerCol.Length > 0 ? layerCol[0] : Color.grey;
                    if (mask != null)
                    {
                        float wx = org.x + (x + 0.5f) / N * size.x, wz = org.z + (y + 0.5f) / N * size.z;
                        float mu = (wx - roads.rect.x) / Mathf.Max(1f, roads.rect.z), mv = (wz - roads.rect.y) / Mathf.Max(1f, roads.rect.w);
                        if (mu >= 0f && mu < 1f && mv >= 0f && mv < 1f)
                        {
                            var m = mask[(int)(mv * mN) * mN + (int)(mu * mN)];
                            Color rc = Color.black;
                            float cov = 0f;
                            for (int k = 0; k < 4; k++)
                            {
                                float w = roads.sdfRange > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.55f, m[k])) : m[k];
                                rc += roadCol[k] * w;
                                cov += w;
                            }
                            if (cov > 0.001f) c = Color.Lerp(c, rc / cov, Mathf.Clamp01(cov));
                        }
                    }
                    c.a = 1f;
                    px[i] = c;
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true, false) { name = "GI terrain stand-in colour", wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(px);
            tex.Apply(true);
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(sh) { name = "GI terrain stand-in" };
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0f);
            mat.SetFloat("_Metallic", 0f);
            var avg = Color.black;
            for (int i = 0; i < px.Length; i += 97) avg += px[i];
            Debug.Log($"[Nainital] GI: stand-in colour, mean {avg / Mathf.Ceil(px.Length / 97f)}, layers {string.Join(" ", Array.ConvertAll(layerCol, c => ColorUtility.ToHtmlStringRGB(c)))}{(mask != null ? ", roads on" : ", no road mask")}");
            return mat;
        }

        /// <summary>A texture's average colour as it reads on screen (sRGB), from a small GPU copy (most textures here are
        /// compressed and not readable on the CPU).</summary>
        static Color MeanColour(Texture tex)
        {
            if (!tex) return new Color(0.35f, 0.35f, 0.3f);
            var px = ReadBlit(tex, 64, 64, true);
            var s = Color.black;
            foreach (var c in px) s += c;
            s /= px.Length;
            s.a = 1f;
            return s;
        }

        static Color[] ReadBlit(Texture tex, int w, int h, bool srgb)
        {
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false, !srgb);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply(false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels();
            UnityEngine.Object.DestroyImmediate(t);
            return px;
        }

        static ProbeVolumeBakingSet BakingSet(UnityEngine.SceneManagement.Scene scene)
        {
            var set = AssetDatabase.LoadAssetAtPath<ProbeVolumeBakingSet>(SetPath);
            if (!set)
            {
                set = ScriptableObject.CreateInstance<ProbeVolumeBakingSet>();
                set.name = "ProbeGI_Set";
                typeof(ProbeVolumeBakingSet).GetMethod("SetDefaults", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(set, null);
                AssetDatabase.CreateAsset(set, SetPath);
            }
            set.minDistanceBetweenProbes = 3f;
            set.simplificationLevels = 2;          // bricks of 3, 9, 27 m spacing; 81 m cells (729 m cells lit the Capitol, 235 m off the box: 3 Dec)
            set.minRendererVolumeSize = 1f;
            set.skyOcclusion = true;
            set.skyOcclusionShadingDirection = true;
            set.skyOcclusionBakingSamples = 512;
            set.TryAddScene(AssetDatabase.AssetPathToGUID(scene.path));
            var sc = set.lightingScenarios;
            if (!Contains(sc, Day)) { if (Contains(sc, "Default")) set.RenameScenario("Default", Day); else set.TryAddScenario(Day); }
            if (!Contains(set.lightingScenarios, Night)) set.TryAddScenario(Night);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();

            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingPath);
            if (!ls) { ls = new LightingSettings { name = "ProbeGI" }; AssetDatabase.CreateAsset(ls, LightingPath); }
            ls.bakedGI = true;
            ls.realtimeGI = false;
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
            ls.directionalityMode = LightmapsMode.NonDirectional;
            ls.autoGenerate = false;
            EditorUtility.SetDirty(ls);
            Lightmapping.lightingSettings = ls;
            return set;
        }

        static string ProbeCount()
        {
            try
            {
                var prv = ProbeReferenceVolume.instance;
                var m = typeof(ProbeReferenceVolume).GetMethod("GetVideoMemoryCost", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return m != null ? "video memory " + m.Invoke(prv, null) : "(no cost API)";
            }
            catch (Exception e) { return e.Message; }
        }

        static bool Contains(IReadOnlyList<string> l, string s) { foreach (var x in l) if (x == s) return true; return false; }

        static void SetScenario(ProbeVolumeBakingSet set, string sc)
        {
            var prv = ProbeReferenceVolume.instance;
            if (prv.currentBakingSet == set) prv.lightingScenario = sc;
            var f = typeof(ProbeVolumeBakingSet).GetField("lightingScenario", BindingFlags.Instance | BindingFlags.NonPublic);
            f?.SetValue(set, sc);
            EditorUtility.SetDirty(set);
        }
    }
}
