using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Nucleo.Tests
{
    /// <summary>
    /// The map and inventory draw cost work (production/qa/rendimiento/analisis.md, «Mapa e inventario: basura por
    /// frame y mundo parado»): the world cameras resting under the map (<see cref="WorldHold"/>), the faster
    /// <see cref="UiLayerPlan.Split"/> giving the very same answer as the pairwise check, and the non-allocating key
    /// reads (<see cref="ControlMap.KeysInto"/>) giving the same keys as <see cref="ControlMap.Keys"/>.
    /// </summary>
    public sealed class MapDrawCostTests
    {
        // ---- WorldHold
        [Test]
        public void Hold_FirstFrameStillRenders_ThenKeeps()
        {
            var h = new WorldHold();
            Assert.That(h.Step(true, false), Is.False, "the first frame of the hold draws the stopped world once");
            Assert.That(h.Step(true, false), Is.True);
            Assert.That(h.Step(true, false), Is.True);
            Assert.That(h.Kept, Is.True);
        }

        [Test]
        public void Hold_Released_RendersTheSameFrame()
        {
            var h = new WorldHold();
            h.Step(true, false); h.Step(true, false);
            Assert.That(h.Step(false, false), Is.False);
            Assert.That(h.Kept, Is.False);
        }

        [Test]
        public void Hold_NewTargets_RenderOnceBeforeKeeping()
        {
            var h = new WorldHold();
            h.Step(true, false); h.Step(true, false);
            Assert.That(h.Step(true, true), Is.False, "resized targets are empty: draw the world into them first");
            Assert.That(h.Step(true, false), Is.True);
        }

        [Test]
        public void Hold_NeverAsked_NeverKeeps()
        {
            var h = new WorldHold();
            for (int i = 0; i < 5; i++) Assert.That(h.Step(false, i == 2), Is.False);
        }

        [Test]
        public void Hold_Reopened_RendersOnceAgain()
        {
            var h = new WorldHold();
            h.Step(true, false); h.Step(true, false); h.Step(false, false);
            Assert.That(h.Step(true, false), Is.False, "the world may have moved between two opens");
            Assert.That(h.Step(true, false), Is.True);
        }

        // ---- UiLayerPlan.Split against the plain pairwise rule
        static List<bool> Reference(IReadOnlyList<Rect> bounds, IReadOnlyList<bool> live)
        {
            var moved = new List<bool>(); var tail = new List<Rect>();
            for (int i = 0; i < bounds.Count; i++)
            {
                bool m = live[i];
                if (!m) foreach (var t in tail) if (UiLayerPlan.Overlaps(bounds[i], t)) { m = true; break; }
                moved.Add(m);
                if (m) tail.Add(bounds[i]);
            }
            return moved;
        }

        [Test]
        public void Split_SameAsThePairwiseRule_OnAPanelOfDraws()
        {
            // A fixed pseudo-random panel (a linear congruential sequence: the same every run).
            uint x = 12345;
            int Next(int n) { x = x * 1664525u + 1013904223u; return (int)((x >> 8) % (uint)n); }
            for (int round = 0; round < 20; round++)
            {
                var bounds = new List<Rect>(); var live = new List<bool>();
                for (int i = 0; i < 300; i++)
                {
                    bounds.Add(new Rect(Next(600), Next(340), 1 + Next(40), 1 + Next(30)));
                    live.Add(Next(25) == 0);
                }
                var moved = new List<bool>();
                UiLayerPlan.Split(bounds, live, new Rect(0, 0, 700, 400), moved);
                CollectionAssert.AreEqual(Reference(bounds, live), moved, $"round {round}");
            }
        }

        // ---- ControlMap.KeysInto
        [Test]
        public void KeysInto_SameKeysAsKeys_ForEveryActionAndLayout()
        {
            var list = new List<string>();
            var rebound = new GameSettings { controls = GameSettings.ControlsAlternative };
            ControlMap.Bind(rebound, GameAction.Jump, "leftShift", false); // takes an extra key of another action
            foreach (var s in new[] { new GameSettings(), new GameSettings { controls = GameSettings.ControlsAlternative }, rebound })
                foreach (GameAction a in Enum.GetValues(typeof(GameAction)))
                {
                    list.Add("stale");
                    ControlMap.KeysInto(s, a, list);
                    CollectionAssert.AreEqual(ControlMap.Keys(s, a), list, $"{s.controls} {a}");
                }
        }

        [Test]
        public void MenuKeys_AreTheSameArraysEachCall()
        {
            Assert.That(ControlMap.MenuConfirm(ControlLayout.Classic), Is.SameAs(ControlMap.MenuConfirm(ControlLayout.Classic)));
            Assert.That(ControlMap.MenuBack(ControlLayout.Alternative), Is.SameAs(ControlMap.MenuBack(ControlLayout.Alternative)));
            CollectionAssert.AreEqual(new[] { "z", "enter", "numpadEnter" }, ControlMap.MenuConfirm(ControlLayout.Classic));
            CollectionAssert.AreEqual(new[] { "escape" }, ControlMap.MenuBack(ControlLayout.Alternative));
        }

        // ---- LocTable keys built once
        [Test]
        public void RoomAndZoneKeys_AreBuiltOnce()
        {
            Assert.That(DataText.RoomKey("G3"), Is.SameAs(DataText.RoomKey("G3")));
            Assert.That(DataText.ZoneKey("grieta"), Is.SameAs(DataText.ZoneKey("grieta")));
            Assert.That(DataText.RoomKey("G3"), Does.EndWith("G3"));
        }
    }
}
