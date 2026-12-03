using System.Collections.Generic;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Mallital's four places of worship, built from photographs (user, 2026-11-14: "mandir, jama masjid, church aur
    /// gurudwara dekh ke proper real banao; dont use from our assets, create karo"). References: the user's video stills
    /// and Wikimedia Commons photos kept in D:\Unity\ref (Naina Devi's octagonal sanctum under two red tin roofs; the
    /// white marble Jama Masjid facing the Flats with one tall minaret and a ribbed dome; St. Francis' stone gable front
    /// with its red spire; the white Gurudwara Sri Guru Singh Sabha with its dome behind a yellow arch).
    /// Local axes: +z is the front, y = 0 the top of the plinth.
    /// </summary>
    public static partial class LandmarkBuilder
    {
        /// <summary>Lowers the terrain inside a rectangle (half length along the building, half depth to the front) to y,
        /// easing back over 4 m: the mound that stood in front of the Jama Masjid.</summary>
        internal static void CutGround(WorldCtx ctx, Vector2 c, Vector2 front, float halfLen, float halfDepth, float y)
        {
            var t = ctx.terrain;
            var td = t.terrainData;
            int res = td.heightmapResolution;
            Vector3 tp = t.transform.position, sz = td.size;
            float cx = (res - 1) / sz.x, cz = (res - 1) / sz.z, R = halfLen + 6f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt((c.x - R - tp.x) * cx), 0, res - 1), x1 = Mathf.Clamp(Mathf.CeilToInt((c.x + R - tp.x) * cx), 0, res - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((c.y - R - tp.z) * cz), 0, res - 1), z1 = Mathf.Clamp(Mathf.CeilToInt((c.y + R - tp.z) * cz), 0, res - 1);
            int w = x1 - x0 + 1, h = z1 - z0 + 1;
            var hs = td.GetHeights(x0, z0, w, h);
            Vector2 along = new Vector2(front.y, -front.x);
            float target = Mathf.Clamp01((y - tp.y) / sz.y);
            for (int zi = 0; zi < h; zi++)
                for (int xi = 0; xi < w; xi++)
                {
                    var q = new Vector2(tp.x + (x0 + xi) / cx, tp.z + (z0 + zi) / cz) - c;
                    float u = Mathf.Abs(Vector2.Dot(q, along)) - halfLen, v = Mathf.Abs(Vector2.Dot(q, front)) - halfDepth;
                    float outside = Mathf.Max(u, v);
                    if (outside > 4f || hs[zi, xi] <= target) continue;
                    hs[zi, xi] = Mathf.Lerp(target, hs[zi, xi], Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(outside / 4f)));
                }
            td.SetHeights(x0, z0, hs);
        }

        /// <summary>An eight-sided upright piece with flat faces to the front, back and sides.</summary>
        static void Oct(MeshBuilder mb, Vector3 b, float r0, float r1, float h, Vector2 uv, bool capTop = true, bool capBottom = false) =>
            mb.Cylinder(b, r0, r1, h, 8, uv, capTop, capBottom, 1f, Mathf.PI / 8f);

        static void Kalash(MeshBuilder mb, Vector3 at, float s, Vector2 gold)
        {
            mb.Sphere(at + Vector3.up * (0.3f * s), new Vector3(0.34f, 0.3f, 0.34f) * s, 8, 4, gold);
            mb.Sphere(at + Vector3.up * (0.72f * s), new Vector3(0.22f, 0.2f, 0.22f) * s, 8, 4, gold);
            mb.Cylinder(at + Vector3.up * (0.86f * s), 0.1f * s, 0f, 0.8f * s, 6, gold, false);
        }

        /// <summary>A window on a wall facing +z: a glass pane with a pointed or round head.</summary>
        static void ArchPane(MeshBuilder mb, Vector3 c, float w, float h, float rise, Vector2 uv, Vector3 n)
        {
            Vector3 r = Vector3.Cross(Vector3.up, n).normalized * (w * 0.5f), u = Vector3.up * (h * 0.5f);
            mb.Quad(c - r - u, c + r - u, c + r + u, c - r + u, uv, n);
            mb.Tri(c - r + u, c + r + u, c + u + Vector3.up * rise, uv, n);
        }

        // ------------------------------------------------------------------ depth helpers (photoreal pass, 3 Dec)
        /// <summary>A surface of revolution round the vertical through <paramref name="c"/>: profile points are
        /// (radius, height), bottom to top.</summary>
        static void Lathe(MeshBuilder mb, Vector3 c, Vector2[] prof, int seg, Vector2 uv)
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 mid = (d0 + d1).normalized;
                for (int k = 0; k + 1 < prof.Length; k++)
                {
                    Vector3 b0 = c + d0 * prof[k].x + Vector3.up * prof[k].y, b1 = c + d1 * prof[k].x + Vector3.up * prof[k].y;
                    Vector3 t0 = c + d0 * prof[k + 1].x + Vector3.up * prof[k + 1].y, t1 = c + d1 * prof[k + 1].x + Vector3.up * prof[k + 1].y;
                    float dr = prof[k + 1].x - prof[k].x, dy = prof[k + 1].y - prof[k].y;
                    Vector3 outward = (mid * dy - Vector3.up * dr).normalized;
                    if (outward.sqrMagnitude < 1e-6f) outward = Vector3.up;
                    if (prof[k + 1].x < 1e-4f) mb.Tri(b0, b1, t0, uv, uv, uv, outward);
                    else if (prof[k].x < 1e-4f) mb.Tri(b0, t1, t0, uv, uv, uv, outward);
                    else mb.Quad(b0, b1, t1, t0, uv, outward);
                }
            }
        }

        /// <summary>An onion dome of base radius r and height h on c (the Sikh and Mughal kind): a waist, a swell
        /// wider than the drum, a concave neck to the finial.</summary>
        static Vector2[] OnionProfile(float r, float h)
        {
            var pts = new List<Vector2>();
            float[] t = { 0f, 0.08f, 0.18f, 0.3f, 0.42f, 0.54f, 0.65f, 0.75f, 0.84f, 0.91f, 0.96f, 1f };
            foreach (float s in t)
            {
                float rr;
                if (s < 0.3f) rr = Mathf.Lerp(0.92f, 1.14f, Mathf.Sin(s / 0.3f * Mathf.PI * 0.5f));
                else rr = 1.14f * Mathf.Pow(Mathf.Cos((s - 0.3f) / 0.7f * Mathf.PI * 0.5f), 1.6f);
                if (s > 0.85f) rr = Mathf.Max(rr, 0.04f);
                pts.Add(new Vector2(r * (s >= 1f ? 0f : rr), h * s));
            }
            return pts.ToArray();
        }

        /// <summary>A window with depth on a wall facing +z: the pane set back, jambs, a sill and a pointed hood.</summary>
        static void DeepArchWindow(MeshBuilder mb, Vector3 c, float w, float h, float rise, Vector2 glass, Vector2 trim)
        {
            ArchPane(mb, c + Vector3.back * 0.12f, w, h, rise, glass, Vector3.forward);
            float hw = w * 0.5f, hh = h * 0.5f;
            foreach (float s in new[] { -1f, 1f })
                mb.Box(c + new Vector3(s * (hw + 0.07f), 0f, 0.02f), new Vector3(0.14f, h + 0.1f, 0.28f), trim);
            mb.Box(c + new Vector3(0f, -hh - 0.06f, 0.06f), new Vector3(w + 0.4f, 0.12f, 0.36f), trim);          // sill
            Vector3 top = c + Vector3.up * hh;
            float len = Mathf.Sqrt(hw * hw + rise * rise) + 0.12f, ang = Mathf.Atan2(rise, hw) * Mathf.Rad2Deg;
            mb.Box(top + new Vector3(-hw * 0.5f, rise * 0.5f + 0.06f, 0.04f), new Vector3(len, 0.13f, 0.3f), Quaternion.Euler(0, 0, ang), trim);
            mb.Box(top + new Vector3(hw * 0.5f, rise * 0.5f + 0.06f, 0.04f), new Vector3(len, 0.13f, 0.3f), Quaternion.Euler(0, 0, -ang), trim);
        }

        /// <summary>The khanda in 3D, s tall, facing +z: the double-edged sword up the middle, the chakkar ring,
        /// the two kirpans curving out either side.</summary>
        static void Khanda(MeshBuilder mb, Vector3 c, float s, Vector2 uv)
        {
            mb.Box(c + Vector3.up * (0.05f * s), new Vector3(0.07f * s, 0.75f * s, 0.05f * s), uv);                 // blade
            mb.Box(c + Vector3.down * (0.36f * s), new Vector3(0.2f * s, 0.05f * s, 0.06f * s), uv);                // guard
            mb.Box(c + Vector3.down * (0.44f * s), new Vector3(0.05f * s, 0.14f * s, 0.05f * s), uv);               // grip
            int n = 18; float R = 0.22f * s;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                Vector3 p0 = c + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * R, p1 = c + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * R;
                mb.Limb(p0, p1, 0.035f * s, 0.035f * s, 4, uv, false);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 last = c + new Vector3(side * 0.12f * s, -0.42f * s, 0f);
                for (int k = 1; k <= 6; k++)
                {
                    float t = k / 6f, a = Mathf.Lerp(-80f, 70f, t) * Mathf.Deg2Rad;
                    Vector3 p = c + new Vector3(side * (0.12f + 0.36f * Mathf.Cos(a) * 0.9f + 0.1f) * s, (-0.1f + 0.36f * Mathf.Sin(a)) * s, 0f);
                    mb.Limb(last, p, 0.035f * s * (1f - t * 0.6f), 0.035f * s * (1f - t * 0.7f), 4, uv, false);
                    last = p;
                }
            }
        }

        // Naina Devi: LandmarkBuilder.NainaDevi.cs (3 Dec 2026, the court below the gate)

        // ------------------------------------------------------------------ Gurudwara Sri Guru Singh Sabha
        static void SinghSabhaGurudwara(MeshBuilder mb, float depth)
        {
            Plinth(mb, new Vector3(20, 0, 24), depth, M(Atlas.MatMarble));
            Vector2 white = S(Pal.TempleWhite), glass = M(Atlas.MatGlass), blue = S(Pal.BoatBlue), yellow = S(Pal.BoatYellow), gold = M(Atlas.MatGold),
                    dark = S(Pal.IronBlack), grey = S(Pal.ShirtWhite), marble = M(Atlas.MatMarble);   // grey: the domes' off-white
            // the hall: two floors, the upper one behind a balcony with a white balustrade
            mb.Box(new Vector3(0f, 3.5f, -4f), new Vector3(12f, 7f, 10f), white);
            mb.Box(new Vector3(0f, 1.45f, 1.03f), new Vector3(1.9f, 2.9f, 0.06f), dark);                         // the open door, the darbar within
            mb.Box(new Vector3(0f, 1.3f, 1.05f), new Vector3(1.1f, 1.4f, 0.04f), S(Pal.Saffron));
            foreach (float x in new[] { -4.2f, -2.4f, 2.4f, 4.2f })
                mb.Quad(new Vector3(x - 0.6f, 0.9f, 1.02f), new Vector3(x + 0.6f, 0.9f, 1.02f), new Vector3(x + 0.6f, 2.8f, 1.02f), new Vector3(x - 0.6f, 2.8f, 1.02f), glass, Vector3.forward);
            // the white band for the gold letters either side of the gate (owner's short, 3 Dec 2026: youtube u_ONU5Bp1qY)
            mb.Box(new Vector3(0f, 4.25f, 1.06f), new Vector3(11.6f, 0.9f, 0.08f), white);
            mb.Box(new Vector3(0f, 4.78f, 1.7f), new Vector3(12.8f, 0.18f, 1.7f), white);                          // balcony
            mb.Box(new Vector3(0f, 5.72f, 2.45f), new Vector3(12.8f, 0.1f, 0.16f), white);
            for (float x = -6.2f; x <= 6.21f; x += 0.4f) mb.Cylinder(new Vector3(x, 4.87f, 2.45f), 0.06f, 0.045f, 0.82f, 5, white, false);
            // windows with depth (3 Dec): jambs, sill, pointed hood; the ground-floor ones too
            foreach (float x in new[] { -3.6f, -1.2f, 1.2f, 3.6f }) DeepArchWindow(mb, new Vector3(x, 5.75f, 1.02f), 1.0f, 1.3f, 0.45f, glass, white);
            foreach (float x in new[] { -4.2f, -2.4f, 2.4f, 4.2f })
            {
                foreach (float s in new[] { -1f, 1f }) mb.Box(new Vector3(x + s * 0.68f, 1.85f, 1.12f), new Vector3(0.14f, 2.05f, 0.24f), white);
                mb.Box(new Vector3(x, 0.8f, 1.16f), new Vector3(1.5f, 0.12f, 0.32f), white);
                mb.Box(new Vector3(x, 2.92f, 1.14f), new Vector3(1.55f, 0.16f, 0.28f), white);
            }
            // the door's marble surround and three steps up to it
            foreach (float s in new[] { -1f, 1f }) mb.Box(new Vector3(s * 1.08f, 1.55f, 1.14f), new Vector3(0.26f, 3.1f, 0.28f), marble);
            mb.Box(new Vector3(0f, 3.2f, 1.14f), new Vector3(2.5f, 0.3f, 0.3f), marble);
            for (int k = 0; k < 3; k++)   // k = 0 the lowest, out front
            {
                float top = 0.07f * (k + 1);   // low marble tiers: edges that catch the light, the door's sill stays clear
                mb.Box(new Vector3(0f, (top - 0.6f) * 0.5f, 1.25f + (2 - k) * 0.34f), new Vector3(3.4f - k * 0.4f, top + 0.6f, 0.36f), marble);
            }
            // pilasters between the bays, to break the flat front
            foreach (float x in new[] { -5.85f, -3.3f, 3.3f, 5.85f }) mb.Box(new Vector3(x, 2.3f, 1.08f), new Vector3(0.36f, 4.6f, 0.2f), white);
            foreach (float x in new[] { -5.9f, 5.9f })                                                              // corner kiosks on the balcony
            {
                Oct(mb, new Vector3(x, 4.87f, 2.0f), 0.8f, 0.8f, 1.9f, white);
                Oct(mb, new Vector3(x, 6.77f, 2.0f), 1.0f, 1.0f, 0.12f, white, true, true);
                Lathe(mb, new Vector3(x, 6.89f, 2.0f), OnionProfile(0.72f, 1.5f), 16, grey);
                mb.Cylinder(new Vector3(x, 8.35f, 2.0f), 0.05f, 0f, 0.5f, 5, gold, false);
            }
            mb.Box(new Vector3(0f, 7.1f, -4f), new Vector3(12.5f, 0.2f, 10.5f), white);                            // cornice
            // the upper room, set back, and the dome over it
            mb.Box(new Vector3(0f, 8.8f, -4.5f), new Vector3(8.4f, 3.2f, 7f), white);
            foreach (float x in new[] { -2.6f, 0f, 2.6f }) DeepArchWindow(mb, new Vector3(x, 8.6f, -0.98f), 1.1f, 1.3f, 0.5f, glass, white);
            mb.Box(new Vector3(0f, 10.45f, -4.5f), new Vector3(8.9f, 0.18f, 7.5f), white);
            mb.Box(new Vector3(0f, 10.95f, -0.85f), new Vector3(8.9f, 0.08f, 0.12f), white);                       // terrace rail
            for (float x = -4.2f; x <= 4.21f; x += 0.42f) mb.Cylinder(new Vector3(x, 10.54f, -0.85f), 0.05f, 0.04f, 0.4f, 5, white, false);
            mb.Cylinder(new Vector3(0f, 10.54f, -4.5f), 2.75f, 2.75f, 0.9f, 16, white, true);
            // the onion dome (3 Dec, was a half sphere): swells past the drum, a lotus band at its foot, ribs along it
            Vector3 dc = new Vector3(0f, 11.44f, -4.5f);
            var onion = OnionProfile(2.6f, 4.6f);
            Lathe(mb, dc, onion, 32, grey);
            mb.Cylinder(dc + Vector3.down * 0.05f, 2.95f, 2.75f, 0.25f, 32, white, true);                        // the lotus band
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI / 8f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int s = 0; s + 1 < onion.Length - 1; s++)
                {
                    Vector3 p0 = dc + dir * (onion[s].x + 0.03f) + Vector3.up * onion[s].y;
                    Vector3 p1 = dc + dir * (onion[s + 1].x + 0.03f) + Vector3.up * onion[s + 1].y;
                    mb.Limb(p0, p1, 0.05f, 0.05f, 4, white, false);
                }
            }
            Kalash(mb, dc + Vector3.up * 4.5f, 0.9f, gold);
            Khanda(mb, dc + Vector3.up * 6.0f, 0.9f, gold);
            foreach (float x in new[] { -3.9f, 3.9f }) foreach (float z in new[] { -7.7f, -1.3f })
            {
                mb.Cylinder(new Vector3(x, 10.54f, z), 0.4f, 0.4f, 0.7f, 8, white, true);
                Lathe(mb, new Vector3(x, 11.24f, z), OnionProfile(0.42f, 0.95f), 12, grey);
                mb.Cylinder(new Vector3(x, 12.15f, z), 0.04f, 0f, 0.45f, 5, gold, false);
            }
            // the gate (owner's short, 3 Dec 2026): not a yellow arch out in the forecourt but a white portal built onto the front
            // - two square white pillars, a deep white lintel with the gold khanda on top, and under it a steel arch of rings
            //   (the "wheels" of the grille) - before the door, over its marble steps; terracotta-red pavers before it, potted
            //   plants along the front, the Nishan Sahib either side
            Vector2 steel = Atlas.ExtraUV(Px.Chrome), terracotta = S(Pal.BoatRed), grout = S(Pal.Concrete), leaf = S(Pal.Oak), pot = S(Pal.BoatRed);
            const float pz = 2.7f;
            foreach (float sx in new[] { -1f, 1f })
            {
                mb.Box(new Vector3(sx * 2.15f, 2.3f, pz), new Vector3(0.62f, 4.6f, 0.62f), white);
                mb.Box(new Vector3(sx * 2.15f, 2.3f, (pz + 1.0f) * 0.5f), new Vector3(0.3f, 4.6f, pz - 1.0f), white);   // its side to the wall
            }
            mb.Box(new Vector3(0f, 4.95f, (pz + 1.0f) * 0.5f + 0.15f), new Vector3(4.92f, 0.7f, pz - 0.7f), white);    // the lintel and porch roof
            mb.Box(new Vector3(0f, 5.36f, pz + 0.05f), new Vector3(5.1f, 0.12f, 0.75f), marble);
            Khanda(mb, new Vector3(0f, 5.45f, pz), 0.75f, gold);
            // the steel arch: a half ring of tube on the pillars' inner faces, a ring motif at every 30 deg, spokes to a hub
            Vector3 ac = new Vector3(0f, 3.0f, pz + 0.18f);
            const float ar = 1.82f;
            Vector3 prevA = default;
            for (int k = 0; k <= 24; k++)
            {
                float a = k / 24f * Mathf.PI;
                Vector3 q = ac + new Vector3(Mathf.Cos(a) * ar, Mathf.Sin(a) * ar, 0f);
                if (k > 0) { mb.Limb(prevA, q, 0.06f, 0.06f, 6, steel, false); mb.Limb(prevA - Vector3.forward * 0.08f + (ac - prevA).normalized * 0.32f, q - Vector3.forward * 0.08f + (ac - q).normalized * 0.32f, 0.03f, 0.03f, 4, steel, false); }
                prevA = q;
            }
            for (int k = 1; k < 6; k++)
            {
                float a = k / 6f * Mathf.PI;
                Vector3 rc = ac + new Vector3(Mathf.Cos(a) * (ar - 0.16f), Mathf.Sin(a) * (ar - 0.16f), 0f);
                Vector3 last = default;
                for (int j = 0; j <= 12; j++)
                {
                    float b = j / 12f * Mathf.PI * 2f;
                    Vector3 q = rc + new Vector3(Mathf.Cos(b) * 0.13f, Mathf.Sin(b) * 0.13f, 0f);
                    if (j > 0) mb.Limb(last, q, 0.018f, 0.018f, 4, steel, false);
                    last = q;
                }
                mb.Limb(ac + (rc - ac).normalized * 0.35f, rc + (ac - rc).normalized * 0.13f, 0.02f, 0.02f, 4, steel, false);
            }
            mb.Sphere(ac, new Vector3(0.2f, 0.2f, 0.05f), 10, 4, gold);
            // terracotta pavers over the forecourt, grout lines every 0.6 m
            mb.Box(new Vector3(0f, 0.012f, 7.2f), new Vector3(19.6f, 0.024f, 9.2f), terracotta);
            for (float x = -9.6f; x <= 9.61f; x += 0.6f) mb.Box(new Vector3(x, 0.026f, 7.2f), new Vector3(0.03f, 0.006f, 9.2f), grout);
            for (float z = 2.6f; z <= 11.81f; z += 0.6f) mb.Box(new Vector3(0f, 0.026f, z), new Vector3(19.6f, 0.006f, 0.03f), grout);
            foreach (float x in new[] { -5.6f, -4.3f, -3.1f, 3.1f, 4.3f, 5.6f })   // potted plants along the front
            {
                mb.Cylinder(new Vector3(x, 0f, 1.7f), 0.24f, 0.3f, 0.48f, 8, pot, true);
                mb.Sphere(new Vector3(x, 0.78f, 1.7f), new Vector3(0.36f, 0.34f, 0.36f), 6, 4, leaf);
            }
            foreach (float x in new[] { -7.4f, 7.4f })
            {
                // the Nishan Sahib: the pole wrapped in saffron cloth (the chola), the flag, the khanda on top
                Flag(mb, new Vector3(x, 0f, 3.6f), 11f, Pal.Saffron);
                mb.Cylinder(new Vector3(x, 0.3f, 3.6f), 0.12f, 0.1f, 8.6f, 8, S(Pal.Saffron), true);
                mb.Box(new Vector3(x, 0.3f, 3.6f), new Vector3(0.9f, 0.6f, 0.9f), marble);
                Khanda(mb, new Vector3(x, 11.45f, 3.6f), 0.7f, gold);
            }
        }

        // ------------------------------------------------------------------ St. Francis Catholic Church
        static void StFrancisChurch(MeshBuilder mb, float depth)
        {
            // the compound as deep as the church and its fence (z -11 .. +12), not 26 m: it stands in a 24 m gap between
            // Upper Mall Road and Snowview Road, and the 26 m plinth ran out over both (user, 2026-11-15: "church road pe")
            mb.Box(new Vector3(0f, -depth * 0.5f, 0.5f), new Vector3(18f, depth, 23f), M(Atlas.MatStone));
            // the walls are a pale grey-buff stone in the photo (the atlas's stone cell is a dark rubble: the concrete cell is nearer)
            Vector2 stone = M(Atlas.MatConcrete), white = S(Pal.TempleWhite), red = S(Pal.TempleRed), glass = M(Atlas.MatGlass), wood = S(Pal.WoodDark),
                    cap = M(Atlas.MatConcrete), dark = S(Pal.IronBlack);
            var redR = new Rect(red.x, red.y, 0f, 0f);
            // the nave: stone walls, a steep red roof, a gable to the road
            mb.Box(new Vector3(0f, 3f, -2f), new Vector3(9f, 6f, 16f), stone);
            mb.Tri(new Vector3(-4.5f, 6f, 6f), new Vector3(4.5f, 6f, 6f), new Vector3(0f, 10.2f, 6f), stone, Vector3.forward);
            mb.Tri(new Vector3(-4.5f, 6f, -10f), new Vector3(4.5f, 6f, -10f), new Vector3(0f, 10.2f, -10f), stone, Vector3.back);
            mb.QuadDouble(new Vector3(-5.0f, 5.72f, 5.9f), new Vector3(-5.0f, 5.72f, -10.4f), new Vector3(0f, 10.36f, -10.4f), new Vector3(0f, 10.36f, 5.9f), redR, new Vector3(-1f, 1f, 0f));
            mb.QuadDouble(new Vector3(5.0f, 5.72f, -10.4f), new Vector3(5.0f, 5.72f, 5.9f), new Vector3(0f, 10.36f, 5.9f), new Vector3(0f, 10.36f, -10.4f), redR, new Vector3(1f, 1f, 0f));
            foreach (float sx in new[] { -1f, 1f })   // white coping up the gable
                mb.Limb(new Vector3(sx * 4.75f, 5.95f, 6.06f), new Vector3(0f, 10.42f, 6.06f), 0.13f, 0.13f, 4, white);
            mb.Box(new Vector3(0f, 10.62f, 6f), new Vector3(0.5f, 0.45f, 0.5f), white);
            mb.Box(new Vector3(0f, 11.5f, 6f), new Vector3(0.17f, 1.4f, 0.17f), white);
            mb.Box(new Vector3(0f, 11.72f, 6f), new Vector3(0.85f, 0.17f, 0.17f), white);
            // the shield and the two name bands on the gable
            mb.Box(new Vector3(0f, 8.25f, 6.05f), new Vector3(2.0f, 0.3f, 0.06f), white);
            mb.Box(new Vector3(0f, 7.3f, 6.05f), new Vector3(1.1f, 1.25f, 0.08f), white);
            mb.Box(new Vector3(0f, 7.35f, 6.1f), new Vector3(0.14f, 0.8f, 0.04f), red);
            mb.Box(new Vector3(0f, 7.5f, 6.1f), new Vector3(0.55f, 0.14f, 0.04f), red);
            mb.Box(new Vector3(0f, 6.35f, 6.05f), new Vector3(2.9f, 0.3f, 0.06f), white);
            // the white porch with its pointed doorway
            mb.Box(new Vector3(0f, 1.9f, 6.5f), new Vector3(3.8f, 3.8f, 1.1f), white);
            mb.Tri(new Vector3(-1.9f, 3.8f, 7.05f), new Vector3(1.9f, 3.8f, 7.05f), new Vector3(0f, 5.0f, 7.05f), white, Vector3.forward);
            mb.QuadDouble(new Vector3(-2.05f, 3.72f, 7.15f), new Vector3(-2.05f, 3.72f, 5.95f), new Vector3(0f, 5.1f, 5.95f), new Vector3(0f, 5.1f, 7.15f), redR, new Vector3(-1f, 1f, 0f));
            mb.QuadDouble(new Vector3(2.05f, 3.72f, 5.95f), new Vector3(2.05f, 3.72f, 7.15f), new Vector3(0f, 5.1f, 7.15f), new Vector3(0f, 5.1f, 5.95f), redR, new Vector3(1f, 1f, 0f));
            ArchPane(mb, new Vector3(0f, 1.25f, 7.07f), 2.1f, 2.5f, 0.95f, S(Pal.BoatYellow), Vector3.forward);
            ArchPane(mb, new Vector3(0f, 1.2f, 7.09f), 1.7f, 2.4f, 0.8f, wood, Vector3.forward);
            // buttress pinnacles at the front corners, white-capped
            foreach (float x in new[] { -4.5f, 4.5f })
            {
                Oct(mb, new Vector3(x, 0f, 6f), 0.62f, 0.55f, 7.3f, stone);
                Oct(mb, new Vector3(x, 7.3f, 6f), 0.66f, 0f, 1.7f, white, false);
            }
            for (int i = 0; i < 4; i++)   // lancet windows down both sides
                foreach (float x in new[] { -4.52f, 4.52f })
                    ArchPane(mb, new Vector3(x, 3.2f, -8f + i * 3.6f), 0.9f, 2.6f, 0.7f, glass, x > 0 ? Vector3.right : Vector3.left);
            // the bell tower beside the nave, under a tall red spire
            Vector3 tw = new Vector3(6.3f, 0f, 1.5f);   // on the left as you face the door (seen from the front, +x is to the left)
            mb.Box(tw + Vector3.up * 6.5f, new Vector3(3.8f, 13f, 3.8f), stone);
            foreach (var n in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                ArchPane(mb, tw + Vector3.up * 10.6f + n * 1.92f, 0.9f, 1.8f, 0.6f, dark, n);
            mb.Box(tw + Vector3.up * 13.05f, new Vector3(4.2f, 0.2f, 4.2f), white);
            mb.Pyramid(tw + Vector3.up * 13.15f, 4.0f, 4.0f, 1.5f, red);
            Oct(mb, tw + Vector3.up * 13.6f, 1.9f, 0f, 9.4f, red, false);
            mb.Box(tw + Vector3.up * 23.5f, new Vector3(0.14f, 1.3f, 0.14f), white);
            mb.Box(tw + Vector3.up * 23.75f, new Vector3(0.75f, 0.14f, 0.14f), white);
            // the fence at the road: stone pillars, red pickets, open at the middle
            float[] px = { -8f, -5f, -2f, 2f, 5f, 8f };
            for (int k = 0; k < px.Length; k++)
            {
                mb.Box(new Vector3(px[k], 0.8f, 11.5f), new Vector3(0.7f, 1.6f, 0.7f), cap);
                mb.Pyramid(new Vector3(px[k], 1.6f, 11.5f), 0.9f, 0.9f, 0.45f, cap);
                if (k == px.Length - 1 || k == 2) continue;
                mb.Box(new Vector3((px[k] + px[k + 1]) * 0.5f, 0.45f, 11.5f), new Vector3(px[k + 1] - px[k], 0.07f, 0.07f), red);
                mb.Box(new Vector3((px[k] + px[k + 1]) * 0.5f, 1.05f, 11.5f), new Vector3(px[k + 1] - px[k], 0.07f, 0.07f), red);
                for (float x = px[k] + 0.5f; x < px[k + 1] - 0.4f; x += 0.24f) mb.Box(new Vector3(x, 0.8f, 11.5f), new Vector3(0.07f, 1.35f, 0.05f), red);
            }
        }

        /// <summary>The masjid's portal in depth (3 Dec; Street View 29.39100 79.45364): a frame 0.8 m proud round the
        /// big pointed arch so the arch reads as a deep iwan, cusps along its edge, the black-and-white checker inlay on
        /// the frame, the carved wooden door in panels with brass studs, the white gate and steps down to the road.
        /// p: the portal's front face (z).</summary>
        static void PortalDepth(MeshBuilder mb, float p, Vector2 white, Vector2 dark, Vector2 wood, Vector2 gold, Vector2 marble)
        {
            const float hw = 1.7f, spring = 6.7f, apex = 8.7f, ow = 2.3f, top = 9.5f, fd = 0.8f;
            float fz = p + fd;                                   // the frame's front face
            foreach (float s in new[] { -1f, 1f })
            {
                mb.Box(new Vector3(s * (hw + ow) * 0.5f, spring * 0.5f, p + fd * 0.5f), new Vector3(ow - hw, spring, fd), white);   // jamb
                // the spandrel over each half of the arch, front face, and the arch's soffit behind it
                mb.Quad(new Vector3(s * ow, spring, fz), new Vector3(s * hw, spring, fz), new Vector3(0f, apex, fz), new Vector3(s * ow, apex, fz), white, Vector3.forward);
                mb.Quad(new Vector3(s * ow, apex, fz), new Vector3(0f, apex, fz), new Vector3(0f, top, fz), new Vector3(s * ow, top, fz), white, Vector3.forward);
                mb.Quad(new Vector3(s * ow, spring, p), new Vector3(s * ow, spring, fz), new Vector3(s * ow, top, fz), new Vector3(s * ow, top, p), white, Vector3.right * s);
                Vector3 a = new Vector3(s * hw, spring, 0f), b = new Vector3(0f, apex, 0f);
                mb.Quad(a + Vector3.forward * p, a + Vector3.forward * fz, b + Vector3.forward * fz, b + Vector3.forward * p, white, Vector3.down + Vector3.right * -s);
                // cusps along the arch edge, and down the jamb's inner edge
                for (int k = 0; k <= 6; k++)
                {
                    Vector3 c = Vector3.Lerp(a, b, k / 6f) + new Vector3(-s * 0.12f, -0.1f, fz - 0.03f);
                    mb.Sphere(c, new Vector3(0.17f, 0.17f, 0.07f), 6, 3, white);
                }
                for (float y = 1.2f; y < spring; y += 0.9f)
                    mb.Sphere(new Vector3(s * (hw - 0.04f), y, fz - 0.03f), new Vector3(0.06f, 0.2f, 0.05f), 6, 3, white);
            }
            mb.Box(new Vector3(0f, top + 0.12f, p + fd * 0.5f + 0.05f), new Vector3(ow * 2f + 0.3f, 0.24f, fd + 0.1f), white);   // cornice
            // the checker inlay: a band of black squares on alternate cells up both jambs and over the top
            const float cs = 0.24f;
            for (int i = 0; ; i++)
            {
                float y = 0.3f + i * cs;
                if (y > top - 0.2f) break;
                for (int j = 0; j < 2; j++)
                    if (((i + j) & 1) == 0)
                        foreach (float s in new[] { -1f, 1f })
                        {
                            float x = s * (ow - 0.06f - cs * 0.5f - j * cs);   // on the jamb / outer spandrel, clear of the arch
                            mb.Box(new Vector3(x, y, fz + 0.01f), new Vector3(cs, cs, 0.02f), dark);
                        }
            }
            for (float x = -ow + 0.06f + cs * 0.5f; x < ow - 0.06f; x += cs)
                for (int j = 0; j < 2; j++)
                    if ((Mathf.RoundToInt((x + ow) / cs) + j & 1) == 0)
                        mb.Box(new Vector3(x, top - 0.12f - j * cs, fz + 0.01f), new Vector3(cs, cs, 0.02f), dark);
            // the carved door: two leaves of raised panels, a dark meeting line, brass studs
            const float dz = 0.1f;
            for (int leaf = 0; leaf < 2; leaf++)
            {
                float lx = leaf == 0 ? -0.5f : 0.5f;
                for (int r = 0; r < 4; r++)
                {
                    float y = 0.45f + r * 0.72f;
                    mb.Box(new Vector3(lx, y, p + dz + 0.03f), new Vector3(0.72f, 0.55f, 0.06f), wood);
                    mb.Box(new Vector3(lx, y, p + dz + 0.07f), new Vector3(0.5f, 0.35f, 0.04f), wood);
                    foreach (float sx in new[] { -0.3f, 0.3f }) mb.Sphere(new Vector3(lx + sx, y + 0.24f, p + dz + 0.07f), Vector3.one * 0.03f, 5, 3, gold);
                }
            }
            mb.Box(new Vector3(0f, 1.5f, p + dz + 0.04f), new Vector3(0.04f, 3.0f, 0.08f), dark);
            // the white gate at the plinth's front, and steps down to the road
            const float gz = 8.25f;
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 gp = new Vector3(s * 3.9f, 0f, gz);
                mb.Box(gp + Vector3.up * 1.6f, new Vector3(0.7f, 3.2f, 0.7f), white);
                mb.Box(gp + Vector3.up * 3.25f, new Vector3(0.9f, 0.12f, 0.9f), white);
                mb.Sphere(gp + Vector3.up * 3.3f, new Vector3(0.38f, 0.5f, 0.38f), 8, 4, white, 0f, 90f);
                mb.Cylinder(gp + Vector3.up * 3.75f, 0.03f, 0f, 0.3f, 4, gold, false);
            }
            for (int k = 0; k < 3; k++)
            {
                float stepTop = -0.17f * (k + 1);   // each one a riser lower, out towards the road
                mb.Box(new Vector3(0f, stepTop - 0.3f, 8.5f + 0.19f + k * 0.38f), new Vector3(7.2f + k * 0.4f, 0.6f, 0.38f), marble);
            }
        }

        // ------------------------------------------------------------------ Jama Masjid
        static void JamaMasjid(MeshBuilder mb, float depth)
        {
            const float W = 30f, D = 12f, F = 4.3f;   // width, depth, storey height
            Plinth(mb, new Vector3(W + 4f, 0f, D + 5f), depth, M(Atlas.MatMarble));
            Vector2 white = S(Pal.TempleWhite), dark = S(Pal.IronBlack), jali = S(Pal.StoneGrey), gold = S(Pal.Gold), wood = S(Pal.WoodDark), shade = S(Pal.Concrete);
            float zf = D * 0.5f;
            mb.Box(new Vector3(0f, F, 0f), new Vector3(W, F * 2f, D), white);

            void Jali(Vector3 jc, Vector3 jn)   // a bay: black outline, white panel, a pierced screen under a cusped head
            {
                var jq = Quaternion.LookRotation(jn);
                mb.Box(jc + jn * 0.03f, new Vector3(1.75f, 3.1f, 0.05f), jq, dark);
                mb.Box(jc + jn * 0.06f, new Vector3(1.55f, 2.9f, 0.05f), jq, white);
                mb.Box(jc + Vector3.down * 0.35f + jn * 0.09f, new Vector3(0.95f, 1.9f, 0.05f), jq, jali);
                ArchPane(mb, jc + Vector3.up * 0.9f + jn * 0.12f, 0.95f, 0.6f, 0.55f, jali, jn);
                // depth (3 Dec): pilasters proud of the wall either side, a sill, cusps along the head
                foreach (float s in new[] { -1f, 1f })
                    mb.Box(jc + jq * new Vector3(s * 0.88f, 0f, 0f) + jn * 0.16f, new Vector3(0.16f, 3.1f, 0.3f), jq, white);
                mb.Box(jc + Vector3.down * 1.38f + jn * 0.18f, new Vector3(1.9f, 0.12f, 0.36f), jq, white);
                Vector3 jr = jq * Vector3.right;
                for (int k = 0; k <= 4; k++)
                {
                    float t = k / 4f, side = t < 0.5f ? -1f : 1f, f = Mathf.Abs(t - 0.5f) * 2f;   // up one slope, down the other
                    Vector3 cp = jc + Vector3.up * (0.9f + 0.3f + (1f - f) * 0.55f) + jr * (side * f * 0.475f) + jn * 0.14f;
                    mb.Sphere(cp, new Vector3(0.11f, 0.11f, 0.05f), 6, 3, white);
                }
            }
            void Chajja(float cy, float cz, float cw, float xc)   // a projecting slab with a row of lobes under its edge
            {
                mb.Box(new Vector3(xc, cy, cz + 0.45f), new Vector3(cw + 0.9f, 0.16f, 0.9f), white);
                for (float lx = xc - cw * 0.5f + 0.2f; lx <= xc + cw * 0.5f - 0.1f; lx += 1.0f)
                    mb.Sphere(new Vector3(lx, cy - 0.08f, cz + 0.86f), new Vector3(0.5f, 0.34f, 0.1f), 6, 3, white, -90f, 0f);
            }
            void Turret(Vector3 tb, float tr, float th)   // the little kiosks along every parapet
            {
                mb.Cylinder(tb, tr, tr * 0.9f, th, 6, white, false);
                mb.Cylinder(tb + Vector3.up * th, tr * 1.6f, tr * 1.6f, 0.07f, 6, white, true, true);
                mb.Sphere(tb + Vector3.up * (th + 0.07f), new Vector3(tr * 1.5f, tr * 2.0f, tr * 1.5f), 6, 3, white, 0f, 90f);
                mb.Cylinder(tb + Vector3.up * (th + 0.07f + tr * 1.9f), 0.03f, 0f, 0.28f, 4, gold, false);
            }

            for (int floor = 0; floor < 2; floor++)
            {
                float y0 = floor * F;
                Chajja(y0 + F - 0.1f, zf, W, 0f);
                for (int b = 0; b < 12; b++)
                {
                    float x = -W * 0.5f + 1.25f + b * 2.5f;
                    if (Mathf.Abs(x) < 3.2f) continue;   // the portal
                    Jali(new Vector3(x, y0 + 1.95f, zf), Vector3.forward);
                }
                foreach (float sx in new[] { -1f, 1f })
                    for (int b = 0; b < 4; b++)
                        Jali(new Vector3(sx * W * 0.5f, y0 + 1.95f, -zf + 1.5f + b * 3f), sx > 0 ? Vector3.right : Vector3.left);
            }
            // the parapet with its row of kiosks
            float roof = F * 2f;
            mb.Box(new Vector3(0f, roof + 0.45f, zf - 0.12f), new Vector3(W, 0.9f, 0.24f), white);
            mb.Box(new Vector3(0f, roof + 0.45f, -zf + 0.12f), new Vector3(W, 0.9f, 0.24f), white);
            foreach (float sx in new[] { -1f, 1f }) mb.Box(new Vector3(sx * (W * 0.5f - 0.12f), roof + 0.45f, 0f), new Vector3(0.24f, 0.9f, D), white);
            for (int b = 0; b <= 12; b++)
            {
                float x = -W * 0.5f + b * 2.5f;
                if (Mathf.Abs(x) < 3.4f || b == 0) continue;
                Turret(new Vector3(x, roof + 0.9f, zf - 0.12f), 0.17f, 0.9f);
            }
            // the portal: taller than the wall, a deep pointed arch round the door, slim turrets at its sides
            float p = zf + 1.1f;
            mb.Box(new Vector3(0f, 5.3f, zf + 0.5f), new Vector3(6.2f, 10.6f, 1.2f), white);
            mb.Box(new Vector3(0f, 5.0f, p + 0.01f), new Vector3(4.6f, 9.2f, 0.04f), dark);
            mb.Box(new Vector3(0f, 5.0f, p + 0.03f), new Vector3(4.4f, 9.0f, 0.04f), white);
            ArchPane(mb, new Vector3(0f, 3.4f, p + 0.06f), 3.4f, 6.6f, 2.0f, shade, Vector3.forward);
            ArchPane(mb, new Vector3(0f, 1.6f, p + 0.08f), 2.0f, 3.2f, 1.0f, wood, Vector3.forward);
            PortalDepth(mb, p, white, dark, wood, gold, M(Atlas.MatMarble));
            mb.Box(new Vector3(0f, 11.05f, zf + 0.5f), new Vector3(6.2f, 0.9f, 0.3f), white);
            foreach (float x in new[] { -3.1f, 3.1f })
            {
                Oct(mb, new Vector3(x, 0f, zf + 1.0f), 0.42f, 0.36f, 11.6f, white);
                Turret(new Vector3(x, 11.6f, zf + 1.0f), 0.3f, 1.0f);
            }
            for (float x = -2f; x <= 2.01f; x += 1f) Turret(new Vector3(x, 11.5f, zf + 0.5f), 0.14f, 0.6f);
            // the upper prayer room, set back, an arcade along its front, and the ribbed dome over it
            Vector3 u = new Vector3(-2.5f, roof, -1.2f);   // seen from the Flats: the dome right of the middle, the minaret at the left end
            mb.Box(u + Vector3.up * 1.6f, new Vector3(19f, 3.2f, 7f), white);
            for (int b = 0; b < 7; b++) ArchPane(mb, u + new Vector3(-7.8f + b * 2.6f, 1.25f, 3.52f), 1.5f, 1.7f, 0.75f, shade, Vector3.forward);
            Chajja(roof + 3.1f, u.z + 3.5f, 19f, u.x);
            mb.Box(u + new Vector3(0f, 3.5f, 3.4f), new Vector3(19f, 0.6f, 0.2f), white);
            for (float x = -9.5f; x <= 9.51f; x += 2.375f) Turret(u + new Vector3(x, 3.8f, 3.4f), 0.15f, 0.7f);
            Vector3 dm = u + new Vector3(-2f, 3.2f, 0f);
            Oct(mb, dm, 3.2f, 3.2f, 1.5f, white);
            mb.Cylinder(dm + Vector3.up * 1.5f, 3.35f, 3.35f, 0.14f, 16, white, true, true);
            mb.Sphere(dm + Vector3.up * 1.64f, new Vector3(3.2f, 3.5f, 3.2f), 16, 6, white, 0f, 90f);
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI / 8f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 last = dm + Vector3.up * 1.64f + dir * 3.22f;
                for (int s = 1; s <= 5; s++)
                {
                    float la = s * 17f * Mathf.Deg2Rad;
                    Vector3 q = dm + Vector3.up * (1.64f + Mathf.Sin(la) * 3.52f) + dir * (Mathf.Cos(la) * 3.22f);
                    mb.Limb(last, q, 0.05f, 0.05f, 4, shade, false);
                    last = q;
                }
            }
            mb.Sphere(dm + Vector3.up * 5.3f, Vector3.one * 0.3f, 8, 4, gold);
            mb.Cylinder(dm + Vector3.up * 5.5f, 0.07f, 0f, 1.0f, 5, gold, false);
            for (int k = 0; k < 8; k++)   // turrets round the dome's drum
            {
                float a = Mathf.PI / 8f + k * Mathf.PI / 4f;
                Turret(dm + new Vector3(Mathf.Cos(a) * 3.2f, 1.5f, Mathf.Sin(a) * 3.2f), 0.16f, 0.7f);
            }
            // the minaret at the corner: eight-sided to the roof, two balconies, a lantern and a pointed cap (about 21 m)
            Vector3 m = new Vector3(W * 0.5f - 1.7f, 0f, zf - 1.7f);
            Oct(mb, m, 1.55f, 1.5f, roof + 3.0f, white);
            foreach (var n in new[] { Vector3.forward, Vector3.right })
            {
                ArchPane(mb, m + Vector3.up * (roof + 1.4f) + n * (1.5f * Mathf.Cos(Mathf.PI / 8f) + 0.02f), 0.5f, 0.9f, 0.3f, shade, n);
                ArchPane(mb, m + Vector3.up * 6.2f + n * (1.52f * Mathf.Cos(Mathf.PI / 8f) + 0.02f), 0.5f, 0.9f, 0.3f, shade, n);
            }
            float y = roof + 3.0f;
            mb.Cylinder(m + Vector3.up * (y - 0.3f), 1.5f, 2.15f, 0.3f, 12, white, false);
            mb.Cylinder(m + Vector3.up * y, 2.15f, 2.15f, 0.16f, 12, white, true, true);
            mb.Cylinder(m + Vector3.up * (y + 0.16f), 2.05f, 2.05f, 0.55f, 12, white, false);
            mb.Cylinder(m + Vector3.up * (y + 0.16f), 1.02f, 0.95f, 5.0f, 12, white, false);
            y += 5.16f;
            mb.Cylinder(m + Vector3.up * (y - 0.25f), 0.95f, 1.6f, 0.25f, 12, white, false);
            mb.Cylinder(m + Vector3.up * y, 1.6f, 1.6f, 0.14f, 12, white, true, true);
            mb.Cylinder(m + Vector3.up * (y + 0.14f), 1.52f, 1.52f, 0.45f, 12, white, false);
            mb.Cylinder(m + Vector3.up * (y + 0.14f), 0.78f, 0.74f, 2.3f, 10, white, false);
            for (int k = 0; k < 4; k++)
            {
                Vector3 n = Quaternion.Euler(0f, k * 90f, 0f) * Vector3.forward;
                ArchPane(mb, m + Vector3.up * (y + 1.2f) + n * 0.78f, 0.4f, 0.9f, 0.3f, shade, n);
            }
            y += 2.44f;
            mb.Cylinder(m + Vector3.up * y, 1.08f, 1.08f, 0.18f, 12, white, true, true);
            mb.Sphere(m + Vector3.up * (y + 0.18f), new Vector3(0.85f, 1.35f, 0.85f), 12, 5, white, 0f, 90f);
            mb.Sphere(m + Vector3.up * (y + 1.7f), Vector3.one * 0.2f, 6, 4, gold);
            mb.Cylinder(m + Vector3.up * (y + 1.85f), 0.05f, 0f, 0.7f, 5, gold, false);
        }
    }
}
