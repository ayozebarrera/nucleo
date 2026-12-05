using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The zone wave (design/narrativa/mundo-vivo.md A.2, "El momento de curar una zona"): a thin ring of light in the
    /// zone's colour that leaves the boss's body at <c>zoneWave.speed</c> m/s, <c>zoneWave.width</c> game pixels wide,
    /// and fades out at the edge of the screen. One annulus mesh rebuilt each frame (64 segments, 1 draw call), drawn
    /// with the light shader's flat glow; nothing collides with it. Destroys itself when done.
    /// </summary>
    public sealed class ZoneWaveRing : MonoBehaviour
    {
        const int Segments = 64;
        Mesh mesh; Material mat; Color color;
        float speed, width, maxRadius, radius, intensity;
        readonly Vector3[] verts = new Vector3[Segments * 2];

        /// <summary>Starts a ring at <paramref name="center"/> (world). <paramref name="widthM"/> is its width in
        /// metres, <paramref name="maxR"/> the radius at which it is gone (the screen's edge).</summary>
        public static ZoneWaveRing Spawn(Vector3 center, Material glow, Color c, float speedMs, float widthM, float maxR, float glowK)
        {
            var go = new GameObject("ZoneWaveRing");
            go.transform.position = center;
            var r = go.AddComponent<ZoneWaveRing>();
            r.color = c; r.speed = Mathf.Max(0.1f, speedMs); r.width = Mathf.Max(0.01f, widthM); r.maxRadius = Mathf.Max(1f, maxR); r.intensity = glowK;
            r.mat = new Material(glow);
            r.mat.SetFloat("_Mote", 2f); // flat glow: every uv at the centre
            r.mat.SetColor("_Color", c);
            r.mat.SetFloat("_Intensity", glowK);
            r.Build();
            return r;
        }

        void Build()
        {
            mesh = new Mesh { name = "ZoneWaveRing" };
            var uv = new Vector2[Segments * 2];
            var tris = new int[Segments * 6];
            for (int i = 0; i < Segments; i++)
            {
                uv[i * 2] = uv[i * 2 + 1] = new Vector2(0.5f, 0.5f);
                int a = i * 2, b = ((i + 1) % Segments) * 2;
                tris[i * 6] = a; tris[i * 6 + 1] = b; tris[i * 6 + 2] = a + 1;
                tris[i * 6 + 3] = a + 1; tris[i * 6 + 4] = b; tris[i * 6 + 5] = b + 1;
            }
            Shape(0.01f);
            mesh.vertices = verts; mesh.uv = uv; mesh.triangles = tris;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * maxRadius * 2.2f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Shape(float r)
        {
            for (int i = 0; i < Segments; i++)
            {
                float t = i * Mathf.PI * 2f / Segments;
                var d = new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0f);
                verts[i * 2] = d * r; verts[i * 2 + 1] = d * (r + width);
            }
        }

        void Update()
        {
            radius += speed * Time.deltaTime;
            if (radius >= maxRadius) { Destroy(gameObject); return; }
            Shape(radius);
            mesh.vertices = verts;
            // full until the last third of the way, then out by the edge of the screen
            float k = 1f - Mathf.Clamp01((radius / maxRadius - 0.66f) / 0.34f);
            mat.SetFloat("_Intensity", intensity * k);
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (mat != null) Destroy(mat);
        }
    }
}
