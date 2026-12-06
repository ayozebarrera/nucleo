using System.IO;
using System.Text.RegularExpressions;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>
    /// Audit row 15 (production/qa/evidence/auditoria/auditoria.md): every small enemy announces its attack with its own
    /// anticipation pose and its own tell light, not the shared sine tremble and 5 Hz flicker; tells stay short; and the
    /// developer rule of 2026-12-06: no enemy shrinks (or swells) its body nor spins as an attack pose.
    /// </summary>
    public sealed class EnemyTellTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/enemigos.json";
        const string Dir = "Assets/Nucleo/Scripts/World/Enemies/";
        static EnemyCatalog Shipped() => EnemyCatalog.FromJson(File.ReadAllText(ConfigPath));

        /// <summary>The species of row 15 plus the jelly (its tell shrank it).</summary>
        static readonly string[] Files =
        {
            "EscarabajoEnemy.cs", "DracoEnemy.cs", "MurcielagoEnemy.cs", "PolillaEnemy.cs", "EnjambreEnemy.cs",
            "EscoriaEnemy.cs", "CangrejoEnemy.cs", "CentinelaEnemy.cs", "BroteEnemy.cs", "MedusaEnemy.cs",
        };

        static string Source(string file) => File.ReadAllText(Dir + file);

        static (string name, EnemyTuning t)[] Species(EnemyCatalog c) => new (string, EnemyTuning)[]
        {
            ("escarabajo", c.escarabajo), ("draco", c.draco), ("murcielago", c.murcielago), ("polilla", c.polilla),
            ("enjambre", c.enjambre), ("escoria", c.escoria), ("cangrejo", c.cangrejo), ("centinela", c.centinela),
            ("brote", c.brote), ("medusa", c.medusa),
        };

        // ---------------------------------------------------------------- no shared tremble, no strobe
        [Test]
        public void NoEnemy_UsesTheSharedSineTremble()
        {
            // the old tell: 0.03f * Mathf.Sin(Time.time * 60f) and friends (a 50-70 rad/s jitter on the position or scale)
            var jitter = new Regex(@"Mathf\.Sin\(\s*Time\.time\s*\*\s*(\d+(\.\d+)?)f?\s*\)");
            foreach (var f in Files)
                foreach (Match m in jitter.Matches(Source(f)))
                    Assert.That(float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), Is.LessThan(20f),
                        $"{f}: a fast sine tremble ({m.Value}) is back as a tell");
        }

        [Test]
        public void TheTellLight_IsOneBrightening_NotA5HzBlink()
        {
            string enemy = Source("Enemy.cs");
            Assert.That(enemy, Does.Not.Contain("Repeat(Time.time * 10f"), "Enemy.Recolour blinks at 5 Hz again");
            Assert.That(enemy, Does.Contain("EnemyTells.Light(glow)"), "the tell light follows EnemyTells.Light");
            float prev = -1f;
            for (int i = 0; i <= 100; i++)
            {
                float v = EnemyTells.Light(i / 100f);
                Assert.That(v, Is.GreaterThanOrEqualTo(prev), "the tell light never dims while the tell lasts");
                prev = v;
            }
            Assert.AreEqual(0f, EnemyTells.Light(0f), 1e-5f);
            Assert.AreEqual(1f, EnemyTells.Light(1f), 1e-5f);
        }

        [Test]
        public void EverySpecies_HasItsOwnTellPart()
        {
            foreach (var (name, t) in Species(Shipped()))
            {
                int parts = 0;
                foreach (var p in t.paint) if (p.tell) parts++;
                Assert.That(parts, Is.GreaterThan(0), $"{name}: no tell part in enemigos.json (its eyes, lens, lantern...)");
            }
        }

        [Test]
        public void EveryTellPart_LightsInAPaletteColour()
        {
            foreach (var (name, t) in Species(Shipped()))
                foreach (var p in t.paint)
                    if (p.tell)
                        Assert.That(Regex.IsMatch(p.high, "^[0-9a-f]{6}$"), Is.True, $"{name}.{p.material}: '{p.high}' is not a palette hex");
        }

        // ---------------------------------------------------------------- short tells
        [Test]
        public void TellDurations_StayShort()
        {
            var c = Shipped();
            var tells = new (string name, float s)[]
            {
                ("escarabajo", c.escarabajo.telegraph), ("draco", c.draco.telegraph), ("murcielago", c.murcielago.telegraph),
                ("polilla", c.polilla.telegraph), ("enjambre", c.enjambre.telegraph), ("escoria", c.escoria.telegraph),
                ("cangrejo", c.cangrejo.telegraph), ("centinela", c.centinela.telegraph), ("brote", c.brote.telegraph),
                ("medusa", c.medusa.telegraph),
            };
            foreach (var (name, s) in tells)
            {
                Assert.That(s, Is.GreaterThanOrEqualTo(EnemyCatalog.MinTelegraph), $"{name}: too short to read");
                Assert.That(s, Is.LessThanOrEqualTo(EnemyTells.MaxTelegraph), $"{name}: a slow tell (rule: speed)");
            }
        }

        [Test]
        public void ThePose_IsReachedEarly_AndHeld()
        {
            Assert.AreEqual(0f, EnemyTells.WindUp(0f), 1e-5f);
            Assert.AreEqual(1f, EnemyTells.WindUp(EnemyTells.WindUpBy), 1e-5f, "complete before the attack");
            Assert.AreEqual(1f, EnemyTells.WindUp(1f), 1e-5f, "held to the end");
            Assert.That(EnemyTells.WindUp(0.3f), Is.GreaterThan(0.3f), "most of the pose shows in the first half");
        }

        [Test]
        public void EveryTell_PosesTheModelsOwnClip()
        {
            // each species holds a frame of one of its model's clips through the tell (anim.Seek): a real pose
            foreach (var f in Files)
                Assert.That(Source(f), Does.Contain("anim.Seek("), $"{f}: the tell does not pose the model's own clip");
        }

        // ---------------------------------------------------------------- never shrink, never spin
        [Test]
        public void NoTellOrAttack_ScalesTheBody()
        {
            var scale = new Regex(@"\b(pose|yaw|modelT)\.localScale\s*=");
            foreach (var f in Files)
                Assert.That(scale.IsMatch(Source(f)), Is.False, $"{f}: the body's size changes (shrink/swell) as a pose");
        }

        [Test]
        public void TellTilts_AreLeans_NotTurns()
        {
            Assert.That(Mathf.Abs(EnemyTells.Tilt(400f, 1f)), Is.LessThanOrEqualTo(EnemyTells.MaxTilt));
            Assert.That(Mathf.Abs(EnemyTells.Tilt(-400f, 1f)), Is.LessThanOrEqualTo(EnemyTells.MaxTilt));
            Assert.AreEqual(0f, EnemyTells.Tilt(20f, 0f), 1e-5f);
        }

        [Test]
        public void HeadingRoll_PointsTheHeadAlongTheFlight()
        {
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, EnemyTells.HeadingRoll(Vector2.up, 99f)), 1e-3f, "climbing: upright");
            Assert.AreEqual(0f, Mathf.DeltaAngle(180f, EnemyTells.HeadingRoll(Vector2.down, 99f)), 1e-3f, "diving: head down");
            Assert.AreEqual(0f, Mathf.DeltaAngle(-90f, EnemyTells.HeadingRoll(Vector2.right, 99f)), 1e-3f, "flying right");
            Assert.AreEqual(99f, EnemyTells.HeadingRoll(Vector2.zero, 99f), "still: keeps its roll");
        }

        [Test]
        public void BatSwoop_FollowsItsArc_WithoutFlippingOver()
        {
            Assert.That(Source("MurcielagoEnemy.cs"), Does.Not.Contain("SmoothStep(0f, 1f, Mathf.Clamp01(p / 0.3f))"),
                "the old half-somersault at the start of the swoop is back");
            var m = Shipped().murcielago;
            foreach (int dir in new[] { 1, -1 })
            {
                var from = Vector2.zero;
                var swoop = new Swoop(from, from + new Vector2(dir * m.swoopMaxHalf, -4f), from + new Vector2(dir * 2f * m.swoopMaxHalf, -m.endDrop), dir);
                const float dt = 1f / 60f;
                float angle = 180f, travelled = 0f;
                for (float t = 0f; t <= m.swoopTime; t += dt)
                {
                    float p = Mathf.Clamp01(t / m.swoopTime);
                    var heading = swoop.At(Mathf.Min(1f, p + 0.04f)) - swoop.At(Mathf.Max(0f, p - 0.04f));
                    float next = EnemyTells.Turn(angle, EnemyTells.HeadingRoll(heading, angle), dt);
                    float step = Mathf.Abs(Mathf.DeltaAngle(angle, next));
                    Assert.That(step, Is.LessThanOrEqualTo(EnemyTells.MaxTurnRate * dt + 1e-3f), "a snap turn");
                    travelled += step; angle = next;
                    if (p > 0.3f)
                        Assert.That(Mathf.Abs(Mathf.DeltaAngle(angle, EnemyTells.HeadingRoll(heading, angle))), Is.LessThan(45f),
                            $"p={p:F2}: the body does not follow its flight");
                }
                Assert.That(travelled, Is.LessThan(180f), "it turned over: a flip, not a swoop");
            }
        }

        [Test]
        public void MothAndJelly_NoLongerShrinkBeforeTheirAttack()
        {
            Assert.That(Source("PolillaEnemy.cs"), Does.Not.Contain("1f - 0.22f * k"), "the moth shrinks before its dive");
            Assert.That(Source("MedusaEnemy.cs"), Does.Not.Contain("1f - 0.12f * k"), "the jelly shrinks before its pulse");
        }
    }
}
