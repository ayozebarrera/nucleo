using System.IO;
using System.Linq;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests.EditMode
{
    /// <summary>The prologue's shot sequencer (Assets/Nucleo/Scripts/Gameplay/StoryScene.cs): shot timing, cues, lines,
    /// fades, camera and the hold-to-skip.</summary>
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

        [Test]
        public void ShippedScene_HasThirteenShots_ThirteenLines_AndNoTimingProblems()
        {
            // the lines are loc: keys (StoryText); a line's time depends on its length, so time the Spanish text
            var es = LocTable.ParseFlatJson(File.ReadAllText("Assets/Nucleo/Data/Resources/loc/es.json"));
            var script = StoryText.Localize(StoryScript.FromJson(File.ReadAllText("Assets/Nucleo/Data/prologo-escena.json")), k => es.TryGetValue(k, out var v) ? v : "MISSING:" + k);
            Assert.IsFalse(script.shots.Any(sh => sh.cues.Any(c => c.text != null && c.text.StartsWith("MISSING:"))), "a prologue key is missing from es.json");
            var t = new StoryTimeline(script);
            Assert.AreEqual(13, t.Count);
            Assert.AreEqual(13, script.shots.Sum(sh => sh.cues.Count(c => c.who == "line")));
            Assert.IsEmpty(t.Validate(), string.Join("; ", t.Validate()));
            Assert.AreEqual(123f, t.Total, 3f); // design/narrativa/prologo-escena.md: ~2 min 3 s
        }
    }
}
