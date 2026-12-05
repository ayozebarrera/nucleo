using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>G11's own mechanic (design/combate/jefes-mecanicas.md, "G11"): cave-in rocks stay as temporary blocks
    /// that crack, crumble, never trap the hero and never block a door; the slam opens the core (×2 at the core only);
    /// the second attack teaches the cave-in and every cave-in is followed by a slam.</summary>
    public sealed class GuardianArenaTests
    {
        const float Floor = 3f;
        static GuardianConfig Shipped() => GuardianConfig.FromJson(File.ReadAllText("Assets/Nucleo/Data/guardian-grieta.json"));
        static GuardianArena Arena(GuardianConfig c = null) => new(c ?? Shipped(), Floor, new[] { (45f, 46f) });

        [Test]
        public void ShippedBlocks_AreClimbableAndClearTheSlamWave()
        {
            var c = Shipped();
            var motor = JsonUtility.FromJson<GiantMotorConfig>(File.ReadAllText("Assets/Nucleo/Data/giant-motor.json"));
            Assert.Less(c.caveBlockHeight, motor.jumpHeight, "one jump onto a block");
            Assert.Greater(c.caveBlockHeight, c.shockSize, "the slam wave passes under the feet");
            Assert.Greater(c.caveBlockWidth, 1.3f, "the golem (1.3 m) fits on top");
            Assert.Greater(c.caveSpacing - c.caveBlockWidth, 1.3f + 0.4f, "the golem fits between two blocks");
            Assert.GreaterOrEqual(c.caveBlockLife, c.caveRecover + c.slamWindup + 1f, "the block outlives the slam that follows");
        }

        [Test]
        public void Block_OnlyOnTheArenaFloor_AwayFromDoorsAndHisBody()
        {
            var a = Arena();
            Assert.IsTrue(a.CanSettle(30f, Floor, 38f, 41f));
            Assert.IsFalse(a.CanSettle(30f, Floor + 2f, 38f, 41f), "on the pillar: shatters");
            Assert.IsFalse(a.CanSettle(30f, 0f, 38f, 41f), "down the pit: shatters");
            Assert.IsFalse(a.CanSettle(43f, Floor, 30f, 33f), "within caveDoorClear of the door at 45");
            Assert.IsFalse(a.CanSettle(39f, Floor, 38f, 41f), "inside the guardian");
        }

        [Test]
        public void Block_LandingOnTheHero_WaitsUntilHeLeaves()
        {
            var a = Arena();
            var b = a.Settle(30f, onHero: true);
            Assert.AreEqual(CaveBlockPhase.Waiting, b.phase);
            Assert.IsFalse(b.Solid);
            a.Tick(0.5f, _ => true, 0f, 0f, false);
            Assert.IsFalse(b.Solid, "still inside: passable");
            a.Tick(0.1f, _ => false, 0f, 0f, false);
            Assert.IsTrue(b.Solid);
        }

        [Test]
        public void Block_Cracks_ThenCrumbles_ThenGoes()
        {
            var c = Shipped(); var a = Arena(c);
            var b = a.Settle(30f, false);
            a.Tick(c.caveBlockLife - c.caveCrumbleWarn - 0.05f, null, 0f, 0f, false);
            Assert.AreEqual(CaveBlockPhase.Solid, b.phase);
            a.Tick(0.1f, null, 0f, 0f, false);
            Assert.AreEqual(CaveBlockPhase.Cracking, b.phase);
            Assert.IsTrue(b.Solid, "still solid while it warns");
            Assert.Greater(a.CrackK(b), 0f);
            a.Tick(c.caveCrumbleWarn, null, 0f, 0f, false);
            Assert.AreEqual(CaveBlockPhase.Crumbling, b.phase);
            Assert.IsFalse(b.Solid);
            a.Tick(c.caveCrumbleTime + 0.01f, null, 0f, 0f, false);
            Assert.AreEqual(0, a.Blocks.Count);
        }

        [Test]
        public void Block_NeverStacks_TheOldOneCrumbles()
        {
            var a = Arena();
            var old = a.Settle(30f, false);
            var fresh = a.Settle(30.5f, false);
            Assert.AreEqual(CaveBlockPhase.Crumbling, old.phase);
            Assert.IsTrue(fresh.Solid);
        }

        [Test]
        public void Block_CrumblesWhenTheMovingGuardianTouchesIt_NotWhenHeStands()
        {
            var a = Arena();
            var b = a.Settle(30f, false);
            a.Tick(0.1f, null, 29f, 32f, bossMoving: false);
            Assert.IsTrue(b.Solid);
            a.Tick(0.1f, null, 29f, 32f, bossMoving: true);
            Assert.AreEqual(CaveBlockPhase.Crumbling, b.phase);
        }

        [Test]
        public void Defeat_CrumblesEveryBlock()
        {
            var a = Arena();
            var b1 = a.Settle(25f, false); var b2 = a.Settle(30f, false);
            a.CrumbleAll();
            Assert.IsFalse(b1.Solid); Assert.IsFalse(b2.Solid);
        }

        [Test]
        public void Core_DoubleOnlyWhenOpenAndReached()
        {
            var c = Shipped(); var a = Arena(c);
            Assert.IsTrue(a.CoreOpen(true, 0.1f));
            Assert.IsFalse(a.CoreOpen(true, c.coreWindow + 0.01f));
            Assert.IsFalse(a.CoreOpen(false, 0.1f), "only in the slam's recover");
            var core = new Vector2(30f, 5f);
            Assert.IsTrue(a.ReachesCore(core + new Vector2(c.coreRadius * 0.9f, 0f), core));
            Assert.IsFalse(a.ReachesCore(core + new Vector2(c.coreRadius * 1.1f, 0f), core));
            Assert.AreEqual(1.6f * c.coreMult, a.PunchDamage(1.6f, true, true), 1e-5);
            Assert.AreEqual(1.6f, a.PunchDamage(1.6f, true, false), 1e-5);
            Assert.AreEqual(1.6f, a.PunchDamage(1.6f, false, true), 1e-5);
            Assert.LessOrEqual(c.coreWindow, c.slamRecover + 1e-4f, "the core closes before he acts again");
        }

        [Test]
        public void BentPose_HoldsThenRises()
        {
            var c = Shipped(); var a = Arena(c);
            Assert.AreEqual(0.7f, a.BentPoseTime(c.slamBentHold), 1e-4, "fully bent at the end of the hold");
            Assert.Less(a.BentPoseTime(c.slamBentHold * 0.5f), 0.7f);
            Assert.AreEqual(1.7f, a.BentPoseTime(c.slamRecover), 1e-4, "risen at the end of the recover");
        }

        [Test]
        public void Teaching_SecondAttackIsTheCaveIn_ThenASlam()
        {
            var a = Arena();
            Assert.AreEqual(GuardianMove.None, a.Forced(), "the first attack is free");
            a.NoteBegun(GuardianMove.Sweep);
            Assert.AreEqual(GuardianMove.Cave, a.Forced());
            Assert.IsTrue(a.TeachingCave);
            a.NoteBegun(GuardianMove.Cave);
            Assert.AreEqual(GuardianMove.None, a.Forced());
            a.NoteCaveEnded();
            Assert.AreEqual(GuardianMove.Slam, a.Forced());
            a.NoteBegun(GuardianMove.Slam);
            Assert.AreEqual(GuardianMove.None, a.Forced(), "back to free picks");
        }

        [Test]
        public void EveryCaveIn_IsFollowedByASlam_AndTheCaveInIsInPhase1()
        {
            var a = Arena();
            a.NoteBegun(GuardianMove.Rain); a.NoteBegun(GuardianMove.Cave); a.NoteBegun(GuardianMove.Slam);
            a.NoteBegun(GuardianMove.Cave); a.NoteCaveEnded();
            Assert.AreEqual(GuardianMove.Slam, a.Forced());
            Assert.IsTrue(a.CaveInPool(false));
            var off = Shipped(); off.caveInPhase1 = false; off.caveThenSlam = false;
            var b = Arena(off);
            Assert.IsFalse(b.CaveInPool(false));
            b.NoteBegun(GuardianMove.Cave); b.NoteCaveEnded();
            Assert.AreNotEqual(GuardianMove.Slam, b.Forced());
        }
    }
}
