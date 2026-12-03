using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Sun/moon, sky, ambient, fog, building window glow and street lamps over a 24 h cycle.
    /// One directional light acts as sun by day and moon by night (keeps one shadow map).
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        public static DayNightCycle Instance { get; private set; }

        [Range(0, 24)] public float timeOfDay = 17.5f;
        public float minutesPerDay = 24f;
        public bool paused;
        public Light sun;
        /// <summary>The cinema camera (CinemaRunner): the sun's / moon's shadows at least this dark. 0 = off.</summary>
        public static float ShadowMin;
        public Material skyMaterial;
        public Material[] emissiveMaterials;   // atlas materials whose emission glows at night
        public Color emissionColor = new Color(1f, 0.82f, 0.55f);
        public float emissionIntensity = 2.2f;
        public ReflectionProbe lakeProbe;
        public UnityEngine.Rendering.Volume nightVolume;   // night colour grade (exposure, blue tint, stronger bloom)
        public float valleyHeight;                          // lake level: the haze pools around this height
        public float latitude = 29.39f;
        /// <summary>Nainital's real sun (owner, 1 Dec 2026: "pehle main nainital ke hisaab se sun set krdoon?"): where the sun
        /// stands is worked out from the latitude, longitude, Indian time and this day of the year (NOAA's solar position), so
        /// it rises, climbs and sets exactly as over the real lake. 288 = 15 October: after the monsoon, clear skies, sunrise
        /// about 6:15, sunset about 17:45.</summary>
        [Range(1, 365)] public int dayOfYear = 288;
        public float longitude = 79.455f;
        public float utcOffset = 5.5f;

        [System.NonSerialized] public float weatherDim = 1f;   // set by WeatherSystem (overcast)
        [System.NonSerialized] public float flash;             // lightning
        public float NightFactor { get; private set; }
        public float SunElevation { get; private set; }

        static readonly int SunDirId = Shader.PropertyToID("_SunDir");
        static readonly int MoonDirId = Shader.PropertyToID("_MoonDir");
        static readonly int NightId = Shader.PropertyToID("_NightFactor");
        static float interiorDim;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        float probeTimer;
        float lastProbeNight = -1f;
        float probeReadyTimer = -1f;
        static readonly int ProbeReadyId = Shader.PropertyToID("_LakeProbeReady");

        void Awake() => Instance = this;

        static readonly int HourP1Id = Shader.PropertyToID("_NtHourP1"), GameMinutesId = Shader.PropertyToID("_NtGameMinutes");
        float gameMinutes, lastHourForMinutes = -1f;
        void OnEnable() => Shader.SetGlobalFloat(ProbeReadyId, 0f);
        void OnDisable() => Shader.SetGlobalFloat(ProbeReadyId, 0f);

        public void ToggleDayNight()
        {
            timeOfDay = NightFactor > 0.5f ? 9.5f : 20.5f;
            lastProbeNight = -1f;
            GameEvents.ShowToast(NightFactor > 0.5f ? "Subah ho gayi" : "Raat ho gayi - Mall Road ki lights dekho!", 2f);
        }

        void Update()
        {
            if (GameInput.NightTogglePressed && !GameInput.UiBlocking) ToggleDayNight();
            if (!paused) timeOfDay = Mathf.Repeat(timeOfDay + Time.deltaTime * 24f / (minutesPerDay * 60f), 24f);
            Apply();
        }

        void OnValidate() { if (sun) Apply(); }

        Vector3 lastLightFrom = Vector3.zero;
        bool lastUseMoon;

        /// <summary>NOAA's solar position for (latitude, longitude, utcOffset, dayOfYear) at local `hour`: the unit vector
        /// from the ground to the sun (x east, y up, z north) and its elevation in degrees.</summary>
        public Vector3 SunDirection(float hour, out float elevation)
        {
            const float D = Mathf.Deg2Rad;
            float g = 2f * Mathf.PI / 365f * (dayOfYear - 1 + (hour - 12f) / 24f);
            float eqTime = 229.18f * (0.000075f + 0.001868f * Mathf.Cos(g) - 0.032077f * Mathf.Sin(g) - 0.014615f * Mathf.Cos(2 * g) - 0.040849f * Mathf.Sin(2 * g));
            float decl = 0.006918f - 0.399912f * Mathf.Cos(g) + 0.070257f * Mathf.Sin(g) - 0.006758f * Mathf.Cos(2 * g) + 0.000907f * Mathf.Sin(2 * g)
                       - 0.002697f * Mathf.Cos(3 * g) + 0.00148f * Mathf.Sin(3 * g);
            float tst = hour * 60f + eqTime + 4f * longitude - 60f * utcOffset;   // true solar time, minutes
            float ha = (tst / 4f - 180f) * D;                                     // hour angle
            float lat = latitude * D;
            float cosZ = Mathf.Sin(lat) * Mathf.Sin(decl) + Mathf.Cos(lat) * Mathf.Cos(decl) * Mathf.Cos(ha);
            float el = Mathf.Asin(Mathf.Clamp(cosZ, -1f, 1f));
            // azimuth from the north, clockwise
            float az = Mathf.Atan2(Mathf.Sin(ha), Mathf.Cos(ha) * Mathf.Sin(lat) - Mathf.Tan(decl) * Mathf.Cos(lat)) + Mathf.PI;
            elevation = el / D;
            return new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
        }

        /// <summary>Sunrise / sunset (local hours) for this day: when the sun's centre crosses -0.83 degrees.</summary>
        public void SunTimes(out float rise, out float set)
        {
            rise = 6f; set = 18f;
            float prev = 0f;
            for (float h = 3f; h <= 21f; h += 1f / 60f)
            {
                SunDirection(h, out float e);
                if (h > 3f && prev < -0.83f && e >= -0.83f) rise = h;
                if (h > 3f && prev >= -0.83f && e < -0.83f) set = h;
                prev = e;
            }
        }

        public void Apply()
        {
            // the real sun over Nainital at this hour and day (x = east, z = north); sunDir points from the ground to the sun
            Vector3 sunDir = SunDirection(timeOfDay, out float elev);
            Vector3 moonDir = Quaternion.Euler(0, 20f + Mathf.Lerp(-90f, 90f, Mathf.Repeat((timeOfDay - 18.5f) / 12f, 1f)), 0) *
                              Quaternion.Euler(-Mathf.Sin(Mathf.Repeat((timeOfDay - 18.5f) / 12f, 1f) * Mathf.PI) * 55f, 0, 0) * Vector3.forward;
            SunElevation = elev;

            float day = Mathf.Clamp01((elev + 4f) / 14f);           // 0 at night, 1 when sun > 10 deg
            float golden = Mathf.Clamp01(1f - Mathf.Abs(elev - 4f) / 14f) * (elev > -6f ? 1f : 0f);
            NightFactor = 1f - Mathf.Clamp01((elev + 6f) / 10f);

            if (sun)
            {
                bool useMoon = elev < -2f;
                Vector3 lightFrom = useMoon ? moonDir : sunDir;
                if (lightFrom.y < 0.08f) lightFrom.y = 0.08f;
                // the light turns in steps of 0.2 degrees, not a little every frame: a shadow map redrawn from a slightly
                // new angle each frame makes every shadow edge crawl and flicker (user, 2026-11-12)
                // (the first time always: Vector3.Angle with the zero vector is 0, so a game started by day kept the scene's
                // sun - 30 degrees up in the north-east - all day, Mall Road in the hill's shade; found 27 Nov 2026)
                if (lastLightFrom == Vector3.zero || useMoon != lastUseMoon || Vector3.Angle(lastLightFrom, lightFrom) > 0.2f)
                {
                    lastLightFrom = lightFrom;
                    lastUseMoon = useMoon;
                    sun.transform.rotation = Quaternion.LookRotation(-lightFrom.normalized, Vector3.up);
                }
                Color sunCol = Color.Lerp(new Color(1f, 0.55f, 0.3f), new Color(1f, 0.96f, 0.88f), Mathf.Clamp01(elev / 25f));
                Color moonCol = new Color(0.5f, 0.58f, 0.85f);
                float fade = Mathf.Clamp01(Mathf.Abs(elev + 2f) / 4f);  // dip to 0 while swapping sun <-> moon
                sun.color = useMoon ? moonCol : sunCol;
                // the moon a little stronger than before (0.07: away from a lamp a street was black - owner, 21 Nov 2026: "raat ki
                // overall lighting... bahut area blackout ya dimmed hain")
                sun.intensity = (useMoon ? 0.27f : Mathf.Lerp(0.3f, 1.8f, day)) * fade * weatherDim + flash * 3f;   // a mountain sun, with less ambient below
                float oc = WeatherSystem.Instance ? WeatherSystem.Instance.Overcast : 0f;
                sun.color = Color.Lerp(sun.color, new Color(0.8f, 0.82f, 0.85f), oc);   // what gets through cloud is grey
                if (flash > 0f) sun.color = Color.Lerp(sun.color, new Color(0.8f, 0.85f, 1f), flash);
                // skylight still fills the shade (0.85 left shaded streets near black); under cloud no hard shadow at all
                sun.shadowStrength = Mathf.Max(ShadowMin, Mathf.Lerp(useMoon ? 0.55f : 0.72f, 0.08f, oc));
            }

            // (3 Dec 2026, owner: "dark jyada hora hai game me..ek base hlka sa light nhi dektte poore game me?" - night
            // ambient x1.6, moon 0.2 -> 0.27, night haze a lighter navy, night grade +0.25 exposure, sky floor a deeper blue)
            // Ambient (trilight): at night a moonlit blue - the lamps, windows and headlights still carry the town, but a street
            // between two lamps, a lane without one, the wall of a house read in the moonlight instead of going black (the
            // old 0.016 / 0.01 / 0.004: owner, 21 Nov 2026: "abhi bhi bahut area balckout ya dimmed hain")
            // daylight ambient lowered (15 Nov, photoreal pass): a strong flat fill took the shape out of every wall and slope
            // (at 0.46 / 0.38 / 0.16 the streets in shade went near black: skylight still lights a shaded street well)
            Color skyDay = new Color(0.52f, 0.62f, 0.78f), skyNight = new Color(0.11f, 0.13f, 0.19f), skyGold = new Color(0.75f, 0.5f, 0.4f);
            Color eqDay = new Color(0.45f, 0.47f, 0.45f), eqNight = new Color(0.075f, 0.088f, 0.125f);
            Color grDay = new Color(0.20f, 0.21f, 0.16f), grNight = new Color(0.03f, 0.032f, 0.042f);
            if (nightVolume) nightVolume.weight = Mathf.SmoothStep(0f, 1f, NightFactor);
            ProbeLighting.Blend(NightFactor);   // the baked bounce: day -> night (Editor/ProbeGI.cs; no-op without APV)
            // overcast (rain, fog, cloud: WeatherSystem.Overcast): the sun's share comes back as an even grey light from the
            // whole sky - flat, shadowless, a little dimmer, no blue in it (owner, 23 Nov 2026: "baarish me bhi dhoop hai hlki")
            float overcast = WeatherSystem.Instance ? WeatherSystem.Instance.Overcast : 0f;
            float wFog = WeatherSystem.Instance ? WeatherSystem.Instance.Fog : 0f;
            float wRain = WeatherSystem.Instance ? WeatherSystem.Instance.Rain : 0f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(Color.Lerp(skyNight, skyDay, day), skyGold, golden * 0.5f), new Color(0.6f, 0.62f, 0.65f) * Mathf.Lerp(0.12f, 1f, day), overcast);
            RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(eqNight, eqDay, day), new Color(0.5f, 0.51f, 0.52f) * Mathf.Lerp(0.1f, 1f, day), overcast);
            RenderSettings.ambientGroundColor = Color.Lerp(Color.Lerp(grNight, grDay, day), new Color(0.22f, 0.22f, 0.21f) * Mathf.Lerp(0.1f, 1f, day), overcast);
            // inside a building (InteriorZone): the sky's light does not come through the walls - a room's dim ambient, the
            // same by day and night; its own lamps light it (owner, 23 Nov 2026, the game parlour)
            interiorDim = Mathf.MoveTowards(interiorDim, InteriorZone.CameraInside ? 1f : 0f, Time.unscaledDeltaTime * 2.5f);
            if (interiorDim > 0f)
            {
                float k = Mathf.Lerp(1f, 0.16f, interiorDim);
                RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor * k, new Color(0.05f, 0.05f, 0.06f), interiorDim * 0.5f);
                RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor * k, new Color(0.045f, 0.045f, 0.05f), interiorDim * 0.5f);
                RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor * k, new Color(0.03f, 0.03f, 0.035f), interiorDim * 0.5f);
            }

            // Fog: valley haze by day, dark blue at night; in weather a grey wall
            Color fogDay = new Color(0.68f, 0.75f, 0.82f), fogNight = new Color(0.02f, 0.025f, 0.04f), fogGold = new Color(0.85f, 0.62f, 0.48f);
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(Color.Lerp(fogNight, fogDay, day), fogGold, golden * 0.6f), new Color(0.6f, 0.62f, 0.64f) * Mathf.Lerp(0.1f, 1f, day), Mathf.Max(overcast * 0.8f, wFog));
            // the sky in it: grey under cloud, the fog's colour all over in a fog (Sky.shader, AtmosphereFog.shader)
            Shader.SetGlobalFloat("_Overcast", overcast);
            Shader.SetGlobalFloat("_SkyFog", Mathf.Clamp01(wFog * 0.9f));

            // aerial-perspective haze for the full-screen atmosphere pass
            // the golden hour's haze on the hills a cool mauve-blue (the photos' dark ridges against an orange sky), the orange
            // only towards the sun (_SunHazeColor)
            Color hz = Color.Lerp(Color.Lerp(new Color(0.026f, 0.034f, 0.058f), new Color(0.60f, 0.70f, 0.85f), day), new Color(0.5f, 0.46f, 0.56f), golden * 0.6f);   // night: the ridges stand out against a moonlit haze
            hz = Color.Lerp(hz, new Color(0.62f, 0.65f, 0.68f) * Mathf.Lerp(0.15f, 1f, day), wFog * 0.7f);
            bool moonUp = elev < -2f;
            Color scatter = moonUp ? new Color(0.02f, 0.025f, 0.04f)
                                   : Color.Lerp(new Color(1f, 0.58f, 0.32f), new Color(1f, 0.95f, 0.86f), Mathf.Clamp01(elev / 30f)) * 1.1f;
            Shader.SetGlobalColor("_HazeColor", hz);
            Shader.SetGlobalColor("_SunHazeColor", Color.Lerp(scatter, hz, wFog * 0.6f));
            Shader.SetGlobalVector("_HazeLightDir", moonUp ? moonDir : sunDir);
            // far ridges fade to blue-grey like the photos; lighter than the old 0.00072, which milked out the town across the lake
            Shader.SetGlobalFloat("_HazeDensity", 0.00046f * (1f + wFog * 15f + wRain * 3.5f));
            Shader.SetGlobalFloat("_HazeBase", valleyHeight - 30f);
            Shader.SetGlobalFloat("_HazeFalloff", Mathf.Lerp(0.0045f, 0.0022f, wFog));
            Shader.SetGlobalFloat("_HazeMax", Mathf.Lerp(0.74f, 0.97f, wFog));
            // the golden hour's sky is not hazed over (it went brown: owner's sunset photos are a clear orange)
            Shader.SetGlobalFloat("_HazeSkyGold", Mathf.Clamp01(1f - Mathf.Abs(elev - 1f) / 15f) * (1f - overcast) * (1f - wFog));

            Shader.SetGlobalVector(SunDirId, sunDir);
            Shader.SetGlobalVector(MoonDirId, moonDir);
            Shader.SetGlobalFloat(NightId, NightFactor);
            // windows on/off and shop shutters (Shaders/NainitalRooms.hlsl): only in play, the editor keeps all lit and open
            if (Application.isPlaying)
            {
                if (lastHourForMinutes < 0f) lastHourForMinutes = timeOfDay;
                float dh = Mathf.Repeat(timeOfDay - lastHourForMinutes, 24f);
                if (dh < 6f) gameMinutes += dh * 60f;
                lastHourForMinutes = timeOfDay;
                Shader.SetGlobalFloat(HourP1Id, timeOfDay + 1f);
                Shader.SetGlobalFloat(GameMinutesId, gameMinutes);
            }
            else Shader.SetGlobalFloat(HourP1Id, 0f);
            if (skyMaterial)
            {
                skyMaterial.SetVector(SunDirId, sunDir);
                skyMaterial.SetVector(MoonDirId, moonDir);
                skyMaterial.SetFloat(NightId, NightFactor);
            }

            if (emissiveMaterials != null)
            {
                float glow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((NightFactor - 0.15f) / 0.6f));
                // Never exactly black: URP strips the _EMISSION keyword from materials whose emission is black.
                Color e = emissionColor * Mathf.Max(emissionIntensity * glow, 0.002f);
                foreach (var m in emissiveMaterials)
                {
                    if (!m) continue;
                    m.EnableKeyword("_EMISSION");
                    m.SetColor(EmissionId, e);
                }
            }

            // Re-render the lake reflection when the lighting changed noticeably.
            if (lakeProbe && Application.isPlaying)
            {
                probeTimer -= Time.deltaTime;
                if (probeTimer <= 0f && Mathf.Abs(NightFactor - lastProbeNight) > 0.04f || lastProbeNight < 0f)
                {
                    lakeProbe.RenderProbe();
                    lastProbeNight = NightFactor;
                    probeTimer = 3f;
                    if (probeReadyTimer < 0f) probeReadyTimer = 0.6f;
                }
                if (probeReadyTimer > 0f)
                {
                    probeReadyTimer -= Time.deltaTime;
                    if (probeReadyTimer <= 0f) Shader.SetGlobalFloat(ProbeReadyId, 1f);
                }
            }
        }
    }
}
