using System.Collections.Generic;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The Aguas muertas' light from the emitter (halos-agua, design/arte/luz-zonas.md "Luz desde el emisor"): the
    /// algae's light lives in the stalk (no disc), brightest at the tips, its dip running down the stalk; a jelly's light is
    /// its bell's shape (lit inside, grown in one or two flat steps, never a circle); every alga, pod and jelly has its
    /// own period and phase.</summary>
    public sealed class HalosAguaTests
    {
        static EmitterLightDef Def(string kind)
        {
            var f = ZoneLight.Load();
            Assert.That(f, Is.Not.Null, "Resources/luz-zonas.json");
            var d = f.EmitterFor(kind);
            Assert.That(d, Is.Not.Null, kind);
            return d;
        }

        static Mesh AlgaLight(EmitterLightDef def, out List<Vector2> line)
        {
            line = new List<Vector2>(); var hw = new List<float>();
            EmitterLight.StrandLine(77, 2.2f, 0.035f, 0.12f, 0.4f, Quaternion.Euler(180f, 50f, 0f), line, hw);
            return EmitterLight.Stalk(line, hw, def, new Vector2(4f, 0.3f), -0.2f, 0.25f);
        }

        [Test]
        public void AguasEmitters_AreDefined_WithFewFlatSteps()
        {
            foreach (var k in new[] { "algae", "pod", "jelly" })
            {
                var d = Def(k);
                Assert.That(d.steps.Length, Is.InRange(1, 2), k + ": one or two flat steps, never rings");
                Assert.That(d.rhythm, Is.Not.EqualTo("steady"), k + ": it breathes");
            }
            Assert.That(Def("algae").along.Length, Is.GreaterThanOrEqualTo(2), "the stalk is cut into bands");
            Assert.That(Def("jelly").inner.Length, Is.InRange(1, 2), "the bell is lit from inside");
        }

        [Test]
        public void AlgaLight_LivesInTheStalk_NotADisc()
        {
            var def = Def("algae");
            var b = AlgaLight(def, out _).bounds;
            Assert.That(b.size.y, Is.GreaterThan(2f), "as long as the strand");
            Assert.That(b.size.x, Is.LessThan(b.size.y * 0.35f), "a stalk of light, not a disc round the tuft");
            Assert.That(b.max.y, Is.LessThanOrEqualTo(0.05f), "it hangs from where the strand hangs");
        }

        [Test]
        public void AlgaLight_IsBrightestAtTheTips()
        {
            var def = Def("algae");
            var m = AlgaLight(def, out var line);
            var v = new List<Vector3>(); m.GetVertices(v);
            var g = new List<Vector4>(); m.GetUVs(1, g);
            float top = line[0].y, tip = line[line.Count - 1].y;
            float nearTop = 0f, nearTip = 0f;
            for (int i = 0; i < v.Count; i++)
            {
                if (v[i].y > top - 0.3f) nearTop = Mathf.Max(nearTop, g[i].x);
                if (v[i].y < tip + 0.3f) nearTip = Mathf.Max(nearTip, g[i].x);
            }
            Assert.That(nearTip, Is.GreaterThan(nearTop * 1.5f), "the tips glow most");
        }

        [Test]
        public void AlgaLight_DipRunsDownTheStalk()
        {
            var def = Def("algae");
            Assert.That(def.ripple, Is.GreaterThan(0f));
            var uv = new List<Vector2>(); AlgaLight(def, out _).GetUVs(0, uv);
            var phases = new HashSet<float>(); var periods = new HashSet<float>();
            foreach (var u in uv) { phases.Add(Mathf.Round(u.y * 1000f)); periods.Add(u.x); }
            Assert.That(periods.Count, Is.EqualTo(1), "one alga, one period");
            Assert.That(phases.Count, Is.EqualTo(def.along.Length), "each band a step behind the one above");
        }

        [Test]
        public void JellyGlow_IsTheBellsShape_NotACircle()
        {
            var def = Def("jelly");
            var bell = ProcMesh.SmoothRock(12, new Vector3(0.8f, 0.8f * 0.55f * 2f, 0.64f), 1f, 0);
            var o = EmitterLight.Silhouette(EmitterLight.FrontPoints(bell, Matrix4x4.identity), out var c);
            var a = EmitterLight.Around(o, c);
            Assert.That(EmitterLight.Roundness(a, Vector2.zero), Is.LessThan(0.75f), "a dome, flat underneath");
            var glow = EmitterLight.Glow(a, Vector2.zero, def, Vector2.one, 0.8f);
            Assert.That(glow.vertexCount, Is.EqualTo(def.steps.Length * (EmitterLight.Sectors + 1)), "one fan per flat step");
            var b = glow.bounds;
            Assert.That(b.size.x, Is.GreaterThan(b.size.y * 1.15f), "wider than tall, like the bell");
            var g = EmitterLight.Grow(a, Vector2.zero, def.steps[def.steps.Length - 1] * 0.8f);
            Assert.That(EmitterLight.Roundness(g, Vector2.zero), Is.LessThan(0.85f), "grown, still its shape");
            var inner = EmitterLight.Inner(a, Vector2.zero, def, Vector2.one, 0.08f).bounds;
            Assert.That(inner.size.x, Is.LessThan(bell.bounds.size.x * 0.85f), "the inner light sits inside the bell");
        }

        [Test]
        public void EachJellyAlgaAndPod_HasItsOwnRhythm()
        {
            foreach (var k in new[] { "algae", "pod", "jelly" })
            {
                var def = Def(k);
                var seen = new List<Vector2>();
                for (int i = 0; i < 8; i++)
                {
                    var r = EmitterLight.Rhythm(new Vector3(3f + i * 7.3f, 4f + (i % 3) * 1.1f, 2.6f + (i % 2) * 2f), def);
                    Assert.That(r.x, Is.InRange(def.period * (1f - def.periodSpread) - 1e-4f, def.period * (1f + def.periodSpread) + 1e-4f), k);
                    foreach (var s in seen)
                        Assert.That(Mathf.Abs(s.x - r.x) > 0.01f || Mathf.Abs(s.y - r.y) > 0.05f, Is.True, $"{k} {i} pulses with another");
                    seen.Add(r);
                }
            }
            Assert.That(Def("algae").period, Is.Not.EqualTo(Def("jelly").period).Within(0.1f), "an alga and a jelly breathe apart");
            Assert.That(Def("pod").period, Is.Not.EqualTo(Def("jelly").period).Within(0.1f));
        }
    }
}
