using System;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>La Cornisa's enemy (docs/enemigos.md, "Enemigo de La Cornisa"): the shipped tuning of the cliff wyvern and
    /// its state machine (follows from above, telegraph over the golem, a stoop that does not turn, stunned on the ledge,
    /// back up to its height).</summary>
    public sealed class CornisaEnemyLogicTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/enemigos.json";
        static EnemyCatalog Shipped() => EnemyCatalog.FromJson(File.ReadAllText(ConfigPath));
        const float Dt = 0.02f;
        static readonly Vector2 Home = new Vector2(0f, 6f);
        static readonly Func<Vector2, bool> Ledge = p => p.y < 0.6f; // rock under y = 0.6 (the body centre stops there)

        static void Run(DracoBrain b, float seconds, Vector2 golem, Func<Vector2, bool> solid = null)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Dt) b.Tick(Dt, golem, solid);
        }

        [Test]
        public void ShippedConfig_Wyvern_MatchesSpec()
        {
            var d = Shipped().draco;
            Assert.AreEqual(2, d.hits);
            Assert.AreEqual(1, d.damage);
            Assert.GreaterOrEqual(DracoRules.Telegraph(d), 0.6f);
            Assert.AreEqual(1.2f, d.recover, 1e-4f);
            Assert.Greater(d.stoopSpeed, d.followSpeed);
            Assert.Greater(d.riseSpeed, 0f);
            Assert.IsNotEmpty(d.paint);
        }

        [Test]
        public void Sees_OnlyBelowIt_AndWithinRange()
        {
            var d = Shipped().draco;
            Assert.IsTrue(DracoRules.Sees(d, Home, new Vector2(3f, 1.5f)));
            Assert.IsFalse(DracoRules.Sees(d, Home, new Vector2(3f, 7f)), "above it");
            Assert.IsFalse(DracoRules.Sees(d, Home, new Vector2(d.sightRange + 1f, 1.5f)), "too far");
            Assert.IsFalse(DracoRules.Sees(d, Home, new Vector2(0f, Home.y - d.sightDepth - 1f)), "too deep");
        }

        [Test]
        public void TargetX_FollowsTheGolem_WithinItsLeash_ElseHome()
        {
            var d = Shipped().draco;
            Assert.AreEqual(3f, DracoRules.TargetX(d, 0f, 3f, true), 1e-4f);
            Assert.AreEqual(d.leash, DracoRules.TargetX(d, 0f, d.leash + 5f, true), 1e-4f);
            Assert.AreEqual(0f, DracoRules.TargetX(d, 0f, 3f, false), 1e-4f);
        }

        [Test]
        public void Follows_ThenTelegraphsOverTheGolem_AtItsHeight()
        {
            var d = Shipped().draco;
            var b = new DracoBrain(d, Home, 1);
            var golem = new Vector2(4f, 1.5f);
            float t = 0f; AttackPhase? e = null;
            for (; t < 5f && e != AttackPhase.Telegraph; t += Dt) e = b.Tick(Dt, golem, Ledge);
            Assert.AreEqual(AttackPhase.Telegraph, b.Cycle.Phase);
            Assert.LessOrEqual(Mathf.Abs(b.Position.x - golem.x), d.alignRange + 1e-3f);
            Assert.AreEqual(Home.y, b.Position.y, 1e-4f);
            Assert.Greater(t, 0.5f, "it had to fly over first");
        }

        [Test]
        public void Stoop_GoesStraightDown_DoesNotTurn_AndStunsOnTheLedge_ThenClimbsBack()
        {
            var d = Shipped().draco;
            var b = new DracoBrain(d, Home, 1);
            Assert.AreEqual(AttackPhase.Telegraph, b.Tick(Dt, new Vector2(0f, 1.5f), Ledge));
            var away = new Vector2(5f, 1.5f); // the golem steps aside during the telegraph
            Run(b, DracoRules.Telegraph(d) - 2 * Dt, away, Ledge);
            Assert.AreEqual(AttackPhase.Telegraph, b.Cycle.Phase);
            Assert.AreEqual(0f, b.Position.x, 1e-4f, "it holds still while it telegraphs");
            Run(b, 3 * Dt, away, Ledge);
            Assert.AreEqual(AttackPhase.Active, b.Cycle.Phase);
            Run(b, 1f, away, Ledge);
            Assert.AreEqual(AttackPhase.Recover, b.Cycle.Phase);
            Assert.IsTrue(b.Grounded);
            Assert.AreEqual(0f, b.Position.x, 1e-4f, "the stoop does not turn");
            Assert.AreEqual(0.6f, b.Position.y, d.stoopSpeed * Dt + 1e-3f);
            float y = b.Position.y;
            Run(b, 0.3f, away, Ledge);
            Assert.AreEqual(AttackPhase.Recover, b.Cycle.Phase);
            Assert.AreEqual(y, b.Position.y, 1e-4f, "stunned where it landed");
            Run(b, d.recover, away, Ledge);
            Assert.Greater(b.Position.y, y, "it climbs back");
            Run(b, Home.y / d.riseSpeed + d.cooldown, new Vector2(40f, 1.5f), Ledge);
            Assert.IsTrue(b.AtHeight);
        }

        [Test]
        public void Stoop_WithNoLedge_RunsOutAtMaxDrop()
        {
            var d = Shipped().draco;
            var b = new DracoBrain(d, new Vector2(0f, 20f), 1);
            b.Tick(Dt, new Vector2(0f, 12f));
            Run(b, DracoRules.Telegraph(d) + DracoRules.StoopTime(d) + 2 * Dt, new Vector2(0f, 12f));
            Assert.AreEqual(AttackPhase.Recover, b.Cycle.Phase);
            Assert.IsFalse(b.Grounded);
            Assert.AreEqual(20f - d.maxDrop, b.Position.y, 2f * d.stoopSpeed * Dt + 1e-3f);
        }

        [Test]
        public void OnlyStoopsFromItsHeight()
        {
            var d = Shipped().draco;
            var b = new DracoBrain(d, Home, 1);
            var golem = new Vector2(0f, 1.5f);
            b.Tick(Dt, golem, Ledge);
            Run(b, DracoRules.Telegraph(d) + 1f + d.recover + d.cooldown, golem, Ledge);
            for (float t = 0f; t < 6f; t += Dt)
                if (b.Tick(Dt, golem, Ledge) == AttackPhase.Telegraph) { Assert.IsTrue(b.AtHeight); return; }
            Assert.Fail("it never stooped again");
        }

        [Test]
        public void Hit_DropsATelegraph()
        {
            var d = Shipped().draco;
            var b = new DracoBrain(d, Home, 1);
            b.Tick(Dt, new Vector2(0f, 1.5f));
            b.OnHit();
            Assert.AreEqual(AttackPhase.Cooldown, b.Cycle.Phase);
        }
    }
}
