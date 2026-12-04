using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Nainital
{
    /// <summary>
    /// Looking through binoculars (bible 7.1 and 8.2): two round glasses on black, the world close up, turned with the mouse,
    /// the stick, WASD or a finger. What there is to find has to be held in the middle for a moment (a ring fills; after a few
    /// seconds an arrow points the way), then the view closes in on it. The steps of a mission put it together:
    ///   yield return Binoculars.Blink(() =&gt; Binoculars.Glass(eye, () =&gt; her));      // up
    ///   yield return Binoculars.Found();                                             // till he has her in the middle
    ///   yield return Binoculars.Pressed("Doorbeen hatao");                           // E / the button on a phone
    ///   yield return Binoculars.Blink(() =&gt; Binoculars.Bare(eye, () =&gt; there));      // the same place with the bare eye
    ///   yield return Binoculars.Blink(Binoculars.Close);                             // everything given back
    /// The camera, the HUD and the player always come back: Close, or by itself when the mission is over (passed, failed, given up).
    /// </summary>
    public class Binoculars : MonoBehaviour
    {
        const float SearchFov = 13f, BareFov = 32f, LockDeg = 2.1f, HoldFor = 1f, HelpAfter = 4f;

        static Binoculars inst;
        /// <summary>The view is up (through the glasses or the bare eye).</summary>
        public static bool Looking => inst && inst.on;
        /// <summary>Tests: finds what there is to find, and presses, by itself.</summary>
        public static bool Auto;

        bool on, glass, found, pressed, forMission;
        Vector3 eye;
        Func<Vector3> target;
        float yaw, pitch, fov, held, since;

        Camera cam;
        ThirdPersonCamera game;
        PlayerController player;
        PlayerInteractor hands;
        float fov0, near0;
        Volume still;

        Canvas canvas;
        Image mask, ring, button;
        Text guide, hint, label;
        float maskAspect;

        // ------------------------------------------------------------------ for the missions
        /// <summary>A blink: black, the change, light again.</summary>
        public static IEnumerator Blink(Action change)
        {
            var ui = StoryUI.Ensure();
            yield return ui.Fade(1f, 0.16f);
            change?.Invoke();
            yield return null;
            yield return ui.Fade(0f, 0.22f);
        }

        /// <summary>The glasses up at `eye`, looking `off` degrees beside what there is to find.</summary>
        public static void Glass(Vector3 eye, Func<Vector3> target, float off = 22f, string hint = null) => Make().Up(eye, target, true, off, hint);

        /// <summary>The same view with the bare eye: at `target`, steady.</summary>
        public static void Bare(Vector3 eye, Func<Vector3> target) => Make().Up(eye, target, false, 0f, null);

        /// <summary>Till he has it in the middle.</summary>
        public static IEnumerator Found() { while (Looking && !inst.found) yield return null; }

        /// <summary>Till he presses E (a phone: the button) - to take them down or put them up again.</summary>
        public static IEnumerator Pressed(string text)
        {
            if (!Looking) yield break;
            var b = inst;
            b.pressed = false;
            b.button.gameObject.SetActive(true);
            b.label.text = GameInput.TouchUI ? Loc.T(text) : GameInput.KeyName("E") + "  -  " + Loc.T(text);
            yield return null;   // (the press that led here does not count)
            for (float t = 0f; b.on && !b.pressed; t += Time.unscaledDeltaTime)
            {
                if (!FrontEnd.MenuOpen && GameInput.InteractPressed) break;
                if (Auto && t > 0.6f) break;
                yield return null;
            }
            b.button.gameObject.SetActive(false);
        }

        /// <summary>Down: the camera, the HUD and the player as they were.</summary>
        public static void Close() { if (inst && inst.on) inst.Down(); }

        // ------------------------------------------------------------------ up and down
        static Binoculars Make()
        {
            if (inst) return inst;
            var c = UiKit.Canvas("Binoculars", 840);   // under the story's subtitles (850)
            DontDestroyOnLoad(c.gameObject);
            UiKit.EnsureEventSystem(c.transform);
            inst = c.gameObject.AddComponent<Binoculars>();
            inst.Build(c);
            c.enabled = false;
            return inst;
        }

        void Build(Canvas c)
        {
            canvas = c;
            var root = c.transform;
            Vector2 mid = new Vector2(0.5f, 0.5f);
            mask = UiKit.FullImg("Glasses", root, Color.white);
            mask.raycastTarget = false;
            ring = UiKit.Img("Ring", root, mid, mid, Vector2.zero, new Vector2(120f, 120f), HudStyle.Marigold, HudStyle.RingSprite);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = 2;
            ring.raycastTarget = false;
            guide = UiKit.Txt("Arrow", root, mid, mid, Vector2.zero, new Vector2(90f, 90f), 60, TextAnchor.MiddleCenter, HudStyle.Marigold, true);
            guide.text = "▶";
            hint = UiKit.Txt("Hint", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(1100f, 60f), 34, TextAnchor.MiddleCenter, HudStyle.Ink, true);
            button = UiKit.Panel("Take down", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-60f, 60f), new Vector2(430f, 92f), HudStyle.GlassDeep);
            button.raycastTarget = true;
            button.gameObject.AddComponent<TapButton>().onClick = () => pressed = true;
            label = UiKit.Txt("Text", button.transform, mid, mid, Vector2.zero, new Vector2(410f, 80f), 32, TextAnchor.MiddleCenter, HudStyle.Marigold, true);
            button.gameObject.SetActive(false);
        }

        void Up(Vector3 at, Func<Vector3> what, bool through, float off, string words)
        {
            if (!on && !Take()) return;
            eye = at;
            target = what;
            glass = through;
            found = !through;
            held = since = 0f;
            canvas.enabled = true;   // (the bare eye too: its button)
            mask.enabled = ring.enabled = through;
            if (through) Shape();
            hint.text = string.IsNullOrEmpty(words) ? "" : Loc.T(words);
            ring.fillAmount = 0f;
            guide.enabled = false;
            button.gameObject.SetActive(false);
            Angles(what() - eye, out yaw, out pitch);
            if (through) { yaw += off; pitch -= Mathf.Min(4f, off * 0.2f); }   // beside it, a little over it: the hills first
            fov = through ? SearchFov : BareFov;
            Aim();
        }

        /// <summary>The camera from the game, the player's hands off the controls, people drawn far off too (the game leaves
        /// them out past 70-140 m), no motion blur (turning a close-up smears everything).</summary>
        bool Take()
        {
            cam = Camera.main;
            player = PlayerController.Instance;
            if (!cam || !player) return false;
            game = ThirdPersonCamera.Instance;
            if (game) game.enabled = false;
            hands = player.GetComponent<PlayerInteractor>();
            if (hands) hands.enabled = false;
            if (player.Rig) { player.Rig.speed = 0f; player.Rig.grounded = true; }
            player.enabled = false;
            fov0 = cam.fieldOfView;
            near0 = cam.nearClipPlane;
            cam.layerCullDistances = new float[32];
            if (HUD.Instance) HUD.Instance.SetAlpha(0f);
            if (!still)
            {
                still = new GameObject("Binoculars: no blur").AddComponent<Volume>();
                still.transform.SetParent(transform, false);
                still.isGlobal = true;
                still.priority = 30f;
                var p = ScriptableObject.CreateInstance<VolumeProfile>();
                p.Add<MotionBlur>(true).intensity.Override(0f);
                still.sharedProfile = p;
            }
            still.enabled = true;
            forMission = MissionManager.Instance && MissionManager.Instance.Active != null;
            return on = true;
        }

        void Down()
        {
            on = false;
            canvas.enabled = false;
            button.gameObject.SetActive(false);
            if (still) still.enabled = false;
            if (cam)
            {
                cam.fieldOfView = fov0 > 1f ? fov0 : 60f;
                cam.nearClipPlane = near0;
                GameSettings.ApplyCull(cam);
            }
            if (game) { game.enabled = true; game.SnapBehind(); game.pitch = 10f; }
            if (player) player.enabled = true;
            if (hands) hands.enabled = true;
            if (HUD.Instance && !Cutscene.Playing) HUD.Instance.SetAlpha(1f);
            target = null;
        }

        void OnDisable() { if (on) Down(); }

        // ------------------------------------------------------------------ each frame
        void LateUpdate()
        {
            if (!on) return;
            if (!cam || !player || target == null || (forMission && (!MissionManager.Instance || MissionManager.Instance.Active == null))) { Down(); return; }
            if (FrontEnd.MenuOpen) return;
            float dt = Time.unscaledDeltaTime;
            since += dt;
            Angles(target() - eye, out float ty, out float tp);
            float dy = Mathf.DeltaAngle(yaw, ty), dp = tp - pitch, miss = new Vector2(dy * Mathf.Cos(pitch * Mathf.Deg2Rad), dp).magnitude;
            if (found)
            {
                // he holds it: the view stays on it and comes closer
                float k = 1f - Mathf.Exp(-3f * dt);
                yaw += dy * k;
                pitch += dp * k;
                float close = Mathf.Clamp(2f * Mathf.Atan(1.7f / Mathf.Max(1f, (target() - eye).magnitude)) * Mathf.Rad2Deg, 2.6f, 9f);   // a person about half the view high
                fov = Mathf.Lerp(fov, glass ? close : BareFov * 0.62f, 1f - Mathf.Exp(-(glass ? 1.6f : 0.5f) * dt));
                ring.fillAmount = Mathf.MoveTowards(ring.fillAmount, 0f, dt * 3f);
                guide.enabled = false;
                hint.text = "";
            }
            else
            {
                Vector2 turn = Turn(dt) * (miss < 5f ? 0.65f : 1f);   // (a steadier hand near it)
                yaw += turn.x;
                pitch = Mathf.Clamp(pitch - turn.y, -60f, 60f);
                if (Auto && since > 1f) { yaw += dy * dt * 4f; pitch += dp * dt * 4f; }
                held = miss < LockDeg ? held + dt : Mathf.Max(0f, held - dt * 1.5f);
                ring.fillAmount = Mathf.Clamp01(held / HoldFor);
                if (held >= HoldFor) { found = true; Haptics.Selection(); }
                guide.enabled = since > HelpAfter && miss > LockDeg * 1.6f;
                if (guide.enabled)
                {
                    float a = Mathf.Atan2(-dp, dy);
                    guide.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 250f;
                    guide.rectTransform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                }
            }
            Aim();
        }

        /// <summary>The camera at the eye, turned as he holds it, with the small unsteadiness of a hand.</summary>
        void Aim()
        {
            float t = Time.unscaledTime, s = fov * (glass ? 0.011f : 0.004f);
            float nx = (Mathf.PerlinNoise(t * 0.7f, 1.3f) - 0.5f) * 2f * s, ny = (Mathf.PerlinNoise(2.1f, t * 0.8f) - 0.5f) * 2f * s;
            cam.transform.SetPositionAndRotation(eye, Quaternion.Euler(pitch + ny, yaw + nx, 0f));
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.12f;
        }

        Vector2 Turn(float dt)
        {
            Vector2 d = GameInput.Move * (46f * dt);
            var mouse = Mouse.current; var pad = Gamepad.current; var touch = Touchscreen.current;
            if (mouse != null) d += mouse.delta.ReadValue() * 0.11f;
            if (pad != null) d += pad.rightStick.ReadValue() * (150f * dt);
            if (touch != null && touch.primaryTouch.press.isPressed)
                d += touch.primaryTouch.delta.ReadValue() * (0.16f * (Screen.dpi > 0f ? Mathf.Clamp(420f / Screen.dpi, 0.5f, 1.5f) : 1f));
            d *= GameSettings.LookSpeed;
            if (GameSettings.InvertY) d.y = -d.y;
            return d * (fov / 60f * 2.4f);
        }

        static void Angles(Vector3 dir, out float yaw, out float pitch)
        {
            if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
            dir.Normalize();
            yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
        }

        /// <summary>Black with two round holes side by side, made for this screen's shape.</summary>
        void Shape()
        {
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            if (mask.sprite && Mathf.Abs(aspect - maskAspect) < 0.02f) return;
            maskAspect = aspect;
            int w = 720, h = Mathf.Max(64, Mathf.RoundToInt(w / aspect));
            float r = Mathf.Min(h * 0.47f, w * 0.29f), off = r * 0.62f;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - w * 0.5f) - off, dyy = y + 0.5f - h * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dyy * dyy);
                    float a = Mathf.Max(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(r - 4f, r, d)), 0.5f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(r * 0.82f, r, d)));
                    px[y * w + x] = new Color32(0, 0, 0, (byte)(a * 255f));
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            if (mask.sprite) { Destroy(mask.sprite.texture); Destroy(mask.sprite); }
            mask.sprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f));
        }

        // ------------------------------------------------------------------ the stand, and a place she can be seen on
        static int Solid => ~((1 << 2) | (1 << 4) | (1 << 8) | (1 << 9) | (1 << VehicleFactory.VehicleLayer));

        /// <summary>A viewpoint's binoculars on a post, facing `face`. The eye's place (just ahead of the glasses) comes back; he
        /// stands behind them. Gone when the mission ends.</summary>
        public static Vector3 Stand(Vector3 at, Vector3 face)
        {
            face.y = 0f;
            face = face.sqrMagnitude > 1e-4f ? face.normalized : Vector3.forward;
            Vector3 f = StoryKit.Floor(at), right = new Vector3(face.z, 0f, -face.x);
            StoryKit.Box(f, new Vector3(0.46f, 0.05f, 0.46f), face, Pal.StoneGrey);
            StoryKit.Box(f, new Vector3(0.08f, 1.26f, 0.08f), face, Pal.IronBlack, true);
            StoryKit.Box(f + Vector3.up * 1.26f, new Vector3(0.26f, 0.05f, 0.14f), face, Pal.IronBlack);
            foreach (float s in new[] { -1f, 1f })
                StoryKit.Box(f + Vector3.up * 1.30f + right * (0.08f * s), new Vector3(0.11f, 0.11f, 0.36f), face, Pal.JacketGreen);
            return f + Vector3.up * 1.5f + face * 0.32f;
        }

        struct Tree { public Vector3 at; public float r, low, top; }

        /// <summary>Ground a person can be seen on from `eye`, `min` to `max` m off: level, off the road, nothing in between (no
        /// house, no hill, no tree's crown), by a tree when there is one, rather towards `towards` (zero: anywhere).</summary>
        public static Vector3 SeenSpot(Vector3 eye, Vector3 towards, float min, float max)
        {
            towards.y = 0f;
            if (towards.sqrMagnitude > 1e-4f) towards.Normalize();
            var t = Terrain.activeTerrain;
            var trees = TreesNear(eye, max + 14f);
            Vector3 best = Vector3.zero;
            float bestScore = float.MinValue;
            // strict first; then any direction; then trees may be in the way
            for (int pass = 0; pass < 3 && bestScore == float.MinValue; pass++)
                for (float a = 0f; a < 360f; a += 6f)
                {
                    Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                    float lean = towards == Vector3.zero ? 0f : Vector3.Dot(dir, towards);
                    if (pass == 0 && towards != Vector3.zero && lean < 0.35f) continue;
                    for (float d = min; d <= max; d += 4f)
                    {
                        if (!Ground(eye + dir * d, t, out var at)) continue;
                        if (Physics.Linecast(eye, at + Vector3.up * 1.5f, Solid, QueryTriggerInteraction.Ignore)
                            || Physics.Linecast(eye, at + Vector3.up * 0.7f, Solid, QueryTriggerInteraction.Ignore)) continue;
                        float nearTree = float.MaxValue;
                        bool hidden = false;
                        foreach (var tr in trees)
                        {
                            float td = Flat(tr.at - at);
                            nearTree = Mathf.Min(nearTree, td);
                            if (pass < 2 && (td < 1.3f || Hides(tr, eye, at + Vector3.up * 1.2f))) { hidden = true; break; }
                        }
                        if (hidden) continue;
                        float score = lean - Mathf.Abs(d - (min + max) * 0.5f) / Mathf.Max(1f, max - min) + (nearTree > 1.3f && nearTree < 6f ? 1.1f : 0f);
                        if (score > bestScore) { bestScore = score; best = at; }
                    }
                }
            if (bestScore > float.MinValue) return best;
            Vector3 q = eye + (towards == Vector3.zero ? Vector3.forward : towards) * min;
            Debug.LogWarning($"[Nainital] binoculars: no ground in view of {eye:F0}");
            return Ground(q, t, out var any) ? any : StoryWalker.Ground(q);
        }

        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        static bool Ground(Vector3 q, Terrain t, out Vector3 at)
        {
            at = q;
            float g = t ? t.SampleHeight(q) + t.transform.position.y : q.y - 1.5f;
            if (!Physics.Raycast(new Vector3(q.x, g + 40f, q.z), Vector3.down, out var hit, 70f, Solid, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < 0.82f || (t && Mathf.Abs(hit.point.y - g) > 0.9f)) return false;
            if (LakeArea.Contains(hit.point) && hit.point.y < LakeArea.WaterY + 0.3f) return false;
            if (RoadRoute.ReadyAny())
            {
                int k = RoadRoute.Nearest(hit.point, 10f);
                if (k >= 0 && Flat(RoadRoute.Pos(k) - hit.point) < RoadRoute.Width(k) * 0.5f + 0.8f) return false;
            }
            at = hit.point;
            return true;
        }

        /// <summary>The line from a to b goes through the tree's crown.</summary>
        static bool Hides(Tree tr, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a, ap = tr.at - a;
            ab.y = ap.y = 0f;
            float u = Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(1e-3f, ab.sqrMagnitude));
            if (u < 0.02f || (ap - ab * u).magnitude > tr.r) return false;
            float y = Mathf.Lerp(a.y, b.y, u);
            return y > tr.at.y + tr.low && y < tr.at.y + tr.top;
        }

        static List<Tree> TreesNear(Vector3 eye, float range)
        {
            var list = new List<Tree>();
            var tr = FindAnyObjectByType<TreeRenderer>();
            var f = tr ? tr.field : null;
            if (!f || f.data == null) return list;
            var d = f.data;
            for (int i = 0; i + 5 < d.Length; i += 6)
            {
                if (Mathf.Abs(d[i] - eye.x) > range || Mathf.Abs(d[i + 2] - eye.z) > range) continue;
                int type = Mathf.RoundToInt(d[i + 3]);
                var m = f.lod0 != null && type >= 0 && type < f.lod0.Length ? f.lod0[type] : null;
                float s = d[i + 4], top = m ? m.bounds.max.y * s : 9f * s, r = m ? Mathf.Max(m.bounds.extents.x, m.bounds.extents.z) * s : 2.2f * s;
                list.Add(new Tree { at = new Vector3(d[i], d[i + 1], d[i + 2]), r = r * 0.8f, low = top * 0.12f, top = top });
            }
            return list;
        }
    }
}
