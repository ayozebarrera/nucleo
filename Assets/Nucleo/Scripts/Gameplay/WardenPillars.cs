using System;
using System.Collections.Generic;
using UnityEngine;

// R9's own mechanic (design/combate/jefes-mecanicas.md, "R9, El Último Centinela"): in phase 2 the rune pillars grind up
// out of the floor and are platforms. Each one is a tall column (its top above the Centinela's head) with the broken stump
// of a second column against it and a drum beyond (the steps, toward the middle of the arena): floor → drum → stump →
// column top, three ordinary jumps; from the top the hero drops onto his head, and landing on it (falling or with the
// Pisotón) stuns him. He answers a hero who camps on a column, or hides behind one, by cracking it
// with his shield: it crumbles and grinds up again later. Pure data and rules, no scene access (WardenPillarTests).

namespace Nucleo.Gameplay
{
    /// <summary>What one pillar is doing.</summary>
    public enum WardenPillarPhase
    {
        /// <summary>Under the floor (before phase 2, or crumbled and waiting to reform).</summary>
        Down,
        /// <summary>Due to rise, but the hero or the Centinela stands on its spot.</summary>
        Waiting,
        /// <summary>The floor cracks and spurts dust where it will rise (the tell; not solid yet).</summary>
        Warn,
        /// <summary>Grinding up out of the floor (solid at its current height).</summary>
        Rising,
        /// <summary>Up: a platform.</summary>
        Standing,
        /// <summary>Struck by his shield: cracks race up it (still solid).</summary>
        Cracking,
        /// <summary>Breaking apart: not solid.</summary>
        Crumbling,
    }

    /// <summary>One phase-2 pillar: a column of <c>pillarWidth</c> × <c>pillarHeight</c> at <see cref="X"/>, a stump of
    /// <c>ledgeWidth</c> × <c>ledgeHeight</c> against it on <see cref="StepSide"/> and a drum of <c>stepWidth</c> ×
    /// <c>stepHeight</c> beyond the stump.</summary>
    public sealed class WardenPillar
    {
        /// <summary>Centre of the column (m).</summary>
        public float X { get; }
        /// <summary>+1: the stump and the drum stand right of the column; -1: left.</summary>
        public int StepSide { get; }
        /// <summary>Current phase.</summary>
        public WardenPillarPhase Phase { get; private set; } = WardenPillarPhase.Down;
        /// <summary>Seconds in the current phase.</summary>
        public float T { get; private set; }
        /// <summary>Seconds left before a Down pillar is due again (only while <see cref="Scheduled"/>).</summary>
        public float DueIn { get; private set; }
        /// <summary>True while a Down pillar waits to rise.</summary>
        public bool Scheduled { get; private set; }
        /// <summary>Times it has risen (the first is the phase change, later ones are reforms).</summary>
        public int Rises { get; private set; }

        internal WardenPillar(float x, int stepSide) { X = x; StepSide = stepSide >= 0 ? 1 : -1; }

        /// <summary>True while the hero can stand on it (and while it blocks the Centinela and his beam).</summary>
        public bool Solid => Phase is WardenPillarPhase.Rising or WardenPillarPhase.Standing or WardenPillarPhase.Cracking;

        internal void Schedule(float delay) { if (Phase == WardenPillarPhase.Down) { DueIn = Mathf.Max(0f, delay); Scheduled = true; } }
        internal void Enter(WardenPillarPhase p) { Phase = p; T = 0f; if (p == WardenPillarPhase.Rising) Rises++; }
        internal void Advance(float dt) { T += dt; if (Scheduled) DueIn -= dt; }
        internal void Unschedule() { Scheduled = false; DueIn = 0f; }
    }

    /// <summary>
    /// The phase-2 pillars (pure). Transitions of each pillar (explicit):
    /// <code>
    /// Down      → Waiting   (Rise() at the phase change, after its stagger; or pillarReform after crumbling)
    /// Waiting   → Warn      (its spot is clear of the hero and the Centinela)
    /// Warn      → Rising    (pillarRiseWarn over and the spot still clear) | Waiting (someone stepped on it)
    /// Rising    → Standing  (pillarRise over)
    /// Rising / Standing → Cracking (Crack(): his shield strike)
    /// Cracking  → Crumbling (pillarCrackWarn over)
    /// Crumbling → Down      (pillarCrumble over; due again after pillarReform)
    /// any       → Down      (Clear(): defeat)
    /// </code>
    /// </summary>
    public sealed class WardenPillarSet
    {
        readonly WardenConfig c;
        readonly List<WardenPillar> pillars = new();

        /// <summary>The pillars, left to right.</summary>
        public IReadOnlyList<WardenPillar> Pillars => pillars;
        /// <summary>Height of the floor they stand on (room metres; 0 in the brain's own space).</summary>
        public float FloorY { get; set; }

        /// <summary>A pillar at every x of <paramref name="xs"/>; each drum faces the middle of
        /// [<paramref name="arenaMin"/>, <paramref name="arenaMax"/>].</summary>
        public WardenPillarSet(WardenConfig config, float[] xs, float arenaMin, float arenaMax)
        {
            c = config ?? new WardenConfig();
            float mid = (arenaMin + arenaMax) * 0.5f;
            var sorted = (float[])(xs ?? Array.Empty<float>()).Clone();
            Array.Sort(sorted);
            foreach (float x in sorted) pillars.Add(new WardenPillar(x, x <= mid ? 1 : -1));
        }

        /// <summary>Number of pillars.</summary>
        public int Count => pillars.Count;

        /// <summary>The phase change: every pillar is due, one after another <c>pillarRiseStagger</c> apart.</summary>
        public void Rise()
        {
            for (int i = 0; i < pillars.Count; i++) pillars[i].Schedule(i * c.pillarRiseStagger);
        }

        // ------------------------------------------------------------------ geometry
        /// <summary>Rise progress in [0, 1] (0 below the floor, 1 up).</summary>
        public float Rise01(int i)
        {
            var p = pillars[i];
            return p.Phase switch
            {
                WardenPillarPhase.Rising => WardenRules.GrindRise(p.T / Mathf.Max(0.01f, c.pillarRise), c.pillarRiseJolts, c.pillarRiseCatch),
                WardenPillarPhase.Standing or WardenPillarPhase.Cracking or WardenPillarPhase.Crumbling => 1f,
                _ => 0f,
            };
        }

        /// <summary>The column's box (room metres) at its current height.</summary>
        public Rect Column(int i)
        {
            var p = pillars[i];
            float h = c.pillarHeight * Rise01(i);
            return new Rect(p.X - c.pillarWidth * 0.5f, FloorY, c.pillarWidth, h);
        }

        /// <summary>The stump's box (room metres) at its current height: against the column on its step side.</summary>
        public Rect Ledge(int i)
        {
            var p = pillars[i];
            float h = c.ledgeHeight * Rise01(i);
            float x0 = p.StepSide > 0 ? p.X + c.pillarWidth * 0.5f : p.X - c.pillarWidth * 0.5f - c.ledgeWidth;
            return new Rect(x0, FloorY, c.ledgeWidth, h);
        }

        /// <summary>The drum's box (room metres) at its current height: beyond the stump.</summary>
        public Rect Step(int i)
        {
            var p = pillars[i];
            float h = c.stepHeight * Rise01(i);
            float inner = c.pillarWidth * 0.5f + c.ledgeWidth;
            float x0 = p.StepSide > 0 ? p.X + inner : p.X - inner - c.stepWidth;
            return new Rect(x0, FloorY, c.stepWidth, h);
        }

        /// <summary>Left and right edge of the whole pillar (column, stump and drum).</summary>
        public (float min, float max) Footprint(int i)
        {
            var p = pillars[i];
            float a = p.X - c.pillarWidth * 0.5f, b = p.X + c.pillarWidth * 0.5f;
            if (p.StepSide > 0) b += c.ledgeWidth + c.stepWidth; else a -= c.ledgeWidth + c.stepWidth;
            return (a, b);
        }

        /// <summary>True if the hero's feet (<paramref name="feetX"/>, <paramref name="feetY"/>, half width
        /// <paramref name="halfW"/>) stand on the top of column <paramref name="i"/>.</summary>
        public bool OnTop(int i, float feetX, float feetY, float halfW)
        {
            if (!pillars[i].Solid) return false;
            var r = Column(i);
            return Mathf.Abs(feetY - r.yMax) <= c.standTolerance && feetX + halfW * 0.5f > r.xMin && feetX - halfW * 0.5f < r.xMax;
        }

        /// <summary>The column the hero stands on, or -1.</summary>
        public int HeroOnTop(float feetX, float feetY, float halfW)
        {
            for (int i = 0; i < pillars.Count; i++) if (OnTop(i, feetX, feetY, halfW)) return i;
            return -1;
        }

        /// <summary>The solid pillar nearest to <paramref name="fromX"/> that stands strictly between him and the hero
        /// (the hero hides behind it), or -1.</summary>
        public int Between(float fromX, float heroX)
        {
            int best = -1; float bd = float.MaxValue;
            float lo = Mathf.Min(fromX, heroX), hi = Mathf.Max(fromX, heroX);
            for (int i = 0; i < pillars.Count; i++)
            {
                if (!pillars[i].Solid) continue;
                var (a, b) = Footprint(i);
                if (a <= lo || b >= hi) continue;
                float d = Mathf.Abs(pillars[i].X - fromX);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        /// <summary>The span [min, max] his feet may walk from <paramref name="x"/> with half body
        /// <paramref name="half"/> inside [<paramref name="lo"/>, <paramref name="hi"/>]: solid pillars are walls to him.</summary>
        public (float min, float max) FreeSpan(float x, float half, float lo, float hi)
        {
            for (int i = 0; i < pillars.Count; i++)
            {
                if (!pillars[i].Solid) continue;
                var (a, b) = Footprint(i);
                if (b - 0.01f <= x - half) lo = Mathf.Max(lo, b + half);
                else if (a + 0.01f >= x + half) hi = Mathf.Min(hi, a - half);
            }
            return (lo, Mathf.Max(lo, hi));
        }

        /// <summary><paramref name="x"/> moved off every solid pillar (a body of half width <paramref name="half"/>), to the
        /// nearer free side inside [<paramref name="lo"/>, <paramref name="hi"/>] (his leap never lands on a pillar).</summary>
        public float OffPillars(float x, float half, float lo, float hi)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                bool moved = false;
                for (int i = 0; i < pillars.Count; i++)
                {
                    if (!pillars[i].Solid && pillars[i].Phase != WardenPillarPhase.Warn && pillars[i].Phase != WardenPillarPhase.Waiting) continue;
                    var (a, b) = Footprint(i);
                    if (x + half <= a || x - half >= b) continue;
                    float left = a - half, right = b + half;
                    bool leftOk = left >= lo, rightOk = right <= hi;
                    x = leftOk && (!rightOk || x - left <= right - x) ? left : rightOk ? right : Mathf.Clamp(x, lo, hi);
                    moved = true;
                }
                if (!moved) break;
            }
            return x;
        }

        /// <summary>Where his beam stops going from <paramref name="x0"/> toward <paramref name="dir"/>: the face of the
        /// first solid pillar, or <paramref name="wall"/>.</summary>
        public float BeamEnd(float x0, int dir, float wall)
        {
            float end = wall;
            for (int i = 0; i < pillars.Count; i++)
            {
                if (!pillars[i].Solid) continue;
                var (a, b) = Footprint(i);
                if (dir > 0 && a >= x0 && a < end) end = a;
                if (dir < 0 && b <= x0 && b > end) end = b;
            }
            return end;
        }

        /// <summary>True if pillar <paramref name="i"/>'s spot (with <c>pillarClear</c> each side) is free of the hero's
        /// body [<paramref name="heroMin"/>, <paramref name="heroMax"/>] and of his body around <paramref name="bossX"/>.</summary>
        public bool Clear(int i, float heroMin, float heroMax, float bossX, float bossHalf)
        {
            var (a, b) = Footprint(i);
            a -= c.pillarClear; b += c.pillarClear;
            bool hero = heroMax > a && heroMin < b;
            bool boss = bossX + bossHalf > a && bossX - bossHalf < b;
            return !hero && !boss;
        }

        // ------------------------------------------------------------------ time
        /// <summary>Advances every pillar; the spots are checked against the hero's body and his.</summary>
        public void Tick(float dt, float heroMin, float heroMax, float bossX, float bossHalf)
        {
            for (int i = 0; i < pillars.Count; i++)
            {
                var p = pillars[i];
                p.Advance(dt);
                switch (p.Phase)
                {
                    case WardenPillarPhase.Down:
                        if (p.Scheduled && p.DueIn <= 0f) { p.Unschedule(); p.Enter(WardenPillarPhase.Waiting); goto case WardenPillarPhase.Waiting; }
                        break;
                    case WardenPillarPhase.Waiting:
                        if (Clear(i, heroMin, heroMax, bossX, bossHalf)) p.Enter(WardenPillarPhase.Warn);
                        break;
                    case WardenPillarPhase.Warn:
                        if (!Clear(i, heroMin, heroMax, bossX, bossHalf)) p.Enter(WardenPillarPhase.Waiting);
                        else if (p.T >= c.pillarRiseWarn) p.Enter(WardenPillarPhase.Rising);
                        break;
                    case WardenPillarPhase.Rising:
                        if (p.T >= c.pillarRise) p.Enter(WardenPillarPhase.Standing);
                        break;
                    case WardenPillarPhase.Cracking:
                        if (p.T >= c.pillarCrackWarn) p.Enter(WardenPillarPhase.Crumbling);
                        break;
                    case WardenPillarPhase.Crumbling:
                        if (p.T >= c.pillarCrumble) { p.Enter(WardenPillarPhase.Down); if (!cleared) p.Schedule(c.pillarReform); }
                        break;
                }
            }
        }

        /// <summary>His shield strikes pillar <paramref name="i"/>: it cracks (only a rising or standing one). Returns true
        /// if it did.</summary>
        public bool Crack(int i)
        {
            if (i < 0 || i >= pillars.Count) return false;
            var p = pillars[i];
            if (p.Phase is not (WardenPillarPhase.Rising or WardenPillarPhase.Standing)) return false;
            p.Enter(WardenPillarPhase.Cracking);
            return true;
        }

        /// <summary>Defeat: every pillar still up crumbles, none comes back.</summary>
        public void Clear()
        {
            foreach (var p in pillars)
            {
                p.Unschedule();
                if (p.Solid) p.Enter(WardenPillarPhase.Crumbling);
                else if (p.Phase != WardenPillarPhase.Crumbling) p.Enter(WardenPillarPhase.Down);
            }
            cleared = true;
        }

        bool cleared;
        /// <summary>True after <see cref="Clear"/> (crumbling pillars stay down).</summary>
        public bool Cleared => cleared;
    }
}
