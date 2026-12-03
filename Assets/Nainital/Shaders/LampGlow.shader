// Street-lamp glow at night (user, 2026-11-11: "lights nahi hai game me, saare roads me, popular places tak lights"):
// a soft halo round every bulb (a camera-facing billboard) and a warm pool of light on the road beneath it, added on
// top of the scene. Cheap on a phone: one batched mesh per area, no real lights. _NtLampGlow (set by LampManager from
// the time of day) fades it all in at dusk and out at dawn.
//   vertex position: halo centre (billboards) or the pool corner (pools); uv: 0..1 across the quad;
//   uv2.x: halo half-size in metres (0 = a pool lying on the ground); colour: tint, alpha = strength.
Shader "Nainital/LampGlow"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "LampGlow"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Blend One One
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _NtLampGlow;
            float _NtLampFog;   // 0 a clear night .. 1 fog / rain (LampManager): how far the glow spreads round a bulb
            float _NtHourP1;    // DayNightCycle: hour + 1 (0 in the editor: every window lit)

            // Far lights (owner, 3 Dec 2026, night photos from Naina / Cheena Peak: "door se lights bnd hojaati hai... vo hi
            // lights kuch lightest form me dikhe"): a bulb 1-2 km off is far smaller than a pixel, so the halo quad fell
            // between pixels and the town went dark from the peaks. Each halo keeps at least FarDotPx pixels of radius; once
            // it is that small it turns into a soft point whose strength follows how much it shrank (never below FarDotMin),
            // so the town reads as the photos' glitter of warm points without the near lamps changing.
            #define FarDotPx 1.35
            // and its own little bloom (owner, 3 Dec 2026: "in points ki bloom bhda do... ditto ref images"): a bulb's or a
            // window's far point sits in a soft glow FarGlowR times as wide (the photos' glow round every light); not the
            // fairy-light LEDs (tens of thousands: overdraw on a phone)
            #define FarGlowR 3.2
            #define FarGlowAmt 0.11
            #define FarDotGain 1.7   // the haze pass after this one takes much of a far point (fogged as the hill behind it)
            // The same share of windows lit by the hour as NainitalRooms.hlsl (NtLitShare), for the far house lights
            float LitShare(float hr)
            {
                if (hr >= 17.0 && hr < 22.5) return 0.8;
                if (hr >= 22.5 || hr < 0.5) return 0.5;
                if (hr < 5.0) return 0.14;
                if (hr < 7.5) return 0.4;
                return 0.65;
            }

            struct Attributes { float3 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 pos : SV_POSITION; half4 col : COLOR; float2 uv : TEXCOORD0; half halo : TEXCOORD1; half fog : TEXCOORD2; float3 ws : TEXCOORD3; half far : TEXCOORD4; half glowS : TEXCOORD5; };

            float Hash1(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float VNoise1(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash1(i), Hash1(i + float2(1, 0)), f.x), lerp(Hash1(i + float2(0, 1)), Hash1(i + float2(1, 1)), f.x), f.y);
            }

            Varyings Vert(Attributes i)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(i.pos);
                float size = i.uv2.x;
                o.ws = ws;
                o.far = 0;
                o.glowS = 1;
                if (size < 0)   // lake streak (user, 2026-11-14 night photos): a long thin band lying on the water from below
                {               // the light towards the camera, like a lamp's reflection broken up by ripples
                    float h = -size, wid = i.uv2.y;   // h: the light's height above the water
                    float2 d = _WorldSpaceCameraPos.xz - ws.xz;
                    float dl = max(length(d), 0.01);
                    d /= dl;
                    // a reflection only stretches into a long streak when it is seen at a low angle across the water;
                    // from high above (a drone, the Scene view) it is just a short smudge under the light
                    float camH = max(_WorldSpaceCameraPos.y - ws.y, 0.3);
                    float elev = camH / dl;
                    float grazing = saturate(1.0 - elev * 2.5);
                    // the mirror point of the light lies dl*c/(c+h) from the camera; ripples spread the glitter on both
                    // sides of it, so the streak runs from the shore well past that point towards the viewer (a fixed
                    // 16-48 m streak was a dot from across the lake, 15 Nov)
                    float spec = dl * camH / (camH + h);
                    float len = clamp((dl - spec) * 1.5, 4.0, dl * 0.85) * lerp(0.35, 1.0, grazing);
                    wid *= lerp(0.6, 1.0, grazing) * (1.0 + dl / 120.0);   // keeps a visible width from far away
                    i.col.a *= grazing;
                    // the widened streaks of a whole shore ran together into one white band seen from Naina Peak (3 Dec
                    // 2026): from far off a streak keeps its width but not its strength
                    i.col.a *= 1.0 / (1.0 + max(dl - 400.0, 0.0) / 250.0);
                    float2 side = float2(-d.y, d.x);
                    ws.xz += side * (i.uv.x * 2 - 1) * wid + d * (i.uv.y * 1.1 - 0.1) * len;
                    o.ws = ws;
                    o.pos = TransformWorldToHClip(ws);
                    o.halo = 2;
                }
                else if (size > 0)   // billboard: spread the corners in view space round the bulb
                {
                    float3 vs = TransformWorldToView(ws);
                    float dist = max(-vs.z, 0.1);
                    // shrink it close up (22 Nov 2026: a lamp 6-8 m away showed a halo like a full moon); full size from ~25 m
                    size *= lerp(0.4, 1.0, saturate((dist - 3.0) / 22.0));
                    // far: at least FarDotPx pixels across, dimmed by how much it was blown up (see FarDotPx above)
                    // metres per pixel out there (abs: a flipped projection - a render texture on D3D - has _m11 < 0, and
                    // the floor never came in: 3 Dec 2026)
                    float px = dist * 2.0 / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                    float minHalf = px * FarDotPx;
                    if (size < minHalf)
                    {
                        o.far = saturate(minHalf / size - 1.0);
                        // a big bulb or a window keeps its point; the fairy-light LEDs (5 cm, 11 cm apart) fade as their
                        // light really does, by area: some 27 of them fall in one far pixel, and summed they drew the Mall
                        // as one white band (3 Dec 2026)
                        float law = lerp(1.6, 0.6, saturate((i.uv2.x - 0.05) / 0.25));
                        i.col.a *= pow(size / minHalf, law) * lerp(1.0, FarDotGain, o.far);
                        size = minHalf;
                        // the glow round a bulb or a window (not an LED): the quad grows, the core stays minHalf wide
                        o.glowS = 1.0 + (FarGlowR - 1.0) * saturate((i.uv2.x - 0.05) / 0.25) * o.far;
                        size *= o.glowS;
                    }
                    // a house's window light (uv2.y = the distance it starts at): only far off, where the real lit windows
                    // are too small to read, and only as many as the hour keeps lit
                    if (i.uv2.y > 0)
                    {
                        i.col.a *= smoothstep(i.uv2.y, i.uv2.y * 1.6, dist);
                        if (_NtHourP1 > 0.5 && Hash1(ws.xz * 0.731 + ws.y) > LitShare(_NtHourP1 - 1.0)) i.col.a = 0;
                        if (i.col.a <= 0) size = 0;   // nothing to draw: a quad of no area
                    }
                    vs.xy += (i.uv * 2 - 1) * size;
                    vs.z += size * 0.5;   // a little towards the camera, so the lamp head does not cut it
                    o.pos = TransformWViewToHClip(vs);
                }
                else o.pos = TransformWorldToHClip(ws);
                o.col = i.col;
                // a long way through the air takes the blue out of a light: far points lean warm, as in the photos
                o.col.rgb *= lerp(float3(1, 1, 1), float3(1.15, 0.88, 0.56), o.far);   // (1.1, 0.96, 0.78) read cream-white after the tonemap
                if (size > 0 && i.uv2.y <= 0)   // (owner, 23 Nov: "tube lights / neon ka flicker") ~3% of the lights stutter in bursts
                {
                    float id = Hash1(floor(ws.xz * 2.0) + floor(ws.y * 2.0) * 0.37);
                    if (id < 0.03)
                    {
                        float t = _Time.y;
                        float burst = step(0.62, VNoise1(float2(t * 0.3, id * 977.0)));
                        float blink = step(0.4, VNoise1(float2(t * 11.0, id * 531.0)));
                        o.col.a *= lerp(1.0, 0.08 + 0.92 * blink, burst);
                    }
                }
                o.uv = i.uv;
                if (size >= 0) o.halo = size > 0 ? 1 : 0;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (i.halo > 1.5)   // lake streak
                {
                    float across = abs(i.uv.x * 2 - 1);
                    half core = pow(saturate(1 - across), 2.5);
                    half along = smoothstep(0.08, 0.16, i.uv.y) * pow(saturate(1 - i.uv.y), 1.2);   // bright from the shore, fading out
                    // ripples: bright dashes along the streak that drift and flicker
                    float t = _Time.y;
                    float2 p = i.ws.xz;
                    half rip = VNoise1(float2(p.x * 1.7 + t * 0.3, p.y * 1.7 - t * 0.5)) * VNoise1(float2(p.y * 3.1 + t * 0.8, p.x * 2.3));
                    rip = saturate(rip * 2.6 - 0.15);
                    half3 cs = i.col.rgb * (core * along * (0.35 + 1.4 * rip) * i.col.a * _NtLampGlow);
                    cs = MixFogColor(cs, half3(0, 0, 0), i.fog);
                    return half4(cs, 0);
                }
                float d = length(i.uv * 2 - 1);
                half f = saturate(1 - d);
                // a bulb (owner, 2 Dec 2026: the halos read as big balls beside the lamps): a small hot core and, on a clear
                // night, only a faint ring of glow; in fog or rain the glow opens out round it
                half fogW = (half)saturate(_NtLampFog);
                half a = i.halo > 0.5 ? (pow(f, 14) * 1.6 + pow(f, 4) * lerp(0.1h, 0.55h, fogW)) * 0.55h : f * f * (3 - 2 * f) * 0.85;
                // a far point: a soft dot filling its couple of pixels (the bulb's tight core would miss them)
                if (i.far > 0)
                {
                    float rr = d * i.glowS;   // in core radii
                    half glowFrac = (half)saturate((i.glowS - 1.0) / (FarGlowR - 1.0));
                    half farA = exp(-rr * rr * 3.0) * 0.8 + FarGlowAmt * glowFrac * exp(-rr * rr * 0.3) * saturate(1 - d * d);
                    a = lerp(a, farA, i.far);
                }
                half3 c = i.col.rgb * (a * i.col.a * _NtLampGlow);
                // far lamps sink into the haze, a far point only half way (a town 2 km off still glitters on a clear night)
                c = MixFogColor(c, half3(0, 0, 0), lerp(i.fog, 1 - (1 - i.fog) * 0.25h, i.far));
                return half4(c, 0);
            }
            ENDHLSL
        }
    }
}
