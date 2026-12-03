using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Photoreal re-skin of the places of worship (owner, 3 Dec: "itte basic low poly hai ki khraab lgra...highly realistc
    /// kro..texture acche hain and depth bhi do"). The geometry stays as LandmarkBuilder.Worship.cs builds it; each triangle
    /// is sorted by the atlas cell it samples into a PBR material (plaster, marble, gold, red tin, wood, stone, concrete),
    /// gets world-space box UVs and tangents, so the normal maps read. One collider mesh, the original one, stays.
    /// Cells with pictures (glass, flags, facades, lettering) keep the atlas.
    /// </summary>
    public static partial class LandmarkBuilder
    {
        static readonly HashSet<string> PhotoRealTitles = new HashSet<string>
        {
            "Naina Devi Mandir", "Gurudwara Sri Guru Singh Sabha", "Jama Masjid",
        };

        /// <summary>Rebuilds the three places of worship where they stand, without a 20-minute Build World: the site from
        /// the "ViewShot &lt;title&gt;" marker (origin + 1.7 m, the site's rotation), the plinth depth from the old
        /// object's bounds, the meshes into the world's mesh bank. For looking at changes; Build World still makes the real one.</summary>
        [MenuItem("Nainital/Worship places: rebuild in place (quick look)", priority = 41)]
        public static void RebuildWorshipInPlace() => RebuildWorship(null);

        /// <summary>Batch (PhotoBatch "call LandmarkBuilder.RebuildNainaDeviBatch"): opens the town scene, rebuilds only
        /// Naina Devi's temple and court in place and saves the scene - a quick look at its builder without Build World
        /// (the court's two trees come from the TreeField, so only Build World plants them).</summary>
        public static void RebuildNainaDeviBatch()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(WorldBuilder.ScenePath);
            RebuildWorship("Naina Devi Mandir");
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }

        static void RebuildWorship(string only)
        {
            var bank = AssetDatabase.LoadAssetAtPath<AssetBank>(WorldBuilder.Gen + "/WorldMeshes.asset");
            var atlasMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Nainital/Generated/Materials/M_Atlas.mat");
            if (!bank || !atlasMat) { Debug.LogError("[Nainital] worship rebuild: no world mesh bank or atlas; run Build World once"); return; }
            var ctx = new WorldCtx { mats = new TextureKit.Materials { atlas = atlasMat }, bank = bank, bankPath = AssetDatabase.GetAssetPath(bank) };
            realMats.Clear();
            var builders = new (string title, System.Action<MeshBuilder, float> build)[]
            {
                ("Naina Devi Mandir", NainaDeviTemple), ("Gurudwara Sri Guru Singh Sabha", SinghSabhaGurudwara), ("Jama Masjid", JamaMasjid),
            };
            foreach (var (title, build) in builders)
            {
                if (only != null && title != only) continue;
                var old = GameObject.Find(title);
                var marker = GameObject.Find("ViewShot " + title);
                Vector3 origin; Quaternion rot;
                if (marker) { origin = marker.transform.position - Vector3.up * 1.7f; rot = marker.transform.rotation; }
                else if (title == "Jama Masjid" && GameObject.Find("WorshipShot Jama Masjid") && old)
                {
                    // the masjid has no ViewShot: its collider object keeps the site's frame in its mesh; use the old bounds'
                    // bottom-centre and the shot's look direction flattened
                    var shot = GameObject.Find("WorshipShot Jama Masjid").transform;
                    // the shot looks along rot * (14, 5, -42): its yaw is the site's + atan2(14, -42)
                    rot = Quaternion.Euler(0f, shot.eulerAngles.y - Mathf.Atan2(14f, -42f) * Mathf.Rad2Deg, 0f);
                    origin = PlaceFromShot(shot, rot);
                }
                else { Debug.LogWarning("[Nainital] worship rebuild: no site marker for " + title); continue; }
                float depth = 1.5f;
                Transform parent = old ? old.transform.parent : null;
                if (old) { depth = Mathf.Clamp(origin.y - Bounds(old).min.y, 0.5f, 16f); Object.DestroyImmediate(old); }
                var mb = new MeshBuilder { M = Matrix4x4.TRS(origin, rot, Vector3.one) };
                build(mb, depth);
                EmitPhotoReal(ctx, title, mb, parent, true);
                Debug.Log("[Nainital] worship rebuilt in place: " + title + " depth " + depth.ToString("0.0"));
            }
            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        /// <summary>The masjid's site from its shot marker: the shot stands at origin + rot * (-12, 3, 42).</summary>
        static Vector3 PlaceFromShot(Transform shot, Quaternion rot) => shot.position - rot * new Vector3(-12f, 3f, 42f);

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        enum Skin { Atlas, Plaster, Paint, Marble, Gold, Tin, Wood, Stone, DarkStone, Concrete, Iron, MarbleFine, Granite, Silver }

        // ---- tagged skins (Naina Devi, 3 Dec 2026 night; owner: "naina devi me depth bnaado..bahut basic texture hain..tgda
        // krdo"). A builder whose mesh always goes through EmitPhotoReal can name a piece's skin and colour directly instead
        // of an atlas cell: uv = (TagX0 + skin, tint slot), plus DetailY for pieces too small to be worth colliding with
        // (pendants, ribs, balusters, dentils): they are drawn but left out of the collider. Never use these UVs on a mesh
        // drawn with the atlas.
        // ColliderY marks the reverse: a plain stand-in that only collides (a rounded box is drawn round, collides as a box).
        const float TagX0 = 4f, DetailY = 4096f, ColliderY = 8192f;
        static readonly List<Color> realTints = new List<Color>();

        static Vector2 Real(Skin s, Color tint, bool detail = false)
        {
            int i = realTints.IndexOf(tint);
            if (i < 0) { i = realTints.Count; realTints.Add(tint); }
            return new Vector2(TagX0 + (int)s + 0.5f, i + 0.5f + (detail ? DetailY : 0f));
        }

        static bool IsTag(Vector2 uv) => uv.x >= TagX0;

        /// <summary>The same skin and colour as <paramref name="uv"/>, drawn but kept out of the collider.</summary>
        static Vector2 Detail(Vector2 uv) => IsTag(uv) && uv.y < DetailY ? new Vector2(uv.x, uv.y + DetailY) : uv;

        /// <summary>A collider-only stand-in for a tagged piece (never drawn).</summary>
        static Vector2 ColliderOnly(Vector2 uv) => new Vector2(uv.x, uv.y % DetailY + ColliderY);

        static bool IsDetail(Vector2 uv) => IsTag(uv) && uv.y >= DetailY && uv.y < ColliderY;
        static bool IsColliderOnly(Vector2 uv) => IsTag(uv) && uv.y >= ColliderY;

        static GameObject EmitPhotoReal(WorldCtx ctx, string name, MeshBuilder mb, Transform parent, bool collider)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            if (collider)
            {
                var col = new MeshBuilder();
                bool anyDetail = false;
                for (int t = 0; t < mb.T.Count && !anyDetail; t += 3) anyDetail = IsDetail(mb.UV[mb.T[t]]) || IsColliderOnly(mb.UV[mb.T[t]]);
                if (!anyDetail) { col.V.AddRange(mb.V); col.N.AddRange(mb.N); col.UV.AddRange(mb.UV); col.T.AddRange(mb.T); }
                else
                {
                    var map = new Dictionary<int, int>();
                    for (int t = 0; t + 2 < mb.T.Count; t += 3)
                    {
                        if (IsDetail(mb.UV[mb.T[t]])) continue;
                        for (int k = 0; k < 3; k++)
                        {
                            int i = mb.T[t + k];
                            if (!map.TryGetValue(i, out int j))
                            {
                                j = map[i] = col.V.Count;
                                col.V.Add(mb.V[i]); col.N.Add(mb.N[i]); col.UV.Add(mb.UV[i]);
                            }
                            col.T.Add(j);
                        }
                    }
                }
                var cgo = ctx.MeshObject(name + " collider", root.transform, null, null, col);
                cgo.isStatic = true;
            }

            var parts = new Dictionary<string, (MeshBuilder mb, Material mat, bool tangents)>();
            var atlasPart = new MeshBuilder();
            for (int t = 0; t + 2 < mb.T.Count; t += 3)
            {
                int i0 = mb.T[t], i1 = mb.T[t + 1], i2 = mb.T[t + 2];
                if (IsColliderOnly(mb.UV[i0])) continue;
                Vector2 uc = (mb.UV[i0] + mb.UV[i1] + mb.UV[i2]) / 3f;
                Vector3 a = mb.V[i0], b = mb.V[i1], c = mb.V[i2];
                Vector3 fn = Vector3.Cross(b - a, c - a).normalized;
                Classify(uc, fn, out Skin skin, out Color tint);
                if (skin == Skin.Atlas)
                {
                    int k = atlasPart.V.Count;
                    atlasPart.V.Add(a); atlasPart.V.Add(b); atlasPart.V.Add(c);
                    atlasPart.N.Add(mb.N[i0]); atlasPart.N.Add(mb.N[i1]); atlasPart.N.Add(mb.N[i2]);
                    atlasPart.UV.Add(mb.UV[i0]); atlasPart.UV.Add(mb.UV[i1]); atlasPart.UV.Add(mb.UV[i2]);
                    atlasPart.T.Add(k); atlasPart.T.Add(k + 1); atlasPart.T.Add(k + 2);
                    continue;
                }
                string key = skin + "_" + ColorUtility.ToHtmlStringRGB(tint);
                if (!parts.TryGetValue(key, out var p)) parts[key] = p = (new MeshBuilder(), SkinMaterial(skin, tint), true);
                float tile = SkinTile(skin);
                int n = p.mb.V.Count;
                foreach (int i in new[] { i0, i1, i2 })
                {
                    p.mb.V.Add(mb.V[i]); p.mb.N.Add(mb.N[i]);
                    p.mb.UV.Add(BoxUV(mb.V[i], fn, tile, skin == Skin.Tin));
                }
                p.mb.T.Add(n); p.mb.T.Add(n + 1); p.mb.T.Add(n + 2);
            }

            foreach (var kv in parts)
            {
                var go = ctx.MeshObject(name + " " + kv.Key, root.transform, kv.Value.mb, kv.Value.mat ? kv.Value.mat : ctx.mats.atlas);
                go.isStatic = true;
                var mesh = go.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh) mesh.RecalculateTangents();   // our meshes carry none; the normal maps need them
            }
            if (atlasPart.VertexCount > 0) ctx.MeshObject(name + " atlas", root.transform, atlasPart, ctx.mats.atlas).isStatic = true;
            root.isStatic = true;
            return root;
        }

        /// <summary>The skin for the atlas cell at <paramref name="uv"/>; <paramref name="n"/> tells roofs from walls.</summary>
        static void Classify(Vector2 uv, Vector3 n, out Skin skin, out Color tint)
        {
            skin = Skin.Atlas; tint = Color.white;
            if (uv.x >= TagX0)   // a tagged skin (Real)
            {
                skin = (Skin)Mathf.FloorToInt(uv.x - TagX0);
                int ti = Mathf.FloorToInt(uv.y % DetailY);
                tint = ti >= 0 && ti < realTints.Count ? realTints[ti] : Color.magenta;
                return;
            }
            if (uv.x < 0f || uv.x >= 1f || uv.y < 0f || uv.y >= 1f) return;
            int col = Mathf.FloorToInt(uv.x * Atlas.Cells), row = Mathf.FloorToInt(uv.y * Atlas.Cells);
            bool roofish = n.y > 0.25f && n.y < 0.97f;
            if (row >= Atlas.PaletteRow)
            {
                int i = (row - Atlas.PaletteRow) * Atlas.Cells + col;
                if (i >= Atlas.Solid.Length) return;
                tint = Atlas.Solid[i];
                switch (i)
                {
                    case Pal.TempleWhite: case Pal.ShirtWhite: case Pal.SailWhite: case Pal.ShoeWhite: skin = Skin.Plaster; return;
                    case Pal.TempleRed: case Pal.JacketRed: case Pal.BoatRed: skin = roofish ? Skin.Tin : Skin.Paint; return;
                    case Pal.Gold: case Pal.JacketYellow: skin = Skin.Gold; return;
                    case Pal.WoodDark: case Pal.WoodLight: case Pal.Trunk: case Pal.ShoeBrown: skin = Skin.Wood; return;
                    case Pal.StoneGrey: skin = Skin.DarkStone; return;   // the jaali screens: dark, not the brown wall scan
                    case Pal.Concrete: skin = Skin.Concrete; return;
                    case Pal.IronBlack: case Pal.IronGreen: case Pal.JacketBlack: skin = Skin.Iron; return;
                    case Pal.LampBulb: case Pal.WindowGlow: skin = Skin.Atlas; return;   // they glow at night
                    default: skin = roofish && i == Pal.BoatGreen ? Skin.Tin : Skin.Paint; return;
                }
            }
            if (row == Atlas.RoofRow)
            {
                if (col < Atlas.RoofColors) { skin = Skin.Tin; tint = Atlas.RoofPalette[col]; return; }
                switch (col)
                {
                    case Atlas.MatStone: skin = Skin.Stone; return;
                    case Atlas.MatDarkStone: skin = Skin.DarkStone; return;
                    case Atlas.MatWood: skin = Skin.Wood; tint = new Color(0.55f, 0.40f, 0.28f); return;
                    case Atlas.MatConcrete: skin = Skin.Concrete; return;
                    case Atlas.MatTempleOrange: skin = Skin.Paint; tint = new Color(0.93f, 0.48f, 0.12f); return;
                    case Atlas.MatGold: skin = Skin.Gold; tint = Atlas.Solid[Pal.Gold]; return;
                    case Atlas.MatMarble: skin = Skin.Marble; return;
                    default: return;   // glass, black
                }
            }
            if (col == Atlas.StylePlain && row < Atlas.WallColors) { skin = Skin.Plaster; tint = Atlas.WallPalette[row]; }
        }

        static float SkinTile(Skin s) => s switch
        {
            Skin.Marble => 1.6f, Skin.Tin => 1.8f, Skin.Wood => 1.2f, Skin.Stone => 2.2f, Skin.DarkStone => 2f,
            Skin.Concrete => 2.5f, Skin.MarbleFine => 1.5f, Skin.Granite => 0.9f, _ => 2.5f,
        };

        /// <summary>World-space box mapping on the face's main axis; tin's ridges run down the slope.</summary>
        static Vector2 BoxUV(Vector3 p, Vector3 n, float tile, bool downSlope)
        {
            Vector3 a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            Vector2 uv;
            if (a.y >= a.x && a.y >= a.z)
            {
                uv = new Vector2(p.x, p.z);
                if (downSlope && a.x > a.z) uv = new Vector2(p.z, p.x);
            }
            else if (a.x >= a.z) uv = new Vector2(p.z, p.y);
            else uv = new Vector2(p.x, p.y);
            return uv / tile;
        }

        static readonly Dictionary<string, Material> realMats = new Dictionary<string, Material>();

        static Material SkinMaterial(Skin s, Color tint)
        {
            string hex = ColorUtility.ToHtmlStringRGB(tint);
            string key = "M_Real_" + s + "_" + hex;
            if (realMats.TryGetValue(key, out var cached) && cached) return cached;
            Material m;
            switch (s)
            {
                // the plaster scan's stains read as damp and dirt (gurudwara brown, masjid grey on the first build):
                // painted plaster instead, the colour with the scan's relief
                case Skin.Plaster: m = EatPaint(Color.Lerp(tint, Color.white, 0.1f)); break;
                case Skin.Paint: m = EatPaint(tint); break;
                // corrugated_iron_02 is rusted, a red tint on it read black: the clean tin scan
                case Skin.Tin: m = WorldBuilder.PhotoMaterial("tin_light", key, tint, 0.5f); break;
                case Skin.Wood: m = WorldBuilder.PhotoMaterial("brown_planks_04", key, Color.Lerp(tint, Color.white, 0.45f), 0.35f); break;
                case Skin.Stone: m = WorldBuilder.PhotoMaterial("old_stone_wall", key, Color.Lerp(tint, Color.white, 0.5f), 0.2f); break;
                case Skin.DarkStone: m = WorldBuilder.PhotoMaterial("stone_dark", key, Color.white, 0.25f); break;
                case Skin.Concrete: m = WorldBuilder.PhotoMaterial("concrete_wall_008", key, Color.white, 0.15f); break;
                case Skin.Gold: m = EatSolid(new Color(0.95f, 0.72f, 0.28f), 0.78f, 1f, 0f); break;
                case Skin.Iron: m = EatSolid(tint * 0.9f, 0.45f, 0.7f, 0f); break;
                case Skin.Marble: m = MarbleMaterial(); break;
                case Skin.MarbleFine: m = MadeTexMaterial("T_MarbleFine", key, tint, 0.82f, 1024, FineMarblePixel); break;
                case Skin.Granite: m = MadeTexMaterial("T_Granite", key, tint, 0.62f, 512, GranitePixel); break;
                case Skin.Silver: m = EatSolid(tint, 0.72f, 0.95f, 0f); break;
                default: m = null; break;
            }
            return realMats[key] = m;
        }

        /// <summary>A URP Lit material on a texture made here once (Generated/&lt;tex&gt;.png, smoothness in alpha).</summary>
        static Material MadeTexMaterial(string tex, string matName, Color tint, float smooth, int size, System.Func<float, float, Color> pixel)
        {
            string texPath = "Assets/Nainital/Generated/" + tex + ".png", matPath = "Assets/Nainital/Generated/" + matName + ".mat";
            var t2 = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (!t2)
            {
                var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
                var px = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++) px[y * size + x] = pixel(x / (float)size, y / (float)size);
                t.SetPixels(px);
                t.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(texPath), t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(texPath);
                t2 = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, matPath); }
            m.SetTexture("_BaseMap", t2);
            tint.a = 1f;
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_SmoothnessTextureChannel", 1f);
            m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            EditorUtility.SetDirty(m);
            return m;
        }

        static float Fbm(float u, float v, int per0, int oct)
        {
            float s = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < oct; o++)
            {
                int per = per0 << o;
                s += amp * TileNoise(u * per, v * per, per);
                norm += amp;
                amp *= 0.5f;
            }
            return s / norm;
        }

        /// <summary>Polished white marble as at Naina Devi: a soft cloud, a few thin grey veins that wander, finer hair
        /// veins across them - low contrast (the first marble's broad dark waves read as a cartoon from the steps).</summary>
        static Color FineMarblePixel(float u, float v)
        {
            float w1 = Fbm(u, v, 3, 5), w2 = Fbm(u + 0.37f, v + 0.61f, 4, 5);
            float main = Mathf.Abs(Mathf.Sin((2f * u + 1f * v) * Mathf.PI * 2f + w1 * 7.5f));
            float hair = Mathf.Abs(Mathf.Sin((1f * u - 3f * v) * Mathf.PI * 2f + w2 * 9f));
            float vMain = Mathf.Pow(1f - main, 60f), vHair = Mathf.Pow(1f - hair, 140f) * 0.6f;
            float cloud = Fbm(u, v, 2, 4);
            Color c = Color.Lerp(new Color(0.965f, 0.958f, 0.945f), new Color(0.885f, 0.888f, 0.895f), Mathf.SmoothStep(0.45f, 0.8f, cloud));
            c *= 0.985f + 0.03f * TileNoise(u * 64f, v * 64f, 64);
            float vein = Mathf.Clamp01(vMain * 0.42f + vHair * 0.22f);
            c = Color.Lerp(c, new Color(0.60f, 0.61f, 0.64f), vein);
            c.a = 0.88f - vein * 0.25f;
            return c;
        }

        /// <summary>Polished grey granite: salt-and-pepper grains of black, white and a little pink feldspar on mid grey.</summary>
        static Color GranitePixel(float u, float v)
        {
            float g1 = TileNoise(u * 128f, v * 128f, 128), g2 = TileNoise(u * 256f, v * 256f, 256), g3 = TileNoise(u * 64f, v * 64f, 64);
            float tone = 0.46f + 0.12f * Fbm(u, v, 4, 3);
            Color c = new Color(tone, tone, tone * 1.02f);
            if (g3 > 0.74f) c = Color.Lerp(c, new Color(0.62f, 0.55f, 0.53f), 0.7f);
            if (g2 > 0.70f) c = Color.Lerp(c, new Color(0.10f, 0.10f, 0.11f), Mathf.SmoothStep(0.70f, 0.80f, g2));
            if (g1 < 0.26f) c = Color.Lerp(c, new Color(0.86f, 0.86f, 0.85f), Mathf.SmoothStep(0.26f, 0.16f, g1));
            c.a = 0.72f;
            return c;
        }

        /// <summary>White marble with grey veins and a polish, the texture made here once (Generated/T_Marble.png).</summary>
        static Material MarbleMaterial()
        {
            const string texPath = "Assets/Nainital/Generated/T_Marble.png", matPath = "Assets/Nainital/Generated/M_Real_Marble.mat";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (!tex)
            {
                const int N = 1024;
                var t = new Texture2D(N, N, TextureFormat.RGBA32, true);
                var px = new Color[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float u = x / (float)N, v = y / (float)N;
                        // tileable turbulence: noise on a torus of periods 4/8/16
                        float turb = 0f, amp = 0.5f;
                        for (int o = 0; o < 4; o++)
                        {
                            int per = 4 << o;
                            turb += amp * TileNoise(u * per, v * per, per);
                            amp *= 0.5f;
                        }
                        float vein = Mathf.Abs(Mathf.Sin((u * 3f + v * 2f) * Mathf.PI * 2f + turb * 9f));
                        vein = Mathf.Pow(1f - vein, 18f);                                  // thin dark lines
                        float cloud = 0.93f + 0.05f * TileNoise(u * 6f, v * 6f, 6);
                        Color c = new Color(0.96f, 0.95f, 0.93f) * cloud;
                        c = Color.Lerp(c, new Color(0.55f, 0.55f, 0.58f), vein * 0.75f);
                        c.a = 0.85f - vein * 0.3f;                                            // smoothness in alpha
                        px[y * N + x] = c;
                    }
                t.SetPixels(px);
                t.Apply();
                System.IO.File.WriteAllBytes(texPath, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(texPath);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, matPath); }
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.8f);
            m.SetFloat("_SmoothnessTextureChannel", 1f);
            m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            EditorUtility.SetDirty(m);
            return m;
        }

        static float TileNoise(float x, float y, int per)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float H(int i, int j)
            {
                i = ((i % per) + per) % per; j = ((j % per) + per) % per;
                uint h = (uint)(i * 374761393 + j * 668265263 + per * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
            return Mathf.Lerp(Mathf.Lerp(H(x0, y0), H(x0 + 1, y0), fx), Mathf.Lerp(H(x0, y0 + 1), H(x0 + 1, y0 + 1), fx), fy);
        }
    }
}
