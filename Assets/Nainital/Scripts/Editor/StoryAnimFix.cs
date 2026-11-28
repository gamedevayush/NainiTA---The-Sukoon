using System.IO;
using UnityEditor;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// The story timelines' camera / mover clips (Assets/Nainital/Story/**/*.anim) are meant to move in straight lines
    /// between keys and to CUT where two keys sit a few ms apart. AnimationClip.EnsureQuaternionContinuity (called by the
    /// baker) rebuilt the rotation curves with smooth tangents, and a cut's 4 ms flip then swung the camera through the
    /// whole held shot before it (28 Nov 2026: c0_2_house turned 94 degrees off the landlord while he spoke; empty shots
    /// in the trip and Uncle scenes). Fix: every key linear, a key followed by another within 20 ms held (constant) so
    /// the second is a clean cut. Only the .anim files of the story folders: keyframes and timings are left as they are.
    /// Bridge: call StoryAnimFix.Run (arg.txt: a folder under Assets, default Assets/Nainital/Story).
    /// </summary>
    public static class StoryAnimFix
    {
        public static void Run()
        {
            string dir;
            try { dir = File.ReadAllText(Path.Combine(Application.dataPath, "../Bridge/arg.txt")).Trim(); } catch { dir = ""; }
            if (!dir.StartsWith("Assets/")) dir = "Assets/Nainital/Story";
            int files = 0, keys = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".anim")) continue;
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (!clip) continue;
                keys += Straighten(clip);
                EditorUtility.SetDirty(clip);
                files++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Nainital] story anim fix: {files} clips, {keys} keys made linear / cut in {dir}");
        }

        /// <summary>Every curve of the clip: linear keys, a hold before a cut. Returns the keys touched.</summary>
        public static int Straighten(AnimationClip clip)
        {
            int n = 0;
            foreach (var b in AnimationUtility.GetCurveBindings(clip))
            {
                var c = AnimationUtility.GetEditorCurve(clip, b);
                if (c == null) continue;
                Straighten(c);
                n += c.length;
                AnimationUtility.SetEditorCurve(clip, b, c);
            }
            return n;
        }

        public static void Straighten(AnimationCurve c)
        {
            for (int i = 0; i < c.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Linear);
            }
            for (int i = 0; i + 1 < c.length; i++)
                if (c[i + 1].time - c[i].time < 0.02f)
                {
                    AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Constant);
                    AnimationUtility.SetKeyLeftTangentMode(c, i + 1, AnimationUtility.TangentMode.Constant);
                }
        }
    }
}
