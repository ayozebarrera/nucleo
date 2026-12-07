namespace Nucleo.Gameplay
{
    /// <summary>How deep a purify charge has gone (roadmap 0l, design/progresion-y-mapa.md § "CARGA: los niveles de la
    /// carga"). None below the threshold; Ready from it (the big node, 'N'); Deep at a full charge with CARGA (the deep
    /// roots, 'D'). Each step has its own cue on the golem (veins, core, a dry tone).</summary>
    public enum ChargeLevel { None, Ready, Deep }

    /// <summary>Pure rules of the purify charge levels (no engine state; GiantController and ZoneGame call them).</summary>
    public static class PurifyCharge
    {
        const float Eps = 1e-4f;

        /// <summary>The level a charge in [0, 1], held <paramref name="held"/> seconds, has reached. Deep needs CARGA and
        /// <paramref name="deepTime"/> seconds of holding (roadmap 0s).</summary>
        public static ChargeLevel Level(float charge, float held, bool carga, float ready, float deepTime)
        {
            if (carga && held >= deepTime - Eps) return ChargeLevel.Deep;
            return charge >= ready - Eps ? ChargeLevel.Ready : ChargeLevel.None;
        }

        /// <summary>True if a slam at <paramref name="level"/> undoes corruption of <paramref name="kind"/> (the entities'
        /// own rules: 'D' deep roots need the deep level, 'N' the big node the ready level, 'n' only the thrown stone,
        /// 'w' murky water AGUA; the rest any slam).</summary>
        public static bool Cleanses(char kind, ChargeLevel level, bool agua) => kind switch
        {
            'D' => level == ChargeLevel.Deep,
            'n' => false,
            'w' => agua,
            'N' => level >= ChargeLevel.Ready,
            _ => true,
        };
    }
}
