using UnityEngine;

namespace Nucleo.VisualTest
{
    /// <summary>
    /// The stone giant, assembled from procedural boulders (no face, heavy gorilla-like stance), facing +x.
    /// Arms are posed with analytic two-bone IK towards a fist target; <see cref="Pose"/> plays the
    /// idle → raise → slam → recover strike for the visual test.
    /// </summary>
    public sealed class StoneGiant : MonoBehaviour
    {
        const float UpperLen = 1.8f, ForeLen = 1.9f;
        static readonly Vector2 ShoulderLocal = new(0.35f, 2.0f);
        const float HipHeight = 2.1f;

        Transform body;
        Arm front, back;
        Vector2 idleFront = new(1.6f, 0.55f), idleBack = new(1.0f, 0.6f);
        Vector2 raised = new(-0.4f, 7.1f), impactLocal = new(2.8f, 0.55f);

        /// <summary>World point where the front fist meets the ground on impact.</summary>
        public Vector3 ImpactPoint => transform.TransformPoint(new Vector3(impactLocal.x, 0.05f, -1.0f));

        sealed class Arm { public Transform upper, fore; public float z; }

        /// <summary>Builds the body from boulders. <paramref name="stone"/> carries moss on up-facing faces.</summary>
        public void Build(Material stone, Material stoneDark, Material glow)
        {
            int seed = 100;
            Transform Rock(Transform parent, Vector3 pos, Vector3 size, Material m, float rough = 0.2f, int sub = 1)
            {
                var go = new GameObject("Boulder");
                go.transform.SetParent(parent, false);
                go.transform.localPosition = pos;
                go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(seed++, size, sub, rough);
                go.AddComponent<MeshRenderer>().sharedMaterial = m;
                return go.transform;
            }

            // Legs (static): thighs and feet, the far one darker.
            Rock(transform, new Vector3(-0.1f, 1.35f, 0.55f), new Vector3(1.0f, 1.5f, 0.9f), stoneDark);
            Rock(transform, new Vector3(0.25f, 0.35f, 0.55f), new Vector3(1.4f, 0.75f, 1.0f), stoneDark, 0.15f);
            Rock(transform, new Vector3(0.05f, 1.35f, -0.55f), new Vector3(1.05f, 1.5f, 0.95f), stone);
            Rock(transform, new Vector3(0.4f, 0.35f, -0.55f), new Vector3(1.5f, 0.75f, 1.05f), stone, 0.15f);

            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            body.localPosition = new Vector3(0, HipHeight, 0);
            Rock(body, new Vector3(0f, 0.25f, 0f), new Vector3(1.6f, 1.2f, 1.5f), stone);
            Rock(body, new Vector3(0.2f, 1.35f, 0f), new Vector3(2.2f, 1.9f, 1.9f), stone, 0.22f, 2);
            Rock(body, new Vector3(-0.3f, 2.25f, 0.05f), new Vector3(1.6f, 1.0f, 1.7f), stone, 0.25f);
            Rock(body, new Vector3(1.05f, 2.2f, -0.05f), new Vector3(0.85f, 0.8f, 0.8f), stone, 0.18f);
            // The heart of the giant: a warm crack of light on the visible flank.
            Rock(body, new Vector3(0.55f, 1.35f, -0.92f), new Vector3(0.32f, 0.42f, 0.2f), glow, 0.1f, 0);

            front = MakeArm(stone, -1.0f, Rock);
            back = MakeArm(stoneDark, 1.0f, Rock);
            Pose(0f, 1e6f);
        }

        Arm MakeArm(Material m, float z, System.Func<Transform, Vector3, Vector3, Material, float, int, Transform> rock)
        {
            var a = new Arm { z = z };
            a.upper = new GameObject("UpperArm").transform; a.upper.SetParent(transform, false);
            a.fore = new GameObject("Forearm").transform; a.fore.SetParent(transform, false);
            rock(a.upper, new Vector3(0, -UpperLen * 0.45f, 0), new Vector3(0.85f, UpperLen + 0.35f, 0.8f), m, 0.18f, 1);
            rock(a.fore, new Vector3(0, -ForeLen * 0.4f, 0), new Vector3(0.75f, ForeLen, 0.75f), m, 0.18f, 1);
            rock(a.fore, new Vector3(0, -ForeLen - 0.05f, 0), new Vector3(1.15f, 1.0f, 1.05f), m, 0.2f, 1);
            return a;
        }

        static float Smooth(float a, float b, float t) { t = Mathf.Clamp01((t - a) / (b - a)); return t * t * (3 - 2 * t); }

        /// <summary>Poses the giant at timeline time <paramref name="t"/> for a strike landing at <paramref name="impactTime"/>.</summary>
        public void Pose(float t, float impactTime)
        {
            float ti = impactTime;
            float breathe = Mathf.Sin(t * 1.6f) * 0.04f;
            float lean = -6f;
            Vector2 target = idleFront;

            float raise = Smooth(ti - 1.0f, ti - 0.3f, t);
            float slamK = Mathf.Clamp01((t - (ti - 0.15f)) / 0.15f); slamK *= slamK; // accelerating fall
            float recover = Smooth(ti + 0.7f, ti + 1.7f, t);

            if (t < ti - 0.15f)
            {
                target = Vector2.Lerp(idleFront, raised, raise);
                lean = Mathf.Lerp(-6f, 8f, raise);
            }
            else if (t < ti)
            {
                target = Vector2.Lerp(raised, impactLocal, slamK);
                lean = Mathf.Lerp(8f, -25f, slamK);
            }
            else
            {
                float bounce = Mathf.Exp(-(t - ti) * 6f) * Mathf.Sin((t - ti) * 20f) * 0.06f;
                target = Vector2.Lerp(impactLocal, idleFront, recover) + new Vector2(0, Mathf.Max(0, bounce));
                lean = Mathf.Lerp(-25f, -6f, recover) + bounce * 20f;
            }

            body.localPosition = new Vector3(0, HipHeight + breathe, 0);
            body.localRotation = Quaternion.Euler(0, 0, lean);
            Solve(front, target);
            Solve(back, idleBack + new Vector2(lean * -0.01f, 0));
        }

        void Solve(Arm arm, Vector2 target)
        {
            Vector3 s3 = body.localPosition + body.localRotation * new Vector3(ShoulderLocal.x, ShoulderLocal.y, 0);
            Vector2 s = new(s3.x, s3.y);
            Vector2 d = target - s;
            float c = Mathf.Clamp(d.magnitude, 0.3f, UpperLen + ForeLen - 0.01f);
            Vector2 dir = d.normalized;
            float cosA = Mathf.Clamp((UpperLen * UpperLen + c * c - ForeLen * ForeLen) / (2 * UpperLen * c), -1f, 1f);
            float alpha = Mathf.Acos(cosA);
            // Two elbow solutions; the elbow points back (-x), like a knuckle-walker.
            Vector2 e1 = s + Rotate(dir, alpha) * UpperLen, e2 = s + Rotate(dir, -alpha) * UpperLen;
            Vector2 e = e1.x < e2.x ? e1 : e2;
            Vector2 tgt = s + dir * c;
            arm.upper.localPosition = new Vector3(s.x, s.y, arm.z);
            arm.upper.localRotation = Quaternion.Euler(0, 0, AngleFromDown(e - s));
            arm.fore.localPosition = new Vector3(e.x, e.y, arm.z);
            arm.fore.localRotation = Quaternion.Euler(0, 0, AngleFromDown(tgt - e));
        }

        static Vector2 Rotate(Vector2 v, float a) => new(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));
        // Rotation about z that turns (0,-1) into v: Euler z = θ maps (0,-1) to (sin θ, -cos θ).
        static float AngleFromDown(Vector2 v) => Mathf.Atan2(v.x, -v.y) * Mathf.Rad2Deg;
    }
}
