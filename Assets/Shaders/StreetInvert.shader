// One full-screen quad on the canvas: every colour turns into its opposite for a frame or two.
Shader "Street/Invert"
{
    Properties { [PerRendererData] _MainTex ("Texture", 2D) = "white" {} _StencilComp ("", Float) = 8 _Stencil ("", Float) = 0 _StencilOp ("", Float) = 0 _StencilWriteMask ("", Float) = 255 _StencilReadMask ("", Float) = 255 _ColorMask ("", Float) = 15 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off ZWrite Off ZTest Always Blend OneMinusDstColor Zero
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "StreetCommon.hlsl"
            struct A { float4 p : POSITION; }; struct V { float4 cs : SV_POSITION; };
            V Vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); return o; }
            half4 Frag(V i) : SV_Target { return half4(1, 1, 1, 1); }
            ENDHLSL
        }
    }
}
