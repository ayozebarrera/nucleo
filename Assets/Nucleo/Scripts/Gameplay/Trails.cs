using System;
using System.Collections.Generic;
using UnityEngine;

// Traces of history without dialogue (design/narrativa/mundo-vivo.md part B, with the developer's decisions of
// 2026-12-05): 18 traces, of three kinds. Objects (a thing the villagers lost: taken by hand, it goes to the inventory and
// to the friend's camp once he has talked about it), inscriptions (a slab of the stone people: with LEER its line reads
// under the glyphs and it counts; without, only the glyphs show and it does not count) and echoes (a glyph stone that
// sleeps while its room is corrupt; awake, a touch shows 3.5 s of amber silhouettes of the past, no text). Every trace
// counts for the completion (B.4) once: a flag "rastro:<id>" in the save, so an old save loads with none found.
// Pure rules here; what each trace is lives in Resources/rastros.json, where it lies in the room data (RoomDef.rastros).
namespace Nucleo.Gameplay
{
    /// <summary>The three kinds of trace (B.1).</summary>
    public enum TrailKind
    {
        /// <summary>A lost object of the villagers.</summary>
        Object,
        /// <summary>A slab of the stone people with glyphs.</summary>
        Inscription,
        /// <summary>A glyph stone that shows silhouettes of the past.</summary>
        Echo,
    }

    /// <summary>One figure of an echo (B.2): a model in a pose, placed from the glyph stone.</summary>
    [Serializable]
    public sealed class TrailActorDef
    {
        /// <summary>"golem" (a giant of stone, the golem's model), "human" (a villager's body, <see cref="profile"/>),
        /// "child" (a human body at <see cref="TrailConfig.childScale"/>), "arm" (only the golem's reaching arm).</summary>
        public string model = "golem";
        /// <summary>Pose name: a golem pose of <see cref="TrailConfig.golemPoses"/>, or a villager pose ("stand",
        /// "crouch", "point", "lantern", "hold").</summary>
        public string pose = "stand";
        /// <summary>Human profile id in <see cref="TrailConfig.humans"/> (humans and children).</summary>
        public string profile = "";
        /// <summary>Metres from the stone: right (dx), up from its floor (dy), back (dz).</summary>
        public float dx, dy, dz;
        /// <summary>+1 faces right, -1 left.</summary>
        public float facing = 1f;
        /// <summary>Size factor over the model's own (1).</summary>
        public float scale = 1f;
        /// <summary>Roll about the view axis (degrees): 90 lays a giant on its back (B.3 #10, on the anvil).</summary>
        public float roll;
        /// <summary>The core: 1 lit, 0 out; a value between fades it during the echo (B.3 #14: a core going out).</summary>
        public float core = 1f, coreEnd = 1f;
        /// <summary>Held prop of a human, overriding the profile's ("lantern"; "" keeps it).</summary>
        public string prop = "";
    }

    /// <summary>A pose of the golem's body for an echo (the fields of StoneGiant.GiantPose that a still pose needs).</summary>
    [Serializable]
    public sealed class TrailPoseDef
    {
        /// <summary>Name the actors use.</summary>
        public string name = "";
        /// <summary>Body lean (degrees, negative forward) and drop (model units, negative down).</summary>
        public float lean = -8f, crouch;
        /// <summary>Hand targets (facing space, model units; feet at y -1.5).</summary>
        public float[] front = { 0.75f, -1f }, back = { 0.45f, -1.05f };
        /// <summary>Legs raised together (degrees) and the near leg's swing.</summary>
        public float legTuck, legSwing;
        /// <summary>Body turn towards the back (degrees).</summary>
        public float turn;
    }

    /// <summary>One trace (rastros.json).</summary>
    [Serializable]
    public sealed class TrailDef
    {
        /// <summary>Id, as in the room data ("1".."18").</summary>
        public string id = "";
        /// <summary>Zone letter and room id (documentation: the room data places it).</summary>
        public string zone = "", room = "";
        /// <summary>"object", "inscription" or "echo".</summary>
        public string kind = "";
        /// <summary>Objects: the key it gives (RASTRO_FAROL…): its look is "item:&lt;key&gt;" in campamento.json, its
        /// line "say.key.&lt;key&gt;", its inventory text "inv.item.&lt;key&gt;".</summary>
        public string key = "";
        /// <summary>Inscriptions: the signs of its row (GlyphArt indices) and the loc key of its line.</summary>
        public int[] glyphs = Array.Empty<int>();
        /// <summary>Inscriptions: loc key of the line under the glyphs ("rastro.3").</summary>
        public string text = "";
        /// <summary>Echoes: the figures.</summary>
        public TrailActorDef[] actors = Array.Empty<TrailActorDef>();
        /// <summary>Echoes: extra glowing stones on the floor of the echo (x from the stone), as in the prologue.</summary>
        public float[] stones = Array.Empty<float>();

        /// <summary>The kind as an enum (unknown: Object).</summary>
        public TrailKind Kind => kind switch { "inscription" => TrailKind.Inscription, "echo" => TrailKind.Echo, _ => TrailKind.Object };
    }

    /// <summary>How an echo plays (B.2).</summary>
    [Serializable]
    public sealed class TrailEchoDef
    {
        /// <summary>Seconds of the way in (the dither fills), held still, and the way out (it breaks into motes).</summary>
        public float fadeIn = 0.3f, hold = 2.6f, fadeOut = 0.6f;
        /// <summary>Share of pixels drawn while held (0.5: a checker).</summary>
        public float coverage = 0.5f;
        /// <summary>The silhouettes' ramp (flat amber) and their cores.</summary>
        public string[] ramp = { "d97a3e", "f5b45c", "f5b45c", "f2d27a" };
        /// <summary>Emission of the silhouettes (hex) and its strength.</summary>
        public string glow = "f5b45c";
        /// <summary>Emission strength of the silhouettes.</summary>
        public float glowK = 0.35f;
        /// <summary>The sound and its volume.</summary>
        public string sound = "glyph_wake";
        /// <summary>Volume of the sound.</summary>
        public float volume = 0.6f;
        /// <summary>Metres within which the awake stone's vein beats with the golem's core.</summary>
        public float wakeRadius = 4f;
        /// <summary>Motes the silhouettes break into on the way out.</summary>
        public int motes = 18;
        /// <summary>Breathing: amount (fraction of height) and period (s).</summary>
        public float breath = 0.012f, breathSeconds = 2.2f;
        /// <summary>The room's saturation during the echo (1: unchanged; B.2: 20 % less).</summary>
        public float saturation = 0.8f;
    }

    /// <summary>The objects' look in the world (B.1): a brief amber glint now and then, no fireflies.</summary>
    [Serializable]
    public sealed class TrailObjectDef
    {
        /// <summary>Seconds between glints and frames each glint lasts.</summary>
        public float glintEvery = 3.5f;
        /// <summary>Frames a glint lasts.</summary>
        public int glintFrames = 2;
        /// <summary>Prompt verb, sound and volume when taken.</summary>
        public string verb = "coger", sound = "altar_pickup";
        /// <summary>Volume of the pickup sound.</summary>
        public float volume = 0.5f;
        /// <summary>Seconds the line stays in the small message box.</summary>
        public float saySeconds = 3.5f;
        /// <summary>Depth of the object (z, in front of the play plane like the requests' pickups).</summary>
        public float z = -0.7f;
        /// <summary>Size in the rooms over its camp look (lying in the grass it has to read at the game's zoom).</summary>
        public float scale = 1.6f;
    }

    /// <summary>The slabs (B.1).</summary>
    [Serializable]
    public sealed class TrailSlabDef
    {
        /// <summary>Prompt verbs: the slab (read) and the glyph stone (touch).</summary>
        public string readVerb = "leer", touchVerb = "tocar";
        /// <summary>Seconds the slab's box stays (any interact closes it before).</summary>
        public float boxSeconds = 6f;
        /// <summary>The power that lets the giant read the glyphs.</summary>
        public string readKey = "LEER";
        /// <summary>Size of a slab (width, height, depth, metres) and of a glyph stone.</summary>
        public float[] slab = { 1.3f, 1.6f, 0.35f }, stone = { 0.9f, 1.15f, 0.6f };
        /// <summary>Depth of slabs and stones (room z: behind the play plane, as the friend's stones).</summary>
        public float z = 0.9f;
    }

    /// <summary>rastros.json: every trace and how they look and play.</summary>
    [Serializable]
    public sealed class TrailConfig
    {
        /// <summary>The traces.</summary>
        public TrailDef[] trails = Array.Empty<TrailDef>();
        /// <summary>Echo timing and look.</summary>
        public TrailEchoDef echo = new();
        /// <summary>Objects.</summary>
        public TrailObjectDef objects = new();
        /// <summary>Slabs and glyph stones.</summary>
        public TrailSlabDef slabs = new();
        /// <summary>Golem poses of the echoes.</summary>
        public TrailPoseDef[] golemPoses = Array.Empty<TrailPoseDef>();
        /// <summary>Human bodies of the echoes (the villagers' profile format).</summary>
        public HumanProfile[] humans = Array.Empty<HumanProfile>();
        /// <summary>A child's size over its profile's (a child profile is already small; 1 keeps it).</summary>
        public float childScale = 1f;

        /// <summary>Parses the JSON text (empty config on null/empty).</summary>
        public static TrailConfig FromJson(string json) =>
            string.IsNullOrEmpty(json) ? new TrailConfig() : JsonUtility.FromJson<TrailConfig>(json) ?? new TrailConfig();

        /// <summary>The trace with that id, or null.</summary>
        public TrailDef Find(string id) => Array.Find(trails ?? Array.Empty<TrailDef>(), t => t != null && t.id == id);

        /// <summary>The golem pose with that name, or null.</summary>
        public TrailPoseDef Pose(string name) => Array.Find(golemPoses ?? Array.Empty<TrailPoseDef>(), p => p != null && p.name == name);

        /// <summary>The human profile with that id, or null.</summary>
        public HumanProfile Human(string id) => Array.Find(humans ?? Array.Empty<HumanProfile>(), h => h != null && h.id == id);

        /// <summary>Problems: duplicate ids, unknown kinds, objects without key, inscriptions without glyphs or line,
        /// echoes without actors or with an unknown pose or profile (empty when valid).</summary>
        public List<string> Validate()
        {
            var errs = new List<string>();
            var seen = new HashSet<string>();
            foreach (var t in trails ?? Array.Empty<TrailDef>())
            {
                if (t == null || string.IsNullOrEmpty(t.id)) { errs.Add("a trace without id"); continue; }
                if (!seen.Add(t.id)) errs.Add($"trace {t.id} twice");
                if (t.kind is not ("object" or "inscription" or "echo")) errs.Add($"trace {t.id}: unknown kind '{t.kind}'");
                if (t.Kind == TrailKind.Object && string.IsNullOrEmpty(t.key)) errs.Add($"object {t.id} without key");
                if (t.Kind == TrailKind.Inscription && ((t.glyphs?.Length ?? 0) == 0 || string.IsNullOrEmpty(t.text))) errs.Add($"inscription {t.id} without glyphs or line");
                if (t.Kind == TrailKind.Echo)
                {
                    if ((t.actors?.Length ?? 0) == 0) errs.Add($"echo {t.id} without figures");
                    foreach (var a in t.actors ?? Array.Empty<TrailActorDef>())
                    {
                        if (a == null) continue;
                        if (a.model is "golem" or "arm" && Pose(a.pose) == null) errs.Add($"echo {t.id}: no golem pose '{a.pose}'");
                        if (a.model is "human" or "child" && Human(a.profile) == null) errs.Add($"echo {t.id}: no human '{a.profile}'");
                    }
                }
            }
            return errs;
        }
    }

    /// <summary>The rules of part B.</summary>
    public static class Trails
    {
        /// <summary>Prefix of the save flag of a counted trace ("rastro:3").</summary>
        public const string FlagPrefix = "rastro:";

        /// <summary>The save flag of trace <paramref name="id"/>.</summary>
        public static string Flag(string id) => FlagPrefix + id;

        /// <summary>True once trace <paramref name="id"/> counts (taken, read with LEER, or its echo seen).</summary>
        public static bool Found(GameState s, string id) => s != null && !string.IsNullOrEmpty(id) && s.Flag(Flag(id));

        /// <summary>Every trace placed in <paramref name="zones"/> (the room data), in world order, without repeats.</summary>
        public static List<(string room, TrailPlaceDef place)> Placed(IEnumerable<ZoneDef> zones)
        {
            var list = new List<(string, TrailPlaceDef)>();
            var seen = new HashSet<string>();
            if (zones == null) return list;
            foreach (var z in zones)
                foreach (var r in z?.rooms ?? Array.Empty<RoomDef>())
                    foreach (var p in r?.rastros ?? Array.Empty<TrailPlaceDef>())
                        if (p != null && !string.IsNullOrEmpty(p.id) && seen.Add(p.id)) list.Add((r.id, p));
            return list;
        }

        /// <summary>How many traces <paramref name="zones"/> hold (the completion's total of this category).</summary>
        public static int Total(IEnumerable<ZoneDef> zones) => Placed(zones).Count;

        /// <summary>How many of the traces in <paramref name="zones"/> count in <paramref name="s"/>.</summary>
        public static int FoundCount(GameState s, IEnumerable<ZoneDef> zones)
        {
            int n = 0;
            foreach (var (_, p) in Placed(zones)) if (Found(s, p.id)) n++;
            return n;
        }

        /// <summary>Found and total of one kind (the inventory's row of three).</summary>
        public static (int found, int total) Count(GameState s, IEnumerable<ZoneDef> zones, TrailConfig cfg, TrailKind kind)
        {
            int found = 0, total = 0;
            foreach (var (_, p) in Placed(zones))
            {
                var d = cfg?.Find(p.id);
                if (d == null || d.Kind != kind) continue;
                total++; if (Found(s, p.id)) found++;
            }
            return (found, total);
        }

        /// <summary>True when the giant can read the glyphs (an inscription counts only then).</summary>
        public static bool CanRead(GameState s, TrailConfig cfg) => s != null && s.Has(cfg?.slabs?.readKey ?? "LEER");

        /// <summary>An echo's stone is awake when its room has no corruption left (B.1: the planet only remembers
        /// when it is healthy; the map's rule of a clean room).</summary>
        public static bool EchoAwake(GameState s, RoomDef room) => room != null && s != null && !LivingWorld.Pending(room, s);

        /// <summary>An object is still in its place until it is taken.</summary>
        public static bool ObjectThere(GameState s, TrailDef d) => d != null && s != null && !Found(s, d.id) && !(string.IsNullOrEmpty(d.key) ? false : s.Has(d.key));

        /// <summary>The giant interacts with trace <paramref name="d"/>: an object is taken (its key given), a slab read,
        /// an echo seen. Returns true if it counted now for the first time. A slab read without LEER never counts; an
        /// echo seen again, or a slab read again, changes nothing.</summary>
        public static bool Record(GameState s, TrailDef d, TrailConfig cfg)
        {
            if (s == null || d == null || string.IsNullOrEmpty(d.id)) return false;
            if (d.Kind == TrailKind.Object && !string.IsNullOrEmpty(d.key)) s.Give(d.key);
            if (d.Kind == TrailKind.Inscription && !CanRead(s, cfg)) return false;
            if (Found(s, d.id)) return false;
            s.SetFlag(Flag(d.id));
            return true;
        }
    }
}
