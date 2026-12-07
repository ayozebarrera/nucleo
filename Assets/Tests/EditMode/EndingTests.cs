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
        public void SurviveStarts_OnlyWithTheAltarAwake_AndOnlyTheFirstTime()
        {
            var s = new GameState();
            Assert.IsFalse(EndingRules.SurviveStarts(s, false), "an ordinary exit");
            Assert.IsTrue(EndingRules.SurviveStarts(s, true));
            EndingRules.Choose(s, EndingChoice.Sacrifice);
            Assert.IsTrue(EndingRules.SurviveStarts(s, true), "A seen: B is still there to see");
            EndingRules.Choose(s, EndingChoice.Survive);
            Assert.IsFalse(EndingRules.SurviveStarts(s, true), "B seen: the door is a door again");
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

        // ------------------------------------------------------------------ the altar: wake and the 2 s hold
        static FinalChoiceConfig Cfg() => new() { wakeRadius = 3f, holdSeconds = 2f };

        static AltarHoldEvent Hold(FinalAltar a, float seconds, bool held = true, bool can = true, float dt = 0.1f)
        {
            var last = AltarHoldEvent.None;
            for (float t = 0f; t < seconds - 1e-4f; t += dt)
            {
                var e = a.Tick(held, can, dt);
                if (e != AltarHoldEvent.None) last = e;
            }
            return last;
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
        public void Altar_HeldTwoSeconds_CompletesA()
        {
            var a = new FinalAltar(Cfg());
            Assert.AreEqual(AltarHoldEvent.Started, a.Tick(true, true, 0.1f));
            Assert.AreEqual(AltarHoldEvent.None, Hold(a, 1.8f));
            Assert.IsFalse(a.Done);
            Assert.AreEqual(0.9f, a.Progress, 0.06f);
            Assert.AreEqual(AltarHoldEvent.Completed, Hold(a, 0.3f));
            Assert.IsTrue(a.Done);
            Assert.AreEqual(AltarHoldEvent.None, a.Tick(true, true, 0.1f), "nothing after the choice");
        }

        [Test]
        public void Altar_LettingGoBefore_Cancels_AndTheNextHoldStartsAgain()
        {
            var a = new FinalAltar(Cfg());
            a.Tick(true, true, 0.1f);
            Hold(a, 1.5f);
            Assert.AreEqual(AltarHoldEvent.Cancelled, a.Tick(false, true, 0.1f));
            Assert.IsFalse(a.Holding);
            Assert.AreEqual(0f, a.Progress);
            Assert.AreEqual(AltarHoldEvent.Started, a.Tick(true, true, 0.1f));
            Assert.AreEqual(AltarHoldEvent.None, Hold(a, 1.5f), "the 1.5 s before do not count");
            Assert.IsFalse(a.Done);
        }

        [Test]
        public void Altar_CannotBeHeldAwayFromIt_AndLeavingIt_Cancels()
        {
            var a = new FinalAltar(Cfg());
            Assert.AreEqual(AltarHoldEvent.None, Hold(a, 3f, true, false), "held, but not at the altar");
            Assert.IsFalse(a.Done);
            a.Tick(true, true, 0.1f);
            Assert.AreEqual(AltarHoldEvent.Cancelled, a.Tick(true, false, 0.1f), "walked away (or got up) while holding");
        }

        [Test]
        public void Altar_ProgressIsFrameRateIndependent()
        {
            var slow = new FinalAltar(Cfg()); var fast = new FinalAltar(Cfg());
            slow.Tick(true, true, 0f); fast.Tick(true, true, 0f);
            Hold(slow, 1f, dt: 0.1f); Hold(fast, 1f, dt: 1f / 120f);
            Assert.AreEqual(slow.Progress, fast.Progress, 0.02f);
        }

        [Test]
        public void ChoiceConfig_MatchesTheDesign()
        {
            var c = FinalChoiceConfig.FromJson(File.ReadAllText(ChoicePath));
            CollectionAssert.IsEmpty(c.Validate());
            Assert.AreEqual(3f, c.wakeRadius, "the altar wakes at 3 m");
            Assert.AreEqual(2f, c.holdSeconds, "hold interact 2 s");
            Assert.AreEqual(0.5f, c.barsSeconds, "the bars come in in 0.5 s");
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
            Assert.IsTrue(n3[0].actors.Any(a => a.who == "giant" && a.pose == "rest"), "A1: the golem curled on the altar");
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
        public void Endings_KeepTheFriendInG1_TheVillageWithoutHim_AndNoScriptedWalk()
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
                    Assert.IsFalse(v.cues.Any(c => c.who == "giant" && (c.what == "walk" || c.what == "hide" || c.what == "show")), $"{path} {v.id}: no scripted walk");
                    if (!string.IsNullOrEmpty(v.room)) Assert.IsTrue(v.hold, $"{path} {v.id}: a held vignette");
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
                foreach (var k in Table(lang).Keys.Where(k => k.StartsWith("final.") && !k.StartsWith("final.credits.") && !k.StartsWith("final.choice.") && k != "final.speaker"))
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
