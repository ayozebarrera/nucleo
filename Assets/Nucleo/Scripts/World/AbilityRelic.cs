using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// A new power waiting in the world (design/progresion-y-mapa.md, "Poderes: reliquia y explicación"): a crystal of the
    /// planet's light, amber with a teal heart, a soft halo and a few motes, bobbing and turning slowly. It rises out of
    /// what gave it (an altar, a healed root, a node) and can only be taken once it has settled. Taking it is what grants
    /// the ability; <see cref="ZoneGame"/> checks the overlap and runs the pickup (pause, flourish, panel).
    /// </summary>
    public sealed class AbilityRelic : MonoBehaviour
    {
        /// <summary>Seconds it takes to rise and settle (it cannot be taken before).</summary>
        public const float RiseSeconds = 1.2f;

        static readonly Color[] MotePalette =
        {
            NucleoPalette.Hex("f2d27a"), NucleoPalette.Hex("f5b45c"), NucleoPalette.Hex("fffbe3"), NucleoPalette.Hex("4fd0c4"), NucleoPalette.Hex("e8fff8"),
        };

        /// <summary>Ability key it grants.</summary>
        public string Key { get; private set; }

        Vector3 rest, from;
        float bornAt, nextMotes;
        Transform crystal;
        Fx fx;

        /// <summary>True once it has settled and can be taken.</summary>
        public bool Ready => Time.time - bornAt >= RiseSeconds;

        /// <summary>World bounds the golem has to touch.</summary>
        public Bounds Bounds => new(transform.position, new Vector3(0.9f, 1.1f, 3f));

        /// <summary>Builds the relic: it rises from <paramref name="start"/> to <paramref name="restAt"/> (world), or
        /// appears settled when <paramref name="rise"/> is false (a relic left behind, after a reload).</summary>
        public void Init(string key, Vector3 restAt, Vector3 start, bool rise, RoomKit kit, Material halo, Fx effects)
        {
            Key = key; rest = restAt; from = rise ? start : restAt; fx = effects;
            bornAt = rise ? Time.time : Time.time - RiseSeconds;
            transform.position = from;
            int s = key.GetHashCode();
            crystal = new GameObject("Crystal").transform;
            crystal.SetParent(transform, false);
            // Amber bipyramid (two spikes base to base) with a small teal heart showing through.
            Part("Up", ProcMesh.Spike(s, 0.55f, 0.24f), kit.altar, new Vector3(0f, 0.02f, 0f), Quaternion.identity);
            Part("Down", ProcMesh.Spike(s + 1, 0.42f, 0.24f), kit.altar, new Vector3(0f, 0.04f, 0f), Quaternion.Euler(180f, 0f, 0f));
            Part("Heart", ProcMesh.Spike(s + 2, 0.3f, 0.12f), kit.save, new Vector3(0f, -0.06f, -0.12f), Quaternion.Euler(0f, 0f, 8f));
            // Two small chips orbiting with it.
            Part("Chip", ProcMesh.Spike(s + 3, 0.16f, 0.06f), kit.altar, new Vector3(0.38f, 0.1f, 0f), Quaternion.Euler(0f, 0f, -25f));
            Part("Chip", ProcMesh.Spike(s + 4, 0.13f, 0.05f), kit.save, new Vector3(-0.34f, -0.12f, 0f), Quaternion.Euler(0f, 0f, 30f));
            if (halo != null)
            {
                // its light (luces-emisor): the bipyramid's own outline grown in the relic's flat steps behind it, never a
                // disc; it bobs with the relic but does not turn with the crystal
                var def = EmitterLight.Def("relic");
                var pts = new System.Collections.Generic.List<Vector2>();
                foreach (var mf in crystal.GetComponentsInChildren<MeshFilter>())
                    if (mf.name == "Up" || mf.name == "Down")
                        pts.AddRange(EmitterLight.FrontPoints(mf.sharedMesh, Matrix4x4.TRS(mf.transform.localPosition, mf.transform.localRotation, Vector3.one)));
                var outline = EmitterLight.Silhouette(pts, out var c);
                var h = new GameObject("Halo");
                h.transform.SetParent(transform, false);
                h.transform.localPosition = new Vector3(c.x, c.y, 0.4f);
                h.AddComponent<MeshFilter>().sharedMesh = EmitterLight.Glow(EmitterLight.Around(outline, c), Vector2.zero, def, EmitterLight.Rhythm(restAt, def));
                h.AddComponent<MeshRenderer>().sharedMaterial = halo;
            }
            Update();
        }

        void Part(string name, Mesh mesh, Material m, Vector3 local, Quaternion rot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(crystal, false);
            go.transform.localPosition = local; go.transform.localRotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
        }

        void Update()
        {
            float k = Mathf.Clamp01((Time.time - bornAt) / RiseSeconds);
            float e = 1f - (1f - k) * (1f - k) * (1f - k); // ease out: it slows as it settles
            // a hover (pulsos-propios): slow rise, weighted drop, a small settle; in time with its light (same instance)
            float bob = Pulses.Hover(Time.timeSinceLevelLoad, Pulses.Instance(rest, EmitterLight.Def("relic")), Pulses.Def("relicBob")) * k;
            transform.position = Vector3.Lerp(from, rest, e) + new Vector3(0f, bob, 0f);
            transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, e);
            if (crystal != null) crystal.localRotation = Quaternion.Euler(0f, Time.time * 50f, 0f);
            if (fx != null && Time.time >= nextMotes)
            {
                nextMotes = Time.time + 0.9f;
                fx.Motes(new Bounds(transform.position, new Vector3(0.9f, 0.7f, 0.2f)), 3, MotePalette, -1.2f, Mathf.RoundToInt(Time.time * 10f));
            }
        }
    }
}
