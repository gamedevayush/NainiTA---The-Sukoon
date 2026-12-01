using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Objects made by hand in the Nainital scene that Build World does not make (the timelines: the Teaser, the cinematic
    /// teaser's CinematicAnimation and MorningShot) survive a rebuild (2 Dec 2026: Build World starts from an empty scene
    /// and would drop them). Before the new scene WorldBuilder.Build calls Save(): each kept root is saved as a prefab in
    /// Assets/Nainital/Cinematics/Kept/ with its directors' bindings noted by path (inside the object, or a scene object by
    /// name, e.g. Main Camera); after the build Restore() puts them back, active or not as they were, and binds again.
    /// Bridge: call KeepOnRebuild.Report (what would be kept and where each binding points).
    /// </summary>
    public static class KeepOnRebuild
    {
        public static readonly string[] Roots = { "Teaser", "CinematicAnimation", "MorningShot" };
        const string Dir = "Assets/Nainital/Cinematics/Kept";
        static string ListPath => Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/kept_on_rebuild.json"));

        [System.Serializable] class Bind { public string root, track, target, type; }
        [System.Serializable] class Kept { public List<string> roots = new List<string>(); public List<bool> active = new List<bool>(); public List<Bind> binds = new List<Bind>(); }

        static string PathOf(Transform t, Transform root)
        {
            var parts = new List<string>();
            while (t && t != root) { parts.Insert(0, t.name); t = t.parent; }
            return string.Join("/", parts);
        }

        static IEnumerable<GameObject> Found()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid()) yield break;
            foreach (var g in scene.GetRootGameObjects()) if (Roots.Contains(g.name)) yield return g;
        }

        public static void Report()
        {
            foreach (var g in Found())
            {
                Debug.Log($"[Nainital] keep: {g.name} active={g.activeSelf}");
                foreach (var d in g.GetComponentsInChildren<PlayableDirector>(true))
                    if (d.playableAsset is TimelineAsset tl)
                        foreach (var tr in tl.GetOutputTracks())
                        {
                            var o = d.GetGenericBinding(tr);
                            if (!o) continue;
                            var go = o is Component c ? c.gameObject : o as GameObject;
                            bool inside = go && go.transform.IsChildOf(g.transform);
                            Debug.Log($"[Nainital] keep:   {d.name} / {tr.name} -> {(go ? go.name : o.name)} ({o.GetType().Name}) {(inside ? "inside" : "SCENE")}");
                        }
            }
        }

        /// <summary>Before Build World: the kept roots as prefabs, their bindings by path.</summary>
        public static void Save()
        {
            var kept = new Kept();
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Nainital/Cinematics", "Kept");
            foreach (var g in Found())
            {
                foreach (var d in g.GetComponentsInChildren<PlayableDirector>(true))
                    if (d.playableAsset is TimelineAsset tl)
                        foreach (var tr in tl.GetOutputTracks())
                        {
                            var o = d.GetGenericBinding(tr);
                            if (!o) continue;
                            var go = o is Component c ? c.gameObject : o as GameObject;
                            if (!go) continue;
                            bool inside = go.transform.IsChildOf(g.transform);
                            kept.binds.Add(new Bind
                            {
                                root = g.name + "|" + PathOf(d.transform, g.transform),
                                track = tr.name + "#" + tl.GetOutputTracks().ToList().IndexOf(tr),
                                target = inside ? "in:" + PathOf(go.transform, g.transform) : "scene:" + go.name,
                                type = o is Component ? o.GetType().AssemblyQualifiedName : "",
                            });
                        }
                bool was = g.activeSelf;
                PrefabUtility.SaveAsPrefabAsset(g, $"{Dir}/{g.name}.prefab");
                kept.roots.Add(g.name);
                kept.active.Add(was);
            }
            File.WriteAllText(ListPath, JsonUtility.ToJson(kept, true));
            Debug.Log($"[Nainital] keep: saved {kept.roots.Count} ({string.Join(", ", kept.roots)}), {kept.binds.Count} bindings");
        }

        /// <summary>After Build World: the kept roots back in the new scene, bound again.</summary>
        public static void Restore()
        {
            if (!File.Exists(ListPath)) return;
            var kept = JsonUtility.FromJson<Kept>(File.ReadAllText(ListPath));
            var made = new Dictionary<string, GameObject>();
            for (int i = 0; i < kept.roots.Count; i++)
            {
                string name = kept.roots[i];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/{name}.prefab");
                if (!prefab) { Debug.LogWarning("[Nainital] keep: no prefab for " + name); continue; }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                inst.name = name;
                inst.SetActive(kept.active[i]);
                made[name] = inst;
            }
            int ok = 0, miss = 0;
            foreach (var b in kept.binds)
            {
                var rp = b.root.Split('|');
                if (!made.TryGetValue(rp[0], out var root)) { miss++; continue; }
                var dt = string.IsNullOrEmpty(rp[1]) ? root.transform : root.transform.Find(rp[1]);
                var d = dt ? dt.GetComponent<PlayableDirector>() : null;
                if (!d || !(d.playableAsset is TimelineAsset tl)) { miss++; continue; }
                int idx = int.Parse(b.track.Substring(b.track.LastIndexOf('#') + 1));
                var track = tl.GetOutputTracks().ElementAtOrDefault(idx);
                GameObject tgo = null;
                if (b.target.StartsWith("in:")) { string p = b.target.Substring(3); tgo = string.IsNullOrEmpty(p) ? root : root.transform.Find(p)?.gameObject; }
                else
                {
                    string n = b.target.Substring(6);
                    tgo = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(t => t.gameObject)
                        .FirstOrDefault(x => x.name == n && x.scene == root.scene && !made.Values.Any(m => x.transform.IsChildOf(m.transform)));
                }
                if (!track || !tgo) { miss++; Debug.LogWarning($"[Nainital] keep: binding {b.track} -> {b.target} not found"); continue; }
                Object target = tgo;
                if (!string.IsNullOrEmpty(b.type))
                {
                    var ty = System.Type.GetType(b.type);
                    if (ty != null)
                    {
                        var comp = tgo.GetComponent(ty);
                        if (!comp && typeof(Component).IsAssignableFrom(ty)) comp = tgo.AddComponent(ty);   // the rebuilt Main Camera has no Animator yet
                        target = comp;
                    }
                }
                if (!target) { miss++; continue; }
                d.SetGenericBinding(track, target);
                ok++;
            }
            Debug.Log($"[Nainital] keep: restored {made.Count} ({string.Join(", ", made.Keys)}), bindings {ok} ok, {miss} missing");
        }
    }
}
