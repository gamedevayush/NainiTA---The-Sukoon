using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nainital
{
    /// <summary>
    /// The save-slot picker (owner, 29 Nov 2026: GTA-style slots) and the turning save icon. Save mode: three cards, any
    /// one is written (an old one is overwritten); load mode: only the used ones can be picked. Keys 1-3, up / down +
    /// Enter, a tap, the pad's D-pad + A; Esc / Backspace / B goes back. Its own canvas over everything.
    /// </summary>
    public static class SaveSlotsUI
    {
        public static bool IsOpen { get; private set; }

        /// <summary>Shows the slots; `picked` gets 0..2, or -1 when he backs out.</summary>
        public static IEnumerator Choose(bool saving, Action<int> picked)
        {
            IsOpen = true;
            bool blockWas = GameInput.UiBlocking;
            GameInput.UiBlocking = true;
            var lockWas = Cursor.lockState; bool visWas = Cursor.visible;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            UiKit.EnsureEventSystem();

            var canvas = UiKit.Canvas("Save slots", 900);
            var root = canvas.transform;
            var group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            UiKit.FullImg("Dim", root, new Color(0f, 0f, 0f, 0.72f)).raycastTarget = true;
            var panel = UiKit.Panel("Panel", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1120f, 760f), new Color(Aipan.Night.r, Aipan.Night.g, Aipan.Night.b, 0.96f));
            panel.raycastTarget = true;
            UiKit.Txt("Title", panel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -40f), new Vector2(900f, 80f), 56, TextAnchor.MiddleLeft, Aipan.Rice, true).text =
                UiKit.Spaced(saving ? Loc.L("GAME SAVE KARO", "SAVE GAME") : Loc.L("GAME LOAD KARO", "LOAD GAME"));
            UiKit.Txt("Sub", panel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -112f), new Vector2(1000f, 40f), 26, TextAnchor.MiddleLeft, HudStyle.InkDim).text =
                saving ? Loc.L("Kis slot mein save karna hai? Purana save us slot ka mit jayega.", "Which slot? An old save in it is replaced.")
                       : Loc.L("Kaunsa safar jaari rakhna hai?", "Which journey do you want to carry on?");

            int chosen = -1, sel = -1;
            bool back = false;
            var rows = new List<(Image bg, bool ok)>();
            for (int i = 0; i < SaveSlots.Count; i++)
            {
                int idx = i;
                var card = SaveSlots.Info(i);
                bool ok = saving || card != null;
                if (sel < 0 && ok) sel = i;
                float y = -180f - i * 168f;
                var bg = UiKit.Panel("Slot " + (i + 1), panel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1010f, 150f), HudStyle.GlassDeep);
                bg.raycastTarget = true;
                var tb = bg.gameObject.AddComponent<TapButton>();
                tb.onClick = () => { if (ok) chosen = idx; };
                tb.onHover = on => { if (on && ok) sel = idx; };
                UiKit.Txt("Num", bg.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(90f, 120f), 72, TextAnchor.MiddleCenter, Aipan.Saffron, true).text = (i + 1).ToString();
                var top = UiKit.Txt("Top", bg.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(140f, 28f), new Vector2(840f, 56f), 38, TextAnchor.MiddleLeft, Aipan.Rice, true);
                var low = UiKit.Txt("Low", bg.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(142f, -30f), new Vector2(840f, 44f), 26, TextAnchor.MiddleLeft, HudStyle.InkDim);
                if (card == null)
                {
                    top.text = Loc.L("Khaali slot", "Empty slot");
                    low.text = saving ? Loc.L("Yahan naya save banega", "A new save goes here") : "";
                }
                else
                {
                    top.text = (string.IsNullOrEmpty(card.place) ? "" : Loc.T(card.place) + "   ◆   ") + card.progress;
                    low.text = $"Rs {card.money}   ◆   {Played(card.playSeconds)}   ◆   {SaveGame.Ago(card.savedAt)}";
                }
                rows.Add((bg, ok));
            }
            UiKit.Txt("Keys", panel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(1000f, 40f), 24, TextAnchor.MiddleCenter, HudStyle.InkFaint).text =
                Loc.L("1-3 / Enter: chuno     Esc: wapas", "1-3 / Enter: pick     Esc: back");
            var close = UiKit.Panel("Close", panel.transform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-56f, -70f), new Vector2(68f, 68f), new Color(1f, 1f, 1f, 0.08f), true);
            close.raycastTarget = true;
            UiKit.Txt("X", close.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f), 40, TextAnchor.MiddleCenter, Aipan.Rice, true, false).text = "×";
            close.gameObject.AddComponent<TapButton>().onClick = () => back = true;

            yield return null;   // the key that opened this does not pick
            while (chosen < 0 && !back)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime * 6f);
                var kb = Keyboard.current; var pad = Gamepad.current;
                int n = SaveSlots.Count;
                if (kb != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame && rows[0].ok) chosen = 0;
                    if (kb.digit2Key.wasPressedThisFrame && rows[1].ok) chosen = 1;
                    if (kb.digit3Key.wasPressedThisFrame && rows[2].ok) chosen = 2;
                    if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) sel = Step(rows, sel, -1);
                    if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) sel = Step(rows, sel, 1);
                    if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) && sel >= 0) chosen = sel;
                    if (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) back = true;
                }
                if (pad != null)
                {
                    if (pad.dpad.up.wasPressedThisFrame) sel = Step(rows, sel, -1);
                    if (pad.dpad.down.wasPressedThisFrame) sel = Step(rows, sel, 1);
                    if (pad.buttonSouth.wasPressedThisFrame && sel >= 0) chosen = sel;
                    if (pad.buttonEast.wasPressedThisFrame) back = true;
                }
                if (TestPick >= 0) { if (TestPick < n && rows[TestPick].ok) chosen = TestPick; else back = true; TestPick = -1; }
                for (int i = 0; i < rows.Count; i++)
                    rows[i].bg.color = !rows[i].ok ? new Color(0.03f, 0.045f, 0.065f, 0.45f) : i == sel ? new Color(0.10f, 0.30f, 0.30f, 0.95f) : HudStyle.GlassDeep;
                yield return null;
            }
            if (chosen >= 0)
            {
                if (AudioManager.Instance) AudioManager.Instance.Click();
                rows[chosen].bg.color = new Color(0.85f, 0.6f, 0.12f, 0.95f);
                for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime) yield return null;
            }
            for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime) { group.alpha = 1f - t / 0.2f; yield return null; }
            UnityEngine.Object.Destroy(canvas.gameObject);
            GameInput.UiBlocking = blockWas;
            Cursor.lockState = lockWas; Cursor.visible = visWas;
            IsOpen = false;
            picked?.Invoke(back ? -1 : chosen);
        }

        /// <summary>Tests: the slot to pick (0..2; another number backs out).</summary>
        public static int TestPick = -1;

        static int Step(List<(Image bg, bool ok)> rows, int sel, int d)
        {
            for (int k = 1; k <= rows.Count; k++)
            {
                int i = ((sel < 0 ? 0 : sel) + d * k + rows.Count * 4) % rows.Count;
                if (rows[i].ok) return i;
            }
            return sel;
        }

        static string Played(float s)
        {
            int m = Mathf.FloorToInt(s / 60f), h = m / 60;
            return h > 0 ? Loc.L($"{h} ghante {m % 60} min khela", $"{h} h {m % 60} min played") : Loc.L($"{m} min khela", $"{m} min played");
        }

        // ------------------------------------------------------------------ the turning save icon
        /// <summary>The turning save icon in the bottom-right corner with "Save ho raha hai...", then gone.</summary>
        public static IEnumerator Spinner(float seconds = 1.6f)
        {
            var canvas = UiKit.Canvas("Saving", 905);
            var root = UiKit.Rect("Saving", canvas.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-60f, 60f), new Vector2(420f, 80f));
            var g = root.gameObject.AddComponent<CanvasGroup>();
            var ring = UiKit.Img("Ring", root, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-40f, 0f), new Vector2(58f, 58f), Aipan.Saffron, HudStyle.RingSprite);
            ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillAmount = 0.75f;
            UiKit.Img("Disk", root, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-40f, 0f), new Vector2(26f, 26f), Aipan.Rice, HudStyle.Diamond);
            UiKit.Txt("Text", root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-84f, 0f), new Vector2(330f, 60f), 28, TextAnchor.MiddleRight, Aipan.Rice, true).text =
                Loc.L("Save ho raha hai...", "Saving...");
            for (float t = 0f; t < seconds + 0.3f; t += Time.unscaledDeltaTime)
            {
                ring.rectTransform.localEulerAngles = new Vector3(0f, 0f, -t * 360f);
                g.alpha = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((seconds + 0.3f - t) / 0.3f);
                yield return null;
            }
            UnityEngine.Object.Destroy(canvas.gameObject);
        }
    }
}
