using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// A deer of the cured Bosque (design/narrativa/mundo-vivo.md A.3, fauna; an echo of the Guardian doe): a flat
    /// pixel-art silhouette standing still on the Lejos band's hill, grazing, that lifts its head when the golem passes
    /// within <c>liftRange</c> in x, and now and then on its own. No collider, no light of its own; one alpha-clipped
    /// quad (1 draw call). The two frames are pixel art in mundo-vivo.json (<c>deer</c>).
    /// </summary>
    public sealed class ForestDeer : MonoBehaviour
    {
        LivingDeerDef def; Material mat; Texture2D grazing, headUp;
        float timer, hold; bool up;

        /// <summary>Puts one deer in <paramref name="room"/> (seeded by the room id).</summary>
        public static ForestDeer Spawn(RoomView room, LivingDeerDef d, int seed)
        {
            if (room.MaskedMaterial == null || d.grazing == null || d.grazing.Length == 0) return null;
            int w = d.grazing[0].Length, h = d.grazing.Length;
            float r = Mathf.Abs(ProcMesh.Hash(seed, 3, 5, 7));
            float x = Mathf.Lerp(room.Grid.W * 0.2f, room.Grid.W * 0.8f, r);
            var spot = room.FarSpot(x, 0.35f + 0.3f * Mathf.Abs(ProcMesh.Hash(seed, 4, 5, 7)));
            var go = new GameObject("Deer");
            go.transform.SetParent(room.transform, false);
            go.transform.localPosition = new Vector3(x, spot.x - 0.15f, spot.y);
            float hm = d.height, wm = hm * w / h;
            int face = ProcMesh.Hash(seed, 6, 5, 7) > 0f ? 1 : -1;
            var mesh = new Mesh { name = "DeerQuad" };
            mesh.vertices = new[] { new Vector3(-wm / 2, 0, 0), new Vector3(wm / 2, 0, 0), new Vector3(-wm / 2, hm, 0), new Vector3(wm / 2, hm, 0) };
            float u0 = face > 0 ? 0f : 1f, u1 = 1f - u0;
            mesh.uv = new[] { new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u0, 1), new Vector2(u1, 1) };
            mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var deer = go.AddComponent<ForestDeer>();
            deer.def = d;
            deer.grazing = Frame(d.grazing); deer.headUp = Frame(d.headUp);
            var c = ColorUtility.TryParseHtmlString("#" + d.color, out var cc) ? cc : new Color(0.08f, 0.14f, 0.12f);
            deer.mat = new Material(room.MaskedMaterial);
            foreach (var p in new[] { "_ColShadow", "_ColMid", "_ColLight", "_ColHigh" }) deer.mat.SetColor(p, c);
            deer.mat.SetFloat("_Sway", 0f); deer.mat.SetColor("_Emission", Color.black); deer.mat.SetFloat("_NoOutline", 1f);
            deer.mat.SetTexture("_MainTex", deer.grazing);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = deer.mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            deer.timer = d.liftEvery * (0.3f + 0.7f * r);
            return deer;
        }

        static Texture2D Frame(string[] rows)
        {
            if (rows == null || rows.Length == 0) return null;
            int w = rows[0].Length, h = rows.Length;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "DeerFrame" };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool on = x < rows[y].Length && rows[y][x] == '#';
                    px[(h - 1 - y) * w + x] = on ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            t.SetPixels32(px); t.Apply(false, true);
            return t;
        }

        void Update()
        {
            if (def == null || mat == null) return;
            var g = ZoneGame.Current;
            bool near = g != null && Mathf.Abs(g.PlayerPosition.x - transform.position.x) < def.liftRange;
            timer -= Time.deltaTime;
            if (timer <= 0f) { hold = def.liftHold; timer = def.liftEvery * (0.7f + 0.6f * Mathf.Abs(Mathf.Sin(Time.time * 1.7f))); }
            if (hold > 0f) hold -= Time.deltaTime;
            bool want = near || hold > 0f;
            if (want != up) { up = want; mat.SetTexture("_MainTex", up && headUp != null ? headUp : grazing); }
        }

        void OnDestroy()
        {
            if (grazing != null) Destroy(grazing);
            if (headUp != null) Destroy(headUp);
            if (mat != null) Destroy(mat);
        }
    }
}
