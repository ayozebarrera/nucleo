using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Heart stones (design/sistemas/piedras-de-corazon.md § 8): counting, new heart, cap, save/load, Corteza.</summary>
    public sealed class HeartStonesTests
    {
        const int PerHeart = 3, MaxHearts = 2;

        static HeartStoneConfig Config(bool heal = true) => new() { fragmentsPerHeart = PerHeart, maxExtraHearts = MaxHearts, healOnHeart = heal };

        static GameState Hurt()
        {
            var s = new GameState();
            s.Damage(2);
            return s;
        }

        [Test] public void Collect_LooseStones_CountWithoutChangingHealth()
        {
            var c = Config(); var s = Hurt();
            int max = s.maxHealth, hp = s.health;
            for (int i = 1; i < PerHeart; i++)
            {
                Assert.That(HeartStones.Collect(s, c), Is.EqualTo(HeartStoneResult.Stone));
                Assert.That(HeartStones.Loose(s.heartStones, c), Is.EqualTo(i));
            }
            Assert.That(s.maxHealth, Is.EqualTo(max));
            Assert.That(s.health, Is.EqualTo(hp));
            Assert.That(HeartStones.Hearts(s.heartStones, c), Is.EqualTo(0));
        }

        [Test] public void Collect_CompletingAHeart_RaisesMaxHealthAndHeals()
        {
            var c = Config(); var s = Hurt();
            int max = s.maxHealth;
            for (int i = 1; i < PerHeart; i++) HeartStones.Collect(s, c);
            Assert.That(HeartStones.Collect(s, c), Is.EqualTo(HeartStoneResult.Heart));
            Assert.That(s.maxHealth, Is.EqualTo(max + 1));
            Assert.That(s.health, Is.EqualTo(max + 1));
            Assert.That(HeartStones.Loose(s.heartStones, c), Is.EqualTo(0));
            Assert.That(HeartStones.Hearts(s.heartStones, c), Is.EqualTo(1));
        }

        [Test] public void Collect_WithoutHealOnHeart_KeepsHealth()
        {
            var c = Config(heal: false); var s = Hurt();
            int hp = s.health, max = s.maxHealth;
            for (int i = 0; i < PerHeart; i++) HeartStones.Collect(s, c);
            Assert.That(s.maxHealth, Is.EqualTo(max + 1));
            Assert.That(s.health, Is.EqualTo(hp));
        }

        [Test] public void Collect_AtCap_ChangesNothing()
        {
            var c = Config(); var s = new GameState();
            int max = s.maxHealth;
            for (int i = 0; i < c.MaxStones; i++) HeartStones.Collect(s, c);
            Assert.That(s.maxHealth, Is.EqualTo(max + MaxHearts));
            Assert.That(HeartStones.AtCap(s.heartStones, c), Is.True);
            s.Damage(1);
            int hp = s.health;
            Assert.That(HeartStones.Collect(s, c), Is.EqualTo(HeartStoneResult.Capped));
            Assert.That(s.heartStones, Is.EqualTo(c.MaxStones));
            Assert.That(s.maxHealth, Is.EqualTo(max + MaxHearts));
            Assert.That(s.health, Is.EqualTo(hp));
            Assert.That(HeartStones.Loose(s.heartStones, c), Is.EqualTo(0));
        }

        [Test] public void SaveLoad_KeepsStonesAndHearts_AndReconcileIsIdempotent()
        {
            var c = Config(); var s = new GameState();
            int max = s.maxHealth;
            for (int i = 0; i < PerHeart + 1; i++) HeartStones.Collect(s, c);
            var l = GameState.FromJson(s.ToJson());
            Assert.That(l.heartStones, Is.EqualTo(PerHeart + 1));
            Assert.That(l.heartStoneHearts, Is.EqualTo(1));
            Assert.That(l.maxHealth, Is.EqualTo(max + 1));
            Assert.That(HeartStones.Reconcile(l, c), Is.EqualTo(0));
            Assert.That(HeartStones.Reconcile(l, c), Is.EqualTo(0));
            Assert.That(l.maxHealth, Is.EqualTo(max + 1));
            Assert.That(HeartStones.Loose(l.heartStones, c), Is.EqualTo(1));
        }

        [Test] public void Reconcile_GrantsOwedHearts_WithoutHealing_AndClampsToCap()
        {
            var c = Config(); var s = Hurt();
            int max = s.maxHealth, hp = s.health;
            s.Give(HeartStones.Key); s.Give(HeartStones.Key); s.Give(HeartStones.Key);   // raw count (forced state, -nucleoKeys)
            Assert.That(s.maxHealth, Is.EqualTo(max));
            Assert.That(HeartStones.Reconcile(s, c), Is.EqualTo(1));
            Assert.That(s.maxHealth, Is.EqualTo(max + 1));
            Assert.That(s.health, Is.EqualTo(hp));
            s.heartStones = c.MaxStones + PerHeart;
            HeartStones.Reconcile(s, c);
            Assert.That(s.heartStones, Is.EqualTo(c.MaxStones));
            Assert.That(s.maxHealth, Is.EqualTo(max + MaxHearts));
        }

        [Test] public void OldSave_WithoutTheFields_HasNoStones()
        {
            var l = GameState.FromJson("{\"health\":4,\"maxHealth\":5}");
            Assert.That(l.heartStones, Is.EqualTo(0));
            Assert.That(HeartStones.Reconcile(l, Config()), Is.EqualTo(0));
            Assert.That(l.maxHealth, Is.EqualTo(5));
        }

        [Test] public void VetaBonus_AddsOnTopOfTheStoneHeart()
        {
            var catalog = new VetaCatalog
            {
                rules = new VetaRules { baseSlots = 3, fragmentsPerSlot = 2, maxSlots = 7, minMaxHealth = 1 },
                vetas = new[] { new VetaDef { id = "corteza", name = "Corteza", cost = 1, effects = new[] { new VetaEffect { stat = VetaStats.MaxHealth, op = "add", value = 1f } } } },
            };
            var c = Config(); var s = new GameState();
            int max = s.maxHealth;
            var l = new VetaLoadout(s, catalog);
            Assert.That(l.Grant("corteza"), Is.True);
            Assert.That(l.Equip("corteza", true), Is.EqualTo(VetaResult.Ok));
            for (int i = 0; i < PerHeart; i++) HeartStones.Collect(s, c);
            Assert.That(l.MaxHealth, Is.EqualTo(max + 2));
        }

        [Test] public void DataFile_LoadsInRange_AndRoomsStayUnderTheCap()
        {
            string dir = Path.Combine(Application.dataPath, "Nucleo/Data");
            var c = HeartStoneConfig.FromJson(File.ReadAllText(Path.Combine(dir, "piedras-corazon.json")));
            Assert.That(c.Validate(), Is.Empty, string.Join("\n", c.Validate()));
            int placed = 0;
            foreach (var f in Directory.GetFiles(Path.Combine(dir, "Zones"), "*.json"))
                placed += HeartStones.CountInZone(JsonUtility.FromJson<ZoneDef>(File.ReadAllText(f)));
            Assert.That(placed, Is.LessThanOrEqualTo(c.MaxStones));
        }

        [Test] public void Config_Defaults_OnEmptyJson_AndBadValuesAreRejected()
        {
            Assert.That(HeartStoneConfig.FromJson(null).Validate(), Is.Empty);
            Assert.That(new HeartStoneConfig { fragmentsPerHeart = 0 }.Validate(), Is.Not.Empty);
        }
    }
}
