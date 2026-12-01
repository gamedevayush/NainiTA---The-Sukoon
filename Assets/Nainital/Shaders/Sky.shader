// Day/night skybox: gradient sky blended into the fog colour at the horizon, sun, moon, twinkling stars.
Shader "Nainital/Sky"
{
    Properties
    {
        _ZenithDay ("Zenith Day", Color) = (0.30, 0.46, 0.68, 1)
        _HorizonDay ("Horizon Day", Color) = (0.76, 0.81, 0.86, 1)
        _ZenithNight ("Zenith Night", Color) = (0.005, 0.01, 0.03, 1)
        _HorizonNight ("Horizon Night", Color) = (0.03, 0.05, 0.10, 1)
        _SunsetColor ("Sunset Color", Color) = (1.0, 0.45, 0.20, 1)
        _SunDir ("Sun Dir", Vector) = (0, 0.5, 0.8, 0)
        _MoonDir ("Moon Dir", Vector) = (0, 0.5, -0.8, 0)
        _NightFactor ("Night", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half4 _ZenithDay, _HorizonDay, _ZenithNight, _HorizonNight, _SunsetColor;
            float4 _SunDir, _MoonDir;
            float _NightFactor;
            float _CloudCover;   // global, 0 = few clouds, 1 = overcast (WeatherSystem); unset = 0
            float _Overcast;     // global (DayNightCycle, from WeatherSystem.Overcast): 1 = a grey sheet, no sun disc
            float _SkyFog;       // global: in a fog the whole sky is the fog's colour, not only its horizon
            float _AltoCover;    // global (WeatherSystem): 0 none .. 1 a full "mackerel sky" of small puffs in rows (altocumulus)
            float _CloudDrama;   // global (WeatherSystem): 0 soft white cumulus .. 1 heavy dark monsoon cloud with bright edges

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float Hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float Hash12(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise2(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash12(i), Hash12(i + float2(1, 0)), f.x), lerp(Hash12(i + float2(0, 1)), Hash12(i + float2(1, 1)), f.x), f.y);
            }
            float2 Hash22(float2 p)
            {
                float3 a = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                a += dot(a, a.yzx + 33.33);
                return frac((a.xx + a.yz) * a.zy);
            }
            // distance to the nearest of a jittered grid of points: round cells, the puffs of an altocumulus
            float Worley(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float m = 1.0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 o = float2(x, y);
                        float2 r = o + Hash22(i + o) * 0.85 - f;
                        m = min(m, dot(r, r));
                    }
                return sqrt(m);
            }
            float Fbm2(float2 p)
            {
                float s = 0, a = 0.5;
                for (int k = 0; k < 5; k++) { s += Noise2(p) * a; p = p * 2.03 + 17.1; a *= 0.5; }
                return s;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 sun = normalize(_SunDir.xyz);
                float3 moon = normalize(_MoonDir.xyz);
                float day = 1.0 - _NightFactor;
                float up = saturate(d.y);
                float hb = pow(1.0 - up, 4.0);

                float3 dayCol = lerp(_ZenithDay.rgb, _HorizonDay.rgb, hb);
                float3 nightCol = lerp(_ZenithNight.rgb, _HorizonNight.rgb, hb) * 0.22;   // a real mountain night
                float3 col = lerp(nightCol, dayCol, day);

                // blue hour and night (owner, 1 Dec 2026, night photos of the Mall and the lake: after sunset the sky stays a
                // deep blue, violet low down; later an indigo night, never black - the moon and the town's lights against it)
                float sunElB = asin(clamp(sun.y, -1.0, 1.0)) * 57.2958;
                float clearB = (1.0 - saturate(_Overcast * 1.1)) * (1.0 - saturate(_SkyFog));
                float blueHour = saturate(1.0 - abs(sunElB + 6.5) / 7.0);   // the sun -13.5 .. +0.5 degrees
                float3 bh = lerp(float3(0.05, 0.09, 0.27), float3(0.22, 0.2, 0.42), hb);
                col = lerp(col, bh, blueHour * clearB * 0.85);
                col = max(col, lerp(float3(0.006, 0.012, 0.034), float3(0.014, 0.02, 0.045), hb) * _NightFactor * (0.4 + 0.6 * clearB));

                // sunset / sunrise glow towards the sun
                float sunLow = saturate(1.0 - abs(sun.y) * 3.5);
                float towardC = dot(normalize(float3(d.x, 0, d.z) + 1e-5), normalize(float3(sun.x, 0, sun.z) + 1e-5)) * 0.5 + 0.5;
                float toward = pow(saturate(towardC), 5.0);
                col += _SunsetColor.rgb * sunLow * toward * hb * 1.3;

                // match the distance fog at the horizon so far hills melt into the sky
                col = lerp(col, unity_FogColor.rgb, saturate(hb * 0.75 - 0.05));

                // golden hour and twilight (owner, 1 Dec 2026, photos of Nainital: orange sunrise / sunset, the orange band
                // over the hills after the sun has gone): around the sun's setting (-14..+16 degrees) a band of orange low over
                // the horizon, gold above it on the sun's side, a pink-violet belt on the far side
                float sunEl = asin(clamp(sun.y, -1.0, 1.0)) * 57.2958;
                float clearSky = (1.0 - saturate(_Overcast * 1.1)) * (1.0 - saturate(_SkyFog));
                float glowAmt = saturate(1.0 - abs(sunEl - 1.0) / 15.0) * clearSky;
                float band = pow(1.0 - up, 3.0);
                float3 glowCol = lerp(float3(1.0, 0.30, 0.06), float3(1.0, 0.66, 0.30), saturate(up * 3.5 + saturate(sunEl / 20.0)));
                // kept below 1: brighter oranges go yellow in the tone mapping
                col = lerp(col, glowCol * (0.42 + 0.5 * towardC), glowAmt * band * pow(saturate(towardC), 1.3) * 0.95);
                col += float3(0.22, 0.08, 0.16) * glowAmt * band * (1.0 - towardC) * 0.6;

                // sun disc + halo
                float sd = dot(d, sun);
                float sunVis = saturate(sun.y * 8.0 + 0.6) * day * (1.0 - saturate(_Overcast * 1.2));   // behind the cloud
                col += float3(1.0, 0.9, 0.72) * (smoothstep(0.99955, 0.99975, sd) * 18.0 + pow(saturate(sd), 400.0) * 1.2) * sunVis;

                // moon disc + glow
                float md = dot(d, moon);
                col += float3(0.85, 0.9, 1.0) * smoothstep(0.99935, 0.9996, md) * 2.2 * _NightFactor;
                col += float3(0.25, 0.3, 0.45) * pow(saturate(md), 80.0) * 0.35 * _NightFactor;

                // how clouds are lit: white by day; gold on the sun's side and orange below in the golden hour; after the
                // sun has set their undersides still glow orange-pink over a darkening sky (the photos' sunsets)
                float fwd = pow(saturate(dot(d, sun) * 0.5 + 0.5), 3.0);
                float gold = saturate(1.0 - abs(sunEl - 3.0) / 17.0) * clearSky;
                float under = saturate((5.0 - sunEl) / 7.0) * saturate((sunEl + 9.0) / 6.0) * clearSky;
                float3 goldLit = lerp(float3(1.0, 0.42, 0.14), float3(1.0, 0.78, 0.45), fwd);
                float3 litCol = lerp(float3(1.0, 0.98, 0.95), goldLit * 1.2, gold * 0.85);
                float3 cloudNight = float3(0.008, 0.009, 0.013) + float3(0.04, 0.045, 0.06) * pow(saturate(md), 20.0);
                float3 glowUnder = float3(1.0, 0.38, 0.16) * (0.35 + 0.9 * fwd);

                if (d.y > 0.0)
                {
                    // the "mackerel sky": a high sheet of small round puffs in rough rows, in patches (altocumulus)
                    float alto = saturate(_AltoCover);
                    if (alto > 0.001)
                    {
                        float2 ap = d.xz / (d.y + 0.06) * 3.2 + float2(_Time.y * 0.004, _Time.y * 0.0015);
                        // rough rows of puffs, bent and broken up by noise; their sizes vary; fluffy edges; in patches over part
                        // of the sky (not polka dots everywhere)
                        float2 warp = float2(Fbm2(ap * 0.7), Fbm2(ap * 0.7 + 5.2)) - 0.5;
                        float2 q = float2(ap.x * 1.7 + sin(ap.y * 1.3) * 0.8, ap.y * 3.6) + warp * 2.4;
                        float sizeN = Noise2(ap * 1.3 + 2.1);
                        float cellD = Worley(q);
                        float puff = 1.0 - smoothstep(0.08 + 0.22 * sizeN, 0.5 + 0.2 * sizeN, cellD);
                        puff *= saturate(Fbm2(q * 1.9 + 3.3) * 1.8 - 0.35);
                        float patchA = smoothstep(0.64 - alto * 0.32, 0.74 - alto * 0.32, Fbm2(ap * 0.16 + 7.3));
                        float a = puff * patchA * saturate(d.y * 7.0) * saturate(1.0 - d.y * 0.55) * 0.85;
                        float3 aDay = lerp(float3(0.62, 0.66, 0.74), litCol * 1.02, saturate(puff * 1.3 - 0.15));   // blue-grey hollows, lit tops
                        float3 aCol = lerp(cloudNight, aDay, day);
                        aCol = lerp(aCol, glowUnder * lerp(0.6, 1.1, puff), under * (1.0 - day * 0.6));
                        col = lerp(col, aCol, a * 0.9);
                    }

                    // drifting cumulus clouds (projected on a dome above the valley)
                    float2 cp = d.xz / (d.y + 0.12) * 1.6 + float2(_Time.y * 0.012, _Time.y * 0.004);
                    float c = Fbm2(cp);
                    float drama = saturate(_CloudDrama);
                    float cc = _CloudCover > 0.001 ? _CloudCover : 0.35;
                    cc = saturate(cc + drama * 0.25);
                    float cover = smoothstep(lerp(0.56, 0.22, cc), lerp(0.86, 0.5, cc), c) * saturate(d.y * 5.0);
                    float shade = saturate(Fbm2(cp + 0.35) * 1.4 - 0.2);
                    float3 cloudDay = lerp(litCol * 0.65, litCol, shade);
                    // monsoon drama: dark slate bodies, the thin edges lit silver (gold near the sun): the "silver lining"
                    float edge = saturate(1.0 - cover * 1.6) * cover * 4.0;
                    float3 slate = lerp(float3(0.1, 0.12, 0.17), float3(0.24, 0.27, 0.34), shade);
                    cloudDay = lerp(cloudDay, slate + litCol * edge * (0.25 + 1.3 * fwd), drama);
                    float3 cloudCol = lerp(cloudNight, cloudDay, day) * lerp(1.0, 0.5, saturate(cc - 0.55) * 2.2);
                    cloudCol = lerp(cloudCol, glowUnder * lerp(0.45, 1.0, shade) * (1.0 - drama * 0.5), under * (1.0 - day * 0.55));
                    col = lerp(col, cloudCol, cover * 0.9);
                }

                // stars
                float3 sp = d * 260.0;
                float3 cell = floor(sp);
                float r = Hash13(cell);
                float3 f = frac(sp) - 0.5;
                float star = step(0.9965, r) * smoothstep(0.32, 0.0, length(f));
                float tw = 0.55 + 0.45 * sin(_Time.y * (1.5 + r * 7.0) + r * 60.0);
                col += star * tw * saturate(d.y * 4.0) * _NightFactor * 1.6;

                // overcast (owner, 23 Nov 2026: "baarish me bhi dhoop hai..mausam grey hojaata hai"): the blue goes, a grey
                // sheet a little darker overhead than at the horizon, the cloud's texture faintly through it
                float lum = dot(col, float3(0.3, 0.59, 0.11));
                float3 sheet = lerp(float3(0.52, 0.54, 0.57), float3(0.66, 0.68, 0.7), hb) * lerp(0.05, 1.0, day) * (0.85 + lum * 0.3);
                col = lerp(col, sheet, saturate(_Overcast));

                // below the horizon: valley haze; in a fog the whole sky ("fog sirf pahaad tk hai..skybox react nhi krrha")
                col = lerp(col, unity_FogColor.rgb, saturate(-d.y * 6.0));
                col = lerp(col, unity_FogColor.rgb, saturate(_SkyFog));
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
