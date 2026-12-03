using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// The altar is a refuge (docs/enemigos.md, "Refugio del altar"): no enemy starts an attack while the golem is next
    /// to an altar, so a save (always made resting at one) never loads into a hit. Pure rule; the caller supplies the
    /// positions and the radius (<see cref="EnemyCatalog.altarShelterRadius"/>).
    /// </summary>
    public static class AltarShelter
    {
        /// <summary>True when <paramref name="golem"/> is within <paramref name="radius"/> metres (edge included) of any
        /// of the room's <paramref name="altars"/>. No altars, or a radius of zero or less, shelters nothing.</summary>
        public static bool Sheltered(Vector2 golem, IReadOnlyList<Vector2> altars, float radius)
        {
            if (altars == null || radius <= 0f) return false;
            float r2 = radius * radius;
            for (int i = 0; i < altars.Count; i++)
                if ((altars[i] - golem).sqrMagnitude <= r2) return true;
            return false;
        }
    }
}
