using System;
using Nucleo.Gameplay;
using Nucleo.Movement;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>The boss-fight autopilot as an input source (-nucleoPilot combate; tools/qa/jefes.sh). It feeds
    /// <see cref="BossPilotBrain"/> with what the bosses report in <see cref="BossHazards"/> and turns its orders into
    /// the giant's input. QA only: never used in a normal game.</summary>
    public sealed class FightPilotInput : IGiantInputSource
    {
        readonly BossPilotBrain brain;
        readonly Func<Vector3> feet; readonly Func<bool> grounded; readonly Func<int> facing; readonly Func<float> bossX;
        bool jumpWas, parryWas;
        // A step it walks into (F6's basins are 1 m deep: the pilot walked into one and pushed against its wall for the
        // whole fight, never jumping): pushing on the ground without moving for a moment, it jumps, held, out of it.
        float stuckT, stepJumpT, stepDir, lastX = float.NaN;
        /// <summary>How far ahead (m, feet to the crystal) the pilot punches a crystal back.</summary>
        public float parryReach = 2.4f;

        /// <summary>From this copy on (1 = the first; 0 = never) the pilot meets La Sombra's copied embestida head-on with
        /// its own (the clash, jefes-mecanicas.md N2 rule 6) instead of leaving the line (-nucleoPilotChoque).</summary>
        public int clashFrom;
        /// <summary>Gap (m) between the golem and the lunge's front at which the pilot rams into it.</summary>
        public float clashGap = 3f;
        /// <summary>Trailer captures (-nucleoPilotEsquive, needs ESQUIVE): the brain's evasive jumps and its steps out of a
        /// danger become dashes (through the boss for a charge, out of the marked spot for a slam), at most one every
        /// <see cref="dashEvery"/> s. The brain still believes it jumped; its held jump is dropped meanwhile.</summary>
        public bool dodgeDash;
        /// <summary>Least time (s) between two dodge dashes.</summary>
        public float dashEvery = 0.7f;
        float lastDash = -9f, noJumpUntil = -9f;

        /// <summary>The mind (punch and jump counts for the log).</summary>
        public BossPilotBrain Brain => brain;

        /// <summary>How it plays (log).</summary>
        public BossPilotConfig Config { get; }

        /// <summary>Creates it. <paramref name="bossX"/>: where the boss waits (walked toward until it reports a target).</summary>
        public FightPilotInput(BossPilotConfig config, Func<Vector3> feet, Func<bool> grounded, Func<int> facing, Func<float> bossX)
        { Config = config; brain = new BossPilotBrain(config); this.feet = feet; this.grounded = grounded; this.facing = facing; this.bossX = bossX; }

        /// <inheritdoc/>
        public GiantInput Read(float time)
        {
            var p = feet(); int f = Time.frameCount;
            var i = new GiantInput();
            if (BossHazards.TargetFrame < f - 1)
            {
                // no boss talking yet: walk toward where it waits
                float d = bossX() - p.x;
                if (Mathf.Abs(d) > 3f) i.move = Mathf.Sign(d);
                jumpWas = Unstick(ref i, p, i.jumpHeld);
                return i;
            }
            var s = new PilotSense
            {
                heroX = p.x, heroY = p.y, grounded = grounded(), facing = facing(), time = Time.time,
                hasTarget = true, open = BossHazards.TargetOpen, always = BossHazards.TargetAlways, side = BossHazards.TargetSide,
                targetX = BossHazards.TargetAt.x, targetY = BossHazards.TargetAt.y, targetHalfWidth = BossHazards.TargetHalfWidth,
                arenaMin = BossHazards.ArenaMin, arenaMax = BossHazards.ArenaMax,
            };
            var o = brain.Decide(s, BossHazards.Current(f));
            i.move = o.move; i.jumpHeld = o.jump; i.jumpPressed = o.jump && !jumpWas; i.punchPressed = o.punch;
            // walking up to him (F6: dormant, he is reported already) a step may stop it; otherwise the brain decides every jump
            if (o.why == "approach" || BossHazards.State == "Dormant") jumpWas = Unstick(ref i, p, o.jump);
            else { jumpWas = o.jump; stuckT = 0f; stepJumpT = 0f; }
            if (dodgeDash)
            {
                float now = Time.time;
                bool jumpStart = o.why == "jump", leave = o.why == "leave" && Mathf.Abs(o.move) > 0.5f;
                if ((jumpStart || leave) && now - lastDash >= dashEvery)
                {
                    float dir = leave ? Mathf.Sign(o.move) : Mathf.Sign(BossHazards.TargetAt.x - p.x);
                    if (dir == 0f) dir = facing();
                    i.move = dir; i.ramPressed = true; lastDash = now;
                    if (jumpStart) noJumpUntil = now + 0.7f;
                }
                if (now < noJumpUntil) { i.jumpHeld = false; i.jumpPressed = false; jumpWas = true; if (o.why == "air") i.move = 0f; }
            }
            if (BossHazards.ParryFrame >= f - 1)
            {
                // a crystal flying at him (La Sombra's copied lanzar): face it and punch it back as it arrives
                float dx = BossHazards.ParryAt.x - p.x;
                if (Mathf.Abs(dx) < 4.5f && Mathf.Abs(BossHazards.ParryAt.y - (p.y + 1.2f)) < 1.6f)
                {
                    i.move = Mathf.Sign(dx) * (Mathf.Sign(dx) == facing() ? 0f : 0.3f); i.jumpHeld = false; i.jumpPressed = false;
                    i.punchPressed = Mathf.Abs(dx) < parryReach && !parryWas;
                    parryWas = i.punchPressed || (parryWas && Mathf.Abs(dx) < parryReach);
                }
            }
            else parryWas = false;
            if (clashFrom > 0 && BossHazards.ClashFrame >= f - 1 && BossHazards.ClashCopy >= clashFrom)
            {
                // the clash: stand in his line facing him, and ram into the lunge as it comes
                int toward = -BossHazards.ClashDir;
                float gap = (p.x - BossHazards.ClashFront) * BossHazards.ClashDir;
                i.jumpHeld = false; i.jumpPressed = false; i.punchPressed = false;
                i.move = facing() == toward ? 0f : toward * 0.3f;
                // already under his front (at his feet): ram just before the lunge starts, so the rams meet as it does
                if ((BossHazards.ClashLive && gap < clashGap) || (!BossHazards.ClashLive && gap < 0.5f && BossHazards.ClashEta < 0.15f)) { i.move = toward; i.ramPressed = true; }
            }
            return i;
        }

        // Pushing against a step on the ground (no progress for 0.3 s): a short step back, then a running jump, held, at it
        // (as a player would). Returns the jump held.
        bool Unstick(ref GiantInput i, Vector3 p, bool held)
        {
            float dt = Time.deltaTime;
            bool pushing = Mathf.Abs(i.move) > 0.5f && grounded() && !float.IsNaN(lastX) && Mathf.Abs(p.x - lastX) < 0.4f * dt;
            lastX = p.x;
            stuckT = pushing ? stuckT + dt : 0f;
            if (stuckT > 0.3f && stepJumpT <= 0f) { stepJumpT = 0.75f; stepDir = Mathf.Sign(i.move); stuckT = 0f; Debug.Log($"[Piloto] step jump x={p.x:F1} y={p.y:F1}"); }
            if (stepJumpT <= 0f) return held;
            stepJumpT -= dt;
            if (stepJumpT > 0.5f) { i.move = -stepDir; i.jumpHeld = false; i.jumpPressed = false; return false; } // back off
            i.move = stepDir; i.jumpPressed = !jumpWas; i.jumpHeld = true;
            return true;
        }
    }

    /// <summary>QA (-nucleoPilot combate -nucleoGuion "..."): plays the guion's steps, then hands over to the fight pilot.
    /// The steps make the golem use an ability first, so La Sombra has something to copy (jefes-mecanicas.md, N2).</summary>
    public sealed class GuionThenInput : IGiantInputSource
    {
        readonly PilotGiantInput guion;
        readonly IGiantInputSource then;

        /// <summary>Plays <paramref name="first"/> until it is done, then <paramref name="after"/>.</summary>
        public GuionThenInput(PilotGiantInput first, IGiantInputSource after) { guion = first; then = after; }

        /// <inheritdoc/>
        public GiantInput Read(float time)
        {
            if (guion.Current != "done")
            {
                var i = guion.Read(time);
                then.Read(time); // keeps the fight pilot's edges and reaction clock current
                return i;
            }
            return then.Read(time);
        }
    }
}
