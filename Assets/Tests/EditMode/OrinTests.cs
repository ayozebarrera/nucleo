using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The friend's name (design/narrativa/campamento-y-peticiones.md, "Orin y Musgo"): no name over his lines
    /// until he introduces himself at the camp, on a return to G1 after "hola"; "Orin" from then on, saved with the game.</summary>
    public sealed class OrinTests
    {
        static string Data(string rel) => File.ReadAllText(Path.Combine(Application.dataPath, "Nucleo/Data", rel));
        static DialogueDef Friend() => JsonUtility.FromJson<DialogueDef>(Data("Dialogue/amigo.json"));
        static Dictionary<string, string> Table(string lang) => LocTable.ParseFlatJson(Data("Resources/loc/" + lang + ".json"));

        /// <summary>Talks once and records it, like the game does when a conversation ends.</summary>
        static DialogueEntry Talk(DialogueDef d, GameState s, ref int paced)
        {
            var e = d.Pick(s, paced);
            if (e == null) return null;
            DialogueDef.Said(e, s);
            if (e.paced) paced++;
            return e;
        }

        /// <summary>A fresh game after the prologue, the golem in G1 for the first time.</summary>
        static GameState FirstVisit()
        {
            var s = new GameState();
            Orin.OnRoomEntered(s, "G1");
            return s;
        }

        [Test]
        public void Label_BeforeTheIntroduction_IsEmpty_AfterIt_IsOrin()
        {
            var s = new GameState();
            Assert.That(Orin.Label(s, "Orin"), Is.Empty);
            s.SetFlag(Orin.IntroducedFlag);
            Assert.That(Orin.Label(s, "Orin"), Is.EqualTo("Orin"));
        }

        [Test]
        public void FirstVisit_SaysHola_ButNeverTheIntroduction()
        {
            var d = Friend(); var s = FirstVisit(); int paced = 0;
            var ids = new List<string>();
            for (int i = 0; i < 10; i++) ids.Add(Talk(d, s, ref paced)?.id);
            Assert.That(ids[0], Is.EqualTo("hola"));
            Assert.That(ids, Has.No.Member(Orin.IntroEntry));
            Assert.That(Orin.Introduced(s), Is.False);
        }

        [Test]
        public void ReturnToG1AfterHola_IntroducesHimselfFirst_Once_ThenTheLabelIsOrin()
        {
            var d = Friend(); var s = FirstVisit(); int paced = 0;
            Talk(d, s, ref paced); // hola
            Camp.OnRoomEntered(s, "G2"); Orin.OnRoomEntered(s, "G2"); // out of the camp
            Assert.That(s.Flag(Orin.BackFlag), Is.False, "leaving is not a return");
            Orin.OnRoomEntered(s, "G1"); paced = 0; // back: a new visit
            var e = Talk(d, s, ref paced);
            Assert.That(e.id, Is.EqualTo(Orin.IntroEntry));
            Assert.That(e.lines.Length, Is.EqualTo(3));
            StringAssert.Contains("Orin", e.lines[0]);
            StringAssert.Contains("Musgo", e.lines[2]);
            Assert.That(Orin.Introduced(s), Is.True);
            for (int visit = 0; visit < 3; visit++)
            {
                Orin.OnRoomEntered(s, "G1"); paced = 0;
                for (int i = 0; i < 10; i++) Assert.That(Talk(d, s, ref paced)?.id, Is.Not.EqualTo(Orin.IntroEntry), "once only");
            }
        }

        [Test]
        public void HolaOnALaterVisit_TheIntroductionWaitsForTheNextReturn()
        {
            var d = Friend(); var s = new GameState(); int paced = 0;
            Orin.OnRoomEntered(s, "G1"); // first visit: the golem leaves without talking
            Orin.OnRoomEntered(s, "G1"); // second visit: hola
            Assert.That(Talk(d, s, ref paced).id, Is.EqualTo("hola"));
            for (int i = 0; i < 10; i++) Assert.That(Talk(d, s, ref paced)?.id, Is.Not.EqualTo(Orin.IntroEntry));
            Orin.OnRoomEntered(s, "G1"); paced = 0;
            Assert.That(Talk(d, s, ref paced).id, Is.EqualTo(Orin.IntroEntry));
        }

        [Test]
        public void Introduction_SurvivesSaveAndLoad()
        {
            var d = Friend(); var s = FirstVisit(); int paced = 0;
            Talk(d, s, ref paced); Orin.OnRoomEntered(s, "G1"); paced = 0; Talk(d, s, ref paced);
            var loaded = GameState.FromJson(s.ToJson());
            Assert.That(Orin.Introduced(loaded), Is.True);
            Assert.That(d.Pick(loaded)?.id, Is.Not.EqualTo(Orin.IntroEntry));
        }

        [Test]
        public void Localize_KeepsTheFlagTheEntrySets()
        {
            var e = new DialogueEntry { id = "x", setFlag = Orin.IntroducedFlag, lines = new[] { "a" } };
            var l = DataText.Localize(e, "amigo", (k, fb) => fb);
            var s = new GameState();
            DialogueDef.Said(l, s);
            Assert.That(Orin.Introduced(s), Is.True);
        }

        [Test]
        public void Introduction_HasEnglishLines()
        {
            var en = Table("en");
            StringAssert.Contains("Orin", en[DataText.LineKey("amigo", Orin.IntroEntry, 0)]);
            StringAssert.Contains("Moss", en[DataText.LineKey("amigo", Orin.IntroEntry, 2)]);
        }

        [Test]
        public void TheNameMusgo_OnlyInLinesAfterTheIntroduction()
        {
            // lines that can play before he gives his name must not use it
            foreach (var e in Friend().entries)
            {
                if (e.id == Orin.IntroEntry) continue;
                bool early = e.id == "hola" || e.id == "pista-altar" || e.id == "pide-piedra" || e.id == "inscripcion" || e.id == "defecto";
                foreach (var line in e.lines)
                    if (early) StringAssert.DoesNotContain("Musgo", line, e.id);
            }
        }

        [Test]
        public void NoSpeakerIsStillTheFriend_Anywhere()
        {
            Assert.That(Friend().speaker, Is.EqualTo("Orin"));
            Assert.That(new StoryScript().speaker, Is.Empty);
            Assert.That(new StoryEdge().speaker, Is.Empty);
            foreach (var lang in new[] { "es", "en" })
                foreach (var kv in Table(lang))
                    if (kv.Key.EndsWith(".speaker") || kv.Key.Contains(".speaker."))
                    {
                        Assert.That(kv.Value, Is.Not.EqualTo("Tu amigo").And.Not.EqualTo("Your friend"), lang + ":" + kv.Key);
                    }
            Assert.That(Table("es")["final.speaker"], Is.EqualTo("Orin"));
            Assert.That(Table("en")["final.speaker"], Is.EqualTo("Orin"));
            Assert.That(Table("en")[DataText.SpeakerKey("amigo")], Is.EqualTo("Orin"));
            foreach (var f in new[] { "prologo-escena.json", "final-escena.json", "final-b-escena.json" })
            {
                var sc = StoryScript.FromJson(Data(f));
                Assert.That(sc.speaker, Is.Not.EqualTo("Tu amigo").And.Not.EqualTo("Your friend"), f);
                if (sc.edge != null) Assert.That(sc.edge.speaker, Is.Not.EqualTo("Tu amigo").And.Not.EqualTo("Your friend"), f);
            }
            Assert.That(Data("prologo-escena.json"), Does.Not.Contain("loc:prologue.speaker\""), "the prologue is before his name");
        }
    }
}
