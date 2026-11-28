using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Numbers for framing a story timeline (28 Nov 2026): the timeline evaluated at given times as the Timeline window
    /// shows it, and for each actor its head (the humanoid Head bone) in world space, in its vehicle's frame (when it sits in
    /// one) and where it falls in the Story Camera's view (viewport x / y, 0..1; z = metres in front). Bridge:
    /// call StoryProbe.Heads, arg.txt "c0_0_trip 12 18". Reloads Story_C0 from disk afterwards (like StoryTimelineShots).
    /// </summary>
    public static class StoryProbe
    {
        const string StoryScene = "Assets/Nainital/Scenes/Story_C0.unity";

        public static void Heads()
        {
            string arg;
            try { arg = File.ReadAllText(Path.Combine(Application.dataPath, "../Bridge/arg.txt")).Trim(); } catch { arg = ""; }
            var a = arg.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (a.Length < 2) { Debug.LogWarning("[Nainital] story probe: arg 'id t1 t2 ...'"); return; }
            var story = SceneManager.GetSceneByPath(StoryScene);
            if (!story.isLoaded) story = EditorSceneManager.OpenScene(StoryScene, OpenSceneMode.Additive);
            if (story.isDirty) { Debug.LogWarning("[Nainital] story probe: Story_C0 has unsaved changes - save it first"); return; }
            GameObject root = null;
            foreach (var g in story.GetRootGameObjects()) if (g.name == a[0]) root = g;
            var pd = root ? root.GetComponent<PlayableDirector>() : null;
            var sd = root ? root.GetComponent<StoryDirector>() : null;
            if (!pd || !sd) { Debug.LogWarning("[Nainital] story probe: no scene " + a[0]); return; }
            var sb = new StringBuilder();
            AnimationMode.StartAnimationMode();
            try
            {
                pd.RebuildGraph();
                for (int i = 1; i < a.Length; i++)
                {
                    if (!double.TryParse(a[i], NumberStyles.Float, CultureInfo.InvariantCulture, out double t)) continue;
                    pd.time = t;
                    AnimationMode.BeginSampling(); pd.Evaluate(); AnimationMode.EndSampling();
                    var cam = sd.storyCamera;
                    sb.AppendLine($"t {t:F2}  cam {V(cam.transform.position)} fwd {V(cam.transform.forward)} fov {cam.fieldOfView:F0}");
                    foreach (var act in sd.set.GetComponentsInChildren<StoryActor>(true))
                    {
                        if (!act.gameObject.activeInHierarchy) { sb.AppendLine($"  {act.actorName}: hidden"); continue; }
                        // the body's Animator is under "Model" (a mover track puts a plain Animator on the actor itself)
                        var model = act.transform.Find("Model");
                        var an = model ? model.GetComponentInChildren<Animator>() : act.GetComponentInChildren<Animator>();
                        Transform head = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
                        Vector3 h = head ? head.position + head.up * 0.09f : act.transform.position + Vector3.up * 1.6f;   // ~ the eyes / mid-head
                        // the real top of the body: the skinned mesh as posed now, its highest vertex
                        Vector3 topW = h;
                        foreach (var smr in act.GetComponentsInChildren<SkinnedMeshRenderer>())
                        {
                            var baked = new Mesh();
                            smr.BakeMesh(baked, true);
                            var m = smr.transform.localToWorldMatrix;
                            foreach (var p in baked.vertices) { var w = m.MultiplyPoint3x4(p); if (w.y > topW.y) topW = w; }
                            Object.DestroyImmediate(baked);
                        }
                        Transform hips = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Hips) : null;
                        var veh = act.GetComponentInParent<StoryVehicle>();
                        string inVeh = veh ? $" in {veh.name} eyes {V(veh.transform.InverseTransformPoint(h))} top {V(veh.transform.InverseTransformPoint(topW))}" +
                                             (hips ? $" hips {V(veh.transform.InverseTransformPoint(hips.position))}" : "") : $" top {V(topW)}";
                        Vector3 vp = cam.WorldToViewportPoint(h);
                        Vector3 top = cam.WorldToViewportPoint(h + Vector3.up * 0.14f), chin = cam.WorldToViewportPoint(h - Vector3.up * 0.14f);
                        sb.AppendLine($"  {act.actorName}: head {V(h)}{inVeh}  view {vp.x:F2},{vp.y:F2} d {vp.z:F2} (top {top.y:F2} chin {chin.y:F2}) feet {V(act.transform.position)}");
                    }
                }
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                EditorSceneManager.CloseScene(story, true);
                EditorSceneManager.OpenScene(StoryScene, OpenSceneMode.Additive);
            }
            Debug.Log("[Nainital] story probe " + a[0] + "\n" + sb);
        }

        /// <summary>Every renderer of every story set (Story_C0): name, path, world size and centre - to find stray boxes.
        /// Bridge: call StoryProbe.Renderers (arg.txt: a scene id, or empty for all).</summary>
        public static void Renderers()
        {
            string arg;
            try { arg = File.ReadAllText(Path.Combine(Application.dataPath, "../Bridge/arg.txt")).Trim(); } catch { arg = ""; }
            var story = SceneManager.GetSceneByPath(StoryScene);
            if (!story.isLoaded) story = EditorSceneManager.OpenScene(StoryScene, OpenSceneMode.Additive);
            var sb = new StringBuilder();
            foreach (var g in story.GetRootGameObjects())
            {
                if (arg.Length > 0 && g.name != arg) continue;
                sb.AppendLine("== " + g.name);
                var sdir = g.GetComponent<StoryDirector>();
                if (sdir && sdir.set) { sdir.set.SetActive(true); foreach (var t in sdir.set.GetComponentsInChildren<Transform>(true)) t.gameObject.SetActive(true); }
                foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is SkinnedMeshRenderer) continue;
                    if (r.GetComponentInParent<StoryActor>(true)) continue;
                    string path = r.name; for (var p = r.transform.parent; p && p != g.transform; p = p.parent) path = p.name + "/" + path;
                    var mf = r.GetComponent<MeshFilter>();
                    string mesh = mf && mf.sharedMesh ? mf.sharedMesh.name + " v" + mf.sharedMesh.vertexCount : r.GetType().Name;
                    sb.AppendLine($"  {path}  [{mesh}]  size {V(r.bounds.size)}  at {V(r.bounds.center)}  {(r.enabled ? "" : "(off)")}");
                }
            }
            EditorSceneManager.CloseScene(story, true);
            EditorSceneManager.OpenScene(StoryScene, OpenSceneMode.Additive);
            File.WriteAllText(Path.Combine(Application.dataPath, "../Logs/story_renderers.txt"), sb.ToString());
            Debug.Log("[Nainital] story renderers -> Logs/story_renderers.txt");
        }

        /// <summary>The trip's family car as saved (upturned): each renderer's materials (shader, queue, colour), the
        /// body's lowest point against the ground under it, and the inside set's parts. Bridge: call StoryProbe.Car.</summary>
        public static void Car()
        {
            var story = SceneManager.GetSceneByPath(StoryScene);
            if (!story.isLoaded) story = EditorSceneManager.OpenScene(StoryScene, OpenSceneMode.Additive);
            var sb = new StringBuilder();
            Transform car = null;
            foreach (var g in story.GetRootGameObjects())
                if (g.name == "c0_0_trip")
                {
                    var sdir = g.GetComponent<StoryDirector>();
                    if (sdir && sdir.set) { sdir.set.SetActive(true); foreach (var t in sdir.set.GetComponentsInChildren<Transform>(true)) t.gameObject.SetActive(true); }
                    car = g.transform.Find("Set/Family car");
                }
            if (!car) { Debug.Log("[Nainital] car probe: no family car"); return; }
            sb.AppendLine($"car at {V(car.position)} rot {V(car.eulerAngles)}");
            foreach (var r in car.GetComponentsInChildren<Renderer>(true))
            {
                sb.Append($"{r.name} ({r.GetType().Name}, {(r.enabled ? "on" : "off")}):");
                foreach (var m in r.sharedMaterials)
                    sb.Append(m ? $" [{m.name} | {m.shader.name} | q{m.renderQueue} | {(m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F2") : "-")} | surf {(m.HasProperty("_Surface") ? m.GetFloat("_Surface") : -1)} cull {(m.HasProperty("_Cull") ? m.GetFloat("_Cull") : -1)}]" : " [null]");
                sb.AppendLine();
                var mf = r.GetComponent<MeshFilter>();
                if (mf && mf.sharedMesh && r.name == "Body")
                {
                    var vs = mf.sharedMesh.vertices; float worst = float.MaxValue, lowY = float.MaxValue;
                    for (int i = 0; i < vs.Length; i += 7)
                    {
                        var w = r.transform.TransformPoint(vs[i]);
                        lowY = Mathf.Min(lowY, w.y);
                        float gy = StoryWalker.Ground(w + Vector3.up * 30f).y;
                        worst = Mathf.Min(worst, w.y - gy);
                    }
                    sb.AppendLine($"  body lowest y {lowY:F2}; smallest gap to the ground under it {worst:F2} m (negative = into it)");
                    for (int si = 0; si < mf.sharedMesh.subMeshCount; si++)
                    {
                        // where each submesh's triangles are, in the car's own frame (x right, y up, z ahead): front / side / back glass
                        var tri = mf.sharedMesh.GetTriangles(si);
                        int front = 0, back = 0, side = 0, roofish = 0;
                        for (int k = 0; k < tri.Length; k += 3)
                        {
                            Vector3 a = car.InverseTransformPoint(r.transform.TransformPoint(vs[tri[k]])), b = car.InverseTransformPoint(r.transform.TransformPoint(vs[tri[k + 1]])), cc = car.InverseTransformPoint(r.transform.TransformPoint(vs[tri[k + 2]]));
                            var n = Vector3.Cross(b - a, cc - a).normalized; var ce = (a + b + cc) / 3f;
                            if (ce.y < 0.85f) continue;
                            if (n.z > 0.35f && ce.z > 0.4f) front++; else if (n.z < -0.35f && ce.z < -0.8f) back++; else if (Mathf.Abs(n.x) > 0.6f) side++; else roofish++;
                        }
                        sb.AppendLine($"  submesh {si}: {tri.Length / 3} tris; above 0.85 m: facing ahead {front}, back {back}, sides {side}, other {roofish}");
                    }
                }
            }
            var ins = car.Find("Inside");
            if (ins) foreach (Transform t in ins.GetComponentsInChildren<Transform>(true)) sb.AppendLine("inside: " + t.name + " " + V(t.position));
            Debug.Log("[Nainital] car probe\n" + sb);
        }

        /// <summary>The trip's sitters: their Animator (human?), hips / foot heights in the car's frame, the cabin floor.
        /// Bridge: call StoryProbe.Legs.</summary>
        public static void Legs()
        {
            var story = SceneManager.GetSceneByPath(StoryScene);
            if (!story.isLoaded) story = EditorSceneManager.OpenScene(StoryScene, OpenSceneMode.Additive);
            var sb = new StringBuilder();
            foreach (var g in story.GetRootGameObjects())
                if (g.name == "c0_0_trip")
                {
                    var sdir = g.GetComponent<StoryDirector>();
                    if (sdir && sdir.set) { sdir.set.SetActive(true); foreach (var t in sdir.set.GetComponentsInChildren<Transform>(true)) t.gameObject.SetActive(true); }
                    foreach (var sl in g.GetComponentsInChildren<SeatedLegs>(true))
                    {
                        var v = sl.vehicle; var ans = sl.GetComponentsInChildren<Animator>(true);
                        sb.Append($"{sl.name}: vehicle {(v ? v.name + " floor " + v.cabinFloor.ToString("F2") : "none")} animators {ans.Length}");
                        foreach (var an in ans) sb.Append($" [{an.name} human {an.isHuman} avatar {(an.avatar ? an.avatar.name : "-")}]");
                        var a0 = ans.Length > 0 ? ans[0] : null;
                        if (a0 && a0.isHuman && v)
                            foreach (var b in new[] { HumanBodyBones.Hips, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightFoot })
                            { var t = a0.GetBoneTransform(b); if (t) sb.Append($" {b} y {v.transform.InverseTransformPoint(t.position).y:F2}"); }
                        sb.AppendLine();
                    }
                }
            Debug.Log("[Nainital] legs probe\n" + sb);
            EditorSceneManager.CloseScene(story, true);
            EditorSceneManager.OpenScene(StoryScene, OpenSceneMode.Additive);
        }

        static string V(Vector3 v) => $"({v.x:F2}, {v.y:F2}, {v.z:F2})";
    }
}
