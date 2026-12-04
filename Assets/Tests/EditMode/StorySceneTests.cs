using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests.EditMode
{
    /// <summary>The prologue's shot sequencer (Assets/Nucleo/Scripts/Gameplay/StoryScene.cs): shot timing, cues, lines,
    /// fades, camera and the hold-to-skip, the held vignettes, the button and the cinema bars.</summary>
    public sealed class StorySceneTests
    {
        static StoryCue Cue(float at, string who, string what = "", string text = "") => new() { at = at, who = who, what = what, text = text };

        // Three shots: black 3 s; a 10 s pan with a fade in and two lines; a 5 s follow shot with a fade out.
        static StoryScript Fixture() => new()
        {
            lineBase = 1f, linePerChar = 0.1f,
            shots = new[]
            {
                new StoryShot { id = "negro", room = "", seconds = 3f },
                new StoryShot
                {
                    id = "pan", room = "P1", seconds = 10f, fadeIn = 1f,
                    camera = new StoryCamera { mode = "pan", x = 30f, x2 = 12f, panStart = 2f, panSeconds = 4f, push = 3f, pushSeconds = 5f },
                    cues = new[] { Cue(0f, "friend", "walk"), Cue(4f, "line", text: "Hola."), Cue(1f, "sound", "play"), Cue(7f, "line", text: "Adiós.") },
                },
                new StoryShot { id = "sigue", room = "P2", seconds = 5f, fadeOut = 2f, camera = new StoryCamera { mode = "follow" }, cues = new[] { Cue(5f, "giant", "rest") } },
            },
        };

        [Test]
        public void Shots_StartOneAfterAnother_AndTotalIsTheirSum()
        {
            var t = new StoryTimeline(Fixture());
            Assert.AreEqual(18f, t.Total, 1e-4f);
            Assert.AreEqual(3f, t.Start(1), 1e-4f);
            Assert.AreEqual(13f, t.Start(2), 1e-4f);
            Assert.AreEqual(0, t.ShotAt(0f));
            Assert.AreEqual(1, t.ShotAt(3f));
            Assert.AreEqual(1, t.ShotAt(12.99f));
            Assert.AreEqual(2, t.ShotAt(13f));
            Assert.AreEqual(2, t.ShotAt(99f));
        }

        [Test]
        public void Cues_FireOnce_InTimeOrder_HoweverTheFramesFall()
        {
            var t = new StoryTimeline(Fixture());
            int fired = 0;
            float prev = 0f;
            foreach (float step in new[] { 0.016f, 0.5f, 0.033f, 1f })
            {
                fired = 0; prev = 0f;
                for (float now = step; prev < t.Total + 1f; now += step) { fired += t.Between(prev, now).Count; prev = now; }
                Assert.AreEqual(5, fired, $"step {step}");
            }
            var early = t.Between(0f, 4.5f);
            Assert.AreEqual(new[] { "friend", "sound" }, early.Select(f => f.cue.who).ToArray());
            Assert.AreEqual(1, early[0].shot);
        }

        [Test]
        public void ACueAtTheShotsEnd_FiresBeforeTheEnd()
        {
            var t = new StoryTimeline(Fixture());
            Assert.AreEqual(1, t.Between(17.9f, 18.0001f).Count(f => f.cue.who == "giant"));
        }

        [Test]
        public void Lines_StayLineBasePlusPerCharSeconds()
        {
            var t = new StoryTimeline(Fixture());
            Assert.IsNull(t.LineAt(6.9f, out _));
            Assert.AreEqual("Hola.", t.LineAt(7f, out float e0));
            Assert.AreEqual(0f, e0, 1e-4f);
            Assert.AreEqual("Hola.", t.LineAt(8.49f, out _)); // 1 + 0.1 × 5 = 1.5 s
            Assert.IsNull(t.LineAt(8.51f, out _));
            Assert.AreEqual("Adiós.", t.LineAt(10.5f, out float e1));
            Assert.AreEqual(0.5f, e1, 1e-4f);
        }

        [Test]
        public void Black_IsFullInABlackShot_AndFollowsTheFades()
        {
            var t = new StoryTimeline(Fixture());
            Assert.AreEqual(1f, t.Black(1f), 1e-4f);
            Assert.AreEqual(1f, t.Black(3f), 1e-4f);
            Assert.AreEqual(0.5f, t.Black(3.5f), 1e-4f);
            Assert.AreEqual(0f, t.Black(8f), 1e-4f);
            Assert.AreEqual(0f, t.Black(15f), 1e-4f);
            Assert.AreEqual(0.5f, t.Black(17f), 1e-4f);
        }

        [Test]
        public void Camera_PansBetweenItsTimes_PushesOverItsSeconds_AndFollowIsNaN()
        {
            var t = new StoryTimeline(Fixture());
            Assert.AreEqual(30f, t.CameraX(1, 1f), 1e-4f);
            Assert.AreEqual(21f, t.CameraX(1, 4f), 1e-4f);
            Assert.AreEqual(12f, t.CameraX(1, 9f), 1e-4f);
            Assert.AreEqual(0f, t.CameraPush(1, 0f), 1e-4f);
            Assert.AreEqual(1.5f, t.CameraPush(1, 2.5f), 1e-4f);
            Assert.AreEqual(3f, t.CameraPush(1, 8f), 1e-4f);
            Assert.IsNaN(t.CameraX(2, 1f));
            Assert.AreEqual(0f, t.CameraPush(2, 3f), 1e-4f);
        }

        [Test]
        public void Validate_FlagsOverlappingLines_AndLinesPastTheShot()
        {
            Assert.IsEmpty(new StoryTimeline(Fixture()).Validate());
            var s = Fixture();
            s.shots[1].cues = new[] { Cue(4f, "line", text: "Una frase larga."), Cue(5f, "line", text: "Otra."), Cue(9.5f, "line", text: "Tarde.") };
            var bad = new StoryTimeline(s).Validate();
            Assert.AreEqual(2, bad.Count);
        }

        [Test]
        public void LineSeconds_IsBasePlusPerChar()
        {
            var s = new StoryScript { lineBase = 1.2f, linePerChar = 0.07f };
            Assert.AreEqual(1.2f + 0.07f * 10, s.LineSeconds("0123456789"), 1e-4f);
            Assert.AreEqual(1.2f, s.LineSeconds(null), 1e-4f);
        }

        static void Hold(SkipHold s, bool down, float seconds) { for (float t = 0f; t < seconds - 1e-4f; t += 0.05f) s.Tick(down, 0.05f); }

        [Test]
        public void Skip_NeedsOneSecondHeld_AfterTheFirstSecond()
        {
            var s = new SkipHold(1f, 1f, 2f);
            Hold(s, false, 0.2f);
            Hold(s, true, 0.8f); // in the first second: shown, not filling
            Assert.IsTrue(s.Visible);
            Assert.Less(s.Progress, 0.06f);
            Hold(s, true, 0.5f);
            Assert.IsFalse(s.Done);
            Assert.AreEqual(0.5f, s.Progress, 0.06f);
            Hold(s, true, 0.55f);
            Assert.IsTrue(s.Done);
        }

        [Test]
        public void Skip_LettingGoEmptiesTheBar_AndHidesItAfterTwoSeconds()
        {
            var s = new SkipHold(1f, 1f, 2f);
            Hold(s, false, 1.5f);
            Hold(s, true, 0.6f);
            Hold(s, false, 0.1f);
            Assert.AreEqual(0f, s.Progress, 1e-4f);
            Assert.IsTrue(s.Visible);
            Hold(s, false, 2f);
            Assert.IsFalse(s.Visible);
            Hold(s, true, 0.9f);
            Assert.IsFalse(s.Done);
        }

        [Test]
        public void Skip_AKeyDownFromTheStart_MustBeReleasedFirst()
        {
            var s = new SkipHold(1f, 1f, 2f);
            Hold(s, true, 3f);
            Assert.IsFalse(s.Done);
            Hold(s, false, 0.05f);
            Hold(s, true, 1.05f);
            Assert.IsTrue(s.Done);
        }

        static StoryScript Shipped(string lang = "es")
        {
            var loc = LocTable.ParseFlatJson(File.ReadAllText($"Assets/Nucleo/Data/Resources/loc/{lang}.json"));
            return StoryText.Localize(StoryScript.FromJson(File.ReadAllText("Assets/Nucleo/Data/prologo-escena.json")), k => loc.TryGetValue(k, out var v) ? v : "MISSING:" + k);
        }

        [Test]
        public void ShippedScene_TenHeldVignettes_InTheRightRooms_WithNoTimingProblems()
        {
            var script = Shipped();
            var t = new StoryTimeline(script);
            var vignettes = script.shots.Where(sh => sh.hold).ToArray();
            Assert.AreEqual(10, vignettes.Length);
            Assert.AreEqual(new[] { "P1", "P1", "P1", "P1", "P1", "P1", "P1", "P1", "P2", "P3" }, vignettes.Select(v => v.room).ToArray());
            Assert.IsEmpty(t.Validate(), string.Join("; ", t.Validate()));
            foreach (var v in vignettes)
            {
                Assert.That(v.seconds, Is.InRange(4f, 6f), v.id);
                Assert.AreEqual(0.6f, v.fadeIn, 1e-4f, v.id);
                Assert.AreEqual(0.5f, v.fadeOut, 1e-4f, v.id);
                Assert.That(v.cues.Count(c => c.who == "line"), Is.LessThanOrEqualTo(1), v.id + ": one line at most");
                Assert.That(v.actors.Any(a => a.who == "giant") || v.id.StartsWith("5"), v.id + ": the giant is in every vignette");
                Assert.That(v.camera.push, Is.InRange(0.5f, 1.3f), v.id + ": a slow push of a few percent, never a pan");
                Assert.AreEqual("fixed", v.camera.mode, v.id);
            }
            // nobody walks or runs: no movement cues, no villagers
            Assert.IsFalse(script.shots.Any(sh => sh.cues.Any(c => c.what == "walk" || c.who == "villagers" || c.who == "guard")));
        }

        [Test]
        public void ShippedScene_ActorsAndProps_AreKnown()
        {
            var script = Shipped();
            var poses = new[] { "rest", "sit", "rising", "stand", "crouch", "reach", "point", "hold", "lantern", "flask" };
            foreach (var sh in script.shots)
            {
                foreach (var a in sh.actors)
                {
                    Assert.That(new[] { "giant", "friend", "human" }, Does.Contain(a.who), sh.id);
                    Assert.That(poses, Does.Contain(a.pose), $"{sh.id}: pose {a.pose}");
                    if (a.who == "human") Assert.IsNotNull(script.Human(a.id), $"{sh.id}: no profile {a.id}");
                }
                foreach (var p in sh.props) Assert.That(new[] { "stone", "flask", "guards", "lantern" }, Does.Contain(p.kind), sh.id);
                Assert.That(new[] { "", "open", "closed" }, Does.Contain(sh.bars), sh.id);
                Assert.That(new[] { "", "wrist", "floor" }, Does.Contain(sh.chain), sh.id);
            }
            foreach (var h in script.humans) CollectionAssert.IsEmpty(h.Validate(), h.id);
            // the "!" over the friend in the decision (vignette 6)
            Assert.IsTrue(script.shots.Single(sh => sh.id.StartsWith("6-")).actors.Any(a => a.who == "friend" && a.mark >= 0f));
        }

        [Test]
        public void ShippedScene_EveryTextHasSpanishAndEnglish()
        {
            foreach (var lang in new[] { "es", "en" })
            {
                var script = Shipped(lang);
                var texts = script.shots.SelectMany(sh => sh.cues).Where(c => c.who == "line").SelectMany(c => new[] { c.text, c.id })
                    .Concat(script.edge.lines).Append(script.edge.speaker).Append(script.speaker).ToArray();
                foreach (var x in texts) StringAssert.DoesNotStartWith("MISSING:", x ?? "", lang);
                foreach (var x in texts) StringAssert.DoesNotStartWith("loc:", x ?? "", lang);
                Assert.AreEqual(6, script.shots.Sum(sh => sh.cues.Count(c => c.who == "line")), lang + ": V2, V6-V10");
                Assert.AreEqual(3, script.edge.lines.Length, lang + ": the edge's three lines");
            }
            // design/narrativa/prologo-escena.md, "Texto total": none of the nine lines has more than ten words
            var es = Shipped();
            foreach (var l in es.shots.SelectMany(sh => sh.cues).Where(c => c.who == "line").Select(c => c.text).Concat(es.edge.lines))
                Assert.That(l.Split(' ').Length, Is.LessThanOrEqualTo(10), l);
        }

        [Test]
        public void ShippedScene_Edge_PutsTheGiantAndTheFriendRightOfTheBarrier()
        {
            var e = Shipped().edge;
            Assert.AreEqual("P3", e.room);
            Assert.AreEqual(22f, e.giantX, 1e-4f);
            Assert.That(e.friendX, Is.InRange(24f, 25f), "on the lip (x 25)");
            Assert.That(e.guardLanterns, Has.All.LessThan(17f), "the guards are behind the barrier (x 17-18)");
            Assert.That(e.throwToX, Is.InRange(26f, 31f), "the lantern falls into the crack's mouth (x 26-31)");
        }

        // ------------------------------------------------------------------ held vignettes and the button
        static StoryScript HeldFixture() => new()
        {
            textDelay = 0.8f, lineBase = 1f, linePerChar = 0.1f,
            shots = new[]
            {
                new StoryShot { id = "a", room = "P1", seconds = 5f, fadeIn = 0.6f, fadeOut = 0.5f, hold = true, cues = new[] { new StoryCue { at = 0f, who = "line", id = "Científico", text = "Hola." } } },
                new StoryShot { id = "b", room = "P1", seconds = 4f, fadeIn = 0.6f, fadeOut = 0.5f },
            },
        };

        [Test]
        public void Held_WaitsAtItsEndMinusTheFadeOut_AndNotWhenNotHeld()
        {
            var t = new StoryTimeline(HeldFixture());
            Assert.AreEqual(4.5f, t.HoldAt(0), 1e-4f);
            Assert.IsNaN(t.HoldAt(1));
        }

        [Test]
        public void Held_LineComesAfterTheTextDelay_StaysToTheEnd_AndNamesItsSpeaker()
        {
            var t = new StoryTimeline(HeldFixture());
            Assert.IsNull(t.LineAt(0.79f, out _));
            Assert.AreEqual("Hola.", t.LineAt(0.8f, out _, out string who));
            Assert.AreEqual("Científico", who);
            Assert.AreEqual("Hola.", t.LineAt(4.9f, out float el)); // past lineBase + perChar, still on (held)
            Assert.AreEqual(4.1f, el, 1e-4f);
            Assert.IsNull(t.LineAt(5.0f, out _));
        }

        [Test]
        public void Advance_EarlyPressWritesTheText_ThenNothing_ThenFromMinGoesOn()
        {
            var a = new StoryAdvance();
            Assert.AreEqual(StoryAdvance.Result.CompleteText, a.Press(1f, 4.5f, false));
            Assert.IsTrue(a.TextForced);
            Assert.AreEqual(StoryAdvance.Result.None, a.Press(2f, 4.5f, false), "an early press never skips the vignette");
            Assert.AreEqual(StoryAdvance.Result.None, a.Press(2f, 4.5f, true));
            Assert.IsFalse(StoryAdvance.Ready(4.4f, 4.5f));
            Assert.IsTrue(StoryAdvance.Ready(4.5f, 4.5f));
            Assert.AreEqual(StoryAdvance.Result.Next, a.Press(4.5f, 4.5f, true));
            a.Reset();
            Assert.IsFalse(a.TextForced);
        }

        [Test]
        public void Advance_AutoIsOffByDefault_AndAfterItsSecondsWhenOn()
        {
            Assert.IsFalse(StoryAdvance.Auto(100f, 4.5f, 0f));
            Assert.IsFalse(StoryAdvance.Auto(12.4f, 4.5f, 8f));
            Assert.IsTrue(StoryAdvance.Auto(12.5f, 4.5f, 8f));
            Assert.AreEqual(0f, Shipped().autoAdvance, 1e-4f, "auto-advance is off by default (a tuning knob)");
        }

        // ------------------------------------------------------------------ the cinema bars
        static void Run(Letterbox l, float seconds) { for (float t = 0f; t < seconds - 1e-4f; t += 0.05f) l.Tick(0.05f); }

        [Test]
        public void Bars_SlideInInHalfASecond_FortyPixels_AndTheHudGoesAtOnce()
        {
            var l = new Letterbox(new LetterboxDef());
            Assert.AreEqual(0f, l.Bar, 1e-4f);
            Assert.AreEqual(1f, l.Hud, 1e-4f);
            l.In();
            Assert.AreEqual(0f, l.Hud, 1e-4f);
            Run(l, 0.25f);
            Assert.That(l.Bar, Is.InRange(1f, 39f));
            Run(l, 0.25f);
            Assert.AreEqual(40f, l.Bar, 1e-4f);
        }

        [Test]
        public void Bars_SlideOutInPointEight_ThenTheHudFadesInInPointFour()
        {
            var l = new Letterbox(new LetterboxDef());
            l.Set(); l.Out();
            Run(l, 0.4f);
            Assert.That(l.Bar, Is.InRange(1f, 39f));
            Assert.AreEqual(0f, l.Hud, 1e-4f, "no HUD while the bars are still on screen");
            Run(l, 0.4f);
            Assert.AreEqual(0f, l.Bar, 1e-4f);
            Run(l, 0.2f);
            Assert.That(l.Hud, Is.InRange(0.2f, 0.8f));
            Run(l, 0.25f);
            Assert.AreEqual(1f, l.Hud, 1e-4f);
            Assert.IsFalse(l.Shown);
        }

        [Test]
        public void Bars_ShippedSizes_AreTheScripts()
        {
            var lb = Shipped().letterbox;
            Assert.AreEqual(40f, lb.px, 1e-4f);
            Assert.AreEqual(0.5f, lb.inSeconds, 1e-4f);
            Assert.AreEqual(0.8f, lb.outSeconds, 1e-4f);
            Assert.AreEqual(0.4f, lb.hudSeconds, 1e-4f);
        }
    }
}
