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
        public float punchDamage = 1.66f;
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

        [Header("Crossing (roadmap 0ac, 2026-12-07): she leaves the screen and crosses it straight at the golem's platform")]
        /// <summary>The telegraph (a flash runs across the screen at the line's height), the speed of the crossing (m/s)
        /// and the height of the line's centre over the top of the golem's platform (m). With the shipped body
        /// (contact boxes x <see cref="crossHitScale"/>) a grounded golem on that platform is hit, a timed jump (2.3 m)
        /// clears it, and a golem on the next ledge down (2 m lower, 2.3 m tall) is under it.</summary>
        public float crossTelegraph = 1.5f, crossSpeed = 28f, crossAbove = 0.5f;
        /// <summary>Half the width of the screen (m) and how far past its edge (m) the line starts and ends: she comes in
        /// from off-screen and leaves it. The screen is centred on the golem, held inside the arena.</summary>
        public float crossScreenHalf = 13.5f, crossOffscreen = 3f;
        /// <summary>The height of her contact boxes during the crossing, relative to the usual ones (a thin, fast body).</summary>
        public float crossHitScale = 0.8f;
        /// <summary>A golem whose feet are this far (m) under the platform's top (dropped off it, or on a lower ledge)
        /// is never touched by the crossing.</summary>
        public float crossSafeBelow = 1f;
        /// <summary>Her head can be punched this far (m) in front of its box while she crosses (meeting her head-on at
        /// 28 m/s needs a little lead): the punish of the brave.</summary>
        public float crossHeadReach = 1.2f;
        /// <summary>The "hit me" flash of the head lights when it comes within this (m, horizontal) of the golem.</summary>
        public float crossCueReach = 7f;
        /// <summary>Depth of her body while she crosses (in front of the islets, so the line never reads as passing
        /// through the rock of the other steps).</summary>
        public float crossZ = -1.6f;

        [Header("Sweep (rises beside the hero's ledge, rears back glowing, sweeps its head low across it)")]
        public float sweepTelegraph = 1.5f, sweepTime = 0.45f, sweepReach = 9f, sweepHeight = 1.0f, sweepRear = 3.2f;

        [Header("Spit (rears up out of the water, mouth glowing, spits crystal shards in an arc)")]
        public float spitTelegraph = 1.5f, spitRise = 3.4f, spitAboveHero = 2.4f, spitMinDistance = 5f, spitMaxDistance = 9f;
        public int spitCount = 3, phase2SpitCount = 5;
        public float spitInterval = 0.16f, spitSpread = 1.7f, spitFlight = 0.85f, spitGravity = 22f, shardRadius = 0.35f;

        [Header("Lunge (roadmap 0m, 2026-12-07: the golem on the lake floor is never safe)")]
        /// <summary>Under the water she lines up beside the golem at its height, eyes lit (the telegraph), then darts her
        /// head straight through where it stands: <see cref="lungeSpan"/> m back, <see cref="lungeThrough"/> m past it,
        /// in <see cref="lungeTime"/> s. She rests there after, under the water (the punish window).</summary>
        public float lungeTelegraph = 1.5f, lungeTime = 0.5f, lungeSpan = 6f, lungeThrough = 3f;
        /// <summary>During the lunge's telegraph she creeps this far (m) toward the golem once lined up: the V-wake over
        /// her head advances (roadmap 0t).</summary>
        public float lungeCreep = 1.2f;
        /// <summary>The golem counts as under the water when its feet are this far (m) under the surface.</summary>
        public float underwaterBelow = 0.6f;

        [Header("Rest (after every attack the head lies on a ledge, dazed: the punish window)")]
        public float restTime = 1.5f, restAbove = 0.9f, restOut = 1.4f, retreatTime = 0.6f;
        /// <summary>Roadmap 0w: after the crossing and the spit she rests at the edge of the golem's own ledge when one of its
        /// water edges is within this (m) of where the attack ends (the punish window is where the golem stands).</summary>
        public float restHeroLedgeReach = 9f;

        [Header("Knock-down (design/combate/jefes-mecanicas.md, L8): a punch on the head while she crosses")]
        /// <summary>The fall: the head pops up this much (m) and comes down under this gravity (m/s², heavier than the
        /// shards' so it drops like stone).</summary>
        public float knockPop = 0.7f, knockGravity = 30f;
        /// <summary>A ledge edge facing the water within this (m, horizontal) of the head catches her chin; farther, she
        /// flops on the water.</summary>
        public float knockReach = 5f;
        /// <summary>Stunned: how long she lies there and the damage multiplier of punches on the head meanwhile (the
        /// fall included).</summary>
        public float stunTime = 1.2f, stunMult = 1.5f;
        /// <summary>Where the head lies: on a ledge's lip (centre this far above its top and in from its edge, the
        /// neck draped over the edge into the water), or afloat (centre this far above the surface).</summary>
        public float stunAbove = 0.55f, stunIn = 0.6f, stunFloat = 0.35f;
        /// <summary>The last seconds of the stun, she gathers herself (the head lifts and shakes): the anticipation of the
        /// retreat.</summary>
        public float stunRecover = 0.3f;

        [Header("Telegraphs that read apart from afar (roadmap 0t, 2026-12-07)")]
        /// <summary>Sweep: the head hugs the edge of the ledge farther from the hero, this high (m) over its top and this
        /// far (m) out from its edge, facing across it.</summary>
        public float sweepHug = 0.5f, sweepHugOut = 1.0f;
        /// <summary>Sweep: the tail rises out of the water on the other side of the ledge (this far out from its other
        /// edge, m) and coils up this tall (m), its last <see cref="tailCoilSegments"/> segments.</summary>
        public float tailCoilOut = 1.8f, tailCoilHeight = 2.8f;
        /// <summary>See <see cref="tailCoilOut"/>.</summary>
        public int tailCoilSegments = 5;
        /// <summary>The shards fly to this height (m) over their spot and drop straight (roadmap 0w).</summary>
        public float spitDropHeight = 3.2f;
        /// <summary>Spit: once reared high, the head draws back this far (m) from the hero while the throat swells.</summary>
        public float spitRear = 1.3f;

        [Header("From the water (roadmap 0w, 2026-12-07: the water is hers)")]
        /// <summary>Damage multiplier of a blow on her head by a golem in the lake (swimming): it can be done, but the
        /// platforms are the place to fight from.</summary>
        public float waterPunchMult = 0.5f;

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
        /// <summary>Breaking the water (splashes: back in, the retreat, a fall afloat).</summary>
        public string diveSound = "serpiente_dive";
        /// <summary>Her rush across the screen as the crossing starts.</summary>
        public string crossSound = "serpiente_sweep";
        /// <summary>The crystal sweep.</summary>
        public string sweepSound = "serpiente_sweep";
        /// <summary>Each shard spat.</summary>
        public string spitSound = "serpiente_spit";
        /// <summary>Own telegraph sound of each attack (roadmap 0t): a glassy streak running side to side (crossing),
        /// the tail's plates rattling (sweep), the throat swelling (spit), a wake rushing (lunge). Empty: <see cref="tellSound"/>.</summary>
        public string crossTellSound = "tell_serpiente_cross", sweepTellSound = "tell_serpiente_sweep", spitTellSound = "tell_serpiente_spit", lungeTellSound = "tell_serpiente_lunge";
        /// <summary>Volumes of <see cref="tellSound"/>, <see cref="diveSound"/> (big splashes), the smaller splashes (back in,
        /// retreat; also <see cref="diveSound"/>), <see cref="sweepSound"/> and <see cref="spitSound"/>.</summary>
        public float crossVolume = 0.9f, tellVolume = 0.7f, diveVolume = 0.9f, splashVolume = 0.5f, sweepVolume = 0.9f, spitVolume = 0.5f;

        /// <summary>Every base telegraph, for checks.</summary>
        public float[] Telegraphs => new[] { crossTelegraph, sweepTelegraph, spitTelegraph, lungeTelegraph };

        /// <summary>The telegraph actually used: phase 2 shortens it, never below <see cref="EnemyCatalog.MinTelegraph"/>.</summary>
        public float Telegraph(float baseSeconds, bool phase2) =>
            Mathf.Max(EnemyCatalog.MinTelegraph, baseSeconds * (phase2 ? phase2TelegraphMult : 1f));

        /// <summary>Length of the body from the snout to the tail (m, an upper bound of CrystalSerpent's chain).</summary>
        public float BodyLength => 0.55f * headSize + segments * segmentSpacing;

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
        /// <summary>Underside of its rock (the body never passes through [X0, X1] × [Bottom, Top]).</summary>
        public readonly float Bottom;
        /// <summary>Makes a ledge one metre thick.</summary>
        public SerpentLedge(float x0, float x1, float top) : this(x0, x1, top, top - 1f) { }
        /// <summary>Makes a ledge whose rock reaches down to <paramref name="bottom"/>.</summary>
        public SerpentLedge(float x0, float x1, float top, float bottom) { X0 = x0; X1 = x1; Top = top; Bottom = Mathf.Min(bottom, top); }
        /// <summary>Its rock, in room space.</summary>
        public Rect Rock => Rect.MinMaxRect(X0, Bottom, X1, Top);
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
        /// <summary>The rock of every ledge the body must go around (audit 2026-12-05 row 12: the head and the body never
        /// pass through an islet or a bank). An islet that breaks leaves this list only when it falls, not at its warning.</summary>
        public readonly List<Rect> Rocks = new();
        /// <summary>Any rock of the room (walls, roofs, the gate), when read from a grid: where the hero has no sky over it.</summary>
        public Func<Vector2, bool> SolidAt;

        /// <summary>True if there is no rock within <paramref name="height"/> m over a hero standing at
        /// <paramref name="feet"/> (a shard spat from above can reach it).</summary>
        public bool SkyOver(Vector2 feet, float height = 4f)
        {
            if (SolidAt == null) return true;
            for (float y = feet.y + 2.4f; y <= feet.y + height; y += 0.5f)
                if (SolidAt(new Vector2(feet.x, y))) return false;
            return true;
        }

        /// <summary>True if a body part of radius <paramref name="r"/> centred at <paramref name="p"/> touches rock.</summary>
        public bool Blocked(Vector2 p, float r)
        {
            foreach (var k in Rocks)
                if (p.x > k.xMin - r && p.x < k.xMax + r && p.y > k.yMin - r && p.y < k.yMax + r) return true;
            return false;
        }

        /// <summary>Moves a body part of radius <paramref name="r"/> at <paramref name="p"/> out of any rock it sinks into,
        /// by the shortest way out (over the top, under the slab or past an edge).</summary>
        public Vector2 PushOut(Vector2 p, float r)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                bool moved = false;
                foreach (var k in Rocks)
                {
                    float x0 = k.xMin - r, x1 = k.xMax + r, y0 = k.yMin - r, y1 = k.yMax + r;
                    if (p.x <= x0 || p.x >= x1 || p.y <= y0 || p.y >= y1) continue;
                    float up = y1 - p.y, down = p.y - y0, left = p.x - x0, right = x1 - p.x;
                    // under water there is no "down" out of a bank that sits on the surface: never push into the floor
                    float m = Mathf.Min(Mathf.Min(up, down), Mathf.Min(left, right));
                    if (m == up) p.y = y1; else if (m == left) p.x = x0; else if (m == right) p.x = x1; else p.y = y0;
                    moved = true;
                }
                if (!moved) break;
            }
            return p;
        }

        /// <summary>True if a body part of radius <paramref name="r"/> can go straight from <paramref name="a"/> to
        /// <paramref name="b"/> without touching rock.</summary>
        public bool SegmentClear(Vector2 a, Vector2 b, float r)
        {
            float d = Vector2.Distance(a, b);
            int n = Mathf.Max(1, Mathf.CeilToInt(d / 0.2f));
            for (int i = 0; i <= n; i++) if (Blocked(Vector2.Lerp(a, b, i / (float)n), r)) return false;
            return true;
        }

        /// <summary>Where a head of radius <paramref name="r"/> at <paramref name="from"/> should head for to reach
        /// <paramref name="to"/> without passing through rock: <paramref name="to"/> itself when the way is clear, else the
        /// corner of the rock in the way that makes the shortest detour (over it or under it, past its edge).</summary>
        public Vector2 Steer(Vector2 from, Vector2 to, float r)
        {
            if (Rocks.Count == 0) return to;
            // a target that touches rock on purpose (the chin on a lip) is reached: only the way there must be clear
            var end = Blocked(to, r) && Vector2.Distance(from, to) > 2f * r ? to + (from - to).normalized * 2f * r : to;
            if (Vector2.Distance(from, to) <= 2f * r || SegmentClear(from, end, r)) return to;
            // resting against rock (the chin on a lip): lift clear of it first
            if (Blocked(from, r)) return PushOut(from, r + 0.3f);
            to = end;
            float m = r + 0.35f, best = float.MaxValue; Vector2 pick = to; bool found = false;
            foreach (var k in Rocks)
            {
                if (!SegmentTouches(from, end, k, r)) continue;
                foreach (var c in new[] { new Vector2(k.xMin - m, k.yMax + m), new Vector2(k.xMax + m, k.yMax + m), new Vector2(k.xMin - m, k.yMin - m), new Vector2(k.xMax + m, k.yMin - m) })
                {
                    if (Vector2.Distance(from, c) < 0.2f || Blocked(c, r) || c.y < Surface - 6f || !SegmentClear(from, c, r * 0.9f)) continue;
                    // a corner from which the target is in sight beats one that needs another detour
                    float d = Vector2.Distance(from, c) + Vector2.Distance(c, to) + (SegmentClear(c, end, r) ? 0f : 5f);
                    if (d < best) { best = d; pick = c; found = true; }
                }
            }
            return found ? pick : end;
        }

        static bool SegmentTouches(Vector2 a, Vector2 b, Rect k, float r)
        {
            float d = Vector2.Distance(a, b);
            int n = Mathf.Max(1, Mathf.CeilToInt(d / 0.2f));
            for (int i = 0; i <= n; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)n);
                if (p.x > k.xMin - r && p.x < k.xMax + r && p.y > k.yMin - r && p.y < k.yMax + r) return true;
            }
            return false;
        }

        /// <summary>True if a body of radius <paramref name="r"/> can rise straight up out of the water at x (open
        /// water, no rock over it).</summary>
        public bool ColumnClear(float x, float r)
        {
            if (x < OpenMinX + r || x > OpenMaxX - r) return false;
            foreach (var k in Rocks) if (x > k.xMin - r && x < k.xMax + r && k.yMax > Surface - 0.5f) return false;
            return true;
        }

        /// <summary>The x nearest to <paramref name="x"/> where <see cref="ColumnClear"/> holds (ties go to
        /// <paramref name="prefer"/>'s side), or <paramref name="x"/> clamped into open water if there is none.</summary>
        public float ClearX(float x, float r, int prefer = 1)
        {
            int s = prefer >= 0 ? 1 : -1;
            for (float d = 0f; d <= 40f; d += 0.25f)
            {
                if (ColumnClear(x + s * d, r)) return x + s * d;
                if (ColumnClear(x - s * d, r)) return x - s * d;
            }
            return ClampOpen(x, r);
        }

        /// <summary>The ledge whose top a body lying at <paramref name="p"/> (centre <paramref name="r"/> above the top
        /// or a little more) rests on, or -1.</summary>
        public int LedgeBelow(Vector2 p, float r, float slack = 1.2f)
        {
            for (int i = 0; i < Ledges.Count; i++)
            {
                var l = Ledges[i];
                if (p.x >= l.X0 && p.x <= l.X1 && p.y >= l.Top - 0.3f && p.y <= l.Top + r + slack) return i;
            }
            return -1;
        }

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
                    if (e - x >= 3)
                    {
                        // the rock under its top: down the middle column while it stays rock (an islet is a thin slab)
                        int mid = (x + e) / 2, yb = y;
                        while (yb - 1 >= 0 && solid(at(mid, yb - 1)) && at(mid, yb - 1) != '~') yb--;
                        a.Ledges.Add(new SerpentLedge(x, e, y + 1, yb));
                    }
                    x = e;
                }
            a.Ledges.Sort((p, q) => p.X0.CompareTo(q.X0));
            foreach (var l in a.Ledges) a.Rocks.Add(l.Rock);
            a.SolidAt = p => solid(at(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y)));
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

        /// <summary>Forgets a ledge's rock (an islet whose pieces are falling): the body may pass where it was.</summary>
        public void RemoveRock(SerpentLedge l) => Rocks.RemoveAll(k => Mathf.Approximately(k.xMin, l.X0) && Mathf.Approximately(k.xMax, l.X1) && Mathf.Approximately(k.yMax, l.Top));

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
        public bool ClearAbove(float x, float margin = 1.2f)
        {
            if (x <= OpenMinX || x >= OpenMaxX) return false;
            foreach (var l in Ledges) if (x > l.X0 - margin && x < l.X1 + margin) return false;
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

    /// <summary>Path math: arcs (the retreat), curves (the rise), the shards' launch.</summary>
    public static class SerpentPaths
    {
        /// <summary>Point of the arc from <paramref name="a"/> to <paramref name="b"/> at t in [0, 1], rising
        /// <paramref name="apex"/> m above the straight line at its middle (a parabola).</summary>
        public static Vector2 Arc(Vector2 a, Vector2 b, float apex, float t) => Arc(a, b, apex, t, 2f);

        /// <summary>The arc with its sides as steep as <paramref name="sharp"/> says: 2 is the parabola, higher keeps it
        /// near its top for longer (a leap that clears a high islet: up close to its edge, over it, down past it).</summary>
        public static Vector2 Arc(Vector2 a, Vector2 b, float apex, float t, float sharp)
        {
            t = Mathf.Clamp01(t);
            return Vector2.Lerp(a, b, t) + Vector2.up * (apex * (1f - Mathf.Pow(Mathf.Abs(2f * t - 1f), Mathf.Max(1f, sharp))));
        }

        /// <summary>True if the arc keeps a body of radius <paramref name="r"/> clear of every rock of the arena.</summary>
        public static bool ArcClear(SerpentArena arena, Vector2 a, Vector2 b, float apex, float sharp, float r)
        {
            for (int i = 0; i <= 80; i++) if (arena.Blocked(Arc(a, b, apex, i / 80f, sharp), r)) return false;
            return true;
        }

        /// <summary>Point of the quadratic curve p0 → p2 pulled toward p1, at t in [0, 1].</summary>
        public static Vector2 Bezier(Vector2 p0, Vector2 p1, Vector2 p2, float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return u * u * p0 + 2f * u * t * p1 + t * t * p2;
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

    /// <summary>
    /// The posed body (audit 2026-12-05 row 12: no rigid comb, no straight column). On top of the head's trail
    /// (<see cref="SerpentChain"/>) runs a wave across the body that travels from the head to the tail: it grows from
    /// nothing at the neck, and while the head moves its phase advances with the distance travelled, so the S stays put in
    /// the world and the body slides through it (each segment follows the one before); standing still, it keeps rippling
    /// slowly (never a frozen pose). Its size springs toward what the state asks (coiled before an attack, stretched in
    /// the strike) and overshoots on the way: the follow-through. A body lying on a ledge settles onto its top in loops
    /// that weave in depth, its humps only upward; and no part ever sinks into rock (<see cref="SerpentArena.PushOut"/>).
    /// Pure (SerpentLogicTests); the view, CrystalSerpent, puts the segments and their hit boxes where this says.
    /// </summary>
    public sealed class SerpentBody
    {
        /// <summary>Length of one full S along the body (m).</summary>
        public float Wavelength = 6f;
        /// <summary>The wave's size across the body (m) and its rate of change (the spring's state).</summary>
        public float Amp, AmpVel;
        /// <summary>The wave's phase (rad): the crests sit where 2π s / λ − phase = π/2.</summary>
        public float Phase;
        /// <summary>Spring stiffness and damping of <see cref="Amp"/> (under-damped: it overshoots, then settles).</summary>
        public float Stiffness = 70f, Damping = 8f;
        /// <summary>Depth of the loops a body lying on a ledge makes (m, along z).</summary>
        public float LieDepth = 0.55f;

        /// <summary>How much of the wave a point <paramref name="s"/> m behind the head carries: none at the neck (the
        /// head leads), all of it from 3 m back.</summary>
        public static float Envelope(float s) { float t = Mathf.Clamp01((s - 0.6f) / 2.4f); return t * t * (3f - 2f * t); }

        /// <summary>The wave at <paramref name="s"/> m behind the head, in [-1, 1].</summary>
        public float Wave(float s) => Envelope(s) * Mathf.Sin(2f * Mathf.PI * s / Wavelength - Phase);

        /// <summary>Advances the body: the size springs toward <paramref name="ampTarget"/>; the phase advances with the
        /// head's speed (so the S keeps its place in the world) plus <paramref name="idleRate"/> rad/s of its own.</summary>
        public void Tick(float dt, float ampTarget, float headSpeed, float idleRate)
        {
            dt = Mathf.Min(dt, 0.05f);
            AmpVel += (Stiffness * (ampTarget - Amp) - Damping * AmpVel) * dt;
            Amp += AmpVel * dt;
            Phase += dt * (2f * Mathf.PI * Mathf.Min(headSpeed, 30f) / Wavelength + idleRate);
            if (Phase > 1000f) Phase -= 2f * Mathf.PI * 150f;
        }

        /// <summary>Where segment i sits: <paramref name="dist"/>[i] m behind the head along <paramref name="chain"/>,
        /// with radius <paramref name="radius"/>[i]; x, y in room space and z as an offset in depth from the play plane.
        /// The wave bends it across the trail; on a ledge it lies on the top; it is pushed out of any rock.</summary>
        public void Pose(SerpentChain chain, IReadOnlyList<float> dist, IReadOnlyList<float> radius, SerpentArena arena, Vector3[] outPos)
        {
            for (int i = 0; i < dist.Count && i < outPos.Length; i++)
            {
                float d = dist[i], r = radius[i];
                var b = chain.At(d, out var f);
                var n = new Vector2(-f.y, f.x);
                float w = Wave(d);
                var p = b + n * (Amp * w);
                float z = 0.18f * Envelope(d) * Mathf.Sin(2f * Mathf.PI * d / (Wavelength * 0.8f) - Phase * 0.9f + 1.3f);
                if (arena != null)
                {
                    int li = arena.LedgeBelow(b, r, 1.6f);
                    if (li >= 0)
                    {
                        // lying on the ledge: on its top, the humps only up, the loops in depth (eased in as it comes down)
                        var l = arena.Ledges[li];
                        float k = Mathf.Clamp01((l.Top + r + 1.6f - b.y) / 0.8f);
                        float hump = Mathf.Max(0f, w); // arches up off the rock between where it touches
                        var lie = new Vector2(p.x, l.Top + r + hump * Mathf.Sqrt(hump) * Mathf.Min(0.9f, Amp * 1.5f));
                        p = Vector2.Lerp(p, lie, k);
                        z = Mathf.Lerp(z, LieDepth * Envelope(d) * Mathf.Sin(2f * Mathf.PI * d / Wavelength - Phase + 0.8f), k);
                    }
                    p = arena.PushOut(p, r);
                }
                outPos[i] = new Vector3(p.x, p.y, z);
            }
        }

        /// <summary>The contact box of a segment centred at <paramref name="at"/> with scale <paramref name="scale"/>
        /// (the same box the view tests against the hero: it moves with the posed body).</summary>
        public static Bounds HitBox(Vector3 at, float scale) => new(new Vector3(at.x, at.y, 0f), new Vector3(0.9f * scale, 0.8f * scale, 4f));
    }

    /// <summary>The serpent's states.</summary>
    public enum SerpentState { Dormant, Swim, CrossTelegraph, CrossActive, SweepTelegraph, SweepActive, SpitTelegraph, SpitActive, Rest, Retreat, Defeated, Knocked, Stunned, LungeTelegraph, LungeActive }

    /// <summary>The serpent's attacks.</summary>
    public enum SerpentAttack { Cross, Sweep, Spit, Lunge }

    /// <summary>
    /// The serpent's mind (no scene access): what its head wants to do each frame. Transitions (explicit):
    /// <code>
    /// Dormant        → Swim            (Engage)
    /// Swim           → *Telegraph      (attack timer runs out; only attacks that reach the golem, never the same twice)
    /// CrossTelegraph → CrossActive     (telegraph over)        CrossActive → Rest   (off the other side of the screen; she
    ///                                                           comes back up under the golem's ledge to rest there)
    /// LungeTelegraph → LungeActive     (telegraph over)        LungeActive → Rest   (dart over)
    /// SweepTelegraph → SweepActive     (telegraph over)        SweepActive → Rest   (swing over)
    /// SpitTelegraph  → SpitActive      (telegraph over)        SpitActive  → Rest   (all shards out)
    /// Rest           → Retreat         (rest over)             Retreat     → Swim   (back under)
    /// CrossActive    → Knocked         (a punch on the head as she crosses, <see cref="TryKnockDown"/>)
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
        int crossSide;
        bool hasLast, retreatFromLip;
        Vector2 retreatFrom; int retreatOut; float retreatT0, retreatApex;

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
        public bool IsTelegraph => State is SerpentState.CrossTelegraph or SerpentState.SweepTelegraph or SerpentState.SpitTelegraph or SerpentState.LungeTelegraph;
        /// <summary>True while the attack itself runs (the body hurts on contact).</summary>
        public bool IsActive => State is SerpentState.CrossActive or SerpentState.SweepActive or SerpentState.SpitActive or SerpentState.LungeActive;
        /// <summary>The lunge under the water: where the head lines up and where it darts to.</summary>
        public Vector2 LungeFrom { get; private set; }
        /// <summary>See <see cref="LungeFrom"/>.</summary>
        public Vector2 LungeTo { get; private set; }
        /// <summary>The way the lunge darts (unit, along x).</summary>
        public Vector2 LungeDir => new(LungeTo.x >= LungeFrom.x ? 1f : -1f, 0f);
        /// <summary>The attack being made (or the last one).</summary>
        public SerpentAttack LastAttack => lastAttack;
        /// <summary>Where the head wants to be.</summary>
        public Vector2 HeadTarget { get; private set; }
        /// <summary>True when the head must be exactly at <see cref="HeadTarget"/> (the arc, the swing); else it swims there.</summary>
        public bool HeadExact { get; private set; }
        /// <summary>Speed the head swims at toward <see cref="HeadTarget"/> when not exact.</summary>
        public float HeadSpeed { get; private set; }
        /// <summary>The crossing (roadmap 0ac): the straight line her head runs along, from off-screen on one side to
        /// off-screen on the other, at <see cref="SerpentConfig.crossAbove"/> over the top of the golem's platform.</summary>
        public Vector2 CrossFrom { get; private set; }
        /// <summary>See <see cref="CrossFrom"/>.</summary>
        public Vector2 CrossTo { get; private set; }
        /// <summary>The top of the platform the crossing is aimed at.</summary>
        public float CrossTop { get; private set; }
        /// <summary>The way she crosses (+1 left to right, -1 right to left).</summary>
        public int CrossDir => CrossTo.x >= CrossFrom.x ? 1 : -1;
        /// <summary>Where, under the water, she comes back after the crossing to rest at the golem's ledge (the view puts
        /// the head and the body there at once: both ends of the line are off-screen).</summary>
        public Vector2 CrossResume { get; private set; }
        /// <summary>Seconds the crossing takes, end to end.</summary>
        public float CrossTime => Mathf.Abs(CrossTo.x - CrossFrom.x) / Mathf.Max(1f, c.crossSpeed);
        /// <summary>True if a golem whose feet are at <paramref name="feet"/> can be touched by the crossing now: not when
        /// it has dropped <see cref="SerpentConfig.crossSafeBelow"/> under the platform's top (or stands on a lower ledge).</summary>
        public bool CrossCanTouch(Vector2 feet) => State == SerpentState.CrossActive && CrossReaches(feet);
        /// <summary>See <see cref="CrossCanTouch"/>, whatever the state: the feet are not under the platform.</summary>
        public bool CrossReaches(Vector2 feet) => feet.y >= CrossTop - c.crossSafeBelow;
        /// <summary>Radius the head keeps from rock when it moves (the body follows its path, so the body does too).</summary>
        public float HeadClearance => c.headSize * 0.42f;
        /// <summary>The rise out of the water before the sweep and the spit (audit row 12: a curve, not a column): it
        /// surfaces <see cref="RiseFrom"/>, bends through <see cref="RiseVia"/> and ends reared at <see cref="RiseTo"/>.</summary>
        public Vector2 RiseFrom { get; private set; }
        /// <summary>See <see cref="RiseFrom"/>.</summary>
        public Vector2 RiseVia { get; private set; }
        /// <summary>See <see cref="RiseFrom"/>.</summary>
        public Vector2 RiseTo { get; private set; }
        /// <summary>The spit: where the head snaps forward to when it spits (the tell holds it drawn back at <see cref="RiseTo"/>).</summary>
        public Vector2 SpitAt { get; private set; }
        /// <summary>Where the golem stood when the volley began: the shards land around it.</summary>
        public Vector2 SpitCenter { get; private set; }
        /// <summary>Landing point of shard <paramref name="i"/> of a volley of <paramref name="n"/>.</summary>
        public Vector2 SpitTarget(int i, int n) => new(SpitCenter.x + (i - (n - 1) * 0.5f) * c.spitSpread, SpitCenter.y);
        /// <summary>Shards in the current volley.</summary>
        public int SpitCount => Phase2 ? c.phase2SpitCount : c.spitCount;
        float riseStart, riseTime;
        /// <summary>The sweep: the ledge's top and the swing's start and end x.</summary>
        public float SweepTop { get; private set; }
        /// <summary>See <see cref="SweepTop"/>.</summary>
        public float SweepFromX { get; private set; }
        /// <summary>See <see cref="SweepTop"/>.</summary>
        public float SweepToX { get; private set; }
        /// <summary>The sweep's telegraph (roadmap 0t): where the head hugs the far edge of the ledge, low, facing across it.</summary>
        public Vector2 SweepHug => new(SweepFromX + sweepSide * c.sweepHugOut, SweepTop + c.sweepHug);
        /// <summary>The sweep's telegraph: where the tail comes out of the water (on the surface) to coil up, on the other
        /// side of the ledge from the head (behind the head, farther out, when that side is a bank).</summary>
        public Vector2 TailCoilAt { get; private set; }
        /// <summary>The way the coiled tail curls (toward the ledge).</summary>
        public int TailCoilSide { get; private set; }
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

        /// <summary>True while the head can be knocked down: the whole crossing (developer 2026-12-07: wait for her and
        /// punch her head as it passes).</summary>
        public bool Airborne(Vector2 head) => State == SerpentState.CrossActive;

        /// <summary>True once the crossing head comes within <see cref="SerpentConfig.crossCueReach"/> of the golem (the
        /// "hit me" flash, CrystalSerpent).</summary>
        public bool HeadCue(Vector2 head, Vector2 feet) => State == SerpentState.CrossActive && Mathf.Abs(head.x - feet.x) <= c.crossCueReach
            && (head.x - feet.x) * CrossDir <= 0.5f;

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
                    // under a bank it swims deeper, so its crest never scrapes the rock overhead
                    float depth = c.swimDepth + (x < arena.OpenMinX + 0.8f || x > arena.OpenMaxX - 0.8f ? 1.1f : 0f);
                    HeadTarget = new Vector2(x, arena.Surface - depth + c.swimBob * Mathf.Sin(swimT * c.swimBobRate));
                    HeadSpeed = c.swimSpeed;
                    nextAttack -= dt;
                    if (nextAttack <= 0f)
                    {
                        // never an attack at an empty spot (roadmap 0m): with none that reaches the golem, look again soon
                        if (Choose(feet, head) is SerpentAttack a) Begin(a, head, feet);
                        else nextAttack = 0.25f;
                    }
                    break;
                }
                case SerpentState.CrossTelegraph:
                {
                    // she leaves the screen (roadmap 0ac): under the water to the side she will come from, out of sight,
                    // then up to the start of the line; the flash runs across meanwhile (CrystalSerpent)
                    float hx = Mathf.Clamp(CrossFrom.x, arena.MinX + 1f, arena.MaxX - 1f);
                    var hide = new Vector2(hx, arena.Surface - 2.2f);
                    HeadTarget = Mathf.Abs(head.x - hx) > 1.2f || head.y > arena.Surface - 1.5f ? hide : new Vector2(hx, arena.Surface - 2.4f);
                    HeadSpeed = c.rushSpeed * 1.8f;
                    if (StateTime >= tel) { Enter(SerpentState.CrossActive); HeadTarget = CrossFrom; HeadExact = true; }
                    break;
                }
                case SerpentState.CrossActive:
                {
                    // straight across at the platform's height, head first, the body following along the same line
                    float t = StateTime / Mathf.Max(0.05f, CrossTime);
                    HeadExact = true;
                    HeadTarget = Vector2.Lerp(CrossFrom, CrossTo, Mathf.Min(1f, t));
                    if (t >= 1f)
                    {
                        // off the far side: she comes back under the golem's ledge and rests at its edge
                        RestAt = RestNear(feet.x + CrossDir * 2f, feet);
                        int o = RestAt.x >= feet.x ? 1 : -1;
                        CrossResume = new Vector2(arena.ClampOpen(RestAt.x + o * 2.5f, 0.6f), arena.Surface - 2.2f);
                        HeadTarget = CrossResume;
                        Enter(SerpentState.Rest);
                    }
                    break;
                }
                case SerpentState.SweepTelegraph:
                    Rise();
                    if (StateTime >= tel) Enter(SerpentState.SweepActive);
                    break;
                case SerpentState.SweepActive:
                {
                    float t = StateTime / Mathf.Max(0.05f, c.sweepTime);
                    HeadExact = true;
                    var from = SweepHug; // from hugging the edge (roadmap 0t): a short lift, then the low swing across
                    var low = new Vector2(SweepFromX + sweepSide * 0.4f, SweepTop + c.sweepHeight);
                    var end = new Vector2(SweepToX, SweepTop + c.sweepHeight);
                    // a short drop from the reared pose onto the ledge (first fifth), then the low swing across it
                    HeadTarget = t < 0.2f ? Vector2.Lerp(from, low, SerpentPaths.Ease(t / 0.2f)) : Vector2.Lerp(low, end, SerpentPaths.Ease((t - 0.2f) / 0.8f));
                    if (t >= 1f) { RestAt = new Vector2(SweepToX, SweepTop + c.restAbove * 0.6f); Enter(SerpentState.Rest); }
                    break;
                }
                case SerpentState.SpitTelegraph:
                {
                    // she rises into a pose drawn back from the hero (RiseTo; the throat swells meanwhile, CrystalSerpent);
                    // the spit then snaps forward to SpitAt
                    Rise();
                    if (StateTime >= tel) { shardsOut = 0; HeadTarget = SpitAt; SpitCenter = feet; Enter(SerpentState.SpitActive); }
                    break;
                }
                case SerpentState.SpitActive:
                {
                    HeadTarget = SpitAt;
                    int n = Phase2 ? c.phase2SpitCount : c.spitCount;
                    while (shardsOut < n && StateTime >= shardsOut * c.spitInterval)
                    {
                        // a fixed volley around where the golem stood when she spat (roadmap 0w): step between the shards
                        Spit?.Invoke(SpitTarget(shardsOut, n));
                        shardsOut++;
                    }
                    if (shardsOut >= n && StateTime >= n * c.spitInterval + 0.15f)
                    {
                        RestAt = RestNear(HeadTarget.x, feet);
                        Enter(SerpentState.Rest);
                    }
                    break;
                }
                case SerpentState.LungeTelegraph:
                    // lines up beside the golem, eyes lit, and creeps toward it (the V-wake advances over her)
                    HeadTarget = LungeFrom + LungeDir * (c.lungeCreep * SerpentPaths.Ease(TelegraphProgress)); HeadSpeed = c.rushSpeed * 1.4f;
                    if (StateTime >= tel) Enter(SerpentState.LungeActive);
                    break;
                case SerpentState.LungeActive:
                {
                    float t = StateTime / Mathf.Max(0.05f, c.lungeTime);
                    HeadExact = true;
                    HeadTarget = Vector2.Lerp(LungeFrom + LungeDir * c.lungeCreep, LungeTo, SerpentPaths.Ease(t));
                    if (t >= 1f) { RestAt = LungeTo; Enter(SerpentState.Rest); }
                    break;
                }
                case SerpentState.Rest:
                    HeadTarget = RestAt; HeadSpeed = c.rushSpeed * 0.8f;
                    if (StateTime >= c.restTime) Enter(SerpentState.Retreat);
                    break;
                case SerpentState.Retreat:
                {
                    // off a lip she fell on: first out over the edge (never down through the rock), then under
                    if (retreatFromLip && StateTime < c.retreatTime * 0.45f)
                        HeadTarget = new Vector2(KnockEdge.x + KnockSide * 1.4f, KnockEdge.y + 0.7f);
                    else
                    {
                        // back under in a short dive away from the ledge: a little up, over and down (an arc, never a
                        // straight drop that leaves the body standing as a column)
                        var down = new Vector2(arena.ClampOpen(retreatFrom.x + retreatOut * 2.6f, 0.5f), arena.Surface - 1.6f);
                        if (retreatOut == 0)
                        {
                            retreatFrom = head; retreatOut = OutFromLedge(head, feet); retreatT0 = StateTime;
                            down = new Vector2(arena.ClampOpen(retreatFrom.x + retreatOut * 2.6f, 0.5f), arena.Surface - 1.6f);
                            // high enough to clear the ledge it lay on (from a bank's top: up and over its edge)
                            for (retreatApex = 0.9f; retreatApex < 5f; retreatApex += 0.3f)
                            {
                                bool clear = true;
                                for (int i = 1; i <= 40 && clear; i++)
                                {
                                    var q = SerpentPaths.Arc(retreatFrom, down, retreatApex, i / 40f);
                                    if (Vector2.Distance(q, retreatFrom) > 0.5f && arena.Blocked(q, HeadClearance * 0.7f)) clear = false;
                                }
                                if (clear) break;
                            }
                        }
                        float u = Mathf.Clamp01((StateTime - retreatT0) / Mathf.Max(0.05f, (c.retreatTime - retreatT0) * 0.85f));
                        HeadTarget = SerpentPaths.Arc(retreatFrom, down, retreatApex, u * u * (3f - 2f * u) * 0.85f + 0.15f);
                        HeadSpeed = c.rushSpeed * 1.5f;
                    }
                    if (StateTime >= c.retreatTime)
                    {
                        retreatFromLip = false; retreatOut = 0;
                        Enter(SerpentState.Swim);
                        nextAttack = c.attackGap * (Phase2 ? c.phase2GapMult : 1f);
                    }
                    break;
                }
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
            // never straight through an islet or a bank: round the corner of the rock in the way
            if (!HeadExact && State is not (SerpentState.Dormant or SerpentState.Defeated))
                HeadTarget = arena.Steer(head, HeadTarget, HeadClearance);
        }

        // Which way is open water from a head at rest: away from the ledge it lies on or beside, else away from the hero.
        int OutFromLedge(Vector2 head, Vector2 feet)
        {
            foreach (var l in arena.Ledges)
                if (head.x > l.X0 - 2.5f && head.x < l.X1 + 2.5f && Mathf.Abs(head.y - l.Top) < 2.5f)
                {
                    int o = head.x < (l.X0 + l.X1) * 0.5f ? -1 : 1;
                    if (arena.EdgeFacesWater(l, o)) return o;
                    if (arena.EdgeFacesWater(l, -o)) return -o;
                }
            return head.x >= feet.x ? 1 : -1;
        }

        /// <summary>Where the body lies while the head rests (from the head back): after the sweep, along the ledge it
        /// swept, over the edge it came from and down into the water; after the crossing or the spit, a hook from the head
        /// resting beside the edge, out and down into the water away from the ledge. Never through rock.</summary>
        public List<Vector2> RestPath()
        {
            float under = arena.Surface - 1.1f;
            if (lastAttack == SerpentAttack.Sweep)
            {
                int o = sweepSide; float ex = SweepFromX, top = SweepTop;
                return new List<Vector2>
                {
                    RestAt, new(ex - o * 0.6f, top + 0.5f), new(ex + o * 0.5f, top + 0.45f), new(ex + o * 1.2f, top - 0.9f),
                    new(ex + o * 1.6f, Mathf.Min(top - 2f, arena.Surface + 0.2f)), new(ex + o * 2.6f, under), new(ex + o * 9f, under - 0.4f),
                };
            }
            if (lastAttack == SerpentAttack.Lunge)
            {
                // under the water: the body straight back along the dart
                var back = (LungeFrom - LungeTo).normalized;
                if (back.sqrMagnitude < 0.01f) back = Vector2.left;
                return new List<Vector2> { RestAt, RestAt + back * 2f, RestAt + back * 5f, RestAt + back * 9f + Vector2.up * 0.5f };
            }
            int s = OutFromLedge(RestAt, RestAt + Vector2.left);
            return new List<Vector2>
            {
                RestAt, new(RestAt.x + s * 0.7f, RestAt.y - 0.9f), new(RestAt.x + s * 1.5f, arena.Surface + 0.1f),
                new(RestAt.x + s * 2.8f, under), new(RestAt.x + s * 9f, under - 0.4f),
            };
        }

        // The rise of the sweep and the spit: first under the water to where it will surface (away from the hero, in
        // clear water), then up along the curve, fast, the head arriving reared with the body bent behind it.
        void Rise()
        {
            float u = riseTime > 0f ? Mathf.Clamp01((StateTime - riseStart) / riseTime) : 1f;
            HeadTarget = u <= 0f ? RiseFrom : SerpentPaths.Bezier(RiseFrom, RiseVia, RiseTo, u * (2f - u)); // bursts up, slows into the reared pose
            HeadSpeed = u <= 0f ? c.rushSpeed * 1.4f : c.rushSpeed * 2.6f;
        }

        // Plans the rise to `to`, surfacing on `outSide` (away from the hero) in clear water.
        void PlanRise(Vector2 head, Vector2 to, int outSide)
        {
            float r = HeadClearance;
            float d = 3f, x = to.x + outSide * d;
            // the column it rises through must be clear water: closer in, or the other side, if a ledge is there
            while (d > 0.6f && !arena.ColumnClear(to.x + outSide * d, r)) d -= 0.2f;
            if (!arena.ColumnClear(to.x + outSide * d, r))
            {
                for (d = 3f; d > 0.6f && !arena.ColumnClear(to.x - outSide * d, r); d -= 0.2f) { }
                if (arena.ColumnClear(to.x - outSide * d, r)) outSide = -outSide; else d = 0f;
            }
            x = to.x + outSide * d;
            RiseTo = to;
            RiseFrom = new Vector2(x + outSide * 0.6f, arena.Surface - 1.6f);
            RiseVia = new Vector2(x, to.y + 1.2f);
            float approach = Vector2.Distance(head, RiseFrom) / Mathf.Max(1f, c.rushSpeed * 1.4f);
            riseStart = Mathf.Min(approach, tel * 0.3f);
            riseTime = tel * 0.45f;
        }

        /// <summary>True when the golem's feet are under the water (on the lake floor, sinking).</summary>
        public bool HeroUnderwater(Vector2 feet) => feet.y < arena.Surface - c.underwaterBelow
            && feet.x > arena.MinX - 0.5f && feet.x < arena.MaxX + 0.5f;

        /// <summary>True if attack <paramref name="a"/> made now would reach a golem standing at <paramref name="feet"/>
        /// (roadmap 0m, 2026-12-07: she chooses by where the golem is, and never strikes an empty spot). The crossing needs
        /// the golem standing on a ledge (out of the water); the spit needs sky over it; the sweep, a ledge edge facing the water within
        /// its reach; the lunge, the golem under the water.</summary>
        public bool Reaches(SerpentAttack a, Vector2 feet, Vector2 head)
        {
            bool under = HeroUnderwater(feet);
            switch (a)
            {
                case SerpentAttack.Lunge: return under;
                case SerpentAttack.Spit: return !under && arena.SkyOver(feet);
                case SerpentAttack.Sweep:
                {
                    if (under) return false;
                    int i = SweepLedge(feet);
                    if (i < 0) return false;
                    PlanSweep(arena.Ledges[i], feet, out _, out float from, out float to, out _);
                    return feet.x >= Mathf.Min(from, to) - 0.6f && feet.x <= Mathf.Max(from, to) + 0.6f;
                }
                case SerpentAttack.Cross:
                    return !HeroInWater(feet) && arena.LedgeUnder(feet) >= 0;
            }
            return false;
        }

        /// <summary>The attacks open from here, only those that reach the golem where it stands (<see cref="Reaches"/>);
        /// never the same attack twice in a row when there is another.</summary>
        public List<SerpentAttack> Options(Vector2 feet) => Options(feet, HeadTarget);

        /// <summary>See <see cref="Options(Vector2)"/>, with the head at <paramref name="head"/>.</summary>
        public List<SerpentAttack> Options(Vector2 feet, Vector2 head)
        {
            var o = new List<SerpentAttack>();
            foreach (SerpentAttack a in new[] { SerpentAttack.Cross, SerpentAttack.Spit, SerpentAttack.Sweep, SerpentAttack.Lunge })
                if (Reaches(a, feet, head)) o.Add(a);
            if (hasLast && o.Count > 1) o.Remove(lastAttack);
            return o;
        }

        SerpentAttack? Choose(Vector2 feet, Vector2 head)
        {
            if (Forced is SerpentAttack f && Reaches(f, feet, head)) return f;
            var o = Options(feet, head);
            return o.Count == 0 ? null : o[rng.Next(o.Count)];
        }

        /// <summary>The crossing's line for a golem whose feet are at <paramref name="feet"/>, coming from side
        /// <paramref name="from"/> (-1 left, +1 right): across the whole screen (centred on the golem, held inside the
        /// arena), from <see cref="SerpentConfig.crossOffscreen"/> past one edge to as far past the other, at
        /// <see cref="SerpentConfig.crossAbove"/> over the top of the platform the golem stands on.</summary>
        public void PlanCross(Vector2 feet, int from, out Vector2 start, out Vector2 end, out float top)
        {
            int i = arena.LedgeUnder(feet);
            top = i >= 0 ? arena.Ledges[i].Top : feet.y;
            float half = c.crossScreenHalf, lo = arena.MinX - 1f + half, hi = arena.MaxX + 1f - half;
            float cam = lo <= hi ? Mathf.Clamp(feet.x, lo, hi) : (arena.MinX + arena.MaxX) * 0.5f;
            float y = top + c.crossAbove, reach = half + c.crossOffscreen;
            start = new Vector2(cam + from * reach, y);
            end = new Vector2(cam - from * (reach + c.BodyLength), y); // the tail too leaves the screen before she is gone
        }

        // The sweep over ledge l: from the water-facing edge farther from the hero (room to read it), across the ledge.
        void PlanSweep(SerpentLedge l, Vector2 feet, out int side, out float from, out float to, out float top)
        {
            bool left = arena.EdgeFacesWater(l, -1), right = arena.EdgeFacesWater(l, 1);
            side = left && right ? (feet.x - l.X0 > l.X1 - feet.x ? -1 : 1) : left ? -1 : 1;
            from = side < 0 ? l.X0 : l.X1;
            float reach = Mathf.Min(c.sweepReach, l.Width + 0.8f);
            to = from - side * reach;
            top = l.Top;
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
                case SerpentAttack.Cross:
                {
                    // she leaves the screen to one side (alternating; the first time, the side her head is on) and
                    // crosses it straight at the height of the golem's platform, fixed now (roadmap 0ac)
                    if (crossSide == 0) crossSide = head.x >= feet.x ? 1 : -1;
                    PlanCross(feet, crossSide, out var s0, out var s1, out float top);
                    CrossFrom = s0; CrossTo = s1; CrossTop = top;
                    crossSide = -crossSide;
                    Tel(c.crossTelegraph);
                    Enter(SerpentState.CrossTelegraph);
                    break;
                }
                case SerpentAttack.Sweep:
                {
                    PlanSweep(arena.Ledges[SweepLedge(feet)], feet, out sweepSide, out float sf, out float stx, out float stop);
                    SweepFromX = sf; SweepToX = stx; SweepTop = stop;
                    Tel(c.sweepTelegraph);
                    PlanRise(head, SweepHug, sweepSide);
                    PlanTail(arena.Ledges[SweepLedge(feet)]);
                    Enter(SerpentState.SweepTelegraph);
                    break;
                }
                case SerpentAttack.Lunge:
                {
                    // from the side the head is on (the other if a wall is too close), at the golem's chest, straight through
                    int dir = feet.x >= head.x ? 1 : -1;
                    float lo = arena.MinX + 0.8f, hi = arena.MaxX - 0.8f;
                    float y = Mathf.Min(feet.y + 1.1f, arena.Surface - 0.9f);
                    float fx = Mathf.Clamp(feet.x - dir * c.lungeSpan, lo, hi);
                    if (Mathf.Abs(fx - feet.x) < c.lungeSpan * 0.5f) { dir = -dir; fx = Mathf.Clamp(feet.x - dir * c.lungeSpan, lo, hi); }
                    LungeFrom = new Vector2(fx, y);
                    LungeTo = new Vector2(Mathf.Clamp(feet.x + dir * c.lungeThrough, lo, hi), y);
                    Tel(c.lungeTelegraph);
                    Enter(SerpentState.LungeTelegraph);
                    break;
                }
                case SerpentAttack.Spit:
                {
                    // rears up out of open water at a distance, on the side the head is on if there is room
                    int side = head.x >= feet.x ? 1 : -1;
                    float x = SpitX(feet.x, side);
                    SpitAt = new Vector2(x, Mathf.Max(arena.Surface + c.spitRise, feet.y + c.spitAboveHero)); // above the hero's ledge: a clear line to spit along
                    HeadTarget = SpitAt;
                    Tel(c.spitTelegraph);
                    // the tell (roadmap 0t): reared high and drawn back from the hero; the curve of the rise is planned to it
                    float away = x >= feet.x ? 1f : -1f;
                    PlanRise(head, SpitAt + new Vector2(away * c.spitRear, 0.4f), side);
                    Enter(SerpentState.SpitTelegraph);
                    break;
                }
            }
        }

        // The coiled tail of the sweep's telegraph: out of the water past the ledge's other edge (it reads as her body
        // passing under the ledge), or, at a bank, behind the head and farther out.
        void PlanTail(SerpentLedge l)
        {
            int other = -sweepSide;
            float r = HeadClearance * 0.6f;
            if (arena.EdgeFacesWater(l, other))
            {
                float edge = other < 0 ? l.X0 : l.X1;
                TailCoilAt = new Vector2(arena.ClearX(edge + other * c.tailCoilOut, r, other), arena.Surface);
                TailCoilSide = sweepSide;
            }
            else
            {
                TailCoilAt = new Vector2(arena.ClearX(SweepFromX + sweepSide * (c.sweepHugOut + 3.2f), r, sweepSide), arena.Surface);
                TailCoilSide = -sweepSide;
            }
        }

        /// <summary>Where the head rests after an attack ending near <paramref name="x"/>: just outside a water edge of
        /// the golem's ledge when one is within <see cref="SerpentConfig.restHeroLedgeReach"/>, else the nearest edge.</summary>
        public Vector2 RestNear(float x, Vector2 feet)
        {
            int i = arena.LedgeUnder(feet);
            if (i >= 0)
            {
                var l = arena.Ledges[i]; float best = float.MaxValue; Vector2 at = default;
                foreach (int side in new[] { -1, 1 })
                {
                    if (!arena.EdgeFacesWater(l, side)) continue;
                    float ex = side < 0 ? l.X0 : l.X1, d = Mathf.Abs(ex - x);
                    if (d <= c.restHeroLedgeReach && d < best) { best = d; at = new Vector2(ex + side * c.restOut, l.Top + c.restAbove); }
                }
                if (best < float.MaxValue) return at;
            }
            return arena.RestPoint(x, c.restAbove, c.restOut);
        }

        /// <summary>Multiplier of a blow on her head by a golem whose feet are at <paramref name="feet"/>: from the lake
        /// (swimming) <see cref="SerpentConfig.waterPunchMult"/>, else 1 (roadmap 0w: the water is hers).</summary>
        public float PunchMult(Vector2 feet) => HeroInWater(feet) ? c.waterPunchMult : 1f;

        /// <summary>True when the golem is in the lake (swimming at the surface or under it).</summary>
        public bool HeroInWater(Vector2 feet) => feet.y < arena.Surface - 0.4f && feet.x > arena.MinX - 0.5f && feet.x < arena.MaxX + 0.5f;

        float SpitX(float px, int side)
        {
            // roadmap 0w: between the steps the open water is 2-3 m wide, so a tighter margin is tried after the wide one
            foreach (float m in new[] { 1.2f, 0.6f })
                foreach (int s in new[] { side, -side })
                    for (float d = c.spitMinDistance; d <= c.spitMaxDistance; d += 0.25f)
                        if (arena.ClearAbove(px + s * d, m)) return px + s * d;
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
                    if (T >= c.isletWarn) { Phase = IsletPhase.Falling; T = 0f; arena?.RemoveRock(islets[Target]); }
                    break;
                case IsletPhase.Falling:
                    if (T >= c.isletFall) { Phase = IsletPhase.Gone; T = 0f; }
                    break;
            }
            return false;
        }
    }
}
