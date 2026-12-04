using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests.EditMode
{
    /// <summary>The people of the prologue's vignettes (Assets/Nucleo/Scripts/Gameplay/HumanProfile.cs): profile
    /// validation.</summary>
    public sealed class HumanProfileTests
    {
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
    }
}
