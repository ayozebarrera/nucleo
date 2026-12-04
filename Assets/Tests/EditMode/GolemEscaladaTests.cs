using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using Nucleo.Movement;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>
    /// The climbing golem's hand-over-hand numbers (design/arte/golem-escalada.md) and the QA pilot steps that film it.
    /// The look itself is checked on captures (production/qa/evidence/golem-escalada); these keep the data coherent.
    /// </summary>
    public sealed class GolemEscaladaTests
    {
        // The golem's model is 2.7 units tall and stands 2.4 m (ZoneGame.GiantHeight): metres per model unit.
        const float ModelScale = 2.4f / 2.7f;

        static GiantMotorConfig Load() =>
            JsonUtility.FromJson<GiantMotorConfig>(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/giant-motor.json")));

        [Test] public void GripHeights_AreOrdered()
        {
            var a = Load().anim;
            Assert.That(a.climbGripLow, Is.LessThan(a.climbHangLow), "a hand let go while climbing is low enough to re-grip when still");
            Assert.That(a.climbHangLow, Is.LessThan(a.climbGripTop), "hanging still, a re-grip lands above the threshold (no endless re-grips)");
            Assert.That(a.climbGripTop - 0.2f, Is.GreaterThanOrEqualTo(a.climbHangLow), "the second hand's settle grip (top - 0.2) also clears it");
        }

        [Test] public void FastReach_LandsBeforeTheOtherHandRunsOut()
        {
            // Climbing at full speed, the free hand must take its new grip before the holding one slides from the top of
            // its stroke to the bottom; otherwise the holding hand slides on the vine.
            var c = Load();
            float slide = c.climbSpeed / ModelScale * c.anim.climbReachFast;
            Assert.That(slide, Is.LessThan(c.anim.climbGripTop - c.anim.climbGripLow));
        }

        [Test] public void Depths_KeepTheChestInFrontOfTheStrands()
        {
            var a = Load().anim;
            Assert.That(a.climbHandDepth, Is.LessThan(a.climbChestDepth + 0.5f));
            Assert.That(a.climbTurn, Is.InRange(0f, 90f));
            Assert.That(a.climbShrug, Is.InRange(0f, 0.3f));
            Assert.That(a.wallSlideOffset, Is.InRange(0f, 0.6f));
        }

        [Test] public void ClimbUp_HoldsUpWithoutTurning()
        {
            float y = 0f;
            var pilot = new PilotGiantInput(new List<PilotGiantInput.Step> { new(PilotGiantInput.Kind.ClimbUp, 2f) }, () => new Vector3(0f, y, 0f), 0.5f);
            var i = pilot.Read(0f);
            Assert.That(i.vertical, Is.EqualTo(1f));
            Assert.That(i.move, Is.EqualTo(0f), "no sideways nudge: the facing on the vine stays");
            y = 2.1f;
            pilot.Read(0.1f);
            Assert.That(pilot.Current, Is.EqualTo("done"));
        }

        [Test] public void Face_TapsTheStickThatWay()
        {
            var pilot = new PilotGiantInput(new List<PilotGiantInput.Step> { new(PilotGiantInput.Kind.Face, -1f) }, () => Vector3.zero, 0.5f);
            Assert.That(pilot.Read(0f).move, Is.LessThan(0f));
            pilot.Read(0.1f);
            Assert.That(pilot.Current, Is.EqualTo("done"));
        }
    }
}
