using Nucleo.Gameplay;
using UnityEngine;

// Scene side of the "don't hug the boss" answer (Gameplay/CrowdGuard.cs; Story: jefes-castigo): ticks the guard, hurts
// and knocks the hero back during the burst, plays the burst (quake at his feet, shake, sound) and reports the danger
// to the QA fight pilot. Each boss draws the warning in its own language (glow, pose) from TelegraphProgress.

namespace Nucleo.World
{
    /// <summary>Runs a <see cref="CrowdGuard"/> for one boss.</summary>
    public sealed class CrowdGuardDriver
    {
        readonly ZoneGame game;
        readonly float bodyHalf;
        readonly string tag;
        bool hit;

        /// <summary>The pure guard.</summary>
        public CrowdGuard Guard { get; }

        /// <summary>A driver for a boss of body half width <paramref name="bodyHalf"/>; <paramref name="tag"/> prefixes the logs.</summary>
        public CrowdGuardDriver(ZoneGame game, CrowdGuardConfig config, float bodyHalf, string tag)
        {
            this.game = game; this.bodyHalf = bodyHalf; this.tag = tag;
            Guard = new CrowdGuard(config);
        }

        /// <summary>True while the answer runs: the boss skips its own mind this frame.</summary>
        public bool Busy => Guard.Busy;
        /// <summary>Warning progress in [0, 1] (0 outside it), for the boss's own warning look.</summary>
        public float Warn => Guard.TelegraphProgress;

        /// <summary>A punch landed.</summary>
        public void NoteHit() => Guard.NoteHit();

        /// <summary>A punch while he is braced: a spark and a clang, no damage. Returns true if it was deflected.</summary>
        public bool Deflect(float bossX, float y, int punchFacing)
        {
            if (!Guard.Braced) return false;
            Clang(bossX, y, punchFacing, $"braced, crowd {Guard.State}");
            return true;
        }

        /// <summary>A punch that clangs off his body (braced, or a phase transition: Gameplay/BossRhythm.cs): a spark on
        /// the side it came from, the rebound sound (<c>crowd.deflectSound</c>) and a small shake; no damage.</summary>
        public void Clang(float bossX, float y, int punchFacing, string why)
        {
            game.Fx.Play("hit-spark", new Vector3(bossX - punchFacing * bodyHalf * 1.1f, y, 0f), 1.2f, punchFacing < 0, -1.3f);
            Sfx(Guard.Config.deflectSound, Guard.Config.deflectVolume, bossX, y);
            game.Shake(0.04f);
            Debug.Log($"[{tag}] deflect ({why})");
        }

        /// <summary>Stops it (defeat).</summary>
        public void Cancel() => Guard.Cancel();

        /// <summary>Advances the answer. Returns <see cref="Busy"/>.</summary>
        public bool Tick(float dt, float bossX, float floorY, bool canStart)
        {
            var before = Guard.State;
            var hero = game.PlayerPosition;
            if (Guard.Tick(dt, CrowdGuard.Gap(hero.x, bossX, bodyHalf), canStart))
            {
                hit = false;
                Debug.Log($"[{tag}] telegraph crowd t={Time.time:F2} tel={Guard.TelegraphTime:F2}");
                Sfx(Guard.Config.warnSound, Guard.Config.warnVolume, bossX, floorY);
            }
            if (Guard.State == CrowdGuardState.Burst && before != CrowdGuardState.Burst)
            {
                Debug.Log($"[{tag}] crowd burst t={Time.time:F2}");
                game.Shake(0.15f);
                Sfx(Guard.Config.burstSound, Guard.Config.burstVolume, bossX, floorY);
                float r = bodyHalf + Guard.Config.reach;
                game.Fx.Play("boss-quake", new Vector3(bossX, floorY, 0f), 0.9f, false, -1.1f);
                game.Fx.Play("dust-poof", new Vector3(bossX - r * 0.7f, floorY, 0f), 1f, true, -1.1f);
                game.Fx.Play("dust-poof", new Vector3(bossX + r * 0.7f, floorY, 0f), 1f, false, -1.1f);
            }
            if (Guard.Hurts && !hit)
            {
                var b = game.PlayerBounds;
                if (Guard.Area(bossX, bodyHalf, floorY).Overlaps(new Rect(b.min.x, b.min.y, b.size.x, b.size.y)))
                {
                    hit = true;
                    game.HurtPlayer(bossX, Mathf.Max(1, Guard.Config.damage));
                }
            }
            if (BossHazards.Active && (Guard.State is CrowdGuardState.Telegraph or CrowdGuardState.Burst))
                BossHazards.Report(Time.frameCount, 90, Guard.Area(bossX, bodyHalf, floorY), Guard.TimeToBurst,
                    Guard.State == CrowdGuardState.Burst ? Mathf.Max(0.02f, Guard.Config.active - Guard.StateTime) : Guard.Config.active);
            return Guard.Busy;
        }

        static void Sfx(string name, float volume, float x, float y)
        {
            if (string.IsNullOrEmpty(name)) return;
            Nucleo.Audio.NucleoAudio.Current?.Play(name, new Vector3(x, y, 0f), volume);
        }
    }
}
