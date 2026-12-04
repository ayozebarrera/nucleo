using System;
using UnityEngine;

namespace Nucleo.Rendering
{
    /// <summary>Pushes the current biome's light (ZoneLight) to the shader globals after the game has set its own each frame.</summary>
    public sealed class ZoneLightDriver : MonoBehaviour
    {
        /// <summary>The zone light file (lights per biome).</summary>
        public ZoneLightFile File;
        /// <summary>Current biome id (null while the zone swaps its biome: the last light is kept).</summary>
        public Func<string> Biome;

        string biome;

        void LateUpdate()
        {
            var b = Biome?.Invoke();
            if (!string.IsNullOrEmpty(b)) biome = b;
            ZoneLight.Push(ZoneLight.Apply(File?.LightFor(biome)));
        }
    }
}
