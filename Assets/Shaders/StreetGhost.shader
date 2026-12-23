// Afterimages of a dash, and the flame of anger round her body (_Flame > 0: the mesh swells, wavers and burns upwards).
Shader "Street/Ghost"
{
    Properties { _BaseColor ("Color", Color) = (1,0.5,0.7,1) _Flame ("Flame", Float) = 0 [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha One ZWrite Off Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "StreetCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; float _Flame; half _Cull;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; }; struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half lick : TEXCOORD2; };
            V Vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(i.n); o.lick = 0;
                if (_Flame > 0) { float t = _StreetClock; o.lick = Noise2(float2(w.x + w.z, w.y) * 7 - float2(0, t * 5)) * 0.65 + Noise2(float2(w.x - w.z, w.y) * 19 - float2(0, t * 11)) * 0.35; w += n * (_Flame * (0.35 + o.lick)) + float3(0, 1, 0) * (_Flame * 2.6 * o.lick * o.lick * saturate(n.y + 0.6)); }
                o.ws = w; o.n = n; o.cs = TransformWorldToHClip(w); return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half3 v = normalize(_WorldSpaceCameraPos - i.ws); half rim = 1 - saturate(abs(dot(normalize(i.n), v)));
                if (_Flame > 0) return half4(_BaseColor.rgb * (0.65 + 0.9 * i.lick), _BaseColor.a * smoothstep(0.22, 0.62, i.lick + rim * 0.25));
                return half4(_BaseColor.rgb * (0.35 + 1.3 * rim * rim), _BaseColor.a);
            }
            ENDHLSL
        }
    }
}
