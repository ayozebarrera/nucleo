using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The friend (design/progresion-y-mapa.md: "te sigue y abre cosas", not playable yet). Follows the giant along the
    /// path it walked, a little behind, and can be sent to a point (a mechanism) to work it. 1.7 m tall placeholder.
    /// </summary>
    public sealed class Friend : MonoBehaviour
    {
        readonly Queue<Vector3> trail = new();
        Transform visual;
        float bob;
        Vector3? task; float taskTime; System.Action onTask;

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

        /// <summary>Puts the friend next to <paramref name="p"/> (room change) and clears the trail.</summary>
        public void Place(Vector3 p) { trail.Clear(); transform.position = p + new Vector3(0, 0, 0.7f); task = null; }

        /// <summary>Records where the giant is (called every frame).</summary>
        public void Record(Vector3 giantFeet) => trail.Enqueue(giantFeet + new Vector3(0, 0, 0.7f));

        /// <summary>Sends the friend to work something at <paramref name="p"/>; <paramref name="done"/> runs when finished.</summary>
        public void DoTask(Vector3 p, System.Action done) { if (task == null) { task = p; taskTime = -1f; onTask = done; } }

        /// <summary>True while busy with a task.</summary>
        public bool Busy => task != null;

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3 target;
            if (task != null)
            {
                // Walk there along the floor (never fly): same height as now until the ground under the target is found.
                target = task.Value;
                if (Physics.Raycast(new Vector3(target.x, transform.position.y + 1.5f, 0f), Vector3.down, out RaycastHit hit, 6f, 1))
                    target = new Vector3(target.x, hit.point.y, target.z);
                else target = new Vector3(target.x, transform.position.y, target.z);
                if (Vector3.Distance(transform.position, target) < 0.3f)
                {
                    if (taskTime < 0f) taskTime = Time.time;
                    if (Time.time - taskTime > 0.9f) { var cb = onTask; task = null; cb?.Invoke(); }
                }
            }
            else
            {
                // Stay ~1.8 m of path behind: drop trail points until the oldest is far enough.
                while (trail.Count > 40) trail.Dequeue();
                target = trail.Count > 0 ? trail.Peek() : transform.position;
                if (trail.Count > 0 && Vector3.Distance(transform.position, target) < 0.2f) trail.Dequeue();
            }
            Vector3 d = target - transform.position;
            float speed = task != null ? 6f : Mathf.Clamp(d.magnitude * 4f, 0f, 7f);
            Vector3 step = Vector3.ClampMagnitude(d, speed * dt);
            transform.position += step;
            bob += step.magnitude * 9f;
            if (visual != null)
            {
                visual.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(bob)) * 0.06f, 0);
                if (Mathf.Abs(step.x) > 0.001f) visual.localScale = new Vector3(Mathf.Sign(step.x), 1, 1);
            }
        }
    }
}
