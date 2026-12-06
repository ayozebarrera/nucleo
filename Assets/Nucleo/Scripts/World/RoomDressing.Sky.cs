using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The night sky of rooms open to it (cielo, audit 2026-12-05 row 10): a clean pixel moon set clear of the
    /// silhouettes, its glow stepped and broken by a thin drifting cloud (no round halo); cloud groups with a flat base, a
    /// cumulus top and broken edges, lit from the moon's side, drifting slowly; stars that twinkle each on its own beat.
    /// Numbers and colours: the biome's "nightSky" (<see cref="NightSkyLook"/>); shapes: <see cref="NightSky"/>.
    /// </summary>
    public sealed partial class RoomView
    {
        static Material moonMat, cloudMat, starMat;

        /// <summary>Depths (room z) of the clouds, the moon and the stars: just in front of the sky gradient (16.6) and
        /// behind the ridges (15.5-16.3) and the landmarks, so every silhouette stands over them; a cloud passes in front
        /// of the moon, the stars behind both.</summary>
        const float CloudZ = 16.34f, MoonZ = 16.44f, StarZ = 16.5f;
        /// <summary>Reach (m) of the moon's light on the haze and the silhouettes' rims (_NucleoOpening), as before.</summary>
        const float MoonLightReach = 5.5f;

        NightSkyLook SkyLook => kit.biome?.nightSky ?? new NightSkyLook();

        static Color SkyHex(string[] a, int i, string fallback) =>
            Nucleo.Rendering.NucleoPalette.Hex(a != null && a.Length > i && !string.IsNullOrEmpty(a[i]) ? a[i] : fallback);

        static Material SkyMat(ref Material m, Material from, float mode, int queue)
        {
            if (m == null)
            {
                m = new Material(from); m.SetFloat("_Mote", mode);
                // opaque palette colours, written as they are (no blend: nothing drifts off the palette)
                m.SetFloat("_SrcBlend", 1f); m.SetFloat("_DstBlend", 0f); m.renderQueue = queue;
            }
            return m;
        }

        /// <summary>The moon: at the biome's spot for this scene (else the room's hashed spot), as a quad drawn by
        /// NucleoLight mode 14. Updates <paramref name="x"/> and <paramref name="y"/> to where it stands.</summary>
        void BuildMoon(ref float x, ref float y)
        {
            var look = SkyLook;
            var spot = look.MoonFor(Def.scene);
            if (spot != null) { x = spot.x; y = Grid.H * spot.y; }
            var m = SkyMat(ref moonMat, kit.opening, NightSky.MoonMode, 2992);
            var mc = look.moonColors;
            m.SetColor("_MoonDisc", SkyHex(mc, 0, "e8f4e8")); m.SetColor("_MoonShade", SkyHex(mc, 1, "a8c4a4"));
            m.SetColor("_MoonGlow", SkyHex(mc, 2, "4a8a88")); m.SetColor("_MoonGlowFar", SkyHex(mc, 3, "2a5f6e"));
            float half = look.moonRadius * (1f + look.glowReach) + 0.2f;
            // x: disc share of the quad's half size; y: light from the right (+1) or left (-1), toward the room's middle
            // (the lit side faces the street); z: the wisp's drift; w: lit share of the disc
            m.SetVector("_MoonShape", new Vector4(look.moonRadius / half, x < Grid.W * 0.5f ? 1f : -1f, look.wispSpeed, look.moonLit));
            Put("Moon", Quad(half * 2f, half * 2f), m, new Vector3(x, y, MoonZ), false);
        }

        /// <summary>The cloud groups of the room: each its own shape (seeded by the room and the set's salt), lit from
        /// the moon at <paramref name="moonX"/>, drifting on its own speed (<see cref="SkyDrift"/>).</summary>
        void BuildClouds(float moonX)
        {
            var look = SkyLook;
            var set = look.CloudsFor(Def.scene);
            if (set == null || set.count <= 0) return;
            var m = SkyMat(ref cloudMat, kit.opening, NightSky.CloudMode, 2991);
            var cc = look.cloudColors;
            m.SetColor("_CloudShade", SkyHex(cc, 0, "2a5f6e")); m.SetColor("_CloudBody", SkyHex(cc, 1, "4a8a88")); m.SetColor("_CloudLit", SkyHex(cc, 2, "8fb8a2"));
            int rs = 0; foreach (char ch in Def.id) rs = rs * 31 + ch;
            float span = Grid.W + 50f;
            for (int k = 0; k < set.count; k++)
            {
                int s = rs * 7 + set.salt * 131 + k * 977;
                float w = Mathf.Lerp(set.widthMin, set.widthMax, H01(k, 1, 300 + set.salt));
                float h = Mathf.Lerp(set.heightMin, set.heightMax, H01(k, 2, 300 + set.salt));
                // spread across the room, each in its own slot, so groups never pile into one
                float x = -25f + span * (k + 0.2f + 0.6f * H01(k, 3, 300 + set.salt)) / set.count;
                float y = Grid.H * Mathf.Lerp(set.yFrom, set.yTo, H01(k, 4, 300 + set.salt));
                int side = moonX < -50f ? 1 : (moonX > x ? 1 : -1);
                var cells = NightSky.CloudCells(s, Mathf.RoundToInt(w / NightSky.Cell), Mathf.RoundToInt(h / NightSky.Cell), side);
                var go = Put("Cloud", NightSky.CloudMesh(cells, NightSky.Cell), m, new Vector3(x, y, CloudZ + 0.01f * k), false);
                var d = go.AddComponent<SkyDrift>();
                d.speed = set.speed * (1f + set.speedSpread * (H01(k, 5, 300 + set.salt) - 0.5f) * 2f);
                d.from = -25f; d.to = Grid.W + 25f;
            }
        }

        /// <summary>Stars: still points high on the far sky that twinkle each on its own rate and phase (mode 16).</summary>
        void BuildStars()
        {
            var look = SkyLook;
            var m = SkyMat(ref starMat, kit.opening, NightSky.StarMode, 2991);
            m.SetColor("_StarBright", SkyHex(look.starColors, 0, "e8f4e8")); m.SetColor("_StarDim", SkyHex(look.starColors, 1, "8fb8a2"));
            m.SetFloat("_MoteSize", look.starSize);
            m.SetVector("_StarTwinkle", new Vector4(look.twinkleMin, look.twinkleMax, 0f, 0f));
            var stars = MoteMesh(kit.biome.stars, 57, Grid.H * 0.45f, Grid.H * 0.9f);
            var sv = stars.vertices; var sc = new List<Vector4>(); stars.GetUVs(1, sc);
            for (int i = 0; i < sv.Length; i++)
            {
                int k = i / 4;
                var p = new Vector3(-12f + (Grid.W + 24f) * H01(k, 1, 58), Grid.H * 0.4f + Grid.H * 0.9f * H01(k, 2, 58), StarZ);
                sv[i] = p; sc[i] = new Vector4(p.x, p.y, p.z, sc[i].w);
            }
            stars.vertices = sv; stars.SetUVs(1, sc);
            stars.bounds = new Bounds(new Vector3(Grid.W / 2f, Grid.H, StarZ), new Vector3(Grid.W + 40f, Grid.H * 3f, 4f));
            Put("Stars", stars, m, default, false);
        }
    }

    /// <summary>Drifts a cloud group slowly along x and wraps it past the room's ends (out of view at the sky's depth).
    /// Deterministic: the position is a function of the time since the room was built.</summary>
    public sealed class SkyDrift : MonoBehaviour
    {
        /// <summary>Drift speed (m/s) and the room-space x range it wraps over.</summary>
        public float speed, from, to;
        float x0, t0;

        void Start() { x0 = transform.localPosition.x; t0 = Time.time; }

        void Update()
        {
            float span = Mathf.Max(1f, to - from);
            var p = transform.localPosition;
            p.x = from + Mathf.Repeat(x0 - from + speed * (Time.time - t0), span);
            transform.localPosition = p;
        }
    }
}
