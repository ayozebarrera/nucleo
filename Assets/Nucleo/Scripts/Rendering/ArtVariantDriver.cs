using System;
using UnityEngine;

namespace Nucleo.Rendering
{
    /// <summary>Pushes the active art variant (ArtVariant) and the current biome's light to the shader globals after the
    /// game has set its own each frame.</summary>
    public sealed class ArtVariantDriver : MonoBehaviour
    {
        /// <summary>The variants file (lights per biome).</summary>
        public ArtVariantFile File;
        /// <summary>The variant to push.</summary>
        public ArtVariantDef Def;
        /// <summary>Current biome id (null while the zone swaps its biome: the last light is kept).</summary>
        public Func<string> Biome;

        string biome;

        void LateUpdate()
        {
            if (Def == null) return;
            var b = Biome?.Invoke();
            if (!string.IsNullOrEmpty(b)) biome = b;
            ArtVariant.Push(Def, File?.LightFor(biome));
        }
    }
}
