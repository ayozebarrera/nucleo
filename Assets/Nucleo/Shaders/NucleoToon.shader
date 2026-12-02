// Nucleo — banded toon lit shader for every opaque surface (rock, ground, giant, trees, crystals).
// Purpose: light quantised into a 4-colour ramp (shadow / mid / light / highlight), moss on up-facing faces,
// corruption drains colour, purification rim glows. Writes normal+depth in the rig's normal pass (see NucleoCommon.hlsl).
// Target: URP 17 (Unity 6.6), Forward. Desktop. Budget: tiny — rendered at ~480x270.
// Variants: only URP's main-light shadow keywords.
Shader "Nucleo/Toon"
{
    Properties
    {
        [Header(Ramp)]
        _ColShadow ("Shadow", Color) = (0.2,0.2,0.25,1)
        _ColMid ("Mid", Color) = (0.4,0.4,0.4,1)
        _ColLight ("Light", Color) = (0.6,0.6,0.55,1)
        _ColHigh ("Highlight", Color) = (0.8,0.8,0.7,1)
        _BandMid ("Lit amount for Mid band", Range(0,1)) = 0.08
        _BandLight ("Lit amount for Light band", Range(0,1)) = 0.45
        _BandHigh ("Lit amount for Highlight band", Range(0,1)) = 0.85
        [Header(Moss)]
        _MossAmount ("Moss amount (0 none)", Range(0,1)) = 0
        _MossShadow ("Moss shadow", Color) = (0.12,0.3,0.17,1)
        _MossMid ("Moss mid", Color) = (0.17,0.43,0.2,1)
        _MossLight ("Moss light", Color) = (0.37,0.68,0.24,1)
        [Header(Extras)]
        [HDR] _Emission ("Emission", Color) = (0,0,0,0)
        _FogAmount ("Distance haze", Range(0,1)) = 0
        _FogColor ("Haze colour", Color) = (0.58,0.82,0.94,1)
        _Sway ("Wind sway (foliage)", Range(0,1)) = 0
        _NoOutline ("Skip outlines", Float) = 0
        _CorruptImmune ("Ignore corruption", Float) = 0
        [Header(Cutout foliage)]
        _MainTex ("Alpha mask (leaf cards)", 2D) = "white" {}
        _AlphaClip ("Clip by the mask's alpha (0 off)", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Header(Inner light)]
        _CrackGlow ("Light through the cracks (0 off)", Range(0,1)) = 0
        _CrackColor ("Crack light colour", Color) = (1,0.75,0.35,1)
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
    #include "NucleoCommon.hlsl"

    CBUFFER_START(UnityPerMaterial)
        float4 _ColShadow, _ColMid, _ColLight, _ColHigh;
        float _BandMid, _BandLight, _BandHigh;
        float _MossAmount;
        float4 _MossShadow, _MossMid, _MossLight;
        float4 _Emission;
        float _FogAmount;
        float4 _FogColor;
        float _Sway, _NoOutline, _CorruptImmune;
        float _CrackGlow;
        float4 _CrackColor;
        float4 _MainTex_ST;
        float _AlphaClip;
    CBUFFER_END
    TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
    // Leaf cards: the texture is only a silhouette; colour comes from the ramp (palette).
    void ClipLeaf(float2 uv) { if (_AlphaClip > 0.5 && SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a < 0.5) discard; }

    // Foliage sway: displaces vertices above the object's origin, scaled by height. Still when corrupted.
    float3 ApplySway(float3 posWS)
    {
        if (_Sway <= 0) return posWS;
        float3 origin = TransformObjectToWorld(float3(0,0,0));
        float h = max(0, posWS.y - origin.y);
        float calm = 1.0 - NucleoCorruptionRaw(origin) * (1.0 - _CorruptImmune);
        float w = NucleoWindAt(origin) * _Sway * calm;
        posWS.x += w * h * 0.08;
        return posWS;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull [_Cull]

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionOS : TEXCOORD2; float2 uv : TEXCOORD3; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionOS = v.positionOS.xyz;
                o.uv = v.uv;
                float3 p = ApplySway(TransformObjectToWorld(v.positionOS.xyz));
                o.positionWS = p;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(p);
                return o;
            }

            float Hash(float3 p) { return frac(sin(dot(floor(p), float3(12.9898, 78.233, 37.719))) * 43758.5453); }

            float4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                ClipLeaf(i.uv);
                float3 n = normalize(i.normalWS);
                if (_AlphaClip > 0.5 && !front) n = -n; // two-sided leaves
                if (NucleoIsNormalPass())
                    return NucleoNormalOutput(n, i.positionWS, _NoOutline < 0.5);

                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float lit = saturate(dot(n, light.direction)) * light.shadowAttenuation;

                // Moss: up-facing faces, broken up by a coarse world-space hash so the edge is not a straight line.
                float mossNoise = Hash(i.positionWS * 5.0) * 0.25;
                bool moss = _MossAmount > 0 && n.y + mossNoise > 1.0 - _MossAmount;

                float3 c;
                if (moss) c = lit < _BandMid ? _MossShadow.rgb : (lit < _BandLight ? _MossMid.rgb : _MossLight.rgb);
                else c = lit < _BandMid ? _ColShadow.rgb : (lit < _BandLight ? _ColMid.rgb : (lit < _BandHigh ? _ColLight.rgb : _ColHigh.rgb));
                c *= lerp(float3(1,1,1), light.color, 0.35);
                c += _Emission.rgb;

                // Resting giant: the core's light leaks out through thin cracks that follow the body, pulsing slowly.
                if (_CrackGlow > 0.001)
                {
                    float n = NucleoValueNoise(i.positionOS * 5.0);
                    float crack = 1.0 - smoothstep(0.0, 0.05, abs(n - 0.5));
                    float pulse = 0.75 + 0.25 * sin(_Time.y * 2.4);
                    c = lerp(c, c * 0.55, _CrackGlow);                       // the stone darkens around the light
                    c += _CrackColor.rgb * crack * _CrackGlow * pulse * 1.6;
                }
                c = lerp(c, _FogColor.rgb, _FogAmount);
                c = NucleoAtmosphere(c, i.positionWS);
                float corrupt = NucleoCorruption(i.positionWS, i.positionCS.xy) * (1.0 - _CorruptImmune);
                c = NucleoCorruptApply(c, i.positionWS, corrupt, i.positionCS.xy);
                c += NucleoPurifyRim(i.positionWS, i.positionCS.xy) * float3(0.9, 1.0, 0.85) * (1.0 - _CorruptImmune);
                return float4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V2F vert(Attributes v)
            {
                V2F o;
                float3 p = ApplySway(TransformObjectToWorld(v.positionOS.xyz));
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(p, n, _LightDirection));
                #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.pos = cs; o.uv = v.uv;
                return o;
            }
            half4 frag(V2F i) : SV_Target { ClipLeaf(i.uv); return 0; }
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
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V2F vert(Attributes v) { V2F o; o.pos = TransformWorldToHClip(ApplySway(TransformObjectToWorld(v.positionOS.xyz))); o.uv = v.uv; return o; }
            half4 frag(V2F i) : SV_Target { ClipLeaf(i.uv); return 0; }
            ENDHLSL
        }
    }
}
