using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Enemies of Los Hornos and Las Ruinas (docs/enemigos.md, "Enemigos de Los Hornos y Las Ruinas"): shipped
    /// tuning; the escoria's swell, hop and ember patch; the centinela's guarded front, slow turn and kick.</summary>
    public sealed class ZoneEnemyLogicTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/enemigos.json";
        static EnemyCatalog Shipped() => EnemyCatalog.FromJson(File.ReadAllText(ConfigPath));
        const float Dt = 0.02f;

        static void Run(SlagBrain b, float seconds, Vector2 self, Vector2 golem)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Dt) b.Tick(Dt, self, golem);
        }

        static void Run(SentinelBrain b, float seconds, Vector2 self, Vector2 golem)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Dt) b.Tick(Dt, self, golem);
        }

        static Bounds Box(float x, float y, float w, float h) => new(new Vector3(x, y + h * 0.5f, 0f), new Vector3(w, h, 1f));

        // ---------------------------------------------------------------- shipped data
        [Test]
        public void ShippedConfig_Escoria_MatchesSpec()
        {
            var e = Shipped().escoria;
            Assert.AreEqual(2, e.hits);
            Assert.AreEqual(1, e.damage);
            Assert.GreaterOrEqual(e.telegraph, EnemyCatalog.MinTelegraph);
            Assert.Greater(e.hopMax, 0f);
            Assert.Greater(e.emberLife, 0f);
            Assert.Greater(e.recover, 0f);
            Assert.IsNotEmpty(e.paint);
        }

        [Test]
        public void ShippedConfig_Centinela_MatchesSpec()
        {
            var c = Shipped().centinela;
            Assert.AreEqual(3, c.hits);
            Assert.AreEqual(1, c.damage);
            Assert.GreaterOrEqual(c.telegraph, EnemyCatalog.MinTelegraph);
            Assert.Greater(c.turnTime, 0f);
            Assert.Greater(c.stompBounce, 0f);
            Assert.Less(c.attackRange, c.sightRange);
            Assert.IsNotEmpty(c.paint);
        }

        // ---------------------------------------------------------------- escoria
        [Test]
        public void Slag_GolemNear_TelegraphsAtLeastMinimumThenHops()
        {
            var t = new EscoriaTuning { telegraph = 0.1f };
            var b = new SlagBrain(t, 1);
            var e = b.Tick(Dt, Vector2.zero, new Vector2(-3f, 0f));
            Assert.AreEqual(AttackPhase.Telegraph, e);
            Assert.AreEqual(-1, b.Facing);
            Run(b, EnemyCatalog.MinTelegraph - 0.05f, Vector2.zero, new Vector2(-3f, 0f));
            Assert.AreEqual(AttackPhase.Telegraph, b.Cycle.Phase);
            Run(b, 0.1f, Vector2.zero, new Vector2(-3f, 0f));
            Assert.AreEqual(AttackPhase.Active, b.Cycle.Phase);
        }

        [Test]
        public void Slag_GolemFar_KeepsCreeping()
        {
            var b = new SlagBrain(new EscoriaTuning(), 1);
            Run(b, 2f, Vector2.zero, new Vector2(20f, 0f));
            Assert.AreEqual(AttackPhase.Ready, b.Cycle.Phase);
            Assert.IsTrue(b.Creeping);
        }

        [Test]
        public void Slag_HopTarget_ClampedToMax()
        {
            Assert.AreEqual(4f, SlagRules.HopTarget(0f, 10f, 4f), 1e-5f);
            Assert.AreEqual(-2f, SlagRules.HopTarget(0f, -2f, 4f), 1e-5f);
        }

        [Test]
        public void Slag_HopArc_StartsAndEndsOnFloorPeaksInMiddle()
        {
            Assert.AreEqual(0f, SlagRules.HopAt(0f, 4f, 0f, 1.6f, 0f).y, 1e-5f);
            Assert.AreEqual(0f, SlagRules.HopAt(0f, 4f, 0f, 1.6f, 1f).y, 1e-5f);
            var mid = SlagRules.HopAt(0f, 4f, 0f, 1.6f, 0.5f);
            Assert.AreEqual(1.6f, mid.y, 1e-5f);
            Assert.AreEqual(2f, mid.x, 1e-5f);
        }

        [Test]
        public void Slag_Embers_BurnOnlyWhileLitAndTouching()
        {
            var t = new EscoriaTuning { emberWidth = 1.6f, emberHeight = 0.5f, emberLife = 1.6f };
            var patch = SlagRules.EmberPatch(0f, 0f, t);
            var golemOn = Box(0.5f, 0f, 1.6f, 2.6f);
            var golemAside = Box(3f, 0f, 1.6f, 2.6f);
            var golemAbove = Box(0f, 1f, 1.6f, 2.6f);
            Assert.IsTrue(SlagRules.EmbersBurn(patch, 0.1f, t.emberLife, golemOn));
            Assert.IsFalse(SlagRules.EmbersBurn(patch, 1.7f, t.emberLife, golemOn));
            Assert.IsFalse(SlagRules.EmbersBurn(patch, 0.1f, t.emberLife, golemAside));
            Assert.IsFalse(SlagRules.EmbersBurn(patch, 0.1f, t.emberLife, golemAbove));
        }

        [Test]
        public void Slag_HitDuringSwell_CancelsHop()
        {
            var b = new SlagBrain(new EscoriaTuning(), 1);
            b.Tick(Dt, Vector2.zero, new Vector2(2f, 0f));
            b.OnHit();
            Assert.AreEqual(AttackPhase.Cooldown, b.Cycle.Phase);
        }

        // ---------------------------------------------------------------- centinela
        [Test]
        public void Sentinel_FrontPunch_Deflects_BackPunch_Lands()
        {
            Assert.IsFalse(SentinelRules.Takes(AttackPhase.Ready, GuardState.Watch, 1, 0f, 1f, false));
            Assert.IsFalse(SentinelRules.Takes(AttackPhase.Ready, GuardState.Watch, 1, 0f, 0f, false));
            Assert.IsTrue(SentinelRules.Takes(AttackPhase.Ready, GuardState.Watch, 1, 0f, -1f, false));
        }

        [Test]
        public void Sentinel_OpenFromAbove_WhileTurning_AndRecovering()
        {
            Assert.IsTrue(SentinelRules.Takes(AttackPhase.Ready, GuardState.Watch, 1, 0f, 1f, true));
            Assert.IsTrue(SentinelRules.Takes(AttackPhase.Ready, GuardState.Turning, 1, 0f, 1f, false));
            Assert.IsTrue(SentinelRules.Takes(AttackPhase.Recover, GuardState.Watch, 1, 0f, 1f, false));
        }

        [Test]
        public void Sentinel_GolemBehind_TurnsSlowly()
        {
            var t = new CentinelaTuning { turnTime = 0.7f, attackRange = 0.5f };
            var b = new SentinelBrain(t, 1);
            b.Tick(Dt, Vector2.zero, new Vector2(-3f, 0f));
            Assert.AreEqual(GuardState.Turning, b.State);
            Assert.AreEqual(1, b.Facing);
            Run(b, 0.5f, Vector2.zero, new Vector2(-3f, 0f));
            Assert.AreEqual(1, b.Facing, "still turning: its front has not come round yet");
            Run(b, 0.3f, Vector2.zero, new Vector2(-3f, 0f));
            Assert.AreEqual(-1, b.Facing);
            Assert.AreEqual(GuardState.Watch, b.State);
        }

        [Test]
        public void Sentinel_GolemCloseInFront_KicksAfterTelegraph()
        {
            var t = new CentinelaTuning { telegraph = 0.6f, kick = 0.3f };
            var b = new SentinelBrain(t, 1);
            var e = b.Tick(Dt, Vector2.zero, new Vector2(1.5f, 0f));
            Assert.AreEqual(AttackPhase.Telegraph, e);
            Run(b, 0.55f, Vector2.zero, new Vector2(1.5f, 0f));
            Assert.AreEqual(AttackPhase.Telegraph, b.Cycle.Phase);
            Run(b, 0.1f, Vector2.zero, new Vector2(1.5f, 0f));
            Assert.AreEqual(AttackPhase.Active, b.Cycle.Phase);
        }

        [Test]
        public void Sentinel_DoesNotTurnMidAttack()
        {
            var b = new SentinelBrain(new CentinelaTuning(), 1);
            b.Tick(Dt, Vector2.zero, new Vector2(1.5f, 0f));
            Run(b, 0.2f, Vector2.zero, new Vector2(-1.5f, 0f));
            Assert.AreEqual(1, b.Facing);
            Assert.AreNotEqual(GuardState.Turning, b.State);
        }

        [Test]
        public void Sentinel_KickReach_OnlyInFront()
        {
            var body = Box(0f, 0f, 1.5f, 2f);
            Assert.IsTrue(SentinelRules.KickReaches(body, 1, Box(1.8f, 0f, 1.6f, 2.6f), 1.2f, 1.6f));
            Assert.IsFalse(SentinelRules.KickReaches(body, 1, Box(-1.8f, 0f, 1.6f, 2.6f), 1.2f, 1.6f));
        }

        [Test]
        public void Sentinel_WatchesGolemInFront_AdvancesUntilKickRange()
        {
            var b = new SentinelBrain(new CentinelaTuning { attackRange = 2.4f, sightRange = 7f }, 1);
            b.Tick(Dt, Vector2.zero, new Vector2(5f, 0f));
            Assert.AreEqual(GuardState.Watch, b.State);
            Assert.IsTrue(b.Walking, "a watched golem out of reach: it advances");
            b.TurnWalk(-1);
            Assert.AreEqual(1, b.Facing, "an edge never turns its front away from a watched golem");
        }

        [Test]
        public void Sentinel_GolemOutOfSight_Patrols()
        {
            var b = new SentinelBrain(new CentinelaTuning(), 1);
            Run(b, 1f, Vector2.zero, new Vector2(30f, 0f));
            Assert.AreEqual(GuardState.Patrol, b.State);
            Assert.IsTrue(b.Walking);
        }
    }
}
