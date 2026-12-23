Shader "Street/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "StreetCommon.hlsl"
            struct A { float4 p : POSITION; }; struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V Vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.d = i.p.xyz; return o; }
            half4 Frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float h = saturate(d.y);
                half3 c = lerp(half3(0.42, 0.72, 0.90), half3(0.075, 0.30, 0.74), pow(h, 0.55));
                if (_StreetNight > 0.5)
                {
                    half3 k = lerp(half3(0.115, 0.075, 0.255), half3(0.010, 0.014, 0.060), pow(h, 0.45)) + half3(0.16, 0.07, 0.03) * exp(-h * 14);
                    float2 g = d.xz / (h + 0.35) * 46; float2 cell = floor(g), f = frac(g) - 0.5; float r = Hash21(cell); f -= (float2(Hash21(cell + 7.3), Hash21(cell + 3.1)) - 0.5) * 0.7;
                    k += half3(0.9, 0.95, 1) * (step(0.80, r) * smoothstep(0.11, 0.02, length(f)) * (0.45 + 0.55 * sin(_StreetClock * (1 + 3 * r) + r * 60)) * saturate(h * 5));
                    float3 m = normalize(float3(0.16, 0.30, 0.94)); float md = length(cross(d, m)); half on = dot(d, m) > 0 ? 1 : 0;
                    half face = smoothstep(0.088, 0.085, md) * on; k = lerp(k, half3(1.0, 0.96, 0.80) * (1.02 - 0.16 * smoothstep(0.45, 0.6, Fbm2(d.xy * 26))), face); k += half3(0.42, 0.36, 0.40) * (exp(-md * 9) * on * (1 - face) * 0.55);
                    float2 q = d.xz / (h + 0.22); float cl = Fbm2(q * 1.2 + _StreetClock * 0.004); k = lerp(k, half3(0.15, 0.12, 0.27), smoothstep(0.52, 0.60, cl) * smoothstep(0.02, 0.12, h) * 0.75 * (1 - face * 0.6));
                    return half4(k + _StreetFlash.rgb * (0.10 * (1 - h)), 1);
                }
                float2 dome = d.xz / (h + 0.22);
                float n = Fbm2(dome * 1.35 + _Time.y * 0.004), e = Fbm2(dome * 1.35 + float2(0.09, 0.14) + _Time.y * 0.004);
                float band = smoothstep(0.0, 0.16, h) * (1 - smoothstep(0.45, 0.95, h) * 0.5);
                float m = smoothstep(0.50, 0.535, n * (0.86 + 0.3 * band));
                float light = smoothstep(-0.03, 0.05, n - e);
                half3 cloud = lerp(half3(0.55, 0.72, 0.88), half3(0.98, 0.99, 1.0), saturate(light * 0.7 + smoothstep(0.55, 0.68, n) * 0.6));
                c = lerp(c, cloud, m * smoothstep(0.01, 0.09, h));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
