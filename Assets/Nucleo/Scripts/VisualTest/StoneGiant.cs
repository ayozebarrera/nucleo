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
        // Legs: the near one (camera side, z < 0 after import) and the far one. Everything else (pelvis) stays put.
        static readonly HashSet<string> NearLeg = new() { "part00", "part03", "part16", "part12", "part13", "part14", "part36", "part37" };
        static readonly HashSet<string> FarLeg = new() { "part04", "part05", "part06", "part34", "part35", "part38" };
        static readonly Vector3 NearHip = new(-0.06f, -0.15f, -0.28f), FarHip = new(0.06f, -0.15f, 0.28f);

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

        Transform model, body, nearLeg, farLeg;
        Arm front, back;
        static readonly Vector2 IdleFront = new(0.75f, -1.0f), IdleBack = new(0.45f, -1.05f);
        static readonly Vector2 Raised = new(0.2f, 2.0f), ImpactLocal = new(1.75f, -1.34f);

        /// <summary>A full-body pose in the giant's facing space (x forward, model units, feet at y = -1.5).</summary>
        public struct GiantPose
        {
            /// <summary>Body lean in degrees (negative = forward).</summary>
            public float lean;
            /// <summary>Body drop (model units, negative = down).</summary>
            public float crouch;
            /// <summary>Hand targets (facing space).</summary>
            public Vector2 frontHand, backHand;
            /// <summary>Leg swing in degrees (near leg forward when positive; the far leg mirrors it).</summary>
            public float legSwing;
            /// <summary>Both legs raised forward together, knees up (degrees): a tuck in the air, a push on a vine.</summary>
            public float legTuck;
            /// <summary>Squash about the feet (fraction of height): positive squashes (wider, shorter), negative
            /// stretches. Volume is roughly kept.</summary>
            public float squash;

            /// <summary>Standing pose.</summary>
            public static GiantPose Idle => new() { lean = -8f, frontHand = IdleFront, backHand = IdleBack };
        }

        /// <summary>Front-hand target of the punch (facing space).</summary>
        public static Vector2 PunchHand => new(2.0f, 0.15f);
        /// <summary>Front hand raised overhead.</summary>
        public static Vector2 RaisedHand => Raised;
        /// <summary>Front hand on the ground in front, at the slam.</summary>
        public static Vector2 SlamHand => ImpactLocal;
        /// <summary>Resting hands.</summary>
        public static Vector2 IdleFrontHand => IdleFront;
        /// <summary>Resting far hand.</summary>
        public static Vector2 IdleBackHand => IdleBack;

        sealed class Arm { public Transform upper, fore; public float z; }

        /// <summary>World point where the front fist meets the ground on impact.</summary>
        public Vector3 ImpactPoint => model.TransformPoint(new Vector3(-ImpactLocal.x, FeetY, Shoulder.z));

        /// <summary>World point of the front fist reaching forward at the punch.</summary>
        public Vector3 PunchPoint => model.TransformPoint(new Vector3(-PunchHand.x, PunchHand.y, Shoulder.z));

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
            nearLeg = Pivot("NearLeg", model, NearHip);
            farLeg = Pivot("FarLeg", model, FarHip);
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
                else if (NearLeg.Contains(p.Name)) Add(p, nearLeg, NearHip, stone);
                else if (FarLeg.Contains(p.Name)) Add(p, farLeg, FarHip, stoneDark);
                else Add(p, model, Vector3.zero, stone); // legs and hips stay planted
            }
            // The core: the giant's accent colour, a warm stone glowing on the chest (visible flank).
            var gem = new GameObject("Core");
            gem.transform.SetParent(body, false);
            gem.transform.localPosition = new Vector3(-0.35f, 0.35f, -0.42f) - Hip;
            gem.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(77, new Vector3(0.22f, 0.26f, 0.12f), 0, 0.1f);
            gem.AddComponent<MeshRenderer>().sharedMaterial = core;
            Apply(GiantPose.Idle);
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

        /// <summary>The scripted strike of the visual test: idle → raise → slam at <paramref name="impactTime"/> → recover.</summary>
        public static GiantPose StrikePose(float t, float impactTime)
        {
            float ti = impactTime;
            var p = GiantPose.Idle;
            p.crouch = Mathf.Sin(t * 1.6f) * 0.015f;
            float raise = Smooth(ti - 1.0f, ti - 0.3f, t);
            float slamK = Mathf.Clamp01((t - (ti - 0.15f)) / 0.15f); slamK *= slamK; // accelerating fall
            float recover = Smooth(ti + 0.7f, ti + 1.7f, t);
            if (t < ti - 0.15f)
            {
                p.frontHand = Vector2.Lerp(IdleFront, Raised, raise);
                p.lean = Mathf.Lerp(-8f, 6f, raise);
            }
            else if (t < ti)
            {
                p.frontHand = Vector2.Lerp(Raised, ImpactLocal, slamK);
                p.lean = Mathf.Lerp(6f, -30f, slamK);
                p.crouch += -0.3f * slamK;
            }
            else
            {
                float bounce = Mathf.Exp(-(t - ti) * 6f) * Mathf.Sin((t - ti) * 20f) * 0.03f;
                p.frontHand = Vector2.Lerp(ImpactLocal, IdleFront, recover) + new Vector2(0, Mathf.Max(0, bounce));
                p.lean = Mathf.Lerp(-30f, -8f, recover) + bounce * 30f;
                p.crouch += Mathf.Lerp(-0.3f, 0f, recover);
            }
            p.backHand = IdleBack + new Vector2(p.lean * -0.008f, p.crouch);
            return p;
        }

        /// <summary>Poses the giant for the visual test's scripted strike.</summary>
        public void Pose(float t, float impactTime) => Apply(StrikePose(t, impactTime));

        /// <summary>Applies a full-body pose.</summary>
        public void Apply(GiantPose p)
        {
            // Squash/stretch about the feet: scale y, widen x/z to keep the volume, and keep the soles on y = 0.
            float sy = Mathf.Clamp(1f - p.squash, 0.6f, 1.4f), sxz = 1f / Mathf.Sqrt(sy);
            model.localScale = new Vector3(-sxz, sy, sxz);
            model.localPosition = new Vector3(0, -FeetY * sy, 0);
            body.localPosition = Hip + new Vector3(0, p.crouch, 0);
            // Inside the mirrored model, forward is -x: flip lean, leg swing and target x.
            body.localRotation = Quaternion.Euler(0, 0, -p.lean);
            nearLeg.localRotation = Quaternion.Euler(0, 0, -(p.legSwing + p.legTuck));
            farLeg.localRotation = Quaternion.Euler(0, 0, p.legSwing - p.legTuck);
            Solve(front, new Vector2(-p.frontHand.x, p.frontHand.y));
            Solve(back, new Vector2(-p.backHand.x, p.backHand.y));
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
