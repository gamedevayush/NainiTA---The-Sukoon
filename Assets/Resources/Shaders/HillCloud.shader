// Clouds sitting on the hills (owner, 1 Dec 2026, monsoon photos of Nainital: "pahaado pe partial clouds bhi hote hain..
// apne me poore pe aata hai"): soft banks along the slopes, part of a hillside under cloud, the rest clear. HillClouds.cs builds
// one mesh of quads (a puff each: its centre in the position, the corner in uv0, width / height / seed / threshold in uv1);
// this shader turns them to face the camera, shapes each into a wispy blob with noise, fades it where it meets the ground
// (soft particles), near the camera and with the weather's amount (_HillClouds against the puff's threshold), lights it
// with the sky and the sun, and drifts it slowly.
Shader "Nainital/HillCloud"
{
    Properties
    {
        _Opacity ("Opacity", Range(0, 1)) = 0.78
        _Soft ("Soft edge on the ground (m)", Float) = 28
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Opacity;
                float _Soft;
            CBUFFER_END
            float _HillClouds;      // the weather's amount, 0 none .. 1 every puff (WeatherSystem)
            float _NightFactor;
            float _NtWind;

            struct Attributes { float4 positionOS : POSITION; float2 corner : TEXCOORD0; float4 info : TEXCOORD1; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 info : TEXCOORD1;      // seed, alpha from the amount, eye depth, distance fade
                float3 positionWS : TEXCOORD2;
                float fogCoord : TEXCOORD3;
            };

            float Hash12(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise2(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash12(i), Hash12(i + float2(1, 0)), f.x), lerp(Hash12(i + float2(0, 1)), Hash12(i + float2(1, 1)), f.x), f.y);
            }
            float Fbm(float2 p)
            {
                float s = 0, a = 0.5;
                for (int k = 0; k < 4; k++) { s += Noise2(p) * a; p = p * 2.07 + 13.7; a *= 0.5; }
                return s;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float w = v.info.x, h = v.info.y, seed = v.info.z, th = v.info.w;
                float t = _Time.y;
                float3 c = v.positionOS.xyz;   // the mesh sits at the origin: object = world
                // a slow drift along the valley and back, a little rise and fall
                c += float3(sin(t * 0.011 + seed * 6.3) * 22.0, sin(t * 0.017 + seed * 3.1) * 4.0, cos(t * 0.009 + seed * 4.7) * 22.0) * (0.6 + _NtWind);
                float3 toCam = _WorldSpaceCameraPos - c;
                float dist = length(toCam);
                float3 right = normalize(cross(float3(0, 1, 0), toCam / max(dist, 1e-3)));
                float3 up = float3(0, 1, 0);
                float3 p = c + right * v.corner.x * w * 0.5 + up * v.corner.y * h * 0.5;
                // how much of it shows: the weather's amount against this puff's threshold
                float amt = smoothstep(th, th + 0.18, _HillClouds);
                // not in the camera's face: fade out from 70 m in to 25 m (walking through a cloud on Naina Peak)
                float near = saturate((dist - 25.0) / 45.0);
                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                o.uv = v.corner;
                o.info = float4(seed, amt * near, 0, 0);
                o.fogCoord = ComputeFogFactor(o.positionCS.z);
                if (amt <= 0.001) o.positionCS = float4(0, 0, -10, 1);   // nothing to draw: off the screen
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float seed = i.info.x;
                float a = i.info.y;
                // a wispy blob: an ellipse eaten into by noise, flatter at the bottom
                float2 uv = i.uv;
                float t = _Time.y;
                float r = length(float2(uv.x, uv.y * (uv.y < 0 ? 1.35 : 1.0)));
                float n = Fbm(uv * 1.7 + seed * 17.0 + float2(t * 0.012, t * 0.004));
                float n2 = Fbm(uv * 4.1 + seed * 5.0 - float2(t * 0.02, 0));
                float body = saturate(1.0 - r) * saturate(n * 1.9 - 0.35 + n2 * 0.35);
                body = smoothstep(0.02, 0.55, body);
                // soft where it meets the hill behind it
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float sceneEye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float eye = LinearEyeDepth(i.positionCS.z, _ZBufferParams);
                float soft = saturate((sceneEye - eye) / max(1.0, _Soft));
                float alpha = body * a * soft * _Opacity;
                if (alpha < 0.003) discard;

                // light: the sky's grey-white, the sun's colour on top (gold at sunset), darker underneath, dim at night
                Light sun = GetMainLight();
                half3 sky = SampleSH(half3(0, 1, 0));
                float topLit = saturate(uv.y * 0.5 + 0.6) * (0.6 + 0.4 * n2);
                half3 col = sky * 1.15 + sun.color * saturate(sun.direction.y * 2.0 + 0.25) * 0.55 * topLit;
                col = lerp(col, col * 0.75 + unity_FogColor.rgb * 0.25, 0.4);
                col *= lerp(1.0, 0.55, _NightFactor);
                col = MixFog(col, i.fogCoord);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
