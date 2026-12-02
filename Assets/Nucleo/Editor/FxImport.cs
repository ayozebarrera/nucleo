using UnityEditor;
using UnityEngine;

namespace Nucleo.EditorTools
{
    /// <summary>Imports the pixel effect sheets (Assets/Art/FX) pixel-exact: point filter, no mips, no compression.</summary>
    public sealed class FxImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/FX/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 4096;
        }
    }
}

namespace Nucleo.EditorTools
{
    /// <summary>Leaf masks (Quaternius CC0 textures) are only used for their alpha silhouette: small, no compression artefacts.</summary>
    public sealed class LeafMaskImport : UnityEditor.AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/Models/QuaterniusNature/Textures/")) return;
            var ti = (UnityEditor.TextureImporter)assetImporter;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = 512;
            ti.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
            ti.filterMode = UnityEngine.FilterMode.Bilinear;
        }
    }
}
