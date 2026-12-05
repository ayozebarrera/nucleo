using System;
using System.Collections.Generic;
using UnityEngine;

// The world reacts to the golem (design/arte/capas-de-vida.md, "El mundo reacciona al gólem"): plants that give way and
// spring back, impacts that shake the room, small creatures that flee and come back, moths drawn to the core's light.
// Ambience only: no combat, no damage. Pure rules, no scene access (unit-tested in Assets/Tests/EditMode/WorldLifeTests.cs).
// Values: Assets/Nucleo/Data/Resources/vida.json. The views live in Assets/Nucleo/Scripts/World/RoomLife.cs.
//
// Adding a species is data plus, at most, a view: a "species" entry (model, motion, size, paint, reactions) and a line in
// a biome's "life". A new way of moving (swim, hang, ...) is one more CritterMotion and its case in Critter.Tick.

namespace Nucleo.Gameplay
{
    /// <summary>How the golem bends the play-plane plants (vida.json "bend"): each wake is a damped spring evaluated on
    /// the CPU (<see cref="WakeField"/>) and summed per plant in the vertex shader (NucleoCommon.hlsl, NucleoWakeAt).</summary>
    [Serializable]
    public sealed class LifeBend
    {
        /// <summary>Reach of one walking wake (m).</summary>
        public float radius = 1.3f;
        /// <summary>Bend of one wake at a full-speed pass (m of tip offset per m of plant height).</summary>
        public float push = 0.35f;
        /// <summary>Most bend a plant takes from every wake together (same unit).</summary>
        public float maxBend = 0.6f;
        /// <summary>Golem speed (m/s) that gives the full <see cref="push"/>; slower passes bend less.</summary>
        public float refSpeed = 6f;
        /// <summary>Below this horizontal speed (m/s) the golem leaves no wake.</summary>
        public float minSpeed = 0.6f;
        /// <summary>A new wake every this many metres walked.</summary>
        public float spacing = 0.9f;
        /// <summary>Spring of the plants: frequency (Hz) and damping ratio (0..1; lower = more overshoot, slower to settle).</summary>
        public float frequency = 0.9f, damping = 0.22f;
        /// <summary>Plants whose root lies outside this depth range are never bent (the mid and far bands).</summary>
        public float zMin = -7.5f, zMax = 2.2f;
        /// <summary>Near-band plants (root z below -3) bend this share.</summary>
        public float nearWeight = 0.6f;
        /// <summary>Impact tremble: reach (m), bend, frequency (Hz) and damping of a hard landing; a Pisotón multiplies the
        /// reach and the bend by <see cref="LifeImpact.stompScale"/>.</summary>
        public float impactRadius = 5f, impactBend = 0.3f, impactFrequency = 2.6f, impactDamping = 0.14f;
    }

    /// <summary>What a heavy landing or a Pisotón does to the room (vida.json "impact").</summary>
    [Serializable]
    public sealed class LifeImpact
    {
        /// <summary>A landing at this speed (m/s) or more counts as hard even if the motor did not call it heavy.</summary>
        public float hardLandingSpeed = 12f;
        /// <summary>Creatures within this distance hear it (m); a Pisotón multiplies it by <see cref="stompScale"/>.</summary>
        public float hearRadius = 8f;
        /// <summary>Debris falls from ceiling cells up to this high above the impact (m) and within this half-width (m).</summary>
        public float ceilingReach = 9f, debrisHalfWidth = 4f;
        /// <summary>Debris motes per hard landing (pixel quads, one draw call).</summary>
        public int debrisCount = 22;
        /// <summary>Pebbles in interiors (rooms not open to the sky), per hard landing.</summary>
        public int pebbles = 3;
        /// <summary>A Pisotón scales radius, bend, hearing and debris by this.</summary>
        public float stompScale = 1.5f;
    }

    /// <summary>How a species moves.</summary>
    public enum CritterMotion
    {
        /// <summary>Scuttles along a floor; flees along it and hides at its end, comes back when it is calm.</summary>
        Run,
        /// <summary>Perches (hanging from a ceiling, or circling high in an open room); startled, it flies up and away out
        /// of sight and comes back later.</summary>
        Fly,
        /// <summary>Drifts round its home; drawn to the golem's core when it stands still, scattered when it moves.</summary>
        Moth,
        /// <summary>Swims round its home inside its pool (fish, jellyfish); when the golem wades in near it, it darts to the
        /// far bottom corner of the pool and waits there until the golem has left the water or gone far.</summary>
        Swim,
    }

    /// <summary>One kind of small creature (vida.json "species").</summary>
    [Serializable]
    public sealed class LifeSpecies
    {
        /// <summary>Id used by the biomes' "life" lists.</summary>
        public string id;
        /// <summary>Baked creature (Assets/Art/Models/Creatures/&lt;model&gt;.bytes).</summary>
        public string model;
        /// <summary>"run", "fly", "moth" or "swim" (<see cref="CritterMotion"/>).</summary>
        public string motion = "run";
        /// <summary>Fly only: "hang" (from a ceiling cell, upside down; drops off before it flies), "stand" (on a floor,
        /// still, takes off when startled: herons), "circle" (a lazy loop high in an open room) or "cross" (a wide pass
        /// back and forth at mid height, any room: a bat crossing a cave).</summary>
        public string perch = "hang";
        /// <summary>Run only: "floor" (scuttles along a floor) or "wall" (clings to a wall and runs up and down it; its
        /// ends are the cracks it hides in).</summary>
        public string surface = "floor";
        /// <summary>Run only: hop height (m) while it moves (frogs); 0 = it walks.</summary>
        public float hop;
        /// <summary>Fly "hang": how many hang together in one cluster (each still counts against the room cap).</summary>
        public int cluster = 1;
        /// <summary>Swim: it only takes fright when the golem is in the water (else the golem walking along the shore
        /// would scare it too).</summary>
        public bool fearInWater = true;
        /// <summary>View only: a perched creature sways this many degrees (bats on their perch, so they read as alive and not
        /// as roots); 0 = none.</summary>
        public float sway;
        /// <summary>View only: eyes (material "Eyes"/"Eye") flash every this many seconds on average (0 = never), for
        /// <see cref="blinkTime"/> s at <see cref="blinkGlow"/> times their light colour.</summary>
        public float blinkEvery, blinkTime = 0.35f, blinkGlow = 2.5f;
        /// <summary>Size (m) of the rest-pose extent named by <see cref="measure"/> ("x", "y", "z").</summary>
        public float size = 0.35f;
        /// <summary>Which rest-pose extent <see cref="size"/> sets.</summary>
        public string measure = "z";
        /// <summary>Yaw (degrees) when facing right; depth (z) it lives at.</summary>
        public float facingYaw = 100f, z = -0.6f;
        /// <summary>Clips: at rest, moving, fleeing (empty = moving), perched.</summary>
        public string idleClip = "idle", moveClip = "walk", fleeClip = "", perchClip = "";
        /// <summary>Calm speed and flight speed (m/s).</summary>
        public float speed = 0.5f, fleeSpeed = 3f;
        /// <summary>It flees when the golem comes this close (m).</summary>
        public float fearRadius = 2.5f;
        /// <summary>It comes back once the golem has been farther than <see cref="calmRadius"/> from its home for
        /// <see cref="calmTime"/> seconds.</summary>
        public float calmRadius = 5f, calmTime = 2.5f;
        /// <summary>Run: how far it wanders from home (m) and the pause between strolls (s). Moth and circle: the size of
        /// its drift loop (m).</summary>
        public float wander = 1.5f, pause = 1.4f;
        /// <summary>Fly: seconds it flies away before it is out of sight; how steeply it climbs (vertical / horizontal).</summary>
        public float fleeTime = 1.6f, climb = 1.1f;
        /// <summary>Fly "circle": height of its loop above the floor under it (m), between these.</summary>
        public float altitudeMin = 5f, altitudeMax = 8f;
        /// <summary>Moth: the golem must stand still this long (s) within <see cref="attractRadius"/> (m) of its home.</summary>
        public float stillTime = 2f, attractRadius = 7f;
        /// <summary>Moth: orbit round the core (m) and how long a scatter lasts (s).</summary>
        public float orbitRadius = 0.45f, scatterTime = 1.2f;
        /// <summary>Own light of every material, as a fraction of its light colour (moths glow faintly).</summary>
        public float emission;
        /// <summary>View only (fauna-2, reading in the dark): a thin shell drawn behind the body in this colour (hex; empty
        /// = none), <see cref="edgeWidth"/> m wide and glowing at <see cref="edgeGlow"/> times its colour, so a small
        /// creature keeps its outline against dark rock, roots or water.</summary>
        public string edge = "";
        /// <summary>Width (m, world) of the <see cref="edge"/> shell (at least ~0.045: one low-res game pixel is 0.042 m, thinner vanishes in the pixelation), and its own light.</summary>
        public float edgeWidth = 0.05f, edgeGlow = 0.6f;
        /// <summary>Colours per source material (same ramps as enemigos.json; living colours only).</summary>
        public EnemyPaint[] paint = Array.Empty<EnemyPaint>();

        /// <summary>The motion parsed from <see cref="motion"/> (unknown = Run).</summary>
        public CritterMotion Motion => motion switch { "fly" => CritterMotion.Fly, "moth" => CritterMotion.Moth, "swim" => CritterMotion.Swim, _ => CritterMotion.Run };
        /// <summary>True for fly species that keep flying at home ("circle" and "cross") instead of perching.</summary>
        public bool Circles => perch == "circle" || perch == "cross";
        /// <summary>True for fly species that hang from a ceiling.</summary>
        public bool Hangs => Motion == CritterMotion.Fly && perch == "hang";
        /// <summary>True for fly species that stand on a floor (and take off from it).</summary>
        public bool Stands => Motion == CritterMotion.Fly && perch == "stand";
        /// <summary>True for run species that live on a wall.</summary>
        public bool OnWall => Motion == CritterMotion.Run && surface == "wall";
    }

    /// <summary>One species in a biome: how many per 30 m of room width and in which rooms.</summary>
    [Serializable]
    public sealed class LifeEntry
    {
        /// <summary>Species id.</summary>
        public string species;
        /// <summary>Count per 30 m of room width (rounded; at least 1 if above 0).</summary>
        public float per30m = 1f;
        /// <summary>"any", "sky" (rooms open to the sky), "interior" or "water" (rooms with a pool; also the swimmers'
        /// only rooms, whatever this says).</summary>
        public string where = "any";
    }

    /// <summary>What falls from the ceiling on an impact.</summary>
    [Serializable]
    public sealed class LifeDebris
    {
        /// <summary>"leaves" (flutter down, sway), "dust" (straight down, fading) or "grit" (fast, small).</summary>
        public string kind = "dust";
        /// <summary>Mote colours (hex).</summary>
        public string[] colors = Array.Empty<string>();
        /// <summary>Pebble colours (hex) in interiors.</summary>
        public string[] pebbleColors = Array.Empty<string>();
    }

    /// <summary>The life of one biome (vida.json "biomes").</summary>
    [Serializable]
    public sealed class LifeBiome
    {
        /// <summary>Biome id (Assets/Nucleo/Data/Biomes/&lt;id&gt;.json); "*" is the fallback.</summary>
        public string biome;
        /// <summary>Debris of impacts.</summary>
        public LifeDebris debris = new();
        /// <summary>Species living here.</summary>
        public LifeEntry[] life = Array.Empty<LifeEntry>();
        /// <summary>Species that come once the zone is cured, in its alive rooms (design/narrativa/mundo-vivo.md A.3, "air.fauna").</summary>
        public LifeEntry[] cured = Array.Empty<LifeEntry>();

        /// <summary>This biome's life in an alive room: the cured species first (the room's cap fills in list order), then the rest.</summary>
        public LifeBiome Alive()
        {
            if (cured == null || cured.Length == 0) return this;
            var all = new LifeEntry[cured.Length + life.Length];
            cured.CopyTo(all, 0); life.CopyTo(all, cured.Length);
            return new LifeBiome { biome = biome, debris = debris, life = all };
        }
    }

    /// <summary>vida.json.</summary>
    [Serializable]
    public sealed class LifeConfig
    {
        /// <summary>Hard cap of creatures in one room (all species together).</summary>
        public int maxCrittersPerRoom = 8;
        /// <summary>Height of the core above the golem's feet (m), when the view cannot tell.</summary>
        public float coreHeight = 1.5f;
        /// <summary>The golem counts as still below this speed (m/s).</summary>
        public float stillSpeed = 0.3f;
        /// <summary>Plant bending.</summary>
        public LifeBend bend = new();
        /// <summary>Impacts.</summary>
        public LifeImpact impact = new();
        /// <summary>Species.</summary>
        public LifeSpecies[] species = Array.Empty<LifeSpecies>();
        /// <summary>Biomes.</summary>
        public LifeBiome[] biomes = Array.Empty<LifeBiome>();

        /// <summary>Parses vida.json (defaults when empty).</summary>
        public static LifeConfig FromJson(string json)
        {
            var c = new LifeConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            return c;
        }

        /// <summary>The species called <paramref name="id"/>, or null.</summary>
        public LifeSpecies Species(string id) => Array.Find(species, s => s.id == id);

        /// <summary>The biome's life, else the "*" entry, else null.</summary>
        public LifeBiome Biome(string id) => Array.Find(biomes, b => b.biome == id) ?? Array.Find(biomes, b => b.biome == "*");

        /// <summary>Creatures of each entry for a room <paramref name="width"/> m wide, in list order, never more than
        /// <see cref="maxCrittersPerRoom"/> in total; entries that do not fit the room (sky/interior) get 0.</summary>
        public int[] Counts(LifeBiome b, float width, bool sky) => Counts(b, width, sky, true);

        /// <summary><see cref="Counts(LifeBiome,float,bool)"/> for a room that has (<paramref name="water"/>) a pool or not:
        /// swimmers and "water" entries get 0 in a dry room.</summary>
        public int[] Counts(LifeBiome b, float width, bool sky, bool water)
        {
            if (b == null) return Array.Empty<int>();
            var n = new int[b.life.Length];
            int left = Mathf.Max(0, maxCrittersPerRoom);
            for (int i = 0; i < n.Length; i++)
            {
                var e = b.life[i];
                if (e.per30m <= 0f || (e.where == "sky" && !sky) || (e.where == "interior" && sky)) continue;
                var sp = Species(e.species);
                if (!water && (e.where == "water" || (sp != null && sp.Motion == CritterMotion.Swim))) continue;
                int want = Mathf.Max(1, Mathf.RoundToInt(e.per30m * width / 30f));
                n[i] = Mathf.Min(want, left);
                left -= n[i];
            }
            return n;
        }

        /// <summary>Problems in the file (unknown species, bad numbers).</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            if (maxCrittersPerRoom < 0 || maxCrittersPerRoom > 16) e.Add("maxCrittersPerRoom must be 0..16");
            if (bend.radius <= 0f || bend.spacing <= 0f || bend.frequency <= 0f) e.Add("bend radius, spacing and frequency must be > 0");
            if (bend.damping <= 0f || bend.damping >= 1f || bend.impactDamping <= 0f || bend.impactDamping >= 1f) e.Add("bend damping must be in (0,1)");
            foreach (var s in species)
            {
                if (string.IsNullOrEmpty(s.id) || string.IsNullOrEmpty(s.model)) e.Add("species without id or model");
                if (s.motion != "run" && s.motion != "fly" && s.motion != "moth" && s.motion != "swim") e.Add($"species {s.id}: unknown motion '{s.motion}'");
                if (s.motion == "fly" && s.perch != "hang" && s.perch != "stand" && s.perch != "circle" && s.perch != "cross") e.Add($"species {s.id}: unknown perch '{s.perch}'");
                if (s.surface != "floor" && s.surface != "wall") e.Add($"species {s.id}: unknown surface '{s.surface}'");
                if (s.cluster < 1 || s.cluster > 4) e.Add($"species {s.id}: cluster must be 1..4");
                if (s.size <= 0f || s.fleeSpeed <= 0f || s.speed <= 0f) e.Add($"species {s.id}: size and speeds must be > 0");
                if (s.calmRadius < s.fearRadius) e.Add($"species {s.id}: calmRadius below fearRadius (it would never calm down)");
                if (!string.IsNullOrEmpty(s.edge) && (s.edgeWidth <= 0f || s.edgeWidth > 0.2f)) e.Add($"species {s.id}: edgeWidth must be in (0, 0.2] m");
            }
            foreach (var b in biomes)
                foreach (var l in b.cured == null ? b.life : b.Alive().life)
                    if (Species(l.species) == null) e.Add($"biome {b.biome}: unknown species '{l.species}'");
            return e;
        }
    }

    /// <summary>A damped spring's response to a unit kick at age 0: exp(-ζωt)·cos(ω_d t) (1 at t = 0, settles to 0).</summary>
    public static class Spring
    {
        /// <summary>Response at <paramref name="age"/> s of a spring of <paramref name="hz"/> Hz and damping ratio
        /// <paramref name="zeta"/>.</summary>
        public static float Response(float age, float hz, float zeta)
        {
            if (age <= 0f) return 1f;
            float w = 2f * Mathf.PI * hz;
            float wd = w * Mathf.Sqrt(Mathf.Max(0.0001f, 1f - zeta * zeta));
            return Mathf.Exp(-zeta * w * age) * Mathf.Cos(wd * age);
        }

        /// <summary>Envelope of <see cref="Response"/> (how much is left to settle).</summary>
        public static float Envelope(float age, float hz, float zeta) => Mathf.Exp(-zeta * 2f * Mathf.PI * hz * Mathf.Max(0f, age));
    }

    /// <summary>
    /// The golem's wake through the plants: a ring of <see cref="Count"/> wakes, each a kick to the plants round a point
    /// that springs back (<see cref="Spring"/>). Walking drops a directional wake every <see cref="LifeBend.spacing"/> m
    /// (bend the way the golem goes); an impact drops a radial one (plants pushed outward, trembling). The shader sums
    /// <see cref="Pack"/> per plant root; <see cref="BendAt"/> is the same sum on the CPU (tests). Cost: fixed, whatever
    /// the number of plants.
    /// </summary>
    public sealed class WakeField
    {
        /// <summary>Wakes kept (the shader's array size, NUCLEO_WAKES).</summary>
        public const int Count = 16;
        struct Wake { public Vector2 p; public float kick, radius, age, hz, zeta; public bool radial, live; }
        readonly Wake[] wakes = new Wake[Count];
        readonly LifeBend cfg;
        Vector2 lastDrop;
        bool dropped;

        /// <summary>Uses <paramref name="bend"/>.</summary>
        public WakeField(LifeBend bend) { cfg = bend ?? new LifeBend(); }

        /// <summary>Advances every wake and drops a new one if the golem at <paramref name="feet"/> moving at
        /// <paramref name="velocity"/> has walked far enough since the last.</summary>
        public void Step(float dt, Vector2 feet, Vector2 velocity)
        {
            for (int i = 0; i < Count; i++) if (wakes[i].live) { wakes[i].age += dt; if (Spring.Envelope(wakes[i].age, wakes[i].hz, wakes[i].zeta) < 0.01f) wakes[i].live = false; }
            float speed = Mathf.Abs(velocity.x);
            if (speed < cfg.minSpeed) return;
            if (dropped && (feet - lastDrop).sqrMagnitude < cfg.spacing * cfg.spacing) return;
            float k = cfg.push * Mathf.Clamp01(speed / Mathf.Max(0.1f, cfg.refSpeed)) * Mathf.Sign(velocity.x);
            Add(new Wake { p = feet, kick = k, radius = cfg.radius, hz = cfg.frequency, zeta = cfg.damping, live = true });
            lastDrop = feet; dropped = true;
        }

        /// <summary>A radial tremble at <paramref name="at"/> (a hard landing: scale 1; a Pisotón: stompScale).</summary>
        public void Impact(Vector2 at, float scale)
        {
            Add(new Wake { p = at, kick = cfg.impactBend * scale, radius = cfg.impactRadius * scale, hz = cfg.impactFrequency, zeta = cfg.impactDamping, radial = true, live = true });
        }

        // Replaces a free slot, else the one with the least left to settle.
        void Add(Wake w)
        {
            int best = 0; float least = float.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                if (!wakes[i].live) { best = i; break; }
                float left = Mathf.Abs(wakes[i].kick) * Spring.Envelope(wakes[i].age, wakes[i].hz, wakes[i].zeta);
                if (left < least) { least = left; best = i; }
            }
            wakes[best] = w;
        }

        /// <summary>Live wakes.</summary>
        public int Live { get { int n = 0; foreach (var w in wakes) if (w.live) n++; return n; } }

        /// <summary>Wake <paramref name="i"/> for the shader: xy point, z its bend now, w its radius (negative = radial).</summary>
        public Vector4 Pack(int i)
        {
            var w = wakes[i];
            if (!w.live) return Vector4.zero;
            return new Vector4(w.p.x, w.p.y, w.kick * Spring.Response(w.age, w.hz, w.zeta), w.radial ? -w.radius : w.radius);
        }

        /// <summary>Falloff of a wake at distance <paramref name="d"/> (m) for radius <paramref name="r"/>: (1-(d/r)²)².</summary>
        public static float Falloff(Vector2 d, float r)
        {
            float q = Mathf.Clamp01(1f - d.sqrMagnitude / Mathf.Max(0.0001f, r * r));
            return q * q;
        }

        /// <summary>Bend (tip offset per m of height, +x = right) of a play-plane plant rooted at <paramref name="root"/>;
        /// the shader computes the same (NucleoWakeAt).</summary>
        public float BendAt(Vector2 root)
        {
            float b = 0f;
            for (int i = 0; i < Count; i++)
            {
                var k = Pack(i);
                if (k.z == 0f) continue;
                var d = root - new Vector2(k.x, k.y);
                d.y *= 0.5f; // taller than wide (NucleoWakeAt): near-band plants sink below the floor line
                float r = Mathf.Abs(k.w);
                float s = k.w < 0f ? (d.x >= 0f ? 1f : -1f) : 1f;
                b += k.z * s * Falloff(d, r);
            }
            return Mathf.Clamp(b, -cfg.maxBend, cfg.maxBend);
        }
    }

    /// <summary>What a creature knows of the golem this frame.</summary>
    public struct LifeSense
    {
        /// <summary>Golem's feet and core (world, m).</summary>
        public Vector2 golem, core;
        /// <summary>Golem's speed (m/s) and how long it has been still (s).</summary>
        public float speed, stillFor;
        /// <summary>True while the golem is in deep water (swimmers only take fright then).</summary>
        public bool inWater;
    }

    /// <summary>What a creature is doing.</summary>
    public enum CritterState
    {
        /// <summary>At home: strolling, perched or drifting.</summary>
        Idle,
        /// <summary>Running or flying away.</summary>
        Flee,
        /// <summary>Out of sight (in a crack, out of the room), waiting for calm.</summary>
        Hidden,
        /// <summary>Coming back home.</summary>
        Return,
        /// <summary>Moth: round the golem's core.</summary>
        Attracted,
    }

    /// <summary>
    /// One small creature's rules (a pure state machine, positions in world metres). Transition table:
    /// <list type="bullet">
    /// <item>Run: Idle → Flee (golem within fearRadius, or an impact heard) → Hidden (reached the end of its floor away
    /// from the golem) → Return (golem beyond calmRadius of home for calmTime) → Idle (home). Flee/Return → Flee again if
    /// scared again.</item>
    /// <item>Fly: Idle (perched) → Flee (scared: up and away for fleeTime) → Hidden → Return (calm, as above) → Idle.</item>
    /// <item>Moth: Idle (drifting) → Attracted (golem still for stillTime with its core within attractRadius of home) →
    /// Flee (the golem moves, or an impact) for scatterTime → Return → Idle.</item>
    /// <item>Run on a wall ("surface": "wall"): as Run, along y; the wall's ends are its cracks.</item>
    /// <item>Fly "hang": the Flee starts with a short drop off the perch (it lets go) before it flies. Fly "stand": Idle is
    /// perfectly still on its floor; Flee is a take-off up and away.</item>
    /// <item>Swim: Idle (swimming round home inside its pool) → Flee (the golem in the water within fearRadius, or an
    /// impact heard) to the far bottom corner of the pool → Hidden → Return (golem out of the water, or beyond calmRadius
    /// of home, for calmTime) → Idle.</item>
    /// </list>
    /// </summary>
    public sealed class Critter
    {
        /// <summary>Its species.</summary>
        public readonly LifeSpecies S;
        /// <summary>Home: a point on its floor (run), its perch (fly) or the centre of its drift (moth).</summary>
        public readonly Vector2 Home;
        /// <summary>Run on a floor: the floor it walks on (x range). Swim: its pool's x range.</summary>
        public readonly float MinX, MaxX;
        /// <summary>Run on a wall: the wall it clings to (y range; its ends are its cracks). Swim: its pool's y range.</summary>
        public readonly float MinY, MaxY;
        /// <summary>Where it is now.</summary>
        public Vector2 Pos;
        /// <summary>Its state.</summary>
        public CritterState State { get; private set; }
        /// <summary>+1 facing right, -1 left.</summary>
        public int Facing { get; private set; } = 1;
        /// <summary>True while it moves (the view plays the moving clip).</summary>
        public bool Moving { get; private set; }
        /// <summary>Seconds in the current state.</summary>
        public float StateTime { get; private set; }

        /// <summary>Seconds a hanging creature drops before it flies off (it lets go of its perch).</summary>
        public const float DropTime = 0.3f;

        readonly int seed;
        float calmFor, pauseLeft, clock, target, hopDist;
        Vector2 fleeVel, fleeTo;

        /// <summary>A creature of <paramref name="species"/> at <paramref name="home"/>; run species walk on
        /// [<paramref name="minX"/>, <paramref name="maxX"/>].</summary>
        public Critter(LifeSpecies species, Vector2 home, float minX, float maxX, int seed)
        {
            S = species; Home = home; MinX = Mathf.Min(minX, maxX); MaxX = Mathf.Max(minX, maxX); this.seed = seed;
            MinY = MaxY = home.y;
            Pos = S.Motion == CritterMotion.Run ? home : DriftPoint(0f);
            target = home.x;
            pauseLeft = S.pause * Hash01(1);
        }

        /// <summary>A creature that lives in an <paramref name="area"/> (world): a swimmer's pool (inner rect), or the
        /// wall a wall-runner clings to (x = the wall face, y its run).</summary>
        public Critter(LifeSpecies species, Vector2 home, Rect area, int seed)
        {
            S = species; Home = home; this.seed = seed;
            MinX = area.xMin; MaxX = area.xMax; MinY = area.yMin; MaxY = area.yMax;
            Pos = S.Motion == CritterMotion.Swim ? DriftPoint(0f) : home;
            target = S.OnWall ? home.y : home.x;
            pauseLeft = S.pause * Hash01(1);
        }

        // Position along its run (y on a wall, x on a floor) and the run's ends.
        float Along(Vector2 p) => S.OnWall ? p.y : p.x;
        float RunMin => S.OnWall ? MinY : MinX;
        float RunMax => S.OnWall ? MaxY : MaxX;

        float Hash01(int k)
        {
            unchecked
            {
                uint h = (uint)(seed * 73856093) ^ (uint)(k * 19349663) ^ 0x9e3779b9u;
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
                return (h & 0xffffff) / (float)0xffffff;
            }
        }

        void Enter(CritterState s) { State = s; StateTime = 0f; calmFor = 0f; }

        /// <summary>An impact at <paramref name="at"/> heard within <paramref name="radius"/> m: it flees (moths scatter).</summary>
        public void Hear(Vector2 at, float radius, Vector2 golem)
        {
            if ((Pos - at).sqrMagnitude > radius * radius) return;
            if (State == CritterState.Hidden) { calmFor = 0f; return; }
            if (State != CritterState.Flee) Scare(golem);
        }

        void Scare(Vector2 golem)
        {
            Enter(CritterState.Flee);
            float away = Pos.x >= golem.x ? 1f : -1f;
            if (S.Motion == CritterMotion.Run) target = (S.OnWall ? Pos.y >= golem.y : away > 0f) ? RunMax : RunMin;
            else if (S.Motion == CritterMotion.Swim) // the far bottom corner, each one its own spot there (they do not stack)
                fleeTo = new Vector2(away > 0f ? MaxX - Hash01(8) * Mathf.Min(1.5f, (MaxX - MinX) * 0.3f) : MinX + Hash01(8) * Mathf.Min(1.5f, (MaxX - MinX) * 0.3f),
                                     MinY + Hash01(9) * Mathf.Min(0.6f, (MaxY - MinY) * 0.4f));
            else if (S.Motion == CritterMotion.Fly) fleeVel = new Vector2(away, S.climb).normalized * S.fleeSpeed;
            else
            {
                var d = Pos - golem; d.y += 0.3f; // moths burst out and up
                if (d.sqrMagnitude < 0.0001f) d = new Vector2(away, 1f);
                float spin = (Hash01(7) - 0.5f) * 1.2f;
                fleeVel = (Vector2)(Quaternion.Euler(0f, 0f, spin * Mathf.Rad2Deg) * d.normalized) * S.fleeSpeed;
            }
        }

        /// <summary>The point of its calm loop at time <paramref name="t"/> (fly circle and moth drift).</summary>
        Vector2 DriftPoint(float t)
        {
            if (S.Motion == CritterMotion.Fly && !S.Circles) return Home;
            float w = (S.Motion == CritterMotion.Fly ? 0.5f : S.Motion == CritterMotion.Swim ? 0.45f : 1.3f) * (0.8f + 0.4f * Hash01(3));
            if (S.perch == "cross" && S.Motion == CritterMotion.Fly) w *= S.speed / Mathf.Max(0.5f, S.wander); // a wide pass at its own speed
            float ph = Hash01(4) * Mathf.PI * 2f;
            var p = Home + new Vector2(S.wander * Mathf.Sin(w * t + ph), S.wander * (S.Motion == CritterMotion.Swim ? 0.3f : 0.45f) * Mathf.Sin(2f * (w * t + ph)));
            if (S.Motion == CritterMotion.Swim) p = new Vector2(Mathf.Clamp(p.x, MinX, MaxX), Mathf.Clamp(p.y, MinY, MaxY));
            return p;
        }

        /// <summary>One step of <paramref name="dt"/> s.</summary>
        public void Tick(float dt, in LifeSense g)
        {
            clock += dt; StateTime += dt;
            float toGolem = (Pos - g.golem).magnitude;
            float homeToGolem = (Home - g.golem).magnitude;
            bool scaredNow = S.Motion != CritterMotion.Moth && toGolem < S.fearRadius
                && (S.Motion != CritterMotion.Swim || g.inWater || !S.fearInWater);
            switch (State)
            {
                case CritterState.Idle:
                    if (S.Motion == CritterMotion.Moth)
                    {
                        Drift(dt, DriftPoint(clock), S.speed);
                        if (g.stillFor >= S.stillTime && (g.core - Home).magnitude < S.attractRadius) Enter(CritterState.Attracted);
                        break;
                    }
                    if (scaredNow) { Scare(g.golem); break; }
                    if (S.Motion == CritterMotion.Fly) { Drift(dt, DriftPoint(clock), S.speed); Moving = S.Circles; break; }
                    if (S.Motion == CritterMotion.Swim) { Fly(dt, DriftPoint(clock), S.speed); Moving = true; break; }
                    Stroll(dt);
                    break;
                case CritterState.Flee:
                    if (S.Motion == CritterMotion.Run)
                    {
                        Moving = true;
                        Walk(dt, target, S.fleeSpeed);
                        if (Mathf.Abs(Along(Pos) - target) < 0.01f) { Pos = Settle(Pos); Enter(CritterState.Hidden); }
                    }
                    else if (S.Motion == CritterMotion.Swim)
                    {
                        Moving = true;
                        Fly(dt, fleeTo, S.fleeSpeed);
                        if ((Pos - fleeTo).sqrMagnitude < 0.0025f) Enter(CritterState.Hidden);
                    }
                    else if (S.Hangs && StateTime < DropTime)
                    {
                        Moving = true; // lets go: drops straight down, then flies
                        Pos += Vector2.down * (S.fleeSpeed * 0.6f * dt);
                    }
                    else
                    {
                        Moving = true;
                        fleeVel *= 1f + 0.6f * dt; // picks up speed as it goes
                        Pos += fleeVel * dt;
                        Facing = fleeVel.x >= 0f ? 1 : -1;
                        if (StateTime >= (S.Motion == CritterMotion.Moth ? S.scatterTime : S.fleeTime))
                            Enter(S.Motion == CritterMotion.Moth ? CritterState.Return : CritterState.Hidden);
                    }
                    break;
                case CritterState.Hidden:
                    Moving = false;
                    // calm: the golem is far from home and, for a runner, not standing between it and home
                    bool blocked = S.Motion == CritterMotion.Run && (Along(g.golem) - Along(Pos)) * (Along(g.golem) - Along(Home)) < 0f;
                    bool away = homeToGolem > S.calmRadius || (S.Motion == CritterMotion.Swim && S.fearInWater && !g.inWater);
                    calmFor = away && !blocked ? calmFor + dt : 0f;
                    if (calmFor >= S.calmTime) Enter(CritterState.Return);
                    break;
                case CritterState.Return:
                    if (scaredNow) { Scare(g.golem); break; }
                    Moving = true;
                    if (S.Motion == CritterMotion.Run)
                    {
                        Walk(dt, Along(Home), S.speed * 1.5f);
                        if (Mathf.Abs(Along(Pos) - Along(Home)) < 0.01f) { Pos = Home; Enter(CritterState.Idle); target = Along(Home); pauseLeft = S.pause; }
                    }
                    else
                    {
                        var to = DriftPoint(clock);
                        Fly(dt, to, S.Motion == CritterMotion.Fly ? S.fleeSpeed * 0.6f : S.speed * 2f);
                        if ((Pos - to).sqrMagnitude < 0.0025f) { if (!S.Circles && S.Motion == CritterMotion.Fly) Pos = Home; Enter(CritterState.Idle); }
                    }
                    break;
                case CritterState.Attracted:
                {
                    if (g.stillFor <= 0f) { Scare(g.core); break; } // the golem moved: scatter
                    float w = 2.2f + Hash01(5), ph = Hash01(6) * Mathf.PI * 2f;
                    var orbit = g.core + new Vector2(Mathf.Cos(w * clock + ph) * S.orbitRadius, Mathf.Sin(w * 1.3f * clock + ph) * S.orbitRadius * 0.7f);
                    Fly(dt, orbit, S.speed * 4f);
                    break;
                }
            }
        }

        // Run: strolls between points near home, pausing at each.
        void Stroll(float dt)
        {
            if (pauseLeft > 0f) { pauseLeft -= dt; Moving = false; Pos = Settle(Pos); return; }
            Moving = true;
            Walk(dt, target, S.speed);
            if (Mathf.Abs(Along(Pos) - target) < 0.01f)
            {
                int n = Mathf.FloorToInt(clock * 10f);
                target = Mathf.Clamp(Along(Home) + (Hash01(n) * 2f - 1f) * S.wander, RunMin, RunMax);
                pauseLeft = S.pause * (0.5f + Hash01(n + 1));
            }
        }

        // A hopper lands: back on its floor line.
        Vector2 Settle(Vector2 p) { hopDist = 0f; return S.OnWall ? p : new Vector2(p.x, Home.y); }

        // Along its run (x on a floor, y on a wall) towards a; a hopper bounces (hop m high, a hop every 4 hop heights).
        void Walk(float dt, float a, float speed)
        {
            a = Mathf.Clamp(a, RunMin, RunMax);
            float now = Along(Pos), na = Mathf.MoveTowards(now, a, speed * dt);
            if (na != now) Facing = na > now ? 1 : -1;
            if (S.OnWall) { Pos = new Vector2(Home.x, na); return; }
            float y = Home.y;
            if (S.hop > 0f)
            {
                hopDist += Mathf.Abs(na - now);
                y += S.hop * Mathf.Abs(Mathf.Sin(Mathf.PI * hopDist / Mathf.Max(0.2f, S.hop * 4f)));
            }
            Pos = new Vector2(na, y);
        }

        void Drift(float dt, Vector2 to, float speed)
        {
            var d = to - Pos;
            if (d.x != 0f) Facing = d.x > 0f ? 1 : -1;
            Pos = Vector2.MoveTowards(Pos, to, Mathf.Max(speed, 0.1f) * 2f * dt);
            Moving = S.Motion == CritterMotion.Moth;
        }

        void Fly(float dt, Vector2 to, float speed)
        {
            var d = to - Pos;
            if (Mathf.Abs(d.x) > 0.02f) Facing = d.x > 0f ? 1 : -1;
            Pos = Vector2.MoveTowards(Pos, to, Mathf.Max(speed, 0.1f) * dt);
        }
    }

    /// <summary>How long the golem has stood still (moths), from its speed each frame.</summary>
    public sealed class StillWatch
    {
        readonly float threshold;
        /// <summary>Seconds still (0 while moving).</summary>
        public float StillFor { get; private set; }
        /// <summary>Still below <paramref name="speedThreshold"/> m/s.</summary>
        public StillWatch(float speedThreshold) { threshold = speedThreshold; }
        /// <summary>One frame at <paramref name="speed"/> m/s.</summary>
        public void Tick(float dt, float speed) => StillFor = speed < threshold ? StillFor + dt : 0f;
    }
}
