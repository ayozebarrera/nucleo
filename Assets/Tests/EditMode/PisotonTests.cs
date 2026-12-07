using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Pisotón (design/sistemas/pisoton.md § 8, criteria 1–11): motor phases and the contact table.</summary>
    public sealed class PisotonTests
    {
        const float Dt = 1f / 60f;

        static GiantMotor Motor(bool stomp, GiantMotorConfig c = null)
        {
            var m = new GiantMotor(c ?? new GiantMotorConfig()) { Abilities = GiantAbilities.All | (stomp ? GiantAbilities.Stomp : 0) };
            m.Step(default, true, Dt);              // standing
            m.Step(default, false, Dt);             // walked off a ledge: airborne
            return m;
        }

        static readonly GiantInput DownPunch = new GiantInput { vertical = -1f, punchPressed = true };

        [Test] public void WithoutKey_DownPunchInAir_IsTheNormalPunch()
        {
            var m = Motor(false);
            float vy = m.Velocity.y;
            m.Step(DownPunch, false, Dt);
            Assert.That(m.Action, Is.EqualTo(GiantAction.PunchWindup));
            Assert.That(m.Velocity.y, Is.LessThan(vy), "gravity keeps acting");
        }

        [Test] public void WithKey_HangsForWindup_ThenFallsPlumb_IgnoringHorizontalInput()
        {
            var c = new GiantMotorConfig();
            var m = Motor(true, c);
            var ev = m.Step(DownPunch, false, Dt);
            Assert.That(ev.HasFlag(GiantEvents.StompStarted), Is.True);
            var push = new GiantInput { move = 1f, vertical = -1f };
            float t = 0f;
            while (m.Action == GiantAction.StompWindup)
            {
                Assert.That(m.Velocity, Is.EqualTo(Vector2.zero));
                m.Step(push, false, Dt); t += Dt;
            }
            Assert.That(t, Is.EqualTo(c.stompWindup).Within(Dt));
            Assert.That(m.Action, Is.EqualTo(GiantAction.StompFall));
            for (int i = 0; i < 10; i++) m.Step(push, false, Dt);
            Assert.That(m.Velocity.x, Is.EqualTo(0f));
            Assert.That(m.Velocity.y, Is.EqualTo(-c.stompSpeed).Within(1e-4f));
            Assert.That(c.stompSpeed, Is.EqualTo(24f));
        }

        [Test] public void IntoDeepWater_TheStompEndsAtOnce_AndControlComesBack()
        {
            // roadmap 0u (GRAVE): a stomp into a lake locked the golem until it reached the bottom.
            foreach (bool inWindup in new[] { false, true })
            {
                var m = Motor(true);
                m.Step(DownPunch, false, Dt);
                if (!inWindup) while (m.Action == GiantAction.StompWindup) m.Step(default, false, Dt);
                Assert.That(m.Stomping, Is.True);
                m.InDeepWater = true;
                var swim = new GiantInput { move = 1f };
                m.Step(swim, false, Dt);
                Assert.That(m.Action, Is.EqualTo(GiantAction.Free), inWindup ? "windup" : "fall");
                Assert.That(m.Stomping, Is.False);
                for (int i = 0; i < 6; i++) m.Step(swim, false, Dt);
                Assert.That(m.Velocity.x, Is.GreaterThan(0f), "the stick moves him again");
                Assert.That(m.Action, Is.EqualTo(GiantAction.Free));
            }
        }

        [Test] public void OverDeepWater_TheStompCannotStart()
        {
            var m = Motor(true);
            m.InDeepWater = true;
            m.Step(DownPunch, false, Dt);
            Assert.That(m.Stomping, Is.False);
        }

        [Test] public void OnGround_DownPunch_IsThePunch_AndClimbingDownPunch_DoesNotStomp()
        {
            var m = new GiantMotor(new GiantMotorConfig()) { Abilities = GiantAbilities.All | GiantAbilities.Stomp };
            m.Step(default, true, Dt);
            m.Step(DownPunch, true, Dt);
            Assert.That(m.Action, Is.EqualTo(GiantAction.PunchWindup));

            var v = Motor(true);
            v.TouchingVine = true;
            v.Step(new GiantInput { vertical = -1f }, false, Dt);   // grabs the vine going down
            Assert.That(v.Action, Is.EqualTo(GiantAction.Climbing));
            v.Step(DownPunch, false, Dt);
            Assert.That(v.Action, Is.EqualTo(GiantAction.Climbing), "climbing: down is climbing down");

            var a = Motor(true);
            a.TouchingVine = true;                                   // in the air beside a vine, not climbing
            a.Step(DownPunch, false, Dt);
            Assert.That(a.Action, Is.EqualTo(GiantAction.StompWindup));
        }

        [Test] public void EnemyContact_Bounces9_Or10WithJumpHeld_OneHit_TalonDoublesAndLowers()
        {
            var m = Motor(true);
            m.Step(DownPunch, false, Dt);
            m.StompBounce(false);
            Assert.That(m.Velocity.y, Is.EqualTo(9f).Within(1e-4f));
            Assert.That(m.Action, Is.EqualTo(GiantAction.Free));
            m.StompBounce(true);
            Assert.That(m.Velocity.y, Is.EqualTo(10f).Within(1e-3f));
            var p = new StompConfig();
            Assert.That(StompRules.EnemyHits(p, 1f), Is.EqualTo(1));

            var talon = new GiantMotorConfig();
            Assert.That(VetaStats.ScaleMotor(talon, "stompBounceSpeed", 0.85f), Is.True);
            var t = Motor(true, talon);
            t.StompBounce(false);
            Assert.That(t.Velocity.y, Is.EqualTo(7.65f).Within(1e-3f));
            Assert.That(StompRules.EnemyHits(p, 2f), Is.EqualTo(2));
        }

        [Test] public void CorruptRoot_Bounces_WithoutCleaning_AndThornsDoNotHurtTheFoot()
        {
            foreach (char ch in "cDtXw")
            {
                var s = StompRules.SurfaceOfTile(ch, true, true);
                Assert.That(s, Is.EqualTo(StompSurface.CorruptRoot), ch.ToString());
                Assert.That(StompRules.Outcome(s), Is.EqualTo(StompOutcome.Bounce));
                Assert.That(StompRules.FootTakesThornDamage(s), Is.False);
            }
            Assert.That(StompRules.Outcome(StompRules.SurfaceOfTile('M', true, true)), Is.EqualTo(StompOutcome.Land), "slab M does not give");
        }

        [Test] public void DryRoot_BreaksTheConnectedSpan_AndTheFallGoesOn()
        {
            string[] rows = { "..pp..", "#pp#pp", "######" }; // y grows downwards in this fixture
            char T(int x, int y) => y < 0 || y >= rows.Length || x < 0 || x >= rows[y].Length ? '#' : rows[y][x];
            var span = StompRules.ConnectedSpan(T, 2, 0);
            Assert.That(span.Count, Is.EqualTo(4), "p under p joins; rock between stops it");
            Assert.That(span.Any(c => c.x == 4), Is.False);
            Assert.That(StompRules.Outcome(StompRules.SurfaceOfTile('p', true, true)), Is.EqualTo(StompOutcome.BreakThrough));

            var c = new GiantMotorConfig();
            var m = Motor(true, c);
            m.Step(DownPunch, false, Dt);
            for (int i = 0; i < 8; i++) m.Step(default, false, Dt);
            Assert.That(m.Action, Is.EqualTo(GiantAction.StompFall));
            Assert.That(m.Velocity.y, Is.EqualTo(-c.stompSpeed).Within(1e-4f));
        }

        [Test] public void RockContact_Ends_WithRecover010_015WithPesoDePiedra_CancellableByJump()
        {
            foreach (var (mul, expected) in new[] { (1f, 0.10f), (1.5f, 0.15f) })
            {
                var c = new GiantMotorConfig();
                if (mul != 1f) VetaStats.ScaleMotor(c, "heavyLandingLock", mul);
                var m = Motor(true, c);
                m.Step(DownPunch, false, Dt);
                for (int i = 0; i < 6; i++) m.Step(default, false, Dt);
                var ev = m.Step(default, true, Dt);
                Assert.That(ev.HasFlag(GiantEvents.StompLanded), Is.True);
                Assert.That(ev.HasFlag(GiantEvents.HeavyLanded), Is.False, "not the normal heavy landing");
                float t = 0f;
                while (m.Action == GiantAction.StompLand) { m.Step(default, true, Dt); t += Dt; }
                Assert.That(t, Is.EqualTo(expected).Within(Dt + 1e-4f));
            }
            var j = Motor(true);
            j.Step(DownPunch, false, Dt);
            for (int i = 0; i < 6; i++) j.Step(default, false, Dt);
            j.Step(default, true, Dt);
            var jev = j.Step(new GiantInput { jumpPressed = true, jumpHeld = true }, true, Dt);
            Assert.That(jev.HasFlag(GiantEvents.Jumped), Is.True);
        }

        [Test] public void PesoDePiedra_WaveAfter2m_NotAfter1m_NeverOnABounce()
        {
            var c = new GiantMotorConfig();
            Assert.That(StompRules.ReleasesShock(StompOutcome.Land, 2f, c.stompShockMinDrop, 2.5f), Is.True);
            Assert.That(StompRules.ReleasesShock(StompOutcome.Land, 1f, c.stompShockMinDrop, 2.5f), Is.False);
            Assert.That(StompRules.ReleasesShock(StompOutcome.Bounce, 10f, c.stompShockMinDrop, 2.5f), Is.False);
            Assert.That(StompRules.ReleasesShock(StompOutcome.Land, 10f, c.stompShockMinDrop, 0f), Is.False, "without the veta");

            var m = Motor(true, c);
            m.Step(DownPunch, false, Dt);
            int frames = Mathf.CeilToInt(c.stompWindup / Dt) + 5;
            for (int i = 0; i < frames; i++) m.Step(default, false, Dt);
            m.Step(default, true, Dt);
            Assert.That(m.LastStompDrop, Is.GreaterThan(1.5f).And.LessThan(3f), "drop measured during the plumb fall");
        }

        [Test] public void Priority_EnemyOverThorns_MushroomOverEnemy()
        {
            var s = StompRules.Resolve(new[] { StompSurface.Ground, StompRules.SurfaceOfTile('X', true, true), StompSurface.Enemy });
            Assert.That(s, Is.EqualTo(StompSurface.Enemy));
            Assert.That(StompRules.Outcome(s), Is.EqualTo(StompOutcome.Bounce));
            Assert.That(StompRules.Resolve(new[] { StompSurface.Enemy, StompSurface.LiveMushroom }), Is.EqualTo(StompSurface.LiveMushroom));
            Assert.That(StompRules.Outcome(StompSurface.LiveMushroom), Is.EqualTo(StompOutcome.Launch));
            Assert.That(StompRules.SurfaceOfTile('m', true, false), Is.EqualTo(StompSurface.Ground), "a grey mushroom is ground");
            Assert.That(StompRules.Resolve(new[] { StompSurface.DryRoot, StompSurface.Enemy }), Is.EqualTo(StompSurface.Enemy), "p with an enemy on it holds");
            Assert.That(StompRules.Outcome(StompRules.SurfaceOfTile('~', false, true)), Is.EqualTo(StompOutcome.EndInWater));
            Assert.That(StompRules.Resolve(new StompSurface[0]), Is.EqualTo(StompSurface.None));
        }

        [Test] public void DataFiles_LoadInRange()
        {
            string dir = Path.Combine(Application.dataPath, "Nucleo/Data");
            var motor = JsonUtility.FromJson<GiantMotorConfig>(File.ReadAllText(Path.Combine(dir, "giant-motor.json")));
            Assert.That(StompConfig.ValidateMotor(motor), Is.Empty, string.Join("\n", StompConfig.ValidateMotor(motor)));
            var p = StompConfig.FromJson(File.ReadAllText(Path.Combine(dir, "pisoton.json")));
            Assert.That(p.Validate(), Is.Empty, string.Join("\n", p.Validate()));
            var v = VetaCatalog.FromJson(File.ReadAllText(Path.Combine(dir, "vetas.json")));
            Assert.That(v.vetas.Any(x => x.id == "talon_de_roca" && x.where == "G3"), Is.True);
        }

        // Roadmap 0d/0p: the stomp on a boss does 0.6 of a punch's damage (§ 3.5; lowered from 1.0 on 2026-12-07 so the
        // mushroom pogo in B10 stays a skill reward, not the only way), never the finisher's, and the vetas that raise the
        // stomp (Talón de roca) and the punch (Nudo, Vidrio) both apply.
        [Test] public void BossDamage_IsPartOfAPunch_WithTheShippedData()
        {
            string dir = Path.Combine(Application.dataPath, "Nucleo/Data");
            var p = StompConfig.FromJson(File.ReadAllText(Path.Combine(dir, "pisoton.json")));
            foreach (var boss in new[] { "capataz.json", "ahogado.json", "sombra.json", "serpiente.json", "guardian-grieta.json", "guardian-bosque.json" })
            {
                var pd = JsonUtility.FromJson<PunchOnly>(File.ReadAllText(Path.Combine(dir, boss))).punchDamage;
                Assert.That(pd, Is.GreaterThan(0f), boss);
                Assert.That(StompRules.BossDamage(p, pd, 1f, 1f), Is.EqualTo(pd * p.stompDamageMult).Within(1e-4f), boss);
            }
            Assert.That(p.stompDamageMult, Is.EqualTo(0.6f).Within(1e-4f), "0p: 0.6 of a punch");
            Assert.That(StompRules.BossDamage(p, 2f, 1.25f, 2f), Is.EqualTo(2f * 1.25f * p.stompDamageMult * 2f).Within(1e-4f));
        }

        [System.Serializable] sealed class PunchOnly { public float punchDamage; }

        [Test] public void MagentaDryRoot_IsRejected()
        {
            var p = new StompConfig { dryRootColor = "c040c0" };
            Assert.That(p.Validate().Any(e => e.Contains("magenta")), Is.True);
        }
    }
}
