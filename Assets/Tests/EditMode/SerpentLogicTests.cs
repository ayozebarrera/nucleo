using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The Crystal Serpent (L8): shipped tuning, the arena read from the room, the chain, the paths and the state
    /// machine (docs/enemigos.md "Serpiente de cristal"; design/concepto.md "Decisión de combate").</summary>
    public sealed class SerpentLogicTests
    {
        const string ConfigPath = "Assets/Nucleo/Data/serpiente.json";
        static SerpentConfig Shipped() => SerpentConfig.FromJson(File.ReadAllText(ConfigPath));

        // L8 as built by tools/design/salas_lagos.py (rows top first): banks at row 19, islets at row 15, water rows 20-27.
        static readonly string[] L8 = BuildL8();
        static string[] BuildL8()
        {
            var rows = new List<string>();
            for (int r = 0; r < 30; r++)
            {
                var c = new char[56];
                for (int x = 0; x < 56; x++)
                {
                    bool inside = x >= 1 && x <= 54 && r >= 4 && r <= 27;
                    char ch = inside ? (r >= 20 ? '~' : '.') : '#';
                    if (r == 19 && (x <= 10 || x >= 46)) ch = '#';
                    if (r == 15 && ((x >= 20 && x <= 26) || (x >= 32 && x <= 38))) ch = '#';
                    if (r >= 4 && r <= 15 && x >= 47) ch = '#';
                    if (r >= 16 && r <= 18 && x >= 51 && x <= 53) ch = 'F';
                    if (r >= 16 && r <= 18 && (x == 0 || x == 55)) ch = x == 0 ? '1' : '2';
                    c[x] = ch;
                }
                rows.Add(new string(c));
            }
            return rows.ToArray();
        }
        static char At(int x, int y) => x < 0 || y < 0 || x >= 56 || y >= 30 ? '#' : L8[29 - y][x];
        static bool Solid(char c) => c == '#' || c == 'F';
        static SerpentArena Arena() => SerpentArena.FromGrid(At, 56, 30, Solid);

        [Test]
        public void ShippedConfig_EveryTelegraph_IsAtLeastTheMinimum_InBothPhases()
        {
            var c = Shipped();
            foreach (float t in c.Telegraphs)
            {
                Assert.GreaterOrEqual(c.Telegraph(t, false), EnemyCatalog.MinTelegraph);
                Assert.GreaterOrEqual(c.Telegraph(t, true), EnemyCatalog.MinTelegraph);
            }
            Assert.GreaterOrEqual(c.Telegraph(0.1f, true), EnemyCatalog.MinTelegraph, "a tiny base telegraph is raised to the minimum");
        }

        [Test]
        public void ShippedConfig_OneHeartPerHit_WonInAReasonableNumberOfPunches()
        {
            var c = Shipped();
            Assert.AreEqual(1, c.damage);
            int punches = Mathf.CeilToInt(100f / c.punchDamage);
            Assert.That(punches, Is.InRange(30, 70));
            Assert.That(c.phase2Health, Is.InRange(1f, 99f));
            Assert.Greater(c.restTime, 1f, "every attack leaves a punish window");
        }

        [Test]
        public void ShippedConfig_WakeDistance_ReachesTheBankTheHeroArrivesOn()
        {
            // the serpent waits at x = 28.5 (salas_lagos.py, 'B' at column 28); the hero walks the left bank toward its edge
            const float spawnX = 28.5f;
            var a = Arena();
            float bankEdge = a.Ledges[0].X1;
            Assert.Greater(Shipped().wakeDistance, spawnX - bankEdge + 1f, "it must wake before the hero reaches the water");
            Assert.Less(Shipped().wakeDistance, spawnX - 1f, "not from the door itself");
        }

        [Test]
        public void SegmentScale_TapersFromNeckToTail()
        {
            var c = Shipped();
            Assert.AreEqual(1f, c.SegmentScale(0), 1e-4f);
            Assert.AreEqual(c.tailScale, c.SegmentScale(c.segments - 1), 1e-4f);
            for (int i = 1; i < c.segments; i++) Assert.Less(c.SegmentScale(i), c.SegmentScale(i - 1));
        }

        [Test]
        public void Arena_FromL8_FindsWaterBanksAndIslets()
        {
            var a = Arena();
            Assert.AreEqual(10f, a.Surface);
            Assert.AreEqual(11f, a.OpenMinX); Assert.AreEqual(46f, a.OpenMaxX);
            Assert.AreEqual(4, a.Ledges.Count, string.Join(" ", a.Ledges));
            Assert.AreEqual(11f, a.Ledges[0].Top); Assert.AreEqual(11f, a.Ledges[0].X1);
            Assert.AreEqual(new SerpentLedge(20, 27, 15).ToString(), a.Ledges[1].ToString());
            Assert.AreEqual(new SerpentLedge(32, 39, 15).ToString(), a.Ledges[2].ToString());
            Assert.AreEqual(46f, a.Ledges[3].X0);
            Assert.IsTrue(a.EdgeFacesWater(a.Ledges[0], 1)); Assert.IsFalse(a.EdgeFacesWater(a.Ledges[0], -1));
            Assert.IsTrue(a.EdgeFacesWater(a.Ledges[1], -1)); Assert.IsTrue(a.EdgeFacesWater(a.Ledges[1], 1));
        }

        [Test]
        public void Arena_RestPoint_IsJustOutsideTheNearestWaterEdge()
        {
            var a = Arena();
            var r = a.RestPoint(29f, 0.8f, 0.9f); // islet 1's right edge (27) is nearer than islet 2's left (32)
            Assert.AreEqual(27.9f, r.x, 1e-4f); Assert.AreEqual(15.8f, r.y, 1e-4f);
            r = a.RestPoint(12f, 0.8f, 0.9f);
            Assert.AreEqual(11.9f, r.x, 1e-4f); Assert.AreEqual(11.8f, r.y, 1e-4f);
        }

        [Test]
        public void Arc_StartsAndEndsOnItsPoints_AndPeaksInTheMiddle()
        {
            Vector2 a = new(10, 10), b = new(20, 10);
            Assert.AreEqual(a, SerpentPaths.Arc(a, b, 4f, 0f));
            Assert.AreEqual(b, SerpentPaths.Arc(a, b, 4f, 1f));
            Assert.AreEqual(14f, SerpentPaths.Arc(a, b, 4f, 0.5f).y, 1e-4f);
        }

        [Test]
        public void Launch_LandsTheShardOnItsTarget()
        {
            Vector2 from = new(30, 14), to = new(22, 15);
            float T = 0.85f, g = 22f;
            var v = SerpentPaths.Launch(from, to, T, g);
            var p = from + v * T + 0.5f * g * T * T * Vector2.down;
            Assert.AreEqual(to.x, p.x, 1e-3f); Assert.AreEqual(to.y, p.y, 1e-3f);
        }

        [Test]
        public void Chain_SegmentsRetraceTheHeadsPath_AtFixedDistances()
        {
            var ch = new SerpentChain(new Vector2(0, 0), 12f, 0.1f, Vector2.left);
            for (int i = 1; i <= 50; i++) ch.MoveHead(new Vector2(i * 0.1f, 0f)); // along x to (5, 0)
            for (int i = 1; i <= 30; i++) ch.MoveHead(new Vector2(5f, i * 0.1f)); // then up to (5, 3)
            var p = ch.At(1f, out var f);
            Assert.AreEqual(5f, p.x, 1e-3f); Assert.AreEqual(2f, p.y, 1e-3f);
            Assert.AreEqual(1f, f.y, 1e-3f, "the body runs toward the head");
            p = ch.At(4f, out f);
            Assert.AreEqual(4f, p.x, 1e-3f); Assert.AreEqual(0f, p.y, 1e-3f, "around the corner, on the old path");
            Assert.AreEqual(1f, f.x, 1e-3f);
            p = ch.At(9f, out _);
            Assert.AreEqual(-1f, p.x, 1e-3f, "behind the start: the body laid out at the beginning");
        }

        // Runs the brain at 60 fps with the head following its target, until `until` or `seconds` pass.
        static void Run(SerpentBrain b, ref Vector2 head, Vector2 feet, float seconds, System.Func<SerpentBrain, bool> until = null)
        {
            const float dt = 1f / 60f;
            for (float t = 0f; t < seconds; t += dt)
            {
                b.Tick(dt, head, feet);
                head = b.HeadExact ? b.HeadTarget : Vector2.MoveTowards(head, b.HeadTarget, b.HeadSpeed * dt);
                if (until != null && until(b)) return;
            }
        }

        [Test]
        public void Brain_StaysDormantUntilEngaged()
        {
            var b = new SerpentBrain(Shipped(), Arena(), new Vector2(28.5f, 3f));
            var head = new Vector2(28.5f, 3f);
            Run(b, ref head, new Vector2(5f, 11f), 5f);
            Assert.AreEqual(SerpentState.Dormant, b.State);
            b.Engage();
            Assert.AreEqual(SerpentState.Swim, b.State);
        }

        [Test]
        public void Brain_Dive_TelegraphsThenArcsThenRestsThenGoesBackUnder()
        {
            var c = Shipped();
            var b = new SerpentBrain(c, Arena(), new Vector2(30f, 9f)) { Forced = SerpentAttack.Dive };
            var head = new Vector2(30f, 9f); var feet = new Vector2(23f, 15f);
            b.Engage();
            Run(b, ref head, feet, 10f, x => x.State == SerpentState.DiveTelegraph);
            Assert.AreEqual(SerpentState.DiveTelegraph, b.State);
            Assert.GreaterOrEqual(b.TelegraphTime, EnemyCatalog.MinTelegraph);
            Assert.Less(Mathf.Abs(b.DiveFrom.x - feet.x), c.diveLead + 0.01f, "it bursts out near the hero");
            Assert.Greater(b.DiveFrom.y + b.DiveApex, feet.y, "the arc rises over the hero's feet");
            float telStart = 0f;
            Run(b, ref head, feet, 5f, x => { telStart += 1f / 60f; return x.State != SerpentState.DiveTelegraph; });
            Assert.AreEqual(SerpentState.DiveLeap, b.State);
            Assert.GreaterOrEqual(telStart, EnemyCatalog.MinTelegraph);
            Run(b, ref head, feet, 5f, x => x.State != SerpentState.DiveLeap);
            Assert.AreEqual(SerpentState.Rest, b.State);
            Run(b, ref head, feet, 5f, x => x.State == SerpentState.Swim);
            Assert.AreEqual(SerpentState.Swim, b.State);
        }

        [Test]
        public void Brain_Sweep_OnlyWhenTheHeroStandsOnALedge_AndSwingsAcrossIt()
        {
            var c = Shipped();
            var a = Arena();
            var b = new SerpentBrain(c, a, new Vector2(30f, 9f));
            Assert.IsFalse(b.Options(new Vector2(30f, 6f)).Contains(SerpentAttack.Sweep), "swimming hero: no ledge to sweep");
            Assert.IsTrue(b.Options(new Vector2(23f, 15f)).Contains(SerpentAttack.Sweep));
            b.Forced = SerpentAttack.Sweep;
            var head = new Vector2(30f, 9f); var feet = new Vector2(21.5f, 15f);
            b.Engage();
            Run(b, ref head, feet, 10f, x => x.State == SerpentState.SweepActive);
            Assert.AreEqual(SerpentState.SweepActive, b.State);
            Assert.AreEqual(27f, b.SweepFromX, "from the edge farther from the hero");
            Assert.Less(b.SweepToX, 21.5f, "the swing crosses the hero's spot");
            Run(b, ref head, feet, 2f, x => x.State != SerpentState.SweepActive);
            Assert.AreEqual(SerpentState.Rest, b.State);
            Assert.AreEqual(15f + c.sweepHeight, head.y, 0.05f, "the swing runs low over the ledge (jump it)");
        }

        [Test]
        public void Brain_Spit_FiresItsShardsAroundTheHero()
        {
            var c = Shipped();
            var b = new SerpentBrain(c, Arena(), new Vector2(40f, 9f)) { Forced = SerpentAttack.Spit };
            var targets = new List<Vector2>();
            b.Spit += targets.Add;
            var head = new Vector2(40f, 9f); var feet = new Vector2(23f, 15f);
            b.Engage();
            Run(b, ref head, feet, 10f, x => x.State == SerpentState.Rest);
            Assert.AreEqual(c.spitCount, targets.Count);
            Assert.AreEqual(feet.x, targets[c.spitCount / 2].x, 1e-3f);
            Assert.GreaterOrEqual(Mathf.Abs(head.x - feet.x), c.spitMinDistance - 0.6f, "it spits from a distance");
        }

        [Test]
        public void Brain_NeverRepeatsAnAttack_AndDefeatIsFinal()
        {
            var b = new SerpentBrain(Shipped(), Arena(), new Vector2(30f, 9f));
            var head = new Vector2(30f, 9f); var feet = new Vector2(23f, 15f);
            b.Engage();
            var seen = new List<SerpentState>();
            SerpentState prev = b.State;
            for (int i = 0; i < 60 * 60; i++)
            {
                Run(b, ref head, feet, 1f / 60f);
                if (b.IsTelegraph && b.State != prev) seen.Add(b.State);
                prev = b.State;
            }
            Assert.Greater(seen.Count, 5);
            for (int i = 1; i < seen.Count; i++) Assert.AreNotEqual(seen[i - 1], seen[i]);
            Assert.IsFalse(b.Hit(50f)); Assert.IsTrue(b.Phase2);
            Assert.IsTrue(b.Hit(60f));
            Assert.AreEqual(SerpentState.Defeated, b.State);
            Assert.IsFalse(b.Hit(10f));
            Run(b, ref head, feet, 3f);
            Assert.AreEqual(SerpentState.Defeated, b.State);
        }

        // ------------------------------------------------------------------ L8's own mechanic (jefes-mecanicas.md, L8)

        [Test]
        public void ShippedConfig_L8Mechanic_NumbersFromTheDesign()
        {
            var c = Shipped();
            Assert.IsTrue(c.isletBreak);
            Assert.AreEqual(1.0f, c.isletWarn, 1e-4f, "about 1 s of cracks before it breaks");
            Assert.GreaterOrEqual(c.isletWarn, EnemyCatalog.MinTelegraph);
            Assert.AreEqual(1.2f, c.stunTime, 1e-4f);
            Assert.AreEqual(2f, c.stunMult, 1e-4f);
            Assert.Less(c.stunRecover, c.stunTime);
        }

        [Test]
        public void IsletBreak_WaitsForPhase2AndTheSerpentUnderWater()
        {
            var c = Shipped(); var a = Arena(); var br = new SerpentIsletBreak(c, a);
            Assert.AreEqual(2, br.Islets.Count, "L8 has two islets");
            var feet = new Vector2(5f, 11f); // on the left bank
            for (int i = 0; i < 120; i++) br.Tick(1f / 60f, false, true, feet);
            Assert.AreEqual(IsletPhase.Whole, br.Phase, "never in phase 1");
            for (int i = 0; i < 120; i++) br.Tick(1f / 60f, true, false, feet);
            Assert.AreEqual(IsletPhase.Whole, br.Phase, "never while her head is up (it could be resting on it)");
            Assert.IsTrue(br.Tick(1f / 60f, true, true, feet));
            Assert.AreEqual(IsletPhase.Warning, br.Phase);
        }

        [Test]
        public void IsletBreak_SparesTheHerosIslet_BreaksTheNearestOther()
        {
            var c = Shipped();
            var br = new SerpentIsletBreak(c, Arena());
            Assert.AreEqual(0, br.Choose(new Vector2(5f, 11f)), "from the left bank: the left islet");
            Assert.AreEqual(1, br.Choose(new Vector2(23f, 15f)), "standing on the left islet: the other one");
            Assert.AreEqual(1, br.Choose(new Vector2(19.5f, 17f)), "jumping over the left islet's edge counts as on it");
            Assert.AreEqual(0, br.Choose(new Vector2(35f, 15f)), "standing on the right islet: the left one");
            Assert.AreEqual(0, br.Choose(new Vector2(23f, 6f)), "swimming under it is not standing on it");
        }

        [Test]
        public void IsletBreak_TelegraphsThenFalls_AndLeavesTheArena()
        {
            var c = Shipped(); var a = Arena(); var br = new SerpentIsletBreak(c, a);
            int before = a.Ledges.Count;
            br.Tick(1f / 60f, true, true, new Vector2(5f, 11f));
            Assert.AreEqual(before - 1, a.Ledges.Count, "no attack or rest aims at the cracking islet");
            Assert.IsTrue(br.Solid, "still holds the hero up while it cracks");
            float t = 0f;
            while (br.Phase == IsletPhase.Warning && t < 5f) { br.Tick(1f / 60f, true, true, new Vector2(5f, 11f)); t += 1f / 60f; }
            Assert.AreEqual(c.isletWarn, t, 0.05f, "the warning lasts isletWarn");
            Assert.AreEqual(IsletPhase.Falling, br.Phase);
            Assert.IsFalse(br.Solid);
            for (int i = 0; i < 60 * 4; i++) br.Tick(1f / 60f, true, true, new Vector2(5f, 11f));
            Assert.AreEqual(IsletPhase.Gone, br.Phase);
            var b2 = new SerpentIsletBreak(c, Arena());
            for (int i = 0; i < 60 * 10; i++) b2.Tick(1f / 60f, true, true, new Vector2(5f, 11f));
            Assert.AreEqual(1, b2.Islets.Count - 1, "only one islet ever breaks");
        }

        [Test]
        public void IsletBreak_CalledOffIfShesBeatenWhileItCracks()
        {
            var c = Shipped(); var br = new SerpentIsletBreak(c, Arena());
            br.Tick(1f / 60f, true, true, new Vector2(5f, 11f));
            br.Tick(1f / 60f, true, true, new Vector2(5f, 11f), defeated: true);
            Assert.AreEqual(IsletPhase.Whole, br.Phase);
            for (int i = 0; i < 300; i++) br.Tick(1f / 60f, true, true, new Vector2(5f, 11f), defeated: true);
            Assert.AreEqual(IsletPhase.Whole, br.Phase);
            Assert.IsTrue(br.Solid);
        }

        // Runs a forced dive until the head is in the air (the hero on the left islet, near its right edge).
        static SerpentBrain DiveInTheAir(SerpentConfig c, out Vector2 head, Vector2 feet)
        {
            var b = new SerpentBrain(c, Arena(), new Vector2(33f, 9f)) { Forced = SerpentAttack.Dive };
            var h = new Vector2(33f, 9f);
            b.Engage();
            Run(b, ref h, feet, 10f, x => x.State == SerpentState.DiveLeap && x.Airborne(x.HeadTarget));
            head = h;
            return b;
        }

        [Test]
        public void KnockDown_OnlyInTheAir()
        {
            var c = Shipped();
            var b = new SerpentBrain(c, Arena(), new Vector2(33f, 9f));
            Assert.IsFalse(b.TryKnockDown(new Vector2(30f, 14f)), "not while swimming");
            b = DiveInTheAir(c, out var head, new Vector2(26f, 15f));
            Assert.AreEqual(SerpentState.DiveLeap, b.State);
            Assert.IsFalse(b.Airborne(new Vector2(head.x, 10f + c.knockMinAbove - 0.1f)), "head still at the water");
            Assert.IsTrue(b.TryKnockDown(head));
            Assert.AreEqual(SerpentState.Knocked, b.State);
            Assert.IsFalse(b.TryKnockDown(head), "once per leap");
        }

        [Test]
        public void KnockDown_FallsUnderGravity_OntoTheNearestLip_ThenStunned()
        {
            var c = Shipped(); var feet = new Vector2(26f, 15f);
            var b = DiveInTheAir(c, out var head, feet);
            Run(b, ref head, feet, 0.25f); // higher in the arc
            Assert.IsTrue(b.TryKnockDown(head));
            Assert.IsFalse(b.KnockAfloat);
            Assert.AreEqual(1, b.KnockSide, "the left islet's right edge is the nearest");
            Assert.AreEqual(27f - c.stunIn, b.KnockTo.x, 1e-3f, "the head lies on the rock");
            Assert.AreEqual(15f + c.stunAbove, b.KnockTo.y, 1e-3f);
            Assert.AreEqual(head.x, b.KnockPoint(0f).x, 1e-3f);
            Assert.AreEqual(b.KnockTo.x, b.KnockPoint(b.KnockTime).x, 1e-3f);
            Assert.AreEqual(b.KnockTo.y, b.KnockPoint(b.KnockTime).y, 1e-3f);
            float apex = Mathf.Max(head.y, b.KnockTo.y) + c.knockPop, top = float.MinValue;
            for (float t = 0f; t <= b.KnockTime; t += 0.01f) top = Mathf.Max(top, b.KnockPoint(t).y);
            Assert.AreEqual(apex, top, 0.02f, "a pop, then the fall");
            float fall = 0f;
            Run(b, ref head, feet, 3f, x => { fall += 1f / 60f; return x.State != SerpentState.Knocked; });
            Assert.AreEqual(SerpentState.Stunned, b.State);
            Assert.AreEqual(b.KnockTime, fall, 0.04f);
            float stun = 0f;
            Run(b, ref head, feet, 3f, x => { stun += 1f / 60f; return x.State != SerpentState.Stunned; });
            Assert.AreEqual(c.stunTime, stun, 0.04f, "stunned for stunTime");
            Assert.AreEqual(SerpentState.Retreat, b.State);
            Run(b, ref head, feet, 3f, x => x.State == SerpentState.Swim);
            Assert.AreEqual(SerpentState.Swim, b.State, "back to the fight");
        }

        [Test]
        public void KnockDown_FarFromAnyLip_FlopsOnTheWater()
        {
            var c = Shipped(); var a = Arena();
            var p = a.FallPoint(new Vector2(30f, 13f), c.knockReach, c.stunAbove, c.stunIn, c.stunFloat, out int side, out _);
            Assert.AreEqual(0, side);
            Assert.AreEqual(10f + c.stunFloat, p.y, 1e-3f);
            Assert.AreEqual(30f, p.x, 1e-3f);
        }

        [Test]
        public void Stunned_PunchesOnTheHeadDoMore_OnlyWhileDown()
        {
            var c = Shipped(); var feet = new Vector2(26f, 15f);
            var b = DiveInTheAir(c, out var head, feet);
            float h0 = b.Health;
            b.Hit(c.punchDamage);
            Assert.AreEqual(h0 - c.punchDamage, b.Health, 1e-3f, "the knocking punch is a normal one");
            b.TryKnockDown(head);
            Assert.IsTrue(b.Vulnerable);
            float h1 = b.Health;
            b.Hit(c.punchDamage);
            Assert.AreEqual(h1 - c.punchDamage * c.stunMult, b.Health, 1e-3f, "x stunMult while she falls");
            Run(b, ref head, feet, 3f, x => x.State == SerpentState.Stunned);
            float h2 = b.Health;
            b.Hit(c.punchDamage);
            Assert.AreEqual(h2 - c.punchDamage * c.stunMult, b.Health, 1e-3f, "x stunMult while stunned");
            Run(b, ref head, feet, 3f, x => x.State == SerpentState.Retreat);
            Assert.IsFalse(b.Vulnerable);
            float h3 = b.Health;
            b.Hit(c.punchDamage);
            Assert.AreEqual(h3 - c.punchDamage, b.Health, 1e-3f, "back to normal once she gets up");
        }

        [Test]
        public void Chain_DrapesOntoAPath_AndPathAtWalksIt()
        {
            var path = new List<Vector2> { new(0f, 5f), new(2f, 5f), new(2f, 0f) };
            Assert.AreEqual(new Vector2(1f, 5f), SerpentChain.PathAt(path, 1f));
            Assert.AreEqual(new Vector2(2f, 2f), SerpentChain.PathAt(path, 5f));
            Assert.AreEqual(-1f, SerpentChain.PathAt(path, 8f).y, 1e-4f, "straight on past its end");
            var ch = new SerpentChain(new Vector2(0f, 5f), 6f, 0.1f, Vector2.left);
            for (int i = 0; i < 30; i++) ch.Drape(path, 0.5f);
            var p = ch.At(4f, out _);
            Assert.AreEqual(2f, p.x, 0.15f, "the body hangs over the edge");
            Assert.Less(p.y, 4f);
        }
    }
}
