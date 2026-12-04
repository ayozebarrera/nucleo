using System;
using UnityEngine;

// "Don't hug the boss" (Story: jefes-castigo; production/qa/jefes.md): the four floor bosses (Capataz F6, Último Centinela
// R9, El Ahogado M3, Sombra del núcleo N2) fell in 14–20 s to a hero glued to them punching non-stop. Health was NOT raised;
// instead each boss answers a chain of punches, or a hero standing too long at his feet, with a short shove around his body
// (a ~0.5 s telegraph in his own warning language, then a burst that hurts and knocks back). Light HK-style combat: fair
// and readable, it teaches to punch in windows and step away. Numbers: the "crowd" block of each boss JSON. Pure data
// and rules, no scene access (unit-tested in CrowdGuardTests).

namespace Nucleo.Gameplay
{
    /// <summary>Tuning of a boss's answer to being crowded. Times in seconds, distances in metres. Lives as the
    /// <c>crowd</c> block of each boss JSON.</summary>
    [Serializable]
    public sealed class CrowdGuardConfig
    {
        /// <summary>Off: the boss never answers (the fight as before).</summary>
        public bool enabled = true;
        /// <summary>Punches in one chain that trigger the answer.</summary>
        public int hits = 5;
        /// <summary>A punch landing more than this after the previous one starts a new chain.</summary>
        public float chainGap = 0.9f;
        /// <summary>Gap between the hero's feet x and the boss's body edge that counts as "at his feet".</summary>
        public float closeRange = 2.2f;
        /// <summary>Seconds at his feet (without leaving) that trigger the answer.</summary>
        public float closeTime = 2.6f;
        /// <summary>The warning (never below <see cref="EnemyCatalog.MinTelegraph"/>), the burst, the boss recovering.</summary>
        public float telegraph = 0.5f, active = 0.15f, recover = 0.7f;
        /// <summary>The boss must have been free this long before the answer starts (never straight after one of his own
        /// attacks, while the hero is still jumping its shockwave).</summary>
        public float minFree = 0.6f;
        /// <summary>After a burst, seconds before the counters count again.</summary>
        public float cooldown = 1.5f;
        /// <summary>The burst reaches this far past each side of his body (m) and this high from the floor (jump it).</summary>
        public float reach = 2.4f, height = 1.4f;
        /// <summary>Braced: punches landing while he answers (warning, burst, recover) do not hurt him; they clang off.
        /// What makes stepping away cost-free and staying glued a waste of time.</summary>
        public bool braced = true;
        /// <summary>Hearts the burst takes.</summary>
        public int damage = 1;
        /// <summary>Sounds (Assets/Audio/Sfx clip names) of the warning and the burst, and their volumes.</summary>
        public string warnSound = "", burstSound = "boss_slam", deflectSound = "";
        /// <summary>See <see cref="warnSound"/>.</summary>
        public float warnVolume = 0.8f, burstVolume = 0.8f, deflectVolume = 0.6f;
    }

    /// <summary>The phases of the answer.</summary>
    public enum CrowdGuardState { Idle, Telegraph, Burst, Recover }

    /// <summary>
    /// Counts how much the hero crowds a boss and runs the answer. Transitions (explicit):
    /// <code>
    /// Idle      → Telegraph (armed: chain ≥ hits or close ≥ closeTime, and the boss free for minFree: canStart)
    /// Telegraph → Burst     (telegraph over)
    /// Burst     → Recover   (active over)
    /// Recover   → Idle      (recover over; cooldown starts)
    /// </code>
    /// While <see cref="Busy"/> the boss's own mind is paused by its driver.
    /// </summary>
    public sealed class CrowdGuard
    {
        readonly CrowdGuardConfig c;
        float clock, lastHit = -99f, close, cool, free;

        /// <summary>Current phase.</summary>
        public CrowdGuardState State { get; private set; } = CrowdGuardState.Idle;
        /// <summary>Seconds in the current phase.</summary>
        public float StateTime { get; private set; }
        /// <summary>Punches in the current chain.</summary>
        public int Chain { get; private set; }
        /// <summary>Seconds the hero has stayed at the boss's feet.</summary>
        public float Close => close;
        /// <summary>True when the next free moment starts the answer.</summary>
        public bool Armed => c.enabled && cool <= 0f && (Forced || Chain >= Mathf.Max(1, c.hits) || close >= c.closeTime);
        /// <summary>Captures (-nucleoBossAttack crowd): armed at every free moment after the cooldown.</summary>
        public bool Forced;
        /// <summary>True while the answer runs (the boss's mind waits).</summary>
        public bool Busy => State != CrowdGuardState.Idle;
        /// <summary>True while punches clang off (see <see cref="CrowdGuardConfig.braced"/>).</summary>
        public bool Braced => Busy && c.braced;
        /// <summary>True while the burst hurts.</summary>
        public bool Hurts => State == CrowdGuardState.Burst;
        /// <summary>The warning actually used.</summary>
        public float TelegraphTime => Mathf.Max(EnemyCatalog.MinTelegraph, c.telegraph);
        /// <summary>Progress of the warning in [0, 1] (0 outside it).</summary>
        public float TelegraphProgress => State == CrowdGuardState.Telegraph ? Mathf.Clamp01(StateTime / Mathf.Max(0.01f, TelegraphTime)) : 0f;
        /// <summary>Seconds until the burst hurts (0 while it hurts; +inf when none is coming).</summary>
        public float TimeToBurst => State switch
        {
            CrowdGuardState.Telegraph => Mathf.Max(0f, TelegraphTime - StateTime),
            CrowdGuardState.Burst => 0f,
            _ => float.PositiveInfinity,
        };
        /// <summary>The tuning.</summary>
        public CrowdGuardConfig Config => c;

        /// <summary>A guard with this tuning (null: defaults).</summary>
        public CrowdGuard(CrowdGuardConfig config) { c = config ?? new CrowdGuardConfig(); }

        /// <summary>A punch landed on the boss.</summary>
        public void NoteHit()
        {
            if (Busy || cool > 0f) { lastHit = clock; return; }
            Chain = clock - lastHit <= c.chainGap ? Chain + 1 : 1;
            lastHit = clock;
        }

        /// <summary>Advances by <paramref name="dt"/>. <paramref name="heroGap"/>: the hero's feet x to the boss's body
        /// edge (m); <paramref name="canStart"/>: the boss is free (not announcing or doing an attack). Returns true on
        /// the frame the warning starts.</summary>
        public bool Tick(float dt, float heroGap, bool canStart)
        {
            clock += dt; StateTime += dt;
            switch (State)
            {
                case CrowdGuardState.Idle:
                    free = canStart ? free + dt : 0f;
                    if (cool > 0f) { cool -= dt; close = 0f; Chain = 0; return false; }
                    close = heroGap <= c.closeRange ? close + dt : 0f;
                    if (clock - lastHit > c.chainGap) Chain = 0;
                    if (canStart && free >= c.minFree && Armed) { Enter(CrowdGuardState.Telegraph); Chain = 0; close = 0f; return true; }
                    return false;
                case CrowdGuardState.Telegraph:
                    if (StateTime >= TelegraphTime) Enter(CrowdGuardState.Burst);
                    return false;
                case CrowdGuardState.Burst:
                    if (StateTime >= c.active) Enter(CrowdGuardState.Recover);
                    return false;
                case CrowdGuardState.Recover:
                    if (StateTime >= c.recover) { Enter(CrowdGuardState.Idle); cool = c.cooldown; }
                    return false;
            }
            return false;
        }

        /// <summary>Stops the answer (the boss was beaten).</summary>
        public void Cancel() { Enter(CrowdGuardState.Idle); Chain = 0; close = 0f; }

        void Enter(CrowdGuardState s) { State = s; StateTime = 0f; }

        /// <summary>The box the burst hurts, around a body centred on <paramref name="bossX"/> of half width
        /// <paramref name="bodyHalf"/> standing on <paramref name="floorY"/>.</summary>
        public Rect Area(float bossX, float bodyHalf, float floorY)
        {
            float half = bodyHalf + c.reach;
            return new Rect(bossX - half, floorY, half * 2f, c.height);
        }

        /// <summary>Gap between the hero's feet x and the edge of a body centred on <paramref name="bossX"/>.</summary>
        public static float Gap(float heroX, float bossX, float bodyHalf) => Mathf.Max(0f, Mathf.Abs(heroX - bossX) - bodyHalf);
    }
}
