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
        bool jumpWas;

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
                jumpWas = false;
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
            jumpWas = o.jump;
            return i;
        }
    }
}
