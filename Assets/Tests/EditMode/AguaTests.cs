using System;
using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Deep water and AGUA (design/zonas/lagos-turquesa.md § "El poder del Agua", LD1, LD2, LD4, LD11).</summary>
    public class AguaTests
    {
        const float Dt = 1f / 60f, MaxSpeed = 6.5f, Gravity = 21.7f, JumpSpeed = 10f;
        static AguaConfig Cfg() => new AguaConfig();
        static string DataPath(string rel) => Path.Combine(Application.dataPath, "Nucleo/Data", rel);

        [Test]
        public void Swim_HorizontalSpeed_IsReducedByTheMultiplier()
        {
            var a = Cfg(); var s = new Swimmer(a); var v = Vector2.zero;
            for (int i = 0; i < 120; i++) v = s.Step(v, 1f, false, false, false, false, MaxSpeed, Gravity, JumpSpeed, Dt);
            Assert.That(v.x, Is.EqualTo(MaxSpeed * a.speedMult).Within(1e-3f));
        }

        [Test]
        public void Swim_Released_SinksNoFasterThanTheCap()
        {
            var a = Cfg(); var s = new Swimmer(a); var v = Vector2.zero;
            for (int i = 0; i < 300; i++) v = s.Step(v, 0f, false, false, false, false, MaxSpeed, Gravity, JumpSpeed, Dt);
            Assert.That(v.y, Is.EqualTo(-a.maxSinkSpeed).Within(1e-3f));
        }

        [Test]
        public void Swim_HoldingJump_RisesAtTheRisingSpeedWithinRiseTime()
        {
            var a = Cfg(); var s = new Swimmer(a); var v = new Vector2(0f, -a.maxSinkSpeed);
            int frames = Mathf.CeilToInt((a.riseTime * (1f + a.maxSinkSpeed / a.riseSpeed)) / Dt) + 1;
            for (int i = 0; i < frames; i++) v = s.Step(v, 0f, true, false, false, false, MaxSpeed, Gravity, JumpSpeed, Dt);
            Assert.That(v.y, Is.EqualTo(a.riseSpeed).Within(1e-3f));
        }

        // The giant's step as GiantController runs it: the land motor (with its gravity) and then the swimmer.
        static void MotorAndSwimmer(GiantMotor m, Swimmer s, GiantMotorConfig c, bool held, int frames)
        {
            var input = new GiantInput { jumpHeld = held };
            for (int i = 0; i < frames; i++)
            {
                float before = m.Velocity.y;
                var ev = m.Step(input, false, Dt);
                m.Velocity = s.Step(m.Velocity, 0f, held, false, false, ev.HasFlag(GiantEvents.Jumped), c.maxSpeed, c.Gravity,
                    c.JumpSpeed, Dt, before);
            }
        }

        [Test]
        public void Swim_HoldingJumpWhileSinking_WithTheMotorsGravity_TurnsRoundAndRises()
        {
            // L5 (atascos-dia): let go under a ceiling door, the giant sank; holding again never turned it round, as the
            // motor's falling gravity (×fallGravityMult) beat the swimmer's RiseAccel, and it went 20 m to the bottom.
            var a = Cfg(); var c = new GiantMotorConfig(); var s = new Swimmer(a); var m = new GiantMotor(c);
            Assert.Greater(c.Gravity * c.fallGravityMult, a.RiseAccel, "the case this test is about: falling gravity beats the rise");
            m.Velocity = new Vector2(0f, -a.maxSinkSpeed);
            int frames = Mathf.CeilToInt((a.riseTime * (1f + a.maxSinkSpeed / a.riseSpeed)) / Dt) + 2;
            MotorAndSwimmer(m, s, c, true, frames);
            Assert.That(m.Velocity.y, Is.EqualTo(a.riseSpeed).Within(1e-3f));
        }

        [Test]
        public void Swim_ReleasedWithTheMotorsGravity_StillSinksAtTheCap()
        {
            var a = Cfg(); var c = new GiantMotorConfig(); var s = new Swimmer(a); var m = new GiantMotor(c);
            m.Velocity = new Vector2(0f, a.riseSpeed);
            MotorAndSwimmer(m, s, c, false, 120);
            Assert.That(m.Velocity.y, Is.EqualTo(-a.maxSinkSpeed).Within(1e-3f));
        }

        [Test]
        public void Swim_JumpPressedAtTheSurface_IsANormalJump()
        {
            var s = new Swimmer(Cfg());
            var v = s.Step(Vector2.zero, 0f, true, true, true, false, MaxSpeed, Gravity, JumpSpeed, Dt);
            Assert.That(v.y, Is.EqualTo(JumpSpeed));
            Assert.That(s.JumpingOut, Is.True);
            v = s.Step(v, 0f, true, false, false, false, MaxSpeed, Gravity, JumpSpeed, Dt);
            Assert.That(v.y, Is.GreaterThan(Cfg().riseSpeed), "the jump out is not capped to the rising speed");
        }

        [Test]
        public void Swim_JumpOffTheBottom_IsCappedToTheRisingSpeed()
        {
            var a = Cfg(); var s = new Swimmer(a);
            var v = s.Step(new Vector2(0f, JumpSpeed), 0f, true, true, false, true, MaxSpeed, Gravity, JumpSpeed, Dt);
            Assert.That(v.y, Is.LessThanOrEqualTo(a.riseSpeed + 1e-3f));
        }

        [Test]
        public void Swim_MushroomLaunch_KeepsItsSpeedUnderWater()
        {
            var a = Cfg(); var s = new Swimmer(a);
            // LD5: the launch reaches the surface at the speed the mushroom gave (the land motor takes gravity * dt each frame)
            const float launch = 12f;
            var v = new Vector2(0f, launch - Gravity * Dt);
            for (int i = 0; i < 90; i++) { v = s.Step(v, 0f, false, false, false, false, MaxSpeed, Gravity, JumpSpeed, Dt); v.y -= Gravity * Dt; }
            Assert.That(s.Launch, Is.EqualTo(launch).Within(1e-3f));
            Assert.That(v.y + Gravity * Dt, Is.EqualTo(launch).Within(1e-3f));
            s.Reset();
            Assert.AreEqual(0f, s.Launch, "leaving the water ends it");
        }

        [Test]
        public void Swim_MushroomLaunch_EndsAgainstRock_AndAJumpOutIsNotALaunch()
        {
            var a = Cfg(); var s = new Swimmer(a);
            s.Step(new Vector2(0f, 12f), 0f, false, false, false, false, MaxSpeed, Gravity, JumpSpeed, Dt);
            var v = s.Step(new Vector2(0f, -Gravity * Dt), 0f, false, false, false, false, MaxSpeed, Gravity, JumpSpeed, Dt); // the ceiling stopped it
            Assert.AreEqual(0f, s.Launch);
            Assert.That(v.y, Is.LessThan(0f));
            var j = new Swimmer(a);
            var out1 = j.Step(Vector2.zero, 0f, true, true, true, false, MaxSpeed, Gravity, JumpSpeed, Dt);
            j.Step(out1, 0f, true, false, false, false, MaxSpeed, Gravity, JumpSpeed, Dt);
            Assert.AreEqual(0f, j.Launch, "a jump out at the surface still feels the water");
        }

        [Test]
        public void Currents_StrongBeatsSwimming_GentleDoesNot()
        {
            var a = Cfg();
            float swim = MaxSpeed * a.speedMult;
            Assert.That(WaterCells.Current('>', a, Vector2.zero).x - swim, Is.GreaterThan(0f), "strong: cannot swim against");
            Assert.That(WaterCells.Current('{', a, Vector2.right).x - swim, Is.LessThan(0f), "gentle: swim against slowly");
            Assert.That(WaterCells.Current('^', a, Vector2.zero), Is.EqualTo(new Vector2(0f, a.strongCurrent)));
            Assert.That(WaterCells.Current('~', a, Vector2.right), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void GentleDir_FollowsTheDominantAxisTowardOrAwayFromTheDoor()
        {
            Assert.That(WaterCells.GentleDir(new Vector2(11f, 20f), new Vector2(0.5f, 3f), 1), Is.EqualTo(Vector2.down));
            Assert.That(WaterCells.GentleDir(new Vector2(8f, 3f), new Vector2(0.5f, 3f), 1), Is.EqualTo(Vector2.left));
            Assert.That(WaterCells.GentleDir(new Vector2(65f, 5f), new Vector2(71.5f, 5f), -1), Is.EqualTo(Vector2.left));
        }

        [Test]
        public void Sink_LastsSinkTime_DimsTheCore_ThenEnds()
        {
            var a = Cfg(); var k = new WaterSink(a);
            k.Begin();
            Assert.That(k.Velocity, Is.EqualTo(new Vector2(0f, -a.sinkSpeed)));
            int frames = 0; bool done = false;
            while (!done && frames < 1000) { done = k.Tick(Dt); frames++; }
            Assert.That(frames * Dt, Is.EqualTo(a.sinkTime).Within(Dt * 1.5f));
            Assert.That(k.Active, Is.False);
            k.Begin(); for (int i = 0; i < 18; i++) k.Tick(Dt);
            Assert.That(k.Glow, Is.LessThan(1f));
        }

        [Test]
        public void FirmFloor_IgnoresWaterAndEdges_ReturnsTheLastFirmPoint()
        {
            var f = new FirmFloor(); var fallback = new Vector3(9f, 9f, 0f);
            Assert.That(f.ReturnPoint(fallback), Is.EqualTo(fallback));
            f.Observe(true, true, false, new Vector3(2f, 3f, 0f));
            f.Observe(true, false, false, new Vector3(4f, 3f, 0f));   // hanging off an edge
            f.Observe(false, true, false, new Vector3(5f, 6f, 0f));   // in the air
            f.Observe(true, true, true, new Vector3(6f, 0f, 0f));     // the bottom of a pool
            Assert.That(f.ReturnPoint(fallback), Is.EqualTo(new Vector3(2f, 3f, 0f)));
            f.Clear();
            Assert.That(f.ReturnPoint(fallback), Is.EqualTo(fallback));
        }

        [Test]
        public void AguaJson_IsValid_AndMatchesTheSpec()
        {
            var a = AguaConfig.FromJson(File.ReadAllText(DataPath("agua.json")));
            Assert.That(a.Validate(), Is.Empty);
            Assert.That(a.speedMult, Is.EqualTo(0.7f).Within(1e-4f));
            Assert.That(a.gentleCurrent, Is.EqualTo(2f).Within(1e-4f));
            Assert.That(a.strongCurrent, Is.EqualTo(6f).Within(1e-4f));
            Assert.That(a.gentleFlows, Is.Not.Empty);
        }

        [Test]
        public void AguaConfig_Validate_FlagsBadValues()
        {
            var a = Cfg(); a.sinkTime = 0f; a.strongCurrent = 1f; a.speedMult = 2f;
            Assert.That(a.Validate().Count, Is.EqualTo(3));
        }

        [Test]
        public void LagosJson_Parses_WithTheNewLetters()
        {
            var z = JsonUtility.FromJson<ZoneDef>(File.ReadAllText(DataPath("Zones/lagos.json")));
            Assert.That(z.biome, Is.EqualTo("lagos"));
            Assert.That(File.Exists(DataPath("Biomes/lagos.json")), Is.True);
            var ids = z.rooms.Select(r => r.id).ToArray();
            Assert.That(ids, Is.SupersetOf(new[] { "L11", "L1", "L2", "L3", "L4" }));
            var l4 = Array.Find(z.rooms, r => r.id == "L4");
            Assert.That(l4.gives, Does.Contain("AGUA"));
            var g = new RoomGrid(l4.grid);
            Assert.That(g.Cells(WaterCells.IsWater).Count, Is.GreaterThan(0));
            Assert.That(g.Cells(c => c == '^').Count, Is.GreaterThan(0));
            Assert.That(g.Cells(c => c == 'w').Count, Is.GreaterThan(0));
            var flows = AguaConfig.FromJson(File.ReadAllText(DataPath("agua.json"))).gentleFlows;
            foreach (var f in flows)
            {
                var room = Array.Find(z.rooms, r => r.id == f.room);
                Assert.That(room, Is.Not.Null, f.room);
                Assert.That(new RoomGrid(room.grid).Cells(c => c == f.door[0]).Count, Is.GreaterThan(0), f.room + " door " + f.door);
            }
        }

        // ---------------------------------------------------------------- roadmap 0af: L8's ways out of the water

        [Test]
        public void Swim_AFastKickUnderWater_WithoutAMushroom_IsNoLaunch()
        {
            // a hop off something under water (no living mushroom): capped to the rising speed, no invisible launch
            var a = Cfg(); var s = new Swimmer(a);
            var v = s.Step(new Vector2(0f, 12f), 0f, false, false, false, false, MaxSpeed, Gravity, JumpSpeed, Dt, float.NegativeInfinity, false);
            Assert.AreEqual(0f, s.Launch);
            Assert.That(v.y, Is.LessThanOrEqualTo(a.riseSpeed + 1e-3f));
        }

        [Test]
        public void Swim_APressWhileBobbing_WithTheCentreJustOutOfTheWater_JumpsOut()
        {
            // roadmap 0af: bobbing at the surface the centre leaves the water between strokes; a press then was lost
            var a = Cfg(); var s = new Swimmer(a);
            s.Step(new Vector2(0f, 1f), 0f, true, false, true, false, MaxSpeed, Gravity, JumpSpeed, Dt);
            Assert.IsFalse(s.JumpFromSurface(false, true, 1f, Dt));
            Assert.IsTrue(s.JumpFromSurface(true, true, 0.5f, Dt));
            Assert.IsTrue(s.JumpingOut);
        }

        [Test]
        public void Swim_AfterAJumpOut_OrLongOutOfTheWater_TheSurfaceIsNoFloor()
        {
            var a = Cfg(); var s = new Swimmer(a);
            var v = s.Step(Vector2.zero, 0f, true, true, true, false, MaxSpeed, Gravity, JumpSpeed, Dt);
            Assert.AreEqual(JumpSpeed, v.y, 1e-4f);
            s.Reset(); // out of the water: falling back, the feet touch it again with the centre still out
            Assert.IsFalse(s.JumpFromSurface(true, true, -2f, Dt), "no second jump off the surface (no running on water)");
            var s2 = new Swimmer(a);
            s2.Step(Vector2.zero, 0f, true, false, true, false, MaxSpeed, Gravity, JumpSpeed, Dt);
            s2.JumpFromSurface(false, false, 0f, a.surfaceGrace + 0.1f); // a while on land
            Assert.IsFalse(s2.JumpFromSurface(true, true, -2f, Dt), "falling into the water long after swimming");
        }

        [Test]
        public void Swim_APressJustBeforeTheHeadIsOut_IsBufferedAndJumpsOut()
        {
            var a = Cfg(); var s = new Swimmer(a);
            s.Step(Vector2.zero, 0f, true, true, false, false, MaxSpeed, Gravity, JumpSpeed, Dt);
            var v = s.Step(new Vector2(0f, a.riseSpeed), 0f, true, false, true, false, MaxSpeed, Gravity, JumpSpeed, Dt);
            Assert.AreEqual(JumpSpeed, v.y, 1e-4f);
        }

        [Test]
        public void L8_FromAnywhereInTheLake_AnExitIsAFewSecondsAway_AndLeadsBackToTheCrown()
        {
            var z = JsonUtility.FromJson<ZoneDef>(File.ReadAllText(DataPath("Zones/lagos.json")));
            var g = Array.Find(z.rooms, r => r.id == "L8").grid;
            var m = new GiantMotorConfig(); var a = AguaConfig.FromJson(File.ReadAllText(DataPath("agua.json")));
            int H = g.Length, W = g[0].Length;
            bool Solid(int x, int r) => r < 0 || r >= H || x < 0 || x >= W || "#F".IndexOf(g[r][x]) >= 0;
            bool Water(int x, int r) => r >= 0 && r < H && WaterCells.IsWater(g[r][x]);
            int surfRow = Enumerable.Range(0, H).First(r => Water(W / 2, r));
            float surface = H - surfRow;                          // room metres, y up: top of the first water row
            const float BodyH = 2.3f, CentreUp = 1.15f, Margin = 0.2f;
            float jumpOutApex = surface - CentreUp + m.jumpHeight; // bobbing (centre at the surface), a plain jump: no lift
            float swim = m.maxSpeed * a.speedMult;
            // platforms: runs of rock with air over them for the body (dry: their top at or over the surface)
            var tops = new System.Collections.Generic.List<(int x0, int x1, float top)>();
            for (int r = 1; r <= surfRow; r++)
                for (int x = 1; x < W - 1; x++)
                {
                    if (!Solid(x, r) || Solid(x, r - 1) || Water(x, r - 1)) continue;
                    bool clear = true; for (int k = 1; k <= 3; k++) clear &= !Solid(x, r - k);
                    if (!clear) continue;
                    int x1 = x; while (x1 + 1 < W - 1 && Solid(x1 + 1, r) && !Solid(x1 + 1, r - 1) && !Solid(x1 + 1, r - 2) && !Solid(x1 + 1, r - 3)) x1++;
                    tops.Add((x, x1, H - r)); x = x1;
                }
            // from each platform, a jump goes up at most jumpHeight (minus a margin) across a gap of at most 4 m
            bool Link(int i, int j)
            {
                var (a0, a1, ta) = tops[i]; var (b0, b1, tb) = tops[j];
                float gap = Mathf.Max(0, Mathf.Max(b0 - a1 - 1, a0 - b1 - 1));
                return gap <= 4f && tb - ta <= m.jumpHeight - Margin;
            }
            int crown = tops.FindIndex(t => t.top == tops.Max(u => u.top));
            var back = new System.Collections.Generic.HashSet<int> { crown };
            for (bool grew = true; grew;)
            {
                grew = false;
                for (int i = 0; i < tops.Count; i++)
                    if (!back.Contains(i) && back.Any(j => Link(i, j))) { back.Add(i); grew = true; }
            }
            int samples = 0;
            for (int x = 1; x < W - 1; x++)
            {
                if (!Water(x, surfRow) || Solid(x, surfRow - 1)) continue; // open water only (not under a bank)
                samples++;
                float best = float.MaxValue;
                for (int i = 0; i < tops.Count; i++)
                {
                    var (x0, x1, top) = tops[i];
                    if (top < surface || top > jumpOutApex - Margin || !back.Contains(i)) continue; // a jump out of the water reaches it
                    float dx = Mathf.Max(0, Mathf.Max(x0 - x - 1, x - x1 - 1));
                    best = Mathf.Min(best, dx / swim + 0.6f);    // swim there, then the jump out
                }
                Assert.That(best, Is.LessThanOrEqualTo(3f), $"x={x}: no way out of the water within 3 s");
            }
            Assert.That(samples, Is.GreaterThan(15));
            Assert.That(surface - CentreUp + m.jumpHeight - Margin, Is.LessThan(surface + 1f), "the 1 m banks alone are out of reach of a jump out (why the steps exist)");
        }
    }
}
