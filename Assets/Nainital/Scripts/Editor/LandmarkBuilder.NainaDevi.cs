using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Naina Devi Mandir laid out as it is (owner, 3 Dec 2026: "naina devi mandir is still wrong layout built..see this
    /// video from 10:35 for better naina devi area POV", youtube dIrYWeXXAHs; frames in D:\Unity\ref\naina_yt_dec3, with
    /// the Esri satellite of the north tip of the lake):
    /// - the red twin-arched gate on the Tibetan market square (WorldBuilder.Gates.cs TempleGate) opens on a wide flight of
    ///   grey marble steps between marble cheek walls, going DOWN ~1.9 m into the court (the old build stood the temple on a
    ///   raised plinth with the gate behind its dharamshala);
    /// - one big open court of grey-white marble slabs runs from the foot of the steps to the lake's railing, two small
    ///   white chhatris on the railing, a peepal on a round marble planter in the middle, benches, green notice boards;
    /// - the main temple stands in the court on a marble plinth with steps all along its front (towards the way in): a
    ///   white sanctum inside a ring of slim yellow posts under a wide square red tin roof with a yellow edge, above it a
    ///   white eight-sided drum with lavender arched niches between yellow bands, a steep red eight-sided spire, gold kalash;
    /// - the Hanuman shrine at the foot of the steps on the right: orange walls, dark stone pillars, the orange idol in the
    ///   open front, a red roof and a small upper storey, the big brass bell hanging before it;
    /// - along the left side a row of orange two-storey shrines with balconies, carved dark wood fronts, stone pillars, red
    ///   roofs with small spires; the pink dharamshala at the back left.
    /// Local frame: +z from the gate towards the lake, y = 0 the court's top; the gate is at z = -21, NdDrop above.
    /// </summary>
    public static partial class LandmarkBuilder
    {
        static Site? nainaSite;
        static float nainaDrop = 1.9f;
        const float NdGateBack = 21f;                                       // the court's centre this far behind the gate
        const float NdDrop = 1.9f;                                          // the court this far below the gate's square
        const float NdX0 = -16f, NdX1 = 14f, NdZ0 = -15f, NdZ1 = 12f;      // the court
        const float NdStairW = 4.6f, NdStairZ0 = -20.6f;                    // the flight: from the gate's back down to the court

        static Vector2 NdW(Site s, float x, float z) { var p = s.origin + s.rot * new Vector3(x, 0f, z); return new Vector2(p.x, p.z); }

        /// <summary>Is p on the flight of steps from the gate down into the court (or within pad of it)? The chowk's edge
        /// wall leaves it open (WorldBuilder.Chowk.cs).</summary>
        internal static bool NearNainaStairs(Vector2 p, float pad)
        {
            if (!nainaSite.HasValue) return false;
            var s = nainaSite.Value;
            Vector3 l = Quaternion.Inverse(s.rot) * (new Vector3(p.x, s.origin.y, p.y) - s.origin);
            return Mathf.Abs(l.x) < NdStairW * 0.5f + pad && l.z > NdStairZ0 - 1.5f - pad && l.z < NdZ0 + pad;
        }

        /// <summary>Before the houses: the site (behind the gate, along the way in from the Tibetan market square), the court's
        /// ground lowered to its level and a ramp under the steps, the data's houses inside the court left out.</summary>
        internal static void PlanNainaDevi(WorldCtx ctx)
        {
            nainaSite = null;
            var gate = ctx.Poi("Naina Devi Gate");
            var plaza = ctx.Poi("Tibetan Market");
            if (!gate.HasValue || !plaza.HasValue) { Debug.LogWarning("[Nainital] Naina Devi plan: no gate / Tibetan Market POI"); return; }
            Vector2 d = (gate.Value - plaza.Value).normalized;
            float gateY = ctx.H(gate.Value);
            float courtY = Mathf.Max(gateY - NdDrop, ctx.lakeY + 0.9f);
            Vector2 o = gate.Value + d * NdGateBack;
            var s = new Site { origin = new Vector3(o.x, courtY, o.y), rot = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0f) };
            nainaDrop = gateY - courtY;

            var t = ctx.terrain;
            var td = t.terrainData;
            int res = td.heightmapResolution;
            Vector3 tp = t.transform.position, sz = td.size;
            float cx = (res - 1) / sz.x, cz = (res - 1) / sz.z, R = 34f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt((o.x - R - tp.x) * cx), 0, res - 1), x1 = Mathf.Clamp(Mathf.CeilToInt((o.x + R - tp.x) * cx), 0, res - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((o.y - R - tp.z) * cz), 0, res - 1), z1 = Mathf.Clamp(Mathf.CeilToInt((o.y + R - tp.z) * cz), 0, res - 1);
            int w = x1 - x0 + 1, h = z1 - z0 + 1;
            var hs = td.GetHeights(x0, z0, w, h);
            var inv = Quaternion.Inverse(s.rot);
            float minG = float.MaxValue;
            int lowered = 0;
            for (int zi = 0; zi < h; zi++)
                for (int xi = 0; xi < w; xi++)
                {
                    var q = new Vector3(tp.x + (x0 + xi) / cx, courtY, tp.z + (z0 + zi) / cz);
                    if (ctx.InLake(new Vector2(q.x, q.z))) continue;
                    Vector3 l = inv * (q - s.origin);
                    float cur = tp.y + hs[zi, xi] * sz.y, want = float.NaN;
                    float outC = Mathf.Max(Mathf.Max(NdX0 - l.x, l.x - NdX1), Mathf.Max(NdZ0 - l.z, l.z - NdZ1));
                    if (outC <= 0f) { want = courtY - 0.08f; minG = Mathf.Min(minG, cur); }
                    else if (outC < 3f && l.z > NdZ0 + 0.5f) want = Mathf.Lerp(courtY - 0.08f, cur, Mathf.SmoothStep(0f, 1f, outC / 3f));   // round the sides and the lake side; behind the back wall the square stays
                    if (Mathf.Abs(l.x) <= NdStairW * 0.5f + 0.6f && l.z >= NdStairZ0 - 0.4f && l.z <= NdZ0)
                    {
                        float k = Mathf.InverseLerp(NdStairZ0 + 1f, NdZ0, l.z);
                        float ramp = Mathf.Lerp(gateY, courtY, k) - 0.12f;   // under the treads
                        want = float.IsNaN(want) ? ramp : Mathf.Min(want, ramp);
                    }
                    if (float.IsNaN(want) || want >= cur) continue;
                    hs[zi, xi] = Mathf.Clamp01((want - tp.y) / sz.y);
                    lowered++;
                }
            td.SetHeights(x0, z0, hs);
            s.depth = Mathf.Clamp(courtY - (minG == float.MaxValue ? courtY : minG) + 0.8f, 1.2f, 8f);
            nainaSite = s;
            // the data's houses standing in the court or on the steps are left out - in the house loop, after their random
            // picks are drawn (IsNainaSkip), so every other house of the town stays as it was (a keep-clear circle would drop
            // them before the draw and change every later house)
            nainaSkip.Clear();
            var hd = ctx.world.houses;
            for (int i = 0; i + 8 < hd.Length; i += 9)
            {
                Vector2 hc = new Vector2(hd[i], hd[i + 1]);
                if ((hc - o).sqrMagnitude > 45f * 45f) continue;
                Quaternion hq = Quaternion.Euler(0f, hd[i + 4], 0f);
                Vector3 hr = hq * Vector3.right * (hd[i + 2] * 0.5f - 0.4f), hf = hq * Vector3.forward * (hd[i + 3] * 0.5f - 0.4f);
                foreach (var pt in new[] { Vector3.zero, hr + hf, hr - hf, -hr + hf, -hr - hf })
                {
                    Vector3 l = inv * (new Vector3(hc.x, courtY, hc.y) + pt - s.origin);
                    bool inCourt = l.x > NdX0 && l.x < NdX1 && l.z > NdZ0 && l.z < NdZ1;
                    bool onSteps = Mathf.Abs(l.x) < NdStairW * 0.5f + 0.5f && l.z > NdStairZ0 && l.z <= NdZ0;
                    if (inCourt || onSteps) { nainaSkip.Add(i / 9); break; }
                }
            }
            Debug.Log($"[Nainital] Naina Devi plan: court at {courtY:F2} ({nainaDrop:F2} m below the gate), centre ({o.x:F1}, {o.y:F1}), heading {s.rot.eulerAngles.y:F0} deg, {lowered} samples lowered, houses left out: {string.Join(", ", nainaSkip)}");
        }

        static readonly System.Collections.Generic.HashSet<int> nainaSkip = new System.Collections.Generic.HashSet<int>();
        /// <summary>A house of the data standing in Naina Devi's court (left out after its random picks are drawn).</summary>
        internal static bool IsNainaSkip(int id) => nainaSkip.Contains(id);

        /// <summary>When the temple is built (after the houses): nothing else of the town's later steps (trees, lamps,
        /// benches, grass...) stands in the court or on the steps.</summary>
        static void KeepNainaCourtClear(WorldCtx ctx, Site s)
        {
            for (float lz = NdZ0 + 2f; lz <= NdZ1 - 1.9f; lz += 3.5f)
                for (float lx = NdX0 + 2f; lx <= NdX1 - 1.9f; lx += 3.5f) ctx.keepClear.Add((NdW(s, lx, lz), 2.6f));
            for (float lz = NdStairZ0 + 0.5f; lz < NdZ0; lz += 2f) ctx.keepClear.Add((NdW(s, 0f, lz), 2.6f));
        }

        // ------------------------------------------------------------------ the temple and its court
        static void NainaDeviTemple(MeshBuilder mb, float depth)
        {
            float drop = nainaDrop;
            Vector2 white = S(Pal.TempleWhite), red = S(Pal.TempleRed), orange = M(Atlas.MatTempleOrange), gold = M(Atlas.MatGold),
                    yellow = S(Pal.BoatYellow), marble = M(Atlas.MatMarble), dark = S(Pal.IronBlack), wood = S(Pal.WoodDark),
                    lavender = S(Pal.SareePink), stone = S(Pal.StoneGrey), darkStone = M(Atlas.MatDarkStone), green = S(Pal.Oak),
                    pink = S(Pal.SareePink), saffron = S(Pal.Saffron), boardGreen = S(Pal.BoatGreen), concrete = M(Atlas.MatConcrete);
            Vector3 W(Vector3 local) => mb.M.MultiplyPoint3x4(local);
            void LedL(Vector3 a, Vector3 b, Color col, float sp = 0.1f) => WorldBuilder.Led(W(a), W(b), col, sp, 0.05f, 2.6f);
            void LedRect(Vector3 at, float hx, float hz, Color col)
            {
                var q = new[] { new Vector3(-hx, 0, -hz), new Vector3(hx, 0, -hz), new Vector3(hx, 0, hz), new Vector3(-hx, 0, hz) };
                for (int k = 0; k < 4; k++) LedL(at + q[k], at + q[(k + 1) % 4], col);
            }
            void Railing(Vector3 a, Vector3 b, float baseY, Vector2 post, Vector2 rail)
            {
                Vector3 dd = b - a; float len = new Vector2(dd.x, dd.z).magnitude;
                var rq = Quaternion.LookRotation(new Vector3(dd.x, 0f, dd.z).normalized);
                Vector3 m = (a + b) * 0.5f;
                mb.Box(new Vector3(m.x, baseY + 0.95f, m.z), new Vector3(0.07f, 0.07f, len), rq, rail);
                mb.Box(new Vector3(m.x, baseY + 0.5f, m.z), new Vector3(0.05f, 0.05f, len), rq, rail);
                for (float sd = 0f; sd <= len + 0.01f; sd += 1.5f)
                {
                    Vector3 p = a + dd.normalized * sd;
                    mb.Box(new Vector3(p.x, baseY + 0.5f, p.z), new Vector3(0.09f, 1.0f, 0.09f), rq, post);
                }
            }
            Color goldL = WorldBuilder.LedGold, whiteL = WorldBuilder.LedWhite, warm = WorldBuilder.LedWarm;

            // 1. the court: marble slabs, a skirt down to the ground, dark joints every 1.2 m
            float cxm = (NdX0 + NdX1) * 0.5f, czm = (NdZ0 + NdZ1) * 0.5f, cw = NdX1 - NdX0, cd = NdZ1 - NdZ0;
            mb.Box(new Vector3(cxm, -(depth + 0.6f) * 0.5f, czm), new Vector3(cw, depth + 0.6f, cd), marble);
            for (float x = NdX0 + 1.2f; x < NdX1 - 0.1f; x += 1.2f) mb.Box(new Vector3(x, 0.006f, czm), new Vector3(0.035f, 0.012f, cd), stone);
            for (float z = NdZ0 + 1.2f; z < NdZ1 - 0.1f; z += 1.2f) mb.Box(new Vector3(cxm, 0.006f, z), new Vector3(cw, 0.012f, 0.035f), stone);

            // 2. the walls: the back one retains the square (the gate's level) with a red railing on top, open for the steps;
            //    the sides are compound walls, white with a red band; the lake side a low marble wall with a railing
            float top = drop + 0.1f;
            foreach (var (xa, xb) in new[] { (NdX0, -NdStairW * 0.5f - 0.4f), (NdStairW * 0.5f + 0.4f, NdX1) })
            {
                mb.Box(new Vector3((xa + xb) * 0.5f, (top - 0.4f) * 0.5f, NdZ0 - 0.3f), new Vector3(xb - xa, top + 0.4f, 0.6f), concrete);
                mb.Box(new Vector3((xa + xb) * 0.5f, top + 0.05f, NdZ0 - 0.3f), new Vector3(xb - xa, 0.1f, 0.7f), marble);
                Railing(new Vector3(xa, 0f, NdZ0 - 0.45f), new Vector3(xb, 0f, NdZ0 - 0.45f), top + 0.1f, red, red);
            }
            foreach (float x in new[] { NdX0 - 0.2f, NdX1 + 0.2f })
            {
                mb.Box(new Vector3(x, 0.8f - 0.3f, czm), new Vector3(0.4f, 2.2f, cd), white);
                mb.Box(new Vector3(x, 1.75f, czm), new Vector3(0.46f, 0.2f, cd), red);
            }
            mb.Box(new Vector3(cxm, 0.25f, NdZ1 - 0.15f), new Vector3(cw, 0.5f, 0.3f), marble);
            Railing(new Vector3(NdX0, 0f, NdZ1 - 0.15f), new Vector3(NdX1, 0f, NdZ1 - 0.15f), 0.5f, white, stone);

            // 3. the flight from the gate: a landing at the gate's level, then grey marble steps down between cheek walls
            int nSteps = Mathf.Clamp(Mathf.RoundToInt(drop / 0.17f), 4, 20);
            float rise = drop / nSteps, landing = 1.0f, run = (NdZ0 - (NdStairZ0 + landing)) / nSteps;
            mb.Box(new Vector3(0f, drop - 0.4f, NdStairZ0 + landing * 0.5f), new Vector3(NdStairW, 0.8f, landing), marble);
            for (int k = 0; k < nSteps; k++)
            {
                float tz = drop - (k + 1) * rise;
                float z = NdStairZ0 + landing + (k + 0.5f) * run;
                mb.Box(new Vector3(0f, (tz - 0.5f) * 0.5f, z), new Vector3(NdStairW, tz + 0.5f, run), marble);
                mb.Box(new Vector3(0f, tz + 0.004f, z - run * 0.5f + 0.04f), new Vector3(NdStairW, 0.01f, 0.06f), stone);   // the nosing line
            }
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * (NdStairW * 0.5f + 0.2f), len = NdZ0 - NdStairZ0;
                mb.Box(new Vector3(x, (drop + 0.9f - 0.5f) * 0.5f, NdStairZ0 + len * 0.5f), new Vector3(0.4f, drop + 0.9f + 0.5f, len), marble);
                mb.Box(new Vector3(x, drop + 0.95f, NdStairZ0 + len * 0.5f), new Vector3(0.5f, 0.1f, len + 0.1f), concrete);
            }

            // 4. the main temple, its front to the way in
            Vector3 c = new Vector3(-4.5f, 0f, -1.5f);
            const float P = 1.0f;   // the plinth
            mb.Box(c + new Vector3(0f, P * 0.5f, 0f), new Vector3(10f, P, 10f), marble);
            for (int k = 0; k < 5; k++) mb.Box(c + new Vector3(0f, P - (k + 1) * 0.2f + 0.1f, -5.2f - k * 0.32f), new Vector3(10f, 0.2f, 0.32f + 0.02f), marble);   // steps along the front
            for (int k = 0; k < 14; k++)   // red posts with gold caps round the plinth's edge (not the front)
            {
                float a = k / 13f;
                foreach (var (p0, p1) in new[] { (new Vector3(-4.8f, 0, -4.8f), new Vector3(-4.8f, 0, 4.8f)), (new Vector3(-4.8f, 0, 4.8f), new Vector3(4.8f, 0, 4.8f)), (new Vector3(4.8f, 0, 4.8f), new Vector3(4.8f, 0, -4.8f)) })
                {
                    Vector3 p = c + Vector3.Lerp(p0, p1, a) + Vector3.up * P;
                    mb.Box(p + Vector3.up * 0.4f, new Vector3(0.12f, 0.8f, 0.12f), red);
                    mb.Box(p + Vector3.up * 0.84f, new Vector3(0.16f, 0.08f, 0.16f), gold);
                }
            }
            Vector3 b0 = c + Vector3.up * P;
            mb.Box(b0 + new Vector3(0f, 1.6f, 0f), new Vector3(5.2f, 3.2f, 5.2f), white);                     // the sanctum
            mb.Box(b0 + new Vector3(0f, 0.35f, 0f), new Vector3(5.3f, 0.7f, 5.3f), lavender);                 // its pink foot band
            mb.Box(b0 + new Vector3(0f, 1.5f, -2.62f), new Vector3(1.9f, 2.9f, 0.06f), gold);                 // the silver-gold door frame
            mb.Box(b0 + new Vector3(0f, 1.4f, -2.66f), new Vector3(1.3f, 2.5f, 0.05f), dark);
            foreach (var n in new[] { Vector3.left, Vector3.right, Vector3.forward })
                ArchPane(mb, b0 + Vector3.up * 1.7f + n * 2.62f, 1.0f, 1.4f, 0.5f, lavender, n);
            for (int k = 0; k < 12; k++)   // the ring of slim yellow posts under the eave
            {
                int side = k / 3, j = k % 3;
                float u = -3.9f + j * 3.9f;
                Vector3 p = side == 0 ? new Vector3(u, 0, -3.9f) : side == 1 ? new Vector3(3.9f, 0, u) : side == 2 ? new Vector3(-u, 0, 3.9f) : new Vector3(-3.9f, 0, -u);
                mb.Cylinder(b0 + p, 0.1f, 0.1f, 3.3f, 8, yellow, false);
                mb.Box(b0 + p + Vector3.up * 0.15f, new Vector3(0.3f, 0.3f, 0.3f), red);
            }
            mb.Box(b0 + Vector3.up * 3.35f, new Vector3(9.4f, 0.18f, 9.4f), yellow);                          // the eave's yellow edge
            mb.Box(b0 + Vector3.up * 3.45f, new Vector3(9.0f, 0.05f, 9.0f), red);
            mb.Pyramid(b0 + Vector3.up * 3.46f, 9.0f, 9.0f, 2.6f, red);                                      // the wide square tin roof
            Oct(mb, b0 + Vector3.up * 4.3f, 2.6f, 2.6f, 0.16f, yellow, true, true);
            Oct(mb, b0 + Vector3.up * 4.45f, 2.45f, 2.45f, 1.9f, white);                                      // the drum
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                Vector3 n = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                ArchPane(mb, b0 + Vector3.up * 5.4f + n * (2.45f * Mathf.Cos(Mathf.PI / 8f) + 0.02f), 0.9f, 0.9f, 0.35f, lavender, n);
            }
            Oct(mb, b0 + Vector3.up * 6.33f, 2.62f, 2.62f, 0.16f, yellow, true, true);
            Oct(mb, b0 + Vector3.up * 6.48f, 2.95f, 0f, 4.2f, red, false);                                    // the spire
            Kalash(mb, b0 + Vector3.up * 10.4f, 0.6f, gold);
            WorldBuilder.Accent(W(b0 + new Vector3(0f, 2.4f, -4.5f)), new Color(1f, 0.78f, 0.5f), 8f, 11f);
            WorldBuilder.Accent(W(b0 + new Vector3(0f, 1.4f, -2.2f)), new Color(1f, 0.55f, 0.25f), 4f, 6f);   // the lamp inside
            LedRect(b0 + Vector3.up * 3.47f, 4.7f, 4.7f, goldL);
            for (int k = 0; k < 4; k++)
            {
                float a = Mathf.PI / 4f + k * Mathf.PI / 2f;
                LedL(b0 + Vector3.up * 3.47f + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 6.6f, b0 + Vector3.up * 4.4f + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 2.4f, goldL, 0.12f);
            }
            for (int k = 0; k < 8; k++)
            {
                float a0 = Mathf.PI / 8f + k * Mathf.PI / 4f;
                LedL(b0 + Vector3.up * 6.5f + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * 2.95f, b0 + Vector3.up * 10.6f, whiteL, 0.12f);
            }

            // 5. the Hanuman shrine at the foot of the steps (right), its open front to the steps, the big bell before it
            Vector3 hn = new Vector3(8.2f, 0f, -10.5f);
            var hq = Quaternion.Euler(0f, -90f, 0f);   // its front faces -x
            Vector3 H(float x, float y, float z) => hn + hq * new Vector3(x, y, z);
            mb.Box(H(0f, 0.2f, 0f), new Vector3(5.2f, 0.4f, 4.6f), hq, marble);
            mb.Box(H(0f, 1.9f, -1.9f), new Vector3(4.6f, 3.0f, 0.3f), hq, orange);                           // back
            foreach (float sx in new[] { -2.2f, 2.2f }) mb.Box(H(sx, 1.9f, 0f), new Vector3(0.3f, 3.0f, 4f), hq, orange);
            foreach (float sx in new[] { -1.4f, 0f, 1.4f }) mb.Box(H(sx, 1.9f, 1.9f), new Vector3(0.34f, 3.0f, 0.34f), hq, darkStone);   // pillars
            mb.Cylinder(H(0f, 0.4f, -1.2f), 0.45f, 0.35f, 1.2f, 10, saffron, true);                          // the idol
            mb.Sphere(H(0f, 1.95f, -1.2f), new Vector3(0.36f, 0.42f, 0.32f), 10, 6, saffron);
            mb.Box(H(0f, 3.5f, 0f), new Vector3(5.6f, 0.16f, 5.0f), hq, yellow);
            mb.Pyramid(H(0f, 3.58f, 0f), 4.8f, 5.4f, 1.2f, red);   // (Pyramid is not turned: its x is the shrine's z)
            mb.Box(H(0f, 4.6f, -0.3f), new Vector3(2.6f, 1.1f, 2.2f), hq, orange);
            mb.Box(H(0f, 5.2f, -0.3f), new Vector3(3.0f, 0.12f, 2.6f), hq, yellow);
            mb.Pyramid(H(0f, 5.26f, -0.3f), 2.5f, 2.9f, 1.5f, red);
            Kalash(mb, hn + Vector3.up * 6.7f, 0.4f, gold);
            Vector3 bell = H(0f, 0f, 3.8f);
            foreach (float sx in new[] { -1.0f, 1.0f }) mb.Box(bell + hq * new Vector3(sx, 1.6f, 0f), new Vector3(0.16f, 3.2f, 0.16f), hq, dark);
            mb.Box(bell + Vector3.up * 3.2f, new Vector3(2.3f, 0.16f, 0.2f), hq, dark);
            mb.Cylinder(bell + Vector3.up * 2.25f, 0.5f, 0.24f, 0.8f, 14, gold, true, true);                  // the big brass bell
            mb.Cylinder(bell + Vector3.up * 3.05f, 0.04f, 0.04f, 0.15f, 6, dark, false);
            WorldBuilder.Accent(W(hn + new Vector3(-3f, 2.4f, 0f)), new Color(1f, 0.6f, 0.3f), 6f, 8f);
            LedRect(H(0f, 3.6f, 0f), 2.8f, 2.5f, goldL);

            // 6. the row of shrines along the left side: orange, two storeys, carved dark wood fronts, balconies, red roofs
            float rx = NdX0 + 2.6f;   // their front line (they face +x)
            foreach (var (za, zb) in new[] { (-9f, -3.2f), (-2.4f, 3.8f), (4.6f, 11f) })
            {
                float zm = (za + zb) * 0.5f, len = zb - za;
                Vector3 r0 = new Vector3(NdX0 + 1.3f, 0f, zm);
                mb.Box(r0 + new Vector3(0f, 0.15f, 0f), new Vector3(2.8f, 0.3f, len), marble);
                mb.Box(r0 + new Vector3(-0.9f, 3.3f, 0f), new Vector3(1.0f, 6.6f, len), orange);                 // back, both storeys
                foreach (float z in new[] { za + 0.2f, zb - 0.2f }) mb.Box(new Vector3(r0.x, 3.3f, z), new Vector3(2.6f, 6.6f, 0.4f), orange);
                for (int k = 0; k < 3; k++)
                {
                    float z = Mathf.Lerp(za + 0.9f, zb - 0.9f, k / 2f);
                    mb.Box(new Vector3(rx - 0.1f, 1.55f, z), new Vector3(0.36f, 3.1f, 0.36f), darkStone);       // stone pillars
                }
                mb.Box(new Vector3(rx - 0.9f, 1.4f, zm), new Vector3(0.1f, 2.4f, len - 1.4f), wood);            // the carved wood shrine front
                mb.Box(new Vector3(rx - 0.85f, 1.4f, zm), new Vector3(0.06f, 1.6f, 1.2f), gold);
                mb.Box(new Vector3(rx - 0.8f, 1.1f, zm), new Vector3(0.05f, 1.2f, 0.7f), saffron);              // the deity
                mb.Box(new Vector3(r0.x + 0.1f, 3.15f, zm), new Vector3(2.8f, 0.2f, len), yellow);              // the floor between, yellow edge
                mb.Box(new Vector3(rx - 0.4f, 4.6f, zm), new Vector3(0.2f, 2.8f, len - 0.6f), orange);          // the upper front
                for (float z = za + 0.8f; z < zb - 0.6f; z += 1.6f) mb.Box(new Vector3(rx - 0.28f, 4.7f, z), new Vector3(0.05f, 1.2f, 0.8f), S(Pal.WindowGlow));
                mb.Box(new Vector3(rx + 0.25f, 3.9f, zm), new Vector3(0.06f, 0.06f, len - 0.4f), red);          // the balcony rail
                for (float z = za + 0.3f; z < zb; z += 0.6f) mb.Box(new Vector3(rx + 0.25f, 3.6f, z), new Vector3(0.05f, 0.6f, 0.05f), red);
                mb.Box(new Vector3(rx - 0.1f, 3.3f, zm), new Vector3(0.9f, 0.1f, len), concrete);              // the balcony floor
                mb.Box(new Vector3(r0.x + 0.2f, 6.7f, zm), new Vector3(3.6f, 0.16f, len + 0.6f), yellow);
                mb.Pyramid(new Vector3(r0.x + 0.2f, 6.78f, zm), 3.4f, len + 0.4f, 1.3f, red);
                mb.Box(new Vector3(r0.x + 0.2f, 8.2f, zm), new Vector3(1.2f, 0.7f, 1.2f), white);               // a small spire on the ridge
                mb.Pyramid(new Vector3(r0.x + 0.2f, 8.55f, zm), 1.6f, 1.6f, 2.0f, red);
                Kalash(mb, new Vector3(r0.x + 0.2f, 10.4f, zm), 0.32f, gold);
                LedL(new Vector3(rx + 0.3f, 6.7f, za), new Vector3(rx + 0.3f, 6.7f, zb), goldL);
                WorldBuilder.Accent(W(new Vector3(rx + 1.2f, 2.2f, zm)), new Color(1f, 0.65f, 0.35f), 6f, 7f);
            }

            // 7. the pink dharamshala at the back left, three storeys with balconies, its front to the court
            Vector3 dh = new Vector3(-11.5f, 0f, -12.6f);
            mb.Box(dh + Vector3.up * 4.8f, new Vector3(9f, 9.6f, 4.4f), pink);
            for (int f = 0; f < 3; f++)
            {
                float y = 0.2f + f * 3.2f;
                if (f > 0)
                {
                    mb.Box(dh + new Vector3(0f, y, 2.6f), new Vector3(9f, 0.12f, 1.0f), concrete);              // balcony
                    mb.Box(dh + new Vector3(0f, y + 0.9f, 3.05f), new Vector3(9f, 0.06f, 0.06f), red);
                    for (float x = -4.3f; x <= 4.31f; x += 0.6f) mb.Box(dh + new Vector3(x, y + 0.45f, 3.05f), new Vector3(0.05f, 0.9f, 0.05f), red);
                }
                for (float x = -3.3f; x <= 3.31f; x += 2.2f)
                {
                    mb.Box(dh + new Vector3(x, y + 1.3f, 2.22f), new Vector3(1.1f, 1.6f, 0.05f), f == 0 && Mathf.Abs(x) < 1.2f ? wood : M(Atlas.MatGlass));
                    mb.Box(dh + new Vector3(x, y + 1.3f, 2.24f), new Vector3(1.25f, 1.75f, 0.02f), white);
                }
            }
            mb.Box(dh + Vector3.up * 9.7f, new Vector3(9.6f, 0.16f, 5.0f), yellow);
            mb.Pyramid(dh + Vector3.up * 9.78f, 9.4f, 4.8f, 1.6f, red);
            LedRect(dh + Vector3.up * 9.8f, 4.8f, 2.5f, warm);

            // 8. the peepal on its round marble planter in the court, a second one by the row with red chunri tied round it
            void Peepal(Vector3 at, float r, bool chunri)
            {
                mb.Cylinder(at, r, r, 0.55f, 16, marble, true);
                mb.Cylinder(at + Vector3.up * 0.55f, r - 0.12f, r - 0.12f, 0.04f, 16, green, true);
                mb.Cylinder(at + Vector3.up * 0.5f, 0.5f, 0.32f, 4.5f, 8, S(Pal.Trunk), false);
                mb.Sphere(at + new Vector3(0f, 7.2f, 0f), new Vector3(4f, 3f, 4f), 9, 5, S(Pal.Oak));
                mb.Sphere(at + new Vector3(1.8f, 6.3f, 1.1f), new Vector3(2.6f, 2f, 2.4f), 8, 4, S(Pal.OakLight));
                mb.Sphere(at + new Vector3(-1.7f, 6.6f, -1.2f), new Vector3(2.5f, 2f, 2.6f), 8, 4, S(Pal.OakLight));
                if (chunri) for (int k = 0; k < 5; k++) mb.Cylinder(at + Vector3.up * (1.3f + k * 0.3f), 0.47f - k * 0.02f, 0.47f - k * 0.02f, 0.05f, 10, k % 2 == 0 ? red : yellow, false);
            }
            Peepal(new Vector3(5f, 0f, 4.5f), 2.3f, false);
            Peepal(new Vector3(-11.4f, 0f, 4.2f), 1.1f, true);   // in the gap between two of the row's shrines

            // 9. at the lake: two small white chhatris on the railing, flag poles with red flags, benches, notice boards
            foreach (float x in new[] { -8.5f, 8.5f })
            {
                Vector3 ch = new Vector3(x, 0f, NdZ1 - 1.4f);
                mb.Box(ch + Vector3.up * 0.15f, new Vector3(2.4f, 0.3f, 2.4f), marble);
                foreach (float px in new[] { -0.9f, 0.9f }) foreach (float pz in new[] { -0.9f, 0.9f }) mb.Cylinder(ch + new Vector3(px, 0.3f, pz), 0.09f, 0.08f, 2.0f, 6, white, false);
                mb.Box(ch + Vector3.up * 2.35f, new Vector3(2.5f, 0.14f, 2.5f), white);
                mb.Sphere(ch + Vector3.up * 2.4f, new Vector3(1.05f, 0.95f, 1.05f), 10, 4, white, 0f, 90f);
                Kalash(mb, ch + Vector3.up * 3.3f, 0.35f, gold);
                for (int k = 0; k < 16; k++)
                {
                    float a0 = k / 16f * Mathf.PI * 2f, a1 = (k + 1) / 16f * Mathf.PI * 2f;
                    LedL(ch + new Vector3(Mathf.Cos(a0) * 1.26f, 2.43f, Mathf.Sin(a0) * 1.26f), ch + new Vector3(Mathf.Cos(a1) * 1.26f, 2.43f, Mathf.Sin(a1) * 1.26f), whiteL);
                }
            }
            foreach (var fp in new[] { new Vector3(NdX0 + 0.8f, 0f, NdZ1 - 0.8f), new Vector3(NdX1 - 0.8f, 0f, NdZ1 - 0.8f), new Vector3(2.2f, 0f, -8.2f) })
            {
                mb.Cylinder(fp, 0.07f, 0.05f, 10f, 6, red, true);
                Flag(mb, fp + new Vector3(0.1f, 9.4f, 0f), 2.6f, Pal.TempleRed);
            }
            foreach (float x in new[] { -3f, 1.5f, 11f })
            {
                Vector3 bn = new Vector3(x, 0f, 8.6f);
                mb.Box(bn + Vector3.up * 0.42f, new Vector3(1.8f, 0.08f, 0.5f), marble);
                foreach (float sx in new[] { -0.7f, 0.7f }) mb.Box(bn + new Vector3(sx, 0.2f, 0f), new Vector3(0.1f, 0.4f, 0.45f), marble);
            }
            foreach (var bp in new[] { new Vector3(3.2f, 0f, -12.8f), new Vector3(11.5f, 0f, 3f) })
            {
                mb.Box(bp + Vector3.up * 0.8f, new Vector3(0.08f, 1.6f, 0.08f), dark);
                mb.Box(bp + Vector3.up * 1.55f, new Vector3(1.1f, 1.0f, 0.06f), boardGreen);
            }
            for (float z = NdZ0 + 1.5f; z < NdZ1 - 2f; z += 3.2f)   // potted plants along the right wall
            {
                mb.Cylinder(new Vector3(NdX1 - 0.6f, 0f, z), 0.25f, 0.32f, 0.5f, 8, red, true);
                mb.Sphere(new Vector3(NdX1 - 0.6f, 0.8f, z), new Vector3(0.38f, 0.36f, 0.38f), 6, 4, green);
            }
            // strings of warm bulbs across the court at night
            WorldBuilder.SagString(W(new Vector3(NdX0 + 0.8f, 8.5f, NdZ1 - 0.8f)), W(new Vector3(2.2f, 8.5f, -8.2f)), 0.9f, warm, 0.35f, 0.06f, 2.8f);
            WorldBuilder.SagString(W(new Vector3(NdX1 - 0.8f, 8.5f, NdZ1 - 0.8f)), W(new Vector3(2.2f, 8.5f, -8.2f)), 0.9f, warm, 0.35f, 0.06f, 2.8f);
            WorldBuilder.Accent(W(new Vector3(0f, 3f, NdZ0 + 2f)), new Color(1f, 0.85f, 0.6f), 8f, 8f);   // the foot of the steps
        }
    }
}
