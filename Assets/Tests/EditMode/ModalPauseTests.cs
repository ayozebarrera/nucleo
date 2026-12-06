using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>Tests for <see cref="ModalPause"/>: the pause menu and the map stop the world alike
    /// (production/qa/rendimiento/informe.md, «Mapa e inventario pausan»).</summary>
    public sealed class ModalPauseTests
    {
        [Test]
        public void NothingOpen_WorldRunsAtItsOwnScale()
        {
            var p = new ModalPause();
            Assert.That(p.Frozen, Is.False);
            Assert.That(p.TimeScale(1f), Is.EqualTo(1f));
            Assert.That(p.TimeScale(0.25f), Is.EqualTo(0.25f), "a boss's killing-blow slow motion is left alone");
        }

        [Test]
        public void PauseMenu_FreezesTheWorld()
        {
            var p = new ModalPause { Paused = true };
            Assert.That(p.Frozen, Is.True);
            Assert.That(p.TimeScale(1f), Is.EqualTo(0f));
        }

        [Test]
        public void Map_FreezesTheWorldLikeThePause()
        {
            var p = new ModalPause();
            p.OpenMap();
            Assert.That(p.MapFreezes, Is.True);
            Assert.That(p.Frozen, Is.True);
            Assert.That(p.TimeScale(1f), Is.EqualTo(0f));
            Assert.That(p.TimeScale(0.3f), Is.EqualTo(0f), "frozen even in a boss's slow motion");
        }

        [Test]
        public void ClosingTheMap_RestoresTheWorldScale()
        {
            var p = new ModalPause();
            p.OpenMap();
            p.CloseMap(10);
            Assert.That(p.Frozen, Is.False);
            Assert.That(p.TimeScale(1f), Is.EqualTo(1f));
            Assert.That(p.TimeScale(0.5f), Is.EqualTo(0.5f));
        }

        [Test]
        public void QaStillMap_LeavesTheWorldRunning()
        {
            var p = new ModalPause();
            p.OpenMap(still: true);
            Assert.That(p.MapOpen, Is.True);
            Assert.That(p.Frozen, Is.False, "-nucleoMap captures keep the world as before");
            Assert.That(p.TimeScale(1f), Is.EqualTo(1f));
            Assert.That(p.HoldsGolem(0), Is.True, "the golem is still held under the map");
        }

        [Test]
        public void StillMap_ReopenedByThePlayer_Freezes()
        {
            var p = new ModalPause();
            p.OpenMap(still: true);
            p.CloseMap(3);
            p.OpenMap();
            Assert.That(p.Frozen, Is.True);
        }

        [Test]
        public void NestedScreens_StayFrozenUntilBothClose()
        {
            var p = new ModalPause();
            p.OpenMap();
            p.Paused = true;
            p.CloseMap(5);
            Assert.That(p.Frozen, Is.True, "the pause is still open");
            p.Paused = false;
            Assert.That(p.Frozen, Is.False);
            p.Paused = true;
            p.OpenMap();
            p.Paused = false;
            Assert.That(p.Frozen, Is.True, "the map is still open");
        }

        [Test]
        public void InputGate_HoldsTheGolemTheFrameAfterClosing()
        {
            var p = new ModalPause();
            Assert.That(p.HoldsGolem(100), Is.False);
            p.OpenMap();
            Assert.That(p.HoldsGolem(100), Is.True);
            p.CloseMap(100);
            Assert.That(p.HoldsGolem(100), Is.True, "the closing key's own frame");
            Assert.That(p.HoldsGolem(101), Is.True, "and the next one (the key pressed to close never leaks)");
            Assert.That(p.HoldsGolem(102), Is.False);
        }

        [Test]
        public void InputGate_ClosingWhatWasNotOpen_HoldsNothing()
        {
            var p = new ModalPause();
            p.CloseMap(50);
            Assert.That(p.HoldsGolem(50), Is.False);
        }

        [Test]
        public void Reset_ClosesEverythingAndHoldsNothing()
        {
            var p = new ModalPause { Paused = true };
            p.OpenMap();
            p.Reset();
            Assert.That(p.Frozen, Is.False);
            Assert.That(p.MapOpen, Is.False);
            Assert.That(p.HoldsGolem(0), Is.False);
        }

        [Test]
        public void ModalStep_RunsTheCaptureClockOnlyWhileTheMapFreezes()
        {
            var p = new ModalPause();
            Assert.That(p.ModalStep(0f, 0.016f), Is.EqualTo(0f), "world running: its own clock counts");
            p.OpenMap();
            Assert.That(p.ModalStep(0f, 0.016f), Is.EqualTo(0.016f).Within(1e-6f));
            Assert.That(p.ModalStep(1f / 60f, 0.5f), Is.EqualTo(1f / 60f).Within(1e-6f), "the capture step wins in captures");
            p.CloseMap(1);
            p.OpenMap(still: true);
            Assert.That(p.ModalStep(0f, 0.016f), Is.EqualTo(0f), "a QA still: the world clock runs");
        }

        [Test]
        public void ModalStep_PauseOverTheMap_DoesNotRunTheClock()
        {
            var p = new ModalPause();
            p.OpenMap();
            p.Paused = true;
            Assert.That(p.ModalStep(0f, 0.016f), Is.EqualTo(0f), "the pause keeps the capture clock still, as it always did");
        }
    }
}
