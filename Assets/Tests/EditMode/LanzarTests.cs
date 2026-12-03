using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>LANZAR, the thrown stone (design/mapa/puzzle-del-mundo.md "Nodo alto"): aim, cooldown, flight range and
    /// the hit test that lets a ceiling node 'n' be purified from the floor.</summary>
    public sealed class LanzarTests
    {
        const float Dt = 1f / 60f;
        static LanzarConfig Cfg() => new LanzarConfig();

        [Test]
        public void ShippedConfig_IsValid_AndCleansesHighNodes()
        {
            var c = LanzarConfig.FromJson(File.ReadAllText("Assets/Nucleo/Data/Resources/lanzar.json"));
            Assert.That(c.Validate(), Is.Empty);
            Assert.That(c.Cleanses('n'), Is.True);
            Assert.That(c.Cleanses('#'), Is.False);
        }

        [Test]
        public void Aim_UpIsStraightUp_UpAndSideIsDiagonal_ElseAhead()
        {
            Assert.That(StoneThrower.Aim(0f, 1f, 1), Is.EqualTo(Vector2.up));
            var d = StoneThrower.Aim(-1f, 1f, 1);
            Assert.That(d.x, Is.LessThan(0f)); Assert.That(d.y, Is.GreaterThan(0f)); Assert.That(d.magnitude, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(StoneThrower.Aim(0f, 0f, -1), Is.EqualTo(Vector2.left));
            Assert.That(StoneThrower.Aim(1f, -1f, -1), Is.EqualTo(Vector2.left), "down is not an aim: ahead");
        }

        [Test]
        public void Thrower_RespectsCooldown_PowerAndAction()
        {
            var c = Cfg(); var t = new StoneThrower(c);
            Assert.That(t.Step(true, false, Dt), Is.False, "without LANZAR or a free hand");
            Assert.That(t.Step(true, true, Dt), Is.True);
            Assert.That(t.Step(true, true, Dt), Is.False, "cooling down");
            for (float s = 0f; s < c.cooldown; s += Dt) t.Step(false, true, Dt);
            Assert.That(t.Step(true, true, Dt), Is.True);
            Assert.That(StoneThrower.ActionAllows(GiantAction.Free), Is.True);
            Assert.That(StoneThrower.ActionAllows(GiantAction.Climbing), Is.False);
            Assert.That(StoneThrower.ActionAllows(GiantAction.StompFall), Is.False);
        }

        [Test]
        public void Stone_WithNothingInTheWay_CrumblesAtItsRange()
        {
            var c = Cfg(); var s = new ThrownStone(c, Vector2.zero, Vector2.right);
            for (int i = 0; i < 600 && s.Alive; i++) s.Advance(Dt, _ => false);
            Assert.That(s.Alive, Is.False); Assert.That(s.Hit, Is.False);
            Assert.That(s.Travelled, Is.EqualTo(c.range).Within(1e-3f));
            Assert.That(s.Position.x, Is.EqualTo(c.range).Within(c.step + 1e-3f));
        }

        [Test]
        public void Stone_ThrownUp_StrikesACeilingNodeWithinRange()
        {
            // A node plugging the ceiling 8 m above the hand, 1 m thick: the stone stops at its underside.
            var c = Cfg(); var s = new ThrownStone(c, new Vector2(3f, 2f), Vector2.up);
            bool hit = false;
            for (int i = 0; i < 600 && s.Alive; i++) hit |= s.Advance(Dt, p => p.y >= 10f && p.y <= 11f && Mathf.Abs(p.x - 3f) < 1f);
            Assert.That(hit, Is.True); Assert.That(s.Hit, Is.True);
            Assert.That(s.Position.y, Is.InRange(10f, 10f + c.step + 1e-3f), "no tunnelling: the first sample inside");
        }

        [Test]
        public void Stone_FastStone_DoesNotTunnelThroughAThinBlocker()
        {
            var c = Cfg(); c.speed = 200f;
            var s = new ThrownStone(c, Vector2.zero, Vector2.right);
            bool hit = false;
            for (int i = 0; i < 60 && s.Alive; i++) hit |= s.Advance(Dt, p => p.x >= 5f && p.x <= 5.15f);
            Assert.That(hit, Is.True);
        }

        [Test]
        public void Stone_BeyondRange_DoesNotReachTheNode()
        {
            var c = Cfg(); var s = new ThrownStone(c, Vector2.zero, Vector2.up);
            bool hit = false;
            for (int i = 0; i < 600 && s.Alive; i++) hit |= s.Advance(Dt, p => p.y >= c.range + 1f);
            Assert.That(hit, Is.False);
        }

        [Test]
        public void Stone_WithGravity_Arcs()
        {
            var c = Cfg(); c.gravity = 20f;
            var s = new ThrownStone(c, Vector2.zero, Vector2.right);
            for (int i = 0; i < 20; i++) s.Advance(Dt, _ => false);
            Assert.That(s.Position.y, Is.LessThan(0f));
        }
    }
}
