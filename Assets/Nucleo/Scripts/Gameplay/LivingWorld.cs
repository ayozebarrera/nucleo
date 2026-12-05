using System;
using System.Collections.Generic;
using UnityEngine;

// Purifying shows in the world (design/narrativa/mundo-vivo.md, part A): every room is corrupt, clean or alive; a clean
// room grows in stages with the golem's rests; a zone is cured by its boss (or, without one, when all its rooms are
// clean). Pure rules over GameState and the room grids; data in Assets/Nucleo/Data/Resources/mundo-vivo.json. The
// view (World/RoomRevival.cs, ZoneGame) only reads what these rules say.
namespace Nucleo.Gameplay
{
    /// <summary>How a room looks (mundo-vivo.md A.1).</summary>
    public enum RoomLifeState
    {
        /// <summary>Corruption still pending in it (the map's rule, <see cref="MapRooms"/>): grey, still, no fauna.</summary>
        Corrupt,
        /// <summary>All its corruption cured, or none to begin with: grows in stages (A.2).</summary>
        Clean,
        /// <summary>Clean and its zone cured: the last stage plus the zone's light, fog, music and fauna.</summary>
        Alive,
    }

    /// <summary>One room's record in the save (A.4): the rests counter when it was found clean, and the last level seen
    /// (0-2 stages, 3 = alive; -1 = never seen clean: the next look at it is a reveal).</summary>
    [Serializable]
    public sealed class LivingRoomMark
    {
        /// <summary>Room id.</summary>
        public string room = "";
        /// <summary><see cref="GameState.rests"/> when it was cleaned (or first seen clean).</summary>
        public int since;
        /// <summary>Last level shown (0-3), -1: not shown clean yet.</summary>
        public int seen = -1;
    }

    /// <summary>A density factor on one layer slot of the biome (design/arte/capas-de-vida.md).</summary>
    [Serializable]
    public sealed class LivingSlotScale
    {
        /// <summary>Slot id ("air.fireflies").</summary>
        public string slot = "";
        /// <summary>Factor on the biome's density.</summary>
        public float k = 1f;
    }

    /// <summary>One growth stage of a clean room (A.2).</summary>
    [Serializable]
    public sealed class LivingStageDef
    {
        /// <summary>Name, for logs ("recien", "brota", "crecida").</summary>
        public string name = "";
        /// <summary>Rests since the room was cleaned from which this stage shows.</summary>
        public int rests;
        /// <summary>Density factors of this stage.</summary>
        public LivingSlotScale[] slots = Array.Empty<LivingSlotScale>();
        /// <summary>Sprouts where corruption was cured: count per cured blockage (0 = none) and their height factor.</summary>
        public int sprouts;
        /// <summary>Height factor of the sprouts.</summary>
        public float sproutScale = 1f;
    }

    /// <summary>What cures a zone and what changes with it (A.3).</summary>
    [Serializable]
    public sealed class LivingZoneDef
    {
        /// <summary>Zone letter (ZoneDef.zone).</summary>
        public string zone = "";
        /// <summary>"flag" (a world flag or key: the boss), "allRooms" (every room clean sets <see cref="flag"/>, kept
        /// for good) or "never" (El Pozo: only the ending would cure it, and the ending does not change the world).</summary>
        public string cure = "flag";
        /// <summary>For "flag": the boss flag ("B10:boss") and/or a key; for "allRooms": the flag it sets ("zona:S:curada").</summary>
        public string flag = "", key = "";
        /// <summary>Rooms that never come alive nor change light (N3 stays grey for the choice).</summary>
        public string[] never = Array.Empty<string>();
        /// <summary>Extra density factors of its corrupt rooms (closed flowers where the accents are flowers).</summary>
        public LivingSlotScale[] corrupt = Array.Empty<LivingSlotScale>();
        /// <summary>Extra density factors of its alive rooms (on top of the last stage and the shared ones).</summary>
        public LivingSlotScale[] slots = Array.Empty<LivingSlotScale>();
        /// <summary>Chalk colour of its band on the friend's map (hex; empty: no band), mundo-vivo.md C.2.</summary>
        public string chalk = "";
        /// <summary>The living flowers of its clean rooms (A.3 "Sala limpia"): their models (empty: the shared
        /// <see cref="LivingFlowersDef.models"/>), their colour ramp (empty: the shared one) and a factor on how many
        /// (0: none, e.g. the Núcleo).</summary>
        public string[] flowerModels = Array.Empty<string>();
        /// <summary>Colour ramp of its flowers (shadow, mid, light, high); empty: the shared one.</summary>
        public string[] flowerRamp = Array.Empty<string>();
        /// <summary>Factor on the number of flowers.</summary>
        public float flowerK = 1f;
        /// <summary>Colour of its zone wave (hex; empty: its chalk colour, else a warm white).</summary>
        public string waveColor = "";
        /// <summary>What its cure changes in the camp's room (A.5).</summary>
        public LivingEchoDef g1Echo = new();
    }

    /// <summary>What a cured zone changes in the camp's room (mundo-vivo.md A.5, "Eco en G1"). Kinds: "leaves" (motes
    /// falling slowly over <see cref="height"/> m), "rise" (motes rising <see cref="height"/> m: spores, the fire's
    /// sparks), "drops" (the room's ceiling drops take <see cref="color"/>), "loop" (a quiet sound loop while there),
    /// "sway" (the camp's lanterns swing in a draught), "" (nothing: the zone has no echo or it lives elsewhere).</summary>
    [Serializable]
    public sealed class LivingEchoDef
    {
        /// <summary>Kind (see the class).</summary>
        public string kind = "";
        /// <summary>Colour (hex) of the motes or drops.</summary>
        public string color = "";
        /// <summary>Glow of the motes or drops (light shader intensity).</summary>
        public float glow = 1f;
        /// <summary>How many motes at once.</summary>
        public int count = 6;
        /// <summary>Where (room cells, x and height from the floor of the grid; "fire" in <see cref="at"/>: over the
        /// camp's fire) and the spread (m) around it.</summary>
        public float x, y, spread = 3f;
        /// <summary>"" (x, y) or "fire" (the camp fire's light).</summary>
        public string at = "";
        /// <summary>Size of a mote (m) and the height it falls or rises over (m).</summary>
        public float size = 0.12f, height = 6f;
        /// <summary>For "loop": the sound and its volume; for "sway": the swing in degrees and its period (s).</summary>
        public string sound = "";
        /// <summary>Volume of the loop.</summary>
        public float volume = 0.15f;
        /// <summary>For "sway": swing in degrees and its period (s).</summary>
        public float swing = 6f, period = 3.2f;
    }

    /// <summary>The deer of the cured Bosque (mundo-vivo.md A.3, fauna): flat, still silhouettes in the Lejos band that
    /// lift their heads (an echo of the Guardian doe). One in every <see cref="everyNth"/> alive rooms of the zone.
    /// The two frames are pixel art in the data ('#' filled, '.' empty), drawn as one alpha-clipped quad.</summary>
    [Serializable]
    public sealed class LivingDeerDef
    {
        /// <summary>Zone whose alive rooms get them.</summary>
        public string zone = "B";
        /// <summary>One deer in every n alive rooms of the zone (by the room's place in the zone's list).</summary>
        public int everyNth = 2;
        /// <summary>Height of the silhouette, m, and its colour (hex; the composite snaps it to the band's family).</summary>
        public float height = 2.4f;
        /// <summary>Its colour.</summary>
        public string color = "16241f";
        /// <summary>The head lifts when the golem is this close in x (m), and on its own every few seconds.</summary>
        public float liftRange = 10f, liftEvery = 7f, liftHold = 2.5f;
        /// <summary>Frames: grazing (head down) and head up, rows top to bottom, all the same width.</summary>
        public string[] grazing = Array.Empty<string>(), headUp = Array.Empty<string>();

        /// <summary>True if the room at <paramref name="index"/> in zone <paramref name="zone"/>'s list gets a deer.</summary>
        public bool InRoom(string zone, int index) => zone == this.zone && index >= 0 && everyNth > 0 && index % everyNth == 0;
    }

    /// <summary>Flowers that stay in a clean room and grow with it (mundo-vivo-2: the change has to read at the game's
    /// zoom, not only during the live bloom). Count per 10 m of room width by level (corrupt, stage 0, 1, 2, alive).</summary>
    [Serializable]
    public sealed class LivingFlowersDef
    {
        /// <summary>Models (flower cards drawn with the game's flower material).</summary>
        public string[] models = { "Flower_3_Group", "Flower_4_Group" };
        /// <summary>Count per 10 m of room width: [corrupt, stage 0, stage 1, stage 2, alive].</summary>
        public float[] per10m = { 0f, 1.5f, 2.5f, 3.5f, 4.5f };
        /// <summary>Height range, m.</summary>
        public float minH = 0.5f, maxH = 0.85f;
        /// <summary>Colour ramp (shadow, mid, light, high) and the glow of its light tone (they read in the dark zones).</summary>
        public string[] ramp = { "5a3d2b", "e8775a", "f2a65a", "f7d98a" };
        /// <summary>Glow of the light tone.</summary>
        public float glow = 0.35f;
        /// <summary>Minimum gap between two flowers, in cells (no stacked clones).</summary>
        public int spacing = 3;

        /// <summary>Flowers per 10 m at <paramref name="level"/> (-1 corrupt .. 3 alive).</summary>
        public float Per10m(int level) => per10m == null || per10m.Length == 0 ? 0f : per10m[Mathf.Clamp(level + 1, 0, per10m.Length - 1)];
    }

    /// <summary>The water that clears (mundo-vivo.md A.2/A.3): in the rooms listed, the deep water of a corrupt room is
    /// murky (more shade, a muddy tint, dim caustics) and clears when the room is clean (caustics x1.5) over
    /// <see cref="seconds"/> in the live bloom.</summary>
    [Serializable]
    public sealed class LivingWaterDef
    {
        /// <summary>Where: zone letters ("L") or room ids ("R5").</summary>
        public string[] where = Array.Empty<string>();
        /// <summary>Factor on the biome's water shade when murky and when clear.</summary>
        public float murkyShade = 1.8f, clearShade = 0.8f;
        /// <summary>Factor on the caustics' glow when murky and when clear (A.3: x1.5).</summary>
        public float murkyCaustics = 0.3f, clearCaustics = 1.5f;
        /// <summary>Muddy tint of murky water (hex) and how far the water colour goes to it.</summary>
        public string murkyTint = "4f5a3a";
        /// <summary>How far the water colour goes to the muddy tint.</summary>
        public float murkyTintK = 0.5f;
        /// <summary>Seconds to clear in the live bloom (A.2: 4).</summary>
        public float seconds = 4f;

        /// <summary>True if room <paramref name="room"/> of zone <paramref name="zone"/> has water that clears.</summary>
        public bool Applies(string zone, string room) =>
            where != null && (Array.IndexOf(where, zone) >= 0 || Array.IndexOf(where, room) >= 0);
    }

    /// <summary>A factor on the zone light by room state (mundo-vivo-2: the light tells a clean room from a corrupt one).
    /// Multiplies the warm-light share, the shafts and the rim; exposure is never touched (La Grieta stays dark).</summary>
    [Serializable]
    public sealed class LivingLightScale
    {
        /// <summary>Factors on colorK, shaftStrength and rimK.</summary>
        public float colorK = 1f, shaftStrength = 1f, rimK = 1f;
        /// <summary>True if it changes nothing.</summary>
        public bool Identity => Mathf.Approximately(colorK, 1f) && Mathf.Approximately(shaftStrength, 1f) && Mathf.Approximately(rimK, 1f);
    }

    /// <summary>The light factors per state: corrupt rooms keep today's light; clean and alive rooms warm up.</summary>
    [Serializable]
    public sealed class LivingStateLightDef
    {
        /// <summary>Per state.</summary>
        public LivingLightScale corrupt = new(), clean = new(), alive = new();
        /// <summary>Seconds to blend when the state changes in play (the live bloom).</summary>
        public float blend = 3f;

        /// <summary>The factors of <paramref name="st"/>.</summary>
        public LivingLightScale For(RoomLifeState st) => st == RoomLifeState.Alive ? alive : st == RoomLifeState.Clean ? clean : corrupt;
    }

    /// <summary>The live moment a room is cleaned (A.2, first table): timings and speeds.</summary>
    [Serializable]
    public sealed class LivingBloomDef
    {
        /// <summary>Wait after the last cure before the wave starts (the root's own contraction), s.</summary>
        public float delay = 0.8f;
        /// <summary>Speed of the wave that wakes the room, m/s.</summary>
        public float speed = 6f;
        /// <summary>Time a flower takes to open, s.</summary>
        public float flowerOpen = 0.4f;
        /// <summary>Flowers that open with the wave, per 10 m of room width.</summary>
        public float flowersPer10m = 3f;
        /// <summary>When the fireflies come in (s after the last cure) and their fade, s.</summary>
        public float firefliesAt = 1.5f, firefliesFade = 3f;
        /// <summary>Fireflies of the live bloom, per 10 m of room width.</summary>
        public float firefliesPer10m = 6f;
        /// <summary>Sound of the bloom, when (s after the last cure) and how loud.</summary>
        public string sound = "room_bloom";
        /// <summary>When the sound plays (s).</summary>
        public float soundAt = 2f;
        /// <summary>Its volume.</summary>
        public float volume = 0.35f;
    }

    /// <summary>The live moment a zone is cured (A.2, last table).</summary>
    [Serializable]
    public sealed class LivingZoneWaveDef
    {
        /// <summary>Wait after the boss's own cleansing wave, s.</summary>
        public float delay = 2f;
        /// <summary>Speed of the wave along the ground (m/s) and (legacy, the old ring) its width in game pixels; its look
        /// is fx-materiales.json healWave.</summary>
        public float speed = 12f, width = 2f;
        /// <summary>Music cross-fade to the living theme, s; the light blends over the same time.</summary>
        public float musicFade = 4f;
        /// <summary>When the boss's room comes alive (s after the boss is cured).</summary>
        public float aliveAt = 3f;
        /// <summary>Sound of the zone's cure and its volume.</summary>
        public string sound = "zone_heal";
        /// <summary>Its volume.</summary>
        public float volume = 0.45f;
        /// <summary>Legacy: glow of the old ring (unused since the wave runs along the ground, audit row 6).</summary>
        public float ringGlow = 1.2f;
    }

    /// <summary>mundo-vivo.json.</summary>
    [Serializable]
    public sealed class LivingWorldConfig
    {
        /// <summary>Seconds of the soft reveal when a room shows a higher level than last seen (0: none).</summary>
        public float revealSeconds = 2f;
        /// <summary>Density factors of a corrupt room.</summary>
        public LivingSlotScale[] corrupt = Array.Empty<LivingSlotScale>();
        /// <summary>The growth stages of a clean room, in order (rests ascending).</summary>
        public LivingStageDef[] stages = Array.Empty<LivingStageDef>();
        /// <summary>Density factors every alive room adds on top of the last stage.</summary>
        public LivingSlotScale[] alive = Array.Empty<LivingSlotScale>();
        /// <summary>The live bloom of a room.</summary>
        public LivingBloomDef bloom = new();
        /// <summary>The live cure of a zone.</summary>
        public LivingZoneWaveDef zoneWave = new();
        /// <summary>An old save's clean rooms load this many rests back (A.4: they load grown, stage 2).</summary>
        public int legacyRestsBack = 3;
        /// <summary>Enemies coming back in alive rooms (mundo-vivo.md, developer's decision 3 of 2026-12-05): "always" (every
        /// enemy, as in corrupt and clean rooms) or "half" (the enemies of even index in the room's build order come back:
        /// half, rounded up). Bosses are not enemies of the grid: they follow their own flags as always.</summary>
        public string aliveRespawn = "half";
        /// <summary>Enemy kinds (grid characters) that always come back, even with "half": the sentinels that keep the
        /// village gates (R1, R6) stay on guard as today.</summary>
        public string aliveRespawnKeep = "d";
        /// <summary>Keep the ambient critters (vida.json) in corrupt rooms (the fauna branch's look); false would empty them.</summary>
        public bool corruptCritters = true;
        /// <summary>The flowers that stay in clean rooms.</summary>
        public LivingFlowersDef flowers = new();
        /// <summary>The water that clears.</summary>
        public LivingWaterDef water = new();
        /// <summary>The deer of the cured Bosque.</summary>
        public LivingDeerDef deer = new();
        /// <summary>The camp's room, where the cured zones echo (A.5).</summary>
        public string echoRoom = "G1";
        /// <summary>The light by room state.</summary>
        public LivingStateLightDef stateLight = new();
        /// <summary>Colour ramp of the sprouts (young growth: shadow, mid, light, high) and their faint glow.</summary>
        public string[] sproutRamp = { "2b6b35", "5ea83f", "8ac74b", "b7df72" };
        /// <summary>Glow of the sprouts' light tone.</summary>
        public float sproutGlow = 0.25f;
        /// <summary>Per zone.</summary>
        public LivingZoneDef[] zones = Array.Empty<LivingZoneDef>();

        /// <summary>The entry of zone <paramref name="zone"/>, or null.</summary>
        public LivingZoneDef Zone(string zone) => Array.Find(zones ?? Array.Empty<LivingZoneDef>(), z => z != null && z.zone == zone);

        /// <summary>Parses the JSON text (defaults on null/empty).</summary>
        public static LivingWorldConfig FromJson(string json)
        {
            var c = new LivingWorldConfig();
            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, c);
            c.corrupt ??= Array.Empty<LivingSlotScale>(); c.stages ??= Array.Empty<LivingStageDef>();
            c.alive ??= Array.Empty<LivingSlotScale>(); c.zones ??= Array.Empty<LivingZoneDef>();
            c.bloom ??= new LivingBloomDef(); c.zoneWave ??= new LivingZoneWaveDef();
            c.flowers ??= new LivingFlowersDef(); c.stateLight ??= new LivingStateLightDef(); c.water ??= new LivingWaterDef(); c.deer ??= new LivingDeerDef();
            return c;
        }

        /// <summary>Problems in the data. Empty = valid.</summary>
        public List<string> Validate()
        {
            var e = new List<string>();
            if (stages.Length == 0) e.Add("no stages");
            for (int i = 1; i < stages.Length; i++) if (stages[i].rests <= stages[i - 1].rests) e.Add($"stage {i}: rests must grow");
            if (stages.Length > 0 && stages[0].rests != 0) e.Add("stage 0 must start at 0 rests");
            foreach (var z in zones)
                if (z.cure != "flag" && z.cure != "allRooms" && z.cure != "never") e.Add($"zone {z.zone}: unknown cure '{z.cure}'");
                else if (z.cure != "never" && string.IsNullOrEmpty(z.flag) && string.IsNullOrEmpty(z.key)) e.Add($"zone {z.zone}: no flag or key");
            if (flowers.per10m == null || flowers.per10m.Length != 5) e.Add("flowers.per10m: five values (corrupt, stage 0, 1, 2, alive)");
            if (flowers.ramp == null || flowers.ramp.Length != 4) e.Add("flowers.ramp: four colours");
            foreach (var z in zones) if (z.flowerRamp != null && z.flowerRamp.Length != 0 && z.flowerRamp.Length != 4) e.Add($"zone {z.zone}: flowerRamp needs four colours");
            if (deer.grazing.Length > 0 && (deer.headUp.Length != deer.grazing.Length || Array.Exists(deer.headUp, r => r.Length != deer.grazing[0].Length) || Array.Exists(deer.grazing, r => r.Length != deer.grazing[0].Length)))
                e.Add("deer: both frames need the same rows and width");
            if (aliveRespawn != "always" && aliveRespawn != "half") e.Add($"aliveRespawn: unknown '{aliveRespawn}' (always, half)");
            return e;
        }
    }

    /// <summary>The rules of part A (mundo-vivo.md): room state, stage, zone cure, the save's records and their migration.</summary>
    public static class LivingWorld
    {
        /// <summary>Version of the records in <see cref="GameState"/>; a save below it is migrated on load.</summary>
        public const int Version = 1;
        /// <summary>Level of an alive room (stages are 0..stages-1).</summary>
        public const int AliveLevel = 3;

        /// <summary>True if the room has corruption pending (the map's rule: what is pending wins).</summary>
        public static bool Pending(RoomDef room, GameState s) => MapRooms.Corruption(room, s).Exists(t => !t.cleared);

        /// <summary>True if <paramref name="room"/> never changes with its zone (N3).</summary>
        public static bool Never(LivingZoneDef z, string room) => z != null && z.never != null && Array.IndexOf(z.never, room) >= 0;

        /// <summary>True if zone <paramref name="zone"/> is cured (A.3). El Pozo ("never") never is.</summary>
        public static bool ZoneCured(string zone, GameState s, LivingWorldConfig cfg)
        {
            var z = cfg?.Zone(zone);
            if (z == null || z.cure == "never") return false;
            return (!string.IsNullOrEmpty(z.flag) && s.Flag(z.flag)) || (!string.IsNullOrEmpty(z.key) && s.Has(z.key));
        }

        /// <summary>True if the zone's cure applies to <paramref name="room"/>: its zone is cured and the room is not one
        /// that never changes. Light and music follow this, even in a room still corrupt (A.1).</summary>
        public static bool CuredHere(ZoneDef zone, string room, GameState s, LivingWorldConfig cfg) =>
            zone != null && ZoneCured(zone.zone, s, cfg) && !Never(cfg.Zone(zone.zone), room);

        /// <summary>A room's state (A.1): pending corruption wins; clean in a cured zone (and not a "never" room) is alive.</summary>
        public static RoomLifeState State(RoomDef room, ZoneDef zone, GameState s, LivingWorldConfig cfg)
        {
            if (Pending(room, s)) return RoomLifeState.Corrupt;
            return CuredHere(zone, room.id, s, cfg) ? RoomLifeState.Alive : RoomLifeState.Clean;
        }

        /// <summary>Sets the flag of every "allRooms" zone whose rooms are all clean and visited (never removed). Returns the zones
        /// newly cured.</summary>
        public static List<string> UpdateZoneFlags(IEnumerable<ZoneDef> zones, GameState s, LivingWorldConfig cfg)
        {
            var cured = new List<string>();
            foreach (var zd in zones)
            {
                var z = cfg.Zone(zd.zone);
                if (z == null || z.cure != "allRooms" || string.IsNullOrEmpty(z.flag) || s.Flag(z.flag)) continue;
                bool all = zd.rooms != null && zd.rooms.Length > 0;
                // clean AND been in: the Sima has no corruption at all, and was cured at the start of a new game (mundo-vivo-2)
                if (all) foreach (var r in zd.rooms) if (Pending(r, s) || !s.visited.Contains(r.id)) { all = false; break; }
                if (all) { s.SetFlag(z.flag); cured.Add(zd.zone); }
            }
            return cured;
        }

        /// <summary>The record of room <paramref name="room"/>, or null.</summary>
        public static LivingRoomMark Mark(GameState s, string room) => s.roomLife?.Find(m => m.room == room);

        static LivingRoomMark AddMark(GameState s, string room, int since, int seen)
        {
            s.roomLife ??= new List<LivingRoomMark>();
            var m = new LivingRoomMark { room = room, since = since, seen = seen };
            s.roomLife.Add(m);
            return m;
        }

        /// <summary>The stage (0..stages-1) a clean room with record <paramref name="m"/> has reached at the current rests.</summary>
        public static int Stage(GameState s, LivingRoomMark m, LivingWorldConfig cfg)
        {
            if (m == null || cfg.stages.Length == 0) return 0;
            int d = s.rests - m.since, stage = 0;
            for (int i = 0; i < cfg.stages.Length; i++) if (d >= cfg.stages[i].rests) stage = i;
            return stage;
        }

        /// <summary>Level shown for a state and stage: -1 corrupt, the stage when clean, <see cref="AliveLevel"/> alive
        /// (alive is always drawn on the last stage, A.2).</summary>
        public static int Level(RoomLifeState st, int stage) => st == RoomLifeState.Corrupt ? -1 : st == RoomLifeState.Alive ? AliveLevel : stage;

        /// <summary>What a room shows on entering it.</summary>
        public readonly struct Look
        {
            /// <summary>State.</summary>
            public readonly RoomLifeState State;
            /// <summary>Growth stage (0 when corrupt).</summary>
            public readonly int Stage;
            /// <summary>Level (-1, 0-2, 3).</summary>
            public readonly int Level;
            /// <summary>The level is higher than the last one seen: the new things come in with the soft reveal.</summary>
            public readonly bool Reveal;
            /// <summary>Makes a look.</summary>
            public Look(RoomLifeState state, int stage, int level, bool reveal) { State = state; Stage = stage; Level = level; Reveal = reveal; }
            /// <summary>For logs.</summary>
            public override string ToString() => $"{State} stage={Stage} level={Level}{(Reveal ? " reveal" : "")}";
        }

        /// <summary>The golem enters <paramref name="room"/> (call before marking it visited): works out what it shows and
        /// records it as seen. A clean room without a record gets one now (a room with no corruption counts from its
        /// first visit, A.4); a room seen before without one is revealed.</summary>
        public static Look Enter(RoomDef room, ZoneDef zone, GameState s, LivingWorldConfig cfg)
        {
            var st = State(room, zone, s, cfg);
            if (st == RoomLifeState.Corrupt) return new Look(st, 0, -1, false);
            var m = Mark(s, room.id);
            bool visitedBefore = s.visited.Contains(room.id);
            if (m == null) m = AddMark(s, room.id, s.rests, -1);
            int stage = Stage(s, m, cfg), level = Level(st, stage);
            if (m.seen < 0 && !visitedBefore) m.seen = level; // first time here: it was always like this
            bool reveal = level > m.seen;
            m.seen = Math.Max(m.seen, level);
            return new Look(st, stage, level, reveal);
        }

        /// <summary>The golem has just cured the last corruption of <paramref name="room"/> in play: its growth starts
        /// now, at stage 0, seen (the live bloom is its reveal). No effect if it already has a record.</summary>
        public static LivingRoomMark CleanedLive(GameState s, string room)
        {
            var m = Mark(s, room);
            if (m != null) { m.seen = Math.Max(m.seen, 0); return m; }
            return AddMark(s, room, s.rests, 0);
        }

        /// <summary>One rest at an altar (the game's "day", A.2).</summary>
        public static void Rest(GameState s) => s.rests++;

        /// <summary>Brings a save of before part A (no records) to them (A.4): every visited room that is clean now
        /// loads grown (<see cref="LivingWorldConfig.legacyRestsBack"/> rests back) and seen at its level (no reveal);
        /// "allRooms" zones whose rooms are all clean get their flag. Returns true if the save was migrated.</summary>
        public static bool Migrate(GameState s, IEnumerable<ZoneDef> zones, LivingWorldConfig cfg)
        {
            if (s == null || s.lifeVersion >= Version) return false;
            s.roomLife ??= new List<LivingRoomMark>();
            UpdateZoneFlags(zones, s, cfg);
            foreach (var zd in zones)
            {
                if (zd?.rooms == null) continue;
                foreach (var r in zd.rooms)
                {
                    if (!s.visited.Contains(r.id) || Mark(s, r.id) != null) continue;
                    var st = State(r, zd, s, cfg);
                    if (st == RoomLifeState.Corrupt) continue;
                    var m = AddMark(s, r.id, s.rests - cfg.legacyRestsBack, -1);
                    m.seen = Level(st, Stage(s, m, cfg));
                }
            }
            s.lifeVersion = Version;
            return true;
        }

        /// <summary>The density factor of every slot that changes for a room at <paramref name="level"/> (-1 corrupt, 0-2
        /// stages, 3 alive) in zone <paramref name="zone"/>. Slots not listed keep the biome's density (factor 1).</summary>
        public static Dictionary<string, float> Scales(int level, string zone, LivingWorldConfig cfg)
        {
            var d = new Dictionary<string, float>();
            void Mul(LivingSlotScale[] list) { if (list != null) foreach (var x in list) d[x.slot] = (d.TryGetValue(x.slot, out var k) ? k : 1f) * x.k; }
            if (level < 0) { Mul(cfg.corrupt); Mul(cfg.Zone(zone)?.corrupt); return d; }
            if (cfg.stages.Length > 0) Mul(cfg.stages[Mathf.Clamp(level, 0, cfg.stages.Length - 1)].slots);
            if (level >= AliveLevel) { Mul(cfg.alive); Mul(cfg.Zone(zone)?.slots); }
            return d;
        }

        /// <summary>Grid characters of the small enemies (RoomView.BuildEntities builds them in this order of kinds).</summary>
        public const string EnemyKinds = "eobqgjzuyWsxd";

        /// <summary>True if <paramref name="kind"/> is a small enemy that takes part in the "half" rule (not one of
        /// <see cref="LivingWorldConfig.aliveRespawnKeep"/>).</summary>
        public static bool CountsForRespawn(char kind, LivingWorldConfig cfg) =>
            EnemyKinds.IndexOf(kind) >= 0 && (cfg?.aliveRespawnKeep ?? "").IndexOf(kind) < 0;

        /// <summary>Whether the enemy of kind <paramref name="kind"/> comes back when a room in state <paramref name="st"/>
        /// is built (decision 3 of 2026-12-05). <paramref name="index"/> is its place among the room's enemies that take
        /// part in the rule (<see cref="CountsForRespawn"/>), in build order: with "half", in an alive room only the even
        /// ones come back (0, 2, 4...: half, rounded up, the same ones every time). Corrupt and clean rooms keep them all.</summary>
        public static bool EnemyReturns(RoomLifeState st, char kind, int index, LivingWorldConfig cfg)
        {
            if (st != RoomLifeState.Alive || cfg == null || cfg.aliveRespawn != "half") return true;
            if (!CountsForRespawn(kind, cfg)) return true;
            return index % 2 == 0;
        }

        /// <summary>How clear the water of a room in state <paramref name="st"/> is: 0 murky (corrupt), 1 clear; always 1
        /// where the water does not clear (<see cref="LivingWaterDef.Applies"/>).</summary>
        public static float WaterClarity(RoomLifeState st, string zone, string room, LivingWorldConfig cfg) =>
            cfg?.water == null || !cfg.water.Applies(zone, room) ? 1f : st == RoomLifeState.Corrupt ? 0f : 1f;

        /// <summary>The echoes the camp's room shows (A.5): one per cured zone that has one, in the zones' order.</summary>
        public static List<(string zone, LivingEchoDef echo)> Echoes(GameState s, LivingWorldConfig cfg)
        {
            var list = new List<(string, LivingEchoDef)>();
            if (cfg?.zones == null) return list;
            foreach (var z in cfg.zones)
                if (z?.g1Echo != null && !string.IsNullOrEmpty(z.g1Echo.kind) && ZoneCured(z.zone, s, cfg)) list.Add((z.zone, z.g1Echo));
            return list;
        }

        /// <summary>The stage definition drawn for <paramref name="level"/> (null when corrupt).</summary>
        public static LivingStageDef StageDef(int level, LivingWorldConfig cfg) =>
            level < 0 || cfg.stages.Length == 0 ? null : cfg.stages[Mathf.Clamp(level, 0, cfg.stages.Length - 1)];

        /// <summary>The cured corruption of <paramref name="room"/> that leaves sprouts: the cell of each cured blockage
        /// (from its id "G1:c:37,4"); the boss and plug sources have no cell.</summary>
        public static List<Vector2Int> CuredCells(RoomDef room, GameState s)
        {
            var list = new List<Vector2Int>();
            foreach (var (id, cleared) in MapRooms.Corruption(room, s))
            {
                if (!cleared) continue;
                var parts = id.Split(':');
                if (parts.Length != 3) continue;
                var xy = parts[2].Split(',');
                if (xy.Length == 2 && int.TryParse(xy[0], out int x) && int.TryParse(xy[1], out int y)) list.Add(new Vector2Int(x, y));
            }
            return list;
        }
    }
}
