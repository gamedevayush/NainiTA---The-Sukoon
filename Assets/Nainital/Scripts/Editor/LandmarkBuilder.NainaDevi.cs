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
        /// <summary>The trees in the court's planters (world position of the trunk's foot, TreeField type, scale): planted
        /// by WorldBuilder.BuildTrees, so they are the forest's real trees (leaf cards, bark, wind), not ball crowns.</summary>
        internal static readonly System.Collections.Generic.List<(Vector3 p, int type, float scale)> NainaCourtTrees =
            new System.Collections.Generic.List<(Vector3 p, int type, float scale)>();

        /// <summary>The bell gate's bells (world position of the mouth, radius, height, the bar's axis, the floor's height
        /// under them): built as their own objects by NainaBellObjects, so they can be rung (TempleBell).</summary>
        internal static readonly System.Collections.Generic.List<(Vector3 at, float r, float h, Vector3 axis, float floor)> NainaBells =
            new System.Collections.Generic.List<(Vector3 at, float r, float h, Vector3 axis, float floor)>();

        // the place's own colours (tagged skins, LandmarkBuilder.PhotoReal.cs Real), matched to frames of the video
        // D:\Unity\ref\yt_nov23\naina.mp4 (1:44-2:20 the temple at night, 3:12-3:42 the verandahs and shrines)
        static readonly Color NdMarble = new Color(0.97f, 0.96f, 0.945f), NdMarbleGrey = new Color(0.85f, 0.86f, 0.855f),
            NdMarbleWarm = new Color(0.92f, 0.90f, 0.87f), NdJoint = new Color(0.64f, 0.65f, 0.66f),
            NdLavender = new Color(0.79f, 0.68f, 0.90f), NdOrange = new Color(0.95f, 0.50f, 0.14f), NdYellow = new Color(0.98f, 0.80f, 0.22f),
            NdPinkBand = new Color(0.90f, 0.36f, 0.58f), NdPinkWall = new Color(0.93f, 0.62f, 0.72f), NdPinkRed = new Color(0.84f, 0.24f, 0.36f),
            NdBlush = new Color(0.97f, 0.88f, 0.92f), NdWhitePaint = new Color(0.96f, 0.95f, 0.92f), NdSilver = new Color(0.84f, 0.84f, 0.86f),
            NdRed = new Color(0.78f, 0.10f, 0.10f), NdLeaf = new Color(0.25f, 0.50f, 0.18f);

        static readonly Vector3[] NdSides = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };

        static void NainaDeviTemple(MeshBuilder mb, float depth)
        {
            float drop = nainaDrop;
            NainaCourtTrees.Clear();
            Vector2 white = S(Pal.TempleWhite), red = S(Pal.TempleRed), dark = S(Pal.IronBlack), wood = S(Pal.WoodDark),
                    stone = S(Pal.StoneGrey), green = S(Pal.Oak), saffron = S(Pal.Saffron), boardGreen = S(Pal.BoatGreen),
                    concrete = M(Atlas.MatConcrete);
            // real skins (owner, 3 Dec night: "naina devi me depth bnaado..bahut basic texture hain..tgda krdo"): fine polished
            // marble and granite made here, the gold and red tin of the other places, painted colours with the plaster's relief
            Vector2 marble = Real(Skin.MarbleFine, NdMarble), marbleGrey = Real(Skin.MarbleFine, NdMarbleGrey),
                    marbleWarm = Real(Skin.MarbleFine, NdMarbleWarm), joint = Real(Skin.MarbleFine, NdJoint),
                    granite = Real(Skin.Granite, Color.white), darkStone = granite,
                    gold = Real(Skin.Gold, Atlas.Solid[Pal.Gold]), silver = Real(Skin.Silver, NdSilver),
                    tin = Real(Skin.Tin, Atlas.Solid[Pal.TempleRed]), lavender = Real(Skin.Paint, NdLavender),
                    orange = Real(Skin.Paint, NdOrange), yellow = Real(Skin.Paint, NdYellow), pinkBand = Real(Skin.Paint, NdPinkBand),
                    pink = Real(Skin.Paint, NdPinkWall), pinkRed = Real(Skin.Paint, NdPinkRed), blush = Real(Skin.Paint, NdBlush),
                    whitePaint = Real(Skin.Paint, NdWhitePaint), redPaint = Real(Skin.Paint, NdRed), leaf = Real(Skin.Paint, NdLeaf),
                    earth = Real(Skin.Paint, new Color(0.30f, 0.22f, 0.15f));
            Vector3 up = Vector3.up;
            // soft edges (owner, 3 Dec night: "my concern is sharp edges..curvy krdo"): rounded boxes, see RoundBox
            void RB(Vector3 at, Vector3 size, Vector2 uv, float rad, int steps = 2) => RoundBox(mb, at, size, Quaternion.identity, uv, rad, steps);
            void RBq(Vector3 at, Vector3 size, Quaternion rq, Vector2 uv, float rad, int steps = 1) => RoundBox(mb, at, size, rq, uv, rad, steps);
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
                RBq(new Vector3(m.x, baseY + 0.95f, m.z), new Vector3(0.07f, 0.07f, len), rq, rail, 0.025f);
                RBq(new Vector3(m.x, baseY + 0.5f, m.z), new Vector3(0.05f, 0.05f, len), rq, rail, 0.018f);
                for (float sd = 0f; sd <= len + 0.01f; sd += 1.5f)
                {
                    Vector3 p = a + dd.normalized * sd;
                    RBq(new Vector3(p.x, baseY + 0.5f, p.z), new Vector3(0.09f, 1.0f, 0.09f), rq, post, 0.03f);
                }
            }
            Color goldL = WorldBuilder.LedGold, whiteL = WorldBuilder.LedWhite, warm = WorldBuilder.LedWarm;

            // a gold railing on red posts from a to b (both at its foot): posts every ~1.5 m with gold caps and knobs, top,
            // middle and bottom rails, thin balusters with a lozenge between each pair
            void GoldRail(Vector3 a, Vector3 b)
            {
                Vector3 d = b - a;
                float len = d.magnitude;
                if (len < 0.3f) return;
                Vector3 dir = d / len;
                var q = Quaternion.LookRotation(dir);
                int bays = Mathf.Max(1, Mathf.RoundToInt(len / 1.5f));
                var knob = new[] { new Vector2(0.03f, 0f), new Vector2(0.06f, 0.025f), new Vector2(0.07f, 0.05f), new Vector2(0.06f, 0.08f), new Vector2(0.035f, 0.1f), new Vector2(0f, 0.11f) };
                for (int i = 0; i <= bays; i++)
                {
                    Vector3 p = a + d * (i / (float)bays);
                    RBq(p + up * 0.47f, new Vector3(0.14f, 0.94f, 0.14f), q, redPaint, 0.03f);
                    RBq(p + up * 0.965f, new Vector3(0.2f, 0.05f, 0.2f), q, gold, 0.018f);
                    SmoothLathe(mb, p + up * 0.99f, knob, 12, Detail(gold));
                }
                Vector3 m = (a + b) * 0.5f;
                RBq(m + up * 0.86f, new Vector3(0.05f, 0.05f, len), q, gold, 0.02f);
                RBq(m + up * 0.1f, new Vector3(0.045f, 0.045f, len), q, gold, 0.018f);
                mb.Box(m + up * 0.48f, new Vector3(0.025f, 0.025f, len), q, Detail(gold));
                for (float s = 0.12f; s < len - 0.08f; s += 0.12f)
                {
                    Vector3 p = a + dir * s;
                    SmoothCyl(mb, p + up * 0.11f, 0.01f, 0.01f, 0.74f, 6, Detail(gold), false);
                    mb.Box(p + dir * 0.06f + up * 0.66f, new Vector3(0.012f, 0.08f, 0.08f), q * Quaternion.Euler(45f, 0f, 0f), Detail(gold));
                }
            }

            // a raised moulding framing a rectangle on a wall facing n (centre on the wall's face)
            void PanelFrame(Vector3 fc, Vector3 n, float w, float h, Vector2 uv)
            {
                var q = Quaternion.LookRotation(n);
                Vector3 r = q * Vector3.right;
                const float t = 0.05f, d = 0.026f;
                RBq(fc + up * (h * 0.5f - t * 0.5f) + n * (d * 0.5f), new Vector3(w, t, d), q, uv, 0.01f);
                RBq(fc - up * (h * 0.5f - t * 0.5f) + n * (d * 0.5f), new Vector3(w, t, d), q, uv, 0.01f);
                RBq(fc + r * (w * 0.5f - t * 0.5f) + n * (d * 0.5f), new Vector3(t, h - 2f * t, d), q, uv, 0.01f);
                RBq(fc - r * (w * 0.5f - t * 0.5f) + n * (d * 0.5f), new Vector3(t, h - 2f * t, d), q, uv, 0.01f);
            }

            // a square hip roof round cc flaring out at the eave (prof: half size, height, from the eave up, steeper as it
            // rises; owner, 3 Dec night: "curvy krdo"): one smooth sheet down each side, its underside, corrugation ribs every
            // `pitch` m running straight down the slope (each stops where it meets the hip), a cap down each hip
            void FlaredRoof(Vector3 cc, Vector2[] prof, Vector2 uv, float pitch)
            {
                int pm = prof.Length;
                var bnr = new Vector2[pm - 1];   // each band's outward normal in (out, up)
                for (int k = 0; k + 1 < pm; k++) bnr[k] = new Vector2(prof[k + 1].y - prof[k].y, prof[k].x - prof[k + 1].x).normalized;
                Vector2 PN(int k) => ((k > 0 ? bnr[k - 1] : bnr[0]) + (k < pm - 1 ? bnr[k] : bnr[pm - 2])).normalized;
                foreach (var sn in NdSides)
                {
                    Vector3 st = Vector3.Cross(up, sn);
                    Vector3 Pt(int k, float lat) => cc + sn * prof[k].x + st * lat + up * prof[k].y;
                    Vector3 Nrm(int k) { Vector2 v = PN(k); return sn * v.x + up * v.y; }
                    Vector3 BandN(int k) => sn * bnr[k].x + up * bnr[k].y;
                    int v0 = mb.V.Count;
                    for (int k = 0; k < pm; k++)
                    {
                        Vector3 nk = mb.M.MultiplyVector(Nrm(k)).normalized;
                        mb.V.Add(mb.M.MultiplyPoint3x4(Pt(k, -prof[k].x))); mb.N.Add(nk); mb.UV.Add(uv);
                        mb.V.Add(mb.M.MultiplyPoint3x4(Pt(k, prof[k].x))); mb.N.Add(nk); mb.UV.Add(uv);
                    }
                    for (int k = 0; k + 1 < pm; k++)
                    {
                        int vbl = v0 + 2 * k, vbr = vbl + 1, vtl = vbl + 2, vtr = vbl + 3;
                        Vector3 g = Vector3.Cross(mb.V[vtl] - mb.V[vbl], mb.V[vtr] - mb.V[vbl]);
                        if (Vector3.Dot(g, mb.N[vbl]) >= 0f) { mb.T.Add(vbl); mb.T.Add(vtl); mb.T.Add(vtr); mb.T.Add(vbl); mb.T.Add(vtr); mb.T.Add(vbr); }
                        else { mb.T.Add(vbl); mb.T.Add(vtr); mb.T.Add(vtl); mb.T.Add(vbl); mb.T.Add(vbr); mb.T.Add(vtr); }
                        mb.Quad(Pt(k, -prof[k].x), Pt(k, prof[k].x), Pt(k + 1, prof[k + 1].x), Pt(k + 1, -prof[k + 1].x), uv, -BandN(k));   // the underside
                    }
                    int nr = Mathf.FloorToInt((prof[0].x - 0.1f) / pitch);
                    for (int j = -nr; j <= nr; j++)
                    {
                        float x = j * pitch, ax = Mathf.Abs(x);
                        for (int k = 0; k + 1 < pm && ax < prof[k].x; k++)
                        {
                            Vector3 ra = Pt(k, x) + Nrm(k) * 0.02f, rb = Pt(k + 1, x) + Nrm(k + 1) * 0.02f;
                            if (ax > prof[k + 1].x)   // it meets the hip inside this band
                            {
                                float f = (prof[k].x - ax) / (prof[k].x - prof[k + 1].x);
                                rb = Vector3.Lerp(Pt(k, x), Pt(k + 1, x), f) + BandN(k) * 0.02f;
                            }
                            mb.Limb(ra, rb, 0.022f, 0.022f, 3, Detail(uv), false);
                        }
                    }
                    Vector3 hipOut = ((sn - st).normalized + up).normalized * 0.035f;
                    for (int k = 0; k + 1 < pm; k++) mb.Limb(Pt(k, -prof[k].x) + hipOut, Pt(k + 1, -prof[k + 1].x) + hipOut, 0.05f, 0.05f, 6, Detail(uv), false);
                }
            }

            // a hanging drop of the eave's valance at p (the fascia's foot), facing n
            void Drop(Vector3 p, Vector3 n, Vector2 uv)
            {
                var q = Quaternion.LookRotation(n);
                Vector3 t = q * Vector3.right;
                mb.Box(p - up * 0.07f, new Vector3(0.07f, 0.14f, 0.025f), q, uv);
                mb.Tri(p - up * 0.14f - t * 0.035f + n * 0.0125f, p - up * 0.14f + t * 0.035f + n * 0.0125f, p - up * 0.23f + n * 0.0125f, uv, n);
                mb.Tri(p - up * 0.14f - t * 0.035f - n * 0.0125f, p - up * 0.14f + t * 0.035f - n * 0.0125f, p - up * 0.23f - n * 0.0125f, uv, -n);
            }
            void Valance(Vector3 cc, float half, float y, float pitch, Vector2 uv)
            {
                foreach (var n in NdSides)
                {
                    Vector3 t = Vector3.Cross(up, n);
                    int cnt = Mathf.FloorToInt(2f * half / pitch);
                    for (int j = 0; j < cnt; j++) Drop(cc + n * (half + 0.012f) + t * (-half + (j + 0.5f) * (2f * half / cnt)) + up * y, n, uv);
                }
            }
            void OctValance(Vector3 cc, float rad, float y, float pitch, Vector2 uv)
            {
                float ap = rad * Mathf.Cos(Mathf.PI / 8f), half = rad * Mathf.Sin(Mathf.PI / 8f);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4f;
                    Vector3 n = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), t = Vector3.Cross(up, n);
                    int cnt = Mathf.FloorToInt(2f * half / pitch);
                    for (int j = 0; j < cnt; j++) Drop(cc + n * (ap + 0.012f) + t * (-half + (j + 0.5f) * (2f * half / cnt)) + up * y, n, uv);
                }
            }

            // gold LEDs wound round a post from b, dot by dot
            void LedHelix(Vector3 b, float r, float h, float turns)
            {
                float len = Mathf.Sqrt(Mathf.Pow(2f * Mathf.PI * r * turns, 2f) + h * h);
                int n = Mathf.CeilToInt(len / 0.11f);
                for (int i = 0; i <= n; i++)
                {
                    float f = i / (float)n, a = f * turns * Mathf.PI * 2f;
                    WorldBuilder.LedDot(W(b + new Vector3(Mathf.Cos(a) * r, f * h, Mathf.Sin(a) * r)), goldL, 0.045f, 2.6f);
                }
            }

            // 1. the court: polished marble slabs on a skirt down to the ground; fine grey joints every 1.2 m (the dark 3.5 cm
            //    lines read as bathroom tiles), a third of the slabs a shade warmer or greyer as in the video (never one flat
            //    white), a granite band round the edge and another round the temple's plinth and steps
            float cxm = (NdX0 + NdX1) * 0.5f, czm = (NdZ0 + NdZ1) * 0.5f, cw = NdX1 - NdX0, cd = NdZ1 - NdZ0;
            mb.Box(new Vector3(cxm, -(depth + 0.6f) * 0.5f, czm), new Vector3(cw, depth + 0.6f, cd), marble);
            for (float x = NdX0; x < NdX1 - 0.6f; x += 1.2f)
                for (float z = NdZ0; z < NdZ1 - 0.6f; z += 1.2f)
                {
                    uint hh = (uint)(Mathf.RoundToInt(x * 10f) * 73856093) ^ (uint)(Mathf.RoundToInt(z * 10f) * 19349663);
                    hh = (hh ^ (hh >> 13)) * 1274126177u;
                    float rr = ((hh >> 8) & 0xffff) / 65535f;
                    if (rr > 0.36f) continue;
                    float x1 = Mathf.Min(x + 1.2f, NdX1), z1 = Mathf.Min(z + 1.2f, NdZ1);
                    mb.Quad(new Vector3(x, 0.003f, z), new Vector3(x1, 0.003f, z), new Vector3(x1, 0.003f, z1), new Vector3(x, 0.003f, z1),
                            Detail(rr < 0.18f ? marbleWarm : marbleGrey), up);
                }
            for (float x = NdX0 + 1.2f; x < NdX1 - 0.1f; x += 1.2f) mb.Box(new Vector3(x, 0.005f, czm), new Vector3(0.016f, 0.01f, cd), Detail(joint));
            for (float z = NdZ0 + 1.2f; z < NdZ1 - 0.1f; z += 1.2f) mb.Box(new Vector3(cxm, 0.005f, z), new Vector3(cw, 0.01f, 0.016f), Detail(joint));
            void Band(float x0, float z0, float x1, float z1) =>
                mb.Box(new Vector3((x0 + x1) * 0.5f, 0.007f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.014f, z1 - z0), Detail(granite));
            Band(NdX0, NdZ0, NdX1, NdZ0 + 0.45f); Band(NdX0, NdZ1 - 0.45f, NdX1, NdZ1);
            Band(NdX0, NdZ0, NdX0 + 0.45f, NdZ1); Band(NdX1 - 0.45f, NdZ0, NdX1, NdZ1);
            {
                const float bx0 = -4.5f - 5.75f, bx1 = -4.5f + 5.75f, bz0 = -1.5f - 6.6f - 0.75f, bz1 = -1.5f + 5.75f, bw = 0.35f;
                Band(bx0, bz0, bx1, bz0 + bw); Band(bx0, bz1 - bw, bx1, bz1);
                Band(bx0, bz0, bx0 + bw, bz1); Band(bx1 - bw, bz0, bx1, bz1);
            }

            // 2. the walls: the back one retains the square (the gate's level) with a red railing on top, open for the steps;
            //    the sides are compound walls, white with a red band; the lake side a low marble wall with a railing
            float top = drop + 0.1f;
            foreach (var (xa, xb) in new[] { (NdX0, -NdStairW * 0.5f - 0.4f), (NdStairW * 0.5f + 0.4f, NdX1) })
            {
                RB(new Vector3((xa + xb) * 0.5f, (top - 0.4f) * 0.5f, NdZ0 - 0.3f), new Vector3(xb - xa, top + 0.4f, 0.6f), concrete, 0.05f);
                RB(new Vector3((xa + xb) * 0.5f, top + 0.05f, NdZ0 - 0.3f), new Vector3(xb - xa, 0.1f, 0.7f), marble, 0.04f);
                Railing(new Vector3(xa, 0f, NdZ0 - 0.45f), new Vector3(xb, 0f, NdZ0 - 0.45f), top + 0.1f, red, red);
            }
            foreach (float x in new[] { NdX0 - 0.2f, NdX1 + 0.2f })
            {
                RB(new Vector3(x, 0.8f - 0.3f, czm), new Vector3(0.4f, 2.2f, cd), white, 0.06f);
                RB(new Vector3(x, 1.75f, czm), new Vector3(0.46f, 0.2f, cd), red, 0.04f);
            }
            RB(new Vector3(cxm, 0.25f, NdZ1 - 0.15f), new Vector3(cw, 0.5f, 0.3f), marble, 0.05f);
            Railing(new Vector3(NdX0, 0f, NdZ1 - 0.15f), new Vector3(NdX1, 0f, NdZ1 - 0.15f), 0.5f, white, stone);

            // 3. the flight from the gate: a landing at the gate's level, then grey marble steps down between cheek walls
            int nSteps = Mathf.Clamp(Mathf.RoundToInt(drop / 0.17f), 4, 20);
            float rise = drop / nSteps, landing = 1.0f, run = (NdZ0 - (NdStairZ0 + landing)) / nSteps;
            RB(new Vector3(0f, drop - 0.4f, NdStairZ0 + landing * 0.5f), new Vector3(NdStairW, 0.8f, landing), marble, 0.03f, 1);
            for (int k = 0; k < nSteps; k++)
            {
                float tz = drop - (k + 1) * rise;
                float z = NdStairZ0 + landing + (k + 0.5f) * run;
                RB(new Vector3(0f, (tz - 0.5f) * 0.5f, z), new Vector3(NdStairW, tz + 0.5f, run), marble, 0.03f, 1);
                RB(new Vector3(0f, tz - 0.016f, z + run * 0.5f - 0.02f), new Vector3(NdStairW + 0.02f, 0.034f, 0.06f), granite, 0.014f, 1);   // the nosing (the edge you step down from)
            }
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * (NdStairW * 0.5f + 0.2f), len = NdZ0 - NdStairZ0;
                RB(new Vector3(x, (drop + 0.9f - 0.5f) * 0.5f, NdStairZ0 + len * 0.5f), new Vector3(0.4f, drop + 0.9f + 0.5f, len), marble, 0.05f);
                RB(new Vector3(x, drop + 0.95f, NdStairZ0 + len * 0.5f), new Vector3(0.5f, 0.1f, len + 0.1f), granite, 0.04f);
            }

            // 4. the main temple, its front to the way in (-z). Depth (owner, 3 Dec night; the video's frames at 1:44-2:20):
            //    a marble plinth with a granite skirting, coping and nosings and a gold railing on red posts; a carved marble
            //    sanctum (corner pilasters, raised panels, a dentil cornice, framed pointed windows), a stepped silver and gold
            //    door with panelled leaves, a medallion and a marigold toran; turned yellow posts wrapped in gold LEDs; a
            //    two-pitch red tin roof with real corrugation ribs, hip caps, a white fascia and a valance of drops; the drum's
            //    pilasters and framed lavender niches; a ribbed spire with hip caps and a turned kalash
            Vector3 c = new Vector3(-4.5f, 0f, -1.5f);
            const float P = 1.0f;   // the plinth
            RB(c + new Vector3(0f, P * 0.5f, 0f), new Vector3(10f, P, 10f), marble, 0.08f);
            RB(c + new Vector3(0f, 0.11f, 0f), new Vector3(10.16f, 0.22f, 10.16f), granite, 0.05f);          // skirting
            foreach (var n in NdSides)   // the coping: a granite band round the edge, a hair proud of the floor (a whole slab
            {                            // level with the marble fought it, 3 Dec night shots)
                bool fb = Mathf.Abs(n.z) > 0.5f;
                RBq(c + n * 4.94f + up * (P - 0.044f), new Vector3(fb ? 10.24f : 9.52f, 0.1f, 0.36f), Quaternion.LookRotation(n), granite, 0.045f, 2);
            }
            foreach (var n in new[] { Vector3.left, Vector3.right, Vector3.forward })                     // the cladding's joints
            {
                var q = Quaternion.LookRotation(n);
                Vector3 t = q * Vector3.right;
                for (float u = -4f; u <= 4.01f; u += 1f) mb.Box(c + n * 5f + t * u + up * 0.56f, new Vector3(0.014f, 0.68f, 0.008f), q, Detail(joint));
            }
            for (int k = 0; k < 5; k++)   // solid marble steps along the whole front, granite nosings
            {
                float stepTop = P - (k + 1) * P / 6f, z0 = -5f - k * 0.32f;
                RB(c + new Vector3(0f, stepTop * 0.5f, z0 - 0.16f), new Vector3(10f, stepTop, 0.32f), marble, 0.035f, 1);
                RB(c + new Vector3(0f, stepTop - 0.017f, z0 - 0.3f), new Vector3(10.02f, 0.036f, 0.06f), granite, 0.015f, 1);
            }
            {
                const float pe = 4.86f;   // the railing round the plinth's three closed sides
                GoldRail(c + new Vector3(-pe, P, -pe), c + new Vector3(-pe, P, pe));
                GoldRail(c + new Vector3(-pe, P, pe), c + new Vector3(pe, P, pe));
                GoldRail(c + new Vector3(pe, P, pe), c + new Vector3(pe, P, -pe));
            }

            Vector3 b0 = c + up * P;
            const float SW = 2.6f;   // the sanctum's half width
            RB(b0 + up * 1.6f, new Vector3(5.2f, 3.2f, 5.2f), marble, 0.1f);                     // the sanctum
            RB(b0 + up * 0.09f, new Vector3(5.56f, 0.18f, 5.56f), granite, 0.06f);                // its foot: granite,
            RB(b0 + up * 0.43f, new Vector3(5.36f, 0.5f, 5.36f), pinkBand, 0.08f);                // the pink band,
            RB(b0 + up * 0.71f, new Vector3(5.46f, 0.06f, 5.46f), marble, 0.028f);                // a moulding over it
            RB(b0 + up * 3.09f, new Vector3(5.44f, 0.1f, 5.44f), marble, 0.045f);                 // the cornice, two courses
            RB(b0 + up * 3.18f, new Vector3(5.62f, 0.08f, 5.62f), marble, 0.035f);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })   // corner pilasters: base, shaft, capital
                {
                    Vector3 cp = b0 + new Vector3(sx * (SW - 0.02f), 0f, sz * (SW - 0.02f));
                    RB(cp + up * 0.8f, new Vector3(0.46f, 0.12f, 0.46f), marble, 0.04f);
                    RB(cp + up * 1.9f, new Vector3(0.36f, 2.2f, 0.36f), marble, 0.06f);
                    RB(cp + up * 3.0f, new Vector3(0.46f, 0.1f, 0.46f), marble, 0.04f);
                }
            foreach (var n in NdSides)
            {
                var q = Quaternion.LookRotation(n);
                Vector3 t = q * Vector3.right, fc = b0 + n * SW;
                bool front = n == Vector3.back;
                float pu = front ? 1.42f : 1.15f;
                foreach (float s in new[] { -1f, 1f })
                {
                    RBq(fc + t * (s * pu) + up * 1.89f + n * 0.035f, new Vector3(0.24f, 2.3f, 0.07f), q, marble, 0.025f, 2);   // pilasters
                    float inner = pu + 0.12f, outer = SW - 0.21f, mid = (inner + outer) * 0.5f, w = outer - inner - 0.14f;
                    PanelFrame(fc + t * (s * mid) + up * 1.34f, n, w, 1.0f, Detail(marbleWarm));
                    PanelFrame(fc + t * (s * mid) + up * 2.46f, n, w, 0.94f, Detail(marbleWarm));
                }
                for (float u = -2.4f; u <= 2.41f; u += 0.2f)   // dentils under the cornice
                    mb.Box(fc + t * u + up * 2.98f + n * 0.035f, new Vector3(0.08f, 0.08f, 0.07f), q, Detail(marble));
                if (front) continue;
                NdArchNiche(mb, fc + up * 1.85f, n, 1.0f, 1.2f, 0.45f, blush, pinkRed);
                PanelFrame(fc + up * 0.95f, n, 0.9f, 0.34f, Detail(marbleWarm));
            }
            {
                // the door: three stepped frames (silver, gold, silver), two gold leaves with raised panels, a gold medallion
                // on the lintel, a marigold toran with mango leaves, a marble threshold, gold railings either side before it
                var n = Vector3.back;
                var q = Quaternion.LookRotation(n);
                Vector3 t = q * Vector3.right, fc = b0 + n * SW;
                float[] fw = { 2.5f, 2.16f, 1.86f }, fh = { 2.92f, 2.74f, 2.58f }, fd = { 0.16f, 0.11f, 0.07f };
                Vector2[] fcol = { silver, gold, silver };
                for (int k = 0; k < 3; k++)
                {
                    foreach (float s in new[] { -1f, 1f })
                        RBq(fc + t * (s * (fw[k] * 0.5f - 0.1f)) + up * (fh[k] * 0.5f) + n * (fd[k] * 0.5f), new Vector3(0.2f, fh[k], fd[k]), q, fcol[k], 0.03f, 2);
                    RBq(fc + up * (fh[k] - 0.1f) + n * (fd[k] * 0.5f), new Vector3(fw[k], 0.2f, fd[k]), q, fcol[k], 0.03f, 2);
                }
                float ow = fw[2] - 0.4f, oh = fh[2] - 0.2f;   // the opening
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 lc = fc + t * (s * ow * 0.25f) + up * (oh * 0.5f) + n * 0.02f;
                    RBq(lc, new Vector3(ow * 0.5f - 0.01f, oh, 0.03f), q, gold, 0.012f);
                    for (int i = 0; i < 2; i++)
                        for (int j = 0; j < 4; j++)
                            RBq(lc + t * ((i - 0.5f) * ow * 0.24f) + up * ((j - 1.5f) * oh * 0.235f) + n * 0.022f, new Vector3(ow * 0.18f, oh * 0.19f, 0.016f), q, Detail(gold), 0.007f);
                }
                mb.Box(fc + up * (oh * 0.5f) + n * 0.03f, new Vector3(0.02f, oh, 0.035f), q, dark);   // where the leaves meet
                RBq(fc + up * 0.06f + n * 0.3f, new Vector3(1.9f, 0.12f, 0.6f), q, marble, 0.035f);   // the threshold
                mb.Limb(fc + up * (fh[0] - 0.1f) + n * 0.15f, fc + up * (fh[0] - 0.1f) + n * 0.2f, 0.13f, 0.13f, 12, gold);   // medallion
                for (int i = 0; i <= 10; i++)
                {
                    float u = (i / 10f - 0.5f) * (ow - 0.1f), sag = 0.12f * (1f - Mathf.Pow(2f * i / 10f - 1f, 2f));
                    Vector3 p = fc + t * u + up * (oh - 0.08f - sag) + n * 0.09f;
                    mb.Sphere(p, new Vector3(0.05f, 0.05f, 0.05f), 6, 3, Detail(orange));
                    if (i % 2 == 1) mb.Tri(p - t * 0.04f, p + t * 0.04f, p - up * 0.16f, Detail(leaf), n);
                }
                foreach (float s in new[] { -1f, 1f }) GoldRail(b0 + new Vector3(s * 2.75f, 0f, -3.6f), b0 + new Vector3(s * 0.95f, 0f, -3.6f));
            }
            for (int k = 0; k < 12; k++)   // the ring of slim yellow posts under the eave: granite foot, gold ring, flared gold capital, LEDs
            {
                int side = k / 3, j = k % 3;
                float u = -3.9f + j * 2.6f;
                Vector3 p = b0 + (side == 0 ? new Vector3(u, 0, -3.9f) : side == 1 ? new Vector3(3.9f, 0, u) : side == 2 ? new Vector3(-u, 0, 3.9f) : new Vector3(-3.9f, 0, -u));
                RB(p + up * 0.12f, new Vector3(0.34f, 0.24f, 0.34f), granite, 0.04f);
                SmoothCyl(mb, p + up * 0.24f, 0.1f, 0.09f, 2.84f, 18, yellow, false);
                SmoothCyl(mb, p + up * 1.1f, 0.125f, 0.125f, 0.06f, 18, Detail(gold), true, true);
                SmoothCyl(mb, p + up * 3.08f, 0.09f, 0.17f, 0.14f, 18, gold, true);
                LedHelix(p + up * 0.3f, 0.13f, 2.7f, 5f);
            }
            // the eave: a yellow soffit, a white fascia (gold LEDs along it), a valance of white drops under it
            RB(b0 + up * 3.31f, new Vector3(9.3f, 0.1f, 9.3f), yellow, 0.04f);
            foreach (var n in NdSides) RBq(b0 + n * 4.72f + up * 3.33f, new Vector3(9.5f, 0.26f, 0.06f), Quaternion.LookRotation(n), whitePaint, 0.025f, 2);
            Valance(b0, 4.75f, 3.2f, 0.24f, Detail(whitePaint));
            // the roof: red tin flaring out at the eave (steeper as it rises, smooth down the slope), ribs and hip caps
            Vector2[] roofProf = { new Vector2(4.78f, 3.46f), new Vector2(4.15f, 3.6f), new Vector2(3.55f, 3.82f), new Vector2(2.95f, 4.13f), new Vector2(2.36f, 4.55f) };
            FlaredRoof(b0, roofProf, tin, 0.27f);
            mb.Box(b0 + up * 4.56f, new Vector3(4.72f, 0.02f, 4.72f), tin);
            // the drum: a yellow band, white marble with a pilaster on every corner and a framed lavender niche on every face
            Oct(mb, b0 + up * 4.55f, 2.6f, 2.6f, 0.16f, yellow, true, true);
            Oct(mb, b0 + up * 4.71f, 2.45f, 2.45f, 1.62f, marble);
            float drumAp = 2.45f * Mathf.Cos(Mathf.PI / 8f);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f, ac = a + Mathf.PI / 8f;
                Vector3 n = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), cn = new Vector3(Mathf.Sin(ac), 0f, Mathf.Cos(ac));
                NdArchNiche(mb, b0 + up * 5.45f + n * drumAp, n, 0.7f, 0.72f, 0.24f, lavender, yellow);
                RBq(b0 + up * 5.47f + cn * 2.43f, new Vector3(0.2f, 1.5f, 0.16f), Quaternion.LookRotation(cn), marble, 0.04f, 2);
            }
            Oct(mb, b0 + up * 6.2f, 2.56f, 2.56f, 0.08f, marble);
            Oct(mb, b0 + up * 6.33f, 2.62f, 2.62f, 0.16f, yellow, true, true);
            // the spire: a white fascia with drops at its foot, red tin ribbed to near the top, hip caps, the kalash
            Oct(mb, b0 + up * 6.42f, 3.02f, 3.02f, 0.1f, whitePaint);
            OctValance(b0, 3.02f, 6.42f, 0.24f, Detail(whitePaint));
            Vector3 sb = b0 + up * 6.5f, apex = sb + up * 4.2f;
            Oct(mb, sb, 2.95f, 0f, 4.2f, tin, false);
            for (int i = 0; i < 8; i++)
            {
                float a0 = Mathf.PI / 8f + i * Mathf.PI / 4f, a1 = a0 + Mathf.PI / 4f;
                Vector3 v0 = sb + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * 2.95f, v1 = sb + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * 2.95f;
                Vector3 fo = Vector3.Cross(v1 - v0, apex - v0).normalized;
                if (Vector3.Dot(fo, (v0 + v1) * 0.5f - sb) < 0f) fo = -fo;
                for (int r = 1; r < 8; r++)
                {
                    Vector3 ra = Vector3.Lerp(v0, v1, r / 8f);
                    mb.Limb(ra + fo * 0.02f, Vector3.Lerp(ra, apex, 0.86f) + fo * 0.02f, 0.022f, 0.012f, 3, Detail(tin), false);
                }
                Vector3 hd = (v0 - sb).normalized;
                mb.Limb(v0 + hd * 0.03f + up * 0.02f, Vector3.Lerp(v0, apex, 0.93f), 0.05f, 0.03f, 5, Detail(tin), false);
            }
            NdKalash(mb, sb + up * 3.75f, 0.55f, gold);
            WorldBuilder.Accent(W(b0 + new Vector3(0f, 2.4f, -4.5f)), new Color(1f, 0.78f, 0.5f), 8f, 11f);
            WorldBuilder.Accent(W(b0 + new Vector3(0f, 1.4f, -2.9f)), new Color(1f, 0.55f, 0.25f), 4f, 6f);   // the lamp at the door
            LedRect(b0 + up * 3.47f, 4.78f, 4.78f, goldL);
            for (int k = 0; k < 4; k++)   // the hips, along the roof's flare
            {
                float a = Mathf.PI / 4f + k * Mathf.PI / 2f;
                Vector3 dd = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * Mathf.Sqrt(2f);
                for (int i = 0; i + 1 < roofProf.Length; i++)
                    LedL(b0 + up * (roofProf[i].y + 0.03f) + dd * roofProf[i].x, b0 + up * (roofProf[i + 1].y + 0.03f) + dd * roofProf[i + 1].x, goldL, 0.12f);
            }
            for (int k = 0; k < 8; k++)
            {
                float a0 = Mathf.PI / 8f + k * Mathf.PI / 4f;
                LedL(b0 + up * 6.52f + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * 2.95f, b0 + up * 10.3f, whiteL, 0.12f);
            }

            // 5. the Hanuman shrine at the foot of the steps (right), its open front to the steps, the big bell before it
            Vector3 hn = new Vector3(8.2f, 0f, -10.5f);
            var hq = Quaternion.Euler(0f, -90f, 0f);   // its front faces -x
            Vector3 H(float x, float y, float z) => hn + hq * new Vector3(x, y, z);
            RBq(H(0f, 0.2f, 0f), new Vector3(5.2f, 0.4f, 4.6f), hq, marble, 0.05f, 2);
            RBq(H(0f, 1.9f, -1.9f), new Vector3(4.6f, 3.0f, 0.3f), hq, orange, 0.05f, 2);                    // back
            foreach (float sx in new[] { -2.2f, 2.2f }) RBq(H(sx, 1.9f, 0f), new Vector3(0.3f, 3.0f, 4f), hq, orange, 0.05f, 2);
            foreach (float sx in new[] { -1.4f, 0f, 1.4f })   // round granite pillars, orange base and capital (the video, 3:12)
            {
                Vector3 pp = H(sx, 0.4f, 1.9f);
                RBq(pp + up * 0.1f, new Vector3(0.46f, 0.2f, 0.46f), hq, orange, 0.035f, 2);
                SmoothCyl(mb, pp + up * 0.2f, 0.17f, 0.15f, 2.5f, 20, darkStone, false);
                SmoothCyl(mb, pp + up * 2.7f, 0.15f, 0.24f, 0.16f, 20, orange, true);
                RBq(pp + up * 2.92f, new Vector3(0.52f, 0.12f, 0.52f), hq, orange, 0.035f, 2);
            }
            SmoothCyl(mb, H(0f, 0.4f, -1.2f), 0.45f, 0.35f, 1.2f, 20, saffron, true);                         // the idol
            mb.Sphere(H(0f, 1.95f, -1.2f), new Vector3(0.36f, 0.42f, 0.32f), 10, 6, saffron);
            RBq(H(0f, 3.5f, 0f), new Vector3(5.6f, 0.16f, 5.0f), hq, yellow, 0.05f, 2);
            mb.Pyramid(H(0f, 3.58f, 0f), 4.8f, 5.4f, 1.2f, red);   // (Pyramid is not turned: its x is the shrine's z)
            RBq(H(0f, 4.6f, -0.3f), new Vector3(2.6f, 1.1f, 2.2f), hq, orange, 0.05f, 2);
            RBq(H(0f, 5.2f, -0.3f), new Vector3(3.0f, 0.12f, 2.6f), hq, yellow, 0.04f, 2);
            mb.Pyramid(H(0f, 5.26f, -0.3f), 2.5f, 2.9f, 1.5f, red);
            Kalash(mb, hn + Vector3.up * 6.7f, 0.4f, gold);
            Vector3 bell = H(0f, 0f, 3.8f);
            // the bell gate (the video, 2:06 / 3:36): lavender columns ringed in red, an orange arch, brass bells on an iron bar
            foreach (float sx in new[] { -1.15f, 1.15f })
            {
                Vector3 bp = bell + hq * new Vector3(sx, 0f, 0f);
                RBq(bp + up * 0.15f, new Vector3(0.5f, 0.3f, 0.5f), hq, redPaint, 0.04f, 2);
                SmoothCyl(mb, bp + up * 0.3f, 0.2f, 0.18f, 2.7f, 20, lavender, false);
                foreach (float y in new[] { 0.6f, 1.35f, 2.1f, 2.8f }) SmoothCyl(mb, bp + up * y, 0.225f, 0.215f, 0.09f, 20, redPaint, true, true);
                RBq(bp + up * 3.08f, new Vector3(0.5f, 0.16f, 0.5f), hq, redPaint, 0.04f, 2);
            }
            {
                Vector3 prev = Vector3.zero, ax = hq * Vector3.right;
                for (int k = 0; k <= 24; k++)
                {
                    float a = k / 24f * Mathf.PI;
                    Vector3 pa = bell + hq * new Vector3(-Mathf.Cos(a) * 1.15f, 3.16f + Mathf.Sin(a) * 0.85f, 0f);
                    if (k > 0)
                    {
                        Vector3 d = pa - prev;
                        float ang = Mathf.Atan2(Vector3.Dot(d, up), Vector3.Dot(d, ax)) * Mathf.Rad2Deg;
                        RBq((pa + prev) * 0.5f, new Vector3(d.magnitude + 0.06f, 0.24f, 0.4f), hq * Quaternion.Euler(0f, 0f, ang), orange, 0.04f, 2);
                    }
                    prev = pa;
                }
            }
            mb.Box(bell + up * 2.98f, new Vector3(2.1f, 0.1f, 0.12f), hq, dark);   // the bar
            // the big brass bell and two small ones: their own objects, so they swing when rung (NainaBellObjects, TempleBell)
            NainaBells.Clear();
            Vector3 barAxis = mb.M.MultiplyVector(hq * Vector3.right).normalized;
            float floorY = W(bell).y;
            NainaBells.Add((W(bell + up * 2.1f), 0.42f, 0.78f, barAxis, floorY));
            foreach (float sx in new[] { -0.66f, 0.66f }) NainaBells.Add((W(bell + hq * new Vector3(sx, 0f, 0f) + up * 2.5f), 0.22f, 0.42f, barAxis, floorY));
            WorldBuilder.Accent(W(hn + new Vector3(-3f, 2.4f, 0f)), new Color(1f, 0.6f, 0.3f), 6f, 8f);
            LedRect(H(0f, 3.6f, 0f), 2.8f, 2.5f, goldL);

            // 6. the row of shrines along the left side: orange, two storeys, carved dark wood fronts, balconies, red roofs
            float rx = NdX0 + 2.6f;   // their front line (they face +x)
            foreach (var (za, zb) in new[] { (-9f, -3.2f), (-2.4f, 3.8f), (4.6f, 11f) })
            {
                float zm = (za + zb) * 0.5f, len = zb - za;
                Vector3 r0 = new Vector3(NdX0 + 1.3f, 0f, zm);
                RB(r0 + new Vector3(0f, 0.15f, 0f), new Vector3(2.8f, 0.3f, len), marble, 0.04f);
                RB(r0 + new Vector3(-0.9f, 3.3f, 0f), new Vector3(1.0f, 6.6f, len), orange, 0.06f);              // back, both storeys
                foreach (float z in new[] { za + 0.2f, zb - 0.2f }) RB(new Vector3(r0.x, 3.3f, z), new Vector3(2.6f, 6.6f, 0.4f), orange, 0.06f);
                for (int k = 0; k < 3; k++)
                {
                    float z = Mathf.Lerp(za + 0.9f, zb - 0.9f, k / 2f);
                    Vector3 pp = new Vector3(rx - 0.1f, 0.3f, z);   // round granite pillars, orange base and capital
                    RB(pp + up * 0.1f, new Vector3(0.42f, 0.2f, 0.42f), orange, 0.03f);
                    SmoothCyl(mb, pp + up * 0.2f, 0.16f, 0.14f, 2.25f, 20, darkStone, false);
                    SmoothCyl(mb, pp + up * 2.45f, 0.14f, 0.22f, 0.18f, 20, orange, true);
                    RB(pp + up * 2.69f, new Vector3(0.48f, 0.12f, 0.48f), orange, 0.03f);
                }
                RB(new Vector3(rx - 0.9f, 1.4f, zm), new Vector3(0.1f, 2.4f, len - 1.4f), wood, 0.03f, 1);            // the carved wood shrine front
                mb.Box(new Vector3(rx - 0.85f, 1.4f, zm), new Vector3(0.06f, 1.6f, 1.2f), gold);
                mb.Box(new Vector3(rx - 0.8f, 1.1f, zm), new Vector3(0.05f, 1.2f, 0.7f), saffron);              // the deity
                RB(new Vector3(r0.x + 0.1f, 3.15f, zm), new Vector3(2.8f, 0.2f, len), yellow, 0.05f);           // the floor between, yellow edge
                RB(new Vector3(rx - 0.4f, 4.6f, zm), new Vector3(0.2f, 2.8f, len - 0.6f), orange, 0.05f);       // the upper front
                for (float z = za + 0.8f; z < zb - 0.6f; z += 1.6f) mb.Box(new Vector3(rx - 0.28f, 4.7f, z), new Vector3(0.05f, 1.2f, 0.8f), S(Pal.WindowGlow));
                RB(new Vector3(rx + 0.25f, 3.9f, zm), new Vector3(0.06f, 0.06f, len - 0.4f), red, 0.02f, 1);   // the balcony rail
                for (float z = za + 0.3f; z < zb; z += 0.6f) mb.Box(new Vector3(rx + 0.25f, 3.6f, z), new Vector3(0.05f, 0.6f, 0.05f), red);
                RB(new Vector3(rx - 0.1f, 3.3f, zm), new Vector3(0.9f, 0.1f, len), concrete, 0.035f, 1);      // the balcony floor
                RB(new Vector3(r0.x + 0.2f, 6.7f, zm), new Vector3(3.6f, 0.16f, len + 0.6f), yellow, 0.05f);
                mb.Pyramid(new Vector3(r0.x + 0.2f, 6.78f, zm), 3.4f, len + 0.4f, 1.3f, red);
                RB(new Vector3(r0.x + 0.2f, 8.2f, zm), new Vector3(1.2f, 0.7f, 1.2f), white, 0.05f);            // a small spire on the ridge
                mb.Pyramid(new Vector3(r0.x + 0.2f, 8.55f, zm), 1.6f, 1.6f, 2.0f, red);
                Kalash(mb, new Vector3(r0.x + 0.2f, 10.4f, zm), 0.32f, gold);
                LedL(new Vector3(rx + 0.3f, 6.7f, za), new Vector3(rx + 0.3f, 6.7f, zb), goldL);
                WorldBuilder.Accent(W(new Vector3(rx + 1.2f, 2.2f, zm)), new Color(1f, 0.65f, 0.35f), 6f, 7f);
            }

            // 7. the pink dharamshala at the back left, three storeys with balconies, its front to the court
            Vector3 dh = new Vector3(-11.5f, 0f, -12.6f);
            RB(dh + Vector3.up * 4.8f, new Vector3(9f, 9.6f, 4.4f), pink, 0.1f);
            for (int f = 0; f < 3; f++)
            {
                float y = 0.2f + f * 3.2f;
                if (f > 0)
                {
                    RB(dh + new Vector3(0f, y, 2.6f), new Vector3(9f, 0.12f, 1.0f), concrete, 0.04f, 1);       // balcony
                    RB(dh + new Vector3(0f, y + 0.9f, 3.05f), new Vector3(9f, 0.06f, 0.06f), red, 0.02f, 1);
                    for (float x = -4.3f; x <= 4.31f; x += 0.6f) mb.Box(dh + new Vector3(x, y + 0.45f, 3.05f), new Vector3(0.05f, 0.9f, 0.05f), red);
                }
                for (float x = -3.3f; x <= 3.31f; x += 2.2f)
                {
                    // a white frame behind the pane (it stood in front and hid the glass), the pane, a sill
                    mb.Box(dh + new Vector3(x, y + 1.3f, 2.21f), new Vector3(1.32f, 1.82f, 0.02f), whitePaint);
                    mb.Box(dh + new Vector3(x, y + 1.3f, 2.235f), new Vector3(1.1f, 1.6f, 0.03f), f == 0 && Mathf.Abs(x) < 1.2f ? wood : M(Atlas.MatGlass));
                    RB(dh + new Vector3(x, y + 0.45f, 2.28f), new Vector3(1.4f, 0.08f, 0.16f), whitePaint, 0.025f, 1);
                }
            }
            RB(dh + Vector3.up * 9.7f, new Vector3(9.6f, 0.16f, 5.0f), yellow, 0.05f);
            mb.Pyramid(dh + Vector3.up * 9.78f, 9.4f, 4.8f, 1.6f, red);
            LedRect(dh + Vector3.up * 9.8f, 4.8f, 2.5f, warm);

            // 8. the peepal on its round marble planter in the court, a second one by the row with red chunri tied round it.
            //    The trees are the forest's own (TreeField, banj oak: leaf cards, bark, wind) planted by Build World; the ball
            //    crowns are gone (the owner's shots, 3 Dec)
            void Peepal(Vector3 at, float r, bool chunri, float scale)
            {
                SmoothCyl(mb, at, r, r, 0.48f, 48, marble, false);
                float ro = r + 0.06f, ri = r - 0.12f;   // its granite rim, rounded over
                SmoothLathe(mb, at, new[] { new Vector2(ro, 0.44f), new Vector2(ro, 0.54f), new Vector2(ro - 0.014f, 0.57f), new Vector2(ro - 0.045f, 0.585f),
                                            new Vector2(ri + 0.045f, 0.585f), new Vector2(ri + 0.014f, 0.57f), new Vector2(ri, 0.54f), new Vector2(ri, 0.47f) }, 48, granite);
                SmoothCyl(mb, at + up * 0.47f, ri, ri, 0.06f, 48, earth, true);   // the earth inside (Pal.Trunk skins as planks)
                NainaCourtTrees.Add((W(at + up * 0.45f), 2, scale));
                if (chunri) for (int k = 0; k < 5; k++) SmoothCyl(mb, at + up * (1.3f + k * 0.3f), 0.47f - k * 0.02f, 0.47f - k * 0.02f, 0.05f, 20, k % 2 == 0 ? red : yellow, false);
            }
            Peepal(new Vector3(5f, 0f, 4.5f), 2.3f, false, 1.15f);
            Peepal(new Vector3(-11.4f, 0f, 4.2f), 1.1f, true, 0.8f);   // in the gap between two of the row's shrines

            // 9. at the lake: two small white chhatris on the railing, flag poles with red flags, benches, notice boards
            foreach (float x in new[] { -8.5f, 8.5f })
            {
                Vector3 ch = new Vector3(x, 0f, NdZ1 - 1.4f);
                RB(ch + Vector3.up * 0.15f, new Vector3(2.4f, 0.3f, 2.4f), marble, 0.05f);
                foreach (float px in new[] { -0.9f, 0.9f }) foreach (float pz in new[] { -0.9f, 0.9f }) SmoothCyl(mb, ch + new Vector3(px, 0.3f, pz), 0.09f, 0.08f, 2.0f, 16, marble, false);
                RB(ch + Vector3.up * 2.35f, new Vector3(2.5f, 0.14f, 2.5f), white, 0.05f);
                var dome = new Vector2[9];
                for (int k = 0; k < 9; k++) { float th = k / 8f * Mathf.PI * 0.5f; dome[k] = new Vector2(1.05f * Mathf.Cos(th), 0.95f * Mathf.Sin(th)); }
                SmoothLathe(mb, ch + Vector3.up * 2.4f, dome, 28, white);
                Kalash(mb, ch + Vector3.up * 3.3f, 0.35f, gold);
                for (int k = 0; k < 16; k++)
                {
                    float a0 = k / 16f * Mathf.PI * 2f, a1 = (k + 1) / 16f * Mathf.PI * 2f;
                    LedL(ch + new Vector3(Mathf.Cos(a0) * 1.26f, 2.43f, Mathf.Sin(a0) * 1.26f), ch + new Vector3(Mathf.Cos(a1) * 1.26f, 2.43f, Mathf.Sin(a1) * 1.26f), whiteL);
                }
            }
            foreach (var fp in new[] { new Vector3(NdX0 + 0.8f, 0f, NdZ1 - 0.8f), new Vector3(NdX1 - 0.8f, 0f, NdZ1 - 0.8f), new Vector3(2.2f, 0f, -8.2f) })
            {
                SmoothCyl(mb, fp, 0.07f, 0.05f, 10f, 8, red, true);
                Flag(mb, fp + new Vector3(0.1f, 9.4f, 0f), 2.6f, Pal.TempleRed);
            }
            foreach (float x in new[] { -3f, 1.5f, 11f })
            {
                Vector3 bn = new Vector3(x, 0f, 8.6f);
                RB(bn + Vector3.up * 0.42f, new Vector3(1.8f, 0.08f, 0.5f), marble, 0.03f, 1);
                foreach (float sx in new[] { -0.7f, 0.7f }) RB(bn + new Vector3(sx, 0.2f, 0f), new Vector3(0.1f, 0.4f, 0.45f), marble, 0.03f, 1);
            }
            foreach (var bp in new[] { new Vector3(3.2f, 0f, -12.8f), new Vector3(11.5f, 0f, 3f) })
            {
                mb.Box(bp + Vector3.up * 0.8f, new Vector3(0.08f, 1.6f, 0.08f), dark);
                mb.Box(bp + Vector3.up * 1.55f, new Vector3(1.1f, 1.0f, 0.06f), boardGreen);
            }
            for (float z = NdZ0 + 1.5f; z < NdZ1 - 2f; z += 3.2f)   // potted plants along the right wall
            {
                SmoothCyl(mb, new Vector3(NdX1 - 0.6f, 0f, z), 0.25f, 0.32f, 0.5f, 16, red, true);
                mb.Sphere(new Vector3(NdX1 - 0.6f, 0.8f, z), new Vector3(0.38f, 0.36f, 0.38f), 6, 4, green);
            }
            // strings of warm bulbs across the court at night
            WorldBuilder.SagString(W(new Vector3(NdX0 + 0.8f, 8.5f, NdZ1 - 0.8f)), W(new Vector3(2.2f, 8.5f, -8.2f)), 0.9f, warm, 0.35f, 0.06f, 2.8f);
            WorldBuilder.SagString(W(new Vector3(NdX1 - 0.8f, 8.5f, NdZ1 - 0.8f)), W(new Vector3(2.2f, 8.5f, -8.2f)), 0.9f, warm, 0.35f, 0.06f, 2.8f);
            WorldBuilder.Accent(W(new Vector3(0f, 3f, NdZ0 + 2f)), new Color(1f, 0.85f, 0.6f), 8f, 8f);   // the foot of the steps
        }

        /// <summary>A pointed window on a flat wall facing n (fc on the wall's face, at the window's middle): the pane just
        /// proud of the wall, a frame standing out from it - jambs, a sill and the two halves of the pointed hood.</summary>
        static void NdArchNiche(MeshBuilder mb, Vector3 fc, Vector3 n, float w, float h, float rise, Vector2 pane, Vector2 frame)
        {
            var q = Quaternion.LookRotation(n);
            Vector3 r = q * Vector3.right, up = Vector3.up;
            float hw = w * 0.5f, hh = h * 0.5f;
            ArchPane(mb, fc + n * 0.012f, w, h, rise, pane, n);
            foreach (float s in new[] { -1f, 1f })
                RoundBox(mb, fc + r * (s * (hw + 0.05f)) + n * 0.04f, new Vector3(0.1f, h + 0.04f, 0.08f), q, frame, 0.025f, 1);
            RoundBox(mb, fc - up * (hh + 0.06f) + n * 0.06f, new Vector3(w + 0.32f, 0.1f, 0.12f), q, frame, 0.03f, 1);
            float len = Mathf.Sqrt(hw * hw + rise * rise) + 0.1f, ang = Mathf.Atan2(rise, hw) * Mathf.Rad2Deg;
            Vector3 top = fc + up * hh;
            RoundBox(mb, top - r * (hw * 0.5f) + up * (rise * 0.5f + 0.04f) + n * 0.04f, new Vector3(len, 0.1f, 0.08f), q * Quaternion.Euler(0f, 0f, ang), frame, 0.025f, 1);
            RoundBox(mb, top + r * (hw * 0.5f) + up * (rise * 0.5f + 0.04f) + n * 0.04f, new Vector3(len, 0.1f, 0.08f), q * Quaternion.Euler(0f, 0f, -ang), frame, 0.025f, 1);
        }

        /// <summary>A turned gold kalash s tall-ish on at: a foot, the round pot, a neck, a smaller pot, the spike.</summary>
        static void NdKalash(MeshBuilder mb, Vector3 at, float s, Vector2 gold)
        {
            float[] rr = { 0.30f, 0.34f, 0.22f, 0.40f, 0.45f, 0.38f, 0.17f, 0.26f, 0.29f, 0.21f, 0.09f, 0.14f, 0.06f, 0.025f, 0f };
            float[] yy = { 0f, 0.05f, 0.12f, 0.22f, 0.34f, 0.46f, 0.54f, 0.60f, 0.69f, 0.79f, 0.85f, 0.91f, 0.98f, 1.5f, 1.58f };
            var pts = new Vector2[rr.Length];
            for (int i = 0; i < rr.Length; i++) pts[i] = new Vector2(rr[i] * s, yy[i] * s);
            SmoothLathe(mb, at, pts, 20, gold);
        }

        /// <summary>The bell gate's bells as their own objects (owner, 3 Dec 2026 night: "mandir me ghanta bjaane ka"): each
        /// hangs by its loop from the bar on a pivot whose x runs along the bar, with a clapper inside, and swings and rings
        /// when the player rings it (TempleBell). Not static: they move.</summary>
        static void NainaBellObjects(WorldCtx ctx, Transform parent)
        {
            Vector2 gold = Real(Skin.Gold, Atlas.Solid[Pal.Gold]), dark = S(Pal.IronBlack);
            for (int i = 0; i < NainaBells.Count; i++)
            {
                var (at, r, h, axis, floor) = NainaBells[i];
                float hang = h + 0.08f;
                Vector3 top = at + Vector3.up * hang;
                var go = new GameObject(i == 0 ? "Temple bell big (Naina Devi)" : "Temple bell small (Naina Devi)");
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(top, Quaternion.LookRotation(Vector3.Cross(axis, Vector3.up), Vector3.up));
                var bmb = new MeshBuilder();
                NdBell(bmb, Vector3.down * hang, r, h, gold, dark);
                bmb.Limb(Vector3.down * 0.06f, Vector3.down * (hang - h * 0.16f), r * 0.05f, r * 0.05f, 5, dark, false);   // the clapper's rod
                bmb.Sphere(Vector3.down * (hang - h * 0.16f), Vector3.one * (r * 0.2f), 8, 5, dark);                      // its ball, inside the mouth
                var vis = EmitPhotoReal(ctx, "Bell", bmb, go.transform, false);
                foreach (var t in vis.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
                var tb = go.AddComponent<TempleBell>();
                tb.big = i == 0;
                tb.length = 0.35f + hang * 0.5f;
                tb.reachDrop = Mathf.Max(0.5f, top.y - floor - 1.0f);
                tb.radius = i == 0 ? 2.4f : 1.6f;
            }
        }

        /// <summary>A brass temple bell, mouth down at <paramref name="at"/>: a turned shell, the dark mouth seen from below,
        /// the loop it hangs by.</summary>
        static void NdBell(MeshBuilder mb, Vector3 at, float r, float h, Vector2 brass, Vector2 dark)
        {
            SmoothLathe(mb, at, new[] { new Vector2(r * 1.04f, 0f), new Vector2(r, h * 0.04f), new Vector2(r * 0.86f, h * 0.18f), new Vector2(r * 0.7f, h * 0.45f),
                                        new Vector2(r * 0.62f, h * 0.75f), new Vector2(r * 0.5f, h * 0.92f), new Vector2(r * 0.25f, h * 0.99f), new Vector2(0f, h) }, 24, brass);
            mb.Cylinder(at + Vector3.up * (h * 0.04f), r * 0.9f, r * 0.9f, 0.005f, 24, dark, false, true);
            mb.Cylinder(at + Vector3.up * h, 0.03f, 0.03f, 0.08f, 6, dark, true);
        }

        // ------------------------------------------------------------------ soft edges (owner, 3 Dec night: "my concern is
        // sharp edges..curvy krdo na thoda thoda"). Drawn with normals that turn smoothly, so an edge catches a soft
        // highlight instead of a hard line. On a tagged skin the rounded mesh is drawn only and a plain stand-in collides
        // (LandmarkBuilder.PhotoReal.cs ColliderOnly), so the collider stays as light as the old boxes.

        /// <summary>A box with rounded edges and corners of radius r; s steps of equal angle per half edge (1 = two facets
        /// with smooth normals, 2 = reads round).</summary>
        static void RoundBox(MeshBuilder mb, Vector3 c, Vector3 size, Quaternion rot, Vector2 uv, float r, int s = 2)
        {
            Vector3 h = size * 0.5f;
            r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
            if (r < 0.004f || s < 1) { mb.Box(c, size, rot, uv); return; }
            Vector2 draw = uv;
            if (IsTag(uv) && !IsDetail(uv)) { draw = Detail(uv); mb.Box(c, size, rot, ColliderOnly(uv)); }
            Vector3 inner = h - new Vector3(r, r, r);
            float[] Axis(float I)
            {
                var l = new float[2 * s + 2];
                for (int k = 0; k < s; k++)
                {
                    float o = r * Mathf.Tan(Mathf.PI / 4f * (s - k) / s);   // k = 0: the box's edge (45 degrees)
                    l[k] = -I - o; l[2 * s + 1 - k] = I + o;
                }
                l[s] = -I; l[s + 1] = I;
                return l;
            }
            var ax = new[] { Axis(inner.x), Axis(inner.y), Axis(inner.z) };
            for (int a = 0; a < 3; a++)
                for (int sg = -1; sg <= 1; sg += 2)
                {
                    int b = (a + 1) % 3, cc = (a + 2) % 3;
                    float[] lb = ax[b], lc = ax[cc];
                    int nb = lb.Length, nc = lc.Length, i0 = mb.V.Count;
                    Vector3 fn = Vector3.zero;
                    fn[a] = sg;
                    Vector3 fnW = mb.M.MultiplyVector(rot * fn);
                    for (int i = 0; i < nb; i++)
                        for (int j = 0; j < nc; j++)
                        {
                            Vector3 q = Vector3.zero;
                            q[a] = sg * h[a]; q[b] = lb[i]; q[cc] = lc[j];
                            Vector3 ic = new Vector3(Mathf.Clamp(q.x, -inner.x, inner.x), Mathf.Clamp(q.y, -inner.y, inner.y), Mathf.Clamp(q.z, -inner.z, inner.z));
                            Vector3 d = (q - ic).normalized;
                            mb.V.Add(mb.M.MultiplyPoint3x4(c + rot * (ic + d * r)));
                            mb.N.Add(mb.M.MultiplyVector(rot * d).normalized);
                            mb.UV.Add(draw);
                        }
                    for (int i = 0; i + 1 < nb; i++)
                        for (int j = 0; j + 1 < nc; j++)
                        {
                            int v00 = i0 + i * nc + j, v10 = v00 + nc, v11 = v10 + 1, v01 = v00 + 1;
                            Vector3 g = Vector3.Cross(mb.V[v01] - mb.V[v00], mb.V[v11] - mb.V[v00]);
                            if (Vector3.Dot(g, fnW) >= 0f) { mb.T.Add(v00); mb.T.Add(v01); mb.T.Add(v11); mb.T.Add(v00); mb.T.Add(v11); mb.T.Add(v10); }
                            else { mb.T.Add(v00); mb.T.Add(v11); mb.T.Add(v01); mb.T.Add(v00); mb.T.Add(v10); mb.T.Add(v11); }
                        }
                }
        }

        /// <summary>An upright turned piece (post, pillar, band) with normals round it, so it shades round, not in facets.</summary>
        static void SmoothCyl(MeshBuilder mb, Vector3 b, float r0, float r1, float h, int seg, Vector2 uv, bool capTop = true, bool capBottom = false)
        {
            Vector2 draw = uv;
            if (IsTag(uv) && !IsDetail(uv))
            {
                draw = Detail(uv);
                mb.Cylinder(b, r0, r1, h, 8, ColliderOnly(uv), capTop, capBottom);   // eight sides, corners on the circle
            }
            int i0 = mb.V.Count;
            float slope = (r0 - r1) / Mathf.Max(1e-4f, h);
            for (int k = 0; k <= seg; k++)
            {
                float a = k * Mathf.PI * 2f / seg;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 n = mb.M.MultiplyVector((d + Vector3.up * slope).normalized).normalized;
                mb.V.Add(mb.M.MultiplyPoint3x4(b + d * r0)); mb.N.Add(n); mb.UV.Add(draw);
                mb.V.Add(mb.M.MultiplyPoint3x4(b + Vector3.up * h + d * r1)); mb.N.Add(n); mb.UV.Add(draw);
            }
            for (int k = 0; k < seg; k++)
            {
                int vb0 = i0 + 2 * k, vt0 = vb0 + 1, vb1 = vb0 + 2, vt1 = vb0 + 3;
                Vector3 g = Vector3.Cross(mb.V[vt0] - mb.V[vb0], mb.V[vt1] - mb.V[vb0]);
                if (Vector3.Dot(g, mb.N[vb0]) >= 0f) { mb.T.Add(vb0); mb.T.Add(vt0); mb.T.Add(vt1); mb.T.Add(vb0); mb.T.Add(vt1); mb.T.Add(vb1); }
                else { mb.T.Add(vb0); mb.T.Add(vt1); mb.T.Add(vt0); mb.T.Add(vb0); mb.T.Add(vb1); mb.T.Add(vt1); }
            }
            if (capTop && r1 > 1e-4f) mb.Cylinder(b + Vector3.up * h, r1, r1, 0f, seg, draw, true);
            if (capBottom && r0 > 1e-4f) mb.Cylinder(b, r0, r0, 0f, seg, draw, false, true);
        }

        /// <summary>A surface of revolution (profile points: radius, height, bottom to top) with normals averaged along the
        /// profile and round the turn: kalash, bells, planters, domes read smooth.</summary>
        static void SmoothLathe(MeshBuilder mb, Vector3 c, Vector2[] prof, int seg, Vector2 uv)
        {
            int m = prof.Length;
            var pn = new Vector2[m];
            for (int k = 0; k < m; k++)
            {
                Vector2 acc = Vector2.zero;
                if (k > 0) { Vector2 e = prof[k] - prof[k - 1]; acc += new Vector2(e.y, -e.x).normalized; }
                if (k + 1 < m) { Vector2 e = prof[k + 1] - prof[k]; acc += new Vector2(e.y, -e.x).normalized; }
                pn[k] = acc.sqrMagnitude > 1e-8f ? acc.normalized : Vector2.up;
            }
            int i0 = mb.V.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int k = 0; k < m; k++)
                {
                    mb.V.Add(mb.M.MultiplyPoint3x4(c + d * prof[k].x + Vector3.up * prof[k].y));
                    mb.N.Add(mb.M.MultiplyVector(d * pn[k].x + Vector3.up * pn[k].y).normalized);
                    mb.UV.Add(uv);
                }
            }
            for (int i = 0; i < seg; i++)
                for (int k = 0; k + 1 < m; k++)
                {
                    int bl = i0 + i * m + k, tl = bl + 1, br = bl + m, tr = br + 1;
                    Vector3 g = Vector3.Cross(mb.V[tl] - mb.V[bl], mb.V[tr] - mb.V[bl]);
                    if (g.sqrMagnitude < 1e-12f) g = Vector3.Cross(mb.V[tr] - mb.V[bl], mb.V[br] - mb.V[bl]);
                    if (Vector3.Dot(g, mb.N[bl] + mb.N[tl]) >= 0f) { mb.T.Add(bl); mb.T.Add(tl); mb.T.Add(tr); mb.T.Add(bl); mb.T.Add(tr); mb.T.Add(br); }
                    else { mb.T.Add(bl); mb.T.Add(tr); mb.T.Add(tl); mb.T.Add(bl); mb.T.Add(br); mb.T.Add(tr); }
                }
        }
    }
}
