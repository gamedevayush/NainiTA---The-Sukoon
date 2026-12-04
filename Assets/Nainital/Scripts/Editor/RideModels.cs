using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>Materials for Rides/Resources/Rides/*.fbx (Tools/rides/make_rides.py names them). Bridge: call RideModels.Setup
    /// after the FBX files change.</summary>
    public static class RideModels
    {
        const string Dir = "Assets/Nainital/Rides";
        static readonly Dictionary<string, (Color c, float metal, float smooth)> Looks = new Dictionary<string, (Color, float, float)>
        {
            ["Body"] = (new Color(0.93f, 0.66f, 0.06f), 0f, 0.7f), ["Red"] = (new Color(0.78f, 0.07f, 0.06f), 0f, 0.7f), ["Yellow"] = (new Color(0.95f, 0.72f, 0.08f), 0f, 0.7f),
            ["Cream"] = (new Color(0.88f, 0.84f, 0.7f), 0f, 0.5f), ["Black"] = (new Color(0.07f, 0.07f, 0.08f), 0f, 0.5f), ["Rubber"] = (new Color(0.13f, 0.13f, 0.13f), 0f, 0.2f),
            ["Steel"] = (new Color(0.62f, 0.64f, 0.66f), 0.6f, 0.5f), ["White"] = (new Color(0.88f, 0.88f, 0.86f), 0f, 0.5f), ["Glass"] = (new Color(0.55f, 0.68f, 0.72f, 0.22f), 0f, 0.95f),
            ["Grey"] = (new Color(0.36f, 0.36f, 0.38f), 0f, 0.3f), ["Green"] = (new Color(0.05f, 0.42f, 0.25f), 0f, 0.5f), ["Chrome"] = (new Color(0.8f, 0.81f, 0.83f), 0.9f, 0.8f),
            ["Wood"] = (new Color(0.4f, 0.26f, 0.14f), 0f, 0.2f), ["Lamp"] = (new Color(1f, 0.93f, 0.72f), 0f, 0.8f),
        };

        public static void Setup()
        {
            AssetDatabase.Refresh();
            if (!AssetDatabase.IsValidFolder(Dir + "/Materials")) AssetDatabase.CreateFolder(Dir, "Materials");
            var mats = new Dictionary<string, Material>();
            foreach (var kv in Looks)
            {
                string path = $"{Dir}/Materials/M_Ride_{kv.Key}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
                m.SetColor("_BaseColor", kv.Value.c); m.SetFloat("_Metallic", kv.Value.metal); m.SetFloat("_Smoothness", kv.Value.smooth);
                if (kv.Value.c.a < 1f)
                {
                    m.SetFloat("_Surface", 1f); m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
                    m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
                }
                EditorUtility.SetDirty(m);
                mats[kv.Key] = m;
            }
            AssetDatabase.SaveAssets();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Dir + "/Resources/Rides" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mi = (ModelImporter)AssetImporter.GetAtPath(path);
                mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importCameras = mi.importLights = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                foreach (var kv in mats) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                mi.SaveAndReimport();
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var b = new Bounds(); bool first = true; string names = "";
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); foreach (var m in r.sharedMaterials) names += (m ? m.name : "NONE") + " "; }
                Debug.Log($"[Nainital] ride {path}: size {b.size:F2} centre {b.center:F2} mats {names}");
            }
        }
    }
}
