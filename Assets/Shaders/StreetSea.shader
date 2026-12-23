Shader "Street/Sea"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "StreetCommon.hlsl"
            struct A { float4 p : POSITION; }; struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 Frag(V i) : SV_Target
            {
                float d = distance(i.ws, _WorldSpaceCameraPos), t = _Time.y;
                float2 p = i.ws.xz * float2(0.10, 0.45);
                float n = Fbm2(p + float2(t * 0.12, t * 0.2)) * 0.6 + Fbm2(p * 1.7 - float2(t * 0.1, t * 0.16)) * 0.4;
                half3 c = lerp(half3(0.016, 0.20, 0.43), half3(0.03, 0.42, 0.58), smoothstep(0.38, 0.55, n));
                c = lerp(c, half3(0.75, 0.93, 1.0), smoothstep(0.60, 0.62, n) * 0.85);
                half night = StreetNight(); half3 far = lerp(half3(0.40, 0.70, 0.88), kNightHaze * 1.3, night);
                c = lerp(c, c * half3(0.16, 0.17, 0.34) + half3(0.55, 0.6, 0.8) * (smoothstep(0.56, 0.66, n) * exp(-abs(i.ws.x - 40) * 0.012) * 0.5), night) + _StreetFlash.rgb * 0.12;
                return half4(lerp(c, far, saturate((d - 60) / 420) * 0.8), 1);
            }
            ENDHLSL
        }
    }
}
