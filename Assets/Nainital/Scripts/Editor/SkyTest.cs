using System.IO;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// The sky's looks for edit-mode shots (WeatherSystem only sets them in Play). Bridge:
    ///   call SkyTest.Set   - arg "cloud;overcast;alto;drama;hill" (globals: _CloudCover, _Overcast, _AltoCover, _CloudDrama,
    ///                        _HillClouds), then  shot name;x,y,z;lx,ly,lz;hour
    ///   call SkyTest.Sun   - logs today's sunrise / sunset and the sun at a few hours (DayNightCycle's real sun)
    /// </summary>
    public static class SkyTest
    {
        public static void Set()
        {
            var a = File.ReadAllText(Path.Combine(Application.dataPath, "../Bridge/arg.txt")).Trim().Split(';');
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            string[] ids = { "_CloudCover", "_Overcast", "_AltoCover", "_CloudDrama", "_HillClouds" };
            for (int i = 0; i < ids.Length && i < a.Length; i++)
                if (float.TryParse(a[i], System.Globalization.NumberStyles.Float, ci, out var v)) Shader.SetGlobalFloat(ids[i], v);
            Debug.Log("[Nainital] sky test: " + string.Join(" ", a));
        }

        /// <summary>Play mode: a dev panel preset by name (arg), e.g. "Hill Mist"; "panel" opens / closes the panel.</summary>
        public static void Preset()
        {
            string a = File.ReadAllText(Path.Combine(Application.dataPath, "../Bridge/arg.txt")).Trim();
            if (a == "panel") { DevPanel.Toggle(); return; }
            Debug.Log("[Nainital] preset " + a + ": " + DevPanel.ApplyPreset(a));
        }

        public static void Sun()
        {
            var d = Object.FindAnyObjectByType<DayNightCycle>();
            if (!d) { Debug.Log("[Nainital] sky test: no DayNightCycle"); return; }
            d.SunTimes(out float rise, out float set);
            string H(float h) => $"{(int)h}:{(int)((h - (int)h) * 60):00}";
            var sb = new System.Text.StringBuilder($"[Nainital] sun, day {d.dayOfYear}: rise {H(rise)}, set {H(set)};");
            foreach (var h in new[] { 6f, 6.5f, 9f, 12f, 15f, 17f, 17.5f, 18f })
            {
                var v = d.SunDirection(h, out float e);
                float az = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; if (az < 0) az += 360f;
                sb.Append($" {H(h)} el {e:F1} az {az:F0};");
            }
            Debug.Log(sb.ToString());
        }
    }
}
