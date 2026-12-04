using System.Globalization;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The life HUD, one composed piece with no panel behind it (design/arte/ui-estilo.md § HUD de vida): the golem's
    /// core as a round vessel in a mossy stone ring (it fills with the core's light), a stone arm reaching right from
    /// it with one heart-stone set along it per heart (a lost heart is a dark cracked socket), the heart the heart
    /// stones are forming after them, and the amber carried hanging under the arm. Every part has an ink outline so
    /// it reads over any biome. It shakes for a moment on a hit (the lost heart flashes pale) and a regained heart
    /// glints. Only draws: the state it shows belongs to the game.
    /// </summary>
    public sealed class HudLife
    {
        /// <summary>What the piece shows this frame.</summary>
        public struct View
        {
            /// <summary>Hearts held and hearts in all.</summary>
            public int health, maxHealth;
            /// <summary>Loose heart stones towards the next heart, and how many make one.</summary>
            public int looseStones, stonesPerHeart;
            /// <summary>The core's light 0..1; whole; on the beat of a full core; a refused use (greyed).</summary>
            public float core; public bool coreFull, coreBeat, coreDenied;
            /// <summary>False before the golem has a core meter (the vessel shows empty).</summary>
            public bool hasCore;
            /// <summary>Amber shown, and whether it just changed (lit for a moment).</summary>
            public int amber; public bool amberFlash;
        }

        const float ShakeSeconds = 0.32f, FlashSeconds = 0.22f, GlintSeconds = 0.45f;
        const int Pitch = 20; // one heart setting every 20 px along the arm

        int lastHealth = -1;
        float shakeAt = -10f;
        readonly float[] lostAt = new float[32], gainedAt = new float[32];

        /// <summary>Forgets what was shown (a load, a new game): the next frame animates nothing.</summary>
        public void Reset() { lastHealth = -1; shakeAt = -10f; for (int i = 0; i < lostAt.Length; i++) lostAt[i] = gainedAt[i] = -10f; }

        /// <summary>Draws the piece with its top-left corner at (<paramref name="x"/>, <paramref name="y"/>), between
        /// PixelUi.Begin and End. Returns its size in game pixels.</summary>
        public Vector2 Draw(float x, float y, View v)
        {
            float now = Time.unscaledTime;
            if (lastHealth < 0) { Reset(); lastHealth = v.health; }
            if (v.health < lastHealth)
            {
                shakeAt = now;
                for (int i = Mathf.Max(0, v.health); i < lastHealth && i < lostAt.Length; i++) lostAt[i] = now;
            }
            else if (v.health > lastHealth)
                for (int i = Mathf.Max(0, lastHealth); i < v.health && i < gainedAt.Length; i++) gainedAt[i] = now;
            lastHealth = v.health;

            // The hit shake: two pixels at first, then one, on a fixed pattern (no randomness: captures repeat).
            float st = now - shakeAt;
            if (st >= 0f && st < ShakeSeconds)
            {
                int step = Mathf.FloorToInt(st / 0.04f), amp = st < ShakeSeconds * 0.5f ? 2 : 1;
                x += (step % 2 == 0 ? 1 : -1) * amp;
                y += (step % 3 == 0 ? 1 : step % 3 == 1 ? -1 : 0);
            }
            x = Mathf.Round(x); y = Mathf.Round(y);

            var vs = PixelUi.VesselSize;
            int slots = v.maxHealth + (v.looseStones > 0 ? 1 : 0);
            float armY = y + 8, socketY = armY - 5, heartY = socketY + 3;

            // The arm first (the vessel and the settings sit on it): where it leaves the ring, the stretch under the
            // hearts, the tip; then one stone setting per heart.
            var root = PixelUi.IconSize("hud_arm_root"); var seg = PixelUi.IconSize("hud_arm"); var tip = PixelUi.IconSize("hud_arm_tip");
            float ax = x + vs.x - 3, sx0 = ax + root.x - 2, hx0 = sx0 + 3;
            int armLen = slots * Pitch - 1;
            for (int px = 0; px < armLen; px += seg.x) PixelUi.IconPart("hud_arm", ax + root.x + px, armY, Mathf.Min(seg.x, armLen - px));
            float tipX = ax + root.x + armLen;
            PixelUi.Icon("hud_arm_tip", tipX, armY - 1);
            PixelUi.Icon("hud_arm_root", ax, armY - 1);
            PixelUi.Vessel(x, y, v.hasCore ? v.core : 0f, v.hasCore && v.coreFull, v.coreBeat, v.coreDenied);
            for (int i = 0; i < slots; i++) PixelUi.Icon("hud_socket", sx0 + i * Pitch, socketY);

            for (int i = 0; i < v.maxHealth; i++)
            {
                float hx = hx0 + i * Pitch;
                bool full = i < v.health;
                float lost = i < lostAt.Length ? now - lostAt[i] : 99f, gained = i < gainedAt.Length ? now - gainedAt[i] : 99f;
                if (!full && lost >= 0f && lost < FlashSeconds)
                {
                    // The heart just lost: pale for a moment, a pixel lower, before it goes dark.
                    PixelUi.HeartFlash(hx, heartY + 1);
                    continue;
                }
                // The last heart left beats, so a glance tells how close the fall is.
                bool last = full && v.health == 1 && v.maxHealth > 1;
                float bright = last ? 0.85f + 0.3f * Mathf.Abs(Mathf.Sin(now * 5f)) : 1f;
                PixelUi.Heart(hx, heartY, full, bright);
                if (full && gained >= 0f && gained < GlintSeconds)
                {
                    // The refill glint: the heart pale at first, then a small star that crosses it and goes out.
                    float k = gained / GlintSeconds;
                    if (k < 0.3f) PixelUi.HeartFlash(hx, heartY);
                    PixelUi.Glint(hx + 2 + Mathf.Round(k * 8f), heartY + 1 + Mathf.Round(k * 3f), 1f - k);
                }
            }
            if (v.looseStones > 0) PixelUi.HeartPart(hx0 + v.maxHealth * Pitch, heartY, v.looseStones, v.stonesPerHeart);

            // The amber carried, hanging under the arm beside the vessel: the drop and the count, no plaque.
            var ds = PixelUi.AmberDropSize;
            float cx = x + vs.x + 6, cy = y + vs.y - ds.y;
            PixelUi.AmberDrop(cx, cy);
            PixelUi.TextOutlined(cx + ds.x + 4, cy - 1, v.amber.ToString(CultureInfo.InvariantCulture), v.amberFlash ? PixelUi.AmberLight : PixelUi.Bone);
            return new Vector2(tipX + tip.x - x, vs.y);
        }
    }
}
