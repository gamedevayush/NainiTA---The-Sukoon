using UnityEngine;
using UnityEngine.Rendering;

namespace Nainital
{
    /// <summary>
    /// Baked bounce light (owner, 3 Dec 2026: "kya poori lights bake nhi hoskti? for best graphics" -> Adaptive Probe
    /// Volumes, Editor/ProbeGI.cs). Two baked scenarios: "Day" (the sun's light bounced off the ground and the walls) and
    /// "Night" (the street lamps' and shop fronts' light bounced into the lanes). The sky's own light is not baked: APV's
    /// sky occlusion takes the live ambient of DayNightCycle, so weather and the hour still change it. DayNightCycle.Apply
    /// calls Blend (play and edit mode, so the editor's night shots show the night bounce); this component scales the
    /// day's bounce with the sun (a low or clouded sun bounces less). Only where APV is on (the PC pipeline asset); on a
    /// phone it does nothing and costs nothing.
    /// </summary>
    public class ProbeLighting : MonoBehaviour
    {
        public const string DayScenario = "Day", NightScenario = "Night";
        static float lastBlend = -1f;
        float lastScale = -1f;
        Volume vol;
        ProbeVolumesOptions opts;

        /// <summary>Day -> Night by the night factor; cheap to call every frame (re-blends only on a real change).</summary>
        public static void Blend(float night)
        {
            var prv = ProbeReferenceVolume.instance;
            if (!prv.isInitialized || prv.currentBakingSet == null) return;
            if (prv.lightingScenario != DayScenario) { prv.lightingScenario = DayScenario; lastBlend = -1f; }
            // each blend re-mixes every loaded cell on the GPU: only when it moved enough, and always onto the ends
            bool ends = (night <= 0f) != (lastBlend <= 0f) || (night >= 1f) != (lastBlend >= 1f);
            if (Mathf.Abs(night - lastBlend) < 0.02f && !ends) return;
            lastBlend = night;
            prv.BlendLightingScenario(NightScenario, night);
        }

        void Start()
        {
            // a global volume of our own for the bounce strength and the sampling biases
            vol = gameObject.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 5f;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            opts = prof.Add<ProbeVolumesOptions>(true);
            opts.leakReductionMode.Override(APVLeakReductionMode.Quality);
            opts.normalBias.Override(0.25f);   // a few cm of bias let walls read the dark probes inside them
            opts.viewBias.Override(0.3f);
            opts.samplingNoise.Override(0.05f);
            opts.intensityMultiplier.Override(1f);
            vol.sharedProfile = prof;
        }

        void Update()
        {
            var dn = DayNightCycle.Instance;
            float night = dn ? dn.NightFactor : 0f;
            // the day's bounce follows the sun: baked at late morning; dawn, dusk and cloud bounce less
            float sunK = dn && dn.sun ? Mathf.Clamp01(dn.sun.intensity / 1.6f) : 1f;
            float scale = Mathf.Lerp(Mathf.Lerp(0.35f, 1f, sunK), 1f, night);
            if (opts != null && Mathf.Abs(scale - lastScale) > 0.01f)
            {
                lastScale = scale;
                opts.intensityMultiplier.Override(scale);
            }
        }
    }
}
