using UnityEngine;

namespace Nucleo.Rendering
{
    /// <summary>Pushes the active art variant (ArtVariant) to the shader globals after the game has set its own each frame.</summary>
    public sealed class ArtVariantDriver : MonoBehaviour
    {
        /// <summary>The variant to push.</summary>
        public ArtVariantDef Def;

        void LateUpdate() { if (Def != null) ArtVariant.Push(Def); }
    }
}
