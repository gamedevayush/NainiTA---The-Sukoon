using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nainital
{
    /// <summary>
    /// The lake as a mirror (owner, 1 Dec 2026, photos of Naini Lake at sunrise and sunset: the hills, the town, the
    /// orange sky and the lights of the Mall lie in the water). A second camera sees the world flipped at the lake's level
    /// into a texture each frame; Water.shader reads it (_LakeReflectionTex), bent by the waves into the long streaks of
    /// the photos. Only for the Naini lake's height (Sariyatal / Khurpatal keep the probe).
    ///
    /// The mirror flips the picture's winding; the projection is flipped left-right as well, which turns it back, and the
    /// water reads the texture at (1 - u, v).
    ///
    /// Cost by GameSettings.Quality: High half the screen's size with people and vehicles; Medium (the phone's default) a
    /// third, no people or vehicles, no shadows; Low off (the old reflection probe). The trees come in at their far LOD
    /// (TreeRenderer draws CameraType.Reflection cameras cheaply).
    /// </summary>
    [DefaultExecutionOrder(10000)]   // after every camera has moved this frame
    public class LakeReflection : MonoBehaviour
    {
        public static LakeReflection Instance { get; private set; }
        public float waterLevel = 746.4f;
        public float clipOffset = 0.05f;

        Camera refl;
        RenderTexture rt;
        int lastQ = -1;
        static readonly int TexId = Shader.PropertyToID("_LakeReflectionTex"), ReadyId = Shader.PropertyToID("_LakeReflReady"),
                            HeightId = Shader.PropertyToID("_LakeReflHeight"), CalmId = Shader.PropertyToID("_LakeCalm");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance) return;
            var dn = Object.FindAnyObjectByType<DayNightCycle>();
            if (!dn) return;
            var go = new GameObject("Lake reflection");
            var lr = go.AddComponent<LakeReflection>();
            if (dn.valleyHeight > 1f) lr.waterLevel = dn.valleyHeight;
        }

        void Awake() => Instance = this;

        void OnDisable()
        {
            Shader.SetGlobalFloat(ReadyId, 0f);
            if (refl) refl.enabled = false;
        }

        void OnDestroy()
        {
            if (rt) { rt.Release(); Destroy(rt); }
            if (Instance == this) Instance = null;
        }

        /// <summary>The camera the player sees through: the enabled one drawn last onto the screen.</summary>
        static Camera Source(Camera skip)
        {
            Camera best = null;
            foreach (var c in Camera.allCameras)
            {
                if (c == skip || c.targetTexture || c.cameraType != CameraType.Game) continue;
                var d = c.GetUniversalAdditionalCameraData();
                if (d && d.renderType == CameraRenderType.Overlay) continue;
                if (!best || c.depth > best.depth) best = c;
            }
            return best;
        }

        void Make()
        {
            var go = new GameObject("Lake reflection camera");
            go.transform.SetParent(transform, false);
            refl = go.AddComponent<Camera>();
            refl.cameraType = CameraType.Reflection;
            refl.depth = -100;   // before the screen's camera, so the water reads this frame's mirror
            refl.clearFlags = CameraClearFlags.Skybox;
            var d = refl.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = false;
            d.requiresColorOption = CameraOverrideOption.Off;
            d.requiresDepthOption = CameraOverrideOption.Off;
            d.antialiasing = AntialiasingMode.None;
        }

        void LateUpdate()
        {
            int q = GameSettings.Quality;
            var src = Source(refl);
            // calm water (Water.shader: smaller ripples, a clearer mirror): a still morning or evening, little wind
            float wind = WeatherSystem.Instance ? WeatherSystem.Instance.Wind : 0.35f;
            var dn = DayNightCycle.Instance;
            float h = dn ? dn.timeOfDay : 12f;
            float stillHour = Mathf.Clamp01(1f - Mathf.Min(Mathf.Abs(h - 6.8f), Mathf.Abs(h - 17.9f)) / 1.6f);
            Shader.SetGlobalFloat(CalmId, Mathf.Clamp01(Mathf.Clamp01((0.6f - wind) / 0.35f) * 0.6f + stillHour * 0.5f));

            if (q == 0 || !src)
            {
                Shader.SetGlobalFloat(ReadyId, 0f);
                if (refl) refl.enabled = false;
                return;
            }
            if (!refl) Make();
            refl.enabled = true;

            float scale = q == 2 ? 0.5f : Application.isMobilePlatform ? 0.3f : 0.35f;
            int w = Mathf.Max(64, (int)(src.pixelWidth * scale)), hgt = Mathf.Max(64, (int)(src.pixelHeight * scale));
            if (!rt || rt.width != w || rt.height != hgt)
            {
                if (rt) { rt.Release(); Destroy(rt); }
                var fmt = SystemInfo.IsFormatSupported(UnityEngine.Experimental.Rendering.GraphicsFormat.B10G11R11_UFloatPack32, UnityEngine.Experimental.Rendering.GraphicsFormatUsage.Render)
                    ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.ARGB32;
                rt = new RenderTexture(w, hgt, 24, fmt) { name = "Lake reflection", useMipMap = false, autoGenerateMips = false };
                rt.Create();
                refl.targetTexture = rt;
                Shader.SetGlobalTexture(TexId, rt);
            }
            if (q != lastQ)
            {
                lastQ = q;
                int mask = ~((1 << 4) | (1 << 5) | (1 << 2));   // not the water, the UI, Ignore Raycast
                if (q < 2) mask &= ~((1 << 9) | (1 << VehicleFactory.VehicleLayer));   // Medium: no people, animals or vehicles
                refl.cullingMask = mask & src.cullingMask;
                var d = refl.GetUniversalAdditionalCameraData();
                d.renderShadows = q == 2;
            }

            // the mirror at the lake's level
            float lvl = waterLevel;
            refl.fieldOfView = src.fieldOfView;
            refl.nearClipPlane = src.nearClipPlane;
            refl.farClipPlane = src.farClipPlane;
            refl.aspect = src.aspect;
            Vector3 p = src.transform.position, f = src.transform.forward, u = src.transform.up;
            refl.transform.SetPositionAndRotation(new Vector3(p.x, 2f * lvl - p.y, p.z),
                Quaternion.LookRotation(new Vector3(f.x, -f.y, f.z), new Vector3(u.x, -u.y, u.z)));
            var mirror = Matrix4x4.identity;
            mirror.m11 = -1f; mirror.m13 = 2f * lvl;
            var view = src.worldToCameraMatrix * mirror;
            refl.worldToCameraMatrix = view;
            // clip everything below the water (an oblique near plane on the water's surface)
            Vector3 cpos = view.MultiplyPoint(new Vector3(0f, lvl + clipOffset, 0f));
            Vector3 cn = view.MultiplyVector(Vector3.up).normalized;
            var plane = new Vector4(cn.x, cn.y, cn.z, -Vector3.Dot(cpos, cn));
            refl.projectionMatrix = src.projectionMatrix;
            var proj = refl.CalculateObliqueMatrix(plane);
            refl.projectionMatrix = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f)) * proj;   // left-right: the winding back to normal
            Shader.SetGlobalFloat(HeightId, lvl);
            Shader.SetGlobalFloat(ReadyId, 1f);
        }
    }
}
