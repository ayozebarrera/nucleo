// Nucleo — clear turquoise water. Fakes transparency by reading URP's opaque texture (so blending stays off and the
// rig's normal pass can write plain normal+depth), tints by water depth from the depth texture, draws a foam line where
// the water meets geometry and banded moving glints on the surface. Corrupted water is grey, murky and still.
// Needs the URP asset's Opaque Texture (no downsampling) and Depth Texture. Target: URP 17 (Unity 6.6), desktop.
Shader "Nucleo/Water"
{
    Properties
    {
        _ColShallow ("Shallow", Color) = (0.31,0.82,0.77,1)
        _ColMidWater ("Mid", Color) = (0.13,0.66,0.66,1)
        _ColDeepWater ("Deep", Color) = (0.06,0.33,0.38,1)
        _ColFoam ("Foam", Color) = (0.91,1,0.97,1)
        _ColGlint ("Glint", Color) = (0.65,0.94,0.88,1)
        _Clarity ("How much of the bottom shows through", Range(0,1)) = 0.55
        _DepthScale ("Depth for the deep colour (m)", Float) = 2.2
        _FoamWidth ("Foam width (m)", Float) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Blend Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "NucleoCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _ColShallow, _ColMidWater, _ColDeepWater, _ColFoam, _ColGlint;
                float _Clarity, _DepthScale, _FoamWidth;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                // Gentle swell on the top surface only; none where corrupted.
                if (o.normalWS.y > 0.5)
                    p.y += sin(_Time.y * 1.3 + p.x * 1.7) * 0.03 * (1.0 - NucleoCorruptionRaw(p));
                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                return o;
            }

            // Ortho eye depth from a raw depth sample.
            float EyeDepthOrtho(float raw)
            {
                #if UNITY_REVERSED_Z
                raw = 1.0 - raw;
                #endif
                return lerp(_ProjectionParams.y, _ProjectionParams.z, raw);
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                if (NucleoIsNormalPass())
                    return NucleoNormalOutput(n, i.positionWS, true);

                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float waterEye = -TransformWorldToView(i.positionWS).z;
                float sceneEye = EyeDepthOrtho(SampleSceneDepth(uv));
                float thick = max(0, sceneEye - waterEye);
                bool top = n.y > 0.5;
                // The front face looks through the water horizontally: use height below the surface as the depth.
                float depth = top ? thick : max(thick * 0.35, (_NucleoWaterLevel - i.positionWS.y));

                float t = saturate(depth / _DepthScale);
                float3 tint = t < 0.25 ? _ColShallow.rgb : (t < 0.6 ? _ColMidWater.rgb : _ColDeepWater.rgb);
                float3 bottom = SampleSceneColor(uv);
                float see = _Clarity * (1.0 - t);
                float3 c = lerp(tint, tint * 0.55 + bottom * 0.6, see);

                // Moving glints: thin bands on the top surface.
                float corruptRaw = NucleoCorruptionRaw(i.positionWS);
                if (top)
                {
                    float g = sin(i.positionWS.x * 2.1 + _Time.y * 1.1) * sin(i.positionWS.z * 3.3 - _Time.y * 0.7 + i.positionWS.x * 0.5);
                    if (g > 0.82 * (1.0 + corruptRaw)) c = _ColGlint.rgb;
                }
                // Foam where the surface touches something (shore, rocks, the giant's legs), and along the top edge.
                bool foam = thick < _FoamWidth || (!top && _NucleoWaterLevel - i.positionWS.y < 0.07);
                if (foam) c = _ColFoam.rgb;

                float corrupt = NucleoCorruption(i.positionWS, i.positionCS.xy);
                c = NucleoCorruptApply(c, i.positionWS, corrupt, i.positionCS.xy);
                c += NucleoPurifyRim(i.positionWS, i.positionCS.xy) * float3(0.9, 1.0, 0.85);
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}
