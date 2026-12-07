using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests.EditMode
{
    /// <summary>The endings (design/narrativa/final.md, "Final con elección"): the choice and its flags, the migration of
    /// old saves, the altar's wake and 2 s hold, the flow's transition table, the credits roll's timing, the localisation
    /// of story data and the data files themselves (both endings' vignettes, their loc keys, the friend's last line).</summary>
    public sealed class EndingTests
    {
        const string ScenePath = "Assets/Nucleo/Data/final-escena.json";
        const string SceneBPath = "Assets/Nucleo/Data/final-b-escena.json";
        const string ChoicePath = "Assets/Nucleo/Data/Resources/final-eleccion.json";
        const string FriendPath = "Assets/Nucleo/Data/Dialogue/amigo.json";
        const string CreditsPath = "Assets/Nucleo/Data/creditos.json";
        const string ArtCredits = "Assets/Art/CREDITS.md";

        static Dictionary<string, string> Table(string lang) =>
            LocTable.ParseFlatJson(File.ReadAllText($"Assets/Nucleo/Data/Resources/loc/{lang}.json"));

        // ------------------------------------------------------------------ the choice and the save
        [Test]
        public void FinalAltar_IsTheOneThatGivesTheFinalKey()
        {
            Assert.IsTrue(EndingRules.IsFinalAltar(new[] { "MEMORIA_1", "FINAL" }));
            Assert.IsFalse(EndingRules.IsFinalAltar(new[] { "MEMORIA_1" }));
            Assert.IsFalse(EndingRules.IsFinalAltar(null));
        }

        [Test]
        public void Choose_SetsItsFlag_TheCompletedFlagAndTheKey_AndIsIdempotent()
        {
            foreach (var (c, flag, other) in new[] { (EndingChoice.Sacrifice, "fin:sacrificio", "fin:sobrevive"), (EndingChoice.Survive, "fin:sobrevive", "fin:sacrificio") })
            {
                var s = new GameState();
                Assert.IsFalse(EndingRules.Completed(s));
                EndingRules.Choose(s, c);
                EndingRules.Choose(s, c);
                Assert.IsTrue(s.Flag(flag), flag);
                Assert.IsFalse(s.Flag(other), other);
                Assert.IsTrue(EndingRules.Completed(s));
                Assert.IsTrue(EndingRules.Seen(s, c));
                Assert.IsTrue(s.Has(EndingRules.FinalKey));
                Assert.AreEqual(1, s.flags.Count(f => f == flag));
                Assert.AreEqual(1, s.flags.Count(f => f == EndingRules.CompletedFlag));
                Assert.AreEqual(1, s.keys.Count(k => k == EndingRules.FinalKey));
            }
        }

        [Test]
        public void Choose_None_ChangesNothing()
        {
            var s = new GameState();
            EndingRules.Choose(s, EndingChoice.None);
            Assert.IsFalse(EndingRules.Completed(s));
            Assert.IsEmpty(s.flags);
        }

        [Test]
        public void BothEndings_CanBeSeenInOneSave_AndSurviveTheSaveRoundTrip()
        {
            var s = new GameState();
            EndingRules.Choose(s, EndingChoice.Survive);
            EndingRules.Choose(s, EndingChoice.Sacrifice);
            var back = GameState.FromJson(s.ToJson());
            Assert.IsTrue(EndingRules.Seen(back, EndingChoice.Sacrifice));
            Assert.IsTrue(EndingRules.Seen(back, EndingChoice.Survive));
            Assert.IsTrue(EndingRules.Completed(back));
        }

        [Test]
        public void Migrate_AnOldSaveWithTheFinalKey_HasSeenA()
        {
            var s = new GameState();
            s.Give(EndingRules.FinalKey); // the one ending of before 2026-12-04
            Assert.IsTrue(EndingRules.Migrate(s));
            Assert.IsTrue(EndingRules.Seen(s, EndingChoice.Sacrifice));
            Assert.IsFalse(EndingRules.Seen(s, EndingChoice.Survive));
            Assert.IsTrue(EndingRules.Completed(s));
            Assert.IsFalse(EndingRules.Migrate(s), "once is enough");
        }

        [Test]
        public void Migrate_AnOldSaveMarkedCompleted_HasSeenA()
        {
            var s = new GameState();
            s.SetFlag(EndingRules.CompletedFlag);
            Assert.IsTrue(EndingRules.Migrate(s));
            Assert.IsTrue(EndingRules.Seen(s, EndingChoice.Sacrifice));
        }

        [Test]
        public void Migrate_LeavesNewSavesAndUnfinishedOnesAlone()
        {
            var fresh = new GameState();
            Assert.IsFalse(EndingRules.Migrate(fresh));
            Assert.IsFalse(EndingRules.Completed(fresh));
            var b = new GameState();
            EndingRules.Choose(b, EndingChoice.Survive);
            Assert.IsFalse(EndingRules.Migrate(b));
            Assert.IsFalse(EndingRules.Seen(b, EndingChoice.Sacrifice), "B seen is not A seen");
        }

        [Test]
        public void Parse_ReadsTheQaChoice()
        {
            Assert.AreEqual(EndingChoice.Sacrifice, EndingRules.Parse("a"));
            Assert.AreEqual(EndingChoice.Survive, EndingRules.Parse("B"));
            Assert.AreEqual(EndingChoice.Survive, EndingRules.Parse("sobrevive"));
            Assert.AreEqual(EndingChoice.None, EndingRules.Parse("credits"));
            Assert.AreEqual(EndingChoice.None, EndingRules.Parse(null));
        }

        // ------------------------------------------------------------------ the altar wakes; the choice screen
        static FinalChoiceConfig Cfg() => new() { wakeRadius = 3f, confirmSeconds = 1f, walkAwaySeconds = 0.7f, drainSeconds = 0.25f };

        static FinalChoiceInput At(float move = 0f, bool held = false, bool pressed = false, bool cancel = false, bool atAltar = true, float dt = 0.05f)
            => new() { dt = dt, atAltar = atAltar, move = move, interactHeld = held, interactPressed = pressed, cancel = cancel };

        /// <summary>Ticks <paramref name="seconds"/> with the same input; the last event that was not None.</summary>
        static FinalChoiceEvent Run(FinalChoiceMenu m, float seconds, FinalChoiceInput i)
        {
            var last = FinalChoiceEvent.None;
            for (float t = 0f; t < seconds - 1e-4f; t += i.dt)
            {
                var e = m.Tick(i);
                if (e != FinalChoiceEvent.None) last = e;
            }
            return last;
        }

        static FinalChoiceMenu Opened()
        {
            var m = new FinalChoiceMenu(Cfg());
            Assert.AreEqual(FinalChoiceEvent.Opened, m.Tick(At()));
            return m;
        }

        [Test]
        public void Altar_WakesOnceWithinItsRadius()
        {
            var a = new FinalAltar(Cfg());
            Assert.IsFalse(a.Near(3.5f));
            Assert.IsFalse(a.Awake);
            Assert.IsTrue(a.Near(3f), "at exactly 3 m");
            Assert.IsTrue(a.Awake);
            Assert.IsFalse(a.Near(1f), "once per visit");
            Assert.IsFalse(new FinalAltar(Cfg()).Awake, "a new visit starts asleep");
        }

        [Test]
        public void Choice_OpensAtTheAltar_WithSacrificeHighlighted()
        {
            var m = new FinalChoiceMenu(Cfg());
            Assert.AreEqual(FinalChoiceEvent.None, m.Tick(At(atAltar: false)), "away from the altar nothing shows");
            Assert.IsFalse(m.Open);
            Assert.AreEqual(FinalChoiceEvent.None, m.Tick(At(1f)), "still walking at the altar: it waits");
            Assert.AreEqual(FinalChoiceEvent.Opened, m.Tick(At()), "he stops there: it opens");
            Assert.IsTrue(m.Open);
            Assert.AreEqual(EndingChoice.Sacrifice, m.Selected);
            Assert.AreEqual(EndingChoice.None, m.Chosen);
        }

        [Test]
        public void Choice_LeftIsReturn_RightIsSacrifice_AsTheRoomLaysThemOut()
        {
            var m = Opened();
            Assert.AreEqual(FinalChoiceEvent.Moved, m.Tick(At(-1f)), "tap left: VOLVER (the door's side)");
            Assert.AreEqual(EndingChoice.Survive, m.Selected);
            Assert.AreEqual(FinalChoiceEvent.None, m.Tick(At()), "let go");
            Assert.AreEqual(FinalChoiceEvent.None, m.Tick(At(-1f)), "already there");
            m.Tick(At());
            Assert.AreEqual(FinalChoiceEvent.Moved, m.Tick(At(1f)), "tap right: SACRIFICIO (the altar's side)");
            Assert.AreEqual(EndingChoice.Sacrifice, m.Selected);
            Assert.AreEqual(-1, FinalChoiceMenu.Side(EndingChoice.Survive));
            Assert.AreEqual(1, FinalChoiceMenu.Side(EndingChoice.Sacrifice));
        }

        [Test]
        public void Choice_ConfirmsOnlyAfterHoldingInteractTheWholeSecond()
        {
            var m = Opened();
            m.Tick(At(-1f)); m.Tick(At());
            Assert.AreEqual(FinalChoiceEvent.None, Run(m, 0.9f, At(held: true)));
            Assert.AreEqual(EndingChoice.None, m.Chosen, "0.9 s is not enough");
            Assert.AreEqual(0.9f, m.Progress, 0.06f);
            Assert.AreEqual(FinalChoiceEvent.Confirmed, Run(m, 0.15f, At(held: true)));
            Assert.AreEqual(EndingChoice.Survive, m.Chosen, "the option highlighted is the one chosen");
            Assert.IsFalse(m.Open);
            Assert.AreEqual(FinalChoiceEvent.None, m.Tick(At(held: true)), "spent once chosen");
        }

        [Test]
        public void Choice_LettingGoDrainsTheFill_AndMovingResetsIt()
        {
            var m = Opened();
            Run(m, 0.6f, At(held: true));
            Assert.Greater(m.Progress, 0.5f);
            Run(m, 0.3f, At());
            Assert.AreEqual(0f, m.Progress, 1e-4f, "let go: the fill drains in 0.25 s");
            Run(m, 0.6f, At(held: true));
            m.Tick(At(-1f, held: true));
            Assert.AreEqual(0f, m.Progress, 0.06f, "a new option starts empty");
            Assert.AreEqual(EndingChoice.None, m.Chosen);
        }

        [Test]
        public void Choice_TheTapThatOpensItAgain_DoesNotStartTheFill()
        {
            var m = Opened();
            Assert.AreEqual(FinalChoiceEvent.Closed, m.Tick(At(cancel: true)));
            Assert.AreEqual(FinalChoiceEvent.None, Run(m, 0.5f, At()), "closed, it stays closed while he stands there");
            Assert.AreEqual(FinalChoiceEvent.Opened, m.Tick(At(held: true, pressed: true)), "interact at the altar opens it again");
            Assert.AreEqual(FinalChoiceEvent.None, Run(m, 2f, At(held: true)), "the same press, kept down, confirms nothing");
            Assert.AreEqual(EndingChoice.None, m.Chosen);
            m.Tick(At());
            Assert.AreEqual(FinalChoiceEvent.Confirmed, Run(m, 1.1f, At(held: true)));
        }

        [Test]
        public void Choice_BackOrWalkingAway_Closes_WithoutChoosing()
        {
            var m = Opened();
            Assert.AreEqual(FinalChoiceEvent.Closed, m.Tick(At(cancel: true)), "Esc / pad B");
            Assert.IsFalse(m.Open);
            m.Tick(At(atAltar: false));
            Assert.AreEqual(FinalChoiceEvent.Opened, m.Tick(At()), "coming back opens it");
            Assert.AreEqual(FinalChoiceEvent.Closed, Run(m, 1f, At(-1f)), "a direction held past the tap walks away");
            Assert.AreEqual(EndingChoice.None, m.Chosen);
            m.Tick(At(atAltar: false));
            m.Tick(At());
            Assert.AreEqual(FinalChoiceEvent.Closed, m.Tick(At(atAltar: false)), "leaving the altar closes it");
            Assert.AreEqual(EndingChoice.None, m.Chosen);
        }

        [Test]
        public void Choice_TheDoorChoosesNothing_OnlyTheScreenDoes()
        {
            // walking out of N3 (away from the altar, toward the door) with the altar awake never picks an ending
            var m = new FinalChoiceMenu(Cfg());
            Assert.AreEqual(FinalChoiceEvent.None, Run(m, 3f, At(-1f, held: true, pressed: true, atAltar: false)));
            Assert.AreEqual(EndingChoice.None, m.Chosen);
            Assert.IsFalse(m.Open);
        }

        [Test]
        public void Choice_HoldIsFrameRateIndependent()
        {
            var slow = Opened(); var fast = Opened();
            Run(slow, 0.5f, At(held: true, dt: 0.1f)); Run(fast, 0.5f, At(held: true, dt: 1f / 120f));
            Assert.AreEqual(slow.Progress, fast.Progress, 0.03f);
        }

        [Test]
        public void ChoiceConfig_MatchesTheDesign()
        {
            var c = FinalChoiceConfig.FromJson(File.ReadAllText(ChoicePath));
            CollectionAssert.IsEmpty(c.Validate());
            Assert.AreEqual(3f, c.wakeRadius, "the altar wakes at 3 m");
            Assert.AreEqual(1f, c.confirmSeconds, "hold interact 1 s to confirm");
            Assert.AreEqual(1.5f, c.gestureSeconds, "the playable gesture lasts 1.5 s");
            Assert.AreEqual(0.5f, c.barsSeconds, "the bars come in in 0.5 s");
            Assert.That(c.dim, Is.InRange(0.2f, 0.7f), "the room still seen behind the choice");
        }

        [Test]
        public void ChoosingAnEnding_SavesItsFlags_BeforeTheFirstVignette()
        {
            var m = Opened();
            Run(m, 1.1f, At(held: true));
            var s = new GameState();
            EndingRules.Choose(s, m.Chosen);
            Assert.IsTrue(s.Flag(EndingRules.SacrificeFlag));
            Assert.IsFalse(s.Flag(EndingRules.SurviveFlag));
            Assert.IsTrue(s.Has(EndingRules.FinalKey));
            var back = GameState.FromJson(s.ToJson());
            Assert.IsTrue(EndingRules.Seen(back, EndingChoice.Sacrifice), "survives the save");
        }

        [Test]
        public void NamelessRun_LinesWithTheGolemsName_UseTheirNamelessVariant()
        {
            foreach (var lang in new[] { "es", "en" })
            {
                var t = Table(lang);
                foreach (var path in new[] { ScenePath, SceneBPath })
                {
                    var sc = StoryText.Localize(StoryText.Anonymous(Script(path), t.ContainsKey), k => t[k]);
                    foreach (var c in sc.shots.SelectMany(x => x.cues).Where(c => c.who == "line"))
                        StringAssert.DoesNotContain(lang == "es" ? "Musgo" : "Moss", c.text, $"{lang} {path}");
                }
                foreach (var k in new[] { "final.a.free", "final.b.back", "final.choice.b.sub" })
                    Assert.IsTrue(t.ContainsKey(k + StoryText.AnonSuffix), $"{lang}: {k}.anon");
                StringAssert.DoesNotContain("Orin", t["final.choice.b.sub.anon"], lang);
            }
            // introduced: the lines keep the name
            var named = StoryText.Localize(Script(SceneBPath), k => Table("es")[k]);
            Assert.IsTrue(named.shots.SelectMany(x => x.cues).Any(c => c.who == "line" && c.text.Contains("Musgo")));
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
            var lookup = new Dictionary<string, string> { ["a"] = "Hola", ["who"] = "Orin", ["h"] = "Música" };
            var s = new StoryScript
            {
                speaker = "loc:who",
                shots = new[] { new StoryShot { cues = new[] { new StoryCue { who = "line", text = "loc:a" }, new StoryCue { who = "sound", text = "loc:a" }, new StoryCue { who = "line", text = "Tal cual." } } } },
            };
            StoryText.Localize(s, k => lookup[k]);
            Assert.AreEqual("Orin", s.speaker);
            Assert.AreEqual("Hola", s.shots[0].cues[0].text);
            Assert.AreEqual("loc:a", s.shots[0].cues[1].text); // clip names are never looked up
            Assert.AreEqual("Tal cual.", s.shots[0].cues[2].text);
            var d = new CreditsData { lines = new[] { new CreditLine { kind = "heading", text = "loc:h" }, new CreditLine { text = "Kenney (CC0)." } } };
            StoryText.Localize(d, k => lookup[k]);
            Assert.AreEqual("Música", d.lines[0].text);
            Assert.AreEqual("Kenney (CC0).", d.lines[1].text);
        }

        // ------------------------------------------------------------------ the data files
        static StoryScript Script(string path) => StoryScript.FromJson(File.ReadAllText(path));

        static IEnumerable<StoryShot> Vignettes(StoryScript s) => s.shots.Where(x => x.hold);

        [Test]
        public void EndingScripts_AreValid_InEveryLanguage_AndEndOnBlack()
        {
            foreach (var path in new[] { ScenePath, SceneBPath })
                foreach (var lang in new[] { "es", "en" })
                {
                    var t = Table(lang);
                    var script = StoryText.Localize(Script(path), k => t.TryGetValue(k, out var v) ? v : "MISSING:" + k);
                    var tl = new StoryTimeline(script);
                    CollectionAssert.IsEmpty(tl.Validate(), $"{path} {lang}");
                    Assert.IsFalse(script.speaker.StartsWith("MISSING"), lang);
                    foreach (var c in script.shots.SelectMany(x => x.cues).Where(c => c.who == "line"))
                        Assert.IsFalse(c.text.StartsWith("MISSING") || c.text.StartsWith(StoryText.Prefix), $"{path} {lang}: {c.text}");
                    Assert.AreEqual(1f, tl.Black(0f), 1e-4f, "it opens on black, the bars already in");
                    Assert.AreEqual(1f, tl.Black(tl.Total - 0.01f), 1e-4f, "it ends on black, before the credits");
                }
        }

        [Test]
        public void EndingA_IsTenVignettes_FromTheCoreToTheFriendInG1()
        {
            var s = Script(ScenePath);
            Assert.AreEqual("ending_theme", s.music);
            var ids = s.shots.Where(x => x.id.Length > 1 && char.IsDigit(x.id[1]) && (x.id.Length == 2 || x.id[2] == '-')).Select(x => x.id.Substring(0, 2)).ToArray();
            CollectionAssert.AreEqual(Enumerable.Range(0, 10).Select(i => "A" + i).ToArray(), ids, "A0..A9 in order");
            CollectionAssert.AreEqual(new[] { "N3", "N3", "G1", "G1", "P2", "G1", "G1", "G1" }, Vignettes(s).Select(v => v.room).ToArray());
            var n3 = s.shots.Where(x => x.room == "N3").ToList();
            Assert.IsTrue(n3[0].actors.Any(a => a.who == "giant" && a.pose == "kneel"), "A1: the golem kneeling, his chest to the altar");
            Assert.IsTrue(n3[0].cues.Any(c => c.who == "giant" && c.what == "core" && c.text == "fffbe3"), "A1: his core goes from amber to white");
            Assert.IsTrue(n3.SelectMany(x => x.cues).Any(c => c.who == "room" && c.what == "wave"), "A2: the purification wave");
            CollectionAssert.AreEqual(new[] { "final.line.1", "final.line.2", "final.a.free", "final.chose", "final.a.end" }, LineKeys(s));
        }

        [Test]
        public void EndingB_IsEightVignettes_TheDoorG1AndTheGreyVillage()
        {
            var s = Script(SceneBPath);
            Assert.AreEqual("ending_theme_gris", s.music);
            var ids = s.shots.Where(x => x.id.Length > 1 && char.IsDigit(x.id[1]) && (x.id.Length == 2 || x.id[2] == '-')).Select(x => x.id.Substring(0, 2)).ToArray();
            CollectionAssert.AreEqual(Enumerable.Range(0, 8).Select(i => "B" + i).ToArray(), ids, "B0..B7 in order");
            CollectionAssert.AreEqual(new[] { "N3", "G1", "G1", "P2", "G1", "G1" }, Vignettes(s).Select(v => v.room).ToArray());
            var b1 = Vignettes(s).First();
            Assert.IsTrue(b1.cues.Any(c => c.who == "altar" && c.what == "fade"), "B1: the altar goes out behind him");
            Assert.IsTrue(b1.cues.Any(c => c.who == "sound" && c.text == "altar_fade"));
            Assert.IsTrue(s.shots.Where(x => x.room == "P2").SelectMany(x => x.cues).Any(c => c.who == "room" && c.what == "lamps-out"), "B4: the lanterns go out");
            var b4 = s.shots.Where(x => x.room == "P2").SelectMany(x => x.cues).ToList();
            Assert.IsTrue(b4.Any(c => c.who == "room" && c.what == "grey" && c.value >= 0.8f), "B4: the village drained to grey");
            Assert.IsTrue(b4.Any(c => c.who == "room" && c.what == "roots-climb"), "B4: grey roots up the houses");
            CollectionAssert.AreEqual(new[] { "final.b.back", "final.b.see", "final.b.respect", "final.b.place" }, LineKeys(s));
        }

        /// <summary>The one vignette line allowed past 10 words (B6, the developer's words).</summary>
        const string LongLineKey = "final.b.place";

        static string[] LineKeys(StoryScript s) => s.shots.SelectMany(x => x.cues).Where(c => c.who == "line").Select(c => c.text.Substring(StoryText.Prefix.Length)).ToArray();

        [Test]
        public void Endings_KeepTheFriendInG1_TheVillageWithoutHim_AndTheVignettesAreAlive()
        {
            foreach (var path in new[] { ScenePath, SceneBPath })
            {
                var s = Script(path);
                Assert.IsNotNull(s.letterbox, path); Assert.AreEqual(40f, s.letterbox.px, path);
                Assert.AreEqual(0.8f, s.textDelay, 1e-4f, path);
                foreach (var v in s.shots)
                {
                    Assert.AreNotEqual("P3", v.room, $"{path} {v.id}: P3 is not in the endings");
                    if (v.actors.Any(a => a.who == "friend")) Assert.AreEqual("G1", v.room, $"{path} {v.id}: the friend stays in G1");
                    if (v.room == "P2") Assert.IsEmpty(v.actors, $"{path} {v.id}: the village without him");
                    if (v.cues.Any(c => c.who == "line")) Assert.AreEqual("G1", v.room, $"{path} {v.id}: he speaks only where he is");
                    Assert.IsFalse(v.cues.Any(c => c.who == "giant" && (c.what == "hide" || c.what == "show")), $"{path} {v.id}: nobody pops in or out");
                    if (!string.IsNullOrEmpty(v.room)) Assert.IsTrue(v.hold, $"{path} {v.id}: a held vignette");
                    // alive (final.md 2026-12-07): every vignette with Orin gives him a gesture or a walk, every one with
                    // Musgo but no Orin moves him, his pose or his core
                    if (v.actors.Any(a => a.who == "friend"))
                        Assert.IsTrue(v.cues.Any(c => c.who == "friend" && (c.what == "play" || c.what == "walk" || c.what == "reach")), $"{path} {v.id}: Orin moves");
                    else if (v.actors.Any(a => a.who == "giant"))
                        Assert.IsTrue(v.cues.Any(c => c.who == "giant" || c.who == "altar"), $"{path} {v.id}: Musgo or the altar moves");
                }
            }
        }

        [Test]
        public void EndingLines_AreShort_AsTheFriendSpeaks()
        {
            var keys = LineKeys(Script(ScenePath)).Concat(LineKeys(Script(SceneBPath))).Distinct().ToList();
            foreach (var lang in new[] { "es", "en" })
            {
                var t = Table(lang);
                foreach (var k in keys)
                {
                    // Documented exception: B6 is the developer's own line, kept literal (11 words es, 16 en;
                    // propuesta de textos 2026-12-07, "Elección final" § 4). Every other vignette line stays <= 10.
                    int limit = k == LongLineKey ? (lang == "es" ? 11 : 16) : 10;
                    Assert.LessOrEqual(t[k].Split(' ').Length, limit, $"{lang} {k}");
                }
            }
            // fin_cerca is camp dialogue, not a vignette line: no word limit (the developer's literal line, 12 words).
        }

        [Test]
        public void EndingLocKeys_AreAllUsed_TheOldOnesAreGone()
        {
            var used = new HashSet<string>(LineKeys(Script(ScenePath)).Concat(LineKeys(Script(SceneBPath))));
            foreach (var lang in new[] { "es", "en" })
                foreach (var k in Table(lang).Keys.Where(k => k.StartsWith("final.") && !k.StartsWith("final.credits.") && !k.StartsWith("final.choice.") && k != "final.speaker" && !k.EndsWith(StoryText.AnonSuffix)))
                    Assert.IsTrue(used.Contains(k), $"{lang}: {k} is not used by either ending");
            foreach (int i in new[] { 3, 4, 5, 6 }) Assert.IsFalse(Table("es").ContainsKey("final.line." + i));
        }

        [Test]
        public void FriendsLastLine_AfterTheShadow_UntilAnEnding()
        {
            var d = UnityEngine.JsonUtility.FromJson<DialogueDef>(File.ReadAllText(FriendPath));
            var s = new GameState();
            s.SetFlag("dlg:hola");
            Assert.AreNotEqual("fin_cerca", d.Pick(s)?.id, "not before N2's boss falls");
            s.SetFlag("N2:boss"); s.SetFlag(Orin.IntroducedFlag);
            Assert.AreEqual("fin_cerca", d.Pick(s).id);
            Assert.AreEqual("Ya te quitamos bastante. Lo de abajo es tu elección. Tú decides.", d.Pick(s).lines[0]);
            var after = new GameState(); after.SetFlag("dlg:hola"); after.SetFlag("N2:boss"); after.SetFlag(Orin.IntroducedFlag);
            EndingRules.Choose(after, EndingChoice.Survive);
            Assert.AreNotEqual("fin_cerca", d.Pick(after)?.id, "never after an ending");
            DialogueDef.Said(d.Pick(s), s);
            Assert.AreNotEqual("fin_cerca", d.Pick(s)?.id, "said once");
        }

        [Test]
        public void FriendIntroduces_BeforeHisLastLine_EvenIfNeverBackBefore()
        {
            // Decision F4a: the endings call the golem "Musgo", so "presentacion" always comes before "fin_cerca".
            var d = UnityEngine.JsonUtility.FromJson<DialogueDef>(File.ReadAllText(FriendPath));
            var s = new GameState();
            s.SetFlag("dlg:hola"); s.SetFlag("N2:boss");
            Assert.AreNotEqual("fin_cerca", d.Pick(s)?.id, "not before the introduction");
            Orin.OnRoomEntered(s, Orin.CampRoom);
            var first = d.Pick(s);
            Assert.AreEqual(Orin.IntroEntry, first.id, "the camp plays the introduction first");
            DialogueDef.Said(first, s);
            Assert.IsTrue(Orin.Introduced(s));
            Assert.AreEqual("fin_cerca", d.Pick(s, 1).id, "then the last words, in the same visit");

            var fresh = new GameState(); fresh.SetFlag("N2:boss");
            Orin.OnRoomEntered(fresh, Orin.CampRoom);
            Assert.IsTrue(fresh.Flag(Orin.BackFlag), "after N2 any entry to G1 opens the introduction");
            Assert.AreNotEqual("fin_cerca", d.Pick(fresh)?.id);
        }

        [Test]
        public void CreditsOfB_ChangeOnlyTheMusicAndTheLastLine()
        {
            var a = CreditsData.FromJson(File.ReadAllText(CreditsPath)).For(EndingChoice.Sacrifice);
            var b = CreditsData.FromJson(File.ReadAllText(CreditsPath)).For(EndingChoice.Survive);
            Assert.AreEqual(a.lines.Length, b.lines.Length);
            for (int i = 0; i < a.lines.Length - 1; i++) Assert.AreEqual(a.lines[i].text, b.lines[i].text);
            Assert.AreEqual("loc:final.credits.thanks", a.lines[a.lines.Length - 1].text);
            Assert.AreEqual("loc:final.credits.thanks_b", b.lines[b.lines.Length - 1].text);
            Assert.AreEqual("ending_theme_gris", b.music);
            Assert.AreEqual("Gracias por volver con él", Table("es")["final.credits.thanks_b"]);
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
                Assert.IsTrue(t.ContainsKey("ui.story.hold_skip"), lang);
                Assert.IsTrue(t.ContainsKey("final.credits.thanks_b"), lang);
            }
        }

        [Test]
        public void EndingTexts_UseOnlyLettersOfThePixelFont()
        {
            var texts = new List<string>();
            foreach (var lang in new[] { "es", "en" })
                texts.AddRange(Table(lang).Where(kv => kv.Key.StartsWith("final.") || kv.Key == "ui.story.hold_skip" || kv.Key == "dlg.amigo.fin_cerca.0").Select(kv => kv.Value));
            texts.AddRange(CreditsData.FromJson(File.ReadAllText(CreditsPath)).lines.Select(l => l.text));
            foreach (var s in texts.Select(x => Regex.Replace(x, @"\{\d+\}", "")))
                foreach (char c in s)
                    Assert.IsTrue(c == ' ' || Nucleo.World.PixelUi.HasGlyph(c), $"'{c}' in \"{s}\"");
        }
    }
}
