using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>Roadmap 0l/0s: the purify charge's levels (ready at 0.4 of a charge; deep with CARGA after 2 s held).</summary>
    public class PurifyChargeTests
    {
        static GiantMotorConfig Shipped() => UnityEngine.JsonUtility.FromJson<GiantMotorConfig>(
            System.IO.File.ReadAllText("Assets/Nucleo/Data/giant-motor.json"));

        [TestCase(0f, 0f, false, ChargeLevel.None)]
        [TestCase(0.39f, 0.2f, true, ChargeLevel.None)]
        [TestCase(0.4f, 0.24f, false, ChargeLevel.Ready)]
        [TestCase(1f, 0.6f, true, ChargeLevel.Ready)]   // a full charge is no longer deep (roadmap 0s)
        [TestCase(1f, 1.99f, true, ChargeLevel.Ready)]
        [TestCase(1f, 5f, false, ChargeLevel.Ready)]    // no CARGA: never deep
        [TestCase(1f, 2f, true, ChargeLevel.Deep)]
        public void Level_FromTheShippedThresholds(float charge, float held, bool carga, ChargeLevel expected)
        {
            var c = Shipped();
            Assert.AreEqual(expected, PurifyCharge.Level(charge, held, carga, c.chargeReady, c.chargeDeepTime));
        }

        [Test]
        public void Motor_CountsTheHoldTime_AndKeepsItThroughTheSlam()
        {
            var c = Shipped();
            var m = new GiantMotor(c) { Abilities = GiantAbilities.All };
            const float dt = 1f / 60f;
            m.Step(default, true, dt);
            var hold = new GiantInput { chargeHeld = true };
            for (float t = 0f; t < 2.1f; t += dt) m.Step(hold, true, dt);
            Assert.AreEqual(GiantAction.Charging, m.Action);
            Assert.GreaterOrEqual(m.ChargeHeld, c.chargeDeepTime);
            Assert.AreEqual(ChargeLevel.Deep, PurifyCharge.Level(m.Charge, m.ChargeHeld, true, c.chargeReady, c.chargeDeepTime));
            m.Step(default, true, dt);
            Assert.AreEqual(GiantAction.Slam, m.Action);
            Assert.GreaterOrEqual(m.ChargeHeld, c.chargeDeepTime, "kept for the slam's cleansing");
        }

        [Test]
        public void DeepRoots_NeedTheDeepLevel_NotJustCarga()
        {
            Assert.IsFalse(PurifyCharge.Cleanses('D', ChargeLevel.Ready, true), "CARGA but released early");
            Assert.IsTrue(PurifyCharge.Cleanses('D', ChargeLevel.Deep, false));
            Assert.IsFalse(PurifyCharge.Cleanses('N', ChargeLevel.None, false));
            Assert.IsTrue(PurifyCharge.Cleanses('N', ChargeLevel.Ready, false));
            Assert.IsTrue(PurifyCharge.Cleanses('c', ChargeLevel.None, false));
            Assert.IsFalse(PurifyCharge.Cleanses('n', ChargeLevel.Deep, true));
        }

        [Test]
        public void ShippedChargeTime_IsNotLengthened()
        {
            var c = Shipped();
            Assert.LessOrEqual(c.chargeTime, 0.6f);
            Assert.AreEqual(0.4f, c.chargeReady, 1e-4f);
            Assert.AreEqual(2f, c.chargeDeepTime, 1e-4f, "developer's decision 2026-12-07 (roadmap 0s)");
        }
    }
}
