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
        // Legs: the near one (camera side, z < 0 after import) and the far one, each split at the knee and the ankle
        // (thigh with its pads, shin, foot) so the legs bend: the hips drop onto bent knees instead of sinking into rigid
        // legs. Joint centres measured on the mesh (thigh bottom / shin top, shin bottom / foot top).
        static readonly HashSet<string> NearThigh = new() { "part03", "part12", "part13", "part14", "part36", "part37" };
        static readonly HashSet<string> FarThigh = new() { "part04", "part34", "part35", "part38" };
        static readonly HashSet<string> HeadPart = new() { "part11" };
        static readonly Vector3 NearHip = new(-0.06f, -0.15f, -0.28f), FarHip = new(0.06f, -0.15f, 0.28f);
        static readonly Vector3 NearKnee = new(-0.17f, -0.71f, -0.28f), FarKnee = new(0.02f, -0.71f, 0.28f);
        static readonly Vector3 NearAnkle = new(-0.03f, -1.25f, -0.28f), FarAnkle = new(0.33f, -1.24f, 0.28f);
        // The head juts forward from the chest; it nods and turns about the back of the skull.
        static readonly Vector3 Neck = new(-0.74f, 0.74f, 0f);
        /// <summary>Deepest the hips can drop onto the bent legs (model units); the torso may still go lower.</summary>
        public const float MaxHipDrop = 0.62f;
        /// <summary>How a <see cref="GiantPose.squash"/> turns into weight on the legs (no scaling): hip drop per unit of
        /// squash, and hip rise per unit of stretch.</summary>
        public const float SquashDrop = 1.1f, StretchRise = 0.5f;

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

        Transform model, body, head;
        Leg near, far;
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
            /// <summary>Weight on the legs (fraction of height), kept for the bosses' poses: positive drops the hips onto
            /// bent knees, negative extends the legs (heels up). It is a pose, never a scale: nothing is squashed.</summary>
            public float squash;
            /// <summary>Hips shifted forward (model units, facing space): the weight over the front or the back foot.</summary>
            public float hipX;
            /// <summary>Torso twist about the vertical (degrees; positive brings the near shoulder forward).</summary>
            public float twist;
            /// <summary>Head nod (degrees, positive = chin down) and turn (degrees, positive = towards the camera).</summary>
            public float headPitch, headYaw;
            /// <summary>Shoulder offsets (facing space, model units): a breath raises both, a roll circles one.</summary>
            public Vector2 frontShoulder, backShoulder;
            /// <summary>Ankle offsets from the rest stance (facing space: x forward, y up from the ground), added to where
            /// <see cref="legSwing"/>/<see cref="legTuck"/> put the foot; the legs reach them with two-bone IK.</summary>
            public Vector2 nearFoot, farFoot;
            /// <summary>Foot pitch (degrees; positive lifts the heel, toes down; negative lifts the toes).</summary>
            public float nearToe, farToe;
            /// <summary>Body yaw towards the wall/vine plane in degrees (0 = side view, 90 = back to the camera).</summary>
            public float turn;
            /// <summary>Hand offsets across the body (facing-space z) from each arm's own shoulder plane: lets the
            /// hands meet in front of the chest (a vine hug) instead of staying in the side planes.</summary>
            public float frontHandZ, backHandZ;
            /// <summary>Direction the front elbow bends towards (facing space; the back arm mirrors it across the body).
            /// Zero = back, in the arm's side plane.</summary>
            public Vector3 elbowPole;
            /// <summary>Direction the back elbow bends towards (facing space). Zero = the front pole mirrored across the
            /// body; set it when the two arms must bend apart in a turned body (each elbow out to its own side).</summary>
            public Vector3 backElbowPole;
            /// <summary>Shoulder rise (model units) with the hand fully overhead: each shoulder lifts and tucks in towards
            /// the neck in proportion to how high its own hand is (a climber's shrug). Zero = fixed shoulders.</summary>
            public float shrug;

            /// <summary>Standing pose.</summary>
            public static GiantPose Idle => new() { lean = -8f, frontHand = IdleFront, backHand = IdleBack };

            /// <summary>Every field blended from <paramref name="a"/> to <paramref name="b"/> by <paramref name="t"/>.</summary>
            public static GiantPose Lerp(GiantPose a, GiantPose b, float t) => new()
            {
                lean = Mathf.Lerp(a.lean, b.lean, t), crouch = Mathf.Lerp(a.crouch, b.crouch, t),
                frontHand = Vector2.Lerp(a.frontHand, b.frontHand, t), backHand = Vector2.Lerp(a.backHand, b.backHand, t),
                legSwing = Mathf.Lerp(a.legSwing, b.legSwing, t), legTuck = Mathf.Lerp(a.legTuck, b.legTuck, t),
                squash = Mathf.Lerp(a.squash, b.squash, t), turn = Mathf.Lerp(a.turn, b.turn, t),
                frontHandZ = Mathf.Lerp(a.frontHandZ, b.frontHandZ, t), backHandZ = Mathf.Lerp(a.backHandZ, b.backHandZ, t),
                elbowPole = Vector3.Lerp(a.elbowPole, b.elbowPole, t), backElbowPole = Vector3.Lerp(a.backElbowPole, b.backElbowPole, t),
                shrug = Mathf.Lerp(a.shrug, b.shrug, t), hipX = Mathf.Lerp(a.hipX, b.hipX, t), twist = Mathf.Lerp(a.twist, b.twist, t),
                headPitch = Mathf.Lerp(a.headPitch, b.headPitch, t), headYaw = Mathf.Lerp(a.headYaw, b.headYaw, t),
                frontShoulder = Vector2.Lerp(a.frontShoulder, b.frontShoulder, t), backShoulder = Vector2.Lerp(a.backShoulder, b.backShoulder, t),
                nearFoot = Vector2.Lerp(a.nearFoot, b.nearFoot, t), farFoot = Vector2.Lerp(a.farFoot, b.farFoot, t),
                nearToe = Mathf.Lerp(a.nearToe, b.nearToe, t), farToe = Mathf.Lerp(a.farToe, b.farToe, t),
            };
        }

        /// <summary>Rest ankle of the near (camera-side) foot in facing space (x forward, y up; feet at y = -1.5).</summary>
        public static Vector2 NearAnkleRest => new(-NearAnkle.x, NearAnkle.y);
        /// <summary>Rest ankle of the far foot in facing space.</summary>
        public static Vector2 FarAnkleRest => new(-FarAnkle.x, FarAnkle.y);
        /// <summary>Hip joints in facing space at rest (near, far).</summary>
        public static Vector2 NearHipRest => new(-NearHip.x, NearHip.y);
        /// <summary>Far hip joint in facing space at rest.</summary>
        public static Vector2 FarHipRest => new(-FarHip.x, FarHip.y);
        /// <summary>Thigh + shin length of the near and far leg (model units): the farthest an ankle reaches from its hip.</summary>
        public static float NearLegReach => (new Vector2(NearKnee.x - NearHip.x, NearKnee.y - NearHip.y)).magnitude + (new Vector2(NearAnkle.x - NearKnee.x, NearAnkle.y - NearKnee.y)).magnitude;
        /// <summary>Far leg reach (model units).</summary>
        public static float FarLegReach => (new Vector2(FarKnee.x - FarHip.x, FarKnee.y - FarHip.y)).magnitude + (new Vector2(FarAnkle.x - FarKnee.x, FarAnkle.y - FarKnee.y)).magnitude;

        sealed class Leg
        {
            public Transform thigh, shin, foot;
            public Vector3 hip, knee, ankle;
            public float upper, lower, thighRest, shinRest;
            /// <summary>Where the ankle ended up after the last <see cref="Apply"/> (model space).</summary>
            public Vector2 reached;
        }

        /// <summary>Facing-space ankle the near leg reached in the last <see cref="Apply"/> (for tests and foot checks).</summary>
        public Vector2 NearAnkleNow => new(-near.reached.x, near.reached.y);
        /// <summary>Facing-space ankle the far leg reached in the last <see cref="Apply"/>.</summary>
        public Vector2 FarAnkleNow => new(-far.reached.x, far.reached.y);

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

        /// <summary>Facing-space z of the front (camera side) shoulder; the back shoulder is its mirror.</summary>
        public static float FrontShoulderZ => Shoulder.z;

        /// <summary>Facing-space point (x forward, y up, z across) of a hand target for a body turned by
        /// <paramref name="turn"/> degrees, from its screen-lateral offset <paramref name="lateral"/> (giant-local x,
        /// before the turn) and its depth <paramref name="depth"/> (towards the wall, away from the camera).</summary>
        public static Vector3 TurnedHand(float turn, float lateral, float y, float depth)
        {
            float t = turn * Mathf.Deg2Rad, c = Mathf.Cos(t), s = Mathf.Sin(t);
            return new Vector3(lateral * c + depth * s, y, -lateral * s + depth * c);
        }

        /// <summary>World point where the front fist meets the ground on impact (the facing of the giant's root; a
        /// body yaw such as a turnaround does not move it).</summary>
        public Vector3 ImpactPoint => transform.TransformPoint(new Vector3(ImpactLocal.x, 0f, Shoulder.z));

        /// <summary>World point of the front fist reaching forward at the punch (facing of the root, yaw ignored).</summary>
        public Vector3 PunchPoint => transform.TransformPoint(new Vector3(PunchHand.x, PunchHand.y - FeetY, Shoulder.z));

        /// <summary>World point of the near (front) fist as the arm is drawn now: where a thrown stone leaves the hand
        /// (roadmap 0g). Before the giant is built it falls back to <see cref="PunchPoint"/>.</summary>
        public Vector3 FrontHandPoint => front?.fore != null
            ? front.fore.TransformPoint(new Vector3(Hand.x - Elbow.x, Hand.y - Elbow.y, 0f))
            : PunchPoint;

        /// <summary>World point on the chest where the golem tears off the stone he throws (the core's side).</summary>
        public Vector3 ChestPoint => body != null ? body.TransformPoint(new Vector3(-0.1f, 0.35f, Shoulder.z * 0.5f)) : transform.position + Vector3.up * 1.6f;

        /// <summary>World height of the giant (for framing).</summary>
        public float Height => 2.7f * transform.lossyScale.y;

        /// <summary>The glowing core on the chest (moths fly to it: RoomLife).</summary>
        public Transform Core { get; private set; }

        /// <summary>Builds the giant from the golem parts. <paramref name="stone"/> is used for the near side, <paramref name="stoneDark"/> for the far arm.</summary>
        public void Build(TextAsset golemObj, Material stone, Material stoneDark, Material core)
        {
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            model.localPosition = new Vector3(0, -FeetY, 0);
            model.localScale = new Vector3(-1, 1, 1); // the golem faces -x in its file
            body = Pivot("Body", model, Hip);
            head = Pivot("Head", body, Neck - Hip);
            near = MakeLeg("Near", NearHip, NearKnee, NearAnkle);
            far = MakeLeg("Far", FarHip, FarKnee, FarAnkle);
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
                else if (HeadPart.Contains(p.Name)) Add(p, head, Neck, stone);
                else if (Body.Contains(p.Name)) Add(p, body, Hip, stone);
                else if (NearThigh.Contains(p.Name)) Add(p, near.thigh, NearHip, stone);
                else if (p.Name == "part16") Add(p, near.shin, NearKnee, stone);
                else if (p.Name == "part00") Add(p, near.foot, NearAnkle, stone);
                else if (FarThigh.Contains(p.Name)) Add(p, far.thigh, FarHip, stoneDark);
                else if (p.Name == "part05") Add(p, far.shin, FarKnee, stoneDark);
                else if (p.Name == "part06") Add(p, far.foot, FarAnkle, stoneDark);
                else Add(p, model, Vector3.zero, stone);
            }
            // The core: the giant's accent colour, a warm stone glowing on the chest (visible flank).
            var gem = new GameObject("Core");
            gem.transform.SetParent(body, false);
            gem.transform.localPosition = new Vector3(-0.35f, 0.35f, -0.42f) - Hip;
            gem.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(77, new Vector3(0.22f, 0.26f, 0.12f), 0, 0.1f);
            gem.AddComponent<MeshRenderer>().sharedMaterial = core;
            Core = gem.transform;
            Apply(GiantPose.Idle);
        }

        Leg MakeLeg(string side, Vector3 hip, Vector3 knee, Vector3 ankle)
        {
            Vector2 h = hip, k = knee, a = ankle;
            return new Leg
            {
                thigh = Pivot(side + "Thigh", model, hip), shin = Pivot(side + "Shin", model, knee), foot = Pivot(side + "Foot", model, ankle),
                hip = hip, knee = knee, ankle = ankle, upper = (k - h).magnitude, lower = (a - k).magnitude,
                thighRest = AngleFromDown(k - h), shinRest = AngleFromDown(a - k), reached = a,
            };
        }

        // Hanging moss (secondary motion): short strands under the chin, off the back of the hump and at the hip. They
        // hang by gravity whatever the body does and swing on a spring with the body's accelerations (follow-through).
        sealed class MossBit { public Transform pivot; public float angle, rate, len; public Vector3 last, lastVel; public bool primed; }
        readonly List<MossBit> moss = new();

        /// <summary>Adds the hanging moss strands (the playable golem; the bosses and the portrait keep the bare body).</summary>
        public void AddMoss(Material mossMaterial)
        {
            if (moss.Count > 0 || body == null) return;
            void Bit(Transform parent, Vector3 modelAt, Vector3 parentAt, float len, float radius, int seed)
            {
                var piv = new GameObject("Moss").transform;
                piv.SetParent(parent, false);
                piv.localPosition = modelAt - parentAt;
                var m = new GameObject("Strand");
                m.transform.SetParent(piv, false);
                m.transform.localRotation = Quaternion.Euler(180f, 0f, 0f); // the strand mesh grows up: hang it
                m.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Strand(seed, len, radius, 0.05f, len * 0.4f);
                m.AddComponent<MeshRenderer>().sharedMaterial = mossMaterial;
                moss.Add(new MossBit { pivot = piv, len = len });
            }
            Bit(head, new Vector3(-0.98f, 0.5f, -0.18f), Neck, 0.3f, 0.05f, 11);
            Bit(body, new Vector3(0.28f, 0.62f, -0.42f), Hip, 0.45f, 0.055f, 12);
            Bit(body, new Vector3(0.05f, -0.05f, -0.45f), Hip, 0.34f, 0.05f, 13);
        }

        /// <summary>Swings the moss: call once a frame after <see cref="Apply"/>.</summary>
        public void StepMoss(float dt)
        {
            if (dt <= 0f) return;
            foreach (var b in moss)
            {
                if (b.pivot == null) continue;
                Vector3 pos = b.pivot.position, vel = b.primed ? (pos - b.last) / dt : Vector3.zero;
                Vector3 acc = b.primed ? (vel - b.lastVel) / dt : Vector3.zero;
                b.last = pos; b.lastVel = vel; b.primed = true;
                // A pendulum: it leans against the anchor's acceleration, on a soft spring.
                float target = Mathf.Clamp(Mathf.Atan2(acc.x, 9.8f + acc.y) * Mathf.Rad2Deg, -55f, 55f);
                float w = 2f * Mathf.PI * 2.2f;
                b.rate += (w * w * (target - b.angle) - 2f * 0.3f * w * b.rate) * dt;
                b.angle = Mathf.Clamp(b.angle + b.rate * dt, -70f, 70f);
                b.pivot.rotation = Quaternion.Euler(0f, 0f, b.angle);
            }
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
            // Never a scale: the model keeps its import mirror and unit size whatever the pose (project rule: weight
            // comes from real poses: bent knees, hip drop, shoulder lead).
            model.localScale = new Vector3(-1f, 1f, 1f);
            model.localPosition = new Vector3(0, -FeetY, 0);
            // Turn towards the wall: forward (+x) yaws into the screen (+z). Inside a mirrored (facing -x) parent the
            // same local yaw also turns into the screen, so facing needs no special case.
            model.localRotation = Quaternion.Euler(0, -p.turn, 0);
            // The old squash is weight on the legs: the hips drop (knees bend) or rise (legs extend, heels up).
            float weight = p.squash >= 0f ? -p.squash * SquashDrop : -p.squash * StretchRise;
            float crouch = p.crouch + weight;
            body.localPosition = Hip + new Vector3(-p.hipX, crouch, 0);
            // Inside the mirrored model, forward is -x: flip lean, leg swing and target x. Twist yaws the torso (the near
            // shoulder comes forward for a positive twist).
            body.localRotation = Quaternion.Euler(0, p.twist, -p.lean);
            head.localRotation = Quaternion.Euler(0, -p.headYaw, p.headPitch);
            // Legs: the pelvis carries the hips with the body's drop (never deeper than the legs fold); each ankle goes
            // where the leg swing/tuck would swing the rest leg, plus its offset, and the knee bends forward to reach it.
            Vector2 pelvis = new(-p.hipX, Mathf.Max(crouch, -MaxHipDrop));
            float stretch = Mathf.Max(0f, -p.squash) * 60f;
            SolveLeg(near, pelvis, -(p.legSwing + p.legTuck), p.legTuck, new Vector2(-p.nearFoot.x, p.nearFoot.y), p.nearToe + stretch);
            SolveLeg(far, pelvis, p.legSwing - p.legTuck, p.legTuck, new Vector2(-p.farFoot.x, p.farFoot.y), p.farToe + stretch);
            Vector3 backPole = p.backElbowPole != Vector3.zero ? p.backElbowPole : new Vector3(p.elbowPole.x, p.elbowPole.y, -p.elbowPole.z);
            Solve(front, new Vector2(-p.frontHand.x, p.frontHand.y), p.frontHandZ, p.elbowPole, p.shrug, new Vector2(-p.frontShoulder.x, p.frontShoulder.y));
            Solve(back, new Vector2(-p.backHand.x, p.backHand.y), p.backHandZ, backPole, p.shrug, new Vector2(-p.backShoulder.x, p.backShoulder.y));
        }

        /// <summary>
        /// Where a leg's ankle goes (model space) for a hip-joint swing of <paramref name="swingDeg"/> (the rigid rest leg
        /// rotated about its rest hip, as the old one-piece legs did) with a knee tuck of <paramref name="tuckDeg"/>
        /// (the ankle drawn in towards the hip, knee up), plus <paramref name="offset"/>.
        /// </summary>
        static Vector2 AnkleTarget(Vector2 hip, Vector2 ankle, float swingDeg, float tuckDeg, Vector2 offset)
        {
            Vector2 v = ankle - hip;
            float a = swingDeg * Mathf.Deg2Rad;
            v = new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));
            float fold = 1f - 0.45f * Mathf.Clamp01(Mathf.Sin(Mathf.Max(0f, tuckDeg) * Mathf.Deg2Rad));
            return hip + v * fold + offset;
        }

        void SolveLeg(Leg leg, Vector2 pelvis, float swingDeg, float tuckDeg, Vector2 offset, float toe)
        {
            Vector2 hip0 = leg.hip, hip = hip0 + pelvis;
            Vector2 target = AnkleTarget(hip0, leg.ankle, swingDeg, tuckDeg, offset);
            target.y += ToeLift(toe); // a pitched foot turns about its ball (heel up) or its heel (toes up), not the ankle
            Vector2 d = target - hip;
            float reach = leg.upper + leg.lower;
            float c = Mathf.Clamp(d.magnitude, Mathf.Abs(leg.upper - leg.lower) + 0.25f, reach - 0.002f);
            Vector2 dir = d.sqrMagnitude > 1e-8f ? d.normalized : Vector2.down;
            float cosA = Mathf.Clamp((leg.upper * leg.upper + c * c - leg.lower * leg.lower) / (2f * leg.upper * c), -1f, 1f);
            float alpha = Mathf.Acos(cosA);
            // Two knee solutions; the knee bends forward (-x in model space: the golem faces -x in its file).
            Vector2 k1 = hip + Rotate(dir, alpha) * leg.upper, k2 = hip + Rotate(dir, -alpha) * leg.upper;
            Vector2 knee = k1.x < k2.x ? k1 : k2;
            Vector2 ankle = hip + dir * c;
            leg.reached = ankle;
            leg.thigh.localPosition = new Vector3(hip.x, hip.y, leg.hip.z);
            leg.thigh.localRotation = Quaternion.Euler(0, 0, AngleFromDown(knee - hip) - leg.thighRest);
            leg.shin.localPosition = new Vector3(knee.x, knee.y, leg.knee.z);
            leg.shin.localRotation = Quaternion.Euler(0, 0, AngleFromDown(ankle - knee) - leg.shinRest);
            // Foot: flat on the ground unless pitched; a heel lift (toes down) turns it about the ankle.
            leg.foot.localPosition = new Vector3(ankle.x, ankle.y, leg.ankle.z);
            leg.foot.localRotation = Quaternion.Euler(0, 0, toe);
        }

        // Foot shape about the ankle (model units): the ball is this far ahead and the heel this far behind, both this
        // far below it.
        const float BallAhead = 0.29f, HeelBehind = 0.23f, SoleBelow = 0.25f;

        /// <summary>How far the ankle rises (model units) when the foot pitches by <paramref name="toe"/> degrees about
        /// its ball (positive, heel up) or its heel (negative, toes up), so the sole keeps touching the ground.</summary>
        public static float ToeLift(float toe)
        {
            float a = Mathf.Abs(toe) * Mathf.Deg2Rad;
            return Mathf.Max(0f, (toe >= 0f ? BallAhead : HeelBehind) * Mathf.Sin(a) - SoleBelow * (1f - Mathf.Cos(a)));
        }

        void Solve(Arm arm, Vector2 target, float dz, Vector3 pole, float shrug, Vector2 shoulderOffset)
        {
            Vector3 s3 = body.localPosition + body.localRotation * new Vector3(Shoulder.x - Hip.x, Shoulder.y - Hip.y, arm.z);
            Vector2 s = new Vector2(s3.x, s3.y) + shoulderOffset;
            float sz = arm.z;
            if (shrug > 0f)
            {
                // The shoulder follows its hand up: none at shoulder height, all of it a little short of full reach.
                float up = Smooth(0f, 0.85f * (UpperLen + ForeLen), target.y - s.y);
                s.y += shrug * up;
                sz -= Mathf.Sign(arm.z) * shrug * 0.4f * up; // and tucks in towards the neck
            }
            if (Mathf.Abs(dz) > 1e-4f || pole != Vector3.zero) { Solve3D(arm, new Vector3(s.x, s.y, sz), new Vector3(target.x, target.y, arm.z + dz), pole); return; }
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

        /// <summary>
        /// Two-bone IK out of the arm's side plane (model space): the elbow bends towards <paramref name="pole"/>
        /// (facing space; zero = back, as in the planar solve). Each bone maps its rest direction onto the solved one
        /// and its rest plane normal (+z) onto the arm's plane normal, kept on the +z side so it never flips.
        /// </summary>
        void Solve3D(Arm arm, Vector3 sp, Vector3 tp, Vector3 pole)
        {
            Vector3 d = tp - sp;
            float c = Mathf.Clamp(d.magnitude, 0.2f, UpperLen + ForeLen - 0.005f);
            Vector3 dir = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.down;
            float cosA = Mathf.Clamp((UpperLen * UpperLen + c * c - ForeLen * ForeLen) / (2 * UpperLen * c), -1f, 1f);
            // Inside the mirrored model forward is -x, so the facing-space pole flips in x; "back" is +x here.
            Vector3 p = pole == Vector3.zero ? Vector3.right : new Vector3(-pole.x, pole.y, pole.z);
            Vector3 b = p - dir * Vector3.Dot(p, dir);
            if (b.sqrMagnitude < 1e-6f) b = Vector3.Cross(Vector3.forward, dir);
            b.Normalize();
            Vector3 e = sp + (dir * cosA + b * Mathf.Sqrt(1f - cosA * cosA)) * UpperLen;
            Vector3 tgt = sp + dir * c;
            Vector3 n = Vector3.Cross(dir, b);
            if (n.z < 0f) n = -n;
            arm.upper.localPosition = sp;
            arm.upper.localRotation = BoneRotation(new Vector2(Elbow.x - Shoulder.x, Elbow.y - Shoulder.y), e - sp, n);
            arm.fore.localPosition = e;
            arm.fore.localRotation = BoneRotation(Hand - new Vector2(Elbow.x, Elbow.y), tgt - e, n);
        }

        static Quaternion BoneRotation(Vector2 rest, Vector3 now, Vector3 normal)
        {
            Vector3 r = new Vector3(rest.x, rest.y, 0f).normalized, w = now.normalized;
            Vector3 nn = normal - w * Vector3.Dot(normal, w); // exact normal to the bone (the plane contains it)
            if (nn.sqrMagnitude < 1e-8f) nn = Vector3.forward;
            return Quaternion.LookRotation(nn.normalized, w) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.forward, r));
        }

        static Vector2 Rotate(Vector2 v, float a) => new(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));
        // Rotation about z that turns (0,-1) into v: Euler z = θ maps (0,-1) to (sin θ, -cos θ).
        static float AngleFromDown(Vector2 v) => Mathf.Atan2(v.x, -v.y) * Mathf.Rad2Deg;
    }
}
