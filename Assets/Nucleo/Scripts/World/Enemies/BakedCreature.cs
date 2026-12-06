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
            /// <summary>Smooth (welded) normals per frame, for growths that stick out of the body.</summary>
            public Vector3[][] normals;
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
                clip.normals = new Vector3[frames][];
                for (int f = 0; f < frames; f++)
                {
                    var p = new Vector3[vc];
                    var key = new long[vc];
                    for (int v = 0; v < vc; v++)
                    {
                        long qx = r.ReadUInt16(), qy = r.ReadUInt16(), qz = r.ReadUInt16();
                        key[v] = qx | (qy << 16) | (qz << 32); // quantised: split copies of a vertex share it exactly
                        p[v] = new Vector3(lo.x + qx * size.x, lo.y + qy * size.y, lo.z + qz * size.z);
                    }
                    var mesh = new Mesh { name = $"{name}_{clip.name}_{f}" };
                    if (vc > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.SetVertices(p);
                    mesh.subMeshCount = subs;
                    for (int s = 0; s < subs; s++) mesh.SetTriangles(indices[s], s);
                    mesh.RecalculateNormals(); // the source vertices are split at hard edges: faces stay flat
                    var smooth = SmoothNormals(p, key, indices);
                    mesh.SetUVs(2, smooth); // the outline hull (NucleoToon _HullWidth) pushes out along these
                    mesh.RecalculateBounds();
                    clip.meshes[f] = mesh; clip.positions[f] = p; clip.normals[f] = smooth;
                    if (first) { model.RestBounds = mesh.bounds; first = false; }
                }
                model.Clips[clip.name] = clip;
            }
            model.Materials = mats;
            return model;
        }

        // Area-weighted face normals summed per welded position, so every split copy of a vertex gets the same normal.
        static Vector3[] SmoothNormals(Vector3[] p, long[] key, int[][] indices)
        {
            var sum = new Dictionary<long, Vector3>(p.Length);
            void Add(int v, Vector3 n) => sum[key[v]] = sum.TryGetValue(key[v], out var s) ? s + n : n;
            foreach (var idx in indices)
                for (int i = 0; i + 2 < idx.Length; i += 3)
                {
                    int a = idx[i], b = idx[i + 1], c = idx[i + 2];
                    var n = Vector3.Cross(p[b] - p[a], p[c] - p[a]);
                    Add(a, n); Add(b, n); Add(c, n);
                }
            var o = new Vector3[p.Length];
            for (int v = 0; v < p.Length; v++) o[v] = sum.TryGetValue(key[v], out var s) ? s.normalized : Vector3.up;
            return o;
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
        /// <summary>Where the current clip is, 0..1 of its length (wrapped when it loops).</summary>
        public float Phase => clip == null ? 0f : loop ? Mathf.Repeat(t / clip.Length, 1f) : Mathf.Clamp01(t / clip.Length);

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

        /// <summary>Shows the current clip at <paramref name="phase"/> (0..1 of its length): a pose driven by the
        /// enemy's own timing (the sentinel's leg drawn back through its telegraph). Set <see cref="Speed"/> to 0 to hold it.</summary>
        public void Seek(float phase) { if (clip == null) return; t = Mathf.Clamp01(phase) * clip.Length * 0.999f; Apply(); }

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

        /// <summary>Smooth normal of vertex <paramref name="v"/> in the frame shown.</summary>
        public Vector3 Normal(int v) => clip.normals[Frame][v];

        /// <summary>The mesh shown.</summary>
        public Mesh Mesh => clip?.meshes[Frame];
    }
}
