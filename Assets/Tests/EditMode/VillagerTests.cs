using System.Collections.Generic;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests.EditMode
{
    /// <summary>The prologue's villagers (Assets/Nucleo/Scripts/Gameplay/VillagerLogic.cs, HumanProfile.cs): sight,
    /// flight target, state machine and profile validation.</summary>
    public sealed class VillagerTests
    {
        static VillagerTuning Tune() => new() { startleRadius = 4f, sightHalfAngle = 80f, feelRadius = 1.6f, startleSeconds = 0.5f, enterSeconds = 0.5f, pauseSeconds = 1f, doorMaxDistance = 10f, doorGiantGap = 1.5f };
        static void Run(VillagerBrain b, float seconds) { for (float t = 0f; t < seconds - 1e-4f; t += 0.05f) b.Step(0.05f); }

        [Test]
        public void Sense_SeesInFrontWithinRadius_NotBeyond()
        {
            var eye = new Vector2(0f, 1.5f);
            Assert.IsTrue(VillagerSense.Notices(eye, 1f, new Vector2(3.5f, 1.6f), Tune(), false, null));
            Assert.IsFalse(VillagerSense.Notices(eye, 1f, new Vector2(4.5f, 1.6f), Tune(), false, null));
        }

        [Test]
        public void Sense_BehindOnlyWhenVeryClose()
        {
            var eye = new Vector2(0f, 1.5f);
            Assert.IsFalse(VillagerSense.Notices(eye, 1f, new Vector2(-3f, 1.6f), Tune(), false, null));
            Assert.IsTrue(VillagerSense.Notices(eye, 1f, new Vector2(-1.2f, 1.6f), Tune(), false, null));
        }

        [Test]
        public void Sense_WallOrCoverHides()
        {
            var eye = new Vector2(0f, 1.5f);
            Assert.IsFalse(VillagerSense.Notices(eye, 1f, new Vector2(2f, 1.6f), Tune(), false, (a, b) => true));
            Assert.IsFalse(VillagerSense.Notices(eye, 1f, new Vector2(2f, 1.6f), Tune(), true, null));
        }

        [Test]
        public void Flee_NearestDoorAwayFromTheGiant()
        {
            var doors = new List<float> { 2f, 8f, 13f };
            // giant on the left at 3: the door at 2 is beside him, the next is 8
            Assert.AreEqual(1, VillagerFlee.ChooseDoor(6f, 3f, doors, Tune()));
            // and never a door between them and the giant
            Assert.AreEqual(0, VillagerFlee.ChooseDoor(7f, 10f, doors, Tune())); // giant at 10: not the door at 8 (towards him), the one at 2
        }

        [Test]
        public void Flee_NeverPastTheGiant_NoDoorMeansTheEdgeAway()
        {
            var doors = new List<float> { 12f };
            Assert.AreEqual(-1, VillagerFlee.ChooseDoor(6f, 9f, doors, Tune()));
            Assert.AreEqual(-1.5f, VillagerFlee.EdgeAway(6f, 9f, 40f));
            Assert.AreEqual(41.5f, VillagerFlee.EdgeAway(6f, 3f, 40f));
        }

        [Test]
        public void Flee_NeverOverACrack_TheReachableEdgeOrStay()
        {
            // street 0..26 then a crack (P3): the giant at the left sends them right, over the crack -> back left instead
            Assert.AreEqual(-1.5f, VillagerFlee.ReachableEdge(23.5f, 21f, 40f, 0f, 26f));
            Assert.AreEqual(-1.5f, VillagerFlee.ReachableEdge(23.5f, 25f, 40f, 0f, 26f));
            // the whole street walkable: the edge away from him
            Assert.AreEqual(41.5f, VillagerFlee.ReachableEdge(6f, 3f, 40f, 0f, 40f));
            // an island: nowhere to go on foot
            Assert.IsNaN(VillagerFlee.ReachableEdge(30f, 25f, 40f, 28f, 32f));
        }

        [Test]
        public void Brain_WalkPauseTurn()
        {
            var b = new VillagerBrain(0f, 2f, false, 1f, new HumanGait { walkSpeed = 1f }, Tune());
            Run(b, 2f);
            Assert.AreEqual(VillagerBrain.State.Pause, b.Current);
            Run(b, 1f);
            Assert.AreEqual(VillagerBrain.State.Walk, b.Current);
            Assert.AreEqual(-1f, b.Facing);
        }

        [Test]
        public void Brain_StartleThenFleeThenEnterThenGone()
        {
            var b = new VillagerBrain(5f, float.NaN, true, 1f, new HumanGait { fleeSpeed = 2f }, Tune());
            Assert.AreEqual(VillagerBrain.State.Chore, b.Current);
            Assert.IsTrue(b.Startle(2f, 9f, true));
            Assert.AreEqual(-1f, b.Facing); // looks at the giant
            Run(b, 0.5f);
            Assert.AreEqual(VillagerBrain.State.Flee, b.Current);
            Assert.AreEqual(1f, b.Facing);
            Run(b, 2f);
            Assert.AreEqual(VillagerBrain.State.Enter, b.Current);
            Run(b, 0.5f);
            Assert.AreEqual(VillagerBrain.State.Gone, b.Current);
            Assert.IsFalse(b.Startle(2f, 9f, true));
        }

        [Test]
        public void Brain_ChildRunsToParent_IsHeld_GoesInWithThem()
        {
            var b = new VillagerBrain(5f, 6f, false, 1f, new HumanGait { fleeSpeed = 3f }, Tune());
            b.Startle(2f, 8f, false, true);
            Run(b, 0.5f + 1.2f);
            Assert.AreEqual(VillagerBrain.State.Held, b.Current);
            b.Follow(9f, 1f, 2f);
            Assert.AreEqual(9f, b.X, 1e-4f);
            b.GoIn();
            Assert.AreEqual(VillagerBrain.State.Enter, b.Current);
        }

        static HumanProfile Valid() => new()
        {
            id = "t", height = 1.7f,
            skin = HumanRamp.Of("7f5738", "c99e68", "d9b07a", "f2d27a"), hairColor = HumanRamp.Of("2a2420", "4a443c", "6e665a", "8f8676"),
            main = HumanRamp.Of("2e1a22", "4a2430", "6a2e36", "8a3a3e"), accent = HumanRamp.Of("5a5246", "8a7f6a", "b0a486", "d8ccaa"),
            lower = HumanRamp.Of("1c2430", "2f3f52", "4a5e74", "6e8296")
        };

        [Test]
        public void Profile_ValidOne_HasNoProblems() => CollectionAssert.IsEmpty(Valid().Validate());

        [Test]
        public void Profile_RejectsVioletTealAndBadSizes()
        {
            var p = Valid(); p.main = HumanRamp.Of("2e1a42", "4a2a6a", "6a3a8a", "8a4aaa");
            Assert.IsNotEmpty(p.Validate());
            p = Valid(); p.accent = HumanRamp.Of("0e4f5c", "168089", "22a6a6", "4fd0c4");
            Assert.IsNotEmpty(p.Validate());
            p = Valid(); p.height = 3f; p.hair = "mohawk";
            Assert.AreEqual(2, p.Validate().Count);
        }

        [Test]
        public void Config_UnknownProfileOrParent_IsReported()
        {
            var c = new VillagerConfig
            {
                profiles = new[] { Valid() },
                placements = new[] { new VillagerPlacement { id = "a", profile = "zz", room = "P2" }, new VillagerPlacement { id = "b", profile = "t", room = "P2", parent = "nobody" } }
            };
            Assert.AreEqual(2, c.Validate().Count);
        }
    }
}
