using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The world reacts to the golem (design/arte/capas-de-vida.md, "El mundo reacciona al gólem";
    /// Nucleo.Gameplay.WorldLife): creatures flee and come back, moths are drawn and scattered, plants bend and recover.</summary>
    public sealed class WorldLifeTests
    {
        const float Dt = 1f / 60f;

        static LifeSpecies Runner() => new() { id = "bicho", model = "escarabajo", motion = "run", speed = 0.5f, fleeSpeed = 3f, fearRadius = 2.5f, calmRadius = 5f, calmTime = 2f, wander = 1f, pause = 1f };
        static LifeSpecies Bat() => new() { id = "murcielago", model = "murcielago", motion = "fly", perch = "hang", speed = 1f, fleeSpeed = 4f, fearRadius = 3f, calmRadius = 6f, calmTime = 3f, fleeTime = 1.5f, climb = 0.8f };
        static LifeSpecies Moth() => new() { id = "polilla", model = "polilla", motion = "moth", speed = 0.5f, fleeSpeed = 3f, wander = 0.5f, stillTime = 2f, attractRadius = 6f, orbitRadius = 0.4f, scatterTime = 1f };

        static LifeSense At(Vector2 golem, float speed = 0f, float still = 0f) => new() { golem = golem, core = golem + Vector2.up * 0.5f, speed = speed, stillFor = still };

        static void Run(Critter c, float seconds, LifeSense s) { for (float t = 0; t < seconds; t += Dt) c.Tick(Dt, s); }

        // ------------------------------------------------------------------ run: flee and come back
        [Test]
        public void Runner_GolemComesNear_FleesAwayAndHidesAtTheEndOfItsFloor()
        {
            var c = new Critter(Runner(), new Vector2(10f, 2f), 4f, 16f, 1);
            c.Tick(Dt, At(new Vector2(30f, 3f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Idle));
            Run(c, 0.1f, At(new Vector2(8.5f, 3f))); // golem to its left, within fear
            Assert.That(c.State, Is.EqualTo(CritterState.Flee));
            Assert.That(c.Facing, Is.EqualTo(1), "runs away from the golem");
            Run(c, 4f, At(new Vector2(8.5f, 3f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden));
            Assert.That(c.Pos.x, Is.EqualTo(16f).Within(0.01f));
        }

        [Test]
        public void Runner_Hidden_ComesBackHomeOnlyAfterTheGolemHasBeenFarForCalmTime()
        {
            var c = new Critter(Runner(), new Vector2(10f, 2f), 4f, 16f, 1);
            Run(c, 5f, At(new Vector2(8.5f, 3f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden));
            Run(c, 3f, At(new Vector2(12f, 3f))); // still near home: stays hidden
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden));
            Run(c, 1.5f, At(new Vector2(40f, 3f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden), "calm, but not for calmTime yet");
            Run(c, 0.6f, At(new Vector2(40f, 3f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Return));
            Run(c, 10f, At(new Vector2(40f, 3f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Idle));
            Assert.That(c.Pos.x, Is.InRange(9f, 11f), "back home (strolling round it)");
        }

        [Test]
        public void Runner_GolemStandsBetweenItsHidingPlaceAndHome_StaysHidden()
        {
            var c = new Critter(Runner(), new Vector2(10f, 2f), 4f, 30f, 1);
            Run(c, 10f, At(new Vector2(8.5f, 3f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden));
            Assert.That(c.Pos.x, Is.EqualTo(30f).Within(0.01f));
            Run(c, 6f, At(new Vector2(20f, 3f))); // far from home, but in the way
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden));
        }

        [Test]
        public void Runner_HearsAnImpact_FleesEvenIfTheGolemIsNotClose()
        {
            var c = new Critter(Runner(), new Vector2(10f, 2f), 4f, 16f, 1);
            c.Hear(new Vector2(5f, 2f), 8f, new Vector2(5f, 2f));
            Assert.That(c.State, Is.EqualTo(CritterState.Flee));
            var far = new Critter(Runner(), new Vector2(10f, 2f), 4f, 16f, 2);
            far.Hear(new Vector2(30f, 2f), 8f, new Vector2(30f, 2f));
            Assert.That(far.State, Is.EqualTo(CritterState.Idle), "out of hearing");
        }

        [Test]
        public void Runner_NeverLeavesItsFloor()
        {
            var c = new Critter(Runner(), new Vector2(5f, 2f), 4f, 7f, 3);
            for (int i = 0; i < 2000; i++)
            {
                c.Tick(Dt, At(new Vector2(i % 400 < 200 ? 3f : 30f, 3f)));
                Assert.That(c.Pos.x, Is.InRange(4f, 7f));
                Assert.That(c.Pos.y, Is.EqualTo(2f));
            }
        }

        // ------------------------------------------------------------------ fly: startled off and back
        [Test]
        public void Bat_Startled_FliesUpAndAway_ThenOutOfSight_ThenBackToItsPerch()
        {
            var home = new Vector2(10f, 8f);
            var c = new Critter(Bat(), home, 10f, 10f, 4);
            Run(c, 0.1f, At(new Vector2(12f, 6f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Flee));
            Run(c, 0.7f, At(new Vector2(12f, 6f))); // after the short drop off its perch (Critter.DropTime)
            Assert.That(c.Pos.y, Is.GreaterThan(home.y));
            Assert.That(c.Pos.x, Is.LessThan(home.x), "away from the golem");
            Run(c, 1.2f, At(new Vector2(12f, 6f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden));
            Run(c, 3.5f, At(new Vector2(40f, 6f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Return));
            Run(c, 10f, At(new Vector2(40f, 6f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Idle));
            Assert.That((c.Pos - home).magnitude, Is.LessThan(0.06f));
        }

        [Test]
        public void Bat_HearsAHardLanding_IsStartledFromFarther()
        {
            var c = new Critter(Bat(), new Vector2(10f, 8f), 10f, 10f, 5);
            Run(c, 0.2f, At(new Vector2(16f, 2f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Idle));
            c.Hear(new Vector2(16f, 2f), 9f, new Vector2(16f, 2f));
            Assert.That(c.State, Is.EqualTo(CritterState.Flee));
        }

        // ------------------------------------------------------------------ moths: drawn to the core, scattered
        [Test]
        public void Moth_GolemStillLongEnough_IsDrawnToTheCore()
        {
            var home = new Vector2(10f, 3.5f);
            var c = new Critter(Moth(), home, 10f, 10f, 6);
            var golem = new Vector2(12f, 2f);
            float still = 0f;
            for (float t = 0; t < 1.5f; t += Dt) { still += Dt; c.Tick(Dt, At(golem, 0f, still)); }
            Assert.That(c.State, Is.EqualTo(CritterState.Idle), "not still long enough yet");
            for (float t = 0; t < 4f; t += Dt) { still += Dt; c.Tick(Dt, At(golem, 0f, still)); }
            Assert.That(c.State, Is.EqualTo(CritterState.Attracted));
            Assert.That((c.Pos - (golem + Vector2.up * 0.5f)).magnitude, Is.LessThan(0.7f), "orbiting the core");
        }

        [Test]
        public void Moth_TooFarFromTheGolem_IsNotDrawn()
        {
            var c = new Critter(Moth(), new Vector2(10f, 3.5f), 10f, 10f, 7);
            float still = 0f;
            for (float t = 0; t < 6f; t += Dt) { still += Dt; c.Tick(Dt, At(new Vector2(30f, 2f), 0f, still)); }
            Assert.That(c.State, Is.EqualTo(CritterState.Idle));
        }

        [Test]
        public void Moth_GolemMoves_ScattersThenDriftsHome()
        {
            var home = new Vector2(10f, 3.5f);
            var c = new Critter(Moth(), home, 10f, 10f, 8);
            var golem = new Vector2(12f, 2f);
            float still = 0f;
            for (float t = 0; t < 5f; t += Dt) { still += Dt; c.Tick(Dt, At(golem, 0f, still)); }
            Assert.That(c.State, Is.EqualTo(CritterState.Attracted));
            var before = c.Pos;
            c.Tick(Dt, At(golem, 3f, 0f)); // it moves
            Assert.That(c.State, Is.EqualTo(CritterState.Flee));
            Run(c, 0.5f, At(golem + Vector2.right * 2f, 3f, 0f));
            Assert.That((c.Pos - golem).magnitude, Is.GreaterThan((before - golem).magnitude), "away from the golem");
            Run(c, 8f, At(new Vector2(30f, 2f), 3f, 0f));
            Assert.That(c.State, Is.EqualTo(CritterState.Idle));
            Assert.That((c.Pos - home).magnitude, Is.LessThan(1f));
        }

        // ------------------------------------------------------------------ plants: bend and spring back
        static LifeBend Bend() => new() { radius = 1.3f, push = 0.38f, maxBend = 0.6f, refSpeed = 6f, minSpeed = 0.6f, spacing = 0.9f, frequency = 0.9f, damping = 0.22f, impactRadius = 5f, impactBend = 0.3f, impactFrequency = 2.6f, impactDamping = 0.14f };

        [Test]
        public void Plant_GolemWalksThrough_BendsTheWayItGoes()
        {
            var w = new WakeField(Bend());
            var plant = new Vector2(10f, 2f);
            for (float x = 7f; x < 10.2f; x += 6f * Dt) w.Step(Dt, new Vector2(x, 2f), new Vector2(6f, 0f));
            Assert.That(w.BendAt(plant), Is.GreaterThan(0.2f));
            var left = new WakeField(Bend());
            for (float x = 13f; x > 9.8f; x -= 6f * Dt) left.Step(Dt, new Vector2(x, 2f), new Vector2(-6f, 0f));
            Assert.That(left.BendAt(plant), Is.LessThan(-0.2f));
        }

        [Test]
        public void Plant_AfterThePass_SpringsBack_OvershootingOnceAndSettling()
        {
            var w = new WakeField(Bend());
            var plant = new Vector2(10f, 2f);
            for (float x = 7f; x < 10.2f; x += 6f * Dt) w.Step(Dt, new Vector2(x, 2f), new Vector2(6f, 0f));
            float min = 0f;
            for (float t = 0; t < 1.2f; t += Dt) { w.Step(Dt, new Vector2(30f, 2f), Vector2.zero); min = Mathf.Min(min, w.BendAt(plant)); }
            Assert.That(min, Is.LessThan(-0.01f), "a springy return overshoots");
            for (float t = 0; t < 5f; t += Dt) w.Step(Dt, new Vector2(30f, 2f), Vector2.zero);
            Assert.That(Mathf.Abs(w.BendAt(plant)), Is.LessThan(0.01f), "settled");
            Assert.That(w.Live, Is.EqualTo(0));
        }

        [Test]
        public void Plant_StandingGolem_LeavesNoWake_AndFarPlantsNeverBend()
        {
            var w = new WakeField(Bend());
            for (int i = 0; i < 60; i++) w.Step(Dt, new Vector2(10f, 2f), new Vector2(0.2f, 0f));
            Assert.That(w.Live, Is.EqualTo(0));
            for (float x = 7f; x < 10.2f; x += 6f * Dt) w.Step(Dt, new Vector2(x, 2f), new Vector2(6f, 0f));
            Assert.That(w.BendAt(new Vector2(20f, 2f)), Is.EqualTo(0f));
            Assert.That(w.BendAt(new Vector2(10f, 8f)), Is.EqualTo(0f), "a plant on a ledge far above");
        }

        [Test]
        public void Plant_Impact_PushesBothSidesOutward()
        {
            var w = new WakeField(Bend());
            w.Impact(new Vector2(10f, 2f), 1f);
            Assert.That(w.BendAt(new Vector2(12f, 2f)), Is.GreaterThan(0f));
            Assert.That(w.BendAt(new Vector2(8f, 2f)), Is.LessThan(0f));
        }

        [Test]
        public void Plant_BendIsCapped_AndTheWakeCountIsFixed()
        {
            var w = new WakeField(Bend());
            for (int i = 0; i < 100; i++) { w.Impact(new Vector2(10f, 2f), 3f); w.Step(Dt, new Vector2(10f + i, 2f), new Vector2(6f, 0f)); }
            Assert.That(Mathf.Abs(w.BendAt(new Vector2(11f, 2f))), Is.LessThanOrEqualTo(0.6f));
            Assert.That(w.Live, Is.LessThanOrEqualTo(WakeField.Count));
        }

        // ------------------------------------------------------------------ counts and data
        [Test]
        public void Counts_CappedPerRoom_AndSkyOnlyInOpenRooms()
        {
            var cfg = new LifeConfig { maxCrittersPerRoom = 5 };
            var b = new LifeBiome { life = new[] { new LifeEntry { species = "a", per30m = 3f }, new LifeEntry { species = "b", per30m = 4f, where = "sky" }, new LifeEntry { species = "c", per30m = 2f, where = "interior" } } };
            var open = cfg.Counts(b, 30f, true);
            Assert.That(open, Is.EqualTo(new[] { 3, 2, 0 }));
            var cave = cfg.Counts(b, 30f, false);
            Assert.That(cave, Is.EqualTo(new[] { 3, 0, 2 }));
        }

        [Test]
        public void VidaJson_Parses_AndValidates()
        {
            var cfg = LifeConfig.FromJson(File.ReadAllText("Assets/Nucleo/Data/Resources/vida.json"));
            Assert.That(cfg.Validate(), Is.Empty);
            Assert.That(cfg.species.Length, Is.GreaterThanOrEqualTo(4));
            Assert.That(cfg.Biome("grieta"), Is.Not.Null);
            Assert.That(cfg.Biome("no-existe")?.biome, Is.EqualTo("*"));
        }
    }
}
