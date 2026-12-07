using System;
using System.Collections.Generic;
using UnityEngine;

// Equippable upgrades ("vetas"): design/sistemas/vetas.md. Pure logic, no scene access.
// Veins of the planet's energy that the giant sets into the cracks ("grietas") of its own body. Changed only while
// resting at an altar. Catalogue and rules: Assets/Nucleo/Data/vetas.json.

namespace Nucleo.Gameplay
{
    /// <summary>One effect of a veta: <c>stat</c> scaled ("mul") or increased ("add") by <c>value</c>.
    /// Stat names and their allowed op and bounds are in <see cref="VetaStats"/>.</summary>
    [Serializable]
    public sealed class VetaEffect
    {
        /// <summary>Stat key (a <see cref="GiantMotorConfig"/> field, "purifyRadius", "punchTime" or a game stat).</summary>
        public string stat;
        /// <summary>"mul" (multiplies) or "add" (sums). Flags are "add" with value 1.</summary>
        public string op = VetaStats.Mul;
        /// <summary>Factor or amount.</summary>
        public float value = 1f;
    }

    /// <summary>A veta as authored in vetas.json.</summary>
    [Serializable]
    public sealed class VetaDef
    {
        /// <summary>Stable id (saved in <see cref="GameState.ownedVetas"/>); lowercase, no spaces.</summary>
        public string id;
        /// <summary>Display name (Spanish).</summary>
        public string name;
        /// <summary>One-line description shown at the altar (Spanish).</summary>
        public string desc;
        /// <summary>Play style: movimiento, purificacion, combate, defensa, exploracion.</summary>
        public string style;
        /// <summary>Cracks it takes when equipped (1–3).</summary>
        public int cost = 1;
        /// <summary>Room where it is found (G4, B6…); for design checks and the progress screen.</summary>
        public string where;
        /// <summary>Effects, applied together.</summary>
        public VetaEffect[] effects = Array.Empty<VetaEffect>();
    }

    /// <summary>Slot rules and shared tuning (vetas.json "rules").</summary>
    [Serializable]
    public sealed class VetaRules
    {
        /// <summary>Cracks at the start of the game.</summary>
        public int baseSlots = 3;
        /// <summary>Core fragments per extra crack (0 = fragments open none).</summary>
        public int fragmentsPerSlot = 2;
        /// <summary>Hard cap on cracks.</summary>
        public int maxSlots = 7;
        /// <summary>Cost bounds of a veta.</summary>
        public int minCost = 1, maxCost = 3;
        /// <summary>Effective max health never drops below this.</summary>
        public int minMaxHealth = 1;
        /// <summary>Savia: charge a purification needs to fill the core with purifyCoreGain (0–1; recogerse.md § 3.7).</summary>
        public float purifyCoreMinCharge = 1f;
        /// <summary>Seconds between pulses of the corruption aura.</summary>
        public float auraInterval = 2f;
        /// <summary>Damage of a landing shock, as a fraction of one punch.</summary>
        public float landingShockDamage = 0.5f;
        /// <summary>Eco del puño: longest gap (s) between two landed punches of a chain (hit frame to hit frame).</summary>
        public float comboWindow = 0.4f;
        /// <summary>Eco del puño: damage multiplier of the finisher (bosses: punchDamage × this; small enemies: whole hits, rounded).</summary>
        public float comboFinisherDamage = 2f;
        /// <summary>Eco del puño: extra horizontal knockback (m/s) of the finisher on a small enemy that can be pushed (not bosses).</summary>
        public float comboKnockback = 4f;
        /// <summary>Eco del puño: hitstop of the finisher (s), longer than the motor's normal hitstop.</summary>
        public float comboHitstop = 0.09f;
        /// <summary>Eco del puño: camera shake of the finisher.</summary>
        public float comboShake = 0.2f;
        /// <summary>Eco del puño: pixel scale of the finisher's spark (keep 1, 2 for the pixel grid).</summary>
        public float comboSparkScale = 2f;
        /// <summary>Eco del puño: extra sound of the finisher (an Assets/Audio/Sfx clip name).</summary>
        public string comboSound = "land_heavy";
    }

    /// <summary>The catalogue file: rules plus every veta.</summary>
    [Serializable]
    public sealed class VetaCatalog
    {
        /// <summary>Slot rules and shared tuning.</summary>
        public VetaRules rules = new();
        /// <summary>All vetas.</summary>
        public VetaDef[] vetas = Array.Empty<VetaDef>();

        /// <summary>Parses vetas.json text.</summary>
        public static VetaCatalog FromJson(string json)
        {
            var c = string.IsNullOrEmpty(json) ? new VetaCatalog() : JsonUtility.FromJson<VetaCatalog>(json);
            c.rules ??= new VetaRules();
            c.vetas ??= Array.Empty<VetaDef>();
            return c;
        }

        /// <summary>Finds a veta by id, or null.</summary>
        public VetaDef Find(string id)
        {
            if (string.IsNullOrEmpty(id) || vetas == null) return null;
            foreach (var v in vetas) if (v != null && v.id == id) return v; // no lambda: asked every frame
            return null;
        }

        /// <summary>Checks the catalogue: unique non-empty ids, texts present, cost in bounds, known stats, legal ops and
        /// values within <see cref="VetaStats"/> bounds. Returns one message per problem (empty = valid).</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            var ids = new HashSet<string>();
            if (rules.baseSlots < 1) errors.Add("rules.baseSlots < 1");
            if (rules.maxSlots < rules.baseSlots) errors.Add("rules.maxSlots < baseSlots");
            if (rules.minCost < 1 || rules.maxCost < rules.minCost) errors.Add("rules cost bounds");
            if (rules.comboWindow <= 0f) errors.Add("rules.comboWindow <= 0");
            if (rules.comboFinisherDamage < 1f) errors.Add("rules.comboFinisherDamage < 1");
            if (rules.comboKnockback < 0f) errors.Add("rules.comboKnockback < 0");
            if (rules.comboHitstop < 0f) errors.Add("rules.comboHitstop < 0");
            foreach (var v in vetas)
            {
                if (v == null) { errors.Add("null veta"); continue; }
                string tag = string.IsNullOrEmpty(v.id) ? "<no id>" : v.id;
                if (string.IsNullOrEmpty(v.id)) errors.Add("veta without id");
                else if (!ids.Add(v.id)) errors.Add($"{tag}: duplicate id");
                if (string.IsNullOrWhiteSpace(v.name)) errors.Add($"{tag}: no name");
                if (string.IsNullOrWhiteSpace(v.desc)) errors.Add($"{tag}: no desc");
                if (!VetaStats.IsStyle(v.style)) errors.Add($"{tag}: unknown style '{v.style}'");
                if (v.cost < rules.minCost || v.cost > rules.maxCost) errors.Add($"{tag}: cost {v.cost} out of bounds");
                if (v.cost > rules.baseSlots) errors.Add($"{tag}: cost {v.cost} exceeds the starting cracks");
                if (v.effects == null || v.effects.Length == 0) { errors.Add($"{tag}: no effects"); continue; }
                foreach (var e in v.effects)
                {
                    if (e == null) { errors.Add($"{tag}: null effect"); continue; }
                    if (!VetaStats.TryGetSpec(e.stat, out var spec)) { errors.Add($"{tag}: unknown stat '{e.stat}'"); continue; }
                    if (e.op != spec.op) errors.Add($"{tag}: {e.stat} must use op '{spec.op}', not '{e.op}'");
                    else if (float.IsNaN(e.value) || e.value < spec.min || e.value > spec.max)
                        errors.Add($"{tag}: {e.stat} {e.op} {e.value} outside [{spec.min}, {spec.max}]");
                    else if (spec.op == VetaStats.Mul && Mathf.Approximately(e.value, 1f)) errors.Add($"{tag}: {e.stat} mul 1 does nothing");
                    else if (spec.op == VetaStats.Add && e.value == 0f) errors.Add($"{tag}: {e.stat} add 0 does nothing");
                }
            }
            return errors;
        }
    }

    /// <summary>Stat keys, their op and sane bounds. Motor stats always multiply; game stats are listed in
    /// <see cref="VetaModifiers"/>.</summary>
    public static class VetaStats
    {
        /// <summary>Op names.</summary>
        public const string Mul = "mul", Add = "add";

        /// <summary>Game stats (not motor fields).</summary>
        public const string MaxHealth = "maxHealth", PunchDamage = "punchDamage", DamageTaken = "damageTaken",
            PurifyCoreGain = "purifyCoreGain", RecogerseTime = "recogerseTime", ThornsImmune = "thornsImmune",
            SecretHints = "secretHints", MapSecrets = "mapSecrets", CorruptionAura = "corruptionAura",
            LandingShock = "landingShock", PunchCombo = "punchCombo", StompDamage = "stompDamage";

        /// <summary>Allowed op and value range of a stat.</summary>
        public readonly struct Spec
        {
            /// <summary>True for <see cref="GiantMotorConfig"/> stats.</summary>
            public readonly bool motor;
            /// <summary>Required op.</summary>
            public readonly string op;
            /// <summary>Inclusive value bounds.</summary>
            public readonly float min, max;
            /// <summary>Creates a spec.</summary>
            public Spec(bool motor, string op, float min, float max) { this.motor = motor; this.op = op; this.min = min; this.max = max; }
        }

        /// <summary>Bounds of every motor multiplier: no veta may more than halve or more than double a motor value.</summary>
        public const float MotorMulMin = 0.4f, MotorMulMax = 2f;

        static readonly string[] MotorStats =
        {
            "maxSpeed", "accel", "decel", "airControl", "jumpHeight", "timeToApex", "fallGravityMult", "maxFallSpeed",
            "jumpCutMult", "coyoteTime", "jumpBuffer", "heavyLandingSpeed", "heavyLandingLock", "punchWindup",
            "punchActive", "punchRecover", "punchTime", "hitstop", "chargeTime", "purifyRadius", "slamRecover", "waveTau",
            "climbSpeed", "climbTopHop", "ramSpeed", "ramTime", "ramCooldown", "stompWindup", "stompSpeed", "stompBounceSpeed",
            "stompLandRecover",
        };

        static readonly string[] Styles = { "movimiento", "purificacion", "combate", "defensa", "exploracion" };

        static readonly Dictionary<string, Spec> Specs = Build();

        static Dictionary<string, Spec> Build()
        {
            var d = new Dictionary<string, Spec>();
            foreach (var s in MotorStats) d[s] = new Spec(true, Mul, MotorMulMin, MotorMulMax);
            d[MaxHealth] = new Spec(false, Add, -2f, 2f);
            d[PunchDamage] = new Spec(false, Mul, 0.5f, 2.5f);
            d[DamageTaken] = new Spec(false, Mul, 0.5f, 2f);
            d[PurifyCoreGain] = new Spec(false, Add, 0.25f, 1f);
            d[RecogerseTime] = new Spec(false, Mul, 0.4f, 1f);
            d[ThornsImmune] = new Spec(false, Add, 1f, 1f);
            d[SecretHints] = new Spec(false, Add, 2f, 16f);
            d[MapSecrets] = new Spec(false, Add, 1f, 1f);
            d[CorruptionAura] = new Spec(false, Add, 1f, 6f);
            d[LandingShock] = new Spec(false, Add, 1f, 5f);
            d[PunchCombo] = new Spec(false, Add, 1f, 3f);
            d[StompDamage] = new Spec(false, Mul, 1f, 2.5f); // pisoton.md § 7
            return d;
        }

        /// <summary>Looks up a stat's spec.</summary>
        public static bool TryGetSpec(string stat, out Spec spec)
        {
            if (stat != null && Specs.TryGetValue(stat, out spec)) return true;
            spec = default; return false;
        }

        /// <summary>True for a known play style.</summary>
        public static bool IsStyle(string style) => Array.IndexOf(Styles, style) >= 0;

        /// <summary>Multiplies one motor stat of <paramref name="c"/> by <paramref name="k"/>; false if unknown.
        /// "purifyRadius" scales both radii; "punchTime" scales windup, active and recover.</summary>
        public static bool ScaleMotor(GiantMotorConfig c, string stat, float k)
        {
            switch (stat)
            {
                case "maxSpeed": c.maxSpeed *= k; return true;
                case "accel": c.accel *= k; return true;
                case "decel": c.decel *= k; return true;
                case "airControl": c.airControl *= k; return true;
                case "jumpHeight": c.jumpHeight *= k; return true;
                case "timeToApex": c.timeToApex *= k; return true;
                case "fallGravityMult": c.fallGravityMult *= k; return true;
                case "maxFallSpeed": c.maxFallSpeed *= k; return true;
                case "jumpCutMult": c.jumpCutMult *= k; return true;
                case "coyoteTime": c.coyoteTime *= k; return true;
                case "jumpBuffer": c.jumpBuffer *= k; return true;
                case "heavyLandingSpeed": c.heavyLandingSpeed *= k; return true;
                case "heavyLandingLock": c.heavyLandingLock *= k; c.stompLandRecover *= k; return true; // pisoton.md § 3.7
                case "punchWindup": c.punchWindup *= k; return true;
                case "punchActive": c.punchActive *= k; return true;
                case "punchRecover": c.punchRecover *= k; return true;
                case "punchTime": c.punchWindup *= k; c.punchActive *= k; c.punchRecover *= k; return true;
                case "hitstop": c.hitstop *= k; return true;
                case "chargeTime": c.chargeTime *= k; return true;
                case "purifyRadius": c.purifyRadiusMin *= k; c.purifyRadiusMax *= k; return true;
                case "slamRecover": c.slamRecover *= k; return true;
                case "waveTau": c.waveTau *= k; return true;
                case "climbSpeed": c.climbSpeed *= k; return true;
                case "climbTopHop": c.climbTopHop *= k; return true;
                case "ramSpeed": c.ramSpeed *= k; return true;
                case "ramTime": c.ramTime *= k; return true;
                case "ramCooldown": c.ramCooldown *= k; return true;
                case "stompWindup": c.stompWindup *= k; return true;
                case "stompSpeed": c.stompSpeed *= k; return true;
                case "stompBounceSpeed": c.stompBounceMult *= k; return true; // both bounces (pisoton.md § 3.6)
                case "stompLandRecover": c.stompLandRecover *= k; return true;
                default: return false;
            }
        }
    }

    /// <summary>Game-side effects of the equipped vetas (everything that is not a motor value). Start from
    /// <see cref="None"/>; the default struct has zero multipliers and is not neutral.</summary>
    public struct VetaModifiers
    {
        /// <summary>Hearts added to (or removed from) max health.</summary>
        public int maxHealthBonus;
        /// <summary>Multiplier of the damage a punch deals (bosses, enemies).</summary>
        public float punchDamageMult;
        /// <summary>Multiplier of damage taken (rounded up, see <see cref="ScaleDamage"/>).</summary>
        public float damageTakenMult;
        /// <summary>Savia: core light added by a purification at or above rules.purifyCoreMinCharge that cleans something.</summary>
        public float purifyCoreGain;
        /// <summary>Quietud: multiplier of Recogerse's curl and gather times (1 = none).</summary>
        public float recogerseTimeMult;
        /// <summary>Thorns do not hurt.</summary>
        public bool thornsImmune;
        /// <summary>Radius (m) within which fireflies gather around hidden things (0 = off).</summary>
        public float secretHintRadius;
        /// <summary>The map marks rooms that still hold something to take.</summary>
        public bool mapSecrets;
        /// <summary>Radius (m) of the passive corruption aura (0 = off).</summary>
        public float corruptionAuraRadius;
        /// <summary>Radius (m) of the shock of a heavy landing (0 = off).</summary>
        public float landingShockRadius;
        /// <summary>Multiplier of the stomp's damage (Talón de roca, pisoton.md § 3.10).</summary>
        public float stompDamageMult;
        /// <summary>Eco del puño: landed punches before the finisher; the (1 + this)th consecutive landed punch is a
        /// finisher (0 = off). See <see cref="PunchCombo"/>.</summary>
        public int punchComboExtra;

        /// <summary>Neutral modifiers (no veta).</summary>
        public static VetaModifiers None => new VetaModifiers { punchDamageMult = 1f, damageTakenMult = 1f, recogerseTimeMult = 1f, stompDamageMult = 1f };

        /// <summary>Max health with the bonus, never below <paramref name="floor"/>.</summary>
        public int EffectiveMaxHealth(int baseMaxHealth, int floor) => Math.Max(floor, baseMaxHealth + maxHealthBonus);

        /// <summary>Damage actually taken: 0 stays 0, otherwise ceil(amount × damageTakenMult), at least 1.</summary>
        public int ScaleDamage(int amount) =>
            amount <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling(amount * damageTakenMult - 1e-4f));

        /// <summary>Folds one effect in; false if the stat is not a game stat.</summary>
        public bool Apply(VetaEffect e)
        {
            switch (e.stat)
            {
                case VetaStats.MaxHealth: maxHealthBonus += Mathf.RoundToInt(e.value); return true;
                case VetaStats.PunchDamage: punchDamageMult *= e.value; return true;
                case VetaStats.DamageTaken: damageTakenMult *= e.value; return true;
                case VetaStats.PurifyCoreGain: purifyCoreGain += e.value; return true;
                case VetaStats.RecogerseTime: recogerseTimeMult *= e.value; return true;
                case VetaStats.ThornsImmune: thornsImmune |= e.value > 0f; return true;
                case VetaStats.SecretHints: secretHintRadius += e.value; return true;
                case VetaStats.MapSecrets: mapSecrets |= e.value > 0f; return true;
                case VetaStats.CorruptionAura: corruptionAuraRadius += e.value; return true;
                case VetaStats.LandingShock: landingShockRadius += e.value; return true;
                case VetaStats.StompDamage: stompDamageMult *= e.value; return true;
                case VetaStats.PunchCombo: punchComboExtra += Mathf.RoundToInt(e.value); return true;
                default: return false;
            }
        }
    }

    /// <summary>Why an equip or unequip was refused.</summary>
    public enum VetaResult { Ok, NotResting, Unknown, NotOwned, AlreadyEquipped, NotEquipped, NotEnoughSlots }

    /// <summary>
    /// The giant's vetas, stored in <see cref="GameState"/> (ownedVetas, equippedVetas, extraSlots, fragments):
    /// slot count, equip rules and the derived motor config and game modifiers. Equipping and unequipping only
    /// happen while resting at an altar; the caller says whether it is.
    /// </summary>
    public sealed class VetaLoadout
    {
        readonly GameState state;
        readonly VetaCatalog catalog;

        /// <summary>Wraps a state and a catalogue. Null lists of an old save are replaced by empty ones.</summary>
        public VetaLoadout(GameState state, VetaCatalog catalog)
        {
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            state.ownedVetas ??= new List<string>();
            state.equippedVetas ??= new List<string>();
        }

        /// <summary>Cracks open: min(maxSlots, baseSlots + floor(fragments / fragmentsPerSlot) + extraSlots).</summary>
        public int Slots
        {
            get
            {
                var r = catalog.rules;
                int fromFragments = r.fragmentsPerSlot > 0 ? Math.Max(0, state.fragments) / r.fragmentsPerSlot : 0;
                return Math.Min(r.maxSlots, r.baseSlots + fromFragments + Math.Max(0, state.extraSlots));
            }
        }

        /// <summary>Cracks taken by the equipped vetas (unknown ids count 0).</summary>
        public int UsedSlots
        {
            get
            {
                int used = 0;
                foreach (var id in state.equippedVetas) used += catalog.Find(id)?.cost ?? 0;
                return used;
            }
        }

        /// <summary>Cracks still free (may be negative only on a broken save before <see cref="Sanitize"/>).</summary>
        public int FreeSlots => Slots - UsedSlots;

        /// <summary>True if the veta has been found.</summary>
        public bool Owns(string id) => state.ownedVetas.Contains(id);

        /// <summary>True if the veta is set in a crack.</summary>
        public bool IsEquipped(string id) => state.equippedVetas.Contains(id);

        /// <summary>Equipped vetas in equip order (read only view).</summary>
        public IReadOnlyList<string> Equipped => state.equippedVetas;

        /// <summary>Owned vetas in pickup order (read only view).</summary>
        public IReadOnlyList<string> Owned => state.ownedVetas;

        /// <summary>Prefix of a room's "gives" entry that hands over a veta ("VETA:latido_breve").</summary>
        public const string KeyPrefix = "VETA:";

        /// <summary>True if <paramref name="key"/> is a veta pickup ("VETA:id"); <paramref name="id"/> gets the id.</summary>
        public static bool IsVetaKey(string key, out string id)
        {
            bool ok = key != null && key.StartsWith(KeyPrefix, StringComparison.Ordinal) && key.Length > KeyPrefix.Length;
            id = ok ? key.Substring(KeyPrefix.Length) : null;
            return ok;
        }

        /// <summary>Hands over a room's "gives" entry: "VETA:id" is granted here; anything else goes to
        /// <see cref="GameState.Give"/>. Returns true if something new was gained.</summary>
        public bool Give(string key) => IsVetaKey(key, out var id) ? Grant(id) : state.Give(key);

        /// <summary>Adds a found veta to the owned list (not equipped). False if unknown or already owned.</summary>
        public bool Grant(string id)
        {
            if (catalog.Find(id) == null || Owns(id)) return false;
            state.ownedVetas.Add(id); return true;
        }

        /// <summary>Whether <paramref name="id"/> could be equipped now.</summary>
        public VetaResult CanEquip(string id, bool resting)
        {
            if (!resting) return VetaResult.NotResting;
            var def = catalog.Find(id);
            if (def == null) return VetaResult.Unknown;
            if (!Owns(id)) return VetaResult.NotOwned;
            if (IsEquipped(id)) return VetaResult.AlreadyEquipped;
            if (def.cost > FreeSlots) return VetaResult.NotEnoughSlots;
            return VetaResult.Ok;
        }

        /// <summary>Sets a veta in the cracks if <see cref="CanEquip"/> allows it.</summary>
        public VetaResult Equip(string id, bool resting)
        {
            var r = CanEquip(id, resting);
            if (r == VetaResult.Ok) state.equippedVetas.Add(id);
            return r;
        }

        /// <summary>Takes a veta out of the cracks (only while resting).</summary>
        public VetaResult Unequip(string id, bool resting)
        {
            if (!resting) return VetaResult.NotResting;
            if (!state.equippedVetas.Remove(id)) return VetaResult.NotEquipped;
            return VetaResult.Ok;
        }

        /// <summary>Repairs a loaded save: drops owned ids missing from the catalogue and duplicates, drops equipped ids
        /// that are unknown, not owned or repeated, then unequips from the most recently equipped until the cost fits
        /// the cracks. Returns how many equipped entries were removed.</summary>
        public int Sanitize()
        {
            var seen = new HashSet<string>();
            state.ownedVetas.RemoveAll(id => catalog.Find(id) == null || !seen.Add(id));
            seen.Clear();
            int before = state.equippedVetas.Count;
            state.equippedVetas.RemoveAll(id => catalog.Find(id) == null || !Owns(id) || !seen.Add(id));
            while (state.equippedVetas.Count > 0 && UsedSlots > Slots) state.equippedVetas.RemoveAt(state.equippedVetas.Count - 1);
            return before - state.equippedVetas.Count;
        }

        /// <summary>Game modifiers of the equipped vetas (motor stats are ignored here; see <see cref="ApplyTo"/>).</summary>
        public VetaModifiers Modifiers()
        {
            // read every frame (HUD, veta ticks): plain loops, no iterator object
            var m = VetaModifiers.None;
            if (state.equippedVetas == null) return m;
            foreach (var id in state.equippedVetas)
            {
                var def = catalog.Find(id);
                if (def?.effects == null) continue;
                foreach (var e in def.effects)
                    if (e != null && VetaStats.TryGetSpec(e.stat, out var spec) && !spec.motor) m.Apply(e);
            }
            return m;
        }

        /// <summary>Effective max health: state.maxHealth plus the bonus, never below rules.minMaxHealth.</summary>
        public int MaxHealth => Modifiers().EffectiveMaxHealth(state.maxHealth, catalog.rules.minMaxHealth);

        /// <summary>A copy of <paramref name="baseConfig"/> with the motor multipliers of the equipped vetas applied.
        /// The base is never modified.</summary>
        public GiantMotorConfig ApplyTo(GiantMotorConfig baseConfig)
        {
            if (baseConfig == null) throw new ArgumentNullException(nameof(baseConfig));
            var c = JsonUtility.FromJson<GiantMotorConfig>(JsonUtility.ToJson(baseConfig));
            foreach (var e in EquippedEffects())
                if (VetaStats.TryGetSpec(e.stat, out var spec) && spec.motor && e.op == VetaStats.Mul)
                    VetaStats.ScaleMotor(c, e.stat, e.value);
            return c;
        }

        IEnumerable<VetaEffect> EquippedEffects()
        {
            foreach (var id in state.equippedVetas)
            {
                var def = catalog.Find(id);
                if (def?.effects == null) continue;
                foreach (var e in def.effects) if (e != null) yield return e;
            }
        }
    }
}
