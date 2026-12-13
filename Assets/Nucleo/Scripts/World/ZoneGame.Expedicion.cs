using System.Collections;
using System.Globalization;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    // ------------------------------------------------------------------ the expedition (tools/qa/expedicion.sh)
    // One unattended run of the whole world in the order the player wins the powers (bug 2026-12-13: rooms off the main
    // route, like G10, were never walked in the game). Planned by tools/qa/expedicion_plan.py, walked by the NavPilot
    // (-nucleoPilot mundo). Three switches make it a reachability test and not a fight:
    //   -nucleoSinEnemigos   no small enemy is placed, and every boss room starts beaten (its altar shows, its relic waits)
    //   -nucleoVelocidad N   the game clock runs N times faster (the pilot reads the same clock)
    //   goal legs            a leg whose side is "G" walks to an item (altar, node, trace...) instead of a door; on it the
    //                        pilot waits, the driver checks the keys the item should give and, if the game did not give
    //                        them, logs "[Expedicion] NO DA" and gives them, so one missing reward never ends the run
    public sealed partial class ZoneGame
    {
        /// <summary>-nucleoSinEnemigos: no small enemies, bosses beaten on entering their room.</summary>
        public bool SinEnemigos { get; } = Arg("-nucleoSinEnemigos");
        readonly float velocidad = ParseVelocidad();

        static float ParseVelocidad() =>
            float.TryParse(ArgValue("-nucleoVelocidad", "1"), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? Mathf.Clamp(v, 1f, 6f) : 1f;

        /// <summary>The small enemies' grid chars (RoomView's spawn switch).</summary>
        public const string EnemyChars = "eobqgjzuyWsxd";

        /// <summary>Before a room is built: in the expedition a boss room is already beaten.</summary>
        void ExpedicionBeforeRoom(RoomDef def)
        {
            if (SinEnemigos && def != null && def.boss && !state.Flag(def.id + ":boss"))
            {
                state.SetFlag(def.id + ":boss");
                Debug.Log($"[Expedicion] jefe de {def.id} dado por vencido");
            }
        }

        /// <summary>Every frame, while nothing froze the clock: the expedition's speed.</summary>
        void ExpedicionTick()
        {
            if (velocidad > 1f && !paused && Time.timeScale > 0f && Time.timeScale != velocidad) Time.timeScale = velocidad;
        }

        /// <summary>A goal leg was walked: the keys it should give, checked after a short wait and given if missing.</summary>
        IEnumerator ExpedicionGrant(Movement.NavPilot.Leg l)
        {
            if (l?.grant == null || l.grant.Length == 0) yield break;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                if (System.Array.TrueForAll(l.grant, state.Has)) yield break;
                yield return null;
            }
            foreach (var k in l.grant)
            {
                if (state.Has(k)) continue;
                Debug.Log(l.story ? $"[Expedicion] historia {k} en {l.room}" : $"[Expedicion] NO DA {k} en {l.room} (objetivo {l.exit})");
                state.Give(k);
            }
            giant.Motor.Abilities = state.Abilities;
        }
    }
}
