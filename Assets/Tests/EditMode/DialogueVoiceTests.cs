using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>One short non-verbal sound per dialogue line (developer 2026-12-07: Orin's invented-language babble is
    /// gone; a soft heartbeat double tap instead, its pitch varied per line).</summary>
    public sealed class DialogueVoiceTests
    {
        [Test]
        public void IsQuestion_LooksAtTheLastMark()
        {
            Assert.That(DialogueVoice.IsQuestion("¿Eso viene del santuario?"), Is.True);
            Assert.That(DialogueVoice.IsQuestion("¿De verdad?»  "), Is.True);
            Assert.That(DialogueVoice.IsQuestion("¿Eso? Déjame verlo."), Is.False);
            Assert.That(DialogueVoice.IsQuestion(""), Is.False);
        }

        [Test]
        public void GroupFor_UsesTheSpeakersVoiceAndQuestionSet()
        {
            Assert.That(DialogueVoice.GroupFor("friend", false), Is.EqualTo("voice_friend"));
            Assert.That(DialogueVoice.GroupFor("friend", true), Is.EqualTo("voice_friend_q"));
            Assert.That(DialogueVoice.GroupFor("", false), Is.Null);
        }

        [Test]
        public void Pick_AvoidsTheLastSound_AndCoversTheRest()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int k = 0; k < 70; k++)
            {
                int i = DialogueVoice.Pick(8, 3, k / 70f);
                Assert.That(i, Is.Not.EqualTo(3));
                Assert.That(i, Is.InRange(0, 7));
                seen.Add(i);
            }
            Assert.That(seen.Count, Is.EqualTo(7));
            Assert.That(DialogueVoice.Pick(1, 0, 0.3f), Is.EqualTo(0));
            Assert.That(DialogueVoice.Pick(0, -1, 0f), Is.EqualTo(-1));
            Assert.That(DialogueVoice.Pick(4, -1, 0.99f), Is.EqualTo(3));
        }

        [Test]
        public void PitchFor_IsStablePerLine_VariesAcrossLines_AndStaysInRange()
        {
            string a = "Ah, por cierto… nunca te lo dije. Me llamo Orin.", b = "¿Y tú? … Ah, claro, no hablas.";
            Assert.That(DialogueVoice.PitchFor(a), Is.EqualTo(DialogueVoice.PitchFor(a)));
            Assert.That(DialogueVoice.PitchFor(a), Is.Not.EqualTo(DialogueVoice.PitchFor(b)));
            for (int i = 0; i < 50; i++)
                Assert.That(DialogueVoice.PitchFor("línea " + i), Is.InRange(1f - DialogueVoice.DefaultPitchRange, 1f + DialogueVoice.DefaultPitchRange));
            Assert.That(DialogueVoice.PitchFor(""), Is.EqualTo(1f));
        }
    }
}
