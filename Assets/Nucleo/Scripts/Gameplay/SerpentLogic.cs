using System;
using System.Collections.Generic;
using UnityEngine;

// The Crystal Serpent, boss of Lagos turquesa (room L8, gives FUERZA). design/zonas/lagos-turquesa.md (the boss of the
// zone), design/concepto.md "Decisión de combate (2026-12-02, tarde)": a light, responsive fight won by punching, no
// purifying mid-fight, every attack telegraphed (>= EnemyCatalog.MinTelegraph). Numbers: Assets/Nucleo/Data/serpiente.json
// (docs/enemigos.md, "Serpiente de cristal"). Pure data and rules, no scene access (unit-tested in SerpentLogicTests).

namespace Nucleo.Gameplay
{
    /// <summary>Every gameplay number of the Crystal Serpent. Times in seconds, distances in metres, speeds in m/s.
    /// Defaults match the shipped JSON so a missing file still gives a playable fight.</summary>
    [Serializable]
    public sealed class SerpentConfig
    {
        [Header("Health")]
        /// <summary>Health lost per punch on the head (of 100).</summary>
        public float punchDamage = 2.4f;
        /// <summary>Hearts every hit takes.</summary>
        public int damage = 1;
        /// <summary>Health at or below which phase 2 starts (shorter telegraphs and gaps, more shards).</summary>
        public float phase2Health = 50f;
        /// <summary>Phase 2: telegraphs and gaps are multiplied by these (telegraphs never below the minimum).</summary>
        public float phase2TelegraphMult = 0.85f, phase2GapMult = 0.7f;
        /// <summary>After the last punch: the body shatters and sinks; the purification plays this long after.</summary>
        public float defeatPurifyDelay = 1.8f;

        [Header("Body")]
        /// <summary>Segments behind the head, the gap between them along the path, and the tail's size relative to the neck.</summary>
        public int segments = 14;
        public float segmentSpacing = 0.95f, tailScale = 0.3f, headSize = 1.75f, neckSize = 1.5f;

        [Header("Swim (between attacks: the crest of plates breaks the surface)")]
        public float swimSpeed = 4.5f, swimDepth = 0.75f, swimBob = 0.35f, swimBobRate = 2.2f, keepDistance = 7f;
        /// <summary>Horizontal distance (m) from its spawn at which it notices the hero, at any height or depth: the
        /// whole lake is its arena (the bank the hero arrives on is 18 m away; lagos-turquesa.md L8).</summary>
        public float wakeDistance = 20f;
        /// <summary>Speed of the head when it moves to the start of an attack or back under (fast, underwater).</summary>
        public float rushSpeed = 13f;
        /// <summary>Wait before the first attack and between attacks.</summary>
        public float firstAttackDelay = 1.8f, attackGap = 1.5f;

        [Header("Dive (ripples where it bursts out, then an arc across the arena)")]
        public float diveTelegraph = 1.0f, diveTime = 1.25f, diveLead = 1.6f, diveSpan = 9f, diveClear = 2.2f, diveMinApex = 3f;

        [Header("Sweep (rises beside the hero's ledge, rears back glowing, sweeps its head low across it)")]
        public float sweepTelegraph = 1.0f, sweepTime = 0.45f, sweepReach = 9f, sweepHeight = 1.0f, sweepRear = 3.2f;

        [Header("Spit (rears up out of the water, mouth glowing, spits crystal shards in an arc)")]
        public float spitTelegraph = 0.9f, spitRise = 3.4f, spitAboveHero = 2.4f, spitMinDistance = 5f, spitMaxDistance = 9f;
        public int spitCount = 3, phase2SpitCount = 5;
        public float spitInterval = 0.16f, spitSpread = 1.7f, spitFlight = 0.85f, spitGravity = 22f, shardRadius = 0.35f;

        [Header("Rest (after every attack the head lies on a ledge, dazed: the punish window)")]
        public float restTime = 1.5f, restAbove = 0.9f, restOut = 1.4f, retreatTime = 0.6f;

        [Header("Knock-down (design/combate/jefes-mecanicas.md, L8): a punch on the head while she is in the air")]
        /// <summary>The head counts as in the air during the dive's leap with its centre at least this high over the water.</summary>
        public float knockMinAbove = 0.6f;
        /// <summary>The fall: the head pops up this much (m) and comes down under this gravity (m/s², heavier than the
        /// shards' so it drops like stone).</summary>
        public float knockPop = 0.7f, knockGravity = 30f;
        /// <summary>A ledge edge facing the water within this (m, horizontal) of the head catches her chin; farther, she
        /// flops on the water.</summary>
        public float knockReach = 5f;
        /// <summary>Stunned: how long she lies there and the damage multiplier of punches on the head meanwhile (the
        /// fall included).</summary>
        public float stunTime = 1.2f, stunMult = 2f;
        /// <summary>Where the head lies: on a ledge's lip (centre this far above its top and in from its edge, the
        /// neck draped over the edge into the water), or afloat (centre this far above the surface).</summary>
        public float stunAbove = 0.55f, stunIn = 0.6f, stunFloat = 0.35f;
        /// <summary>The last seconds of the stun, she gathers herself (the head lifts and shakes): the anticipation of the
        /// retreat.</summary>
        public float stunRecover = 0.3f;

        [Header("Islet break (phase 2; design/combate/jefes-mecanicas.md, L8)")]
        /// <summary>True: in phase 2 one islet cracks and breaks.</summary>
        public bool isletBreak = true;
        /// <summary>The warning (cracks, crumble shake, grit) and how long the pieces take to fall out of sight.</summary>
        public float isletWarn = 1.0f, isletFall = 2.2f;
        /// <summary>Pieces it breaks into.</summary>
        public int isletPieces = 3;
        /// <summary>The hero counts as on an islet (so that one is spared) when its feet are within this (m) of its sides
        /// and between its top and this far above it.</summary>
        public float isletHeroMargin = 1.0f, isletHeroAbove = 4.5f;

        /// <summary>Seed of its choices (the same fight every run).</summary>
        public int seed = 20261203;

        [Header("Sounds (Assets/Audio/Sfx clip names and volumes; tools/audio/synth/gen_criaturas.py)")]
        /// <summary>Telegraph of every attack (crystal plates rattling).</summary>
        public string tellSound = "tell_serpiente";
        /// <summary>Breaking the water when it leaps out to dive.</summary>
        public string diveSound = "serpiente_dive";
        /// <summary>The crystal sweep.</summary>
        public string sweepSound = "serpiente_sweep";
        /// <summary>Each shard spat.</summary>
        public string spitSound = "serpiente_spit";
        /// <summary>Volumes of <see cref="tellSound"/>, <see cref="diveSound"/> (the leap), the smaller splashes (back in,
        /// retreat; also <see cref="diveSound"/>), <see cref="sweepSound"/> and <see cref="spitSound"/>.</summary>
        public float tellVolume = 0.7f, diveVolume = 0.9f, splashVolume = 0.5f, sweepVolume = 0.9f, spitVolume = 0.5f;

        /// <summary>Every base telegraph, for checks.</summary>
        public float[] Telegraphs => new[] { diveTelegraph, sweepTelegraph, spitTelegraph };

        /// <summary>The telegraph actually used: phase 2 shortens it, never below <see cref="EnemyCatalog.MinTelegraph"/>.</summary>
        public float Telegraph(float baseSeconds, bool phase2) =>
            Mathf.Max(EnemyCatalog.MinTelegraph, baseSeconds * (phase2 ? phase2TelegraphMult : 1f));

        /// <summary>Scale of segment <paramref name="i"/> of <see cref="segments"/>: 1 at the neck, <see cref="tailScale"/> at the tail.</summary>
        public float SegmentScale(int i)
        {
            float t = segments <= 1 ? 0f : Mathf.Clamp01(i / (float)(segments - 1));
            return Mathf.Lerp(1f, tailScale, Mathf.Pow(t, 0.85f));
        }

        /// <summary>The shared intro, title card, death beat and barriers (<see cref="BossStageDef"/>; docs/enemigos.md,
        /// "Entrada, muerte y barreras de los jefes").</summary>
        public BossStageDef stage = new();

        /// <summary>Parses the JSON (fields left out keep their defaults).</summary>
        public static SerpentConfig FromJson(string json)
        {
            var c = new SerpentConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            return c;
        }
    }

    /// <summary>A ledge the hero can stand on: [x0, x1) wide, feet at <see cref="Top"/>.</summary>
    public readonly struct SerpentLedge
    {
        /// <summary>Left and right edges, and the standing height.</summary>
        public readonly float X0, X1, Top;
        /// <summary>Makes a ledge.</summary>
        public SerpentLedge(float x0, float x1, float top) { X0 = x0; X1 = x1; Top = top; }
        /// <summary>Width (m).</summary>
        public float Width => X1 - X0;
        /// <inheritdoc/>
        public override string ToString() => $"[{X0},{X1})@{Top}";
    }

    /// <summary>The drowned arena: the water, the open water (no bank above it) and the ledges around it.</summary>
    public sealed class SerpentArena
    {
        /// <summary>Height of the water surface.</summary>
        public float Surface;
        /// <summary>The water's horizontal extent (under the banks too).</summary>
        public float MinX, MaxX;
        /// <summary>Open water: where the serpent can break the surface.</summary>
        public float OpenMinX, OpenMaxX;
        /// <summary>Ledges (banks and islets) near the water, left to right.</summary>
        public readonly List<SerpentLedge> Ledges = new();

        /// <summary>Reads the arena from a room grid. <paramref name="at"/>(x, y) is the cell (y up), <paramref name="solid"/>
        /// says if a cell is ground; water is '~'. Ledges: runs of ≥ 3 solid cells with air above, from the surface up to
        /// <paramref name="ledgeRange"/> m above it.</summary>
        public static SerpentArena FromGrid(Func<int, int, char> at, int w, int h, Func<char, bool> solid, float ledgeRange = 8f)
        {
            var a = new SerpentArena();
            int top = -1, x0 = w, x1 = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (at(x, y) == '~') { top = Math.Max(top, y); x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); }
            if (top < 0) return null;
            a.Surface = top + 1; a.MinX = x0; a.MaxX = x1 + 1;
            int s = top + 1, o0 = -1, o1 = -1;
            for (int x = x0; x <= x1; x++)
                if (!solid(at(x, s)) && at(x, top) == '~') { if (o0 < 0) o0 = x; o1 = x; }
            a.OpenMinX = o0 < 0 ? a.MinX : o0; a.OpenMaxX = o1 < 0 ? a.MaxX : o1 + 1;
            for (int y = s - 1; y <= s + ledgeRange && y < h - 1; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!Ledge(at, solid, x, y)) continue;
                    int e = x; while (e < w && Ledge(at, solid, e, y)) e++;
                    if (e - x >= 3) a.Ledges.Add(new SerpentLedge(x, e, y + 1));
                    x = e;
                }
            a.Ledges.Sort((p, q) => p.X0.CompareTo(q.X0));
            return a;
        }

        static bool Ledge(Func<int, int, char> at, Func<char, bool> solid, int x, int y) => solid(at(x, y)) && !solid(at(x, y + 1)) && at(x, y + 1) != '~';

        /// <summary>The ledge whose top the feet at <paramref name="feet"/> stand on (within 0.6 m), or -1.</summary>
        public int LedgeUnder(Vector2 feet)
        {
            for (int i = 0; i < Ledges.Count; i++)
            {
                var l = Ledges[i];
                if (feet.x >= l.X0 - 0.3f && feet.x <= l.X1 + 0.3f && Mathf.Abs(feet.y - l.Top) < 0.6f) return i;
            }
            return -1;
        }

        /// <summary>True if the edge of a ledge on <paramref name="side"/> (-1 left, +1 right) faces open water.</summary>
        public bool EdgeFacesWater(SerpentLedge l, int side)
        {
            float x = side < 0 ? l.X0 - 0.5f : l.X1 + 0.5f;
            return x > OpenMinX && x < OpenMaxX;
        }

        /// <summary>True for an islet: a ledge with open water at both of its edges (not a bank).</summary>
        public bool IsIslet(SerpentLedge l) => EdgeFacesWater(l, -1) && EdgeFacesWater(l, 1);

        /// <summary>The islets, left to right.</summary>
        public List<SerpentLedge> Islets()
        {
            var o = new List<SerpentLedge>();
            foreach (var l in Ledges) if (IsIslet(l)) o.Add(l);
            return o;
        }

        /// <summary>Forgets a ledge (an islet that breaks): no attack aims at it and no rest lies on it from now on.</summary>
        public bool RemoveLedge(SerpentLedge l)
        {
            int i = Ledges.FindIndex(p => p.X0 == l.X0 && p.X1 == l.X1 && p.Top == l.Top);
            if (i < 0) return false;
            Ledges.RemoveAt(i);
            return true;
        }

        /// <summary>Where a falling head comes to rest near <paramref name="head"/>: on the lip of the nearest ledge edge
        /// that faces the water within <paramref name="reach"/> m and is not above the head (centre <paramref name="above"/>
        /// over its top and <paramref name="inward"/> in from the edge), else afloat on the water under it.
        /// <paramref name="side"/> is the edge's side (-1 left, +1 right; 0 afloat) and <paramref name="edge"/> its x and
        /// top.</summary>
        public Vector2 FallPoint(Vector2 head, float reach, float above, float inward, float afloat, out int side, out Vector2 edge)
        {
            Vector2 best = new(ClampOpen(head.x, 1f), Surface + afloat); float bestD = float.MaxValue;
            side = 0; edge = new Vector2(best.x, Surface);
            foreach (var l in Ledges)
                foreach (int s in new[] { -1, 1 })
                {
                    if (!EdgeFacesWater(l, s) || l.Top > head.y + 0.5f) continue;
                    float ex = s < 0 ? l.X0 : l.X1, x = ex - s * Mathf.Min(inward, l.Width * 0.5f), d = Mathf.Abs(x - head.x);
                    if (d <= reach && d < bestD) { bestD = d; best = new Vector2(x, l.Top + above); side = s; edge = new Vector2(ex, l.Top); }
                }
            return best;
        }

        /// <summary>Clamps x into open water, <paramref name="margin"/> from its ends.</summary>
        public float ClampOpen(float x, float margin = 1f) => Mathf.Clamp(x, OpenMinX + margin, OpenMaxX - margin);

        /// <summary>True if x is over open water and not under an islet.</summary>
        public bool ClearAbove(float x)
        {
            if (x <= OpenMinX || x >= OpenMaxX) return false;
            foreach (var l in Ledges) if (x > l.X0 - 1.2f && x < l.X1 + 1.2f) return false;
            return true;
        }

        /// <summary>Where the head rests after an attack ending near <paramref name="x"/>: just outside the nearest ledge edge
        /// that faces open water, a little above its top (the hero can punch it from the edge).</summary>
        public Vector2 RestPoint(float x, float above, float outward)
        {
            Vector2 best = new(ClampOpen(x), Surface + above); float bestD = float.MaxValue;
            foreach (var l in Ledges)
                foreach (int side in new[] { -1, 1 })
                {
                    if (!EdgeFacesWater(l, side)) continue;
                    float ex = side < 0 ? l.X0 : l.X1, d = Mathf.Abs(ex - x);
                    if (d < bestD) { bestD = d; best = new Vector2(ex + side * outward, l.Top + above); }
                }
            return best;
        }
    }

    /// <summary>Path math: the dive's arc, the shards' launch.</summary>
    public static class SerpentPaths
    {
        /// <summary>Point of the arc from <paramref name="a"/> to <paramref name="b"/> at t in [0, 1], rising
        /// <paramref name="apex"/> m above the straight line at its middle (a parabola).</summary>
        public static Vector2 Arc(Vector2 a, Vector2 b, float apex, float t)
        {
            t = Mathf.Clamp01(t);
            return Vector2.Lerp(a, b, t) + Vector2.up * (4f * apex * t * (1f - t));
        }

        /// <summary>Launch velocity that brings a shard from <paramref name="from"/> to <paramref name="to"/> in
        /// <paramref name="flight"/> s under <paramref name="gravity"/> (m/s², downward).</summary>
        public static Vector2 Launch(Vector2 from, Vector2 to, float flight, float gravity)
        {
            flight = Mathf.Max(0.05f, flight);
            return new Vector2((to.x - from.x) / flight, (to.y - from.y + 0.5f * gravity * flight * flight) / flight);
        }

        /// <summary>Smooth start and stop (the sweep's swing).</summary>
        public static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    }

    /// <summary>
    /// Follow-the-leader chain: the head leaves a trail; each segment sits at a fixed distance behind it along that trail,
    /// so the body retraces the head's path exactly (the creature reads as one body, not a string of loose rocks).
    /// </summary>
    public sealed class SerpentChain
    {
        readonly List<Vector2> trail = new();
        readonly float step, maxLength;

        /// <summary>A chain whose trail keeps points every <paramref name="minStep"/> m, up to <paramref name="length"/> m long.</summary>
        public SerpentChain(Vector2 head, float length, float minStep = 0.12f, Vector2? tailDirection = null)
        {
            step = Mathf.Max(0.02f, minStep); maxLength = length + 1f;
            var back = (tailDirection ?? Vector2.left).normalized;
            for (float d = 0f; d <= maxLength; d += step) trail.Add(head + back * d); // laid out straight at the start
        }

        /// <summary>The head now.</summary>
        public Vector2 Head => trail[0];

        /// <summary>Moves the head; the trail grows behind it and old points beyond the body's length drop off.</summary>
        public void MoveHead(Vector2 to)
        {
            if ((to - trail[0]).sqrMagnitude < step * step) { trail[0] = to; return; }
            trail.Insert(0, to);
            float len = 0f;
            for (int i = 1; i < trail.Count; i++)
            {
                len += Vector2.Distance(trail[i - 1], trail[i]);
                if (len > maxLength && i < trail.Count - 1) { trail.RemoveRange(i + 1, trail.Count - i - 1); break; }
            }
        }

        /// <summary>The body settles onto <paramref name="path"/> (a polyline from the head back): every trail point
        /// moves <paramref name="k"/> (0..1) of the way to the point of the path at the same distance from the head (past
        /// the path's end, straight on along its last leg). Knocked down, nothing holds the body up: it drapes where it
        /// fell.</summary>
        public void Drape(IReadOnlyList<Vector2> path, float k)
        {
            if (path == null || path.Count < 2 || k <= 0f) return;
            k = Mathf.Clamp01(k);
            float s = 0f;
            for (int i = 1; i < trail.Count; i++)
            {
                s += Vector2.Distance(trail[i - 1], trail[i]);
                trail[i] = Vector2.Lerp(trail[i], PathAt(path, s), k);
            }
        }

        /// <summary>The point <paramref name="s"/> m along <paramref name="path"/> (straight on past its end).</summary>
        public static Vector2 PathAt(IReadOnlyList<Vector2> path, float s)
        {
            for (int i = 1; i < path.Count; i++)
            {
                float d = Vector2.Distance(path[i - 1], path[i]);
                if (s <= d || i == path.Count - 1)
                    return d > 1e-5f ? path[i - 1] + (path[i] - path[i - 1]) / d * s : path[i - 1];
                s -= d;
            }
            return path[path.Count - 1];
        }

        /// <summary>The point <paramref name="distance"/> m behind the head along the trail, and the direction the body
        /// runs there (toward the head).</summary>
        public Vector2 At(float distance, out Vector2 forward)
        {
            float left = Mathf.Max(0f, distance);
            for (int i = 1; i < trail.Count; i++)
            {
                Vector2 a = trail[i - 1], b = trail[i];
                float d = Vector2.Distance(a, b);
                if (left <= d || i == trail.Count - 1)
                {
                    forward = d > 1e-5f ? (a - b) / d : Vector2.right;
                    return d > 1e-5f ? Vector2.Lerp(a, b, Mathf.Clamp01(left / d)) : a;
                }
                left -= d;
            }
            forward = Vector2.right;
            return trail[trail.Count - 1];
        }
    }

    /// <summary>The serpent's states.</summary>
    public enum SerpentState { Dormant, Swim, DiveTelegraph, DiveLeap, SweepTelegraph, SweepActive, SpitTelegraph, SpitActive, Rest, Retreat, Defeated, Knocked, Stunned }

    /// <summary>The serpent's attacks.</summary>
    public enum SerpentAttack { Dive, Sweep, Spit }

    /// <summary>
    /// The serpent's mind (no scene access): what its head wants to do each frame. Transitions (explicit):
    /// <code>
    /// Dormant        → Swim            (Engage)
    /// Swim           → *Telegraph      (attack timer runs out; Dive | Sweep [hero on a ledge] | Spit, never the same twice)
    /// DiveTelegraph  → DiveLeap        (telegraph over)        DiveLeap    → Rest   (arc over)
    /// SweepTelegraph → SweepActive     (telegraph over)        SweepActive → Rest   (swing over)
    /// SpitTelegraph  → SpitActive      (telegraph over)        SpitActive  → Rest   (all shards out)
    /// Rest           → Retreat         (rest over)             Retreat     → Swim   (back under)
    /// DiveLeap       → Knocked         (a punch on the head in the air, <see cref="TryKnockDown"/>)
    /// Knocked        → Stunned         (the fall is over)      Stunned     → Retreat (stun over)
    /// any            → Defeated        (health 0; final)
    /// </code>
    /// </summary>
    public sealed class SerpentBrain
    {
        readonly SerpentConfig c;
        readonly SerpentArena arena;
        readonly System.Random rng;
        float nextAttack, tel, swimT;
        int sweepSide, shardsOut;
        SerpentAttack lastAttack = SerpentAttack.Spit;
        bool hasLast, retreatFromLip;

        /// <summary>Current state and the time spent in it.</summary>
        public SerpentState State { get; private set; } = SerpentState.Dormant;
        /// <summary>Seconds in the current state.</summary>
        public float StateTime { get; private set; }
        /// <summary>Health in [0, 100].</summary>
        public float Health { get; private set; } = 100f;
        /// <summary>True in phase 2.</summary>
        public bool Phase2 => Health <= c.phase2Health;
        /// <summary>Length of the current telegraph (s).</summary>
        public float TelegraphTime => tel;
        /// <summary>Progress of the current telegraph in [0, 1] (0 outside one).</summary>
        public float TelegraphProgress => IsTelegraph ? Mathf.Clamp01(StateTime / Mathf.Max(0.01f, tel)) : 0f;
        /// <summary>True while an attack is being announced.</summary>
        public bool IsTelegraph => State is SerpentState.DiveTelegraph or SerpentState.SweepTelegraph or SerpentState.SpitTelegraph;
        /// <summary>True while the attack itself runs (the body hurts on contact).</summary>
        public bool IsActive => State is SerpentState.DiveLeap or SerpentState.SweepActive or SerpentState.SpitActive;
        /// <summary>Where the head wants to be.</summary>
        public Vector2 HeadTarget { get; private set; }
        /// <summary>True when the head must be exactly at <see cref="HeadTarget"/> (the arc, the swing); else it swims there.</summary>
        public bool HeadExact { get; private set; }
        /// <summary>Speed the head swims at toward <see cref="HeadTarget"/> when not exact.</summary>
        public float HeadSpeed { get; private set; }
        /// <summary>The dive: where it bursts out, where it goes back in, and how high the arc rises above them.</summary>
        public Vector2 DiveFrom { get; private set; }
        /// <summary>See <see cref="DiveFrom"/>.</summary>
        public Vector2 DiveTo { get; private set; }
        /// <summary>See <see cref="DiveFrom"/>.</summary>
        public float DiveApex { get; private set; }
        /// <summary>The sweep: the ledge's top and the swing's start and end x.</summary>
        public float SweepTop { get; private set; }
        /// <summary>See <see cref="SweepTop"/>.</summary>
        public float SweepFromX { get; private set; }
        /// <summary>See <see cref="SweepTop"/>.</summary>
        public float SweepToX { get; private set; }
        /// <summary>Where the head rests after the current attack.</summary>
        public Vector2 RestAt { get; private set; }
        /// <summary>Forces every attack to be this one (captures).</summary>
        public SerpentAttack? Forced;
        /// <summary>The knock-down: where the head was hit, where it comes to rest, its launch velocity and the fall's length.</summary>
        public Vector2 KnockFrom { get; private set; }
        /// <summary>See <see cref="KnockFrom"/>.</summary>
        public Vector2 KnockTo { get; private set; }
        /// <summary>See <see cref="KnockFrom"/>.</summary>
        public Vector2 KnockVelocity { get; private set; }
        /// <summary>See <see cref="KnockFrom"/>.</summary>
        public float KnockTime { get; private set; }
        /// <summary>True if the knocked head came down on the water (not on a ledge's lip).</summary>
        public bool KnockAfloat { get; private set; }
        /// <summary>The ledge edge the head fell on: its side (-1 left, +1 right; 0 afloat) and its x and top.</summary>
        public int KnockSide { get; private set; }
        /// <summary>See <see cref="KnockSide"/>.</summary>
        public Vector2 KnockEdge { get; private set; }

        /// <summary>Where the body lies while she is stunned, from the head back: on a ledge, along the lip to its edge,
        /// over it and down into the water, then away under the surface; afloat, just under the surface behind the head
        /// (away from <paramref name="facing"/>, the way the snout points).</summary>
        public List<Vector2> DrapePath(int facing)
        {
            float under = arena.Surface - 0.7f;
            if (KnockSide == 0)
                return new List<Vector2> { KnockTo, new(KnockTo.x - facing * 1.6f, arena.Surface - 0.25f), new(KnockTo.x - facing * 9f, under) };
            int o = KnockSide; float ex = KnockEdge.x, top = KnockEdge.y;
            return new List<Vector2>
            {
                KnockTo, new(ex + o * 0.15f, top + 0.3f), new(ex + o * 0.75f, top - 0.8f), new(ex + o * 1.05f, Mathf.Min(top - 1.8f, under + 0.3f)),
                new(ex + o * 1.3f, under), new(ex + o * 9f, under - 0.3f),
            };
        }
        /// <summary>True while she is down (falling or stunned): punches on the head do <see cref="SerpentConfig.stunMult"/>.</summary>
        public bool Vulnerable => State is SerpentState.Knocked or SerpentState.Stunned;
        /// <summary>Multiplier of the damage a punch on the head does now.</summary>
        public float DamageMult => Vulnerable ? c.stunMult : 1f;
        /// <summary>0..1 through the gathering at the end of the stun (0 before it, outside the stun).</summary>
        public float RecoverProgress => State == SerpentState.Stunned && c.stunRecover > 0f
            ? Mathf.Clamp01((StateTime - (c.stunTime - c.stunRecover)) / c.stunRecover) : 0f;

        /// <summary>A shard to spit this frame: from the mouth toward the target.</summary>
        public event Action<Vector2> Spit;

        /// <summary>A brain for the arena, its head starting at <paramref name="head"/>.</summary>
        public SerpentBrain(SerpentConfig config, SerpentArena a, Vector2 head)
        {
            c = config ?? new SerpentConfig(); arena = a; rng = new System.Random(c.seed);
            HeadTarget = head; HeadSpeed = c.swimSpeed; nextAttack = c.firstAttackDelay;
        }

        /// <summary>The hero came close: the fight starts.</summary>
        public void Engage() { if (State == SerpentState.Dormant) Enter(SerpentState.Swim); }

        /// <summary>A punch on the head: health goes down by <paramref name="amount"/> times <see cref="DamageMult"/>
        /// (more while she is down); returns true if that beat it.</summary>
        public bool Hit(float amount)
        {
            if (State == SerpentState.Defeated) return false;
            Health = Mathf.Max(0f, Health - Mathf.Max(0f, amount) * DamageMult);
            if (Health > 0f) return false;
            Enter(SerpentState.Defeated);
            return true;
        }

        /// <summary>QA (captures): the fight starts at this health (phase 2 below <see cref="SerpentConfig.phase2Health"/>).</summary>
        public void StartAt(float health) { if (State != SerpentState.Defeated) Health = Mathf.Clamp(health, 1f, 100f); }

        /// <summary>True while the head is in the air: the dive's leap, its centre <see cref="SerpentConfig.knockMinAbove"/>
        /// over the water.</summary>
        public bool Airborne(Vector2 head) => State == SerpentState.DiveLeap && head.y >= arena.Surface + c.knockMinAbove;

        /// <summary>A punch landed on the head at <paramref name="head"/> (call after <see cref="Hit"/>): if she is in the air
        /// she is knocked down and true is returned. The head pops up <see cref="SerpentConfig.knockPop"/> and falls under
        /// <see cref="SerpentConfig.knockGravity"/> onto the nearest ledge lip within reach, or onto the water.</summary>
        public bool TryKnockDown(Vector2 head)
        {
            if (!Airborne(head)) return false;
            KnockFrom = head;
            KnockTo = arena.FallPoint(head, c.knockReach, c.stunAbove, c.stunIn, c.stunFloat, out int side, out var edge);
            KnockAfloat = side == 0; KnockSide = side; KnockEdge = edge;
            float g = Mathf.Max(1f, c.knockGravity);
            float apex = Mathf.Max(KnockFrom.y, KnockTo.y) + Mathf.Max(0f, c.knockPop);
            float up = Mathf.Sqrt(2f * (apex - KnockFrom.y) / g), down = Mathf.Sqrt(2f * (apex - KnockTo.y) / g);
            KnockTime = Mathf.Max(0.1f, up + down);
            KnockVelocity = new Vector2((KnockTo.x - KnockFrom.x) / KnockTime, g * up);
            Enter(SerpentState.Knocked);
            return true;
        }

        /// <summary>Point of the knocked head's fall <paramref name="t"/> s after the hit (a true parabola under gravity).</summary>
        public Vector2 KnockPoint(float t)
        {
            t = Mathf.Clamp(t, 0f, KnockTime);
            return KnockFrom + KnockVelocity * t + 0.5f * Mathf.Max(1f, c.knockGravity) * t * t * Vector2.down;
        }

        void Enter(SerpentState s) { State = s; StateTime = 0f; }

        float Tel(float b) => tel = c.Telegraph(b, Phase2);

        /// <summary>Advances the mind by <paramref name="dt"/>. <paramref name="head"/> is where the head is,
        /// <paramref name="feet"/> the hero's feet.</summary>
        public void Tick(float dt, Vector2 head, Vector2 feet)
        {
            StateTime += dt; swimT += dt;
            HeadExact = false; HeadSpeed = c.rushSpeed;
            switch (State)
            {
                case SerpentState.Dormant:
                    HeadTarget = head; HeadSpeed = 0f;
                    break;
                case SerpentState.Swim:
                {
                    int side = head.x >= feet.x ? 1 : -1;
                    float x = Mathf.Clamp(feet.x + side * c.keepDistance, arena.MinX + 1.5f, arena.MaxX - 1.5f);
                    HeadTarget = new Vector2(x, arena.Surface - c.swimDepth + c.swimBob * Mathf.Sin(swimT * c.swimBobRate));
                    HeadSpeed = c.swimSpeed;
                    nextAttack -= dt;
                    if (nextAttack <= 0f) Begin(Choose(feet), head, feet);
                    break;
                }
                case SerpentState.DiveTelegraph:
                    HeadTarget = DiveFrom + Vector2.down * 1.4f; // the dark shape rushes under the ripples
                    if (StateTime >= tel) Enter(SerpentState.DiveLeap);
                    break;
                case SerpentState.DiveLeap:
                {
                    float t = StateTime / Mathf.Max(0.05f, c.diveTime);
                    HeadExact = true;
                    HeadTarget = SerpentPaths.Arc(DiveFrom + Vector2.down, DiveTo + Vector2.down * 1.2f, DiveApex + 1.1f, t);
                    if (t >= 1f) { RestAt = arena.RestPoint(DiveTo.x, c.restAbove, c.restOut); Enter(SerpentState.Rest); }
                    break;
                }
                case SerpentState.SweepTelegraph:
                    HeadTarget = new Vector2(SweepFromX + sweepSide * 2.4f, SweepTop + c.sweepRear);
                    HeadSpeed = c.rushSpeed * 1.3f;
                    if (StateTime >= tel) Enter(SerpentState.SweepActive);
                    break;
                case SerpentState.SweepActive:
                {
                    float t = StateTime / Mathf.Max(0.05f, c.sweepTime);
                    HeadExact = true;
                    var from = new Vector2(SweepFromX + sweepSide * 2.4f, SweepTop + c.sweepRear);
                    var low = new Vector2(SweepFromX + sweepSide * 0.4f, SweepTop + c.sweepHeight);
                    var end = new Vector2(SweepToX, SweepTop + c.sweepHeight);
                    // a short drop from the reared pose onto the ledge (first fifth), then the low swing across it
                    HeadTarget = t < 0.2f ? Vector2.Lerp(from, low, SerpentPaths.Ease(t / 0.2f)) : Vector2.Lerp(low, end, SerpentPaths.Ease((t - 0.2f) / 0.8f));
                    if (t >= 1f) { RestAt = new Vector2(SweepToX, SweepTop + c.restAbove * 0.6f); Enter(SerpentState.Rest); }
                    break;
                }
                case SerpentState.SpitTelegraph:
                    if (StateTime >= tel) { shardsOut = 0; Enter(SerpentState.SpitActive); }
                    break;
                case SerpentState.SpitActive:
                {
                    int n = Phase2 ? c.phase2SpitCount : c.spitCount;
                    while (shardsOut < n && StateTime >= shardsOut * c.spitInterval)
                    {
                        float off = (shardsOut - (n - 1) * 0.5f) * c.spitSpread;
                        Spit?.Invoke(new Vector2(feet.x + off, feet.y));
                        shardsOut++;
                    }
                    if (shardsOut >= n && StateTime >= n * c.spitInterval + 0.15f)
                    {
                        RestAt = arena.RestPoint(HeadTarget.x, c.restAbove, c.restOut);
                        Enter(SerpentState.Rest);
                    }
                    break;
                }
                case SerpentState.Rest:
                    HeadTarget = RestAt; HeadSpeed = c.rushSpeed * 0.8f;
                    if (StateTime >= c.restTime) Enter(SerpentState.Retreat);
                    break;
                case SerpentState.Retreat:
                    // off a lip she fell on: first out over the edge (never down through the rock), then under
                    if (retreatFromLip && StateTime < c.retreatTime * 0.45f)
                        HeadTarget = new Vector2(KnockEdge.x + KnockSide * 1.4f, KnockEdge.y + 0.7f);
                    else HeadTarget = new Vector2(arena.ClampOpen(head.x, 0.5f), arena.Surface - 1.6f);
                    if (StateTime >= c.retreatTime)
                    {
                        retreatFromLip = false;
                        Enter(SerpentState.Swim);
                        nextAttack = c.attackGap * (Phase2 ? c.phase2GapMult : 1f);
                    }
                    break;
                case SerpentState.Knocked:
                    HeadExact = true;
                    HeadTarget = KnockPoint(StateTime);
                    if (StateTime >= KnockTime) { HeadTarget = KnockTo; Enter(SerpentState.Stunned); }
                    break;
                case SerpentState.Stunned:
                    HeadExact = true;
                    HeadTarget = KnockTo;
                    if (StateTime >= c.stunTime) { retreatFromLip = KnockSide != 0; Enter(SerpentState.Retreat); }
                    break;
                case SerpentState.Defeated:
                    HeadTarget = head; HeadSpeed = 0f;
                    break;
            }
        }

        /// <summary>The attacks open from here: the sweep only when the hero stands on a ledge whose edge faces open
        /// water; never the same attack twice in a row.</summary>
        public List<SerpentAttack> Options(Vector2 feet)
        {
            var o = new List<SerpentAttack> { SerpentAttack.Dive, SerpentAttack.Spit };
            if (SweepLedge(feet) >= 0) o.Add(SerpentAttack.Sweep);
            if (hasLast && o.Count > 1) o.Remove(lastAttack);
            return o;
        }

        SerpentAttack Choose(Vector2 feet)
        {
            if (Forced is SerpentAttack f && (f != SerpentAttack.Sweep || SweepLedge(feet) >= 0)) return f;
            var o = Options(feet);
            return o[rng.Next(o.Count)];
        }

        int SweepLedge(Vector2 feet)
        {
            int i = arena.LedgeUnder(feet);
            if (i < 0) return -1;
            var l = arena.Ledges[i];
            return arena.EdgeFacesWater(l, -1) || arena.EdgeFacesWater(l, 1) ? i : -1;
        }

        void Begin(SerpentAttack a, Vector2 head, Vector2 feet)
        {
            lastAttack = a; hasLast = true;
            switch (a)
            {
                case SerpentAttack.Dive:
                {
                    // It bursts out just behind the hero (from the side the head is on) and arcs over and past them.
                    int dir = feet.x >= head.x ? 1 : -1;
                    float x0 = arena.ClampOpen(feet.x - dir * c.diveLead, 1.5f);
                    float x1 = arena.ClampOpen(x0 + dir * c.diveSpan, 1.5f);
                    if (Mathf.Abs(x1 - x0) < c.diveSpan * 0.5f) { dir = -dir; x1 = arena.ClampOpen(x0 + dir * c.diveSpan, 1.5f); }
                    DiveFrom = new Vector2(x0, arena.Surface); DiveTo = new Vector2(x1, arena.Surface);
                    DiveApex = Mathf.Max(c.diveMinApex, feet.y + c.diveClear - arena.Surface);
                    Tel(c.diveTelegraph);
                    Enter(SerpentState.DiveTelegraph);
                    break;
                }
                case SerpentAttack.Sweep:
                {
                    var l = arena.Ledges[SweepLedge(feet)];
                    bool left = arena.EdgeFacesWater(l, -1), right = arena.EdgeFacesWater(l, 1);
                    // from the water-facing edge farther from the hero (room to read it), across the ledge
                    sweepSide = left && right ? (feet.x - l.X0 > l.X1 - feet.x ? -1 : 1) : left ? -1 : 1;
                    SweepFromX = sweepSide < 0 ? l.X0 : l.X1;
                    float reach = Mathf.Min(c.sweepReach, l.Width + 0.8f);
                    SweepToX = SweepFromX - sweepSide * reach;
                    SweepTop = l.Top;
                    Tel(c.sweepTelegraph);
                    Enter(SerpentState.SweepTelegraph);
                    break;
                }
                case SerpentAttack.Spit:
                {
                    // rears up out of open water at a distance, on the side the head is on if there is room
                    int side = head.x >= feet.x ? 1 : -1;
                    float x = SpitX(feet.x, side);
                    HeadTarget = new Vector2(x, Mathf.Max(arena.Surface + c.spitRise, feet.y + c.spitAboveHero)); // above the hero's ledge: a clear line to spit along
                    Tel(c.spitTelegraph);
                    Enter(SerpentState.SpitTelegraph);
                    break;
                }
            }
        }

        float SpitX(float px, int side)
        {
            foreach (int s in new[] { side, -side })
                for (float d = c.spitMinDistance; d <= c.spitMaxDistance; d += 0.5f)
                    if (arena.ClearAbove(px + s * d)) return px + s * d;
            return arena.ClampOpen(px + side * c.spitMinDistance, 1.5f);
        }
    }
    /// <summary>Life of the islet that breaks: Whole → Warning (cracks, shaking, grit; still solid) → Falling (no
    /// longer solid; the pieces fall into the lake) → Gone.</summary>
    public enum IsletPhase { Whole, Warning, Falling, Gone }

    /// <summary>
    /// L8's islet break (design/combate/jefes-mecanicas.md, L8): when phase 2 has begun and the serpent is under water
    /// (swimming between attacks, so her head never rests on it), one islet cracks for <see cref="SerpentConfig.isletWarn"/>
    /// s and breaks. Never the islet the hero is on or over (it waits while every islet is taken); of the rest, the one
    /// nearest the hero (the break happens where they look). At the warning the islet leaves the arena's ledges, so no
    /// sweep, rest or knock-down aims at it. Pure rules (SerpentLogicTests); the view is CrystalSerpent / IsletBreakView.
    /// </summary>
    public sealed class SerpentIsletBreak
    {
        readonly SerpentConfig c;
        readonly SerpentArena arena;
        readonly List<SerpentLedge> islets;
        bool calledOff;

        /// <summary>The islets of the arena when the fight began, left to right.</summary>
        public IReadOnlyList<SerpentLedge> Islets => islets;
        /// <summary>Index in <see cref="Islets"/> of the one that breaks, or -1 before it is chosen.</summary>
        public int Target { get; private set; } = -1;
        /// <summary>Where the break is.</summary>
        public IsletPhase Phase { get; private set; } = IsletPhase.Whole;
        /// <summary>Seconds in the current phase.</summary>
        public float T { get; private set; }
        /// <summary>True while the chosen islet still holds the hero up (whole or cracking).</summary>
        public bool Solid => Phase is IsletPhase.Whole or IsletPhase.Warning;
        /// <summary>0..1 through the warning (1 once falling).</summary>
        public float CrackK => Phase == IsletPhase.Warning ? Mathf.Clamp01(T / Mathf.Max(0.01f, c.isletWarn)) : Phase >= IsletPhase.Falling ? 1f : 0f;

        /// <summary>The break for <paramref name="arena"/>, tuned by <paramref name="config"/>.</summary>
        public SerpentIsletBreak(SerpentConfig config, SerpentArena arena)
        {
            c = config ?? new SerpentConfig(); this.arena = arena;
            islets = arena != null ? arena.Islets() : new List<SerpentLedge>();
        }

        /// <summary>True if the feet at <paramref name="feet"/> are on or over islet <paramref name="l"/>.</summary>
        public bool HeroOn(SerpentLedge l, Vector2 feet) =>
            feet.x >= l.X0 - c.isletHeroMargin && feet.x <= l.X1 + c.isletHeroMargin && feet.y >= l.Top - 0.5f && feet.y <= l.Top + c.isletHeroAbove;

        /// <summary>The islet to break with the hero's feet at <paramref name="feet"/>: the nearest one they are not on, or -1.</summary>
        public int Choose(Vector2 feet)
        {
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < islets.Count; i++)
            {
                var l = islets[i];
                if (HeroOn(l, feet)) continue;
                float d = Mathf.Abs((l.X0 + l.X1) * 0.5f - feet.x);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>Advances the break. <paramref name="phase2"/>: the fight is in phase 2; <paramref name="serpentUnder"/>:
        /// her head is under water (swimming); <paramref name="defeated"/>: a break still cracking is called off.
        /// Returns true on the frame the warning starts.</summary>
        public bool Tick(float dt, bool phase2, bool serpentUnder, Vector2 feet, bool defeated = false)
        {
            T += dt;
            switch (Phase)
            {
                case IsletPhase.Whole:
                    if (!c.isletBreak || calledOff || defeated || !phase2 || !serpentUnder || islets.Count == 0) break;
                    int i = Choose(feet);
                    if (i < 0) break;
                    Target = i; Phase = IsletPhase.Warning; T = 0f;
                    arena.RemoveLedge(islets[i]);
                    return true;
                case IsletPhase.Warning:
                    if (defeated) { Phase = IsletPhase.Whole; T = 0f; calledOff = true; break; } // called off for good (Target stays: the cracked islet)
                    if (T >= c.isletWarn) { Phase = IsletPhase.Falling; T = 0f; }
                    break;
                case IsletPhase.Falling:
                    if (T >= c.isletFall) { Phase = IsletPhase.Gone; T = 0f; }
                    break;
            }
            return false;
        }
    }
}
