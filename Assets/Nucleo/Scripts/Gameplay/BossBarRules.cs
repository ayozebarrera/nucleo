using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>The phase marks of one boss room on the boss bar.</summary>
    [Serializable]
    public sealed class BossBarRoom
    {
        /// <summary>Room id (the boss's room).</summary>
        public string room = "";
        /// <summary>Health values (0-100) where the boss changes phase.</summary>
        public float[] marks = Array.Empty<float>();
    }

    /// <summary>Numbers of the boss health bar (Assets/Nucleo/Data/Resources/barra-jefe.json).</summary>
    [Serializable]
    public sealed class BossBarConfig
    {
        /// <summary>Marks for a boss room that is not listed.</summary>
        public float[] defaultMarks = { 50f };
        /// <summary>Marks per boss room.</summary>
        public BossBarRoom[] rooms = Array.Empty<BossBarRoom>();
        /// <summary>Width of the bar as a fraction of the screen's.</summary>
        public float widthFraction = 0.4f;
        /// <summary>Seconds the crystal stays pale after a hit.</summary>
        public float hitFlash = 0.12f;
        /// <summary>Seconds the lost part stays before it drains, and how fast it drains (health per second).</summary>
        public float drainDelay = 0.25f, drainPerSecond = 60f;
        /// <summary>Seconds the break on defeat lasts.</summary>
        public float breakSeconds = 1.1f;

        /// <summary>Parses the JSON text (defaults on null/empty).</summary>
        public static BossBarConfig FromJson(string json) =>
            string.IsNullOrEmpty(json) ? new BossBarConfig() : JsonUtility.FromJson<BossBarConfig>(json) ?? new BossBarConfig();

        /// <summary>The phase marks of <paramref name="roomId"/> (the default ones if the room is not listed).</summary>
        public float[] Marks(string roomId)
        {
            foreach (var r in rooms ?? Array.Empty<BossBarRoom>()) if (r != null && r.room == roomId) return r.marks ?? Array.Empty<float>();
            return defaultMarks ?? Array.Empty<float>();
        }
    }

    /// <summary>Pure rules of the boss bar: how much crystal shows, how cracked it is, how the lost part drains.</summary>
    public static class BossBarRules
    {
        /// <summary>Pixels of crystal for <paramref name="health"/> (0-100) in a channel <paramref name="width"/> wide:
        /// never empty while the boss lives, never full once it has been hurt.</summary>
        public static int FillWidth(float health, int width)
        {
            if (width <= 0 || health <= 0f) return 0;
            if (health >= 100f) return width;
            return Mathf.Clamp(Mathf.RoundToInt(width * health / 100f), 1, Mathf.Max(1, width - 1));
        }

        /// <summary>Fractures in the crystal: none at full health, <paramref name="max"/> near death, one more at each
        /// equal step in between.</summary>
        public static int Cracks(float health, int max)
        {
            if (max <= 0) return 0;
            float lost = Mathf.Clamp01(1f - health / 100f);
            return Mathf.Clamp(Mathf.FloorToInt(lost * (max + 1)), 0, max);
        }

        /// <summary>The health the draining ghost shows next: it waits <paramref name="delay"/> after the last hit,
        /// then falls at <paramref name="perSecond"/> down to the real health; it never sits below it.</summary>
        public static float Drain(float ghost, float health, float sinceHit, float dt, float delay, float perSecond)
        {
            if (ghost <= health) return health;
            if (sinceHit < delay) return ghost;
            return Mathf.Max(health, ghost - Mathf.Max(0f, perSecond) * Mathf.Max(0f, dt));
        }

        /// <summary>True if the phase mark at <paramref name="mark"/> has been reached (the boss is at or under it).</summary>
        public static bool Spent(float health, float mark) => health <= mark;

        /// <summary>Where a piece of the broken bar is <paramref name="k"/> (0..1) into the break: it slides out to its
        /// side (<paramref name="side"/> -1 / +1) and falls faster and faster, fading in the second half.</summary>
        public static (float dx, float dy, float alpha) BreakPiece(float k, int side)
        {
            k = Mathf.Clamp01(k);
            return (side * 10f * k, 26f * k * k, k < 0.5f ? 1f : Mathf.Clamp01(2f - 2f * k));
        }

        /// <summary>Marks inside the open range (0, 100), each once, highest first.</summary>
        public static List<float> CleanMarks(float[] marks)
        {
            var list = new List<float>();
            foreach (float m in marks ?? Array.Empty<float>()) if (m > 0f && m < 100f && !list.Contains(m)) list.Add(m);
            list.Sort((a, b) => b.CompareTo(a));
            return list;
        }
    }
}
