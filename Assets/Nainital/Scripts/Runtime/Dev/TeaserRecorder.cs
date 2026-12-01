using System.Collections;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nainital
{
    /// <summary>
    /// The Naina Horizons teaser (owner, 1 Dec 2026): records the Game view (with its UI) frame by frame into an mp4.
    /// Time.captureFramerate keeps the game's clock in step with the frames, so the clip is smooth however slowly
    /// the frames render. menuCursor: a drawn mouse arrow glides over the main menu items and hovers them (real
    /// pointer-enter / exit events, so the items light up as they do for the mouse). hideHud: the HUD canvases are
    /// off while recording. Driven by the editor's Teaser class through the bridge.
    /// </summary>
    public class TeaserRecorder : MonoBehaviour
    {
        public static TeaserRecorder Running;
        public static string Progress = "";
        public string file, ffmpeg = "ffmpeg";
        public float seconds = 4f;
        public int fps = 30;
        public bool menuCursor, hideHud;
        public System.Action onStart;   // called on the first recorded frame (the editor starts the timeline)
        public bool waitMenu;            // wait till the main menu is up (and 1 s more for its items to come in)
        public System.Action onDone;   // after the file is written (the editor muxes the voice in)

        RectTransform cursor;
        GameObject hovered;
        Vector2[] keys;
        Canvas[] hidden;

        IEnumerator Start()
        {
            Running = this;
            if (waitMenu)
            {
                Progress = "waiting for the menu";
                while (!GameObject.Find("Item_NEW GAME")) yield return null;
                for (float t = 0f; t < 1.2f; t += Time.unscaledDeltaTime) yield return null;
            }
            onStart?.Invoke();
            Time.captureFramerate = fps;
            if (hideHud)
            {
                var list = new System.Collections.Generic.List<Canvas>();
                foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    if (c.isRootCanvas && c.enabled && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.enabled = false; list.Add(c); }
                hidden = list.ToArray();
            }
            if (menuCursor) { MakeCursor(); var st = GameObject.Find("Stats"); if (st) st.SetActive(false); }
            yield return new WaitForEndOfFrame();

            Process ff = null;
            System.IO.Stream bs = null;
            int n = Mathf.RoundToInt(seconds * fps);
            for (int i = 0; i < n; i++)
            {
                if (menuCursor) MoveCursor(i / (float)(n - 1));
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                if (ff == null)
                {
                    string pf = tex.format == TextureFormat.RGB24 ? "rgb24" : tex.format == TextureFormat.BGRA32 ? "bgra" : "rgba";
                    ff = Process.Start(new ProcessStartInfo(ffmpeg,
                        $"-y -loglevel error -f rawvideo -pix_fmt {pf} -s {tex.width}x{tex.height} -r {fps} -i - -vf vflip -c:v libx264 -preset medium -crf 15 -pix_fmt yuv420p -movflags +faststart \"{file}\"")
                    { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
                    bs = ff.StandardInput.BaseStream;
                }
                var raw = tex.GetRawTextureData();
                bs.Write(raw, 0, raw.Length);
                Destroy(tex);
                Progress = $"{file}: {i + 1}/{n}";
            }
            bs.Close();
            ff.WaitForExit();
            Time.captureFramerate = 0;
            if (hidden != null) foreach (var c in hidden) if (c) c.enabled = true;
            if (cursor) Destroy(cursor.root.gameObject);
            if (hovered) ExecuteEvents.Execute(hovered, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);
            Progress = "done " + file;
            UnityEngine.Debug.Log("[Nainital] teaser: wrote " + file + " (ffmpeg exit " + ff.ExitCode + ")");
            try { onDone?.Invoke(); } catch (System.Exception e) { UnityEngine.Debug.LogException(e); }
            Running = null;
            Destroy(gameObject);
        }

        void MakeCursor()
        {
            var go = new GameObject("TeaserCursor", typeof(Canvas));
            var cv = go.GetComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = 32760;
            var img = new GameObject("Arrow", typeof(RawImage)).GetComponent<RawImage>();
            img.transform.SetParent(go.transform, false);
            img.raycastTarget = false;
            img.texture = Arrow();
            cursor = img.rectTransform;
            float s = Screen.height / 1080f;
            cursor.sizeDelta = new Vector2(24, 36) * s * 1.15f;
            cursor.pivot = new Vector2(0.04f, 0.97f);
            cursor.anchorMin = cursor.anchorMax = Vector2.zero;

            Vector2 At(string item, float fx)
            {
                var t = GameObject.Find(item);
                if (!t) return new Vector2(Screen.width * 0.5f, Screen.height * 0.4f);
                var r = (RectTransform)t.transform;
                var c = new Vector3[4];
                r.GetWorldCorners(c);   // overlay canvas: world corners are screen pixels
                return new Vector2(Mathf.Lerp(c[0].x, c[2].x, fx), (c[0].y + c[2].y) * 0.5f);
            }
            keys = new[]
            {
                new Vector2(Screen.width * 0.82f, Screen.height * 0.30f),
                At("Item_NEW GAME", 0.62f),
                At("Item_NEW GAME", 0.55f),
                At("Item_SETTINGS", 0.50f),
                At("Item_CREDITS", 0.42f),
                At("Item_CREDITS", 0.38f),
            };
        }

        void MoveCursor(float t)
        {
            // key times: glide in, rest on NEW GAME, down through SETTINGS to CREDITS, rest there
            float[] kt = { 0f, 0.30f, 0.48f, 0.66f, 0.82f, 1f };
            int k = 0;
            while (k < kt.Length - 2 && t > kt[k + 1]) k++;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(kt[k], kt[k + 1], t));
            Vector2 p = Vector2.Lerp(keys[k], keys[k + 1], u);
            cursor.anchoredPosition = p;

            GameObject over = null;
            foreach (var tb in FindObjectsByType<TapButton>(FindObjectsSortMode.None))
            {
                if (!tb.isActiveAndEnabled || !tb.name.StartsWith("Item_")) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)tb.transform, p, null)) { over = tb.gameObject; break; }
            }
            if (over == hovered) return;
            var ev = new PointerEventData(EventSystem.current) { position = p };
            if (hovered) ExecuteEvents.Execute(hovered, ev, ExecuteEvents.pointerExitHandler);
            if (over) ExecuteEvents.Execute(over, ev, ExecuteEvents.pointerEnterHandler);
            hovered = over;
        }

        /// <summary>A white arrow with a black edge, like the Windows pointer (24 x 36).</summary>
        public static Texture2D Arrow()
        {
            const int W = 48, H = 72;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            // outline polygon in a 12 x 18 grid, y down
            Vector2[] poly = { new(0, 0), new(0, 15.5f), new(3.6f, 12.2f), new(6.2f, 17.6f), new(8.4f, 16.6f), new(5.9f, 11.4f), new(10.6f, 11.4f) };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = new Vector2((x + 0.5f) / 4f, (y + 0.5f) / 4f);
                    float d = Dist(poly, p);
                    bool inside = Inside(poly, p);
                    Color c = Color.clear;
                    if (inside) c = d > 0.7f ? Color.white : Color.black;
                    else if (d < 0.25f) c = new Color(0, 0, 0, 1f - d / 0.25f);
                    tex.SetPixel(x, H - 1 - y, c);
                }
            tex.Apply();
            return tex;
        }

        static bool Inside(Vector2[] q, Vector2 p)
        {
            bool r = false;
            for (int i = 0, j = q.Length - 1; i < q.Length; j = i++)
                if ((q[i].y > p.y) != (q[j].y > p.y) && p.x < (q[j].x - q[i].x) * (p.y - q[i].y) / (q[j].y - q[i].y) + q[i].x) r = !r;
            return r;
        }

        static float Dist(Vector2[] q, Vector2 p)
        {
            float best = 1e9f;
            for (int i = 0, j = q.Length - 1; i < q.Length; j = i++)
            {
                Vector2 a = q[j], b = q[i], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }
    }
}
