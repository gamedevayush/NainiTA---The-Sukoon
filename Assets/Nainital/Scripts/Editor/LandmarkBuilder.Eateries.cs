using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Mall Road's eateries you walk into (owner, 3 Dec 2026: "mall road pe real me jo bhi pizza brands hain..ya burger, ya
    /// jo bhi brand hain very known waali..vo sab map pe dhudho..wahan se ek building htaao or lgaao...and building will be
    /// internal..jaise gaming center hain to cpaitol ke pass.. waise hi mall road pe kareeb 8-9 interior waale restaurant,
    /// dine in, and themed jagah"; "brand name real waale se thoda alag rkhna").
    /// Nine real eateries, found on Google Maps and looked at on Street View (3 Dec 2026), each in the house of the data that
    /// stands on its pin, under a name a little off the real one: Domino's -> Dominic's Pizza (65 Mall Road, a blue board on
    /// the shop row), Sakley's -> Saklee's (beside the Chocolate Room, up the stone bank behind the slate-roofed rain
    /// shelter), Burger Singh -> Burger Sardar (Mallital), Cafe LakeSide -> Cafe Lakeview (its inside from its 360 photo: a
    /// stone wall, a mustard banquette, glass pendants, beams, fairy lights), Machan -> Machaan (red letters on a black
    /// board), Giani's -> Gyani Ice Cream, Belgian Waffle / Hazelnut Factory -> Walnut Factory, Nanak -> New Nanak (beside
    /// Sardar Sons and Bata), Zooby's Kitchen -> Zuby's Kitchen.
    /// PlanEateries (before the Buildings step) picks the house, the side that faces the road (the shop front) and the floor
    /// level (the ground just outside the door), and digs the hill out of the footprint. In the house loop the house still
    /// stands from its first floor up (BuildingKit: its own colours and roof); BuildEateryHouse makes the ground floor: a
    /// glass front with the name board and an open door, and a room - floor, walls and ceiling in the Poly Haven scans
    /// (Data/PBR) or tiles, a counter of its kind (pizza oven, cake case, ice-cream freezer, grill, tandoor, coffee machine,
    /// chocolates), tables and chairs that are RestaurantSeats (sit, order from the menu, the waiter brings it; townsfolk sit
    /// at the other tables: Runtime/Interaction/Restaurant.cs), pendant lamps, pictures, plants, its own lights
    /// (InteriorZone: on only near by) and a warm wash on the street at night.
    /// </summary>
    public static partial class LandmarkBuilder
    {
        enum EatCounter { Plain, Pastry, IceCream, PizzaOven, Grill, Chocolate, Tandoor, Coffee }
        enum EatChair { Bentwood, Plastic, Stool, Dining, Metal }

        sealed class Eatery
        {
            public string name, sign, line2;          // the Loc key / the board's words / its second line
            public Vector2 at;                         // the Google Maps pin in local metres (Tools/area.py)
            public string[] menu;
            public Glyph3D.Face face = Glyph3D.Face.Block;
            public Color board = new Color(0.08f, 0.08f, 0.08f), frame = new Color(0.12f, 0.1f, 0.09f);
            public int ink = Pal.ShirtWhite, ink2 = Pal.ShirtWhite;
            public string floorTex = "brown_planks_04"; public Color floorTint = Color.white; public float floorRep = 2f;
            public int tiles; public Color tileA = Color.white, tileB = Color.black;   // 1 a checkerboard, 2 square tiles with grout
            public string wallTex = "white_rough_plaster"; public Color wallTint = Color.white;
            public string backTex; public Color backTint = Color.white;          // the back wall's own finish (stone, bark)
            public Color dado = Color.clear; public bool woodDado;               // a painted band or planks below 1.05 m
            public Color ceiling = new Color(0.93f, 0.91f, 0.87f); public bool beams;
            public EatCounter counter = EatCounter.Plain;
            public Color counterFront = new Color(0.3f, 0.2f, 0.13f), counterTop = new Color(0.9f, 0.9f, 0.88f);
            public EatChair chair = EatChair.Bentwood;
            public Color chairCol = new Color(0.25f, 0.15f, 0.09f), upholstery = new Color(0.5f, 0.1f, 0.1f), tableCol = new Color(0.35f, 0.22f, 0.13f);
            public bool woodTop = true, cloth, booth, window;                   // window: a ledge with stools along the glass
            public Color lamp = new Color(1f, 0.8f, 0.55f), shade = new Color(0.1f, 0.1f, 0.1f);
            public int lampKind;                                                 // 0 metal dome, 1 glass globe, 2 lantern, 3 cone
            public Color neon = Color.clear;
            public bool awning; public Color awningCol = new Color(0.6f, 0.1f, 0.12f);
            public bool fairy, fans, jungle, plants = true;
            public Color[] art = { new Color(0.7f, 0.5f, 0.3f), new Color(0.3f, 0.45f, 0.6f), new Color(0.75f, 0.7f, 0.55f) };
        }

        static Color Hx(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        static readonly Eatery[] Eateries =
        {
            new Eatery   // Domino's, 65 Mall Road: the shop row's ground floor, a blue board
            {
                name = "Dominic's Pizza", sign = "Dominic's", line2 = "PIZZA", at = new Vector2(750.9f, -533.5f), face = Glyph3D.Face.Round,
                menu = new[] { "meal_pizza", "meal_garlicbread", "meal_pasta", "meal_shake", "meal_coffee" },
                board = Hx("0B5FA5"), frame = Hx("0B5FA5"),
                tiles = 2, tileA = Hx("DCDCD8"), tileB = Hx("C4C4BE"),
                wallTint = Hx("F2F2EE"), dado = Hx("0B5FA5"),
                counter = EatCounter.PizzaOven, counterFront = Hx("C8202A"), counterTop = Hx("EDEDED"),
                chair = EatChair.Plastic, chairCol = Hx("C8202A"), tableCol = Hx("F4F4F2"), woodTop = false, window = true,
                lamp = new Color(1f, 0.9f, 0.75f), lampKind = 3, shade = Hx("1B3E73"),
                art = new[] { Hx("C8202A"), Hx("0B5FA5"), Hx("F0C24A") },
            },
            new Eatery   // Sakley's Restaurant & Pastry Shop, Mallital: a white board with script letters
            {
                name = "Saklee's", sign = "Saklee's", line2 = "RESTAURANT & PASTRY SHOP", at = new Vector2(29.0f, 140.5f), face = Glyph3D.Face.Script,
                menu = new[] { "meal_pastry", "meal_coffee", "meal_sandwich", "meal_pizza", "meal_chai" },
                board = Hx("F3EFE6"), frame = Hx("3B2418"), ink = Pal.IronBlack, ink2 = Pal.IronBlack,
                tiles = 1, tileA = Hx("EDEAE2"), tileB = Hx("2A2A2A"),
                wallTint = Hx("EFE2C4"), woodDado = true,
                counter = EatCounter.Pastry, counterFront = Hx("4A2B1B"), counterTop = Hx("F2F0EA"),
                chair = EatChair.Bentwood, chairCol = Hx("3B2418"), tableCol = Hx("F2F0EA"), woodTop = false,
                lampKind = 1, lamp = new Color(1f, 0.82f, 0.58f),
                art = new[] { Hx("C98B6B"), Hx("8FA88A"), Hx("D9B36C") },
            },
            new Eatery   // Burger Singh, Mallital
            {
                name = "Burger Sardar", sign = "BURGER SARDAR", at = new Vector2(-276.2f, 229.5f), face = Glyph3D.Face.Tall,
                menu = new[] { "meal_burger", "meal_fries", "meal_shake", "meal_softy" },
                board = Hx("141414"), frame = Hx("141414"), ink = Pal.BoatYellow,
                floorTex = "concrete_floor_worn_001", floorTint = Hx("B8B4AE"), floorRep = 3f,
                wallTex = "concrete_wall_008", wallTint = Hx("A09E9A"), backTex = "brown_planks_04", backTint = Hx("8A7864"),
                ceiling = Hx("1E1E1E"),
                counter = EatCounter.Grill, counterFront = Hx("1A1A1A"), counterTop = Hx("B9BCC0"),
                chair = EatChair.Stool, chairCol = Hx("F2B705"), tableCol = Hx("4A3423"), window = true,
                lampKind = 3, lamp = new Color(1f, 0.78f, 0.5f), shade = Hx("111111"), neon = new Color(1f, 0.66f, 0.2f),
                art = new[] { Hx("F2B705"), Hx("C8202A"), Hx("EDEDED") }, plants = false,
            },
            new Eatery   // Cafe LakeSide: its 360 photo - a stone wall, a mustard banquette, glass pendants, beams, fairy lights
            {
                name = "Cafe Lakeview", sign = "Cafe Lakeview", line2 = "COFFEE  FOOD  LAKE VIEWS", at = new Vector2(677.3f, -391.7f), face = Glyph3D.Face.Serif,
                menu = new[] { "meal_coffee", "meal_sandwich", "meal_pasta", "meal_shake", "meal_pizza" },
                board = Hx("1F2A24"), frame = Hx("1A1A1A"), ink2 = Pal.Gold,
                wallTint = Hx("F3EBDD"), backTex = "old_stone_wall", backTint = Hx("D8CFC2"),
                beams = true, ceiling = Hx("E9E2D6"),
                counter = EatCounter.Coffee, counterFront = Hx("5A4535"), counterTop = Hx("2B2B2B"),
                chair = EatChair.Bentwood, chairCol = Hx("6F7C6C"), tableCol = Hx("8A8F86"), booth = true, upholstery = Hx("D49A2E"),
                lampKind = 1, fairy = true,
                art = new[] { Hx("E08A2E"), Hx("1C1C1C"), Hx("E08A2E") },
            },
            new Eatery   // Machan: red letters on a black board; a tree-house inside
            {
                name = "Machaan Restaurant", sign = "MACHAAN RESTAURANT", at = new Vector2(181.9f, 68.2f),
                menu = new[] { "meal_thali", "meal_paratha", "meal_momos", "meal_maggi", "meal_chai" },
                board = Hx("111111"), frame = Hx("2E1D12"), ink = Pal.TempleRed,
                floorTint = Hx("8C7460"), wallTex = "brown_planks_04", wallTint = Hx("A88C72"), backTex = "bark_brown_02", backTint = Hx("BFAE98"),
                beams = true, ceiling = Hx("4A3526"),
                counter = EatCounter.Plain, counterFront = Hx("3B2A1C"), counterTop = Hx("5A4330"),
                chair = EatChair.Dining, chairCol = Hx("3B2A1C"), upholstery = Hx("3F6B3A"), tableCol = Hx("5A4330"),
                lampKind = 2, lamp = new Color(1f, 0.72f, 0.42f), shade = Hx("2A1D14"), jungle = true,
                art = new[] { Hx("3F6B3A"), Hx("8A6A2E"), Hx("2F4A2A") },
            },
            new Eatery   // Giani's ice creams
            {
                name = "Gyani Ice Cream", sign = "GYANI", line2 = "ICE CREAM PARLOUR", at = new Vector2(112.6f, 109.3f), face = Glyph3D.Face.Round,
                menu = new[] { "meal_icecream", "meal_shake", "meal_softy", "meal_waffle" },
                board = Hx("1D4E9E"), frame = Hx("F2F2F2"), ink2 = Pal.BoatYellow,
                tiles = 2, tileA = Hx("F5F2EE"), tileB = Hx("EBDDE1"),
                wallTint = Hx("CDEBDD"), dado = Hx("F2B8C6"),
                counter = EatCounter.IceCream, counterFront = Hx("F7F7F7"), counterTop = Hx("F2B8C6"),
                chair = EatChair.Metal, chairCol = Hx("F2B8C6"), tableCol = Hx("FAFAFA"), woodTop = false,
                lampKind = 1, lamp = new Color(1f, 0.9f, 0.8f), awning = true, awningCol = Hx("E85D8A"),
                art = new[] { Hx("F2B8C6"), Hx("8FD3C1"), Hx("F7D57A") },
            },
            new Eatery   // Belgian Waffle's spot (the Hazelnut Factory is in the Tibetan market's stalls, no house there)
            {
                name = "Walnut Factory", sign = "Walnut Factory", line2 = "CHOCOLATES  WAFFLES  SHAKES", at = new Vector2(428.2f, -91.4f), face = Glyph3D.Face.Deco,
                menu = new[] { "meal_waffle", "meal_brownie", "meal_shake", "meal_coffee", "meal_icecream" },
                board = Hx("4A2C1D"), frame = Hx("2E1A10"), ink = Pal.Gold,
                floorTint = Hx("A88F7A"), wallTint = Hx("8A6048"), woodDado = true,
                counter = EatCounter.Chocolate, counterFront = Hx("3A2216"), counterTop = Hx("D8C7A8"),
                chair = EatChair.Bentwood, chairCol = Hx("2E1A10"), tableCol = Hx("3A2216"),
                lampKind = 0, shade = Hx("B08A3E"), lamp = new Color(1f, 0.75f, 0.45f),
                art = new[] { Hx("D8B26A"), Hx("6B3E26"), Hx("EFE3CF") },
            },
            new Eatery   // Nanak, beside Sardar Sons and Bata: white letters on a dark board
            {
                name = "New Nanak Restaurant", sign = "NEW NANAK RESTAURANT", at = new Vector2(251.5f, 32.5f),
                menu = new[] { "meal_dalmakhani", "meal_paneer", "meal_chole", "meal_thali", "meal_chai" },
                board = Hx("231313"), frame = Hx("3B2418"),
                tiles = 2, tileA = Hx("D8C8A8"), tileB = Hx("C4B08C"),
                wallTint = Hx("E9C98A"), woodDado = true,
                counter = EatCounter.Tandoor, counterFront = Hx("5A3A22"), counterTop = Hx("2F2F2F"),
                chair = EatChair.Dining, chairCol = Hx("4A2E1C"), upholstery = Hx("7A1E22"), tableCol = Hx("FFFFFF"), woodTop = false, cloth = true, fans = true,
                lampKind = 0, shade = Hx("6E4A2A"),
                art = new[] { Hx("C0892E"), Hx("7A1E22"), Hx("2E5A7A") },
            },
            new Eatery   // Zooby's Kitchen: a dark board, gold letters; Mughlai inside
            {
                name = "Zuby's Kitchen", sign = "ZUBY'S KITCHEN", at = new Vector2(533.0f, -203.2f), face = Glyph3D.Face.Royal,
                menu = new[] { "meal_biryani", "meal_kebab", "meal_burger", "meal_fries", "meal_chai" },
                board = Hx("12372A"), frame = Hx("0F2A20"), ink = Pal.Gold,
                wallTint = Hx("3E7A60"), backTex = "old_stone_wall", backTint = Hx("C9B9A0"), dado = Hx("6B1E24"),
                counter = EatCounter.Plain, counterFront = Hx("6B1E24"), counterTop = Hx("D9C38A"),
                chair = EatChair.Dining, chairCol = Hx("3A2416"), upholstery = Hx("6B1E24"), tableCol = Hx("3A2416"), booth = true,
                lampKind = 2, lamp = new Color(1f, 0.74f, 0.44f), shade = Hx("B08A3E"),
                art = new[] { Hx("D9C38A"), Hx("6B1E24"), Hx("2F5D4A") },
            },
        };

        const float EatGH = 3f;   // the ground floor's height (BuildingKit.FloorH): the house's own floors start above it
        static readonly Vector2 U0 = new Vector2(0.5f, 0.5f);

        sealed class EatPlan
        {
            public Eatery e;
            public int house;
            public Vector2 c, front, across;   // the house's middle, out through the shop front, along it (right looking out)
            public float W, D, floorY;         // across the front, front to back, the floor line (world y)
            public bool built;
        }
        static readonly Dictionary<int, EatPlan> eatPlans = new Dictionary<int, EatPlan>();
        /// <summary>Houses of the data standing inside an eatery's room (the generated rows overlap): not built.</summary>
        static readonly HashSet<int> eatSkip = new HashSet<int>();
        static Transform eatRoot;

        internal static bool IsEateryHouse(int house) => eatPlans.ContainsKey(house);
        internal static bool IsEaterySkip(int house) => eatSkip.Contains(house);

        /// <summary>Before the Buildings step: each eatery takes the house nearest its pin (22 m at most), the side facing the
        /// nearest road is its front, the floor is level with the ground outside the door, and the hill inside the footprint
        /// is dug down below that floor.</summary>
        internal static void PlanEateries(WorldCtx ctx)
        {
            eatPlans.Clear();
            eatSkip.Clear();
            eatRoot = null;
            var h = ctx.world.houses;
            foreach (var e in Eateries)
            {
                int best = -1;
                float bd = 22f * 22f;
                for (int i = 0; i + 8 < h.Length; i += 9)
                {
                    float hw = h[i + 2], hdp = h[i + 3];
                    if (Mathf.Min(hw, hdp) < 4.5f || Mathf.Max(hw, hdp) < 6f || eatPlans.ContainsKey(i / 9) || eatSkip.Contains(i / 9)) continue;
                    var hc = new Vector2(h[i], h[i + 1]);
                    float dd = (hc - e.at).sqrMagnitude;
                    if (dd >= bd || ctx.InLake(hc) || ctx.InKeepClear(hc, Mathf.Max(hw, hdp) * 0.5f)) continue;
                    bd = dd;
                    best = i / 9;
                }
                if (best < 0) { Debug.LogWarning($"[Nainital] eatery {e.name}: no house within 22 m of ({e.at.x:F0}, {e.at.y:F0})"); continue; }
                int k = best * 9;
                var c = new Vector2(h[k], h[k + 1]);
                float w = h[k + 2], d = h[k + 3];
                var q = Quaternion.Euler(0f, h[k + 4], 0f);
                Vector3 f3 = q * Vector3.forward, r3 = q * Vector3.right;
                Vector2 F = new Vector2(f3.x, f3.z), R = new Vector2(r3.x, r3.z);
                Vector2 road = NearestRoadPoint(ctx, c), to = (road - c).normalized;
                Vector2 front = F;
                float bestDot = -2f;
                foreach (var s in new[] { F, -F, R, -R })
                {
                    float dt = Vector2.Dot(s, to);
                    if (dt > bestDot) { bestDot = dt; front = s; }
                }
                bool alongF = Mathf.Abs(Vector2.Dot(front, F)) > 0.5f;
                float W = alongF ? w : d, D = alongF ? d : w;
                var across = new Vector2(front.y, -front.x);
                float floorY = ctx.H(c + front * (D * 0.5f + 1f)) + 0.12f;
                // dig the hill out of the room: Mall Road's houses stand on the bank, their backs higher than the road
                float dug = 0f, deep = floorY - 0.3f, ext = Mathf.Max(W, D) * 0.75f;
                ShapeTerrain(ctx, c - Vector2.one * ext, c + Vector2.one * ext, (p, y) =>
                {
                    Vector2 l = p - c;
                    if (Mathf.Abs(Vector2.Dot(l, front)) > D * 0.5f - 0.3f || Mathf.Abs(Vector2.Dot(l, across)) > W * 0.5f - 0.3f) return y;
                    if (y <= deep) return y;
                    dug = Mathf.Max(dug, y - deep);
                    return deep;
                });
                eatPlans[best] = new EatPlan { e = e, house = best, c = c, front = front, across = across, W = W, D = D, floorY = floorY };
                // the houses of the data that stand in the room (Dominic's had one whole house and its shop front inside it,
                // Walnut Factory and Gyani a neighbour's wall with its windows, 3 Dec): a 5 x 5 grid over each footprint
                int skipped = 0;
                for (int i = 0; i + 8 < h.Length; i += 9)
                {
                    int id = i / 9;
                    if (id == best || eatPlans.ContainsKey(id) || eatSkip.Contains(id)) continue;
                    var oc = new Vector2(h[i], h[i + 1]);
                    if ((oc - c).sqrMagnitude > 30f * 30f) continue;
                    var oq = Quaternion.Euler(0f, h[i + 4], 0f);
                    Vector3 of3 = oq * Vector3.forward * (h[i + 3] * 0.5f), or3 = oq * Vector3.right * (h[i + 2] * 0.5f);
                    bool inside = false;
                    for (int u = -2; u <= 2 && !inside; u++)
                        for (int v = -2; v <= 2 && !inside; v++)
                        {
                            Vector2 l = oc + new Vector2(or3.x, or3.z) * (u * 0.5f) + new Vector2(of3.x, of3.z) * (v * 0.5f) - c;
                            inside = Mathf.Abs(Vector2.Dot(l, front)) < D * 0.5f - 0.35f && Mathf.Abs(Vector2.Dot(l, across)) < W * 0.5f - 0.35f;
                        }
                    if (inside) { eatSkip.Add(id); skipped++; }
                }
                Debug.Log($"[Nainital] eatery {e.name}: house #{best} {W:F1} x {D:F1} m, centre ({c.x:F1}, {c.y:F1}), {Vector2.Distance(c, e.at):F0} m from the pin, front ({front.x:F3}, {front.y:F3}), road {Vector2.Distance(c, road):F0} m off, floor {floorY:F2}, hill dug {dug:F1} m, {skipped} overlapping houses left out");
            }
        }

        static Vector2 NearestRoadPoint(WorldCtx ctx, Vector2 p)
        {
            Vector2 best = p + Vector2.up;
            float bd = float.MaxValue;
            foreach (var r in ctx.world.roads)
            {
                if (r.kind == "footway" || r.kind == "steps" || r.kind == "path" || r.kind == "track" || r.kind == "cycleway") continue;
                var pts = Geo.ToPoints(r.pts);
                for (int i = 1; i < pts.Length; i++)
                {
                    Vector2 a = pts[i - 1], ab = pts[i] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
                    Vector2 qp = a + ab * t;
                    float dd = (qp - p).sqrMagnitude;
                    if (dd < bd) { bd = dd; best = qp; }
                }
            }
            return best;
        }

        /// <summary>From the house loop (WorldBuilder.BuildBuildings): the house from its first floor up, then the eatery on
        /// the ground floor. Returns the floor line (the house's street level for Mall Road's balconies).</summary>
        internal static float BuildEateryHouse(WorldCtx ctx, int house, MeshBuilder mb, MeshBuilder col, Vector2 c, float w, float d, float yaw,
                                               int levels, BuildingKit.Style st)
        {
            var pl = eatPlans[house];
            pl.built = true;
            float y0 = pl.floorY;
            var up = st;
            up.shop = false;
            up.colonial = false;
            up.rooftopCafe = false;
            // streetY = y0 and the walls from y0 + 3 m: the floors above stand where they would have, on our ground floor
            BuildingKit.House(mb, col, c, w, d, yaw, Mathf.Max(1, levels), y0 + EatGH + 0.6f, y0 + 0.25f, up, new System.Random(house * 7919 + 5));
            if (!eatRoot)
            {
                eatRoot = new GameObject("Mall Road eateries (enterable)").transform;
                eatRoot.SetParent(ctx.worldRoot, false);
            }
            BuildEatery(ctx, pl, mb, col, Atlas.WallSolid(st.wall));
            return y0;
        }

        /// <summary>A planned eatery whose house the house loop skipped leaves only a dug room: say so.</summary>
        internal static void ReportEateries()
        {
            int built = 0;
            foreach (var kv in eatPlans)
                if (kv.Value.built) built++;
                else Debug.LogWarning($"[Nainital] eatery {kv.Value.e.name}: house #{kv.Key} was not built (skipped by the house loop) - no restaurant there");
            Debug.Log($"[Nainital] eateries: {built} of {Eateries.Length} built ({eatPlans.Count} planned)");
        }

        static void BuildEatery(WorldCtx ctx, EatPlan pl, MeshBuilder mb, MeshBuilder col, Vector2 wallUV)
        {
            var e = pl.e;
            Vector3 Fv = new Vector3(pl.front.x, 0f, pl.front.y), Rv = new Vector3(pl.across.x, 0f, pl.across.y);
            var q = Quaternion.LookRotation(Fv);
            float W = pl.W, D = pl.D, y0 = pl.floorY;
            var O = new Vector3(pl.c.x, y0, pl.c.y);
            Vector3 P(float x, float y, float z) => O + Rv * x + Vector3.up * y + Fv * z;
            const float T = 0.25f, GH = EatGH, fl = 0.08f, pier = 0.35f, doorW = 1.3f;
            float hw = W * 0.5f - T, hd = D * 0.5f - T, fz = D * 0.5f, ceil = GH - 0.1f;
            var root = new GameObject("Eatery " + e.name).transform;
            root.SetParent(eatRoot, false);
            root.SetPositionAndRotation(P(0f, fl, 0f), q);
            var meshes = new GameObject("Eatery " + e.name + " (meshes)").transform;
            meshes.SetParent(eatRoot, false);
            var kit = new EatKit();
            var rnd = new System.Random(pl.house * 31 + 7);

            // ---- the shell, in the house's atlas mesh: stone below the floor line (down to the lowest ground round it), the
            // house's wall colour above; the front's two piers and the band over the glass
            float low = 0f;
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI / 8f;
                Vector3 gp = P(Mathf.Cos(a) * (W * 0.5f + 0.4f), 0f, Mathf.Sin(a) * (D * 0.5f + 0.4f));
                low = Mathf.Min(low, ctx.H(new Vector2(gp.x, gp.z)) - y0);
            }
            float foot = Mathf.Min(-0.6f, low - 0.4f);
            Vector2 stone = Atlas.MaterialUV(Atlas.MatStone);
            void Wall(float x, float z, float sx, float sz, float ya, float yb, Vector2 uv, bool solid = true)
            {
                if (yb - ya < 0.01f) return;
                mb.Box(P(x, (ya + yb) * 0.5f, z), new Vector3(sx, yb - ya, sz), q, uv);
                if (solid) col.Box(P(x, (ya + yb) * 0.5f, z), new Vector3(sx, yb - ya, sz), q, Vector2.zero);
            }
            Wall(0f, -fz + T * 0.5f, W, T, foot, 0f, stone);
            Wall(0f, -fz + T * 0.5f, W, T, 0f, GH, wallUV);
            foreach (float s in new[] { -1f, 1f })
            {
                Wall(s * (W * 0.5f - T * 0.5f), 0f, T, D, foot, 0f, stone);
                Wall(s * (W * 0.5f - T * 0.5f), 0f, T, D, 0f, GH, wallUV);
                Wall(s * (W * 0.5f - pier * 0.5f), fz - T * 0.5f, pier, T, 0f, GH, wallUV);
            }
            Wall(0f, fz - T * 0.5f, W, T, foot, 0f, stone);
            Wall(0f, fz - T * 0.5f, W - 2f * pier, T, 2.55f, GH, wallUV, false);

            // ---- the glass front: kick plates, heads, mullions every ~1.4 m, an open door near the right-hand pier (seen
            // from inside), its glass leaf swung in against the jamb
            float gx0 = -W * 0.5f + pier, gx1 = W * 0.5f - pier, gz = fz - 0.12f;
            // a narrow room (Gyani, Machaan: 4.5 m houses) has its door right by the pier, to leave a row of tables
            float doorX = W < 5.5f ? gx1 - doorW * 0.5f - 0.05f : Mathf.Clamp(gx1 - 1.0f, gx0 + doorW * 0.5f + 0.2f, gx1 - doorW * 0.5f - 0.05f);
            var frame = kit.Solid(e.frame, 0.45f, 0.3f);
            var glass = kit.Glass();
            void Glazed(float xa, float xb)
            {
                if (xb - xa < 0.25f) return;
                float len = xb - xa, mid = (xa + xb) * 0.5f;
                frame.Box(P(mid, 0.25f, gz), new Vector3(len, 0.5f, 0.1f), q, U0);
                frame.Box(P(mid, 2.5f, gz), new Vector3(len, 0.1f, 0.1f), q, U0);
                glass.Box(P(mid, 1.5f, gz), new Vector3(len, 1.9f, 0.02f), q, U0);
                int m = Mathf.Max(1, Mathf.RoundToInt(len / 1.4f));
                for (int i = 0; i <= m; i++) frame.Box(P(xa + len * i / m, 1.5f, gz), new Vector3(0.06f, 1.9f, 0.1f), q, U0);
                col.Box(P(mid, 1.3f, gz), new Vector3(len, 2.6f, 0.15f), q, Vector2.zero);
            }
            Glazed(gx0, doorX - doorW * 0.5f);
            Glazed(doorX + doorW * 0.5f, gx1);
            frame.Box(P(doorX, 2.5f, gz), new Vector3(doorW + 0.1f, 0.1f, 0.1f), q, U0);
            foreach (float s in new[] { -1f, 1f }) frame.Box(P(doorX + s * doorW * 0.5f, 1.25f, gz), new Vector3(0.07f, 2.5f, 0.1f), q, U0);
            {
                float hx = doorX - doorW * 0.5f + 0.06f, za = gz - 0.06f, zb = za - (doorW - 0.1f), zm = (za + zb) * 0.5f, lw = za - zb;
                frame.Box(P(hx, fl + 0.06f, zm), new Vector3(0.05f, 0.12f, lw), q, U0);
                frame.Box(P(hx, 2.3f, zm), new Vector3(0.05f, 0.1f, lw), q, U0);
                frame.Box(P(hx, 1.2f, za - 0.03f), new Vector3(0.05f, 2.2f, 0.06f), q, U0);
                frame.Box(P(hx, 1.2f, zb + 0.03f), new Vector3(0.05f, 2.2f, 0.06f), q, U0);
                glass.Box(P(hx, 1.22f, zm), new Vector3(0.015f, 2.0f, lw - 0.1f), q, U0);
                kit.Solid(new Color(0.75f, 0.76f, 0.78f), 0.8f, 1f).Box(P(hx + 0.05f, 1.05f, zb + 0.12f), new Vector3(0.05f, 0.35f, 0.025f), q, U0);
            }
            {   // the step up from the street and the mat inside
                var outP = P(doorX, 0f, fz + 0.6f);
                float gOut = ctx.H(new Vector2(outP.x, outP.z)) - y0;
                float sLow = Mathf.Min(gOut, -0.05f) - 0.1f;
                mb.Box(P(doorX, (fl + sLow) * 0.5f, fz + 0.25f), new Vector3(doorW + 0.6f, fl - sLow, 0.5f), q, stone);
                col.Box(P(doorX, (fl + sLow) * 0.5f, fz + 0.25f), new Vector3(doorW + 0.6f, fl - sLow, 0.5f), q, Vector2.zero);
                kit.Solid(new Color(0.16f, 0.15f, 0.14f), 0.05f).Box(P(doorX, fl + 0.005f, gz - 0.65f), new Vector3(1.1f, 0.01f, 0.75f), q, U0);
            }

            // ---- floor, walls, ceiling
            var floorMb = e.tiles > 0 ? kit.Tiles(e.tiles, e.tileA, e.tileB) : kit.Tex(e.floorTex, e.floorTint, 0.3f);
            EatBox(floorMb, P(0f, fl * 0.5f, 0f), new Vector3(2f * hw, fl, 2f * hd), q, e.tiles == 1 ? 0.6f : e.tiles == 2 ? 2.4f : e.floorRep);
            col.Box(P(0f, fl - 0.25f, 0f), new Vector3(2f * hw + 0.1f, 0.5f, 2f * hd + 0.1f), q, Vector2.zero);
            // painted walls: the colour, the plaster scan's relief only (its stains read as damp and dirt indoors, 3 Dec)
            var wallMb = e.wallTex == "white_rough_plaster" ? kit.Paint(e.wallTint) : kit.Tex(e.wallTex, e.wallTint, 0.08f);
            var backMb = e.backTex != null ? kit.Tex(e.backTex, e.backTint, 0.1f) : wallMb;
            const float li = 0.012f;
            float wallH = ceil - fl, wy = (fl + ceil) * 0.5f;
            EatBox(backMb, P(0f, wy, -hd + li), new Vector3(2f * hw, wallH, 2f * li), q, e.backTex == "old_stone_wall" ? 2.5f : 2f);
            foreach (float s in new[] { -1f, 1f }) EatBox(wallMb, P(s * (hw - li), wy, 0f), new Vector3(2f * li, wallH, 2f * hd), q, 2f);
            EatBox(wallMb, P(0f, (2.55f + ceil) * 0.5f, hd - li), new Vector3(2f * hw, ceil - 2.55f, 2f * li), q, 2f);
            if (e.woodDado || e.dado.a > 0f)
            {
                var dmb = e.woodDado ? kit.Tex("brown_planks_04", new Color(0.82f, 0.72f, 0.62f), 0.25f) : kit.Solid(e.dado, 0.3f);
                var rail = kit.Solid(e.woodDado ? new Color(0.25f, 0.16f, 0.1f) : Color.Lerp(e.dado, Color.white, 0.5f), 0.4f);
                const float dh = 1.05f, dt = 0.03f;
                if (e.backTex == null)
                {
                    EatBox(dmb, P(0f, fl + dh * 0.5f, -hd + dt), new Vector3(2f * hw, dh, 2f * dt), q, 1.5f);
                    rail.Box(P(0f, fl + dh, -hd + dt + 0.01f), new Vector3(2f * hw, 0.05f, 0.05f), q, U0);
                }
                foreach (float s in new[] { -1f, 1f })
                {
                    EatBox(dmb, P(s * (hw - dt), fl + dh * 0.5f, 0f), new Vector3(2f * dt, dh, 2f * hd), q, 1.5f);
                    rail.Box(P(s * (hw - dt - 0.01f), fl + dh, 0f), new Vector3(0.05f, 0.05f, 2f * hd), q, U0);
                }
            }
            kit.Solid(e.ceiling, 0.15f).Box(P(0f, ceil + 0.05f, 0f), new Vector3(2f * hw, 0.1f, 2f * hd), q, U0);
            if (e.beams)
            {
                var beam = kit.Tex("brown_planks_04", new Color(0.55f, 0.42f, 0.32f), 0.2f);
                for (float z = -hd + 0.6f; z < hd - 0.3f; z += 1.2f) EatBox(beam, P(0f, ceil - 0.09f, z), new Vector3(2f * hw, 0.18f, 0.14f), q, 2f);
                EatBox(beam, P(0f, ceil - 0.27f, 0f), new Vector3(0.2f, 0.18f, 2f * hd), q, 2f);
            }

            // ---- the counter along the back on the left, the staff behind it, the kitchen door past its end
            float cl = Mathf.Clamp(2f * hw - 1.7f, 1.6f, 3.4f), cx = -hw + cl * 0.5f, cz = -hd + 1.25f;
            float kx = Mathf.Min(-hw + cl + 0.55f, hw - 0.5f);
            var cFront = kit.Solid(e.counterFront, 0.35f);
            var cTop = kit.Solid(e.counterTop, 0.75f);
            var steel = kit.Solid(new Color(0.72f, 0.73f, 0.75f), 0.75f, 0.9f);
            var dark = kit.Solid(new Color(0.05f, 0.05f, 0.05f), 0.3f);
            bool display = e.counter == EatCounter.Pastry || e.counter == EatCounter.Chocolate;
            if (display)
            {
                cFront.Box(P(cx, fl + 0.4f, cz), new Vector3(cl, 0.8f, 0.6f), q, U0);
                glass.Box(P(cx, fl + 1.12f, cz + 0.06f), new Vector3(cl - 0.06f, 0.62f, 0.46f), q, U0);
                cTop.Box(P(cx, fl + 1.45f, cz), new Vector3(cl + 0.04f, 0.04f, 0.62f), q, U0);
                foreach (float s in new[] { -1f, 1f }) frame.Box(P(cx + s * (cl * 0.5f - 0.02f), fl + 1.12f, cz + 0.06f), new Vector3(0.03f, 0.62f, 0.46f), q, U0);
                var shelf = kit.Solid(new Color(0.92f, 0.92f, 0.92f), 0.8f, 0.4f);
                shelf.Box(P(cx, fl + 0.83f, cz + 0.06f), new Vector3(cl - 0.1f, 0.02f, 0.42f), q, U0);
                shelf.Box(P(cx, fl + 1.12f, cz + 0.06f), new Vector3(cl - 0.1f, 0.02f, 0.42f), q, U0);
                Color[] treats = e.counter == EatCounter.Pastry
                    ? new[] { Hx("F2B8C6"), Hx("F4E7D3"), Hx("5A3424"), Hx("A6C48A"), Hx("B3263A"), Hx("F7D57A") }
                    : new[] { Hx("3B2216"), Hx("5A3424"), Hx("D8B26A"), Hx("7A4A2E"), Hx("EFE3CF"), Hx("2A160E") };
                var cream = kit.Solid(new Color(0.97f, 0.95f, 0.9f), 0.5f);
                int n = Mathf.Max(3, Mathf.FloorToInt((cl - 0.2f) / 0.32f));
                for (int i = 0; i < n; i++)
                {
                    float x = cx - (cl - 0.2f) * 0.5f + (i + 0.5f) * (cl - 0.2f) / n;
                    kit.Solid(treats[i % treats.Length], 0.45f).Cylinder(P(x, fl + 0.84f, cz + 0.06f), 0.11f, 0.11f, 0.11f, 16, U0, true);
                    cream.Cylinder(P(x, fl + 0.95f, cz + 0.06f), 0.112f, 0.1f, 0.015f, 16, U0, true);
                    kit.Solid(treats[(i + 2) % treats.Length], 0.45f).Box(P(x - 0.06f, fl + 1.165f, cz + 0.02f), new Vector3(0.09f, 0.07f, 0.07f), q, U0);
                    kit.Solid(treats[(i + 3) % treats.Length], 0.45f).Box(P(x + 0.06f, fl + 1.165f, cz + 0.12f), new Vector3(0.09f, 0.07f, 0.07f), q, U0);
                }
                kit.Solid(new Color(1f, 0.92f, 0.8f), 0.3f, 0f, 2.5f).Box(P(cx, fl + 1.415f, cz + 0.06f), new Vector3(cl - 0.12f, 0.012f, 0.04f), q, U0);
            }
            else if (e.counter == EatCounter.IceCream)
            {
                cFront.Box(P(cx, fl + 0.45f, cz), new Vector3(cl, 0.9f, 0.7f), q, U0);
                cTop.Box(P(cx, fl + 0.915f, cz - 0.27f), new Vector3(cl + 0.04f, 0.03f, 0.16f), q, U0);
                Color[] flav = { Hx("F7E6C4"), Hx("5A3424"), Hx("F2B8C6"), Hx("A6C48A"), Hx("F7D57A"), Hx("B3263A"), Hx("CDE6F2"), Hx("E8A35C") };
                int n = Mathf.Max(3, Mathf.FloorToInt((cl - 0.2f) / 0.24f));
                for (int r = 0; r < 2; r++)
                    for (int i = 0; i < n; i++)
                    {
                        float x = cx - (cl - 0.2f) * 0.5f + (i + 0.5f) * (cl - 0.2f) / n;
                        kit.Solid(flav[(i + r * 3) % flav.Length], 0.35f).Box(P(x, fl + 0.925f, cz - 0.1f + r * 0.22f), new Vector3(0.2f, 0.05f, 0.19f), q, U0);
                    }
                glass.Box(P(cx, fl + 1.1f, cz + 0.16f), new Vector3(cl - 0.05f, 0.38f, 0.02f), q * Quaternion.Euler(-28f, 0f, 0f), U0);
                foreach (float s in new[] { -1f, 1f }) cFront.Box(P(cx + s * (cl * 0.5f - 0.02f), fl + 1.05f, cz + 0.05f), new Vector3(0.04f, 0.3f, 0.6f), q, U0);
                // a big cone on the wall behind
                var cone = kit.Solid(Hx("D9A55B"), 0.3f);
                Vector3 cb = P(cx, fl + 1.45f, -hd + 0.09f);
                cone.Cylinder(cb, 0.02f, 0.2f, 0.55f, 14, U0, true);
                kit.Solid(Hx("F2B8C6"), 0.4f).Sphere(cb + Vector3.up * 0.66f, new Vector3(0.22f, 0.2f, 0.22f), 12, 8, U0);
            }
            else
            {
                cFront.Box(P(cx, fl + 0.5f, cz), new Vector3(cl, 1.0f, 0.6f), q, U0);
                cTop.Box(P(cx, fl + 1.02f, cz + 0.02f), new Vector3(cl + 0.06f, 0.04f, 0.68f), q, U0);
                var groove = kit.Solid(Color.Lerp(e.counterFront, Color.black, 0.35f), 0.3f);
                for (float x = cx - cl * 0.5f + 0.45f; x < cx + cl * 0.5f - 0.2f; x += 0.45f)
                    groove.Box(P(x, fl + 0.5f, cz + 0.302f), new Vector3(0.025f, 0.88f, 0.01f), q, U0);
            }
            col.Box(P(cx, fl + 0.55f, cz), new Vector3(cl, 1.1f, 0.7f), q, Vector2.zero);
            float tillY = display ? 1.47f : e.counter == EatCounter.IceCream ? 0.93f : 1.04f;
            dark.Box(P(cx + cl * 0.5f - 0.3f, fl + tillY + 0.09f, cz - 0.08f), new Vector3(0.32f, 0.18f, 0.26f), q, U0);
            kit.Solid(new Color(0.3f, 0.75f, 0.9f), 0.6f, 0f, 1.2f).Box(P(cx + cl * 0.5f - 0.3f, fl + tillY + 0.24f, cz - 0.12f), new Vector3(0.22f, 0.13f, 0.02f), q, U0);

            // what stands against the back wall behind the staff, by kind
            float bz = -hd + 0.33f, boardX = cx, boardW = cl - 0.2f;
            bool shelves = false;
            switch (e.counter)
            {
                case EatCounter.PizzaOven:
                    steel.Box(P(cx, fl + 0.42f, bz), new Vector3(Mathf.Min(1.7f, cl - 0.2f), 0.84f, 0.55f), q, U0);
                    steel.Box(P(cx, fl + 1.2f, bz), new Vector3(Mathf.Min(1.8f, cl - 0.1f), 0.66f, 0.6f), q, U0);
                    kit.Solid(new Color(1f, 0.42f, 0.12f), 0.3f, 0f, 3f).Box(P(cx, fl + 1.12f, bz + 0.305f), new Vector3(Mathf.Min(1.4f, cl - 0.4f), 0.07f, 0.01f), q, U0);
                    steel.Box(P(cx, fl + 1.02f, bz + 0.44f), new Vector3(Mathf.Min(2f, cl), 0.03f, 0.28f), q, U0);
                    for (int k = 0; k < 7; k++)
                        kit.Solid(k % 3 == 0 ? Hx("0B5FA5") : Hx("F4F4F2"), 0.3f).Box(P(cx - cl * 0.5f + 0.3f, fl + 1.06f + k * 0.042f, cz - 0.05f), new Vector3(0.34f, 0.04f, 0.34f), q * Quaternion.Euler(0f, (k * 7) % 5 - 2f, 0f), U0);
                    break;
                case EatCounter.Grill:
                {
                    float gw = cl * 0.5f, gxp = cx - cl * 0.22f;
                    steel.Box(P(gxp, fl + 0.45f, bz), new Vector3(gw, 0.9f, 0.6f), q, U0);
                    dark.Box(P(gxp, fl + 0.915f, bz), new Vector3(gw - 0.1f, 0.03f, 0.5f), q, U0);
                    steel.Box(P(gxp, ceil - 0.45f, bz + 0.05f), new Vector3(gw + 0.1f, 0.5f, 0.66f), q, U0);
                    kit.Solid(new Color(1f, 0.35f, 0.1f), 0.3f, 0f, 2.5f).Box(P(gxp, ceil - 0.71f, bz + 0.05f), new Vector3(gw - 0.1f, 0.02f, 0.1f), q, U0);
                    var patty = kit.Solid(new Color(0.33f, 0.19f, 0.1f), 0.5f);
                    for (int k = 0; k < 4; k++) patty.Cylinder(P(gxp - gw * 0.3f + k * gw * 0.2f, fl + 0.93f, bz), 0.06f, 0.06f, 0.02f, 10, U0, true);
                    boardX = cx + cl * 0.27f;
                    boardW = cl * 0.42f;
                    break;
                }
                case EatCounter.Tandoor:
                {
                    float tx = cx - cl * 0.25f;
                    kit.Solid(new Color(0.58f, 0.34f, 0.22f), 0.15f).Cylinder(P(tx, fl, bz + 0.04f), 0.36f, 0.3f, 0.86f, 18, U0, true);
                    dark.Cylinder(P(tx, fl + 0.86f, bz + 0.04f), 0.15f, 0.15f, 0.01f, 14, U0, true);
                    kit.Solid(new Color(1f, 0.4f, 0.1f), 0.3f, 0f, 2f).Cylinder(P(tx, fl + 0.866f, bz + 0.04f), 0.08f, 0.08f, 0.005f, 12, U0, true);
                    var copper = kit.Solid(new Color(0.74f, 0.44f, 0.24f), 0.8f, 1f);
                    steel.Limb(P(cx + cl * 0.02f, fl + 1.85f, bz - 0.12f), P(cx + cl * 0.48f, fl + 1.85f, bz - 0.12f), 0.012f, 0.012f, 6, U0);
                    for (int k = 0; k < 4; k++)
                    {
                        float x = cx + cl * 0.1f + k * cl * 0.1f;
                        copper.Cylinder(P(x, fl + 1.45f, bz - 0.12f), 0.1f, 0.12f, 0.16f, 12, U0, false, true);
                        steel.Limb(P(x, fl + 1.61f, bz - 0.12f), P(x, fl + 1.85f, bz - 0.12f), 0.006f, 0.006f, 4, U0, false);
                    }
                    break;
                }
                case EatCounter.Coffee:
                {
                    float mx = cx + cl * 0.15f;
                    steel.Box(P(mx, fl + 1.25f, cz - 0.08f), new Vector3(0.62f, 0.42f, 0.42f), q, U0);
                    dark.Box(P(mx, fl + 1.48f, cz - 0.08f), new Vector3(0.64f, 0.04f, 0.44f), q, U0);
                    foreach (float gxo in new[] { -0.15f, 0.15f }) dark.Cylinder(P(mx + gxo, fl + 1.1f, cz + 0.14f), 0.035f, 0.035f, 0.08f, 10, U0, true, true);
                    var cup = kit.Solid(new Color(0.96f, 0.95f, 0.93f), 0.7f);
                    for (int k = 0; k < 6; k++) cup.Cylinder(P(mx - 0.25f + (k % 3) * 0.12f, fl + 1.5f + (k / 3) * 0.08f, cz - 0.1f + (k % 2) * 0.1f), 0.04f, 0.035f, 0.075f, 10, U0, true);
                    dark.Box(P(cx - cl * 0.25f, fl + 1.24f, cz - 0.1f), new Vector3(0.18f, 0.4f, 0.2f), q, U0);
                    shelves = true;
                    break;
                }
                default:
                    shelves = true;
                    break;
            }
            if (shelves)
            {
                var shelfW = kit.Tex("brown_planks_04", new Color(0.7f, 0.58f, 0.46f), 0.2f);
                Color[] jar = { Hx("C9732E"), Hx("E2C46B"), Hx("7A2E22"), Hx("D8D2C4"), Hx("4E6B3A"), Hx("8A5A3C") };
                foreach (float sy in new[] { 1.35f, 1.7f })
                {
                    EatBox(shelfW, P(cx, fl + sy, -hd + 0.15f), new Vector3(cl - 0.2f, 0.04f, 0.26f), q, 1.5f);
                    for (float x = cx - cl * 0.5f + 0.25f; x < cx + cl * 0.5f - 0.2f; x += 0.17f + (float)rnd.NextDouble() * 0.08f)
                        kit.Solid(jar[rnd.Next(jar.Length)], 0.6f).Cylinder(P(x, fl + sy + 0.02f, -hd + 0.15f), 0.045f, 0.045f, 0.12f + (float)rnd.NextDouble() * 0.14f, 10, U0, true);
                }
            }
            {   // the menu board: its name and the first dishes with their prices
                Vector3 mbc = P(boardX, fl + 2.25f, -hd + 0.035f);
                kit.Solid(new Color(0.06f, 0.06f, 0.06f), 0.25f).Box(mbc, new Vector3(boardW, 0.62f, 0.03f), q, U0);
                frame.Box(mbc - Fv * 0.006f, new Vector3(boardW + 0.06f, 0.68f, 0.02f), q, U0);
                var lines = new List<string> { "MENU" };
                foreach (var id in e.menu)
                {
                    if (lines.Count >= 4) break;
                    var it = ShopCatalog.Get(id);
                    if (it != null) lines.Add((it.key + "  " + it.price).ToUpperInvariant());
                }
                for (int k = 0; k < lines.Count; k++)
                    Glyph3D.Write(kit.atlas, lines[k], k == 0 ? e.face : Glyph3D.Face.Block, mbc + Fv * 0.02f + Vector3.up * (0.2f - k * 0.14f), Fv,
                                  k == 0 ? 0.09f : 0.055f, 0.008f, boardW - 0.15f, Atlas.SolidUV(k == 0 ? Pal.Gold : Pal.ShirtWhite), Atlas.SolidUV(Pal.IronBlack));
            }
            {   // the kitchen doorway with a half curtain
                dark.Box(P(kx, fl + 1.05f, -hd + 0.02f), new Vector3(0.85f, 2.1f, 0.02f), q, U0);
                frame.Box(P(kx, fl + 2.13f, -hd + 0.04f), new Vector3(1.0f, 0.07f, 0.05f), q, U0);
                foreach (float s in new[] { -1f, 1f }) frame.Box(P(kx + s * 0.46f, fl + 1.05f, -hd + 0.04f), new Vector3(0.07f, 2.1f, 0.05f), q, U0);
                kit.Solid(e.awning ? e.awningCol : Color.Lerp(e.counterFront, Color.white, 0.3f), 0.2f).Box(P(kx, fl + 1.85f, -hd + 0.05f), new Vector3(0.8f, 0.45f, 0.01f), q, U0);
            }
            var kitchen = new GameObject("Kitchen").transform;   // the waiter comes from the counter's end (never through it)
            kitchen.SetParent(root, true);
            kitchen.position = P(kx, fl + 0.05f, cz + 0.6f);

            // ---- the seats: a booth along the left wall, a ledge with stools along the glass, tables of two in the room;
            // the aisle from the door to the counter stays clear
            var rest = root.gameObject.AddComponent<Restaurant>();
            {   // a rolling shutter over the glass front, down at night (owner, 3 Dec 2026 night: "11 pm se 11:30 pm tk dukaain
                // bnd sab"; ShopShutter reads the restaurant's hours at its root, as Restaurant.IsShut does)
                var sgo = new GameObject("Shutter " + e.name);
                sgo.transform.SetParent(root, true);
                sgo.transform.SetPositionAndRotation(P(0f, 0f, fz + 0.06f), q);
                var sh = sgo.AddComponent<ShopShutter>();
                sh.width = W - 2f * pier + 0.04f;
                sh.height = 2.55f;
                sh.depthInside = D;
                sh.material = WorldBuilder.ShutterMaterial();
                sh.hoursFrom = root;
            }
            rest.title = e.name;
            rest.menu = e.menu;
            rest.kitchen = kitchen;
            var seats = new List<RestaurantSeat>();
            void Seat(Vector3 pos, Vector3 face, Vector3 tableTop)
            {
                if (seats.Count >= 14) return;
                var sgo = new GameObject("Seat " + (seats.Count + 1));
                sgo.transform.SetParent(root, true);
                sgo.transform.SetPositionAndRotation(pos + Vector3.up * 0.05f, Quaternion.LookRotation(face));
                var seat = sgo.AddComponent<RestaurantSeat>();
                seat.restaurant = rest;
                seat.index = seats.Count;
                seat.radius = 1.0f;
                var tt = new GameObject("Table").transform;
                tt.SetParent(sgo.transform, true);
                tt.position = tableTop;
                seat.table = tt;
                seats.Add(seat);
            }
            float zMin = cz + 1.2f, zMax = hd - 0.35f;
            float aisle0 = doorX - doorW * 0.5f - 0.4f, aisle1 = doorX + doorW * 0.5f + 0.4f;
            float ceilW = P(0f, ceil, 0f).y;
            var tableChair = e.chair == EatChair.Stool ? EatChair.Plastic : e.chair;
            int tables = 0;
            float leftZMax = zMax;
            if (e.window && aisle0 - (-hw) > 1.4f)
            {
                float lx0 = -hw + 0.15f, lx1 = aisle0 - 0.1f, lz = hd - 0.2f;
                var ledge = kit.Tex("brown_planks_04", Color.Lerp(e.tableCol, Color.white, 0.5f), 0.3f);
                EatBox(ledge, P((lx0 + lx1) * 0.5f, fl + 1.02f, lz), new Vector3(lx1 - lx0, 0.04f, 0.34f), q, 1.5f);
                for (float x = lx0 + 0.2f; x < lx1; x += 1.2f) dark.Box(P(x, fl + 0.9f, lz + 0.05f), new Vector3(0.03f, 0.2f, 0.22f), q, U0);
                col.Box(P((lx0 + lx1) * 0.5f, fl + 0.55f, lz + 0.02f), new Vector3(lx1 - lx0, 1.1f, 0.3f), q, Vector2.zero);
                for (float x = lx0 + 0.35f; x < lx1 - 0.25f; x += 0.62f)
                {
                    Vector3 sp = P(x, fl, lz - 0.55f);
                    EatChairMesh(kit, e, EatChair.Stool, sp, Fv);
                    Seat(sp + Vector3.up * 0.29f, Fv, P(x, fl + 1.05f, lz));
                }
                leftZMax = hd - 1.2f;
            }
            float colX = -hw;
            if (e.booth)
            {
                float z0 = zMin - 0.1f, z1 = leftZMax + 0.2f;
                EatBooth(kit, e, P, q, -hw, fl, z0, z1, col);
                for (float z = zMin + 0.45f; z <= leftZMax - 0.4f && tables < 10; z += 1.5f, tables++)
                {
                    Vector3 tc = P(-hw + 0.98f, fl, z), top = tc + Vector3.up * 0.76f;
                    EatTable(kit, e, tc, q, 0.7f, 0.7f, col);
                    Seat(P(-hw + 0.32f, fl, z), Rv, top);
                    Vector3 cp = P(-hw + 1.68f, fl, z);
                    EatChairMesh(kit, e, tableChair, cp, -Rv);
                    Seat(cp, -Rv, top);
                    EatPendant(kit, e, P(-hw + 0.98f, ceil - 0.7f, z), ceilW);
                }
                colX = -hw + 2.0f;
            }
            var columns = new List<float>();
            for (float x = colX + 1.2f; x + 0.88f <= aisle0; x += 1.95f) columns.Add(x);   // (0.88: the chair's back)
            if (hw - aisle1 >= 1.95f) columns.Add(hw - 1.2f);
            foreach (float x in columns)
                for (float z = zMin + 0.45f; z <= (x < aisle0 ? leftZMax : zMax) - 0.4f && tables < 10; z += 1.5f, tables++)
                {
                    Vector3 tc = P(x, fl, z), top = tc + Vector3.up * 0.76f;
                    EatTable(kit, e, tc, q, 0.72f, 0.72f, col);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Vector3 cp = P(x + s * 0.62f, fl, z);
                        EatChairMesh(kit, e, tableChair, cp, -Rv * s);
                        Seat(cp, -Rv * s, top);
                    }
                    EatPendant(kit, e, P(x, ceil - 0.7f, z), ceilW);
                }
            EatPendant(kit, e, P(cx, ceil - 0.55f, cz), ceilW);
            if (cl > 2.4f) EatPendant(kit, e, P(cx - cl * 0.3f, ceil - 0.55f, cz), ceilW);

            // ---- pictures, plants, fans, neon, fairy lights, creepers
            for (int i = 0; i < 4; i++)
            {
                float z = Mathf.Lerp(zMin, zMax, (i + 0.5f) / 4f);
                float pw = 0.5f + (float)rnd.NextDouble() * 0.3f, ph = 0.4f + (float)rnd.NextDouble() * 0.2f;
                EatPicture(kit, P(hw - 0.035f, fl + 1.75f, z), Quaternion.LookRotation(-Rv), pw, ph, e.art[i % e.art.Length], e.art[(i + 1) % e.art.Length]);
                if (i % 2 == 0) EatPicture(kit, P(-hw + 0.035f, fl + (e.booth ? 1.9f : 1.75f), z + 0.5f), Quaternion.LookRotation(Rv), ph + 0.1f, pw, e.art[(i + 2) % e.art.Length], e.art[i % e.art.Length]);
            }
            if (e.plants)
            {
                if (!e.window) EatPlant(kit, P(-hw + 0.38f, fl, hd - 0.38f), 1f, rnd);
                EatPlant(kit, P(cx - cl * 0.5f + 0.18f, fl + (display ? 1.47f : e.counter == EatCounter.IceCream ? 0.93f : 1.04f), cz - 0.05f), 0.4f, rnd);
            }
            if (e.fans)
                for (int i = 0; i < 2; i++)
                {
                    Vector3 hub = P(0.4f, ceil - 0.32f, Mathf.Lerp(zMin, zMax, (i + 0.5f) / 2f));
                    var fan = kit.Solid(new Color(0.22f, 0.17f, 0.12f), 0.4f);
                    steel.Limb(hub + Vector3.up * 0.32f, hub, 0.015f, 0.015f, 6, U0, false);
                    fan.Cylinder(hub - Vector3.up * 0.06f, 0.09f, 0.08f, 0.1f, 12, U0, true, true);
                    for (int b = 0; b < 3; b++)
                    {
                        var bq = Quaternion.Euler(0f, b * 120f + 15f, 0f);
                        fan.Box(hub + bq * Vector3.forward * 0.42f - Vector3.up * 0.03f, new Vector3(0.12f, 0.012f, 0.6f), bq, U0);
                    }
                }
            if (e.neon.a > 0f)
            {
                float ny = ceil - 0.2f;
                WorldBuilder.Led(P(-hw + 0.1f, ny, -hd + 0.1f), P(-hw + 0.1f, ny, hd - 0.1f), e.neon, 0.09f, 0.045f, 2.6f);
                WorldBuilder.Led(P(hw - 0.1f, ny, -hd + 0.1f), P(hw - 0.1f, ny, hd - 0.1f), e.neon, 0.09f, 0.045f, 2.6f);
                WorldBuilder.Led(P(-hw + 0.1f, ny, -hd + 0.1f), P(hw - 0.1f, ny, -hd + 0.1f), e.neon, 0.09f, 0.045f, 2.6f);
                // the name in lights on the right-hand wall
                Glyph3D.Write(kit.atlas, e.sign, e.face, P(hw - 0.03f, fl + 2.2f, (zMin + zMax) * 0.5f), -Rv, 0.26f, 0.03f, zMax - zMin - 0.4f,
                              Atlas.SolidUV(e.ink), Atlas.SolidUV(Pal.IronBlack));
                WorldBuilder.Led(P(hw - 0.06f, fl + 1.95f, zMin + 0.3f), P(hw - 0.06f, fl + 1.95f, zMax - 0.3f), e.neon, 0.08f, 0.04f, 2.4f);
            }
            if (e.fairy)
            {
                for (float z = -hd + 0.6f; z < hd - 0.3f; z += 1.2f)
                    WorldBuilder.Led(P(-hw + 0.15f, ceil - 0.2f, z + 0.09f), P(hw - 0.15f, ceil - 0.2f, z + 0.09f), WorldBuilder.LedWarm, 0.14f, 0.03f, 2f);
            }
            if (e.jungle)
            {
                var vine = kit.Solid(new Color(0.14f, 0.3f, 0.12f), 0.3f);
                var leaf = kit.Solid(new Color(0.2f, 0.4f, 0.15f), 0.35f);
                for (int k = 0; k < 16; k++)
                {
                    float x = Mathf.Lerp(-hw + 0.3f, hw - 0.3f, (float)rnd.NextDouble()), z = Mathf.Lerp(-hd + 0.4f, hd - 0.4f, (float)rnd.NextDouble());
                    float len = 0.35f + (float)rnd.NextDouble() * 0.6f;
                    Vector3 a = P(x, ceil - 0.02f, z), b = P(x + 0.05f, ceil - len, z + 0.04f);
                    vine.Limb(a, b, 0.012f, 0.008f, 4, U0, false);
                    for (int t = 1; t <= 4; t++)
                        leaf.Sphere(Vector3.Lerp(a, b, t / 4f) + Rv * ((t & 1) == 0 ? 0.035f : -0.035f), new Vector3(0.06f, 0.035f, 0.05f), 6, 3, U0);
                }
                EatPlant(kit, P(hw - 0.4f, fl, -hd + 0.4f + 1.1f), 1.3f, rnd);
                if (!e.window) EatPlant(kit, P(-hw + 0.4f, fl, 0f), 1.2f, rnd);
            }

            // ---- the name board outside, a warm strip under it, the awning, fairy lights on the front
            {
                bool two = !string.IsNullOrEmpty(e.line2);
                float bh = two ? 0.95f : 0.8f, by = 2.62f + bh * 0.5f, bw = W - 0.2f, bf = fz + 0.16f;
                kit.Solid(e.frame, 0.4f, 0.3f).Box(P(0f, by, fz + 0.06f), new Vector3(bw + 0.08f, bh + 0.08f, 0.1f), q, U0);
                kit.Solid(e.board, 0.35f).Box(P(0f, by, fz + 0.1f), new Vector3(bw, bh, 0.12f), q, U0);
                Glyph3D.Write(kit.atlas, e.sign, e.face, P(0f, two ? by + 0.13f : by, bf), Fv, two ? 0.34f : 0.42f, 0.045f, bw - 0.6f,
                              Atlas.SolidUV(e.ink), Atlas.SolidUV(Pal.IronBlack));
                if (two)
                    Glyph3D.Write(kit.atlas, e.line2, Glyph3D.Face.Block, P(0f, by - 0.3f, bf), Fv, 0.11f, 0.02f, bw - 0.8f,
                                  Atlas.SolidUV(e.ink2), Atlas.SolidUV(Pal.IronBlack));
                WorldBuilder.Led(P(-bw * 0.5f + 0.15f, by - bh * 0.5f - 0.04f, fz + 0.2f), P(bw * 0.5f - 0.15f, by - bh * 0.5f - 0.04f, fz + 0.2f), WorldBuilder.LedWarm, 0.1f, 0.035f, 2f);
                if (e.fairy) WorldBuilder.Led(P(-bw * 0.5f, by + bh * 0.5f + 0.08f, fz + 0.15f), P(bw * 0.5f, by + bh * 0.5f + 0.08f, fz + 0.15f), WorldBuilder.LedWarm, 0.12f, 0.035f, 2.2f);
                WorldBuilder.Accent(P(0f, 2.2f, fz + 1.8f), Color.Lerp(e.lamp, Color.white, 0.2f), 7.5f, 3.5f);
            }
            if (e.awning)
            {
                var a1 = kit.Solid(e.awningCol, 0.15f);
                var a2 = kit.Solid(new Color(0.96f, 0.95f, 0.92f), 0.15f);
                var aq = q * Quaternion.Euler(22f, 0f, 0f);
                int ns = Mathf.Max(4, Mathf.RoundToInt((gx1 - gx0) / 0.32f));
                float sw = (gx1 - gx0) / ns;
                for (int i = 0; i < ns; i++)
                {
                    float x = gx0 + (i + 0.5f) * sw;
                    var am = i % 2 == 0 ? a1 : a2;
                    am.Box(P(x, 2.33f, fz + 0.46f), new Vector3(sw, 0.025f, 1.0f), aq, U0);
                    am.Box(P(x, 2.04f, fz + 0.92f), new Vector3(sw, 0.2f, 0.015f), q, U0);
                }
            }

            // ---- its own lights (on only near by), the room's ambient while inside, a roof the rain stops on
            var lamps = new List<Light>();
            void Lamp(Vector3 at, Color c, float range, float intensity)
            {
                var lg = new GameObject("Eatery light").AddComponent<Light>();
                lg.transform.SetParent(root, true);
                lg.transform.position = at;
                lg.type = LightType.Point;
                lg.color = c;
                lg.range = range;
                lg.intensity = intensity;
                lg.shadows = LightShadows.None;
                lamps.Add(lg);
            }
            int nl = Mathf.Clamp(Mathf.RoundToInt((zMax - zMin + 1f) / 3f), 1, 3);
            for (int i = 0; i < nl; i++) Lamp(P(0f, ceil - 0.45f, Mathf.Lerp(zMin, zMax, (i + 0.5f) / nl)), e.lamp, Mathf.Max(5f, hw * 1.8f), 4.5f);
            Lamp(P(cx, ceil - 0.4f, cz), Color.Lerp(e.lamp, Color.white, 0.35f), 4.5f, 3.5f);
            var zone = new GameObject("Inside " + e.name).AddComponent<InteriorZone>();
            zone.transform.SetParent(root, true);
            zone.transform.SetPositionAndRotation(P(0f, 0f, 0f), q);
            zone.size = new Vector3(2f * hw, GH, 2f * hd);
            zone.lights = lamps.ToArray();
            zone.wakeDistance = 45f;
            var rainRoof = new GameObject("Rain roof (" + e.name + ")") { layer = VehicleFactory.VehicleLayer };
            rainRoof.transform.SetParent(root, true);
            rainRoof.transform.SetPositionAndRotation(P(0f, GH + 0.15f, 0f), q);
            rainRoof.AddComponent<BoxCollider>().size = new Vector3(W, 0.3f, D);

            rest.seats = seats.ToArray();
            ctx.Zone(e.name, P(0f, 0f, 0f), Mathf.Max(W, D) * 0.5f + 6f);
            kit.Emit(ctx, meshes, "Eatery " + e.name);
            Debug.Log($"[Nainital] eatery {e.name}: built, room {2f * hw:F1} x {2f * hd:F1} m, {tables} tables, {seats.Count} seats, {lamps.Count} lights, door at x {doorX:F1}, counter {cl:F1} m");
        }

        // ------------------------------------------------------------------ furniture
        static void EatChairMesh(EatKit kit, Eatery e, EatChair kind, Vector3 at, Vector3 face)
        {
            var fq = Quaternion.LookRotation(face);
            Vector3 L(float x, float y, float z) => at + fq * new Vector3(x, y, z);
            var sides = new[] { -1f, 1f };
            switch (kind)
            {
                case EatChair.Plastic:
                {
                    var shell = kit.Solid(e.chairCol, 0.55f);
                    var leg = kit.Solid(new Color(0.75f, 0.76f, 0.78f), 0.75f, 0.9f);
                    foreach (float sx in sides) foreach (float sz in sides)
                        leg.Limb(L(sx * 0.19f, 0f, sz * 0.19f), L(sx * 0.17f, 0.43f, sz * 0.17f), 0.012f, 0.012f, 5, U0, false);
                    shell.Box(L(0f, 0.45f, 0.01f), new Vector3(0.44f, 0.04f, 0.42f), fq, U0);
                    shell.Box(L(0f, 0.7f, -0.21f), new Vector3(0.44f, 0.42f, 0.035f), fq * Quaternion.Euler(-8f, 0f, 0f), U0);
                    break;
                }
                case EatChair.Stool:
                {
                    var leg = kit.Solid(new Color(0.06f, 0.06f, 0.06f), 0.4f, 0.6f);
                    foreach (float sx in sides) foreach (float sz in sides)
                        leg.Limb(L(sx * 0.17f, 0f, sz * 0.17f), L(sx * 0.11f, 0.74f, sz * 0.11f), 0.014f, 0.012f, 5, U0, false);
                    var ring = new[] { L(-0.15f, 0.28f, -0.15f), L(0.15f, 0.28f, -0.15f), L(0.15f, 0.28f, 0.15f), L(-0.15f, 0.28f, 0.15f) };
                    for (int i = 0; i < 4; i++) leg.Limb(ring[i], ring[(i + 1) % 4], 0.01f, 0.01f, 4, U0, false);
                    kit.Solid(e.chairCol, 0.45f).Cylinder(L(0f, 0.74f, 0f), 0.18f, 0.18f, 0.05f, 16, U0, true, true);
                    break;
                }
                case EatChair.Dining:
                {
                    var wood = kit.Solid(e.chairCol, 0.3f);
                    var cush = kit.Solid(e.upholstery, 0.2f);
                    foreach (float sx in sides) foreach (float sz in sides)
                        wood.Box(L(sx * 0.18f, 0.22f, sz * 0.18f), new Vector3(0.04f, 0.44f, 0.04f), fq, U0);
                    cush.Box(L(0f, 0.475f, 0f), new Vector3(0.44f, 0.07f, 0.44f), fq, U0);
                    foreach (float sx in sides) wood.Box(L(sx * 0.19f, 0.72f, -0.2f), new Vector3(0.04f, 0.56f, 0.04f), fq, U0);
                    cush.Box(L(0f, 0.75f, -0.205f), new Vector3(0.34f, 0.36f, 0.04f), fq, U0);
                    wood.Box(L(0f, 0.98f, -0.2f), new Vector3(0.42f, 0.05f, 0.05f), fq, U0);
                    break;
                }
                case EatChair.Metal:
                {
                    var m = kit.Solid(e.chairCol, 0.5f, 0.6f);
                    foreach (float sx in sides) foreach (float sz in sides)
                        m.Limb(L(sx * 0.17f, 0f, sz * 0.17f), L(sx * 0.15f, 0.44f, sz * 0.15f), 0.01f, 0.01f, 4, U0, false);
                    m.Cylinder(L(0f, 0.43f, 0f), 0.19f, 0.19f, 0.025f, 14, U0, true, true);
                    m.Limb(L(-0.15f, 0.45f, -0.17f), L(-0.16f, 0.8f, -0.19f), 0.01f, 0.01f, 4, U0, false);
                    m.Limb(L(0.15f, 0.45f, -0.17f), L(0.16f, 0.8f, -0.19f), 0.01f, 0.01f, 4, U0, false);
                    m.Limb(L(-0.16f, 0.8f, -0.19f), L(0.16f, 0.8f, -0.19f), 0.012f, 0.012f, 4, U0, true);
                    m.Limb(L(-0.08f, 0.47f, -0.18f), L(-0.03f, 0.76f, -0.19f), 0.007f, 0.007f, 4, U0, false);
                    m.Limb(L(0.08f, 0.47f, -0.18f), L(0.03f, 0.76f, -0.19f), 0.007f, 0.007f, 4, U0, false);
                    break;
                }
                default:   // bentwood
                {
                    var wood = kit.Solid(e.chairCol, 0.35f);
                    foreach (float sx in sides) foreach (float sz in sides)
                        wood.Limb(L(sx * 0.19f, 0f, sz * 0.19f), L(sx * 0.17f, 0.45f, sz * 0.17f), 0.018f, 0.016f, 5, U0, false);
                    wood.Cylinder(L(0f, 0.44f, 0f), 0.21f, 0.21f, 0.035f, 14, U0, true, true);
                    foreach (float sx in sides) wood.Limb(L(sx * 0.16f, 0.46f, -0.17f), L(sx * 0.15f, 0.9f, -0.22f), 0.016f, 0.014f, 5, U0, false);
                    wood.Limb(L(-0.15f, 0.88f, -0.22f), L(0.15f, 0.88f, -0.22f), 0.022f, 0.022f, 6, U0, true);
                    wood.Limb(L(-0.155f, 0.68f, -0.2f), L(0.155f, 0.68f, -0.2f), 0.012f, 0.012f, 5, U0, true);
                    var ring = new[] { L(-0.18f, 0.2f, -0.18f), L(0.18f, 0.2f, -0.18f), L(0.18f, 0.2f, 0.18f), L(-0.18f, 0.2f, 0.18f) };
                    for (int i = 0; i < 4; i++) wood.Limb(ring[i], ring[(i + 1) % 4], 0.009f, 0.009f, 4, U0, false);
                    break;
                }
            }
        }

        static void EatTable(EatKit kit, Eatery e, Vector3 at, Quaternion q, float sx, float sz, MeshBuilder col)
        {
            Vector3 L(float x, float y, float z) => at + q * new Vector3(x, y, z);
            var top = e.woodTop ? kit.Tex("brown_planks_04", Color.Lerp(e.tableCol, Color.white, 0.55f), 0.3f) : kit.Solid(e.tableCol, e.cloth ? 0.1f : 0.7f);
            EatBox(top, L(0f, 0.735f, 0f), new Vector3(sx, 0.04f, sz), q, 1f);
            if (e.cloth)
            {
                var cl = kit.Solid(e.tableCol, 0.1f);
                foreach (float s in new[] { -1f, 1f })
                {
                    cl.Box(L(0f, 0.6f, s * (sz * 0.5f + 0.006f)), new Vector3(sx + 0.012f, 0.27f, 0.01f), q, U0);
                    cl.Box(L(s * (sx * 0.5f + 0.006f), 0.6f, 0f), new Vector3(0.01f, 0.27f, sz), q, U0);
                }
            }
            var iron = kit.Solid(new Color(0.07f, 0.07f, 0.07f), 0.45f, 0.6f);
            iron.Cylinder(L(0f, 0f, 0f), 0.25f, 0.22f, 0.03f, 16, U0, true);
            iron.Cylinder(L(0f, 0.03f, 0f), 0.035f, 0.035f, 0.68f, 8, U0, false);
            iron.Box(L(0f, 0.7f, 0f), new Vector3(sx * 0.5f, 0.03f, sz * 0.5f), q, U0);
            col.Box(L(0f, 0.38f, 0f), new Vector3(sx, 0.76f, sz), q, Vector2.zero);
            kit.Solid(new Color(0.95f, 0.95f, 0.94f), 0.6f).Cylinder(L(-0.08f, 0.755f, -0.04f), 0.018f, 0.016f, 0.065f, 8, U0, true);
            kit.Solid(new Color(0.12f, 0.1f, 0.08f), 0.6f).Cylinder(L(-0.03f, 0.755f, -0.04f), 0.018f, 0.016f, 0.065f, 8, U0, true);
            kit.Solid(new Color(0.75f, 0.76f, 0.78f), 0.8f, 1f).Box(L(0.08f, 0.795f, -0.03f), new Vector3(0.1f, 0.08f, 0.04f), q, U0);
        }

        /// <summary>A banquette along the wall at x = wallX (local), from z0 to z1: a base, a seat cushion, a tufted back,
        /// a wooden capping.</summary>
        static void EatBooth(EatKit kit, Eatery e, System.Func<float, float, float, Vector3> P, Quaternion q, float wallX, float fl, float z0, float z1, MeshBuilder col)
        {
            float len = z1 - z0, zc = (z0 + z1) * 0.5f;
            var cushion = kit.Solid(e.upholstery, 0.35f);
            var tuft = kit.Solid(Color.Lerp(e.upholstery, Color.black, 0.35f), 0.3f);
            var wood = kit.Solid(e.chairCol, 0.35f);
            wood.Box(P(wallX + 0.3f, fl + 0.2f, zc), new Vector3(0.6f, 0.4f, len), q, U0);
            cushion.Box(P(wallX + 0.32f, fl + 0.45f, zc), new Vector3(0.56f, 0.1f, len - 0.04f), q, U0);
            cushion.Box(P(wallX + 0.08f, fl + 0.85f, zc), new Vector3(0.14f, 0.72f, len - 0.04f), q, U0);
            wood.Box(P(wallX + 0.08f, fl + 1.24f, zc), new Vector3(0.18f, 0.06f, len), q, U0);
            for (float z = z0 + 0.3f; z < z1 - 0.2f; z += 0.45f) tuft.Box(P(wallX + 0.155f, fl + 0.85f, z), new Vector3(0.01f, 0.62f, 0.02f), q, U0);
            col.Box(P(wallX + 0.3f, fl + 0.3f, zc), new Vector3(0.6f, 0.6f, len), q, Vector2.zero);
        }

        /// <summary>A pendant lamp: a cord from the ceiling, the shade of its kind, a glowing bulb (and a halo at night).</summary>
        static void EatPendant(EatKit kit, Eatery e, Vector3 bulb, float ceilY)
        {
            var cord = kit.Solid(new Color(0.05f, 0.05f, 0.05f), 0.3f);
            cord.Limb(new Vector3(bulb.x, ceilY, bulb.z), bulb + Vector3.up * 0.16f, 0.006f, 0.006f, 4, U0, false);
            cord.Cylinder(new Vector3(bulb.x, ceilY - 0.03f, bulb.z), 0.05f, 0.05f, 0.03f, 10, U0, true, true);
            var glow = kit.Solid(e.lamp, 0.5f, 0f, 3f);
            switch (e.lampKind)
            {
                case 1:   // a glass globe with the filament
                    kit.Glass().Sphere(bulb, Vector3.one * 0.13f, 12, 8, U0);
                    glow.Sphere(bulb, Vector3.one * 0.035f, 8, 5, U0);
                    break;
                case 2:   // a lantern
                {
                    var lf = kit.Solid(e.shade, 0.5f, 0.7f);
                    lf.Box(bulb + Vector3.up * 0.16f, new Vector3(0.24f, 0.03f, 0.24f), Quaternion.identity, U0);
                    lf.Box(bulb - Vector3.up * 0.14f, new Vector3(0.2f, 0.03f, 0.2f), Quaternion.identity, U0);
                    foreach (float sx in new[] { -1f, 1f })
                        foreach (float sz in new[] { -1f, 1f })
                            lf.Box(bulb + new Vector3(sx * 0.1f, 0.01f, sz * 0.1f), new Vector3(0.02f, 0.3f, 0.02f), Quaternion.identity, U0);
                    kit.Solid(e.lamp, 0.3f, 0f, 1.6f).Box(bulb, new Vector3(0.16f, 0.24f, 0.16f), Quaternion.identity, U0);
                    break;
                }
                case 3:   // a cone
                    kit.Solid(e.shade, 0.45f, 0.3f).Cylinder(bulb - Vector3.up * 0.05f, 0.15f, 0.04f, 0.22f, 14, U0, true);
                    glow.Sphere(bulb - Vector3.up * 0.04f, Vector3.one * 0.045f, 8, 5, U0);
                    break;
                default:  // a metal dome
                    kit.Solid(e.shade, 0.5f, 0.6f).Cylinder(bulb - Vector3.up * 0.06f, 0.22f, 0.06f, 0.2f, 16, U0, true);
                    glow.Sphere(bulb - Vector3.up * 0.05f, Vector3.one * 0.05f, 8, 5, U0);
                    break;
            }
            WorldBuilder.Bulb(bulb - Vector3.up * 0.05f, e.lamp, 0.12f, 1.6f);
        }

        static void EatPicture(EatKit kit, Vector3 at, Quaternion rot, float w, float h, Color c1, Color c2)
        {
            Vector3 f = rot * Vector3.forward;
            float iw = w - 0.14f, ih = h - 0.14f;
            kit.Solid(new Color(0.08f, 0.07f, 0.06f), 0.4f).Box(at, new Vector3(w, h, 0.03f), rot, U0);
            kit.Solid(new Color(0.93f, 0.91f, 0.86f), 0.15f).Box(at + f * 0.012f, new Vector3(w - 0.05f, h - 0.05f, 0.012f), rot, U0);
            kit.Solid(c1, 0.2f).Box(at + f * 0.02f + Vector3.up * (ih * 0.2f), new Vector3(iw, ih * 0.6f, 0.01f), rot, U0);
            kit.Solid(c2, 0.2f).Box(at + f * 0.02f - Vector3.up * (ih * 0.3f), new Vector3(iw, ih * 0.4f, 0.01f), rot, U0);
        }

        static void EatPlant(EatKit kit, Vector3 at, float scale, System.Random rnd)
        {
            kit.Solid(new Color(0.55f, 0.3f, 0.2f), 0.2f).Cylinder(at, 0.16f * scale, 0.2f * scale, 0.38f * scale, 12, U0, true);
            kit.Solid(new Color(0.12f, 0.09f, 0.07f), 0.1f).Cylinder(at + Vector3.up * 0.36f * scale, 0.18f * scale, 0.18f * scale, 0.02f, 12, U0, true);
            var leaf = kit.Solid(new Color(0.16f, 0.36f, 0.14f), 0.35f);
            var leaf2 = kit.Solid(new Color(0.24f, 0.46f, 0.18f), 0.35f);
            for (int k = 0; k < 7; k++)
            {
                float a = k * 2.4f, r = (0.08f + (float)rnd.NextDouble() * 0.12f) * scale;
                Vector3 p = at + new Vector3(Mathf.Cos(a) * r, (0.55f + k * 0.09f) * scale, Mathf.Sin(a) * r);
                (k % 2 == 0 ? leaf : leaf2).Sphere(p, new Vector3(0.18f, 0.14f, 0.18f) * scale * (1.1f - k * 0.06f), 8, 5, U0);
            }
        }

        /// <summary>A box whose six faces carry a texture repeating every `rep` metres.</summary>
        static void EatBox(MeshBuilder mb, Vector3 c, Vector3 s, Quaternion q, float rep)
        {
            Vector3 h = s * 0.5f, X = q * Vector3.right * h.x, Y = q * Vector3.up * h.y, Z = q * Vector3.forward * h.z;
            Rect R(float a, float b) => new Rect(0f, 0f, a / rep, b / rep);
            mb.Quad(c + Z - X - Y, c + Z + X - Y, c + Z + X + Y, c + Z - X + Y, R(s.x, s.y), Z);
            mb.Quad(c - Z + X - Y, c - Z - X - Y, c - Z - X + Y, c - Z + X + Y, R(s.x, s.y), -Z);
            mb.Quad(c + X + Z - Y, c + X - Z - Y, c + X - Z + Y, c + X + Z + Y, R(s.z, s.y), X);
            mb.Quad(c - X - Z - Y, c - X + Z - Y, c - X + Z + Y, c - X - Z + Y, R(s.z, s.y), -X);
            mb.Quad(c + Y - X - Z, c + Y + X - Z, c + Y + X + Z, c + Y - X + Z, R(s.x, s.z), Y);
            mb.Quad(c - Y - X + Z, c - Y + X + Z, c - Y + X - Z, c - Y - X - Z, R(s.x, s.z), -Y);
        }

        // ------------------------------------------------------------------ materials
        /// <summary>One eatery's meshes, one per material (scans, plain colours, glass, tiles) plus its lettering on the atlas.</summary>
        sealed class EatKit
        {
            readonly Dictionary<string, MeshBuilder> mbs = new Dictionary<string, MeshBuilder>();
            readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
            public readonly MeshBuilder atlas = new MeshBuilder();

            MeshBuilder Get(string key, System.Func<Material> make)
            {
                if (!mbs.TryGetValue(key, out var mb))
                {
                    mbs[key] = mb = new MeshBuilder();
                    mats[key] = make();
                }
                return mb;
            }

            public MeshBuilder Tex(string tex, Color tint, float smooth)
            {
                string hex = ColorUtility.ToHtmlStringRGB(tint);
                return Get("T_" + tex + "_" + hex, () => WorldBuilder.PhotoMaterial(tex, "M_Eat_" + tex + "_" + hex, tint, smooth));
            }

            public MeshBuilder Solid(Color c, float smooth = 0.3f, float metal = 0f, float glow = 0f) =>
                Get(EatSolidKey(c, smooth, metal, glow), () => EatSolid(c, smooth, metal, glow));

            public MeshBuilder Glass() => Get("Glass", EatGlass);

            public MeshBuilder Paint(Color c) => Get("Paint_" + ColorUtility.ToHtmlStringRGB(c), () => EatPaint(c));

            public MeshBuilder Tiles(int kind, Color a, Color b) =>
                Get("Tiles" + kind + "_" + ColorUtility.ToHtmlStringRGB(a) + "_" + ColorUtility.ToHtmlStringRGB(b), () => EatTileMaterial(kind, a, b));

            public void Emit(WorldCtx ctx, Transform parent, string name)
            {
                foreach (var kv in mbs)
                {
                    if (kv.Value.VertexCount == 0) continue;
                    var m = mats[kv.Key];
                    ctx.MeshObject(name + " " + kv.Key, parent, kv.Value, m ? m : ctx.mats.atlas, null, kv.Key != "Glass");
                }
                if (atlas.VertexCount > 0) ctx.MeshObject(name + " lettering", parent, atlas, ctx.mats.atlas, null, true);
            }
        }

        static readonly Dictionary<string, Material> eatMats = new Dictionary<string, Material>();

        static string EatSolidKey(Color c, float smooth, float metal, float glow) =>
            "M_EatS_" + ColorUtility.ToHtmlStringRGB(c) + "_" + Mathf.RoundToInt(smooth * 20f) + "_" + Mathf.RoundToInt(metal * 10f) + "_" + Mathf.RoundToInt(glow * 10f);

        static Material EatSolid(Color c, float smooth, float metal, float glow)
        {
            string key = EatSolidKey(c, smooth, metal, glow);
            if (eatMats.TryGetValue(key, out var m) && m) return m;
            string path = "Assets/Nainital/Generated/" + key + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            c.a = 1f;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (glow > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * glow);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(m);
            return eatMats[key] = m;
        }

        /// <summary>A painted wall: the colour, a little sheen, the plaster scan's normal map for its relief.</summary>
        static Material EatPaint(Color c)
        {
            string key = "M_EatPaint_" + ColorUtility.ToHtmlStringRGB(c);
            if (eatMats.TryGetValue(key, out var m) && m) return m;
            string path = "Assets/Nainital/Generated/" + key + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            c.a = 1f;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.12f);
            m.SetFloat("_Metallic", 0f);
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Nainital/Data/PBR/white_rough_plaster_normal.png");
            if (nrm) { m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 0.45f); m.EnableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(m);
            return eatMats[key] = m;
        }

        static Material EatGlass()
        {
            const string path = "Assets/Nainital/Generated/M_EatGlass.mat";
            if (eatMats.TryGetValue(path, out var m) && m) return m;
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.SetColor("_BaseColor", new Color(0.7f, 0.8f, 0.82f, 0.16f));
            m.SetFloat("_Smoothness", 0.95f);
            m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return eatMats[path] = m;
        }

        /// <summary>Floor tiles made here: 1 a black-and-white checkerboard (0.3 m tiles), 2 square tiles with grout (0.6 m),
        /// a little tone per tile; glossy tiles, dull grout (smoothness in the alpha).</summary>
        static Material EatTileMaterial(int kind, Color a, Color b)
        {
            string key = "M_EatTiles" + kind + "_" + ColorUtility.ToHtmlStringRGB(a) + "_" + ColorUtility.ToHtmlStringRGB(b);
            if (eatMats.TryGetValue(key, out var m) && m) return m;
            string texPath = "Assets/Nainital/Generated/T_" + key.Substring(2) + ".asset", matPath = "Assets/Nainital/Generated/" + key + ".mat";
            const int N = 256;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = key };
            var px = new Color[N * N];
            var rnd = new System.Random(kind * 97 + 5);
            int cells = kind == 1 ? 2 : 4, cs = N / cells;
            var tone = new float[cells * cells];
            for (int i = 0; i < tone.Length; i++) tone[i] = 0.95f + (float)rnd.NextDouble() * 0.08f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int tx = x / cs, ty = y / cs, lx = x % cs, ly = y % cs;
                    Color c = kind == 1 ? (((tx + ty) & 1) == 0 ? a : b) : ((tx * 7 + ty * 3) % 5 == 0 ? b : a);
                    c *= tone[ty * cells + tx];
                    float nz = (Mathf.PerlinNoise(x * 0.07f, y * 0.07f) - 0.5f) * 0.05f;
                    c += new Color(nz, nz, nz, 0f);
                    bool grout = lx < 2 || ly < 2;
                    if (grout) c = kind == 1 ? c * 0.85f : new Color(0.55f, 0.53f, 0.5f);
                    c.a = grout ? 0.1f : 0.6f;
                    px[y * N + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply(true);
            if (System.IO.File.Exists(texPath)) AssetDatabase.DeleteAsset(texPath);
            AssetDatabase.CreateAsset(tex, texPath);
            m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, matPath); }
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.85f);
            m.SetFloat("_SmoothnessTextureChannel", 1f);
            m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            EditorUtility.SetDirty(m);
            return eatMats[key] = m;
        }
    }
}
