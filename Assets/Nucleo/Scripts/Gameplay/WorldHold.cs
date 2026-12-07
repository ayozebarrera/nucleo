namespace Nucleo.Gameplay
{
    /// <summary>
    /// When the world cameras may rest under a screen that stops the world (Rendering.PixelCameraRig.Hold; the map and
    /// the inventory, ModalPause.MapFreezes): the world is drawn once more on the first frame of the hold (and again
    /// whenever the render targets were made anew, empty), and kept from the next frame on; the frame the hold ends it
    /// renders again. Called once per frame, before the cameras render.
    /// </summary>
    public sealed class WorldHold
    {
        bool ready;

        /// <summary>True while the last world frame is being kept.</summary>
        public bool Kept { get; private set; }

        /// <summary>One frame: <paramref name="hold"/> asked for this frame; <paramref name="targetsNew"/> the render
        /// targets were just made (they hold no world yet). Returns true if the world cameras skip this frame.</summary>
        public bool Step(bool hold, bool targetsNew)
        {
            if (targetsNew) ready = false;
            Kept = hold && ready;
            ready = hold; // this frame draws the world with the hold on: the next one can keep it
            return Kept;
        }
    }
}
