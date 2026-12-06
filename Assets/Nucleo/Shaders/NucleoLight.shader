// Nucleo — additive light: god-ray shafts and floating motes (spores) for cave atmosphere.
// Shaft mode: a quad, uv.y 0 at the source (the object's origin) and 1 at the far end; soft edges across uv.x; slow
// breathing; alive (NucleoShaft.hlsl, ShaftLife) it sways about its top, its foot slides a little against the camera and
// the motes (mode 1) crossing the zone's fan catch the light.
// Mote mode: quads whose four corners share a centre (uv1.xyz) and a seed (uv1.w); each is a camera-facing billboard
// drifting on its own slow loop. Both discard in the rig's normal pass so they never draw outlines.
// Water modes (agua-viva): 9 surface band (undulating line, moving foam, shore foam, the volume's light under the
// line), 10 water volume (flat glow + caustic lines fading with depth), 11 rings where the giant breaks the surface,
// 12 water shade (a flat colour meant for a multiply blend). Their quads can be pulled toward the camera (_Pull) so they
// cover whatever stands in the water without moving on screen.
// Emitter mode (luces-emisor): 13 a flat light grown from its emitter's own shape (a lantern's head, a crystal cluster,
// a kiln's mouth) in flat steps baked into the mesh (EmitterLight.cs): uv x the emitter's period (s), y its phase (0-1),
// uv1.x the step's gain. The material's _Rhythm picks the rhythm of its material (flame, crystal, breath, molten, current,
// hover, rest, crawl, beat; pulsos-propios, Rendering.Pulses) and _RhythmShape its own numbers. No
// discs, no rings: the shape comes from the mesh.
// Target: URP 17 (Unity 6.6), transparent queue, desktop. No keywords.
Shader "Nucleo/Light"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (1,0.95,0.7,1)
        _Intensity ("Intensity", Range(0,2)) = 0.35
        _Mote ("Mode (0 shaft, 1 motes, 2 soft fog blob, 3 falling leaves, 4 light opening, 5 chimney smoke, 7 stepped lamp glow, 8 sky gradient, 13 emitter light, 14 moon, 15 cloud, 16 star)", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst blend", Float) = 1
        _MoteSize ("Mote size (m)", Float) = 0.05
        _CrystalPulse ("Modes 0 and 7: follows its crystal cluster's pulse (CrystalLife; 1 on the crystals' halos and shafts)", Float) = 0
        _Rhythm ("Mode 13: x rhythm (0 steady, 1 flame, 2 crystal, 3 breath, 4 molten, 5 current, 6 hover, 7 rest, 8 crawl, 9 beat), y depth of the dip (share), z steps of the dip, w heat sway (m)", Vector) = (0,0.25,3,0)
        _RhythmShape ("Mode 13: the rhythm's own shape numbers (luz-zonas.json shape; Rendering.Pulses)", Vector) = (0,0,0,0)
        _Current ("Mode 13: the water current a glowing strand sways in (NucleoToon _Current, same wave; 0 off)", Float) = 0
        _CrystalRayTop ("Mode 0 crystal rays: shown only while their crystal (the quad's top) is this far inside the view's top (clip y)", Float) = 1.02
        _ShaftStill ("Mode 0 drawn still (1: a waterfall, not a light shaft; no ShaftLife motion)", Float) = 0
        _BeatSteps ("Mode 7: heartbeat in flat steps (0 = the smooth swell of every lamp; the giant's heart, arte-final)", Float) = 0
        _BeatSwell ("Mode 7: glow added at full beat (0 = 0.6) and growth of the quad at full beat (share)", Vector) = (0,0,0,0)
        [Header(Night sky (modes 14 to 16))] _MoonDisc ("Moon disc", Color) = (0.91,0.96,0.91,1)
        _MoonShade ("Moon terminator and craters", Color) = (0.66,0.77,0.64,1)
        _MoonGlow ("Moon glow, near step", Color) = (0.29,0.54,0.53,1)
        _MoonGlowFar ("Moon glow, far step (the wisp)", Color) = (0.16,0.37,0.43,1)
        _MoonShape ("Moon: disc share of the quad, light side (+1 right), wisp drift, lit share", Vector) = (0.38,1,0.05,0.8)
        _CloudShade ("Cloud shade", Color) = (0.16,0.37,0.43,1)
        _CloudBody ("Cloud body", Color) = (0.29,0.54,0.53,1)
        _CloudLit ("Cloud lit rim", Color) = (0.56,0.72,0.64,1)
        _StarBright ("Star, bright", Color) = (0.91,0.96,0.91,1)
        _StarDim ("Star, dim", Color) = (0.56,0.72,0.64,1)
        _StarTwinkle ("Star twinkle rate range (rad/s): x min, y max", Vector) = (0.5,1.9,0,0)
        _Drift ("Mote drift (m)", Float) = 0.6
        [Header(Sky (mode 8))] _SkyTop ("Sky, top", Color) = (0.12,0.31,0.39,1)
        _SkyHigh ("Sky, high", Color) = (0.18,0.44,0.48,1)
        _SkyLow ("Sky, low", Color) = (0.62,0.75,0.66,1)
        _SkyHorizon ("Sky, horizon", Color) = (0.95,0.77,0.54,1)
        _SkySteps ("Sky steps (room y: horizon|low, low|high, high|top; w ragged edge m)", Vector) = (6,9,13,0.6)
        [Header(Water (modes 9 to 12))] _Pull ("Pull toward the camera along the view ray (m)", Float) = 0
        _WaterWave ("Wave: amplitude m, length m, speed, line width m", Vector) = (0.05,3,1.2,0.1)
        _WaterLife ("Volume glow, foam share, foam drift m/s, shore foam m", Vector) = (0.2,0.18,0.35,0.45)
        _WaterCaustic ("Caustics: glow, lines per m, drift, fade depth m", Vector) = (0.12,0.9,0.25,4)
        _WaterRing ("Rings: glow, speed m/s, life s; w share of the surface line broken into gaps", Vector) = (0.9,1.3,0.9,0)
        _WaterFoam ("Foam colour", Color) = (0.85,1,0.95,1)
        _WaterSheet ("Surface seen from below: glow (0 off), depth m, drift speed", Vector) = (0,0.4,0.5,0)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NucleoCommon.hlsl"
            #include "NucleoShaft.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _MoonDisc, _MoonShade, _MoonGlow, _MoonGlowFar, _MoonShape, _CloudShade, _CloudBody, _CloudLit, _StarBright, _StarDim, _StarTwinkle, _SkyTop, _SkyHigh, _SkyLow, _SkyHorizon, _SkySteps;
                float4 _WaterWave, _WaterLife, _WaterCaustic, _WaterRing, _WaterFoam, _WaterSheet;
                float _Intensity, _Mote, _MoteSize, _Drift, _Pull, _ShaftStill, _CrystalPulse;
                float _BeatSteps; float4 _BeatSwell; float4 _Rhythm; float4 _RhythmShape; float _CrystalRayTop; float _Current;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 center : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float seed : TEXCOORD2; float2 extra : TEXCOORD3; };
            // Falling leaves: each quad falls through _Drift metres on its own loop, swaying, turning slowly.
            static const float LeafFallSpeed = 0.35; // m/s at seed 0
            static const float LeafSway = 0.6;       // m

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p;
                o.extra = v.center.xy;
                if (_Mote > 2.5 && _Mote < 3.5) // falling leaves (mode 4, the opening, is a plain quad)
                {
                    float s = v.center.w;
                    float3 c = TransformObjectToWorld(v.center.xyz);
                    float speed = LeafFallSpeed * (0.6 + 0.8 * frac(s * 5.3));
                    float fall = frac(_Time.y * speed / max(_Drift, 0.01) + s);
                    c.y += _Drift * 0.5 - fall * _Drift;
                    c.x += sin(_Time.y * (0.8 + frac(s * 3.7)) + s * 20.0) * LeafSway;
                    float ang = _Time.y * (1.0 + 2.0 * frac(s * 9.1)) + s * 30.0;
                    float2 q = float2(v.uv.x - 0.5, (v.uv.y - 0.5) * 0.55);
                    float2 r = float2(q.x * cos(ang) - q.y * sin(ang), q.x * sin(ang) + q.y * cos(ang)) * _MoteSize;
                    float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                    p = c + right * r.x + up * r.y;
                    o.seed = s;
                }
                else if (_Mote > 4.5 && _Mote < 5.5)
                {
                    // chimney smoke: each puff rises _Drift metres over its life, drifting downwind and growing;
                    // o.seed carries the life (0 born, 1 gone)
                    float s = v.center.w;
                    float life = frac(_Time.y * 0.07 * (0.7 + 0.6 * frac(s * 7.3)) + s);
                    float3 c = TransformObjectToWorld(v.center.xyz);
                    c.y += life * _Drift;
                    c.x += life * life * _Drift * 0.9 + sin(_Time.y * 0.4 + s * 10.0) * 0.12 * life;
                    float size = _MoteSize * (0.45 + 1.6 * life);
                    float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                    p = c + (right * (v.uv.x - 0.5) + up * (v.uv.y - 0.5) * 0.8) * size;
                    o.seed = life;
                }
                else if (_Mote > 15.5)
                {
                    // a star (mode 16): a still camera-facing square of _MoteSize; the seed sets its own twinkle
                    float3 c = TransformObjectToWorld(v.center.xyz);
                    float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                    p = c + (right * (v.uv.x - 0.5) + up * (v.uv.y - 0.5)) * _MoteSize;
                    o.seed = v.center.w;
                }
                else if (_Mote > 0.5 && _Mote < 1.5)
                {
                    float s = v.center.w;
                    float t = _Time.y * (0.15 + 0.1 * frac(s * 7.1));
                    float3 c = TransformObjectToWorld(v.center.xyz);
                    c += float3(sin(t + s * 6.3) + 0.4 * sin(t * 2.3 + s * 11.0), sin(t * 0.7 + s * 3.1) * 0.6 + 0.3 * sin(t * 1.9 + s * 7.0), cos(t * 0.8 + s * 5.7)) * _Drift;
                    float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                    p = c + (right * (v.uv.x - 0.5) + up * (v.uv.y - 0.5)) * _MoteSize;
                    o.seed = s;
                    // a mote crossing one of the zone's shafts (the composite's fan) catches the light (ShaftLife)
                    o.extra = float2(0, 0);
                    if (ShaftAlive() && _NucleoShaftView.x > 0.0)
                    {
                        float4 cc = TransformWorldToHClip(c);
                        float2 su = cc.xy / cc.w * float2(0.5, 0.5 * _ProjectionParams.x) + 0.5;
                        float3 fan = ShaftFan(su, _ScreenParams.x / _ScreenParams.y);
                        o.extra.x = fan.x * fan.y * fan.z * saturate(_NucleoLightShaft.x * 2.0) * _NucleoShaftView.x;
                    }
                }
                else
                {
                    p = TransformObjectToWorld(v.positionOS.xyz);
                    o.seed = 0;
                    if (_Mote < 0.5 && _ShaftStill < 0.5 && ShaftAlive())
                    {
                        // a shaft (mode 0): sways about its top and its foot slides a little against the camera
                        float3 top = TransformObjectToWorld(float3(0, 0, 0));
                        o.seed = top.x * 1.37 + top.y * 0.71 + top.z * 2.3;
                        o.extra = float2(length(p - top), 0); // metres from the source (the dust bands run along it)
                        p = ShaftQuadVertex(p, top, v.uv.y, o.seed);
                    }
                    // a crystal's ray shows only while its crystal is in view: with the crystal above the frame, no light
                    // falls out of nowhere (luces-emisor)
                    if (_Mote < 0.5 && _CrystalPulse > 0.5)
                    {
                        float4 tc = TransformWorldToHClip(TransformObjectToWorld(float3(0, 0, 0)));
                        if (tc.w > 0.0 && tc.y / tc.w * _ProjectionParams.x > _CrystalRayTop) p = TransformObjectToWorld(float3(0, 0, 0));
                    }
                }
                // heat over molten metal (mode 13 with _Rhythm.w): the strands sway in a wave running up from the mouth
                if (_Mote > 12.5 && _Rhythm.w > 0.0)
                {
                    float3 org = TransformObjectToWorld(float3(0, 0, 0));
                    float up = max(0.0, p.y - org.y);
                    p.x += _Rhythm.w * saturate(up) * sin(up * 3.1 - _Time.y * 2.6 + org.x * 1.7 + p.x * 0.9);
                }
                // a glowing strand's light (mode 13 with _Current; halos-agua): swayed by the same slow current as the strand
                // it lives in (NucleoToon ApplySway), from the same origin, so the light never leaves its alga
                if (_Mote > 12.5 && _Current > 0.0)
                {
                    float3 org = TransformObjectToWorld(float3(0, 0, 0));
                    float h = max(0.0, org.y - p.y);
                    float ph = _Time.y * 0.8 + org.x * 0.37 + org.z * 0.53 - h * 1.4;
                    p.x += _Current * h * (0.7 * sin(ph) + 0.3 * sin(ph * 1.9 + 1.7));
                }
                // the giant's heart (mode 7 with _BeatSteps): each beat swells the glow's quad in flat steps round its centre
                if (_Mote > 6.5 && _Mote < 7.5 && _BeatSteps > 0.5 && _BeatSwell.y > 0.0)
                {
                    float3 org = TransformObjectToWorld(float3(0, 0, 0));
                    p = org + (p - org) * (1.0 + _BeatSwell.y * floor(_NucleoBeat.w * _BeatSteps + 0.5) / _BeatSteps);
                }
                o.positionWS = p;
                o.uv = v.uv;
                // Pulled along the view ray: same place on screen, nearer in depth (the water covers what stands in it).
                if (_Pull > 0.0)
                {
                    float3 toCam = unity_OrthoParams.w > 0.5 ? UNITY_MATRIX_V[2].xyz : normalize(_WorldSpaceCameraPos - p);
                    p += toCam * _Pull;
                }
                o.positionCS = TransformWorldToHClip(p);
                return o;
            }

            // t (0-1) cut into n + 1 flat levels; each seam is an ordered dither 0.24 of a step wide
            float SkyStep(float t, float n, float dz)
            {
                float u = t * n, f = frac(u);
                return (floor(u) + step(lerp(0.38, 0.62, dz), f)) / n;
            }

            // The lake breathing (WorldMotion, Lagos): x the line's offset (m), y extra caustic glints. Visual only.
            float4 _NucleoWaterBreath;

            // Surface line height above its rest (m) at world x: two waves (WaterLook.SurfaceOffset is the same formula,
            // without the breath, which is only seen).
            float WaterWaveAt(float x)
            {
                float k = 6.2831853 / max(0.2, _WaterWave.y), w = _WaterWave.z, t = _Time.y;
                return _NucleoWaterBreath.x + _WaterWave.x * (0.65 * sin(x * k + t * w) + 0.35 * sin(x * k * 2.3 - t * w * 1.6 + 1.3));
            }

            // The volume's light at a point `depth` metres under the surface: a flat glow plus thin caustic lines (a
            // value-noise contour, cut hard so the palette keeps them as lines) that drift and fade with depth.
            float WaterVolume(float3 p, float depth)
            {
                float s = _WaterCaustic.y, t = _Time.y * _WaterCaustic.z;
                float n = NucleoValueNoise(float3(p.x * s + t * 0.6, p.y * s * 1.7 - t * 0.3, t));
                n = 0.6 * n + 0.4 * NucleoValueNoise(float3(p.x * s * 2.1 - t * 0.4, p.y * s * 2.9, 3.0 + t * 0.7));
                float ln = step(abs(n - 0.5), 0.02);
                // broken into short dashes, so they read as glints of light, not a drawn net
                ln *= step(0.45, NucleoValueNoise(float3(p.x * s * 3.0, p.y * s * 3.0, t * 1.3 + 7.0)));
                float fade = saturate(1.0 - depth / max(0.1, _WaterCaustic.w));
                fade = fade > 0.66 ? 1.0 : (fade > 0.33 ? 0.6 : (fade > 0.0 ? 0.3 : 0.0)); // three flat steps
                return _WaterLife.x + _WaterCaustic.x * (1.0 + _NucleoWaterBreath.y) * ln * fade;
            }

            // The surface seen from below (bajo-agua): just under the undulating line a moving sheet of light, short
            // bright dashes drifting both ways at two speeds, brighter right under the line and dimmer lower down (two
            // flat steps), never one ruled line. `under` = metres under the moving line.
            float WaterSheet(float3 p, float under)
            {
                if (_WaterSheet.x <= 0.0 || under < 0.0 || under > _WaterSheet.y) return 0.0;
                float t = _Time.y * _WaterSheet.z;
                float a = NucleoValueNoise(float3(p.x * 1.7 + t, under * 7.0, t * 0.9));
                float b = NucleoValueNoise(float3(p.x * 3.3 - t * 1.4, under * 11.0 + 4.0, t * 1.3 + 2.0));
                float n = a * 0.6 + b * 0.4;
                float top = under < _WaterSheet.y * 0.4 ? 1.0 : 0.5;
                return _WaterSheet.x * top * (n > 0.6 ? 1.0 : (n > 0.5 ? 0.45 : 0.0));
            }

            // A value cut into `steps` flat levels.
            float RhythmSteps(float x, float steps) { return floor(saturate(x) * steps + 0.5) / steps; }

            // The rhythm of an emitter's light (mode 13; pulsos-propios): each family its own function, rooted in what it
            // is (Rendering.Pulses draws the same on the CPU and documents _RhythmShape per family). period (s) and phase
            // (0-1) are the emitter's own (baked by EmitterLight.Rhythm): its own rate, not just an offset.
            float EmitterRhythm(float period, float phase, float3 org, float3 pos)
            {
                float kind = _Rhythm.x, depth = _Rhythm.y, steps = max(1.0, _Rhythm.z);
                if (kind < 0.5 || period <= 0.0) return 1.0;
                float t = _Time.y / period + phase;
                float4 s = _RhythmShape;
                if (kind < 1.5)
                {
                    // a flame: a quick flicker of layered noise; a gust now and then gutters it, a burst flares it
                    float n = ShaftNoise(t * 5.0 + phase * 31.0) * 0.6 + ShaftNoise(t * 13.0 + phase * 17.0) * 0.4;
                    float gutter = step(1.0 - s.x, ShaftNoise(t * 0.9 + phase * 7.0));
                    float burst = step(1.0 - s.z, ShaftNoise(t * 2.3 + phase * 11.0 + 5.0));
                    return 1.0 - depth * RhythmSteps(n, steps) - s.y * gutter + s.w * burst;
                }
                if (kind < 2.5)
                {
                    // a crystal: its cluster's slow stepped pulse, and once every s.x periods a glint that runs along its
                    // edge for one period (a band s.z m wide sweeping across s.y m each way)
                    float base = lerp(1.0 - depth, 1.0, saturate(CrystalPulse(CrystalSeed(org))));
                    float every = max(1.0, s.x), c = fmod(t, every), glint = 0.0;
                    if (c < 1.0)
                    {
                        float along = dot(pos.xy - org.xy, float2(0.8, 0.6)) / max(0.01, s.y);
                        glint = step(abs(along - (-1.0 + 2.0 * c)) * max(0.01, s.y), s.z);
                    }
                    return base + s.w * glint;
                }
                if (kind < 3.5)
                {
                    float dip = 0.5 - 0.5 * cos(NUCLEO_TAU * (t + 0.35 * ShaftNoise(t * 0.7 + phase * 9.0)));        // a slow, uneven breath
                    return 1.0 - depth * RhythmSteps(dip, steps);
                }
                if (kind < 4.5) return 1.0 - depth * RhythmSteps(ShaftNoise(t * 2.0 + phase * 23.0), steps);         // molten: slow swells
                if (kind < 5.5)
                {
                    // a glowing strand: brightest as the current pushes it (the wave it sways in, NucleoToon ApplySway),
                    // with its own slow surges
                    float h = max(0.0, org.y - pos.y);
                    float ph = _Time.y * 0.8 + org.x * 0.37 + org.z * 0.53 - h * 1.4;
                    float w = 0.7 * sin(ph) + 0.3 * sin(ph * 1.9 + 1.7);
                    float surge = ShaftNoise(t * 0.6 + phase * 13.0);
                    return 1.0 - depth * RhythmSteps((0.5 - 0.5 * w) * lerp(1.0 - s.x, 1.0, surge), steps);
                }
                if (kind < 6.5)
                {
                    // a hover: slow rise, weighted drop, a damped settle at the bottom; dimmer at the top of its float
                    float u = frac(t), r = clamp(s.x, 0.2, 0.85), lift;
                    if (u < r) lift = smoothstep(0.0, 1.0, u / r);
                    else
                    {
                        float v = (u - r) / (1.0 - r);
                        if (v < 0.42) { float q = smoothstep(0.0, 1.0, v / 0.42); lift = 1.0 - q * q; }
                        else { float w = (v - 0.42) / 0.58; lift = -s.y * sin(w * PI * s.z) * (1.0 - w) * (1.0 - w); }
                    }
                    return 1.0 - depth * RhythmSteps(lift, steps);
                }
                if (kind < 7.5)
                {
                    // resting breath: in, out, then a pause; each breath its own depth
                    float u = frac(t), a = max(0.05, s.x), b = max(0.05, s.y);
                    float k = u < a ? smoothstep(0.0, 1.0, u / a) : (u < a + b ? 1.0 - smoothstep(0.0, 1.0, (u - a) / b) : 0.0);
                    k *= 1.0 - s.z * ShaftHash(floor(t) * 7.13 + phase * 3.0);
                    return 1.0 - depth + depth * RhythmSteps(k, steps);
                }
                if (kind < 8.5)
                {
                    // a barrier: a low flicker and bands of energy crawling up it, ragged across
                    float sp = max(0.05, s.y);
                    float y = pos.y - org.y + (ShaftNoise(pos.x * 2.1 + phase * 9.0) - 0.5) * sp * 0.5;
                    float band = step(frac(y / sp - t * s.x), s.z);
                    return 1.0 - depth * RhythmSteps(ShaftNoise(t * 4.0 + phase * 19.0), steps) + s.w * band;
                }
                // the heart's light from below (beat): a slow ember swell, and the giant's beat in s.y flat steps
                float bw = _NucleoBeat.w, bs = max(1.0, s.y);
                bw = floor(saturate(bw) * bs + 0.5) / bs;
                return (1.0 - depth * RhythmSteps(ShaftNoise(t * 2.0 + phase * 23.0), steps)) * (1.0 + s.x * bw);
            }

            float4 frag(Varyings i) : SV_Target
            {
                if (NucleoIsNormalPass()) discard;
                float a;
                if (_Mote > 13.5)
                {
                    // the night sky (cielo): opaque palette colours only, no blend, no dither, no round halo
                    if (_Mote > 15.5)
                    {
                        // a star: bright, dim or briefly out, on its own rate and phase (NightSky.TwinkleRate/Phase)
                        float s = i.seed;
                        float t = _Time.y * lerp(_StarTwinkle.x, _StarTwinkle.y, frac(s * 7.31)) + frac(s * 13.7) * 6.2831853;
                        float n = sin(t) + 0.6 * sin(t * 2.37 + s * 31.0) + 0.4 * sin(t * 0.53 + s * 11.0);
                        if (n < -1.25) discard;
                        return float4(n > 0.55 ? _StarBright.rgb : _StarDim.rgb, 1);
                    }
                    if (_Mote > 14.5)
                    {
                        // a cloud cell run: its level (NightSky.CloudCells) picks shade, body or lit rim
                        float l = i.extra.x;
                        return float4(l > 2.5 ? _CloudLit.rgb : (l > 1.5 ? _CloudBody.rgb : _CloudShade.rgb), 1);
                    }
                    // the moon: a clean disc with a crescent of shade on the far side and a few craters. Its glow is a
                    // thin cloud drifting across it that catches its light: a ragged horizontal streak in two flat steps
                    // (nearer the disc the lighter one), gaps along it, thinning out toward its ends. Nothing round.
                    float2 d = (i.uv - 0.5) * 2.0 / _MoonShape.x; // in disc radii
                    float r = length(d);
                    float tw = _Time.y * _MoonShape.z;
                    float edge = 1.0 / max(_MoonShape.x, 0.05); // the quad's half size, in disc radii
                    float yc = 0.3 * sin(tw * 2.0) - 0.15;
                    float hh = 0.22 + 0.32 * NucleoValueNoise(float3(d.x * 0.9 - tw * 4.0, 1.0, 9.0));
                    float body = NucleoValueNoise(float3(d.x * 0.6 - tw * 4.0, d.y * 2.8, 3.0));
                    float fall = saturate(abs(d.x) / (edge * 0.92));
                    bool streak = abs(d.y - yc) < hh * (1.0 - fall) && body > 0.3 + 0.45 * fall;
                    if (r < 1.0)
                    {
                        float limb = sqrt(saturate(1.0 - d.y * d.y));
                        bool shade = d.x * _MoonShape.y < limb * (1.0 - 2.0 * _MoonShape.w);
                        float cr = NucleoValueNoise(float3(d * 2.3 + 7.0, 5.0));
                        bool crater = cr > 0.66 && r < 0.82;
                        bool veil = streak && body > 0.72; // where the cloud is thickest it veils the disc
                        return float4(shade || crater || veil ? _MoonShade.rgb : _MoonDisc.rgb, 1);
                    }
                    if (streak) return float4(r < 1.7 + 0.6 * body ? _MoonGlow.rgb : _MoonGlowFar.rgb, 1);
                    discard;
                    return 0;
                }
                if (_Mote > 12.5)
                {
                    // an emitter's light, flat: the step's gain times its rhythm (luces-emisor)
                    float k = EmitterRhythm(i.uv.x, i.uv.y, TransformObjectToWorld(float3(0, 0, 0)), i.positionWS);
                    return float4(_Color.rgb * _Intensity * i.extra.x * k, 1);
                }
                if (_Mote > 8.5)
                {
                    float drain = 1.0 - 0.8 * NucleoCorruptionRaw(i.positionWS);
                    if (_Mote > 11.5)
                    {
                        // water shade: multiply blend set by the material; uv.y is the height above the rest line in the
                        // top cell (cut along the undulating line, so the dark starts at the surface, not a ruled line)
                        if (i.uv.y > -10.0 && i.uv.y > WaterWaveAt(i.positionWS.x) - _WaterWave.w * 0.5) discard;
                        return float4(_Color.rgb, 1);
                    }
                    if (_Mote > 10.5)
                    {
                        // a ring the giant spread: two short dashes running out along the (undulating) line, thinning
                        // and fading in flat steps; extra.x birth time, extra.y strength, uv metres from the centre
                        float age = _Time.y - i.extra.x, st = saturate(i.extra.y);
                        float life = _WaterRing.z * (0.7 + 0.6 * st);
                        if (age < 0.0 || age > life) discard;
                        float k = age / life;
                        float r = 0.15 + age * _WaterRing.y;
                        float dy = i.uv.y - WaterWaveAt(i.positionWS.x);
                        float hw = (0.22 + 0.3 * st) * (1.0 - k);
                        float outer = step(abs(abs(i.uv.x) - r), hw) * step(abs(dy), _WaterWave.w * 0.6);
                        float inner = step(abs(abs(i.uv.x) - r * 0.55), hw * 0.6) * step(abs(dy + 0.05), _WaterWave.w * 0.45) * step(0.35, 1.0 - k);
                        float on = max(outer, inner * 0.6);
                        if (on <= 0.0) discard;
                        float fadeStep = k < 0.4 ? 1.0 : (k < 0.75 ? 0.6 : 0.3);
                        return float4(lerp(_Color.rgb, _WaterFoam.rgb, 0.6) * _WaterRing.x * on * fadeStep * drain, 1);
                    }
                    if (_Mote > 9.5)
                    {
                        // the volume; uv.y carries the depth under the surface of this column (m), uv.x 1 under rock
                        float sheet = i.uv.x < 0.5 ? WaterSheet(i.positionWS, i.uv.y + WaterWaveAt(i.positionWS.x)) : 0.0;
                        return float4(_Color.rgb * (WaterVolume(i.positionWS, max(0.0, i.uv.y)) + sheet) * drain, 1);
                    }
                    // surface band: uv.y height above the rest line (m), uv.x distance to the shore (m)
                    float h = WaterWaveAt(i.positionWS.x);
                    float d = i.uv.y - h;
                    float lw = _WaterWave.w;
                    float shore = _WaterLife.w * (0.75 + 0.25 * sin(_Time.y * 2.1 + i.positionWS.x * 3.0));
                    bool atShore = i.uv.x < shore;
                    if (atShore) lw *= 1.8;
                    if (d > lw * 0.5) discard; // air
                    if (d < -lw * 0.5) return float4(_Color.rgb * (WaterVolume(i.positionWS, -i.uv.y) + WaterSheet(i.positionWS, -d - lw * 0.5)) * drain, 1); // under the line
                    // broken line: in some stretches the light does not catch the surface (still, slowly shifting),
                    // so a wide pool shows glints and gaps instead of one ruled line from shore to shore
                    if (!atShore && _WaterRing.w > 0.0 && NucleoValueNoise(float3(i.positionWS.x * 0.55 + _Time.y * 0.05, 2.5, 11.0)) < 0.2 + 0.6 * _WaterRing.w)
                        return float4(_Color.rgb * WaterVolume(i.positionWS, max(0.0, -i.uv.y)) * drain, 1);
                    float fleck = NucleoValueNoise(float3(i.positionWS.x * 2.2 - _Time.y * _WaterLife.z * 2.2, 0.5, 5.0));
                    bool foam = atShore || fleck > 1.0 - _WaterLife.y;
                    float3 c = foam ? _WaterFoam.rgb * max(_Intensity, 0.6) : _Color.rgb * _Intensity;
                    return float4(c * drain, 1);
                }
                if (_Mote > 7.5)
                {
                    // dusk sky (uv carries room-space x, y): a continuous ramp horizon -> low -> high -> top that the
                    // background palette cuts into many small steps (tighter near the horizon, where the palette has more
                    // warm-to-teal shades), edges barely wavy; the clouds are their own meshes (mode 15)
                    float x = i.uv.x, y = i.uv.y;
                    float rag = (NucleoValueNoise(float3(x * 0.08, 3.0, 7.0)) - 0.5) * _SkySteps.w;
                    float yy = y + rag;
                    float h0 = _SkySteps.x - 2.0;
                    // above the horizon the ramp is cut here into a few wide flat steps (4 from low to high, 3 from
                    // high to top) whose seams are a narrow ordered dither: left continuous, the background palette
                    // cut it into many thin stripes high up
                    float dz = Bayer4(i.positionCS.xy);
                    float3 c;
                    if (yy < _SkySteps.x) c = lerp(_SkyHorizon.rgb, _SkyLow.rgb, saturate((yy - h0) / 2.0));
                    else if (yy < _SkySteps.y) c = lerp(_SkyLow.rgb, _SkyHigh.rgb, SkyStep(saturate((yy - _SkySteps.x) / (_SkySteps.y - _SkySteps.x)), 3.0, dz));
                    else c = lerp(_SkyHigh.rgb, _SkyTop.rgb, SkyStep(saturate((yy - _SkySteps.y) / (_SkySteps.z - _SkySteps.y)), 2.0, dz));
                    // (the clouds are their own groups now, NucleoLight mode 15: no lens band in the gradient)
                    return float4(c, 1);
                }
                if (_Mote > 6.5)
                {
                    // lamp glow: a round (or, on a wide quad, flat elliptical) light in three flat steps that falls to
                    // nothing, flickering 0.85-1.0 out of step with other lamps (phase from the object's position)
                    float2 d = (i.uv - 0.5) * 2.0;
                    float r = length(d);
                    // the outer step thins out in an ordered dither toward its edge: a flat outer ring snapped by the
                    // background palette read as an opaque brown disc
                    float fade = step(Bayer4(i.positionCS.xy), saturate((1.0 - r) / 0.4));
                    float lit = 0.5 * step(r, 0.3) + 0.28 * step(r, 0.6) + 0.22 * step(r, 1.0) * fade;
                    float3 o = TransformObjectToWorld(float3(0, 0, 0));
                    float ph = o.x * 1.7 + o.y * 3.1;
                    float flick = 0.85 + 0.15 * saturate(0.5 + 0.5 * sin(_Time.y * 7.3 + ph) * sin(_Time.y * 2.9 + ph * 1.3));
                    if (_CrystalPulse > 0.5) flick *= CrystalPulse(CrystalSeed(o)); // a crystal's halo breathes with it
                    float bw = _NucleoBeat.w;
                    if (_BeatSteps > 0.5) { bw = floor(bw * _BeatSteps + 0.5) / _BeatSteps; flick = 1.0; } // the heart: a clear thump, no flicker
                    return float4(_Color.rgb * _Intensity * lit * flick * (1.0 + bw * (_BeatSwell.x > 0.0 ? _BeatSwell.x : 0.6)), 1); // heartbeat (WorldMotion)
                }
                if (_Mote > 4.5)
                {
                    // a puff of smoke: a flat soft blob, thinner as it rises
                    float2 d = (i.uv - 0.5) * 2.0;
                    float q = 1.0 - dot(d, d);
                    if (q <= 0.0) discard;
                    float fade = (1.0 - i.seed) * saturate(i.seed * 8.0);
                    a = (0.3 + 0.3 * step(0.25, q) + 0.4 * step(0.6, q)) * fade; // three steps of alpha
                    return float4(_Color.rgb * _Intensity * a, 1);
                }
                if (_Mote > 3.5)
                {
                    // light opening: a ragged, painted shape (taller than wide, noisy rim) in two flat levels, so the
                    // palette snap cannot turn a smooth gradient into concentric rings; what stands in front cuts it.
                    float2 d = (i.uv - 0.5) * float2(2.0, 2.0);
                    float ang = atan2(d.y, d.x);
                    float warp = NucleoValueNoise(float3(cos(ang) * 1.7 + 3.0, sin(ang) * 1.7 + 3.0, 1.0)) - 0.5;
                    float warp2 = NucleoValueNoise(float3(i.uv * 9.0, 2.0)) - 0.5;
                    float r = length(d * float2(1.0, 0.8)) * (1.0 + 0.45 * warp) + 0.06 * warp2;
                    a = r < 0.42 ? 1.0 : (r < 0.8 ? 0.45 : 0.0);
                    float corruptO = NucleoCorruptionRaw(i.positionWS);
                    return float4(_Color.rgb * _Intensity * a * (1.0 - 0.8 * corruptO), 1);
                }
                if (_Mote > 2.5)
                {
                    // a leaf: an opaque little ellipse with a darker half (no light, it is painted by the palette)
                    float2 d = (i.uv - 0.5) * 2.0;
                    if (dot(d, d) > 1.0) discard;
                    float shade = i.uv.y > 0.5 ? 1.0 : 0.7;
                    return float4(_Color.rgb * shade, 1);
                }
                if (_Mote > 1.5)
                {
                    // soft fog bank: wide radial falloff, in FOG_STEPS flat levels with an ordered dither between them
                    // (anillos-fondo, audit row 9): smooth, the composite's palette snap cut it into concentric elliptical
                    // bands round the bank (N1's pink banks behind the golem); dithered, the snap has no edge to follow
                    float2 d = (i.uv - 0.5) * 2.0;
                    a = saturate(1.0 - dot(d, d)); a *= a;
                    const float FOG_STEPS = 4.0;
                    float fa = a * FOG_STEPS, fb = floor(fa);
                    a = (fb + step(Bayer4(i.positionCS.xy), fa - fb)) / FOG_STEPS;
                }
                else if (_Mote > 0.5)
                {
                    // firefly: a dot that breathes and sometimes goes dark
                    float2 d = i.uv - 0.5;
                    float blink = saturate(sin(_Time.y * (0.7 + frac(i.seed * 13.0)) + i.seed * 40.0) * 1.6);
                    a = saturate(1.0 - dot(d, d) * 4.0) * blink * (1.0 + i.extra.x);
                }
                else
                {
                    float across = sin(i.uv.x * PI);
                    float along = (1.0 - i.uv.y) * saturate(i.uv.y * 6.0);
                    // alive (ShaftLife): its own slow breath; still: the old ripple along x
                    float breathe = ShaftAlive() && _ShaftStill < 0.5 ? 0.925 * ShaftBreath(i.seed) : 0.85 + 0.15 * sin(_Time.y * 0.6 + i.positionWS.x);
                    bool living = ShaftAlive() && _ShaftStill < 0.5;
                    if (living) breathe *= ShaftStreak(i.extra.x, i.uv.x, i.seed);
                    if (_CrystalPulse > 0.5) breathe *= CrystalRayPulse(CrystalSeed(TransformObjectToWorld(float3(0, 0, 0))));
                    a = across * across * along * breathe;
                }
                // Light is drained where the world is corrupted.
                float corrupt = NucleoCorruptionRaw(i.positionWS);
                float3 c = _Color.rgb * _Intensity * a * (1.0 - 0.8 * corrupt);
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}
