using UnityEngine;

// The Pisotón on bosses (design/sistemas/pisoton.md § 3.5, roadmap 0d): a stomp that comes down on a boss's body does the
// damage of a punch (punchDamage × punchDamageMult × stompDamageMult, ZoneGame.BossBlowDamage), with the hitstop and the
// bounce of a stomp on an enemy. Each boss keeps its own rules: the serpent takes it only on the head (the crystal plates
// deflect it), a boss that deflects punches deflects the stomp too. El Último Centinela (R9) reads feet landing on his
// head himself (WardenBoss.CheckHead) and does not need this.

namespace Nucleo.World
{
    /// <summary>What a blow (a punch or a stomp) did to a boss.</summary>
    public enum BossBlow
    {
        /// <summary>It did not reach the boss.</summary>
        None,
        /// <summary>It hurt the boss.</summary>
        Hit,
        /// <summary>It reached the boss and glanced off (armour, a phase shift): no damage, it must feel like a miss.</summary>
        Deflected,
    }

    /// <summary>A boss the Pisotón can land on.</summary>
    public interface IStompableBoss
    {
        /// <summary>The stomp's foot (<paramref name="foot"/>, world) came down touching the boss; <paramref name="facing"/>
        /// is the golem's facing. Resolves the blow with the boss's own rules (ZoneGame.BossBlowDamage gives the damage
        /// while the stomp is being resolved).</summary>
        BossBlow OnStomped(Bounds foot, int facing);
    }
}
