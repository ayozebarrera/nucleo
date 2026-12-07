using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>Tuning of deep water and the AGUA power, loaded from <c>Assets/Nucleo/Data/agua.json</c>.
    /// Implements design/zonas/lagos-turquesa.md § "El poder del Agua" (LD1, LD2, LD4). No number lives in code.</summary>
    [Serializable]
    public sealed class AguaConfig
    {
        /// <summary>Without AGUA (LD1): seconds the giant sinks before the water puts it back on firm floor.</summary>
        public float sinkTime = 0.6f;
        /// <summary>Without AGUA: sinking speed (m/s, positive) while the core goes dark.</summary>
        public float sinkSpeed = 2.5f;
        /// <summary>Without AGUA: crack glow left at the end of the sink (0 = fully dark, 1 = unchanged).</summary>
        public float sinkDim = 0f;
        /// <summary>With AGUA: horizontal speed multiplier in water (6.5 → 4.5 m/s).</summary>
        public float speedMult = 0.7f;
        /// <summary>With AGUA: horizontal acceleration in water (m/s²).</summary>
        public float accel = 30f;
        /// <summary>With AGUA: gravity multiplier in water.</summary>
        public float gravityMult = 0.3f;
        /// <summary>With AGUA: cap of the sinking speed (m/s, positive).</summary>
        public float maxSinkSpeed = 3f;
        /// <summary>With AGUA: rising speed while jump is held (m/s).</summary>
        public float riseSpeed = 3.5f;
        /// <summary>With AGUA: seconds to reach <see cref="riseSpeed"/>.</summary>
        public float riseTime = 0.1f;
        /// <summary>With AGUA: a jump press this many seconds before the body can jump out still jumps out (roadmap
        /// 0af: bobbing at the surface, the body's centre goes in and out of the water, and half the presses were lost).</summary>
        public float jumpOutBuffer = 0.15f;
        /// <summary>With AGUA: for this many seconds after swimming, a body whose feet are still in the water (its centre
        /// just out, bobbing) can jump out as from the water. Never after a jump out (no running on the water).</summary>
        public float surfaceGrace = 0.4f;
        /// <summary>Gentle current '{' push (m/s): one can swim against it slowly.</summary>
        public float gentleCurrent = 2f;
        /// <summary>Strong current '^' '&lt;' '&gt;' push (m/s): stronger than swimming.</summary>
        public float strongCurrent = 6f;
        /// <summary>Look: glow of the water volume, of its surface line and of the current streaks (light shader intensity).</summary>
        public float bodyGlow = 0.12f, surfaceGlow = 0.55f, streakGlow = 0.3f;
        /// <summary>Look: speed of the current streaks (m/s) per m/s of push, and their length (m).</summary>
        public float streakSpeedK = 0.5f, streakLength = 0.6f;
        /// <summary>Look: extra glow of the band just under the surface (0 = none) and its depth (m): the water reads
        /// lighter at the top, like a lit surface over deep water. Drawn in two steps (the top part gets all of it, the
        /// lower part half), so the band fades instead of ending in a hard edge.</summary>
        public float shallowGlow = 0f, shallowDepth = 1.2f;
        /// <summary>Look: glow of the short glints drifting on the surface (0 = none), the share of surface cells with
        /// one, and how fast they drift (m/s).</summary>
        public float glintGlow = 0f, glintShare = 0.3f, glintSpeed = 0.12f;
        /// <summary>Look: how far (m) the water's light layers are pulled toward the camera along each view ray. They are
        /// authored at <see cref="OverlayZ"/> (so they keep their place on screen) but must be drawn in front of the
        /// nearest part of anything standing in the water, or that part (the giant's near arm) shows dry.</summary>
        public float overlayPull = 1f;
        /// <summary>Splash (agua-viva, toned down 2026-12-04 at the developer's request: "demasiado" hopping along the
        /// surface): vertical speed (m/s) below which breaking the surface only rings, seconds between two splashes, the
        /// share of strength a splash has climbing out, the splash sheet's scale at strength 0 and 1, and the strength
        /// from which a second, smaller sheet joins it.</summary>
        public float splashMinSpeed = 3f, splashCooldown = 0.7f, splashExit = 0.45f,
            splashScaleMin = 0.45f, splashScaleMax = 0.95f, splashDoubleAt = 0.9f;
        /// <summary>Look: depth (room z, toward the camera is negative) at which the water's layers are authored.</summary>
        public const float OverlayZ = -0.7f;
        /// <summary>Depth in front of the play plane (m, positive) that the water's layers cover once pulled.</summary>
        public float CoveredDepth => -OverlayZ + overlayPull;
        /// <summary>Which way the gentle current '{' of each room flows: toward (+1) or away from (-1) a door.</summary>
        public List<GentleFlow> gentleFlows = new();

        /// <summary>Rising acceleration (m/s²).</summary>
        public float RiseAccel => riseSpeed / Mathf.Max(0.01f, riseTime);

        /// <summary>Parses agua.json; null or empty text gives the defaults.</summary>
        public static AguaConfig FromJson(string json) =>
            string.IsNullOrWhiteSpace(json) ? new AguaConfig() : JsonUtility.FromJson<AguaConfig>(json) ?? new AguaConfig();

        /// <summary>Problems in the values (empty when valid).</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            if (sinkTime <= 0f) e.Add("sinkTime must be > 0");
            if (sinkSpeed <= 0f) e.Add("sinkSpeed must be > 0");
            if (sinkDim < 0f || sinkDim > 1f) e.Add("sinkDim must be in [0,1]");
            if (speedMult <= 0f || speedMult > 1f) e.Add("speedMult must be in (0,1]");
            if (accel <= 0f) e.Add("accel must be > 0");
            if (gravityMult <= 0f || gravityMult > 1f) e.Add("gravityMult must be in (0,1]");
            if (maxSinkSpeed <= 0f) e.Add("maxSinkSpeed must be > 0");
            if (riseSpeed <= 0f) e.Add("riseSpeed must be > 0");
            if (riseTime <= 0f) e.Add("riseTime must be > 0");
            if (gentleCurrent <= 0f) e.Add("gentleCurrent must be > 0");
            if (strongCurrent <= gentleCurrent) e.Add("strongCurrent must be > gentleCurrent");
            if (overlayPull < 0f || overlayPull > 3f) e.Add("overlayPull must be in [0,3]");
            foreach (var f in gentleFlows)
                if (string.IsNullOrEmpty(f.room) || string.IsNullOrEmpty(f.door) || (f.sign != 1 && f.sign != -1))
                    e.Add("gentleFlows entries need room, door and sign ±1");
            return e;
        }
    }

    /// <summary>The gentle current of a room flows toward (<c>sign</c> 1) or away from (-1) one of its doors.</summary>
    [Serializable]
    public sealed class GentleFlow
    {
        /// <summary>Room id.</summary>
        public string room;
        /// <summary>Door character in that room's grid.</summary>
        public string door;
        /// <summary>+1 toward the door, -1 away from it.</summary>
        public int sign = 1;
    }

    /// <summary>Pure rules of the water cells (LD11 letters): what is water, and how each current pushes.</summary>
    public static class WaterCells
    {
        /// <summary>Clean deep water, gentle current and strong currents.</summary>
        public static bool IsWater(char c) => c == '~' || c == '{' || c == '^' || c == '<' || c == '>';

        /// <summary>The lake creatures that live in the water (u jellyfish, y eel, z crab): their cell is water when the
        /// water surrounds it (at least two of its four neighbours), so placing one in a lake leaves no dry hole in it.</summary>
        public static bool IsSwimmer(char c) => c == 'u' || c == 'y' || c == 'z';

        /// <summary>The character a cell is drawn and played as: a swimmer's cell inside water reads as still water
        /// '~'; every other cell as itself.</summary>
        public static char Filled(Func<int, int, char> at, int x, int y)
        {
            char c = at(x, y);
            if (!IsSwimmer(c)) return c;
            int n = (IsWater(at(x - 1, y)) ? 1 : 0) + (IsWater(at(x + 1, y)) ? 1 : 0) + (IsWater(at(x, y - 1)) ? 1 : 0) + (IsWater(at(x, y + 1)) ? 1 : 0);
            return n >= 2 ? '~' : c;
        }

        /// <summary>True for the current letters.</summary>
        public static bool IsCurrent(char c) => c == '{' || c == '^' || c == '<' || c == '>';

        /// <summary>Push of a cell (m/s). <paramref name="gentleDir"/> is the room's gentle direction at that cell
        /// (unit axis vector, zero when the room has none).</summary>
        public static Vector2 Current(char c, AguaConfig a, Vector2 gentleDir) => c switch
        {
            '^' => new Vector2(0f, a.strongCurrent),
            '<' => new Vector2(-a.strongCurrent, 0f),
            '>' => new Vector2(a.strongCurrent, 0f),
            '{' => gentleDir * a.gentleCurrent,
            _ => Vector2.zero,
        };

        /// <summary>Axis-snapped gentle direction at <paramref name="cell"/> for a flow toward (sign 1) or away from
        /// (-1) <paramref name="door"/>: the dominant axis of the offset, so a shaft flows along it and a tunnel along it.</summary>
        public static Vector2 GentleDir(Vector2 cell, Vector2 door, int sign)
        {
            var d = (door - cell) * sign;
            if (d.sqrMagnitude < 1e-4f) return Vector2.zero;
            return Mathf.Abs(d.x) >= Mathf.Abs(d.y) ? new Vector2(Mathf.Sign(d.x), 0f) : new Vector2(0f, Mathf.Sign(d.y));
        }

        /// <summary>Row of the top water cell of the column <paramref name="x"/> through <paramref name="y"/> when that
        /// water has an open surface (the cell above it is neither water nor <paramref name="solid"/>), or null (no
        /// water there, or water closed by a ceiling). Starts up to <paramref name="below"/> rows under <paramref name="y"/>
        /// when the cell itself is not water (a body just out of the water looks down for the surface it left).</summary>
        public static int? SurfaceRow(Func<int, int, char> at, Func<char, bool> solid, int x, int y, int below = 2)
        {
            int start = y;
            while (!IsWater(at(x, start)) && start > y - below) start--;
            if (!IsWater(at(x, start))) return null;
            int top = start;
            for (int guard = 0; IsWater(at(x, top + 1)) && guard < 512; guard++) top++;
            char above = at(x, top + 1);
            return solid(above) ? null : top;
        }
    }

    /// <summary>With AGUA (LD2): the giant walks the bottom and the water lightens it. Holding jump rises, releasing
    /// sinks slowly, a jump pressed at the surface is a normal jump out. Currents are added by the caller as a
    /// separate displacement, so the body's own velocity never stores them.</summary>
    public sealed class Swimmer
    {
        readonly AguaConfig a;
        /// <summary>True from a jump out at the surface (or a launch) until the body falls again.</summary>
        public bool JumpingOut { get; private set; }

        /// <summary>Creates a swimmer with the given tuning.</summary>
        public Swimmer(AguaConfig config) { a = config ?? throw new ArgumentNullException(nameof(config)); }

        /// <summary>Speed of a submerged mushroom's launch while it lasts (0 = none). LD5 (lagos-turquesa.md): the
        /// mushroom throws the giant as if it stood at the surface, so the water does not slow the launch; the caller
        /// keeps this speed until the feet are out of the water.</summary>
        public float Launch { get; private set; }

        /// <summary>Forgets the jump out and the launch (on leaving the water or a respawn).</summary>
        public void Reset() { JumpingOut = false; Launch = 0f; }

        float pressAge = float.MaxValue, sinceSwim = float.MaxValue;

        /// <summary>Out of the water by the body's centre (the caller's water test): true if the body jumps out now, at
        /// <see cref="AguaConfig"/>.jumpSpeed (the caller sets it). That is a jump press (or one up to jumpOutBuffer
        /// earlier) while the feet are still in the water within surfaceGrace of swimming, and not after a jump out:
        /// bobbing at the surface the centre rises out of the water between strokes, and a press then was lost (roadmap
        /// 0af, L8). Call it every frame the body is not in the water, before <see cref="Reset"/>.</summary>
        public bool JumpFromSurface(bool jumpPressed, bool feetInWater, float vy, float dt)
        {
            sinceSwim += dt;
            pressAge = jumpPressed ? 0f : pressAge + dt;
            if (!feetInWater || JumpingOut || vy > a.riseSpeed || sinceSwim > a.surfaceGrace || pressAge > a.jumpOutBuffer) return false;
            JumpingOut = true; pressAge = sinceSwim = float.MaxValue;
            return true;
        }

        /// <summary>New body velocity in water. <paramref name="v"/>: velocity after the land motor's step;
        /// <paramref name="maxSpeed"/>, <paramref name="gravity"/>, <paramref name="jumpSpeed"/>: land tuning;
        /// <paramref name="atSurface"/>: the head is out of the water; <paramref name="groundJump"/>: the motor just
        /// jumped off the bottom (not at the surface), which is capped to the rising speed; <paramref name="vyBefore"/>: the
        /// vertical speed before the land motor's step (its gravity is not the swimmer's: holding jump rises from it, see
        /// below). <paramref name="mushroom"/>: a living mushroom launched the body this frame (roadmap 0af: only then
        /// does a fast rise under water become a launch; any other upward kick under water is capped to the rising speed,
        /// so no launch is left where L8's submerged mushrooms used to be).</summary>
        public Vector2 Step(Vector2 v, float move, bool jumpHeld, bool jumpPressed, bool atSurface, bool groundJump,
            float maxSpeed, float gravity, float jumpSpeed, float dt, float vyBefore = float.NegativeInfinity, bool mushroom = true)
        {
            v.x = Mathf.MoveTowards(v.x, Mathf.Clamp(move, -1f, 1f) * maxSpeed * a.speedMult, a.accel * dt);
            pressAge = jumpPressed ? 0f : pressAge + dt;
            if (!JumpingOut) sinceSwim = 0f;
            if (pressAge <= a.jumpOutBuffer && atSurface) { JumpingOut = true; pressAge = sinceSwim = float.MaxValue; v.y = jumpSpeed; return v; }
            if (groundJump && !atSurface) v.y = Mathf.Min(v.y, a.riseSpeed);
            // A submerged mushroom (LD5): the launch keeps its full speed to the surface; rock overhead ends it.
            if (Launch > 0f) { if (v.y <= 0f) Launch = 0f; else { v.y = Launch; return v; } }
            if (v.y > a.riseSpeed && !JumpingOut && !atSurface && !mushroom) v.y = a.riseSpeed;
            if (v.y > a.riseSpeed && !JumpingOut && !atSurface) { JumpingOut = true; Launch = v.y + gravity * dt; v.y = Launch; return v; } // + the land motor's step
            // A jump out keeps its speed and only feels the lightened gravity.
            if (v.y > a.riseSpeed) { JumpingOut = true; v.y -= gravity * a.gravityMult * dt; return v; }
            if (JumpingOut && v.y > 0f) { v.y -= gravity * a.gravityMult * dt; return v; }
            JumpingOut = false;
            // Holding jump turns any sink into the rise within riseTime (LD2). It starts from the speed before the land
            // motor's step: sinking, the motor's falling gravity (×fallGravityMult, 37 m/s²) is more than RiseAccel
            // (35 m/s²), so a sink could never be turned round mid-water and the giant went down to the bottom (L5,
            // recorrido atascos-dia). A jump off the bottom (above) is kept: it is the larger of the two.
            if (jumpHeld) v.y = Mathf.MoveTowards(Mathf.Max(v.y, vyBefore), a.riseSpeed, a.RiseAccel * dt);
            else v.y = Mathf.Max(v.y - gravity * a.gravityMult * dt, -a.maxSinkSpeed);
            return v;
        }
    }

    /// <summary>Without AGUA (LD1): the cold water dims the core, the giant sinks for <see cref="AguaConfig.sinkTime"/>
    /// and is put back on the last firm floor it stood on, with no damage.</summary>
    public sealed class WaterSink
    {
        readonly AguaConfig a;
        float t;
        /// <summary>True while sinking.</summary>
        public bool Active { get; private set; }
        /// <summary>Crack glow multiplier: 1 at the start, <see cref="AguaConfig.sinkDim"/> at the end.</summary>
        public float Glow => Active ? Mathf.Lerp(1f, a.sinkDim, Mathf.Clamp01(t / a.sinkTime)) : 1f;
        /// <summary>Velocity while sinking.</summary>
        public Vector2 Velocity => new(0f, -a.sinkSpeed);

        /// <summary>Creates the sink with the given tuning.</summary>
        public WaterSink(AguaConfig config) { a = config ?? throw new ArgumentNullException(nameof(config)); }

        /// <summary>Starts sinking (ignored if already sinking).</summary>
        public void Begin() { if (Active) return; Active = true; t = 0f; }

        /// <summary>Advances; true on the step the sink ends (the caller puts the giant back).</summary>
        public bool Tick(float dt)
        {
            if (!Active) return false;
            t += dt;
            if (t < a.sinkTime) return false;
            Active = false;
            return true;
        }
    }

    /// <summary>The last firm floor the giant stood on: grounded, both feet over ground, not in water.</summary>
    public sealed class FirmFloor
    {
        /// <summary>Last firm position, or null before the first.</summary>
        public Vector3? Point { get; private set; }

        /// <summary>Records <paramref name="feet"/> when it is firm floor.</summary>
        public void Observe(bool grounded, bool bothFeetOverGround, bool inWater, Vector3 feet)
        {
            if (grounded && bothFeetOverGround && !inWater) Point = feet;
        }

        /// <summary>Where the water returns the giant: the firm floor, or <paramref name="fallback"/> if none yet.</summary>
        public Vector3 ReturnPoint(Vector3 fallback) => Point ?? fallback;

        /// <summary>Forgets the floor (a new room).</summary>
        public void Clear() => Point = null;
    }

    /// <summary>How a biome's water moves (Biomes/*.json "waterLook"; agua-viva, 2026-12-04). Read by the water's light
    /// material (Nucleo/Light modes 9-11): the surface line undulates and carries foam, the volume shows slow caustic
    /// lines near the surface and darkens what is under it, rings spread where the giant breaks the surface.</summary>
    [Serializable]
    public sealed class WaterLook
    {
        /// <summary>Surface wave height (m, half the swing), length (m) and speed (rad/s of the main wave).</summary>
        public float waveAmp = 0.05f, waveLength = 3f, waveSpeed = 1.2f;
        /// <summary>Thickness of the bright surface line (m).</summary>
        public float lineWidth = 0.1f;
        /// <summary>Share of the line covered by moving foam flecks (0-1) and their drift (m/s).</summary>
        public float foamShare = 0.18f, foamSpeed = 0.35f;
        /// <summary>Width (m) of the foam that laps against the shore where the surface meets rock (0 = none).</summary>
        public float shoreFoam = 0.45f;
        /// <summary>Glow of the caustic lines in the volume (0 = none), their size (lines per m) and drift (per s), and
        /// the depth under the surface where they have faded out (m).</summary>
        public float causticGlow = 0.12f, causticScale = 0.9f, causticSpeed = 0.25f, causticDepth = 4f;
        /// <summary>How much the water darkens and tints what is under it (0 = only the additive glow, 1 = the water
        /// colour multiplies everything).</summary>
        public float shade = 0.2f;
        /// <summary>Glow of the rings spread by the giant (0 = none), their speed (m/s) and life (s).</summary>
        public float rippleGlow = 0.9f, rippleSpeed = 1.3f, rippleLife = 0.9f;
        /// <summary>Share of the bright surface line broken into gaps (0 = one unbroken line from shore to shore): the
        /// light catches the surface in stretches, so a wide pool never reads as a ruled line (salas-flojas).</summary>
        public float lineBreak = 0f;
        /// <summary>A narrow shaft of water cut in the rock (a run of at most 6 cells between rock, with water 3 cells
        /// below): how much it darkens what is behind it, as <c>shade</c> (0 = drawn like the rest). G10's well down from
        /// G2 read as a straight column of light (salas-flojas-4).</summary>
        public float channelShade = 0f;
        /// <summary>Share of agua.json's lit band under the surface this biome keeps (1 = all, 0 = none): black water has no
        /// light reaching under its skin, and the band's flat top read as a ruled line under the surface (salas-flojas-2).</summary>
        public float shallow = 1f;
        /// <summary>The water runs on through the doors at the room's sides (salas-flojas-6): a door cell next to water is
        /// drawn as water, so a flooded passage does not end in a straight vertical edge at the door (M2). Default: off.</summary>
        public bool throughDoors;
        /// <summary>The current's streaks are trails of bubbles of uneven size and spacing instead of straight dashes
        /// (salas-flojas-6: M5's rising current read as straight rain). Default: the dashes.</summary>
        public bool streakBubbles;
        /// <summary>An islet standing in the water (rock touching no edge of the room) gets a foot of rock down to the
        /// bottom behind the play plane, instead of floating on the surface (M1, salas-flojas-6). Default: off.</summary>
        public bool isletFoot;
        /// <summary>Radius (m, cells) to which an islet's lower corners are rounded (its top corners take a third, at
        /// least the default rounding): a block of rock standing in water drew as a box with straight edges (L7,
        /// salas-flojas-7). Drawing only, the cells and colliders stay. 0 = off.</summary>
        public float isletRound;
        /// <summary>The surface seen from below (bajo-agua): glow of the moving sheet of light just under the line (0 =
        /// none), how deep it reaches (m) and how fast its dashes drift.</summary>
        public float sheetGlow, sheetDepth = 0.4f, sheetSpeed = 0.5f;

        /// <summary>Problems in the values (empty when valid).</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            if (waveAmp < 0f || waveAmp > 0.25f) e.Add("waveAmp must be in [0,0.25] m");
            if (waveLength <= 0.2f) e.Add("waveLength must be > 0.2 m");
            if (waveSpeed < 0f) e.Add("waveSpeed must be >= 0");
            if (lineWidth <= 0f || lineWidth > 0.4f) e.Add("lineWidth must be in (0,0.4] m");
            if (foamShare < 0f || foamShare > 1f) e.Add("foamShare must be in [0,1]");
            if (shoreFoam < 0f) e.Add("shoreFoam must be >= 0");
            if (causticGlow < 0f || causticScale <= 0f || causticDepth <= 0f) e.Add("caustics need glow >= 0, scale and depth > 0");
            if (shade < 0f || shade > 1f) e.Add("shade must be in [0,1]");
            if (rippleGlow < 0f || rippleSpeed <= 0f || rippleLife <= 0f) e.Add("ripples need glow >= 0, speed and life > 0");
            if (lineBreak < 0f || lineBreak > 0.9f) e.Add("lineBreak must be in [0,0.9]");
            if (shallow < 0f || shallow > 1f) e.Add("shallow must be in [0,1]");
            return e;
        }

        /// <summary>Height of the surface line above its rest (m) at world <paramref name="x"/> and time
        /// <paramref name="t"/>: the same two waves the light shader draws (mode 9), never past <see cref="waveAmp"/>.</summary>
        public float SurfaceOffset(float x, float t)
        {
            float k = 2f * Mathf.PI / Mathf.Max(0.2f, waveLength);
            return waveAmp * (0.65f * Mathf.Sin(x * k + t * waveSpeed) + 0.35f * Mathf.Sin(x * k * 2.3f - t * waveSpeed * 1.6f + 1.3f));
        }

        /// <summary>Radius (m) of a ring <paramref name="age"/> seconds old, or null once it has faded.</summary>
        public float? RippleRadius(float age, float strength) =>
            age < 0f || age > rippleLife * (0.7f + 0.6f * Mathf.Clamp01(strength)) ? null : 0.15f + age * rippleSpeed;
    }

    /// <summary>What the giant does to the surface: a splash when it breaks through (in or out, strength from its vertical
    /// speed), and small rings while it swims or bobs with its torso at the surface. Pure: the caller asks each frame.</summary>
    public sealed class WaterWake
    {
        /// <summary>Seconds between rings while swimming at the surface, and while floating still there.</summary>
        public float swimEvery = 0.3f, idleEvery = 1.1f;
        /// <summary>Vertical speed (m/s) that makes a full-strength splash.</summary>
        public float fullSplashSpeed = 8f;
        /// <summary>Below this vertical speed (m/s) breaking the surface is only a ring; seconds between two splashes
        /// (the ones in between are rings); share of strength climbing out.</summary>
        public float minSplashSpeed = 0f, splashCooldown = 0f, exitShare = 1f;
        bool wasIn, started; float t, since = 999f;

        /// <summary>Takes the splash tuning from agua.json.</summary>
        public void Configure(AguaConfig a)
        {
            if (a == null) return;
            minSplashSpeed = a.splashMinSpeed; splashCooldown = a.splashCooldown; exitShare = a.splashExit;
        }

        /// <summary>A disturbance to draw: a splash (breaking the surface) or a ring, and how strong (0-1).</summary>
        public readonly struct Hit
        {
            /// <summary>True when the body broke through the surface (in or out).</summary>
            public readonly bool splash;
            /// <summary>Strength 0-1.</summary>
            public readonly float strength;
            /// <summary>Creates a hit.</summary>
            public Hit(bool splash, float strength) { this.splash = splash; this.strength = strength; }
        }

        /// <summary>Steps the wake. <paramref name="inWater"/>: the body's centre is in water; <paramref name="atSurface"/>:
        /// the torso is at the surface (the surface crosses the upper body); <paramref name="v"/>: body velocity (m/s).
        /// The first call only learns where the body is (arriving in a room in water is no splash).</summary>
        public Hit? Step(bool inWater, bool atSurface, Vector2 v, float dt)
        {
            if (!started) { started = true; wasIn = inWater; t = 0f; since = 999f; return null; }
            since += dt;
            if (inWater != wasIn)
            {
                wasIn = inWater; t = 0f;
                float speed = Mathf.Abs(v.y);
                // a slow crossing, or one right after another splash (hopping along the surface), only rings
                if (speed < minSplashSpeed || since < splashCooldown) return new Hit(false, 0.35f);
                since = 0f;
                float k = Mathf.Clamp(speed / Mathf.Max(0.1f, fullSplashSpeed), 0.25f, 1f);
                return new Hit(true, inWater ? k : k * exitShare);
            }
            if (!inWater || !atSurface) { t = 0f; return null; }
            t += dt;
            bool moving = Mathf.Abs(v.x) > 0.5f;
            if (t < (moving ? swimEvery : idleEvery)) return null;
            t = 0f;
            return new Hit(false, moving ? 0.55f : 0.3f);
        }

        /// <summary>Forgets the last state (room change, respawn): the next step only learns again.</summary>
        public void Reset() { started = false; t = 0f; since = 999f; }
    }
}
