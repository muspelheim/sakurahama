Shader "Street/Toon"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1,1,1,1)
        _Cutoff ("Cutoff", Range(0,1)) = 0
        _WorldUV ("World UV scale (0 = mesh UV)", Float) = 0
        _Glow ("Glow", Float) = 0
        _Gloss ("Gloss", Range(0,1)) = 0
        _NightGlow ("Glow added at night", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "StreetCommon.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half _Cutoff; float _WorldUV; half _Glow; half _Gloss; half _NightGlow; half _Cull;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half3 n : TEXCOORD2; half4 c : COLOR; float3 os : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
        void Fill(A i, inout V o) { o.ws = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.c = i.c; o.os = i.p.xyz; }
        half4 Albedo(V i)
        {
            float2 uv = i.uv;
            if (_WorldUV > 0) { float3 a = abs(i.n); uv = (a.y > a.x && a.y > a.z ? i.ws.xz : a.x > a.z ? i.ws.zy : i.ws.xy) * _WorldUV; }
            return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor * half4(i.c.rgb, 1);
        }
        void Clip(V i) { if (_Cutoff > 0) clip(Albedo(i).a - _Cutoff); }

        V Vert(A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); Fill(i, o); o.cs = TransformWorldToHClip(o.ws); return o; }
        V VertShadow(A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); Fill(i, o); o.cs = StreetShadowCS(o.ws, o.n); return o; }
        half4 FragShadow(V i) : SV_Target { Clip(i); return 0; }
        half4 FragClip(V i) : SV_Target { StreetSeeThrough(i.ws, i.cs); Clip(i); return i.cs.z; }
        half4 FragNormals(V i, bool front : SV_IsFrontFace) : SV_Target { StreetSeeThrough(i.ws, i.cs); Clip(i); half3 n = normalize(i.n); return half4(front ? n : -n, 0); }
        half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(i); StreetSeeThrough(i.ws, i.cs);
            half4 a = Albedo(i); if (_Cutoff > 0) clip(a.a - _Cutoff);
            half3 n = normalize(i.n); n = front ? n : -n;
            half3 c = StreetLight(a.rgb, n, i.ws, StreetAO(i.cs), 0);
            half3 v = normalize(_WorldSpaceCameraPos - i.ws);
            if (_Gloss > 0)
            {
                half3 r = reflect(-v, n); half f = pow(1 - saturate(dot(n, v)), 3);
                half streak = smoothstep(0.35, 0.5, frac(r.y * 1.6 + r.x * 0.5 + r.z * 0.3)) * 0.25 + 0.6;
                c = lerp(c, half3(0.36, 0.62, 0.86) * (streak * lerp(1, 0.28, StreetNight())), _Gloss * (0.16 + 0.7 * f));
            }
            half glow = _Glow + _NightGlow * StreetNight(); c = lerp(c, a.rgb * 1.15, saturate(glow)) + a.rgb * max(0, glow - 1);
            return half4(StreetHaze(c, i.ws), 1);
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex VertShadow
            #pragma fragment FragShadow
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragClip
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            ZWrite On  Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragNormals
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
}
