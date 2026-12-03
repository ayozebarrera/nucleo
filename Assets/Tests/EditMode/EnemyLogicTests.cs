using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Small enemies (design/mapa/plan-v2.md, "Enemigos"): the shipped tuning keeps the fairness rules, the
    /// health and attack timers behave, the larva's crawl follows surfaces, the seed arc lands where aimed.</summary>
    public sealed class EnemyLogicTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/enemigos.json";
        static EnemyCatalog Shipped() => EnemyCatalog.FromJson(File.ReadAllText(ConfigPath));

        // ---------------------------------------------------------------- shipped data
        [Test]
        public void ShippedConfig_HitsMatchThePlan()
        {
            var c = Shipped();
            Assert.AreEqual(2, c.larva.hits);
            Assert.AreEqual(1, c.polilla.hits);
            Assert.AreEqual(3, c.brote.hits);
        }

        [Test]
        public void ShippedConfig_EveryEnemy_TakesOneHeart()
        {
            var c = Shipped();
            foreach (var t in new EnemyTuning[] { c.larva, c.polilla, c.brote }) Assert.AreEqual(1, t.damage);
        }

        [Test]
        public void ShippedConfig_EveryTelegraph_IsAtLeastMinimum()
        {
            var c = Shipped();
            Assert.GreaterOrEqual(c.polilla.telegraph, EnemyCatalog.MinTelegraph);
            Assert.GreaterOrEqual(c.brote.telegraph, EnemyCatalog.MinTelegraph);
        }

        [Test]
        public void ShippedConfig_PolillaDive_LeavesAPunishWindow()
        {
            Assert.Greater(Shipped().polilla.recover, 0.5f);
        }

        // ---------------------------------------------------------------- health
        [Test]
        public void Health_TwoHits_Defeats()
        {
            var h = new EnemyHealth(2, 0.1f);
            Assert.IsTrue(h.Hit());
            Assert.IsFalse(h.Defeated);
            h.Tick(0.2f);
            Assert.IsTrue(h.Hit());
            Assert.IsTrue(h.Defeated);
        }

        [Test]
        public void Health_HitInsideCooldown_IsIgnored()
        {
            var h = new EnemyHealth(3, 0.12f);
            h.Hit();
            h.Tick(0.05f);
            Assert.IsFalse(h.Hit());
            Assert.AreEqual(2, h.Hits);
            h.Tick(0.1f);
            Assert.IsTrue(h.Hit());
            Assert.AreEqual(1, h.Hits);
        }

        [Test]
        public void Health_StompInsideCooldown_StillLands()
        {
            var h = new EnemyHealth(3, 0.15f);
            h.Hit();
            h.Tick(0.05f);
            Assert.IsTrue(h.Hit(1, ignoreCooldown: true));
            Assert.AreEqual(1, h.Hits);
        }

        [Test]
        public void Health_AfterDefeat_NoMoreHits()
        {
            var h = new EnemyHealth(1, 0f);
            h.Hit();
            Assert.IsFalse(h.Hit());
            Assert.AreEqual(0, h.Hits);
        }

        [Test]
        public void Health_SlamDealsSeveralHits()
        {
            var h = new EnemyHealth(3, 0f);
            h.Hit(2);
            Assert.AreEqual(1, h.Hits);
        }

        // ---------------------------------------------------------------- attack cycle
        [Test]
        public void Cycle_TelegraphShorterThanMinimum_IsClamped()
        {
            var c = new AttackCycle(0.1f, 0.2f, 0.2f, 1f);
            Assert.AreEqual(EnemyCatalog.MinTelegraph, c.TelegraphTime, 1e-5f);
        }

        [Test]
        public void Cycle_RunsThePhasesInOrder()
        {
            var c = new AttackCycle(0.5f, 0.2f, 0.3f, 1f);
            Assert.AreEqual(AttackPhase.Ready, c.Phase);
            Assert.IsTrue(c.Begin());
            Assert.IsNull(c.Tick(0.45f));
            Assert.AreEqual(AttackPhase.Telegraph, c.Phase);
            Assert.AreEqual(AttackPhase.Active, c.Tick(0.06f));
            Assert.AreEqual(AttackPhase.Recover, c.Tick(0.21f));
            Assert.AreEqual(AttackPhase.Cooldown, c.Tick(0.31f));
            Assert.AreEqual(AttackPhase.Ready, c.Tick(1.01f));
        }

        [Test]
        public void Cycle_NeverAttacksBeforeTheTelegraphEnds()
        {
            var c = new AttackCycle(0.4f, 0.2f, 0.3f, 1f);
            c.Begin();
            float t = 0f;
            while (c.Phase == AttackPhase.Telegraph) { c.Tick(1f / 60f); t += 1f / 60f; }
            Assert.GreaterOrEqual(t, 0.4f - 1e-4f);
        }

        [Test]
        public void Cycle_BeginOnlyFromReady()
        {
            var c = new AttackCycle(0.5f, 0.2f, 0.3f, 1f, 2f);
            Assert.AreEqual(AttackPhase.Cooldown, c.Phase);
            Assert.IsFalse(c.Begin());
        }

        [Test]
        public void Cycle_CancelFromTelegraph_GoesToCooldown()
        {
            var c = new AttackCycle(0.5f, 0.2f, 0.3f, 1f);
            c.Begin();
            Assert.IsTrue(c.Cancel());
            Assert.AreEqual(AttackPhase.Cooldown, c.Phase);
        }

        [Test]
        public void Cycle_EndActiveEarly_GoesToRecover()
        {
            var c = new AttackCycle(0.4f, 5f, 0.3f, 1f);
            c.Begin(); c.Tick(0.5f);
            Assert.AreEqual(AttackPhase.Active, c.Phase);
            Assert.IsTrue(c.EndActive());
            Assert.AreEqual(AttackPhase.Recover, c.Phase);
        }

        [Test]
        public void Cycle_TransitionTable_RefusesSkips()
        {
            Assert.IsFalse(AttackCycle.Allowed(AttackPhase.Ready, AttackPhase.Active));
            Assert.IsFalse(AttackCycle.Allowed(AttackPhase.Recover, AttackPhase.Telegraph));
            Assert.IsTrue(AttackCycle.Allowed(AttackPhase.Telegraph, AttackPhase.Active));
        }

        // ---------------------------------------------------------------- crawler
        // A 6x4 box room: rock all round, air inside (x 1..4, y 1..2).
        static System.Func<int, int, bool> Box(int w = 6, int h = 4) => (x, y) => x <= 0 || y <= 0 || x >= w - 1 || y >= h - 1;

        [Test]
        public void Crawler_OnAFloor_WalksAlongIt()
        {
            var c = new SurfaceCrawler(Box(), new Vector2Int(1, 1), 1);
            Assert.AreEqual(Vector2Int.up, c.Normal);
            c.Step(2f);
            Assert.AreEqual(new Vector2Int(3, 1), c.Cell);
        }

        [Test]
        public void Crawler_AtAWall_ClimbsIt()
        {
            var c = new SurfaceCrawler(Box(), new Vector2Int(1, 1), 1);
            c.Step(3f); // reaches x 4, the wall is at x 5
            Assert.AreEqual(Vector2Int.left, c.Normal);
            Assert.AreEqual(Vector2Int.up, c.Dir);
        }

        [Test]
        public void Crawler_GoesRoundTheWholeBox_FloorWallCeiling()
        {
            var c = new SurfaceCrawler(Box(), new Vector2Int(1, 1), 1);
            var normals = new HashSet<Vector2Int>();
            for (int i = 0; i < 40; i++) { c.Step(0.5f); normals.Add(c.Normal); }
            Assert.IsTrue(normals.Contains(Vector2Int.up));
            Assert.IsTrue(normals.Contains(Vector2Int.down)); // on the ceiling
            Assert.IsTrue(normals.Contains(Vector2Int.left));
            Assert.IsTrue(normals.Contains(Vector2Int.right));
        }

        [Test]
        public void Crawler_AtAnEdge_TurnsBack()
        {
            // a ledge: floor only under x 0..3, open air beyond (no walls)
            bool Solid(int x, int y) => y <= 0 && x <= 3;
            var c = new SurfaceCrawler(Solid, new Vector2Int(1, 1), 1);
            c.Step(3f);
            Assert.AreEqual(Vector2Int.up, c.Normal);
            Assert.LessOrEqual(c.Cell.x, 3);
            Assert.AreEqual(-1, c.Dir.x);
        }

        [Test]
        public void Crawler_NeverStandsInRock()
        {
            var solid = Box(8, 5);
            var c = new SurfaceCrawler(solid, new Vector2Int(2, 1), -1);
            for (int i = 0; i < 200; i++)
            {
                c.Step(0.37f);
                Assert.IsFalse(solid(c.Cell.x, c.Cell.y));
                Assert.IsTrue(solid(c.Cell.x - c.Normal.x, c.Cell.y - c.Normal.y)); // always a surface on its back
            }
        }

        [Test]
        public void Crawler_OffLimitsCell_TurnsBackAsAtAnEdge()
        {
            var c = new SurfaceCrawler(Box(10, 4), new Vector2Int(3, 1), 1, (x, y) => x >= 6);
            c.Step(6f);
            Assert.Less(c.Cell.x, 6);
        }

        [Test]
        public void Crawler_SurfaceGone_DropsToTheFloor()
        {
            // a ceiling slab at y 4 that disappears; floor at y 0
            bool slab = true;
            bool Solid(int x, int y) => y <= 0 || x <= 0 || x >= 9 || y >= 6 || (slab && y == 4);
            var c = new SurfaceCrawler(Solid, new Vector2Int(4, 3), 1);
            Assert.AreEqual(Vector2Int.down, c.Normal);
            slab = false;
            Assert.IsFalse(c.Supported);
            Assert.IsTrue(c.DropToFloor());
            Assert.AreEqual(new Vector2Int(4, 1), c.Cell);
            Assert.AreEqual(Vector2Int.up, c.Normal);
        }

        [Test]
        public void Crawler_Reverse_WalksBack()
        {
            var c = new SurfaceCrawler(Box(8, 4), new Vector2Int(2, 1), 1);
            c.Step(1.5f);
            c.Reverse();
            Assert.AreEqual(-1, c.Dir.x);
            c.Step(0.6f);
            Assert.Less(c.Position.x, 3.5f);
        }

        // ---------------------------------------------------------------- seed arc
        [Test]
        public void Ballistics_LandsOnTheTarget()
        {
            var from = new Vector2(2f, 3f); var to = new Vector2(9f, 1.5f);
            var v = Ballistics.Launch(from, to, 1.1f, 14f);
            var p = Ballistics.At(from, v, 14f, 1.1f);
            Assert.AreEqual(to.x, p.x, 1e-3f);
            Assert.AreEqual(to.y, p.y, 1e-3f);
        }

        [Test]
        public void Ballistics_ArcGoesUpFirst()
        {
            var v = Ballistics.Launch(Vector2.zero, new Vector2(6f, 0f), 1.1f, 14f);
            Assert.Greater(v.y, 0f);
        }
    }
}
