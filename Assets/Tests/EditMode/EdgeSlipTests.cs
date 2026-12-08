using System;
using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Roadmap 0h (F6 "el gólem flota sobre el hueco del suelo"): a grounded giant past the rounded lip of a
    /// ledge slides off instead of standing in the air on the corner of his 1.3 m body box.</summary>
    public sealed class EdgeSlipTests
    {
        static GiantMotorConfig Motor() =>
            JsonUtility.FromJson<GiantMotorConfig>(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/giant-motor.json")));

        const float HalfWidth = 0.63f; // GiantController.BodySize.x / 2 minus its skin

        // A floor whose rock ends at x = 5 (a drop to the right).
        static bool Ledge(float x) => x < 5f;

        [Test]
        public void ShippedTuning_IsSmallAndQuick()
        {
            var c = Motor();
            Assert.That(c.edgeSlipInset, Is.InRange(0.15f, 0.45f), "about the drawn lip's rounding (RoomView OuterRound)");
            Assert.That(c.edgeSlipSpeed, Is.GreaterThan(2f));
        }

        [Test]
        public void OnTheFloor_Stays_PastTheLip_SlidesTowardTheDrop()
        {
            Assert.That(EdgeSlip.Side(Ledge, 3f, 0.3f, HalfWidth), Is.EqualTo(0));
            Assert.That(EdgeSlip.Side(Ledge, 4.6f, 0.3f, HalfWidth), Is.EqualTo(0), "still on the flat of the ledge");
            Assert.That(EdgeSlip.Side(Ledge, 4.8f, 0.3f, HalfWidth), Is.EqualTo(1), "centre over the rounded lip");
            Assert.That(EdgeSlip.Side(Ledge, 5.4f, 0.3f, HalfWidth), Is.EqualTo(1), "held only by the corner of the box");
            Assert.That(EdgeSlip.Side(x => x > 5f, 5.2f, 0.3f, HalfWidth), Is.EqualTo(-1), "mirrored");
        }

        [Test]
        public void BridgingAGapNarrowerThanTheBody_Stays()
            => Assert.That(EdgeSlip.Side(x => x < 5f || x > 5.5f, 5.25f, 0.3f, HalfWidth), Is.EqualTo(0));

        [Test]
        public void PushingBackOntoTheLedge_IsNeverSlowed()
        {
            Assert.That(EdgeSlip.Step(1, -1f, 5f, 0.1f), Is.EqualTo(0f));
            Assert.That(EdgeSlip.Step(1, 0f, 5f, 0.1f), Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(EdgeSlip.Step(0, 0f, 5f, 0.1f), Is.EqualTo(0f));
        }

        // 1.0.x patch ("con mando se cae de las cornisas"): the stick against the keyboard at the lip of a ledge whose drop
        // is to the right (side +1). Values as they reach EdgeSlip: past the stick's dead zone (StickInput.Shape).
        [TestCase(0f)]
        [TestCase(0.2f)]
        [TestCase(0.5f)]
        [TestCase(1f)]
        public void Stick_TowardTheDrop_OrAtRest_SlidesExactlyLikeTheKeyboard(float raw)
        {
            float dz = Motor().stickDeadzone, key = EdgeSlip.Step(1, raw > 0.5f ? 1f : 0f, 5f, 0.1f);
            Assert.That(EdgeSlip.Step(1, StickInput.Shape(raw, dz), 5f, 0.1f), Is.EqualTo(key).Within(1e-5f), $"stick {raw}");
        }

        [TestCase(-0.25f)]
        [TestCase(-0.3f)]
        [TestCase(-0.5f)]
        [TestCase(-1f)]
        public void Stick_TiltedBackOntoTheLedge_HoldsLikeAHeldKey(float raw)
        {
            float dz = Motor().stickDeadzone;
            Assert.That(EdgeSlip.Step(1, -1f, 5f, 0.1f), Is.EqualTo(0f), "the key back holds");
            Assert.That(EdgeSlip.Step(1, StickInput.Shape(raw, dz), 5f, 0.1f), Is.EqualTo(0f), $"stick {raw} holds too");
            Assert.That(EdgeSlip.Step(-1, StickInput.Shape(-raw, dz), 5f, 0.1f), Is.EqualTo(0f), $"mirrored, stick {-raw}");
        }

        [Test]
        public void Stick_DriftAndARelease_ThatIsNotZero_AreNoInput()
        {
            float dz = Motor().stickDeadzone;
            Assert.That(dz, Is.InRange(0.1f, 0.3f), "a usual stick dead zone");
            foreach (float v in new[] { 0.02f, -0.05f, 0.1f, -0.15f, dz, -dz })
                Assert.That(StickInput.Shape(v, dz), Is.EqualTo(0f), $"drift {v} does not walk the golem");
            // so at rest on a ledge the stick behaves like no key: the same slide (or none), never a creep toward the drop
            Assert.That(EdgeSlip.Step(1, StickInput.Shape(-0.15f, dz), 5f, 0.1f), Is.EqualTo(EdgeSlip.Step(1, 0f, 5f, 0.1f)));
            Assert.That(EdgeSlip.Step(0, StickInput.Shape(0.15f, dz), 5f, 0.1f), Is.EqualTo(0f));
        }

        [Test]
        public void Stick_Shape_KeepsTheKeyboardAndTheFullRange()
        {
            float dz = Motor().stickDeadzone;
            Assert.That(StickInput.Shape(1f, dz), Is.EqualTo(1f));
            Assert.That(StickInput.Shape(-1f, dz), Is.EqualTo(-1f));
            Assert.That(StickInput.Shape(0f, dz), Is.EqualTo(0f));
            Assert.That(StickInput.Shape(1.2f, dz), Is.EqualTo(1f), "clamped");
            float prev = 0f;
            for (float v = dz; v <= 1f; v += 0.05f)
            {
                float s = StickInput.Shape(v, dz);
                Assert.That(s, Is.GreaterThanOrEqualTo(prev), "monotonic: more tilt, more walk");
                Assert.That(StickInput.Shape(-v, dz), Is.EqualTo(-s).Within(1e-6f), "symmetric");
                prev = s;
            }
            Assert.That(StickInput.Shape(0.5f, 0f), Is.EqualTo(0.5f), "no dead zone: unchanged");
        }

        // F6's left crucible, on the room's own colliders (RoomView.SolidRuns): walking slowly in, the golem leaves the
        // floor within a fifth of a second of his centre crossing the drawn lip, on both lips.
        [Test]
        public void F6_LeftCrucible_TheGolemFallsAtTheDrawnLip()
        {
            var zone = JsonUtility.FromJson<ZoneDef>(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/Zones/hornos.json")));
            var f6 = Array.Find(zone.rooms, r => r.id == "F6");
            var g = new RoomGrid(f6.grid);
            var runs = RoomView.SolidRuns(g);
            const float feet = 3f; // the arena floor's top (row 25 of 28)
            bool Solid(float x, float y) => runs.Any(r => x >= r.x && x < r.xMax && y >= r.y && y < r.yMax);
            bool GroundAt(float x) => Solid(x, feet - 0.1f) || Solid(x, feet + 0.15f);
            bool BoxOnFloor(float x) => GroundAt(x - HalfWidth) || GroundAt(x + HalfWidth) || GroundAt(x);
            Assert.That(GroundAt(4.5f) && !GroundAt(5.5f) && !GroundAt(10.5f) && GroundAt(11.5f), "the crucible spans cells 5..10");
            var c = Motor();
            foreach (var (start, side) in new[] { (5f - c.edgeSlipInset + 0.02f, 1), (11f + c.edgeSlipInset - 0.02f, -1) })
            {
                float x = start, t = 0f;
                Assert.That(EdgeSlip.Side(GroundAt, x, c.edgeSlipInset, HalfWidth), Is.EqualTo(side), $"slides into the crucible from x={start}");
                while (BoxOnFloor(x) && t < 1f)
                {
                    x += EdgeSlip.Step(EdgeSlip.Side(GroundAt, x, c.edgeSlipInset, HalfWidth), 0f, c.edgeSlipSpeed, 1f / 60f);
                    t += 1f / 60f;
                }
                Assert.That(t, Is.LessThan(0.2f), $"off the lip at x={start} in {t:F2} s");
            }
            Assert.That(EdgeSlip.Side(GroundAt, 4.5f, c.edgeSlipInset, HalfWidth), Is.EqualTo(0), "standing on the flat beside it");
        }
    }
}
