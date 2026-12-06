// Nucleo — final composite of the pixel rig, drawn on a screen-sized quad.
// Upscales the low-res colour target by an integer factor (nearest), applies the sub-texel camera offset so scrolling is
// smooth while the world stays on the pixel grid, computes outlines from the normal+depth target (t3ssel8r style:
// depth edges darken the near side, convex normal creases lighten), paints the banded sky behind everything and snaps
// every pixel to the limited palette (nearest in OKLab). Pixels behind the play plane snap to the biome's background
// palette instead (one hue family for every depth band, design/arte/capas-de-vida.md) unless the full palette is clearly
// closer (fireflies, rays, warm accents keep their colour).
// The zone light's shafts move with the camera and on their own (NucleoShaft.hlsl, ShaftLife).
// Two materials of this shader (PixelCameraRig): the composite proper runs once per LOW-RES texel into a low-res target
// (_UpscalePass 0), and the upscale (_UpscalePass 1) draws that target to the screen with the integer scale and the
// sub-texel shift. Everything the composite computes depends only on the texel, so the picture is the same as running
// it per screen pixel, at 1/scale² of the cost.
// Target: URP 17 (Unity 6.6), any. Cost: 5 point loads + a palette loop per low-res texel, one load per screen pixel. No variants.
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
        _UpscalePass ("Upscale pass (screen quad)", Float) = 0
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
            #include "NucleoShaft.hlsl"

            #define MAX_PALETTE 96
            TEXTURE2D(_NucleoColorTex);
            TEXTURE2D(_NucleoNormalTex);
            TEXTURE2D(_NucleoCompositeTex); // the composite's low-res result, read by the upscale pass
            float _NucleoStoryDrain;    // 0..1: the frame drained to the corruption's grey (PrologueStory cue room grey)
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
            // The title (TitleProps, design/arte/titulo.md): x view depth (m) nearer than which a pixel is a hero prop lit by its
            // own key (no zone light), 0 = off; y view depth (m) from which the set behind is blurred; z blur radius (low px); w the
            // blurred set's brightness (0 = 1, unchanged).
            float4 _NucleoTitle;
            // The trailer's closing logo (TitleProps.LogoStyle, -nucleoTitleLogoStyle): x style (0 off, 1 A dark band behind, 2 B
            // outline + drop shadow + the core's amber under the letters, 3 C amber flare on the hit), y seconds since the hit;
            // Rect: the letters' block in uv (centre xy, half size zw); P: the style's parameters (TitleProps.LogoParams).
            float4 _NucleoTitleLogo, _NucleoTitleLogoRect, _NucleoTitleLogoP;

            CBUFFER_START(UnityPerMaterial)
                float _DepthEdge, _NormalEdge, _OutlineDark, _CreaseLight, _PaletteOn, _Vignette, _UpscalePass;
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

            // ---- Per-zone light (ZoneLight / Resources/luz-zonas.json, plan in design/arte/luz-zonas.md). _NucleoLight.x: 1 = the
            // current biome has a light block; 0 = none (nothing below runs). Values all come from data.
            float4 _NucleoLight, _NucleoLightShaftFar, _NucleoLightWarm, _NucleoLightCool, _NucleoLightGrade, _NucleoLightRim, _NucleoLightRimP;
            // Local warm pool (LightPool, e.g. the friend's camp in G1): xy centre and zw radii in low-res pixels; P: exposure at the
            // centre, steps, share on the far background, strength (0 = none); C: tint (linear) and its strength; E.x: share of the
            // radius that fades (the inside is flat full light), E.y: warm light added to the darks (firelight fills the shadows),
            // E.z: rim strength at full pool, E.w: depth step (m) that makes a rim inside the pool.
            float4 _NucleoLightPool, _NucleoLightPoolP, _NucleoLightPoolC, _NucleoLightPoolE;
            // The giant's heart (arte-final, N3): bright pixels between x and y view metres keep their palette colour, spared
            // the zone light's grading (its warm highlight tint turned the heart salmon); z 1 on, w linear luminance above
            // which a pixel is the heart's light. Zero in every other room.
            float4 _NucleoHeroGlow;
            float LightHash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }
            float LightNoise(float x) { float i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(LightHash(i), LightHash(i + 1), f); }
            float LightLum(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }
            float3 LightHue(float3 c) { return c / max(LightLum(c), 1e-3); }
            // A radial light quantised for pixel art without rings (anillos-fondo, audit row 9). Snapping a falloff to a few
            // flat values drew huge faint concentric bands across the Pozo's and the Nucleo's dark walls and K1's sky (the
            // golem's carried pool, a room's pool, the zone's key). Now the value goes in LIGHT_DITHER_SUB times finer steps
            // and each pixel picks the lower or upper one by the 4x4 Bayer threshold: few flat levels close up, an ordered
            // dither between them, and no edge for the eye to follow round the centre.
            #define LIGHT_DITHER_SUB 4.0
            float LightSteps(float v, float steps, int2 p)
            {
                float n = max(steps, 1.0) * LIGHT_DITHER_SUB, f = saturate(v) * n, b = floor(f);
                return min(n, b + step(Bayer4(float2(p)), f - b)) / n;
            }

            // Per-zone light: stepped key light from above, shafts, contrast, cool shadows / warm lights, corruption darkened, warm rim.
            float3 ZoneLight(float3 col, int2 p, float dM, bool sky, bool soft)
            {
                float2 u = (float2(p) + 0.5) / _NucleoLowSize.xy;
                float2 d = float2((u.x - _NucleoLightKey.x) * _NucleoLowSize.x / _NucleoLowSize.y, u.y - _NucleoLightKey.y);
                float dist = length(d), steps = _NucleoLightKey.w;
                float keyB = LightSteps(1.0 - dist / 1.7, steps, p);                           // stepped, dithered between steps
                float lum0 = LightLum(col);
                float corr = saturate((max(col.r, col.b) - col.g) * 6.0) * (1.0 - smoothstep(0.03, 0.2, lum0));
                col *= lerp(1.0 - _NucleoLightKey.z, 1.0 + _NucleoLightKey.z * 0.5, keyB);
                // light shafts down from the key, parallel at the room's tilt (weaker without an opening; none in front of their depth); alive
                // (NucleoShaft.hlsl): the key slides a little against the camera, the stripes sway and breathe
                float3 fan = ShaftFan(u, _NucleoLowSize.x / _NucleoLowSize.y);
                float onPlane = !sky && dM < _NucleoLightRimP.y ? _NucleoLightGrade.w : 1.0;
                float opened = _NucleoOpening.w > 0.001 ? 1.0 : _NucleoLightShaft.w;
                float far = sky || dM > _NucleoLightShaftFar.y ? _NucleoLightShaftFar.x : 1.0;    // spare the far background
                float shaft = fan.x * fan.y * fan.z * _NucleoLightShaft.x * onPlane * opened * far * (sky ? 1.0 : ShaftDepthCut(dM)); // not on the play plane nor the earth under it
                col += _NucleoLightWarm.rgb * shaft * 0.22;
                // contrast around the pivot, then split tone
                float lum = LightLum(col), piv = _NucleoLightGrade.y;
                float nl = max(lum * _NucleoLightRimP.w, piv + (lum - piv) * _NucleoLightGrade.x);
                col *= nl / max(lum, 1e-4);
                float sh = 1.0 - smoothstep(piv * 0.3, piv * 1.4, nl), hi = smoothstep(piv * 0.9, piv * 3.0, nl);
                col = lerp(col, LightHue(_NucleoLightCool.rgb) * nl, sh * _NucleoLightCool.a);
                col = lerp(col, LightHue(_NucleoLightWarm.rgb) * nl, hi * _NucleoLightWarm.a);
                col *= 1.0 - _NucleoLightGrade.z * corr;                                          // corruption: light taken away
                // a local warm pool (a camp's fire) lifts the exposure back in stepped rings: the zone stays dark round it
                float pool = 0.0;
                if (_NucleoLightPoolP.w > 0.001 && !sky)
                {
                    float2 dp = (float2(p) + 0.5 - _NucleoLightPool.xy) / max(_NucleoLightPool.zw, 1.0);
                    float ps = _NucleoLightPoolP.y;
                    pool = LightSteps((1.0 - length(dp)) / max(_NucleoLightPoolE.x, 0.05), ps, p);
                    pool *= (dM > _NucleoLightRimP.y ? _NucleoLightPoolP.z : 1.0) * _NucleoLightPoolP.w; // behind the play plane: less
                    col = lerp(col, LightHue(_NucleoLightPoolC.rgb) * LightLum(col), pool * _NucleoLightPoolC.a);
                }
                col *= lerp(_NucleoLightShaftFar.z, max(_NucleoLightShaftFar.z, _NucleoLightPoolP.x), pool); // zone exposure (deeper = darker)
                col += _NucleoLightPoolC.rgb * (_NucleoLightPoolE.y * pool);
                // warm rim on the top edge of near things (golem, playable ground); none on the title's blurred set
                if (!sky && !soft && dM < _NucleoLightRimP.y && dM > _NucleoLightRimP.z)
                {
                    float up1 = abs(LoadN(p + int2(0, 1)).a) * NUCLEO_FAR, up2 = abs(LoadN(p + int2(0, 2)).a) * NUCLEO_FAR;
                    // in a warm pool the rim turns to the fire's colour, stronger, and catches smaller steps (small things read)
                    float gap = pool > 0.0 ? min(_NucleoLightRimP.x, _NucleoLightPoolE.w) : _NucleoLightRimP.x;
                    // the side facing the key: a band _NucleoLight.z pixels wide in three steps (full, 0.55, 0.25), so a wall's
                    // edge catches the light with some body instead of a one-pixel drawn line; _NucleoLight.y its strength
                    int sideDir = u.x < _NucleoLightKey.x ? 1 : -1, sideW = (int)_NucleoLight.z;
                    float sideK = 0.0;
                    [loop] for (int sk = 1; sk <= 6; sk++)
                    {
                        if (sk > sideW) break;
                        if (abs(LoadN(p + int2(sideDir * sk, 0)).a) * NUCLEO_FAR - dM > gap) { float f = (sk - 1.0) / sideW; sideK = f < 0.34 ? 1.0 : (f < 0.67 ? 0.55 : 0.25); break; }
                    }
                    float rimK = up1 - dM > gap ? 1.0 : (up2 - dM > gap ? 0.55 : sideK * _NucleoLight.y);
                    float3 rimC = lerp(_NucleoLightRim.rgb, LightHue(_NucleoLightPoolC.rgb) * LightLum(_NucleoLightRim.rgb), saturate(pool * 2.0));
                    col = lerp(col, rimC * 1.15, rimK * lerp(_NucleoLightRim.a, max(_NucleoLightRim.a, _NucleoLightPoolE.z), pool));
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

            float3 HexLin(float r, float g, float b) { return pow(float3(r, g, b) / 255.0, 2.2); }
            bool TitleHero(int2 q) { float d = abs(LoadN(q).a); return d < 0.999 && d * NUCLEO_FAR < _NucleoTitle.x; }

            // The trailer's closing logo treatments (only with -nucleoTitleLogoStyle; the title players see is untouched).
            // Every result goes back through the palette snap, so the frame stays palette-exact.
            float3 TitleLogo(float3 col, int2 p, bool hero)
            {
                int style = (int)round(_NucleoTitleLogo.x);
                float4 P = _NucleoTitleLogoP;
                float2 u = (float2(p) + 0.5) / _NucleoLowSize.xy;
                float l = LightLum(col);
                if (style == 1)
                {
                    // A: the set sinks into a dark, cooled band the height of the letters (stepped, ordered-dither edges)
                    if (hero) return col;
                    float dy = abs(u.y - _NucleoTitleLogoRect.y) / max(_NucleoTitleLogoRect.w, 1e-3);
                    float band = LightSteps(1.0 - saturate((dy - P.w) / 0.45), 2.0, p);
                    float3 deep = LightHue(HexLin(0x17, 0x43, 0x4a)) * l; // the teal haze's deep tone
                    float3 c = lerp(col, deep, P.z) * lerp(P.y, P.x, band);
                    return SnapToPalette(c, false);
                }
                if (style == 2)
                {
                    // B: a chunky outline in the cave's black, a hard drop shadow down-right, and the core's amber catching
                    // the letters' undersides (as if it glowed below them)
                    int R = (int)P.x;
                    if (!hero)
                    {
                        [loop] for (int oy = -3; oy <= 3; oy++)
                        [loop] for (int ox = -3; ox <= 3; ox++)
                        {
                            if (abs(ox) > R || abs(oy) > R || abs(ox) + abs(oy) > R + 1) continue;
                            if (TitleHero(p + int2(ox, oy))) return HexLin(0x11, 0x0e, 0x17);
                        }
                        int dropN = (int)P.y;
                        [loop] for (int k = 1; k <= 8; k++)
                        {
                            if (k > dropN) break;
                            if (TitleHero(p + int2(-k, k))) return SnapToPalette(col * P.z, false);
                        }
                        return col;
                    }
                    int rows = (int)P.w;
                    [loop] for (int r = 1; r <= 4; r++)
                    {
                        if (r > rows) break;
                        if (!TitleHero(p + int2(0, -r))) return r == 1 ? HexLin(0xf2, 0xd2, 0x7a) : HexLin(0xf5, 0xb4, 0x5c);
                    }
                    if (!TitleHero(p + int2(1, 0)) || !TitleHero(p + int2(-1, 0)))
                        return SnapToPalette(lerp(col, LightHue(HexLin(0xd9, 0x7a, 0x3e)) * l * 1.6, 0.6), false);
                    return col;
                }
                if (style == 3)
                {
                    // C: the core's amber floods the stone on the closing hit and settles to a warm glow that breathes
                    // with the core (3.6 s); the set behind a little darker
                    if (!hero) return SnapToPalette(col * P.w, false);
                    float t = max(_NucleoTitleLogo.y, 0.0);
                    float breath = 0.5 - 0.5 * cos(t * 6.2831853 / 3.6);
                    float k = saturate(P.y + (P.x - P.y) * exp(-t * P.z) + 0.12 * breath);
                    float3 warm = LightHue(HexLin(0xf5, 0xb4, 0x5c)) * l * (1.0 + 0.6 * k);
                    return SnapToPalette(lerp(col, warm, k), false);
                }
                return col;
            }

            float4 frag(Varyings i) : SV_Target
            {
                if (_UpscalePass > 0.5)
                {
                    // screen pixel -> low-res texel (integer scale, sub-texel camera shift), outside the target black
                    float2 screenPx = i.uv * _ScreenParams.xy;
                    float2 lowF = (screenPx - _NucleoScreenMap.zw) / _NucleoScreenMap.x + 1.0 + _NucleoSubOffset.xy;
                    int2 q = int2(floor(lowF));
                    if (any(q < 0) || any(q >= int2(_NucleoLowSize.xy))) return float4(0,0,0,1);
                    return float4(LOAD_TEXTURE2D(_NucleoCompositeTex, q).rgb, 1);
                }
                // the composite proper: one fragment per low-res texel of the target
                int2 p = clamp(int2(floor(i.uv * _NucleoLowSize.xy)), int2(0, 0), int2(_NucleoLowSize.xy) - 1);

                float3 col = LOAD_TEXTURE2D(_NucleoColorTex, p).rgb;
                float4 nd = LoadN(p);
                float dMe = abs(nd.a);
                bool outline = nd.a >= 0;
                float3 nMe = nd.rgb * 2 - 1;

                // The title's set: everything beyond the blur depth is averaged over a small disc of far pixels (the props
                // in front stay sharp and keep their outline); the palette snap below keeps it pixel art.
                int blurR = (int)_NucleoTitle.z;
                if (blurR > 0 && (dMe >= 0.999 || dMe * NUCLEO_FAR > _NucleoTitle.y))
                {
                    float3 acc = 0; float wsum = 0;
                    [loop] for (int by = -blurR; by <= blurR; by++)
                    [loop] for (int bx = -blurR; bx <= blurR; bx++)
                    {
                        if (bx * bx + by * by > blurR * blurR + blurR) continue;
                        int2 q = clamp(p + int2(bx, by), int2(0, 0), int2(_NucleoLowSize.xy) - 1);
                        float dq = abs(LoadN(q).a);
                        if (dq < 0.999 && dq * NUCLEO_FAR <= _NucleoTitle.y) continue; // a prop in front: not smeared in
                        acc += dq >= 0.999 ? Sky(q) : LOAD_TEXTURE2D(_NucleoColorTex, q).rgb;
                        wsum += 1;
                    }
                    col = acc / max(wsum, 1) * (_NucleoTitle.w > 0 ? _NucleoTitle.w : 1.0); // and a little darker: the letters read on it
                }
                else if (dMe >= 0.999)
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
                // the title's scene is spared the vignette too: on its wide flat slope the snap turned it into a ring
                bool heroV = _NucleoTitle.x > 0 && dMe * NUCLEO_FAR < _NucleoTitle.x;
                col *= 1.0 - _Vignette * vig * (back ? 1.0 - _NucleoBackParams.z : 1.0) * (heroV ? 0.0 : 1.0);
                if (_PaletteOn > 0.5) col = SnapToPalette(col, back);
                float3 heroCol = col;
                bool hero = _NucleoTitle.x > 0 && dMe * NUCLEO_FAR < _NucleoTitle.x; // lit by its own key, not the zone's
                if (_NucleoLight.x > 0.5 && !hero) col = ZoneLight(col, p, dMe * NUCLEO_FAR, dMe >= 0.999, blurR > 0);
                if (_NucleoHeroGlow.z > 0.5 && dMe < 0.999 && dMe * NUCLEO_FAR > _NucleoHeroGlow.x && dMe * NUCLEO_FAR < _NucleoHeroGlow.y
                    && LightLum(heroCol) > _NucleoHeroGlow.w) col = heroCol;
                if (_NucleoTitleLogo.x > 0.5 && _NucleoTitle.x > 0) col = TitleLogo(col, p, hero);
                // a vignette drains the whole frame to the corruption's grey, sky included (ending B, the village)
                if (_NucleoStoryDrain > 0.001)
                {
                    float l = dot(col, float3(0.299, 0.587, 0.114));
                    float3 grey = l.xxx * float3(0.92, 0.88, 0.98) * 0.92;
                    col = lerp(col, grey, saturate(_NucleoStoryDrain));
                }
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
