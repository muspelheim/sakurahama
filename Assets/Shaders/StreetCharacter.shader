Shader "Street/Character"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Cutoff", Range(0,1)) = 0.5
        _Zombie ("Zombie", Range(0,1)) = 0
        _Blood ("Blood", Range(0,1)) = 0
        _Desat ("Desaturate", Range(0,1)) = 0
        _Rim ("Rim", Range(0,1)) = 0.35
        _Gore ("Can be torn", Range(0,1)) = 0
        _Shorts ("Shorts on bare skin: top, bottom (rest pose)", Vector) = (0,0,0,0)
        _OutlineColor ("Outline", Color) = (0.10,0.07,0.12,1)
        _OutlineWidth ("Outline width", Float) = 0.0028
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        HLSLINCLUDE
        #include "StreetCommon.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half4 _OutlineColor; half _Cutoff; half _Zombie; half _Blood; half _Desat; half _Rim; half _Gore; float _OutlineWidth; float4 _Shorts;
        CBUFFER_END
        // Wounds in rest-pose space (see Flesh.cs). Holes: place + radius, direction + depth. Cuts: pairs of planes. Count: holes, cuts, cut to keep.
        #define MAX_HOLES 16
        #define MAX_CUTS 6
        float4 _Holes[MAX_HOLES * 2]; float4 _Cuts[MAX_CUTS * 2]; float4 _GoreCount;

        /// Removes what is gone. x = raw flesh, y = blood around it, z = close to an opening.
        half3 Gore(float4 r)
        {
            half3 g = 0; if (_Gore < 0.5 || _GoreCount.x + _GoreCount.y < 0.5) return g;
            float ragged = Noise2(r.xy * 85 + r.z * 60) - 0.5, gone = -1;
            for (int i = 0; i < MAX_HOLES; i++)
            {
                if (i >= (int)_GoreCount.x) break; float4 h = _Holes[i * 2], d = _Holes[i * 2 + 1]; float3 o = r.xyz - h.xyz; float t = dot(o, d.xyz); if (t < -0.13 || t > d.w) continue;
                float q = length(o - d.xyz * t) / h.w + ragged * 0.55; gone = max(gone, 1 - q); g.x = max(g.x, 1 - smoothstep(1.55, 1.75, q)); g.y = max(g.y, 1 - smoothstep(2.3, 2.7, q + ragged)); g.z = max(g.z, 1 - smoothstep(4, 7, q));
            }
            for (int k = 0; k < MAX_CUTS; k++)
            {
                if (k >= (int)_GoreCount.y) break; float4 a = _Cuts[k * 2], b = _Cuts[k * 2 + 1]; float s = dot(r.xyz, a.xyz) - a.w; if (a.y > 0.5) s = max(s, (r.w - 0.5) * 0.3);   // long hair goes with the head
                s = min(s, dot(r.xyz, b.xyz) - b.w) + ragged * 0.012; if (k + 1 == (int)_GoreCount.z) s = -s;
                gone = max(gone, s * 100); g.x = max(g.x, smoothstep(-0.016, -0.012, s)); g.y = max(g.y, smoothstep(-0.05, -0.03, s + ragged * 0.03)); g.z = max(g.z, smoothstep(-0.25, -0.1, s));
            }
            clip(-gone); return g;
        }
        half3 Raw(float4 r) { float n = Noise2(r.xy * 60 + r.z * 40); return lerp(half3(0.23, 0.006, 0.014), half3(0.62, 0.045, 0.07), smoothstep(0.3, 0.7, n)); }

        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 r : TEXCOORD2; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half3 n : TEXCOORD2; half4 c : COLOR; float3 os : TEXCOORD3; float4 r : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
        void Fill(A i, inout V o) { o.ws = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.c = 1; o.os = i.p.xyz; o.r = i.r; }
        void Clip(V i) { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff); Gore(i.r); }

        V Vert(A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); Fill(i, o); o.cs = TransformWorldToHClip(o.ws); return o; }
        V VertShadow(A i) { V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); Fill(i, o); o.cs = StreetShadowCS(o.ws, o.n); return o; }
        half4 FragClip(V i) : SV_Target { Clip(i); return i.cs.z; }
        half4 FragNormals(V i, bool front : SV_IsFrontFace) : SV_Target { Clip(i); half3 n = normalize(i.n); return half4(front ? n : -n, 0); }
        half3 Paint(V i, half3 a)
        {
            half g = dot(a, half3(0.3, 0.59, 0.11));
            a = lerp(a, g.xxx, _Desat) * _BaseColor.rgb;
            if (_Zombie > 0) { half m = Fbm2(i.uv * 14); a = lerp(a, g * lerp(half3(0.30, 0.42, 0.44), half3(0.46, 0.56, 0.55), m), _Zombie); a *= lerp(1, smoothstep(0.2, 0.55, m) * 0.5 + 0.5, _Zombie); }
            if (_Shorts.x > 0 && i.r.y < _Shorts.x && i.r.y > _Shorts.y) a = i.r.y < _Shorts.y + 0.012 ? half3(0.16, 0.17, 0.22) : half3(0.045, 0.05, 0.075);
            if (_Blood > 0) { half b = _Gore > 0.5 ? Fbm2(i.r.xy * 11 + i.r.z * 7) : Fbm2(i.uv * 9 + 3.7); a = lerp(a, half3(0.20, 0.012, 0.02), smoothstep(0.64 - 0.2 * _Blood, 0.67 - 0.2 * _Blood, b) * saturate(_Blood * 3)); }
            return a;
        }
        half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(i);
            half4 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); clip(a.a * _BaseColor.a - _Cutoff); half3 g = Gore(i.r);
            half3 n = normalize(i.n); n = front ? n : -n;
            half3 alb = Paint(i, a.rgb); if (g.z > 0) { alb = lerp(alb, alb * half3(0.55, 0.05, 0.07) + half3(0.12, 0, 0.004), g.y); alb = lerp(alb, Raw(i.r), front ? g.x : g.z > 0.02); }
            half3 v = normalize(_WorldSpaceCameraPos - i.ws);
            half3 c = StreetLight(alb, n, i.ws, 1, 0.08); Light l = GetMainLight();
            half rim = smoothstep(0.62, 0.78, 1 - saturate(dot(n, v))) * smoothstep(-0.2, 0.4, dot(n, l.direction));
            c += rim * _Rim * lerp(alb, 1, 0.35) * l.color * 0.55;
            return half4(StreetHaze(c, i.ws), 1);
        }
        V VertLine(A i)
        {
            V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); Fill(i, o);
            float d = distance(o.ws, _WorldSpaceCameraPos);
            o.ws += o.n * _OutlineWidth * clamp(d * 0.45, 0.6, 3.5); o.cs = TransformWorldToHClip(o.ws); return o;
        }
        half4 FragLine(V i) : SV_Target
        {
            half4 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); clip(a.a * _BaseColor.a - max(_Cutoff, 0.01)); Gore(i.r);
            return half4(StreetHaze(_OutlineColor.rgb * lerp(1, Paint(i, a.rgb), 0.5), i.ws), 1);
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
            Name "Outline" Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex VertLine
            #pragma fragment FragLine
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex VertShadow
            #pragma fragment FragClip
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
