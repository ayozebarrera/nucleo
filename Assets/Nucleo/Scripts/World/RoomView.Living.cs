using System.Collections.Generic;
using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// What a room's life state asks of the build (design/narrativa/mundo-vivo.md A): density factors per layer slot and
    /// the fauna of the cured zone. Set on <see cref="RoomKit.look"/> before <see cref="RoomView.Build"/>.
    /// </summary>
    public sealed class RoomLook
    {
        /// <summary>The state and level the room is built at.</summary>
        public LivingWorld.Look Look;
        /// <summary>Density factor per slot id (missing = 1).</summary>
        public Dictionary<string, float> Scales = new();
        /// <summary>Ambient critters (vida.json) in a corrupt room.</summary>
        public bool CorruptCritters = true;
        readonly Dictionary<string, BiomeSlot> scaled = new();

        /// <summary><paramref name="s"/> with its density scaled for this room (a copy; the biome's own is untouched).</summary>
        public BiomeSlot Scaled(BiomeSlot s, string id)
        {
            if (s == null || Scales == null || !Scales.TryGetValue(id, out float k) || Mathf.Approximately(k, 1f)) return s;
            if (scaled.TryGetValue(id, out var c) && c != null) return c;
            c = JsonUtility.FromJson<BiomeSlot>(JsonUtility.ToJson(s));
            c.density = s.density * k;
            scaled[id] = c;
            return c;
        }

        /// <summary>The fauna of the room: an alive room adds the cured species; a corrupt one may have none.</summary>
        public LifeBiome LifeOf(LifeBiome b)
        {
            if (b == null) return null;
            if (Look.State == RoomLifeState.Alive) return b.Alive();
            if (Look.State == RoomLifeState.Corrupt && !CorruptCritters) return null;
            return b;
        }
    }

    // Helpers the living world's view (RoomRevival) needs from the room it dresses, kept apart from RoomView/RoomDressing.
    public sealed partial class RoomView
    {
        /// <summary>Walkable tops of the room (rock cells with air above), room space; valid after Build.</summary>
        public IReadOnlyList<Vector2Int> FloorCells => floors;

        /// <summary>Places a model of the biome's slot <paramref name="slotId"/> (falls back to <paramref name="fallbackSlot"/>
        /// when the biome has none) at <paramref name="local"/> (room space), <paramref name="height"/> m tall. Null if
        /// the slot has no model.</summary>
        public GameObject PutSlotModel(string slotId, string fallbackSlot, int pick, Vector3 local, float height, float yaw, Material over = null)
        {
            var s = kit.biome?.Find(slotId);
            if (s == null || s.models == null || s.models.Length == 0) s = kit.biome?.Find(fallbackSlot);
            if (s == null || s.models == null || s.models.Length == 0) return null;
            return PutModelMapped(s.models[Mathf.Abs(pick) % s.models.Length], local, height, yaw, over != null ? _ => over : MapFor(s));
        }

        /// <summary>A copy of the slot's material recoloured with <paramref name="ramp"/> (shadow, mid, light, high) and a
        /// faint glow of its light tone: young growth that reads against the zone's own darker plants.</summary>
        public Material RampedSlotMaterial(string slotId, string[] ramp, float glow)
        {
            var s = kit.biome?.Find(slotId);
            if (s == null || ramp == null || ramp.Length < 4) return null;
            var m = new Material(M(s.material));
            m.SetColor("_ColShadow", Nucleo.Rendering.NucleoPalette.Hex(ramp[0])); m.SetColor("_ColMid", Nucleo.Rendering.NucleoPalette.Hex(ramp[1]));
            m.SetColor("_ColLight", Nucleo.Rendering.NucleoPalette.Hex(ramp[2])); m.SetColor("_ColHigh", Nucleo.Rendering.NucleoPalette.Hex(ramp[3]));
            if (glow > 0f) m.SetColor("_Emission", Nucleo.Rendering.NucleoPalette.Hex(ramp[2]) * glow);
            return m;
        }

        /// <summary>A copy of the game's flower material (masked flower cards) with <paramref name="ramp"/> (stem, petal
        /// shadow, petal, petal light) and a glow of the petal tone.</summary>
        public Material FlowerMaterial(string[] ramp, float glow)
        {
            if (kit.flowers == null || ramp == null || ramp.Length < 4) return null;
            var m = new Material(kit.flowers);
            m.SetColor("_ColShadow", Nucleo.Rendering.NucleoPalette.Hex(ramp[0])); m.SetColor("_ColMid", Nucleo.Rendering.NucleoPalette.Hex(ramp[1]));
            m.SetColor("_ColLight", Nucleo.Rendering.NucleoPalette.Hex(ramp[2])); m.SetColor("_ColHigh", Nucleo.Rendering.NucleoPalette.Hex(ramp[3]));
            if (glow > 0f) m.SetColor("_Emission", Nucleo.Rendering.NucleoPalette.Hex(ramp[1]) * glow);
            return m;
        }

        /// <summary>Places model <paramref name="model"/> at <paramref name="local"/> (room space), every part drawn with
        /// <paramref name="mat"/>. Null if the model is not in the kit.</summary>
        public GameObject PutNamedModel(string model, Vector3 local, float height, float yaw, Material mat) =>
            PutModelMapped(model, local, height, yaw, _ => mat);

        /// <summary>A cloud of <paramref name="n"/> camera-facing motes of the light shader around <paramref name="local"/>
        /// (room space), spread <paramref name="spread"/> (x, y) m, drawn with <paramref name="m"/> (its mode decides
        /// how they move: 1 drift, 3 fall, 5 rise).</summary>
        public GameObject AddMotes(Vector3 local, int n, Vector2 spread, Material m, int salt)
        {
            var mesh = MoteMesh(n, salt, 0f, 1f);
            var v = mesh.vertices; var c = new List<Vector4>(); mesh.GetUVs(1, c);
            for (int i = 0; i < v.Length; i++)
            {
                int k = i / 4;
                var p = local + new Vector3(ProcMesh.Hash(k, 1, salt, seed) * spread.x, ProcMesh.Hash(k, 2, salt, seed) * spread.y, -0.6f + 0.4f * ProcMesh.Hash(k, 3, salt, seed));
                v[i] = p; c[i] = new Vector4(p.x, p.y, p.z, c[i].w);
            }
            mesh.vertices = v; mesh.SetUVs(1, c);
            mesh.bounds = new Bounds(local, new Vector3(spread.x * 2f + 4f, spread.y * 2f + 30f, 4f));
            return Put("Motes", mesh, m, default, false);
        }

        /// <summary>Where a thing of the Lejos band stands at room-space x: the top of the band's hill (y) and a depth
        /// inside the band (z) for <paramref name="r"/> 0..1.</summary>
        public Vector2 FarSpot(float x, float r) => new Vector2(BandTop(1, x), BandDepth(1, r));

        /// <summary>The material masked flower cards use (alpha-clipped toon), to copy.</summary>
        public Material MaskedMaterial => kit.flowers;

        /// <summary>The room's falling-leaf and mote materials (copies are made from them).</summary>
        public Material LeafFallMaterial => kit.leafFall;
        /// <summary>The room's light-shader material (motes, glows).</summary>
        public Material LightMaterial => kit.waterfall;
        /// <summary>The room's ceiling-drop material.</summary>
        public Material DripMaterial => kit.drip;

        /// <summary>True if the biome's slot <paramref name="slotId"/> has models to place.</summary>
        public bool HasSlotModels(string slotId)
        {
            var s = kit.biome?.Find(slotId);
            return s != null && s.models != null && s.models.Length > 0;
        }

        /// <summary>A small cloud of the room's fireflies over the whole room width at <paramref name="local"/>.</summary>
        public GameObject AddFireflies(Vector3 local, int n, float spread) => AddFireflyCluster(local, n, spread);

        /// <summary>The floor height (room space) under cell column <paramref name="x"/> at or below row <paramref name="y"/>,
        /// or -1 if the column has no floor there.</summary>
        public float FloorBelow(int x, int y)
        {
            for (int cy = Mathf.Min(y, Grid.H - 2); cy >= 0; cy--)
                if (IsRock(Grid.At(x, cy)) && !IsRock(Grid.At(x, cy + 1))) return cy + 1f;
            return -1f;
        }
    }
}
