using System;
using System.Globalization;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    // The achievements in play (design/sistemas/logros.md): the sensors that move the global counters (deaths, falls
    // into the water, punches at nothing, things broken, standing still by the friend, a boss without a hit...), the check
    // of every achievement against the save and the profile, and the notice in the corner. The rules are in
    // Nucleo.Gameplay.Achievements; the data in Resources/logros.json; the profile in AchievementStore.
    public sealed partial class ZoneGame
    {
        AchievementWorld achWorld;
        readonly AchievementToast achToast = new();
        readonly WaterEntryCounter achWater = new();
        readonly StillTimer achStill = new();
        readonly FlawlessFight achFight = new();
        bool achBossEngaged;
        float achCheckT;
        string achToastArg; float achToastAt = -1f;

        /// <summary>The world's totals for the "everything" achievements (counted once from the zones).</summary>
        public AchievementWorld AchWorld => achWorld ??= AchievementWorld.From(zones, MapProgressDef.FromJson(Resources.Load<TextAsset>("mapa-progreso")?.text), vetaCatalog?.vetas.Length ?? 0);

        /// <summary>Reads the QA arguments of the achievements (the profile itself loads on first use). Captures:
        /// <c>-nucleoAchGot ID,ID</c> marks them earned, <c>-nucleoAchCount name=n,name=n</c> sets counters (both only in
        /// memory: an unattended run never writes the profile), <c>-nucleoAchToast ID[,ID]</c> shows their notices from
        /// <c>-nucleoAchToastAt s</c> (default 1).</summary>
        void AchievementsInit()
        {
            var p = AchievementStore.Current;
            foreach (var id in ArgValue("-nucleoAchGot", "").Split(',', StringSplitOptions.RemoveEmptyEntries)) p.Earn(id.Trim());
            foreach (var kv in ArgValue("-nucleoAchCount", "").Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = kv.Split('=');
                if (parts.Length == 2 && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) p.Set(parts[0].Trim(), n);
            }
            achToastArg = ArgValue("-nucleoAchToast", "");
            if (!string.IsNullOrEmpty(achToastArg))
                achToastAt = float.Parse(ArgValue("-nucleoAchToastAt", "1"), CultureInfo.InvariantCulture);
            foreach (var w in Validate(AchievementStore.List)) Debug.LogWarning("[Achievements] logros.json: " + w);
            if (!title.Open) AchievementsPrime();
        }

        /// <summary>A save was just loaded (or forced by QA arguments): what it already holds goes into the profile without a
        /// notice. Only what happens from here on is news (an old save does not greet the player with a burst of notices,
        /// and a capture started with keys does not show one in its corner).</summary>
        void AchievementsPrime()
        {
            if (state == null) return;
            achCheckT = 0f;
            int n = Achievements.Evaluate(AchievementStore.List, new AchievementContext(state, AchievementStore.Current, AchWorld)).Count;
            if (n > 0) { Debug.Log($"[Achievements] {n} already held by the save"); AchievementStore.Save(); }
        }

        static System.Collections.Generic.IEnumerable<string> Validate(AchievementList l)
        {
            foreach (var a in l.achievements)
            {
                if (a?.all == null || a.all.Length == 0) { yield return (a?.id ?? "?") + " has no condition"; continue; }
                foreach (var c in a.all)
                    if (Array.IndexOf(Achievements.Types, c.type) < 0) yield return $"{a.id}: unknown condition type '{c.type}'";
            }
        }

        /// <summary>Adds <paramref name="by"/> to the global counter <paramref name="counter"/> and checks the achievements
        /// at once. Called by the rooms' things too (a wall shattered: "romper").</summary>
        public void CountAchievement(string counter, int by = 1)
        {
            AchievementStore.Current.Add(counter, by);
            AchievementsCheck();
            AchievementStore.Save();
        }

        /// <summary>Checks every achievement against the save being played and the profile; the new ones are saved into
        /// the profile and their notices queued.</summary>
        void AchievementsCheck()
        {
            if (title.Open || state == null) return;
            achCheckT = 0f;
            var got = Achievements.Evaluate(AchievementStore.List, new AchievementContext(state, AchievementStore.Current, AchWorld));
            if (got.Count == 0) return;
            foreach (var a in got) { achToast.Push(a); Debug.Log($"[Achievements] earned {a.id} t={ShotClock:F2}"); }
            AchievementStore.Save();
        }

        /// <summary>Every frame out of the title (play, the told scenes, the credits): the periodic check, the QA notices
        /// and the notice's clock.</summary>
        void AchievementsFrame()
        {
            float dt = Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            var tuning = AchievementStore.List.tuning;
            if ((achCheckT += dt) >= tuning.checkSeconds) AchievementsCheck();
            if (achToastAt >= 0f && ShotClock >= achToastAt)
            {
                achToastAt = -1f;
                foreach (var id in achToastArg.Split(',', StringSplitOptions.RemoveEmptyEntries)) achToast.Push(AchievementStore.List.Find(id.Trim()));
            }
            var came = achToast.Tick(dt, tuning);
            if (came != null) Nucleo.Audio.NucleoAudio.Ui(tuning.sound, tuning.soundVolume);
        }

        /// <summary>The sensors of free play (called with the other per-frame ticks): water, standing by the friend, a
        /// boss fight's start.</summary>
        void AchievementsSense()
        {
            if (giant == null || room == null) return;
            var tuning = AchievementStore.List.tuning;
            float dt = Time.deltaTime;
            if (achWater.Step(giant.InWater, dt, tuning.waterRearmSeconds)) CountAchievement("agua");

            // still by the friend: no input at all, near him, nothing open (dt is 0 while paused)
            var inp = giant.LastInput;
            bool idle = Mathf.Abs(inp.move) < 0.1f && Mathf.Abs(inp.vertical) < 0.1f && !inp.jumpHeld && !inp.punchPressed && !inp.chargeHeld && !inp.ramPressed && !inp.interactHeld && !inp.throwPressed;
            bool near = false;
            if (idle && !showMap && !vetaScreen.Open && !shopScreen.Open && !rootScreen.Open)
                foreach (var e in room.Entities)
                    if (e is FriendEntity && e.gameObject.activeInHierarchy)
                    {
                        var c = e.WorldBounds.center; var g = giant.BodyBounds.center;
                        if (Mathf.Abs(c.x - g.x) <= tuning.stillFriendRadius && Mathf.Abs(c.y - g.y) <= tuning.stillFriendRadius) { near = true; break; }
                    }
            if (achStill.Step(idle && near, dt, tuning.stillFriendSeconds)) CountAchievement("quieto_amigo");

            // a boss fight starts (again after a death: clean)
            bool engaged = guardian != null && guardian.Engaged && !guardian.Defeated;
            if (engaged && !achBossEngaged) achFight.Engage();
            if (guardian == null) achFight.Reset();
            achBossEngaged = engaged;
        }

        /// <summary>The golem died: one more death for the profile and for this save.</summary>
        void AchievementDied()
        {
            if (state != null) state.deaths++;
            CountAchievement("muertes");
        }

        /// <summary>The boss fell: was it without a hit?</summary>
        void AchievementBossDown()
        {
            if (achFight.Defeated()) CountAchievement("jefe_intacto");
        }

        void DrawAchievementToast()
        {
            if (title.Open || NoHud) return;
            achToast.Draw();
        }
    }
}
