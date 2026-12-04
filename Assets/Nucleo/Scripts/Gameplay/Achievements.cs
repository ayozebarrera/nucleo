using System;
using System.Collections.Generic;
using UnityEngine;

// The achievements (design/sistemas/logros.md): pure rules, no Unity objects but JsonUtility. Each achievement in
// Resources/logros.json is a list of conditions, all of which must hold; the condition types are generic (a flag, a key,
// a set of flags, a counter, a stat of the save against the world's total), so a new achievement is data, not code.
// Achievements are the player's, not a save's (like a console's trophies): once earned they stay in the profile
// (AchievementProfile, logros-perfil.json), with the counters that span every game (deaths, falls into the water...).
namespace Nucleo.Gameplay
{
    /// <summary>One condition of an achievement (logros.json). <c>type</c> says how it is read:
    /// <list type="bullet">
    /// <item><c>flag</c> / <c>key</c>: the save holds flag / key <c>id</c>.</item>
    /// <item><c>flags</c>: the save holds every flag of <c>ids</c>; <c>anyFlag</c>: at least one.</item>
    /// <item><c>achievements</c>: every achievement of <c>ids</c> is already earned (in any game).</item>
    /// <item><c>counter</c>: the profile's counter <c>id</c> (global, every game) is at least <c>n</c>.</item>
    /// <item><c>stat</c>: the save's stat <c>id</c> (<see cref="Achievements.Stats"/>) is at least <c>n</c>; <c>n</c> &lt; 0 is
    /// the world's total (everything there is).</item>
    /// <item><c>statMax</c>: the save's stat <c>id</c> is at most <c>n</c>.</item>
    /// </list></summary>
    [Serializable]
    public sealed class AchievementCondition
    {
        /// <summary>flag, key, flags, anyFlag, achievements, counter, stat, statMax.</summary>
        public string type = "";
        /// <summary>The flag, key, counter or stat.</summary>
        public string id = "";
        /// <summary>The flags or achievements of the set types.</summary>
        public string[] ids = Array.Empty<string>();
        /// <summary>The number to reach (counter, stat) or not to pass (statMax); -1 on a stat: the world's total.</summary>
        public int n = 1;
    }

    /// <summary>One achievement (Resources/logros.json). Its texts are <c>ach.&lt;id&gt;.name</c> and
    /// <c>ach.&lt;id&gt;.desc</c> in the loc tables.</summary>
    [Serializable]
    public sealed class AchievementDef
    {
        /// <summary>Id, upper case (LIBRE, MORIR_20).</summary>
        public string id;
        /// <summary>Its group on the screen (an id of <see cref="AchievementList.categories"/>).</summary>
        public string category = "";
        /// <summary>Icon in ui-sprites.txt (its dark carved silhouette while not earned).</summary>
        public string icon;
        /// <summary>Hidden until earned (the story ones): no icon, no name, "???".</summary>
        public bool hidden;
        /// <summary>What earns it: all of these.</summary>
        public AchievementCondition[] all = Array.Empty<AchievementCondition>();
        /// <summary>Where the design or the game defines what it asks.</summary>
        public string source;
    }

    /// <summary>The tuning of the achievements' sensors and notice (logros.json "tuning").</summary>
    [Serializable]
    public sealed class AchievementTuning
    {
        /// <summary>Seconds standing still next to the friend for the counter <c>quieto_amigo</c>.</summary>
        public float stillFriendSeconds = 120f;
        /// <summary>How near the friend counts as next to him (world units, centre to centre on x).</summary>
        public float stillFriendRadius = 6f;
        /// <summary>A fall into the water only counts after this long out of it (the surface bobbing is not a fall).</summary>
        public float waterRearmSeconds = 1.5f;
        /// <summary>Seconds the notice is on screen, and of its slide in and out.</summary>
        public float toastSeconds = 3.2f, toastSlideSeconds = 0.3f;
        /// <summary>Seconds between two checks of every achievement (also checked at once when a counter moves).</summary>
        public float checkSeconds = 0.5f;
        /// <summary>The notice's sound (Assets/Audio/Sfx, tools/audio/synth/gen_new.py).</summary>
        public string sound = "ach_unlock";
        /// <summary>Volume of <see cref="sound"/>.</summary>
        public float soundVolume = 0.8f;
    }

    /// <summary>The achievements' data file.</summary>
    [Serializable]
    public sealed class AchievementList
    {
        /// <summary>Designer note.</summary>
        public string note;
        /// <summary>The groups, in screen order (texts: <c>ach.cat.&lt;id&gt;</c>).</summary>
        public string[] categories = Array.Empty<string>();
        /// <summary>Sensors and notice.</summary>
        public AchievementTuning tuning = new();
        /// <summary>The achievements, in the order they are shown.</summary>
        public AchievementDef[] achievements = Array.Empty<AchievementDef>();

        /// <summary>Parses the json, or an empty list when it is missing or broken.</summary>
        public static AchievementList FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return new AchievementList();
            try
            {
                var l = JsonUtility.FromJson<AchievementList>(json) ?? new AchievementList();
                l.categories ??= Array.Empty<string>();
                l.achievements ??= Array.Empty<AchievementDef>();
                l.tuning ??= new AchievementTuning();
                foreach (var a in l.achievements) if (a != null) a.all ??= Array.Empty<AchievementCondition>();
                return l;
            }
            catch (ArgumentException e) { Debug.LogWarning("[Achievements] logros.json: " + e.Message); return new AchievementList(); }
        }

        /// <summary>The achievement <paramref name="id"/>, or null.</summary>
        public AchievementDef Find(string id) => Array.Find(achievements, a => a != null && a.id == id);
    }

    /// <summary>A named number (JsonUtility has no dictionaries).</summary>
    [Serializable]
    public sealed class NamedCount
    {
        /// <summary>The counter.</summary>
        public string name;
        /// <summary>Its value.</summary>
        public int value;
    }

    /// <summary>The player's achievements, across every game and slot: the ones earned and the global counters.</summary>
    [Serializable]
    public sealed class AchievementProfile
    {
        /// <summary>Ids earned, in the order they were earned.</summary>
        public List<string> earned = new();
        /// <summary>Global counters (muertes, agua, puno_aire, romper...).</summary>
        public List<NamedCount> counters = new();

        /// <summary>True if <paramref name="id"/> is earned.</summary>
        public bool Has(string id) => earned.Contains(id);

        /// <summary>Marks <paramref name="id"/> earned; false if it already was.</summary>
        public bool Earn(string id)
        {
            if (string.IsNullOrEmpty(id) || earned.Contains(id)) return false;
            earned.Add(id); return true;
        }

        /// <summary>The counter's value (0 if never counted).</summary>
        public int Count(string name)
        {
            foreach (var c in counters) if (c != null && c.name == name) return c.value;
            return 0;
        }

        /// <summary>Adds <paramref name="by"/> to the counter (never below 0, never overflows); returns the new value.</summary>
        public int Add(string name, int by = 1)
        {
            if (string.IsNullOrEmpty(name)) return 0;
            foreach (var c in counters)
                if (c != null && c.name == name) { c.value = (int)Math.Clamp((long)c.value + by, 0, int.MaxValue); return c.value; }
            var n = new NamedCount { name = name, value = Math.Max(0, by) };
            counters.Add(n); return n.value;
        }

        /// <summary>Sets the counter to <paramref name="value"/> (QA).</summary>
        public void Set(string name, int value) => Add(name, Math.Max(0, value) - Count(name));

        /// <summary>JSON text.</summary>
        public string ToJson() => JsonUtility.ToJson(this, true);

        /// <summary>Parses JSON text (an empty profile on null, empty or broken text).</summary>
        public static AchievementProfile FromJson(string json)
        {
            AchievementProfile p = null;
            if (!string.IsNullOrEmpty(json))
                try { p = JsonUtility.FromJson<AchievementProfile>(json); }
                catch (ArgumentException e) { Debug.LogWarning("[Achievements] profile: " + e.Message); }
            p ??= new AchievementProfile();
            p.earned ??= new List<string>();
            p.counters ??= new List<NamedCount>();
            return p;
        }
    }

    /// <summary>What there is in the world, for the "everything" stats: counted from the zone files, the map progress
    /// data and the vetas catalogue, never hand-kept (like <see cref="Completion"/>).</summary>
    public sealed class AchievementWorld
    {
        /// <summary>Rooms of the map (the prologue's village does not count, as in <see cref="Completion"/>).</summary>
        public List<string> rooms = new();
        /// <summary>Rooms with a rest altar 'S'.</summary>
        public List<string> restRooms = new();
        /// <summary>Boss rooms.</summary>
        public List<string> bosses = new();
        /// <summary>Keys of the memories (mapa-progreso.json).</summary>
        public List<string> memories = new();
        /// <summary>Vetas in the catalogue, esquirlas and heart stones in the rooms.</summary>
        public int vetas, fragments, heartStones;

        /// <summary>Counts the world of <paramref name="zones"/>.</summary>
        public static AchievementWorld From(IEnumerable<ZoneDef> zones, MapProgressDef progress, int vetaCount)
        {
            var w = new AchievementWorld { vetas = Math.Max(0, vetaCount) };
            var list = new List<ZoneDef>();
            if (zones != null) foreach (var z in zones) if (z?.rooms != null) list.Add(z);
            foreach (var z in list)
                foreach (var r in z.rooms)
                {
                    if (r == null || string.IsNullOrEmpty(r.id)) continue;
                    if (z.zone != Completion.PrologueZone) w.rooms.Add(r.id);
                    if (RestRooms.HasRestAltar(r)) w.restRooms.Add(r.id);
                    if (r.boss) w.bosses.Add(r.id);
                }
            w.fragments = Inventory.ShardTotal(list);
            foreach (var z in list) w.heartStones += HeartStones.CountInZone(z);
            foreach (var m in progress?.memories ?? Array.Empty<ProgressMemory>())
                if (m != null && !string.IsNullOrEmpty(m.key)) w.memories.Add(m.key);
            return w;
        }

        /// <summary>The world's total of stat <paramref name="stat"/> (0 for a stat without one, such as deaths).</summary>
        public int Total(string stat) => stat switch
        {
            "rooms" => rooms.Count,
            "rests" => restRooms.Count,
            "bosses" => bosses.Count,
            "memories" => memories.Count,
            "vetas" => vetas,
            "fragments" => fragments,
            "heartStones" => heartStones,
            _ => 0,
        };
    }

    /// <summary>What a condition is read against: the save being played (or a slot), the profile and the world.</summary>
    public readonly struct AchievementContext
    {
        /// <summary>The save (null: none, every save condition fails).</summary>
        public readonly GameState save;
        /// <summary>The player's profile.</summary>
        public readonly AchievementProfile profile;
        /// <summary>The world's totals.</summary>
        public readonly AchievementWorld world;

        /// <summary>A context.</summary>
        public AchievementContext(GameState save, AchievementProfile profile, AchievementWorld world)
        {
            this.save = save; this.profile = profile ?? new AchievementProfile(); this.world = world ?? new AchievementWorld();
        }
    }

    /// <summary>The achievements' rules.</summary>
    public static class Achievements
    {
        /// <summary>Condition types understood.</summary>
        public static readonly string[] Types = { "flag", "key", "flags", "anyFlag", "achievements", "counter", "stat", "statMax" };
        /// <summary>Stats of a save a condition can ask for.</summary>
        public static readonly string[] Stats = { "rooms", "rests", "bosses", "memories", "vetas", "fragments", "heartStones", "deaths" };
        /// <summary>The global counters the game moves (logros.json may only ask for these).</summary>
        public static readonly string[] Counters = { "muertes", "agua", "puno_aire", "romper", "quieto_amigo", "jefe_intacto", "hablar", "aplastar" };
        /// <summary>The flag a rest altar leaves in the save when the golem rests there (prefix + room id).</summary>
        public const string RestFlagPrefix = "descanso:";
        /// <summary>The flag of a save started once achievements existed (its death count is whole from the start).</summary>
        public const string TrackedFlag = "logros:partida-nueva";

        /// <summary>The value of stat <paramref name="stat"/> in <paramref name="s"/>, counting only what the world has.</summary>
        public static int Stat(string stat, GameState s, AchievementWorld w)
        {
            if (s == null) return 0;
            w ??= new AchievementWorld();
            int n = 0;
            switch (stat)
            {
                case "rooms": foreach (var r in w.rooms) if (s.visited.Contains(r)) n++; return n;
                case "rests": foreach (var r in w.restRooms) if (s.Flag(RestFlagPrefix + r)) n++; return n;
                case "bosses": foreach (var r in w.bosses) if (s.Flag(r + ":boss")) n++; return n;
                case "memories": foreach (var k in w.memories) if (s.Has(k)) n++; return n;
                case "vetas": return new HashSet<string>(s.ownedVetas ?? new List<string>()).Count;
                case "fragments": return Math.Max(0, s.fragments);
                case "heartStones": return Math.Max(0, s.heartStones);
                case "deaths": return Math.Max(0, s.deaths);
                default: return 0;
            }
        }

        /// <summary>The number condition <paramref name="c"/> needs (counter, stat), resolving -1 to the world's total.</summary>
        public static int Need(AchievementCondition c, AchievementWorld w) =>
            c.type == "stat" && c.n < 0 ? (w ?? new AchievementWorld()).Total(c.id) : c.n;

        /// <summary>True if condition <paramref name="c"/> holds in <paramref name="x"/>.</summary>
        public static bool Met(AchievementCondition c, AchievementContext x)
        {
            if (c == null) return false;
            var s = x.save;
            switch (c.type)
            {
                case "flag": return s != null && !string.IsNullOrEmpty(c.id) && s.Flag(c.id);
                case "key": return s != null && !string.IsNullOrEmpty(c.id) && s.Has(c.id);
                case "flags":
                    if (s == null || c.ids == null || c.ids.Length == 0) return false;
                    foreach (var f in c.ids) if (!s.Flag(f)) return false;
                    return true;
                case "anyFlag":
                    if (s == null || c.ids == null) return false;
                    foreach (var f in c.ids) if (s.Flag(f)) return true;
                    return false;
                case "achievements":
                    if (c.ids == null || c.ids.Length == 0) return false;
                    foreach (var id in c.ids) if (!x.profile.Has(id)) return false;
                    return true;
                case "counter": return x.profile.Count(c.id) >= Math.Max(1, c.n);
                case "stat":
                {
                    if (s == null) return false;
                    int need = Need(c, x.world);
                    return need > 0 && Stat(c.id, s, x.world) >= need;
                }
                case "statMax": return s != null && Stat(c.id, s, x.world) <= c.n;
                default: return false;
            }
        }

        /// <summary>True if every condition of <paramref name="a"/> holds (an achievement without conditions never does).</summary>
        public static bool Earned(AchievementDef a, AchievementContext x)
        {
            if (a?.all == null || a.all.Length == 0) return false;
            foreach (var c in a.all) if (!Met(c, x)) return false;
            return true;
        }

        /// <summary>How far <paramref name="a"/> is, for the screen ("12 / 20"): its first counter or stat condition that
        /// needs more than one. False when it has none.</summary>
        public static bool Progress(AchievementDef a, AchievementContext x, out int have, out int need)
        {
            have = need = 0;
            if (a?.all == null) return false;
            foreach (var c in a.all)
            {
                if (c == null || (c.type != "counter" && c.type != "stat")) continue;
                int n = Need(c, x.world);
                if (n <= 1) continue;
                have = Math.Min(n, c.type == "counter" ? x.profile.Count(c.id) : Stat(c.id, x.save, x.world));
                need = n;
                return true;
            }
            return false;
        }

        /// <summary>Earns, into the profile, every achievement of <paramref name="list"/> that <paramref name="x"/> now
        /// meets and the profile did not have; returns them in the order earned (empty if none). Runs until nothing more
        /// is earned, so one that asks for others ("both endings") follows them in the same call.</summary>
        public static List<AchievementDef> Evaluate(AchievementList list, AchievementContext x)
        {
            var got = new List<AchievementDef>();
            if (list?.achievements == null) return got;
            bool more = true;
            while (more)
            {
                more = false;
                foreach (var a in list.achievements)
                {
                    if (a == null || x.profile.Has(a.id) || !Earned(a, x)) continue;
                    x.profile.Earn(a.id); got.Add(a); more = true;
                }
            }
            return got;
        }

        /// <summary>Earns what any of <paramref name="saves"/> (nulls are empty slots) meets: the slots made before the
        /// profile existed bring their achievements with them. Returns how many were added.</summary>
        public static int Migrate(AchievementList list, AchievementProfile profile, AchievementWorld world, IEnumerable<GameState> saves)
        {
            int n = Evaluate(list, new AchievementContext(null, profile, world)).Count;
            if (saves != null) foreach (var s in saves) if (s != null) n += Evaluate(list, new AchievementContext(s, profile, world)).Count;
            return n;
        }

        /// <summary>How many of <paramref name="list"/> the profile has.</summary>
        public static int Count(AchievementList list, AchievementProfile profile)
        {
            int n = 0;
            if (list?.achievements == null || profile == null) return 0;
            foreach (var a in list.achievements) if (a != null && profile.Has(a.id)) n++;
            return n;
        }
    }

    /// <summary>Counts falls into the water: an entry counts only after the golem has been out of it for
    /// <c>rearm</c> seconds (bobbing at the surface is one fall, not many).</summary>
    public sealed class WaterEntryCounter
    {
        bool inside;
        float outFor = float.PositiveInfinity;

        /// <summary>Advances one frame; true on a fall that counts.</summary>
        public bool Step(bool inWater, float dt, float rearm)
        {
            if (inWater)
            {
                bool counts = !inside && outFor >= rearm;
                inside = true; outFor = 0f;
                return counts;
            }
            if (inside) { inside = false; outFor = 0f; }
            outFor += Mathf.Max(0f, dt);
            return false;
        }
    }

    /// <summary>A streak of standing still: fires once when it reaches the time asked; moving starts it again.</summary>
    public sealed class StillTimer
    {
        float t; bool fired;

        /// <summary>Seconds of the current streak.</summary>
        public float Seconds => t;

        /// <summary>Advances one frame; true the frame the streak reaches <paramref name="seconds"/>.</summary>
        public bool Step(bool still, float dt, float seconds)
        {
            if (!still) { t = 0f; fired = false; return false; }
            t += Mathf.Max(0f, dt);
            if (fired || t < seconds) return false;
            fired = true; return true;
        }
    }

    /// <summary>A boss fight without a single hit taken: engaged, then defeated with no hit in between.</summary>
    public sealed class FlawlessFight
    {
        bool engaged, hit;

        /// <summary>The fight began (again: after a death it starts clean).</summary>
        public void Engage() { engaged = true; hit = false; }
        /// <summary>The golem took a hit.</summary>
        public void Hit() { if (engaged) hit = true; }
        /// <summary>The boss fell; true if no hit was taken since it was engaged. Ends the fight.</summary>
        public bool Defeated() { bool ok = engaged && !hit; engaged = hit = false; return ok; }
        /// <summary>Left the room: no fight.</summary>
        public void Reset() => engaged = hit = false;
    }
}
