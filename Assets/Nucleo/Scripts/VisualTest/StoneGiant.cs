using System.Collections.Generic;
using UnityEngine;

namespace Nucleo.VisualTest
{
    /// <summary>
    /// The stone giant, built from the parts of the CC-BY "Golem" model (Darwin Yamamoto, see Assets/Art/CREDITS.md).
    /// Teeth and club are dropped (the concept wants no expressive face); the free arm is duplicated, mirrored, for the
    /// far side and both arms are lengthened (knuckle-walker). The arms are posed with two-bone IK and the body leans
    /// and crouches about the hips; <see cref="Pose"/> plays idle → raise → slam → recover. Faces +x.
    /// All pose numbers are in the model's own units (feet at y = -1.5, about 2.7 units tall).
    /// </summary>
    public sealed class StoneGiant : MonoBehaviour
    {
        // Part ids in Golem.obj.txt (see production/qa/evidence/prueba-visual-02 for the part map).
        // Simplified for reading at ~2.4 m on screen: no club arm, no back spikes, bands, toes or fingers.
        static readonly HashSet<string> Dropped = new() { "part29", "part39", "part30", "part32", "part15", "part17",
            "part18", "part19", "part20", "part21", "part22", "part23", "part24", "part25", "part26", "part27" };
        static readonly HashSet<string> UpperArm = new() { "part02", "part08", "part15", "part17" };
        static readonly HashSet<string> Forearm = new() { "part01", "part09", "part31", "part10", "part24", "part25", "part26", "part27" };
        static readonly HashSet<string> Body = new() { "part07", "part11", "part28", "part30", "part32", "part33" };

        const float FeetY = -1.5f;
        const float ArmScale = 1.3f;
        static readonly Vector3 Hip = new(-0.05f, -0.3f, 0f);
        static readonly Vector3 Shoulder = new(-0.32f, 0.62f, -0.8f);
        static readonly Vector3 Elbow = new(-0.31f, 0.0f, -0.8f);
        static readonly Vector2 Hand = new(-0.43f, -0.69f);
        static readonly float UpperLen = (new Vector2(Elbow.x, Elbow.y) - new Vector2(Shoulder.x, Shoulder.y)).magnitude * ArmScale;
        static readonly float ForeLen = (Hand - new Vector2(Elbow.x, Elbow.y)).magnitude * ArmScale;
        static readonly float UpperRest = AngleFromDown(new Vector2(Elbow.x - Shoulder.x, Elbow.y - Shoulder.y));
        static readonly float ForeRest = AngleFromDown(Hand - new Vector2(Elbow.x, Elbow.y));

        Transform model, body;
        Arm front, back;
        readonly Vector2 idleFront = new(0.75f, -1.0f), idleBack = new(0.45f, -1.05f);
        readonly Vector2 raised = new(0.2f, 2.0f), impactLocal = new(1.75f, -1.34f);

        sealed class Arm { public Transform upper, fore; public float z; }

        /// <summary>World point where the front fist meets the ground on impact.</summary>
        public Vector3 ImpactPoint => model.TransformPoint(new Vector3(-impactLocal.x, FeetY, Shoulder.z));

        /// <summary>World height of the giant (for framing).</summary>
        public float Height => 2.7f * transform.lossyScale.y;

        /// <summary>Builds the giant from the golem parts. <paramref name="stone"/> is used for the near side, <paramref name="stoneDark"/> for the far arm.</summary>
        public void Build(TextAsset golemObj, Material stone, Material stoneDark, Material core)
        {
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            model.localPosition = new Vector3(0, -FeetY, 0);
            model.localScale = new Vector3(-1, 1, 1); // the golem faces -x in its file
            body = Pivot("Body", model, Hip);
            front = new Arm { z = Shoulder.z, upper = Pivot("FrontUpper", model, Shoulder), fore = Pivot("FrontFore", model, Elbow) };
            back = new Arm { z = -Shoulder.z, upper = Pivot("BackUpper", model, Shoulder), fore = Pivot("BackFore", model, Elbow) };
            // The far arm is the near one mirrored in z about its own pivot.
            Transform backUpperM = Mirror(back.upper), backForeM = Mirror(back.fore);
            foreach (Transform t in new[] { front.upper, front.fore, back.upper, back.fore }) t.localScale = Vector3.one * ArmScale;

            foreach (var p in ObjLoader.Load(golemObj.text, "Golem"))
            {
                if (Dropped.Contains(p.Name)) continue;
                if (UpperArm.Contains(p.Name)) { Add(p, front.upper, Shoulder, stone); Add(p, backUpperM, Shoulder, stoneDark); }
                else if (Forearm.Contains(p.Name)) { Add(p, front.fore, Elbow, stone); Add(p, backForeM, Elbow, stoneDark); }
                else if (Body.Contains(p.Name)) Add(p, body, Hip, stone);
                else Add(p, model, Vector3.zero, stone); // legs and hips stay planted
            }
            // The core: the giant's accent colour, a warm stone glowing on the chest (visible flank).
            var gem = new GameObject("Core");
            gem.transform.SetParent(body, false);
            gem.transform.localPosition = new Vector3(-0.35f, 0.35f, -0.42f) - Hip;
            gem.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(77, new Vector3(0.22f, 0.26f, 0.12f), 0, 0.1f);
            gem.AddComponent<MeshRenderer>().sharedMaterial = core;
            Pose(0f, 1e6f);
        }

        static Transform Pivot(string name, Transform parent, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        static Transform Mirror(Transform pivot)
        {
            var m = new GameObject("Mirror").transform;
            m.SetParent(pivot, false);
            m.localScale = new Vector3(1, 1, -1);
            return m;
        }

        static void Add(ObjLoader.Part p, Transform parent, Vector3 pivotModel, Material m)
        {
            var go = new GameObject(p.Name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = -pivotModel;
            go.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
            var mats = new Material[p.Materials.Count];
            for (int i = 0; i < mats.Length; i++) mats[i] = m;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
        }

        static float Smooth(float a, float b, float t) { t = Mathf.Clamp01((t - a) / (b - a)); return t * t * (3 - 2 * t); }

        /// <summary>Poses the giant at timeline time <paramref name="t"/> for a strike landing at <paramref name="impactTime"/>.</summary>
        public void Pose(float t, float impactTime)
        {
            float ti = impactTime;
            float breathe = Mathf.Sin(t * 1.6f) * 0.015f;
            float lean = -8f, crouch = 0f;
            Vector2 target;

            float raise = Smooth(ti - 1.0f, ti - 0.3f, t);
            float slamK = Mathf.Clamp01((t - (ti - 0.15f)) / 0.15f); slamK *= slamK; // accelerating fall
            float recover = Smooth(ti + 0.7f, ti + 1.7f, t);

            if (t < ti - 0.15f)
            {
                target = Vector2.Lerp(idleFront, raised, raise);
                lean = Mathf.Lerp(-8f, 6f, raise);
            }
            else if (t < ti)
            {
                target = Vector2.Lerp(raised, impactLocal, slamK);
                lean = Mathf.Lerp(6f, -30f, slamK);
                crouch = -0.3f * slamK;
            }
            else
            {
                float bounce = Mathf.Exp(-(t - ti) * 6f) * Mathf.Sin((t - ti) * 20f) * 0.03f;
                target = Vector2.Lerp(impactLocal, idleFront, recover) + new Vector2(0, Mathf.Max(0, bounce));
                lean = Mathf.Lerp(-30f, -8f, recover) + bounce * 30f;
                crouch = Mathf.Lerp(-0.3f, 0f, recover);
            }

            body.localPosition = Hip + new Vector3(0, breathe + crouch, 0);
            // Inside the mirrored model, forward is -x: flip lean and target x.
            body.localRotation = Quaternion.Euler(0, 0, -lean);
            Solve(front, new Vector2(-target.x, target.y));
            Vector2 bt = idleBack + new Vector2(lean * -0.008f, crouch);
            Solve(back, new Vector2(-bt.x, bt.y));
        }

        void Solve(Arm arm, Vector2 target)
        {
            Vector3 s3 = body.localPosition + body.localRotation * (new Vector3(Shoulder.x, Shoulder.y, 0) - new Vector3(Hip.x, Hip.y, 0));
            Vector2 s = new(s3.x, s3.y);
            Vector2 d = target - s;
            float c = Mathf.Clamp(d.magnitude, 0.2f, UpperLen + ForeLen - 0.005f);
            Vector2 dir = d.normalized;
            float cosA = Mathf.Clamp((UpperLen * UpperLen + c * c - ForeLen * ForeLen) / (2 * UpperLen * c), -1f, 1f);
            float alpha = Mathf.Acos(cosA);
            // Two elbow solutions; the elbow points back (+x in model space, the golem faces -x), like a knuckle-walker.
            Vector2 e1 = s + Rotate(dir, alpha) * UpperLen, e2 = s + Rotate(dir, -alpha) * UpperLen;
            Vector2 e = e1.x > e2.x ? e1 : e2;
            Vector2 tgt = s + dir * c;
            arm.upper.localPosition = new Vector3(s.x, s.y, arm.z);
            arm.upper.localRotation = Quaternion.Euler(0, 0, AngleFromDown(e - s) - UpperRest);
            arm.fore.localPosition = new Vector3(e.x, e.y, arm.z);
            arm.fore.localRotation = Quaternion.Euler(0, 0, AngleFromDown(tgt - e) - ForeRest);
        }

        static Vector2 Rotate(Vector2 v, float a) => new(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));
        // Rotation about z that turns (0,-1) into v: Euler z = θ maps (0,-1) to (sin θ, -cos θ).
        static float AngleFromDown(Vector2 v) => Mathf.Atan2(v.x, -v.y) * Mathf.Rad2Deg;
    }
}
