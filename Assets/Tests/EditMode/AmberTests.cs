using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Amber (design/sistemas/economia-y-mejoras.md § 2 and § 11.1): drops, cap, spending, the death chunk
    /// (left, replaced, recovered) and the save round trip.</summary>
    public sealed class AmberTests
    {
        static AmberConfig Config() => new() { enemyMin = 1, enemyMax = 3, cleanseMin = 5, cleanseMax = 10, bigCrustCells = 6, maxCarried = 100 };

        [Test] public void Roll_CoversTheWholeRange_AtBothEnds()
        {
            Assert.That(Amber.Roll(1, 3, 0f), Is.EqualTo(1));
            Assert.That(Amber.Roll(1, 3, 0.5f), Is.EqualTo(2));
            Assert.That(Amber.Roll(1, 3, 0.9999f), Is.EqualTo(3));
            Assert.That(Amber.Roll(1, 3, 1f), Is.EqualTo(3));
            Assert.That(Amber.Roll(4, 4, 0.7f), Is.EqualTo(4));
        }

        [Test] public void EnemyDrop_StaysInsideItsRange()
        {
            var c = Config();
            for (int i = 0; i <= 20; i++)
            {
                int n = Amber.EnemyDrop(c, i / 20f);
                Assert.That(n, Is.InRange(c.enemyMin, c.enemyMax));
            }
        }

        [Test] public void CleanseDrop_OnlyBigCorruption_AndOnlyTheFirstTime()
        {
            var c = Config(); var s = new GameState();
            Assert.That(Amber.CleanseDrop(s, "G1:N:3,4", 'N', 2, c, 0f), Is.EqualTo(c.cleanseMin));
            Assert.That(Amber.CleanseDrop(s, "G1:D:3,4", 'D', 1, c, 0.9999f), Is.EqualTo(c.cleanseMax));
            Assert.That(Amber.CleanseDrop(s, "G1:c:1,1", 'c', c.bigCrustCells - 1, c, 0.5f), Is.EqualTo(0), "a small crust pays nothing");
            Assert.That(Amber.CleanseDrop(s, "G1:c:1,1", 'c', c.bigCrustCells, c, 0.5f), Is.InRange(c.cleanseMin, c.cleanseMax));
            Assert.That(Amber.CleanseDrop(s, "G1:X:1,1", 'X', 40, c, 0.5f), Is.EqualTo(0), "thorns are not a node or crust");
            s.SetFlag("G1:N:3,4");
            Assert.That(Amber.CleanseDrop(s, "G1:N:3,4", 'N', 2, c, 0.5f), Is.EqualTo(0), "already purified");
        }

        [Test] public void Add_ClampsToTheCap_AndSpendNeedsEnough()
        {
            var c = Config(); var s = new GameState();
            Assert.That(Amber.Add(s, 60, c), Is.EqualTo(60));
            Assert.That(Amber.Add(s, 60, c), Is.EqualTo(40));
            Assert.That(s.amber, Is.EqualTo(c.maxCarried));
            Assert.That(Amber.Add(s, -5, c), Is.EqualTo(0));
            Assert.That(Amber.Spend(s, 101), Is.False);
            Assert.That(s.amber, Is.EqualTo(100));
            Assert.That(Amber.Spend(s, 30), Is.True);
            Assert.That(s.amber, Is.EqualTo(70));
            Assert.That(Amber.CanAfford(s, -1), Is.False);
        }

        [Test] public void Die_LeavesTheCarriedAmberInAChunk_AndOnePunchRecoversItAll()
        {
            var c = Config(); var s = new GameState();
            Amber.Add(s, 23, c);
            var d = Amber.Die(s, "G5", 12.5f, 3f);
            Assert.That(d.left, Is.EqualTo(23));
            Assert.That(d.lost, Is.EqualTo(0));
            Assert.That(s.amber, Is.EqualTo(0));
            Assert.That(Amber.ChunkIn(s, "G5"), Is.True);
            Assert.That(Amber.ChunkIn(s, "G6"), Is.False);
            Assert.That((s.amberChunkX, s.amberChunkY), Is.EqualTo((12.5f, 3f)));
            Amber.Add(s, 4, c); // picked up on the way back
            Assert.That(Amber.Recover(s), Is.EqualTo(23));
            Assert.That(s.amber, Is.EqualTo(27));
            Assert.That(Amber.HasChunk(s), Is.False);
            Assert.That(Amber.Recover(s), Is.EqualTo(0), "a second punch finds nothing");
        }

        [Test] public void DyingAgainBeforeRecovering_LosesTheOldChunk_AndTheNewOneReplacesIt()
        {
            var c = Config(); var s = new GameState();
            Amber.Add(s, 30, c);
            Amber.Die(s, "G5", 1f, 1f);
            Amber.Add(s, 7, c);
            var d = Amber.Die(s, "G8", 2f, 2f);
            Assert.That(d.lost, Is.EqualTo(30));
            Assert.That(d.left, Is.EqualTo(7));
            Assert.That(Amber.ChunkIn(s, "G8"), Is.True);
            Assert.That(Amber.ChunkIn(s, "G5"), Is.False);
            Assert.That(Amber.Recover(s), Is.EqualTo(7));
        }

        [Test] public void DyingWithNothingCarried_LeavesNoChunk_ButStillLosesTheOldOne()
        {
            var c = Config(); var s = new GameState();
            var none = Amber.Die(s, "G1", 0f, 0f);
            Assert.That((none.left, none.lost), Is.EqualTo((0, 0)));
            Assert.That(Amber.HasChunk(s), Is.False);
            Amber.Add(s, 9, c);
            Amber.Die(s, "G5", 1f, 1f);
            var again = Amber.Die(s, "G6", 1f, 1f);
            Assert.That((again.left, again.lost), Is.EqualTo((0, 9)));
            Assert.That(Amber.HasChunk(s), Is.False);
        }

        [Test] public void SaveLoad_KeepsAmberAndTheChunk()
        {
            var c = Config(); var s = new GameState();
            Amber.Add(s, 41, c);
            Amber.Die(s, "K3", 7.25f, 9.5f);
            Amber.Add(s, 5, c);
            var l = GameState.FromJson(s.ToJson());
            Assert.That(l.amber, Is.EqualTo(5));
            Assert.That(l.amberChunkRoom, Is.EqualTo("K3"));
            Assert.That(l.amberChunkX, Is.EqualTo(7.25f));
            Assert.That(l.amberChunkY, Is.EqualTo(9.5f));
            Assert.That(Amber.Recover(l), Is.EqualTo(41));
            Assert.That(l.amber, Is.EqualTo(46));
        }

        [Test] public void OldSave_WithoutTheFields_HasNoAmberAndNoChunk()
        {
            var l = GameState.FromJson("{\"health\":4,\"maxHealth\":5,\"saveRoom\":\"G3\"}");
            Assert.That(l.amber, Is.EqualTo(0));
            Assert.That(Amber.HasChunk(l), Is.False);
            Assert.That(Amber.Recover(l), Is.EqualTo(0));
        }

        [Test] public void Drops_SplitTheAmountEvenly_UnderTheMaximum()
        {
            Assert.That(Amber.Drops(0, 8), Is.Empty);
            Assert.That(Amber.Drops(3, 8), Is.EqualTo(new[] { 1, 1, 1 }));
            Assert.That(Amber.Drops(10, 4), Is.EqualTo(new[] { 3, 3, 2, 2 }));
            int sum = 0; foreach (var n in Amber.Drops(37, 8)) sum += n;
            Assert.That(sum, Is.EqualTo(37));
        }

        [Test] public void DataFile_LoadsInRange_AndDefaultsAreValid()
        {
            Assert.That(AmberConfig.FromJson(null).Validate(), Is.Empty);
            var c = AmberConfig.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/ambar.json")));
            Assert.That(c.Validate(), Is.Empty, string.Join("\n", c.Validate()));
            Assert.That((c.enemyMin, c.enemyMax, c.cleanseMin, c.cleanseMax), Is.EqualTo((1, 3, 5, 10)), "§ 2: 1-3 per enemy, 5-10 per node");
            var bad = new AmberConfig { enemyMin = 4, enemyMax = 2, maxDrops = 0 };
            Assert.That(bad.Validate().Count, Is.GreaterThanOrEqualTo(2));
        }
    }
}
