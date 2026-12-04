using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests.EditMode
{
    /// <summary>The achievements (design/arte/titulo.md, "Logros que existen"): earned by a flag or a key in any slot, and
    /// the data file with its icons and texts.</summary>
    public sealed class AchievementsTests
    {
        const string DataPath = "Assets/Nucleo/Data/Resources/logros.json";

        static AchievementDef ByFlag() => new() { id = "LIBRE", flag = "P1:libre" };
        static AchievementDef ByKey() => new() { id = "PURIFICADOR", key = "PURIFICAR" };

        [Test]
        public void Earned_ByItsFlagOrItsKey_NotOtherwise()
        {
            var s = new GameState();
            Assert.IsFalse(Achievements.Earned(ByFlag(), s));
            Assert.IsFalse(Achievements.Earned(ByKey(), s));
            s.SetFlag("P1:libre");
            Assert.IsTrue(Achievements.Earned(ByFlag(), s));
            Assert.IsFalse(Achievements.Earned(ByKey(), s));
            s.keys.Add("PURIFICAR");
            Assert.IsTrue(Achievements.Earned(ByKey(), s));
        }

        [Test]
        public void EarnedAny_CountsAnySlot_AndEmptySlotsAreNull()
        {
            var got = new GameState(); got.keys.Add("PURIFICAR");
            Assert.IsTrue(Achievements.EarnedAny(ByKey(), new[] { null, new GameState(), got }));
            Assert.IsFalse(Achievements.EarnedAny(ByKey(), new GameState[] { null, null, null }));
            Assert.IsFalse(Achievements.EarnedAny(null, new[] { got }));
            Assert.IsFalse(Achievements.Earned(ByKey(), null));
        }

        [Test]
        public void Count_IsTheEarnedOnes()
        {
            var list = new AchievementList { achievements = new[] { ByFlag(), ByKey() } };
            var s = new GameState(); s.SetFlag("P1:libre");
            Assert.AreEqual(1, Achievements.Count(list, new[] { s }));
            Assert.AreEqual(0, Achievements.Count(list, null));
        }

        [Test]
        public void DataFile_ListsLibreAndPurificador_WithIconsAndTexts()
        {
            var list = AchievementList.FromJson(File.ReadAllText(DataPath));
            CollectionAssert.AreEqual(new[] { "LIBRE", "PURIFICADOR" }, System.Array.ConvertAll(list.achievements, a => a.id));
            string sprites = File.ReadAllText("Assets/Nucleo/Data/Resources/ui-sprites.txt");
            foreach (var lang in new[] { "es", "en" })
            {
                var table = LocTable.ParseFlatJson(File.ReadAllText($"Assets/Nucleo/Data/Resources/loc/{lang}.json"));
                foreach (var a in list.achievements)
                {
                    Assert.IsTrue(table.ContainsKey($"ach.{a.id}.name") && table.ContainsKey($"ach.{a.id}.desc"), $"{lang}: texts of {a.id}");
                }
            }
            foreach (var a in list.achievements)
            {
                Assert.IsTrue(sprites.Contains("@ " + a.icon + " "), $"icon {a.icon}");
                Assert.IsTrue(!string.IsNullOrEmpty(a.flag) || !string.IsNullOrEmpty(a.key), $"{a.id} needs a flag or a key");
            }
        }
    }
}
