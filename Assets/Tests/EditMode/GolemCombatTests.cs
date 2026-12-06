using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using Nucleo.Movement;
using Nucleo.VisualTest;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>
    /// The golem's combat animation (batch 2, production/qa/evidence/golem-anim/plan.md): a three-strike combo on the
    /// motor's own punch timing (the hit pose on the hit frame, no added latency), follow-through that settles to rest,
    /// a directional and short hurt flinch, the collapse into a stone and the unfolding on respawn; no pose scales.
    /// </summary>
    public sealed class GolemCombatTests
    {
        const float Dt = 1f / 60f, Windup = 0.05f, Active = 0.06f;

        static GolemAnimConfig Load() =>
            GolemAnimConfig.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/Resources/golem-anim.json")));

        static StoneGiant.GiantPose Run(GolemCombat k, float seconds, bool moving = false)
        {
            var p = StoneGiant.GiantPose.Idle;
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < n; i++) { p = StoneGiant.GiantPose.Idle; k.Step(Dt, moving, ref p); }
            return p;
        }

        [Test] public void Combo_IsThreeDistinctStrikes_TheLastHeavy()
        {
            var c = Load();
            Assert.That(c.combat.combo.Length, Is.EqualTo(3));
            var hits = new HashSet<string>();
            foreach (var s in c.combat.combo) hits.Add(s.hit);
            Assert.That(hits.Count, Is.EqualTo(3), "each strike has its own hit pose");
            Assert.That(c.combat.combo[2].heavy && !c.combat.combo[0].heavy && !c.combat.combo[1].heavy, "only the third is heavy");
            Assert.That(c.combat.heavyHitstop, Is.GreaterThan(new GiantMotorConfig().hitstop), "the heavy strike freezes longer");
        }

        [Test] public void Combo_ChainsWithinTheWindow_ThenStartsOver()
        {
            var c = Load();
            var k = new GolemCombat(c);
            var got = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                k.StartStrike(true, Windup, Active); got.Add(k.Index);
                Run(k, Windup); k.HitFrame(); Run(k, 0.15f);
            }
            Assert.That(got, Is.EqualTo(new[] { 0, 1, 2, 0 }));
            k.StartStrike(true, Windup, Active); Run(k, Windup); k.HitFrame();
            Run(k, c.combat.chainWindow + 0.1f);
            k.StartStrike(true, Windup, Active);
            Assert.That(k.Index, Is.EqualTo(0), "a late press starts the combo again");
            k.StartStrike(false, Windup, Active);
            Assert.That(k.Index, Is.EqualTo(-1), "off the ground it is the air strike");
        }

        [Test] public void Strike_AnticipatesInsideTheWindup_AndHitsOnTheHitFrame()
        {
            var c = Load();
            var idle = StoneGiant.GiantPose.Idle;
            for (int n = 0; n < c.combat.combo.Length; n++)
            {
                var s = c.combat.combo[n];
                var k = new GolemCombat(c);
                for (int j = 0; j < n; j++) { k.StartStrike(true, Windup, Active); Run(k, Windup); k.HitFrame(); Run(k, 0.1f); }
                Assert.That(k.StartStrike(true, Windup, Active), Is.SameAs(s));
                // stepping exactly to the hit frame (the motor's windup): the hit pose, whatever came before
                var p = StoneGiant.GiantPose.Idle;
                for (int i = 0; i < 5; i++) { p = StoneGiant.GiantPose.Idle; k.Step(Windup / 5f, false, ref p); }
                var hit = c.Pose(s.hit);
                Assert.That(p.lean - idle.lean, Is.EqualTo(hit.lean).Within(1e-3f), s.name);
                Assert.That((p.frontHand - idle.frontHand - hit.frontHand).magnitude, Is.LessThan(1e-3f), s.name);
                Assert.That((p.backHand - idle.backHand - hit.backHand).magnitude, Is.LessThan(1e-3f), s.name);
            }
        }

        [Test] public void Strike_FollowsThrough_ThenSettlesToRest()
        {
            var c = Load();
            var idle = StoneGiant.GiantPose.Idle;
            var k = new GolemCombat(c);
            var s = k.StartStrike(true, Windup, Active);
            var during = Run(k, Windup + Active + s.followIn);
            Assert.That(Mathf.Abs(during.lean - idle.lean), Is.GreaterThan(5f), "still carried through after the active frames");
            Assert.That(k.ArmOwn, Is.EqualTo(1f));
            var after = Run(k, s.settle + 0.05f);
            Assert.That(k.Strike, Is.Null);
            Assert.That(after.lean, Is.EqualTo(idle.lean).Within(1e-4f));
            Assert.That((after.frontHand - idle.frontHand).magnitude, Is.LessThan(1e-4f));
            Assert.That(k.ArmOwn, Is.EqualTo(0f), "the arms go back to the locomotion");
        }

        [Test] public void Hurt_ThrowsAwayFromTheHit_AndIsShort()
        {
            var c = Load();
            var idle = StoneGiant.GiantPose.Idle;
            var k = new GolemCombat(c);
            k.Hurt(true);
            var front = Run(k, c.combat.hurtIn);
            Assert.That(front.lean, Is.GreaterThan(idle.lean + 10f), "hit from the front: thrown back");
            k.Hurt(false);
            var back = Run(k, c.combat.hurtIn);
            Assert.That(back.lean, Is.LessThan(idle.lean - 10f), "hit from behind: pitched forward");
            Assert.That(c.combat.hurtIn + c.combat.hurtTime, Is.LessThanOrEqualTo(0.4f), "a flinch, not a stagger");
            var done = Run(k, c.combat.hurtTime + 0.02f);
            Assert.That(done.lean, Is.EqualTo(idle.lean).Within(1e-4f));
        }

        [Test] public void Hurt_CutsAStrikeShort()
        {
            var k = new GolemCombat(Load());
            k.StartStrike(true, Windup, Active);
            Run(k, 0.02f);
            k.Hurt(true);
            Assert.That(k.Strike, Is.Null);
        }

        [Test] public void Death_CollapsesIntoAStone_WithOneThud()
        {
            var c = Load();
            var k = new GolemCombat(c);
            k.Die();
            int thuds = 0;
            var p = StoneGiant.GiantPose.Idle;
            for (int i = 0; i < 90; i++) { p = StoneGiant.GiantPose.Idle; k.Step(Dt, true, ref p); if (k.Dust > 0f) thuds++; }
            Assert.That(thuds, Is.EqualTo(1));
            Assert.That(k.Curl, Is.EqualTo(1f), "curled into a rock");
            Assert.That(k.Dying, Is.True, "stays down until the respawn");
            Assert.That(k.Core, Is.LessThan(0.3f), "the core goes cold");
            Assert.That(c.combat.deathCurled, Is.LessThanOrEqualTo(c.combat.deathHold + 0.6f), "curled before the fade ends");
        }

        [Test] public void Respawn_StartsAsAStone_Unfolds_HurriesWhenMoving()
        {
            var c = Load();
            var k = new GolemCombat(c);
            k.Respawn();
            Run(k, Dt);
            Assert.That(k.Curl, Is.GreaterThan(0.95f), "wakes curled");
            Run(k, c.curl.open);
            Assert.That(k.Curl, Is.EqualTo(0f), "open");
            Run(k, 1f);
            Assert.That(k.Respawning, Is.False);
            Assert.That(k.Core, Is.EqualTo(1f));
            k.Respawn();
            Run(k, c.curl.open / c.curl.fast + 2f * Dt, true);
            Assert.That(k.Curl, Is.EqualTo(0f), "moving opens it faster: control never waits on the picture");
        }

        [Test] public void Curl_IsOnePoseForRestDeathAndRespawn()
        {
            // the curled stone at the end of a death and at the start of a respawn is the same pose the rest uses
            var c = Load();
            var dead = new GolemCombat(c); dead.Die();
            var pd = Run(dead, 1.5f); GolemCurl.Apply(ref pd, dead.Curl, c.curl);
            var born = new GolemCombat(c); born.Respawn();
            var pr = StoneGiant.GiantPose.Idle; GolemCurl.Apply(ref pr, born.Curl, c.curl);
            var rest = StoneGiant.GiantPose.Idle; GolemCurl.Apply(ref rest, 1f, c.curl);
            foreach (var p in new[] { pd, pr })
            {
                Assert.That(p.lean, Is.EqualTo(rest.lean).Within(1e-3f));
                Assert.That(p.crouch, Is.EqualTo(rest.crouch).Within(1e-3f));
                Assert.That((p.frontHand - rest.frontHand).magnitude, Is.LessThan(1e-3f));
                Assert.That((p.backHand - rest.backHand).magnitude, Is.LessThan(1e-3f));
            }
        }

        [Test] public void CombatPoses_NeverScaleTheBody()
        {
            var obj = new TextAsset(File.ReadAllText(Path.Combine(Application.dataPath, "Art/Models/Golem/Golem.obj.txt")));
            var mat = new Material(Shader.Find("Hidden/InternalErrorShader"));
            var go = new GameObject("TestGiant");
            try
            {
                var g = go.AddComponent<StoneGiant>();
                g.Build(obj, mat, mat, mat);
                var all = g.GetComponentsInChildren<Transform>(true);
                var before = new Dictionary<Transform, Vector3>();
                foreach (var t in all) before[t] = t.localScale;
                foreach (var pose in Load().poses)
                {
                    var p = StoneGiant.GiantPose.Idle;
                    pose.AddTo(ref p, 1f);
                    g.Apply(p);
                    foreach (var t in all) Assert.That(t.localScale, Is.EqualTo(before[t]), pose.name + " scaled " + t.name);
                }
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
