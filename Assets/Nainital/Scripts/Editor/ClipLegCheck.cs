using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// The locomotion clips' leg muscles, left against right (2 Dec 2026, owner: "leg ulta hojaara chlte chlte"): the
    /// frame capture (AnimCapture) showed every character's LEFT knee bending backwards in the walk. Prints per clip and
    /// leg the min / max of the humanoid leg muscles; a Lower Leg Stretch over 1 is a knee pushed past straight
    /// (backwards). Bridge: call ClipLegCheck.Run -> Logs/clip_legs.txt.
    /// </summary>
    public static class ClipLegCheck
    {
        static readonly string[] Muscles =
        {
            "Upper Leg Front-Back", "Upper Leg In-Out", "Upper Leg Twist In-Out", "Lower Leg Stretch", "Lower Leg Twist In-Out",
            "Foot Up-Down", "Foot Twist In-Out",
        };

        public static void Run()
        {
            var sb = new StringBuilder();
            foreach (var path in Directory.GetFiles(AnimKit.Dir, "*.fbx").OrderBy(p => p))
            {
                string n = Path.GetFileNameWithoutExtension(path);
                if (!(n.Contains("walk") || n.Contains("run") || n.Contains("jog") || n.Contains("idle"))) continue;
                var c = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview__"));
                if (!c) continue;
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                sb.AppendLine($"{n}  ({c.length:F2} s, avatar from {(imp ? imp.avatarSetup.ToString() : "?")}, src avatar {(imp && imp.sourceAvatar ? imp.sourceAvatar.name : "own")}, mirror {(imp && imp.clipAnimations.Length > 0 && imp.clipAnimations[0].mirror)})");
                var binds = AnimationUtility.GetCurveBindings(c);
                foreach (var m in Muscles)
                {
                    string Range(string side)
                    {
                        var b = binds.FirstOrDefault(x => x.propertyName == side + " " + m);
                        if (string.IsNullOrEmpty(b.propertyName)) return "      -      ";
                        var cv = AnimationUtility.GetEditorCurve(c, b);
                        float lo = 9, hi = -9;
                        for (float t = 0; t <= c.length; t += c.length / 60f) { float v = cv.Evaluate(t); lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); }
                        return $"{lo,6:F2} .. {hi,5:F2}";
                    }
                    sb.AppendLine($"    {m,-24} L {Range("Left")}   R {Range("Right")}");
                }
            }
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/clip_legs.txt"));
            File.WriteAllText(outPath, sb.ToString());
            Debug.Log("[Nainital] clip legs -> " + outPath);
        }
    }
}
