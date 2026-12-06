using System.Collections.Generic;
using System.IO;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>The lake window (L14, design/mapa/salas-repetitivas.md § 3 N4; Gameplay/LakeWindow.cs): what the world
    /// state shows through it, the Serpent's passes, the fish, and how the room hangs off the lake bottom.</summary>
    public sealed class LakeWindowTests
    {
        static string DataPath(string rel) => Path.Combine(Application.dataPath, "Nucleo/Data", rel);
        static readonly Rect Window = new(8f, 6.5f, 14f, 6f);

        static LakeWindowConfig Shipped() => LakeWindowConfig.FromJson(File.ReadAllText(DataPath("Resources/ventana-lago.json")));

        // ------------------------------------------------------------------ the world state
        [Test]
        public void Scene_BeforeTheSerpentIsBeaten_IsTheSerpent_AfterIsTheFish()
        {
            var cfg = Shipped();
            Assert.AreEqual("L8:boss", cfg.bossFlag);
            var flags = new HashSet<string>();
            Assert.AreEqual(LakeWindowScene.Serpent, LakeWindowRules.SceneFor(cfg, flags.Contains));
            flags.Add("F6:boss"); // another boss beaten changes nothing
            Assert.AreEqual(LakeWindowScene.Serpent, LakeWindowRules.SceneFor(cfg, flags.Contains));
            flags.Add("L8:boss");
            Assert.AreEqual(LakeWindowScene.Fish, LakeWindowRules.SceneFor(cfg, flags.Contains));
            Assert.AreEqual(LakeWindowScene.Serpent, LakeWindowRules.SceneFor(cfg, null));
        }

        [Test]
        public void Scene_FollowsTheGameStateFlag()
        {
            var cfg = Shipped();
            var state = new GameState();
            Assert.AreEqual(LakeWindowScene.Serpent, LakeWindowRules.SceneFor(cfg, state.Flag));
            state.SetFlag("L8:boss");
            Assert.AreEqual(LakeWindowScene.Fish, LakeWindowRules.SceneFor(cfg, state.Flag));
        }

        // ------------------------------------------------------------------ the Serpent's passes
        [Test]
        public void Passes_WaitThenCrossTheWholeWindow_ThenWaitAndComeBackTheOtherWay()
        {
            var cfg = Shipped();
            const float body = 13f, dt = 0.05f;
            var p = new SerpentPasses(cfg, Window, body, 4);
            int first = p.Direction;
            float t = 0f;
            while (!p.Tick(dt)) { t += dt; Assert.Less(t, cfg.firstPass + 0.2f, "the first pass never starts"); }
            Assert.AreEqual(cfg.firstPass, t, 0.11f);
            Assert.AreEqual(1, p.Count);
            // she comes in from behind the wall on her side
            var start = p.Head;
            if (first > 0) Assert.Less(start.x, Window.xMin); else Assert.Greater(start.x, Window.xMax);
            float seenMin = start.x, seenMax = start.x, steps = 0f;
            while (p.Tick(dt))
            {
                steps += dt;
                var h = p.Head;
                seenMin = Mathf.Min(seenMin, h.x); seenMax = Mathf.Max(seenMax, h.x);
                // her head stays in the window's band (it may meander, never leave it)
                Assert.That(h.y, Is.InRange(Window.yMin, Window.yMax), $"head y {h.y} out of the window");
            }
            // the head has gone past the far side by her whole length (the tail leaves the window too)
            Assert.Less(seenMin, Window.xMin - cfg.lead + 0.5f);
            Assert.Greater(seenMax, Window.xMax + cfg.lead - 0.5f);
            Assert.AreEqual(p.Length / cfg.passSpeed, steps, 0.2f);
            Assert.That(p.Wait, Is.InRange(cfg.gapMin, cfg.gapMax));
            Assert.AreEqual(-first, p.Direction, "the next pass comes back the other way");
        }

        [Test]
        public void Passes_HeadPathIsAnS_NotARigidLine()
        {
            var p = new SerpentPasses(Shipped(), Window, 13f, 7);
            float lo = float.MaxValue, hi = float.MinValue;
            for (float s = 0f; s < p.Length; s += 0.25f) { float y = p.HeadAt(s).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); }
            Assert.Greater(hi - lo, 0.5f, "the head's path rises and falls");
        }

        [Test]
        public void Passes_AreDeterministicForASeed()
        {
            var a = new SerpentPasses(Shipped(), Window, 13f, 11);
            var b = new SerpentPasses(Shipped(), Window, 13f, 11);
            for (int i = 0; i < 2000; i++) { a.Tick(0.05f); b.Tick(0.05f); }
            Assert.AreEqual(a.Count, b.Count);
            Assert.AreEqual(a.Head.x, b.Head.x, 1e-4f);
            Assert.AreEqual(a.Head.y, b.Head.y, 1e-4f);
        }

        // ------------------------------------------------------------------ the fish
        [Test]
        public void Fish_StayInTheWaterBehindTheGlass_AndFaceTheWayTheySwim()
        {
            var cfg = Shipped();
            for (int i = 0; i < cfg.fishCount; i++)
            {
                var prev = WindowFish.At(cfg, Window, i, 0f);
                for (float t = 0.1f; t < 120f; t += 0.1f)
                {
                    var f = WindowFish.At(cfg, Window, i, t);
                    Assert.That(f.Pos.y, Is.InRange(Window.yMin, Window.yMax), $"fish {i} y at {t}");
                    Assert.That(f.Pos.z, Is.InRange(cfg.fishDepthMin, cfg.fishDepthMax), $"fish {i} z");
                    Assert.That(f.Pos.x, Is.InRange(Window.xMin - cfg.fishMargin - 0.01f, Window.xMax + cfg.fishMargin + 0.01f), $"fish {i} x");
                    float dx = f.Pos.x - prev.Pos.x;
                    if (f.Facing == prev.Facing && Mathf.Abs(dx) > 0.01f && Mathf.Abs(dx) < 1f) Assert.AreEqual(dx > 0f ? 1 : -1, f.Facing, $"fish {i} swims backwards at {t}");
                    prev = f;
                }
            }
        }

        [Test]
        public void Fish_TurnOnlyOutOfSight()
        {
            var cfg = Shipped();
            for (int i = 0; i < cfg.fishCount; i++)
            {
                var prev = WindowFish.At(cfg, Window, i, 0f);
                for (float t = 0.05f; t < 200f; t += 0.05f)
                {
                    var f = WindowFish.At(cfg, Window, i, t);
                    if (f.Facing != prev.Facing)
                        Assert.That(f.Pos.x < Window.xMin - 1f || f.Pos.x > Window.xMax + 1f, $"fish {i} turns in the window at x {f.Pos.x}");
                    prev = f;
                }
            }
        }

        // ------------------------------------------------------------------ the room
        static ZoneDef Lagos() => JsonUtility.FromJson<ZoneDef>(File.ReadAllText(DataPath("Zones/lagos.json")));

        [Test]
        public void Room_HangsOffTheLakeBottom_BothWays()
        {
            var z = Lagos();
            var w = z.Find("L14");
            Assert.IsNotNull(w, "L14 missing from lagos.json");
            var l5 = z.Find("L5");
            var toWindow = System.Array.Find(l5.exits, e => e.to == "L14");
            Assert.IsNotNull(toWindow, "L5 has no door to L14");
            var back = System.Array.Find(w.exits, e => e.to == "L5");
            Assert.IsNotNull(back, "L14 has no door back to L5");
            Assert.AreEqual(toWindow.door, back.toDoor);
            Assert.AreEqual(back.door, toWindow.toDoor);
            // both door digits are on the grids, and L14's door opens onto water (reached swimming, with AGUA)
            Assert.IsTrue(System.Array.Exists(l5.grid, r => r.Contains(toWindow.door)));
            int row = System.Array.FindIndex(w.grid, r => r.Contains(back.door));
            Assert.GreaterOrEqual(row, 0);
            Assert.AreEqual('~', w.grid[row][w.grid[row].IndexOf(back.door[0]) + 1], "the tunnel from L5 is flooded");
        }

        [Test]
        public void Room_IsAQuietRestRoom_WithTheWindow()
        {
            var w = Lagos().Find("L14");
            Assert.IsNotNull(w);
            Assert.IsTrue(System.Array.Exists(w.grid, r => r.Contains("S")), "a rest altar");
            const string danger = "eobqgjyuzxdXB";
            foreach (var r in w.grid) foreach (char c in danger) Assert.IsFalse(r.Contains(c.ToString()), $"'{c}' in a rest room");
            Assert.IsNotNull(w.decor);
            var d = System.Array.Find(w.decor, x => x.kind == "ventana");
            Assert.IsNotNull(d, "no window decor");
            Assert.Greater(d.w, 0); Assert.Greater(d.h, 0);
            // the opening is open air, in the chamber, over its floor (the golem stands in front of it)
            int rowTop = d.row - d.h / 2, rowBottom = d.row + d.h / 2;
            for (int y = rowTop; y <= rowBottom; y++)
                for (int x = d.x - d.w / 2; x <= d.x + d.w / 2; x++)
                    Assert.AreEqual('.', w.grid[y][x], $"window cell {x},{y} is not air");
            Assert.AreEqual("ventana", w.scene);
        }
    }
}
