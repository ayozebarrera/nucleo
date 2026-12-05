using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The fauna of each zone (design/arte/capas-de-vida.md, "Fauna propia de cada zona"; Nucleo.Gameplay.WorldLife):
    /// swimmers that bolt when the golem wades in, bats that let go of their perch, herons that stand still and take off,
    /// wall lizards that run into their crack, frogs that hop. Ambience only.</summary>
    public sealed class FaunaZonasTests
    {
        const float Dt = 1f / 60f;
        static readonly Rect Pool = Rect.MinMaxRect(0f, -4f, 20f, 0f);

        static LifeSpecies Fish() => new() { id = "pez", model = "pez", motion = "swim", speed = 0.5f, fleeSpeed = 3f, fearRadius = 3.5f, calmRadius = 6f, calmTime = 2f, wander = 1f };
        static LifeSpecies Heron() => new() { id = "garza", model = "garza", motion = "fly", perch = "stand", speed = 1f, fleeSpeed = 3f, fearRadius = 4.5f, calmRadius = 9f, calmTime = 3f, fleeTime = 2.5f, climb = 0.75f };
        static LifeSpecies Bat() => new() { id = "murcielago", model = "murcielago", motion = "fly", perch = "hang", cluster = 3, speed = 1f, fleeSpeed = 4f, fearRadius = 3f, calmRadius = 6f, calmTime = 3f, fleeTime = 1.5f, climb = 0.8f };
        static LifeSpecies WallLizard() => new() { id = "salamandra", model = "lagarto", motion = "run", surface = "wall", speed = 0.5f, fleeSpeed = 3f, fearRadius = 2.8f, calmRadius = 6f, calmTime = 2f, wander = 1f, pause = 1f };
        static LifeSpecies Frog() => new() { id = "ranita", model = "ranita", motion = "run", hop = 0.25f, speed = 0.8f, fleeSpeed = 3f, fearRadius = 2.4f, calmRadius = 5f, calmTime = 2f, wander = 1.5f, pause = 0.5f };

        static LifeSense At(Vector2 golem, bool inWater = false) => new() { golem = golem, core = golem + Vector2.up * 0.5f, inWater = inWater };

        static void Run(Critter c, float seconds, LifeSense s) { for (float t = 0; t < seconds; t += Dt) c.Tick(Dt, s); }

        // ------------------------------------------------------------------ swim
        [Test]
        public void Swim_Idle_StaysInsideItsPool()
        {
            var c = new Critter(Fish(), new Vector2(10f, -2f), Pool, 3);
            for (int i = 0; i < 1200; i++)
            {
                c.Tick(Dt, At(new Vector2(40f, 1f)));
                Assert.That(Pool.Contains(c.Pos), Is.True, $"left its pool at {c.Pos}");
            }
            Assert.That(c.State, Is.EqualTo(CritterState.Idle));
            Assert.That(c.Moving, Is.True, "a fish keeps swimming");
        }

        [Test]
        public void Swim_GolemOnTheShore_DoesNotScareIt()
        {
            var c = new Critter(Fish(), new Vector2(10f, -1f), Pool, 3);
            Run(c, 1f, At(new Vector2(c.Pos.x + 1f, 0.5f), inWater: false));
            Assert.That(c.State, Is.EqualTo(CritterState.Idle));
        }

        [Test]
        public void Swim_GolemWadesIn_DartsToTheFarBottomCorner_AndWaitsThere()
        {
            var c = new Critter(Fish(), new Vector2(10f, -2f), Pool, 3);
            var golem = new Vector2(c.Pos.x - 1.5f, -1.5f); // in the water, to its left
            Run(c, 0.1f, At(golem, inWater: true));
            Assert.That(c.State, Is.EqualTo(CritterState.Flee));
            Run(c, 8f, At(golem, inWater: true));
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden));
            Assert.That(c.Pos.x, Is.InRange(Pool.xMax - 1.55f, Pool.xMax), "the far side, away from the golem");
            Assert.That(c.Pos.y, Is.InRange(Pool.yMin, Pool.yMin + 0.65f), "at the bottom");
            Run(c, 5f, At(golem, inWater: true));
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden), "the golem is still in its pool");
        }

        [Test]
        public void Swim_GolemLeavesTheWater_ComesBackToSwimRoundHome()
        {
            var home = new Vector2(10f, -2f);
            var c = new Critter(Fish(), home, Pool, 3);
            Run(c, 8f, At(new Vector2(8.5f, -1.5f), inWater: true));
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden));
            Run(c, 2.2f, At(new Vector2(8.5f, 1f), inWater: false)); // climbed out on the bank, close by
            Assert.That(c.State, Is.EqualTo(CritterState.Return));
            Run(c, 15f, At(new Vector2(8.5f, 1f), inWater: false));
            Assert.That(c.State, Is.EqualTo(CritterState.Idle));
            Assert.That((c.Pos - home).magnitude, Is.LessThan(1.6f), "back round home");
        }

        // ------------------------------------------------------------------ hang: lets go, flies, comes back
        [Test]
        public void Hang_Startled_LetsGoOfItsPerchFirst_ThenFliesUpAndAway()
        {
            var home = new Vector2(10f, 8f);
            var c = new Critter(Bat(), home, 10f, 10f, 4);
            Run(c, 1f, At(new Vector2(30f, 2f)));
            Assert.That(c.Pos, Is.EqualTo(home), "perched: not moving");
            Assert.That(c.Moving, Is.False);
            Run(c, Critter.DropTime * 0.8f, At(new Vector2(11.5f, 6.5f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Flee));
            Assert.That(c.Pos.y, Is.LessThan(home.y - 0.2f), "drops off the perch");
            Assert.That(c.Pos.x, Is.EqualTo(home.x).Within(0.001f), "straight down");
            Run(c, 1f, At(new Vector2(11.5f, 6.5f)));
            Assert.That(c.Pos.y, Is.GreaterThan(home.y), "then climbs");
            Assert.That(c.Pos.x, Is.LessThan(home.x), "away from the golem");
        }

        [Test]
        public void Hang_ComesBack_ToExactlyItsPerch()
        {
            var home = new Vector2(10f, 8f);
            var c = new Critter(Bat(), home, 10f, 10f, 4);
            Run(c, 2f, At(new Vector2(11.5f, 6.5f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden));
            Run(c, 15f, At(new Vector2(40f, 2f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Idle));
            Assert.That(c.Pos, Is.EqualTo(home));
        }

        // ------------------------------------------------------------------ stand: still, takes off
        [Test]
        public void Stand_Calm_StaysPerfectlyStill()
        {
            var home = new Vector2(5f, 1f);
            var c = new Critter(Heron(), home, 5f, 5f, 9);
            Run(c, 6f, At(new Vector2(12f, 1f))); // 7 m away: beyond fear
            Assert.That(c.State, Is.EqualTo(CritterState.Idle));
            Assert.That(c.Pos, Is.EqualTo(home));
            Assert.That(c.Moving, Is.False);
        }

        [Test]
        public void Stand_GolemApproaches_TakesOffUpAndAway_AndLandsBackOnItsSpot()
        {
            var home = new Vector2(5f, 1f);
            var c = new Critter(Heron(), home, 5f, 5f, 9);
            Run(c, 0.1f, At(new Vector2(8.5f, 1f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Flee));
            Run(c, 1f, At(new Vector2(8.5f, 1f)));
            Assert.That(c.Pos.y, Is.GreaterThan(home.y + 0.5f), "lifts off");
            Assert.That(c.Pos.x, Is.LessThan(home.x), "away from the golem");
            Run(c, 2f, At(new Vector2(8.5f, 1f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden));
            Run(c, 25f, At(new Vector2(40f, 1f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Idle));
            Assert.That(c.Pos, Is.EqualTo(home));
        }

        // ------------------------------------------------------------------ wall: runs to its crack
        [Test]
        public void Wall_GolemBelow_RunsUpTheWallIntoTheCrackAtItsTop()
        {
            var wall = new Rect(3f, 1f, 0f, 5f); // x = 3, y from 1 to 6
            var c = new Critter(WallLizard(), new Vector2(3f, 3f), wall, 2);
            for (int i = 0; i < 300; i++) { c.Tick(Dt, At(new Vector2(30f, 1f))); Assert.That(c.Pos.x, Is.EqualTo(3f)); Assert.That(c.Pos.y, Is.InRange(1f, 6f)); }
            var golem = new Vector2(4.2f, c.Pos.y - 1.2f);
            Run(c, 0.1f, At(golem));
            Assert.That(c.State, Is.EqualTo(CritterState.Flee));
            Assert.That(c.Facing, Is.EqualTo(1), "up, away from the golem");
            Run(c, 3f, At(golem));
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden));
            Assert.That(c.Pos.y, Is.EqualTo(6f).Within(0.01f));
            Assert.That(c.Pos.x, Is.EqualTo(3f), "never leaves its wall");
        }

        [Test]
        public void Wall_GolemAbove_RunsDownIntoTheLowerCrack_ThenComesBack()
        {
            var wall = new Rect(3f, 1f, 0f, 5f);
            var home = new Vector2(3f, 3f);
            var c = new Critter(WallLizard(), home, wall, 2);
            Run(c, 3f, At(new Vector2(4f, 4.5f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden));
            Assert.That(c.Pos.y, Is.EqualTo(1f).Within(0.01f));
            Run(c, 12f, At(new Vector2(30f, 1f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Idle));
            Assert.That(c.Pos.y, Is.InRange(1.9f, 4.1f), "back round home");
        }

        // ------------------------------------------------------------------ hop
        [Test]
        public void Hop_MovingLeavesTheFloor_RestingSitsOnIt()
        {
            var c = new Critter(Frog(), new Vector2(10f, 2f), 4f, 16f, 7);
            float top = 2f;
            Run(c, 0.05f, At(new Vector2(8f, 3f))); // scared: hops away
            for (int i = 0; i < 60; i++) { c.Tick(Dt, At(new Vector2(8f, 3f))); top = Mathf.Max(top, c.Pos.y); Assert.That(c.Pos.y, Is.InRange(2f, 2.2501f)); }
            Assert.That(top, Is.GreaterThan(2.15f), "it hops");
            Run(c, 5f, At(new Vector2(8f, 3f)));
            Assert.That(c.State, Is.EqualTo(CritterState.Hidden));
            Assert.That(c.Pos.y, Is.EqualTo(2f), "lands");
        }

        // ------------------------------------------------------------------ data
        [Test]
        public void Counts_SwimmersOnlyInRoomsWithWater()
        {
            var cfg = new LifeConfig { maxCrittersPerRoom = 8, species = new[] { Fish(), Heron() } };
            var b = new LifeBiome { life = new[] { new LifeEntry { species = "pez", per30m = 3f }, new LifeEntry { species = "garza", per30m = 1f } } };
            Assert.That(cfg.Counts(b, 30f, false, true), Is.EqualTo(new[] { 3, 1 }));
            Assert.That(cfg.Counts(b, 30f, false, false), Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void VidaJson_EveryZoneHasItsOwnFauna_AndNoneUsesTheOldSwift()
        {
            var cfg = LifeConfig.FromJson(File.ReadAllText("Assets/Nucleo/Data/Resources/vida.json"));
            Assert.That(cfg.Validate(), Is.Empty);
            string Has(string biome) { var s = ""; foreach (var e in cfg.Biome(biome).life) s += e.species + " "; return s; }
            Assert.That(Has("lagos"), Does.Contain("pez").And.Contain("medusita"));
            Assert.That(Has("sima"), Does.Contain("murcielago-racimo").And.Contain("murcielago-cruce"));
            Assert.That(Has("hornos"), Does.Contain("salamandra"));
            Assert.That(Has("aguas"), Does.Contain("garza"));
            Assert.That(Has("pueblo"), Does.Contain("pajaro"));
            Assert.That(Has("bosque"), Does.Contain("ranita"));
            Assert.That(Has("ruinas"), Does.Contain("lagartija"));
            Assert.That(Has("cornisa"), Does.Contain("chova"));
            Assert.That(cfg.Species("vencejo"), Is.Null, "the swift used the bat's model: replaced by a real bird");
            foreach (var b in cfg.biomes)
            {
                int n = 0; foreach (var c in cfg.Counts(b, 200f, true, true)) n += c;
                Assert.That(n, Is.LessThanOrEqualTo(cfg.maxCrittersPerRoom), b.biome);
            }
        }

        // fauna-2 (production/roadmap-pendientes.md section 1, point 3): what was weak is readable now
        [Test]
        public void VidaJson_Fauna2_SwiftsHaveTheirOwnModelAndCross_DarkFaunaHasALightEdge()
        {
            var cfg = LifeConfig.FromJson(File.ReadAllText("Assets/Nucleo/Data/Resources/vida.json"));
            var swift = cfg.Species("vencejo-ruinas");
            Assert.That(swift.model, Is.EqualTo("vencejo"), "the swift has its own scythe-winged model");
            Assert.That(swift.perch, Is.EqualTo("cross"), "no Ruinas room has open sky: circling swifts never appeared");
            foreach (var id in new[] { "escarabajo", "escarabajo-brasa", "murcielago-racimo", "salamandra-pared", "pez" })
            {
                var sp = cfg.Species(id);
                Assert.That(sp.edge, Is.Not.Empty, id + " keeps an outline in the dark");
                Assert.That(sp.edgeWidth, Is.GreaterThan(0f).And.LessThanOrEqualTo(0.2f), id);
            }
        }

        [Test]
        public void Validate_EdgeWithoutWidth_IsReported()
        {
            var sp = Fish(); sp.edge = "1c1924"; sp.edgeWidth = 0f;
            var cfg = new LifeConfig { maxCrittersPerRoom = 8, species = new[] { sp } };
            Assert.That(cfg.Validate(), Has.Some.Contains("edgeWidth"));
        }
    }
}
