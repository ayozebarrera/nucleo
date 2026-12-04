using System.Linq;
using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests
{
    /// <summary>Equippable upgrades (design/sistemas/vetas.md): slots, equip rules, motor config copy, modifiers and
    /// the catalogue file.</summary>
    public sealed class VetasTests
    {
        const string CatalogPath = "Assets/Nucleo/Data/vetas.json";

        static VetaEffect Fx(string stat, string op, float value) => new VetaEffect { stat = stat, op = op, value = value };

        static VetaDef Veta(string id, int cost, params VetaEffect[] effects) =>
            new VetaDef { id = id, name = id, desc = id, style = "defensa", cost = cost, where = "G1", effects = effects };

        /// <summary>Test catalogue: 3 base cracks, +1 per 2 fragments, cap 7.</summary>
        static VetaCatalog Catalog() => new VetaCatalog
        {
            rules = new VetaRules { baseSlots = 3, fragmentsPerSlot = 2, maxSlots = 7, minMaxHealth = 1 },
            vetas = new[]
            {
                Veta("rapida", 1, Fx("maxSpeed", "mul", 1.5f)),
                Veta("carga", 2, Fx("chargeTime", "mul", 0.5f), Fx(VetaStats.MaxHealth, "add", 1f)),
                Veta("vidrio", 3, Fx(VetaStats.PunchDamage, "mul", 2f), Fx(VetaStats.DamageTaken, "mul", 2f)),
                Veta("onda", 1, Fx("purifyRadius", "mul", 1.5f)),
                Veta("rapida2", 1, Fx("maxSpeed", "mul", 2f)),
                Veta("brasa", 1, Fx(VetaStats.MaxHealth, "add", -2f), Fx(VetaStats.ThornsImmune, "add", 1f)),
            }
        };

        static (GameState state, VetaLoadout loadout) Owning(params string[] ids)
        {
            var s = new GameState();
            var l = new VetaLoadout(s, Catalog());
            foreach (var id in ids) l.Grant(id);
            return (s, l);
        }

        static VetaCatalog FileCatalog() => VetaCatalog.FromJson(System.IO.File.ReadAllText(CatalogPath));

        // --- Slots -------------------------------------------------------------------------------------------------

        [Test]
        public void Slots_NewGame_IsBaseSlots()
        {
            var (_, l) = Owning();
            Assert.That(l.Slots, Is.EqualTo(3));
            Assert.That(l.FreeSlots, Is.EqualTo(3));
        }

        [Test]
        public void Slots_EveryTwoFragments_OpenOneCrack()
        {
            var (s, l) = Owning();
            s.fragments = 1;
            Assert.That(l.Slots, Is.EqualTo(3));
            s.fragments = 5;
            Assert.That(l.Slots, Is.EqualTo(5));
        }

        [Test]
        public void Slots_ManyFragmentsAndExtras_CappedAtMax()
        {
            var (s, l) = Owning();
            s.fragments = 30; s.extraSlots = 4;
            Assert.That(l.Slots, Is.EqualTo(7));
        }

        // --- Equip / unequip ---------------------------------------------------------------------------------------

        [Test]
        public void Equip_WithinSlots_SucceedsAndUsesCost()
        {
            var (s, l) = Owning("rapida", "carga");
            Assert.That(l.Equip("rapida", true), Is.EqualTo(VetaResult.Ok));
            Assert.That(l.Equip("carga", true), Is.EqualTo(VetaResult.Ok));
            Assert.That(l.UsedSlots, Is.EqualTo(3));
            Assert.That(l.FreeSlots, Is.EqualTo(0));
            Assert.That(s.equippedVetas, Is.EquivalentTo(new[] { "rapida", "carga" }));
        }

        [Test]
        public void Equip_BeyondFreeSlots_IsRefusedAndStateUnchanged()
        {
            var (s, l) = Owning("carga", "vidrio");
            l.Equip("carga", true);
            Assert.That(l.CanEquip("vidrio", true), Is.EqualTo(VetaResult.NotEnoughSlots));
            Assert.That(l.Equip("vidrio", true), Is.EqualTo(VetaResult.NotEnoughSlots));
            Assert.That(s.equippedVetas, Is.EqualTo(new[] { "carga" }));
        }

        [Test]
        public void Equip_Unowned_IsRefused()
        {
            var (s, l) = Owning();
            Assert.That(l.Equip("rapida", true), Is.EqualTo(VetaResult.NotOwned));
            Assert.That(s.equippedVetas, Is.Empty);
        }

        [Test]
        public void Equip_UnknownId_IsRefused()
        {
            var (_, l) = Owning();
            Assert.That(l.Equip("no_existe", true), Is.EqualTo(VetaResult.Unknown));
        }

        [Test]
        public void Equip_NotResting_IsRefused()
        {
            var (s, l) = Owning("rapida");
            Assert.That(l.Equip("rapida", false), Is.EqualTo(VetaResult.NotResting));
            Assert.That(s.equippedVetas, Is.Empty);
        }

        [Test]
        public void Equip_Twice_IsRefusedAsDuplicate()
        {
            var (s, l) = Owning("rapida");
            l.Equip("rapida", true);
            Assert.That(l.Equip("rapida", true), Is.EqualTo(VetaResult.AlreadyEquipped));
            Assert.That(s.equippedVetas.Count, Is.EqualTo(1));
        }

        [Test]
        public void Unequip_FreesSlots_ForAnotherVeta()
        {
            var (_, l) = Owning("carga", "vidrio");
            l.Equip("carga", true);
            Assert.That(l.Unequip("carga", true), Is.EqualTo(VetaResult.Ok));
            Assert.That(l.FreeSlots, Is.EqualTo(3));
            Assert.That(l.Equip("vidrio", true), Is.EqualTo(VetaResult.Ok));
        }

        [Test]
        public void Unequip_NotResting_KeepsTheVeta()
        {
            var (_, l) = Owning("rapida");
            l.Equip("rapida", true);
            Assert.That(l.Unequip("rapida", false), Is.EqualTo(VetaResult.NotResting));
            Assert.That(l.IsEquipped("rapida"), Is.True);
        }

        [Test]
        public void Unequip_NotEquipped_ReportsIt()
        {
            var (_, l) = Owning("rapida");
            Assert.That(l.Unequip("rapida", true), Is.EqualTo(VetaResult.NotEquipped));
        }

        [Test]
        public void Grant_TwiceOrUnknown_ReturnsFalse()
        {
            var (s, l) = Owning();
            Assert.That(l.Grant("rapida"), Is.True);
            Assert.That(l.Grant("rapida"), Is.False);
            Assert.That(l.Grant("no_existe"), Is.False);
            Assert.That(s.ownedVetas, Is.EqualTo(new[] { "rapida" }));
        }

        [Test]
        public void Sanitize_BrokenSave_DropsUnknownUnownedDuplicatesAndOverflow()
        {
            var (s, l) = Owning("rapida", "carga", "vidrio");
            s.ownedVetas.Add("borrada");
            s.equippedVetas.AddRange(new[] { "rapida", "rapida", "borrada", "onda", "carga", "vidrio" });
            int removed = l.Sanitize();
            Assert.That(s.ownedVetas, Does.Not.Contain("borrada"));
            Assert.That(s.equippedVetas, Is.EqualTo(new[] { "rapida", "carga" }));
            Assert.That(removed, Is.EqualTo(4));
            Assert.That(l.FreeSlots, Is.GreaterThanOrEqualTo(0));
        }

        // --- Motor config ------------------------------------------------------------------------------------------

        [Test]
        public void ApplyTo_MultipliesTheRightFields_AndLeavesTheBaseUntouched()
        {
            var (_, l) = Owning("rapida", "carga");
            l.Equip("rapida", true); l.Equip("carga", true);
            var baseCfg = new GiantMotorConfig();
            var pristine = new GiantMotorConfig();

            var c = l.ApplyTo(baseCfg);

            Assert.That(c, Is.Not.SameAs(baseCfg));
            Assert.That(c.maxSpeed, Is.EqualTo(pristine.maxSpeed * 1.5f).Within(1e-4f));
            Assert.That(c.chargeTime, Is.EqualTo(pristine.chargeTime * 0.5f).Within(1e-4f));
            Assert.That(c.accel, Is.EqualTo(pristine.accel));
            Assert.That(c.ramCooldown, Is.EqualTo(pristine.ramCooldown));
            Assert.That(UnityEngine.JsonUtility.ToJson(baseCfg), Is.EqualTo(UnityEngine.JsonUtility.ToJson(pristine)));
        }

        [Test]
        public void ApplyTo_PurifyRadius_ScalesBothRadii()
        {
            var (_, l) = Owning("onda");
            l.Equip("onda", true);
            var b = new GiantMotorConfig();
            var c = l.ApplyTo(b);
            Assert.That(c.purifyRadiusMin, Is.EqualTo(b.purifyRadiusMin * 1.5f).Within(1e-4f));
            Assert.That(c.purifyRadiusMax, Is.EqualTo(b.purifyRadiusMax * 1.5f).Within(1e-4f));
        }

        [Test]
        public void ApplyTo_TwoVetasOnOneStat_StackMultiplicatively()
        {
            var (_, l) = Owning("rapida", "rapida2");
            l.Equip("rapida", true); l.Equip("rapida2", true);
            var b = new GiantMotorConfig();
            Assert.That(l.ApplyTo(b).maxSpeed, Is.EqualTo(b.maxSpeed * 3f).Within(1e-4f));
        }

        [Test]
        public void ApplyTo_NothingEquipped_EqualsBase()
        {
            var (_, l) = Owning("rapida");
            var b = new GiantMotorConfig { maxSpeed = 9f };
            var c = l.ApplyTo(b);
            Assert.That(UnityEngine.JsonUtility.ToJson(c), Is.EqualTo(UnityEngine.JsonUtility.ToJson(b)));
        }

        // --- Game modifiers ----------------------------------------------------------------------------------------

        [Test]
        public void Modifiers_NothingEquipped_AreNeutral()
        {
            var (_, l) = Owning();
            var m = l.Modifiers();
            Assert.That(m.maxHealthBonus, Is.EqualTo(0));
            Assert.That(m.punchDamageMult, Is.EqualTo(1f));
            Assert.That(m.damageTakenMult, Is.EqualTo(1f));
            Assert.That(m.thornsImmune, Is.False);
            Assert.That(m.ScaleDamage(1), Is.EqualTo(1));
        }

        [Test]
        public void Modifiers_GlassVeta_DoublesDamageBothWays()
        {
            var (_, l) = Owning("vidrio");
            l.Equip("vidrio", true);
            var m = l.Modifiers();
            Assert.That(m.punchDamageMult, Is.EqualTo(2f));
            Assert.That(m.ScaleDamage(1), Is.EqualTo(2));
            Assert.That(m.ScaleDamage(0), Is.EqualTo(0));
        }

        [Test]
        public void MaxHealth_BonusAndPenalty_AppliedWithFloor()
        {
            var (s, l) = Owning("carga", "brasa");
            l.Equip("carga", true);
            Assert.That(l.MaxHealth, Is.EqualTo(s.maxHealth + 1));
            l.Unequip("carga", true); l.Equip("brasa", true);
            Assert.That(l.MaxHealth, Is.EqualTo(s.maxHealth - 2));
            Assert.That(l.Modifiers().thornsImmune, Is.True);
            s.maxHealth = 2;
            Assert.That(l.MaxHealth, Is.EqualTo(1));
        }

        [Test]
        public void ScaleDamage_FractionalMultiplier_RoundsUp()
        {
            var m = VetaModifiers.None; m.damageTakenMult = 0.5f;
            Assert.That(m.ScaleDamage(1), Is.EqualTo(1));
            Assert.That(m.ScaleDamage(3), Is.EqualTo(2));
        }

        // --- Save --------------------------------------------------------------------------------------------------

        [Test]
        public void GameState_RoundTrip_KeepsVetasAndExtraSlots()
        {
            var (s, l) = Owning("rapida", "onda");
            l.Equip("onda", true); s.extraSlots = 1;
            var t = GameState.FromJson(s.ToJson());
            Assert.That(t.ownedVetas, Is.EqualTo(new[] { "rapida", "onda" }));
            Assert.That(t.equippedVetas, Is.EqualTo(new[] { "onda" }));
            Assert.That(t.extraSlots, Is.EqualTo(1));
        }

        [Test]
        public void GameState_OldSaveWithoutVetas_LoadsEmptyLists()
        {
            var t = GameState.FromJson("{\"keys\":[\"PURIFICAR\"],\"fragments\":2}");
            var l = new VetaLoadout(t, Catalog());
            Assert.That(l.Owned, Is.Empty);
            Assert.That(l.Equipped, Is.Empty);
            Assert.That(l.Slots, Is.EqualTo(4));
        }

        [Test]
        public void Give_VetaKey_AddsToOwnedOnce_OtherKeysGoToState()
        {
            var (s, l) = Owning();
            Assert.That(l.Give("VETA:onda"), Is.True);
            Assert.That(l.Give("VETA:onda"), Is.False);
            Assert.That(l.Give("VETA:no_existe"), Is.False);
            Assert.That(l.Give("LIANAS"), Is.True);
            Assert.That(l.Give("FRAGMENTO"), Is.True);
            Assert.That(s.ownedVetas, Is.EqualTo(new[] { "onda" }));
            Assert.That(s.keys, Is.EqualTo(new[] { "LIANAS" }));
            Assert.That(s.fragments, Is.EqualTo(1));
        }

        // --- Catalogue ---------------------------------------------------------------------------------------------

        [Test]
        public void Validate_BadCatalogue_ReportsEachProblem()
        {
            var c = new VetaCatalog
            {
                vetas = new[]
                {
                    Veta("x", 1, Fx("maxSpeed", "mul", 5f)),
                    Veta("x", 4, Fx("vuelo", "add", 1f)),
                    Veta("y", 1, Fx(VetaStats.MaxHealth, "mul", 2f)),
                }
            };
            var errors = c.Validate();
            Assert.That(errors.Any(e => e.Contains("duplicate")), Is.True);
            Assert.That(errors.Any(e => e.Contains("outside")), Is.True);
            Assert.That(errors.Any(e => e.Contains("unknown stat")), Is.True);
            Assert.That(errors.Any(e => e.Contains("cost 4")), Is.True);
            Assert.That(errors.Any(e => e.Contains("must use op")), Is.True);
        }

        [Test]
        public void CatalogFile_Parses_AndIsValid()
        {
            var c = FileCatalog();
            Assert.That(c.Validate(), Is.Empty, string.Join("\n", c.Validate()));
            Assert.That(c.vetas.Length, Is.InRange(12, 23)); // 19 + the four the friend sells after his requests (economia § 13.11)
            Assert.That(c.vetas.Select(v => v.id).Distinct().Count(), Is.EqualTo(c.vetas.Length));
        }

        [Test]
        public void CatalogFile_CoversEveryStyle_AndThreeAreInLaGrieta()
        {
            var c = FileCatalog();
            foreach (var style in new[] { "movimiento", "purificacion", "combate", "defensa", "exploracion" })
                Assert.That(c.vetas.Any(v => v.style == style), Is.True, style);
            // First pass of La Grieta (la-grieta.md GD5): G5, G8 and the guardian; G12's niche is a later return (EMBESTIDA).
            var firstPass = new[] { "G5", "G8", "G11" };
            Assert.That(c.vetas.Count(v => System.Array.IndexOf(firstPass, v.where) >= 0), Is.EqualTo(3));
            Assert.That(c.vetas.Where(v => System.Array.IndexOf(firstPass, v.where) >= 0).Sum(v => v.cost), Is.GreaterThan(c.rules.baseSlots),
                "La Grieta should already force a choice");
        }

        [Test]
        public void CatalogFile_Rules_ReachMaxSlotsWithOneFragmentToSpare()
        {
            var r = FileCatalog().rules;
            Assert.That(r.baseSlots, Is.EqualTo(3));
            Assert.That(r.baseSlots + 6 / r.fragmentsPerSlot + 1, Is.EqualTo(r.maxSlots));
        }

        [Test]
        public void CatalogFile_EachVetaAndAllTogether_KeepMotorValuesPositiveAndFinite()
        {
            var c = FileCatalog();
            var baseCfg = new GiantMotorConfig();
            var all = new GameState();
            var allLoadout = new VetaLoadout(all, c);
            foreach (var v in c.vetas)
            {
                var s = new GameState { fragments = 20, extraSlots = 10 };
                var l = new VetaLoadout(s, c);
                l.Grant(v.id);
                Assert.That(l.Equip(v.id, true), Is.EqualTo(VetaResult.Ok), v.id);
                AssertSane(l.ApplyTo(baseCfg), v.id);
                Assert.That(l.MaxHealth, Is.GreaterThanOrEqualTo(c.rules.minMaxHealth), v.id);
                allLoadout.Grant(v.id);
                all.equippedVetas.Add(v.id); // bypasses slots on purpose: the worst possible stack
            }
            AssertSane(allLoadout.ApplyTo(baseCfg), "all");
            Assert.That(allLoadout.MaxHealth, Is.GreaterThanOrEqualTo(1));
            Assert.That(UnityEngine.JsonUtility.ToJson(baseCfg), Is.EqualTo(UnityEngine.JsonUtility.ToJson(new GiantMotorConfig())));
        }

        static void AssertSane(GiantMotorConfig c, string tag)
        {
            float[] values =
            {
                c.maxSpeed, c.accel, c.decel, c.airControl, c.jumpHeight, c.timeToApex, c.fallGravityMult, c.maxFallSpeed,
                c.jumpCutMult, c.coyoteTime, c.jumpBuffer, c.heavyLandingSpeed, c.heavyLandingLock, c.punchWindup,
                c.punchActive, c.punchRecover, c.hitstop, c.chargeTime, c.purifyRadiusMin, c.purifyRadiusMax,
                c.slamRecover, c.waveTau, c.climbSpeed, c.climbTopHop, c.ramSpeed, c.ramTime, c.ramCooldown,
            };
            foreach (var x in values) Assert.That(float.IsFinite(x) && x > 0f, Is.True, tag);
            Assert.That(c.purifyRadiusMax, Is.GreaterThan(c.purifyRadiusMin), tag);
        }
    }
}
