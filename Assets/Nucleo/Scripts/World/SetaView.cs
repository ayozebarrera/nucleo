using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The body of one B10 arena mushroom (design/combate/jefes-mecanicas.md, B10; rules in <see cref="ForestArena"/>):
    /// the living 'm' mushroom's look (teal glowing stem, cap with pale spots), sprouting out of a bulge of soil that
    /// rises first with teal spores drifting up (the telegraph). Never solid; the doe checks the bounce.
    /// </summary>
    public sealed class SetaView : MonoBehaviour
    {
        Transform bulge, plant, cap;
        readonly Transform[] motes = new Transform[6];
        float squashT = -1f, height;
        bool puffed, popped;

        /// <summary>Builds the mushroom at (<paramref name="x"/>, <paramref name="floorY"/>), hidden.</summary>
        public void Build(float x, float floorY, float width, float capTop, Material capMat, Material stemMat, Material spotMat, Material soilMat, int seed)
        {
            height = capTop;
            transform.position = new Vector3(x, floorY, 0.1f);
            bulge = Part(transform, ProcMesh.Rock(seed, new Vector3(width * 0.9f, 0.7f, 1.6f), 1, 0.25f, 0.9f), soilMat, Vector3.zero, Quaternion.identity).transform;
            plant = new GameObject("Seta").transform;
            plant.SetParent(transform, false);
            Part(plant, ProcMesh.Rock(seed + 1, new Vector3(0.55f, capTop - 0.2f, 0.55f), 1, 0.1f), stemMat, new Vector3(0f, (capTop - 0.2f) * 0.5f, 0.1f), Quaternion.identity);
            cap = Part(plant, ProcMesh.Rock(seed + 2, new Vector3(width, 0.8f, 1.8f), 1, 0.1f, 0.85f), capMat, new Vector3(0f, capTop - 0.4f, 0.1f), Quaternion.identity).transform;
            for (int i = 0; i < 4; i++)
                Part(cap, ProcMesh.Rock(seed + 5 + i, new Vector3(0.2f, 0.09f, 0.2f), 0, 0.05f), spotMat,
                    new Vector3((i - 1.5f) * width * 0.22f, 0.3f, i % 2 == 0 ? -0.45f : 0.35f), Quaternion.identity);
            for (int i = 0; i < motes.Length; i++)
                motes[i] = Part(transform, ProcMesh.Rock(seed + 20 + i, Vector3.one * 0.12f, 0, 0.2f), stemMat, Vector3.zero, Quaternion.identity).transform;
            Show(SetaPhase.Hidden, 0f, 0f, 0f);
        }

        static MeshRenderer Part(Transform parent, Mesh m, Material mat, Vector3 at, Quaternion rot)
        {
            var go = new GameObject("Part");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at; go.transform.localRotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            return r;
        }

        /// <summary>The golem bounced on it: a quick squash of the cap.</summary>
        public void Squash() => squashT = 0f;

        /// <summary>Shows the spot's phase: the bulge (<paramref name="bulgeK"/>), the spores, the plant (<paramref name="growK"/>).</summary>
        public void Show(SetaPhase phase, float bulgeK, float growK, float t)
        {
            bool warning = phase == SetaPhase.Warning || phase == SetaPhase.Waiting;
            // the bulge swells in steps and trembles while it waits
            float b = Mathf.Ceil(bulgeK * 3f) / 3f;
            bulge.gameObject.SetActive(b > 0.01f);
            bulge.localScale = new Vector3(0.6f + 0.4f * b, Mathf.Max(0.01f, b), 0.8f + 0.2f * b);
            bulge.localPosition = new Vector3(warning ? Mathf.Sin(Time.time * 37f) * 0.03f * b : 0f, -0.05f, 0f);
            for (int i = 0; i < motes.Length; i++)
            {
                motes[i].gameObject.SetActive(warning);
                if (!warning) continue;
                float u = Mathf.Repeat(Time.time * 0.7f + i / (float)motes.Length, 1f);
                motes[i].localPosition = new Vector3(Mathf.Sin(i * 2.3f + u * 4f) * 0.7f, 0.2f + u * 2.2f, -0.3f + (i % 3) * 0.2f);
                motes[i].localScale = Vector3.one * (1f - u) * 1.2f;
            }
            if (warning && !puffed && ZoneGame.Current != null) { puffed = true; ZoneGame.Current.Fx.Play("dust-poof", transform.position, 0.6f); }
            if (phase == SetaPhase.Growing && !popped && ZoneGame.Current != null)
            {
                popped = true;
                ZoneGame.Current.Fx.Play("dust-poof", transform.position + Vector3.up * 0.3f, 1.1f);
                Nucleo.Audio.NucleoAudio.Current?.Play("crust_dissolve", transform.position, 0.5f, 0.3f);
            }
            plant.gameObject.SetActive(growK > 0.001f);
            // grows with an overshoot (a springy pop), shrinks flat when wilting
            float g = phase == SetaPhase.Growing ? growK + Mathf.Sin(growK * Mathf.PI) * 0.25f : growK;
            float sq = 1f;
            if (squashT >= 0f)
            {
                squashT += Time.deltaTime;
                sq = squashT < 0.08f ? Mathf.Lerp(1f, 0.6f, squashT / 0.08f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((squashT - 0.08f) / 0.25f));
                if (squashT > 0.35f) squashT = -1f;
            }
            plant.localScale = new Vector3(Mathf.Max(0.01f, g) / Mathf.Sqrt(sq), Mathf.Max(0.01f, g) * sq, Mathf.Max(0.01f, g));
        }
    }
}
