// The wind on foliage and cloth (owner, 23 Nov 2026: "game me kuch feel ki kami hai...like air reaction with trees, kapdo
// ki dukaan me kapde hilna hava se"). Included by Shaders/FoliageWind.shader (URP Lit, copied) after each pass's own file:
// each pass's vertex function is wrapped - the vertex is moved by the wind, then URP's own vertex function runs, so the
// lighting, shadows, Forward+ lights, fog and depth are URP's exactly. Cost: a few sins per vertex, no CPU.
//   _NtWind      global, set by WeatherSystem: 0.3 still air .. 1 a storm, with gusts
//   _WindAmount  metres the top moves at full wind (trees ~0.35, grass ~0.08, cloth ~0.06)
//   _WindHeight  1 / the object's height (object space): the bend grows with height squared (cloth: 0 = no height weight)
//   _WindFlutter metres of quick leaf / fabric flutter at full wind
#ifndef NT_WIND_INCLUDED
#define NT_WIND_INCLUDED

float _NtWind;
float _WindAmount, _WindHeight, _WindFlutter, _WindBob;   // _WindBob: metres a moored boat rises and falls (0 = none)
float _ClothFlags;   // 1: the mesh's flags carry uv tags (the cloth mesh, M_ClothWind): they wave, see NtFlagDecode

float3 NtWindWorld(float3 posOS)
{
    float3 wp = TransformObjectToWorld(posOS);
    float3 origin = TransformObjectToWorld(float3(0, 0, 0));
    float w = max(_NtWind, 0.0);
    float h = _WindHeight > 0 ? saturate(posOS.y * _WindHeight) : 1.0;
    float t = _Time.y;
    float phase = dot(origin.xz, float2(0.071, 0.113)) + dot(wp.xz, float2(0.011, 0.017));
    // a slow sway with a gust riding on it, along the valley's wind (from the west-south-west)
    float sway = sin(t * 0.85 + phase) * 0.6 + sin(t * 1.9 + phase * 1.7) * 0.25 + 0.35;
    float gust = saturate(sin(t * 0.23 + origin.x * 0.004) * 0.5 + 0.5);
    float2 dir = float2(0.83, 0.55);
    float bend = h * h * _WindAmount * w * sway * (0.7 + gust * 0.6);
    float flutter = sin(t * 7.3 + dot(wp, float3(1.7, 1.1, 1.3))) * cos(t * 5.1 + dot(wp, float3(0.9, 2.3, 0.7)));
    flutter *= _WindFlutter * w * h;
    wp.xz += dir * bend + float2(-dir.y, dir.x) * flutter;
    wp.y += flutter * 0.35 - bend * 0.15;
    // moored boats on the lake: a slow swell running across the water, so each boat rises, falls and pitches a little
    // against its neighbours
    float swell = sin(t * 1.15 + dot(wp.xz, float2(0.31, 0.19))) * 0.7 + sin(t * 0.73 + dot(wp.xz, float2(-0.17, 0.27))) * 0.3;
    wp.y += _WindBob * swell * (0.6 + 0.4 * w);
    return wp;
}

float4 NtWindOS(float4 posOS)
{
    return float4(TransformWorldToObject(NtWindWorld(posOS.xyz)), posOS.w);
}

// The flags (owner, 3 Dec 2026 night: "flags jitne hai vo thoda havaa jaisa animation dein"). The builders
// (LandmarkBuilder.Flag / HangFlag, FlagUV) put two whole-number tags on top of each flag vertex's atlas uv:
//   uv.y - 16 * (mode + 4 * seed)   mode 1: a pennant flying downwind from its pole; 2: a flag hanging from a line;
//                                   seed 0..15: its own phase
//   uv.x + 2 * round(w * 1000)      w: 0 at the pole / the line .. 1 at the tip / the bottom edge
// NtFlagDecode takes the tags off again, so URP samples the true atlas colour.
struct NtFlag { float mode; float seed; float w; };

NtFlag NtFlagDecode(inout float2 uv)
{
    NtFlag f;
    f.mode = 0.0; f.seed = 0.0; f.w = 0.0;
    if (_ClothFlags > 0.5 && uv.y < -8.0)
    {
        float fy = floor(uv.y);
        float c = round(-fy / 16.0);
        f.seed = floor((c + 0.5) / 4.0);
        f.mode = c - 4.0 * f.seed;
        uv.y -= fy;
        float k = floor(uv.x * 0.5);
        uv.x -= 2.0 * k;
        f.w = k / 1000.0;
    }
    return f;
}

// A flag vertex (world space) in the wind; its normal turns with the cloth's slope, so the light runs along the waves.
float3 NtFlagMove(float3 wp, inout float3 nWS, NtFlag f)
{
    float wind = saturate(_NtWind);
    float t = _Time.y;
    float2 d = float2(0.83, 0.55), s = float2(-0.55, 0.83);   // the valley's wind (as NtWindWorld) and across it
    float ph = f.seed * 0.3927;                               // 2 pi / 16
    if (f.mode < 1.5)
    {
        // a pennant: waves run from the pole to the tip, growing towards the tip; quicker and bigger in a strong wind
        float speed = 4.5 + 4.0 * wind;
        float A = 0.05 + 0.22 * wind;
        float a1 = f.w * 7.0 - t * speed + ph;
        float a2 = a1 * 1.7 + 1.3 + t * 0.9;
        float env = f.w * (0.35 + 0.65 * f.w);
        float wave = sin(a1) + 0.35 * sin(a2);
        float side = A * env * wave;
        // the slope across the fly (metres across per metre along; the fly is ~2.2 m) for the normal
        float slope = A * ((0.35 + 1.3 * f.w) * wave + env * (7.0 * cos(a1) + 0.35 * 1.7 * 7.0 * cos(a2))) / 2.2;
        // in light air the tip droops and the fly pulls in a little
        float droop = (1.0 - wind) * 0.35 * f.w * f.w;
        wp.xz += s * side - d * (droop * 0.5 + abs(side) * 0.15);
        wp.y += 0.25 * A * env * sin(a1 * 1.3 + 0.7) - droop;
        float3 d3 = float3(d.x, 0.0, d.y), s3 = float3(s.x, 0.0, s.y);
        nWS = normalize(nWS - d3 * slope * dot(nWS, s3));
    }
    else
    {
        // a flag on a line (prayer flags): it swings out under the line, away from the wind, rising as it swings, and
        // flutters; its neighbours on the line a little out of step
        float swing = (0.04 + 0.14 * wind) * (0.65 + 0.35 * sin(t * (2.2 + 2.0 * wind) + ph + dot(wp.xz, float2(0.9, 0.6))));
        float flut = sin(t * 9.0 + ph * 3.0 + dot(wp.xz, float2(3.1, 2.3))) * 0.025 * (0.3 + wind);
        float off = f.w * swing;
        wp.xz += d * off + s * flut * f.w;
        wp.y += f.w * swing * swing * 1.67;   // the bottom edge swings on a ~0.3 m drop: it rises x^2 / 2L
    }
    return wp;
}

// The wind on a vertex that has a normal and a uv: a flag moves as a flag (and its normal turns), anything else as before.
float4 NtWindOS2(float4 posOS, inout float3 normalOS, inout float2 uv)
{
    NtFlag f = NtFlagDecode(uv);
    if (f.mode > 0.5)
    {
        float3 nWS = TransformObjectToWorldNormal(normalOS);
        float3 wp = NtFlagMove(TransformObjectToWorld(posOS.xyz), nWS, f);
        normalOS = TransformWorldToObjectDir(nWS);
        return float4(TransformWorldToObject(wp), posOS.w);
    }
    return NtWindOS(posOS);
}

// The same for the depth pass (no normal): the position maths is NtWindOS2's exactly (depth priming tests Equal).
float4 NtWindOSUV(float4 posOS, inout float2 uv)
{
    float3 n = float3(0.0, 1.0, 0.0);
    return NtWindOS2(posOS, n, uv);
}

#ifdef NT_WIND_FORWARD
Varyings WindLitPassVertex(Attributes input) { input.positionOS = NtWindOS2(input.positionOS, input.normalOS, input.texcoord); return LitPassVertex(input); }
#endif
#ifdef NT_WIND_SHADOW
Varyings WindShadowPassVertex(Attributes input) { input.positionOS = NtWindOS2(input.positionOS, input.normalOS, input.texcoord); return ShadowPassVertex(input); }
#endif
#ifdef NT_WIND_GBUFFER
Varyings WindLitGBufferPassVertex(Attributes input) { input.positionOS = NtWindOS2(input.positionOS, input.normalOS, input.texcoord); return LitGBufferPassVertex(input); }
#endif
#ifdef NT_WIND_DEPTH
Varyings WindDepthOnlyVertex(Attributes input) { input.position = NtWindOSUV(input.position, input.texcoord); return DepthOnlyVertex(input); }
#endif
#ifdef NT_WIND_DEPTHNORMALS
Varyings WindDepthNormalsVertex(Attributes input) { input.positionOS = NtWindOS2(input.positionOS, input.normal, input.texcoord); return DepthNormalsVertex(input); }
#endif

#endif
