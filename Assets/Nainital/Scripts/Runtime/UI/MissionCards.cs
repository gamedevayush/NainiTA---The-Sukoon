using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Nainital
{
    /// <summary>The two mission cards (owner, 5 Dec 2026, from his mock-ups):
    ///  - a mission starts: "CHAPTER 3" in gold, the name big in cream, a red-white Aipan line, the name in Hindi under it
    ///    (in Hindi the English goes under), over a soft dark band;
    ///  - a mission passes: an ornate cream-gold plaque "MISSION PASSED" on a gold mandala, the mission's name, and the
    ///    reward big in green ("mission passed me paisa or mission passed hi dikhana hai") - the reward then flies up to
    ///    the balance (the HUD's money change waits under the card).
    /// MissionManager calls Started / Passed; the failed banner stays the HUD's.</summary>
    public class MissionCards : MonoBehaviour
    {
        static MissionCards instance;
        RectTransform root;
        Coroutine running;
        AudioSource sfx;

        static MissionCards Ensure()
        {
            if (instance) return instance;
            var go = new GameObject("MissionCards");
            instance = go.AddComponent<MissionCards>();
            return instance;
        }

        void Awake()
        {
            var canvas = UiKit.Canvas("MissionCardsCanvas", 45, transform);
            root = (RectTransform)canvas.transform;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
        }

        void Play(string clip, float vol)
        {
            var c = Resources.Load<AudioClip>("Audio/ui/" + clip);
            if (c) sfx.PlayOneShot(c, vol * GameSettings.Effects);
        }

        void Run(IEnumerator e)
        {
            if (running != null) StopCoroutine(running);
            if (handed || HUD.HoldMoneyUntil > Time.unscaledTime) { HUD.HoldMoneyUntil = 0f; }
            handed = false;
            for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
            running = StartCoroutine(e);
        }

        /// <summary>"s3_1" -> 3; side jobs -> -1.</summary>
        static int ChapterOf(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length < 2 || id[0] != 's' || !char.IsDigit(id[1])) return -1;
            int n = 0, i = 1;
            while (i < id.Length && char.IsDigit(id[i])) n = n * 10 + (id[i++] - '0');
            return n;
        }

        public static void Started(Mission m) { if (m != null) Ensure().Run(Ensure().StartCard(m)); }
        public static void Passed(Mission m, int reward) { if (m != null) Ensure().Run(Ensure().PassCard(m, reward)); }

        // ------------------------------------------------------------------ the chapter card
        IEnumerator StartCard(Mission m)
        {
            var s = UiKit.Full("Start", root);
            var g = s.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            var night = Aipan.Night;
            // a dark cloud behind the words, so they read over a bright room as well as a night lake
            UiKit.Img("Band", s, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(2600, 820), new Color(night.r, night.g, night.b, 0.92f), HudStyle.Glow);
            UiKit.Img("Band2", s, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(1700, 520), new Color(night.r, night.g, night.b, 0.6f), HudStyle.Glow);

            int ch = ChapterOf(m.id);
            string label = ch < 0 ? Loc.L("MISSION", "MISSION") : ch == 0 ? Loc.L("Prologue", "Prologue") : Loc.T("Chapter " + ch);
            if (!Loc.Hindi) label = label.ToUpperInvariant();
            var lab = UiKit.Txt("Chapter", s, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 395), new Vector2(1600, 60), 40, TextAnchor.MiddleCenter, Brand.Gold, false, true);
            lab.font = Loc.Hindi ? HudStyle.Bold : Brand.Display;
            lab.text = Loc.Hindi ? label : UiKit.Spaced(label);

            string title = Loc.T(m.title);
            var tt = UiKit.Txt("Title", s, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 290), new Vector2(1800, 160), 128, TextAnchor.MiddleCenter, Brand.Cream, false, true);
            tt.font = Loc.Hindi ? HudStyle.Bold : Brand.Display;
            tt.text = title;
            tt.horizontalOverflow = HorizontalWrapMode.Overflow;
            var sh = tt.GetComponent<Shadow>();
            if (sh) { sh.effectColor = new Color(0, 0, 0, 0.7f); sh.effectDistance = new Vector2(3, -4); }

            var line = UiKit.Strip("Aipan", s, Aipan.Border, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 192), new Vector2(40, 30), Color.white);

            // the other language under it: Hindi under the English, English under the Hindi
            string other = Loc.Hindi ? Loc.EnglishOf(m.title) : Loc.HindiOf(m.title);
            var ot = UiKit.Txt("Other", s, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 122), new Vector2(1600, 80), 56, TextAnchor.MiddleCenter, Brand.Cream, true, true);
            ot.text = other != null && other != title ? other : "";

            Play("mission_start", 0.9f);
            float w = Mathf.Min(1100f, tt.preferredWidth + 160f);
            const float In = 0.7f, Hold = 3.4f, Out = 0.8f;
            for (float t = 0f; t < In + Hold + Out; t += Time.unscaledDeltaTime)
            {
                float a = t < In ? UiKit.EaseOut(t / In) : t < In + Hold ? 1f : 1f - UiKit.EaseInOut((t - In - Hold) / Out);
                g.alpha = a;
                float e = UiKit.EaseOut(Mathf.Clamp01(t / 1.1f));
                tt.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.06f, 1f, e);
                lab.color = new Color(Brand.Gold.r, Brand.Gold.g, Brand.Gold.b, UiKit.EaseOut(Mathf.InverseLerp(0.2f, 0.8f, t)));
                lab.rectTransform.anchoredPosition = new Vector2(0, 395 + 14f * (1f - UiKit.EaseOut(Mathf.InverseLerp(0.2f, 0.8f, t))));
                line.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(40f, w, UiKit.EaseInOut(Mathf.InverseLerp(0.35f, 1.2f, t))), 30);
                ot.color = new Color(Brand.Cream.r, Brand.Cream.g, Brand.Cream.b, UiKit.EaseOut(Mathf.InverseLerp(0.9f, 1.5f, t)));
                yield return null;
            }
            Destroy(s.gameObject);
            running = null;
        }

        // ------------------------------------------------------------------ mission passed
        IEnumerator PassCard(Mission m, int reward)
        {
            const float In = 0.5f, Hold = 3.2f, Out = 0.6f;
            HUD.HoldMoneyUntil = Time.unscaledTime + In + Hold + 0.1f;
            var s = UiKit.Full("Passed", root);
            var g = s.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            var night = Aipan.Night;
            UiKit.Img("Band", s, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(2600, 1000), new Color(night.r, night.g, night.b, 0.9f), HudStyle.Glow);

            var mandala = UiKit.Img("Mandala", s, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(330, 330), new Color(Brand.Gold.r, Brand.Gold.g, Brand.Gold.b, 0.95f), Aipan.Mandala);
            var glow = UiKit.Img("Glow", s, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(1100, 420), new Color(1f, 0.85f, 0.5f, 0.28f), HudStyle.Glow);
            var plaque = UiKit.Img("Plaque", s, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(880, 150), Color.white, Brand.Plaque);
            plaque.type = Image.Type.Sliced;
            string head = Loc.L("MISSION PASSED!", "MISSION PASSED!").TrimEnd('!', ' ');
            var ht = UiKit.Txt("Head", plaque.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(860, 130), 78, TextAnchor.MiddleCenter, new Color(0.32f, 0.17f, 0.07f), false, false);
            ht.font = Loc.Hindi ? HudStyle.Bold : Brand.Display;
            ht.text = Loc.Hindi ? head : head.ToUpperInvariant();
            var hs = ht.gameObject.AddComponent<Shadow>();
            hs.effectColor = new Color(1f, 0.97f, 0.88f, 0.6f);
            hs.effectDistance = new Vector2(0, -2);

            var name = UiKit.Txt("Name", s, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 180), new Vector2(1400, 70), 50, TextAnchor.MiddleCenter, Brand.Cream, false, true);
            name.font = Loc.Hindi ? HudStyle.Bold : Brand.Display;
            name.text = Loc.T(m.title);
            var rule = UiKit.Img("Rule", s, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 135), new Vector2(560, 2), new Color(Brand.Gold.r, Brand.Gold.g, Brand.Gold.b, 0.8f));
            UiKit.Img("DiamondL", rule.transform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 14), Brand.Gold, HudStyle.Diamond);
            UiKit.Img("DiamondR", rule.transform, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 14), Brand.Gold, HudStyle.Diamond);

            Text money = null;
            Image mglow = null;
            if (reward > 0)
            {
                var green = new Color(0.55f, 1f, 0.45f);
                mglow = UiKit.Img("MoneyGlow", s, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 54), new Vector2(620, 220), new Color(0.3f, 1f, 0.3f, 0.25f), HudStyle.Glow);
                money = UiKit.Txt("Money", s, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 54), new Vector2(1000, 150), 120, TextAnchor.MiddleCenter, green, true, true);
                money.text = "+ " + HudStyle.Rupees(reward);
                var ms = money.GetComponent<Shadow>();
                if (ms) { ms.effectColor = new Color(0, 0.15f, 0, 0.8f); ms.effectDistance = new Vector2(3, -4); }
            }

            Play("mission_passed", 1f);
            for (float t = 0f; t < In + Hold + Out; t += Time.unscaledDeltaTime)
            {
                g.alpha = t < In + Hold ? UiKit.EaseOut(Mathf.Clamp01(t / 0.3f)) : 1f - UiKit.EaseInOut((t - In - Hold) / Out);
                float pop = UiKit.EaseOutBack(Mathf.Clamp01(t / In));
                plaque.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, pop);
                mandala.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, UiKit.EaseOut(Mathf.Clamp01(t / 0.8f)));
                mandala.rectTransform.localEulerAngles = new Vector3(0, 0, -t * 10f);
                glow.color = new Color(1f, 0.85f, 0.5f, 0.28f * (0.75f + 0.25f * Mathf.Sin(t * 3f)));
                float nk = UiKit.EaseOut(Mathf.InverseLerp(0.35f, 0.8f, t));
                name.color = new Color(Brand.Cream.r, Brand.Cream.g, Brand.Cream.b, nk);
                rule.rectTransform.localScale = new Vector3(nk, 1f, 1f);
                if (money)
                {
                    float mk = Mathf.InverseLerp(0.6f, 1.0f, t);
                    money.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, UiKit.EaseOutBack(mk));
                    float fade = t > In + Hold - 0.05f ? 0f : 1f;   // the HUD's own "+ ₹" takes over and flies up
                    money.color = new Color(money.color.r, money.color.g, money.color.b, Mathf.Clamp01(mk * 3f) * fade);
                    mglow.color = new Color(0.3f, 1f, 0.3f, 0.25f * Mathf.Clamp01(mk * 3f) * fade);
                    if (fade == 0f && !handed) { handed = true; HUD.FlyMoneyNow = true; HUD.HoldMoneyUntil = 0f; }
                }
                yield return null;
            }
            handed = false;
            Destroy(s.gameObject);
            running = null;
        }

        bool handed;
    }
}
