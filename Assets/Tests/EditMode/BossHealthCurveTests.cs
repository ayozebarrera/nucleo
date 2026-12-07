using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>Roadmap 0j (2026-12-07): every boss has 100 health and a rising curve of bare punches to win, G11 ~55,
    /// B10 ~60, M3 ~60, F6 ~65, L8 ~60 (lowered by the developer, roadmap 0w), R9 ~75, N2 ~85 (design/combate/jefes-mecanicas.md, "Vida de los jefes"); with the
    /// Nudillos and Nudo de raíz a player could carry by then the fight never collapses.</summary>
    public sealed class BossHealthCurveTests
    {
        [System.Serializable] sealed class PunchOnly { public float punchDamage; }

        static float Punch(string file) =>
            JsonUtility.FromJson<PunchOnly>(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data", file))).punchDamage;

        static int Punches(float perPunch) => Mathf.CeilToInt(100f / perPunch);

        static readonly (string file, int target, int coresByThen)[] Curve =
        {
            ("guardian-grieta.json", 55, 0), ("guardian-bosque.json", 60, 1), ("ahogado.json", 70, 2), ("capataz.json", 65, 3),
            ("serpiente.json", 60, 4), ("centinela-jefe.json", 75, 4), ("sombra.json", 85, 4),
        };

        [Test]
        public void BarePunches_FollowTheCurve()
        {
            int prev = 0;
            foreach (var (file, target, _) in Curve)
            {
                int n = Punches(Punch(file));
                Assert.That(n, Is.InRange(target - 2, target + 2), file);
                // the exceptions, tuned by hand by the developer (2026-12-07): L8 lowered below F6 (roadmap 0w) and M3
                // raised above F6 (+10 punches, "fue muy fácil"); they are not counted in the rising order
                if (file == "serpiente.json" || file == "ahogado.json") continue;
                Assert.That(n, Is.GreaterThanOrEqualTo(prev), file + ": never fewer punches than the boss before");
                prev = n;
            }
        }

        [Test]
        public void WithTheUpgradesOfThatPoint_TheFightDoesNotCollapse()
        {
            var k = new KnuckleConfig();
            var shop = JsonUtility.FromJson<ShopHolder>(File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/tienda.json")));
            if (shop?.knuckles != null) k = shop.knuckles;
            foreach (var (file, _, cores) in Curve)
            {
                // every guardian core spent on Nudillos (capped), and Nudo de raíz (x1.5) from the Bosque on
                float pd = Punch(file);
                float nudo = file == "guardian-grieta.json" ? 1f : 1.5f;
                int n = Punches(GolemUpgrades.BossDamage(pd, Mathf.Min(cores, k.maxLevel), k) * nudo);
                Assert.That(n, Is.GreaterThanOrEqualTo(25), file + ": the upgrades help, they do not end the fight in a few punches");
                Assert.That(GolemUpgrades.BossDamage(pd, 0, k), Is.EqualTo(pd).Within(1e-5f), "no levels: the bare punch");
            }
        }

        [System.Serializable] sealed class ShopHolder { public KnuckleConfig knuckles; }
    }
}
