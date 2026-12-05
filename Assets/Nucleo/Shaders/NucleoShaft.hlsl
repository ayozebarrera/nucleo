// Nucleo — living light shafts (ShaftLife, Resources/luz-zonas.json "shaftLife"; design/arte/luz-zonas.md "Haces vivos").
// Shared by the composite's fan from the zone's key (NucleoComposite) and the world shaft quads and motes (NucleoLight).
// Parallax: the fan's key slides against the camera by a share of its offset from the room's centre, a quad's foot slides
// against the camera by a share of its distance to the quad's top; both clamped. Sway: slow, out of step (periods drawn
// per shaft between two bounds). Breath: intensity +- a share, also per shaft. All off (_NucleoShaftView.w 0): the
// shafts are drawn exactly as before. Cost: a few ALU per vertex (quads, motes) and per composite pixel. No keywords.
#ifndef NUCLEO_SHAFT_INCLUDED
#define NUCLEO_SHAFT_INCLUDED

float4 _NucleoLightKey;   // ZoneLight: xy key position in screen uv, z falloff, w steps
float4 _NucleoLightShaft; // ZoneLight: x strength, y count, z width (0-1), w factor without an opening
float4 _NucleoShaftMove;  // xy camera offset from the room's centre on the play plane (m), z parallax, w max slide (m)
float4 _NucleoShaftLife;  // x sway (rad, peak), y shortest period (s), z longest period (s), w breath (+- share)
float4 _NucleoShaftView;  // x motes' extra glow in a shaft, yz view size at the play plane (m), w 1 = alive (0 = still)

#define NUCLEO_TAU 6.2831853

float ShaftHash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }
float ShaftNoise(float x) { float i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(ShaftHash(i), ShaftHash(i + 1), f); }
bool ShaftAlive() { return _NucleoShaftView.w > 0.5; }

// A slow wave in -1..1 for the shaft with this seed: its own period within the range, its own phase.
float ShaftWave(float seed)
{
    float period = lerp(_NucleoShaftLife.y, _NucleoShaftLife.z, ShaftHash(seed * 1.31 + 0.7));
    return sin(_Time.y * NUCLEO_TAU / max(0.5, period) + ShaftHash(seed * 0.73 + 3.1) * NUCLEO_TAU);
}

// The breath factor (1 +- breath) of the shaft with this seed.
float ShaftBreath(float seed) { return 1.0 + _NucleoShaftLife.w * ShaftWave(seed + 41.0); }

// How far (m) the foot of a shaft whose top is at world x topX slides (ShaftLife.Lean in C#).
float ShaftLean(float topX) { return clamp(-_NucleoShaftMove.z * (_WorldSpaceCameraPos.x - topX), -_NucleoShaftMove.w, _NucleoShaftMove.w); }

// A world shaft quad (NucleoLight mode 0, top at the object's origin, uv.y 0 at the top, 1 at the foot): the vertex
// sheared sideways by the lean and the sway, more toward the foot. seed: the shaft's own.
float3 ShaftQuadVertex(float3 p, float3 top, float uvY, float seed)
{
    float len = length(p - top);
    float sway = _NucleoShaftLife.x * ShaftWave(seed) * len; // small angle: arc = angle * length
    p.x += uvY * (ShaftLean(top.x) + sway);
    return p;
}

// The composite's key in screen uv, slid by the camera's parallax.
float2 ShaftKey()
{
    float2 key = _NucleoLightKey.xy;
    if (!ShaftAlive()) return key;
    // a soft clamp (tanh): in a long room the fan keeps sliding a little all the way, never stops dead at the bound
    float m = max(_NucleoShaftMove.w, 0.01);
    float2 slide = m * tanh(-_NucleoShaftMove.z * _NucleoShaftMove.xy / m);
    return key + slide / _NucleoShaftView.yz;
}

// The fan from the key at screen uv u (aspect = width / height of the target): x 1 inside a stripe, y its fade along
// (three steps), z its breath (1 when still). The stripes sway about the key: their feet move, the top barely.
float3 ShaftFan(float2 u, float aspect)
{
    float2 key = ShaftKey();
    float2 d = float2((u.x - key.x) * aspect, u.y - key.y);
    float dist = length(d);
    float a = atan2(d.x, -d.y);
    float n = _NucleoLightShaft.y;
    float breath = 1.0;
    if (ShaftAlive())
    {
        // a smooth warp of the angle: neighbouring stripes sway out of step, the two periods the range's bounds
        float t = _Time.y * NUCLEO_TAU;
        a += _NucleoShaftLife.x * (0.6 * sin(t / max(0.5, _NucleoShaftLife.y) + a * n * 0.7) + 0.4 * sin(t / max(0.5, _NucleoShaftLife.z) + a * n * 1.3 + 1.3));
    }
    float s = a / 3.14159 * n + ShaftNoise(a * 5.0) * 0.6;
    if (ShaftAlive()) breath = ShaftBreath(floor(s) * 3.7 + 11.0);
    float stripe = frac(s);
    float along = floor(saturate(1.2 - dist / 1.35) * 3.0 + 0.5) / 3.0;
    return float3(stripe < _NucleoLightShaft.z ? 1.0 : 0.0, along, breath);
}

#endif
