#ifndef STREET_COMMON
#define STREET_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

// Shared look: warm paper light, cool blue shade, pale sea haze.
static const half3 kShade = half3(0.215, 0.315, 0.52);
static const half3 kHaze  = half3(0.42, 0.68, 0.86);
static const half3 kNightShade = half3(0.105, 0.125, 0.30);
static const half3 kNightHaze  = half3(0.050, 0.055, 0.165);

float _StreetNight;     // 1 on the festival map
float _StreetStage;     // 1 while a portrait or the bench is drawn: studio light, no weather
float4 _StreetKey;      // where the studio light comes from
float4 _StreetFlash;    // fireworks and explosions light everything up for a moment
float _StreetClock;     // real seconds: auras burn on while the world stands still
half StreetNight() { return _StreetNight * (1 - _StreetStage); }

/// Paper lanterns hang over both kerbs every seven metres; this is their light, without a single real lamp.
half3 StreetLanterns(half3 n, float3 ws)
{
    half sum = 0; float z0 = floor(ws.z / 7) * 7;
    for (int i = 0; i < 4; i++)
    {
        float3 d = float3((i & 1) ? 3.1 : -3.1, 3.3, z0 + ((i & 2) ? 7 : 0)) - ws; float q = dot(d, d); half fall = saturate(1 - q / 62);
        sum += saturate(dot(n, d * rsqrt(max(q, 0.01))) * 0.62 + 0.38) * fall * fall / (0.55 + 0.16 * q);
    }
    return half3(1.95, 0.98, 0.42) * (sum * smoothstep(66, 56, abs(ws.z)) * smoothstep(15, 8, abs(ws.x)));
}

half StreetAO(float4 positionCS)
{
#if defined(_SCREEN_SPACE_OCCLUSION)
    AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(positionCS));
    return f.indirectAmbientOcclusion;
#else
    return 1;
#endif
}

half3 StreetLight(half3 albedo, half3 n, float3 ws, half ao, half wrap)
{
    Light l = GetMainLight(TransformWorldToShadowCoord(ws));
    half night = StreetNight(), stage = _StreetStage;
    half facing = smoothstep(-0.06 - wrap, 0.08, dot(n, stage > 0.5 ? (half3)_StreetKey.xyz : (half3)l.direction));
    half shadow = max(stage, smoothstep(0.15, 0.75, l.shadowAttenuation));
    half w = facing * shadow;
    half3 shade = lerp(kShade, kNightShade, night) * lerp(0.72, 1.12, saturate(n.y * 0.5 + 0.5)) * lerp(0.55, 1, ao);
    half3 tint = lerp(shade, stage > 0.5 ? half3(1.10, 1.05, 0.98) : (half3)l.color, w);
    if (night > 0.01) tint += StreetLanterns(n, ws) * (night * lerp(0.6, 1, ao));
    tint += _StreetFlash.rgb * ((1 - stage) * saturate(n.y * 0.4 + 0.6));
    return albedo * tint + albedo * half3(0.02, 0.035, 0.05) * (saturate(n.y) * (1 - night));
}

half3 StreetHaze(half3 c, float3 ws)
{
    float d = distance(ws, _WorldSpaceCameraPos);
    half h = saturate((d - 22) / 210); h = 1 - (1 - h) * (1 - h);
    return lerp(c, lerp(kHaze, kNightHaze, _StreetNight), h * 0.72 * (1 - _StreetStage));
}

// Things that stand between the lens and the heroine are cut away with a dithered edge.
float4 _StreetHero; // xyz = her chest, w = 1 while the camera rig runs
void StreetSeeThrough(float3 ws, float4 cs)
{
    if (_StreetHero.w < 0.5 || ws.y < 0.25) return;
    float3 d = _StreetHero.xyz - _WorldSpaceCameraPos, p = ws - _WorldSpaceCameraPos; float len = length(d); d /= max(len, 0.001);
    float t = dot(p, d), hide = smoothstep(0.62, 0.36, length(p - d * t)) * smoothstep(len - 0.6, len - 0.8, t);
    static const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    uint2 q = uint2(cs.xy) & 3; clip((bayer[q.y * 4 + q.x] + 0.5) / 16 - hide);
}

float Hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float Noise2(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash21(i), Hash21(i + float2(1,0)), f.x), lerp(Hash21(i + float2(0,1)), Hash21(i + 1), f.x), f.y);
}
float Fbm2(float2 p) { float s = 0, a = 0.5; for (int i = 0; i < 5; i++) { s += a * Noise2(p); p = p * 2.03 + 17.1; a *= 0.5; } return s; }

float3 _LightDirection;
float4 StreetShadowCS(float3 ws, float3 n)
{
    float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, n, _LightDirection));
#if UNITY_REVERSED_Z
    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
#else
    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
#endif
    return cs;
}
#endif
