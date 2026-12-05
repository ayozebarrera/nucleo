using System.Collections;
using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The seen part of "purifying shows" in one room (design/narrativa/mundo-vivo.md A.2): sprouts where cured roots
    /// stood (stage 1 and up), the soft reveal when the room shows more than last time, and the live bloom the moment its
    /// last corruption is cured. Lives on the room (dies with it). Rules: <see cref="LivingWorld"/>; data: mundo-vivo.json.
    /// </summary>
    public sealed class RoomRevival : MonoBehaviour
    {
        RoomView room; LivingWorldConfig cfg; Material sproutMat;
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        /// <summary>Dresses the room for its look: sprouts, and the reveal when due.</summary>
        public void Init(RoomView roomView, LivingWorldConfig config, LivingWorld.Look look, List<Vector2Int> curedCells, bool reduceMotion, string zone = "")
        {
            room = roomView; cfg = config;
            var stage = LivingWorld.StageDef(look.Level, cfg);
            var grown = new List<Transform>();
            grown.AddRange(Flowers(look.Level, cfg.Zone(zone)));
            if (stage != null && stage.sprouts > 0)
                foreach (var c in curedCells) grown.AddRange(Sprouts(c, stage.sprouts, stage.sproutScale));
            if (look.Reveal && !reduceMotion && cfg.revealSeconds > 0f)
            {
                var motes = new List<Renderer>();
                foreach (Transform t in room.transform)
                    if (t.name == "Fireflies" && t.TryGetComponent<Renderer>(out var r)) motes.Add(r);
                StartCoroutine(Reveal(motes, grown, cfg.revealSeconds));
            }
        }

        // The flowers that stay (mundo-vivo-2): warm, faintly lit flowers spread over the open floor of a clean room, more
        // with each stage and more again once the zone is alive. Deterministic per room; never two closer than `spacing`.
        List<Transform> Flowers(int level, LivingZoneDef zd)
        {
            var list = new List<Transform>();
            var f = cfg.flowers;
            float k = zd != null ? zd.flowerK : 1f;
            int n = Mathf.RoundToInt(f.Per10m(level) * k * room.Grid.W / 10f);
            var floors = room.FloorCells;
            if (n <= 0 || floors == null || floors.Count == 0) return list;
            var models = zd != null && zd.flowerModels != null && zd.flowerModels.Length > 0 ? zd.flowerModels : f.models;
            if (models == null || models.Length == 0) return list;
            var ramp = zd != null && zd.flowerRamp != null && zd.flowerRamp.Length == 4 ? zd.flowerRamp : f.ramp;
            var mat = room.FlowerMaterial(ramp, f.glow);
            if (mat == null) return list;
            var taken = new List<Vector2Int>();
            for (int tries = 0; tries < n * 6 && list.Count < n; tries++)
            {
                var c = floors[Mathf.Abs(Mathf.FloorToInt(ProcMesh.Hash(tries, 13, 29, room.Grid.W) * 7919f)) % floors.Count];
                if (c.y + 2 >= room.Grid.H || room.Grid.At(c.x, c.y + 1) != '.' || room.Grid.At(c.x, c.y + 2) != '.') continue;
                bool near = false;
                foreach (var t in taken) if (Mathf.Abs(t.x - c.x) < f.spacing && Mathf.Abs(t.y - c.y) < 2) { near = true; break; }
                if (near) continue;
                taken.Add(c);
                float j = Mathf.Abs(ProcMesh.Hash(c.x, c.y, 3, 41));
                float z = -0.55f - 0.6f * j; // in front of the play plane: behind it every pixel snaps to the band family (teal)
                var go = room.PutNamedModel(models[(c.x + tries) % models.Length], new Vector3(c.x + 0.5f, c.y + 0.97f, z), Mathf.Lerp(f.minH, f.maxH, j), c.x * 53f + tries * 17f, mat);
                if (go != null) { go.name = "LivingFlower"; list.Add(go.transform); }
            }
            Debug.Log($"[Vivo] {room.Def.id} flowers {list.Count}/{n} at " + string.Join(" ", taken.ConvertAll(t => t.x + "," + t.y)));
            return list;
        }

        // 2-4 small leafy sprouts at the foot of a cured blockage (the new "play.sprouts" slot, else the biome's plants).
        List<Transform> Sprouts(Vector2Int cell, int count, float scale)
        {
            var list = new List<Transform>();
            sproutMat ??= room.RampedSlotMaterial("play.plants", cfg.sproutRamp, cfg.sproutGlow);
            for (int k = 0; k < count; k++)
            {
                int x = Mathf.Clamp(cell.x + (k % 2 == 0 ? k / 2 : -(k / 2) - 1), 1, room.Grid.W - 2);
                float ground = room.FloorBelow(x, cell.y);
                if (ground < 0f) continue;
                float jitter = Mathf.Abs(ProcMesh.Hash(cell.x, cell.y, k, 71));
                float h = (0.3f + 0.2f * jitter) * scale;
                var go = room.PutSlotModel("play.sprouts", "play.plants", cell.x + k, new Vector3(x + 0.5f, ground - 0.04f, -1.1f + 0.5f * jitter), h, k * 83f + cell.x * 31f, sproutMat);
                if (go != null) { go.name = "Sprout"; list.Add(go.transform); }
            }
            return list;
        }

        // The soft reveal (A.2 "Qué se ve al volver"): fireflies from nothing, sprouts growing, over `seconds`.
        IEnumerator Reveal(List<Renderer> motes, List<Transform> grown, float seconds)
        {
            var mpb = new MaterialPropertyBlock();
            var full = new List<float>(); var scales = new List<Vector3>();
            foreach (var r in motes) full.Add(r.sharedMaterial != null && r.sharedMaterial.HasProperty(IntensityId) ? r.sharedMaterial.GetFloat(IntensityId) : 1f);
            foreach (var t in grown) { scales.Add(t.localScale); t.localScale = Vector3.zero; }
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Smooth(t / seconds);
                for (int i = 0; i < motes.Count; i++) if (motes[i] != null) { mpb.SetFloat(IntensityId, full[i] * k); motes[i].SetPropertyBlock(mpb); }
                for (int i = 0; i < grown.Count; i++) if (grown[i] != null) grown[i].localScale = scales[i] * k;
                yield return null;
            }
            foreach (var r in motes) if (r != null) r.SetPropertyBlock(null);
            for (int i = 0; i < grown.Count; i++) if (grown[i] != null) grown[i].localScale = scales[i];
        }

        /// <summary>The live bloom (A.2, first table): the room's last corruption was cured at <paramref name="origin"/>
        /// (room space). A wave from there wakes the room: flowers open as it reaches them, fireflies fade in, a small sound.
        /// The golem keeps control all the time; nothing is written on screen.</summary>
        public void Bloom(Vector2 origin, string sound, float volume)
        {
            StartCoroutine(BloomRoutine(origin, sound, volume));
        }

        IEnumerator BloomRoutine(Vector2 origin, string sound, float volume)
        {
            var b = cfg.bloom;
            float t0 = Time.time;
            // flowers (the biome's accents) on floor cells spread over the room, each opening when the wave reaches it
            var floors = room.FloorCells;
            int flowers = Mathf.RoundToInt(b.flowersPer10m * room.Grid.W / 10f);
            var open = new List<(Transform t, Vector3 scale, float at)>();
            for (int k = 0; k < flowers && floors != null && floors.Count > 0; k++)
            {
                var f = floors[Mathf.Abs(Mathf.FloorToInt(ProcMesh.Hash(k, 5, 17, room.Grid.W) * 997f)) % floors.Count];
                if (f.y + 1 >= room.Grid.H || room.Grid.At(f.x, f.y + 1) != '.') continue; // open air only (no doors, entities)
                var go = room.PutSlotModel("play.accents", "play.plants", k, new Vector3(f.x + 0.5f, f.y + 0.95f, 1.0f), 0.45f + 0.3f * Mathf.Abs(ProcMesh.Hash(k, 6, 17, 3)), k * 67f);
                if (go == null) continue;
                go.name = "BloomFlower";
                float d = Vector2.Distance(origin, new Vector2(f.x + 0.5f, f.y + 1f));
                open.Add((go.transform, go.transform.localScale, b.delay + d / Mathf.Max(0.1f, b.speed)));
                go.transform.localScale = Vector3.zero;
            }
            // fireflies, faded in from nothing
            var motes = new List<Renderer>();
            int n = Mathf.RoundToInt(b.firefliesPer10m * room.Grid.W / 10f);
            if (n > 0)
            {
                var sw = room.AddFireflies(new Vector3(room.Grid.W * 0.5f, room.Grid.H * 0.45f, 0f), n, Mathf.Max(3f, room.Grid.W * 0.45f));
                if (sw != null) foreach (var r in sw.GetComponentsInChildren<Renderer>()) motes.Add(r);
            }
            var mpb = new MaterialPropertyBlock();
            var full = new List<float>();
            foreach (var r in motes) { full.Add(r.sharedMaterial != null && r.sharedMaterial.HasProperty(IntensityId) ? r.sharedMaterial.GetFloat(IntensityId) : 1f); mpb.SetFloat(IntensityId, 0f); r.SetPropertyBlock(mpb); }
            bool sounded = false;
            float end = Mathf.Max(b.firefliesAt + b.firefliesFade, b.soundAt) + 0.1f;
            foreach (var o in open) end = Mathf.Max(end, o.at + b.flowerOpen + 0.1f);
            while (Time.time - t0 < end)
            {
                float t = Time.time - t0;
                foreach (var o in open) if (o.t != null) o.t.localScale = o.scale * Smooth((t - o.at) / Mathf.Max(0.01f, b.flowerOpen));
                float fk = Smooth((t - b.firefliesAt) / Mathf.Max(0.01f, b.firefliesFade));
                for (int i = 0; i < motes.Count; i++) if (motes[i] != null) { mpb.SetFloat(IntensityId, full[i] * fk); motes[i].SetPropertyBlock(mpb); }
                if (!sounded && t >= b.soundAt && !string.IsNullOrEmpty(sound))
                {
                    sounded = true;
                    var a = Nucleo.Audio.NucleoAudio.Current;
                    if (a != null && a.Has(sound)) a.Play(sound, room.transform.TransformPoint(new Vector3(origin.x, origin.y, 0f)), volume);
                }
                yield return null;
            }
            foreach (var o in open) if (o.t != null) o.t.localScale = o.scale;
            foreach (var r in motes) if (r != null) r.SetPropertyBlock(null);
        }

        static float Smooth(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }
    }
}
