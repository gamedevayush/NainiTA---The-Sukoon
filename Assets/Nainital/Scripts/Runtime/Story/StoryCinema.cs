using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nainital
{
    /// <summary>
    /// The film look of every cutscene (owner, 29 Nov 2026: "cinematic look chahiye proper..best ever...even saare
    /// cutscenes"). While a story scene plays (a Timeline's StoryDirector or a code Cutscene) a global Volume fades in over
    /// the world's grade (priority 10: above the base 0, High 0.5 and night 1, under the story blur 20):
    ///  - a film grade: teal shadows, warm highlights, more contrast, deeper blacks, a little less saturation in the darks;
    ///  - a deeper rounded vignette, film grain, a touch of chromatic aberration, a softer wider bloom;
    ///  - real focus: on the person speaking (MouthTalk), else the face nearest the middle of the frame, else what the
    ///    middle of the frame hits; it racks smoothly between them and snaps on a cut. Gaussian, behind the subject only
    ///    otherwise (phones: cheap, still reads as a lens);
    ///  - a hand-held camera: a slow breathing drift of a fraction of a degree (StoryDirector adds Handheld()).
    /// The letterbox is true 2.39:1 on any screen (StoryUI bars use BarFraction).
    /// Its Volume has its own profile (not sharedProfile), so GameSettings.ApplyGraphics leaves its depth of field alone.
    /// Edit mode: StoryTimelineShots calls Prepare(cam) so the pictures look like the game.
    /// </summary>
    public class StoryCinema : MonoBehaviour
    {
        public const float Aspect = 2.39f;
        static StoryCinema inst;
        Volume vol;
        VolumeProfile prof;
        DepthOfField dof;
        Vignette vig;
        float vigNow;
        float weight, focus = 10f, focusVel;
        Vector3 lastPos; Quaternion lastRot;
        bool forced;
        Light key;
        float keyOn;

        /// <summary>Each cinema bar's share of the screen height for a 2.39:1 picture (none on a screen already that wide).</summary>
        public static float BarFraction(float screenAspect) => Mathf.Clamp((1f - screenAspect / Aspect) * 0.5f, 0f, 0.2f);

        static bool StoryOn => StoryDirector.Current || Cutscene.Playing;

        public static StoryCinema Ensure()
        {
            if (inst) return inst;
            var go = new GameObject("Story Cinema");
            if (Application.isPlaying) DontDestroyOnLoad(go);
            else go.hideFlags = HideFlags.HideAndDontSave;
            inst = go.AddComponent<StoryCinema>();
            inst.Build();
            return inst;
        }

        void Build()
        {
            vol = gameObject.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.weight = 0f;
            prof = ScriptableObject.CreateInstance<VolumeProfile>();
            prof.name = "StoryCinema";

            var ca = prof.Add<ColorAdjustments>(true);
            ca.contrast.Override(14f);
            ca.saturation.Override(6f);
            ca.postExposure.Override(0.42f);   // the grade below must not darken the faces
            var st = prof.Add<SplitToning>(true);
            st.shadows.Override(new Color(0.47f, 0.505f, 0.53f));     // cool shadows (0.5 grey = neutral)
            st.highlights.Override(new Color(0.56f, 0.515f, 0.46f));  // warm light
            st.balance.Override(-12f);
            var smh = prof.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.Override(new Vector4(0.98f, 1.0f, 1.03f, 0f));
            smh.midtones.Override(new Vector4(1.0f, 1.0f, 1.0f, 0f));
            smh.highlights.Override(new Vector4(1.03f, 1.01f, 0.97f, 0f));
            var lgg = prof.Add<LiftGammaGain>(true);
            lgg.lift.Override(new Vector4(1f, 1f, 1.01f, 0f));
            lgg.gamma.Override(new Vector4(1f, 1f, 1f, 0f));
            lgg.gain.Override(new Vector4(1.02f, 1.0f, 0.98f, 0.02f));
            var tone = prof.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            vig = prof.Add<Vignette>(true);
            vig.intensity.Override(0f);      // per scene (StoryDirector.vignette / vignetteFrom); 29 Nov: none by default
            vig.smoothness.Override(0.55f);
            vig.rounded.Override(true);
            var grain = prof.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.12f);
            grain.response.Override(0.75f);
            var chroma = prof.Add<ChromaticAberration>(true);
            chroma.intensity.Override(0.04f);
            var bloom = prof.Add<Bloom>(true);
            bloom.threshold.Override(0.88f);
            bloom.intensity.Override(0.65f);
            bloom.scatter.Override(0.78f);

            // no motion blur in a cutscene (29 Nov 2026, owner: "itta bhnkr blur kyun aara"): the world's camera-only
            // motion blur smeared the whole frame while the camera rode the moving car - the faces inside too
            var mb = prof.Add<MotionBlur>(true);
            mb.intensity.Override(0f);

            // no depth of field at all (29 Nov 2026, owner: "blur htaado har jagah se ..sirf vignette"): off, over the world's
            dof = prof.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Off);
            vol.profile = prof;

            // the key light: a soft warm light from just above and beside the camera on the face in focus (films light
            // their faces; the sun alone leaves them dark inside a car or with the sun behind). One light, no shadows.
            var kg = new GameObject("Story key light");
            kg.hideFlags = gameObject.hideFlags;
            kg.transform.SetParent(transform, false);
            key = kg.AddComponent<Light>();
            key.type = LightType.Spot;
            key.spotAngle = 38f; key.innerSpotAngle = 12f;
            key.color = new Color(1f, 0.9f, 0.78f);
            key.shadows = LightShadows.None;
            key.renderMode = LightRenderMode.ForcePixel;
            key.intensity = 0f;
            key.enabled = false;
        }

        void OnDestroy() { if (prof) DestroyImmediate(prof); if (inst == this) inst = null; }

        /// <summary>A slow hand-held drift for the story camera (a fraction of a degree, two layers of noise).</summary>
        public static Quaternion Handheld(float t)
        {
            float a = (Mathf.PerlinNoise(t * 0.23f, 0.1f) - 0.5f) * 0.9f + (Mathf.PerlinNoise(t * 0.71f, 3.7f) - 0.5f) * 0.25f;
            float b = (Mathf.PerlinNoise(1.3f, t * 0.19f) - 0.5f) * 0.7f + (Mathf.PerlinNoise(5.1f, t * 0.63f) - 0.5f) * 0.2f;
            float r = (Mathf.PerlinNoise(t * 0.15f, 8.2f) - 0.5f) * 0.35f;
            return Quaternion.Euler(a, b, r);
        }

        void LateUpdate()
        {
            if (forced) return;
            float dt = Time.unscaledDeltaTime;
            weight = Mathf.MoveTowards(weight, StoryOn ? 1f : 0f, dt / 0.6f);
            vol.weight = weight;
            vol.enabled = weight > 0.001f;
            var cam = Camera.main;
            if (vol.enabled && cam) Focus(cam, dt);
        }

        /// <summary>Edit mode: the look on at full weight and the focus set at once for this camera (pictures).</summary>
        public static void Prepare(Camera cam)
        {
            var c = Ensure();
            c.forced = true;
            c.vol.weight = 1f; c.vol.enabled = true;
            c.lastPos = cam.transform.position + Vector3.one * 100f;    // treated as a cut: focus snaps
            c.Focus(cam, 1f);
        }

        /// <summary>Edit mode: done with pictures (the Volume is thrown away).</summary>
        public static void Release()
        {
            if (inst && !Application.isPlaying) { DestroyImmediate(inst.gameObject); inst = null; }
            else if (inst) inst.forced = false;
        }

        // ------------------------------------------------------------------ focus
        void Focus(Camera cam, float dt)
        {
            var ct = cam.transform;
            bool cut = (ct.position - lastPos).sqrMagnitude > 1.2f * 1.2f || Quaternion.Angle(ct.rotation, lastRot) > 18f;
            lastPos = ct.position; lastRot = ct.rotation;
            float target = FocusTarget(cam, out var subject);
            KeyLight(cam, subject, dt);
            if (cut || dt >= 1f) { focus = target; focusVel = 0f; }
            else focus = Mathf.SmoothDamp(focus, target, ref focusVel, 0.28f, Mathf.Infinity, dt);

            // the scene's vignette from its second on (eased in over a second)
            var sd = StoryDirector.Current;
            float want = sd && sd.Time01 >= sd.vignetteFrom ? sd.vignette : 0f;
            vigNow = dt >= 1f ? want : Mathf.MoveTowards(vigNow, want, dt * 0.5f);
            vig.intensity.Override(vigNow);
        }

        void KeyLight(Camera cam, Transform subject, float dt)
        {
            float d = subject ? Vector3.Distance(cam.transform.position, subject.position) : 99f;
            bool want = subject && d < 12f;
            keyOn = dt >= 1f ? (want ? 1f : 0f) : Mathf.MoveTowards(keyOn, want ? 1f : 0f, dt / 0.4f);
            key.enabled = keyOn * vol.weight > 0.01f;
            if (!key.enabled) return;
            if (!subject) { key.intensity = Mathf.Min(key.intensity, 3.2f * keyOn * vol.weight); return; }   // fading where it was
            var ct = cam.transform;
            float k = Mathf.Clamp(d, 0.8f, 4f);
            // above-left of the lens, a little in front of it
            Vector3 at = ct.position + ct.right * (-0.45f * k) + ct.up * (0.35f * k) + ct.forward * (0.1f * k);
            Vector3 aim = subject.position + Vector3.up * 0.05f;
            key.transform.SetPositionAndRotation(at, Quaternion.LookRotation(aim - at));
            key.range = Vector3.Distance(at, aim) + 1.5f;
            // the same light on the face whether it is near or far
            key.intensity = Mathf.Lerp(0.6f, 3.2f, Mathf.InverseLerp(0.8f, 10f, d)) * keyOn * vol.weight;
        }

        static readonly RaycastHit[] hits = new RaycastHit[8];

        /// <summary>How far to focus: the speaker on screen, else the face nearest the middle, else the middle's hit.</summary>
        static float FocusTarget(Camera cam, out Transform subject)
        {
            subject = null;
            var ct = cam.transform;
            float best = float.MaxValue, dist = -1f;
            foreach (var m in FindObjectsByType<MouthTalk>(FindObjectsSortMode.None))
            {
                if (!m.Talking) continue;
                var head = HeadOf(m.gameObject);
                if (!head) continue;
                var v = cam.WorldToViewportPoint(head.position);
                if (v.z < 0.3f || v.x < 0.05f || v.x > 0.95f || v.y < 0.05f || v.y > 0.95f) continue;
                subject = head;
                return v.z;
            }
            foreach (var an in FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                if (!an.isHuman || !an.isActiveAndEnabled) continue;
                var head = an.GetBoneTransform(HumanBodyBones.Head);
                if (!head) continue;
                var v = cam.WorldToViewportPoint(head.position);
                if (v.z < 0.3f || v.z > 40f || v.x < 0.1f || v.x > 0.9f || v.y < 0.1f || v.y > 0.95f) continue;
                float off = new Vector2(v.x - 0.5f, (v.y - 0.55f) * 0.8f).magnitude + v.z * 0.004f;
                if (off < best) { best = off; dist = v.z; subject = head; }
            }
            if (dist > 0f) return dist;
            int n = Physics.RaycastNonAlloc(ct.position, ct.forward, hits, 300f, ~0, QueryTriggerInteraction.Ignore);
            float near = 300f;
            for (int i = 0; i < n; i++) if (hits[i].distance > 0.4f && hits[i].distance < near) near = hits[i].distance;
            return Mathf.Min(near, 120f);
        }

        static Transform HeadOf(GameObject go)
        {
            foreach (var an in go.GetComponentsInChildren<Animator>())   // (the human one: an actor's root has a plain one too)
                if (an.isHuman) return an.GetBoneTransform(HumanBodyBones.Head);
            return go.transform;
        }
    }
}
