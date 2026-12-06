namespace Nucleo.Gameplay
{
    /// <summary>
    /// The world's clock under the game's screens (design decision 2026-12-06, production/qa/rendimiento/informe.md
    /// «Mapa e inventario pausan»): the pause menu (and Options over it) and the map / inventory stop the world the
    /// same way (time scale 0: enemies, bosses, projectiles, hazards, timers, physics and ambient life still; music and
    /// the menus' own animations go on in real time). A map opened by the QA argument -nucleoMap is a still for
    /// captures: the world keeps running under it as it always did, so the captures stay the same. The golem is held
    /// from the frame the map opens until the frame after it closes, so the key that closed it (pad B is also Charge)
    /// never reaches him; the pause keeps its own lock (ZoneGame.SetPaused).
    /// </summary>
    public sealed class ModalPause
    {
        /// <summary>The pause menu is open (Options over it counts as paused).</summary>
        public bool Paused;

        /// <summary>The map screen (any of its pages: zone, world, inventory) is open.</summary>
        public bool MapOpen { get; private set; }

        /// <summary>The open map is a QA still (-nucleoMap): the world is not stopped under it.</summary>
        public bool MapStill { get; private set; }

        int mapClosedFrame = int.MinValue / 2;

        /// <summary>True while the map stops the world.</summary>
        public bool MapFreezes => MapOpen && !MapStill;

        /// <summary>True while the world is stopped (pause or map).</summary>
        public bool Frozen => Paused || MapFreezes;

        /// <summary>Opens the map; <paramref name="still"/>: a QA still that leaves the world running.</summary>
        public void OpenMap(bool still = false) { MapOpen = true; MapStill = still; }

        /// <summary>Closes the map on frame <paramref name="frame"/>.</summary>
        public void CloseMap(int frame)
        {
            if (MapOpen) mapClosedFrame = frame;
            MapOpen = false; MapStill = false;
        }

        /// <summary>Everything closed at once (a new game, the title, the ending): nothing held afterwards.</summary>
        public void Reset() { Paused = false; MapOpen = false; MapStill = false; mapClosedFrame = int.MinValue / 2; }

        /// <summary>The world's time scale: 0 while frozen, otherwise <paramref name="worldScale"/> (1, or a boss's
        /// killing-blow slow motion).</summary>
        public float TimeScale(float worldScale) => Frozen ? 0f : worldScale;

        /// <summary>True if the golem ignores the player's input on frame <paramref name="frame"/>: the map is open,
        /// or it closed on this frame or the one before.</summary>
        public bool HoldsGolem(int frame) => MapOpen || frame <= mapClosedFrame + 1;

        /// <summary>Seconds the capture timeline (ZoneGame.ShotClock) advances this frame while the map has the world
        /// stopped, so unattended captures and timers never stall under it: the capture step if one is set, else the
        /// real frame time; 0 when the map is not stopping the world (the world clock runs then).</summary>
        public float ModalStep(float captureDelta, float unscaledDelta)
            => !MapFreezes || Paused ? 0f : captureDelta > 0f ? captureDelta : (unscaledDelta > 0f ? unscaledDelta : 0f);
    }
}
