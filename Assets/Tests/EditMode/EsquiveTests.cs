using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Roadmap 0ab (2026-12-07): the dash split in two. ESQUIVE (G11) is the dash without breaking anything;
    /// FUERZA (L8, "embestida de piedra") makes it break what is IRammable. Old saves with FUERZA, or past G11, get ESQUIVE.</summary>
    public sealed class EsquiveTests
    {
        const float Dt = 1f / 120f;

        static GameState With(params string[] keys) { var s = new GameState(); foreach (var k in keys) s.Give(k); return s; }

        static GiantMotor MotorFor(GameState s) => new GiantMotor(new GiantMotorConfig()) { Abilities = s.Abilities };

        [Test]
        public void Esquive_Dashes_ButDoesNotBreak()
        {
            var m = MotorFor(With("PURIFICAR", "ESQUIVE"));
            Assert.That(m.Step(new GiantInput { ramPressed = true }, true, Dt).HasFlag(GiantEvents.RamStarted), Is.True);
            Assert.That(m.Action, Is.EqualTo(GiantAction.Ram));
            Assert.That(m.Dodging, Is.True, "the i-frames come with the ESQUIVE");
            Assert.That(m.CanBreak, Is.False);
        }

        [Test]
        public void EsquiveAndFuerza_DashAndBreak()
        {
            var s = With("ESQUIVE", "FUERZA");
            Assert.That(s.Abilities, Is.EqualTo(GiantAbilities.Ram | GiantAbilities.Break));
            var m = MotorFor(s);
            Assert.That(m.Step(new GiantInput { ramPressed = true }, true, Dt).HasFlag(GiantEvents.RamStarted), Is.True);
            Assert.That(m.CanBreak, Is.True);
        }

        [Test]
        public void NoKey_NoDash()
        {
            var m = MotorFor(With("PURIFICAR"));
            Assert.That(m.Step(new GiantInput { ramPressed = true }, true, Dt).HasFlag(GiantEvents.RamStarted), Is.False);
            Assert.That(m.CanBreak, Is.False);
        }

        [Test]
        public void OldSave_WithFuerza_LoadsWithEsquive()
        {
            var old = With("PURIFICAR", "LIANAS", "FUERZA");
            old.keys.Remove("ESQUIVE");
            var s = GameState.FromJson(old.ToJson());
            Assert.That(s.Has("ESQUIVE"), Is.True);
            Assert.That(s.Has("FUERZA"), Is.True);
            Assert.That(s.Abilities & (GiantAbilities.Ram | GiantAbilities.Break), Is.EqualTo(GiantAbilities.Ram | GiantAbilities.Break));
        }

        [Test]
        public void OldSave_PastG11_LoadsWithEsquive()
        {
            var old = With("PURIFICAR", "LIANAS", "LEER", "VETA:corteza"); old.SetFlag("G11:boss");
            Assert.That(GameState.FromJson(old.ToJson()).Has("ESQUIVE"), Is.True, "G11's altar now gives ESQUIVE; it was taken");
        }

        [Test]
        public void SaveBeforeG11_GetsNothing()
        {
            var s = GameState.FromJson(With("PURIFICAR", "LIANAS").ToJson());
            Assert.That(s.Has("ESQUIVE"), Is.False);
            Assert.That(GameState.FromJson("").Has("ESQUIVE"), Is.False, "a new game starts without it");
        }

        [Test]
        public void Migrate_IsIdempotent()
        {
            var s = With("FUERZA");
            Assert.That(s.MigrateDash(), Is.True);
            Assert.That(s.MigrateDash(), Is.False);
            Assert.That(s.keys.FindAll(k => k == "ESQUIVE").Count, Is.EqualTo(1));
        }

        [Test]
        public void G11_GivesEsquive_L8KeepsFuerza_CortezaMovedToG12()
        {
            var g = JsonUtility.FromJson<ZoneDef>(File.ReadAllText("Assets/Nucleo/Data/Zones/grieta.json"));
            var l = JsonUtility.FromJson<ZoneDef>(File.ReadAllText("Assets/Nucleo/Data/Zones/lagos.json"));
            Assert.That(g.Find("G11").gives, Is.EqualTo(new[] { "ESQUIVE" }));
            Assert.That(l.Find("L8").gives, Does.Contain("FUERZA"));
            var g12 = g.Find("G12");
            Assert.That(System.Array.Exists(g12.gifts, x => System.Array.IndexOf(x.gives, "VETA:corteza") >= 0), Is.True, "Corteza on G12's altar");
            var cat = AbilityCatalog.FromJson(File.ReadAllText("Assets/Nucleo/Data/abilities.json"));
            Assert.That(cat.IsAbility("ESQUIVE"), Is.True, "the NEW POWER panel explains it");
        }
    }
}
