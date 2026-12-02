using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>One spoken phrase per dialogue line (developer feedback 2026-12-02: a short voice at the start, Hollow
    /// Knight style, instead of a blip every few characters).</summary>
    public sealed class DialogueVoiceTests
    {
        static readonly float[] Lengths = { 0.49f, 0.45f, 0.63f, 0.61f, 0.77f, 0.84f, 0.86f, 0.82f, 1.10f, 1.08f };

        [Test]
        public void TargetSeconds_GrowsWithTheLine_AndIsClamped()
        {
            Assert.That(DialogueVoice.TargetSeconds("Sí."), Is.EqualTo(DialogueVoice.MinSeconds));
            Assert.That(DialogueVoice.TargetSeconds(new string('a', 500)), Is.EqualTo(DialogueVoice.MaxSeconds));
            Assert.That(DialogueVoice.TargetSeconds(new string('a', 60)), Is.GreaterThan(DialogueVoice.TargetSeconds(new string('a', 20))));
        }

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
        public void Pick_ShortLine_GetsAShortPhrase_LongLine_GetsALongOne()
        {
            int s = DialogueVoice.Pick(Lengths, DialogueVoice.MinSeconds, -1, 0.5f);
            int l = DialogueVoice.Pick(Lengths, DialogueVoice.MaxSeconds, -1, 0.5f);
            Assert.That(Lengths[s], Is.LessThan(0.65f));
            Assert.That(Lengths[l], Is.GreaterThan(0.95f));
        }

        [Test]
        public void Pick_AvoidsTheLastPhrase_WhenAnotherFits()
        {
            for (int k = 0; k < 10; k++)
                Assert.That(DialogueVoice.Pick(Lengths, 1.1f, 8, k / 10f), Is.Not.EqualTo(8));
            Assert.That(DialogueVoice.Pick(new[] { 0.5f }, 1.1f, 0, 0.3f), Is.EqualTo(0));
            Assert.That(DialogueVoice.Pick(new float[0], 1f, -1, 0f), Is.EqualTo(-1));
        }
    }
}
