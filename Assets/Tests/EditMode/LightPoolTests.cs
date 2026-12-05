using System.IO;
using Nucleo.Rendering;
using Nucleo.World;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The camp's own warm light (LightPool, design/arte/luz-zonas.md "Luz local"): the friend's fire in G1 lifts
    /// the Grieta's exposure round the camp only, so the small things of the camp read while the zone stays dark.</summary>
    public sealed class LightPoolTests
    {
        static LightPoolDef CampLight()
        {
            var json = File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data", "campamento.json"));
            return JsonUtility.FromJson<CampView>(json).light;
        }

        [Test]
        public void CampLight_IsALocalPool_BrighterThanTheGrieta_ButNotTheWholeScreen()
        {
            var l = CampLight();
            Assert.That(l, Is.Not.Null, "campamento.json: no \"light\" block");
            Assert.That(l.Valid, Is.True, "camp light: radius needs two positive half-axes");
            var grieta = ZoneLight.Load().LightFor("grieta");
            Assert.That(l.exposure, Is.GreaterThan(grieta.exposure), "the fire must lift the Grieta's exposure");
            Assert.That(l.exposure, Is.InRange(0.3f, 1.2f), "exposure in the same range as a zone's");
            // local: the screen is ~26.7 m wide at the game's zoom; the pool is the camp, not the room. Since
            // campamento-grande the camp runs ~19 m (chalk slab on the west corner to the seed's bush), so the cap is
            // 22 m: still clearly under one screen, the rest of G1 keeps the Grieta's light
            Assert.That(l.radius[0] * 2f, Is.LessThan(22f), "pool wider than the camp: it would light the whole Grieta");
            Assert.That(l.edge, Is.InRange(0.05f, 1f));
            Assert.That(l.steps, Is.InRange(1f, 8f), "stepped rings, few: pixel art");
            Assert.That(l.colorK, Is.InRange(0f, 1f));
            Assert.That(l.rim, Is.InRange(0f, 1f));
            Assert.That(l.far, Is.InRange(0f, 1f));
            Assert.That(ColorUtility.TryParseHtmlString("#" + l.color, out _), Is.True, $"bad colour '{l.color}'");
        }

        [Test]
        public void MissingBlock_GivesNoPool()
        {
            var v = JsonUtility.FromJson<CampView>("{}");
            Assert.That(v.light == null || !v.light.Valid, Is.True, "a camp file without \"light\" must not light anything");
        }
    }
}
