// Shared code for every Nucleo pixel-art shader: the normal/depth pass switch, corruption and purification, wind, dither.
#ifndef NUCLEO_COMMON_INCLUDED
#define NUCLEO_COMMON_INCLUDED

// The pixel rig renders the scene twice at low resolution: once in colour and once into a normal+depth target used by
// the composite for outlines. The two cameras differ only in their near plane, which is how a shader knows which pass it
// is in without a renderer feature (PixelCameraRig.NormalPassNear must match).
#define NUCLEO_NORMAL_NEAR 0.31
#define NUCLEO_FAR 200.0
bool NucleoIsNormalPass() { return abs(_ProjectionParams.y - NUCLEO_NORMAL_NEAR) < 0.0015; }

// rgb = world normal * 0.5 + 0.5, a = view depth / far. Negative depth = "no outline" (grass, foliage edges).
float4 NucleoNormalOutput(float3 normalWS, float3 positionWS, bool outline)
{
    float viewZ = -TransformWorldToView(positionWS).z;
    float d = saturate(viewZ / NUCLEO_FAR);
    return float4(normalize(normalWS) * 0.5 + 0.5, outline ? d : -max(d, 1e-4));
}

// ---- Corruption / purification (globals set by CorruptionField) ----
float4 _NucleoCorruptCenter;   // xyz centre, w radius
float4 _NucleoCorruptShape;    // xyz axis scale, w edge softness
float4 _NucleoPurify;          // xyz origin of the latest strike, w its wave radius (drives the bright rim)
float4 _NucleoPurifyAll[8];    // every strike so far: xyz origin, w radius (purified areas add up)
float _NucleoPurifyCount;
float4 _NucleoPurifyParams;    // x front width, y rim strength, z active (0/1), w trail length behind the front
float _NucleoWaterLevel;       // world y of the water surface (front-face depth tint)

// ---- Atmosphere globals (set by the scene / the room) ----
float4 _NucleoFogColor;     // far haze colour
float4 _NucleoFogParams;    // x start view depth (just behind the play plane), y full view depth, z max amount, w height glow
float4 _NucleoNearColor;    // foreground silhouette colour
float4 _NucleoNearParams;   // x depth where silhouettes start (closer than this), y depth where they are full, z max
float4 _NucleoOpening;      // xy world centre of the room's light opening, z radius (m), w strength (0 = no opening)
float4 _NucleoOpeningColor; // its light colour (linear)

float Bayer4(float2 pixel)
{
    uint2 p = uint2(pixel) & 3u;
    const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    return (m[p.y * 4 + p.x] + 0.5) / 16.0;
}

float NucleoHash3(float3 p) { return frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453); }
float NucleoValueNoise(float3 p)
{
    float3 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(lerp(NucleoHash3(i), NucleoHash3(i + float3(1,0,0)), f.x), lerp(NucleoHash3(i + float3(0,1,0)), NucleoHash3(i + float3(1,1,0)), f.x), f.y);
    float b = lerp(lerp(NucleoHash3(i + float3(0,0,1)), NucleoHash3(i + float3(1,0,1)), f.x), lerp(NucleoHash3(i + float3(0,1,1)), NucleoHash3(i + float3(1,1,1)), f.x), f.y);
    return lerp(a, b, f.z);
}

// Corruption zone before purification: an ellipsoid whose border is pushed in and out by low-frequency noise, so
// it creeps over the rock in tongues instead of ending on a clean circle.
float NucleoCorruptZone(float3 p)
{
    float3 d = (p - _NucleoCorruptCenter.xyz) * _NucleoCorruptShape.xyz;
    float n = NucleoValueNoise(p * 0.32) * 0.65 + NucleoValueNoise(p * 1.1 + 3.7) * 0.35;
    float dist = length(d) + (n - 0.5) * _NucleoCorruptShape.w * 1.4;
    return 1.0 - smoothstep(_NucleoCorruptCenter.w - _NucleoCorruptShape.w, _NucleoCorruptCenter.w, dist);
}

// Raw corruption in [0,1] (zone minus everything the purification waves have swept).
float NucleoCorruptionRaw(float3 p)
{
    float zone = NucleoCorruptZone(p);
    float purified = 0;
    if (_NucleoPurifyParams.z > 0.5)
    {
        [unroll] for (int k = 0; k < 8; k++)
        {
            if (k >= (int)_NucleoPurifyCount) break;
            float4 s = _NucleoPurifyAll[k];
            purified = max(purified, 1.0 - smoothstep(s.w - 0.15, s.w, distance(p, s.xyz)));
        }
    }
    return zone * (1.0 - purified);
}

// Graded corruption amount (kept as a function so the callers stay the same; the dithering happens in Apply).
float NucleoCorruption(float3 p, float2 pixel) { return NucleoCorruptionRaw(p); }

// Purification wave: a crisp 1-2 px bright front with a short dithered fade behind it, only over corrupted ground.
float NucleoPurifyRim(float3 p, float2 pixel)
{
    if (_NucleoPurifyParams.z < 0.5 || _NucleoPurifyParams.y <= 0.001) return 0;
    float zone = step(Bayer4(pixel) * 0.5, NucleoCorruptZone(p) * 2.0);
    float k = distance(p, _NucleoPurify.xyz) - _NucleoPurify.w; // > 0 ahead of the front, < 0 behind it
    if (k > 0.0 || k < -_NucleoPurifyParams.w) return 0;
    float front = step(-_NucleoPurifyParams.x, k);
    float trail = step(Bayer4(pixel + 1.0), (1.0 + k / _NucleoPurifyParams.w) * 0.55);
    return zone * max(front, trail * 0.45) * _NucleoPurifyParams.y;
}
float NucleoPurifyRim(float3 p) { return NucleoPurifyRim(p, float2(0, 0)); }

// Corruption is an infection of the world, not a layer on top of it: the colour is drained toward a cool,
// desaturated violet (dithered in with the amount, so the border fades over several pixels), thin dark veins creep
// ahead of the tint along every surface, and only at the core do the veins glow, pulsing slowly.
float3 NucleoCorruptColor(float3 c) // the drained, violet-leaning base
{
    float l = dot(c, float3(0.299, 0.587, 0.114));
    return lerp(c, l.xxx, 0.65) * float3(0.86, 0.68, 0.98);
}

float3 NucleoCorruptApply(float3 c, float3 p, float a, float2 pixel)
{
    if (a <= 0.002) return c;
    float b = Bayer4(pixel);
    float3 res = lerp(c, NucleoCorruptColor(c), step(b, smoothstep(0.2, 0.9, a)));
    // Veins: thin isolines of a noise field; a second noise decides how far out each tendril reaches.
    float n1 = NucleoValueNoise(p * 1.25);
    float vein = step(abs(n1 - 0.5), 0.02);
    float reach = NucleoValueNoise(p * 0.45 + 11.3);
    vein *= step(0.08 + reach * 0.7, a);
    float core = smoothstep(0.85, 1.0, a);
    float pulse = 0.5 + 0.5 * sin(_Time.y * 1.7 - distance(p, _NucleoCorruptCenter.xyz) * 0.7);
    float3 veinDark = lerp(c * 0.45, float3(0.066, 0.016, 0.092), 0.6);      // ~#4a2156 into the shade
    float3 veinGlow = float3(0.33, 0.045, 0.34);                               // #9c3c9e
    float3 veinC = lerp(veinDark, veinGlow, core * step(0.55, pulse) * step(b, 0.75));
    return lerp(res, veinC, vein);
}
float3 NucleoCorruptApply(float3 c, float3 p, float a) { return NucleoCorruptApply(c, p, a, float2(0, 0)); }

// How far behind the play plane a point is: 0 on the plane, 1 from NUCLEO_BACK_RANGE metres behind the haze start.
#define NUCLEO_BACK_RANGE 3.0
float NucleoBehindPlane(float3 positionWS)
{
    float d = -TransformWorldToView(positionWS).z;
    return saturate((d - (_NucleoFogParams.x - 1.0)) / NUCLEO_BACK_RANGE);
}

// Corruption by depth: on the play plane the full infection (drain, veins, glowing core); behind it only a softer,
// desaturated drain with no veins, so background corruption reads as a quiet stain and the play plane stays the
// readable one.
float3 NucleoCorruptApplyDepth(float3 c, float3 p, float a, float2 pixel, float back)
{
    if (a <= 0.002) return c;
    float3 full = NucleoCorruptApply(c, p, a, pixel);
    float3 soft = lerp(c, NucleoCorruptColor(c), smoothstep(0.2, 0.9, a) * 0.55);
    return lerp(full, soft, back);
}

// ---- Wind (globals set by WindField) ----
float4 _NucleoWind; // x strength, y speed, z frequency, w gust

float NucleoWindAt(float3 root)
{
    float t = _Time.y * _NucleoWind.y;
    float wave = sin(t + root.x * _NucleoWind.z) * 0.6 + sin(t * 1.7 + root.x * _NucleoWind.z * 2.3 + root.z * 1.3) * 0.4;
    float gust = saturate(sin(t * 0.23 + root.x * 0.11) * 0.5 + 0.5);
    return (wave * 0.5 + 0.5 + gust * _NucleoWind.w) * _NucleoWind.x;
}

// ---- A gust (globals set by Nucleo.World.WorldMotion; design/arte/capas-de-vida.md, "El mundo se mueve solo"):
// x lean at full gust (m of tip offset per m of height, signed: + right), y flutter share, z the front's world x,
// w direction (+1 / -1). Plants the front has passed lean together; none ahead of it. Same as MotionCurves.LeanAt.
float4 _NucleoGust;

float NucleoGustAt(float3 root)
{
    if (_NucleoGust.x == 0) return 0;
    float on = saturate(_NucleoGust.w * (_NucleoGust.z - root.x) * 0.25);
    float flutter = 1.0 + _NucleoGust.y * sin(_Time.y * 6.0 + root.x * 1.3 + root.z * 0.7);
    return _NucleoGust.x * on * flutter;
}

// ---- The Núcleo's heartbeat (WorldMotion): rgb the tint, w the pulse now (0 none). Brightens what glows.
float4 _NucleoBeat;
// The beat as a clock (corazon-n3): x seconds since the beat began (-1 none), y delay of the second thump, z its share, w strength.
float4 _NucleoBeatClock;

// ---- The golem's wake through the plants (globals set by RoomLife; design/arte/capas-de-vida.md, "El mundo reacciona
// al gólem"). Each wake: xy world point, z its bend now (a damped spring evaluated on the CPU, Nucleo.Gameplay.WakeField),
// w its radius (negative = radial: plants pushed away from the point). Gate: x zMin, y zMax, z near-band weight, w max
// bend (0 = off). Same sum as WakeField.BendAt.
#define NUCLEO_WAKES 16
float4 _NucleoWake[NUCLEO_WAKES];
float4 _NucleoWakeGate;

float NucleoWakeAt(float3 root)
{
    if (_NucleoWakeGate.w <= 0 || root.z < _NucleoWakeGate.x || root.z > _NucleoWakeGate.y) return 0;
    float b = 0;
    [unroll] for (int i = 0; i < NUCLEO_WAKES; i++)
    {
        float4 k = _NucleoWake[i];
        float r = max(abs(k.w), 0.001);
        float2 d = root.xy - k.xy;
        d.y *= 0.5; // taller than wide: near-band plants sink below the floor line
        float q = saturate(1.0 - dot(d, d) / (r * r));
        float s = k.w < 0 ? (d.x >= 0 ? 1.0 : -1.0) : 1.0;
        b += k.z * s * q * q;
    }
    b = clamp(b, -_NucleoWakeGate.w, _NucleoWakeGate.w);
    return root.z < -3.0 ? b * _NucleoWakeGate.z : b;
}

// ---- Atmosphere (globals set by the scene): depth layers like a painted 2D backdrop ----
// How much a point sits in the opening's light: 1 at its centre, 0 beyond reach * radius.
float NucleoOpeningLight(float3 positionWS, float reach)
{
    float2 od = (positionWS.xy - _NucleoOpening.xy) / max(0.001, _NucleoOpening.z * reach);
    return saturate(1.0 - dot(od, od)) * _NucleoOpening.w;
}

// The haze colour at a point: full toward the opening and dimmer away from it, so the depth layers dissolve into a
// bright centre and darker sides (the reference's value structure) instead of one flat haze everywhere. The centre is
// not tinted further: the opening quad already lights it, and a second lift there snapped into a cyan ring.
float3 NucleoHazeColor(float3 positionWS)
{
    float wide = NucleoOpeningLight(positionWS, 2.4);
    return _NucleoFogColor.rgb * lerp(0.7, 1.0, saturate(wide + 1.0 - _NucleoOpening.w));
}

// Rim light toward the opening on background shapes: silhouette edges whose normal faces the opening take a light,
// opening-tinted band. Returns 0 or k * proximity (stepped, so it stays one clean band at low res).
float NucleoOpeningRim(float3 n, float3 positionWS, float k)
{
    if (k <= 0.001 || _NucleoOpening.w <= 0.001) return 0;
    float2 dir = normalize(_NucleoOpening.xy - positionWS.xy + float2(0, 0.001));
    float edge = 1.0 - abs(n.z);                                 // across the view = near the silhouette
    float facing = dot(normalize(n.xy + float2(0, 0.0001)), dir);
    float nearO = saturate(NucleoOpeningLight(positionWS, 3.0) * 2.0);
    return step(0.35, facing * edge) * nearO * k; // a band on the lit side, not a one-pixel line (salas-flojas-2)
}

// Far things fade into the haze, near things (in front of the play plane) sink into dark silhouettes.
// Layered depth: the haze curve is an S (smoothstep blended with linear), so the mid layer stays fairly clear while
// far trees and the far wall jump to separate, lighter and bluer value steps.
float3 NucleoAtmosphere(float3 c, float3 positionWS)
{
    float d = -TransformWorldToView(positionWS).z;
    float far = saturate((d - _NucleoFogParams.x) / max(0.001, _NucleoFogParams.y - _NucleoFogParams.x));
    far = smoothstep(0.0, 1.0, far) * 0.6 + far * 0.4;
    far = saturate(far * (1.0 + _NucleoFogParams.w * saturate(positionWS.y / 12.0))) * _NucleoFogParams.z;
    c = lerp(c, NucleoHazeColor(positionWS), far);
    float nearK = saturate((_NucleoNearParams.x - d) / max(0.001, _NucleoNearParams.x - _NucleoNearParams.y)) * _NucleoNearParams.z;
    return lerp(c, _NucleoNearColor.rgb, nearK);
}

float3 NucleoSRGBToLinear(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

// ---- Crystal life (the Lagos crystals "vibrate", arte-zonas; CrystalLife.cs, biome json "crystalLife") ----
// One set of globals for the zone, a per-cluster phase from the object's world x (a cluster, its halo and its shaft are
// placed on the same x, so they pulse together). Everything is stepped: the pulse snaps to a few levels, the hue slides
// whole steps, the glint is a hard 1-2 px band. _NucleoCrystalLife.w 0 (no block, or the player asked for less motion):
// every function returns the still value.
float4 _NucleoCrystalLife;  // x pulse (+- share), y shortest period (s), z longest period (s), w 1 = alive
float4 _NucleoCrystalGlint; // x glint strength (0 off), y shortest wait between glints (s), z longest, w glint speed up the crystal (m/s)
float4 _NucleoCrystalHue;   // x seconds per hue step of the edge shimmer (0 off), y most steps it slides, z pulse levels, w share of the pulse the shafts follow
float4 _NucleoCrystalHum;   // x hum flicker (+- share), y its rate (Hz), z glint band (m), w glint travel (m, from the tip up)

bool CrystalAlive() { return _NucleoCrystalLife.w > 0.5; }
float CrystalHash(float x) { return frac(sin(x * 12.9898 + 78.233) * 43758.5453); }
// the cluster's seed: its origin's world x, rounded so the cluster, its halo and its shaft agree
float CrystalSeed(float3 originWS) { return CrystalHash(round(originWS.x * 4.0) * 0.25); }

// Pulse of a cluster's glow: 1 +- pulse, in a few flat levels, on its own slow period.
float CrystalPulse(float seed)
{
    if (!CrystalAlive() || _NucleoCrystalLife.x <= 0.0) return 1.0;
    float period = lerp(_NucleoCrystalLife.y, _NucleoCrystalLife.z, CrystalHash(seed * 7.1 + 1.3));
    float w = sin(_Time.y * 6.2831853 / max(0.5, period) + seed * 40.0);
    float lv = max(1.0, _NucleoCrystalHue.z);
    return 1.0 + _NucleoCrystalLife.x * round(w * lv) / lv;
}

// Whole hue steps the edge ramp is slid by now (a slow back-and-forth, as if light ran along the facets).
float CrystalShimmer(float seed)
{
    if (!CrystalAlive() || _NucleoCrystalHue.x <= 0.0 || _NucleoCrystalHue.y < 1.0) return 0.0;
    float n = 2.0 * _NucleoCrystalHue.y;
    float k = fmod(floor(_Time.y / _NucleoCrystalHue.x + seed * 17.0), n);
    return k <= _NucleoCrystalHue.y ? k : n - k; // 0,1,..,max,..,1
}

// A glint now at <below> metres under the cluster's origin (it hangs from it)? 1 on the band, 0 elsewhere.
float CrystalGlint(float seed, float below)
{
    if (!CrystalAlive() || _NucleoCrystalGlint.x <= 0.0) return 0.0;
    float wait = lerp(_NucleoCrystalGlint.y, _NucleoCrystalGlint.z, CrystalHash(seed * 3.7 + 9.1));
    float travel = max(0.3, _NucleoCrystalHum.w);
    float lt = frac(_Time.y / max(0.5, wait) + seed) * max(0.5, wait);
    float run = travel / max(0.5, _NucleoCrystalGlint.w);
    if (lt > run) return 0.0;
    float at = travel * (1.0 - lt / run); // from the tip up to the vault
    return step(abs(below - at), _NucleoCrystalHum.z) * _NucleoCrystalGlint.x;
}

// The hum: a tiny flicker in flat steps, faster than the pulse (the brightest light only).
float CrystalHum(float seed)
{
    if (!CrystalAlive() || _NucleoCrystalHum.x <= 0.0) return 1.0;
    float f = CrystalHash(floor(_Time.y * max(1.0, _NucleoCrystalHum.y)) + seed * 31.0);
    return 1.0 + _NucleoCrystalHum.x * (f < 0.5 ? -1.0 : 1.0);
}

// How much of its cluster's pulse a crystal's shaft follows.
float CrystalRayPulse(float seed) { return lerp(1.0, CrystalPulse(seed), saturate(_NucleoCrystalHue.w)); }

// ---- Under the water (bajo-agua; globals set by RoomView.Underwater): the room's water as a map, one texel per cell, the
// value the room-space height of the surface over that cell (-1000: not water). NucleoToon throws the surface's caustics
// on whatever is under it: the floor, the rock, the golem.
TEXTURE2D(_NucleoWaterMap);
float4 _NucleoWaterMapRect;  // xy the room's world origin, zw its size in cells (z 0: no map, no caustics)
float4 _NucleoCaustic;       // x glow (0 off), y bands per m, z speed, w depth (m) where they have faded out
float4 _NucleoCausticColor;  // linear (kept for other shaders; NucleoToon lifts its own ramp instead)

// Metres under the water surface at p (world), or -1 when p is not in water.
float NucleoWaterDepth(float3 p)
{
    if (_NucleoWaterMapRect.z < 0.5) return -1.0;
    float2 cell = p.xy - _NucleoWaterMapRect.xy;
    if (cell.x < 0.0 || cell.y < 0.0 || cell.x >= _NucleoWaterMapRect.z || cell.y >= _NucleoWaterMapRect.w) return -1.0;
    float s = LOAD_TEXTURE2D(_NucleoWaterMap, int2(cell)).r;
    if (s < -100.0) return -1.0;
    return max(0.0, s + _NucleoWaterMapRect.y - p.y);
}

// The light from the surface fading with depth in three flat steps (UnderwaterRules.DepthFade is the same).
float NucleoDepthFade(float depth, float fadeDepth)
{
    if (depth < 0.0) return 0.0;
    float f = 1.0 - depth / max(0.1, fadeDepth);
    return f > 0.66 ? 1.0 : (f > 0.33 ? 0.6 : (f > 0.0 ? 0.3 : 0.0));
}

// Caustic light (0, 0.5 or 1) at p: two families of warped waves crossing; where they cancel, a thin bright band, a
// little wider a dimmer one round it. The pattern rides on x and on the depth into the scene (z), so on a floor it
// spreads like light through a rippling surface and on a wall it runs in wavering bands; broken by a slow noise so
// it never reads as a drawn net.
float NucleoCausticBands(float3 p)
{
    float t = _Time.y * _NucleoCaustic.z, s = _NucleoCaustic.y * 6.2831853;
    float2 q = float2(p.x + p.z * 0.45, p.z * 0.8 + p.y * 0.35) * s;
    float w1 = sin(q.x + 1.3 * sin(q.y * 1.1 + t * 0.9) + t * 0.7);
    float w2 = sin(-0.83 * q.x + 1.17 * q.y + 1.1 * sin(q.x * 1.6 - t * 0.6) - t * 0.55);
    float v = abs(w1 + w2);
    float band = v < 0.24 ? 1.0 : (v < 0.55 ? 0.5 : 0.0);
    band *= step(0.32, NucleoValueNoise(float3(p.x * 0.7 + t * 0.1, p.y * 0.7, p.z * 0.7 + t * 0.15)));
    return band;
}

// How much the surface's light lifts the lit amount at p (normal n), so a caustic band moves a face one step up its own
// toon ramp (the floor's, the rock's, the golem's) instead of adding a colour that the palette would snap to some
// other hue: bands on what faces up (the floor, the tops of rocks, the golem's shoulders), less on walls, nothing on
// what faces down; fading with depth in flat steps; only on the play plane (behind it the snapped bands read as blobs).
float NucleoCaustics(float3 p, float3 n)
{
    if (_NucleoCaustic.x <= 0.0) return 0.0;
    float d = NucleoWaterDepth(p + float3(n.xy, 0.0) * 0.3);
    if (d < 0.0) return 0.0;
    float fade = NucleoDepthFade(d, _NucleoCaustic.w);
    if (fade <= 0.0) return 0.0;
    float facing = n.y > 0.45 ? 1.0 : (n.y > -0.3 ? 0.55 : 0.0);
    float near = p.z < 1.6 ? 1.0 : 0.0;
    return _NucleoCaustic.x * NucleoCausticBands(p) * fade * facing * near;
}

#endif
