using Nucleo.VisualTest;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The Sima's giant mushroom (salas-flojas-6, <see cref="ProcMesh.Mushroom"/>): one piece of the asked height,
    /// a stem that reaches into the cap (it never floats over its stem), gills that face down, a few spots, four
    /// submeshes (cap, stem, gills, spots) and the same mushroom for the same seed.</summary>
    public class MushroomTests
    {
        static (float min, float max) RangeY(Mesh m, int sub)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            var v = m.vertices;
            foreach (int i in m.GetTriangles(sub)) { lo = Mathf.Min(lo, v[i].y); hi = Mathf.Max(hi, v[i].y); }
            return (lo, hi);
        }

        [Test]
        public void Mushroom_HasTheAskedHeight_FourParts_AndIsDeterministic()
        {
            const float h = 4f;
            for (int seed = 1; seed <= 12; seed++)
            {
                var m = ProcMesh.Mushroom(seed, h);
                Assert.That(m.subMeshCount, Is.EqualTo(4), "cap, stem, gills, spots");
                Assert.That(m.bounds.max.y, Is.EqualTo(h).Within(h * 0.15f), $"seed {seed}: the cap's crown at the asked height");
                Assert.That(m.bounds.min.y, Is.LessThan(0f), "the foot sunk a little into the band's hill");
                Assert.That(m.bounds.size.z, Is.LessThan(m.bounds.size.x), "shallow in z: it keeps its silhouette from the side");
                Assert.That(m.GetTriangles(3).Length, Is.GreaterThan(0), "spots on the cap");
            }
            Assert.That(ProcMesh.Mushroom(5, h).vertices, Is.EqualTo(ProcMesh.Mushroom(5, h).vertices), "same seed, same mushroom");
            Assert.That(ProcMesh.Mushroom(6, h).vertices, Is.Not.EqualTo(ProcMesh.Mushroom(5, h).vertices), "another seed, another mushroom");
        }

        [Test]
        public void Mushroom_StemReachesIntoTheCap_AndTheGillsFaceDown()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var m = ProcMesh.Mushroom(seed, 4f);
                var cap = RangeY(m, 0); var stem = RangeY(m, 1);
                Assert.That(stem.max, Is.GreaterThan(cap.min + 0.05f), $"seed {seed}: stem top {stem.max:F2} above the cap's rim {cap.min:F2}");
                var n = m.normals; var tri = m.GetTriangles(2);
                float down = 0f;
                foreach (int i in tri) down += n[i].y;
                Assert.That(down / tri.Length, Is.LessThan(-0.3f), $"seed {seed}: the gills look down");
            }
        }
    }
}
