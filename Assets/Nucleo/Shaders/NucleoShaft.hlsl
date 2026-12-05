// Nucleo — living light shafts (ShaftLife, Resources/luz-zonas.json "shaftLife"; design/arte/luz-zonas.md "Haces vivos").
// Shared by the composite's fan from the zone's key (NucleoComposite) and the world shaft quads and motes (NucleoLight).
// Parallax: the fan's key slides against the camera by a share of its offset from the room's centre, a quad's foot slides
// against the camera by a share of its distance to the quad's top; both clamped. Sway: slow, out of step (periods drawn
// per shaft between two bounds). Breath: intensity +- a share, also per shaft. All off (_NucleoShaftView.w 0): the
// shafts are drawn exactly as before. Dust bands run down every shaft even with the camera still. Cost: a few ALU per vertex (quads, motes) and per composite pixel. No keywords.
#ifndef NUCLEO_SHAFT_INCLUDED
#define NUCLEO_SHAFT_INCLUDED

float4 _NucleoLightKey;   // ZoneLight: xy key position in screen uv, z falloff, w steps
float4 _NucleoLightShaft; // ZoneLight: x strength, y count, z width (0-1), w factor without an opening
float4 _NucleoShaftMove;  // xy camera offset from the room's centre on the play plane (m), z parallax, w max slide (m)
float4 _NucleoShaftLife;  // x sway (rad, peak), y shortest period (s), z longest period (s), w breath (+- share)
float4 _NucleoShaftView;  // x motes' extra glow in a shaft, yz view size at the play plane (m), w 1 = alive (0 = still)
float4 _NucleoShaftStreak; // x dust bands' strength, y their speed down the shaft (m/s), z their length (m), w sideways drift of the inner lines (widths/s)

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

// Dust or leaves passing in front of the source: soft bands running slowly down the shaft (flat steps: mostly a little
// shade, now and then a little more light where the dust catches it) and thin lines along it drifting sideways.
// along: metres from the source; across: 0-1 over the shaft's width. 1 = untouched.
float ShaftStreak(float along, float across, float seed)
{
    if (!ShaftAlive() || _NucleoShaftStreak.x <= 0.0) return 1.0;
    float t = _Time.y, len = max(0.2, _NucleoShaftStreak.z);
    float n = ShaftNoise((along - t * _NucleoShaftStreak.y) / len + seed * 7.3);
    float shade = n > 0.6 ? 1.0 : (n > 0.47 ? 0.5 : 0.0);
    float lit = n < 0.22 ? 0.6 : 0.0;
    float l = ShaftNoise(across * 5.0 + t * _NucleoShaftStreak.w * 5.0 + seed * 3.1 + 20.0);
    float lines = l > 0.64 ? 0.6 : 0.0;
    return 1.0 + _NucleoShaftStreak.x * (lit - saturate(shade + lines));
}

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

// The room's one direction of light (luces-emisor, design/arte/luz-zonas.md "Una sola dirección"): x the tilt (rad, the
// Euler z of a world shaft: negative = the foot leans left, the light comes from the upper right), y the view depth (m)
// nearer than which the composite's stripes do not light a pixel (the mid band's trees and the play plane stand in front
// of the rays), z the share they keep there (0 = none), w the stripes' density (stripes per π across).
float4 _NucleoShaftDir;

// The rays from the key at screen uv u (aspect = width / height of the target): parallel stripes of different widths, all
// at the room's tilt, so they never cross the world shafts or each other. x 1 inside a stripe, y its fade along (three
// steps), z its breath and dust bands (1 when still). The stripes sway about the opening: their feet move, the top barely.
float3 ShaftFan(float2 u, float aspect)
{
    float2 key = ShaftKey();
    float2 d = float2((u.x - key.x) * aspect, u.y - key.y);
    float tilt = _NucleoShaftDir.x;
    float2 down = float2(sin(tilt), -cos(tilt)), across = float2(cos(tilt), sin(tilt));
    float along = max(0.0, dot(d, down)), q = dot(d, across);
    float n = _NucleoLightShaft.y * max(0.1, _NucleoShaftDir.w);
    float breath = 1.0;
    if (ShaftAlive())
    {
        // the feet sway out of step, the top barely: a slow shift across that grows along the ray
        float t = _Time.y * NUCLEO_TAU;
        q += _NucleoShaftLife.x * along * (0.6 * sin(t / max(0.5, _NucleoShaftLife.y) + q * n * 0.7) + 0.4 * sin(t / max(0.5, _NucleoShaftLife.z) + q * n * 1.3 + 1.3));
    }
    float s = q / 3.14159 * n + ShaftNoise(q * 5.0) * 0.6;
    float id = floor(s);
    if (ShaftAlive()) breath = ShaftBreath(id * 3.7 + 11.0);
    float stripe = frac(s);
    float width = _NucleoLightShaft.z * (0.55 + 0.9 * ShaftHash(id * 1.93 + 4.1)); // parallel, of different widths
    if (ShaftAlive()) breath *= ShaftStreak(along * _NucleoShaftView.z, stripe / max(0.01, width), id);
    float fade = floor(saturate(1.2 - along / 1.35) * 3.0 + 0.5) / 3.0;
    return float3(stripe < width ? 1.0 : 0.0, fade, breath);
}

// How much of the rays a pixel at view depth dM (m) keeps: nothing nearer than the rays' depth (they pass behind the mid
// band's trees and never over the earth under the floor), all of it behind.
float ShaftDepthCut(float dM) { return _NucleoShaftDir.y > 0.0 && dM < _NucleoShaftDir.y ? _NucleoShaftDir.z : 1.0; }

#endif
