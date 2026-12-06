using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.VisualTest
{
    /// <summary>
    /// The playable golem's materials, in one place: the warm grey stone ramp with moss on what faces up, its darker
    /// far side, and the amber core. The zone game builds the golem with these, and the inventory portrait is baked from
    /// the same (Nucleo.EditorTools.GolemPortraitBake), so the two cannot drift apart.
    /// </summary>
    public static class GolemLook
    {
        /// <summary>Stone ramp (shadow, mid, light, highlight) of the near side.</summary>
        public static readonly string[] Stone = { "3f3b45", "5f5a5c", "837b75", "a99f8f" };
        /// <summary>Stone ramp of the far arm and leg.</summary>
        public static readonly string[] StoneDark = { "26232c", "3f3b45", "5f5a5c", "837b75" };
        /// <summary>The core's amber ramp.</summary>
        public static readonly string[] Core = { "d97a3e", "f5b45c", "f2d27a", "fffbe3" };
        /// <summary>Moss ramp (shadow, mid, light).</summary>
        public static readonly string[] Moss = { "1d4a2c", "2b6b35", "3e8c3a" };
        /// <summary>Moss amount of the near and the far stone.</summary>
        public const float MossNear = 0.3f, MossFar = 0.25f;
        /// <summary>Colour of the light in the stone's cracks (charging, gathering).</summary>
        public const string CrackLight = "f5b45c";

        /// <summary>A toon material with the ramp <paramref name="ramp"/> and the golem's moss.</summary>
        public static Material Toon(Shader toon, string[] ramp, float moss = 0f)
        {
            var m = new Material(toon);
            m.SetColor("_ColShadow", NucleoPalette.Hex(ramp[0])); m.SetColor("_ColMid", NucleoPalette.Hex(ramp[1]));
            m.SetColor("_ColLight", NucleoPalette.Hex(ramp[2])); m.SetColor("_ColHigh", NucleoPalette.Hex(ramp[3]));
            m.SetFloat("_MossAmount", moss);
            m.SetColor("_MossShadow", NucleoPalette.Hex(Moss[0])); m.SetColor("_MossMid", NucleoPalette.Hex(Moss[1])); m.SetColor("_MossLight", NucleoPalette.Hex(Moss[2]));
            return m;
        }

        /// <summary>The hanging moss strands' material (the moss ramp, its lightest tone as the highlight).</summary>
        public static Material MossMaterial(Shader toon)
        {
            var m = Toon(toon, new[] { Moss[0], Moss[1], Moss[2], Moss[2] });
            m.SetFloat("_CorruptImmune", 1);
            return m;
        }

        /// <summary>The golem's three materials (near stone, far stone, core), immune to the corruption.</summary>
        public static (Material stone, Material stoneDark, Material core) Make(Shader toon)
        {
            var stone = Toon(toon, Stone, MossNear);
            var dark = Toon(toon, StoneDark, MossFar);
            var core = Toon(toon, Core);
            core.SetColor("_Emission", NucleoPalette.Hex(Core[1]) * 0.9f);
            foreach (var m in new[] { stone, dark, core }) m.SetFloat("_CorruptImmune", 1);
            foreach (var m in new[] { stone, dark }) m.SetColor("_CrackColor", NucleoPalette.Hex(CrackLight));
            return (stone, dark, core);
        }
    }
}
