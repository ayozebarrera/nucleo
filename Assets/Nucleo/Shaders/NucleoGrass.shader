// Nucleo — grass blades bent by the wind, lit as the ground they grow from (t3ssel8r-style grass).
// Mesh: uv0.x = height along the blade (0 root, 1 tip), uv0.y = per-blade random, uv1.xyz = blade root (world),
// vertex colour = flower tip colour (alpha 1 on flowers). Normals are the ground's, so blades shade like the ground.
// Grass writes "no outline" in the normal pass so the meadow does not turn into a mesh of dark lines.
// Target: URP 17 (Unity 6.6), Forward, desktop. Variants: URP main-light shadow keywords only.
Shader "Nucleo/Grass"
{
    Properties
    {
        [Header(Ramp root to tip)]
        _ColDeep ("Shadow root", Color) = (0.12,0.30,0.17,1)
        _ColDark ("Shadow tip / lit root", Color) = (0.17,0.43,0.21,1)
        _ColMid ("Lit middle", Color) = (0.25,0.56,0.23,1)
        _ColLight ("Lit tip", Color) = (0.37,0.68,0.24,1)
        _ColTip ("Sunlit tip highlight", Color) = (0.54,0.80,0.29,1)
        _Bend ("Wind bend", Range(0,2)) = 1
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
    #include "NucleoCommon.hlsl"
    CBUFFER_START(UnityPerMaterial)
        float4 _ColDeep, _ColDark, _ColMid, _ColLight, _ColTip;
        float _Bend;
    CBUFFER_END

    struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float3 root : TEXCOORD1; float4 color : COLOR; };

    // Bends the blade along +x/-x; the offset grows with height squared, like a stem, and is zero where corrupted.
    float3 BendBlade(Attributes v, out float corruptRaw)
    {
        float3 p = TransformObjectToWorld(v.positionOS.xyz);
        corruptRaw = NucleoCorruptionRaw(v.root);
        float h = p.y - v.root.y;
        float w = (NucleoWindAt(v.root) - 0.25) * _Bend * (1.0 - corruptRaw);
        float wake = NucleoWakeAt(v.root); // the golem's wake parts the grass (RoomLife)
        float gust = NucleoGustAt(v.root) * (1.0 - corruptRaw); // a gust (WorldMotion)
        p.x += (w + wake * 2.0 + gust * 1.5) * h * v.uv.x;
        p.y -= (abs(w) * 0.25 + abs(wake) * 0.6 + abs(gust) * 0.4) * h * v.uv.x;
        return p;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Cull Off

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 uv : TEXCOORD1; float3 root : TEXCOORD2; float4 color : COLOR; };

            Varyings vert(Attributes v)
            {
                Varyings o; float cr;
                float3 p = BendBlade(v, cr);
                o.positionWS = p; o.uv = v.uv; o.root = v.root; o.color = v.color;
                o.positionCS = TransformWorldToHClip(p);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                if (NucleoIsNormalPass())
                    return NucleoNormalOutput(float3(0,1,0), i.positionWS, false);

                // Shadow sampled at the root: a blade is in shadow when the ground under it is.
                Light light = GetMainLight(TransformWorldToShadowCoord(i.root + float3(0, 0.05, 0)));
                float lit = light.shadowAttenuation;
                float h = i.uv.x + (i.uv.y - 0.5) * 0.35;
                float3 c;
                if (lit < 0.5) c = h < 0.55 ? _ColDeep.rgb : _ColDark.rgb;
                else c = h < 0.3 ? _ColDark.rgb : (h < 0.65 ? _ColMid.rgb : (h < 0.95 ? _ColLight.rgb : _ColTip.rgb));
                if (i.color.a > 0.5 && i.uv.x > 0.8) c = i.color.rgb * (lit < 0.5 ? 0.7 : 1.0);

                c = NucleoAtmosphere(c, i.positionWS, i.positionCS.xy);
                float corrupt = NucleoCorruption(i.root, i.positionCS.xy);
                c = NucleoCorruptApply(c, i.positionWS, corrupt, i.positionCS.xy);
                c += NucleoPurifyRim(i.root, i.positionCS.xy) * float3(0.9, 1.0, 0.85);
                return float4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(Attributes v) : SV_POSITION { float cr; return TransformWorldToHClip(BendBlade(v, cr)); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
