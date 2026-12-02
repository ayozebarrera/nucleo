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
float4 _NucleoPurifyParams;    // x rim width, y rim strength, z active (0/1)
float _NucleoWaterLevel;       // world y of the water surface (front-face depth tint)

float Bayer4(float2 pixel)
{
    uint2 p = uint2(pixel) & 3u;
    const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    return (m[p.y * 4 + p.x] + 0.5) / 16.0;
}

// Raw corruption in [0,1] before dithering.
float NucleoCorruptionRaw(float3 p)
{
    float3 d = (p - _NucleoCorruptCenter.xyz) * _NucleoCorruptShape.xyz;
    float zone = 1.0 - smoothstep(_NucleoCorruptCenter.w - _NucleoCorruptShape.w, _NucleoCorruptCenter.w, length(d));
    float purified = 0;
    if (_NucleoPurifyParams.z > 0.5)
    {
        [unroll] for (int k = 0; k < 8; k++)
        {
            if (k >= (int)_NucleoPurifyCount) break;
            float4 s = _NucleoPurifyAll[k];
            purified = max(purified, 1.0 - smoothstep(s.w - 0.6, s.w, distance(p, s.xyz)));
        }
    }
    return zone * (1.0 - purified);
}

// Corruption as a hard 0/1 per low-res pixel, ordered-dithered across the soft edges.
float NucleoCorruption(float3 p, float2 pixel)
{
    return step(Bayer4(pixel), NucleoCorruptionRaw(p));
}

// Bright band riding the purification wave front, only where the world was corrupted.
float NucleoPurifyRim(float3 p)
{
    if (_NucleoPurifyParams.z < 0.5) return 0;
    float3 d = (p - _NucleoCorruptCenter.xyz) * _NucleoCorruptShape.xyz;
    float zone = 1.0 - smoothstep(_NucleoCorruptCenter.w - _NucleoCorruptShape.w, _NucleoCorruptCenter.w, length(d));
    float k = abs(distance(p, _NucleoPurify.xyz) - _NucleoPurify.w);
    return zone * saturate(1.0 - k / _NucleoPurifyParams.x) * _NucleoPurifyParams.y;
}

// Corruption is an unnatural layer on top of the world: the colour underneath is dimmed and tinted violet (still
// readable), and magenta veins crawl over it, pulsing slowly outwards from the zone centre.
float NucleoHash3(float3 p) { return frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453); }
float NucleoValueNoise(float3 p)
{
    float3 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(lerp(NucleoHash3(i), NucleoHash3(i + float3(1,0,0)), f.x), lerp(NucleoHash3(i + float3(0,1,0)), NucleoHash3(i + float3(1,1,0)), f.x), f.y);
    float b = lerp(lerp(NucleoHash3(i + float3(0,0,1)), NucleoHash3(i + float3(1,0,1)), f.x), lerp(NucleoHash3(i + float3(0,1,1)), NucleoHash3(i + float3(1,1,1)), f.x), f.y);
    return lerp(a, b, f.z);
}

float3 NucleoCorruptColor(float3 c) // the dimmed, violet-tinted base
{
    float l = dot(c, float3(0.299, 0.587, 0.114));
    return lerp(c, l.xxx, 0.75) * float3(0.5, 0.3, 0.62);
}

float3 NucleoCorruptApply(float3 c, float3 p, float corrupt)
{
    if (corrupt <= 0) return c;
    float3 baseC = NucleoCorruptColor(c);
    // Veins: thin bands where a noise field crosses 0.5; two scales so they branch.
    float n1 = NucleoValueNoise(p * 0.9);
    float vein = 1.0 - smoothstep(0.0, 0.022, abs(n1 - 0.5));
    float d = distance(p, _NucleoCorruptCenter.xyz);
    float pulse = 0.55 + 0.45 * sin(_Time.y * 2.2 - d * 0.9);
    float3 veinC = lerp(float3(0.42, 0.05, 0.45), float3(0.95, 0.3, 0.85), pulse); // deep violet -> hot magenta
    return lerp(c, lerp(baseC, veinC, step(0.5, vein)), corrupt);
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

// ---- Atmosphere (globals set by the scene): depth layers like a painted 2D backdrop ----
float4 _NucleoFogColor;    // far haze colour
float4 _NucleoFogParams;   // x start view depth, y full view depth, z max amount, w height glow (extra haze up high)
float4 _NucleoNearColor;   // foreground silhouette colour
float4 _NucleoNearParams;  // x depth where silhouettes start (closer than this), y depth where they are full, z max

// Far things fade into the haze, near things (in front of the play plane) sink into dark silhouettes.
float3 NucleoAtmosphere(float3 c, float3 positionWS)
{
    float d = -TransformWorldToView(positionWS).z;
    float far = saturate((d - _NucleoFogParams.x) / max(0.001, _NucleoFogParams.y - _NucleoFogParams.x));
    far = saturate(far * (1.0 + _NucleoFogParams.w * saturate(positionWS.y / 12.0))) * _NucleoFogParams.z;
    c = lerp(c, _NucleoFogColor.rgb, far);
    float nearK = saturate((_NucleoNearParams.x - d) / max(0.001, _NucleoNearParams.x - _NucleoNearParams.y)) * _NucleoNearParams.z;
    return lerp(c, _NucleoNearColor.rgb, nearK);
}

float3 NucleoSRGBToLinear(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

#endif
