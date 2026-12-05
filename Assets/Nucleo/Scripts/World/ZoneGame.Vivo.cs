using System.Collections;
using System.Globalization;
using Nucleo.Gameplay;
using UnityEngine;

namespace Nucleo.World
{
    // Purifying shows in the world (design/narrativa/mundo-vivo.md, part A): the glue between the rules (LivingWorld),
    // the room build (RoomKit.look, RoomRevival), the zone light (ZoneLightDriver.CuredK) and the music. QA:
    // -nucleoRests <n> (the rests counter), -nucleoLifeSeen <n> (rooms forced clean by -nucleoPurified were last seen at
    // level n: -1 shows the reveal; default: their level, no reveal), -nucleoLifeAge <n> (they were cleaned n rests ago),
    // -nucleoBloomAt <s> (cure the current room's corruption at s, to watch the live bloom), -nucleoZoneCureAt <s> (set
    // the zone's cure flag at s, to watch the zone wave).
    public sealed partial class ZoneGame
    {
        LivingWorldConfig livingCfg;
        /// <summary>The rules' data (mundo-vivo.json).</summary>
        public LivingWorldConfig LivingCfg => livingCfg ??= LivingWorldConfig.FromJson(Resources.Load<TextAsset>("mundo-vivo")?.text);

        LivingWorld.Look roomLook;
        int livingFlagCount = -1, livingVisitCount = -1;
        bool zoneCuredHere;
        float curedLightK, curedLightTarget, curedLightSpeed;
        float bloomAt = -1f, zoneCureAt = -1f;
        Vector3 stateLight = Vector3.one, stateLightTarget = Vector3.one; float stateLightSpeed = 1f;

        static Vector3 V(LivingLightScale k) => k == null ? Vector3.one : new Vector3(k.colorK, k.shaftStrength, k.rimK);
        /// <summary>The zone light's factors for the room's state (ZoneLightDriver.StateScale).</summary>
        Vector3 LivingStateLight() => stateLight;

        /// <summary>A save just loaded (or made): its records brought up to date (A.4, old saves load grown).</summary>
        void LivingLoaded()
        {
            if (LivingWorld.Migrate(state, zones, LivingCfg)) Debug.Log($"[Vivo] old save migrated: {state.roomLife.Count} clean rooms loaded grown");
            livingFlagCount = -1;
            CampStages();
        }

        /// <summary>QA arguments, after -nucleoPurified / -nucleoFlags have been applied.</summary>
        void LivingArgs(System.Collections.Generic.IEnumerable<string> purifiedRooms)
        {
            if (int.TryParse(ArgValue("-nucleoRests", ""), out int rests)) state.rests = Mathf.Max(0, rests);
            bool seenArg = int.TryParse(ArgValue("-nucleoLifeSeen", ""), out int seen);
            int.TryParse(ArgValue("-nucleoLifeAge", "0"), out int age);
            foreach (var id in purifiedRooms)
            {
                state.roomLife.RemoveAll(m => m.room == id);
                state.roomLife.Add(new LivingRoomMark { room = id, since = state.rests - Mathf.Max(0, age), seen = seenArg ? seen : 99 });
            }
            LivingWorld.UpdateZoneFlags(zones, state, LivingCfg);
            bloomAt = float.Parse(ArgValue("-nucleoBloomAt", "-1"), CultureInfo.InvariantCulture);
            zoneCureAt = float.Parse(ArgValue("-nucleoZoneCureAt", "-1"), CultureInfo.InvariantCulture);
        }

        /// <summary>Before a room is built: its life state goes on the kit (densities, fauna) and is recorded as seen.</summary>
        void LivingBeforeBuild(RoomDef def, bool storySet)
        {
            var cfg = LivingCfg;
            if (!storySet && def.id == "G1") CampStages(); // mundo-vivo.md C.5: checked on entering G1 and on loading
            roomLook = storySet ? new LivingWorld.Look(RoomLifeState.Clean, 0, 0, false) : LivingWorld.Enter(def, zone, state, cfg);
            kit.look = new RoomLook { Look = roomLook, Scales = LivingWorld.Scales(roomLook.Level, zone.zone, cfg), CorruptCritters = cfg.corruptCritters };
            zoneCuredHere = !storySet && LivingWorld.CuredHere(zone, def.id, state, cfg);
            if (!storySet && room != null && cfg.water.Applies(zone.zone, def.id))
                room.SetWaterClears(cfg.water, LivingWorld.WaterClarity(roomLook.State, zone.zone, def.id, cfg)); // A.2: murky while corrupt
            curedLightK = curedLightTarget = zoneCuredHere ? 1f : 0f;
            stateLight = stateLightTarget = storySet ? Vector3.one : V(cfg.stateLight.For(roomLook.State));
            livingFlagCount = state.flags.Count;
            if (!storySet) Debug.Log($"[Vivo] {def.id} {roomLook} rests={state.rests} zoneCured={zoneCuredHere}");
        }

        /// <summary>After the build: sprouts, the reveal.</summary>
        void LivingAfterBuild()
        {
            // A.3: the deer of the cured Bosque, one in every other alive room of the zone
            if (roomLook.State == RoomLifeState.Alive && zone.rooms != null && LivingCfg.deer.InRoom(zone.zone, System.Array.FindIndex(zone.rooms, r => r.id == room.Def.id)))
                ForestDeer.Spawn(room, LivingCfg.deer, room.Def.id.GetHashCode() & 0x7fff);
            if (room.Def.id == LivingCfg.echoRoom && state != null && (title == null || !title.Open))
                room.gameObject.AddComponent<CampEchoes>().Init(room, state, LivingCfg); // A.5: the camp notices the cured zones
            kit.look = null; // the title's and the told scenes' sets are built without it
            var rev = room.gameObject.AddComponent<RoomRevival>();
            rev.Init(room, LivingCfg, roomLook, roomLook.State == RoomLifeState.Corrupt ? new System.Collections.Generic.List<Vector2Int>() : LivingWorld.CuredCells(room.Def, state), false, zone.zone);
        }

        /// <summary>The music of the zone, or its living variant once the zone is cured here (A.3; a missing clip keeps it).</summary>
        string LivingMusic(Nucleo.Audio.NucleoAudio a, RoomDef def, string music)
        {
            if (!LivingWorld.CuredHere(zone, def.id, state, LivingCfg)) return music;
            var cured = a.Mix.CuredMusicFor(zone.biome);
            return !string.IsNullOrEmpty(cured) && a.Has(cured) ? cured : music;
        }

        /// <summary>The camp's completion stages (mundo-vivo.md C.1): flags set once the percent is crossed, never removed.</summary>
        void CampStages()
        {
            if (vetaCatalog == null || camp == null) return;
            int pct = Completion.Percent(state, zones, vetaCatalog.vetas.Length);
            foreach (var f in CampGrowth.UpdateStages(state, pct, camp.Config.stages)) Debug.Log($"[Vivo] camp stage {f} at {pct} %");
        }

        /// <summary>The zone light's cured share (ZoneLightDriver.CuredK).</summary>
        float LivingLightK() => curedLightK;

        /// <summary>Every frame in play: the live bloom when the room's last corruption goes, the zone's cure when it comes.</summary>
        void LivingTick()
        {
            if (room == null || state == null) return;
            if (curedLightK != curedLightTarget) curedLightK = Mathf.MoveTowards(curedLightK, curedLightTarget, curedLightSpeed * Time.deltaTime);
            if (stateLight != stateLightTarget) stateLight = Vector3.MoveTowards(stateLight, stateLightTarget, stateLightSpeed * Time.deltaTime);
            if (bloomAt >= 0f && ShotClock >= bloomAt)
            {
                bloomAt = -1f;
                foreach (var f in MapRooms.CureFlags(room.Def)) state.SetFlag(f);
                foreach (var e in room.Entities) if ("cDNnaf".IndexOf(e.Kind) >= 0) e.gameObject.SetActive(false);
                field.Radius = 0.001f; field.Apply(Time.time);
            }
            if (zoneCureAt >= 0f && ShotClock >= zoneCureAt)
            {
                zoneCureAt = -1f; // QA: the zone's cure flag set in play, to watch the zone wave
                var zd = LivingCfg.Zone(zone.zone);
                if (zd != null && !string.IsNullOrEmpty(zd.flag)) state.SetFlag(zd.flag);
            }
            if (state.visited.Count != livingVisitCount)
            {
                livingVisitCount = state.visited.Count; // the zones without a boss are cured once every room is clean and visited
                foreach (var z in LivingWorld.UpdateZoneFlags(zones, state, LivingCfg)) Debug.Log($"[Vivo] zone {z} cured: all its rooms are clean and visited");
            }
            if (state.flags.Count == livingFlagCount) return;
            livingFlagCount = state.flags.Count;
            var cfg = LivingCfg;
            foreach (var z in LivingWorld.UpdateZoneFlags(zones, state, cfg)) Debug.Log($"[Vivo] zone {z} cured: all its rooms are clean");
            if (roomLook.State == RoomLifeState.Corrupt && !LivingWorld.Pending(room.Def, state))
            {
                LivingWorld.CleanedLive(state, room.Def.id);
                roomLook = new LivingWorld.Look(RoomLifeState.Clean, 0, 0, false);
                stateLightTarget = V(cfg.stateLight.clean);
                stateLightSpeed = Mathf.Max(0.01f, (stateLightTarget - stateLight).magnitude) / Mathf.Max(0.05f, cfg.stateLight.blend);
                Debug.Log($"[Vivo] {room.Def.id} cleaned: bloom");
                if (room.WaterClarity < 1f) StartCoroutine(ClearWater(cfg.bloom.delay, cfg.water.seconds));
                room.GetComponent<RoomRevival>()?.Bloom(new Vector2(room.CorruptCenter.x, room.CorruptCenter.y), cfg.bloom.sound, cfg.bloom.volume);
            }
            if (!zoneCuredHere && LivingWorld.CuredHere(zone, room.Def.id, state, cfg))
            {
                zoneCuredHere = true;
                StartCoroutine(ZoneCureRoutine(cfg.zoneWave));
            }
        }

        // The water clears in the live bloom (A.2): murky to clear over `seconds`, after the room's wave starts.
        IEnumerator ClearWater(float delay, float seconds)
        {
            var r = room;
            yield return new WaitForSeconds(delay);
            float from = r != null ? r.WaterClarity : 1f;
            for (float t = 0f; t < seconds && r != null && r == room; t += Time.deltaTime)
            {
                r.WaterClarity = Mathf.Lerp(from, 1f, t / Mathf.Max(0.01f, seconds));
                yield return null;
            }
            if (r != null) r.WaterClarity = 1f;
        }

        // The zone's cure in play (A.2, last table): after the boss's own wave, a sound, the music crosses to the living
        // theme and the zone light warms over the same time. Rooms come alive when next entered (with the reveal).
        IEnumerator ZoneCureRoutine(LivingZoneWaveDef w)
        {
            Debug.Log($"[Vivo] zone {zone.zone} cured in play");
            yield return new WaitForSeconds(w.delay);
            // the ring of the zone's colour from the boss's body (or the golem when no boss cured it), to the screen's edge
            var zd = LivingCfg.Zone(zone.zone);
            string hex = zd == null ? "" : !string.IsNullOrEmpty(zd.waveColor) ? zd.waveColor : zd.chalk;
            var col = ColorUtility.TryParseHtmlString("#" + (string.IsNullOrEmpty(hex) ? "f5e6b8" : hex), out var wc) ? wc : Color.white;
            var from = guardian != null && guardian.transform != null ? guardian.transform.position : giant.transform.position;
            if (kit?.waterfall != null)
            {
                float px = ViewHeight / 360f; // metres per game pixel
                float edge = ViewHeight * 0.5f * 16f / 9f * 1.15f;
                ZoneWaveRing.Spawn(new Vector3(from.x, from.y + 1f, from.z - 0.5f), kit.waterfall, col, w.speed, w.width * px, edge, w.ringGlow);
            }
            var a = Nucleo.Audio.NucleoAudio.Current;
            if (a != null && a.Has(w.sound)) a.Play(w.sound, giant.transform.position, w.volume);
            curedLightTarget = 1f; curedLightSpeed = 1f / Mathf.Max(0.05f, w.musicFade);
            // a boss room's music comes back after the victory silence, already the living theme (OnBossDefeated)
            if (a != null && !room.Def.boss)
            {
                var cured = a.Mix.CuredMusicFor(zone.biome);
                if (!string.IsNullOrEmpty(cured) && a.Has(cured)) a.SetMusic(cured, w.musicFade);
            }
        }
    }
}
