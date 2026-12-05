// Nucleo — pixel effect sheets (pixelfx, MIT) drawn as quads in the world at the low-res pixel scale, so each sheet pixel
// is one game pixel; the composite's palette snap makes them match the rest. Alpha blended, unlit, no outlines (it
// discards in the rig's normal pass). Vertex colour multiplies (mote meshes carry their colour there). _Rect picks the current frame (xy offset, zw size in UV).
// A zone material's ramp (audit row 7, fx-materiales.json): with _RampInfo.x = n > 0 each texel's brightness, spread over
// the window _RampInfo.yz, picks one of _Ramp0.._Ramp4 in hard steps (a palette-exact recolour, never a smooth tint).
// Target: URP 17 (Unity 6.6), transparent queue. No keywords.
Shader "Nucleo/Sprite"
{
    Properties
    {
        _MainTex ("Sheet", 2D) = "white" {}
        _Rect ("Frame rect (uv offset xy, size zw)", Vector) = (0,0,1,1)
        _Tint ("Tint", Color) = (1,1,1,1)
        _Ramp0 ("Ramp 0 (darkest)", Color) = (0,0,0,1)
        _Ramp1 ("Ramp 1", Color) = (0,0,0,1)
        _Ramp2 ("Ramp 2", Color) = (0,0,0,1)
        _Ramp3 ("Ramp 3", Color) = (0,0,0,1)
        _Ramp4 ("Ramp 4", Color) = (0,0,0,1)
        _RampInfo ("Ramp (count, lo, hi; count 0 = off)", Vector) = (0,0.2,0.95,0)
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
                float4 _Ramp0, _Ramp1, _Ramp2, _Ramp3, _Ramp4;
                float4 _RampInfo;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            Varyings vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = _Rect.xy + v.uv * _Rect.zw; o.color = v.color; return o; }
            float4 frag(Varyings i) : SV_Target
            {
                if (NucleoIsNormalPass()) discard;
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                if (_RampInfo.x > 0.5)
                {
                    float n = _RampInfo.x;
                    float l = sqrt(max(0.0, dot(c.rgb, float3(0.2126, 0.7152, 0.0722))));
                    float t = saturate((l - _RampInfo.y) / max(0.01, _RampInfo.z - _RampInfo.y));
                    int k = (int)min(floor(t * n), n - 1.0);
                    float3 r = k <= 0 ? _Ramp0.rgb : k == 1 ? _Ramp1.rgb : k == 2 ? _Ramp2.rgb : k == 3 ? _Ramp3.rgb : _Ramp4.rgb;
                    c = float4(r, c.a);
                }
                c *= _Tint * i.color;
                if (c.a < 0.02) discard;
                return c;
            }
            ENDHLSL
        }
    }
}
