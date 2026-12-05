using System;
using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.Rendering;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// "El mundo se mueve solo" (design/arte/capas-de-vida.md): ambient events per biome that need nobody, harm nobody and
    /// never touch play (collision, water height, enemies). Rules in Nucleo.Gameplay.WorldMotion (unit-tested), values in
    /// Resources/mundo.json. One host for the whole session; it follows <see cref="ZoneGame.Room"/> and starts afresh in
    /// every room.
    /// <list type="bullet">
    /// <item>Cornisa: gusts (every plant leans one way, leaves and motes cross the view, the fog hurries).</item>
    /// <item>Hornos: small eruptions behind the play plane and bubbling in the molten falls.</item>
    /// <item>Lagos: the water's surface breathes (shader only: <c>_NucleoWaterBreath</c>).</item>
    /// <item>Caves: stones and dust falling far off in the background.</item>
    /// <item>Deep zones: the Núcleo's heartbeat (<c>_NucleoBeat</c>), stronger the deeper.</item>
    /// </list>
    /// Cost: one mesh of pixel quads (at most <see cref="MotionBits.Max"/>), two glow quads, four global vectors.
    /// QA: <c>-nucleoWorldEvent wind|eruption|rockfall|heartbeat</c> fires that event 2 s into the room and then every
    /// 6 s (<c>-nucleoWorldEventAt</c>, <c>-nucleoWorldEventEvery</c>); logs "[Mundo] ...".
    /// </summary>
    public sealed class WorldMotion : MonoBehaviour
    {
        static readonly int GustId = Shader.PropertyToID("_NucleoGust"), BeatId = Shader.PropertyToID("_NucleoBeat"),
            BeatClockId = Shader.PropertyToID("_NucleoBeatClock"),
            BreathId = Shader.PropertyToID("_NucleoWaterBreath"), IntensityId = Shader.PropertyToID("_Intensity");
        static readonly string[] SiteNames = { "FallPool", "CrucibleMelt", "KilnMouth" };
        // the forge's additive lights that brighten in an eruption (the opaque molten surfaces keep their palette colour)
        static readonly string[] HaloNames = { "FallGlow", "FallPool", "KilnGlow", "KilnSpill", "CrucibleGlow" };

        MotionConfig cfg;
        RoomView room;
        string biome = "";
        bool sky;
        float depth, heart, clock;
        bool peak;
        MotionRng rng;
        EventClock windClock, eruptClock, bubbleClock, rockClock, beatClock;
        MotionBits bits;
        GameObject glow, roomGlow, beatGlow;
        Material glowMat, roomGlowMat, beatGlowMat;
        readonly List<Vector3> sites = new();
        readonly List<(Transform t, Vector3 rest)> floaters = new(); // lily pads and glints ride the breath
        readonly List<(Material m, float baseI, Vector3 at)> halos = new();
        int visits;
        // live events
        float windT = -1f, eruptT = -1f, beatT = -1f, windFrom, windEmitted, sparksEmitted;
        int windDir = 1;
        Vector3 eruptAt;
        string forced = "";
        float forceAt = 2f, forceEvery = 6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<WorldMotion>() != null) return;
            var go = new GameObject("WorldMotion");
            DontDestroyOnLoad(go);
            go.AddComponent<WorldMotion>();
        }

        void Awake()
        {
            cfg = MotionConfig.FromJson(Resources.Load<TextAsset>("mundo")?.text);
            foreach (var e in cfg.Validate()) Debug.LogWarning("[Mundo] mundo.json: " + e);
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-nucleoWorldEvent");
            if (i >= 0 && i + 1 < a.Length) forced = a[i + 1];
            forceAt = ArgFloat(a, "-nucleoWorldEventAt", forceAt);
            forceEvery = ArgFloat(a, "-nucleoWorldEventEvery", forceEvery);
        }

        static float ArgFloat(string[] a, string key, float fallback)
        {
            int i = Array.IndexOf(a, key);
            return i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : fallback;
        }

        bool Forced(string ev) => forced.Length > 0 && Array.IndexOf(forced.Split(','), ev) >= 0;

        void OnDisable() => ResetGlobals();

        static void ResetGlobals()
        {
            Shader.SetGlobalVector(GustId, Vector4.zero);
            Shader.SetGlobalVector(BeatId, Vector4.zero);
            Shader.SetGlobalVector(BeatClockId, new Vector4(-1f, 0f, 0f, 0f));
            Shader.SetGlobalVector(BreathId, Vector4.zero);
            FogDrift.Push = 0f;
        }

        void Update()
        {
            var game = ZoneGame.Current;
            var r = game != null ? game.Room : null;
            if (r != room) Enter(r);
            if (room == null || game.Giant == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            clock += dt;
            Vector3 view = game.Giant.transform.position + Vector3.up * 1.5f;

            if (windClock != null && windClock.Tick(dt)) StartWind(view);
            if (eruptClock != null && eruptClock.Tick(dt)) StartEruption(view);
            if (bubbleClock != null && bubbleClock.Tick(dt)) Bubble(view);
            if (rockClock != null && rockClock.Tick(dt)) Rockfall(view);
            if (beatClock != null && beatClock.Tick(dt)) StartBeat(game);
            if (Forced("wind") && windClock != null && windT < 0f && windClock.Left > forceEvery) windClock.Force(forceEvery);

            TickWind(dt, view);
            TickEruption(dt);
            TickBeat(dt, game);
            if (cfg.breath.In(biome, sky))
            {
                var b = cfg.breath;
                float h = MotionCurves.Breath(clock, b.period, b.amplitude, b.swell);
                Shader.SetGlobalVector(BreathId, new Vector4(h, b.glints * Mathf.Max(0f, h / Mathf.Max(0.001f, b.amplitude)), 0f, 0f));
                foreach (var (t, rest) in floaters) if (t != null) t.localPosition = rest + Vector3.up * h; // visual only: no collider rides it
            }
        }

        // ------------------------------------------------------------------ room
        void Enter(RoomView r)
        {
            if (bits != null) Destroy(bits.gameObject);
            if (glow != null) Destroy(glow);
            if (roomGlow != null) Destroy(roomGlow);
            if (glowMat != null) Destroy(glowMat);
            if (roomGlowMat != null) Destroy(roomGlowMat);
            if (beatGlowMat != null) Destroy(beatGlowMat);
            RestoreHalos();
            ResetGlobals();
            room = r; sites.Clear(); halos.Clear(); floaters.Clear();
            windClock = eruptClock = bubbleClock = rockClock = beatClock = null;
            windT = eruptT = beatT = -1f; clock = 0f;
            var game = ZoneGame.Current;
            if (room == null || room.Def == null || game == null || game.Fx == null || game.Fx.SpriteShader == null) return;
            biome = room.Kit?.biome?.id ?? "";
            sky = room.Def.sky;
            depth = cfg.DepthOf(room.Def.id);
            heart = MotionCurves.DepthIntensity(depth, cfg.heartbeat.start, cfg.heartbeat.curve);
            rng = new MotionRng(MotionRng.Seed(room.Def.id, ++visits));
            var host = new GameObject("WorldMotion_bits");
            host.transform.SetParent(transform, false);
            bits = host.AddComponent<MotionBits>();
            bits.Init(game.Fx.SpriteShader, game.Fx.Texel);

            if (cfg.wind.In(biome, sky)) windClock = Clock(cfg.wind, "wind");
            if (cfg.eruption.In(biome, sky))
            {
                FindSites();
                eruptClock = Clock(cfg.eruption, "eruption");
                if (sites.Count > 0) bubbleClock = new EventClock(new MotionEventDef { every = cfg.eruption.bubbleEvery, first = new[] { 0.3f, 1f } }, rng);
            }
            if (cfg.breath.In(biome, sky))
                foreach (var tr in room.GetComponentsInChildren<Transform>(true))
                    if (tr.name == "Lily" || tr.name == "Glint") floaters.Add((tr, tr.localPosition));
            if (cfg.rockfall.In(biome, sky)) rockClock = Clock(cfg.rockfall, "rockfall");
            peak = cfg.heartbeat.IsPeak(room.Def.id);
            if (heart > 0f && cfg.heartbeat.In(biome, sky))
            {
                var hb = cfg.heartbeat;
                // the heart's own room (arte-final): it beats more often there
                beatClock = Clock(peak && hb.peakEvery != null && hb.peakEvery.Length >= 2
                    ? new MotionEventDef { biomes = hb.biomes, cavesOnly = hb.cavesOnly, every = hb.peakEvery, first = hb.first } : hb, "heartbeat");
            }
            Debug.Log($"[Mundo] room {room.Def.id} biome={biome} depth={depth:F2} heart={heart:F2} wind={windClock != null} eruption={eruptClock != null} sites={sites.Count} halos={halos.Count} breath={cfg.breath.In(biome, sky)} rockfall={rockClock != null} beat={beatClock != null}");
        }

        EventClock Clock(MotionEventDef def, string name)
        {
            var c = new EventClock(def, rng);
            if (Forced(name)) c.Force(forceAt);
            return c;
        }

        void Refire(EventClock c, string name) { if (c != null && Forced(name)) c.Force(forceEvery); }

        // The molten falls' pools and the forge's fires (built by RoomDressing / RoomView.Forge): where eruptions rise
        // and the metal bubbles; their halos brighten during an eruption.
        void FindSites()
        {
            foreach (var mr in room.GetComponentsInChildren<MeshRenderer>(true))
            {
                string n = mr.gameObject.name;
                if (Array.IndexOf(SiteNames, n) >= 0) sites.Add(mr.transform.position);
                if (Array.IndexOf(HaloNames, n) >= 0 && mr.sharedMaterial != null && mr.sharedMaterial.HasProperty(IntensityId))
                {
                    var m = mr.sharedMaterial;
                    if (!halos.Exists(h => h.m == m)) halos.Add((m, m.GetFloat(IntensityId), mr.transform.position));
                }
            }
        }

        void RestoreHalos() { foreach (var (m, i, _) in halos) if (m != null) m.SetFloat(IntensityId, i); }

        bool Solid(Vector3 world)
        {
            var l = room.transform.InverseTransformPoint(world);
            char c = room.Grid.At(Mathf.FloorToInt(l.x), Mathf.FloorToInt(l.y));
            return c == '#' || "EcDFkwMLQnrtp".IndexOf(c) >= 0;
        }

        // The first solid under a point (world y of its top), at most 30 m down.
        float FloorBelow(float x, float y)
        {
            for (float yy = y; yy > y - 30f; yy -= 0.5f) if (Solid(new Vector3(x, yy, 0f))) return Mathf.Floor(yy - room.transform.position.y) + 1f + room.transform.position.y;
            return y - 30f;
        }

        // The underside of the first solid above a point, or null within 14 m.
        float? CeilingAbove(float x, float y)
        {
            for (float yy = y; yy < y + 14f; yy += 0.5f) if (Solid(new Vector3(x, yy, 0f))) return Mathf.Floor(yy - room.transform.position.y) + room.transform.position.y;
            return null;
        }

        static Color[] Colors(string[] hex, string fallback)
        {
            if (hex == null || hex.Length == 0) return new[] { NucleoPalette.Hex(fallback) };
            var c = new Color[hex.Length];
            for (int i = 0; i < c.Length; i++) c[i] = NucleoPalette.Hex(hex[i]);
            return c;
        }

        static void Sound(string name, Vector3 at, float volume)
        {
            if (string.IsNullOrEmpty(name) || volume <= 0f) return;
            var a = Nucleo.Audio.NucleoAudio.Current;
            if (a != null && a.Has(name) || a != null && a.Has(name + "_1")) a.Play(name, at, volume, 0.06f);
        }

        // ------------------------------------------------------------------ wind (Cornisa)
        void StartWind(Vector3 view)
        {
            var w = cfg.wind;
            windT = 0f; windEmitted = 0f;
            windDir = rng.Next() < 0.5f ? -1 : 1;
            windFrom = view.x - windDir * 16f;
            Sound(w.sound, view + Vector3.right * windDir * 4f, w.volume);
            Debug.Log($"[Mundo] wind dir={windDir} t={Time.timeSinceLevelLoad:F2}");
            Refire(windClock, "wind");
        }

        void TickWind(float dt, Vector3 view)
        {
            if (windT < 0f) return;
            var w = cfg.wind;
            windT += dt;
            float len = MotionCurves.Length(w.attack, w.hold, w.release);
            float e = MotionCurves.Envelope(windT, w.attack, w.hold, w.release);
            float front = MotionCurves.Front(windFrom, windDir, w.frontSpeed, windT);
            Shader.SetGlobalVector(GustId, new Vector4(w.lean * windDir * e, w.flutter, front, windDir));
            FogDrift.Push = w.fogPush * windDir * e;
            // what the gust carries: emitted from the upwind edge of the view over the rise and the hold
            float span = w.attack + w.hold;
            if (windT <= span)
            {
                float want = (w.leaves + w.motes) * Mathf.Clamp01(windT / span);
                var leaf = Colors(w.leafColors, "6f8f3a"); var mote = Colors(w.moteColors, "d9d2b8");
                while (windEmitted < want)
                {
                    bool isLeaf = rng.Next() < w.leaves / (float)Mathf.Max(1, w.leaves + w.motes);
                    float speed = rng.Range(w.carrySpeed, 9f) * (isLeaf ? 0.8f : 1f);
                    var p = new Vector3(view.x - windDir * rng.Range(13f, 16f), view.y + rng.Range(-5f, 6f), rng.Range(-1.8f, 2.5f));
                    bits.Emit(new MotionBits.Bit
                    {
                        p = p, v = new Vector3(windDir * speed, rng.Range(-0.4f, 0.8f), 0f), life = 30f / speed,
                        c = isLeaf ? leaf[(int)(rng.Next() * leaf.Length)] : mote[(int)(rng.Next() * mote.Length)],
                        size = isLeaf ? 3 + (rng.Next() < 0.4f ? 1 : 0) : 1, stretch = isLeaf ? 1.4f : rng.Range(3f, 6f),
                        wobble = isLeaf ? rng.Range(0.8f, 2f) : 0.2f, phase = rng.Range(0f, 6.28f),
                        floor = float.NegativeInfinity,
                    });
                    windEmitted++;
                }
            }
            if (windT >= len) { windT = -1f; Shader.SetGlobalVector(GustId, Vector4.zero); FogDrift.Push = 0f; }
        }

        // ------------------------------------------------------------------ eruption and bubbling (Hornos)
        void StartEruption(Vector3 view)
        {
            var d = cfg.eruption;
            Vector3 at;
            // a fall's pool in view if there is one, else a spot on the back floor in view
            var near = sites.FindAll(s => Mathf.Abs(s.x - view.x) < 13f && Mathf.Abs(s.y - view.y) < 8f);
            if (near.Count > 0) at = near[(int)(rng.Next() * near.Count)];
            else
            {
                float x = view.x + (rng.Next() < 0.5f ? -1f : 1f) * rng.Range(3f, 10f);
                at = new Vector3(x, FloorBelow(x, view.y + 2f), rng.Range(3f, 4.5f));
            }
            eruptAt = at; eruptT = 0f; sparksEmitted = 0f;
            // the jet's light is a tongue of its own shape and the room's a band rising from the floor (luces-emisor: no discs)
            if (glow == null) (glow, glowMat) = GlowShape("Eruption_glow", EruptionJet());
            if (roomGlow == null) (roomGlow, roomGlowMat) = GlowShape("Eruption_room", EmitterLight.Pool(EruptionRoomHalfW, EruptionRoomH, EmitterLight.Def("eruption"), Vector2.zero, 5));
            var gc = NucleoPalette.Hex(d.glowColor);
            glowMat.SetColor("_Color", gc); roomGlowMat.SetColor("_Color", gc);
            Sound(d.sound, at, d.volume);
            Debug.Log($"[Mundo] eruption x={at.x:F1} y={at.y:F1} z={at.z:F1} t={Time.timeSinceLevelLoad:F2}");
            Refire(eruptClock, "eruption");
        }

        /// <summary>The eruption's room light: half-width and height (m) of the band it raises from the floor.</summary>
        const float EruptionRoomHalfW = 13f, EruptionRoomH = 5f;
        /// <summary>The eruption's jet (m, x right, y up from its foot), counter-clockwise: narrow at the mouth, a ragged
        /// tongue above.</summary>
        static readonly Vector2[] EruptionTongue = { new(-0.3f, 0f), new(0.3f, 0f), new(0.55f, 0.8f), new(0.42f, 1.7f), new(0.18f, 3f), new(-0.08f, 2.7f), new(-0.4f, 1.9f), new(-0.58f, 0.9f) };

        static Mesh EruptionJet()
        {
            var def = EmitterLight.Def("eruption");
            return EmitterLight.Glow(EruptionTongue, new Vector2(0f, 1.2f), def, Vector2.zero);
        }

        /// <summary>An emitter light (NucleoLight mode 13, steady: the eruption's envelope drives it) on a shaped mesh.</summary>
        (GameObject, Material) GlowShape(string name, Mesh mesh)
        {
            var sh = Shader.Find("Nucleo/Light");
            if (sh == null) { Debug.LogWarning("[Mundo] no Nucleo/Light shader"); return (null, null); }
            var m = EmitterLight.Material(new Material(sh), "ffffff", EmitterLight.Def("eruption"));
            m.SetFloat(IntensityId, 0f);
            var go = new GameObject(name);
            go.transform.SetParent(bits.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return (go, m);
        }

        (GameObject, Material) GlowQuad(string name, float w, float h)
        {
            var sh = Shader.Find("Nucleo/Light");
            if (sh == null) { Debug.LogWarning("[Mundo] no Nucleo/Light shader"); return (null, null); }
            var m = new Material(sh);
            m.SetFloat("_Mote", 7f); m.SetFloat("_Intensity", 0f);
            var go = new GameObject(name);
            go.transform.SetParent(bits.transform, false);
            var mesh = new Mesh { name = name };
            mesh.vertices = new[] { new Vector3(-w / 2, -h / 2, 0), new Vector3(w / 2, -h / 2, 0), new Vector3(-w / 2, h / 2, 0), new Vector3(w / 2, h / 2, 0) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return (go, m);
        }

        void TickEruption(float dt)
        {
            if (eruptT < 0f) return;
            var d = cfg.eruption;
            eruptT += dt;
            float e = MotionCurves.Envelope(eruptT, d.attack, d.hold, d.release);
            // the jet: sparks over the rise and the hold
            float span = d.attack + d.hold;
            float want = d.sparks * Mathf.Clamp01(eruptT / span);
            var cols = Colors(d.sparkColors, "ffb070");
            while (sparksEmitted < want)
            {
                float up = rng.Range(d.sparkSpeed, 7f);
                bits.Emit(new MotionBits.Bit
                {
                    p = eruptAt + new Vector3(rng.Range(-0.3f, 0.3f), 0.2f, -0.2f), v = new Vector3(rng.Range(-d.spread, d.spread), up, 0f),
                    gravity = d.gravity, drag = 0.4f, life = rng.Range(0.9f, 1.7f), c = cols[(int)(rng.Next() * cols.Length)],
                    size = rng.Next() < 0.35f ? 3 : 2, floor = eruptAt.y - 0.2f, flicker = true,
                });
                sparksEmitted++;
            }
            // the glow climbs the fall, the room takes a little of it, the fall's own halos brighten
            float rise = Mathf.Clamp01(eruptT / span);
            if (glow != null)
            {
                // the tongue stands on the floor where it erupts and grows up with the jet (no light hanging in the air)
                glow.transform.position = eruptAt + new Vector3(0f, -0.1f, -0.3f);
                glow.transform.localScale = new Vector3(1f, Mathf.Lerp(0.35f, 1f, rise), 1f);
                glowMat.SetFloat(IntensityId, d.glow * e);
                roomGlow.transform.position = new Vector3(eruptAt.x, eruptAt.y - 0.3f, Mathf.Max(1.5f, eruptAt.z - 1f));
                roomGlowMat.SetFloat(IntensityId, d.roomGlow * e);
            }
            // only the halos of the fall that erupts (a material shared further away is left alone)
            foreach (var (m, i, at) in halos)
                if (m != null && Mathf.Abs(at.x - eruptAt.x) < 4f && Mathf.Abs(at.y - eruptAt.y) < 6f) m.SetFloat(IntensityId, i * (1f + d.haloBoost * e));
            if (eruptT >= MotionCurves.Length(d.attack, d.hold, d.release)) { eruptT = -1f; RestoreHalos(); if (glowMat != null) { glowMat.SetFloat(IntensityId, 0f); roomGlowMat.SetFloat(IntensityId, 0f); } }
        }

        void Bubble(Vector3 view)
        {
            var d = cfg.eruption;
            var near = sites.FindAll(s => Mathf.Abs(s.x - view.x) < 16f);
            if (near.Count == 0) return;
            var at = near[(int)(rng.Next() * near.Count)] + new Vector3(rng.Range(-0.6f, 0.6f), 0.15f, -0.25f);
            var cols = Colors(d.sparkColors, "ffb070");
            for (int i = 0; i < d.bubbleBits; i++)
                bits.Emit(new MotionBits.Bit
                {
                    p = at, v = new Vector3(rng.Range(-0.7f, 0.7f), d.bubbleSpeed * rng.Range(0.6f, 1.2f), 0f), gravity = 9f, life = 0.55f,
                    c = cols[(int)(rng.Next() * cols.Length)], size = i == 0 ? 3 : 2, floor = at.y - 0.05f, flicker = true,
                });
            if (rng.Next() < d.bubbleSoundShare) Sound(d.bubbleSound, at, d.bubbleVolume);
        }

        // ------------------------------------------------------------------ distant rock falls (caves)
        void Rockfall(Vector3 view)
        {
            var d = cfg.rockfall;
            Refire(rockClock, "rockfall");
            for (int attempt = 0; attempt < 6; attempt++)
            {
                float x = view.x + (rng.Next() < 0.5f ? -1f : 1f) * rng.Range(2.5f, 8f);
                float lx = x - room.transform.position.x;
                if (lx < 3f || lx > room.Grid.W - 3f) continue; // not against the room's edge (dark, half off the set)
                if (Solid(new Vector3(x, view.y + 1f, 0f)) || Solid(new Vector3(x, view.y - 1f, 0f))) continue; // inside a wall: not seen
                float? ceil = CeilingAbove(x, view.y + 1f);
                float top = Mathf.Min(ceil ?? view.y + 6f, view.y + 6f); // from the top of the view at most: seen whole
                float floor = FloorBelow(x, top - 0.6f);
                if (top - floor < 3f) continue;
                float z = rng.Range(d.z, 4f);
                var pc = Colors(d.pebbleColors, "4a4034"); var dc = Colors(d.dustColors, "8a7a5c");
                for (int i = 0; i < d.dust; i++)
                    bits.Emit(new MotionBits.Bit
                    {
                        p = new Vector3(x + rng.Range(-0.5f, 0.5f), top - 0.1f, z), v = new Vector3(rng.Range(-0.15f, 0.15f), rng.Range(-0.5f, 0f), 0f),
                        gravity = 2.5f, drag = 1.4f, life = rng.Range(1.4f, 2.6f), delay = rng.Range(0f, 0.8f), c = dc[(int)(rng.Next() * dc.Length)],
                        size = rng.Next() < 0.3f ? 2 : 1, wobble = 0.15f, phase = rng.Range(0f, 6.28f), floor = floor,
                    });
                for (int i = 0; i < d.pebbles; i++)
                    bits.Emit(new MotionBits.Bit
                    {
                        p = new Vector3(x + rng.Range(-0.35f, 0.35f), top - 0.1f, z - 0.05f), v = new Vector3(rng.Range(-0.3f, 0.3f), 0f, 0f),
                        gravity = 9.8f, life = 3.2f, delay = 0.15f + rng.Range(0f, 0.9f), c = pc[(int)(rng.Next() * pc.Length)],
                        size = 2 + (rng.Next() < 0.4f ? 1 : 0), floor = floor, stone = true, phase = rng.Range(0f, 6.28f), puff = dc[0],
                    });
                Sound(d.sound, new Vector3(x, (top + floor) * 0.5f, z), d.volume);
                Debug.Log($"[Mundo] rockfall x={x:F1} top={top:F1} floor={floor:F1} z={z:F1} t={Time.timeSinceLevelLoad:F2}");
                return;
            }
        }

        // ------------------------------------------------------------------ the heartbeat (deep zones)
        void StartBeat(ZoneGame game)
        {
            var h = cfg.heartbeat;
            beatT = 0f;
            Sound(h.sound, game.Giant.transform.position, Mathf.Lerp(h.minVolume, h.volume, heart));
            if (h.shake > 0f && heart >= h.shakeFrom) game.Shake(h.shake * heart); // Options: camera shake off turns it off
            Debug.Log($"[Mundo] heartbeat k={heart:F2} t={Time.timeSinceLevelLoad:F2}");
            Refire(beatClock, "heartbeat");
        }

        void TickBeat(float dt, ZoneGame game)
        {
            if (beatT < 0f) return;
            var h = cfg.heartbeat;
            float before = beatT;
            beatT += dt;
            if (before < h.second && beatT >= h.second && h.shake > 0f && heart >= h.shakeFrom) game.Shake(h.shake * heart * h.secondK);
            float b = MotionCurves.Beat(beatT, h.second, h.secondK, h.decay) * heart * h.glow * (peak ? h.peakGlow : 1f);
            var c = NucleoPalette.Hex(h.color).linear;
            Shader.SetGlobalVector(BeatId, new Vector4(c.r, c.g, c.b, b));
            // the beat as a clock: the giant's heart sends a wave of light out along its veins (NucleoToon _BeatWave)
            Shader.SetGlobalVector(BeatClockId, new Vector4(beatT, h.second, h.secondK, heart * h.glow * (peak ? h.peakGlow : 1f)));
            // the room takes a little red light with each beat (behind the play plane, round the golem)
            if (beatGlow == null && h.roomGlow > 0f) { (beatGlow, beatGlowMat) = GlowQuad("Heartbeat_glow", 36f, 22f); if (beatGlowMat != null) beatGlowMat.SetColor("_Color", NucleoPalette.Hex(h.color)); }
            if (beatGlow != null)
            {
                beatGlow.transform.position = game.Giant.transform.position + new Vector3(0f, 2f, 1.6f);
                beatGlowMat.SetFloat(IntensityId, h.roomGlow * (peak ? h.peakRoomGlow : 1f) * MotionCurves.Beat(beatT, h.second, h.secondK, h.decay) * heart);
            }
            if (beatT > h.second + 2f) { beatT = -1f; Shader.SetGlobalVector(BeatId, Vector4.zero); Shader.SetGlobalVector(BeatClockId, new Vector4(-1f, 0f, 0f, 0f)); if (beatGlowMat != null) beatGlowMat.SetFloat(IntensityId, 0f); }
        }
    }

    /// <summary>The pixel quads of <see cref="WorldMotion"/> (sparks, carried leaves, falling stones and dust): one mesh,
    /// one draw call, at most <see cref="Max"/> live; positions snapped to the pixel grid. Stones bounce once and raise a
    /// little dust where they land; sparks flicker as they die.</summary>
    public sealed class MotionBits : MonoBehaviour
    {
        /// <summary>Most quads alive at once (older ones are replaced).</summary>
        public const int Max = 160;

        /// <summary>One quad.</summary>
        public struct Bit
        {
            /// <summary>World position and velocity (m, m/s).</summary>
            public Vector3 p, v;
            /// <summary>Gravity (m/s²), drag (1/s), life and delay before it shows (s).</summary>
            public float gravity, drag, life, delay;
            /// <summary>Colour (gamma); quad size in texels; sideways wobble (m/s) and its phase.</summary>
            public Color c;
            /// <summary>Size in pixels.</summary>
            public int size;
            /// <summary>Wobble.</summary>
            public float wobble, phase;
            /// <summary>Width as a multiple of the height (0 or 1 square; streaks of wind > 1).</summary>
            public float stretch;
            /// <summary>The floor it stops on (world y; -inf none).</summary>
            public float floor;
            /// <summary>A stone (bounces once, puffs dust); a spark (flickers).</summary>
            public bool stone, flicker;
            /// <summary>Colour of the dust a stone raises (alpha 0 none).</summary>
            public Color puff;
            internal float age; internal bool bounced, live;
        }

        readonly Bit[] bits = new Bit[Max];
        int next;
        Mesh mesh; Material mat; float texel;
        readonly Vector3[] verts = new Vector3[Max * 4];
        readonly Color[] cols = new Color[Max * 4];

        /// <summary>Sets up the mesh.</summary>
        public void Init(Shader shader, float pixel)
        {
            texel = pixel;
            var uv = new Vector2[Max * 4]; var tris = new int[Max * 6];
            for (int i = 0; i < Max; i++)
            {
                int b = i * 4, k = i * 6;
                uv[b] = new Vector2(0, 0); uv[b + 1] = new Vector2(1, 0); uv[b + 2] = new Vector2(0, 1); uv[b + 3] = new Vector2(1, 1);
                tris[k] = b; tris[k + 1] = b + 2; tris[k + 2] = b + 1; tris[k + 3] = b + 1; tris[k + 4] = b + 2; tris[k + 5] = b + 3;
            }
            mesh = new Mesh { name = "WorldMotionBits" };
            mesh.MarkDynamic();
            mesh.vertices = verts; mesh.uv = uv; mesh.colors = cols; mesh.triangles = tris;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f); // the bits roam the whole room
            mat = new Material(shader) { mainTexture = Texture2D.whiteTexture };
            mat.SetVector("_Rect", new Vector4(0, 0, 1, 1));
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            enabled = true;
        }

        /// <summary>Starts a quad (replacing the oldest slot when full).</summary>
        public void Emit(Bit b)
        {
            b.age = -b.delay; b.live = true; b.bounced = false;
            b.c = b.c.linear; b.puff = b.puff.linear;
            bits[next] = b;
            next = (next + 1) % Max;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); if (mat != null) Destroy(mat); }

        void Update()
        {
            if (mesh == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < Max; i++)
            {
                ref var b = ref bits[i];
                int q = i * 4;
                if (!b.live) { cols[q] = cols[q + 1] = cols[q + 2] = cols[q + 3] = Color.clear; verts[q] = verts[q + 1] = verts[q + 2] = verts[q + 3] = Vector3.zero; continue; }
                b.age += dt;
                if (b.age >= b.life) { b.live = false; continue; }
                bool on = b.age >= 0f;
                if (on)
                {
                    b.v.y -= b.gravity * dt;
                    if (b.drag > 0f) b.v *= 1f / (1f + b.drag * dt);
                    b.p += b.v * dt;
                    if (b.wobble > 0f) b.p.y += Mathf.Sin(b.age * 5f + b.phase) * b.wobble * dt;
                    if (b.p.y <= b.floor)
                    {
                        b.p.y = b.floor;
                        if (b.stone && !b.bounced)
                        {
                            b.bounced = true;
                            b.v = new Vector3((b.phase - 3.1f) * 0.2f, -b.v.y * 0.25f, 0f);
                            if (b.puff.a > 0f) Puff(b.p, b.puff, i);
                        }
                        else { b.v = Vector3.zero; b.gravity = 0f; }
                    }
                }
                var p = b.p;
                p.x = Mathf.Round(p.x / texel) * texel; p.y = Mathf.Round(p.y / texel) * texel;
                float k = b.age / b.life;
                float alpha = !on ? 0f : k < 0.7f ? 1f : ((int)(b.age * 16f + i) % 2 == 0 ? 1f : 0.35f);
                var c = b.c;
                if (b.flicker && on) c *= 0.75f + 0.25f * Mathf.Sin(b.age * 40f + i);
                c.a = alpha;
                float s = b.size * texel, sw = s * Mathf.Max(1f, b.stretch);
                verts[q] = p; verts[q + 1] = p + new Vector3(sw, 0, 0); verts[q + 2] = p + new Vector3(0, s, 0); verts[q + 3] = p + new Vector3(sw, s, 0);
                cols[q] = cols[q + 1] = cols[q + 2] = cols[q + 3] = c;
            }
            mesh.vertices = verts; mesh.colors = cols;
        }

        // a little dust where a stone lands (colour already linear)
        void Puff(Vector3 at, Color c, int salt)
        {
            for (int j = 0; j < 3; j++)
            {
                float h = Mathf.Abs(ProcMesh.Hash(salt, j, 7, 3));
                var b = new Bit { p = at + new Vector3((h - 0.5f) * 0.4f, 0.05f, 0f), v = new Vector3((h - 0.5f) * 0.8f, 0.4f + h * 0.4f, 0f), gravity = 0.6f, drag = 2f, life = 0.9f, size = 1, floor = float.NegativeInfinity };
                b.age = 0f; b.live = true; b.c = c;
                bits[next] = b; next = (next + 1) % Max;
            }
        }
    }
}
