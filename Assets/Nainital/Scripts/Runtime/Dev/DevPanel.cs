using UnityEngine;
using UnityEngine.InputSystem;

namespace Nainital
{
    /// <summary>
    /// Dev mode on the screen (owner, 2 Dec 2026: "ek on screen dev mode bnaado jisme time, weather and kuch presets ho..
    /// also enable driving ka bool usme"). F3 on a keyboard, or the cheat code DEV (also a button in the phone's cheat list).
    ///   Time: the hour, the clock running or held, its speed; the day of the year (the real sun: sunrise / sunset move)
    ///   Weather: Clear / Cloudy / Fog / Rain / RainFog at once, the automatic changes on or off
    ///   Sky: clouds, mackerel sky, monsoon drama, clouds on the hills - each on its own slider or "auto" (the weather's)
    ///   Presets: Sunrise Gold, Mackerel Morning, Clear Noon, Orange Sunset, Blue Hour, Night Mall, Monsoon Drama, Hill Mist,
    ///            Rain, Fog - and Auto (everything back to the game's own)
    ///   Game: drive anything (no licence, the story's "no vehicles" too), the HUD, a busy town, graphics quality
    /// </summary>
    public class DevPanel : MonoBehaviour
    {
        public static DevPanel Instance { get; private set; }
        public static bool Open { get; private set; }
        Vector2 scroll;
        GUIStyle head, small, btn, btnOn, tog;
        bool hudOff, busy;
        string jumpAsk;   // the mission picked under MISSION SE SHURU, waiting for Yes
        int pedsWas = -1, carsWas, bikesWas;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Instance || !Object.FindFirstObjectByType<PlayerController>()) return;
            new GameObject("Dev panel").AddComponent<DevPanel>();
        }

        void Awake() => Instance = this;

        public static void Toggle()
        {
            if (!Instance) new GameObject("Dev panel").AddComponent<DevPanel>();
            Open = !Open;
            GameInput.UiBlocking = Open || FrontEnd.MenuOpen;
            if (Open) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame) Toggle();
            if (Open && kb != null && kb.escapeKey.wasPressedThisFrame) Toggle();
            if (hudOff) ShowHud(false);
        }

        // ------------------------------------------------------------------ the pieces it moves
        static WeatherSystem W => WeatherSystem.Instance;
        static DayNightCycle D => DayNightCycle.Instance;

        static void Hour(float h) { var d = D; if (!d) return; d.timeOfDay = Mathf.Repeat(h, 24f); d.Apply(); }

        static void Weather(WeatherSystem.Kind k) { if (W) { W.autoCycle = false; W.SetNow(k); } }

        static void Sky(float cloud, float alto, float drama, float hill)
        {
            if (!W) return;
            W.cloudOverride = cloud; W.altoOverride = alto; W.dramaOverride = drama; W.hillOverride = hill;
        }

        static void Preset(float hour, WeatherSystem.Kind k, float cloud, float alto, float drama, float hill)
        {
            Weather(k);
            Sky(cloud, alto, drama, hill);
            if (D) D.paused = true;
            Hour(hour);
        }

        /// <summary>A preset by its name on the panel (the bridge: call SkyTest.Preset, arg the name).</summary>
        public static bool ApplyPreset(string name)
        {
            var C = WeatherSystem.Kind.Clear; var Cl = WeatherSystem.Kind.Cloudy;
            switch (name.Trim().ToLowerInvariant())
            {
                case "sunrise gold": Preset(6.35f, C, 0.45f, 0.55f, 0f, 0.25f); return true;
                case "mackerel morning": Preset(7.3f, C, 0.3f, 0.85f, 0f, 0.15f); return true;
                case "clear noon": Preset(12f, C, 0.3f, 0f, 0f, 0f); return true;
                case "orange sunset": Preset(17.5f, C, 0.45f, 0.35f, 0f, 0.1f); return true;
                case "blue hour": Preset(18.15f, C, 0.35f, 0.3f, 0f, 0.1f); return true;
                case "night mall": Preset(20.5f, C, 0.3f, 0f, 0f, 0f); return true;
                case "monsoon drama": Preset(16.6f, Cl, 0.8f, 0f, 0.9f, 0.7f); return true;
                case "hill mist": Preset(8.6f, Cl, 0.7f, 0f, 0.35f, 1f); return true;
                case "rain": Preset(14f, WeatherSystem.Kind.Rain, 1f, 0f, 0.7f, 0.85f); return true;
                case "fog": Preset(9f, WeatherSystem.Kind.Fog, 0.65f, 0f, 0.2f, 1f); return true;
                case "auto": Auto(); return true;
            }
            return false;
        }

        static void Auto()
        {
            Sky(-1f, -1f, -1f, -1f);
            if (W) W.autoCycle = true;
            if (D) D.paused = false;
        }

        void Busy(bool on)
        {
            busy = on;
            TownClock.CrowdOverride = TownClock.TrafficOverride = on ? 1f : -1f;
            var pm = PedestrianManager.Instance;
            var tm = FindAnyObjectByType<TrafficManager>();
            if (on)
            {
                if (pm) { pedsWas = pm.maxPeds; pm.maxPeds = Application.isMobilePlatform ? 40 : 110; }
                if (tm) { carsWas = tm.maxCars; bikesWas = tm.maxBikes; tm.maxCars = Application.isMobilePlatform ? 12 : 30; tm.maxBikes = Application.isMobilePlatform ? 6 : 16; }
            }
            else if (pedsWas >= 0)
            {
                if (pm) pm.maxPeds = pedsWas;
                if (tm) { tm.maxCars = carsWas; tm.maxBikes = bikesWas; }
            }
        }

        static void ShowHud(bool on)
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                if (c.GetComponentInParent<FrontEnd>() || c.GetComponentInParent<Boot>() || c.GetComponentInParent<TeaserActions>()) continue;
                if (c.enabled != on) c.enabled = on;
            }
        }

        // ------------------------------------------------------------------ the panel
        void Styles(float s)
        {
            if (head == null)
            {
                head = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
                small = new GUIStyle(GUI.skin.label) { wordWrap = true };
                btn = new GUIStyle(GUI.skin.button);
                btnOn = new GUIStyle(GUI.skin.button);
                btnOn.normal.textColor = btnOn.hover.textColor = new Color(1f, 0.75f, 0.2f);
                btnOn.fontStyle = FontStyle.Bold;
                tog = new GUIStyle(GUI.skin.toggle);
            }
            head.fontSize = Mathf.RoundToInt(24 * s);
            small.fontSize = btn.fontSize = btnOn.fontSize = tog.fontSize = Mathf.RoundToInt(19 * s);
            head.normal.textColor = new Color(1f, 0.75f, 0.2f);
        }

        float Slider(string name, float v, float min, float max, float s, string shown = null)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(name + "  " + (shown ?? v.ToString("0.00")), small, GUILayout.Width(190 * s));
            v = GUILayout.HorizontalSlider(v, min, max, GUILayout.Height(24 * s));
            GUILayout.EndHorizontal();
            return v;
        }

        /// <summary>A slider with an "auto" box: below 0 = the weather's own value.</summary>
        float Override(string name, float v, float now, float s)
        {
            GUILayout.BeginHorizontal();
            bool auto = v < 0f;
            bool a2 = GUILayout.Toggle(auto, "auto", tog, GUILayout.Width(70 * s));
            if (a2 != auto) v = a2 ? -1f : Mathf.Clamp01(now);
            GUILayout.Label(name + "  " + (v < 0f ? now.ToString("0.00") : v.ToString("0.00")), small, GUILayout.Width(170 * s));
            float shown = v < 0f ? now : v;
            float nv = GUILayout.HorizontalSlider(shown, 0f, 1f, GUILayout.Height(24 * s));
            if (!Mathf.Approximately(nv, shown)) v = nv;
            GUILayout.EndHorizontal();
            return v;
        }

        static string HM(float h) { int m = Mathf.RoundToInt(h * 60f) % 1440; return $"{m / 60:00}:{m % 60:00}"; }

        void OnGUI()
        {
            if (!Open) return;
            float s = Mathf.Max(1f, Screen.height / (Application.isMobilePlatform ? 640f : 1000f));
            Styles(s);
            var area = new Rect(12 * s, 12 * s, Mathf.Min(640 * s, Screen.width - 24 * s), Screen.height - 24 * s);
            GUI.color = new Color(0, 0, 0, 0.78f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(area.x + 10 * s, area.y + 8 * s, area.width - 20 * s, area.height - 16 * s));
            GUILayout.BeginHorizontal();
            GUILayout.Label("DEV MODE  (F3 / DEV)", head);
            if (GUILayout.Button("Close", btn, GUILayout.Width(130 * s), GUILayout.Height(34 * s))) Toggle();
            GUILayout.EndHorizontal();
            scroll = GUILayout.BeginScrollView(scroll);

            var d = D;
            if (d)
            {
                GUILayout.Label("TIME", head);
                float h = Slider("Time", d.timeOfDay, 0f, 24f, s, HM(d.timeOfDay));
                if (!Mathf.Approximately(h, d.timeOfDay)) Hour(h);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("-1 h", btn, GUILayout.Height(34 * s))) Hour(d.timeOfDay - 1f);
                if (GUILayout.Button("-10 min", btn, GUILayout.Height(34 * s))) Hour(d.timeOfDay - 1f / 6f);
                if (GUILayout.Button("+10 min", btn, GUILayout.Height(34 * s))) Hour(d.timeOfDay + 1f / 6f);
                if (GUILayout.Button("+1 h", btn, GUILayout.Height(34 * s))) Hour(d.timeOfDay + 1f);
                GUILayout.EndHorizontal();
                d.paused = !GUILayout.Toggle(!d.paused, "Clock running", tog);
                d.minutesPerDay = Slider("One day = min", d.minutesPerDay, 2f, 120f, s, d.minutesPerDay.ToString("0"));
                d.SunTimes(out float rise, out float set);
                var date = new System.DateTime(2026, 1, 1).AddDays(d.dayOfYear - 1);
                int doy = Mathf.RoundToInt(Slider("Day", d.dayOfYear, 1f, 365f, s, date.ToString("d MMM")));
                if (doy != d.dayOfYear) { d.dayOfYear = doy; d.Apply(); }
                GUILayout.Label($"Sun: rises {HM(rise)}, sets {HM(set)}  (Nainital, real)", small);
            }

            var w = W;
            if (w)
            {
                GUILayout.Space(8 * s);
                GUILayout.Label("WEATHER", head);
                GUILayout.BeginHorizontal();
                foreach (WeatherSystem.Kind k in System.Enum.GetValues(typeof(WeatherSystem.Kind)))
                    if (GUILayout.Button(k.ToString(), w.current == k ? btnOn : btn, GUILayout.Height(36 * s))) Weather(k);
                GUILayout.EndHorizontal();
                w.autoCycle = GUILayout.Toggle(w.autoCycle, "Weather changes by itself", tog);

                GUILayout.Space(8 * s);
                GUILayout.Label("SKY", head);
                w.cloudOverride = Override("Clouds", w.cloudOverride, w.Cloud, s);
                w.altoOverride = Override("Mackerel", w.altoOverride, w.Alto, s);
                w.dramaOverride = Override("Drama", w.dramaOverride, w.Drama, s);
                w.hillOverride = Override("Clouds on the hills", w.hillOverride, w.Hill, s);
            }

            GUILayout.Space(8 * s);
            GUILayout.Label("PRESETS", head);
            void Row(string a, System.Action fa, string b, System.Action fb)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(a, btn, GUILayout.Height(40 * s))) fa();
                if (b != null && GUILayout.Button(b, btn, GUILayout.Height(40 * s))) fb();
                GUILayout.EndHorizontal();
            }
            string[] names = { "Sunrise Gold", "Mackerel Morning", "Clear Noon", "Orange Sunset", "Blue Hour", "Night Mall", "Monsoon Drama", "Hill Mist", "Rain", "Fog" };
            for (int k = 0; k < names.Length; k += 2) { string a = names[k], b = names[k + 1]; Row(a, () => ApplyPreset(a), b, () => ApplyPreset(b)); }
            Row("AUTO (the game's own)", Auto, null, null);

            GUILayout.Space(8 * s);
            GUILayout.Label("GAME", head);
            StoryRules.DevDrive = GUILayout.Toggle(StoryRules.DevDrive, "Drive anything (no licence / story lock)", tog);
            bool hud = GUILayout.Toggle(!hudOff, "Show HUD", tog);
            if (hud == hudOff) { hudOff = !hud; ShowHud(hud); }
            bool b2 = GUILayout.Toggle(busy, "Crowd (busy town: people, vehicles)", tog);
            if (b2 != busy) Busy(b2);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Graphics", small, GUILayout.Width(100 * s));
            for (int q = 0; q < 3; q++)
                if (GUILayout.Button(GameSettings.QualityName(q), GameSettings.Quality == q ? btnOn : btn, GUILayout.Height(36 * s))) GameSettings.Quality = q;
            GUILayout.EndHorizontal();

            // owner, 4 Dec 2026: "custom mission set krne ka option aaye..mtlb uske aage se shuru hoga" (StoryJump)
            GUILayout.Space(8 * s);
            GUILayout.Label("MISSION SE SHURU (story)", head);
            var chain = StoryMissions.Chain;
            if (chain.Count == 0) GUILayout.Label("Missions abhi bane nahi - thodi der mein", small);
            else if (jumpAsk != null)
            {
                Mission m = null;
                foreach (var c in chain) if (c.id == jumpAsk) m = c;
                GUILayout.Label($"{StoryJump.Label(jumpAsk)} {(m != null ? m.title : "")} se shuru? Pehle ke missions done ho jaayenge, ye aur aage ke reset (is save mein).", small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Haan, shuru karo", btnOn, GUILayout.Height(44 * s)))
                {
                    string why = StoryJump.To(jumpAsk);
                    jumpAsk = null;
                    if (why != null) GameEvents.ShowToast(why, 4f); else Toggle();
                }
                if (GUILayout.Button("Nahi", btn, GUILayout.Height(44 * s))) jumpAsk = null;
                GUILayout.EndHorizontal();
            }
            else
            {
                var next = StoryMissions.Next;
                for (int k = 0; k < chain.Count; k += 2)
                {
                    GUILayout.BeginHorizontal();
                    for (int j = k; j < k + 2 && j < chain.Count; j++)
                    {
                        var m = chain[j];
                        string mark = GameState.IsDone(m.id) ? "  (done)" : m == next ? "  (abhi)" : "";
                        if (GUILayout.Button(StoryJump.Label(m.id) + " " + m.title + mark, m == next ? btnOn : btn, GUILayout.Height(40 * s))) jumpAsk = m.id;
                    }
                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
