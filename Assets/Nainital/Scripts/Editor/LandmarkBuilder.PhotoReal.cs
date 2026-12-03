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

        enum Skin { Atlas, Plaster, Paint, Marble, Gold, Tin, Wood, Stone, DarkStone, Concrete, Iron }

        static GameObject EmitPhotoReal(WorldCtx ctx, string name, MeshBuilder mb, Transform parent, bool collider)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            if (collider)
            {
                var col = new MeshBuilder();
                col.V.AddRange(mb.V); col.N.AddRange(mb.N); col.UV.AddRange(mb.UV); col.T.AddRange(mb.T);
                var cgo = ctx.MeshObject(name + " collider", root.transform, null, null, col);
                cgo.isStatic = true;
            }

            var parts = new Dictionary<string, (MeshBuilder mb, Material mat, bool tangents)>();
            var atlasPart = new MeshBuilder();
            for (int t = 0; t + 2 < mb.T.Count; t += 3)
            {
                int i0 = mb.T[t], i1 = mb.T[t + 1], i2 = mb.T[t + 2];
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
                    case Pal.StoneGrey: skin = Skin.Stone; return;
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
            Skin.Concrete => 2.5f, _ => 2.5f,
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
                default: m = null; break;
            }
            return realMats[key] = m;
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
