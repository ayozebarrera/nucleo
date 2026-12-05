using System.Collections.Generic;
using Nucleo.Rendering;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The room's emitters' light (luces-emisor, 2026-12-05; design/arte/luz-zonas.md "Luz desde el emisor"): a lamp, a
    /// crystal cluster, a brazier glows as its own silhouette grown in flat steps (EmitterLight), and throws a low band of
    /// light on the ground at its foot. Replaces the round three-ring halos (NucleoLight mode 7) on every emitter; the Aguas
    /// muertas' algae, pods and jellies glow the same way (RoomDressing.Drowned.cs, halos-agua).
    /// </summary>
    public sealed partial class RoomView
    {
        readonly Dictionary<string, Material> emitterMats = new Dictionary<string, Material>();

        /// <summary>The emitter light material of that kind and colour at a share <paramref name="k"/> of its strength
        /// (shared by every emitter of the room with the same values; each one's rhythm is in its mesh).
        /// <paramref name="current"/>: the water current of the strand it lights (NucleoToon _Current), so the light sways
        /// with it.</summary>
        Material EmitterMat(string kind, string hex, float k = 1f, bool opaque = false, float current = 0f)
        {
            string key = kind + "|" + hex + "|" + Mathf.RoundToInt(k * 100f) + (opaque ? "|o" : "") + (current > 0f ? "|c" + Mathf.RoundToInt(current * 1000f) : "");
            if (emitterMats.TryGetValue(key, out var m) && m != null) return m;
            var def = EmitterLight.Def(kind);
            m = EmitterLight.Material(kit.fog, hex, def, opaque);
            if (current > 0f) m.SetFloat("_Current", current);
            if (!opaque) m.SetFloat("_Intensity", def.intensity * k);
            emitterMats[key] = m;
            return m;
        }

        /// <summary>
        /// The glow of <paramref name="emitter"/> (put in the room): its front silhouette (points at or above
        /// <paramref name="minY"/>, room space) grown in the steps of <paramref name="kind"/>, put
        /// <paramref name="back"/> m behind it so it lights what is behind, not the emitter's face.
        /// </summary>
        GameObject SilhouetteGlow(string name, GameObject emitter, string kind, string hex, float k, float back, float minY = float.MinValue, float scale = 1f)
        {
            if (emitter == null || kit.fog == null) return null;
            var pts = EmitterLight.FrontPoints(emitter, transform, minY);
            return SilhouetteGlow(name, pts, emitter.transform.localPosition.z + back, kind, hex, k, scale);
        }

        /// <summary>The glow of a silhouette given as front points in room space (x, y) at depth <paramref name="z"/>.</summary>
        GameObject SilhouetteGlow(string name, List<Vector2> pts, float z, string kind, string hex, float k, float scale = 1f)
        {
            if (pts.Count < 3 || kit.fog == null) return null;
            var outline = EmitterLight.Silhouette(pts, out var c);
            var def = EmitterLight.Def(kind);
            var at = new Vector3(c.x, c.y, z);
            var mesh = EmitterLight.Glow(EmitterLight.Around(outline, c), Vector2.zero, def, EmitterLight.Rhythm(at, def), scale);
            return Put(name, mesh, EmitterMat(kind, hex, k), at, false);
        }

        /// <summary>The light an emitter throws on the ground at <paramref name="foot"/> (room space, the floor line): a low
        /// ragged band in the steps of <paramref name="kind"/>, just in front of what stands there.</summary>
        GameObject GroundLight(string name, Vector3 foot, string kind, string hex, float k, float widthK = 1f)
        {
            var def = EmitterLight.Def(kind);
            if (def.poolSteps == null || def.poolSteps.Length == 0 || kit.fog == null) return null;
            var mesh = EmitterLight.Pool(def.poolHalfWidth * widthK, def.poolHeight, def, EmitterLight.Rhythm(foot, def), seed + Mathf.RoundToInt(foot.x * 7f));
            return Put(name, mesh, EmitterMat(kind, hex, k), foot, false);
        }
    }
}
