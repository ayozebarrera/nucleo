using System;
using UnityEngine;

// Small enemies of the Bosque Hundido (design/zonas/bosque-hundido-m3.md, "Enemigos del bosque: de uno en uno" and the
// room notes of B2-B5, B9; design/arte/corrupcion.md for the lurking root's look). Values: Assets/Nucleo/Data/enemigos.json
// (schema in docs/enemigos.md). Pure data and rules, no scene access (unit-tested in ForestEnemyLogicTests).

namespace Nucleo.Gameplay
{
    /// <summary>Escarabajo acorazado: patrols its floor; armoured in front (punches from the side it faces bounce off),
    /// soft behind and on top (it can be landed on). When it sees the golem ahead it rears (telegraph) and charges.</summary>
    [Serializable]
    public sealed class EscarabajoTuning : EnemyTuning
    {
        /// <summary>Patrol speed.</summary>
        public float speed = 1f;
        /// <summary>It sees the golem when it is ahead of it closer than this (x) and within <see cref="sightHeight"/> (y).</summary>
        public float sightRange = 7f, sightHeight = 2.5f;
        /// <summary>Telegraph (it rears and its plate glows, ≥ 0.4 s), charge speed and longest charge.</summary>
        public float telegraph = 0.55f, chargeSpeed = 6.5f, chargeTime = 0.9f;
        /// <summary>Dazed after a charge (the window to get behind it), wait before it can charge again.</summary>
        public float recover = 1.1f, cooldown = 1.4f;
        /// <summary>Landing on it: the golem's feet may be this far below the top of its body and still count as "on
        /// top"; the golem bounces up at this speed (m/s).</summary>
        public float stompMargin = 0.45f, stompBounce = 9f;
        /// <summary>Sound when a punch bounces off the armour.</summary>
        public string deflectSound = "deep_reject";
        /// <summary>Volume of <see cref="deflectSound"/>.</summary>
        public float deflectVolume = 0.35f;
    }

    /// <summary>Raíz acechante: hidden under the floor of its patch. When the golem is near it cracks the ground under
    /// the golem (telegraph), erupts there, stays up (the punish window), then sinks and moves underground.</summary>
    [Serializable]
    public sealed class RaizTuning : EnemyTuning
    {
        /// <summary>It stalks the golem while the golem's x is within this of its home and its feet within
        /// <see cref="triggerHeight"/> of the floor row.</summary>
        public float triggerRange = 7f, triggerHeight = 3f;
        /// <summary>It never erupts farther than this from its home (x).</summary>
        public float leash = 6f;
        /// <summary>Cracks and dust where the golem stands (≥ 0.4 s; the spot is fixed when they start).</summary>
        public float telegraph = 0.9f;
        /// <summary>The eruption (hurts), the time it stays up (punishable) and the hidden wait after it sinks.</summary>
        public float erupt = 0.25f, up = 1.6f, cooldown = 1.5f;
        /// <summary>Wait after the room is entered before the first strike.</summary>
        public float firstDelay = 1f;
        /// <summary>Growth speed of the eruption (reach 0..1 per second) and of sinking back.</summary>
        public float riseRate = 7f, sinkRate = 2.5f;
    }

    /// <summary>Enjambre corrupto: 4-6 corrupted fireflies circling their nest; one at a time telegraphs and dives at
    /// the golem, rests where it ended (punishable) and flies back. 1 hit each.</summary>
    [Serializable]
    public sealed class EnjambreTuning : EnemyTuning
    {
        /// <summary>Fireflies in a swarm (clamped to 4..6).</summary>
        public int count = 5;
        /// <summary>Their circle round the nest: radii (x, y) and period.</summary>
        public float orbitX = 1.8f, orbitY = 0.9f, orbitPeriod = 3.4f;
        /// <summary>A dive starts when the golem is closer than this to the nest.</summary>
        public float triggerRange = 7.5f;
        /// <summary>Telegraph (≥ 0.4 s), dive speed and longest dive, rest after it, flight back.</summary>
        public float telegraph = 0.5f, diveSpeed = 7.5f, diveTime = 0.9f, recover = 0.9f, returnSpeed = 3.2f;
        /// <summary>Wait between one firefly getting back and the next one telegraphing.</summary>
        public float gap = 0.8f;
        /// <summary>Rooms whose swarm sleeps until the golem passes x (room cells), e.g. B5 at x 22 (BD4).</summary>
        public SwarmWake[] wake = { new() { room = "B5", x = 22f } };
        /// <summary>Rooms whose swarm is the nest the heart heals: it never comes back once CORAZON is set (BD4).</summary>
        public string[] nests = { "B5" };
    }

    /// <summary>A room whose swarm sleeps until the golem passes <see cref="x"/>.</summary>
    [Serializable]
    public sealed class SwarmWake
    {
        /// <summary>Room id ("B5").</summary>
        public string room;
        /// <summary>Wake line (room cells): the swarm wakes when the golem's x is past it (either way it came from).</summary>
        public float x;
    }

    /// <summary>The beetle's armour and stomp rules.</summary>
    public static class BeetleRules
    {
        /// <summary>True when a punch from <paramref name="fromX"/> hits the armoured front of a beetle at
        /// <paramref name="beetleX"/> facing <paramref name="facing"/> (+1 right). A punch from straight above, or from
        /// exactly its centre, counts as front (armour wins ties). From above (a landing) is never armour.</summary>
        public static bool Deflects(int facing, float beetleX, float fromX, bool fromAbove)
        {
            if (fromAbove) return false;
            float side = fromX - beetleX;
            return side == 0f || Math.Sign(side) == Math.Sign(facing);
        }

        /// <summary>True when the golem lands on top of the beetle: it is falling, its feet are no lower than
        /// <paramref name="margin"/> below the top of the body, and the two overlap in x.</summary>
        public static bool IsStomp(Bounds beetle, Bounds golem, float golemVy, float margin)
        {
            if (golemVy >= 0f) return false;
            if (golem.min.y < beetle.max.y - margin || golem.min.y > beetle.max.y + 0.25f) return false;
            return golem.max.x > beetle.min.x && golem.min.x < beetle.max.x;
        }

        /// <summary>True when the golem is ahead of the beetle (on the side it faces), closer than the sight range in x
        /// and within the sight height in y.</summary>
        public static bool Sees(Vector2 beetle, int facing, Vector2 golem, float range, float height)
        {
            float dx = golem.x - beetle.x;
            return Math.Sign(dx) == Math.Sign(facing) && Mathf.Abs(dx) < range && Mathf.Abs(golem.y - beetle.y) < height;
        }
    }

    /// <summary>The lurking root's choice of where to strike.</summary>
    public static class RootRules
    {
        /// <summary>True when the golem (feet at <paramref name="golem"/>) is close enough to stalk.</summary>
        public static bool Stalks(Vector2 home, Vector2 golem, float range, float height) =>
            Mathf.Abs(golem.x - home.x) < range && golem.y - home.y < height && golem.y - home.y > -1f;

        /// <summary>The x it erupts at: under the golem, held within <paramref name="leash"/> of home.</summary>
        public static float StrikeX(float homeX, float golemX, float leash) => Mathf.Clamp(golemX, homeX - leash, homeX + leash);

        /// <summary>It can only be hit while it is out of the ground (erupting or up).</summary>
        public static bool Exposed(AttackPhase phase) => phase == AttackPhase.Active || phase == AttackPhase.Recover;
    }

    /// <summary>The swarm's rules: whether it is built at all, when it wakes and whose turn it is to dive.</summary>
    public static class SwarmRules
    {
        /// <summary>Fireflies in a swarm (the tuning, clamped to the design's 4..6).</summary>
        public static int Count(EnjambreTuning t) => Mathf.Clamp(t.count, 4, 6);

        /// <summary>False for a nest room once the heart is healed (CORAZON, BD4): its swarm never comes back.</summary>
        public static bool Spawns(EnjambreTuning t, string room, bool heartHealed)
        {
            if (!heartHealed || t.nests == null) return true;
            return Array.IndexOf(t.nests, room) < 0;
        }

        /// <summary>The wake line of <paramref name="room"/> (room cells), or null when its swarm is awake at once.</summary>
        public static float? WakeX(EnjambreTuning t, string room)
        {
            if (t.wake != null) foreach (var w in t.wake) if (w != null && w.room == room) return w.x;
            return null;
        }

        /// <summary>True when a sleeping swarm wakes: the golem has gone past the wake line, coming from the side the
        /// room is entered from (its x crosses from one side of <paramref name="wakeX"/> to the other, relative to the
        /// nest: the nest at <paramref name="nestX"/> lies beyond the line).</summary>
        public static bool Wakes(float wakeX, float nestX, float golemX) => nestX >= wakeX ? golemX > wakeX : golemX < wakeX;

        /// <summary>The next firefly to dive: the first alive and ready after <paramref name="last"/> (round robin), or
        /// −1. Never one while another is busy (<paramref name="busy"/>: telegraphing, diving, resting or flying back).</summary>
        public static int NextDiver(bool[] alive, bool[] ready, bool anyBusy, int last)
        {
            if (anyBusy) return -1;
            int n = alive.Length;
            for (int k = 1; k <= n; k++)
            {
                int i = ((last + k) % n + n) % n;
                if (alive[i] && ready[i]) return i;
            }
            return -1;
        }
    }
}
