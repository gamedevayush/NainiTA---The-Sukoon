using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nainital
{
    /// <summary>
    /// The Naina Horizons teaser timeline's game actions (owner, 1 Dec 2026: "runtime pe functions ke liye events call..
    /// taaki main bhi edit krsku"). The Teaser object's SignalReceiver calls these from the timeline's signals; each
    /// signal's reaction lists them with their arguments in the Inspector, so a shot is changed there, not in code.
    /// Never runs in the game: the Teaser object is inactive and its director does not play on awake; only the editor's
    /// Teaser.PlayTimeline / RecTimeline switch it on.
    ///   Hour(6.42)                 the clock, held there (6:25 = the pink sunrise sky)
    ///   Busy(true)                 a full town whatever the hour (crowd and traffic at the evening peak)
    ///   Crowd(40)                  40 walkers (and some traffic) at once round the player - at a cut
    ///   PlayerAt("x,z,fx,fz")      the player on the ground at x,z, facing fx,fz (out of a car first)
    ///   Walk("0,1")                the move stick held (walking: direction; in a car: steer, throttle); Stop()
    ///   Car("GAADI")               a car cheat in front of him and he gets in (licence given)
    ///   TurnToCamera(0.6)          he turns round to face the camera over 0.6 s
    ///   MenuHover(2.2)             a mouse arrow glides over the main menu's items, hovering them; MenuContinue()
    ///   Hud(false)                 the HUD hidden (the menu stays)
    ///   Title("NAINA|HORIZONS|FOLLOW KARO")  the name over the picture; TitleOff(); FadeOut(0.6)
    /// </summary>
    public class TeaserActions : MonoBehaviour
    {
        bool hudOff;
        Canvas own;
        Text titleA, titleB, titleC;
        Image black;
        float titleAt = -1f, fadeFrom = -1f, fadeLen = 0.6f;

        static readonly CultureInfo CI = CultureInfo.InvariantCulture;
        static float[] Nums(string s)
        {
            var p = s.Split(',');
            var r = new float[p.Length];
            for (int i = 0; i < p.Length; i++) float.TryParse(p[i].Trim(), NumberStyles.Float, CI, out r[i]);
            return r;
        }

        static void Log(string what, object v) => Debug.Log($"[Nainital] teaser action {Time.time:F2} {what} {v}");

        void OnDisable()
        {
            GameInput.TouchMove = Vector2.zero;
            TownClock.CrowdOverride = TownClock.TrafficOverride = -1f;
            if (hudOff) { hudOff = false; ShowHud(true); }
        }

        // ---- the world ----
        public void Hour(float h)
        {
            Log("Hour", h);
            var d = DayNightCycle.Instance;
            if (!d) return;
            d.timeOfDay = h;
            d.paused = true;
            d.Apply();
        }

        public void Busy(bool on)
        {
            Log("Busy", on);
            TownClock.CrowdOverride = on ? 1f : -1f;
            TownClock.TrafficOverride = on ? 1f : -1f;
            if (on && WeatherSystem.Instance) WeatherSystem.Instance.current = WeatherSystem.Kind.Clear;
            var pm = PedestrianManager.Instance;
            var tm = FindAnyObjectByType<TrafficManager>();
            if (on)
            {
                if (pm) { pm.maxPeds = 120; pm.maxBrowsers = 30; pm.spawnMin = 6f; pm.spawnMax = 60f; pm.groupChance = 0.5f; }
                if (tm) { tm.maxCars = 30; tm.maxBikes = 16; tm.spawnMin = 15f; tm.spawnMax = 110f; }
            }
        }

        public void Crowd(int n)
        {
            Log("Crowd", n);
            if (PedestrianManager.Instance) PedestrianManager.Instance.FillNow(n);
            var tm = FindAnyObjectByType<TrafficManager>();
            if (tm) tm.Burst(Mathf.Max(1, n / 8));
        }

        // ---- the player ----
        public void PlayerAt(string xzfxfz)
        {
            Log("PlayerAt", xzfxfz);
            var v = Nums(xzfxfz);
            var p = PlayerController.Instance;
            if (!p || v.Length < 2) return;
            GameInput.TouchMove = Vector2.zero;
            Vector3 at = StoryWalker.Ground(new Vector3(v[0], 2000f, v[1])) + Vector3.up * 0.2f;
            if (p.CurrentMode == PlayerController.Mode.Vehicle) p.ExitVehicle(at);
            p.GetComponent<CharacterMotor>().Teleport(at);
            if (v.Length >= 4)
            {
                Vector3 d = new Vector3(v[2] - v[0], 0f, v[3] - v[1]);
                if (d.sqrMagnitude > 0.01f) p.transform.rotation = Quaternion.LookRotation(d.normalized);
            }
            Physics.SyncTransforms();
            if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SnapBehind();
        }

        public void Walk(string xy)
        {
            Log("Walk", xy);
            var v = Nums(xy);
            GameInput.TouchMove = v.Length >= 2 ? new Vector2(v[0], v[1]) : Vector2.up;
        }

        public void Stop() { Log("Stop", ""); GameInput.TouchMove = Vector2.zero; }

        public void Car(string cheat)
        {
            Log("Car", cheat);
            var p = PlayerController.Instance;
            if (!p) return;
            CheatCodes.Run("LICENCE");
            CheatCodes.Run(string.IsNullOrEmpty(cheat) ? "GAADI" : cheat);
            CarController best = null;
            float bd = 25f;
            foreach (var c in FindObjectsByType<CarController>(FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(c.transform.position, p.transform.position);
                if (d < bd) { bd = d; best = c; }
            }
            if (best) best.Interact(p);
        }

        public void TurnToCamera(float seconds) => StartCoroutine(Turn(Mathf.Max(0.05f, seconds)));

        IEnumerator Turn(float s)
        {
            var p = PlayerController.Instance;
            var cam = Camera.main;
            if (!p || !cam) yield break;
            Quaternion a = p.transform.rotation;
            Vector3 d = cam.transform.position - p.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) yield break;
            Quaternion b = Quaternion.LookRotation(d.normalized);
            var tpc = ThirdPersonCamera.Instance;
            bool was = tpc && tpc.enabled;
            Vector3 cp = cam.transform.position; Quaternion cr = cam.transform.rotation;
            if (tpc) tpc.enabled = false;   // the camera holds still while he turns to it
            for (float t = 0f; t < s; t += Time.deltaTime)
            {
                p.transform.rotation = Quaternion.Slerp(a, b, Mathf.SmoothStep(0f, 1f, t / s));
                cam.transform.SetPositionAndRotation(cp, cr);
                yield return null;
            }
            p.transform.rotation = b;
            yield return new WaitForSeconds(1.2f);
            if (tpc) tpc.enabled = was;
        }

        // ---- the menu ----
        public void MenuHover(float seconds) => StartCoroutine(Hover(Mathf.Max(0.3f, seconds)));

        public void MenuContinue() { if (FrontEnd.Instance) FrontEnd.Instance.TeaserContinue(); }

        IEnumerator Hover(float s)
        {
            var cv = Own();
            var img = new GameObject("Arrow", typeof(RawImage)).GetComponent<RawImage>();
            img.transform.SetParent(cv.transform, false);
            img.raycastTarget = false;
            img.texture = TeaserRecorder.Arrow();
            var cur = img.rectTransform;
            cur.anchorMin = cur.anchorMax = Vector2.zero;
            cur.pivot = new Vector2(0.04f, 0.97f);
            cur.sizeDelta = new Vector2(24, 36) * (Mathf.Min(Screen.width, Screen.height) / 1080f) * 1.3f;
            var st = GameObject.Find("Stats");   // the money / missions chip: not for the teaser
            if (st) st.SetActive(false);
            Vector2 At(string item, float fx)
            {
                var t = GameObject.Find(item);
                if (!t) return new Vector2(Screen.width * 0.5f, Screen.height * 0.45f);
                var c = new Vector3[4];
                ((RectTransform)t.transform).GetWorldCorners(c);
                return new Vector2(Mathf.Lerp(c[0].x, c[2].x, fx), (c[0].y + c[2].y) * 0.5f);
            }
            float[] kt = { 0f, 0.30f, 0.48f, 0.66f, 0.82f, 1f };
            GameObject hovered = null;
            for (float t = 0f; t <= s; t += Time.deltaTime)
            {
                Vector2[] keys =
                {
                    new Vector2(Screen.width * 0.82f, Screen.height * 0.30f),
                    At("Item_NEW GAME", 0.62f), At("Item_NEW GAME", 0.55f),
                    At("Item_SETTINGS", 0.50f), At("Item_CREDITS", 0.42f), At("Item_CREDITS", 0.38f),
                };
                float u = t / s;
                int k = 0;
                while (k < kt.Length - 2 && u > kt[k + 1]) k++;
                Vector2 pos = Vector2.Lerp(keys[k], keys[k + 1], Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(kt[k], kt[k + 1], u)));
                cur.anchoredPosition = pos;
                GameObject over = null;
                foreach (var tb in FindObjectsByType<TapButton>(FindObjectsSortMode.None))
                    if (tb.isActiveAndEnabled && tb.name.StartsWith("Item_") && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)tb.transform, pos, null)) { over = tb.gameObject; break; }
                if (over != hovered)
                {
                    var ev = new PointerEventData(EventSystem.current) { position = pos };
                    if (hovered) ExecuteEvents.Execute(hovered, ev, ExecuteEvents.pointerExitHandler);
                    if (over) ExecuteEvents.Execute(over, ev, ExecuteEvents.pointerEnterHandler);
                    hovered = over;
                }
                yield return null;
            }
            if (hovered) ExecuteEvents.Execute(hovered, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);
            Destroy(img.gameObject);
        }

        // ---- the screen ----
        public void Hud(bool on) { hudOff = !on; ShowHud(on); }

        void LateUpdate()
        {
            if (hudOff) ShowHud(false);
            if (titleAt >= 0f && own)
            {
                float a = Mathf.Clamp01((Time.time - titleAt) * 3f);
                titleA.color = new Color(titleA.color.r, titleA.color.g, titleA.color.b, a);
                titleB.color = new Color(titleB.color.r, titleB.color.g, titleB.color.b, a);
                titleC.color = new Color(titleC.color.r, titleC.color.g, titleC.color.b, Mathf.Clamp01((Time.time - titleAt - 0.4f) * 3f));
            }
            if (fadeFrom >= 0f && black) black.color = new Color(0, 0, 0, Mathf.Clamp01((Time.time - fadeFrom) / fadeLen));
        }

        void ShowHud(bool on)
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay || c == own) continue;
                if (c.GetComponentInParent<FrontEnd>() || c.GetComponentInParent<Boot>()) continue;
                if (c.enabled != on) c.enabled = on;
            }
        }

        Canvas Own()
        {
            if (own) return own;
            var go = new GameObject("TeaserScreen", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            own = go.GetComponent<Canvas>();
            own.renderMode = RenderMode.ScreenSpaceOverlay;
            own.sortingOrder = 32000;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1080, 1920);
            sc.matchWidthOrHeight = 0f;
            black = UiKit.FullImg("Black", go.transform, new Color(0, 0, 0, 0));
            black.raycastTarget = false;
            titleA = UiKit.Txt("Title", go.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(1060, 190), 150, TextAnchor.MiddleCenter, Aipan.Rice, true);
            titleB = UiKit.Txt("Sub", go.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 100), new Vector2(1060, 80), 58, TextAnchor.MiddleCenter, Aipan.Saffron, true);
            titleC = UiKit.Txt("Line", go.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1060, 70), 50, TextAnchor.MiddleCenter, Color.white, true);
            titleA.text = titleB.text = titleC.text = "";
            return own;
        }

        /// <summary>"NAINA|HORIZONS|FOLLOW KARO": the name, the line under it, an optional third line.</summary>
        public void Title(string s)
        {
            Log("Title", s);
            Own();
            var p = (s ?? "").Split('|');
            titleA.text = p.Length > 0 ? UiKit.Spaced(p[0].Trim(), 2) : "";
            titleB.text = p.Length > 1 ? UiKit.Spaced(p[1].Trim(), 1) : "";
            titleC.text = p.Length > 2 ? p[2].Trim() : "";
            titleAt = Time.time;
        }

        public void TitleOff() { if (own) { titleA.text = titleB.text = titleC.text = ""; } titleAt = -1f; }

        public void FadeOut(float seconds) { Own(); fadeLen = Mathf.Max(0.05f, seconds); fadeFrom = Time.time; }

        public void FadeClear() { fadeFrom = -1f; if (black) black.color = new Color(0, 0, 0, 0); }
    }
}
