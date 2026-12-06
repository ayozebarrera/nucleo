using System;

// La copia (design/combate/jefes-mecanicas.md, "N2, La Sombra del núcleo: la copia"): in phase 3 La Sombra copies the
// last ability the golem used and throws his own corrupt version of it back. These are the pure pieces of that rule:
// what the golem did (HeroAbility), what the shadow remembers (HeroAbilityTrack), the move each ability becomes
// (MimicMove) and when in the phase he copies. No scene access (unit-tested in ShadowMimicTests).

namespace Nucleo.Gameplay
{
    /// <summary>An ability the golem used (abilities.json keys in brackets).</summary>
    public enum HeroAbility
    {
        /// <summary>Nothing yet.</summary>
        None,
        /// <summary>Pisotón [PISOTON].</summary>
        Stomp,
        /// <summary>Embestida [FUERZA].</summary>
        Ram,
        /// <summary>Lanzar [LANZAR].</summary>
        Throw,
        /// <summary>Purificar or Purificación profunda [PURIFICAR, CARGA]: the purifying slam.</summary>
        Purify,
        /// <summary>Glifos [LEER]: reading a glyph door (not a combat move).</summary>
        Glyph,
        /// <summary>Lianas [LIANAS]: climbing a vine (not a combat move).</summary>
        Vine,
        /// <summary>Trepar [TREPAR]: a wall jump (not a combat move).</summary>
        WallJump,
        /// <summary>Setas [SETAS]: a mushroom bounce (not a combat move).</summary>
        Bounce,
    }

    /// <summary>The shadow's corrupt version of a golem ability.</summary>
    public enum MimicMove
    {
        /// <summary>Copied pisotón: straight up over the golem, a plumb drop on the marked spot, one tall wave each way
        /// (jump it).</summary>
        Stomp,
        /// <summary>Copied embestida: a scrape, then a run that accelerates into the wall behind the golem (jump it).</summary>
        Charge,
        /// <summary>Copied lanzar: one crystal torn from his back thrown straight at the golem (punch it back).</summary>
        Throw,
        /// <summary>Copied purificar: fists into the floor, corruption bursts along the floor to a reach (step out of it).</summary>
        Purify,
    }

    /// <summary>What La Sombra remembers of the golem's abilities: the last one of any kind and the last combat one.</summary>
    public sealed class HeroAbilityTrack
    {
        /// <summary>The last ability used, combat or not (None before any).</summary>
        public HeroAbility Last { get; private set; } = HeroAbility.None;
        /// <summary>The last combat ability used (one that maps to a <see cref="MimicMove"/>; None before any). After a
        /// non-combat one (a wall jump, a glyph) this is still the combat ability used before it: the fallback.</summary>
        public HeroAbility LastCombat { get; private set; } = HeroAbility.None;
        /// <summary>How many abilities were noted (logs).</summary>
        public int Count { get; private set; }

        /// <summary>The golem used <paramref name="a"/>.</summary>
        public void Note(HeroAbility a)
        {
            if (a == HeroAbility.None) return;
            Last = a; Count++;
            if (MimicRules.MoveFor(a).HasValue) LastCombat = a;
        }

        /// <summary>Forgets everything.</summary>
        public void Clear() { Last = LastCombat = HeroAbility.None; Count = 0; }
    }

    /// <summary>The copy rules (pure).</summary>
    public static class MimicRules
    {
        /// <summary>The move an ability becomes, or null for the abilities that are not combat moves (Glifos, Lianas,
        /// Trepar, Setas): those fall back to the previous combat ability.</summary>
        public static MimicMove? MoveFor(HeroAbility a) => a switch
        {
            HeroAbility.Stomp => MimicMove.Stomp,
            HeroAbility.Ram => MimicMove.Charge,
            HeroAbility.Throw => MimicMove.Throw,
            HeroAbility.Purify => MimicMove.Purify,
            _ => null,
        };

        /// <summary>The move he copies: the last combat ability's, or <paramref name="fallback"/> when the golem has used
        /// none yet.</summary>
        public static MimicMove Choose(HeroAbilityTrack track, MimicMove fallback) =>
            track != null && MoveFor(track.LastCombat) is MimicMove m ? m : fallback;

        /// <summary>The move named in the JSON (<c>mimicDefault</c>), or the pisotón when the name is unknown.</summary>
        public static MimicMove Parse(string name) =>
            Enum.TryParse(name ?? "", true, out MimicMove m) ? m : MimicMove.Stomp;

        /// <summary>True if the <paramref name="n"/>-th attack of the phase (1 = the first, the phase's intro) is a copy:
        /// the <paramref name="first"/>-th, then every <paramref name="every"/> attacks after it.</summary>
        public static bool IsTurn(int n, int first, int every)
        {
            if (first < 1 || n < first) return false;
            if (n == first) return true;
            return every > 0 && (n - first) % every == 0;
        }
    }
}
