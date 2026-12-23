// What a drunk salaryman brings up. This is a family programme, so it is a rainbow.
Shader "Street/Rainbow"
{
    Properties { _BaseColor ("Color", Color) = (1,1,1,1) _Scale ("Bands per metre", Float) = 2.2 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "StreetCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; float _Scale;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; };
            V Vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.ws = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 Frag(V i) : SV_Target
            {
                float w = Noise2(i.ws.xz * 3 + _Time.y) * 0.35, h = floor(frac((i.ws.x * 0.8 + i.ws.z * 0.6 + i.ws.y * 1.7) * _Scale * 0.5 + w - _Time.y * 0.7) * 7) / 7;
                half3 c = saturate(abs(frac(h + half3(0, 0.6667, 0.3333)) * 6 - 3) - 1); c = lerp(half3(1, 1, 1), c, 0.72);
                half2 g = frac(i.ws.xz * 5 + _Time.y * 0.3) - 0.5; half star = saturate(0.018 / (abs(g.x * g.y) + 0.006) - 0.9) * smoothstep(0.5, 0.1, length(g)) * step(0.72, Hash21(floor(i.ws.xz * 5 + _Time.y * 0.3)));
                return half4(StreetHaze(c * _BaseColor.rgb * 1.12 + star * 0.8, i.ws), 1);
            }
            ENDHLSL
        }
    }
}
