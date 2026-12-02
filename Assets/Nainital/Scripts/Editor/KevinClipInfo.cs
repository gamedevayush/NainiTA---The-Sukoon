using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>The Kevin Iglesias "Human Basic Motions FREE" locomotion clips: length, loop, the root-motion versions'
    /// average speed (the blend thresholds), and their leg muscles (to compare with the Mixamo ones, ClipLegCheck).
    /// Bridge: call KevinClipInfo.Run -> Logs/kevin_clips.txt.</summary>
    public static class KevinClipInfo
    {
        public static void Run()
        {
            var sb = new StringBuilder();
            string root = "Assets/Kevin Iglesias/Human Animations/Animations";
            foreach (var path in Directory.GetFiles(root, "*.fbx", SearchOption.AllDirectories).OrderBy(p => p))
            {
                string p = path.Replace('\\', '/');
                if (!(p.Contains("Forward") || p.Contains("Idle01.fbx") || p.Contains("Jump") || p.Contains("Fall") || p.Contains("Turn"))) continue;
                foreach (var c in AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Where(x => !x.name.StartsWith("__preview__")))
                {
                    var s = AnimationUtility.GetAnimationClipSettings(c);
                    sb.Append($"{Path.GetFileName(p)} :: {c.name}  {c.length:F2} s  loop {s.loopTime}  avgSpeed {c.averageSpeed.magnitude:F2}  apparent {c.apparentSpeed:F2}");
                    var binds = AnimationUtility.GetCurveBindings(c);
                    string R(string m)
                    {
                        var b = binds.FirstOrDefault(x => x.propertyName == m);
                        if (string.IsNullOrEmpty(b.propertyName)) return "-";
                        var cv = AnimationUtility.GetEditorCurve(c, b);
                        float lo = 9, hi = -9;
                        for (float t = 0; t <= c.length; t += c.length / 60f) { float v = cv.Evaluate(t); lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); }
                        return $"{lo:F2}..{hi:F2}";
                    }
                    sb.AppendLine($"   UpLegTwist L {R("Left Upper Leg Twist In-Out")} R {R("Right Upper Leg Twist In-Out")}  Knee L {R("Left Lower Leg Stretch")} R {R("Right Lower Leg Stretch")}  FootTwist L {R("Left Foot Twist In-Out")} R {R("Right Foot Twist In-Out")}");
                }
            }
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/kevin_clips.txt"));
            File.WriteAllText(outPath, sb.ToString());
            Debug.Log("[Nainital] kevin clips -> " + outPath);
        }
    }
}
