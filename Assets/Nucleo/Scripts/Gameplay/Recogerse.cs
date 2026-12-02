using System;
using System.Collections.Generic;
using UnityEngine;

// Recogerse: in-combat healing with the light of the chest core (design/sistemas/recogerse.md).
// Pure logic, no scene access (unit-tested in Assets/Tests/EditMode/RecogerseTests.cs).
// Values: Assets/Nucleo/Data/recogerse.json; per-enemy gain: enemigos.json <type>.coreGain.

namespace Nucleo.Gameplay
{
    /// <summary>Sound hooks of Recogerse (Assets/Audio/Sfx clip names; recogerse.md § 3.10).</summary>
    [Serializable]
    public sealed class RecogerseSounds
    {
        /// <summary>A light mote reaches the chest.</summary>
        public string gain = "core_gain";
        /// <summary>The core becomes full.</summary>
        public string full = "core_full";
        /// <summary>Curling up and gathering.</summary>
        public string loop = "recogerse_loop";
        /// <summary>The heal at the close.</summary>
        public string heal = "recogerse_heal";
        /// <summary>Cut short by a hit.</summary>
        public string @break = "recogerse_break";
        /// <summary>Held when it cannot start (full health or core not full).</summary>
        public string deny = "ui_deny";
        /// <summary>Volumes of the hooks above, same order.</summary>
        public float gainVolume = 0.45f, fullVolume = 0.6f, loopVolume = 0.55f, healVolume = 0.7f, breakVolume = 0.6f, denyVolume = 0.25f;
    }

    /// <summary>recogerse.json (recogerse.md § 7). Times in seconds; light in core units (0–coreMax).</summary>
    [Serializable]
    public sealed class RecogerseConfig
    {
        /// <summary>Full core = one Recogerse.</summary>
        public float coreMax = 1f;
        /// <summary>Curl-up phase (spends nothing).</summary>
        public float curlTime = 0.15f;
        /// <summary>Gather phase: the core drains linearly from coreMax to 0.</summary>
        public float drainTime = 0.85f;
        /// <summary>Rising back (cancelable, presentation only).</summary>
        public float standTime = 0.15f;
        /// <summary>How far into the altar's rest pose the giant curls (0–1).</summary>
        public float curlPose = 0.7f;
        /// <summary>Hearts healed at the close.</summary>
        public int healAmount = 1;
        /// <summary>Light per boss phase change (developer decision 2026-12-02: 0, bosses give no light).</summary>
        public float bossPhaseGain = 0f;
        /// <summary>Flight time of the light motes from a defeated enemy to the chest (presentation only).</summary>
        public float orbFlightTime = 0.4f;
        /// <summary>Motes per full core of gain (1–3 motes per defeat: round(coreGain × this), clamped).</summary>
        public float orbsPerCore = 8f;
        /// <summary>Chest brightness with an empty core (never fully dark).</summary>
        public float coreGlowMin = 0.15f;
        /// <summary>Period (s) of the slow beat of a full core (chest and HUD gem).</summary>
        public float coreFullPulse = 1.2f;
        /// <summary>A hit stops Recogerse even while the giant is invulnerable from an earlier hit.</summary>
        public bool interruptWhileInvulnerable = true;
        /// <summary>Sound hooks.</summary>
        public RecogerseSounds sounds = new();

        /// <summary>Parses recogerse.json (missing fields keep their defaults).</summary>
        public static RecogerseConfig FromJson(string json)
        {
            var c = new RecogerseConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            c.sounds ??= new RecogerseSounds();
            return c;
        }

        /// <summary>Checks every value against its sane range (recogerse.md § 7). Empty = valid.</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            void R(string n, float v, float lo, float hi) { if (float.IsNaN(v) || v < lo - 1e-5f || v > hi + 1e-5f) e.Add($"{n} {v} outside [{lo}, {hi}]"); }
            R("coreMax", coreMax, 1f, 1f);
            R("curlTime", curlTime, 0.08f, 0.25f);
            R("drainTime", drainTime, 0.4f, 1.2f);
            R("standTime", standTime, 0.05f, 0.3f);
            R("curlPose", curlPose, 0.4f, 1f);
            R("healAmount", healAmount, 1f, 2f);
            R("bossPhaseGain", bossPhaseGain, 0f, 1f);
            R("orbFlightTime", orbFlightTime, 0.2f, 0.6f);
            R("orbsPerCore", orbsPerCore, 1f, 30f);
            R("coreGlowMin", coreGlowMin, 0.05f, 0.3f);
            R("coreFullPulse", coreFullPulse, 0.8f, 2f);
            return e;
        }

        /// <summary>Sane range of an enemy's coreGain (recogerse.md § 4).</summary>
        public const float EnemyGainMin = 0.05f, EnemyGainMax = 0.5f;
    }

    /// <summary>Phase of Recogerse.</summary>
    public enum RecogersePhase { Idle, Curl, Drain, Stand }

    /// <summary>What one <see cref="CoreEnergy.Tick"/> did.</summary>
    public enum RecogerseEvent { None, Started, Healed, Interrupted, Denied }

    /// <summary>
    /// The chest core (E, 0–coreMax) and the Recogerse state machine (recogerse.md § 3.3–3.5, § 4).
    /// Transitions: Idle → Curl (held, full core, health below max, grounded and free, nothing to interact with);
    /// Curl → Drain after curlTime × k; Drain → Stand at drainTime × k (heal, E = 0 + light gained meanwhile);
    /// Stand → Idle after standTime. Curl/Drain → Idle on a hit, a release or losing the ground, keeping the unspent light.
    /// </summary>
    public sealed class CoreEnergy
    {
        const float Eps = 1e-4f;
        readonly RecogerseConfig c;
        bool prevHeld;

        /// <summary>Light in the core.</summary>
        public float E { get; private set; }
        /// <summary>Current phase.</summary>
        public RecogersePhase Phase { get; private set; }
        /// <summary>Seconds into the current phase.</summary>
        public float PhaseTime { get; private set; }
        /// <summary>Light gained during Curl/Drain, added at the end (§ 3.5).</summary>
        public float Pending { get; private set; }
        /// <summary>Quietud: multiplies curlTime and drainTime (1 = none).</summary>
        public float TimeMult = 1f;

        /// <summary>A new core (full: a game starts or loads at an altar).</summary>
        public CoreEnergy(RecogerseConfig config) { c = config ?? new RecogerseConfig(); E = c.coreMax; }

        /// <summary>Config in use.</summary>
        public RecogerseConfig Config => c;
        /// <summary>E / coreMax.</summary>
        public float Fill => c.coreMax > 0f ? Mathf.Clamp01(E / c.coreMax) : 0f;
        /// <summary>True when the core holds one Recogerse.</summary>
        public bool IsFull => E >= c.coreMax - 0.001f;
        /// <summary>Curling or gathering: no movement, no attacks.</summary>
        public bool Gathering => Phase == RecogersePhase.Curl || Phase == RecogersePhase.Drain;
        float CurlT => c.curlTime * TimeMult;
        float DrainT => c.drainTime * TimeMult;

        /// <summary>How far into the curl pose (0–curlPose) the body should be now.</summary>
        public float CurlAmount => Phase switch
        {
            RecogersePhase.Curl => c.curlPose * Mathf.Clamp01(PhaseTime / Mathf.Max(1e-4f, CurlT)),
            RecogersePhase.Drain => c.curlPose,
            RecogersePhase.Stand => c.curlPose * (1f - Mathf.Clamp01(PhaseTime / Mathf.Max(1e-4f, c.standTime))),
            _ => 0f,
        };

        /// <summary>Gather progress 0–1 in the Drain phase (light leaving the chest for the cracks).</summary>
        public float DrainProgress => Phase == RecogersePhase.Drain ? Mathf.Clamp01(PhaseTime / Mathf.Max(1e-4f, DrainT)) : 0f;

        /// <summary>Adds light (capped). During Curl/Drain it is kept aside and added at the end. Returns true if the
        /// core became full with this gain.</summary>
        public bool Gain(float g)
        {
            if (g <= 0f) return false;
            if (Gathering) { Pending += g; return false; }
            bool was = IsFull;
            E = Mathf.Min(c.coreMax, E + g);
            return !was && IsFull;
        }

        /// <summary>Savia (§ 3.7): a purification at or above <paramref name="minCharge"/> that cleans something adds
        /// <paramref name="gain"/>. Returns true if light was added.</summary>
        public bool GainFromPurify(float charge, float minCharge, bool cleanedSomething, float gain)
        {
            if (gain <= 0f || !cleanedSomething || charge < minCharge - Eps) return false;
            Gain(gain);
            return true;
        }

        /// <summary>Altar rest or respawn: full core, any Recogerse dropped.</summary>
        public void FillToMax() { E = c.coreMax; Phase = RecogersePhase.Idle; PhaseTime = 0f; Pending = 0f; }

        /// <summary>Sets the light directly (captures, -nucleoCore).</summary>
        public void Set(float e) { E = Mathf.Clamp(e, 0f, c.coreMax); }

        /// <summary>The start condition (§ 3.3, § 4 "Empezar"); <paramref name="free"/> = grounded, free and nothing
        /// to interact with.</summary>
        public bool CanStart(bool held, int health, int maxHealth, bool free) => held && IsFull && health < maxHealth && free;

        /// <summary>One step. <paramref name="free"/>: grounded and free to start (no jump, climb, ram, charge, stun,
        /// dialogue, interactable). <paramref name="grounded"/>: still on the ground (losing it stops). <paramref name="hit"/>:
        /// an enemy attack reached the body this frame (when invulnerable too, if interruptWhileInvulnerable).
        /// <paramref name="healed"/> is the hearts to add on <see cref="RecogerseEvent.Healed"/>.</summary>
        public RecogerseEvent Tick(float dt, bool held, int health, int maxHealth, bool free, bool grounded, bool hit, out int healed)
        {
            healed = 0;
            bool pressed = held && !prevHeld;
            prevHeld = held;
            switch (Phase)
            {
                case RecogersePhase.Idle:
                    if (CanStart(held, health, maxHealth, free)) { Phase = RecogersePhase.Curl; PhaseTime = 0f; Pending = 0f; return RecogerseEvent.Started; }
                    if (pressed && free && (!IsFull || health >= maxHealth)) return RecogerseEvent.Denied;
                    return RecogerseEvent.None;
                case RecogersePhase.Curl:
                case RecogersePhase.Drain:
                    if (hit || !held || !grounded) { Stop(); return RecogerseEvent.Interrupted; }
                    PhaseTime += dt;
                    if (Phase == RecogersePhase.Curl)
                    {
                        if (PhaseTime < CurlT - Eps) return RecogerseEvent.None;
                        PhaseTime -= CurlT; Phase = RecogersePhase.Drain;
                    }
                    E = c.coreMax * Mathf.Clamp01(1f - PhaseTime / Mathf.Max(1e-4f, DrainT));
                    if (PhaseTime < DrainT - Eps) return RecogerseEvent.None;
                    E = Mathf.Min(c.coreMax, Pending); Pending = 0f;
                    Phase = RecogersePhase.Stand; PhaseTime = 0f;
                    healed = Mathf.Max(0, Mathf.Min(c.healAmount, maxHealth - health));
                    return RecogerseEvent.Healed;
                case RecogersePhase.Stand:
                    PhaseTime += dt;
                    if (PhaseTime >= c.standTime - Eps) { Phase = RecogersePhase.Idle; PhaseTime = 0f; }
                    return RecogerseEvent.None;
            }
            return RecogerseEvent.None;
        }

        /// <summary>Rising is cancelable (jump, punch, ram): ends the Stand phase at once.</summary>
        public void CancelStand() { if (Phase == RecogersePhase.Stand) { Phase = RecogersePhase.Idle; PhaseTime = 0f; } }

        void Stop()
        {
            // Unspent light is kept (developer decision): E(t) = coreMax × (1 − t / T_d); nothing spent while curling.
            E = Phase == RecogersePhase.Curl ? c.coreMax : c.coreMax * Mathf.Clamp01(1f - PhaseTime / Mathf.Max(1e-4f, DrainT));
            E = Mathf.Min(c.coreMax, E + Pending);
            Pending = 0f; Phase = RecogersePhase.Idle; PhaseTime = 0f;
        }
    }
}
