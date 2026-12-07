using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>Roadmap 0l: the purify charge's levels (ready at 0.4, deep at a full charge with CARGA).</summary>
    public class PurifyChargeTests
    {
        static GiantMotorConfig Shipped() => UnityEngine.JsonUtility.FromJson<GiantMotorConfig>(
            System.IO.File.ReadAllText("Assets/Nucleo/Data/giant-motor.json"));

        [TestCase(0f, false, ChargeLevel.None)]
        [TestCase(0.39f, true, ChargeLevel.None)]
        [TestCase(0.4f, false, ChargeLevel.Ready)]
        [TestCase(0.99f, true, ChargeLevel.Ready)]
        [TestCase(1f, false, ChargeLevel.Ready)]
        [TestCase(1f, true, ChargeLevel.Deep)]
        public void Level_FromTheShippedThresholds(float charge, bool carga, ChargeLevel expected)
        {
            var c = Shipped();
            Assert.AreEqual(expected, PurifyCharge.Level(charge, carga, c.chargeReady, c.chargeDeep));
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
            Assert.AreEqual(1f, c.chargeDeep, 1e-4f);
        }
    }
}
