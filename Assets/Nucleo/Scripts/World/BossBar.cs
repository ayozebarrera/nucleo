using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The boss health bar (design/arte/ui-estilo.md § Barra de jefe), in the language of the life HUD: a carved stone
    /// frame with mossy end caps at the bottom centre, the boss's health as a violet corruption crystal lying in it
    /// (it drains after each hit and fractures as it shrinks), a stone peg with an amber stud at each phase change,
    /// the name above with an ink rim. A hit flashes the crystal pale; on defeat the frame breaks in two and falls.
    /// It only reads <see cref="IZoneBoss"/> (Health, Engaged, Defeated): every boss works without knowing about it.
    /// Rules in <see cref="BossBarRules"/>, numbers in Resources/barra-jefe.json.
    /// </summary>
    public sealed class BossBar
    {
        BossBarConfig cfg;
        BossBarConfig Cfg => cfg ??= BossBarConfig.FromJson(Resources.Load<TextAsset>("barra-jefe")?.text);

        object shownBoss;
        bool seen;
        float lastHealth = 100f, ghost = 100f, hitAt = -10f, breakAt = -1f, lastTime;
        string brokenName;

        /// <summary>True while the bar (or its break) is on screen: messages make room for it.</summary>
        public bool Showing { get; private set; }

        /// <summary>Draws the bar for <paramref name="boss"/> (null: nothing, and the bar forgets the last fight),
        /// between PixelUi.Begin and End. <paramref name="name"/> is the name carved above; <paramref name="roomId"/>
        /// picks the phase marks.</summary>
        public void Draw(float W, float H, IZoneBoss boss, string name, string roomId)
        {
            float now = Time.unscaledTime, dt = Mathf.Clamp(now - lastTime, 0f, 0.1f);
            lastTime = now;
            Showing = false;
            if (boss == null || !ReferenceEquals(shownBoss, boss)) { shownBoss = boss; seen = false; breakAt = -1f; lastHealth = ghost = 100f; hitAt = -10f; }
            if (boss == null) return;
            if (boss.Engaged && !boss.Defeated)
            {
                float h = Mathf.Clamp(boss.Health, 0f, 100f);
                if (!seen) { seen = true; lastHealth = ghost = h; }
                if (h < lastHealth - 0.01f) hitAt = now;
                ghost = BossBarRules.Drain(Mathf.Max(ghost, h), h, now - hitAt, dt, Cfg.drainDelay, Cfg.drainPerSecond);
                lastHealth = h;
                brokenName = name;
                DrawBar(W, H, name, h, ghost, now - hitAt < Cfg.hitFlash, Cfg.Marks(roomId), Cfg);
                Showing = true;
            }
            else if (seen && boss.Defeated)
            {
                if (breakAt < 0f) breakAt = now;
                float k = (now - breakAt) / Mathf.Max(0.1f, Cfg.breakSeconds);
                if (k < 1f) { DrawBreak(W, H, brokenName ?? name, k, Cfg); Showing = true; }
            }
        }

        static Rect BarRect(float W, float H, BossBarConfig c)
        {
            int bw = Mathf.RoundToInt(W * Mathf.Clamp(c.widthFraction, 0.2f, 0.8f));
            return new Rect(Mathf.Round((W - bw) / 2f), Mathf.Round(H - 26f), bw, PixelUi.BossBarH);
        }

        /// <summary>The bar itself, for a health and a draining ghost (both 0-100): used by <see cref="Draw"/> and by
        /// captures of a given state.</summary>
        public static void DrawBar(float W, float H, string name, float health, float ghost, bool flash, float[] marks, BossBarConfig c)
        {
            var r = BarRect(W, H, c);
            int bw = (int)r.width, channel = bw - 2 * PixelUi.BossCapW;
            float x = r.x + (flash ? 1 : 0), y = r.y;
            PixelUi.BossFrame(x, y, bw);
            float cx = x + PixelUi.BossCapW;
            int fill = BossBarRules.FillWidth(health, channel), ghostW = BossBarRules.FillWidth(ghost, channel);
            // What the last hits took: pale, until it drains away.
            if (ghostW > fill)
            {
                var pale = PixelUi.Hex("f0a0e8"); pale.a = 0.75f;
                PixelUi.Fill(new Rect(cx + fill, y + PixelUi.BossChannelY + 1, ghostW - fill, PixelUi.BossChannelH - 1), pale);
            }
            PixelUi.BossCrystal(cx, y, channel, fill, BossBarRules.Cracks(health, PixelUi.BossCracks), flash ? 1.7f : 1f);
            foreach (float m in BossBarRules.CleanMarks(marks))
                PixelUi.BossNotch(cx + Mathf.Round(channel * m / 100f), y, BossBarRules.Spent(health, m));
            DrawName(r, name, 1f);
        }

        // The name, in bone with an ink rim, between two small corruption crystals.
        static void DrawName(Rect r, string name, float alpha)
        {
            if (string.IsNullOrEmpty(name)) return;
            float ny = r.y - PixelUi.LineHeight - 4, half = PixelUi.Measure(name) / 2f, mx = Mathf.Round(r.center.x);
            PixelUi.TextOutlinedCentered(mx, ny, name, PixelUi.Bone, 1, alpha);
            var gs = PixelUi.IconSize("boss_gem");
            PixelUi.Icon("boss_gem", Mathf.Round(mx - half - gs.x - 6), ny + 1, false, alpha);
            PixelUi.Icon("boss_gem", Mathf.Round(mx + half + 6), ny + 1, false, alpha);
        }

        /// <summary>The break on defeat, <paramref name="k"/> (0..1) into it: a pale flash, then the two halves of the
        /// frame slide apart and fall while shards of the crystal fly up and go out (fixed directions: no randomness,
        /// captures repeat). Used by <see cref="Draw"/> and by captures.</summary>
        public static void DrawBreak(float W, float H, string name, float k, BossBarConfig c)
        {
            var r = BarRect(W, H, c);
            int bw = (int)r.width;
            for (int side = -1; side <= 1; side += 2)
            {
                var (dx, dy, a) = BossBarRules.BreakPiece(k, side);
                PixelUi.BossFrame(r.x + dx, r.y + dy, bw, side, a);
            }
            Color violet = PixelUi.Hex("d055c9"), pale = PixelUi.Hex("f0a0e8");
            for (int i = 0; i < 14; i++)
            {
                float u = (i + 0.5f) / 14f, vx = (u - 0.5f) * 90f + (i % 3 - 1) * 14f, vy = -38f - (i * 7 % 5) * 9f;
                float px = r.x + PixelUi.BossCapW + u * (bw - 2 * PixelUi.BossCapW) + vx * k, py = r.y + 6 + vy * k + 70f * k * k;
                var col = i % 3 == 0 ? pale : violet; col.a = Mathf.Clamp01(1.6f - 1.6f * k);
                int s = i % 2 == 0 ? 2 : 1;
                PixelUi.Fill(new Rect(Mathf.Round(px) - 1, Mathf.Round(py) - 1, s + 2, s + 2), new Color(PixelUi.Ink.r, PixelUi.Ink.g, PixelUi.Ink.b, col.a));
                PixelUi.Fill(new Rect(Mathf.Round(px), Mathf.Round(py), s, s), col);
            }
            if (k < 0.12f)
            {
                var flash = PixelUi.Hex("fffbe3"); flash.a = 1f - k / 0.12f;
                PixelUi.Fill(new Rect(r.x + PixelUi.BossCapW, r.y + PixelUi.BossChannelY, bw - 2 * PixelUi.BossCapW, PixelUi.BossChannelH), flash);
            }
            DrawName(r, name, Mathf.Clamp01(1.5f - 2f * k));
        }
    }
}
