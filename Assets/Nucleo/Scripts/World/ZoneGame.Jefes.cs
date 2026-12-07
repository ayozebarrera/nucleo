using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The bosses' shared stage (docs/enemigos.md, "Entrada, muerte y barreras de los jefes"), one system for all seven:
    /// <list type="bullet">
    /// <item>Intro on engage: control frozen, the camera frames the boss, cinema bars, the boss's roar pose
    /// (<see cref="IZoneBoss.IntroRoar"/>), the roar sound and shake, the boss music on the roar and the title card
    /// (name and subtitle, PixelUi). The first meeting of a save plays the long one; a rematch the short one
    /// (<see cref="BossIntroRules"/>, flag <c>BOSSINTRO:&lt;room&gt;</c>).</item>
    /// <item>Death on the killing blow: hitstop, slow motion, a stepped white flash (softer with the camera shake off),
    /// a strong shake, the music cut on a low boom, then the body comes apart in its material (<see cref="BossBurst"/>); the
    /// boss's own defeat animation and <see cref="OnBossDefeated"/> follow unchanged.</item>
    /// <item>Barriers: every exit of the room sealed while the boss is there, alive and engaged
    /// (<see cref="ArenaBarrierRules"/>, <see cref="ArenaBarrier"/>).</item>
    /// </list>
    /// Numbers: each boss's JSON, <c>stage</c> (<see cref="BossStageDef"/>). QA: <c>-nucleoBossIntro long|short</c> forces
    /// an intro; <c>-nucleoBossIntroAt &lt;s&gt;</c> holds the boss asleep until that capture time.
    /// </summary>
    public sealed partial class ZoneGame
    {
        BossIntroTimeline bossIntro;
        BossDeathTimeline bossDeath;
        bool bossDeathSeen; // the killing blow of this room's boss already played (one per load)
        ArenaBarrierRules barrierRules = new(0);
        readonly List<ArenaBarrier> barriers = new();

        /// <summary>The world's clock while a boss dies (hitstop, slow motion); 1 otherwise.</summary>
        float BossTimeScale => bossDeath != null ? bossDeath.TimeScale : 1f;

        /// <summary>True while the intro holds the player.</summary>
        public bool BossIntroRunning => bossIntro != null;

        float RealDt => Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;

        // A new room (or the title set): no intro, no death beat, the old barriers gone with the old room.
        // La copia (design/combate/jefes-mecanicas.md, N2): the golem's abilities as he uses them, for La Sombra to copy
        // in phase 3. Kept for the session (a retry after a death remembers what the golem did last).
        readonly HeroAbilityTrack heroAbilities = new();

        void NoteAbility(HeroAbility a)
        {
            var before = heroAbilities.Last;
            heroAbilities.Note(a);
            if (a != before && Arg("-nucleoPilot")) Debug.Log($"[Zone] ability {a} t={Time.time:F2} (copy: {heroAbilities.LastCombat})");
        }

        void BossStageReset()
        {
            if (bossIntro != null)
            {
                if (giant != null) giant.InputLocked = false;
                Cinema = new Letterbox(null); // the intro's bars never outlive their room
            }
            bossIntro = null; bossDeath = null; bossDeathSeen = false;
            barriers.Clear();
            barrierRules = new ArenaBarrierRules(0);
        }

        // After the boss is spawned: a barrier per exit, all open (a load, a retry after dying: always open).
        /// <summary>The pixel rig's colour camera (the one that draws the world), or null before it exists.</summary>
        internal Camera WorldCamera => rig != null ? rig.ColorCamera : null;

        void BuildBarriers(RoomDef def)
        {
            barriers.Clear();
            barrierRules = new ArenaBarrierRules(0);
            if (!def.boss || def.exits == null || room == null) return;
            var stage = guardian?.Stage;
            int i = 0;
            foreach (var e in def.exits)
            {
                if (e == null || string.IsNullOrEmpty(e.door)) continue;
                var r = ArenaBarrier.AreaFor(room.Grid, e.door[0], out char side);
                if (side == '?') { Debug.LogWarning($"[Jefe] {def.id}: door {e.door} on no edge, no barrier"); continue; }
                var b = new GameObject("ArenaBarrier_" + e.door).AddComponent<ArenaBarrier>();
                b.Build(this, room, kit, r, side, 17 + 5 * i++, stage);
                Debug.Log($"[Jefe] barrier door {e.door} side {side} cells x {r.xMin}-{r.xMax} y {r.yMin}-{r.yMax}");
                barriers.Add(b);
            }
            barrierRules = new ArenaBarrierRules(barriers.Count);
        }

        // The boss notices the hero: the intro starts (the fight engages at its end).
        void BeginBossIntro()
        {
            var st = guardian.Stage;
            string flag = BossIntroRules.SeenFlag(room.Def.id);
            var kind = BossIntroRules.Choose(state.Flag(flag), ArgValue("-nucleoBossIntro", ""));
            state.SetFlag(flag);
            Save(); // "seen" lives in the save: a retry or a reload gets the short one
            bossIntro = new BossIntroTimeline(st, kind);
            giant.InputLocked = true;
            if (kind == BossIntroKind.Long)
            {
                Cinema = new Letterbox(new LetterboxDef { px = st.barsPx, inSeconds = st.barsIn, outSeconds = st.barsOut, hudSeconds = 0.4f });
                Cinema.In();
            }
            Debug.Log($"[Jefe] intro {kind} {room.Def.id} at hero x={giant.transform.position.x:F1} t={ShotClock:F2}");
        }

        // Every frame of play: the intro, the killing blow, the barriers.
        void BossStageTick()
        {
            if (room == null) return;
            if (bossIntro != null)
            {
                if (guardian == null || guardian.Defeated) { EndBossIntro(false); }
                else
                {
                    bossIntro.Tick(Time.deltaTime);
                    guardian.IntroRoar = bossIntro.Pose;
                    giant.InputLocked = true;
                    if (bossIntro.RoarFrame) BossRoar();
                    if (bossIntro.BarsOutFrame) Cinema.Out();
                    if (bossIntro.Done) EndBossIntro(true);
                }
            }
            // the killing blow: health at 0 while the fight runs (a corpse loaded beaten is never engaged)
            if (guardian != null && guardian.Engaged && !bossDeathSeen && guardian.Health <= 0f) BeginBossDeath();
            if (bossDeath != null && !modal.Frozen)
            {
                bossDeath.Tick(RealDt);
                if (bossDeath.BurstFrame && guardian != null)
                {
                    // its fragments land on the arena floor (its feet) or plunge into the lake (L8)
                    float water = guardian is CrystalSerpent cs ? cs.WaterSurface : float.NaN;
                    BossBurst.Spawn(this, guardian.Focus, guardian.Stage, guardian.gameObject, guardian.transform.position.y, water);
                    Sfx("boss_burst", guardian.Focus, 1f);
                    (guardian as IBossBurstBody)?.OnBodyBurst();
                }
                if (bossDeath.Done) { bossDeath = null; Debug.Log($"[Jefe] death beat over t={ShotClock:F2}"); }
            }
            TickBarriers();
        }

        void BossRoar()
        {
            var st = guardian.Stage;
            var at = guardian.Focus;
            Sfx(st.roarSound, at, st.roarVolume);
            Shake(bossIntro.Shake);
            giant.Flinch(); // the roar makes the golem flinch
            Fx.Play("boss-quake", new Vector3(guardian.transform.position.x, guardian.transform.position.y, 0f), 1.2f);
            // the boss music starts ON the roar (audio-mix.json bossMusic)
            var am = Nucleo.Audio.NucleoAudio.Current;
            if (am != null)
            {
                bossMusic = new BossMusicTracker(am.Mix);
                am.SetMusic(bossMusic.Start(room.Def.id), bossIntro.Kind == BossIntroKind.Long ? 0.3f : am.Mix.bossMusicFade);
            }
            Debug.Log($"[Jefe] roar {st.roarSound} t={ShotClock:F2}");
        }

        void EndBossIntro(bool engage)
        {
            if (guardian != null) guardian.IntroRoar = -1f;
            if (Cinema.Shown) Cinema.Out();
            bossIntro = null;
            giant.InputLocked = talking != null || sceneLock;
            if (engage && guardian != null && !guardian.Defeated)
            {
                guardian.Engaged = true;
                Debug.Log($"[Zone] boss engaged at hero x={giant.transform.position.x:F1}");
            }
        }

        void BeginBossDeath()
        {
            bossDeathSeen = true;
            var st = guardian.Stage;
            bossDeath = new BossDeathTimeline(st);
            Shake(st.deathShake);
            var am = Nucleo.Audio.NucleoAudio.Current;
            am?.SetMusic(null, 0.06f); // the music cuts on the blow; OnBossDefeated brings the victory theme back
            Sfx(st.deathBoom, guardian.Focus, 1f);
            Debug.Log($"[Jefe] killing blow {room.Def.id} t={ShotClock:F2}");
        }

        void TickBarriers()
        {
            if (barriers.Count == 0) return;
            bool present = guardian != null && guardian.gameObject != null;
            bool engaged = present && guardian.Engaged;
            // alive until it falls; on the killing blow the arena opens with the burst (stage.barriersOpenAt)
            bool alive = present && ((guardian.Health > 0f && !guardian.Defeated) || (bossDeath != null && !bossDeath.BarriersOpen));
            var hero = room.transform.InverseTransformPoint(giant.BodyBounds.center);
            var half = giant.BodySize * 0.5f + new Vector2(0.2f, 0.2f);
            var heroRect = new Rect(hero.x - half.x, hero.y - half.y, half.x * 2f, half.y * 2f);
            if (!barrierRules.Tick(present, engaged, alive, i => barriers[i].Area.Overlaps(heroRect))) return;
            for (int i = 0; i < barriers.Count; i++)
            {
                bool shut = barrierRules[i] == BarrierState.Closed;
                if (barriers[i] != null) barriers[i].Set(shut);
            }
            Debug.Log($"[Jefe] barriers {(barrierRules.AnyClosed ? "shut" : "open")} ({string.Join(",", System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, barrierRules.Count), i => barrierRules[i].ToString()))}) t={ShotClock:F2}");
        }

        // The boss fell (OnBossDefeated): the arena is open for good, whatever happened before.
        void OpenBarriersForGood()
        {
            barrierRules.Tick(true, true, false, null);
            foreach (var b in barriers) if (b != null) b.Set(false);
        }

        /// <summary>The intro's camera: how much it frames the boss (0..1) and where.</summary>
        bool BossIntroFraming(out float k, out Vector3 focus)
        {
            k = 0f; focus = default;
            if (bossIntro == null || guardian == null) return false;
            k = bossIntro.Camera;
            var hero = giant.transform.position;
            focus = Vector3.Lerp(hero + Vector3.up * 1.2f, guardian.Focus, guardian.Stage.cameraBias);
            return k > 0f;
        }

        // The title card (PixelUi, design/arte/ui-estilo.md): the subtitle small in bone, the name in the kit's amber
        // title letters, the carved line with the crystal under it, on a soft dark band, just above the lower bar.
        void DrawBossTitle(float W, float H)
        {
            if (bossIntro == null || guardian == null) return;
            float a = bossIntro.TitleAlpha;
            if (a <= 0f) return;
            var st = guardian.Stage;
            string name = Loc.Or(st.title, Loc.RoomName(room.Def).ToUpperInvariant()), sub = Loc.Or(st.subtitle, "");
            const int big = 3;
            var ts = PixelUi.TitleSize(name, big);
            float subH = string.IsNullOrEmpty(sub) ? 0f : PixelUi.LineHeight + 6f;
            float block = subH + ts.y + 12f;
            float bottom = H - Cinema.Bar - 14f;
            float drift = Mathf.Round(3f * (1f - Mathf.SmoothStep(0f, 1f, bossIntro.TitleProgress)));
            float y0 = Mathf.Round(bottom - block) + drift;
            float band = block + 30f, top = y0 - 14f;
            for (int i = 0; i < 24; i++) // the shade: a soft horizontal band, darkest in the middle
            {
                float t = i / 23f, kk = 1f - Mathf.Abs(t * 2f - 1f);
                PixelUi.Fill(new Rect(0, Mathf.Round(top + t * band), W, Mathf.Ceil(band / 24f)), new Color(0f, 0f, 0f, 0.5f * Mathf.Sqrt(kk) * a));
            }
            if (subH > 0f) PixelUi.TextOutlinedCentered(W / 2f, y0, sub, PixelUi.Bone, 1, a);
            float ny = y0 + subH;
            PixelUi.Title(W / 2f, ny, name, big, 1f, a);
            float ly = ny + ts.y + 5f;
            float lw = Mathf.Round(Mathf.Max(ts.x * 0.55f, 80f) * Mathf.SmoothStep(0.2f, 1f, bossIntro.TitleProgress));
            float lx = Mathf.Round(W / 2f - lw / 2f);
            PixelUi.Fill(new Rect(lx, ly, lw, 1), new Color(PixelUi.Ink.r, PixelUi.Ink.g, PixelUi.Ink.b, a));
            PixelUi.Fill(new Rect(lx, ly + 1, lw, 1), new Color(0.24f, 0.23f, 0.2f, a));
            PixelUi.Crystal(Mathf.Round(W / 2f) - 3, ly - 3, false, a);
        }

        // The killing blow's flash: flat steps of warm white over the whole screen (softer when the player turned the
        // camera shake off, the game's comfort option; there is no separate flash option).
        void DrawBossFlash()
        {
            if (bossDeath == null) return;
            float f = bossDeath.Flash * (SettingsStore.Current.cameraShake ? 1f : 0.45f);
            if (f > 0f) PixelUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(1f, 0.98f, 0.92f, f));
        }
    }
}
