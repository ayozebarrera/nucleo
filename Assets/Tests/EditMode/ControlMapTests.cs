using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>The controls (design/prototipos/movimiento.md, "Controles"): the Hollow Knight and WASD presets, no key
    /// doing two things inside a layout, rebinding with the clash warning and the swap, the layout and bindings saved in
    /// settings.json, and the prompts following the layout, the device and the rebinding.</summary>
    public sealed class ControlMapTests
    {
        static GameSettings Classic() => new GameSettings();
        static GameSettings Alternative() => new GameSettings { controls = GameSettings.ControlsAlternative };

        [Test]
        public void Default_IsTheHollowKnightLayout()
        {
            Assert.That(ControlMap.Layout(new GameSettings()), Is.EqualTo(ControlLayout.Classic));
            Assert.That(ControlMap.Layout(GameSettings.FromJson("{}")), Is.EqualTo(ControlLayout.Classic));
        }

        [TestCase(GameAction.Jump, "z")]
        [TestCase(GameAction.Punch, "x")]
        [TestCase(GameAction.Charge, "a")]
        [TestCase(GameAction.Ram, "c")]
        [TestCase(GameAction.Throw, "s")]
        [TestCase(GameAction.Interact, "e")]
        [TestCase(GameAction.Map, "tab")]
        [TestCase(GameAction.Inventory, "i")]
        [TestCase(GameAction.Pause, "escape")]
        [TestCase(GameAction.Up, "upArrow")]
        [TestCase(GameAction.Left, "leftArrow")]
        public void Classic_MapsLikeHollowKnight(GameAction a, string key) => Assert.That(ControlMap.Key(Classic(), a), Is.EqualTo(key));

        [TestCase(GameAction.Jump, "space")]
        [TestCase(GameAction.Punch, "j")]
        [TestCase(GameAction.Charge, "k")]
        [TestCase(GameAction.Ram, "l")]
        [TestCase(GameAction.Throw, "u")]
        [TestCase(GameAction.Left, "a")]
        [TestCase(GameAction.Up, "w")]
        public void Alternative_KeepsWasd(GameAction a, string key) => Assert.That(ControlMap.Key(Alternative(), a), Is.EqualTo(key));

        [Test]
        public void Alternative_ArrowsAndShiftStillWork()
        {
            var s = Alternative();
            CollectionAssert.Contains(ControlMap.Keys(s, GameAction.Left), "leftArrow");
            CollectionAssert.Contains(ControlMap.Keys(s, GameAction.Ram), "leftShift");
            CollectionAssert.Contains(ControlMap.Keys(s, GameAction.Map), "m");
        }

        [TestCase(ControlLayout.Classic)]
        [TestCase(ControlLayout.Alternative)]
        public void Presets_NoKeyDoesTwoThings(ControlLayout layout)
        {
            var s = layout == ControlLayout.Classic ? Classic() : Alternative();
            var owner = new Dictionary<string, GameAction>();
            foreach (GameAction a in Enum.GetValues(typeof(GameAction)))
            foreach (var k in ControlMap.Keys(s, a))
            {
                Assert.That(owner.ContainsKey(k), Is.False, $"{k} is both {(owner.TryGetValue(k, out var o) ? o : a)} and {a}");
                owner[k] = a;
            }
            Assert.That(ControlMap.Conflicts(s, false), Is.Empty);
        }

        [Test]
        public void Pad_NoButtonDoesTwoThings_AndMatchesTheBrief()
        {
            var s = Classic();
            Assert.That(ControlMap.Conflicts(s, true), Is.Empty);
            Assert.That(ControlMap.Pad(s, GameAction.Jump), Is.EqualTo("buttonSouth"));
            Assert.That(ControlMap.Pad(s, GameAction.Punch), Is.EqualTo("buttonWest"));
            Assert.That(ControlMap.Pad(s, GameAction.Charge), Is.EqualTo("buttonEast"));
            Assert.That(ControlMap.Pad(s, GameAction.Ram), Is.EqualTo("rightTrigger"));
            Assert.That(ControlMap.Pad(s, GameAction.Throw), Is.EqualTo("leftTrigger"));
            Assert.That(ControlMap.Pad(s, GameAction.Interact), Is.EqualTo("buttonNorth"));
            Assert.That(ControlMap.Pad(s, GameAction.Map), Is.EqualTo("leftShoulder"));
            Assert.That(ControlMap.Pad(s, GameAction.Inventory), Is.EqualTo("select"));
            Assert.That(ControlMap.Pad(s, GameAction.Pause), Is.EqualTo("start"));
        }

        [TestCase(ControlLayout.Classic)]
        [TestCase(ControlLayout.Alternative)]
        public void MenuKeys_NeverAPlayKeyOtherThanJumpOrPunch(ControlLayout layout)
        {
            var s = layout == ControlLayout.Classic ? Classic() : Alternative();
            foreach (var k in ControlMap.MenuConfirm(layout))
            {
                var by = ControlMap.UsedBy(s, k, false, GameAction.Jump);
                Assert.That(by == null || by == GameAction.Punch, Is.True, k + " confirms and is " + by);
            }
        }

        [Test]
        public void Bind_FreeKey_NoClash_AndOnlyThatLayoutChanges()
        {
            var s = Classic();
            Assert.That(ControlMap.Bind(s, GameAction.Jump, "v", false), Is.Null);
            Assert.That(ControlMap.Key(s, GameAction.Jump), Is.EqualTo("v"));
            Assert.That(ControlMap.Key(s, ControlLayout.Alternative, GameAction.Jump), Is.EqualTo("space"));
        }

        [Test]
        public void Bind_UsedKey_IsKept_ReportsTheOther_AndSwapFixesIt()
        {
            var s = Classic();
            var clash = ControlMap.Bind(s, GameAction.Jump, "x", false);
            Assert.That(clash, Is.EqualTo(GameAction.Punch));
            Assert.That(ControlMap.Key(s, GameAction.Jump), Is.EqualTo("x"));
            Assert.That(ControlMap.Conflicts(s, false), Has.Count.EqualTo(1));
            ControlMap.Swap(s, GameAction.Punch, "z", false);
            Assert.That(ControlMap.Key(s, GameAction.Punch), Is.EqualTo("z"));
            Assert.That(ControlMap.Conflicts(s, false), Is.Empty);
        }

        [Test]
        public void Bind_BackToPreset_RemovesTheOverride()
        {
            var s = Classic();
            ControlMap.Bind(s, GameAction.Jump, "v", false);
            ControlMap.Bind(s, GameAction.Jump, "z", false);
            Assert.That(s.bindings, Is.Empty);
        }

        [Test]
        public void Reset_ForgetsOnlyThatLayoutOrThePad()
        {
            var s = Classic();
            ControlMap.Bind(s, GameAction.Jump, "v", false);
            ControlMap.Bind(s, GameAction.Jump, "rightShoulder", true);
            s.controls = GameSettings.ControlsAlternative;
            ControlMap.Bind(s, GameAction.Punch, "h", false);
            s.controls = GameSettings.ControlsClassic;
            ControlMap.Reset(s, false);
            Assert.That(ControlMap.Key(s, GameAction.Jump), Is.EqualTo("z"));
            Assert.That(ControlMap.Pad(s, GameAction.Jump), Is.EqualTo("rightShoulder"));
            Assert.That(ControlMap.Key(s, ControlLayout.Alternative, GameAction.Punch), Is.EqualTo("h"));
            ControlMap.Reset(s, true);
            Assert.That(ControlMap.Pad(s, GameAction.Jump), Is.EqualTo("buttonSouth"));
        }

        [Test]
        public void ExtraTakenByAnotherAction_IsDropped()
        {
            var s = Alternative();
            ControlMap.Bind(s, GameAction.Throw, "leftShift", false);
            CollectionAssert.DoesNotContain(ControlMap.Keys(s, GameAction.Ram), "leftShift");
        }

        [Test]
        public void Saved_LayoutAndBindings_SurviveTheRoundTrip()
        {
            var s = Alternative();
            ControlMap.Bind(s, GameAction.Jump, "v", false);
            ControlMap.Bind(s, GameAction.Map, "rightShoulder", true);
            var r = GameSettings.FromJson(s.ToJson());
            Assert.That(ControlMap.Layout(r), Is.EqualTo(ControlLayout.Alternative));
            Assert.That(ControlMap.Key(r, GameAction.Jump), Is.EqualTo("v"));
            Assert.That(ControlMap.Pad(r, GameAction.Map), Is.EqualTo("rightShoulder"));
        }

        [Test]
        public void Saved_UnknownLayoutOrBrokenBinding_FallsBack()
        {
            var r = GameSettings.FromJson("{\"controls\":\"dvorak\",\"bindings\":[{\"layout\":\"Classic\",\"action\":\"Fly\",\"control\":\"q\"},{\"layout\":\"Classic\",\"action\":\"Jump\",\"control\":\"\"}]}");
            Assert.That(ControlMap.Layout(r), Is.EqualTo(ControlLayout.Classic));
            Assert.That(r.bindings, Is.Empty);
            Assert.That(ControlMap.Key(r, GameAction.Jump), Is.EqualTo("z"));
        }

        [Test]
        public void Prompts_FollowLayoutDeviceAndRebinding()
        {
            var s = Classic();
            Func<GameAction, string> kb = a => ControlMap.Label(s, a, false);
            Assert.That(ControlMap.Expand("Mantén {charge} y suelta", kb), Is.EqualTo("Mantén A y suelta"));
            Assert.That(ControlMap.Expand("{down} + {punch}", kb), Is.EqualTo("↓ + X"));
            s.controls = GameSettings.ControlsAlternative;
            Assert.That(ControlMap.Expand("Mantén {charge} y suelta", kb), Is.EqualTo("Mantén K y suelta"));
            Assert.That(ControlMap.Expand("{down} + {punch}", kb), Is.EqualTo("S + J"));
            ControlMap.Bind(s, GameAction.Charge, "f", false);
            Assert.That(ControlMap.Expand("{charge}", kb), Is.EqualTo("F"));
            Assert.That(ControlMap.Expand("{charge}", a => ControlMap.Label(s, a, true)), Is.EqualTo("B"));
        }

        // Roadmap 0e: the "NUEVO PODER" panel of the stomp names the keys of the layout and device in use (es and en),
        // never a fixed "S + J".
        [Test]
        public void StompPanel_NamesTheKeysOfTheLayoutAndDeviceInUse()
        {
            string Data(string f) => System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Nucleo/Data/" + f));
            var es = AbilityCatalog.FromJson(Data("abilities.json")).Find("PISOTON");
            string enLoc = Data("Resources/loc/en.json");
            Assert.That(enLoc, Does.Contain("\"ability.PISOTON.control\": \"{down} + {punch}\""));
            Assert.That(enLoc, Does.Contain("\"ability.PISOTON.controlPad\": \"{down} + {punch}\""));
            var s = Classic();
            Assert.That(ControlMap.Expand(es.control, a => ControlMap.Label(s, a, false)), Is.EqualTo("↓ + X"));
            Assert.That(ControlMap.Expand(es.controlPad, a => ControlMap.Label(s, a, true)), Is.EqualTo("↓ + " + ControlMap.Label(s, GameAction.Punch, true)));
            s.controls = GameSettings.ControlsAlternative;
            Assert.That(ControlMap.Expand(es.control, a => ControlMap.Label(s, a, false)), Is.EqualTo("S + J"));
            ControlMap.Bind(s, GameAction.Punch, "h", false);
            Assert.That(ControlMap.Expand(es.control, a => ControlMap.Label(s, a, false)), Is.EqualTo("S + H"), "a rebound punch shows its new key");
        }

        [Test]
        public void Expand_LeavesFormatPlaceholdersAndUnknownTokens()
            => Assert.That(ControlMap.Expand("{0} {jump} {nada}", a => "Z"), Is.EqualTo("{0} Z {nada}"));

        [Test]
        public void KeyLabels_ArrowsWordsAndLetters()
        {
            Assert.That(ControlMap.KeyLabel("upArrow"), Is.EqualTo("↑"));
            Assert.That(ControlMap.KeyLabel("z"), Is.EqualTo("Z"));
            Assert.That(ControlMap.KeyLabel("tab"), Is.EqualTo("Tab"));
            Assert.That(ControlMap.KeyLabel("digit3"), Is.EqualTo("3"));
            Assert.That(ControlMap.KeyLabel("space", w => w == "space" ? "Espacio" : null), Is.EqualTo("Espacio"));
            Assert.That(ControlMap.PadLabel("rightTrigger"), Is.EqualTo("RT"));
        }

        [Test]
        public void EscAndEnter_CanNeverBeBound()
        {
            Assert.That(ControlMap.Reserved("escape"), Is.True);
            Assert.That(ControlMap.Reserved("enter"), Is.True);
            Assert.That(ControlMap.Reserved("z"), Is.False);
        }

        // 1.0.x patch ("no puedo comprar a Orin: al pulsar A el personaje salta"): in the in-world screens the pad's A
        // confirms, as in every menu, and B closes; the legends name A and B ({confirm} / {back} on a pad).
        [Test]
        public void InWorldScreens_PadAConfirms_BCloses_AsTheLegendsSay()
        {
            Assert.That(ControlMap.PadLabel(ControlMap.PadScreenConfirm[0]), Is.EqualTo("A"), "{confirm} on a pad");
            Assert.That(ControlMap.PadLabel(ControlMap.PadScreenClose[0]), Is.EqualTo("B"), "{back} on a pad");
            Assert.That(ControlMap.PadScreenConfirm, Does.Not.Contain("buttonEast"));
            foreach (var b in ControlMap.PadScreenClose)
            {
                Assert.That(ControlMap.PadScreenConfirm, Does.Not.Contain(b), $"{b} cannot both buy and close");
                Assert.That(b, Is.Not.EqualTo("buttonSouth"), "A never closes a screen (it then jumped the golem)");
            }
            foreach (var b in ControlMap.PadScreenConfirm) Assert.That(ControlMap.PadButtons, Does.Contain(b));
        }

        [Test]
        public void InWorldScreens_LegendKey_PicksThePadVariant_OnlyOnAPad_AndOnlyIfItExists()
        {
            Func<string, bool> has = k => k == "shop.controls_pad";
            Assert.That(ControlMap.LegendKey("shop.controls", true, has), Is.EqualTo("shop.controls_pad"));
            Assert.That(ControlMap.LegendKey("shop.controls", false, has), Is.EqualTo("shop.controls"));
            Assert.That(ControlMap.LegendKey("vetas.controls", true, has), Is.EqualTo("vetas.controls"), "no variant: the shared one");
        }

        [TestCase("es")]
        [TestCase("en")]
        public void InWorldScreens_PadLegends_NameNoKeyboardKey(string lang)
        {
            var t = LocTable.ParseFlatJson(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Nucleo/Data/" + "Resources/loc/" + lang + ".json")));
            foreach (var key in new[] { "shop.controls", "roots.controls", "vetas.controls_roots", "map.controls_mark", "map.controls_inventory" })
            {
                Assert.That(t.TryGetValue(key + ControlMap.PadLegendSuffix, out var pad), Is.True, $"{lang} {key}_pad");
                foreach (var word in new[] { "Flechas", "Arrows", "Espacio", "Space", "Q ", "Q/", " E " })
                    Assert.That(pad, Does.Not.Contain(word), $"{lang} {key}_pad names a keyboard key");
            }
            foreach (var key in new[] { "shop.controls", "roots.controls", "vetas.controls", "vetas.controls_roots", "map.controls_mark" })
            {
                string shown = t.TryGetValue(key + ControlMap.PadLegendSuffix, out var p) ? p : t[key];
                Assert.That(shown, Does.Contain("{confirm}").Or.Contain("{back}"), $"{lang} {key}: confirm/back named by token");
            }
        }
    }
}
