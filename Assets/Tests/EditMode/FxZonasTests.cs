using System.IO;
using System.Text.RegularExpressions;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Audit rows 6 and 7 (production/qa/evidence/auditoria/auditoria.md): effects per zone material, the enemy's
    /// short death, the boss deaths per material, the barrier sliding into the rock and the heal wave along the ground
    /// (fx-materiales.json, <see cref="FxMaterialsConfig"/>).</summary>
    public class FxZonasTests
    {
        const string DataDir = "Assets/Nucleo/Data/";
        static FxMaterialsConfig Shipped() => FxMaterialsConfig.FromJson(File.ReadAllText(DataDir + "Resources/fx-materiales.json"));

        // ------------------------------------------------------------------ tint per biome
        [TestCase("hornos", "ceniza")]
        [TestCase("bosque", "hojas")]
        [TestCase("lagos", "cristal")]
        [TestCase("aguas", "gotas")]
        [TestCase("grieta", "musgo")]
        [TestCase("ruinas", "piedra")]
        [TestCase("nucleo", "nucleo")]
        [TestCase("pueblo", "tierra")]
        public void Biome_PicksItsMaterial(string biome, string material)
        {
            Assert.That(Shipped().ForBiome(biome).id, Is.EqualTo(material));
        }

        [Test]
        public void UnknownBiome_FallsBackToStone()
        {
            var c = Shipped();
            Assert.That(c.ForBiome("nowhere").id, Is.EqualTo(c.fallback));
            Assert.That(c.ForBiome(null).id, Is.EqualTo(c.fallback));
        }

        [Test]
        public void EveryBiomeFile_HasAMaterial_AndZonesDiffer()
        {
            var c = Shipped();
            foreach (var f in Directory.GetFiles(DataDir + "Biomes", "*.json"))
            {
                string id = Path.GetFileNameWithoutExtension(f);
                Assert.That(c.ForBiome(id), Is.Not.Null, id);
            }
            // the forge, the forest and the lakes no longer share one grey dust
            Assert.That(c.ForBiome("hornos").dust, Is.Not.EqualTo(c.ForBiome("bosque").dust));
            Assert.That(c.ForBiome("bosque").dust, Is.Not.EqualTo(c.ForBiome("lagos").dust));
            Assert.That(c.ForBiome("hornos").spark, Is.Not.EqualTo(c.ForBiome("lagos").spark));
        }

        [Test]
        public void SheetRamp_DustTakesDust_SparkTakesSpark_OthersKeepTheirColours()
        {
            var c = Shipped();
            var forge = c.ForBiome("hornos");
            Assert.That(FxMaterialsConfig.RampFor(forge, c.Sheet("dust-poof")), Is.EqualTo(forge.dust));
            Assert.That(FxMaterialsConfig.RampFor(forge, c.Sheet("hit-spark")), Is.EqualTo(forge.spark));
            Assert.That(FxMaterialsConfig.RampFor(forge, c.Sheet("boss-quake")), Is.Null);
            Assert.That(c.Sheet("dust-poof").bits, Is.EqualTo("dust"));
            Assert.That(c.Sheet("hit-spark").bits, Is.EqualTo("spark"));
        }

        [Test]
        public void EveryColour_IsInThePalette()
        {
            var all = NucleoPalette.All();
            foreach (var h in Shipped().AllColors())
                Assert.That(System.Array.IndexOf(all, h), Is.GreaterThanOrEqualTo(0), h + " is off the palette (the composite would snap it)");
        }

        [Test]
        public void Config_Validates_AndCountsStayModest()
        {
            var c = Shipped();
            Assert.That(c.Validate(), Is.Empty);
            foreach (var m in c.materials)
            {
                foreach (var b in m.dustBits) Assert.That(b.count, Is.LessThanOrEqualTo(8), m.id + " dust " + b.kind);
                foreach (var b in m.sparkBits) Assert.That(b.count, Is.LessThanOrEqualTo(8), m.id + " spark " + b.kind);
            }
        }

        // ------------------------------------------------------------------ boss deaths
        [TestCase("guardian-grieta.json", "derrumbe")]
        [TestCase("guardian-bosque.json", "corteza")]
        [TestCase("serpiente.json", "cristal-agua")]
        [TestCase("ahogado.json", "lodo")]
        [TestCase("capataz.json", "escoria")]
        [TestCase("centinela-jefe.json", "centinela")]
        [TestCase("sombra.json", "nucleo-roto")]
        public void EveryBoss_DiesInItsOwnMaterial(string file, string material)
        {
            var m = Regex.Match(File.ReadAllText(DataDir + file), "\"deathMaterial\"\\s*:\\s*\"([^\"]+)\"");
            Assert.That(m.Success, Is.True, file + " has no stage.deathMaterial");
            Assert.That(m.Groups[1].Value, Is.EqualTo(material));
            var def = Shipped().Material(material);
            Assert.That(def?.death, Is.Not.Null, material + " has no death");
            Assert.That(def.death.count, Is.InRange(4, 18));
            Assert.That(def.death.life, Is.GreaterThan(def.death.blink));
        }

        [Test]
        public void BossDeaths_AreNotAllTheSame()
        {
            var c = Shipped();
            Assert.That(c.Material("cristal-agua").death.sinks, Is.True, "the serpent's crystal goes into the lake");
            Assert.That(c.Material("escoria").death.hot.Length, Is.EqualTo(4), "the slag starts hot and cools");
            Assert.That(c.Material("corteza").death.shape, Is.EqualTo("slab"));
            Assert.That(c.Material("lodo").death.shape, Is.EqualTo("blob"));
            Assert.That(c.Material("derrumbe").death.shape, Is.EqualTo("rock"));
        }

        [Test]
        public void RingSheet_IsRetired_FromTheBosses()
        {
            foreach (var f in Directory.GetFiles("Assets/Nucleo/Scripts/World", "*.cs", SearchOption.AllDirectories))
                Assert.That(File.ReadAllText(f), Does.Not.Contain("Play(\"node-break\""), f + " still plays the concentric-ring sheet");
        }

        // ------------------------------------------------------------------ the enemy's death
        [Test]
        public void EnemyDeath_FitsTheSpeedRule()
        {
            var d = Shipped().enemyDeath;
            const float hitStop = 0.09f; // Enemy.DefeatHold
            Assert.That(EnemyDeathBeat.Total(d, hitStop), Is.LessThanOrEqualTo(d.maxSeconds + 1e-4f));
            Assert.That(d.maxSeconds, Is.LessThanOrEqualTo(0.5f));
            Assert.That(d.stagger, Is.GreaterThan(0f));
            Assert.That(d.collapse, Is.GreaterThan(0f));
        }

        [Test]
        public void EnemyDeath_StaggersThenCollapsesThenBreaks()
        {
            var d = Shipped().enemyDeath;
            Assert.That(EnemyDeathBeat.Phase(d, 0.09f, 0.05f), Is.EqualTo(EnemyDeathPhase.Hold));
            Assert.That(EnemyDeathBeat.Phase(d, 0.09f, 0.09f + d.stagger * 0.5f), Is.EqualTo(EnemyDeathPhase.Stagger));
            Assert.That(EnemyDeathBeat.Phase(d, 0.09f, 0.09f + d.stagger + d.collapse * 0.5f), Is.EqualTo(EnemyDeathPhase.Collapse));
            Assert.That(EnemyDeathBeat.Phase(d, 0.09f, 0.09f + d.stagger + d.collapse + 0.01f), Is.EqualTo(EnemyDeathPhase.Pieces));
            Assert.That(EnemyDeathBeat.Phase(d, 0.09f, 0.5f + 0.01f), Is.EqualTo(EnemyDeathPhase.Gone));
            // it recoils away from the blow, then falls over and down with weight; the body shows until it breaks
            var stag = EnemyDeathBeat.Pose(d, 0f, d.stagger, -1f, 1f);
            Assert.That(stag.x, Is.LessThan(0f));
            Assert.That(stag.tilt, Is.LessThan(0f));
            Assert.That(stag.body, Is.True);
            var mid = EnemyDeathBeat.Pose(d, 0f, d.stagger + d.collapse * 0.5f, 1f, 1f);
            var low = EnemyDeathBeat.Pose(d, 0f, d.stagger + d.collapse * 0.99f, 1f, 1f);
            Assert.That(low.drop, Is.GreaterThan(mid.drop));
            Assert.That(low.drop - mid.drop, Is.GreaterThan(mid.drop), "ease-in: it gathers speed as it falls");
            Assert.That(EnemyDeathBeat.Pose(d, 0f, d.stagger + d.collapse + 0.01f, 1f, 1f).body, Is.False);
        }

        [Test]
        public void EnemyDeath_NeverScalesTheBodyToZero()
        {
            string enemy = File.ReadAllText("Assets/Nucleo/Scripts/World/Enemies/Enemy.cs");
            string shards = File.ReadAllText("Assets/Nucleo/Scripts/World/Enemies/EnemyShards.cs");
            // the old shrink: modelT.localScale = defeatScale * (1f - k * k); the shards' scale0 * (1f - k)
            Assert.That(Regex.IsMatch(enemy, @"localScale\s*=\s*defeatScale\s*\*\s*\("), Is.False, "Enemy shrinks the body");
            Assert.That(Regex.IsMatch(shards, @"localScale\s*=.*\(1f\s*-"), Is.False, "EnemyShards shrink");
            Assert.That(enemy, Does.Contain("modelT.localScale = defeatScale;"), "the defeat keeps the body's size");
        }

        // ------------------------------------------------------------------ the barrier
        [Test]
        public void Barrier_SinksByPosition_NotScale()
        {
            var travel = new Vector3(0f, 3f, 0f);
            Assert.That(BarrierSlide.Offset(1f, travel), Is.EqualTo(Vector3.zero), "shut: in its place");
            Assert.That(BarrierSlide.Offset(0f, travel), Is.EqualTo(-travel), "open: all the way into the rock");
            // opening: it gathers speed into the rock (ease-in), monotone
            float prev = 1f;
            for (float k = 1f; k >= 0f; k -= 0.1f)
            {
                float e = BarrierSlide.Ease(k, 0f, false);
                Assert.That(e, Is.LessThanOrEqualTo(prev + 1e-5f));
                prev = e;
            }
            Assert.That(BarrierSlide.Ease(0.5f, 0f, false), Is.LessThan(0.5f));
            // shutting: the slam overshoots a little past its place
            float peak = 0f;
            for (float k = 0f; k <= 1f; k += 0.02f) peak = Mathf.Max(peak, BarrierSlide.Ease(k, 0f, true));
            Assert.That(peak, Is.GreaterThan(1f));
            string src = File.ReadAllText("Assets/Nucleo/Scripts/World/ArenaBarrier.cs");
            foreach (Match m in Regex.Matches(src, @"p\.t\.localScale\s*=\s*([^;]+);"))
                Assert.That(m.Groups[1].Value.Trim(), Is.EqualTo("Vector3.one"), "a part's scale changes: " + m.Value);
            Assert.That(src, Does.Contain("BarrierSlide.Offset"));
        }

        // ------------------------------------------------------------------ the heal wave
        [Test]
        public void HealWave_FollowsTheGround_StepsAndPits()
        {
            // y grows upwards: the last row is y = 0
            var g = new RoomGrid(new[]
            {
                "..........",
                "..........",
                "......####",
                "##..######",
                "##########",
            });
            var right = GroundFront.Surfaces(g, 0, 2, 1, 10, 3);
            Assert.That(right[0], Is.EqualTo(2));
            Assert.That(right[2], Is.EqualTo(1), "steps down");
            Assert.That(right[6], Is.EqualTo(3), "climbs the step");
            var deep = new RoomGrid(new[] { "........", "##....##", "##....##", "##....##", "##....##", "##....##" });
            var across = GroundFront.Surfaces(deep, 0, 5, 1, 8, 2);
            Assert.That(across[0], Is.EqualTo(5));
            Assert.That(across[3], Is.Null, "a deep pit is a gap");
            Assert.That(across[6], Is.EqualTo(5), "it carries on past the pit");
        }

        [Test]
        public void HealWave_IsNotARing()
        {
            Assert.That(File.Exists("Assets/Nucleo/Scripts/World/ZoneWaveRing.cs"), Is.False);
            Assert.That(File.ReadAllText("Assets/Nucleo/Scripts/World/ZoneGame.Vivo.cs"), Does.Contain("ZoneWaveGround.Spawn"));
            var w = Shipped().healWave;
            Assert.That(w.jitter, Is.GreaterThan(0f), "a ragged front, not a compass circle");
            Assert.That(w.crestMax, Is.GreaterThan(w.crestMin));
        }
    
        // ------------------------------------------------------------------ boss death flare (feedback 2026-12-05)
        [Test]
        public void BossFlare_IsAShortFlash()
        {
            var f = Shipped().bossFlare;
            Assert.That(BossFlareShape.Total(f), Is.LessThanOrEqualTo(0.6f));
            Assert.That(f.grow, Is.LessThan(0.15f), "bursts out in a few frames");
            Assert.That(f.debrisPower, Is.GreaterThan(1f), "debris flung harder than the plain material burst");
        }

        [Test]
        public void BossFlare_StarIsJaggedNotACircle()
        {
            var f = Shipped().bossFlare;
            int n = f.spikes * 2;
            var r = new float[n]; var a = new float[n];
            BossFlareShape.Star(f, 61, r, a);
            float min = 1f, max = 0f, minTip = 1f, maxTip = 0f;
            for (int i = 0; i < n; i++)
            {
                min = Mathf.Min(min, r[i]); max = Mathf.Max(max, r[i]);
                if (i % 2 == 0) { minTip = Mathf.Min(minTip, r[i]); maxTip = Mathf.Max(maxTip, r[i]); }
            }
            Assert.That(max - min, Is.GreaterThan(0.4f), "spiky outline");
            Assert.That(maxTip - minTip, Is.GreaterThan(0.15f), "tips of different lengths (no even star)");
            float step0 = a[1] - a[0], uneven = 0f;
            for (int i = 1; i < n - 1; i++) uneven = Mathf.Max(uneven, Mathf.Abs((a[i + 1] - a[i]) - step0));
            Assert.That(uneven, Is.GreaterThan(0.01f), "angles not evenly spaced");
        }

        [Test]
        public void BossFlare_BreaksApartCoreFirstAndEndsInBudget()
        {
            var f = Shipped().bossFlare;
            float coreLast = 0f, outerFirst = 99f, outerLast = 0f;
            for (int j = 0; j < f.spikes * 2; j++)
            {
                coreLast = Mathf.Max(coreLast, BossFlareShape.PieceOff(f, 2, j, 61));
                outerFirst = Mathf.Min(outerFirst, BossFlareShape.PieceOff(f, 0, j, 61));
                outerLast = Mathf.Max(outerLast, BossFlareShape.PieceOff(f, 0, j, 61));
            }
            Assert.That(coreLast, Is.LessThan(outerLast), "the white core goes before the outer star");
            Assert.That(outerLast - outerFirst, Is.GreaterThan(0.05f), "pieces go out at different moments (no synced pulse)");
            Assert.That(outerLast, Is.LessThanOrEqualTo(BossFlareShape.Total(f)));
            Assert.That(BossFlareShape.Size(f, 0f), Is.EqualTo(0f).Within(1e-4));
            Assert.That(BossFlareShape.Size(f, BossFlareShape.Total(f)), Is.GreaterThanOrEqualTo(1f), "never shrinks back");
        }

        [Test]
        public void BossFlare_ColoursAreInThePalette()
        {
            var pal = new System.Collections.Generic.HashSet<string>(NucleoPalette.All());
            foreach (var m in Shipped().materials)
                if (m?.death != null)
                    foreach (var h in m.death.flare) Assert.That(pal.Contains(h.ToLowerInvariant()), $"{m.id} flare {h}");
        }
}
}
