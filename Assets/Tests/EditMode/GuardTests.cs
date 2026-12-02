using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests.EditMode
{
    /// <summary>The prologue's guards (Assets/Nucleo/Scripts/Gameplay/GuardLogic.cs): patrol table, cone, cover.</summary>
    public sealed class GuardTests
    {
        static PrologueConfig.GuardTuning Tuning() => new() { walkSpeed = 1f, pauseSeconds = 2f, turnSeconds = 0.5f };

        static void Run(GuardPatrol p, float seconds) { for (float t = 0f; t < seconds - 1e-4f; t += 0.05f) p.Step(0.05f); }

        [Test]
        public void Patrol_WalksToTheEnd_ThenLooks_ThenTurns_ThenWalksBack()
        {
            var p = new GuardPatrol(0f, 4f, 2f, 1f, Tuning());
            Run(p, 2f);
            Assert.AreEqual(GuardPatrol.State.Look, p.Current);
            Assert.AreEqual(4f, p.X, 1e-3f);
            Run(p, 2f);
            Assert.AreEqual(GuardPatrol.State.Turn, p.Current);
            Run(p, 0.5f);
            Assert.AreEqual(GuardPatrol.State.Walk, p.Current);
            Assert.AreEqual(-1f, p.Facing);
            Run(p, 1f);
            Assert.Less(p.X, 4f);
        }

        [Test]
        public void Patrol_WithOneTurnPoint_IsASentryThatNeverWalks()
        {
            var p = new GuardPatrol(3f, 3f, 3f, -1f, Tuning());
            Run(p, 10f);
            Assert.AreEqual(3f, p.X, 1e-4f);
            Assert.AreNotEqual(GuardPatrol.State.Walk, p.Current);
        }

        [Test]
        public void Patrol_Alarm_IsTerminal()
        {
            var p = new GuardPatrol(0f, 4f, 2f, 1f, Tuning());
            p.RaiseAlarm();
            float x = p.X;
            Run(p, 5f);
            Assert.AreEqual(GuardPatrol.State.Alarm, p.Current);
            Assert.AreEqual(x, p.X);
        }

        [Test]
        public void Sight_SeesInFront_NotBehind_NotBeyondRange()
        {
            var eye = new Vector2(0f, 1.5f);
            Assert.IsTrue(GuardSight.Sees(eye, 1f, 0f, 7f, 22f, new Vector2(5f, 1.5f)));
            Assert.IsFalse(GuardSight.Sees(eye, 1f, 0f, 7f, 22f, new Vector2(-3f, 1.5f)));
            Assert.IsFalse(GuardSight.Sees(eye, 1f, 0f, 7f, 22f, new Vector2(8f, 1.5f)));
            Assert.IsTrue(GuardSight.Sees(eye, -1f, 0f, 7f, 22f, new Vector2(-5f, 1.0f)));
        }

        [Test]
        public void Sight_IsBlockedByAWall()
        {
            var eye = new Vector2(0f, 1.5f);
            Assert.IsFalse(GuardSight.Sees(eye, 1f, 0f, 7f, 22f, new Vector2(5f, 1.5f), (a, b) => true));
        }

        [Test]
        public void Sight_FromAWallLooksDownAtTheStreet()
        {
            // eye 7.5 m over the street, aiming 1.2 m over the ground 4.5 m ahead
            float pitch = GuardSight.PitchTowards(7.5f, 0f, 1.2f, 4.5f);
            Assert.Greater(pitch, 45f);
            var eye = new Vector2(0f, 7.5f);
            Assert.IsTrue(GuardSight.Sees(eye, -1f, pitch, 9f, 22f, new Vector2(-4.5f, 1.2f)));
            Assert.IsFalse(GuardSight.Sees(eye, -1f, pitch, 9f, 22f, new Vector2(-4.5f, 7.5f)));
        }

        [Test]
        public void Cover_HidesOnlyWellBehindTheCart()
        {
            Assert.IsTrue(CartCover.Hides(10.2f, 10f, 2.6f, 0.35f));
            Assert.IsFalse(CartCover.Hides(11.2f, 10f, 2.6f, 0.35f));
        }
    }
}
