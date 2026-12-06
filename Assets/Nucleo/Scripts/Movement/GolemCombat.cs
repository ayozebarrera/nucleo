using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.Movement
{
    /// <summary>
    /// The golem's combat layer (batch 2, production/qa/evidence/golem-anim/plan.md): the three-hit combo and the air
    /// strike on the motor's own punch timing, the directional hurt flinch, the collapse into a stone and the unfolding
    /// on respawn. Pure pose math over <see cref="GolemAnimConfig.combat"/>: it never touches control. Poses are
    /// additive offsets; while a strike owns the arms the locomotion swing is taken off them first.
    /// </summary>
    public sealed class GolemCombat
    {
        readonly GolemAnimConfig c;
        readonly PoseData strike = new(), from = new(), clipPose = new();
        readonly GolemCurl.Uncurler uncurl;

        /// <summary>The strike playing (null when none), its index in the combo (-1 = the air strike).</summary>
        public StrikeData Strike { get; private set; }
        public int Index { get; private set; } = -1;
        /// <summary>The strike playing is the combo's heavy one.</summary>
        public bool Heavy => Strike != null && Strike.heavy;
        /// <summary>How much the strike owns the arms (0..1): the locomotion swing is blended out by this.</summary>
        public float ArmOwn { get; private set; }
        /// <summary>Curled into a stone (0..1): dying or respawning; the caller curls the body by it.</summary>
        public float Curl { get; private set; }
        /// <summary>Core light factor (dims to a cold stone on death, flares back on respawn).</summary>
        public float Core { get; private set; } = 1f;
        /// <summary>A puff of dust this frame (0 = none): the heavy strike's plant, the collapse hitting the ground.</summary>
        public float Dust { get; private set; }
        /// <summary>Dying: the collapse is playing or done (control is the caller's to lock).</summary>
        public bool Dying => deathT >= 0f;
        /// <summary>The unfolding after a respawn is playing.</summary>
        public bool Respawning => uncurl.Playing;

        float st = -1f, sinceHit = 99f, windup = 0.05f, active = 0.06f;
        float hurtT = -1f; string hurtPose;
        float deathT = -1f; bool thud;
        int lastCombo = -1;

        /// <summary>A combat layer over <paramref name="config"/>.</summary>
        public GolemCombat(GolemAnimConfig config) { c = config ?? new GolemAnimConfig(); uncurl = new GolemCurl.Uncurler(c); }

        /// <summary>Forgets everything (a new room, a teleport).</summary>
        public void Reset() { Strike = null; st = hurtT = deathT = -1f; uncurl.Stop(); ArmOwn = Curl = 0f; Core = 1f; lastCombo = -1; sinceHit = 99f; Zero(strike); }

        /// <summary>A punch starts (the motor entered its windup): picks the next strike of the combo when the last hit
        /// frame was within the chain window, the first one otherwise, the air strike off the ground. The motor's windup
        /// and active times shape the timeline, so the hit pose lands exactly on the hit frame.</summary>
        public StrikeData StartStrike(bool grounded, float motorWindup, float motorActive)
        {
            var T = c.combat;
            windup = Mathf.Max(1e-3f, motorWindup); active = Mathf.Max(0f, motorActive);
            Copy(strike, from); // from wherever the last strike's follow-through is: no snap
            if (!grounded || T.combo.Length == 0) { Strike = T.air; Index = -1; lastCombo = -1; }
            else
            {
                Index = sinceHit <= T.chainWindow && lastCombo >= 0 ? (lastCombo + 1) % T.combo.Length : 0;
                Strike = T.combo[Index]; lastCombo = Index;
            }
            st = 0f; hurtT = -1f;
            return Strike;
        }

        /// <summary>The motor's hit frame (resolves the chain window from here).</summary>
        public void HitFrame() { sinceHit = 0f; if (Heavy) Dust = Mathf.Max(Dust, 0.45f); }

        /// <summary>Hit by something: a flinch away from it (from the front: thrown back). Cuts any strike short.</summary>
        public void Hurt(bool fromFront) { hurtT = 0f; hurtPose = fromFront ? c.combat.hurtFront : c.combat.hurtBack; Strike = null; st = -1f; lastCombo = -1; }

        /// <summary>Death: the collapse into a stone starts.</summary>
        public void Die() { deathT = 0f; uncurl.Stop(); thud = false; Strike = null; st = -1f; hurtT = -1f; }

        /// <summary>Respawn: starts curled as a stone and unfolds (the shared <see cref="GolemCurl.Uncurler"/>).</summary>
        public void Respawn() { deathT = -1f; Strike = null; st = -1f; hurtT = -1f; uncurl.Start(); Curl = 1f; Core = uncurl.Core; }

        /// <summary>Length (s) of a strike's whole picture: windup, active frames, follow-through and settle.</summary>
        public float StrikeLength(StrikeData k) => windup + active + k.followIn + k.settle;

        /// <summary>Advances the layer (<paramref name="moving"/>: the player is pushing on, so the respawn hurries) and
        /// adds it to <paramref name="p"/>.</summary>
        public void Step(float dt, bool moving, ref StoneGiant.GiantPose p)
        {
            Dust = sinceHit == 0f ? Dust : 0f;
            sinceHit += dt;
            var T = c.combat;

            // ---- strike
            ArmOwn = 0f; Zero(strike);
            if (Strike != null && st >= 0f)
            {
                st += dt;
                var k = Strike;
                PoseData wind = c.Pose(k.wind), hit = c.Pose(k.hit), follow = c.Pose(k.follow);
                float w0 = windup * k.windShare, h0 = windup, h1 = windup + active, f1 = h1 + k.followIn, end = f1 + k.settle;
                if (st < w0) { PoseData.Lerp(from, wind, Ease.Apply("out", st / w0), strike); ArmOwn = 1f; }
                else if (st < h0) { PoseData.Lerp(wind, hit, Ease.Apply("in", (st - w0) / (h0 - w0)), strike); ArmOwn = 1f; }
                else if (st < h1) { Copy(hit, strike); ArmOwn = 1f; }
                else if (st < f1) { PoseData.Lerp(hit, follow, Ease.Apply("out", (st - h1) / Mathf.Max(1e-3f, k.followIn)), strike); ArmOwn = 1f; }
                else if (st < end)
                {
                    float u = Ease.Apply("inOut", (st - f1) / k.settle);
                    PoseData.Lerp(follow, Rest, u, strike); ArmOwn = 1f - u;
                }
                else { Strike = null; st = -1f; }
            }
            if (ArmOwn > 0f)
            {
                var idle = StoneGiant.GiantPose.Idle;
                p.frontHand = Vector2.Lerp(p.frontHand, idle.frontHand, ArmOwn);
                p.backHand = Vector2.Lerp(p.backHand, idle.backHand, ArmOwn);
                p.twist = Mathf.Lerp(p.twist, 0f, ArmOwn);
            }
            strike.AddTo(ref p, 1f);

            // ---- hurt: snaps in, fades out
            if (hurtT >= 0f)
            {
                hurtT += dt;
                float k = hurtT < T.hurtIn ? Ease.Apply("out", hurtT / T.hurtIn) : 1f - Ease.Apply("inOut", (hurtT - T.hurtIn) / Mathf.Max(0.01f, T.hurtTime));
                if (hurtT >= T.hurtIn + T.hurtTime) hurtT = -1f;
                else c.Pose(hurtPose).AddTo(ref p, k);
            }

            // ---- death: the collapse clip, then curled into a stone; the core goes cold
            Curl = 0f;
            if (deathT >= 0f)
            {
                deathT += dt;
                var clip = c.Clip(T.death);
                if (clip != null) { Sample(clip, Mathf.Min(deathT, clip.Length), clipPose); clipPose.AddTo(ref p, 1f); }
                Curl = Mathf.SmoothStep(0f, 1f, (deathT - T.deathCurlFrom) / (T.deathCurled - T.deathCurlFrom));
                Core = Mathf.Lerp(1f, 0.15f, Mathf.Clamp01(deathT / T.deathCurled));
                if (!thud && deathT >= T.deathThud) { thud = true; Dust = Mathf.Max(Dust, 0.7f); }
            }
            // ---- respawn: the shared unfolding out of the stone; the core flares back
            else if (uncurl.Playing) { uncurl.Step(dt, moving, ref p); Curl = uncurl.Curl; Core = uncurl.Core; }
            else Core = 1f;
        }

        static readonly PoseData Rest = new();

        void Sample(AnimClip k, float t, PoseData into) => SampleClip(c, k, t, into);

        /// <summary>Samples a keyed clip of <paramref name="cfg"/> at <paramref name="t"/> seconds into <paramref name="into"/>.</summary>
        public static void SampleClip(GolemAnimConfig cfg, AnimClip k, float t, PoseData into)
        {
            var keys = k.keys;
            int i = 1;
            while (i < keys.Length - 1 && t > keys[i].t) i++;
            var ka = keys[i - 1]; var kb = keys[i];
            float u = Ease.Apply(kb.ease, Mathf.Clamp01((t - ka.t) / Mathf.Max(1e-4f, kb.t - ka.t)));
            PoseData.Lerp(cfg.Pose(ka.pose), cfg.Pose(kb.pose), u, into);
        }

        static void Copy(PoseData s, PoseData d) => PoseData.Lerp(s, s, 0f, d);
        static void Zero(PoseData d) => PoseData.Lerp(Rest, Rest, 0f, d);
    }
}
