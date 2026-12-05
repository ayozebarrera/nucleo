using Nucleo.Gameplay;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// L8's breaking islet (design/combate/jefes-mecanicas.md, L8; rules in <see cref="SerpentIsletBreak"/>), on a
    /// <see cref="LooseIslet"/> the room gave up. Warning: zigzag cracks of the lake's crystal light open down its face
    /// along the lines where it will part (in three steps, like every glow of the game), it trembles harder and sags,
    /// grit and pebbles drop from its underside into the water. Break: the middle piece drops first and the outer ones
    /// tip in after it, all under gravity, each with a splash where it meets the water, slowed and sinking out of sight
    /// under it; the pillar under the islet gives way and sinks. Nothing hangs in the air.
    /// </summary>
    public sealed class IsletBreakView : MonoBehaviour
    {
        /// <summary>Fall of the pieces in the air and their drag and sinking speed in the water.</summary>
        const float Gravity = 24f, WaterGravity = 5f, WaterDrag = 4f, SinkMax = 3.2f, PillarGravity = 10f;

        ZoneGame game;
        LooseIslet li;
        float surface, gritT, life;
        string splashSound;
        Material rockMat;
        Vector3[] basePos, vel;
        float[] delay, spin, angle;
        bool[] inWater;
        Transform[][] seams;
        Vector3 pillarBase; float pillarV, pillarTilt, pillarTop; bool pillarSplashed;
        IsletPhase shown = IsletPhase.Whole;
        int seed;

        /// <summary>Takes charge of <paramref name="islet"/> over water at <paramref name="waterSurface"/>.
        /// <paramref name="crack"/> lights the cracks; <paramref name="rock"/> is for the pebbles.</summary>
        public void Build(ZoneGame g, LooseIslet islet, float waterSurface, Material crack, Material rock, string splash, int sd)
        {
            game = g; li = islet; surface = waterSurface; rockMat = rock; splashSound = splash; seed = sd;
            int n = li.Pieces.Count;
            basePos = new Vector3[n]; vel = new Vector3[n]; delay = new float[n]; spin = new float[n]; angle = new float[n]; inWater = new bool[n];
            float mid = (n - 1) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                basePos[i] = li.Pieces[i].localPosition;
                // the middle gives way first, the outer pieces tip in after it
                delay[i] = Mathf.Abs(i - mid) * 0.09f;
                float side = i < mid - 0.1f ? -1f : i > mid + 0.1f ? 1f : (ProcMesh.Hash(seed, i, 3, 7) >= 0f ? 1f : -1f) * 0.35f;
                spin[i] = side; // sign and share of the tip: the inner edge drops (left piece turns clockwise)
                vel[i] = new Vector3(side * 0.35f, 0f, 0f);
            }
            if (li.Pillar != null)
            {
                pillarBase = li.Pillar.localPosition;
                foreach (var r in li.Pillar.GetComponentsInChildren<Renderer>()) pillarTop = Mathf.Max(pillarTop, r.bounds.max.y - li.Pillar.position.y);
            }
            // cracks: a zigzag of three glowing seams down the front face at each cut, on the piece left of it
            float top = li.Cells.yMax, h = li.Cells.height;
            seams = new Transform[li.Cuts.Count][];
            for (int k = 0; k < li.Cuts.Count; k++)
            {
                var host = li.Pieces[k];
                seams[k] = new Transform[3];
                float x = li.Cuts[k], y = top + 0.05f;
                for (int j = 0; j < 3; j++)
                {
                    float len = h * 0.42f + 0.06f * j, lean = (j % 2 == 0 ? 1f : -1f) * (24f + 8f * ProcMesh.Hash(seed, k, j, 5));
                    var go = new GameObject("IsletCrack");
                    go.transform.SetParent(host, false);
                    // the seam hangs down from (x, y) at its lean: a spike points up, so turn it over
                    go.transform.localPosition = new Vector3(x, y, -2.0f) - host.localPosition;
                    go.transform.localRotation = Quaternion.Euler(0f, 0f, 180f + lean);
                    go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Spike(seed + k * 7 + j, len, 0.14f);
                    go.AddComponent<MeshRenderer>().sharedMaterial = crack;
                    go.transform.localScale = new Vector3(1f, 0f, 1f);
                    seams[k][j] = go.transform;
                    var dir = Quaternion.Euler(0f, 0f, lean) * Vector3.down;
                    x += dir.x * len; y += dir.y * len;
                }
            }
        }

        /// <summary>Shows the break at <paramref name="phase"/>, <paramref name="t"/> s into it.</summary>
        public void Show(IsletPhase phase, float t, float crackK, float dt)
        {
            if (li == null) return;
            life += dt;
            if (phase != shown) Enter(phase);
            shown = phase;
            switch (phase)
            {
                case IsletPhase.Whole:
                    for (int i = 0; i < li.Pieces.Count; i++) li.Pieces[i].localPosition = basePos[i];
                    break;
                case IsletPhase.Warning:
                    Warn(crackK, dt);
                    break;
                case IsletPhase.Falling:
                    Fall(t, dt);
                    break;
            }
        }

        void Enter(IsletPhase phase)
        {
            var center = transform.TransformPoint(new Vector3(li.Cells.center.x, li.Cells.yMax, 0f));
            switch (phase)
            {
                case IsletPhase.Warning:
                    game.Shake(0.12f);
                    Sfx("rockfall_far_1", 0.8f, center);
                    break;
                case IsletPhase.Falling:
                    if (li.Solid != null) li.Solid.enabled = false;
                    foreach (var c in li.Caps) c.SetActive(true);
                    game.Shake(0.3f);
                    Sfx("wall_break", 0.9f, center);
                    // a shower of rock bits from the cracks and the underside (solid stones under gravity: no dust cloud
                    // left hanging in the air)
                    for (int i = 0; i < 8; i++)
                    {
                        float x = i < li.Cuts.Count * 2 ? li.Cuts[i / 2] + (i % 2 == 0 ? -0.15f : 0.15f) : Mathf.Lerp(li.Cells.xMin + 0.3f, li.Cells.xMax - 0.3f, (i - li.Cuts.Count * 2) / 3f);
                        Pebble(transform.TransformPoint(new Vector3(x, i < li.Cuts.Count * 2 ? li.Cells.yMax - 0.2f : li.Cells.yMin, -1.7f)), 0.18f + 0.07f * (i % 3));
                    }
                    break;
                case IsletPhase.Gone:
                    foreach (var p in li.Pieces) p.gameObject.SetActive(false);
                    if (li.Pillar != null) li.Pillar.gameObject.SetActive(false);
                    break;
                case IsletPhase.Whole:
                    // called off (the serpent was beaten while it cracked): it settles, the cracks go dark
                    foreach (var row in seams) foreach (var s in row) s.localScale = new Vector3(1f, 0f, 1f);
                    break;
            }
        }

        void Warn(float k, float dt)
        {
            // cracks open in three steps
            float step = Mathf.Ceil(k * 3f) / 3f;
            foreach (var row in seams)
                for (int j = 0; j < row.Length; j++)
                    row[j].localScale = new Vector3(1f, step >= (j + 1) / 3f - 0.01f ? 1f : 0f, 1f);
            // it trembles harder and harder and sags a little at the end (the pillar gives first)
            float amp = 0.02f + 0.05f * k, sag = 0.08f * k * k;
            for (int i = 0; i < li.Pieces.Count; i++)
            {
                var s = new Vector3(Mathf.Sin(life * (43f + 7f * i)), Mathf.Sin(life * (31f + 5f * i)) * 0.4f, 0f) * amp;
                li.Pieces[i].localPosition = basePos[i] + s + Vector3.down * sag * (i == li.Pieces.Count / 2 ? 1.4f : 1f);
            }
            if (li.Pillar != null) li.Pillar.localPosition = pillarBase + new Vector3(Mathf.Sin(life * 37f) * amp * 0.5f, -sag, 0f);
            // grit off the underside: dust and pebbles into the water
            gritT -= dt;
            if (gritT <= 0f)
            {
                gritT = Mathf.Lerp(0.22f, 0.08f, k);
                float x = Mathf.Lerp(li.Cells.xMin + 0.4f, li.Cells.xMax - 0.4f, 0.5f + 0.5f * Mathf.Sin(life * 91.7f));
                var at = transform.TransformPoint(new Vector3(x, li.Cells.yMin - 0.05f, -0.4f));
                Pebble(at, 0.12f + 0.12f * k);
            }
        }

        void Pebble(Vector3 at, float size)
        {
            var go = new GameObject("IsletPebble");
            go.transform.position = at;
            go.AddComponent<MeshFilter>().sharedMesh = ProcMesh.Rock(seed + (int)(life * 100f) + (int)(at.x * 37f), Vector3.one * size, 1, 0.3f);
            go.AddComponent<MeshRenderer>().sharedMaterial = rockMat;
            go.AddComponent<IsletPebble>().Init(surface, new Vector3(Mathf.Sin(life * 17f + at.x * 3f) * 0.6f, -0.5f, 0f));
        }

        void Fall(float t, float dt)
        {
            for (int i = 0; i < li.Pieces.Count; i++)
            {
                var p = li.Pieces[i];
                if (!p.gameObject.activeSelf || t < delay[i]) continue;
                var w = transform.TransformPoint(p.localPosition);
                if (!inWater[i] && w.y < surface)
                {
                    inWater[i] = true;
                    game.Fx.Play("drip-splash", new Vector3(w.x, surface, 0f), 2.2f, i % 2 == 0, -1.1f);
                    game.Fx.Play("drip-splash", new Vector3(w.x + 1.1f, surface, 0f), 1.4f, i % 2 != 0, -1.1f);
                    Sfx(splashSound, 0.55f, w);
                    if (i == li.Pieces.Count / 2) game.Shake(0.12f);
                }
                if (inWater[i])
                {
                    vel[i] *= Mathf.Exp(-WaterDrag * dt);
                    vel[i].y = Mathf.Max(vel[i].y - WaterGravity * dt, -SinkMax);
                    angle[i] += spin[i] * 25f * dt;
                }
                else
                {
                    vel[i].y -= Gravity * dt;
                    // the tip speeds up as it goes (pivoting off its neighbour), then it tumbles
                    angle[i] += spin[i] * Mathf.Min(140f, 30f + 260f * (t - delay[i])) * dt;
                }
                p.localPosition += vel[i] * dt;
                p.localRotation = Quaternion.Euler(0f, 0f, -angle[i]);
                if (w.y < surface - 6f) p.gameObject.SetActive(false); // out of sight, deep in the lake
            }
            if (li.Pillar != null && li.Pillar.gameObject.activeSelf && t >= 0.12f)
            {
                pillarV += PillarGravity * dt;
                pillarTilt = Mathf.Min(9f, pillarTilt + 14f * dt);
                li.Pillar.localPosition += Vector3.down * pillarV * dt;
                li.Pillar.localRotation = Quaternion.Euler(0f, 0f, pillarTilt * (ProcMesh.Hash(seed, 1, 9, 3) >= 0f ? 1f : -1f));
                float top = li.Pillar.position.y + pillarTop;
                if (!pillarSplashed && top < surface + 1f)
                {
                    pillarSplashed = true;
                    game.Fx.Play("drip-splash", new Vector3(li.Pillar.position.x, surface, 0f), 1.8f, false, -1.1f);
                }
                if (pillarBase.y - li.Pillar.localPosition.y > 12f) li.Pillar.gameObject.SetActive(false);
            }
        }

        static void Sfx(string name, float volume, Vector3 at) => Nucleo.Audio.NucleoAudio.Current?.Play(name, at, volume);
    }

    /// <summary>A pebble shaken off a cracking islet: drops, splashes, is gone.</summary>
    public sealed class IsletPebble : MonoBehaviour
    {
        Vector3 v; float surface, life = 3f;

        /// <summary>Drops it with <paramref name="velocity"/> over water at <paramref name="waterSurface"/>.</summary>
        public void Init(float waterSurface, Vector3 velocity) { surface = waterSurface; v = velocity; }

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt; v.y -= 22f * dt;
            transform.position += v * dt;
            transform.Rotate(0f, 0f, 300f * dt);
            if (transform.position.y < surface || life <= 0f)
            {
                if (transform.position.y < surface + 0.2f) ZoneGame.Current?.Fx.Play("drip-splash", new Vector3(transform.position.x, surface, 0f), 0.6f, false, -1.1f);
                Destroy(gameObject);
            }
        }
    }
}
