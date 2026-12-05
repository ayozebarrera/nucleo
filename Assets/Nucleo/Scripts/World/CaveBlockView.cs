using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The body of one G11 cave-in block (design/combate/jefes-mecanicas.md, G11; rules in <see cref="GuardianArena"/>):
    /// a lump of the guardian's dark corrupted stone with a few loose stones on top, solid (Default layer, the hero's
    /// ground) while its <see cref="CaveBlock"/> says so. Cracking: glowing seams grow across its face, it trembles and
    /// sheds grit; crumbling: it sinks and breaks up. No collider while Waiting (it landed on the hero) or crumbling.
    /// </summary>
    public sealed class CaveBlockView : MonoBehaviour
    {
        Transform look;
        Transform[] seams;
        BoxCollider box;
        float gritT;
        Vector3 basePos;

        /// <summary>True while its collider is on.</summary>
        public bool Solid => box != null && box.enabled;
        /// <summary>Set once its crumbling effects have played.</summary>
        public bool Crumbled { get; set; }

        /// <summary>Builds the block for <paramref name="b"/> with <paramref name="stone"/> and the crack glow.</summary>
        public void Build(CaveBlock b, Material stone, Material crack, int seed, Material crystal = null)
        {
            basePos = new Vector3(b.x, b.y, 0f);
            transform.position = basePos;
            look = new GameObject("Rubble").transform;
            look.SetParent(transform, false);
            float w = b.halfWidth * 2f, h = b.height;
            Part(look, ProcMesh.Rock(seed, new Vector3(w * 1.05f, h * 1.05f, 2.0f), 1, 0.16f, 0.9f), stone, new Vector3(0f, h * 0.5f, 0.2f), Quaternion.Euler(0f, 0f, ProcMesh.Hash(seed, 0, 0, 5) * 4f));
            // a flat, wider top slab: the standable face reads at a glance (mossy top and rim from the material)
            Part(look, ProcMesh.Rock(seed + 40, new Vector3(w * 1.15f, 0.42f, 2.1f), 1, 0.1f, 0.9f), stone, new Vector3(0f, h - 0.2f, 0.2f), Quaternion.identity);
            // a faint magenta vein of the guardian's corruption, always lit (the cracks of the warning grow from it)
            Part(look, ProcMesh.Spike(seed + 41, h * 0.75f, 0.07f), crack, new Vector3(w * 0.12f, h * 0.1f, -1.08f), Quaternion.Euler(0f, 0f, -8f));
            for (int i = 0; i < 3; i++) // loose stones on the top and at the foot
            {
                float sx = (i - 1) * w * 0.32f + ProcMesh.Hash(seed, i, 1, 5) * 0.1f;
                bool top = i != 1;
                Part(look, ProcMesh.Rock(seed + 3 + i, Vector3.one * (top ? 0.42f : 0.5f), 1, 0.25f), stone,
                    new Vector3(sx, top ? h - 0.02f : 0.18f, top ? 0.1f - i * 0.15f : -0.75f), Quaternion.Euler(0f, 0f, i * 37f));
            }
            if (crystal != null) // corruption shards stuck in the rubble: it came down from the guardian's blow
                for (int i = 0; i < 2; i++)
                    Part(look, ProcMesh.Spike(seed + 30 + i, 0.55f - i * 0.12f, 0.13f), crystal,
                        new Vector3((i == 0 ? -0.3f : 0.38f) * w, h * 0.92f, -0.2f + i * 0.3f), Quaternion.Euler(0f, 0f, i == 0 ? 24f : -32f));
            seams = new Transform[3];
            for (int i = 0; i < seams.Length; i++)
            {
                var r = Part(look, ProcMesh.Spike(seed + 10 + i, h * 0.85f, 0.09f), crack,
                    new Vector3((i - 1) * w * 0.28f, h * (0.85f - 0.1f * i), -1.12f), Quaternion.Euler(0f, 0f, 170f + (i - 1) * 22f));
                seams[i] = r.transform;
                seams[i].localScale = new Vector3(1f, 0f, 1f);
            }
            var col = new GameObject("Solid");
            col.transform.SetParent(transform, false);
            col.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
            box = col.AddComponent<BoxCollider>();
            box.size = new Vector3(w, h, 3f);
            box.enabled = b.Solid;
        }

        static MeshRenderer Part(Transform parent, Mesh m, Material mat, Vector3 at, Quaternion rot)
        {
            var go = new GameObject(m != null ? m.name : "Part");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at; go.transform.localRotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            return r;
        }

        /// <summary>Shows the block's state: collider, cracks (<paramref name="crackK"/> 0..1), trembling, crumbling.</summary>
        public void Show(CaveBlock b, float crackK, float dt)
        {
            if (box != null) box.enabled = b.Solid;
            float k = b.phase == CaveBlockPhase.Crumbling ? 1f : crackK;
            // seams grow in three steps (stepped, like every glow of the game)
            float step = Mathf.Ceil(k * 3f) / 3f;
            for (int i = 0; i < seams.Length; i++) seams[i].localScale = new Vector3(1f, step >= (i + 1) / 3f - 0.01f ? 1f : 0f, 1f);
            Vector3 shake = Vector3.zero;
            if (crackK > 0f && b.phase != CaveBlockPhase.Crumbling)
            {
                shake = new Vector3(Mathf.Sin(Time.time * 47f), Mathf.Sin(Time.time * 31f) * 0.3f, 0f) * 0.035f * crackK;
                gritT -= dt;
                if (gritT <= 0f && ZoneGame.Current != null)
                {
                    gritT = Mathf.Lerp(0.5f, 0.18f, crackK);
                    ZoneGame.Current.Fx.Play("dust-poof", basePos + new Vector3(Random.Range(-b.halfWidth, b.halfWidth), 0.05f, 0f), 0.35f + 0.25f * crackK);
                }
            }
            if (b.phase == CaveBlockPhase.Crumbling)
            {
                float c = Mathf.Clamp01(b.crumbleT / 0.3f);
                look.localScale = new Vector3(1f + 0.15f * c, Mathf.Max(0.05f, 1f - c), 1f + 0.1f * c);
            }
            transform.position = basePos + shake;
        }
    }
}
