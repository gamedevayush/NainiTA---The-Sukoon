using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// The story people's mouths (owner, 28-29 Nov 2026: "blender se iske blendshape bnvaalo ... proper bnaake", "andar
    /// teeth jroor lgaana"). The mouth, teeth and the four shapes Jaw_Open / Mouth_O / Mouth_Wide / Mouth_Press are made
    /// in Blender into the FBX itself (Tools/characters/add_mouth_shapes.py, mouths.json); the FBX import has Import
    /// BlendShapes on. Nothing here writes assets.
    /// Bridge: call MouthCheck.Check (each prefab's body meshes and their shapes), call MouthCheck.Shots (Shots/mouth_[id].png:
    /// rest, Jaw_Open, Mouth_O, Mouth_Wide from the front, rendered in the open scene with throw-away objects).
    /// </summary>
    public static class MouthCheck
    {
        public static readonly string[] Cast = { "m_player", "m_papa", "f_mummy", "m_uncle", "m_doctor", "m_landlord", "f_nurse", "m_hotel", "m_rental", "m_rto", "m_examiner",
                                                         "m_dost", "f_ladki", "f_dost_gf", "m_boy_hoodie", "m_old_sweater", "f_young_hoodie", "m_young_puffer", "f_old_salwar", "m_boy_school", "m_old_kurta", "f_girl", "f_girl_small", "f_old_saree",
                                                         "goan_kisaan", "goan_buzurg", "goan_mistri", "goan_ladka", "goan_kuli", "goan_pandit", "goan_sardar", "goan_didi" };   // 5 Dec 2026: the G.O.A.N. villagers
        public static readonly string[] Shapes = { "Jaw_Open", "Mouth_O", "Mouth_Wide", "Mouth_Press" };

        /// <summary>Import the mouth FBX files again (after add_mouth_shapes.py wrote them). Bridge: call MouthCheck.Reimport.</summary>
        public static void Reimport()
        {
            foreach (var f in new[] { "m_player", "m_papa", "f_mummy", "m_uncle", "m_doctor", "m_landlord", "f_young_denim", "m_hotel", "m_rental", "m_rto", "m_man_flannel",
                                                         "m_dost", "f_ladki", "f_dost_gf", "m_boy_hoodie", "m_old_sweater", "f_young_hoodie", "m_young_puffer", "f_old_salwar", "m_boy_school", "m_old_kurta", "f_girl", "f_girl_small", "f_old_saree" })
                AssetDatabase.ImportAsset($"{CharacterLibraryBuilder.Dir}/Models/{f}.fbx", ImportAssetOptions.ForceUpdate);
            Debug.Log("[Nainital] mouth FBX files imported again");
        }

        public static void Check()
        {
            var sb = new StringBuilder();
            foreach (var id in Cast)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharacterLibraryBuilder.Dir}/Prefabs/{id}.prefab");
                if (!prefab) { sb.AppendLine($"{id}: NO PREFAB"); continue; }
                foreach (var smr in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var m = smr.sharedMesh;
                    if (!m) { sb.AppendLine($"{id}/{smr.name}: NO MESH"); continue; }
                    var names = new List<string>();
                    for (int i = 0; i < m.blendShapeCount; i++) names.Add(m.GetBlendShapeName(i));
                    sb.AppendLine($"{id}/{smr.name}: {AssetDatabase.GetAssetPath(m)} '{m.name}' v{m.vertexCount} bones {smr.bones.Length} shapes [{string.Join(", ", names)}]");
                }
            }
            Debug.Log("[Nainital] mouth check\n" + sb);
        }

        public static void Shots()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Shots"));
            Directory.CreateDirectory(dir);
            var made = new List<Object>();
            var camGo = new GameObject("Mouth camera") { hideFlags = HideFlags.HideAndDontSave };
            made.Add(camGo);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 16f; cam.nearClipPlane = 0.02f; cam.farClipPlane = 30f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.32f, 0.33f, 0.36f);
            var lightGo = new GameObject("Mouth light") { hideFlags = HideFlags.HideAndDontSave };
            made.Add(lightGo);
            var lt = lightGo.AddComponent<Light>(); lt.type = LightType.Point; lt.range = 6f; lt.intensity = 3f;
            var rt = new RenderTexture(400, 400, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            Vector3 at = new Vector3(0f, 4000f, 0f);
            var log = new StringBuilder();
            try
            {
                foreach (var id in Cast)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharacterLibraryBuilder.Dir}/Prefabs/{id}.prefab");
                    if (!prefab) continue;
                    var go = Object.Instantiate(prefab);
                    go.hideFlags = HideFlags.HideAndDontSave;
                    made.Add(go);
                    go.transform.SetPositionAndRotation(at, Quaternion.identity);
                    var an = go.GetComponentInChildren<Animator>();
                    var head = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
                    // the mouth is a little below and in front of the head bone's root
                    Vector3 h = head ? head.position : at + Vector3.up * 1.6f;
                    SkinnedMeshRenderer body = null;
                    foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        if (smr.sharedMesh && smr.sharedMesh.GetBlendShapeIndex(Shapes[0]) >= 0) body = smr;
                        else smr.enabled = false;
                    }
                    var lod = go.GetComponentInChildren<LODGroup>();
                    if (lod) lod.enabled = false;
                    if (!body) { log.AppendLine($"{id}: no {Shapes[0]}"); continue; }
                    body.enabled = false;
                    var sheet = new Texture2D(1600, 400, TextureFormat.RGB24, false);
                    string[] cells = { null, "Jaw_Open", "Mouth_O", "Mouth_Wide" };
                    for (int c = 0; c < cells.Length; c++)
                    {
                        for (int s = 0; s < body.sharedMesh.blendShapeCount; s++) body.SetBlendShapeWeight(s, 0f);
                        if (cells[c] != null)
                        {
                            body.SetBlendShapeWeight(body.sharedMesh.GetBlendShapeIndex(cells[c]), cells[c] == "Jaw_Open" ? 62f : 100f);   // 62 = the most MouthTalk opens it
                            if (cells[c] != "Jaw_Open") body.SetBlendShapeWeight(body.sharedMesh.GetBlendShapeIndex("Jaw_Open"), 25f);
                        }
                        // an edit-mode render keeps old skinning: draw the posed mesh baked
                        var baked = new Mesh(); body.BakeMesh(baked, true);
                        made.Add(baked);
                        var bg = new GameObject("baked") { hideFlags = HideFlags.HideAndDontSave };
                        made.Add(bg);
                        bg.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
                        bg.AddComponent<MeshFilter>().sharedMesh = baked;
                        bg.AddComponent<MeshRenderer>().sharedMaterials = body.sharedMaterials;
                        // find the mouth: the baked mesh's front-most vertices just below the head root
                        Vector3 mouth = h + go.transform.forward * 0.09f - Vector3.up * 0.01f;
                        {   // 5 Dec 2026: the head bone sits wrong on some rigs (G.O.A.N.): aim at the vertices Jaw_Open moves
                            var dv = new Vector3[body.sharedMesh.vertexCount];
                            body.sharedMesh.GetBlendShapeFrameVertices(body.sharedMesh.GetBlendShapeIndex("Jaw_Open"), 0, dv, null, null);
                            var bv = baked.vertices; Vector3 sum = Vector3.zero; int cnt = 0;
                            for (int i = 0; i < dv.Length && i < bv.Length; i++)
                                if (dv[i].sqrMagnitude > 1e-8f) { sum += bv[i]; cnt++; }
                            if (cnt > 0) mouth = bg.transform.TransformPoint(sum / cnt) + go.transform.forward * 0.03f;
                        }
                        cam.transform.position = mouth + go.transform.forward * 0.55f + Vector3.up * 0.04f;
                        cam.transform.LookAt(mouth);
                        lightGo.transform.position = cam.transform.position + Vector3.up * 0.3f + go.transform.right * 0.2f;
                        cam.Render(); cam.Render();
                        RenderTexture.active = rt;
                        var tex = new Texture2D(400, 400, TextureFormat.RGB24, false);
                        tex.ReadPixels(new Rect(0, 0, 400, 400), 0, 0); tex.Apply();
                        RenderTexture.active = null;
                        sheet.SetPixels(c * 400, 0, 400, 400, tex.GetPixels());
                        Object.DestroyImmediate(tex);
                        bg.SetActive(false);
                    }
                    sheet.Apply();
                    File.WriteAllBytes(Path.Combine(dir, $"mouth_{id}.png"), sheet.EncodeToPNG());
                    Object.DestroyImmediate(sheet);
                    log.AppendLine($"{id}: Shots/mouth_{id}.png");
                }
            }
            finally
            {
                cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt);
                foreach (var o in made) if (o) Object.DestroyImmediate(o);
            }
            Debug.Log("[Nainital] mouth shots\n" + log);
        }
    }
}
