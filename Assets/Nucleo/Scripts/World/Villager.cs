using System.Collections.Generic;
using Nucleo.Gameplay;
using UnityEngine;
using static Nucleo.World.HumanKit;

namespace Nucleo.World
{
    /// <summary>
    /// A person of the village in the prologue's vignettes (design/narrativa/prologo-escena.md: the laboratory's
    /// scientists): the friend's code-built low-poly human (<see cref="HumanKit"/>) made from a <see cref="HumanProfile"/>
    /// (height, build, hair, clothes, palette, what they carry). Held still in a pose ("stand", "crouch", "point", "hold"
    /// a tablet, "flask" held out); alive only by breathing, a weight shift and blinking. Model space as the friend: feet
    /// at y = 0, facing +x; the whole body is scaled to the profile's height.
    /// </summary>
    public sealed class Villager : MonoBehaviour
    {
        const float ThreeQuarter = 32f, NominalHip = 0.88f, EyeShare = 0.93f;

        /// <summary>The look.</summary>
        public HumanProfile Profile { get; private set; }
        /// <summary>Where the giant is (room-local feet), for the look.</summary>
        public Vector3 LookAt;
        /// <summary>The pose held: "stand", "crouch", "point", "hold", "flask".</summary>
        public string PoseName = "stand";
        /// <summary>Eye height over the feet (m).</summary>
        public float EyeHeight => Profile.height * EyeShare;
        /// <summary>Top of the head over the feet (m), for a mark over it.</summary>
        public float HeadTop => Profile.height * 1.02f;

        HumanGait gait;
        Transform body, hips, spine, neck, head, eyes, broom;
        Limb armA, armB, legA, legB;
        readonly List<Transform> hanging = new();
        float scale = 1f, hipY, kL, t, yaw, headYaw, headPitch, blinkAt = 1.5f, seed, facing = 1f;

        static string[] Leather => new[] { "110e17", "1c1924", "3a2921", "5a3d2b" };

        /// <summary>Builds the body from <paramref name="p"/> (any toon material as <paramref name="template"/>), facing
        /// <paramref name="face"/> (+1 right), holding <paramref name="pose"/>; <paramref name="extra"/> overrides what
        /// the profile carries ("" keeps it).</summary>
        public void Build(Material template, HumanProfile p, float face, string pose, string extra = "")
        {
            Profile = p; gait = p.gait ?? new HumanGait(); facing = face >= 0f ? 1f : -1f; PoseName = string.IsNullOrEmpty(pose) ? "stand" : pose;
            seed = (transform.localPosition.x * 7.31f + transform.localPosition.z * 3.7f) % 10f;
            t = seed; blinkAt = seed + 1.5f;

            var skin = Toon(template, p.skin);
            var hairM = Toon(template, p.hairColor);
            var main = Toon(template, p.main);
            var accent = Toon(template, p.accent);
            var lower = Toon(template, p.lower);
            var prop = Toon(template, p.propColor);
            var boots = Toon(template, Leather[0], Leather[1], Leather[2], Leather[3]);
            var dark = Toon(template, "110e17", "110e17", "110e17", "1c1924");

            float g = p.build, sh = p.shoulders, kH = p.head;
            kL = p.legs / 0.52f;
            hipY = NominalHip * kL;
            float total = hipY + 0.08f + 0.47f + 0.06f + 0.25f * kH;
            scale = p.height / total;

            body = Pivot("Body", transform, Vector3.zero);
            body.localScale = Vector3.one * scale;
            hips = Pivot("Hips", body, new Vector3(0, hipY, 0));
            bool skirt = p.clothes == "apron-skirt" || p.clothes == "shawl";
            var legMat = skirt ? boots : lower;
            Part(hips, "Pelvis", Loft(8, 0f, R(-0.08f, 0.115f * g, 0.15f * g), R(0.08f, 0.125f * g, 0.16f * g)), skirt ? main : lower);
            legA = Leg(-1f, g, legMat, boots);
            legB = Leg(1f, g, legMat, boots);

            spine = Pivot("Spine", hips, new Vector3(0, 0.08f, 0));
            Part(spine, "Torso", Loft(8, 0f, R(0f, 0.12f * g, 0.155f * g), R(0.22f, 0.135f * g, 0.175f * g, 0.01f), R(0.4f, 0.125f * g, 0.19f * sh * Mathf.Sqrt(g)), R(0.47f, 0.08f, 0.12f * sh)), main);
            Clothes(p.clothes, g, sh, main, accent, lower);

            bool rolled = p.clothes == "vest-shirt";
            armA = Arm(-1f, g, sh, main, rolled ? skin : main, skin);
            armB = Arm(1f, g, sh, main, rolled ? skin : main, skin);

            neck = Pivot("Neck", spine, new Vector3(0, 0.47f, 0));
            Part(neck, "NeckSkin", Loft(6, 0f, R(-0.02f, 0.05f * Mathf.Sqrt(g), 0.05f * Mathf.Sqrt(g)), R(0.07f, 0.05f, 0.05f)), skin);
            head = Pivot("Head", neck, new Vector3(0.01f, 0.06f, 0));
            head.localScale = Vector3.one * kH;
            Part(head, "Skull", Loft(8, 0f, R(0f, 0.075f, 0.07f, 0.015f), R(0.05f, 0.105f, 0.092f, 0.015f), R(0.13f, 0.12f, 0.105f), R(0.21f, 0.11f, 0.1f), R(0.25f, 0.07f, 0.07f)), skin);
            Part(head, "Nose", Box(new Vector3(0.125f, 0.095f, 0f), new Vector3(0.05f, 0.04f, 0.035f)), skin);
            Part(head, "Ear", Box(new Vector3(-0.01f, 0.11f, 0f), new Vector3(0.05f, 0.06f, 0.22f)), skin);
            eyes = Pivot("Eyes", head, new Vector3(0.1f, 0.12f, 0f));
            Part(eyes, "EyeA", Box(new Vector3(0.008f, 0f, -0.048f), new Vector3(0.03f, 0.042f, 0.028f)), dark);
            Part(eyes, "EyeB", Box(new Vector3(0.008f, 0f, 0.048f), new Vector3(0.03f, 0.042f, 0.028f)), dark);
            Hair(p.hair, hairM, skin);
            Prop(string.IsNullOrEmpty(extra) ? p.prop : extra, template, prop, boots);

            yaw = YawFor(facing);
            Pose();
        }

        Limb Leg(float side, float g, Material legs, Material boots)
        {
            var l = new Limb { side = side };
            float thigh = 0.42f * kL;
            l.upper = Pivot(side < 0 ? "ThighA" : "ThighB", hips, new Vector3(0, -0.02f, side * 0.085f * g));
            Part(l.upper, "Thigh", Loft(6, 0f, R(0.02f, 0.085f * g, 0.08f * g), R(-thigh, 0.065f * g, 0.062f * g)), legs);
            l.lower = Pivot("Knee", l.upper, new Vector3(0, -thigh, 0));
            Part(l.lower, "Shin", Loft(6, 0f, R(0.01f, 0.065f * g, 0.06f * g), R(-0.32f * kL, 0.055f * g, 0.052f * g)), legs);
            Part(l.lower, "Boot", Loft(6, 0f, R(-0.27f * kL, 0.07f * g, 0.066f * g), R(-0.46f * kL, 0.078f * g, 0.07f * g, 0.01f)), boots);
            Part(l.lower, "Toe", Box(new Vector3(0.085f, -0.425f * kL, 0f), new Vector3(0.15f, 0.07f * kL, 0.12f * g)), boots);
            return l;
        }

        Limb Arm(float side, float g, float sh, Material sleeve, Material forearm, Material skin)
        {
            var l = new Limb { side = side };
            l.upper = Pivot(side < 0 ? "ArmA" : "ArmB", spine, new Vector3(0, 0.4f, side * 0.225f * sh * Mathf.Sqrt(g)));
            Part(l.upper, "UpperArm", Loft(6, 0f, R(0.04f, 0.065f * g, 0.065f * g), R(-0.29f, 0.052f * g, 0.052f * g)), sleeve);
            l.lower = Pivot("Elbow", l.upper, new Vector3(0, -0.29f, 0));
            Part(l.lower, "Forearm", Loft(6, 0f, R(0.02f, 0.052f * g, 0.052f * g), R(-0.2f, 0.048f * g, 0.048f * g)), forearm);
            Part(l.lower, "Hand", Loft(6, 0f, R(-0.19f, 0.04f, 0.034f, 0.005f), R(-0.23f, 0.045f, 0.036f, 0.01f), R(-0.28f, 0.03f, 0.028f, 0.012f)), skin);
            return l;
        }

        void Clothes(string kind, float g, float sh, Material main, Material accent, Material lower)
        {
            float hem;
            switch (kind)
            {
                case "apron-skirt":
                    // a full skirt to mid-shin, an apron down its front with a bib on the chest, a band at the waist
                    hem = -0.66f * kL;
                    Part(hips, "Skirt", Loft(8, 22.5f, R(0.08f, 0.13f * g, 0.165f * g), R(-0.2f * kL, 0.19f * g, 0.21f * g), R(hem, 0.25f * g, 0.25f * g)), lower);
                    Part(hips, "Apron", Box(new Vector3(0.2f * g + 0.02f, hem * 0.5f + 0.02f, 0f), new Vector3(0.03f, -hem * 0.95f, 0.26f * g)), accent);
                    Part(spine, "Bib", Box(new Vector3(0.135f * g, 0.17f, 0f), new Vector3(0.03f, 0.24f, 0.17f * g)), accent);
                    Part(hips, "Waist", Loft(8, 22.5f, R(0.04f, 0.14f * g, 0.172f * g), R(0.09f, 0.14f * g, 0.172f * g)), accent);
                    break;
                case "long-tunic":
                    // a tunic to the knee over trousers, a sash at the waist with its end hanging
                    hem = -0.5f * kL;
                    Part(hips, "Tunic", Loft(8, 22.5f, R(0.08f, 0.13f * g, 0.165f * g), R(hem, 0.19f * g, 0.22f * g)), main);
                    Part(hips, "Sash", Loft(8, 22.5f, R(0.03f, 0.142f * g, 0.175f * g), R(0.1f, 0.142f * g, 0.175f * g)), accent);
                    var end = Part(hips, "SashEnd", Box(new Vector3(0f, -0.1f, 0f), new Vector3(0.05f, 0.24f, 0.07f)), accent);
                    end.localPosition = new Vector3(0.08f * g, 0f, -0.16f * g); end.localRotation = Quaternion.Euler(0, 0, 6f);
                    break;
                case "shawl":
                    // a long dress to the ankle, a shawl over the shoulders with its point down the back
                    hem = -0.8f * kL;
                    Part(hips, "Dress", Loft(8, 22.5f, R(0.08f, 0.13f * g, 0.165f * g), R(-0.3f * kL, 0.18f * g, 0.2f * g), R(hem, 0.22f * g, 0.23f * g)), main);
                    Part(spine, "Shawl", Loft(8, 22.5f, R(0.22f, 0.15f * g, 0.205f * sh * Mathf.Sqrt(g)), R(0.4f, 0.145f * g, 0.215f * sh * Mathf.Sqrt(g)), R(0.48f, 0.09f, 0.13f * sh)), accent);
                    var point = Part(spine, "ShawlPoint", Loft(4, 45f, R(0.02f, 0.03f, 0.03f), R(0.3f, 0.06f, 0.17f * g)), accent);
                    point.localPosition = new Vector3(-0.12f * g, 0.1f, 0f); point.localRotation = Quaternion.Euler(0, 0, -6f);
                    break;
                default: // vest-shirt: a shirt (main) under a short open vest, a belt on the trousers
                    Part(spine, "Vest", Loft(8, 0f, R(0.02f, 0.13f * g, 0.165f * g), R(0.22f, 0.143f * g, 0.183f * g, 0.01f), R(0.4f, 0.132f * g, 0.197f * sh * Mathf.Sqrt(g))), accent);
                    Part(spine, "ShirtFront", Box(new Vector3(0.135f * g, 0.22f, 0f), new Vector3(0.03f, 0.38f, 0.07f)), main);
                    Part(hips, "Belt", Loft(8, 0f, R(0.04f, 0.13f * g, 0.165f * g), R(0.09f, 0.13f * g, 0.165f * g)), Toon(main, Leather[0], Leather[1], Leather[2], Leather[3]));
                    break;
            }
        }

        void Hair(string kind, Material hair, Material skin)
        {
            void Cap() => Part(head, "Hair", Loft(8, 0f, R(0.15f, 0.128f, 0.114f, -0.012f), R(0.22f, 0.125f, 0.113f, -0.012f), R(0.29f, 0.085f, 0.085f, -0.02f), R(0.31f, 0.04f, 0.04f, -0.02f)), hair);
            void Nape(float h) => Part(head, "Nape", Box(new Vector3(-0.075f, 0.17f - h * 0.5f, 0f), new Vector3(0.09f, h, 0.2f)), hair);
            switch (kind)
            {
                case "bun":
                    Cap(); Nape(0.1f);
                    var bun = Part(head, "Bun", Loft(8, 0f, R(-0.05f, 0.03f, 0.03f), R(-0.02f, 0.065f, 0.065f), R(0.03f, 0.06f, 0.06f), R(0.06f, 0.02f, 0.02f)), hair);
                    bun.localPosition = new Vector3(-0.11f, 0.27f, 0f); bun.localRotation = Quaternion.Euler(0, 0, 50f);
                    break;
                case "cap":
                    // a flat cloth cap with a brim (the hair colour is the cap's), a little hair at the nape
                    Part(head, "Cap", Loft(8, 0f, R(0.17f, 0.135f, 0.12f, -0.01f), R(0.25f, 0.14f, 0.125f, -0.02f), R(0.3f, 0.09f, 0.09f, -0.02f)), hair);
                    Part(head, "Brim", Box(new Vector3(0.14f, 0.19f, 0f), new Vector3(0.1f, 0.025f, 0.2f)), hair);
                    break;
                case "hood":
                    // a hood over the head and down to the shoulders, the face open at the front
                    Part(head, "Hood", Loft(8, 0f, R(-0.08f, 0.16f, 0.17f, -0.07f), R(0.04f, 0.15f, 0.15f, -0.05f), R(0.16f, 0.155f, 0.145f, -0.045f), R(0.27f, 0.13f, 0.12f, -0.045f), R(0.33f, 0.05f, 0.05f, -0.05f)), hair);
                    var tip = Part(head, "HoodTip", Loft(4, 45f, R(0f, 0.05f, 0.05f), R(0.12f, 0.01f, 0.01f)), hair);
                    tip.localPosition = new Vector3(-0.15f, 0.26f, 0f); tip.localRotation = Quaternion.Euler(0, 0, 70f);
                    break;
                case "bald-beard":
                    // bald on top, a fringe round the back, a full beard and moustache
                    Part(head, "Fringe", Loft(8, 0f, R(0.06f, 0.1f, 0.11f, -0.035f), R(0.17f, 0.1f, 0.112f, -0.035f)), hair);
                    Part(head, "Beard", Loft(6, 0f, R(-0.06f, 0.035f, 0.06f, 0.09f), R(0.0f, 0.06f, 0.085f, 0.08f), R(0.07f, 0.055f, 0.1f, 0.075f), R(0.1f, 0.035f, 0.09f, 0.085f)), hair);
                    Part(head, "Moustache", Box(new Vector3(0.13f, 0.065f, 0f), new Vector3(0.04f, 0.025f, 0.1f)), hair);
                    break;
                case "braids":
                    Cap(); Nape(0.06f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var braid = Pivot("Braid", head, new Vector3(-0.05f, 0.14f, s * 0.1f));
                        braid.localRotation = Quaternion.Euler(s * -8f, 0, -12f);
                        for (int i = 0; i < 3; i++)
                            Part(braid, "Plait", Loft(6, 0f, R(-0.08f * i - 0.075f, 0.022f, 0.022f), R(-0.08f * i - 0.04f, 0.035f, 0.035f), R(-0.08f * i, 0.024f, 0.024f)), hair);
                        Part(braid, "Tie", Loft(6, 0f, R(-0.27f, 0.03f, 0.03f), R(-0.24f, 0.03f, 0.03f)), skin);
                    }
                    break;
                default: // short
                    Cap(); Nape(0.14f);
                    break;
            }
        }

        void Prop(string kind, Material template, Material prop, Material leather)
        {
            if (string.IsNullOrEmpty(kind)) return;
            // what is carried hangs from the camera-side hand and stays upright (see LateUpdate)
            Transform Hang(string name)
            {
                var h = Pivot(name, armA.lower, new Vector3(0.01f, -0.25f, 0f));
                hanging.Add(h);
                return h;
            }
            switch (kind)
            {
                case "basket":
                {
                    var b = Hang("Basket");
                    Part(b, "Body", Loft(6, 30f, R(-0.3f, 0.11f, 0.085f), R(-0.16f, 0.15f, 0.11f)), prop);
                    Part(b, "Rim", Loft(6, 30f, R(-0.17f, 0.158f, 0.118f), R(-0.145f, 0.158f, 0.118f)), leather);
                    Part(b, "Bread", Loft(6, 0f, R(-0.17f, 0.07f, 0.06f, 0.03f), R(-0.12f, 0.06f, 0.05f, 0.03f)), Toon(template, "7f5738", "c99e68", "d9a33e", "f2d27a"));
                    Part(b, "Handle", Box(new Vector3(0f, -0.07f, 0f), new Vector3(0.025f, 0.17f, 0.025f)), prop);
                    break;
                }
                case "lantern":
                {
                    var l = Hang("Lantern");
                    Part(l, "Ring", Box(new Vector3(0f, -0.03f, 0f), new Vector3(0.02f, 0.06f, 0.02f)), leather);
                    Part(l, "Top", Loft(4, 45f, R(-0.1f, 0.08f, 0.08f), R(-0.05f, 0.02f, 0.02f)), leather);
                    var lamp = Toon(template, "f5b45c", "f2d27a", "fffbe3", "fffbe3", "f5b45c", 1.0f);
                    lamp.SetFloat("_CorruptImmune", 1f);
                    Part(l, "Light", Box(new Vector3(0f, -0.16f, 0f), new Vector3(0.09f, 0.12f, 0.09f)), lamp);
                    Part(l, "Base", Box(new Vector3(0f, -0.23f, 0f), new Vector3(0.11f, 0.03f, 0.11f)), leather);
                    break;
                }
                case "tablet":
                {
                    // the laboratory's tablet: a board with a pale sheet, held flat against the forearm
                    var tb = Pivot("Tablet", armA.lower, new Vector3(0.02f, -0.22f, 0f));
                    tb.localRotation = Quaternion.Euler(0f, 0f, 70f);
                    Part(tb, "Board", Box(new Vector3(0f, 0f, 0f), new Vector3(0.3f, 0.025f, 0.24f)), prop);
                    Part(tb, "Sheet", Box(new Vector3(0f, 0.016f, 0f), new Vector3(0.24f, 0.01f, 0.19f)), Toon(template, "a99f8f", "d8cfb8", "ece3cc", "fffbe3"));
                    break;
                }
                case "flask":
                {
                    // the sample: a small flask glowing amber with the giant's core (the camp's jar, lit)
                    var f = Hang("Flask");
                    var glass = Toon(template, "d97a3e", "f5b45c", "f2d27a", "fffbe3", "f5b45c", 1.1f);
                    glass.SetFloat("_CorruptImmune", 1f);
                    Part(f, "Body", Loft(6, 0f, R(-0.2f, 0.06f, 0.06f), R(-0.08f, 0.06f, 0.06f), R(-0.04f, 0.03f, 0.03f)), glass);
                    Part(f, "Neck", Loft(6, 0f, R(-0.04f, 0.025f, 0.025f), R(0f, 0.025f, 0.025f)), leather);
                    break;
                }
                case "bucket":
                {
                    var b = Hang("Bucket");
                    Part(b, "Body", Loft(8, 22.5f, R(-0.34f, 0.085f, 0.085f), R(-0.16f, 0.105f, 0.105f)), prop);
                    Part(b, "Band", Loft(8, 22.5f, R(-0.22f, 0.103f, 0.103f), R(-0.2f, 0.103f, 0.103f)), leather);
                    Part(b, "Handle", Box(new Vector3(0f, -0.08f, 0f), new Vector3(0.02f, 0.16f, 0.02f)), leather);
                    break;
                }
                case "cane":
                {
                    var c = Hang("Cane");
                    float len = NominalHip * kL * 0.98f;
                    Part(c, "Stick", Box(new Vector3(0f, -len * 0.5f, 0f), new Vector3(0.035f, len, 0.035f)), prop);
                    Part(c, "Crook", Box(new Vector3(0.04f, 0.0f, 0f), new Vector3(0.1f, 0.035f, 0.035f)), prop);
                    break;
                }
                case "broom":
                {
                    // held in the hand along the forearm, the head on the ground in front (posed in Pose)
                    broom = Pivot("Broom", armA.lower, new Vector3(0.01f, -0.24f, 0f));
                    Part(broom, "Handle", Box(new Vector3(0f, -0.45f, 0f), new Vector3(0.035f, 1.25f, 0.035f)), Toon(template, Leather[0], Leather[1], Leather[2], Leather[3]));
                    Part(broom, "Bristles", Loft(4, 45f, R(-1.32f, 0.11f, 0.05f), R(-1.06f, 0.04f, 0.035f)), prop);
                    Part(broom, "Tie", Box(new Vector3(0f, -1.06f, 0f), new Vector3(0.06f, 0.04f, 0.06f)), Toon(template, Leather[0], Leather[1], Leather[2], Leather[3]));
                    break;
                }
                case "sack":
                {
                    // a full sack on the back, its neck over the shoulder
                    var s = Pivot("Sack", spine, new Vector3(-0.19f, 0.36f, 0f));
                    Part(s, "Body", Loft(8, 0f, R(-0.28f, 0.08f, 0.1f), R(-0.16f, 0.13f, 0.16f), R(0.02f, 0.12f, 0.15f), R(0.1f, 0.05f, 0.06f)), prop);
                    var neckS = Part(s, "Neck", Loft(6, 0f, R(0.08f, 0.04f, 0.04f), R(0.2f, 0.03f, 0.03f)), prop);
                    neckS.localRotation = Quaternion.Euler(0, 0, -40f);
                    break;
                }
            }
        }

        static float YawFor(float dir) => dir > 0 ? ThreeQuarter : 180f - ThreeQuarter;

        void Update()
        {
            if (body == null) return;
            float dt = Time.deltaTime;
            t += dt;
            yaw = Mathf.MoveTowardsAngle(yaw, YawFor(facing), dt * 300f);
            // the look: at the giant, a little down when working with the hands
            Vector3 me = transform.localPosition;
            float dx = LookAt.x - me.x, dy = LookAt.y + 2f - (me.y + EyeHeight);
            float wantPitch = PoseName == "hold" || PoseName == "crouch" ? -14f : Mathf.Clamp(Mathf.Atan2(dy, Mathf.Max(0.6f, Mathf.Abs(dx))) * Mathf.Rad2Deg, -10f, 30f);
            float wantYaw = dx * facing < 0f ? 50f : 0f;
            headPitch = Mathf.Lerp(headPitch, wantPitch, 1f - Mathf.Exp(-dt * 6f));
            headYaw = Mathf.Lerp(headYaw, wantYaw, 1f - Mathf.Exp(-dt * 6f));
            if (t > blinkAt) blinkAt = t + 2f + Mathf.Abs(Mathf.Sin(t * 12.9898f + seed)) * 3f;
            eyes.localScale = new Vector3(1f, t > blinkAt - 0.12f ? 0.1f : 1f, 1f);
            Pose();
        }

        void Pose()
        {
            float breath = Mathf.Sin(t * Mathf.PI * 2f / gait.breathSeconds);
            float shift = Mathf.Sin(t * Mathf.PI * 2f / gait.shiftSeconds);
            body.localRotation = Quaternion.Euler(0, yaw, 0);

            float hy = hipY - 0.012f * Mathf.Abs(shift) - 0.004f * breath;
            float lean = gait.lean - gait.stoop + breath * 0.8f;
            float thighA = 3f + 7f * Mathf.Max(0f, shift), kneeA = -12f * Mathf.Max(0f, shift);
            float thighB = -2f + 7f * Mathf.Max(0f, -shift), kneeB = -12f * Mathf.Max(0f, -shift);
            float upA = 6f + breath * 1.5f, elA = 14f, upB = -4f + breath * 1.5f, elB = 18f;
            float hipRoll = 2.5f * shift;
            switch (PoseName)
            {
                case "crouch": // down on the heels by the giant's arm, the flask held out in the near hand
                    hy = hipY * 0.48f - 0.004f * breath; lean = -24f + breath;
                    thighA = 96f; kneeA = -128f; thighB = 70f; kneeB = -120f; hipRoll = 0f;
                    upA = 62f; elA = 40f; upB = 30f; elB = 70f;
                    break;
                case "point": // an arm out at the giant
                    upA = 84f; elA = 6f; lean += 3f;
                    break;
                case "hold": // the tablet held up in front, the other hand writing on it
                    upA = 34f; elA = 92f; upB = 30f; elB = 104f; lean -= 4f;
                    break;
                case "flask": // the flask held up to the light
                    upA = 58f; elA = 64f;
                    break;
                case "lantern": // the lantern held forward a little
                    upA = 24f; elA = 30f;
                    break;
            }
            if (Profile != null && Profile.prop == "cane") { upA = 18f; elA = 14f; }
            if (Profile != null && Profile.prop == "basket") { upA = Mathf.Max(upA, 4f); elA = Mathf.Max(elA, 70f); }

            hips.localPosition = new Vector3(0.0f, hy, 0f);
            hips.localRotation = Quaternion.Euler(hipRoll, 0, 0);
            spine.localRotation = Quaternion.Euler(-hipRoll * 0.6f, 0, lean);
            spine.localScale = new Vector3(1f, 1f + 0.012f * breath, 1f + 0.015f * breath);
            SetLimb(legA, thighA, kneeA, 2f);
            SetLimb(legB, thighB, kneeB, 2f);
            SetLimb(armA, upA, elA, 7f);
            SetLimb(armB, upB, elB, 7f);
            float comp = -lean;
            neck.localRotation = Quaternion.Euler(0, headYaw * 0.4f, (headPitch + comp) * 0.4f + (gait.stoop > 0f ? gait.stoop * 0.3f : 0f));
            head.localRotation = Quaternion.Euler(0, headYaw * 0.6f, (headPitch + comp) * 0.6f);
            if (broom != null) broom.localRotation = Quaternion.Euler(0, 0, -10f);
        }

        void LateUpdate()
        {
            // what hangs from a hand stays upright (a lantern, a basket, a bucket, the cane)
            if (body == null) return;
            var up = transform.parent != null ? transform.parent.rotation : Quaternion.identity;
            foreach (var h in hanging) h.rotation = up * Quaternion.Euler(0, yaw, 0);
        }
    }
}
