using System;
using System.Collections.Generic;
using UnityEngine;

// The boss's stage, shared by all seven bosses (docs/enemigos.md, "Entrada, muerte y barreras de los jefes"): the intro
// when the fight engages, the death beat on the killing blow and the barriers that seal the arena while it lasts.
// Each boss's numbers sit in its own JSON under "stage" (guardian-grieta.json, capataz.json...). Pure data and rules,
// no scene access (unit-tested: Assets/Tests/EditMode/BossStageTests.cs).

namespace Nucleo.Gameplay
{
    /// <summary>
    /// The intro, title card, death beat and burst of one boss. Times in seconds. The long intro plays the first time a
    /// save meets the boss; every later engage (a retry after dying, a reload) plays the short one.
    /// </summary>
    [Serializable]
    public sealed class BossStageDef
    {
        /// <summary>Loc key of the big name on the title card ("boss.F6.name": "EL CAPATAZ").</summary>
        public string title = "";
        /// <summary>Loc key of the line over the name ("boss.F6.sub": "Corrupto de la forja").</summary>
        public string subtitle = "";
        /// <summary>The roar clip (synthesised: boss_roar_stone, boss_roar_beast, boss_roar_shadow) and its volume.</summary>
        public string roarSound = "boss_roar_stone";
        public float roarVolume = 1f;

        /// <summary>Long intro: control frozen this long; the roar (pose peak, sound, shake, the music) starts at
        /// <see cref="roarAt"/>; the roar pose is held until <see cref="roarEnd"/>.</summary>
        public float introSeconds = 2.8f, roarAt = 0.7f, roarEnd = 2.2f;
        /// <summary>Camera shake of the roar (the game's camera-shake option still applies).</summary>
        public float roarShake = 0.45f;
        /// <summary>Seconds the camera takes to frame the boss and to come back to the hero at the end.</summary>
        public float cameraIn = 0.6f, cameraOut = 0.5f;
        /// <summary>Where the intro's camera centres between the hero (0) and the boss (1).</summary>
        public float cameraBias = 0.75f;
        /// <summary>The title card: fades in at <see cref="titleAt"/>, stays <see cref="titleHold"/>, fades over
        /// <see cref="titleFade"/>.</summary>
        public float titleAt = 0.85f, titleHold = 1.25f, titleFade = 0.3f;
        /// <summary>Cinema bars: height (grid px) and slide times.</summary>
        public float barsPx = 34f, barsIn = 0.35f, barsOut = 0.45f;

        /// <summary>Short intro (rematch): control frozen this long, roar at <see cref="shortRoarAt"/>, its shake.</summary>
        public float shortSeconds = 0.8f, shortRoarAt = 0.1f, shortShake = 0.3f;

        /// <summary>Death: the world stops <see cref="hitstop"/> s on the killing blow, then runs at
        /// <see cref="slowScale"/> for <see cref="slowSeconds"/> s and eases back to normal in <see cref="slowEase"/> s
        /// (real seconds).</summary>
        public float hitstop = 0.15f, slowSeconds = 0.6f, slowScale = 0.3f, slowEase = 0.15f;
        /// <summary>The white flash: peak alpha, length and how many steps it falls in (stepped, never a smooth glow).</summary>
        public float flashPeak = 0.5f, flashSeconds = 0.4f;
        public int flashSteps = 3;
        /// <summary>The kill's shake and the low boom under the cut music.</summary>
        public float deathShake = 0.6f;
        public string deathBoom = "boss_death_boom";
        /// <summary>When the body bursts (real s after the blow), how many shards and light motes.</summary>
        public float burstAt = 0.78f;
        public int burstShards = 16, burstMotes = 80;
        /// <summary>Burst size (m): how far the shards fly and the light's spread around the boss's centre.</summary>
        public float burstSpread = 2.2f;
        /// <summary>The boss's palette for the burst: shard shadow, mid, light, high, then the light colour (hex).</summary>
        public string[] palette = { "1a0d1f", "4a2156", "9c3c9e", "d055c9", "ffd6f7" };
        /// <summary>The material the body comes apart in (fx-materiales.json materials with a <c>death</c>, audit row 6):
        /// derrumbe (G11), corteza (B10), cristal-agua (L8), lodo (M3), escoria (F6), centinela (R9), nucleo-roto (N2).</summary>
        public string deathMaterial = "derrumbe";
        /// <summary>When the barriers retract (real s after the blow): the arena opens with the burst.</summary>
        public float barriersOpenAt = 0.9f;

        /// <summary>Barriers: seconds the bars take to rise (a slam) and to sink back when the arena opens.</summary>
        public float barrierRise = 0.35f, barrierSink = 0.35f;

        /// <summary>Every problem with the numbers (empty when fine).</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            if (introSeconds <= 0f || shortSeconds <= 0f) e.Add("intro lengths must be > 0");
            if (roarAt < 0f || roarAt >= introSeconds) e.Add("roarAt must fall inside the intro");
            if (shortRoarAt < 0f || shortRoarAt >= shortSeconds) e.Add("shortRoarAt must fall inside the short intro");
            if (titleAt + titleHold + titleFade * 2f > introSeconds) e.Add("the title card outlasts the intro");
            if (slowScale <= 0f || slowScale > 1f) e.Add("slowScale must be in (0, 1]");
            if (flashSteps < 1) e.Add("flashSteps must be >= 1");
            if (palette == null || palette.Length < 5) e.Add("palette needs 5 colours");
            return e;
        }
    }

    /// <summary>Which intro plays.</summary>
    public enum BossIntroKind
    {
        /// <summary>First meeting in this save: camera, bars, roar, title card (~2.8 s).</summary>
        Long,
        /// <summary>Rematch (seen before, or a retry after dying): a quick roar (~0.8 s), no card.</summary>
        Short,
    }

    /// <summary>Pure rules of the intro: which one plays and where "seen" is kept in the save.</summary>
    public static class BossIntroRules
    {
        /// <summary>The save flag that remembers the boss of <paramref name="room"/> was met ("BOSSINTRO:F6").</summary>
        public static string SeenFlag(string room) => "BOSSINTRO:" + room;

        /// <summary>The long intro the first time; the short one once seen (a retry after a death is always "seen":
        /// the flag is set when the long one starts). <paramref name="forced"/> ("long" / "short", QA) wins.</summary>
        public static BossIntroKind Choose(bool seen, string forced = null)
        {
            if (forced == "long") return BossIntroKind.Long;
            if (forced == "short") return BossIntroKind.Short;
            return seen ? BossIntroKind.Short : BossIntroKind.Long;
        }
    }

    /// <summary>
    /// The intro's clock (pure): call <see cref="Tick"/> with game seconds. While it runs the player is frozen and the
    /// boss holds its roar pose by <see cref="Pose"/>; one-frame beats tell when to roar and when the bars leave.
    /// </summary>
    public sealed class BossIntroTimeline
    {
        readonly BossStageDef d;
        float prev;

        /// <summary>Starts an intro of <paramref name="kind"/> with <paramref name="def"/>'s numbers.</summary>
        public BossIntroTimeline(BossStageDef def, BossIntroKind kind) { d = def ?? new BossStageDef(); Kind = kind; }

        /// <summary>Long or short.</summary>
        public BossIntroKind Kind { get; }
        /// <summary>Seconds since it started.</summary>
        public float T { get; private set; }
        /// <summary>Its whole length.</summary>
        public float Length => Kind == BossIntroKind.Long ? d.introSeconds : d.shortSeconds;
        /// <summary>When the roar starts.</summary>
        public float RoarAt => Kind == BossIntroKind.Long ? d.roarAt : d.shortRoarAt;
        /// <summary>True once over: the fight starts.</summary>
        public bool Done => T >= Length;
        /// <summary>True on the tick the roar starts (sound, shake, music).</summary>
        public bool RoarFrame => prev < RoarAt && T >= RoarAt;
        /// <summary>True on the tick the bars start to slide out (long only).</summary>
        public bool BarsOutFrame => Kind == BossIntroKind.Long && prev < BarsOutAt && T >= BarsOutAt;
        float BarsOutAt => Mathf.Max(0f, d.introSeconds - d.barsOut);
        /// <summary>The camera shake of the roar.</summary>
        public float Shake => Kind == BossIntroKind.Long ? d.roarShake : d.shortShake;

        /// <summary>Advances <paramref name="dt"/> seconds.</summary>
        public void Tick(float dt) { prev = T; T += Mathf.Max(0f, dt); }

        /// <summary>The roar pose's weight (0..1): it builds up to the roar, holds, and relaxes before the end.</summary>
        public float Pose
        {
            get
            {
                float at = RoarAt, end = Kind == BossIntroKind.Long ? Mathf.Min(d.roarEnd, Length) : Mathf.Lerp(at, Length, 0.6f);
                float up = Kind == BossIntroKind.Long ? Mathf.Min(0.35f, at) : Mathf.Max(0.05f, at);
                if (T < at - up) return 0f;
                if (T < at) return Smooth((T - (at - up)) / up);
                if (T < end) return 1f;
                float relax = Mathf.Max(0.05f, Length - end);
                return 1f - Smooth((T - end) / relax);
            }
        }

        /// <summary>How much the camera frames the boss (0 the hero .. 1 the boss's framing); the short intro keeps it
        /// on the hero.</summary>
        public float Camera
        {
            get
            {
                if (Kind == BossIntroKind.Short) return 0f;
                float inK = Smooth(T / Mathf.Max(0.01f, d.cameraIn));
                float outK = Smooth((Length - T) / Mathf.Max(0.01f, d.cameraOut));
                return Mathf.Min(inK, outK);
            }
        }

        /// <summary>The title card's alpha (0 on the short intro).</summary>
        public float TitleAlpha
        {
            get
            {
                if (Kind == BossIntroKind.Short) return 0f;
                float t = T - d.titleAt, f = Mathf.Max(0.01f, d.titleFade);
                if (t < 0f) return 0f;
                if (t < f) return t / f;
                if (t < f + d.titleHold) return 1f;
                return Mathf.Clamp01(1f - (t - f - d.titleHold) / f);
            }
        }

        /// <summary>How far into the card (0..1 over fade-in and hold): the name's slow drift reads it.</summary>
        public float TitleProgress => Mathf.Clamp01((T - d.titleAt) / Mathf.Max(0.01f, d.titleFade + d.titleHold));

        static float Smooth(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }
    }

    /// <summary>
    /// The killing blow's beat (pure), on real seconds: hitstop, slow motion, a stepped white flash, the burst and the
    /// barriers opening. <see cref="TimeScale"/> is what the world's clock runs at meanwhile.
    /// </summary>
    public sealed class BossDeathTimeline
    {
        readonly BossStageDef d;
        float prev;

        /// <summary>Starts on the killing blow.</summary>
        public BossDeathTimeline(BossStageDef def) { d = def ?? new BossStageDef(); }

        /// <summary>Real seconds since the blow.</summary>
        public float T { get; private set; }
        /// <summary>When the slow motion ends and the clock is back at 1.</summary>
        public float SlowEnd => d.hitstop + d.slowSeconds + d.slowEase;
        /// <summary>When everything of the beat has happened.</summary>
        public float Length => Mathf.Max(SlowEnd, Mathf.Max(d.burstAt, Mathf.Max(d.barriersOpenAt, d.flashSeconds)));
        /// <summary>True once over (the boss's own defeat animation carries on).</summary>
        public bool Done => T >= Length;
        /// <summary>True on the tick the body bursts.</summary>
        public bool BurstFrame => prev < d.burstAt && T >= d.burstAt;
        /// <summary>True once the barriers may open.</summary>
        public bool BarriersOpen => T >= d.barriersOpenAt;

        /// <summary>Advances <paramref name="realDt"/> real seconds.</summary>
        public void Tick(float realDt) { prev = T; T += Mathf.Max(0f, realDt); }

        /// <summary>The world's time scale now: 0 during the hitstop, <c>slowScale</c> in the slow motion, easing back to 1.</summary>
        public float TimeScale => ScaleAt(T);

        /// <summary>The time scale at <paramref name="t"/> real seconds after the blow.</summary>
        public float ScaleAt(float t)
        {
            if (t < d.hitstop) return 0f;
            if (t < d.hitstop + d.slowSeconds) return d.slowScale;
            float e = d.slowEase <= 0f ? 1f : Mathf.Clamp01((t - d.hitstop - d.slowSeconds) / d.slowEase);
            return Mathf.Lerp(d.slowScale, 1f, e);
        }

        /// <summary>The flash's alpha now (stepped: it falls from <c>flashPeak</c> to 0 in <c>flashSteps</c> flat steps).</summary>
        public float Flash => FlashAt(T);

        /// <summary>The flash's alpha at <paramref name="t"/>.</summary>
        public float FlashAt(float t)
        {
            if (t < 0f || t >= d.flashSeconds || d.flashSteps < 1) return 0f;
            int step = Mathf.FloorToInt(t / d.flashSeconds * d.flashSteps);
            return d.flashPeak * (d.flashSteps - step) / d.flashSteps;
        }
    }

    /// <summary>One barrier's state.</summary>
    public enum BarrierState
    {
        /// <summary>Down: the door can be used.</summary>
        Open,
        /// <summary>Wanted shut but the hero stands in it: it waits until the doorway is clear (never shuts on him).</summary>
        Waiting,
        /// <summary>Up: the door is sealed.</summary>
        Closed,
    }

    /// <summary>
    /// The arena's barriers (pure). The rule (developer, 2026-12-05): they are shut ONLY while the boss is there, alive
    /// and the fight engaged. The boss beaten: open, and they stay open for good. The golem dies: everything resets
    /// (open; the room reloads with the boss waiting). A loaded save: open. A barrier never shuts on the hero: while he
    /// stands in its doorway it waits.
    /// </summary>
    public sealed class ArenaBarrierRules
    {
        BarrierState[] states;

        /// <summary>Barriers for <paramref name="count"/> doors, all open.</summary>
        public ArenaBarrierRules(int count) { states = new BarrierState[Mathf.Max(0, count)]; }

        /// <summary>Number of doors.</summary>
        public int Count => states.Length;
        /// <summary>True once the boss of this room fell: the barriers never shut again.</summary>
        public bool Cleared { get; private set; }
        /// <summary>The state of door <paramref name="i"/>.</summary>
        public BarrierState this[int i] => states[i];
        /// <summary>True when any door is shut.</summary>
        public bool AnyClosed { get { foreach (var s in states) if (s == BarrierState.Closed) return true; return false; } }

        /// <summary>True when the rule wants the doors shut.</summary>
        public static bool Want(bool bossPresent, bool engaged, bool alive) => bossPresent && engaged && alive;

        /// <summary>Everything open, as a fresh room (the golem died; a save was loaded).</summary>
        public void Reset() { for (int i = 0; i < states.Length; i++) states[i] = BarrierState.Open; Cleared = false; }

        /// <summary>
        /// One frame: <paramref name="bossPresent"/> (a boss in the room, not a corpse), <paramref name="engaged"/> (the
        /// fight started), <paramref name="alive"/> (it has not fallen), <paramref name="heroIn"/>(i) (the hero's body
        /// overlaps door i's barrier). Returns true when any barrier changed.
        /// </summary>
        public bool Tick(bool bossPresent, bool engaged, bool alive, Func<int, bool> heroIn)
        {
            if (bossPresent && engaged && !alive) Cleared = true;
            bool want = !Cleared && Want(bossPresent, engaged, alive);
            bool changed = false;
            for (int i = 0; i < states.Length; i++)
            {
                var next = !want ? BarrierState.Open
                    : states[i] == BarrierState.Closed ? BarrierState.Closed
                    : heroIn != null && heroIn(i) ? BarrierState.Waiting : BarrierState.Closed;
                if (next != states[i]) { states[i] = next; changed = true; }
            }
            return changed;
        }
    }
}
