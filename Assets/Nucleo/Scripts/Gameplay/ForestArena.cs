using System;
using System.Collections.Generic;
using UnityEngine;

// B10's own mechanic (design/combate/jefes-mecanicas.md, "B10"): from phase 1 on, living mushrooms sprout at fixed
// spots of the arena (telegraph: a ground bulge and spores; never under the hero or inside the doe). They bounce the
// golem like the 'm' mushrooms even before SETAS; a punch from above after a bounce staggers her briefly. Numbers in
// ForestGuardianConfig (guardian-bosque.json). Pure rules, no scene access (ForestArenaTests); the view is ForestGuardian.cs.

namespace Nucleo.Gameplay
{
    /// <summary>Life of an arena mushroom: Hidden → Warning (bulge, spores) → Waiting (spot taken) → Growing → Grown →
    /// Wilting (she is beaten) → Gone.</summary>
    public enum SetaPhase { Hidden, Warning, Waiting, Growing, Grown, Wilting, Gone }

    /// <summary>One arena mushroom spot.</summary>
    public sealed class SetaSpot
    {
        /// <summary>Room x of its centre.</summary>
        public float x;
        /// <summary>Seconds in the current phase (Hidden: negative until its turn).</summary>
        public float t;
        /// <summary>Where it is in its life.</summary>
        public SetaPhase phase;
        /// <summary>True while it bounces the golem.</summary>
        public bool Bounces => phase == SetaPhase.Grown;
    }

    /// <summary>The B10 arena rules: the mushrooms' sprouting and the stagger from above.</summary>
    public sealed class ForestArena
    {
        readonly ForestGuardianConfig cfg;
        readonly List<SetaSpot> spots = new();
        bool started, wilting;
        float staggerReadyAt = float.NegativeInfinity, clock;
        bool airFromSeta, staggerUsed, landedThisFlight;

        /// <summary>The mushroom spots, in the order of the config.</summary>
        public IReadOnlyList<SetaSpot> Spots => spots;

        /// <summary>The arena of a doe tuned by <paramref name="config"/>.</summary>
        public ForestArena(ForestGuardianConfig config)
        {
            cfg = config ?? new ForestGuardianConfig();
            if (cfg.setaSpots != null) foreach (float x in cfg.setaSpots) spots.Add(new SetaSpot { x = x, phase = SetaPhase.Hidden });
        }

        /// <summary>Half the cleared width of a spot (cap half width + margin).</summary>
        public float ClearHalf => cfg.setaWidth * 0.5f + cfg.setaClear;

        /// <summary>
        /// Advances the mushrooms. They start sprouting the first time <paramref name="phase"/> reaches
        /// <c>setaFromPhase</c>. <paramref name="taken"/>(x0, x1) tells whether the hero or the doe is within that x range
        /// (a mushroom never grows under either: it waits). <paramref name="defeated"/>: they wilt.
        /// </summary>
        public void Tick(float dt, int phase, Func<float, float, bool> taken, bool defeated)
        {
            clock += dt;
            if (defeated && !wilting)
            {
                wilting = true;
                foreach (var s in spots)
                {
                    if (s.phase == SetaPhase.Hidden || s.phase == SetaPhase.Gone) s.phase = SetaPhase.Gone;
                    else { s.phase = SetaPhase.Wilting; s.t = 0f; }
                }
            }
            if (!started && !wilting && phase >= cfg.setaFromPhase)
            {
                started = true;
                for (int i = 0; i < spots.Count; i++) spots[i].t = -i * cfg.setaStagger;
            }
            foreach (var s in spots)
            {
                if (s.phase == SetaPhase.Gone || (s.phase == SetaPhase.Hidden && !started)) continue;
                s.t += dt;
                switch (s.phase)
                {
                    case SetaPhase.Hidden:
                        if (s.t >= 0f) { s.phase = SetaPhase.Warning; s.t = 0f; }
                        break;
                    case SetaPhase.Warning:
                    case SetaPhase.Waiting:
                        if (s.phase == SetaPhase.Warning && s.t < cfg.setaWarn) break;
                        bool busy = taken != null && taken(s.x - ClearHalf, s.x + ClearHalf);
                        if (busy) { if (s.phase != SetaPhase.Waiting) { s.phase = SetaPhase.Waiting; s.t = 0f; } }
                        else { s.phase = SetaPhase.Growing; s.t = 0f; }
                        break;
                    case SetaPhase.Growing:
                        if (s.t >= cfg.setaGrow) { s.phase = SetaPhase.Grown; s.t = 0f; }
                        break;
                    case SetaPhase.Wilting:
                        if (s.t >= cfg.setaWilt) s.phase = SetaPhase.Gone;
                        break;
                }
            }
        }

        /// <summary>0..1 how grown a mushroom is (0 hidden or warning, 1 grown; shrinks while wilting).</summary>
        public float GrowK(SetaSpot s) => s.phase switch
        {
            SetaPhase.Growing => cfg.setaGrow <= 0f ? 1f : Mathf.Clamp01(s.t / cfg.setaGrow),
            SetaPhase.Grown => 1f,
            SetaPhase.Wilting => cfg.setaWilt <= 0f ? 0f : 1f - Mathf.Clamp01(s.t / cfg.setaWilt),
            _ => 0f,
        };

        /// <summary>0..1 how far the ground bulge has risen (the telegraph; full while waiting or growing).</summary>
        public float BulgeK(SetaSpot s) => s.phase switch
        {
            SetaPhase.Warning => cfg.setaWarn <= 0f ? 1f : Mathf.Clamp01(s.t / cfg.setaWarn),
            SetaPhase.Waiting => 1f,
            SetaPhase.Growing => 1f - Mathf.Clamp01(s.t / Mathf.Max(0.01f, cfg.setaGrow)),
            _ => 0f,
        };

        /// <summary>
        /// True if a grown mushroom at <paramref name="s"/> launches feet at (<paramref name="feetX"/> ± <paramref name="halfWidth"/>,
        /// <paramref name="feetY"/>) over a floor at <paramref name="floorY"/>: the body overlaps the cap and the feet are
        /// between the floor and just above the cap top (the 'm' mushroom's rule).
        /// </summary>
        public bool Launches(SetaSpot s, float feetX, float halfWidth, float feetY, float floorY)
        {
            if (!s.Bounces) return false;
            float h = cfg.setaWidth * 0.5f;
            if (feetX + halfWidth <= s.x - h || feetX - halfWidth >= s.x + h) return false;
            return feetY >= floorY - 0.3f && feetY <= floorY + cfg.setaHeight + 0.3f;
        }

        // ------------------------------------------------------------------ stagger from above
        /// <summary>The golem was launched by an arena mushroom: the next punch in this flight may stagger her.</summary>
        public void NoteBounce() { airFromSeta = true; staggerUsed = false; landedThisFlight = false; }

        /// <summary>
        /// True once per flight if the golem, in the air after a mushroom bounce and falling (<paramref name="vy"/> &lt; 0),
        /// comes down on her back: its feet (x ± <paramref name="halfWidth"/>) over her body [<paramref name="x0"/>,
        /// <paramref name="x1"/>] and within <c>landBand</c> under her top. The view treats it as a hit from above and
        /// hops the golem off.
        /// </summary>
        public bool LandsOnHer(float feetX, float halfWidth, float feetY, float vy, float x0, float x1, float top)
        {
            if (!airFromSeta || landedThisFlight || vy >= 0f) return false;
            if (feetX + halfWidth <= x0 || feetX - halfWidth >= x1) return false;
            if (feetY > top + 0.1f || feetY < top - cfg.landBand) return false;
            landedThisFlight = true;
            return true;
        }

        /// <summary>The golem is on the ground again: the flight is over.</summary>
        public void NoteGrounded() => airFromSeta = false;

        /// <summary>True while the golem is in the air after a mushroom bounce.</summary>
        public bool AirFromSeta => airFromSeta;

        /// <summary>
        /// A punch landed on her. True (and the cooldown starts) if it staggers: in the air after a mushroom bounce, the
        /// first hit of that flight, feet at or above her body's centre less <c>staggerAboveMargin</c>,
        /// she can be interrupted (<paramref name="interruptible"/>: on the floor, not leaping) and the cooldown is over.
        /// </summary>
        public bool TryStagger(float feetY, float bodyCenterY, bool interruptible)
        {
            if (!airFromSeta || staggerUsed || !interruptible || feetY < bodyCenterY - cfg.staggerAboveMargin || clock < staggerReadyAt) return false;
            staggerUsed = true;
            staggerReadyAt = clock + cfg.staggerCooldown;
            return true;
        }
    }
}
