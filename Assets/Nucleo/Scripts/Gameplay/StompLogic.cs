using System;
using System.Collections.Generic;
using UnityEngine;

// Pisotón: the giant's downward stomp (design/sistemas/pisoton.md). Pure logic, no scene access: what the foot touched
// decides what happens (§ 3.4), damage (§ 3.5), the Peso de piedra wave rule (§ 3.7) and the dry-root span that breaks.
// The motion itself (hang, plumb drop, bounce, landing recovery) lives in GiantMotor. Values: Assets/Nucleo/Data/pisoton.json
// and the stomp* fields of giant-motor.json. Tests: Assets/Tests/EditMode/PisotonTests.cs.

namespace Nucleo.Gameplay
{
    /// <summary>What the stomp's foot touches, in priority order (pisoton.md § 3.4): the lowest value wins.</summary>
    public enum StompSurface
    {
        /// <summary>Nothing under the foot.</summary>
        None = 0,
        /// <summary>Row 1: a living mushroom (with SETAS).</summary>
        LiveMushroom = 1,
        /// <summary>Row 2: an exposed enemy or boss hurt box.</summary>
        Enemy = 2,
        /// <summary>Row 3: corrupt root (c, D, t, X, w): bounce, never cleaned.</summary>
        CorruptRoot = 3,
        /// <summary>Row 4: dry-root floor (p): the connected span breaks, the fall goes on.</summary>
        DryRoot = 4,
        /// <summary>Row 5: something a punch breaks (k) set as a floor.</summary>
        Breakable = 5,
        /// <summary>Row 7: deep water (~): the stomp ends on entering. Checked before plain ground (the water is not solid).</summary>
        DeepWater = 6,
        /// <summary>Row 6: any other solid (rock, r, M, F, a grey mushroom).</summary>
        Ground = 7,
    }

    /// <summary>What the stomp does after a contact.</summary>
    public enum StompOutcome
    {
        /// <summary>Keeps falling (nothing touched).</summary>
        KeepFalling,
        /// <summary>The mushroom launches as always; the stomp ends.</summary>
        Launch,
        /// <summary>Bounces up (enemy, corrupt root, thorns).</summary>
        Bounce,
        /// <summary>The floor breaks and the plumb fall goes on at the same speed.</summary>
        BreakThrough,
        /// <summary>Stomp landing: recovery, dust, shake (and the Peso de piedra wave after a long enough drop).</summary>
        Land,
        /// <summary>Entered deep water: the water rules take over.</summary>
        EndInWater,
    }

    /// <summary>Sound hooks of the stomp (Assets/Audio/Sfx clip names; pisoton.md § 3.9).</summary>
    [Serializable]
    public sealed class StompSounds
    {
        /// <summary>Hooks: curl in the air, the drop, a bounce, a stomp landing, a dry-root floor breaking.</summary>
        public string windup = "stomp_windup", drop = "stomp_drop", bounce = "stomp_bounce", land = "stomp_land", @break = "stomp_break";
        /// <summary>Volumes of the hooks above, same order.</summary>
        public float windupVolume = 0.5f, dropVolume = 0.45f, bounceVolume = 0.7f, landVolume = 0.8f, breakVolume = 0.85f;
    }

    /// <summary>pisoton.json (pisoton.md § 7): damage and response of the stomp.</summary>
    [Serializable]
    public sealed class StompConfig
    {
        /// <summary>Hits a small enemy takes from one stomp (before Talón de roca).</summary>
        public float stompHits = 1f;
        /// <summary>Boss damage in punches: punchDamage × punchDamageMult × this.</summary>
        public float stompDamageMult = 1f;
        /// <summary>Freeze on an enemy stomp (s).</summary>
        public float stompHitstop = 0.04f;
        /// <summary>Vertical scale of a stomped enemy and how long it stays squashed (s).</summary>
        public float enemySquash = 0.6f, enemySquashTime = 0.13f;
        /// <summary>Hit flash of a stomped enemy while it is squashed (0-1; a punch flashes 0.9): low, so the squash reads.</summary>
        public float enemySquashFlash = 0.3f;
        /// <summary>How much of the height a stomped enemy loses goes to its width (0 = none, 1 = all of it).</summary>
        public float enemySquashWiden = 0.5f;
        /// <summary>Screen shake per contact.</summary>
        public float shakeEnemy = 0.12f, shakeRoot = 0.10f, shakeGround = 0.25f, shakeBreak = 0.35f;
        /// <summary>Radius of the landing dust ring (m).</summary>
        public float dustRadius = 2f;
        /// <summary>Dry-root floor look (hex colours: grey-ochre, never lilac or magenta).</summary>
        public string dryRootColor = "8a7a5c", dryRootDark = "4a4034";
        /// <summary>Sound hooks.</summary>
        public StompSounds sounds = new();

        /// <summary>Reads pisoton.json over the defaults (null/empty = defaults).</summary>
        public static StompConfig FromJson(string json)
        {
            var c = new StompConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            c.sounds ??= new StompSounds();
            return c;
        }

        /// <summary>Checks every value against its sane range (§ 7). Empty = valid.</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            void R(string n, float v, float lo, float hi) { if (float.IsNaN(v) || v < lo - 1e-5f || v > hi + 1e-5f) e.Add($"{n} {v} outside [{lo}, {hi}]"); }
            R("stompHits", stompHits, 1f, 2f);
            R("stompDamageMult", stompDamageMult, 0.5f, 2f);
            R("stompHitstop", stompHitstop, 0.02f, 0.08f);
            R("enemySquash", enemySquash, 0.4f, 0.8f);
            R("enemySquashTime", enemySquashTime, 0.05f, 0.15f);
            R("enemySquashWiden", enemySquashWiden, 0f, 1f);
            R("enemySquashFlash", enemySquashFlash, 0.1f, 0.9f);
            R("shakeEnemy", shakeEnemy, 0f, 0.5f); R("shakeRoot", shakeRoot, 0f, 0.5f);
            R("shakeGround", shakeGround, 0f, 0.5f); R("shakeBreak", shakeBreak, 0f, 0.5f);
            R("dustRadius", dustRadius, 1f, 3f);
            foreach (var hex in new[] { dryRootColor, dryRootDark })
            {
                if (!ColorUtility.TryParseHtmlString("#" + hex, out var col)) { e.Add($"colour {hex} unreadable"); continue; }
                Color.RGBToHSV(col, out float h, out float s, out _);
                if (s > 0.15f && (h > 0.7f || h < 0.02f)) e.Add($"colour {hex} reads lilac/magenta (dry root is grey-ochre)");
            }
            return e;
        }

        /// <summary>Checks the stomp fields of giant-motor.json (§ 7 ranges). Empty = valid.</summary>
        public static List<string> ValidateMotor(GiantMotorConfig m)
        {
            var e = new List<string>();
            void R(string n, float v, float lo, float hi) { if (float.IsNaN(v) || v < lo - 1e-5f || v > hi + 1e-5f) e.Add($"{n} {v} outside [{lo}, {hi}]"); }
            R("stompWindup", m.stompWindup, 0.03f, 0.12f);
            R("stompSpeed", m.stompSpeed, 20f, 30f);
            R("stompBounceSpeed", m.stompBounceSpeed, 7f, 10f);
            R("stompLandRecover", m.stompLandRecover, 0.05f, 0.2f);
            R("stompFootWidth", m.stompFootWidth, 0.8f, 1.3f);
            R("stompFootDepth", m.stompFootDepth, 0.2f, 0.6f);
            R("stompGrace", m.stompGrace, 0.05f, 0.3f);
            R("stompShockMinDrop", m.stompShockMinDrop, 1f, 3f);
            return e;
        }
    }

    /// <summary>The contact table of the stomp (pisoton.md § 3.4–3.7).</summary>
    public static class StompRules
    {
        /// <summary>Room letters of corrupt root the stomp bounces on (§ 3.4 row 3).</summary>
        public const string CorruptRootLetters = "cDtXw";
        /// <summary>The dry-root floor letter (§ 3.8).</summary>
        public const char DryRootLetter = 'p';

        /// <summary>Scale of a stomped enemy while squashed (§ 3.9): the height times <paramref name="squash"/>, the
        /// width grown by <paramref name="widen"/> of the height lost. A squash outside (0, 1] leaves it whole.</summary>
        public static Vector2 SquashScale(float squash, float widen)
        {
            if (!(squash > 0f) || squash >= 1f) return Vector2.one;
            return new Vector2(1f + (1f - squash) * Mathf.Max(0f, widen), squash);
        }

        /// <summary>The surface a solid room letter is for the foot. <paramref name="solid"/>: the cell blocks the body.</summary>
        public static StompSurface SurfaceOfTile(char letter, bool solid, bool hasSetas)
        {
            if (letter == 'm') return hasSetas ? StompSurface.LiveMushroom : StompSurface.Ground; // a grey mushroom is ground
            if (CorruptRootLetters.IndexOf(letter) >= 0) return StompSurface.CorruptRoot;
            if (letter == DryRootLetter) return StompSurface.DryRoot;
            if (letter == 'k') return StompSurface.Breakable;
            if (letter == '~') return StompSurface.DeepWater;
            return solid ? StompSurface.Ground : StompSurface.None;
        }

        /// <summary>The winning surface of everything the foot touches this frame (first row of the table).</summary>
        public static StompSurface Resolve(IEnumerable<StompSurface> touched)
        {
            var best = StompSurface.None;
            if (touched == null) return best;
            foreach (var s in touched)
                if (s != StompSurface.None && (best == StompSurface.None || s < best)) best = s;
            return best;
        }

        /// <summary>What the stomp does on <paramref name="s"/>.</summary>
        public static StompOutcome Outcome(StompSurface s) => s switch
        {
            StompSurface.LiveMushroom => StompOutcome.Launch,
            StompSurface.Enemy => StompOutcome.Bounce,
            StompSurface.CorruptRoot => StompOutcome.Bounce,
            StompSurface.DryRoot => StompOutcome.BreakThrough,
            StompSurface.Breakable => StompOutcome.BreakThrough,
            StompSurface.DeepWater => StompOutcome.EndInWater,
            StompSurface.Ground => StompOutcome.Land,
            _ => StompOutcome.KeepFalling,
        };

        /// <summary>Thorns touched by the stomp's foot never hurt (developer decision 2026-12-02); the body still can.</summary>
        public static bool FootTakesThornDamage(StompSurface s) => false;

        /// <summary>Hits a small enemy takes (§ 3.5): stompHits × the vetas' stompDamage multiplier, at least 1.</summary>
        public static int EnemyHits(StompConfig c, float stompDamageMul) => Math.Max(1, Mathf.RoundToInt(c.stompHits * stompDamageMul));

        /// <summary>Boss damage in punch units (§ 3.5): punchDamage × punchDamageMult × stompDamageMult × stompDamage.</summary>
        public static float BossDamage(StompConfig c, float punchDamage, float punchDamageMult, float stompDamageMul)
            => punchDamage * punchDamageMult * c.stompDamageMult * stompDamageMul;

        /// <summary>Peso de piedra with the stomp (§ 3.7): only a stomp that ends on the ground after dropping at least
        /// <paramref name="minDrop"/> releases the veta's wave; bounces never do, and without the veta nothing does.</summary>
        public static bool ReleasesShock(StompOutcome o, float drop, float minDrop, float shockRadius)
            => o == StompOutcome.Land && shockRadius > 0f && drop >= minDrop - 1e-4f;

        /// <summary>The 4-connected span of dry-root cells containing (x, y) (§ 5: rock in between stops it).
        /// <paramref name="tile"/> returns the letter at a cell (any letter outside the room).</summary>
        public static List<Vector2Int> ConnectedSpan(Func<int, int, char> tile, int x, int y, int maxCells = 512)
        {
            var span = new List<Vector2Int>();
            if (tile(x, y) != DryRootLetter) return span;
            var seen = new HashSet<Vector2Int>();
            var open = new Stack<Vector2Int>();
            open.Push(new Vector2Int(x, y));
            while (open.Count > 0 && span.Count < maxCells)
            {
                var p = open.Pop();
                if (!seen.Add(p) || tile(p.x, p.y) != DryRootLetter) continue;
                span.Add(p);
                open.Push(p + Vector2Int.left); open.Push(p + Vector2Int.right);
                open.Push(p + Vector2Int.up); open.Push(p + Vector2Int.down);
            }
            return span;
        }
    }
}
