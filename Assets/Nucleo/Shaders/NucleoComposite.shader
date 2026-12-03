// Nucleo — final composite of the pixel rig, drawn on a screen-sized quad.
// Upscales the low-res colour target by an integer factor (nearest), applies the sub-texel camera offset so scrolling is
// smooth while the world stays on the pixel grid, computes outlines from the normal+depth target (t3ssel8r style:
// depth edges darken the near side, convex normal creases lighten), paints the banded sky behind everything and snaps
// every pixel to the limited palette (nearest in OKLab). Pixels behind the play plane snap to the biome's background
// palette instead (one hue family for every depth band, design/arte/capas-de-vida.md) unless the full palette is clearly
// closer (fireflies, rays, warm accents keep their colour).
// Target: URP 17 (Unity 6.6), any. Cost: one quad, 5 point loads + a palette loop per screen pixel. No variants.
Shader "Nucleo/Composite"
{
    Properties
    {
        _DepthEdge ("Depth jump for an outline (fraction of far)", Float) = 0.004
        _NormalEdge ("Normal crease threshold (dot)", Range(0,1)) = 0.75
        _OutlineDark ("Outline darkening", Range(0,1)) = 0.55
        _CreaseLight ("Crease lightening", Range(1,2)) = 1.3
        _PaletteOn ("Palette snap", Float) = 1
        _Vignette ("Edge darkening", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" }
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            Name "Composite"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NucleoCommon.hlsl"

            #define MAX_PALETTE 96
            TEXTURE2D(_NucleoColorTex);
            TEXTURE2D(_NucleoNormalTex);
            float4 _NucleoLowSize;      // xy low-res target size (incl. 1px margin), zw 1/size
            float4 _NucleoScreenMap;    // x scale (screen px per low px), y unused, zw origin in screen px
            float4 _NucleoSubOffset;    // xy sub-texel camera offset in low px, zw camera texel position (for sky drift)
            float4 _NucleoPalLab[MAX_PALETTE];
            float4 _NucleoPalLin[MAX_PALETTE];
            int _NucleoPalCount;
            float4 _NucleoSky[6];       // linear sky bands, top to horizon
            #define MAX_BACK_PALETTE 32
            float4 _NucleoBackLab[MAX_BACK_PALETTE];
            float4 _NucleoBackLin[MAX_BACK_PALETTE];
            int _NucleoBackCount;
            float4 _NucleoBackParams;   // x view depth (m) from which a pixel is background, y tolerance (weighted OKLab dist^2), z vignette spared

            CBUFFER_START(UnityPerMaterial)
                float _DepthEdge, _NormalEdge, _OutlineDark, _CreaseLight, _PaletteOn, _Vignette;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = v.uv; return o; }

            float3 LinearToOklab(float3 c)
            {
                float l = 0.4122214708 * c.r + 0.5363325363 * c.g + 0.0514459929 * c.b;
                float m = 0.2119034982 * c.r + 0.6806995451 * c.g + 0.1073969566 * c.b;
                float s = 0.0883024619 * c.r + 0.2817188376 * c.g + 0.6299787005 * c.b;
                l = pow(max(l, 0), 1.0 / 3.0); m = pow(max(m, 0), 1.0 / 3.0); s = pow(max(s, 0), 1.0 / 3.0);
                return float3(0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
                              1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
                              0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
            }

            float3 SnapToPalette(float3 lin, bool back)
            {
                float3 lab = LinearToOklab(lin);
                float best = 1e9; float3 res = lin;
                for (int k = 0; k < _NucleoPalCount; k++)
                {
                    float3 d = lab - _NucleoPalLab[k].xyz;
                    d.x *= 1.4; // lightness matters more than chroma for reading shapes
                    float e = dot(d, d);
                    if (e < best) { best = e; res = _NucleoPalLin[k].rgb; }
                }
                if (!back) return res;
                // background: the band family wins unless the full palette is clearly closer
                float bestB = 1e9; float3 resB = res;
                for (int b = 0; b < _NucleoBackCount; b++)
                {
                    float3 d = lab - _NucleoBackLab[b].xyz;
                    d.x *= 1.4;
                    float e = dot(d, d);
                    if (e < bestB) { bestB = e; resB = _NucleoBackLin[b].rgb; }
                }
                return bestB <= best + _NucleoBackParams.y ? resB : res;
            }

            float4 LoadN(int2 p) { return LOAD_TEXTURE2D(_NucleoNormalTex, clamp(p, int2(0,0), int2(_NucleoLowSize.xy) - 1)); }

            // ---- Art direction round 2 (dev-only, ArtVariant / Resources/variantes-arte.json). _NucleoArt.x: 0 = A (off,
            // nothing below runs), 1 = B "light that tells the story", 2 = C "depth of frame". Values all come from data.
            float4 _NucleoArt, _NucleoArtKey, _NucleoArtShaft, _NucleoArtWarm, _NucleoArtCool, _NucleoArtGrade, _NucleoArtRim, _NucleoArtRimP;
            float4 _NucleoArtPlane, _NucleoArtBandEdge, _NucleoArtBandMix, _NucleoArtHaze, _NucleoArtFg, _NucleoArtFgCol, _NucleoArtFgRim;
            float ArtHash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }
            float ArtNoise(float x) { float i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(ArtHash(i), ArtHash(i + 1), f); }
            float ArtLum(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }
            float3 ArtHue(float3 c) { return c / max(ArtLum(c), 1e-3); }

            // B: stepped key light from above, warm shafts, contrast, cool shadows / warm lights, corruption darkened, warm rim.
            float3 ArtLight(float3 col, int2 p, float dM, bool sky)
            {
                float2 u = (float2(p) + 0.5) / _NucleoLowSize.xy;
                float2 d = float2((u.x - _NucleoArtKey.x) * _NucleoLowSize.x / _NucleoLowSize.y, u.y - _NucleoArtKey.y);
                float dist = length(d), steps = _NucleoArtKey.w;
                float keyB = floor(saturate(1.0 - dist / 1.7) * steps + 0.5) / steps;          // stepped: bands, not a gradient
                float lum0 = ArtLum(col);
                float corr = saturate((max(col.r, col.b) - col.g) * 6.0) * (1.0 - smoothstep(0.03, 0.2, lum0));
                col *= lerp(1.0 - _NucleoArtKey.z, 1.0 + _NucleoArtKey.z * 0.5, keyB);
                // light shafts fanning down from the key (weaker on the play plane, weaker without an opening)
                float a = atan2(d.x, -d.y);
                float stripe = frac(a / 3.14159 * _NucleoArtShaft.y + ArtNoise(a * 5.0) * 0.6);
                float along = floor(saturate(1.2 - dist / 1.35) * 3.0 + 0.5) / 3.0;
                float onPlane = !sky && dM < _NucleoArtRimP.y ? _NucleoArtGrade.w : 1.0;
                float opened = _NucleoOpening.w > 0.001 ? 1.0 : _NucleoArtShaft.w;
                float shaft = (stripe < _NucleoArtShaft.z ? 1.0 : 0.0) * along * _NucleoArtShaft.x * onPlane * opened;
                col += _NucleoArtWarm.rgb * shaft * 0.22;
                // contrast around the pivot, then split tone
                float lum = ArtLum(col), piv = _NucleoArtGrade.y;
                float nl = max(lum * _NucleoArtRimP.w, piv + (lum - piv) * _NucleoArtGrade.x);
                col *= nl / max(lum, 1e-4);
                float sh = 1.0 - smoothstep(piv * 0.3, piv * 1.4, nl), hi = smoothstep(piv * 0.9, piv * 3.0, nl);
                col = lerp(col, ArtHue(_NucleoArtCool.rgb) * nl, sh * _NucleoArtCool.a);
                col = lerp(col, ArtHue(_NucleoArtWarm.rgb) * nl, hi * _NucleoArtWarm.a);
                col *= 1.0 - _NucleoArtGrade.z * corr;                                          // corruption: light taken away
                // warm rim on the top edge of near things (golem, playable ground)
                if (!sky && dM < _NucleoArtRimP.y && dM > _NucleoArtRimP.z)
                {
                    float up1 = abs(LoadN(p + int2(0, 1)).a) * NUCLEO_FAR, up2 = abs(LoadN(p + int2(0, 2)).a) * NUCLEO_FAR;
                    float side = abs(LoadN(p + int2(u.x < _NucleoArtKey.x ? 1 : -1, 0)).a) * NUCLEO_FAR;
                    float rimK = up1 - dM > _NucleoArtRimP.x ? 1.0 : (up2 - dM > _NucleoArtRimP.x ? 0.55 : (side - dM > _NucleoArtRimP.x ? 0.6 : 0.0));
                    col = lerp(col, _NucleoArtRim.rgb * 1.15, rimK * _NucleoArtRim.a);
                }
                return col;
            }

            // C: is this low-res pixel inside the dark foreground frame? (screen-edge trunks, corner canopy, hanging strands,
            // bottom-corner mounds; they scroll with the camera faster than the world)
            bool ArtFgInside(float x, float y)
            {
                float W = _NucleoLowSize.x, H = _NucleoLowSize.y;
                float fx = x + _NucleoSubOffset.z * _NucleoArtFg.w, fy = y + _NucleoSubOffset.w * _NucleoArtFg.w;
                float bx = floor(fx / 2.0) * 2.0, by = floor(fy / 2.0) * 2.0;                  // 2 px steps: drawn, not noisy
                float edge = min(x, W - 1 - x);
                // left: one big trunk (bulges, a knot), thin near the ground the golem walks on
                float taper = lerp(0.45, 1.25, y / H);
                float trunk = _NucleoArtFg.x * W * taper * (0.6 + 0.4 * ArtNoise(by / 38.0 + 3.0) + 0.25 * ArtNoise(by / 9.0 + 1.0));
                if (x < trunk) return true;
                // right: a slimmer hanging root, swinging, from the top down to the middle of the screen
                float rootW = _NucleoArtFg.x * W * _NucleoArtHaze.y * (0.7 + 0.3 * ArtNoise(by / 12.0 + 41.0));
                float rootX = W - 1 - rootW - 6.0 * ArtNoise(by / 30.0 + 9.0);
                if (x > rootX && y > H * (0.42 + 0.1 * ArtNoise(fx / 40.0))) return true;
                if (W - 1 - x < 3.0 + 2.0 * ArtNoise(by / 7.0)) return true;
                // top: a rock lip, deep in the corners, blocky steps of 4 px
                float corner = pow(saturate(1.0 - edge / (W * 0.36)), 1.5);
                float cx4 = floor(fx / 4.0) * 4.0;
                float lip = H * (_NucleoArtHaze.z + _NucleoArtFg.y * corner) * (0.45 + 0.4 * ArtNoise(cx4 / 23.0) + 0.15 * ArtHash(cx4));
                if (H - 1 - y < lip) return true;
                // a few hanging strands from the lip in the corners
                float cell = floor(fx / 7.0);
                if (ArtHash(cell + 0.5) > 0.6 && frac(fx / 7.0) < 0.3 && H - 1 - y < lip + H * 0.22 * corner * ArtHash(cell + 9.1)) return true;
                // bottom corners: root and rock mounds below the play ground
                float cornerB = pow(saturate(1.0 - edge / (W * 0.24)), 1.3);
                if (y < H * _NucleoArtFg.z * cornerB * (0.5 + 0.35 * ArtNoise(floor(fx / 3.0) * 3.0 / 14.0 + 13.0) + 0.15 * ArtHash(floor(fx / 3.0)))) return true;
                return false;
            }

            // C: saturated, contrasted play plane; stepped atmospheric perspective behind it; dark frame in front.
            float3 ArtDepth(float3 col, int2 p, float dM, bool sky)
            {
                if (!sky)
                {
                    float pl = 1.0 - smoothstep(_NucleoArtPlane.y * 0.6, _NucleoArtPlane.y, abs(dM - _NucleoArtPlane.x));
                    float l = ArtLum(col);
                    col = lerp(l.xxx, col, lerp(1.0, _NucleoArtPlane.z, pl));
                    col = max(0.0, (col - 0.1) * lerp(1.0, _NucleoArtPlane.w, pl) + 0.1);
                    float hz = dM > _NucleoArtBandEdge.w ? _NucleoArtBandMix.w : dM > _NucleoArtBandEdge.z ? _NucleoArtBandMix.z
                              : dM > _NucleoArtBandEdge.y ? _NucleoArtBandMix.y : dM > _NucleoArtBandEdge.x ? _NucleoArtBandMix.x : 0.0;
                    col = lerp(col, _NucleoFogColor.rgb * _NucleoArtHaze.x, hz);
                }
                if (ArtFgInside(p.x, p.y))
                {
                    bool rim = !ArtFgInside(p.x + 1, p.y) || !ArtFgInside(p.x - 1, p.y) || !ArtFgInside(p.x, p.y - 1) || !ArtFgInside(p.x, p.y + 1);
                    col = rim ? _NucleoArtFgRim.rgb : _NucleoArtFgCol.rgb;
                }
                return col;
            }

            // Banded sky with a little ordered dither between bands, plus a few drifting pixel clouds.
            float3 Sky(int2 p)
            {
                float v = saturate((float)p.y / _NucleoLowSize.y); // 0 bottom, 1 top
                float f = (1.0 - v) * 5.0 + 0.15;
                float b = floor(f); float fr = f - b;
                if (fr > 0.75 && Bayer4(float2(p)) < (fr - 0.75) * 4.0) b += 1;
                float3 c = _NucleoSky[(int)clamp(b, 0, 5)].rgb;
                // Clouds: union of flattened circles in sky space (moves at a fraction of camera speed).
                float2 q = float2(p) + float2(_NucleoSubOffset.z * 0.2 + _Time.y * 2.0, 0);
                float cloud = 0;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float2 cc = float2(fmod(70.0 + k * 157.0, 640.0), _NucleoLowSize.y * (0.72 + 0.07 * ((k * 5) % 3)));
                    float2 d = q - cc; d.x = fmod(d.x + 3200.0, 640.0) - 320.0;
                    float2 e = d / float2(34.0 + k * 6.0, 7.0 + (k % 2) * 3.0);
                    cloud = max(cloud, 1.0 - dot(e, e));
                    float2 e2 = (d - float2(14.0, 5.0)) / float2(18.0, 7.0);
                    cloud = max(cloud, 1.0 - dot(e2, e2));
                }
                if (cloud > 0.25) c = _NucleoSky[5].rgb * 1.08;
                else if (cloud > 0.0) c = lerp(c, _NucleoSky[5].rgb, 0.55);
                return c;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 screenPx = i.uv * _ScreenParams.xy;
                float2 lowF = (screenPx - _NucleoScreenMap.zw) / _NucleoScreenMap.x + 1.0 + _NucleoSubOffset.xy;
                int2 p = int2(floor(lowF));
                if (any(p < 0) || any(p >= int2(_NucleoLowSize.xy))) return float4(0,0,0,1);

                float3 col = LOAD_TEXTURE2D(_NucleoColorTex, p).rgb;
                float4 nd = LoadN(p);
                float dMe = abs(nd.a);
                bool outline = nd.a >= 0;
                float3 nMe = nd.rgb * 2 - 1;

                if (dMe >= 0.999)
                {
                    col = Sky(p);
                }
                else
                {
                    const int2 offs[4] = { int2(1,0), int2(-1,0), int2(0,1), int2(0,-1) };
                    float depthEdge = 0, crease = 0;
                    [unroll] for (int k = 0; k < 4; k++)
                    {
                        float4 o = LoadN(p + offs[k]);
                        float dN = abs(o.a);
                        // Depth edge: the neighbour is clearly behind me -> I am the silhouette pixel of the nearer object.
                        if (outline && dN - dMe > _DepthEdge) depthEdge = 1;
                        // Crease: normals disagree and the neighbour is not in front -> convex edge, lighten.
                        float3 nN = o.rgb * 2 - 1;
                        if (outline && o.a >= 0 && abs(dN - dMe) < _DepthEdge && dot(nMe, nN) < _NormalEdge
                            && dot(nN - nMe, float3(offs[k], 0)) < 0) crease = 1;
                    }
                    if (depthEdge > 0) col *= _OutlineDark;
                    else if (crease > 0) col *= _CreaseLight;
                }
                // Vignette in low-res pixel space (so it stays on the pixel grid): dark frame, luminous centre.
                float2 vq = (float2(p) / _NucleoLowSize.xy - 0.5) * float2(1.0, 0.8);
                float vig = smoothstep(0.28, 0.72, length(vq) * 1.3);
                bool back = _NucleoBackCount > 0 && dMe < 0.999 && dMe * NUCLEO_FAR > _NucleoBackParams.x;
                // a biome may spare its background the vignette (_NucleoBackParams.z): on a wide flat sky the palette
                // snap turned the darkening into big rings
                col *= 1.0 - _Vignette * vig * (back ? 1.0 - _NucleoBackParams.z : 1.0);
                if (_PaletteOn > 0.5) col = SnapToPalette(col, back);
                if (_NucleoArt.x > 0.5) col = _NucleoArt.x < 1.5 ? ArtLight(col, p, dMe * NUCLEO_FAR, dMe >= 0.999) : ArtDepth(col, p, dMe * NUCLEO_FAR, dMe >= 0.999);
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
