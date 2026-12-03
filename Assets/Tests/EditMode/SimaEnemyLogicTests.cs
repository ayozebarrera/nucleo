using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>La Sima's root bat (docs/enemigos.md, "Enemigo de La Sima"): the shipped tuning keeps the fairness rules
    /// (telegraph ≥ 0.4 s, one heart, one hit, a punish window); it only wakes for a golem below its perch; the swoop is a
    /// U through the golem's height; the full cycle hangs → wakes → swoops → flutters → flies back → hangs.</summary>
    public sealed class SimaEnemyLogicTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/enemigos.json";
        static MurcielagoTuning Shipped() => EnemyCatalog.FromJson(File.ReadAllText(ConfigPath)).murcielago;
        const float Dt = 0.02f;
        static readonly Vector2 Perch = new(10f, 20f);

        static void Run(BatBrain b, float seconds, Vector2 golem, System.Func<Vector2, bool> solid = null)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Dt) b.Tick(Dt, golem, solid);
        }

        // Ticks until the brain is in phase (at most 10 s); returns the time it took.
        static float Until(BatBrain b, AttackPhase phase, Vector2 golem)
        {
            float t = 0f;
            while (b.Cycle.Phase != phase && t < 10f) { b.Tick(Dt, golem); t += Dt; }
            Assert.AreEqual(phase, b.Cycle.Phase);
            return t;
        }

        // ---------------------------------------------------------------- shipped data
        [Test]
        public void ShippedConfig_Bat_MatchesSpec()
        {
            var m = Shipped();
            Assert.AreEqual(1, m.hits);
            Assert.AreEqual(1, m.damage);
            Assert.GreaterOrEqual(m.telegraph, EnemyCatalog.MinTelegraph);
            Assert.Greater(m.recover, 0.5f, "a punish window after the swoop");
            Assert.Greater(m.swoopTime, 0f);
            Assert.LessOrEqual(m.swoopMinHalf, m.swoopMaxHalf);
            Assert.IsNotEmpty(m.paint);
        }

        [Test]
        public void Telegraph_NeverUnderMinimum()
        {
            var m = new MurcielagoTuning { telegraph = 0.1f };
            Assert.AreEqual(EnemyCatalog.MinTelegraph, BatRules.Telegraph(m), 1e-5f);
            var b = new BatBrain(m, Perch, 1);
            Assert.AreEqual(EnemyCatalog.MinTelegraph, b.Cycle.TelegraphTime, 1e-5f);
        }

        // ---------------------------------------------------------------- trigger
        [Test]
        public void Triggers_OnlyBelowThePerch_AndWithinRange()
        {
            var m = Shipped();
            Assert.IsTrue(BatRules.Triggers(m, Perch, Perch + new Vector2(m.triggerRange - 0.1f, -5f)));
            Assert.IsFalse(BatRules.Triggers(m, Perch, Perch + new Vector2(m.triggerRange + 0.1f, -5f)), "too far aside");
            Assert.IsFalse(BatRules.Triggers(m, Perch, Perch + new Vector2(0f, 1f)), "above the perch");
            Assert.IsFalse(BatRules.Triggers(m, Perch, Perch + new Vector2(0f, -m.triggerDepth - 0.1f)), "too deep below");
        }

        [Test]
        public void GolemFar_KeepsHanging()
        {
            var b = new BatBrain(Shipped(), Perch, 1);
            Run(b, 3f, Perch + new Vector2(8f, -5f));
            Assert.AreEqual(AttackPhase.Ready, b.Cycle.Phase);
            Assert.IsTrue(b.Hanging);
            Assert.AreEqual(Perch, b.Position);
        }

        [Test]
        public void StartDelay_DoesNotWakeEarly()
        {
            var b = new BatBrain(Shipped(), Perch, 1, 0.5f);
            Run(b, 0.4f, Perch + new Vector2(0f, -5f));
            Assert.AreEqual(AttackPhase.Cooldown, b.Cycle.Phase);
            Assert.IsTrue(b.Hanging);
        }

        // ---------------------------------------------------------------- swoop shape
        [Test]
        public void Swoop_PassesThroughTheGolemsHeight_AtItsMiddle()
        {
            var m = Shipped();
            var golem = Perch + new Vector2(3f, -8f);
            var s = BatRules.Plan(m, Perch, golem, -1);
            Assert.AreEqual(1, s.Dir, "toward the golem");
            Assert.AreEqual(Perch, s.At(0f));
            Assert.AreEqual(golem.y, s.At(0.5f).y, 1e-4f);
            Assert.AreEqual(Perch.x + 3f, s.At(0.5f).x, 1e-4f);
            Assert.AreEqual(Perch.y - m.endDrop, s.At(1f).y, 1e-4f);
            Assert.AreEqual(Perch.x + 6f, s.At(1f).x, 1e-4f, "it rises on the far side");
        }

        [Test]
        public void Swoop_GolemRightBelow_StillSwingsAtLeastMinHalf_TowardFacing()
        {
            var m = Shipped();
            var s = BatRules.Plan(m, Perch, Perch + new Vector2(0f, -6f), -1);
            Assert.AreEqual(-1, s.Dir);
            Assert.AreEqual(Perch.x - m.swoopMinHalf, s.At(0.5f).x, 1e-4f);
        }

        [Test]
        public void Swoop_FarGolem_IsClampedToMaxHalf()
        {
            var m = Shipped();
            var s = BatRules.Plan(m, Perch, Perch + new Vector2(-20f, -6f), 1);
            Assert.AreEqual(-1, s.Dir);
            Assert.AreEqual(Perch.x - m.swoopMaxHalf, s.At(0.5f).x, 1e-4f);
        }

        // ---------------------------------------------------------------- full cycle
        [Test]
        public void GolemBelow_Wakes_Swoops_Flutters_FliesBack_HangsAgain()
        {
            var m = Shipped();
            var b = new BatBrain(m, Perch, 1);
            var golem = Perch + new Vector2(-2f, -8f);
            Assert.AreEqual(AttackPhase.Telegraph, b.Tick(Dt, golem));
            Assert.AreEqual(-1, b.Facing, "it looks at the golem");
            Assert.IsTrue(b.Hanging, "it wakes still hanging");
            Run(b, m.telegraph - 3 * Dt, golem);
            Assert.AreEqual(AttackPhase.Telegraph, b.Cycle.Phase, "the wake lasts the whole telegraph");
            Assert.AreEqual(Perch, b.Position);
            Assert.LessOrEqual(Until(b, AttackPhase.Active, golem), 4 * Dt);
            Assert.IsFalse(b.Hanging);
            Run(b, m.swoopTime * 0.5f, golem);
            Assert.Less(b.Position.y, Perch.y - 4f, "deep in the swoop");
            Assert.AreEqual(m.swoopTime * 0.5f, Until(b, AttackPhase.Recover, golem), 3 * Dt);
            var end = b.Position;
            Run(b, m.recover - 3 * Dt, golem);
            Assert.AreEqual(AttackPhase.Recover, b.Cycle.Phase);
            Assert.AreEqual(end, b.Position, "it flutters in place: the punish window");
            Assert.LessOrEqual(Until(b, AttackPhase.Cooldown, golem), 4 * Dt);
            Run(b, 10f, Perch + new Vector2(30f, -5f));
            Assert.AreEqual(Perch, b.Position);
            Assert.IsTrue(b.Hanging);
            Assert.AreEqual(AttackPhase.Ready, b.Cycle.Phase);
        }

        [Test]
        public void Swoop_IntoRock_EndsEarly_AndRecovers()
        {
            var m = Shipped();
            var b = new BatBrain(m, Perch, 1);
            var golem = Perch + new Vector2(2f, -8f);
            b.Tick(Dt, golem);
            Run(b, m.telegraph + Dt, golem);
            Assert.AreEqual(AttackPhase.Active, b.Cycle.Phase);
            System.Func<Vector2, bool> floor = p => p.y < Perch.y - 3f; // rock 3 m under the perch
            float t = 0f;
            while (b.Cycle.Phase == AttackPhase.Active && t < 5f) { b.Tick(Dt, golem, floor); t += Dt; }
            Assert.AreEqual(AttackPhase.Recover, b.Cycle.Phase);
            Assert.Less(t, m.swoopTime * 0.5f, "it stops at the rock, before the bottom of the arc");
            Assert.GreaterOrEqual(b.Position.y, Perch.y - 3f, "never inside the rock");
        }

        [Test]
        public void Hit_DuringSwoop_Cancels_AndItFliesBack()
        {
            var m = Shipped();
            var b = new BatBrain(m, Perch, 1);
            var golem = Perch + new Vector2(2f, -8f);
            b.Tick(Dt, golem);
            Run(b, m.telegraph + 0.3f, golem);
            Assert.AreEqual(AttackPhase.Active, b.Cycle.Phase);
            b.OnHit();
            Assert.AreEqual(AttackPhase.Cooldown, b.Cycle.Phase);
            Run(b, 10f, Perch + new Vector2(30f, -5f));
            Assert.IsTrue(b.Hanging);
        }

        [Test]
        public void ReturningBat_DoesNotWake_UntilBackAtThePerch()
        {
            var m = Shipped();
            m.cooldown = 0f; // the cooldown ends before it is home
            var b = new BatBrain(m, Perch, 1);
            var golem = Perch + new Vector2(2f, -8f);
            b.Tick(Dt, golem);
            Run(b, m.telegraph + m.swoopTime + m.recover + 0.1f, golem);
            Assert.IsFalse(b.Hanging);
            b.Tick(Dt, golem);
            Assert.AreNotEqual(AttackPhase.Telegraph, b.Cycle.Phase, "it only wakes while hanging");
        }

        [Test]
        public void Push_WhileHanging_DoesNotMoveIt()
        {
            var b = new BatBrain(Shipped(), Perch, 1);
            b.Push(new Vector2(1f, 0f));
            Assert.AreEqual(Perch, b.Position);
        }
    }
}
