using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nainital
{
    /// <summary>On-screen controls for phones: left joystick, right-side look pad (two fingers pinch to zoom), action
    /// buttons, and touch versions of the keyboard-only things - the map, the cheats (UDAAN jetpack, SAFAR places list,
    /// JEEVAN, AMAR) and the places list itself. While the jetpack is on, Jump / Block / Use read Upar / Neeche / Utro.</summary>
    public class TouchControls : MonoBehaviour
    {
        public static TouchControls Instance { get; private set; }
        HUD hud;
        Transform root;
        GameObject interactButton, cheatPanel, placesPanel;
        Text jumpLabel, blockLabel, useLabel;
        readonly List<GameObject> fightButtons = new List<GameObject>();   // on foot only: Run, Crouch (2 Dec 2026: no fight buttons)
        GameObject crouchButton;
        static Sprite icJump, icRun, icCrouch, icUse;
        bool wasFlying;
        static Sprite disc, ring, arrow;
        GameObject stickArea, driveGroup;
        Joystick stick;
        Text pedalHand;
        static float steerL, steerR, gas, brake;
        static readonly Color BtnFill = new Color(0.035f, 0.05f, 0.07f, 0.62f), BtnOn = new Color(0.12f, 0.55f, 0.50f, 0.80f);   // HudStyle glass; teal when held

        /// <summary>Anti-aliased disc, or a ring of the given thickness (fraction of the radius), as a UI sprite.</summary>
        static Sprite Round(int n, float thickness)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            float r = n * 0.5f - 1f;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - n * 0.5f) * (x + 0.5f - n * 0.5f) + (y + 0.5f - n * 0.5f) * (y + 0.5f - n * 0.5f));
                    float a = Mathf.Clamp01(r - d);
                    if (thickness > 0f) a *= Mathf.Clamp01(d - (r - r * thickness));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        /// <summary>A solid triangle pointing up (arrows on the driving buttons; rotated for the other directions).</summary>
        static Sprite Arrow(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float fy = (y + 0.5f) / n, fx = Mathf.Abs((x + 0.5f) / n - 0.5f);
                    float edge = (1f - fy) * 0.5f - fx;                       // inside the triangle when > 0
                    float a = Mathf.Clamp01(edge * n * 0.7f) * Mathf.Clamp01(fy * n * 0.7f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        static float SegDist(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay, wx = px - ax, wy = py - ay;
            float t = Mathf.Clamp01((wx * vx + wy * vy) / Mathf.Max(1e-6f, vx * vx + vy * vy));
            float dx = wx - vx * t, dy = wy - vy * t;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>A white icon of thick strokes (segments in 0..1 space, y up) and optional rings (cx, cy, r): the touch
        /// buttons' pictures (owner, 2 Dec 2026: "jump, run, interact ..and with icon").</summary>
        static Sprite Strokes(int n, float width, float[] segs, float[] rings = null, float[] dots = null)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            float w = width * n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float fx = (x + 0.5f) / n, fy = (y + 0.5f) / n, d = 9f;
                    for (int i = 0; i + 3 < segs.Length; i += 4) d = Mathf.Min(d, SegDist(fx, fy, segs[i], segs[i + 1], segs[i + 2], segs[i + 3]));
                    if (rings != null) for (int i = 0; i + 2 < rings.Length; i += 3) d = Mathf.Min(d, Mathf.Abs(Mathf.Sqrt((fx - rings[i]) * (fx - rings[i]) + (fy - rings[i + 1]) * (fy - rings[i + 1])) - rings[i + 2]));
                    float a = Mathf.Clamp01(w - d * n + 0.5f);
                    if (dots != null) for (int i = 0; i + 2 < dots.Length; i += 3) a = Mathf.Max(a, Mathf.Clamp01(dots[i + 2] * n - Mathf.Sqrt((fx - dots[i]) * (fx - dots[i]) + (fy - dots[i + 1]) * (fy - dots[i + 1])) * n + 0.5f));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        static void MakeIcons()
        {
            if (icJump) return;
            // jump: a chevron up over a ground line; run: a double chevron forward; crouch: a chevron down onto a line;
            // use: a ring round a dot (a hand that reaches)
            icJump = Strokes(96, 0.11f, new[] { 0.22f, 0.46f, 0.5f, 0.78f, 0.5f, 0.78f, 0.78f, 0.46f, 0.25f, 0.2f, 0.75f, 0.2f });
            icRun = Strokes(96, 0.11f, new[] { 0.2f, 0.25f, 0.45f, 0.5f, 0.45f, 0.5f, 0.2f, 0.75f, 0.5f, 0.25f, 0.75f, 0.5f, 0.75f, 0.5f, 0.5f, 0.75f });
            icCrouch = Strokes(96, 0.11f, new[] { 0.22f, 0.72f, 0.5f, 0.42f, 0.5f, 0.42f, 0.78f, 0.72f, 0.25f, 0.2f, 0.75f, 0.2f });
            icUse = Strokes(96, 0.09f, new float[0], new[] { 0.5f, 0.5f, 0.33f }, new[] { 0.5f, 0.5f, 0.12f });
        }

        /// <summary>A round button with a picture and a small word under it.</summary>
        GameObject IconHold(Transform parent, string label, Sprite icon, Vector2 pos, float size, System.Action down, System.Action up)
        {
            var img = hud.Img("Touch_" + label, parent, new Vector2(1, 0), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size), BtnFill);
            img.sprite = disc;
            var edge = hud.Img("Ring", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), new Color(1, 1, 1, 0.5f));
            edge.sprite = ring;
            edge.raycastTarget = false;
            var ic = hud.Img("Icon", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, size * 0.09f), new Vector2(size * 0.46f, size * 0.46f), new Color(1, 1, 1, 0.95f));
            ic.sprite = icon;
            ic.raycastTarget = false;
            var t = hud.Txt("Label", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -size * 0.29f), new Vector2(size, 30), size >= 150 ? 22 : 19, TextAnchor.MiddleCenter, Color.white);
            t.fontStyle = FontStyle.Bold;
            t.text = Loc.T(label);
            t.raycastTarget = false;
            labels.Add((t, label));
            var hb = img.gameObject.AddComponent<HoldButton>();
            hb.onDown = () => { Haptics.Selection(); down?.Invoke(); };
            hb.onUp = up;
            return img.gameObject;
        }

        /// <summary>A round hold button with an arrow instead of a word.</summary>
        GameObject Pedal(Transform parent, string name, Vector2 anchor, Vector2 pos, float size, float angle, System.Action down, System.Action up)
        {
            var img = hud.Img("Drive_" + name, parent, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size), BtnFill);
            img.sprite = disc;
            var edge = hud.Img("Ring", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), new Color(1, 1, 1, 0.5f));
            edge.sprite = ring;
            edge.raycastTarget = false;
            var ar = hud.Img("Arrow", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.42f, size * 0.42f), new Color(1, 1, 1, 0.92f));
            ar.sprite = arrow;
            ar.raycastTarget = false;
            ar.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
            var hb = img.gameObject.AddComponent<HoldButton>();
            hb.onDown = () => { img.color = BtnOn; down?.Invoke(); };
            hb.onUp = () => { img.color = BtnFill; up?.Invoke(); };
            return img.gameObject;
        }

        public void Build(HUD hud, Transform root)
        {
            Instance = this;
            Loc.Changed += Relabel;
            this.hud = hud;
            this.root = root;
            if (!disc) { disc = Round(160, 0f); ring = Round(160, 0.09f); arrow = Arrow(96); }
            // the radar goes up under the health bar: the bottom-left corner is the thumb's (the joystick)
            var radar = root.Find("Radar") as RectTransform;
            if (radar)
            {
                const float k = 0.82f;
                radar.anchorMin = radar.anchorMax = new Vector2(0, 1);
                radar.pivot = new Vector2(0, 1);
                radar.anchoredPosition = new Vector2(28, -28);
                radar.localScale = Vector3.one * k;
                float below = -28 - radar.sizeDelta.y * k - 10;
                var info = root.Find("AreaInfo") as RectTransform;   // the place / time card goes under it
                if (info)
                {
                    info.anchorMin = info.anchorMax = new Vector2(0, 1);
                    info.pivot = new Vector2(0, 1);
                    info.anchoredPosition = new Vector2(28, below);
                    info.localScale = Vector3.one * k;
                }
                var obj = root.Find("Objective") as RectTransform;   // the mission box moves right of it
                if (obj) obj.anchoredPosition = new Vector2(28 + radar.sizeDelta.x * k + 20, -28);
            }
            var speed = root.Find("Speed") as RectTransform;   // speedometer: bottom centre, clear of the steering buttons
            if (speed)
            {
                speed.anchorMin = speed.anchorMax = new Vector2(0.5f, 0f);
                speed.pivot = new Vector2(0.5f, 0f);
                speed.anchoredPosition = new Vector2(0, 20);
                speed.localScale = Vector3.one * 0.8f;
            }
            // a tap that moves a few pixels on a 500 dpi screen is still a tap, not a drag (the places list scrolls)
            if (EventSystem.current) EventSystem.current.pixelDragThreshold = Mathf.Max(10, Mathf.RoundToInt((Screen.dpi > 0 ? Screen.dpi : 320f) * 0.06f));

            // Look pad: right 60% of the screen, behind the buttons
            var look = hud.Img("LookPad", root, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(1250, 820), new Color(1, 1, 1, 0.001f));
            look.gameObject.AddComponent<LookPad>();

            // Joystick: bottom-left
            var area = hud.Img("StickArea", root, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(900, 760), new Color(1, 1, 1, 0.001f));
            stickArea = area.gameObject;
            var baseImg = hud.Img("StickBase", area.transform, new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(230, 230), new Vector2(260, 260), new Color(0, 0, 0, 0.22f));
            baseImg.sprite = disc;
            var baseRing = hud.Img("StickRing", baseImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260, 260), new Color(1, 1, 1, 0.45f));
            baseRing.sprite = ring;
            baseRing.raycastTarget = false;
            var knob = hud.Img("StickKnob", baseImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(116, 116), new Color(1, 1, 1, 0.55f));
            knob.sprite = disc;
            knob.raycastTarget = false;
            // auto-run lock: push the stick up past its ring onto this pill and let go; tap the stick to stop
            var lockImg = hud.Img("RunLock", baseImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(170, 64), new Color(0.06f, 0.08f, 0.1f, 0.7f));
            lockImg.raycastTarget = false;
            var lockTxt = hud.Txt("Label", lockImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170, 64), 24, TextAnchor.MiddleCenter, Color.white);
            lockTxt.fontStyle = FontStyle.Bold;
            lockTxt.text = Loc.T("AUTO RUN");
            labels.Add((lockTxt, "AUTO RUN"));
            lockImg.gameObject.SetActive(false);
            var js = area.gameObject.AddComponent<Joystick>();
            js.baseRect = baseImg.rectTransform;
            js.knob = knob.rectTransform;
            js.lockPill = lockImg;
            stick = js;

            // Buttons: bottom-right cluster (owner, 2 Dec 2026: "faltu controls htaado basic screens se...jump, run, interact
            // ..and with icon..crouch(sit) dedo...roll wgrea htaado"): Jump, Run (held: sprint), Crouch, Use - pictures, a
            // small word under each. No punch / kick / block / roll buttons; the jetpack's Neeche takes Crouch's place.
            MakeIcons();
            jumpLabel = IconHold(root, "Jump", icJump, new Vector2(-180, 180), 175, () => { GameInput.TouchJump = true; GameInput.TouchJumpHeld = true; }, () => GameInput.TouchJumpHeld = false)
                .GetComponentInChildren<Text>();
            fightButtons.Add(IconHold(root, "Run", icRun, new Vector2(-395, 115), 140, () => GameInput.TouchRun = true, () => GameInput.TouchRun = false));
            crouchButton = IconHold(root, "Crouch", icCrouch, new Vector2(-385, 300), 120, () => GameInput.TouchCrouch = true, null);
            fightButtons.Add(crouchButton);
            blockLabel = IconHold(root, "Neeche", icCrouch, new Vector2(-385, 300), 120, () => GameInput.TouchBlock = true, () => GameInput.TouchBlock = false)
                .GetComponentInChildren<Text>();
            interactButton = IconHold(root, "Use", icUse, new Vector2(-200, 410), 130, () => GameInput.TouchInteract = true, null);
            // seated in a vehicle: behind it / through his own eyes (ThirdPersonCamera.FirstPerson; drag to look round)
            cameraButton = Hold(hud, root, "Camera", new Vector2(-90, 625), 110, () => GameInput.TouchCamera = true, null);
            cameraButton.SetActive(false);
            // J on a PC: hire an auto / get off it on the way (AutoRide); R: the next radio station (2 Dec 2026, owner:
            // every key the game asks for needs its button on the phone)
            rideButton = Hold(hud, root, "Sawari", new Vector2(-260, 580), 120, () => GameInput.TouchRide = true, null);
            rideButton.GetComponent<Image>().color = new Color(0.15f, 0.45f, 0.3f, 0.8f);
            rideLabel = rideButton.GetComponentInChildren<Text>();
            rideButton.SetActive(false);
            radioButton = Hold(hud, root, "Radio", new Vector2(-420, 560), 100, () => GameInput.TouchRadio = true, null);
            radioButton.SetActive(false);

            // driving: steer with the left thumb, accelerator and brake under the right thumb, horn and handbrake above
            var dg = new GameObject("DriveControls", typeof(RectTransform));
            dg.transform.SetParent(root, false);
            var drt = (RectTransform)dg.transform;
            drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.offsetMin = drt.offsetMax = Vector2.zero;
            driveGroup = dg;
            Pedal(dg.transform, "Left", new Vector2(0, 0), new Vector2(150, 150), 190, 90f, () => steerL = 1f, () => steerL = 0f);
            Pedal(dg.transform, "Right", new Vector2(0, 0), new Vector2(375, 150), 190, -90f, () => steerR = 1f, () => steerR = 0f);
            Pedal(dg.transform, "Gas", new Vector2(1, 0), new Vector2(-170, 190), 220, 0f, () => gas = 1f, () => gas = 0f);
            Pedal(dg.transform, "Brake", new Vector2(1, 0), new Vector2(-405, 140), 170, 180f, () => brake = 1f, () => brake = 0f);
            var horn = Hold(hud, dg.transform, "Horn", new Vector2(-430, 330), 115, () => GameInput.TouchHorn = true, null);
            var hand = Hold(hud, dg.transform, "Handbrake", new Vector2(-250, 400), 115, () => GameInput.TouchJumpHeld = true, () => GameInput.TouchJumpHeld = false);
            pedalHand = hand.GetComponentInChildren<Text>();
            pedalHand.fontSize = 20;
            dg.SetActive(false);
            interactButton.GetComponent<Image>().color = new Color(0.85f, 0.6f, 0.12f, 0.75f);
            useLabel = interactButton.GetComponentInChildren<Text>();

            // in the HUD's "more" tray (top right, under the menu / map / more buttons)
            hud.AddTrayButton("Mausam", ToggleMausam, new Color(0.15f, 0.38f, 0.55f, 0.85f));
            hud.AddTrayButton("Cheat", ToggleCheats, new Color(0.45f, 0.18f, 0.5f, 0.85f));
            hud.AddTrayButton("Bug", BugReporter.Open, new Color(0.55f, 0.2f, 0.15f, 0.85f));
        }

        GameObject mausamPanel;

        /// <summary>Weather and the hour, for the phone (user, 2026-11-12: "phone ke liye mausam change aur time set"):
        /// four weathers (the choice stays until changed or set back to changing by itself), the hour by presets or an
        /// hour at a time, and the clock stopped or running.</summary>
        public void ToggleMausam()
        {
            if (mausamPanel && mausamPanel.activeSelf) { Close(mausamPanel); return; }
            if (mausamPanel) Destroy(mausamPanel);
            var box = Panel("MausamPanel", new Vector2(700, 980), "Mausam aur Samay");
            mausamPanel = box.parent.gameObject;
            var ws = WeatherSystem.Instance;
            var dn = DayNightCycle.Instance;
            void B(string label, float x, float y, float w, System.Action act, bool on = false)
            {
                var b = hud.Btn(label, box, new Vector2(0.5f, 1), new Vector2(x, y), new Vector2(w, 70), () => { if (AudioManager.Instance) AudioManager.Instance.Click(); act(); ToggleMausam(); ToggleMausam(); }, 28);
                b.GetComponent<Image>().color = on ? new Color(0.2f, 0.45f, 0.3f, 0.98f) : new Color(0.12f, 0.16f, 0.22f, 0.95f);
            }
            void Head(string s, float y)
            {
                var t = hud.Txt("Head", box, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(620, 44), 28, TextAnchor.MiddleLeft, new Color(0.75f, 0.85f, 1f));
                t.text = s;
            }
            Head(Loc.T("Mausam") + "  " + Loc.T(ws && !ws.autoCycle ? "(aapka chuna hua)" : "(apne aap badalta hai)"), -84);
            string[] wn = { "Saaf", "Baadal", "Kohra", "Baarish" };
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                B(wn[i], i % 2 == 0 ? -150 : 150, -176 - (i / 2) * 82, 280, () => { if (ws) { ws.autoCycle = false; ws.Set((WeatherSystem.Kind)k); } }, ws && !ws.autoCycle && (int)ws.current == i);
            }
            B("Baarish + Kohra", -150, -340, 280, () => { if (ws) { ws.autoCycle = false; ws.Set(WeatherSystem.Kind.RainFog); } }, ws && !ws.autoCycle && ws.current == WeatherSystem.Kind.RainFog);
            B("Apne aap badle", 150, -340, 280, () => { if (ws) ws.autoCycle = true; }, ws && ws.autoCycle);
            string now = dn ? $"{Mathf.FloorToInt(dn.timeOfDay):00}:{Mathf.FloorToInt(dn.timeOfDay % 1f * 60f):00}" : "--";
            Head(Loc.T("Samay:") + " " + now + (dn && dn.paused ? "  " + Loc.T("(ruka hua)") : ""), -394);
            (string n, float h)[] presets = { ("Subah 6", 6f), ("Dopahar 12", 12f), ("Shaam 5:30", 17.5f), ("Raat 9", 21f), ("Aadhi raat", 0.05f), ("Bhor 4:30", 4.5f) };
            for (int i = 0; i < presets.Length; i++)
            {
                float h = presets[i].h;
                B(presets[i].n, i % 2 == 0 ? -150 : 150, -480 - (i / 2) * 82, 280, () => { if (dn) dn.timeOfDay = h; });
            }
            B("- 1 ghanta", -150, -734, 280, () => { if (dn) dn.timeOfDay = (dn.timeOfDay + 23f) % 24f; });
            B("+ 1 ghanta", 150, -734, 280, () => { if (dn) dn.timeOfDay = (dn.timeOfDay + 1f) % 24f; });
            B(dn && dn.paused ? "Samay chalao" : "Samay roko", 0, -816, 580, () => { if (dn) dn.paused = !dn.paused; });
            hud.Btn("Band karo", box, new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(300, 62), () => Close(mausamPanel), 28);
            Open(mausamPanel);
        }

        GameObject Hold(HUD hud, Transform root, string label, Vector2 pos, float size, System.Action down, System.Action up)
        {
            var img = hud.Img("Touch_" + label, root, new Vector2(1, 0), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size), BtnFill);
            img.sprite = disc;
            var edge = hud.Img("Ring", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), new Color(1, 1, 1, 0.5f));
            edge.sprite = ring;
            edge.raycastTarget = false;
            var t = hud.Txt("Label", img.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), size >= 140 ? 30 : 25, TextAnchor.MiddleCenter, Color.white);
            t.fontStyle = FontStyle.Bold;
            t.text = Loc.T(label);
            labels.Add((t, label));
            var hb = img.gameObject.AddComponent<HoldButton>();
            hb.onDown = () => { Haptics.Selection(); down?.Invoke(); };   // a tick under the thumb
            hb.onUp = up;
            return img.gameObject;
        }

        public void SetInteractVisible(bool v)
        {
            v |= Jetpack.Flying;   // "Utro" takes the jetpack off
            // a story / mission step reads E itself (no Interactable near): the button shows with its word
            bool asked = GameInput.UseAsked(out string word);
            v |= asked;
            if (interactButton && interactButton.activeSelf != v) interactButton.SetActive(v);
            string want = asked && !string.IsNullOrEmpty(word) ? word : lastMode <= 0 ? "Use" : "Utro";
            if (useLabel && useKey != want) { useKey = want; useLabel.text = Loc.T(want); }
        }
        string useKey = "Use";
        GameObject rideButton, radioButton;
        Text rideLabel;
        string rideKey;

        /// <summary>The Sawari and Radio buttons, every frame (they don't follow the mode alone).</summary>
        void UpdateExtras()
        {
            if (crouchButton)
            {
                var pcx = PlayerController.Instance;
                var im = crouchButton.GetComponent<Image>();
                var lit = pcx && pcx.Crouched ? BtnOn : BtnFill;
                if (im && im.color != lit) im.color = lit;
            }
            bool ride = GameInput.RideAsked(out string word) || AutoRide.Riding;
            if (rideButton && rideButton.activeSelf != ride) rideButton.SetActive(ride);
            string want = AutoRide.Riding ? "Utro" : string.IsNullOrEmpty(word) ? "Sawari" : word;
            if (rideLabel && rideKey != want) { rideKey = want; rideLabel.text = Loc.T(want); }
            bool radio = Radio.On && !GameInput.UiBlocking;
            if (radioButton && radioButton.activeSelf != radio) radioButton.SetActive(radio);
        }

        int lastMode = -1;

        // the language changed: every label that was set once is set again (Loc)
        readonly List<(Text t, string key)> labels = new List<(Text, string)>();
        void Relabel()
        {
            foreach (var (t, key) in labels) if (t) t.text = Loc.T(key);
            lastMode = -1;
            useKey = rideKey = null;   // the jump / block / use labels follow on the next update
        }
        void OnDestroy() { Loc.Changed -= Relabel; }

        /// <summary>The right-hand buttons change with what the player is doing: on foot (fight), flying the jetpack
        /// (Upar / Neeche / Utro) or driving (Brake = handbrake, Horn; the stick steers and accelerates).</summary>
        GameObject cameraButton;

        void Update()
        {
            UpdateExtras();
            if (lastMode == 2 || lastMode == 4) GameInput.TouchMove = new Vector2(steerR - steerL, gas - brake);
            bool fly = Jetpack.Flying;
            bool drive = CarController.Driving != null || KartTrack.Driving != null || BumperArena.Driving != null;   // a kart / bumping car: the pedals
            var pc = PlayerController.Instance;
            // 3: a passenger (a bus, the ropeway, the pony): only Utro + Camera; 4: on a bike: the stick, Brake, Utro, Camera
            bool ride = pc && pc.CurrentMode == PlayerController.Mode.Mount;
            bool bike = pc && pc.CurrentMode == PlayerController.Mode.Bike;
            int mode = fly ? 1 : drive ? 2 : ride ? 3 : bike ? 4 : 0;
            if (mode == lastMode) return;
            lastMode = mode;
            wasFlying = fly;
            if (jumpLabel) jumpLabel.text = Loc.T(mode == 1 ? "Upar" : "Jump");
            if (blockLabel) blockLabel.text = Loc.T("Neeche");
            useKey = mode == 0 ? "Use" : "Utro";
            if (useLabel) useLabel.text = Loc.T(useKey);
            foreach (var b in fightButtons) if (b) b.SetActive(mode == 0);
            if (jumpLabel) jumpLabel.transform.parent.gameObject.SetActive(mode == 0 || mode == 1);
            if (blockLabel) blockLabel.transform.parent.gameObject.SetActive(mode == 1);   // the jetpack's down
            if (stickArea) stickArea.SetActive(mode != 2 && mode != 3 && mode != 4);
            // a car and a bike / scooty (2 Dec 2026: arrows, not the joystick): the bike's hand brake is "Brake"
            if (driveGroup) driveGroup.SetActive(mode == 2 || mode == 4);
            if (pedalHand) pedalHand.text = Loc.T(mode == 4 ? "Brake" : "Handbrake");
            if (cameraButton) cameraButton.SetActive(mode >= 2);
            if (stick) stick.Release();
            steerL = steerR = gas = brake = 0f;
            GameInput.TouchMove = Vector2.zero;
            GameInput.TouchSprint = false;
            GameInput.TouchRun = false;
            GameInput.TouchJumpHeld = false;
            SetInteractVisible(false);
        }

        void LateUpdate()
        {
            if (lastMode == 2 || lastMode == 4) GameInput.TouchMove = new Vector2(steerR - steerL, gas - brake);   // the car reads Move: x steer, y throttle
        }

        // ------------------------------------------------------------------ panels
        RectTransform Panel(string name, Vector2 size, string title)
        {
            var dim = hud.Img(name, root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000), new Color(0, 0, 0, 0.55f));
            var box = hud.Img("Box", dim.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, new Color(0.04f, 0.06f, 0.09f, 0.95f));
            var t = hud.Txt("Title", box.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(size.x - 40, 60), 40, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f));
            t.text = Loc.T(title);
            dim.transform.SetAsLastSibling();
            return box.rectTransform;
        }

        void Open(GameObject panel)
        {
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            GameInput.UiBlocking = true;
            GameInput.TouchMove = Vector2.zero;
        }

        void Close(GameObject panel)
        {
            if (!panel || !panel.activeSelf) return;
            panel.SetActive(false);
            GameInput.UiBlocking = false;
        }

        /// <summary>The cheats as buttons (the typed codes need a keyboard).</summary>
        public void ToggleCheats()
        {
            if (cheatPanel && cheatPanel.activeSelf) { Close(cheatPanel); return; }
            if (!cheatPanel)
            {
                var box = Panel("CheatPanel", new Vector2(640, 1220), "Cheats");
                cheatPanel = box.parent.gameObject;
                float y = -110;
                void B(string label, string code)
                {
                    var b = hud.Btn(label, box, new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(560, 74), () => { if (AudioManager.Instance) AudioManager.Instance.Click(); Close(cheatPanel); CheatCodes.Run(code); }, 30);
                    b.GetComponent<Image>().color = new Color(0.12f, 0.16f, 0.22f, 0.95f);
                    y -= 88;
                }
                B("UDAAN  -  Jetpack", "UDAAN");
                B("SAFAR  -  Kahin bhi jao", "SAFAR");
                B("JEEVAN  -  Poori health", "JEEVAN");
                B("AMAR  -  Chot nahi lagegi", "AMAR");
                B("GAADI  -  Car paas aayegi", "GAADI");
                B("JEEP  -  Bolero / Scorpio", "JEEP");
                B("POLICE  -  Ek star aur", "POLICE");
                B("SHANTI  -  Police hatao", "SHANTI");
                B("TEZ  -  Game ki speed +", "TEZ");
                B("DHEEMA  -  Game ki speed -", "DHEEMA");
                B("DEV  -  Time / mausam / presets", "DEV");
                hud.Btn("Band karo", box, new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(300, 66), () => Close(cheatPanel), 28);
            }
            Open(cheatPanel);
        }

        /// <summary>The SAFAR list as a scrolling list of big buttons; pick(i) is called with the chosen index and the
        /// list closes once the teleport has let go of the screen (GameInput.UiBlocking cleared).</summary>
        public void ShowPlaces(IList<string> names, System.Action<int> pick)
        {
            if (placesPanel) Destroy(placesPanel);
            var box = Panel("PlacesPanel", new Vector2(820, 960), "Kahan jaana hai?");
            placesPanel = box.parent.gameObject;

            var view = hud.Img("View", box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(760, 740), new Color(1, 1, 1, 0.02f));
            view.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(view.transform, false);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            const float rowH = 88f, gap = 10f;
            content.sizeDelta = new Vector2(0, names.Count * (rowH + gap));
            for (int i = 0; i < names.Count; i++)
            {
                int idx = i;
                var b = hud.Btn(names[i], content, new Vector2(0.5f, 1), new Vector2(0, -(rowH * 0.5f + i * (rowH + gap))), new Vector2(720, rowH), () =>
                {
                    pick(idx);
                    if (!GameInput.UiBlocking && placesPanel) Destroy(placesPanel);   // the teleport worked
                }, 30);
                b.GetComponent<Image>().color = new Color(0.12f, 0.16f, 0.22f, 0.95f);
            }
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30f;
            sr.viewport = view.rectTransform;
            hud.Btn("Band karo", box, new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(300, 66), () =>
            {
                if (placesPanel) Destroy(placesPanel);
                GameInput.UiBlocking = false;
            }, 28);
            placesPanel.transform.SetAsLastSibling();
            GameInput.UiBlocking = true;
            GameInput.TouchMove = Vector2.zero;
        }
    }

    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public System.Action onDown, onUp;
        public void OnPointerDown(PointerEventData e) => onDown?.Invoke();
        public void OnPointerUp(PointerEventData e) => onUp?.Invoke();
    }

    /// <summary>Floating joystick: it appears under the thumb anywhere in the lower left. Pushed to the rim it runs;
    /// pushed on up onto the AUTO RUN pill and let go, it keeps running forward until the stick is touched again.</summary>
    public class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform baseRect, knob;
        public Image lockPill;
        Vector2 home;
        bool locked, armed;
        const float Radius = 110f;
        static readonly Color PillIdle = new Color(0.06f, 0.08f, 0.1f, 0.7f), PillArmed = new Color(0.16f, 0.55f, 0.3f, 0.9f);

        void Start() => home = baseRect.anchoredPosition;

        /// <summary>Let go of everything (mode change: into a car, onto the jetpack).</summary>
        public void Release()
        {
            locked = armed = false;
            knob.anchoredPosition = Vector2.zero;
            baseRect.anchoredPosition = home;
            if (lockPill) lockPill.gameObject.SetActive(false);
            GameInput.TouchMove = Vector2.zero;
            GameInput.TouchSprint = false;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (locked) { Release(); }
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var local);
            baseRect.localPosition = local;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRect, e.position, e.pressEventCamera, out var local);
            Vector2 v = Vector2.ClampMagnitude(local, Radius);
            knob.anchoredPosition = v;
            float push = v.magnitude / Radius;
            GameInput.TouchMove = v / Radius;
            GameInput.TouchSprint = false;   // full push = jog; the Run button sprints (2 Dec 2026)
            bool up = local.y > Radius * 0.9f && Mathf.Abs(local.x) < Radius * 0.9f;
            armed = local.y > Radius * 1.7f && Mathf.Abs(local.x) < Radius;
            if (lockPill)
            {
                lockPill.gameObject.SetActive(up);
                lockPill.color = armed ? PillArmed : PillIdle;
            }
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (armed)   // auto-run: forward at a run until the next touch
            {
                locked = true;
                armed = false;
                knob.anchoredPosition = new Vector2(0, Radius);
                GameInput.TouchMove = new Vector2(0f, 1f);
                GameInput.TouchSprint = false;   // auto-run jogs
                if (lockPill) { lockPill.gameObject.SetActive(true); lockPill.color = PillArmed; }
                return;
            }
            Release();
        }
    }

    public class LookPad : MonoBehaviour, IDragHandler
    {
        public void OnDrag(PointerEventData e)
        {
            Vector2 d = e.delta;
            GameInput.TouchLookPixels += new Vector2(d.x, d.y);
        }
    }
}
