using System.Collections.Generic;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Light from the emitter (luces-emisor, design/arte/luz-zonas.md "Luz desde el emisor" and "Una sola
    /// dirección"): an emitter's glow follows its own silhouette (never a circle), grows in two or three flat steps that
    /// cover it once, no two emitters pulse in step, each material keeps its own rhythm, and every ray in a room is one
    /// parallel family (no X) with the crystals' rays short.</summary>
    public sealed class EmitterLightTests
    {
        static ZoneLightFile File()
        {
            var f = ZoneLight.Load();
            Assert.That(f, Is.Not.Null, "Resources/luz-zonas.json");
            return f;
        }

        static Vector2[] ClusterOutline(out Vector2 c)
        {
            var pts = EmitterLight.FrontPoints(ProcMesh.CrystalCluster(42, 2f, 3), Matrix4x4.Rotate(Quaternion.Euler(180f, 20f, 0f)));
            return EmitterLight.Silhouette(pts, out c);
        }

        [Test]
        public void CrystalClusterGlow_FollowsItsSpikes_NotACircle()
        {
            var o = ClusterOutline(out var c);
            Assert.That(o.Length, Is.EqualTo(EmitterLight.Sectors));
            Assert.That(EmitterLight.StarShaped(o, c), Is.True, "one fan from the centre covers it once");
            Assert.That(EmitterLight.Roundness(o, c), Is.LessThan(0.6f), "its spikes stay spikes");
        }

        [Test]
        public void FlameGlow_IsTallerThanWide_NotADisc()
        {
            var pts = EmitterLight.FrontPoints(ProcMesh.Spike(430, 0.36f, 0.12f), Matrix4x4.identity);
            var o = EmitterLight.Silhouette(pts, out var c);
            Assert.That(EmitterLight.Roundness(o, c), Is.LessThan(0.65f));
            float w = 0f, h = 0f; var min = o[0]; var max = o[0];
            foreach (var p in o) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            w = max.x - min.x; h = max.y - min.y;
            Assert.That(h, Is.GreaterThan(w * 1.1f), "a flame-shaped glow: taller than wide");
        }

        [Test]
        public void GrownSteps_StayStarShaped_AndOnlyGrow()
        {
            var o = ClusterOutline(out var c);
            foreach (float d in new[] { 0.06f, 0.2f, 0.45f })
            {
                var g = EmitterLight.Grow(o, c, d);
                Assert.That(EmitterLight.StarShaped(g, c), Is.True, $"grown {d} m");
                for (int i = 0; i < o.Length; i++)
                    Assert.That((g[i] - c).magnitude, Is.GreaterThanOrEqualTo((o[i] - c).magnitude - 1e-4f), $"point {i} moved in at {d} m");
                Assert.That(EmitterLight.Roundness(g, c), Is.LessThan(0.85f), "still its shape, not a circle");
            }
        }

        [Test]
        public void GlowMesh_StacksItsSteps_WithTheirGains_AndTheEmittersRhythm()
        {
            var o = ClusterOutline(out var c);
            var def = new EmitterLightDef { kind = "t", steps = new[] { 0.1f, 0.3f }, gains = new[] { 0.5f, 0.2f } };
            var m = EmitterLight.Glow(o, c, def, new Vector2(1.3f, 0.25f));
            var uv = new List<Vector2>(); m.GetUVs(0, uv);
            var g = new List<Vector4>(); m.GetUVs(1, g);
            Assert.That(m.vertexCount, Is.EqualTo(2 * (o.Length + 1)), "one fan per step");
            Assert.That(uv.TrueForAll(u => u == new Vector2(1.3f, 0.25f)), Is.True);
            var gains = new HashSet<float>(); foreach (var q in g) gains.Add(q.x);
            Assert.That(gains, Is.EquivalentTo(new[] { 0.5f, 0.2f }));
        }

        [Test]
        public void EveryEmitter_HasTwoOrThreeGrowingSteps_AndKnownRhythm()
        {
            var f = File();
            Assert.That(f.emitters.Length, Is.GreaterThan(0));
            foreach (var e in f.emitters)
            {
                if (e.steps == null || e.steps.Length == 0) continue; // surfaces and heat: no glow of their own
                Assert.That(e.steps.Length, Is.InRange(2, 3), e.kind + ": two or three flat steps, never more rings");
                for (int i = 1; i < e.steps.Length; i++) Assert.That(e.steps[i], Is.GreaterThan(e.steps[i - 1]), e.kind + ": inner first");
                Assert.That(e.gains.Length, Is.EqualTo(e.steps.Length), e.kind);
                foreach (var gn in e.gains) Assert.That(gn, Is.GreaterThan(0f), e.kind);
                Assert.That(new[] { "steady", "flame", "crystal", "breath", "molten" }, Does.Contain(e.rhythm), e.kind);
            }
            foreach (var k in new[] { "lamp", "fire", "crystal", "relic", "barrier", "kiln", "crucible", "pour", "brazier", "forge" })
                Assert.That(f.EmitterFor(k), Is.Not.Null, k);
        }

        [Test]
        public void NeighbouringLamps_NeverPulseInStep()
        {
            var def = File().EmitterFor("lamp");
            var seen = new List<Vector2>();
            for (int i = 0; i < 8; i++)
            {
                var r = EmitterLight.Rhythm(new Vector3(6f + i * 4.5f, 2f, 1.2f), def);
                Assert.That(r.x, Is.InRange(def.period * (1f - def.periodSpread) - 1e-4f, def.period * (1f + def.periodSpread) + 1e-4f));
                Assert.That(r.y, Is.InRange(0f, 1f));
                foreach (var s in seen)
                    Assert.That(Mathf.Abs(s.x - r.x) > 0.01f || Mathf.Abs(s.y - r.y) > 0.05f, Is.True, $"lamp {i} beats with another");
                seen.Add(r);
            }
        }

        [Test]
        public void Materials_KeepTheirOwnRhythm()
        {
            var f = File();
            Assert.That(f.EmitterFor("lamp").rhythm, Is.EqualTo("flame"));
            Assert.That(f.EmitterFor("crystal").rhythm, Is.EqualTo("crystal"));
            Assert.That(f.EmitterFor("relic").rhythm, Is.EqualTo("breath"));
            Assert.That(f.EmitterFor("pour").rhythm, Is.EqualTo("molten"));
            Assert.That(f.EmitterFor("relic").period, Is.GreaterThan(f.EmitterFor("lamp").period * 2f), "a relic breathes, a flame flickers");
        }

        [Test]
        public void GroundLight_HugsTheFloor_LowAndFlatBottomed()
        {
            var def = File().EmitterFor("lamp");
            var m = EmitterLight.Pool(def.poolHalfWidth, def.poolHeight, def, Vector2.one, 3);
            var b = m.bounds;
            Assert.That(b.min.y, Is.EqualTo(0f).Within(1e-5f), "on the ground line");
            Assert.That(b.max.y, Is.LessThan(def.poolHeight * 1.3f), "a low band, not a disc");
            Assert.That(b.size.x, Is.GreaterThan(b.size.y * 4f));
        }

        [Test]
        public void EveryZone_RaysAreOneParallelFamily()
        {
            foreach (var l in File().lights)
            {
                var angles = new List<float>();
                for (int k = 0; k < 4; k++) angles.Add(RayDirection.ShaftAngle(l.shaftTilt, k / 3f));       // the opening's shafts
                for (int k = 0; k < 6; k++) angles.Add(RayDirection.ShaftAngle(l.shaftTilt, (k * 0.37f) % 1f)); // the crystals' rays
                angles.Add(l.shaftTilt);                                                                         // the composite's stripes
                Assert.That(RayDirection.OneFamily(angles), Is.True, l.biome + ": no two families crossing");
                Assert.That(Mathf.Abs(l.shaftTilt), Is.LessThan(25f), l.biome + ": rays fall, they do not cross the room");
            }
            Assert.That(RayDirection.OneFamily(new[] { -14f, 6f }), Is.False, "the old X: -14 against a near-vertical ray");
        }

        [Test]
        public void CrystalRays_AreShort()
        {
            float k = new ZoneLightDef().crystalRayK;
            Assert.That(RayDirection.CrystalRayLength(18f, 2f, k), Is.EqualTo(2f * k).Within(1e-5f), "not a beam to the floor");
            Assert.That(RayDirection.CrystalRayLength(1f, 2f, k), Is.EqualTo(1f), "never past the ground");
            Assert.That(RayDirection.CrystalRayLength(18f, 2f, 0f), Is.EqualTo(18f), "0: down to the floor");
            foreach (var l in File().lights) Assert.That(l.crystalRayK == 0f || (l.crystalRayK >= 0.5f && l.crystalRayK <= 3f), Is.True, l.biome);
            var lagos = File().LightFor("lagos");
            Assert.That(lagos.crystalRayK, Is.EqualTo(0f), "Lagos: the ceiling crystals' shafts reach the floor (developer's request)");
            Assert.That(lagos.crystalRayInView, Is.False, "Lagos: they pour from crystals above the frame too");
        }

        [Test]
        public void Rays_StopAtTheFloor_ButKeepTheBackground()
        {
            // the composite's stripes stop just behind the play plane (camera 30 m away): not on the floor nor the earth
            // under it, but all of the mid band and the background up to the far cut keeps them (the developer likes them)
            foreach (var l in File().lights)
                if (l.shaftStrength > 0f)
                {
                    Assert.That(l.shaftDepth, Is.InRange(30.5f, 33f), l.biome);
                    Assert.That(l.shaftFarDepth - l.shaftDepth, Is.GreaterThan(4f), l.biome + ": room for the rays before the far cut");
                }
        }
    }
}
