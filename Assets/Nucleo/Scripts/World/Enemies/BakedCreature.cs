using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Nucleo.World.Enemies
{
    /// <summary>
    /// A creature baked by tools/art/bake_creature.py (Assets/Art/Models/Creatures/*.bytes): its skeletal animations as
    /// one mesh per frame, shared by every instance (loaded once per asset). Submeshes keep the source material names so
    /// each enemy maps them to its own palette.
    /// </summary>
    public sealed class BakedModel
    {
        /// <summary>One animation: its frames (meshes and raw positions) and frame rate.</summary>
        public sealed class Clip
        {
            /// <summary>Clip name ("idle", "walk", "fly", "attack", "hit", "death").</summary>
            public string name;
            /// <summary>Frames per second of the bake.</summary>
            public float fps;
            /// <summary>One mesh per frame.</summary>
            public Mesh[] meshes;
            /// <summary>Positions per frame (model units), for points that ride on the body.</summary>
            public Vector3[][] positions;
            /// <summary>Length in seconds.</summary>
            public float Length => meshes.Length / Mathf.Max(1f, fps);
        }

        /// <summary>Source material name of each submesh.</summary>
        public string[] Materials { get; private set; }
        /// <summary>Clips by name.</summary>
        public readonly Dictionary<string, Clip> Clips = new();
        // Meshes die with the scene if it is reloaded; then the model is parsed again.
        bool FirstMeshAlive { get { foreach (var c in Clips.Values) return c.meshes.Length > 0 && c.meshes[0] != null; return false; } }

        /// <summary>Bounds of the first frame of the first clip (the rest pose), model units.</summary>
        public Bounds RestBounds { get; private set; }

        static readonly Dictionary<TextAsset, BakedModel> Cache = new();

        /// <summary>The model of <paramref name="asset"/> (parsed once).</summary>
        public static BakedModel Get(TextAsset asset)
        {
            if (asset == null) return null;
            if (Cache.TryGetValue(asset, out var m) && m.Materials != null && m.Clips.Count > 0 && m.FirstMeshAlive) return m;
            m = Parse(asset.bytes, asset.name);
            Cache[asset] = m;
            return m;
        }

        static string Str(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));

        static BakedModel Parse(byte[] data, string name)
        {
            var model = new BakedModel();
            using var r = new BinaryReader(new MemoryStream(data));
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "NVA1") throw new InvalidDataException(name + ": not a baked creature");
            int subs = r.ReadInt32();
            var mats = new string[subs];
            var indices = new int[subs][];
            for (int s = 0; s < subs; s++)
            {
                mats[s] = Str(r);
                int n = r.ReadInt32();
                indices[s] = new int[n];
                for (int i = 0; i < n; i++) indices[s][i] = r.ReadInt32();
            }
            int vc = r.ReadInt32();
            var lo = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var size = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) / 65535f;
            int clips = r.ReadInt32();
            bool first = true;
            for (int c = 0; c < clips; c++)
            {
                var clip = new Clip { name = Str(r), fps = r.ReadSingle() };
                int frames = r.ReadInt32();
                clip.meshes = new Mesh[frames];
                clip.positions = new Vector3[frames][];
                for (int f = 0; f < frames; f++)
                {
                    var p = new Vector3[vc];
                    for (int v = 0; v < vc; v++)
                        p[v] = new Vector3(lo.x + r.ReadUInt16() * size.x, lo.y + r.ReadUInt16() * size.y, lo.z + r.ReadUInt16() * size.z);
                    var mesh = new Mesh { name = $"{name}_{clip.name}_{f}" };
                    if (vc > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.SetVertices(p);
                    mesh.subMeshCount = subs;
                    for (int s = 0; s < subs; s++) mesh.SetTriangles(indices[s], s);
                    mesh.RecalculateNormals(); // the source vertices are split at hard edges: faces stay flat
                    mesh.RecalculateBounds();
                    clip.meshes[f] = mesh; clip.positions[f] = p;
                    if (first) { model.RestBounds = mesh.bounds; first = false; }
                }
                model.Clips[clip.name] = clip;
            }
            model.Materials = mats;
            return model;
        }
    }

    /// <summary>Plays a <see cref="BakedModel"/>'s clips on a mesh filter (looping or once, holding the last frame).</summary>
    public sealed class BakedPlayer
    {
        readonly BakedModel model;
        readonly MeshFilter filter;
        BakedModel.Clip clip;
        float t;
        bool loop;

        /// <summary>The clip playing.</summary>
        public string ClipName => clip?.name;
        /// <summary>True when a one-shot clip has reached its last frame.</summary>
        public bool Finished => clip != null && !loop && t >= clip.Length;
        /// <summary>The frame shown.</summary>
        public int Frame { get; private set; }
        /// <summary>Playback speed multiplier.</summary>
        public float Speed = 1f;

        /// <summary>Plays on <paramref name="target"/>.</summary>
        public BakedPlayer(BakedModel m, MeshFilter target) { model = m; filter = target; }

        /// <summary>True if the model has a clip called <paramref name="name"/>.</summary>
        public bool Has(string name) => model.Clips.ContainsKey(name);

        /// <summary>Starts <paramref name="name"/> (no-op if it is already the looping clip and <paramref name="restart"/> is false).</summary>
        public void Play(string name, bool looping, bool restart = false, float startPhase = 0f)
        {
            if (!model.Clips.TryGetValue(name, out var c)) return;
            if (c == clip && !restart && loop == looping) return;
            clip = c; loop = looping; t = startPhase * c.Length;
            Apply();
        }

        /// <summary>Advances the clock.</summary>
        public void Tick(float dt) { if (clip == null) return; t += dt * Speed; Apply(); }

        void Apply()
        {
            int n = clip.meshes.Length;
            int f = Mathf.FloorToInt(t * clip.fps);
            Frame = loop ? ((f % n) + n) % n : Mathf.Clamp(f, 0, n - 1);
            filter.sharedMesh = clip.meshes[Frame];
        }

        /// <summary>Position of vertex <paramref name="v"/> in the frame shown (model units).</summary>
        public Vector3 Vertex(int v) => clip.positions[Frame][v];
    }
}
