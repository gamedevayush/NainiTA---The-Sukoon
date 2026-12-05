using UnityEngine;
using UnityEngine.UI;

namespace Nainital
{
    /// <summary>The game's name and mark (owner, 5 Dec 2026: "game ka naam hai EyeCity : The Story of Nainital"). One place
    /// draws the logo for the splash, the loading screen, the main menu and the pause menu.</summary>
    public static class Brand
    {
        public const string Name = "EyeCity";
        public const string Tagline = "The Story of Nainital";
        public const string Full = Name + " : " + Tagline;

        static Font display;
        /// <summary>Yatra One (SIL OFL, Google Fonts): Latin letters drawn with a Devanagari pen - the logo's face.</summary>
        public static Font Display => display ? display : display = LoadDisplay();

        static Font LoadDisplay()
        {
            var f = Resources.Load<Font>("Fonts/YatraOne-Regular");
            return f ? f : HudStyle.Bold;
        }

        /// <summary>Warm gold of the logo's glow and the tagline.</summary>
        public static readonly Color Gold = new Color(1.00f, 0.80f, 0.42f);
        public static readonly Color Cream = new Color(1.00f, 0.96f, 0.88f);

        static Sprite plaque;
        /// <summary>The Mission Passed plaque: a cream-gold bar with pointed ends, a dark gold rim and a fine inner line
        /// (9-sliced: the ends keep their shape at any width).</summary>
        public static Sprite Plaque => plaque ? plaque : plaque = MakePlaque(512, 160);

        static Sprite MakePlaque(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            float hh = h * 0.5f, point = h * 0.55f;   // how far the pointed end reaches in
            Color top = new Color(1.00f, 0.95f, 0.82f), bot = new Color(0.86f, 0.70f, 0.44f), rim = new Color(0.55f, 0.36f, 0.14f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    float dy = Mathf.Abs(fy - hh) / hh;               // 0 middle .. 1 top/bottom
                    float ex = Mathf.Min(fx, w - fx);                  // distance from the nearest end
                    // inside: the end is a point (a chevron); the distance in from the outline in pixels
                    float sideIn = hh - Mathf.Abs(fy - hh) - 2f;
                    float endIn = (ex - point * dy) * 0.7f;
                    float d = Mathf.Min(sideIn, endIn);
                    float a = Mathf.Clamp01(d + 0.5f);
                    if (a <= 0f) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                    Color c = Color.Lerp(bot, top, fy / h);
                    c = Color.Lerp(c, Color.white, Mathf.Clamp01(1f - Mathf.Abs(fy - h * 0.72f) / (h * 0.12f)) * 0.25f);   // a sheen
                    if (d < 5f) c = rim;                                         // the outer rim
                    else if (d > 11f && d < 13f) c = Color.Lerp(c, rim, 0.75f);  // the fine inner line
                    c.a = a;
                    px[y * w + x] = c;
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            int b = Mathf.RoundToInt(point + 8);
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, 0, b, 0));
        }

        public struct Logo
        {
            public RectTransform root;
            public Text name, tagline;
        }

        /// <summary>"EyeCity" with a soft gold glow and "The Story of Nainital" under its right half. size = the name's
        /// font size; the tagline scales with it. align: Left for the menus, Center for the splash.</summary>
        public static Logo Make(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, int size, bool centred, bool animate = true)
        {
            float w = size * 4.2f, h = size * 1.75f;
            var root = UiKit.Rect("EyeCityLogo", parent, anchor, pivot, pos, new Vector2(w, h));
            var align = centred ? TextAnchor.UpperCenter : TextAnchor.UpperLeft;

            // the glow behind the letters
            UiKit.Img("Glow", root, new Vector2(centred ? 0.5f : 0.3f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(w * 1.05f, h * 1.1f), new Color(Gold.r, Gold.g, Gold.b, 0.16f), HudStyle.Glow);

            var name = UiKit.Txt("Name", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(w, size * 1.25f),
                size, align, Cream, false, false);
            name.font = Display;
            name.text = Name;
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            var ol = name.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.35f);
            ol.effectDistance = new Vector2(size * 0.012f, -size * 0.012f);
            var sh = name.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.10f, 0.03f, 0.02f, 0.75f);
            sh.effectDistance = new Vector2(size * 0.03f, -size * 0.04f);

            int ts = Mathf.RoundToInt(size * 0.27f);
            var tag = UiKit.Txt("Tagline", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(centred ? 0f : size * 1.15f, -size * 1.3f), new Vector2(w, ts * 1.4f), ts,
                centred ? TextAnchor.UpperCenter : TextAnchor.UpperLeft, Gold, false, true);
            tag.font = Display;
            tag.text = Tagline;
            tag.horizontalOverflow = HorizontalWrapMode.Overflow;
            root.GetChild(0).gameObject.AddComponent<Breathe>();
            if (animate) Reveal.On(name.rectTransform, 0.05f, new Vector2(0, 0), 0.92f, 0.7f);
            if (animate) Reveal.On(tag.rectTransform, 0.45f, new Vector2(-30, 0), 1f, 0.6f);
            return new Logo { root = root, name = name, tagline = tag };
        }
    }

    /// <summary>Comes in each time it is switched on: fades up, slides from an offset and grows from a scale, after a
    /// delay (owner, 5 Dec 2026: "animation bhi dena elements me"). Real time, so it plays in the paused menu too.</summary>
    public class Reveal : MonoBehaviour
    {
        public float delay, time = 0.6f, fromScale = 1f;
        public Vector2 offset;
        CanvasGroup g;
        RectTransform rt;
        Vector2 home;
        float t0;
        bool homeSet;

        public static Reveal On(RectTransform rt, float delay, Vector2 offset, float fromScale, float time)
        {
            var r = rt.gameObject.AddComponent<Reveal>();
            r.delay = delay; r.offset = offset; r.fromScale = fromScale; r.time = time;
            return r;
        }

        void OnEnable()
        {
            rt = (RectTransform)transform;
            if (!g) g = gameObject.GetComponent<CanvasGroup>();
            if (!g) g = gameObject.AddComponent<CanvasGroup>();
            if (!homeSet) { home = rt.anchoredPosition; homeSet = true; }
            t0 = Time.unscaledTime;
            Step();
        }

        /// <summary>Plays it again (a menu shown again without being switched off).</summary>
        public void Replay() { t0 = Time.unscaledTime; Step(); }

        void Update() => Step();

        void Step()
        {
            float u = Mathf.Clamp01((Time.unscaledTime - t0 - delay) / Mathf.Max(0.01f, time));
            float e = 1f - Mathf.Pow(1f - u, 3f);
            g.alpha = e;
            rt.anchoredPosition = home + offset * (1f - e);
            rt.localScale = Vector3.one * Mathf.Lerp(fromScale, 1f, e);
        }
    }

    /// <summary>A glow that breathes slowly (the logo).</summary>
    public class Breathe : MonoBehaviour
    {
        Image img;
        Color c0;
        void Awake() { img = GetComponent<Image>(); if (img) c0 = img.color; }
        void Update()
        {
            if (!img) return;
            float s = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.3f);
            img.color = new Color(c0.r, c0.g, c0.b, c0.a * (0.65f + 0.7f * s));
            transform.localScale = Vector3.one * (0.97f + 0.06f * s);
        }
    }
}
