using System.Collections.Generic;
using Nucleo.Movement;
using Nucleo.VisualTest;
using UnityEngine;

namespace Nucleo.World
{
    /// <summary>
    /// The small life and the story props of the village (design/arte/pueblo.md, blocks C-F): laundry lines between the
    /// street houses of the market terrace, the well, a cat on a garden wall, charms hanging from the doors and eaves,
    /// chalk marks on the walls, the board with the giant's warning poster, and the stake barrier that shuts the
    /// village off from the crack's edge in P3 (its 'E' cells; the collision is <see cref="BarrierEntity"/>). Everything stands behind the play plane (never on the walkable lane) and is built by code from the biome's
    /// materials, as the brief allows for charms, laundry and the cat; the well's curb is the Kenney Fantasy Town
    /// fountain (CC0).
    /// </summary>
    public sealed partial class RoomView
    {
        // Sections of P2 (design/arte/pueblo.md, section 3): the laboratory street, the market terrace, the gate.
        const float MarketFrom = 31f, MarketTo = 52f, LabStreetTo = 30f;
        const float WellX = 44.4f, WellZ = 1.7f, PosterX = 18.3f, PosterZ = 1.55f;
        const float CatWallX0 = 35.4f, CatWallX1 = 38.6f, CatWallZ = 2.05f, CatWallH = 1.05f;

        void TownLife()
        {
            if (!Def.sky || kit.biome == null || !kit.mats.ContainsKey("laundryLinen")) return;
            var houses = StreetHouses();
            if (Def.scene == "calles")
            {
                Laundry(houses);
                Well();
                CatOnWall();
                Charms(houses);
                ChalkMarks(houses);
                Poster();
            }
            else if (Def.scene == "borde") StakeBarrier();
        }

        /// <summary>Room-space bounds of the street houses (the Medio band), left to right.</summary>
        List<Bounds> StreetHouses()
        {
            var list = new List<Bounds>();
            for (int c = 0; c < transform.childCount; c++)
            {
                var t = transform.GetChild(c);
                if (!t.name.StartsWith("house-") || t.localPosition.z >= BandZ1[0] + 0.5f) continue;
                Bounds b = default; bool any = false;
                foreach (var r in t.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                if (!any) continue;
                var lo = transform.InverseTransformPoint(b.min); var hi = transform.InverseTransformPoint(b.max);
                var rb = new Bounds(); rb.SetMinMax(Vector3.Min(lo, hi), Vector3.Max(lo, hi));
                list.Add(rb);
            }
            list.Sort((a, b) => a.center.x.CompareTo(b.center.x));
            return list;
        }

        // ------------------------------------------------------------------ laundry

        /// <summary>Lines strung between neighbouring street houses over the market terrace: a sagging cord and four to
        /// seven garments of different cut, size and muted colour, each swinging on its own phase in the room's wind.</summary>
        void Laundry(List<Bounds> houses)
        {
            var cloth = new[] { M("laundryLinen"), M("laundryWine"), M("laundryOchre"), M("laundryTeal") };
            for (int h = 0; h + 1 < houses.Count; h++)
            {
                Bounds a = houses[h], b = houses[h + 1];
                float x0 = Mathf.Max(a.center.x, a.max.x - 1.6f), x1 = Mathf.Min(b.center.x, b.min.x + 1.6f);
                float mid = (x0 + x1) * 0.5f;
                if (mid < MarketFrom - 3f || mid > MarketTo + 4f || x1 - x0 < 1.8f || x1 - x0 > 8f) continue;
                float z = Mathf.Min(a.min.z, b.min.z) - 0.25f;
                float ya = a.min.y + Mathf.Min(a.size.y * 0.55f, 2.9f), yb = b.min.y + Mathf.Min(b.size.y * 0.5f, 2.7f);
                float sag = 0.25f + 0.06f * (x1 - x0);
                var p0 = new Vector3(x0, ya, z); var p1 = new Vector3(x1, yb, z);
                Vector3 At(float t) => Vector3.Lerp(p0, p1, t) + Vector3.down * sag * 4f * t * (1f - t);
                var pts = new List<Vector3>();
                for (int i = 0; i <= 16; i++) pts.Add(At(i / 16f));
                Put("LaundryLine", Ribbon(pts, 0.035f), M("prop.town_wood"), default, false);
                int n = 4 + (int)(R01(h, 1, 501) * 3.99f);
                for (int k = 0; k < n; k++)
                {
                    float t = (k + 0.5f + (R01(h, k, 502) - 0.5f) * 0.4f) / n;
                    int kind = (int)(R01(h, k, 503) * 4f) % 4;
                    var pin = At(t) + new Vector3(0f, 0.01f, -0.02f);
                    var g = Put("Garment", Garment(kind, 0.75f + 0.5f * R01(h, k, 504), h * 31 + k), cloth[(h + k * 3 + kind) % cloth.Length], pin, false);
                    g.AddComponent<Swing>().Init(4f + 3f * R01(h, k, 505), 0.45f + 0.15f * R01(h, k, 506), R01(h, k, 507) * 6.28f, 1.5f);
                }
            }
        }

        /// <summary>One garment hanging from its pegs at the origin: a sheet, a shirt, trousers or a small cloth, with a
        /// ragged hem, seen from both sides.</summary>
        static Mesh Garment(int kind, float k, int salt)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            void Poly(params Vector2[] p)
            {
                int b = v.Count;
                foreach (var q in p) v.Add(new Vector3(q.x * k, q.y * k, 0f));
                for (int i = 1; i + 1 < p.Length; i++) { t.AddRange(new[] { b, b + i, b + i + 1 }); t.AddRange(new[] { b, b + i + 1, b + i }); }
            }
            float j(int i) => (ProcMesh.Hash(i, salt, 3, 509) - 0.5f) * 0.06f;
            switch (kind)
            {
                case 0: // sheet, long and a little uneven
                    Poly(new Vector2(-0.32f, 0f), new Vector2(-0.3f, -0.78f + j(1)), new Vector2(0f, -0.74f + j(2)), new Vector2(0.31f, -0.8f + j(3)), new Vector2(0.33f, 0f));
                    break;
                case 1: // shirt: body and sleeves
                    Poly(new Vector2(-0.17f, 0f), new Vector2(-0.16f, -0.46f + j(1)), new Vector2(0.16f, -0.47f + j(2)), new Vector2(0.17f, 0f));
                    Poly(new Vector2(-0.17f, 0f), new Vector2(-0.3f, -0.05f), new Vector2(-0.33f, -0.2f), new Vector2(-0.17f, -0.14f));
                    Poly(new Vector2(0.17f, 0f), new Vector2(0.17f, -0.14f), new Vector2(0.33f, -0.2f), new Vector2(0.3f, -0.05f));
                    break;
                case 2: // trousers: two legs
                    Poly(new Vector2(-0.15f, 0f), new Vector2(-0.16f, -0.56f + j(1)), new Vector2(-0.03f, -0.56f), new Vector2(0.0f, -0.12f), new Vector2(0.0f, 0f));
                    Poly(new Vector2(0.0f, 0f), new Vector2(0.0f, -0.12f), new Vector2(0.03f, -0.55f), new Vector2(0.16f, -0.57f + j(2)), new Vector2(0.15f, 0f));
                    break;
                default: // a small cloth, hung by a corner
                    Poly(new Vector2(-0.12f, 0f), new Vector2(-0.14f, -0.24f + j(1)), new Vector2(0.11f, -0.3f + j(2)), new Vector2(0.13f, 0f));
                    break;
            }
            return ProcMesh.Flat(v, t, "Garment");
        }

        /// <summary>A flat cord through <paramref name="pts"/>, facing the camera, seen from both sides.</summary>
        static Mesh Ribbon(List<Vector3> pts, float thick)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1], up = Vector3.up * thick * 0.5f;
                int s = v.Count;
                v.Add(a - up); v.Add(a + up); v.Add(b + up); v.Add(b - up);
                t.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3, s, s + 2, s + 1, s, s + 3, s + 2 });
            }
            return ProcMesh.Flat(v, t, "Cord");
        }

        // ------------------------------------------------------------------ the well

        /// <summary>The market's well, behind the street in front of the second guard: a low stone curb (the kit's round
        /// fountain basin, raised), two posts, a small wine-tiled roof, the winch beam and a rope down to a bucket.</summary>
        void Well()
        {
            float ground = GroundAt(WellX);
            var at = new Vector3(WellX, ground - 0.05f, WellZ);
            var curb = PutModelMapped("fountain-round", at, 0.3f, 15f, PrologueArt.PropMap(kit, M("prop")));
            if (curb != null)
            {
                float s = curb.transform.localScale.x;
                curb.transform.localScale = new Vector3(s * 0.42f, s * 2.3f, s * 0.42f); // ~1.5 m wide, 0.7 m tall
            }
            var wood = M("prop.town_wood");
            for (int s = -1; s <= 1; s += 2)
            {
                var post = Put("WellPost", PrologueArt.Bar(1.55f, 0.06f, 520 + s), wood, at + new Vector3(s * 0.62f, 0.4f, 0f), false);
                post.transform.localRotation = Quaternion.Euler(0f, 0f, -s * 2f);
            }
            var beam = Put("WellBeam", PrologueArt.Bar(1.45f, 0.045f, 523), wood, at + new Vector3(-0.72f, 1.55f, -0.02f), false);
            beam.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            // the little roof: two sloped tiled planes over the posts
            var roofV = new List<Vector3>(); var roofT = new List<int>();
            void Slope(float sx)
            {
                int b = roofV.Count;
                roofV.Add(new Vector3(0f, 2.25f, -0.55f)); roofV.Add(new Vector3(0f, 2.25f, 0.55f));
                roofV.Add(new Vector3(sx * 0.95f, 1.78f, 0.55f)); roofV.Add(new Vector3(sx * 0.95f, 1.78f, -0.55f));
                roofT.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3, b, b + 2, b + 1, b, b + 3, b + 2 });
            }
            Slope(-1f); Slope(1f);
            Put("WellRoof", ProcMesh.Flat(roofV, roofT, "WellRoof"), M("house.town_roof"), at + new Vector3(0f, 0.02f, 0f), false);
            // rope and bucket, still (no wind down in the shaft)
            Put("WellRope", PrologueArt.Bar(0.75f, 0.012f, 524), wood, at + new Vector3(0.08f, 0.8f, -0.05f), false);
            var bucket = Put("WellBucket", Lathe(new[] { new Vector2(0.13f, 0f), new Vector2(0.15f, -0.02f), new Vector2(0.12f, -0.24f), new Vector2(0.001f, -0.24f) }, 8, 1f),
                wood, at + new Vector3(0.08f, 0.82f, -0.05f), false);
            bucket.transform.localRotation = Quaternion.Euler(0f, 20f, 3f);
            // a few moss tufts at the curb's foot
            var moss = M("house.town_moss");
            for (int k = 0; k < 5; k++)
                Put("WellMoss", ProcMesh.Bush(seed * 3 + k, 0.22f + 0.12f * R01(k, 1, 525)), moss, at + new Vector3(-0.8f + 1.6f * R01(k, 2, 525), 0f, -0.45f + 0.2f * R01(k, 3, 525)), false);
        }

        // ------------------------------------------------------------------ the cat

        /// <summary>A low coursed garden wall behind the terrace and a cat sitting on it, tail swishing and ears
        /// flicking; it leaps off and is gone when the giant comes close (once per visit).</summary>
        void CatOnWall()
        {
            float ground = GroundAt((CatWallX0 + CatWallX1) * 0.5f);
            var stones = new[] { M("house.town_stone"), M("house.town_stoneLight"), M("house.town_stoneDark") };
            float y0 = ground - 0.3f, y1 = ground + CatWallH;
            // the top is ragged: each column a little higher or lower, so it never reads as a box
            bool In(float x, float y) => x > CatWallX0 && x < CatWallX1 && y > y0 && y < y1 - 0.18f * Mathf.Abs(Mathf.Sin(x * 2.1f + 0.7f));
            Put("GardenWall", Masonry(In, Mathf.FloorToInt(CatWallX0), Mathf.FloorToInt(y0), Mathf.CeilToInt(CatWallX1), Mathf.CeilToInt(y1) + 1, CatWallZ, 0.3f, 531, stones.Length), stones[0], default, false)
                .GetComponent<MeshRenderer>().sharedMaterials = stones;
            var moss = M("house.town_moss");
            for (int k = 0; k < 9; k++)
            {
                float x = Mathf.Lerp(CatWallX0 + 0.2f, CatWallX1 - 0.2f, R01(k, 1, 532));
                Put("WallMoss", ProcMesh.Bush(seed * 5 + k, 0.16f + 0.1f * R01(k, 2, 532)), moss, new Vector3(x, y1 - 0.2f, CatWallZ + 0.05f + 0.15f * R01(k, 3, 532)), false);
            }
            float cx = CatWallX0 + (CatWallX1 - CatWallX0) * 0.68f;
            var cat = new GameObject("Cat");
            cat.transform.SetParent(transform, false);
            cat.transform.localPosition = new Vector3(cx, y1 - 0.04f, CatWallZ + 0.12f);
            BuildCat(cat.transform);
        }

        void BuildCat(Transform root)
        {
            var fur = M("cat"); var eye = M("glow");
            Transform Part(string name, Mesh m, Material mat, Transform parent, Vector3 pos, Vector3 euler)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(euler);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return go.transform;
            }
            // sitting, seen from the side facing left: haunch, chest, head, two ears, a three-segment tail curling up
            Part("Haunch", Blob(new Vector3(0.3f, 0.24f, 0.22f), 1), fur, root, new Vector3(0.06f, 0.12f, 0f), Vector3.zero);
            Part("Chest", Blob(new Vector3(0.17f, 0.3f, 0.16f), 2), fur, root, new Vector3(-0.07f, 0.24f, 0f), new Vector3(0f, 0f, -12f));
            var head = Part("Head", Blob(new Vector3(0.17f, 0.14f, 0.15f), 3), fur, root, new Vector3(-0.13f, 0.44f, 0f), Vector3.zero);
            var earL = Part("EarL", Ear(), fur, head, new Vector3(-0.03f, 0.05f, -0.035f), new Vector3(0f, 0f, 8f));
            var earR = Part("EarR", Ear(), fur, head, new Vector3(0.035f, 0.05f, 0.035f), new Vector3(0f, 0f, -6f));
            Part("Eye", Blob(new Vector3(0.025f, 0.02f, 0.01f), 4), eye, head, new Vector3(-0.06f, 0.01f, -0.075f), Vector3.zero);
            var t0 = Part("Tail0", PrologueArt.Bar(0.14f, 0.022f, 541), fur, root, new Vector3(0.19f, 0.04f, 0f), new Vector3(0f, 0f, -70f));
            var t1 = Part("Tail1", PrologueArt.Bar(0.13f, 0.019f, 542), fur, t0, new Vector3(0f, 0.14f, 0f), new Vector3(0f, 0f, 40f));
            var t2 = Part("Tail2", PrologueArt.Bar(0.12f, 0.016f, 543), fur, t1, new Vector3(0f, 0.13f, 0f), new Vector3(0f, 0f, 40f));
            root.gameObject.AddComponent<CatIdle>().Init(new[] { t0, t1, t2 }, earL, earR);
        }

        // A low-poly ellipsoid (6 around, 4 down), flat shaded.
        static Mesh Blob(Vector3 size, int salt)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            const int A = 6, B = 4;
            v.Add(new Vector3(0f, size.y * 0.5f, 0f));
            for (int j = 1; j < B; j++)
                for (int i = 0; i < A; i++)
                {
                    float th = Mathf.PI * j / B, ph = Mathf.PI * 2f * i / A + salt * 0.3f;
                    float w = 1f + (ProcMesh.Hash(i, j, salt, 547) - 0.5f) * 0.15f;
                    v.Add(new Vector3(Mathf.Sin(th) * Mathf.Cos(ph) * size.x * 0.5f * w, Mathf.Cos(th) * size.y * 0.5f, Mathf.Sin(th) * Mathf.Sin(ph) * size.z * 0.5f * w));
                }
            v.Add(new Vector3(0f, -size.y * 0.5f, 0f));
            int last = v.Count - 1;
            for (int i = 0; i < A; i++)
            {
                int i1 = (i + 1) % A;
                t.AddRange(new[] { 0, 1 + i1, 1 + i });
                for (int j = 0; j < B - 2; j++)
                {
                    int a = 1 + j * A + i, b = 1 + j * A + i1, c = 1 + (j + 1) * A + i, d = 1 + (j + 1) * A + i1;
                    t.AddRange(new[] { a, b, d, a, d, c });
                }
                t.AddRange(new[] { last, 1 + (B - 2) * A + i, 1 + (B - 2) * A + i1 });
            }
            return ProcMesh.Flat(v, t, "Blob");
        }

        static Mesh Ear()
        {
            var v = new List<Vector3> { new(-0.03f, 0f, 0f), new(0.03f, 0f, 0f), new(0f, 0.07f, 0f), new(0f, 0f, 0.025f) };
            var t = new List<int> { 0, 2, 1, 0, 1, 2, 1, 2, 3, 0, 3, 2 };
            return ProcMesh.Flat(v, t, "Ear");
        }

        // ------------------------------------------------------------------ charms and chalk

        /// <summary>Charms against the corruption hanging at the street houses' doors and eaves: pale stones on cords and
        /// bundles of dried herbs, densest in the laboratory street, a few by the gate (design/arte/pueblo.md, section 2).
        /// Pale and cold, the opposite of the corruption's violet.</summary>
        void Charms(List<Bounds> houses)
        {
            for (int h = 0; h < houses.Count; h++)
            {
                var b = houses[h];
                int n = b.center.x < LabStreetTo ? 4 : b.center.x > MarketTo ? 2 : 1;
                float y = b.min.y + Mathf.Min(2.35f, b.size.y * 0.5f);
                for (int k = 0; k < n; k++)
                {
                    float x = Mathf.Lerp(b.min.x + 0.4f, b.max.x - 0.4f, (k + 0.3f + 0.4f * R01(h, k, 551)) / n);
                    Charm(new Vector3(x, y + 0.15f * R01(h, k, 552), b.min.z - 0.2f), h * 7 + k);
                }
            }
        }

        /// <summary>One charm hanging from <paramref name="top"/>: a cord with a pale stone (or two) or a herb bundle.</summary>
        void Charm(Vector3 top, int k)
        {
            float len = 0.3f + 0.35f * R01(k, 1, 561);
            var root = new GameObject("Charm");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = top;
            void Child(string name, Mesh m, Material mat, Vector3 pos, Vector3 euler)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(euler);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var cord = M("prop.town_wood");
            Child("Cord", PrologueArt.Bar(len, 0.016f, 562 + k), cord, new Vector3(0f, -len, 0f), Vector3.zero);
            if (R01(k, 2, 561) < 0.62f)
            {
                var stone = M("charmStone");
                float s = 0.17f + 0.08f * R01(k, 3, 561);
                Child("CharmStone", Blob(new Vector3(s, s * 1.25f, s * 0.55f), k), stone, new Vector3(0f, -len - s * 0.55f, 0f), new Vector3(0f, 0f, (R01(k, 4, 561) - 0.5f) * 30f));
                if (R01(k, 5, 561) < 0.4f) Child("CharmStone", Blob(new Vector3(s * 0.7f, s * 0.8f, s * 0.4f), k + 9), stone, new Vector3(0f, -len * 0.55f, 0f), Vector3.zero);
            }
            else
            {
                var herb = M("charmHerb");
                for (int i = 0; i < 5; i++)
                    Child("Herb", ProcMesh.Spike(seed + k * 5 + i, 0.4f + 0.12f * R01(k, i, 563), 0.06f), herb, new Vector3(0f, -len + 0.02f, 0f), new Vector3(180f + (i - 2) * 9f, i * 70f, 0f));
                Child("Tie", Blob(new Vector3(0.09f, 0.07f, 0.09f), k), cord, new Vector3(0f, -len - 0.02f, 0f), Vector3.zero);
            }
            root.AddComponent<Swing>().Init(3f + 3f * R01(k, 6, 561), 0.5f + 0.2f * R01(k, 7, 561), R01(k, 8, 561) * 6.28f, 0f);
        }

        /// <summary>Protective chalk marks on the walls at lintel height (a ringed cross, tally strokes, a zigzag),
        /// hand drawn: every stroke a little crooked.</summary>
        void ChalkMarks(List<Bounds> houses)
        {
            var chalk = M("chalk");
            for (int h = 0; h < houses.Count; h++)
            {
                var b = houses[h];
                if (b.center.x > LabStreetTo && R01(h, 1, 571) > 0.5f) continue;
                float x = Mathf.Lerp(b.min.x + 0.5f, b.max.x - 0.5f, R01(h, 2, 571));
                float y = b.min.y + Mathf.Min(2.0f, b.size.y * 0.42f) + 0.25f * R01(h, 3, 571);
                Put("ChalkMark", ChalkGlyph(h % 3, 0.32f + 0.1f * R01(h, 4, 571), h), chalk, new Vector3(x, y, b.min.z - 0.06f), false);
            }
        }

        static Mesh ChalkGlyph(int kind, float s, int salt)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            float w = 0.05f;
            float J(int i) => (ProcMesh.Hash(i, salt, 5, 573) - 0.5f) * 0.05f;
            void Stroke(Vector2 a, Vector2 b, int i)
            {
                a = a * s + new Vector2(J(i), J(i + 1)); b = b * s + new Vector2(J(i + 2), J(i + 3));
                var d = (b - a).normalized; var n = new Vector2(-d.y, d.x) * w * 0.5f;
                int q = v.Count;
                v.Add(a - n); v.Add(a + n); v.Add(b + n); v.Add(b - n);
                t.AddRange(new[] { q, q + 1, q + 2, q, q + 2, q + 3, q, q + 2, q + 1, q, q + 3, q + 2 });
            }
            switch (kind)
            {
                case 0: // a ringed cross
                    for (int i = 0; i < 8; i++)
                    {
                        float a0 = i * Mathf.PI / 4f, a1 = (i + 1) * Mathf.PI / 4f;
                        Stroke(new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.5f, new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 0.5f, i * 4);
                    }
                    Stroke(new Vector2(0f, -0.6f), new Vector2(0f, 0.6f), 40); Stroke(new Vector2(-0.6f, 0f), new Vector2(0.6f, 0f), 44);
                    break;
                case 1: // tallies struck through
                    for (int i = 0; i < 4; i++) Stroke(new Vector2(-0.45f + i * 0.3f, -0.45f), new Vector2(-0.42f + i * 0.3f, 0.45f), i * 4);
                    Stroke(new Vector2(-0.6f, -0.35f), new Vector2(0.6f, 0.35f), 20);
                    break;
                default: // a zigzag under an eye
                    for (int i = 0; i < 4; i++) Stroke(new Vector2(-0.6f + i * 0.3f, i % 2 == 0 ? -0.4f : -0.1f), new Vector2(-0.3f + i * 0.3f, i % 2 == 0 ? -0.1f : -0.4f), i * 4);
                    Stroke(new Vector2(-0.35f, 0.25f), new Vector2(0f, 0.45f), 20); Stroke(new Vector2(0f, 0.45f), new Vector2(0.35f, 0.25f), 24);
                    Stroke(new Vector2(-0.35f, 0.25f), new Vector2(0f, 0.08f), 28); Stroke(new Vector2(0f, 0.08f), new Vector2(0.35f, 0.25f), 32);
                    break;
            }
            var verts = v.ConvertAll(p => p);
            return ProcMesh.Flat(verts, t, "Chalk");
        }

        // ------------------------------------------------------------------ the poster and the barrier

        /// <summary>The notice board of the laboratory street: two posts, a plank board, the warning poster with the
        /// giant drawn on it (big, with his core marked) and two smaller papers pinned askew.</summary>
        void Poster()
        {
            float ground = GroundAt(PosterX);
            var at = new Vector3(PosterX, ground - 0.05f, PosterZ);
            NoticeBoard(at, 1.15f, 0.85f, 1.25f, 0f, 581);
        }

        void NoticeBoard(Vector3 foot, float w, float h, float lift, float tilt, int salt)
        {
            var wood = M("prop.town_wood");
            var root = new GameObject("NoticeBoard");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = foot; root.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            GameObject Child(string name, Mesh m, Material mat, Vector3 pos, float rz)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0f, 0f, rz);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return go;
            }
            for (int s = -1; s <= 1; s += 2) Child("BoardPost", PrologueArt.Bar(lift + h + 0.1f, 0.05f, salt + s), wood, new Vector3(s * (w * 0.5f - 0.08f), 0f, 0.05f), -s * 1.5f);
            // three planks of uneven width
            float y = lift;
            for (int p = 0; p < 3; p++)
            {
                float ph = h / 3f * (0.85f + 0.3f * R01(p, salt, 2));
                Child("BoardPlank", Box(w + 0.06f * R01(p, salt, 3), ph - 0.02f, 0.05f), wood, new Vector3(0.02f * (R01(p, salt, 4) - 0.5f), y + ph * 0.5f, 0f), (R01(p, salt, 5) - 0.5f) * 2f);
                y += ph;
            }
            var paper = M("lab.lab_paper"); var ink = M("prop.town_dark");
            var main = new Vector3(-0.08f, lift + h * 0.5f, -0.04f);
            Child("Poster", Quad(0.5f, 0.66f), paper, main, (R01(1, salt, 6) - 0.5f) * 6f);
            // the giant: a broad body, a small head, long arms, the core as a dark ring on the chest
            void Ink(float x, float yy, float ww, float hh, float rz) => Child("PosterInk", Quad(ww, hh), ink, main + new Vector3(x, yy, -0.01f), rz);
            Ink(0f, -0.02f, 0.2f, 0.26f, 0f); Ink(0f, 0.17f, 0.09f, 0.08f, 0f);
            Ink(-0.13f, -0.05f, 0.05f, 0.24f, 8f); Ink(0.13f, -0.05f, 0.05f, 0.24f, -8f);
            Ink(-0.05f, -0.22f, 0.06f, 0.14f, 0f); Ink(0.05f, -0.22f, 0.06f, 0.14f, 0f);
            Child("PosterCore", Quad(0.05f, 0.05f), M("glow"), main + new Vector3(0f, 0.0f, -0.02f), 45f);
            Ink(0f, 0.28f, 0.36f, 0.025f, 0f); // a heading line
            Child("Note", Quad(0.22f, 0.28f), paper, new Vector3(w * 0.3f, lift + h * 0.62f, -0.04f), 9f);
            Child("Note", Quad(0.2f, 0.16f), paper, new Vector3(w * 0.28f, lift + h * 0.2f, -0.04f), -6f);
        }

        /// <summary>The barrier on the village side of the crack's edge in P3 (design/narrativa/prologo-escena.md, "El
        /// borde, jugable"), over its 'E' cells: a palisade of crooked, sharpened stakes in two staggered rows, taller than
        /// the golem's jump, a sagging rope along their tops with pale stones and herb bundles hanging from it, and the
        /// warning sign leaning against it toward the village (it warns those who come from there).</summary>
        void StakeBarrier()
        {
            var cells = Grid.Cells(c => c == 'E');
            if (cells.Count == 0) return;
            var r = Nucleo.Gameplay.RoomGrid.Bounds(cells);
            var wood = M("prop.town_wood");
            float ground = GroundAt(r.center.x), top = r.yMax;
            int n = Mathf.Max(4, Mathf.RoundToInt(r.width / 0.26f));
            var tops = new List<Vector3>();
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < n; i++)
                {
                    int k = row * 31 + i;
                    float x = Mathf.Lerp(r.xMin + 0.12f, r.xMax - 0.12f, (i + 0.5f * row) / (n - 0.5f)) + (R01(k, 1, 591) - 0.5f) * 0.08f;
                    float z = (row == 0 ? -0.15f : 0.45f) + 0.15f * R01(k, 2, 591);
                    float len = top - ground + 0.35f + 0.7f * R01(k, 3, 591) - row * 0.25f;
                    float lean = (R01(k, 4, 591) - 0.5f) * 9f;
                    var foot = new Vector3(x, ground - 0.3f, z);
                    var stake = Put("Stake", PrologueArt.Bar(len, 0.07f + 0.025f * R01(k, 5, 591), 592 + k), wood, foot, false);
                    stake.transform.localRotation = Quaternion.Euler(0f, 0f, lean);
                    var tip = Put("StakeTip", ProcMesh.Spike(seed + k, 0.26f, 0.08f), wood, Vector3.zero, false);
                    tip.transform.SetParent(stake.transform, false); tip.transform.localPosition = new Vector3(0f, len, 0f);
                    if (row == 0) tops.Add(stake.transform.localPosition + stake.transform.localRotation * new Vector3(0f, len - 0.55f, -0.08f));
                }
            // a cross rail lashed low across the front row (it reads as a fence, not a row of spears)
            var rail = new List<Vector3> { new(r.xMin - 0.1f, ground + 1.1f, -0.25f), new(r.xMax + 0.1f, ground + 1.3f, -0.25f) };
            Put("BarrierRail", Ribbon(rail, 0.07f), wood, default, false);
            var pts = new List<Vector3>();
            for (int i = 0; i + 1 < tops.Count; i += 2)
            {
                var a = tops[i]; var b = tops[Mathf.Min(i + 2, tops.Count - 1)];
                for (int s2 = 0; s2 < 6; s2++)
                {
                    float t = s2 / 6f;
                    pts.Add(Vector3.Lerp(a, b, t) + Vector3.down * 0.16f * 4f * t * (1f - t));
                }
            }
            pts.Add(tops[tops.Count - 1]);
            Put("BarrierRope", Ribbon(pts, 0.03f), wood, default, false);
            for (int i = 0; i + 2 < tops.Count; i += 2)
                Charm(Vector3.Lerp(tops[i], tops[i + 2], 0.5f) + new Vector3(0f, -0.16f, -0.04f), 600 + i);
            // the warning sign, leaning on the palisade's village side
            NoticeBoard(new Vector3(r.xMin - 0.6f, ground - 0.15f, 0.2f), 0.8f, 0.6f, 0.75f, 11f, 597);
        }
    }

    /// <summary>A hanging thing swinging about its pivot (local z), in the direction of the room's wind.</summary>
    public sealed class Swing : MonoBehaviour
    {
        float amp, freq, phase, lean; Quaternion rest;

        /// <summary>Amplitude (degrees), frequency (Hz), phase (radians) and a steady downwind lean (degrees).</summary>
        public void Init(float amplitude, float hz, float ph, float downwind)
        { amp = amplitude; freq = hz; phase = ph; lean = downwind; rest = transform.localRotation; }

        void Update()
        {
            float t = Time.time * freq * Mathf.PI * 2f + phase;
            float a = amp * (0.7f * Mathf.Sin(t) + 0.3f * Mathf.Sin(t * 2.3f + 1.1f));
            transform.localRotation = rest * Quaternion.Euler(0f, 0f, a + lean);
        }
    }

    /// <summary>The cat on the garden wall: its tail swishes and curls, its ears flick now and then; when the giant
    /// comes within reach it leaps off the far side of the wall and is gone for the rest of the visit.</summary>
    public sealed class CatIdle : MonoBehaviour
    {
        Transform[] tail; Transform earL, earR; Quaternion[] tailRest; Quaternion earLRest, earRRest;
        Transform giant; float fled = -1f; Vector3 from;
        const float FleeDistance = 3.2f, LeapTime = 0.7f;

        /// <summary>Tail segments (root first) and the two ears.</summary>
        public void Init(Transform[] tailSegments, Transform left, Transform right)
        {
            tail = tailSegments; earL = left; earR = right;
            tailRest = System.Array.ConvertAll(tail, t => t.localRotation);
            earLRest = earL.localRotation; earRRest = earR.localRotation;
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < tail.Length; i++)
                tail[i].localRotation = tailRest[i] * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f - i * 0.8f) * (10f + i * 6f));
            float flick = Mathf.Repeat(t, 3.7f) < 0.12f ? 25f : 0f, flick2 = Mathf.Repeat(t + 1.6f, 5.3f) < 0.1f ? -25f : 0f;
            earL.localRotation = earLRest * Quaternion.Euler(flick, 0f, 0f);
            earR.localRotation = earRRest * Quaternion.Euler(flick2, 0f, 0f);
            if (fled < 0f)
            {
                if (giant == null) { var g = FindFirstObjectByType<GiantController>(); if (g != null) giant = g.transform; }
                if (giant != null && Mathf.Abs(giant.position.x - transform.position.x) < FleeDistance && Mathf.Abs(giant.position.y - transform.position.y) < 3f)
                { fled = t; from = transform.localPosition; }
                return;
            }
            // the leap: up and away over the wall, back into the dark between the houses
            float k = (t - fled) / LeapTime;
            if (k >= 1f) { gameObject.SetActive(false); return; }
            transform.localPosition = from + new Vector3(0.9f * k, 1.1f * Mathf.Sin(k * Mathf.PI) - 0.4f * k, 2.2f * k);
            transform.localRotation = Quaternion.Euler(0f, 180f, -20f * k);
        }
    }
}
