Shader "Street/Foliage"
{
    Properties
    {
        _BaseMap ("Leaf card", 2D) = "white" {}
        _BaseColor ("Light tint", Color) = (1,1,1,1)
        _DeepColor ("Underside tint", Color) = (0.55,0.6,0.8,1)
        _Cutoff ("Cutoff", Range(0,1)) = 0.45
        _Wind ("Wind", Float) = 0.06
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        HLSLINCLUDE
        #include "StreetCommon.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half4 _DeepColor; half _Cutoff; float _Wind;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half3 n : TEXCOORD2; half4 c : COLOR; float3 os : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
        void Fill(A i, inout V o)
        {
            float3 w = TransformObjectToWorld(i.p.xyz); float t = _Time.y;
            float s = sin(t * 1.3 + w.x * 0.5 + w.z * 0.4) + 0.5 * sin(t * 3.1 + w.x * 1.7 + w.y * 1.3);
            w += float3(s, 0.35 * s, 0.6 * s) * _Wind * i.c.a;
            o.ws = w; o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.c = i.c; o.os = i.p.xyz;
        }
        // Cards seen edge-on look like shards, so they dissolve as they turn away from the lens.
        void Clip(V i, float a)
        {
            StreetSeeThrough(i.ws, i.cs);
            float3 flat = normalize(cross(ddy(i.ws), ddx(i.ws))), v = normalize(_WorldSpaceCameraPos - i.ws);
            clip(a - _Cutoff - 0.6 * smoothstep(0.42, 0.12, abs(dot(flat, v))) - 0.6 * smoothstep(1.5, 0.8, distance(i.ws, _WorldSpaceCameraPos)));
        }
        void Clip(V i) { Clip(i, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a); }
        half4 FragShadow(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return 0; }

        V Vert(A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); Fill(i, o); o.cs = TransformWorldToHClip(o.ws); return o; }
        V VertShadow(A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); Fill(i, o); o.cs = StreetShadowCS(o.ws, o.n); return o; }
        half4 FragClip(V i) : SV_Target { Clip(i); return i.cs.z; }
        half4 FragNormals(V i, bool front : SV_IsFrontFace) : SV_Target { Clip(i); half3 n = normalize(i.n); return half4(front ? n : -n, 0); }
        half4 Frag(V i) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(i);
            half4 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); Clip(i, a.a);
            half3 n = normalize(i.n); Light l = GetMainLight();
            half top = saturate(n.y * 0.5 + 0.55);
            half3 alb = a.rgb * lerp(_DeepColor.rgb, _BaseColor.rgb, top) * i.c.rgb;
            // Sample the shadow a little towards the sun: a crown should not stripe itself.
            half3 c = StreetLight(alb, n, i.ws + l.direction * 0.7, 1, 0.35);
            half back = pow(saturate(dot(normalize(i.ws - _WorldSpaceCameraPos), l.direction)), 3);
            c += alb * ((0.17 + 0.5 * back) * lerp(1, 0.22, StreetNight())) * half3(1, 0.96, 0.92);
            return half4(StreetHaze(c, i.ws), 1);
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            Cull Off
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
            ZWrite On ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex VertShadow
            #pragma fragment FragShadow
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragClip
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            ZWrite On  Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragNormals
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
}
