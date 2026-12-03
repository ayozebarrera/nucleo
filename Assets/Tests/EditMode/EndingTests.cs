using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests.EditMode
{
    /// <summary>The ending (design/narrativa/final.md): what starts it, the save mark, the flow's transition table, the
    /// credits roll's timing, the localisation of story data and the data files themselves.</summary>
    public sealed class EndingTests
    {
        const string ScenePath = "Assets/Nucleo/Data/final-escena.json";
        const string CreditsPath = "Assets/Nucleo/Data/creditos.json";
        const string ArtCredits = "Assets/Art/CREDITS.md";

        static Dictionary<string, string> Table(string lang) =>
            LocTable.ParseFlatJson(File.ReadAllText($"Assets/Nucleo/Data/Resources/loc/{lang}.json"));

        // ------------------------------------------------------------------ rules
        [Test]
        public void Starts_OnlyWhenTheFinalKeyIsGiven()
        {
            Assert.IsTrue(EndingRules.Starts(new[] { "MEMORIA_1", "FINAL" }));
            Assert.IsFalse(EndingRules.Starts(new[] { "MEMORIA_1" }));
            Assert.IsFalse(EndingRules.Starts(null));
        }

        [Test]
        public void MarkCompleted_SetsTheFlagAndKey_AndIsIdempotent()
        {
            var s = new GameState();
            Assert.IsFalse(EndingRules.Completed(s));
            EndingRules.MarkCompleted(s);
            EndingRules.MarkCompleted(s);
            Assert.IsTrue(EndingRules.Completed(s));
            Assert.IsTrue(s.Has(EndingRules.FinalKey));
            Assert.AreEqual(1, s.flags.Count(f => f == EndingRules.CompletedFlag));
            Assert.AreEqual(1, s.keys.Count(k => k == EndingRules.FinalKey));
        }

        [Test]
        public void Completed_SurvivesTheSaveRoundTrip()
        {
            var s = new GameState();
            EndingRules.MarkCompleted(s);
            Assert.IsTrue(EndingRules.Completed(GameState.FromJson(s.ToJson())));
        }

        // ------------------------------------------------------------------ flow
        [Test]
        public void Flow_GoesSceneThenCreditsThenDone()
        {
            var f = new EndingFlow();
            Assert.AreEqual(EndingPhase.Scene, f.Phase);
            Assert.IsTrue(f.Fire(EndingEvent.SceneEnded));
            Assert.AreEqual(EndingPhase.Credits, f.Phase);
            Assert.IsTrue(f.Fire(EndingEvent.CreditsEnded));
            Assert.AreEqual(EndingPhase.Done, f.Phase);
        }

        [Test]
        public void Flow_SkippingTheCredits_EndsIt()
        {
            var f = new EndingFlow(EndingPhase.Credits);
            Assert.IsTrue(f.Fire(EndingEvent.CreditsSkipped));
            Assert.AreEqual(EndingPhase.Done, f.Phase);
        }

        [Test]
        public void Flow_IgnoresEventsThatDoNotBelongToThePhase()
        {
            var f = new EndingFlow();
            Assert.IsFalse(f.Fire(EndingEvent.CreditsEnded));
            Assert.IsFalse(f.Fire(EndingEvent.CreditsSkipped));
            Assert.AreEqual(EndingPhase.Scene, f.Phase);
            f.Fire(EndingEvent.SceneEnded);
            Assert.IsFalse(f.Fire(EndingEvent.SceneEnded));
            f.Fire(EndingEvent.CreditsEnded);
            Assert.IsFalse(f.Fire(EndingEvent.SceneEnded));
            Assert.AreEqual(EndingPhase.Done, f.Phase);
        }

        // ------------------------------------------------------------------ credits roll
        static CreditsData Roll3() => new()
        {
            speed = 20f, startDelay = 1f, endHold = 4f, fadeOut = 2f,
            lines = new[] { new CreditLine { kind = "heading", text = "A" }, new CreditLine { kind = "gap" }, new CreditLine { kind = "name", text = "B" } },
        };

        [Test]
        public void Layout_StacksLinesByKind()
        {
            var tops = Roll3().Layout(out float total);
            Assert.AreEqual(new[] { 0f, CreditsData.Height("heading"), CreditsData.Height("heading") + CreditsData.Height("gap") }, tops);
            Assert.AreEqual(CreditsData.Height("heading") + CreditsData.Height("gap") + CreditsData.Height("name"), total, 1e-4f);
        }

        [Test]
        public void Roll_EntersFromTheBottom_AndStopsWithTheLastLineAtTheCentre()
        {
            var r = new CreditsRoll(Roll3(), 360f);
            float lastTop = r.Tops[2];
            Assert.AreEqual(360f, r.FirstLineY(0f), 1e-4f);
            Assert.AreEqual(360f, r.FirstLineY(1f), 1e-4f);         // the start delay
            Assert.AreEqual(340f, r.FirstLineY(2f), 1e-4f);         // 20 px/s
            Assert.AreEqual((180f + lastTop) / 20f, r.ScrollSeconds, 1e-4f);
            float end = 1f + r.ScrollSeconds;
            Assert.AreEqual(180f, r.FirstLineY(end) + lastTop, 1e-3f);
            Assert.AreEqual(180f, r.FirstLineY(end + 3f) + lastTop, 1e-3f); // holds
            Assert.AreEqual(1f + r.ScrollSeconds + 4f + 2f, r.Duration, 1e-4f);
        }

        [Test]
        public void Roll_FadesToBlackAtTheEnd()
        {
            var r = new CreditsRoll(Roll3(), 360f);
            Assert.AreEqual(0f, r.Black(0f));
            Assert.AreEqual(0f, r.Black(r.Duration - 2f), 1e-4f);
            Assert.AreEqual(0.5f, r.Black(r.Duration - 1f), 1e-4f);
            Assert.AreEqual(1f, r.Black(r.Duration));
            Assert.IsFalse(r.Ended(r.Duration - 0.01f));
            Assert.IsTrue(r.Ended(r.Duration));
        }

        // ------------------------------------------------------------------ localisation of story data
        [Test]
        public void Localize_ReplacesLocKeysOfLinesSpeakerAndCredits_AndLeavesPlainText()
        {
            var lookup = new Dictionary<string, string> { ["a"] = "Hola", ["who"] = "Tu amigo", ["h"] = "Música" };
            var s = new StoryScript
            {
                speaker = "loc:who",
                shots = new[] { new StoryShot { cues = new[] { new StoryCue { who = "line", text = "loc:a" }, new StoryCue { who = "sound", text = "loc:a" }, new StoryCue { who = "line", text = "Tal cual." } } } },
            };
            StoryText.Localize(s, k => lookup[k]);
            Assert.AreEqual("Tu amigo", s.speaker);
            Assert.AreEqual("Hola", s.shots[0].cues[0].text);
            Assert.AreEqual("loc:a", s.shots[0].cues[1].text); // clip names are never looked up
            Assert.AreEqual("Tal cual.", s.shots[0].cues[2].text);
            var d = new CreditsData { lines = new[] { new CreditLine { kind = "heading", text = "loc:h" }, new CreditLine { text = "Kenney (CC0)." } } };
            StoryText.Localize(d, k => lookup[k]);
            Assert.AreEqual("Música", d.lines[0].text);
            Assert.AreEqual("Kenney (CC0).", d.lines[1].text);
        }

        // ------------------------------------------------------------------ the data files
        [Test]
        public void EndingScript_IsValid_InEveryLanguage_AndEndsOnBlack()
        {
            foreach (var lang in new[] { "es", "en" })
            {
                var t = Table(lang);
                var script = StoryText.Localize(StoryScript.FromJson(File.ReadAllText(ScenePath)), k => t.TryGetValue(k, out var v) ? v : "MISSING:" + k);
                var tl = new StoryTimeline(script);
                CollectionAssert.IsEmpty(tl.Validate(), lang);
                Assert.IsFalse(script.speaker.StartsWith("MISSING"), lang);
                foreach (var c in script.shots.SelectMany(x => x.cues).Where(c => c.who == "line"))
                    Assert.IsFalse(c.text.StartsWith("MISSING") || c.text.StartsWith(StoryText.Prefix), $"{lang}: {c.text}");
                Assert.AreEqual(1f, tl.Black(tl.Total - 0.01f), 1e-4f, "the scene ends on black, before the credits");
            }
        }

        [Test]
        public void EndingScript_StartsInTheCore_AndPurifiesIt()
        {
            var script = StoryScript.FromJson(File.ReadAllText(ScenePath));
            Assert.AreEqual("N3", script.shots[0].room);
            Assert.AreEqual("ending_theme", script.music);
            var n3 = script.shots.Where(s => s.room == "N3").SelectMany(s => s.cues).ToList();
            Assert.IsTrue(n3.Any(c => c.who == "giant" && c.what == "rest"), "the golem curls into the altar");
            Assert.IsTrue(n3.Any(c => c.who == "room" && c.what == "wave"), "the purification wave");
            Assert.IsTrue(script.shots.Any(s => s.room == "N3" && s.camera.push < 0f), "the camera pulls back");
        }

        [Test]
        public void EndingLines_AreShort_AsTheFriendSpeaks()
        {
            foreach (var lang in new[] { "es", "en" })
                foreach (var kv in Table(lang).Where(kv => kv.Key.StartsWith("final.line.")))
                    Assert.LessOrEqual(kv.Value.Split(' ').Length, 10, $"{lang} {kv.Key}");
        }

        [Test]
        public void Credits_CarryEverySentenceOfTheArtCredits()
        {
            var md = File.ReadAllText(ArtCredits);
            var m = Regex.Match(md, @"Texto para los créditos del juego:\s*\*(.+?)\*", RegexOptions.Singleline);
            Assert.IsTrue(m.Success, "CREDITS.md has its credits paragraph");
            string para = Regex.Replace(m.Groups[1].Value, @"\s+", " ");
            var data = CreditsData.FromJson(File.ReadAllText(CreditsPath));
            string all = string.Join(" ", data.lines.Select(l => l.text));
            foreach (var author in new[] { "Darwin Yamamoto", "Kenney", "Quaternius", "Kay Lousberg", "patch-gg" })
            {
                Assert.IsTrue(para.Contains(author), author + " in CREDITS.md");
                Assert.IsTrue(all.Contains(author), author + " in creditos.json (re-run tools/design/creditos.py)");
            }
            Assert.AreEqual("title", data.lines[0].kind);
        }

        [Test]
        public void Credits_LocKeysExistInEveryLanguage()
        {
            var data = CreditsData.FromJson(File.ReadAllText(CreditsPath));
            foreach (var lang in new[] { "es", "en" })
            {
                var t = Table(lang);
                foreach (var l in data.lines.Where(l => l.text.StartsWith(StoryText.Prefix)))
                    Assert.IsTrue(t.ContainsKey(l.text.Substring(StoryText.Prefix.Length)), $"{lang}: {l.text}");
                Assert.IsTrue(t.ContainsKey("ui.story.hold_skip") && t.ContainsKey("ui.title.completed"), lang);
            }
        }

        [Test]
        public void EndingTexts_UseOnlyLettersOfThePixelFont()
        {
            var texts = new List<string>();
            foreach (var lang in new[] { "es", "en" })
                texts.AddRange(Table(lang).Where(kv => kv.Key.StartsWith("final.") || kv.Key == "ui.story.hold_skip" || kv.Key == "ui.title.completed").Select(kv => kv.Value));
            texts.AddRange(CreditsData.FromJson(File.ReadAllText(CreditsPath)).lines.Select(l => l.text));
            foreach (var s in texts.Select(x => Regex.Replace(x, @"\{\d+\}", "")))
                foreach (char c in s)
                    Assert.IsTrue(c == ' ' || Nucleo.World.PixelUi.HasGlyph(c), $"'{c}' in \"{s}\"");
        }
    }
}
