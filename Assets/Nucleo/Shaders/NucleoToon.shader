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
        _Current ("Slow water current on hanging strands (m of swing per m below the origin, 0 off)", Float) = 0
        _NoOutline ("Skip outlines", Float) = 0
        _CorruptImmune ("Ignore corruption", Float) = 0
        _Rim ("Rim light toward the room's opening (background shapes, 0 off)", Range(0,1)) = 0
        [Header(Outline hull (small enemies))]
        _HullWidth ("Push vertices out along the smooth normal in uv2, metres (0 off; use with Cull Front)", Float) = 0
        [Header(Cutout foliage)]
        _MainTex ("Alpha mask (leaf cards)", 2D) = "white" {}
        _AlphaClip ("Clip by the mask's alpha (0 off)", Float) = 0
        _Coverage ("Share of pixels drawn, ordered dither (1 all; the echoes of the past at 0.5: a pixel checker)", Range(0,1)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Header(Inner light)]
        _CrackGlow ("Light through the cracks (0 off)", Range(0,1)) = 0
        [Header(Clip plane)]
        _ClipPlane ("World clip plane: keep dot(xyz, p) + w >= 0 (the arena barrier sliding into the rock)", Vector) = (0,0,0,1)
        _CrackColor ("Crack light colour", Color) = (1,0.75,0.35,1)
        _CrackPulse ("Crack pulse (x speed rad/s, y depth 0-1, z sharpness)", Vector) = (2.4,0.5,1,0)
        _CrackDarken ("How much the stone darkens around the crack light (at full glow)", Range(0,1)) = 0.45
        _CrackScale ("Crack pattern frequency (per object unit)", Float) = 5
        [Header(Surface detail (rock front faces))]
        _Detail ("Rock-face detail (0 off, 1 on; needs uv = depth below top, height above underside)", Float) = 0
        _SoilShadow ("Soil shadow", Color) = (0.1,0.07,0.05,1)
        _SoilMid ("Soil mid", Color) = (0.23,0.16,0.13,1)
        _SoilLight ("Soil light", Color) = (0.35,0.24,0.17,1)
        _SoilDepth ("Soil band depth min, max (m)", Vector) = (0.8,1.3,0,0)
        _StoneShadow ("Embedded stone shadow", Color) = (0.15,0.14,0.17,1)
        _StoneMid ("Embedded stone mid", Color) = (0.25,0.23,0.27,1)
        _StoneLight ("Embedded stone light", Color) = (0.37,0.35,0.36,1)
        _StoneAmount ("Embedded stones (0..1)", Range(0,1)) = 0.5
        _RootColor ("Root colour", Color) = (0.1,0.07,0.05,1)
        _RootLight ("Root light", Color) = (0.23,0.16,0.13,1)
        _RootAmount ("Roots (0..1)", Range(0,1)) = 0.5
        _FringeAmount ("Moss fringe under ceilings (0..1)", Range(0,1)) = 0.5
        _FringeLength ("Moss fringe max length (m)", Float) = 0.6
        _DeepRock ("Boulders deep in the mass (0 flat shadow, 0.3 dim domes)", Range(0,0.6)) = 0
        [Header(Iridescent facet edges)]
        _Iris ("Edge light along the facets (0 off; needs barycentrics in the vertex colour, ProcMesh.FlatEdges)", Range(0,2)) = 0
        _IrisA ("Edge light, facets turned left (pink)", Color) = (1,0.48,0.85,1)
        _IrisB ("Edge light, facets toward the camera (cyan)", Color) = (0.44,0.91,1,1)
        _IrisC ("Edge light, facets turned right (mint)", Color) = (0.48,1,0.75,1)
        _IrisSteps ("Hue steps across the band", Float) = 5
        [Header(Own key light (hero props close to the camera, e.g. the title))]
        _OwnKey ("Own key: xyz world direction to the light, w 1 = on (no sun, no shadows, no haze or near darkening)", Vector) = (0,1,0,0)
        [Header(Heartbeat wave (the giant heart, corazon n3))]
        _BeatWave ("Wave out from the heart with each beat: x speed (m/s), y band width (m), z share up the ramp (positive: to white-hot; negative: reds to amber, ambers to white-hot), w 1 = on", Vector) = (0,0,0,0)
        _BeatOrigin ("Wave origin in object space (the heart centre; heart meshes are built in room space); w 1 = distance from uv.x", Vector) = (0,0,0,0)
        [Header(Corruption veins (venas corrupcion))]
        _CorruptVein ("x 1 = drawn only where the room is still corrupt; y pulse speed (m/s), z band (m), w period (s; 0 no pulse). uv.x = m from the origin", Vector) = (0,0,0,0)
        _VeinPhase ("Pulse phase (s): each origin its own", Float) = 0
        _VeinWarm ("Pulse colour behind the front", Color) = (0.33,0.045,0.34,1)
        _VeinHot ("Pulse colour at the front", Color) = (0.63,0.09,0.58,1)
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
        float _Sway, _NoOutline, _CorruptImmune, _Rim, _HullWidth;
        float _Current;
        float _CrackGlow;
        float4 _CrackColor;
        float4 _CrackPulse;
        float _CrackDarken, _CrackScale;
        float4 _MainTex_ST;
        float _AlphaClip;
        float _Coverage;
        float _Detail;
        float4 _SoilShadow, _SoilMid, _SoilLight, _SoilDepth;
        float4 _StoneShadow, _StoneMid, _StoneLight;
        float _StoneAmount;
        float4 _RootColor, _RootLight;
        float _RootAmount, _FringeAmount, _FringeLength, _DeepRock;
        float4 _OwnKey;
        float _Iris, _IrisSteps;
        float4 _IrisA, _IrisB, _IrisC;
        float4 _BeatWave, _BeatOrigin;
        float4 _CorruptVein, _VeinWarm, _VeinHot;
        float _VeinPhase;
        float4 _ClipPlane;
    CBUFFER_END
    TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
    // Leaf cards: the texture is only a silhouette; colour comes from the ramp (palette).
    // A part sliding into the rock (ArenaBarrier, audit row 6) is cut where it enters it, in every pass.
    void ClipPlane(float3 ws) { if (dot(_ClipPlane.xyz, ws) + _ClipPlane.w < 0.0) discard; }
    void ClipLeaf(float2 uv) { if (_AlphaClip > 0.5 && SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a < 0.5) discard; }
    // Pixel-art transparency (the echoes of mundo-vivo.md B.2): a 4x4 ordered dither on the render target's pixels, so
    // half coverage is an exact checker and the way in and out fills and empties it, never a soft alpha.
    static const float NucleoBayer4[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    void ClipCoverage(float2 pixel)
    {
        if (_Coverage >= 0.999) return;
        uint2 p = uint2(pixel) & 3;
        if ((NucleoBayer4[p.y * 4 + p.x] + 0.5) / 16.0 >= _Coverage) discard;
    }

    // Foliage sway: displaces vertices above the object's origin, scaled by height. Still when corrupted.
    float3 ApplySway(float3 posWS)
    {
        // hanging strands under the water sway in a slow current: a wave running down from where they hang
        if (_Current > 0.0)
        {
            float3 o = TransformObjectToWorld(float3(0,0,0));
            float h = max(0.0, o.y - posWS.y);
            float ph = _Time.y * 0.8 + o.x * 0.37 + o.z * 0.53 - h * 1.4;
            posWS.x += _Current * h * (0.7 * sin(ph) + 0.3 * sin(ph * 1.9 + 1.7));
        }
        if (_Sway <= 0) return posWS;
        float3 origin = TransformObjectToWorld(float3(0,0,0));
        float h = max(0, posWS.y - origin.y);
        float calm = 1.0 - NucleoCorruptionRaw(origin) * (1.0 - _CorruptImmune);
        float w = NucleoWindAt(origin) * _Sway * calm;
        float wake = NucleoWakeAt(origin); // the golem walked through or landed near (RoomLife)
        float gust = NucleoGustAt(origin) * saturate(_Sway * 2.5) * calm; // a gust (WorldMotion)
        posWS.x += w * h * 0.08 + wake * h + gust * h;
        posWS.y -= (abs(wake) * 0.35 + abs(gust) * 0.3) * h; // the stem keeps its length as it leans
        return posWS;
    }

    // ---- Rock-face detail -------------------------------------------------------------------------------------------
    // Painted-looking front faces of the room's rock, all in palette colours (the ramp, moss, soil, stone, root):
    // a soil band under every walkable top (strata, embedded pebbles, hanging roots, ragged lower edge), below it
    // chunky stone slabs (Voronoi cells) with dark cracks, a lit upper bevel and moss on their tops, and a ragged moss
    // fringe hanging from every ceiling's underside. uv.x = metres below the walkable top above, uv.y = metres above
    // the underside below (both large when far from any).
    float2 DetailHash2(float2 p) { return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453); }

    // Voronoi: x = F1, y = F2 - F1 (crack distance), zw = id of the nearest cell.
    float4 DetailVoronoi(float2 p, out float2 toCenter)
    {
        float2 i = floor(p), f = frac(p);
        float f1 = 8, f2 = 8; float2 id = 0; toCenter = 0;
        [unroll] for (int y = -1; y <= 1; y++)
        [unroll] for (int x = -1; x <= 1; x++)
        {
            float2 g = float2(x, y);
            float2 o = 0.15 + 0.7 * DetailHash2(i + g);
            float2 r = g + o - f;
            float d = dot(r, r);
            if (d < f1) { f2 = f1; f1 = d; id = i + g; toCenter = r; }
            else if (d < f2) f2 = d;
        }
        return float4(sqrt(f1), sqrt(f2) - sqrt(f1), id);
    }

    static const float2 DetailSlabScale = float2(0.42, 0.56); // rock boulders per metre (wider than tall)
    static const float DetailPixel = 0.0625;      // ~1 low-res pixel at the game zoom (m); features stay >= 2 of these
    static const float DetailStoneCells = 1.7;    // stone cells per metre (one candidate stone per cell)

    // Signed distance-like value of the embedded stone at q (< 0 inside), the pixel's offset from its centre in stone
    // radii (for the shading) and a per-stone hash. Each stone gets its own size, squash, tilt and lumpy outline, so no
    // two are alike; most are pebbles, a few are big.
    float SoilStone(float2 q, out float2 local, out float3 h)
    {
        float2 tc; float4 v = DetailVoronoi(q * DetailStoneCells + 17.0, tc);
        h = float3(DetailHash2(v.zw), DetailHash2(v.zw + 3.3).x);
        float ang = (h.z - 0.5) * 1.2;                                 // tilt, radians
        float2 r = -tc / DetailStoneCells;                             // metres from the stone's centre
        float cs = cos(ang), sn = sin(ang);
        float2 rr = float2(r.x * cs - r.y * sn, r.x * sn + r.y * cs);
        float size = 0.11 + 0.17 * h.y * h.y;
        rr.y /= 0.5 + 0.4 * h.x;                                       // settled stones are wider than tall
        float lump = (NucleoValueNoise(float3(q * 8.0, h.x * 17.0)) - 0.5) * 0.05;
        local = r / size;
        bool pick = h.x * 0.8 + h.z * 0.2 < _StoneAmount;
        return pick ? length(rr) - size + lump : 1.0;
    }

    // The soil band under a walkable top. top = metres below the top, soilEdge = depth of the band here.
    // Grass and moss drip over the lip, then soft clods (no ruled strata), a few short broken seams that wave, roots,
    // varied stones, all darkening with depth. No per-pixel grain: every feature spans >= 2 low-res pixels.
    float3 SoilBand(float2 q, float top, float soilEdge)
    {
        float t = saturate(top / max(soilEdge, 0.01));                 // 0 under the grass, 1 at the band's bottom
        // turf hanging over the lip: 2-px columns of different lengths with a darker tip, then the turf's shadow
        float col = floor(q.x / (DetailPixel * 2.0));
        float dh = DetailHash2(float2(col, 41.0)).x;
        float drip = 0.05 + 0.26 * dh * dh * dh * dh + 0.12 * NucleoValueNoise(float3(q.x * 3.1, 2.0, 4.0));
        if (top < drip) return top < drip - DetailPixel * 1.5 ? _MossMid.rgb : _MossShadow.rgb;
        if (top < drip + DetailPixel * 1.2) return _SoilShadow.rgb;

        // warped depth, so nothing runs ruler-straight
        float w1 = NucleoValueNoise(float3(q.x * 0.8, 1.0, 21.0)) - 0.5;
        float w2 = NucleoValueNoise(float3(q.x * 2.4, q.y * 1.1, 23.0)) - 0.5;
        float s = top + w1 * 0.24 + w2 * 0.1;
        // clods: soft lumps, wider than tall; depth pulls everything darker (light clods high, dark ones low)
        float clod = NucleoValueNoise(float3(q.x * 2.2, q.y * 4.2 + w1 * 2.0, 27.0));
        float clod2 = NucleoValueNoise(float3(q.x * 4.1 + 5.0, q.y * 6.5, 29.0));
        float k = clod * 0.7 + clod2 * 0.3 - t * 0.4;
        float3 c = k > 0.4 ? _SoilLight.rgb : (k > -0.08 ? _SoilMid.rgb : _SoilShadow.rgb);
        // a few short broken seams following the warped depth
        float seamRow = s * 2.1 + 0.3;
        float seamMask = NucleoValueNoise(float3(q.x * 1.6, floor(seamRow), 31.0));
        if (seamMask > 0.7 && abs(frac(seamRow) - 0.5) < DetailPixel * 1.05 && t > 0.2 && t < 0.9) c = _SoilShadow.rgb;

        // roots hanging from the turf: wiggling, tapering, few
        float rx = q.x * 1.1 + 1.1 * (NucleoValueNoise(float3(q.y * 2.2, q.x * 0.3, 11.0)) - 0.5);
        float rootLen = soilEdge * (0.35 + 0.6 * DetailHash2(float2(floor(rx), 8.0)).y);
        float rootW = max(0.07 * (1.0 - saturate(top / max(rootLen, 0.01))), 0.035);
        if (DetailHash2(float2(floor(rx), 7.0)).x < _RootAmount * 0.8 && abs(frac(rx) - 0.5) < rootW && top < rootLen)
            c = frac(rx) - 0.5 < rootW * 0.3 ? _RootLight.rgb : _RootColor.rgb;

        // stones: dark rim, lit upper-left, shaded underside, moss on the top of some where the biome is mossy
        float2 local; float3 h;
        float d = SoilStone(q, local, h);
        if (d < 0.0 && top > drip + 0.1)
        {
            float shade = local.y * 0.8 - local.x * 0.35 + (h.x - 0.5) * 0.4;
            float3 sc = shade > 0.35 ? _StoneLight.rgb : (shade < -0.3 ? _StoneShadow.rgb : _StoneMid.rgb);
            if (_MossAmount > 0.5 && h.y > 0.55 && local.y > 0.45) sc = _MossShadow.rgb;
            c = d > -DetailPixel * 0.9 ? _SoilShadow.rgb : sc;
        }
        // the lower edge: a dark seam into the rock
        if (soilEdge - top < DetailPixel * 1.4) c = _SoilShadow.rgb;
        return c;
    }

    // The rock under the soil (and around every ceiling): calm, solid masses, not plates. Large boulders from a
    // domain-warped Voronoi, each shaded as a soft dome lit from the upper left in at most three value bands (shadow,
    // mid, a little light); the mass darkens with distance from the air (its bottom and inside sink into the shadow).
    // Only some boulder seams show, as a dark crack with a lit ledge on its upper side; moss clings to a few boulder
    // tops near the air. below = metres below the soil band, under = metres above the underside below.
    float3 RockMass(float2 q, float below, float under, float wobble)
    {
        float edgeDist = min(below, under);
        float near = 1.0 - saturate((edgeDist - 0.6) / 3.2);          // 1 near the air, 0 deep in the mass
        // deep in the mass the boulders stay as dim domes (their lit caps one step up) instead of a flat black fill:
        // the rock beside a shaft or over a hall keeps its shape (salas-flojas)
        near = max(near, _DeepRock);
        if (near <= 0.0) return _ColShadow.rgb;
        // warp: boulder outlines bend and wander instead of running straight between cell centres
        float2 warp = float2(NucleoValueNoise(float3(q * 0.45, 41.0)), NucleoValueNoise(float3(q * 0.45, 43.0))) - 0.5;
        float2 wq = q + warp * 1.4;
        float2 rc; float4 bv = DetailVoronoi(wq * DetailSlabScale + 3.0, rc);
        float3 bh = float3(DetailHash2(bv.zw + 5.0), DetailHash2(bv.zw + 9.0).x);
        // rc points from the pixel to the boulder's centre (cell units): the dome's lit side is up and to the left
        float2 off = -rc / 0.55;
        float dome = dot(off, float2(-0.45, 0.89)) - dot(off, off) * 0.35;
        float v = dome * 0.55 + (bh.x - 0.5) * 0.35 + (near - 0.75) * 1.1
                + (NucleoValueNoise(float3(q * 0.9, 47.0)) - 0.5) * 0.3;
        // seams: only where a slow mask lets them through, so most boulders merge into one mass
        float seam = bv.y / DetailSlabScale.y;
        float seamOn = step(0.55, NucleoValueNoise(float3(q * 0.55, 53.0))) * step(0.3, near);
        // ledge: the upper lip of a boulder under an open seam is a broad lit shelf (a band, never a 1-px outline)
        v += seamOn * step(seam, 0.35) * step(0.3, off.y) * 0.3;
        float3 c = v > 0.45 ? _ColLight.rgb : (v > -0.05 ? _ColMid.rgb : _ColShadow.rgb);
        if (seamOn > 0.5 && seam < DetailPixel * 1.6 && off.y < 0.6) return _ColShadow.rgb;  // the crack itself
        // moss on a few boulder tops near the air, ragged edge
        if (_MossAmount > 0 && bh.y < _MossAmount * near * 0.9 && off.y > 0.3 + 0.25 * wobble && seam < 0.45 + 0.15 * wobble)
            c = off.x < 0.1 ? _MossMid.rgb : _MossShadow.rgb;
        return c;
    }

    float3 RockFaceDetail(float3 baseLitless, float3 p, float2 uv, float lit)
    {
        float2 q = p.xy;
        float top = uv.x, under = uv.y;
        float wob = NucleoValueNoise(float3(q.x * 1.3, 0.5, 7.0)) - 0.5;
        float wob2 = NucleoValueNoise(float3(q.x * 4.7, 1.5, 3.0)) - 0.5;

        // --- moss fringe hanging under ceilings: ragged, some strands longer
        // in clumps along the ceiling with thin bare stretches between (auditoria 2026-12-05 row 13: an even fringe
        // read as a comb along a straight slab)
        float strand = DetailHash2(float2(floor(q.x * 9.0), 3.0)).x;
        float clump = saturate(NucleoValueNoise(float3(q.x * 0.31, 4.0, 2.0)) * 2.2 - 0.55);
        float fringeLen = _FringeAmount * (0.05 + (0.07 + _FringeLength * strand * strand * (0.4 + 0.6 * NucleoValueNoise(float3(q.x * 0.8, 9.0, 1.0)))) * clump * 1.35);
        if (under < fringeLen)
            return under < fringeLen * 0.45 ? _MossMid.rgb : (under < fringeLen - 0.04 ? _MossShadow.rgb : _ColShadow.rgb);

        // --- soil band under every walkable top
        float soilEdge = lerp(_SoilDepth.x, _SoilDepth.y, saturate(0.5 + wob * 1.4)) + wob2 * 0.12;
        if (top < soilEdge) return SoilBand(q, top, soilEdge);

        return RockMass(q, top - soilEdge, under, wob2);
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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float3 smoothN : TEXCOORD2; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionOS : TEXCOORD2; float2 uv : TEXCOORD3; float3 bary : TEXCOORD4; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionOS = v.positionOS.xyz;
                o.uv = v.uv;
                o.bary = v.color.rgb;
                float3 p = ApplySway(TransformObjectToWorld(v.positionOS.xyz));
                // Outline hull: a back-face copy pushed out by a fixed world width along the welded (smooth) normal, so
                // split hard-edge vertices move together and the shell has no cracks. Width in metres: ~1 game pixel.
                float3 sn = TransformObjectToWorldDir(v.smoothN, false);
                p += _HullWidth * sn * rsqrt(max(dot(sn, sn), 1e-8));
                o.positionWS = p;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(p);
                return o;
            }

            float Hash(float3 p) { return frac(sin(dot(floor(p), float3(12.9898, 78.233, 37.719))) * 43758.5453); }

            float4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                ClipLeaf(i.uv);
                ClipCoverage(i.positionCS.xy);
                ClipPlane(i.positionWS);
                // a corruption vein exists only where the room is still corrupt: the purification wave sweeps it away
                // with the drain; it reaches a little past the drain into the zone's ragged border, thinning out there in
                // a dither (both passes, so no ghost outline)
                if (_CorruptVein.x > 0.5 && NucleoCorruptionRaw(i.positionWS) < 0.02 + 0.1 * Bayer4(i.positionCS.xy)) discard;
                float3 n = normalize(i.normalWS);
                if (_AlphaClip > 0.5 && !front) n = -n; // two-sided leaves
                if (NucleoIsNormalPass())
                    return NucleoNormalOutput(n, i.positionWS, _NoOutline < 0.5);

                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                bool own = _OwnKey.w > 0.5; // a hero prop lit by its own key (the title's letters)
                float lit = own ? saturate(dot(n, normalize(_OwnKey.xyz))) : saturate(dot(n, light.direction)) * light.shadowAttenuation;
                // under the water (bajo-agua): the surface's caustics lift a face a step up its own ramp
                float caustic = own ? 0.0 : NucleoCaustics(i.positionWS, n);
                lit = saturate(lit + caustic * 0.5);

                // Moss: up-facing faces, broken up by a coarse world-space hash so the edge is not a straight line.
                float mossNoise = Hash(i.positionWS * 5.0) * 0.25;
                bool moss = _MossAmount > 0 && n.y + mossNoise > 1.0 - _MossAmount;

                float3 c;
                if (moss) c = lit < _BandMid ? _MossShadow.rgb : (lit < _BandLight ? _MossMid.rgb : _MossLight.rgb);
                else c = lit < _BandMid ? _ColShadow.rgb : (lit < _BandLight ? _ColMid.rgb : (lit < _BandHigh ? _ColLight.rgb : _ColHigh.rgb));
                if (_Detail > 0.5) c = RockFaceDetail(c, i.positionWS, i.uv, lit);
                // the caustic band: toward the biome's caustic colour, a palette entry of the water's own family, so the
                // composite keeps the hue (adding light to the floor's moss snapped it to teal and amber)
                c = lerp(c, _NucleoCausticColor.rgb, saturate(caustic) * 0.75);
                if (!own) c *= lerp(float3(1,1,1), light.color, 0.35);
                // heartbeat (WorldMotion): what glows glows a little more and reddens, without washing out its facets
                float beatK = _NucleoBeat.w * saturate(dot(_Emission.rgb, 3.0));
                c = c * (1.0 + _NucleoBeat.rgb * beatK * 0.45) + _Emission.rgb * (1.0 + 0.3 * _NucleoBeat.w);
                // the giant's heart (corazon-n3): with each beat a band of light runs out from the heart along what carries it
                // (its seams, the veins), in flat steps; the second thump sends a second, weaker band
                if (_BeatWave.w > 0.5 && _NucleoBeatClock.x >= 0.0)
                {
                    // w 1: the distance is carried in uv.x (m along the heart's seams from its centre, or a plate's
                    // distance), so inside the heart the pulse runs along the seams, never as a ring across it
                    float d = _BeatOrigin.w > 0.5 ? i.uv.x : distance(i.positionOS.xy, _BeatOrigin.xy);
                    float bw = max(_BeatWave.y, 0.1);
                    float2 lag = float2(_NucleoBeatClock.x, _NucleoBeatClock.x - _NucleoBeatClock.y) * _BeatWave.x - d;
                    float2 on = step(0.0, lag) * step(lag, bw);
                    float2 band = on * (1.0 - floor(saturate(lag / bw) * 3.0) / 3.0); // 1, 2/3, 1/3: the front brightest
                    float wave = (band.x + band.y * _NucleoBeatClock.z) * abs(_BeatWave.z) * saturate(_NucleoBeatClock.w);
                    // up the heart's ramp (5a0a10, e03a1a, ffb040, fff0c0), never off it: brighter reds read pink and
                    // brighter ambers yellow-green once the composite snaps them to the palette. z > 0 (the veins'
                    // light): toward white-hot; z < 0 (the heart's pieces): reds toward amber, ambers toward white-hot
                    float3 hot = float3(1.0, 0.871, 0.527), amber = float3(1.0, 0.434, 0.051);
                    float3 to = _BeatWave.z > 0.0 || c.g > 0.12 ? hot : amber;
                    c = lerp(c, to, saturate(wave));
                }

                // corruption veins: a pulse runs out along them from their origin (uv.x = m from it), each origin on its own
                // clock; two exact palette steps (behind the front, at the front), never a blend
                if (_CorruptVein.w > 0.01)
                {
                    float lag = fmod(_Time.y + _VeinPhase, _CorruptVein.w) * _CorruptVein.y - i.uv.x;
                    if (lag >= 0.0 && lag <= _CorruptVein.z) c = lag < _CorruptVein.z * 0.34 ? _VeinHot.rgb : _VeinWarm.rgb;
                }

                // Resting giant: the core's light leaks out through thin cracks that follow the body, pulsing slowly.
                if (_CrackGlow > 0.001)
                {
                    float n = NucleoValueNoise(i.positionOS * _CrackScale);
                    float crack = 1.0 - smoothstep(0.0, 0.05, abs(n - 0.5));
                    // x speed, y depth, z sharpness (1 = sine; higher = mostly dim with a slow, heavy swell)
                    float wave = pow(0.5 + 0.5 * sin(_Time.y * _CrackPulse.x), max(_CrackPulse.z, 0.01));
                    float pulse = 1.0 - _CrackPulse.y * (1.0 - wave);
                    c = lerp(c, c * (1.0 - _CrackDarken), _CrackGlow);                       // the stone darkens around the light
                    c += _CrackColor.rgb * crack * _CrackGlow * pulse * 1.6;
                }
                // Iridescent crystal (the Lagos, arte-zonas, after the developer's reference): the facets' edges catch a
                // light whose hue runs, in flat steps, from pink on facets turned left through cyan to mint on facets
                // turned right; a thin streak of the same light inside each facet near one edge; edge-on facets take a
                // little of the hue. One low-res pixel wide (fwidth of the barycentrics baked by ProcMesh.FlatEdges).
                if (_Iris > 0.001)
                {
                    float nx = mul((float3x3)UNITY_MATRIX_V, n).x;
                    float steps = max(_IrisSteps, 2.0);
                    float t = floor(saturate(nx * 0.75 + 0.5) * steps + 0.5) / steps; // 0.75: most facets reach the pink or the mint end
                    // alive (CrystalLife, NucleoCommon.hlsl): the ramp slides a whole step or two now and then, mirrored
                    // at its ends; the glow pulses in flat levels; the edges hum; a glint runs up one family of edges
                    float3 orgWS = TransformObjectToWorld(float3(0, 0, 0));
                    float cseed = CrystalSeed(orgWS);
                    t += CrystalShimmer(cseed) / steps;
                    t = 1.0 - abs(1.0 - abs(t));
                    float pulse = CrystalPulse(cseed);
                    c += _Emission.rgb * (pulse - 1.0);
                    float3 hue = t < 0.5 ? lerp(_IrisA.rgb, _IrisB.rgb, t * 2.0) : lerp(_IrisB.rgb, _IrisC.rgb, t * 2.0 - 1.0);
                    float3 fw = max(fwidth(i.bary), 1e-4);
                    float3 e3 = step(i.bary, fw * 1.05);
                    float edge = max(e3.x, max(e3.y, e3.z));
                    float streak = step(abs(i.bary.y - 0.16), fw.y * 0.5) * step(0.12, i.bary.x) * step(0.12, i.bary.z);
                    float side = step(0.55, abs(nx));
                    c = lerp(c, hue * 0.75 + c * 0.25, 0.3 * side * saturate(_Iris));
                    c = lerp(c, hue * (0.9 + 0.3 * _Iris) * pulse * CrystalHum(cseed), saturate(max(edge, streak * 0.6) * _Iris));
                    float glint = e3.x * CrystalGlint(cseed, orgWS.y - i.positionWS.y);
                    c = lerp(c, lerp(_IrisB.rgb, float3(1, 1, 1), 0.6) * 1.3, saturate(glint));
                }
                c = lerp(c, _FogColor.rgb, _FogAmount);
                // rim light toward the opening: one lighter band on the lit edge of background silhouettes
                float rim = NucleoOpeningRim(n, i.positionWS, _Rim);
                c = lerp(c, lerp(_ColHigh.rgb, _NucleoOpeningColor.rgb, 0.5), rim);
                // corruption first, then the haze over it: behind the play plane it is a quiet stain in the fog
                float corrupt = NucleoCorruption(i.positionWS, i.positionCS.xy) * (1.0 - _CorruptImmune);
                c = NucleoCorruptApplyDepth(c, i.positionWS, corrupt, i.positionCS.xy, NucleoBehindPlane(i.positionWS));
                if (!own) c = NucleoAtmosphere(c, i.positionWS, i.positionCS.xy);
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
            struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; };
            V2F vert(Attributes v)
            {
                V2F o;
                float3 p = ApplySway(TransformObjectToWorld(v.positionOS.xyz));
                o.ws = p;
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
            half4 frag(V2F i) : SV_Target { ClipLeaf(i.uv); ClipCoverage(i.pos.xy); ClipPlane(i.ws); return 0; }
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
            struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; };
            V2F vert(Attributes v) { V2F o; o.ws = ApplySway(TransformObjectToWorld(v.positionOS.xyz)); o.pos = TransformWorldToHClip(o.ws); o.uv = v.uv; return o; }
            half4 frag(V2F i) : SV_Target { ClipLeaf(i.uv); ClipCoverage(i.pos.xy); ClipPlane(i.ws); return 0; }
            ENDHLSL
        }
    }
}
