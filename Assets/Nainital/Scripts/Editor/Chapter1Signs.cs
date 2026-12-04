using System.IO;
using UnityEditor;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Chapter 1's signboards as solid 3D letters on a board (the world's rule: no TextMesh for world text): Hotel Jheel
    /// Darshan, Pahadi Basera, Parivaar Inn, Ghumakkad Rentals, the ARTO. Baked once into
    /// Assets/Resources/StoryMeshes/c1_sign_[id].asset (board centred, its bottom at y 0, the letters facing +z; atlas
    /// colours); Chapter1World puts them up at runtime. Bridge: call Chapter1Signs.Bake.
    /// </summary>
    public static class Chapter1Signs
    {
        struct Spec
        {
            public string id;
            public string[] lines;
            public float[] caps;
            public Glyph3D.Face face;
            public int board, letters, side;
            public float w, h;
        }

        static readonly Spec[] Specs =
        {
            new Spec { id = "jheel", lines = new[] { "HOTEL JHEEL DARSHAN", "LAKE VIEW ROOMS" }, caps = new[] { 0.3f, 0.15f }, face = Glyph3D.Face.Royal, board = Pal.IronGreen, letters = Pal.Gold, side = Pal.Gold, w = 4.2f, h = 0.85f },
            new Spec { id = "basera", lines = new[] { "PAHADI BASERA", "BUDGET HOTEL" }, caps = new[] { 0.32f, 0.15f }, face = Glyph3D.Face.Serif, board = Pal.TempleWhite, letters = Pal.TempleRed, side = Pal.TempleRed, w = 3.4f, h = 0.85f },
            new Spec { id = "parivaar", lines = new[] { "PARIVAAR INN", "FAMILY HOTEL" }, caps = new[] { 0.32f, 0.15f }, face = Glyph3D.Face.Round, board = Pal.WoodDark, letters = Pal.Gold, side = Pal.Gold, w = 3.0f, h = 0.85f },
            new Spec { id = "rental", lines = new[] { "GHUMAKKAD RENTALS", "SCOOTY ON RENT" }, caps = new[] { 0.22f, 0.13f }, face = Glyph3D.Face.Block, board = Pal.BoatYellow, letters = Pal.IronBlack, side = Pal.IronBlack, w = 2.8f, h = 0.62f },
            new Spec { id = "arto", lines = new[] { "A.R.T.O. NAINITAL", "LICENCE COUNTER" }, caps = new[] { 0.26f, 0.15f }, face = Glyph3D.Face.Block, board = Pal.BoatBlue, letters = Pal.ShirtWhite, side = Pal.ShirtWhite, w = 3.0f, h = 0.8f },
            // chapter 9's roadside kitchen by Woodland (4 Dec 2026)
            new Spec { id = "rasoi", lines = new[] { "PAHADI RASOI" }, caps = new[] { 0.28f }, face = Glyph3D.Face.Desi, board = Pal.WoodDark, letters = Pal.Saffron, side = Pal.Saffron, w = 2.9f, h = 0.5f },
        };

        /// <summary>Only the signs that are not there yet.</summary>
        public static void BakeMissing() { missingOnly = true; try { Bake(); } finally { missingOnly = false; } }
        static bool missingOnly;

        public static void Bake()
        {
            const string dir = "Assets/Resources/StoryMeshes";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Resources", "StoryMeshes");
            foreach (var s in Specs)
            {
                if (missingOnly && File.Exists($"{dir}/c1_sign_{s.id}.asset")) continue;
                var mb = new MeshBuilder();
                mb.Box(new Vector3(0f, s.h * 0.5f, -0.035f), new Vector3(s.w, s.h, 0.07f), Atlas.SolidUV(s.board));
                // a thin frame in the letters' colour
                Vector2 fr = Atlas.SolidUV(s.side);
                mb.Box(new Vector3(0f, s.h - 0.02f, 0.002f), new Vector3(s.w, 0.04f, 0.012f), fr);
                mb.Box(new Vector3(0f, 0.02f, 0.002f), new Vector3(s.w, 0.04f, 0.012f), fr);
                // the lines, top to bottom
                float total = 0f;
                for (int i = 0; i < s.lines.Length; i++) total += s.caps[i] + (i > 0 ? 0.09f : 0f);
                float y = s.h * 0.5f + total * 0.5f;
                for (int i = 0; i < s.lines.Length; i++)
                {
                    if (i > 0) y -= 0.09f;
                    float c = s.caps[i];
                    Glyph3D.Write(mb, s.lines[i], s.face, new Vector3(0f, y - c * 0.5f, 0.0f), Vector3.forward, c, 0.025f, s.w - 0.3f,
                                  Atlas.SolidUV(s.letters), Atlas.SolidUV(s.side));
                    y -= c;
                }
                var mesh = mb.ToMesh("c1_sign_" + s.id);
                string path = $"{dir}/c1_sign_{s.id}.asset";
                if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                Debug.Log($"[Nainital] chapter 1 sign {s.id}: {mesh.vertexCount} vertices -> {path}");
            }
            AssetDatabase.SaveAssets();
        }
    }
}
