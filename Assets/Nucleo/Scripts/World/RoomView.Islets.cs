using System.Collections.Generic;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>A rock islet taken out of the room's merged meshes so that it can break (L8's islet in phase 2,
    /// design/combate/jefes-mecanicas.md): its rock, front face, grass and the dressing on and under it, split into
    /// pieces by x; its support pillar; and a collider of its own. Nothing moves when it is taken out: every triangle
    /// keeps its place, so the room looks the same until the pieces are let go.</summary>
    public sealed class LooseIslet
    {
        /// <summary>The islet's cells (room cells, y up).</summary>
        public RectInt Cells;
        /// <summary>The pieces, left to right; each pivots at the middle of what it carries.</summary>
        public readonly List<Transform> Pieces = new();
        /// <summary>The support pillar under it (null if it had none).</summary>
        public Transform Pillar;
        /// <summary>The collider that holds the hero up while the islet is whole.</summary>
        public BoxCollider Solid;
        /// <summary>Rubble lumps that close the broken faces at the cuts between pieces (hidden until the break).</summary>
        public readonly List<GameObject> Caps = new();
        /// <summary>Room x of each cut between two pieces, left to right.</summary>
        public readonly List<float> Cuts = new();
    }

    public sealed partial class RoomView
    {
        /// <summary>Merged meshes of the room that run across islets: their islet triangles are cut out.</summary>
        static readonly HashSet<string> MergedIsletLayers = new() { "Rock", "RockFront", "Grass", "Supports" };
        /// <summary>Room children never taken with an islet: moving life, water, air and light.</summary>
        static readonly HashSet<string> KeepInRoom = new() { "Life", "DeepWater", "Fall", "Fog", "Drips", "Fireflies", "LightShaft", "CrystalRay", "CrystalGlow", "Col", "Vines" };

        /// <summary>
        /// Takes the islet at <paramref name="cells"/> out of the room as <paramref name="pieces"/> loose pieces: every
        /// triangle of the merged rock, front face and grass over it, and every small piece of dressing on it or hanging
        /// under it (down to <paramref name="lowestY"/>, the water's surface), go to the piece under them; the support
        /// pillar under it goes to its own object; the room's collider of those cells is replaced by the islet's own.
        /// </summary>
        public LooseIslet DetachIslet(RectInt cells, int pieces, float lowestY)
        {
            pieces = Mathf.Max(1, pieces);
            var li = new LooseIslet { Cells = cells };
            float x0 = cells.xMin, x1 = cells.xMax, w = x1 - x0;
            for (int k = 1; k < pieces; k++)
                li.Cuts.Add(x0 + w * k / pieces + 0.35f * ProcMesh.Hash(cells.x, k, 61, seed));
            int Bucket(float x) { int b = 0; while (b < li.Cuts.Count && x > li.Cuts[b]) b++; return b; }
            // the region the islet's dressing lives in: over its cells and a little past their sides, from the water up
            float rx0 = x0 - 0.8f, rx1 = x1 + 0.8f, ry0 = lowestY, ry1 = cells.yMax + 3.2f;
            bool InIslet(Vector3 p) => p.x >= rx0 && p.x <= rx1 && p.y >= ry0 && p.y <= ry1 && p.z >= -2.6f && p.z <= 4.6f;
            bool InPillar(Vector3 p) => p.x >= x0 - 1.2f && p.x <= x1 + 1.2f && p.y < cells.yMin + 0.6f;

            var pieceRoots = new Transform[pieces];
            var pieceParts = new List<(Transform part, int bucket)>();
            Transform pillarParts = null;
            var root = new GameObject($"LooseIslet_{cells.x}_{cells.y}").transform;
            root.SetParent(transform, false);
            for (int i = 0; i < pieces; i++)
            {
                pieceRoots[i] = new GameObject("IsletPiece" + i).transform;
                pieceRoots[i].SetParent(root, false);
            }
            var room = transform.worldToLocalMatrix;
            var log = new System.Text.StringBuilder();

            // 1. merged layers: cut the islet's triangles out (bucketed by piece), the pillar's into its own mesh
            foreach (Transform child in transform)
            {
                if (!MergedIsletLayers.Contains(child.name)) continue;
                var mf = child.GetComponent<MeshFilter>(); var mr = child.GetComponent<MeshRenderer>();
                if (mf == null || mr == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                bool pillar = child.name == "Supports";
                var toRoom = room * child.localToWorldMatrix;
                var cut = CutMesh(mf.sharedMesh, toRoom, c => pillar ? (InPillar(c) ? 0 : -1) : InIslet(c) ? Bucket(c.x) : -1, pillar ? 1 : pieces);
                for (int b = 0; b < cut.Length; b++)
                {
                    if (cut[b] == null) continue;
                    var go = new GameObject(child.name);
                    go.layer = child.gameObject.layer;
                    go.AddComponent<MeshFilter>().sharedMesh = cut[b];
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterials = mr.sharedMaterials;
                    r.shadowCastingMode = mr.shadowCastingMode; r.receiveShadows = mr.receiveShadows;
                    if (pillar) { pillarParts ??= new GameObject("IsletPillar").transform; pillarParts.SetParent(root, false); go.transform.SetParent(pillarParts, false); }
                    else pieceParts.Add((go.transform, b));
                }
            }

            // 2. small dressing (models on the top, hanging roots and stalactites): goes with the piece under it
            var moved = new HashSet<Transform>();
            foreach (Transform child in new List<Transform>(EnumerateChildren(transform)))
            {
                if (child == root || MergedIsletLayers.Contains(child.name) || KeepInRoom.Contains(child.name) || child.name.StartsWith("LooseIslet")) continue;
                var rs = child.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0) continue;
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                var c = transform.InverseTransformPoint(b.center);
                if (b.size.x > 4f || b.size.y > 5f) { if (InIslet(c)) log.Append(child.name).Append("(big) "); continue; }
                if (!InIslet(c) || rs[0] is ParticleSystemRenderer) continue;
                pieceParts.Add((child, Bucket(c.x)));
                moved.Add(child);
                log.Append(child.name).Append(' ');
            }

            // 3. pivots: each piece at the middle of what it carries (its rock), then its parts under it, in place
            for (int i = 0; i < pieces; i++)
            {
                float a = i == 0 ? x0 : li.Cuts[i - 1], z = i == pieces - 1 ? x1 : li.Cuts[i];
                pieceRoots[i].localPosition = new Vector3((a + z) * 0.5f, cells.center.y, 0f);
            }
            foreach (var (part, bucket) in pieceParts)
            {
                var pr = pieceRoots[Mathf.Clamp(bucket, 0, pieces - 1)];
                if (moved.Contains(part)) part.SetParent(pr, true);
                else { part.SetParent(pr, false); part.localPosition = -pr.localPosition; }
            }
            if (pillarParts != null)
            {
                // pivot at the pillar's middle, under the islet
                var pb = new Bounds(); bool any = false;
                foreach (var r in pillarParts.GetComponentsInChildren<Renderer>()) { if (!any) { pb = r.bounds; any = true; } else pb.Encapsulate(r.bounds); }
                var pc = transform.InverseTransformPoint(pb.center);
                foreach (Transform p in pillarParts) p.localPosition = -pc;
                pillarParts.localPosition = pc;
                li.Pillar = pillarParts;
            }
            for (int i = 0; i < pieces; i++) li.Pieces.Add(pieceRoots[i]);

            // 4. rubble that closes the broken faces at the cuts (shown when the pieces part)
            for (int k = 0; k < li.Cuts.Count; k++)
                for (int s = 0; s < 2; s++)
                {
                    var pr = pieceRoots[k + s];
                    var cap = new GameObject("IsletCap");
                    cap.transform.SetParent(pr, false);
                    cap.transform.localPosition = new Vector3(li.Cuts[k] - pr.localPosition.x + (s == 0 ? -0.12f : 0.12f), 0f, 0f);
                    cap.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(seed + 300 + k * 2 + s, new Vector3(0.55f, cells.height * 1.05f, 3.2f), 1, 0.3f, 0f);
                    cap.AddComponent<MeshRenderer>().sharedMaterial = kit.rock;
                    cap.SetActive(false);
                    li.Caps.Add(cap);
                }

            // 5. the collider: the room's box of these cells goes, the islet's own holds the hero up instead
            var want = new Bounds(transform.TransformPoint(new Vector3(cells.center.x, cells.center.y, 0.5f)), new Vector3(cells.width, cells.height, 3f));
            foreach (Transform child in transform)
                if (child.name == "Col" && child.TryGetComponent<BoxCollider>(out var bc) && bc.enabled
                    && Vector2.Distance(bc.bounds.center, want.center) < 0.05f && Vector2.Distance(bc.bounds.size, want.size) < 0.05f)
                    bc.enabled = false;
            var solid = new GameObject("IsletSolid");
            solid.transform.SetParent(root, false);
            solid.transform.localPosition = new Vector3(cells.center.x, cells.center.y, 0.5f);
            li.Solid = solid.AddComponent<BoxCollider>();
            li.Solid.size = new Vector3(cells.width, cells.height, 3f);
            Debug.Log($"[Room] islet {cells} loose: {pieces} pieces, pillar={(li.Pillar != null)}, dressing: {log}");
            return li;
        }

        static IEnumerable<Transform> EnumerateChildren(Transform t) { foreach (Transform c in t) yield return c; }

        /// <summary>Cuts the triangles <paramref name="bucketOf"/> sends to a bucket (0..<paramref name="buckets"/>-1; -1
        /// keeps it) out of <paramref name="mesh"/> into one new mesh per bucket, in room space (<paramref name="toRoom"/>).
        /// The source keeps only the rest. Returns null for an empty bucket.</summary>
        static Mesh[] CutMesh(Mesh mesh, Matrix4x4 toRoom, System.Func<Vector3, int> bucketOf, int buckets)
        {
            var verts = mesh.vertices; var normals = mesh.normals; var colors = mesh.colors;
            var uv0 = new List<Vector2>(); mesh.GetUVs(0, uv0);
            var uv1 = new List<Vector2>(); mesh.GetUVs(1, uv1);
            int n = verts.Length;
            var outV = new List<Vector3>[buckets]; var outN = new List<Vector3>[buckets]; var outC = new List<Color>[buckets];
            var outU0 = new List<Vector2>[buckets]; var outU1 = new List<Vector2>[buckets];
            var outT = new List<int>[buckets][];
            var map = new Dictionary<int, int>[buckets];
            int subs = mesh.subMeshCount;
            var keep = new List<int>[subs];
            for (int s = 0; s < subs; s++)
            {
                var tris = mesh.GetTriangles(s);
                keep[s] = new List<int>(tris.Length);
                for (int t = 0; t < tris.Length; t += 3)
                {
                    var c = toRoom.MultiplyPoint3x4((verts[tris[t]] + verts[tris[t + 1]] + verts[tris[t + 2]]) / 3f);
                    int b = bucketOf(c);
                    if (b < 0 || b >= buckets) { keep[s].Add(tris[t]); keep[s].Add(tris[t + 1]); keep[s].Add(tris[t + 2]); continue; }
                    if (outV[b] == null)
                    {
                        outV[b] = new(); outN[b] = new(); outC[b] = new(); outU0[b] = new(); outU1[b] = new();
                        outT[b] = new List<int>[subs]; for (int q = 0; q < subs; q++) outT[b][q] = new();
                        map[b] = new();
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        int vi = tris[t + k];
                        if (!map[b].TryGetValue(vi, out int ni))
                        {
                            ni = outV[b].Count; map[b][vi] = ni;
                            outV[b].Add(toRoom.MultiplyPoint3x4(verts[vi]));
                            if (normals.Length == n) outN[b].Add(toRoom.MultiplyVector(normals[vi]).normalized);
                            if (colors.Length == n) outC[b].Add(colors[vi]);
                            if (uv0.Count == n) outU0[b].Add(uv0[vi]);
                            if (uv1.Count == n) outU1[b].Add(uv1[vi]);
                        }
                        outT[b][s].Add(ni);
                    }
                }
            }
            var result = new Mesh[buckets];
            bool cutAny = false;
            for (int b = 0; b < buckets; b++)
            {
                if (outV[b] == null) continue;
                cutAny = true;
                var m = new Mesh { name = mesh.name + "_islet" + b };
                if (outV[b].Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(outV[b]);
                if (outN[b].Count == outV[b].Count) m.SetNormals(outN[b]);
                if (outC[b].Count == outV[b].Count) m.SetColors(outC[b]);
                if (outU0[b].Count == outV[b].Count) m.SetUVs(0, outU0[b]);
                if (outU1[b].Count == outV[b].Count) m.SetUVs(1, outU1[b]);
                m.subMeshCount = subs;
                for (int s = 0; s < subs; s++) m.SetTriangles(outT[b][s], s);
                m.RecalculateBounds();
                result[b] = m;
            }
            if (cutAny)
                for (int s = 0; s < subs; s++) mesh.SetTriangles(keep[s], s);
            return result;
        }
    }
}
