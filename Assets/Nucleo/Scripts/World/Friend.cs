using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The friend (design/concepto.md, Decisiones tras jugar La Grieta): he does not follow; he waits at his camp near the
    /// top of the zone and the giant talks to him. 1.7 m placeholder body with an idle breath that turns to face the giant.
    /// </summary>
    public sealed class Friend : MonoBehaviour
    {
        Transform visual;
        float t;

        /// <summary>Where the giant is, so he can face it (set by the zone each frame).</summary>
        public Vector3 LookAt;

        /// <summary>Builds the placeholder body.</summary>
        public void Build(Material coat, Material skin, Material scarf)
        {
            visual = new GameObject("Body").transform;
            visual.SetParent(transform, false);
            void Part(Mesh m, Material mat, Vector3 p)
            {
                var go = new GameObject("Part");
                go.transform.SetParent(visual, false);
                go.transform.localPosition = p;
                go.AddComponent<MeshFilter>().sharedMesh = m;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            Part(ProcMesh.Rock(301, new Vector3(0.55f, 1.15f, 0.45f), 1, 0.05f), coat, new Vector3(0, 0.75f, 0));
            Part(ProcMesh.Rock(302, new Vector3(0.3f, 0.32f, 0.3f), 1, 0.04f), skin, new Vector3(0.04f, 1.5f, 0));
            Part(ProcMesh.Rock(303, new Vector3(0.38f, 0.3f, 0.4f), 1, 0.05f), coat, new Vector3(-0.03f, 1.58f, 0));
            Part(ProcMesh.Rock(304, new Vector3(0.42f, 0.12f, 0.42f), 1, 0.05f), scarf, new Vector3(0, 1.3f, 0));
            Part(ProcMesh.Rock(305, new Vector3(0.16f, 0.4f, 0.16f), 0, 0.05f), coat, new Vector3(0.08f, 0.18f, -0.1f));
            Part(ProcMesh.Rock(306, new Vector3(0.16f, 0.4f, 0.16f), 0, 0.05f), coat, new Vector3(-0.08f, 0.18f, 0.1f));
        }

        void Update()
        {
            t += Time.deltaTime;
            if (visual == null) return;
            visual.localPosition = new Vector3(0, Mathf.Sin(t * 1.4f) * 0.015f, 0);
            float dir = LookAt.x >= transform.position.x ? 1f : -1f;
            visual.localScale = new Vector3(Mathf.MoveTowards(visual.localScale.x, dir, Time.deltaTime * 6f), 1, 1);
        }
    }
}
