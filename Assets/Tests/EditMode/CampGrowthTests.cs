using System;
using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The camp that evolves (design/narrativa/mundo-vivo.md part C): stages by completion, things by milestones,
    /// the chalk map, and the friend's 14 new lines (conditions, pacing, order, length, English), over the shipped data.</summary>
    public sealed class CampGrowthTests
    {
        static string Data(string rel) => File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data", rel));
        static CampConfig Cfg() => CampConfig.FromJson(Data("campamento.json"));
        static DialogueDef Friend() => JsonUtility.FromJson<DialogueDef>(Data("Dialogue/amigo.json"));
        static LivingWorldConfig Living() => LivingWorldConfig.FromJson(Data("Resources/mundo-vivo.json"));
        static GameState Camped() { var s = new GameState(); s.SetFlag(Camp.SetUpFlag); return s; }
        static CampExtraDef Extra(CampConfig c, string id) => Array.Find(c.extras, x => x.id == id);

        static readonly string[] NewIds =
        {
            "rastro-farol", "rastro-muneco", "rastro-cuerda", "rastro-cometa", "brizna-aguas", "brizna-hornos", "brizna-sima",
            "brizna-cornisa", "tras-guardiana", "etapa-mesa", "etapa-casa", "etapa-hogar", "etapa-sitio", "peticiones-todas",
        };

        [Test]
        public void Stages_SetAtTheirPercent_AndStay()
        {
            var c = Cfg(); var s = Camped();
            Assert.That(c.stages.Length, Is.EqualTo(4));
            Assert.That(CampGrowth.UpdateStages(s, 24, c.stages), Is.Empty);
            Assert.That(CampGrowth.UpdateStages(s, 25, c.stages), Is.EqualTo(new[] { "campamento:etapa:1" }));
            Assert.That(CampGrowth.UpdateStages(s, 80, c.stages), Is.EqualTo(new[] { "campamento:etapa:2", "campamento:etapa:3" }));
            Assert.That(CampGrowth.UpdateStages(s, 10, c.stages), Is.Empty, "never removed");
            Assert.That(s.Flag("campamento:etapa:3"), Is.True);
            Assert.That(CampGrowth.UpdateStages(s, 100, c.stages), Is.EqualTo(new[] { "campamento:etapa:4" }));
        }

        [Test]
        public void StageThings_ShowOnceTheFriendHasToldThem()
        {
            var c = Cfg(); var s = Camped();
            s.SetFlag("campamento:etapa:1");
            Assert.That(CampGrowth.Shows(s, Extra(c, "mesa")), Is.False, "appears when the conversation that tells it ends");
            s.SetFlag(Camp.SaidFlag("etapa-mesa"));
            Assert.That(CampGrowth.Shows(s, Extra(c, "mesa")), Is.True);
            s.SetFlag(Camp.SaidFlag("etapa-casa"));
            Assert.That(CampGrowth.Shows(s, Extra(c, "lona")), Is.True);
            Assert.That(CampGrowth.Shows(s, Extra(c, "flores")), Is.False, "the two flowers need the bush");
            s.SetFlag(Camp.SaidFlag("trae-agua"));
            Assert.That(CampGrowth.Shows(s, Extra(c, "flores")), Is.True);
            var e0 = new GameState(); e0.SetFlag(Camp.SaidFlag("etapa-mesa"));
            Assert.That(CampGrowth.Shows(e0, Extra(c, "mesa")), Is.False, "nothing before the camp is set up");
        }

        [Test]
        public void ZoneObjects_ComeWithTheirLines()
        {
            var c = Cfg();
            foreach (var (id, said) in new[] { ("cuenco", "brizna-aguas"), ("brasa", "brizna-hornos"), ("maceta", "brizna-sima"), ("pluma", "brizna-cornisa") })
            {
                var s = Camped();
                Assert.That(CampGrowth.Shows(s, Extra(c, id)), Is.False, id);
                s.SetFlag(Camp.SaidFlag(said));
                Assert.That(CampGrowth.Shows(s, Extra(c, id)), Is.True, id);
            }
        }

        [Test]
        public void EveryExtra_HasALook()
        {
            var view = JsonUtility.FromJson<Nucleo.World.CampView>(Data("campamento.json"));
            foreach (var x in Cfg().extras)
            {
                Assert.That(view.Look(x.look), Is.Not.Null, x.id);
                Assert.That(x.at.Length, Is.EqualTo(3), x.id);
                Assert.That(x.at[2], Is.GreaterThanOrEqualTo(0.2f), x.id + ": behind the golem's lane");
            }
        }

        [Test]
        public void ChalkMap_StartsAfterTheGuardian_ABandPerCuredZone_TheCoreAtTheFoot()
        {
            var c = Cfg(); var living = Living(); var s = Camped();
            Assert.That(CampGrowth.ChalkShown(s, c.chalk), Is.False);
            s.SetFlag("G11:boss");
            Assert.That(CampGrowth.ChalkShown(s, c.chalk), Is.False, "starts when he says tras-guardian");
            s.SetFlag(Camp.SaidFlag("tras-guardian"));
            Assert.That(CampGrowth.ChalkShown(s, c.chalk), Is.True);
            var bands = CampGrowth.ChalkBands(s, c.chalk, living);
            Assert.That(bands.Length, Is.EqualTo(8));
            Assert.That(bands[0], Is.Not.Null, "La Grieta's band");
            Assert.That(bands[1], Is.Null);
            s.SetFlag("B10:boss"); s.SetFlag("zona:K:curada");
            bands = CampGrowth.ChalkBands(s, c.chalk, living);
            Assert.That(bands[1], Is.Not.Null); Assert.That(bands[6], Is.Not.Null);
            Assert.That(Array.IndexOf(c.chalk.zones, "H"), Is.EqualTo(-1), "El Pozo has no band");
            Assert.That(CampGrowth.ChalkCore(s, c.chalk), Is.False);
            s.SetFlag("N2:boss"); s.SetFlag(Camp.SaidFlag("fin_cerca"));
            Assert.That(CampGrowth.ChalkCore(s, c.chalk), Is.True);
        }

        [Test]
        public void ChalkMap_OldSavePastTheGuardian_ShowsIt()
        {
            var c = Cfg(); var s = Camped();
            s.SetFlag("G11:boss"); s.Give("FUERZA");
            Assert.That(CampGrowth.ChalkShown(s, c.chalk), Is.True);
        }

        [Test]
        public void NewLines_AreOnce_Short_PacedAsTheDoc_AndInEnglish()
        {
            var d = Friend();
            var en = File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data/Resources/loc/en.json"));
            foreach (var id in NewIds)
            {
                var e = Array.Find(d.entries, x => x.id == id);
                Assert.That(e, Is.Not.Null, id);
                Assert.That(e.once, Is.True, id);
                Assert.That(e.paced, Is.EqualTo(!id.StartsWith("rastro-")), id + ": the trails do not count for the two per visit");
                Assert.That(e.lines.Length, Is.EqualTo(1), id);
                Assert.That(CampGrowth.Words(e.lines[0]), Is.LessThanOrEqualTo(10), id);
                Assert.That(en, Does.Contain($"\"dlg.amigo.{id}.0\""), id);
            }
        }

        [Test]
        public void NewLines_SitWhereTheDocSays()
        {
            var ids = new List<string>(Array.ConvertAll(Friend().entries, e => e.id));
            int At(string id) => ids.IndexOf(id);
            Assert.That(At("rastro-farol"), Is.EqualTo(At("trae-brujula") + 1));
            Assert.That(At("brizna-aguas"), Is.EqualTo(At("brizna-ruinas") + 1));
            Assert.That(At("tras-guardiana"), Is.EqualTo(At("brizna-cornisa") + 1));
            Assert.That(At("peticiones-todas"), Is.EqualTo(At("pide-piedra") - 1));
        }

        [Test]
        public void TrasBosque_IsTheLagosEcho()
        {
            var e = Array.Find(Friend().entries, x => x.id == "tras-bosque");
            Assert.That(e.needKeys, Is.EqualTo(new[] { "FUERZA" }), "same id and condition");
            Assert.That(e.lines, Is.EqualTo(new[] { "¿Lo oyes? Gotea agua clara del techo. Antes goteaba negra." }));
        }

        [Test]
        public void PeticionesTodas_NeedsTheFourDeliveries()
        {
            var d = Friend(); var s = Camped();
            var e = Array.Find(d.entries, x => x.id == "peticiones-todas");
            foreach (var r in new[] { "trae-piedra", "trae-semilla", "trae-agua" }) s.SetFlag(Camp.SaidFlag(r));
            Assert.That(CampGrowth.All(s, e.needKeys), Is.False);
            s.SetFlag(Camp.SaidFlag("trae-brujula"));
            Assert.That(CampGrowth.All(s, e.needKeys), Is.True);
        }

        [Test]
        public void CampData_StillValid()
        {
            Assert.That(Cfg().Validate(Friend()), Is.Empty);
        }
    }
}
