using System.Collections.Generic;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The friend (design/concepto.md): the young explorer-scientist who freed the giant. He does not follow; he waits at
    /// his camp near the top of La Grieta and the giant talks to him. A clean stylised low-poly humanoid built in code
    /// from flat-shaded lofts (no third-party rig fitted the rigid-part, code-animated pipeline the golem uses):
    /// explorer coat to the knee, teal scarf, satchel with glowing sample jars, goggles pushed up on scruffy hair.
    /// 1.7 m, feet at y = 0, modelled facing +x. Procedural life: breathing, weight shift, blinking, head tracking the
    /// giant, a hand gesture and nods on each line he says, and sitting on his crate by the fire when the giant is away
    /// (standing up when it comes close).
    /// </summary>
    public sealed class Friend : MonoBehaviour
    {
        // Behaviour (world metres / seconds).
        const float StandNear = 4.5f, SitFar = 5.8f, SitBlendTime = 0.7f;
        // 3/4 turn towards the camera so his front reads, not only his profile.
        const float ThreeQuarter = 32f;
        // Body (metres, model space). Hip to sole 0.88: thigh 0.42 + knee to sole 0.46.
        const float HipY = 0.88f, SeatHipY = 0.5f, StandForward = 0.3f;
        const float ThighLen = 0.42f, UpperArmLen = 0.29f;
        const float GiantEyeHeight = 2.0f;

        /// <summary>Where the giant's feet are (set by the room each frame).</summary>
        public Vector3 LookAt;
        /// <summary>True while a dialogue with him is open.</summary>
        public bool Talking;
        /// <summary>Index of the line being said (a new line starts a gesture).</summary>
        public int TalkLine = -1;
        /// <summary>Walking speed (m/s, for the gait; the owner moves the transform) and direction (+1 right, -1 left).
        /// Used in the prologue, where he walks ahead of the giant (Prologue.cs).</summary>
        public float WalkSpeed, WalkDir = 1f;
        /// <summary>Crouched (working at the giant's shackles); only without a camp.</summary>
        public bool Crouch;
        bool hasCamp = true;
        float walkPhase, walkK;
        /// <summary>Stays seated by the fire whatever the giant does (the title's set), and the fire's halo breathes.</summary>
        public bool Camped;

        sealed class Limb { public Transform upper, lower; public float side; }

        Transform body, hips, spine, neck, head, eyes, scarfTail, flameA, flameB;
        Limb armA, armB, legA, legB; // A: the -z side (camera side when facing +x), B: the +z side
        float t, sitK = 1f, yaw, facing = -1f, headYaw, headPitch, blinkAt = 2f, gestureT = 99f, lastYawTarget;
        int lastLine = -1, gestureKind;
        Material glowMat; float glowBase;
        bool sitting = true, wasTalking;

        static Material Toon(Material template, string shadow, string mid, string light, string high, string emission = null, float emissionK = 0f)
        {
            var m = new Material(template);
            m.SetColor("_ColShadow", NucleoPalette.Hex(shadow)); m.SetColor("_ColMid", NucleoPalette.Hex(mid));
            m.SetColor("_ColLight", NucleoPalette.Hex(light)); m.SetColor("_ColHigh", NucleoPalette.Hex(high));
            m.SetFloat("_MossAmount", 0f);
            m.SetColor("_Emission", emission != null ? NucleoPalette.Hex(emission) * emissionK : Color.black);
            return m;
        }

        /// <summary>Builds the friend and his camp. <paramref name="template"/> is any toon material (its shader and settings are
        /// cloned and recoloured from the palette); <paramref name="glow"/> is an additive light material for the fire's halo
        /// (may be null).</summary>
        public void Build(Material template, Material glow) => Build(template, glow, true);

        /// <summary>Builds the friend, with his camp or without it (the prologue: he is on the move, standing).</summary>
        public void Build(Material template, Material glow, bool camp)
        {
            hasCamp = camp;
            if (!camp) { sitting = false; sitK = 0f; }
            // Palette ramps (shadow, mid, light, high), all from NucleoPalette.
            var coat = Toon(template, "3a2921", "5a3d2b", "7f5738", "d97a3e");
            var coatDark = Toon(template, "1c1924", "3a2921", "5a3d2b", "7f5738");
            var skin = Toon(template, "7f5738", "c99e68", "c99e68", "f2d27a");
            var scarf = Toon(template, "0e4f5c", "168089", "22a6a6", "4fd0c4");
            var trousers = Toon(template, "26232c", "3f3b45", "5f5a5c", "837b75");
            var leather = Toon(template, "110e17", "1c1924", "3a2921", "5a3d2b");
            var hair = Toon(template, "110e17", "1c1924", "3a2921", "5a3d2b");
            var satchel = Toon(template, "3a2921", "7f5738", "a6784b", "c99e68");
            var brass = Toon(template, "7f5738", "d97a3e", "f5b45c", "f2d27a");
            var jar = Toon(template, "0e4f5c", "22a6a6", "4fd0c4", "a6eedf", "4fd0c4", 0.6f);
            var dark = Toon(template, "110e17", "110e17", "110e17", "1c1924");
            var wood = Toon(template, "1c1924", "3a2921", "5a3d2b", "7f5738");
            var woodLight = Toon(template, "3a2921", "5a3d2b", "7f5738", "a6784b");
            var stone = Toon(template, "26232c", "3f3b45", "5f5a5c", "837b75");
            var blanket = Toon(template, "0e4f5c", "17434a", "1f5f63", "2f7f7a");
            var blanketStripe = Toon(template, "3a2921", "a6784b", "c99e68", "f2d27a");
            var fireOut = Toon(template, "d97a3e", "f5b45c", "f2d27a", "fffbe3", "f5b45c", 0.9f);
            var fireIn = Toon(template, "f5b45c", "f2d27a", "fffbe3", "fffbe3", "f2d27a", 1.2f);
            var lamp = Toon(template, "f5b45c", "f2d27a", "fffbe3", "fffbe3", "f5b45c", 1.0f);
            foreach (var m in new[] { fireOut, fireIn, lamp, jar }) m.SetFloat("_CorruptImmune", 1f);

            if (camp) { BuildCamp(wood, woodLight, stone, blanket, blanketStripe, fireOut, fireIn, lamp, jar, leather, brass, glow); BuildGlyphWork(template, stone); }

            body = Pivot("Body", transform, Vector3.zero);
            hips = Pivot("Hips", body, new Vector3(0, HipY, 0));
            // Pelvis, belt and the back flap of the coat (the front flaps ride on the thighs so they follow a sit).
            Part(hips, "Pelvis", Loft(8, 0f, R(-0.08f, 0.115f, 0.15f), R(0.08f, 0.125f, 0.16f)), coat);
            Part(hips, "Belt", Loft(8, 0f, R(0.04f, 0.13f, 0.165f), R(0.09f, 0.13f, 0.165f)), leather);
            Part(hips, "CoatBack", Loft(6, 0f, R(0.06f, 0.1f, 0.17f, -0.03f), R(-0.36f, 0.07f, 0.2f, -0.1f)), coat);

            legA = Leg(-1f, trousers, coat, leather);
            legB = Leg(1f, trousers, coat, leather);

            spine = Pivot("Spine", hips, new Vector3(0, 0.08f, 0));
            Part(spine, "Torso", Loft(8, 0f, R(0f, 0.12f, 0.155f), R(0.22f, 0.135f, 0.175f, 0.01f), R(0.4f, 0.125f, 0.19f), R(0.47f, 0.08f, 0.12f)), coat);
            // Coat lapels: a darker V on the chest front.
            Part(spine, "Lapel", Box(new Vector3(0.115f, 0.3f, 0f), new Vector3(0.04f, 0.2f, 0.1f)), coatDark);
            // Satchel strap across the chest (a tilted band) and the bag riding on the camera-side hip.
            var strap = Part(spine, "Strap", Loft(8, 0f, R(-0.02f, 0.14f, 0.2f), R(0.02f, 0.14f, 0.2f)), leather);
            strap.localPosition = new Vector3(0, 0.22f, 0); strap.localRotation = Quaternion.Euler(-38f, 0, 0);
            var bag = Pivot("Satchel", hips, new Vector3(-0.04f, 0.0f, -0.2f));
            Part(bag, "Bag", Box(new Vector3(0, -0.04f, 0), new Vector3(0.24f, 0.18f, 0.09f)), satchel);
            Part(bag, "Flap", Box(new Vector3(0, 0.02f, -0.012f), new Vector3(0.25f, 0.07f, 0.08f)), leather);
            for (int i = 0; i < 2; i++)
            {
                var j = Part(bag, "Jar", Loft(6, 0f, R(0f, 0.028f, 0.028f), R(0.09f, 0.028f, 0.028f)), jar);
                j.localPosition = new Vector3(-0.06f + i * 0.07f, 0.03f, 0.012f); j.localRotation = Quaternion.Euler(0, 0, i == 0 ? 8f : -6f);
                var cap = Part(j, "Cap", Loft(6, 0f, R(0.09f, 0.032f, 0.032f), R(0.11f, 0.032f, 0.032f)), brass);
            }

            // Scarf: a thick wrap round the neck, a tail over the back that sways, a short end on the chest.
            Part(spine, "ScarfWrap", Loft(8, 0f, R(0.38f, 0.13f, 0.15f), R(0.45f, 0.12f, 0.14f), R(0.52f, 0.09f, 0.1f)), scarf);
            scarfTail = Pivot("ScarfTail", spine, new Vector3(-0.1f, 0.46f, 0.05f));
            Part(scarfTail, "Tail", Loft(4, 45f, R(0f, 0.05f, 0.075f), R(-0.3f, 0.04f, 0.07f)), scarf);
            Part(spine, "ScarfEnd", Box(new Vector3(0.11f, 0.33f, -0.07f), new Vector3(0.05f, 0.18f, 0.08f)), scarf);

            armA = Arm(-1f, coat, coatDark, skin);
            armB = Arm(1f, coat, coatDark, skin);

            neck = Pivot("Neck", spine, new Vector3(0, 0.47f, 0));
            Part(neck, "NeckSkin", Loft(6, 0f, R(-0.02f, 0.05f, 0.05f), R(0.07f, 0.05f, 0.05f)), skin);
            head = Pivot("Head", neck, new Vector3(0.01f, 0.06f, 0));
            Part(head, "Skull", Loft(8, 0f, R(0f, 0.075f, 0.07f, 0.015f), R(0.05f, 0.105f, 0.092f, 0.015f), R(0.13f, 0.12f, 0.105f), R(0.21f, 0.11f, 0.1f), R(0.25f, 0.07f, 0.07f)), skin);
            Part(head, "Nose", Box(new Vector3(0.125f, 0.095f, 0f), new Vector3(0.05f, 0.04f, 0.035f)), skin);
            Part(head, "Ear", Box(new Vector3(-0.01f, 0.11f, 0f), new Vector3(0.05f, 0.06f, 0.22f)), skin);
            eyes = Pivot("Eyes", head, new Vector3(0.1f, 0.12f, 0f));
            Part(eyes, "EyeA", Box(new Vector3(0.008f, 0f, -0.048f), new Vector3(0.03f, 0.042f, 0.028f)), dark);
            Part(eyes, "EyeB", Box(new Vector3(0.008f, 0f, 0.048f), new Vector3(0.03f, 0.042f, 0.028f)), dark);
            // Scruffy hair: a cap over the top and back, a nape block and a few tufts sticking out.
            Part(head, "Hair", Loft(8, 0f, R(0.15f, 0.128f, 0.114f, -0.012f), R(0.22f, 0.125f, 0.113f, -0.012f), R(0.29f, 0.085f, 0.085f, -0.02f), R(0.31f, 0.04f, 0.04f, -0.02f)), hair);
            Part(head, "Nape", Box(new Vector3(-0.075f, 0.1f, 0f), new Vector3(0.09f, 0.14f, 0.2f)), hair);
            var tuftRot = new[] { new Vector3(0, 0, 70f), new Vector3(20f, 0, 40f), new Vector3(-25f, 0, 55f), new Vector3(0, 0, -20f) };
            var tuftPos = new[] { new Vector3(-0.1f, 0.24f, 0f), new Vector3(-0.05f, 0.29f, 0.05f), new Vector3(-0.06f, 0.28f, -0.06f), new Vector3(0.06f, 0.28f, 0.02f) };
            for (int i = 0; i < tuftRot.Length; i++)
            {
                var tf = Part(head, "Tuft", ProcMesh.Spike(410 + i, 0.1f, 0.035f), hair);
                tf.localPosition = tuftPos[i]; tf.localRotation = Quaternion.Euler(tuftRot[i]);
            }
            // Goggles pushed up on the forehead: a strap round the head and two brass lenses at the front.
            Part(head, "GoggleBand", Loft(8, 0f, R(0.17f, 0.132f, 0.12f, -0.005f), R(0.2f, 0.132f, 0.12f, -0.005f)), leather);
            for (int s = -1; s <= 1; s += 2)
            {
                var lens = Part(head, "Lens", Loft(6, 0f, R(0f, 0.035f, 0.035f), R(0.04f, 0.03f, 0.03f)), brass);
                lens.localPosition = new Vector3(0.1f, 0.2f, s * 0.048f); lens.localRotation = Quaternion.Euler(0, 0, -75f);
            }

            yaw = lastYawTarget = YawFor(facing);
            Pose(0f);
        }

        Limb Leg(float side, Material trousers, Material coat, Material boots)
        {
            var l = new Limb { side = side };
            l.upper = Pivot(side < 0 ? "ThighA" : "ThighB", hips, new Vector3(0, -0.02f, side * 0.085f));
            Part(l.upper, "Thigh", Loft(6, 0f, R(0.02f, 0.085f, 0.08f), R(-ThighLen, 0.065f, 0.062f)), trousers);
            // Front flap of the coat, to the knee.
            Part(l.upper, "CoatFlap", Loft(6, 0f, R(0.03f, 0.11f, 0.1f, 0.012f), R(-0.34f, 0.105f, 0.1f, 0.03f)), coat);
            l.lower = Pivot("Knee", l.upper, new Vector3(0, -ThighLen, 0));
            Part(l.lower, "Shin", Loft(6, 0f, R(0.01f, 0.065f, 0.06f), R(-0.32f, 0.055f, 0.052f)), trousers);
            Part(l.lower, "Boot", Loft(6, 0f, R(-0.27f, 0.07f, 0.066f), R(-0.46f, 0.078f, 0.07f, 0.01f)), boots);
            Part(l.lower, "Toe", Box(new Vector3(0.085f, -0.425f, 0f), new Vector3(0.15f, 0.07f, 0.12f)), boots);
            return l;
        }

        Limb Arm(float side, Material coat, Material cuff, Material skin)
        {
            var l = new Limb { side = side };
            l.upper = Pivot(side < 0 ? "ArmA" : "ArmB", spine, new Vector3(0, 0.4f, side * 0.225f));
            Part(l.upper, "UpperArm", Loft(6, 0f, R(0.04f, 0.065f, 0.065f), R(-UpperArmLen, 0.052f, 0.052f)), coat);
            l.lower = Pivot("Elbow", l.upper, new Vector3(0, -UpperArmLen, 0));
            Part(l.lower, "Forearm", Loft(6, 0f, R(0.02f, 0.052f, 0.052f), R(-0.2f, 0.05f, 0.05f)), coat);
            Part(l.lower, "Cuff", Loft(6, 0f, R(-0.17f, 0.058f, 0.058f), R(-0.22f, 0.058f, 0.058f)), cuff);
            Part(l.lower, "Hand", Loft(6, 0f, R(-0.21f, 0.04f, 0.034f, 0.005f), R(-0.25f, 0.045f, 0.036f, 0.01f), R(-0.3f, 0.03f, 0.028f, 0.012f)), skin);
            return l;
        }

        void BuildCamp(Material wood, Material woodLight, Material stone, Material blanket, Material stripe, Material fireOut,
                       Material fireIn, Material lamp, Material jar, Material leather, Material brass, Material glow)
        {
            var camp = Pivot("Camp", transform, Vector3.zero);
            // The crate he sits on (seat top at 0.42).
            Part(camp, "Seat", Box(new Vector3(0, 0.2f, 0.05f), new Vector3(0.46f, 0.4f, 0.4f)), wood);
            Part(camp, "SeatLid", Box(new Vector3(0, 0.415f, 0.05f), new Vector3(0.5f, 0.05f, 0.44f)), woodLight);
            Part(camp, "SeatBand", Box(new Vector3(0, 0.2f, 0.05f), new Vector3(0.48f, 0.06f, 0.42f)), woodLight);
            // Fire on his left (towards where the giant comes in from), a ring of stones, crossed sticks and two flames.
            var fire = Pivot("Fire", camp, new Vector3(-0.95f, 0f, 0.25f));
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f;
                var st = Part(fire, "Stone", ProcMesh.Rock(420 + i, new Vector3(0.13f, 0.09f, 0.11f), 0, 0.12f), stone);
                st.localPosition = new Vector3(Mathf.Cos(a) * 0.24f, 0.035f, Mathf.Sin(a) * 0.2f);
            }
            for (int i = 0; i < 3; i++)
            {
                var stick = Part(fire, "Stick", Box(Vector3.zero, new Vector3(0.36f, 0.04f, 0.04f)), wood);
                stick.localPosition = new Vector3(0, 0.07f, 0); stick.localRotation = Quaternion.Euler(0, i * 60f, i == 1 ? 18f : -14f);
            }
            flameA = Part(fire, "Flame", ProcMesh.Spike(430, 0.36f, 0.12f), fireOut); flameA.localPosition = new Vector3(0, 0.08f, 0);
            flameB = Part(fire, "FlameCore", ProcMesh.Spike(431, 0.22f, 0.07f), fireIn); flameB.localPosition = new Vector3(0.02f, 0.08f, -0.06f);
            if (glow != null)
            {
                var q = new Mesh { name = "FireGlow" };
                const float r = 0.9f;
                q.vertices = new[] { new Vector3(-r, -r, 0), new Vector3(r, -r, 0), new Vector3(-r, r, 0), new Vector3(r, r, 0) };
                q.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                q.triangles = new[] { 0, 2, 1, 1, 2, 3 };
                var h = new GameObject("Glow");
                h.transform.SetParent(fire, false);
                h.transform.localPosition = new Vector3(0, 0.35f, 0.3f);
                h.AddComponent<MeshFilter>().sharedMesh = q;
                h.AddComponent<MeshRenderer>().sharedMaterial = glow;
                glowMat = glow; glowBase = glow.HasProperty("_Intensity") ? glow.GetFloat("_Intensity") : 0f;
            }
            // Bedroll behind on the right: a flat blanket with a stripe and the rolled end.
            var bed = Pivot("Bedroll", camp, new Vector3(0.85f, 0f, 0.7f));
            Part(bed, "Blanket", Box(new Vector3(0, 0.025f, 0), new Vector3(1.0f, 0.05f, 0.5f)), blanket);
            Part(bed, "Stripe", Box(new Vector3(-0.15f, 0.03f, 0), new Vector3(0.08f, 0.055f, 0.52f)), stripe);
            var roll = Part(bed, "Roll", Loft(8, 0f, R(-0.27f, 0.11f, 0.11f), R(0.27f, 0.11f, 0.11f)), blanket);
            roll.localPosition = new Vector3(0.46f, 0.11f, 0); roll.localRotation = Quaternion.Euler(90f, 0, 0);
            // Crate of samples in front on the right: an open box of glowing jars, a lantern on the corner.
            var box = Pivot("Samples", camp, new Vector3(0.62f, 0f, -0.05f));
            Part(box, "Crate", Box(new Vector3(0, 0.13f, 0), new Vector3(0.38f, 0.26f, 0.3f)), wood);
            Part(box, "Rim", Box(new Vector3(0, 0.255f, 0), new Vector3(0.4f, 0.03f, 0.32f)), woodLight);
            for (int i = 0; i < 3; i++)
            {
                var j = Part(box, "Jar", Loft(6, 0f, R(0f, 0.04f, 0.04f), R(0.13f, 0.04f, 0.04f)), jar);
                j.localPosition = new Vector3(-0.11f + i * 0.09f, 0.18f, 0.02f * (i - 1)); j.localRotation = Quaternion.Euler(0, 0, (i - 1) * 9f);
                var c = Part(j, "Cap", Loft(6, 0f, R(0.13f, 0.045f, 0.045f), R(0.16f, 0.045f, 0.045f)), brass);
            }
            var lantern = Pivot("Lantern", box, new Vector3(0.13f, 0.27f, -0.08f));
            Part(lantern, "Base", Box(new Vector3(0, 0.015f, 0), new Vector3(0.1f, 0.03f, 0.1f)), leather);
            Part(lantern, "Light", Box(new Vector3(0, 0.08f, 0), new Vector3(0.075f, 0.1f, 0.075f)), lamp);
            Part(lantern, "Top", Loft(4, 45f, R(0.13f, 0.08f, 0.08f), R(0.17f, 0.02f, 0.02f)), leather);
        }

        /// <summary>
        /// His study of the glyphs (la-grieta.md GD2: told without words, seen from the start). Read at game zoom: a tall,
        /// dark standing slab behind the camp with the inscription's three signs chalked large across it in a row, two
        /// copied pages pinned under them (each with a sign in charcoal), two flat stones in
        /// front with a sign each, and an open page on the ground by the crate. The signs are the inscription's (GlyphArt),
        /// the same as G9's mural and G7's glyph door.
        /// </summary>
        void BuildGlyphWork(Material template, Material stone)
        {
            var work = Pivot("GlyphWork", transform, Vector3.zero);
            var paper = GlyphArt.PaperMat(template);
            var charcoal = GlyphArt.Ink(template, "110e17", "1c1924", "26232c", "3a2921");
            var chalk = GlyphArt.Ink(template, "a99f8f", "d8cfb8", "fffbe3", "fffbe3");
            var slate = Toon(template, "110e17", "1c1924", "26232c", "3f3b45");
            var pin = Toon(template, "5a3d2b", "a6784b", "c99e68", "f2d27a");
            // the standing slab behind him on the right, dark so the chalk reads; its foot buried (nothing floats)
            var board = Pivot("Board", work, new Vector3(1.7f, 0f, 1.25f));
            var slab = Part(board, "Stone", ProcMesh.Rock(440, new Vector3(2.1f, 2.7f, 0.5f), 1, 0.06f, 0.3f), slate);
            slab.localPosition = new Vector3(0f, 1.15f, 0f); slab.localRotation = Quaternion.Euler(0, 0, -3f);
            // the three signs chalked large across the top, in the inscription's order, each a little askew (hand copied)
            const float big = 0.52f, z = -0.29f;
            for (int i = 0; i < GlyphArt.Count; i++)
                GlyphArt.Put(board, "Chalk", i, new Vector2(big, big), chalk, new Vector3((i - 1) * 0.6f, 1.82f - Mathf.Abs(i - 1) * 0.05f, z), (i - 1) * -5f);
            // two copied pages pinned under them, askew; a brass pin at the top of each
            for (int i = 0; i < 2; i++)
            {
                var sheet = Pivot("Page", board, new Vector3(-0.42f + i * 0.86f, 0.95f - i * 0.1f, z - 0.01f));
                sheet.localRotation = Quaternion.Euler(0, 0, i == 0 ? 7f : -6f);
                GlyphArt.Put(sheet, "Paper", -1, new Vector2(0.62f, 0.78f), paper, Vector3.zero).GetComponent<MeshFilter>().sharedMesh = PaperQuad(0.62f, 0.78f);
                GlyphArt.Put(sheet, "Copy", i == 0 ? 1 : 2, new Vector2(0.42f, 0.42f), charcoal, new Vector3(0f, 0.04f, -0.01f));
                var p = Part(sheet, "Pin", ProcMesh.Rock(447 + i, new Vector3(0.07f, 0.07f, 0.05f), 0, 0.1f), pin);
                p.localPosition = new Vector3(0f, 0.33f, -0.03f);
            }
            // two flat stones in front of the fire, each with a sign copied in chalk
            for (int i = 0; i < 2; i++)
            {
                var st = Pivot("GlyphStone", work, new Vector3(-0.25f + i * 0.8f, 0f, -0.55f - i * 0.08f));
                var rock = Part(st, "Stone", ProcMesh.Rock(445 + i, new Vector3(0.72f, 0.56f, 0.26f), 1, 0.07f, 0.4f), slate);
                rock.localPosition = new Vector3(0f, 0.22f, 0f); rock.localRotation = Quaternion.Euler(-12f, 0, i == 0 ? 7f : -9f);
                GlyphArt.Put(st, "Sign", i == 0 ? 0 : 1, new Vector2(0.34f, 0.34f), chalk, new Vector3(0f, 0.26f, -0.16f), i == 0 ? 7f : -9f);
            }
            // an open page on the ground by the samples crate, tilted up to be read
            var loose = Pivot("LooseSheet", work, new Vector3(1.2f, 0.08f, -0.45f));
            loose.localRotation = Quaternion.Euler(55f, 0, 10f);
            GlyphArt.Put(loose, "Paper", -1, new Vector2(0.5f, 0.62f), paper, Vector3.zero).GetComponent<MeshFilter>().sharedMesh = PaperQuad(0.5f, 0.62f);
            GlyphArt.Put(loose, "Copy", 0, new Vector2(0.34f, 0.34f), charcoal, new Vector3(0f, 0.02f, -0.008f));
        }

        static Mesh PaperQuad(float w, float h)
        {
            var m = GlyphArt.Quad(0, new Vector2(w, h));
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            return m;
        }

        static float YawFor(float dir) => dir > 0 ? ThreeQuarter : 180f - ThreeQuarter;

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            if (body == null) return;
            Vector3 me = transform.position;
            float dx = LookAt.x - me.x, dist = Mathf.Abs(dx);

            // Sit by the fire while the giant is away, stand when it comes close or talks to him.
            if (Camped) sitting = true;
            else if (!hasCamp) sitting = Crouch && !Talking && WalkSpeed < 0.05f;
            else if (Talking || dist < StandNear) sitting = false;
            else if (dist > SitFar) sitting = true;
            walkK = Mathf.MoveTowards(walkK, WalkSpeed > 0.05f ? 1f : 0f, dt * 5f);
            walkPhase += dt * WalkSpeed * 2.4f * Mathf.PI / 1.0f;
            sitK = Mathf.MoveTowards(sitK, sitting ? 1f : 0f, dt / SitBlendTime);

            // Facing: towards the giant when standing (with a dead zone), towards the fire when seated.
            if (WalkSpeed > 0.05f) facing = WalkDir >= 0f ? 1f : -1f;
            else if (!hasCamp) { if (Mathf.Abs(dx) > 0.35f) facing = Mathf.Sign(dx); }
            else if (!sitting && sitK < 0.5f) { if (Mathf.Abs(dx) > 0.35f) facing = Mathf.Sign(dx); }
            else if (sitK > 0.5f) facing = -1f;
            yaw = Mathf.MoveTowardsAngle(yaw, YawFor(facing), dt * 240f);

            // Head: towards the giant's eyes, within what a neck can do (the rest of a sideways look turns the face to us).
            float dy = (LookAt.y + GiantEyeHeight) - (me.y + (sitK > 0.5f ? 1.15f : 1.6f));
            bool giantInFront = dx * facing > 0f;
            float wantPitch = Mathf.Clamp(Mathf.Atan2(dy, Mathf.Max(0.6f, dist)) * Mathf.Rad2Deg, -20f, 40f);
            float wantYaw = giantInFront ? 0f : 55f; // behind him: glance back over the camera-side shoulder
            if (dist > 9f) { wantPitch = sitK > 0.5f ? -18f : -5f; wantYaw = sitK > 0.5f ? 0f : 15f; } // far: watch the fire
            headPitch = Mathf.Lerp(headPitch, wantPitch, 1f - Mathf.Exp(-dt * 5f));
            headYaw = Mathf.Lerp(headYaw, wantYaw, 1f - Mathf.Exp(-dt * 4f));

            // A new line said: a gesture (open hand up, or explaining forward), alternating.
            if (Talking && (TalkLine != lastLine || !wasTalking)) { gestureT = 0f; gestureKind = Mathf.Max(0, TalkLine) % 2; }
            lastLine = Talking ? TalkLine : -1; wasTalking = Talking;
            gestureT += dt;

            // Blink every few seconds.
            if (t > blinkAt) blinkAt = t + 2.2f + Mathf.Abs(Mathf.Sin(t * 12.9898f)) * 3f;
            float blink = t > blinkAt - 0.12f ? 0.1f : 1f;
            eyes.localScale = new Vector3(1f, blink, 1f);

            if (flameA != null)
            {
                float f = Mathf.Sin(t * 13f) * 0.12f + Mathf.Sin(t * 7.3f) * 0.1f;
                flameA.localScale = new Vector3(1f - f * 0.4f, 1f + f, 1f - f * 0.4f);
                flameB.localScale = new Vector3(1f, 1f - f * 0.8f, 1f);
                flameA.localRotation = Quaternion.Euler(0, t * 40f, Mathf.Sin(t * 5.1f) * 6f);
                // At the title the halo breathes with the flames (a fire seen at dusk, not a lamp).
                if (Camped && glowMat != null) glowMat.SetFloat("_Intensity", glowBase * (1.15f + f * 1.2f + Mathf.Sin(t * 2.1f) * 0.08f));
            }
            Pose(dt);
        }

        static float Smooth(float k) => k * k * (3f - 2f * k);

        void Pose(float dt)
        {
            float k = Smooth(sitK);
            float breath = Mathf.Sin(t * Mathf.PI * 2f / 3.6f);
            float shift = Mathf.Sin(t * Mathf.PI * 2f / 7.5f); // weight from one leg to the other
            float rise = Mathf.Sin(sitK * Mathf.PI);           // mid-way through standing up / sitting down

            body.localRotation = Quaternion.Euler(0, yaw, 0);
            // --- Standing ---
            float sHipY = HipY - 0.012f * Mathf.Abs(shift) - 0.004f * breath;
            float sLean = -2f + breath * 0.8f;
            float thighA = 3f + 7f * Mathf.Max(0f, shift), kneeA = -12f * Mathf.Max(0f, shift);
            float thighB = -2f + 7f * Mathf.Max(0f, -shift), kneeB = -12f * Mathf.Max(0f, -shift);
            float armUpA = 6f + breath * 1.5f, elbowA = 14f, armUpB = -4f + breath * 1.5f, elbowB = 18f;
            float hipRoll = 2.5f * shift;
            // --- Seated on the crate: forearms on the knees, leaning to the fire ---
            float cHipY = SeatHipY - 0.004f * breath;
            float cLean = -14f + breath * 1f;
            float cThighA = 82f, cKneeA = -72f, cThighB = 94f, cKneeB = -96f;
            float cArmUp = 28f, cElbow = 62f;

            float hipY = Mathf.Lerp(sHipY, cHipY, k);
            float hipX = Mathf.Lerp(StandForward, 0f, k);
            float lean = Mathf.Lerp(sLean, cLean, k) - 22f * rise;
            hips.localPosition = new Vector3(hipX, hipY, 0f);
            hips.localRotation = Quaternion.Euler(Mathf.Lerp(hipRoll, 0f, k), 0, 0);
            spine.localRotation = Quaternion.Euler(Mathf.Lerp(-hipRoll * 0.6f, 0f, k), 0, lean);
            spine.localScale = new Vector3(1f, 1f + 0.012f * breath, 1f + 0.015f * breath);
            // --- Walking (prologue): legs swing from the hip, the knee bends on the swing, arms counter-swing ---
            float sw = Mathf.Sin(walkPhase), w = Smooth(walkK);
            float wThighA = 26f * sw, wThighB = -26f * sw;
            float wKneeA = -8f - 46f * Mathf.Max(0f, Mathf.Sin(walkPhase - 0.9f)), wKneeB = -8f - 46f * Mathf.Max(0f, -Mathf.Sin(walkPhase - 0.9f));
            thighA = Mathf.Lerp(thighA, wThighA, w); thighB = Mathf.Lerp(thighB, wThighB, w);
            kneeA = Mathf.Lerp(kneeA, wKneeA, w); kneeB = Mathf.Lerp(kneeB, wKneeB, w);
            hips.localPosition += new Vector3(0f, -0.03f * w * Mathf.Abs(Mathf.Cos(walkPhase)), 0f);
            armUpA = Mathf.Lerp(armUpA, -22f * sw, w); armUpB = Mathf.Lerp(armUpB, 22f * sw, w);
            elbowA = Mathf.Lerp(elbowA, 24f, w); elbowB = Mathf.Lerp(elbowB, 24f, w);
            SetLimb(legA, Mathf.Lerp(thighA, cThighA, k), Mathf.Lerp(kneeA, cKneeA, k), 2f);
            SetLimb(legB, Mathf.Lerp(thighB, cThighB, k), Mathf.Lerp(kneeB, cKneeB, k), 2f);

            float upA = Mathf.Lerp(armUpA, cArmUp, k), elA = Mathf.Lerp(elbowA, cElbow, k);
            float upB = Mathf.Lerp(armUpB, cArmUp - 6f, k), elB = Mathf.Lerp(elbowB, cElbow + 8f, k);
            // Talking gesture with the camera-side arm (A faces us when he faces +x, B when he faces -x).
            float g = Talking ? Smooth(Mathf.Clamp01(gestureT / 0.25f)) * (1f - Smooth(Mathf.Clamp01((gestureT - 1.1f) / 0.45f))) : 0f;
            float gUp = gestureKind == 0 ? 38f : 62f, gEl = gestureKind == 0 ? 110f : 28f;
            float wave = gestureKind == 0 ? Mathf.Sin(gestureT * 9f) * 8f * g : 0f;
            bool aNear = facing > 0f;
            if (aNear) { upA = Mathf.Lerp(upA, gUp, g); elA = Mathf.Lerp(elA, gEl, g) + wave; }
            else { upB = Mathf.Lerp(upB, gUp, g); elB = Mathf.Lerp(elB, gEl, g) + wave; }
            SetLimb(armA, upA, elA, 7f);
            SetLimb(armB, upB, elB, 7f);

            // Nods while talking (two dips at the start of each line), plus the gaze.
            float nod = Talking ? -9f * Mathf.Max(0f, Mathf.Sin(Mathf.Clamp(gestureT, 0f, 1.4f) * Mathf.PI * 2f / 0.7f)) : 0f;
            float pitch = headPitch + nod;
            // The look is shared by neck and head; a lean of the spine is compensated so the gaze holds.
            float comp = -lean;
            neck.localRotation = Quaternion.Euler(0, headYaw * 0.4f, (pitch + comp) * 0.4f);
            head.localRotation = Quaternion.Euler(0, headYaw * 0.6f, (pitch + comp) * 0.6f);

            // Scarf tail lags and sways.
            if (scarfTail != null)
                scarfTail.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.7f) * 4f, 0, -lean * 0.6f - 8f + Mathf.Sin(t * 2.3f) * 5f);
        }

        static void SetLimb(Limb l, float upper, float lower, float spread)
        {
            // Swing about z (positive = forward for a hanging limb); roll about x away from the body on each side.
            l.upper.localRotation = Quaternion.Euler(-l.side * spread, 0, upper);
            l.lower.localRotation = Quaternion.Euler(0, 0, lower);
        }

        // ---- Mesh building ----

        static Vector4 R(float y, float rx, float rz, float cx = 0f) => new(y, rx, rz, cx);

        static Transform Pivot(string name, Transform parent, Vector3 at)
        {
            var p = new GameObject(name).transform;
            p.SetParent(parent, false);
            p.localPosition = at;
            return p;
        }

        static Transform Part(Transform parent, string name, Mesh mesh, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go.transform;
        }

        /// <summary>An axis-aligned box (flat shaded) centred on <paramref name="c"/>.</summary>
        static Mesh Box(Vector3 c, Vector3 size)
        {
            float k = Mathf.Sqrt(2f) * 0.5f;
            var m = Loft(4, 45f, new Vector4(c.y - size.y * 0.5f, size.x * k, size.z * k, c.x), new Vector4(c.y + size.y * 0.5f, size.x * k, size.z * k, c.x));
            if (Mathf.Abs(c.z) > 1e-5f)
            {
                var v = m.vertices;
                for (int i = 0; i < v.Length; i++) v[i].z += c.z;
                m.vertices = v; m.RecalculateBounds();
            }
            return m;
        }

        /// <summary>
        /// A closed, flat-shaded loft along +y: each ring is (y, radius along x, radius along z, centre x), with
        /// <paramref name="sides"/> corners starting at <paramref name="phase"/> degrees. Faces are oriented outwards.
        /// </summary>
        static Mesh Loft(int sides, float phase, params Vector4[] rings)
        {
            var v = new List<Vector3>();
            var tris = new List<int>();
            foreach (var r in rings)
                for (int s = 0; s < sides; s++)
                {
                    float a = (phase + 360f * s / sides) * Mathf.Deg2Rad;
                    v.Add(new Vector3(r.w + Mathf.Max(0.004f, r.y) * Mathf.Cos(a), r.x, Mathf.Max(0.004f, r.z) * Mathf.Sin(a)));
                }
            void Tri(int a, int b, int c, Vector3 outward)
            {
                Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                if (Vector3.Dot(n, outward) < 0f) tris.AddRange(new[] { a, c, b }); else tris.AddRange(new[] { a, b, c });
            }
            for (int i = 0; i + 1 < rings.Length; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = i * sides + s, b = i * sides + (s + 1) % sides, c = a + sides, d = b + sides;
                    float my = (rings[i].x + rings[i + 1].x) * 0.5f, mcx = (rings[i].w + rings[i + 1].w) * 0.5f;
                    Vector3 mid = (v[a] + v[b] + v[c] + v[d]) * 0.25f;
                    Vector3 o = mid - new Vector3(mcx, my, 0f);
                    Tri(a, c, d, o); Tri(a, d, b, o);
                }
            int bot = v.Count; v.Add(new Vector3(rings[0].w, rings[0].x, 0f));
            int top = v.Count; var last = rings[rings.Length - 1]; v.Add(new Vector3(last.w, last.x, 0f));
            int lo = (rings.Length - 1) * sides;
            for (int s = 0; s < sides; s++)
            {
                Tri(bot, s, (s + 1) % sides, Vector3.down);
                Tri(top, lo + s, lo + (s + 1) % sides, Vector3.up);
            }
            return ProcMesh.Flat(v, tris, "FriendLoft");
        }
    }
}
