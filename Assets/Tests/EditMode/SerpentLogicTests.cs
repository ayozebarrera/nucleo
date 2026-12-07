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

        // L8 before roadmap 0w (rows top first): banks at row 19, two islets at row 15, water rows 20-27. Kept as the
        // fixture of the mechanics (rest, sweep, knock-down, islet break), which do not depend on the layout.
        static readonly string[] L8 = BuildL8();
        // L8 as built by tools/design/salas_lagos.py since roadmap 0w (2026-12-07): no mushrooms; a staircase of islets
        // at jump distance, 3, 5 and 7 m over the water (rows 17, 15, 13), symmetric about the crown in the middle.
        static readonly string[] L8New = BuildL8(true);
        static string[] BuildL8(bool staircase = false)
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
                    if (!staircase && r == 15 && ((x >= 20 && x <= 26) || (x >= 32 && x <= 38))) ch = '#';
                    if (staircase && ((r == 17 && ((x >= 13 && x <= 16) || (x >= 40 && x <= 43))) || (r == 15 && ((x >= 19 && x <= 22) || (x >= 34 && x <= 37))) || (r == 13 && x >= 26 && x <= 30))) ch = '#';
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
        static char AtNew(int x, int y) => x < 0 || y < 0 || x >= 56 || y >= 30 ? '#' : L8New[29 - y][x];
        static SerpentArena NewArena() => SerpentArena.FromGrid(AtNew, 56, 30, Solid);
        static SerpentConfig IsletOn() { var c = Shipped(); c.isletBreak = true; return c; }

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
            Assert.That(punches, Is.InRange(50, 90));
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
            // near the hero: just behind him, or (on an islet) just past its edge, never up through the rock
            float edge = Mathf.Min(Mathf.Abs(b.DiveFrom.x - 20f), Mathf.Abs(b.DiveFrom.x - 27f));
            Assert.Less(edge, 4f, "it bursts out a little past the edge of the hero's islet");
            Assert.IsTrue(Arena().ColumnClear(b.DiveFrom.x, b.HeadClearance), "in clear water");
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
            Assert.IsFalse(c.isletBreak, "off since roadmap 0w: a broken step would cut the way back up from the water");
            Assert.AreEqual(1.0f, c.isletWarn, 1e-4f, "about 1 s of cracks before it breaks");
            Assert.GreaterOrEqual(c.isletWarn, EnemyCatalog.MinTelegraph);
            Assert.AreEqual(1.2f, c.stunTime, 1e-4f);
            Assert.AreEqual(2f, c.stunMult, 1e-4f);
            Assert.Less(c.stunRecover, c.stunTime);
        }

        [Test]
        public void IsletBreak_WaitsForPhase2AndTheSerpentUnderWater()
        {
            var c = IsletOn(); var a = Arena(); var br = new SerpentIsletBreak(c, a);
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
            var c = IsletOn();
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
            var c = IsletOn(); var a = Arena(); var br = new SerpentIsletBreak(c, a);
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
            var c = IsletOn(); var br = new SerpentIsletBreak(c, Arena());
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
            Run(b, ref h, feet, 10f, x => x.State == SerpentState.DiveLeap && x.HeadOutOfWater(x.HeadTarget));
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
            Assert.IsTrue(b.Airborne(new Vector2(head.x, 10f + c.knockMinAbove - 0.1f)), "any point of the leap (developer 2026-12-07)");
            Assert.IsFalse(b.HeadOutOfWater(new Vector2(head.x, 10f + c.knockMinAbove - 0.1f)), "the flash waits for the head to clear the water");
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
    
        // ------------------------------------------------------------------ the body (audit 2026-12-05 row 12)

        [Test]
        public void Arena_Rocks_AreTheLedgesSlabs()
        {
            var a = Arena();
            Assert.AreEqual(4, a.Rocks.Count);
            Assert.AreEqual(Rect.MinMaxRect(20, 14, 27, 15), a.Rocks[1]);
            Assert.AreEqual(Rect.MinMaxRect(0, 10, 11, 11), a.Rocks[0], "the bank: a slab over the water");
            Assert.IsTrue(a.Blocked(new Vector2(23f, 14.5f), 0.5f));
            Assert.IsFalse(a.Blocked(new Vector2(23f, 12f), 0.5f), "under the islet is open");
            Assert.AreEqual(new Vector2(23f, 15.5f), a.PushOut(new Vector2(23f, 14.9f), 0.5f), "out over the top");
        }

        [Test]
        public void Steer_GoesRoundTheRock_NeverThroughIt()
        {
            var a = Arena();
            const float r = 0.75f;
            foreach (var (from, to) in new[] { (new Vector2(23f, 9f), new Vector2(23f, 18f)), (new Vector2(2f, 11.6f), new Vector2(11.5f, 8.4f)), (new Vector2(17f, 14.5f), new Vector2(30f, 14.5f)) })
            {
                var p = from;
                for (int i = 0; i < 600 && Vector2.Distance(p, to) > 0.05f; i++)
                {
                    p = Vector2.MoveTowards(p, a.Steer(p, to, r), 10f / 60f);
                    if (Vector2.Distance(p, from) > 0.5f) Assert.IsFalse(a.Blocked(p, r * 0.95f), $"{from}->{to}: through rock at {p}");
                }
                Assert.Less(Vector2.Distance(p, to), 0.06f, $"{from}->{to} arrives");
            }
        }

        // Runs an attack with a body following the head and checks the head and every segment against the rock.
        static List<Vector2> RunAttack(SerpentAttack attack, Vector2 feet, SerpentState until, out SerpentBrain b, out SerpentChain chain)
        {
            var c = Shipped();
            var a = Arena();
            b = new SerpentBrain(c, a, new Vector2(30f, 9f)) { Forced = attack };
            var head = new Vector2(30f, 9f);
            chain = new SerpentChain(head, 14f, 0.1f, Vector2.right);
            var path = new List<Vector2>();
            b.Engage();
            const float dt = 1f / 60f;
            bool started = false;
            for (int i = 0; i < 60 * 12; i++)
            {
                b.Tick(dt, head, feet);
                head = b.HeadExact ? b.HeadTarget : Vector2.MoveTowards(head, b.HeadTarget, b.HeadSpeed * dt);
                chain.MoveHead(head);
                if (b.IsTelegraph || b.IsActive) started = true;
                if (started) path.Add(head);
                if (started && b.State == until) break;
            }
            return path;
        }

        [Test]
        public void Dive_FromEveryStandpoint_NeverBurstsThroughAnIslet()
        {
            foreach (var feet in new[] { new Vector2(23f, 15f), new Vector2(21f, 15f), new Vector2(35f, 15f), new Vector2(26f, 15f) }) // a bank or the lake floor never gets a dive now (Reaches, roadmap 0m)
            {
                var path = RunAttack(SerpentAttack.Dive, feet, SerpentState.Rest, out var b, out _);
                Assert.AreEqual(SerpentState.Rest, b.State, $"hero at {feet}");
                Assert.Greater(b.DiveApex + b.DiveFrom.y, feet.y, "still over the hero");
                Assert.LessOrEqual(b.DiveApex, Mathf.Max(Shipped().diveMinApex, feet.y + Shipped().diveClear - 10f) + 6f, // + the lift that clears a grounded golem (roadmap 0w)
                     $"hero at {feet}: no towering column (apex {b.DiveApex})");
                Assert.LessOrEqual(b.DiveSharp, 4f, $"hero at {feet}: an arc, not a column (sharp {b.DiveSharp})");
                var a = Arena();
                foreach (var p in path) Assert.IsFalse(a.Blocked(p, b.HeadClearance * 0.85f), $"hero at {feet}: the head in rock at {p} (sharp {b.DiveSharp})");
            }
        }

        [Test]
        public void Rise_OfTheSpit_IsACurve_NotAColumn()
        {
            var c = Shipped();
            var path = RunAttack(SerpentAttack.Spit, new Vector2(23f, 15f), SerpentState.SpitActive, out var b, out var chain);
            Assert.AreEqual(SerpentState.SpitActive, b.State);
            var a = Arena();
            foreach (var p in path) Assert.IsFalse(a.Blocked(p, b.HeadClearance * 0.85f), $"the head in rock at {p}");
            // the body behind the reared head bends: the part above the water is far from a straight line
            var h = chain.At(0f, out _);
            // the reared pose (drawn back from the hero, roadmap 0t) is where the rise ends; the spit then snaps to SpitAt
            // (one frame into the snap forward: up to ~0.6 m toward SpitAt)
            Assert.AreEqual(b.RiseTo.x, h.x, 0.65f); Assert.AreEqual(b.RiseTo.y, h.y, 0.65f);
            Vector2 low = default; float s = 0f;
            for (; s < 14f; s += 0.1f) { low = chain.At(s, out _); if (low.y < a.Surface) break; }
            Assert.Less(s, 14f, "the body goes back into the water");
            float most = 0f;
            for (float t = 0.5f; t < s; t += 0.25f)
            {
                var q = chain.At(t, out _);
                var line = (low - h).normalized;
                var off = (q - h) - line * Vector2.Dot(q - h, line);
                most = Mathf.Max(most, off.magnitude);
            }
            Assert.Greater(most, 0.6f, "it rears in a curve");
            Assert.Greater(Mathf.Abs(low.x - h.x), 1.2f, "it surfaced away from where the head ends");
        }

        [Test]
        public void Sweep_RisesAndSwings_WithoutPassingThroughRock()
        {
            foreach (var feet in new[] { new Vector2(21.5f, 15f), new Vector2(8f, 11f), new Vector2(36f, 15f) })
            {
                var path = RunAttack(SerpentAttack.Sweep, feet, SerpentState.Rest, out var b, out _);
                Assert.AreEqual(SerpentState.Rest, b.State, $"hero at {feet}");
                var a = Arena();
                foreach (var p in path) Assert.IsFalse(a.Blocked(p, b.HeadClearance * 0.6f), $"hero at {feet}: the head in rock at {p}");
                // at rest the body lies along the ledge and over the edge into the water, never through the rock
                var lie = b.RestPath();
                for (float s = 0.3f; s < 20f; s += 0.2f)
                    Assert.IsFalse(a.Blocked(SerpentChain.PathAt(lie, s), 0.3f), $"hero at {feet}: the resting body in rock at {SerpentChain.PathAt(lie, s)}");
                Assert.Less(SerpentChain.PathAt(lie, 20f).y, a.Surface, "it hangs back down into the water");
                // and it goes back under in an arc, round the rock
                var head = path[path.Count - 1]; var from = head;
                const float dt = 1f / 60f;
                for (int i = 0; i < 300 && b.State != SerpentState.Swim; i++)
                {
                    b.Tick(dt, head, feet);
                    head = b.HeadExact ? b.HeadTarget : Vector2.MoveTowards(head, b.HeadTarget, b.HeadSpeed * dt);
                    if (Vector2.Distance(head, from) > 0.6f) Assert.IsFalse(a.Blocked(head, b.HeadClearance * 0.6f), $"hero at {feet}: back under through rock at {head}");
                }
                Assert.AreEqual(SerpentState.Swim, b.State);
            }
        }

        [Test]
        public void Body_WaveTravelsFromTheHeadToTheTail_AndTheHeadLeads()
        {
            var body = new SerpentBody { Amp = 1f };
            float Crest(float phase)
            {
                body.Phase = phase;
                float best = -2f, at = 0f;
                for (float s = 3f; s < 3f + body.Wavelength; s += 0.01f) if (body.Wave(s) > best) { best = body.Wave(s); at = s; }
                return at;
            }
            float a = Crest(1f), b2 = Crest(1.3f);
            Assert.Greater(b2, a, "the crest moves toward the tail as the phase runs");
            Assert.AreEqual(0f, SerpentBody.Envelope(0.3f), 1e-5f, "the neck carries none of it: the head leads");
            Assert.AreEqual(1f, SerpentBody.Envelope(4f), 1e-5f);
            body.Amp = 0f;
            for (int i = 0; i < 30; i++) body.Tick(1f / 60f, 0.6f, 0f, 2f);
            Assert.Greater(body.Amp, 0.6f, "the spring overshoots: follow-through");
            for (int i = 0; i < 600; i++) body.Tick(1f / 60f, 0.6f, 0f, 2f);
            Assert.AreEqual(0.6f, body.Amp, 0.01f, "and settles");
            float ph = body.Phase; body.Tick(0.1f, 0.6f, 0f, 2f);
            Assert.Greater(body.Phase, ph, "standing still it still ripples");
        }

        [Test]
        public void Body_LyingOnTheIslet_CurvesOnItsTop_NeverInTheRock_AndTheBoxesFollow()
        {
            var c = Shipped();
            var a = Arena();
            // the trail of a sweep: from the right, across islet 1 at its sweep height, the head ending past its left edge
            var chain = new SerpentChain(new Vector2(30f, 16f), 16f, 0.1f, Vector2.right);
            for (float x = 30f; x >= 19.2f; x -= 0.1f) chain.MoveHead(new Vector2(x, 15f + c.sweepHeight));
            int n = c.segments;
            var dist = new float[n]; var rad = new float[n]; var scale = new float[n];
            float d = 0.55f * c.headSize;
            for (int i = 0; i < n; i++) { scale[i] = c.SegmentScale(i) * c.neckSize; rad[i] = 0.4f * scale[i]; d += c.segmentSpacing; dist[i] = d; }
            var posed = new Vector3[n];
            var body = new SerpentBody { Amp = 0.8f };
            for (float ph = 0f; ph < 7f; ph += 0.35f)
            {
                body.Phase = ph;
                body.Pose(chain, dist, rad, a, posed);
                float minZ = 9f, maxZ = -9f;
                for (int i = 0; i < n; i++)
                {
                    var p = (Vector2)posed[i];
                    Assert.IsFalse(a.Blocked(p, rad[i] * 0.98f), $"segment {i} in rock at {p}");
                    if (p.x > 20.5f && p.x < 26.5f)
                    {
                        Assert.GreaterOrEqual(p.y, 15f + rad[i] - 0.01f, $"segment {i} lies on the top");
                        Assert.LessOrEqual(p.y, 15f + rad[i] + 0.95f, $"segment {i} lies on the top, not hovering");
                        minZ = Mathf.Min(minZ, posed[i].z); maxZ = Mathf.Max(maxZ, posed[i].z);
                    }
                    var box = SerpentBody.HitBox(posed[i], scale[i]);
                    Assert.AreEqual(p.x, box.center.x, 1e-5f); Assert.AreEqual(p.y, box.center.y, 1e-5f);
                }
                Assert.Greater(maxZ - minZ, 0.3f, "it lies in loops, not a straight bar");
            }
        }

        // ------------------------------------------------------------------ roadmap 0m: no safe corner (2026-12-07)
        // The developer found that the golem in L8's bottom-left corner was never attacked while she struck empty islets.
        // Every place the golem can stand (banks, their far corners, the islets' ends, the lake floor) is attacked within a
        // few seconds, and she never strikes a spot where the golem is not.
        [TestCase(1.7f, 11f, TestName = "Corner_LeftBank_FarCorner")]
        [TestCase(10.3f, 11f, TestName = "Corner_LeftBank_Edge")]
        [TestCase(13.6f, 13f, TestName = "Corner_StepA_Left")]
        [TestCase(16.4f, 13f, TestName = "Corner_StepA_Right")]
        [TestCase(19.6f, 15f, TestName = "Corner_StepB_Left")]
        [TestCase(22.4f, 15f, TestName = "Corner_StepB_Right")]
        [TestCase(26.6f, 17f, TestName = "Corner_Crown_Left")]
        [TestCase(28.5f, 17f, TestName = "Corner_Crown_Middle")]
        [TestCase(30.4f, 17f, TestName = "Corner_Crown_Right")]
        [TestCase(34.6f, 15f, TestName = "Corner_StepD_Left")]
        [TestCase(37.4f, 15f, TestName = "Corner_StepD_Right")]
        [TestCase(40.6f, 13f, TestName = "Corner_StepE_Left")]
        [TestCase(43.4f, 13f, TestName = "Corner_StepE_Right")]
        [TestCase(46.6f, 11f, TestName = "Corner_RightBank_Edge")]
        [TestCase(50.3f, 11f, TestName = "Corner_RightBank_UnderTheRock")]
        [TestCase(24.5f, 8.2f, TestName = "Corner_Swimming_BetweenSteps")]
        [TestCase(1.7f, 2f, TestName = "Corner_LakeFloor_BottomLeft")]
        [TestCase(53.3f, 2f, TestName = "Corner_LakeFloor_BottomRight")]
        [TestCase(28.5f, 2f, TestName = "Corner_LakeFloor_UnderTheCrown")]
        public void IdleGolem_AnywhereInL8_IsAttackedWithinAFewSeconds(float x, float y)
        {
            var c = Shipped(); var a = NewArena();
            var feet = new Vector2(x, y);
            var body = new Rect(x - 0.65f, y, 1.3f, 2.3f);
            var head = new Vector2(28.5f, 7f);
            var b = new SerpentBrain(c, a, head);
            bool hit = false; int attacks = 0, misses = 0; SerpentState prev = b.State;
            b.Spit += t => { if (Mathf.Abs(t.x - x) < 0.2f) hit = true; };
            b.Engage();
            const float dt = 1f / 60f;
            float hitAt = -1f;
            for (float t = 0f; t < 20f; t += dt)
            {
                b.Tick(dt, head, feet);
                head = b.HeadExact ? b.HeadTarget : Vector2.MoveTowards(head, b.HeadTarget, b.HeadSpeed * dt);
                // the dive passes over the golem (it is aimed at it: jump and punch the head) but never hurts it grounded
                if (b.State == SerpentState.DiveLeap && x > Mathf.Min(b.DiveFrom.x, b.DiveTo.x) && x < Mathf.Max(b.DiveFrom.x, b.DiveTo.x)) hit = true;
                if (b.IsActive && b.State != SerpentState.SpitActive && b.State != SerpentState.DiveLeap)
                {
                    var q = new Vector2(Mathf.Clamp(head.x, body.xMin, body.xMax), Mathf.Clamp(head.y, body.yMin, body.yMax));
                    if (Vector2.Distance(q, head) < b.HeadClearance) hit = true;
                }
                if (b.State == SerpentState.Rest && prev != SerpentState.Rest)
                {
                    attacks++;
                    if (!hit) misses++;
                    if (hit && hitAt < 0f) hitAt = t;
                    hit = false;
                }
                prev = b.State;
            }
            Assert.Greater(attacks, 2, "she keeps attacking");
            Assert.That(hitAt, Is.InRange(0f, 6f), $"the first attack reaches the golem at ({x}, {y}) within a few seconds");
            Assert.AreEqual(0, misses, $"every attack reaches the golem at ({x}, {y}): never one at an empty spot");
        }

        [Test]
        public void Lunge_OnlyForAGolemUnderTheWater_AndThroughWhereItStands()
        {
            var c = Shipped(); var a = Arena();
            var b = new SerpentBrain(c, a, new Vector2(30f, 7f));
            Assert.IsTrue(b.Options(new Vector2(30f, 2f)).Contains(SerpentAttack.Lunge));
            Assert.IsFalse(b.Options(new Vector2(23f, 15f)).Contains(SerpentAttack.Lunge), "on an islet: no lunge");
            CollectionAssert.DoesNotContain(b.Options(new Vector2(30f, 2f)), SerpentAttack.Spit, "no shards at a golem under the water");
            b.Forced = SerpentAttack.Lunge;
            var head = new Vector2(30f, 7f); var feet = new Vector2(1.7f, 2f);
            b.Engage();
            Run(b, ref head, feet, 10f, x => x.State == SerpentState.LungeActive);
            Assert.AreEqual(SerpentState.LungeActive, b.State);
            Assert.GreaterOrEqual(b.TelegraphTime, 1.5f - 1e-4f, "a 1.5 s tell, like her other attacks");
            Assert.Less(Mathf.Min(b.LungeFrom.x, b.LungeTo.x), feet.x + 0.3f);
            Assert.Greater(Mathf.Max(b.LungeFrom.x, b.LungeTo.x), feet.x - 0.3f, "the dart crosses the golem's x");
            Assert.Less(b.LungeFrom.y, a.Surface, "under the water");
        }

        [Test]
        public void ShippedTelegraphs_AreOneAndAHalfSeconds_AndPhase2StaysAboveTheMinimum()
        {
            var c = Shipped();
            foreach (float t in new[] { c.diveTelegraph, c.sweepTelegraph, c.spitTelegraph, c.lungeTelegraph })
            {
                Assert.AreEqual(1.5f, t, 1e-4f);
                Assert.Greater(c.Telegraph(t, true), EnemyCatalog.MinTelegraph);
            }
        }

        // ------------------------------------------------------------------ roadmap 0w / 0t (2026-12-07): the redesign

        [Test]
        public void NewL8_StaircaseOfIslets_AtJumpDistance()
        {
            var a = NewArena();
            Assert.AreEqual(7, a.Ledges.Count, string.Join(" ", a.Ledges));
            float[] tops = { 11, 13, 15, 17, 15, 13, 11 };
            for (int i = 0; i < 7; i++) Assert.AreEqual(tops[i], a.Ledges[i].Top, $"ledge {i}: {a.Ledges[i]}");
            for (int i = 1; i < 7; i++)
            {
                // jump 2.3 m high, ~5 m across at the same height: gaps of 2-3 m, steps of 2 m
                Assert.LessOrEqual(a.Ledges[i].X0 - a.Ledges[i - 1].X1, 3f, $"gap before ledge {i}");
                Assert.LessOrEqual(Mathf.Abs(a.Ledges[i].Top - a.Ledges[i - 1].Top), 2f, $"step before ledge {i}");
                // between them, open water where she can surface
                float mid = (a.Ledges[i].X0 + a.Ledges[i - 1].X1) * 0.5f;
                Assert.IsTrue(a.ColumnClear(a.ClearX(mid, 0.7f), 0.7f), $"open water between ledges {i - 1} and {i}");
            }
            Assert.AreEqual(1f, a.Ledges[0].Top - a.Surface, 1e-4f, "the banks are one jump out of the water");
            Assert.AreEqual(1f, a.Ledges[6].Top - a.Surface, 1e-4f);
        }

        [Test]
        public void FromTheWater_BlowsOnHerHeadAreWeaker()
        {
            var c = Shipped(); var a = NewArena();
            var b = new SerpentBrain(c, a, new Vector2(28.5f, 7f));
            Assert.AreEqual(1f, b.PunchMult(new Vector2(28.5f, 17f)), 1e-4f, "on the crown");
            Assert.AreEqual(1f, b.PunchMult(new Vector2(5f, 11f)), 1e-4f, "on a bank");
            Assert.AreEqual(c.waterPunchMult, b.PunchMult(new Vector2(24.5f, 8.2f)), 1e-4f, "swimming");
            Assert.AreEqual(c.waterPunchMult, b.PunchMult(new Vector2(24.5f, 2f)), 1e-4f, "on the lake floor");
            Assert.Less(c.waterPunchMult, 1f);
        }

        [Test]
        public void Telegraphs_EachHasItsOwnShape()
        {
            var c = Shipped(); var a = NewArena();
            var feet = new Vector2(21f, 15f); // on the second step, left
            // dive: she sinks out of sight under the spot
            var b = new SerpentBrain(c, a, new Vector2(30f, 8f)) { Forced = SerpentAttack.Dive };
            var head = new Vector2(30f, 8f); b.Engage();
            Run(b, ref head, feet, 10f, x => x.State == SerpentState.DiveTelegraph && x.StateTime > 0.5f);
            Assert.AreEqual(b.DiveFrom.y - c.diveSink, b.HeadTarget.y, 1e-3f, "the dive sinks fully");
            // sweep: the head hugs the far edge, low; the tail coils up past the ledge's other edge, in open water
            b = new SerpentBrain(c, a, new Vector2(30f, 8f)) { Forced = SerpentAttack.Sweep };
            head = new Vector2(30f, 8f); b.Engage();
            Run(b, ref head, feet, 10f, x => x.State == SerpentState.SweepTelegraph);
            Assert.AreEqual(23f, b.SweepFromX, "from the edge farther from the golem");
            Assert.AreEqual(15f + c.sweepHug, b.SweepHug.y, 1e-4f, "low over the edge");
            Assert.Greater(b.SweepHug.x, 23f, "outside the edge, over the water");
            Assert.Less(b.TailCoilAt.x, 19f, "the tail on the other side of the ledge");
            Assert.IsTrue(a.ColumnClear(b.TailCoilAt.x, 0.4f), "out of open water");
            // spit: once reared, the head draws back from the golem
            b = new SerpentBrain(c, a, new Vector2(30f, 8f)) { Forced = SerpentAttack.Spit };
            head = new Vector2(30f, 8f); b.Engage();
            Run(b, ref head, feet, 10f, x => x.State == SerpentState.SpitTelegraph && x.TelegraphProgress > 0.97f);
            Assert.Greater(Mathf.Abs(b.HeadTarget.x - feet.x), Mathf.Abs(b.SpitAt.x - feet.x) + c.spitRear * 0.8f, "drawn back before the spit");
            // lunge: she creeps toward the golem under the water
            var under = new Vector2(24.5f, 3f);
            b = new SerpentBrain(c, a, new Vector2(30f, 8f)) { Forced = SerpentAttack.Lunge };
            head = new Vector2(30f, 8f); b.Engage();
            Run(b, ref head, under, 10f, x => x.State == SerpentState.LungeTelegraph && x.TelegraphProgress > 0.97f);
            Assert.Less(Mathf.Abs(b.HeadTarget.x - under.x), Mathf.Abs(b.LungeFrom.x - under.x) - c.lungeCreep * 0.8f, "the wake advances");
        }

        [Test]
        public void AfterTheDive_SheRestsAtTheGolemsOwnLedge()
        {
            var c = Shipped(); var a = NewArena();
            var feet = new Vector2(21f, 15f); // second step, left (x 19-23)
            var b = new SerpentBrain(c, a, new Vector2(30f, 8f)) { Forced = SerpentAttack.Dive };
            var head = new Vector2(30f, 8f); b.Engage();
            Run(b, ref head, feet, 10f, x => x.State == SerpentState.Rest);
            Assert.AreEqual(SerpentState.Rest, b.State);
            bool atEdge = Mathf.Abs(b.RestAt.x - (19f - c.restOut)) < 1e-3f || Mathf.Abs(b.RestAt.x - (23f + c.restOut)) < 1e-3f;
            Assert.IsTrue(atEdge, $"rests beside the golem's ledge, at punch reach from its edge (at {b.RestAt})");
            Assert.AreEqual(15f + c.restAbove, b.RestAt.y, 1e-3f);
        }

        // Developer report (2026-12-07): the dive seemed to always hit the golem even when it did not jump. A grounded
        // golem anywhere on any ledge of L8 is never touched by her head or neck during the whole dive (burst, arc, entry).
        [TestCase(10.3f, 11f)] [TestCase(13.6f, 13f)] [TestCase(15f, 13f)] [TestCase(16.4f, 13f)]
        [TestCase(19.6f, 15f)] [TestCase(21f, 15f)] [TestCase(22.4f, 15f)]
        [TestCase(26.6f, 17f)] [TestCase(28.5f, 17f)] [TestCase(30.4f, 17f)]
        [TestCase(34.6f, 15f)] [TestCase(37.4f, 15f)] [TestCase(40.6f, 13f)] [TestCase(43.4f, 13f)] [TestCase(46.6f, 11f)]
        public void Dive_NeverHurtsAGroundedGolem(float x, float y)
        {
            var c = Shipped(); var a = NewArena();
            foreach (float startX in new[] { 12f, 28.5f, 45f })
            {
                var b = new SerpentBrain(c, a, new Vector2(startX, 8f)) { Forced = SerpentAttack.Dive };
                var head = new Vector2(startX, 8f); var feet = new Vector2(x, y);
                b.Engage();
                bool dove = false;
                // the golem's body against the head's box (1.1 x 0.7 of headSize) and the neck's (0.9 x 0.8 of 1.5)
                var body = new Rect(x - 0.65f, y, 1.3f, 2.3f);
                float hw = Mathf.Max(0.55f * c.headSize, 0.45f * c.neckSize), hh = Mathf.Max(0.35f * c.headSize, 0.4f * c.neckSize);
                for (float t = 0f; t < 12f; t += 1f / 60f)
                {
                    b.Tick(1f / 60f, head, feet);
                    head = b.HeadExact ? b.HeadTarget : Vector2.MoveTowards(head, b.HeadTarget, b.HeadSpeed / 60f);
                    if (b.State == SerpentState.DiveLeap)
                    {
                        dove = true;
                        bool touch = head.x + hw > body.xMin && head.x - hw < body.xMax && head.y + hh > body.yMin && head.y - hh < body.yMax;
                        Assert.IsFalse(touch, $"golem at ({x}, {y}), head at {head} (from {b.DiveFrom.x:F1} to {b.DiveTo.x:F1}, apex {b.DiveApex:F1})");
                    }
                    if (dove && b.State != SerpentState.DiveLeap) break;
                }
                if (b.Options(feet).Contains(SerpentAttack.Dive) || dove) Assert.IsTrue(dove || !b.Reaches(SerpentAttack.Dive, feet, head), "a dive aimed here was made");
            }
        }

        [Test]
        public void Spit_IsAFixedVolley_StepBetweenTheShards()
        {
            var c = Shipped(); var a = NewArena();
            var b = new SerpentBrain(c, a, new Vector2(40f, 8f)) { Forced = SerpentAttack.Spit };
            var targets = new List<Vector2>(); b.Spit += targets.Add;
            var head = new Vector2(40f, 8f); var feet = new Vector2(28.5f, 17f);
            b.Engage();
            Run(b, ref head, feet, 10f, x => x.State == SerpentState.SpitActive);
            var moved = new Vector2(29.7f, 17f); // the golem steps 1.2 m aside as the volley leaves
            Run(b, ref head, moved, 3f, x => x.State == SerpentState.Rest);
            Assert.AreEqual(c.spitCount, targets.Count);
            foreach (var t in targets)
                Assert.Greater(Mathf.Abs(t.x - moved.x), c.shardRadius + 0.65f, $"a shard at {t.x} lands on a golem that stepped between them");
        }

        // Developer (2026-12-07): a fast fight with frequent, generous windows: short gaps, rests long enough for 3-4 punches.
        [Test]
        public void Rhythm_ShortGaps_GenerousRests()
        {
            var c = Shipped();
            Assert.LessOrEqual(c.attackGap, 0.8f, "no long idle swimming between attacks");
            Assert.GreaterOrEqual(c.restTime, 2f, "a rest fits 3-4 punches");
            Assert.LessOrEqual(c.restOut, 1.2f, "the resting head is within punch reach of the ledge edge");
            Assert.LessOrEqual(c.retreatTime, 0.5f);
        }
    }
}
