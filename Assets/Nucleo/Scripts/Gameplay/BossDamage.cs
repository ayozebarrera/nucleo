using System;

// How many hearts a boss attack takes. design/sistemas/economia-y-mejoras.md § 13.3 (decided by recommendation,
// 2026-12-04): small enemies always take 1 heart; the big attacks of the deep-zone bosses (El Capataz, el Centinela,
// el Ahogado, la Sombra) take 2, so the Coraza de basalto (§ 11.3, GolemUpgrades.DamageTaken) has real use. Each big
// attack carries its own number in its boss JSON ("slamHearts", "chargeHearts", ...); the rest of the boss's hazards
// (shockwaves, falling slag, globs, orbs, beams, pillars, spikes) keep the boss's "damage".

namespace Nucleo.Gameplay
{
    /// <summary>Hearts of one boss attack (pure, unit-tested in BossDamageTests).</summary>
    public static class BossDamage
    {
        /// <summary>The hearts <paramref name="attackHearts"/> takes: its own value when set (above 0), otherwise the
        /// boss's base <paramref name="baseDamage"/>; never below 1 (a hit always hurts).</summary>
        public static int Hearts(int attackHearts, int baseDamage) => Math.Max(1, attackHearts > 0 ? attackHearts : baseDamage);
    }
}
