// Nucleo — pixel effect sheets (pixelfx, MIT) drawn as quads in the world at the low-res pixel scale, so each sheet pixel
// is one game pixel; the composite's palette snap makes them match the rest. Alpha blended, unlit, no outlines (it
// discards in the rig's normal pass). Vertex colour multiplies (mote meshes carry their colour there). _Rect picks the current frame (xy offset, zw size in UV).
// Target: URP 17 (Unity 6.6), transparent queue. No keywords.
Shader "Nucleo/Sprite"
{
    Properties
    {
        _MainTex ("Sheet", 2D) = "white" {}
        _Rect ("Frame rect (uv offset xy, size zw)", Vector) = (0,0,1,1)
        _Tint ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NucleoCommon.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Rect;
                float4 _Tint;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            Varyings vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = _Rect.xy + v.uv * _Rect.zw; o.color = v.color; return o; }
            float4 frag(Varyings i) : SV_Target
            {
                if (NucleoIsNormalPass()) discard;
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Tint * i.color;
                if (c.a < 0.02) discard;
                return c;
            }
            ENDHLSL
        }
    }
}
