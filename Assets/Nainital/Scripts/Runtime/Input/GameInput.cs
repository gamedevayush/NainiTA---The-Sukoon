using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Nainital
{
    /// <summary>
    /// One place that merges keyboard/mouse, gamepad and on-screen touch controls.
    /// PC: WASD move, mouse look, Space jump, Shift sprint, Alt walk, C / Ctrl crouch, LMB punch, F kick,
    ///     RMB/Q block, E interact, N night toggle, Esc free cursor. No roll (owner, 2 Dec 2026: "roll wgrea htaado").
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameInput : MonoBehaviour
    {
        public static Vector2 Move;
        public static Vector2 Look;           // degrees this frame: x = yaw, y = pitch (up positive)
        public static float Zoom;             // metres this frame
        public static bool JumpPressed, AttackPressed, KickPressed, RollPressed, InteractPressed, NightTogglePressed;
        public static bool BlockHeld, SprintHeld, WalkHeld, JumpHeld, MapPressed, PausePressed, HornPressed;
        public static bool Paused;
        public static float LastLookTime;
        public static bool TouchJumpHeld;
        public static bool UiBlocking;        // dialog open: gameplay ignores input

        // Fed by TouchControls
        public static Vector2 TouchMove;
        public static Vector2 TouchLookPixels;
        public static bool TouchJump, TouchAttack, TouchKick, TouchRoll, TouchInteract, TouchBlock, TouchSprint, TouchMap, TouchHorn;
        /// <summary>Crouch (toggle): C / Ctrl, the pad's B, the phone's Crouch button. TouchRun: the phone's Run button held
        /// (sprint) - the stick alone walks and jogs (owner, 2 Dec 2026: "jump, run, interact ..and with icon..crouch").</summary>
        public static bool CrouchPressed, TouchCrouch, TouchRun;
        float pinchPrev = -1f;

        public static bool UsingTouch { get; private set; }

        public float mouseSensitivity = 0.11f;
        public float touchSensitivity = 0.16f;
        public float stickLookSpeed = 170f;

        static bool Take(ref bool flag) { bool v = flag; flag = false; return v; }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed) UsingTouch = true;
            if (kb != null && kb.anyKey.wasPressedThisFrame) UsingTouch = false;

            // Cursor lock for mouse look (desktop only)
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            bool clickConsumedForLock = false;
            if (!Application.isMobilePlatform && mouse != null)
            {
                if (!locked && mouse.leftButton.wasPressedThisFrame && !UiBlocking &&
                    (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                    clickConsumedForLock = true;
                }
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                if (UiBlocking && locked)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                locked = Cursor.lockState == CursorLockMode.Locked;
            }

            // Move
            Vector2 move = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1;
            }
            if (pad != null)
            {
                Vector2 s = pad.leftStick.ReadValue();
                if (s.sqrMagnitude > move.sqrMagnitude) move = s;
            }
            if (TouchMove.sqrMagnitude > move.sqrMagnitude) move = TouchMove;
            Move = Vector2.ClampMagnitude(move, 1f);

            // Two fingers on the right half of the screen: pinch to zoom the camera (and no look while pinching)
            float pinchZoom = 0f;
            var ts = Touchscreen.current;
            if (ts != null && !UiBlocking)
            {
                int n = 0;
                Vector2 fa = default, fb = default;
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    Vector2 tp = t.position.ReadValue();
                    if (tp.x < Screen.width * 0.45f) continue;   // the joystick finger
                    if (n == 0) fa = tp; else if (n == 1) fb = tp;
                    n++;
                }
                if (n == 2)
                {
                    float dist = (fa - fb).magnitude;
                    if (pinchPrev > 0f) pinchZoom = (dist - pinchPrev) * 0.012f * (Screen.dpi > 0 ? 400f / Screen.dpi : 1f);
                    pinchPrev = dist;
                    TouchLookPixels = Vector2.zero;
                }
                else pinchPrev = -1f;
            }

            // Look
            Vector2 look = Vector2.zero;
            if (mouse != null && locked) look += mouse.delta.ReadValue() * mouseSensitivity;
            if (pad != null) look += pad.rightStick.ReadValue() * stickLookSpeed * Time.unscaledDeltaTime;
            float dpiK = Screen.dpi > 0 ? Mathf.Clamp(420f / Screen.dpi, 0.5f, 1.5f) : 1f;   // the same swipe turns the same amount on any screen
            look += TouchLookPixels * touchSensitivity * dpiK;
            TouchLookPixels = Vector2.zero;
            look *= GameSettings.LookSpeed;              // Settings: look speed, invert Y
            if (GameSettings.InvertY) look.y = -look.y;
            Look = look;
            if (look.sqrMagnitude > 0.01f) LastLookTime = Time.unscaledTime;

            Zoom = pinchZoom;
            if (mouse != null && locked) Zoom = mouse.scroll.ReadValue().y * 0.004f;
            if (pad != null)
            {
                if (pad.dpad.up.isPressed) Zoom += 4f * Time.deltaTime;
                if (pad.dpad.down.isPressed) Zoom -= 4f * Time.deltaTime;
            }

            bool lmb = mouse != null && locked && !clickConsumedForLock && mouse.leftButton.wasPressedThisFrame;
            bool rmb = mouse != null && locked && mouse.rightButton.isPressed;

            bool tJump = Take(ref TouchJump), tAttack = Take(ref TouchAttack), tKick = Take(ref TouchKick),
                 tRoll = Take(ref TouchRoll), tInteract = Take(ref TouchInteract);
            JumpPressed = tJump || (kb != null && kb.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            AttackPressed = tAttack || lmb || (pad != null && pad.buttonWest.wasPressedThisFrame);
            KickPressed = tKick || (kb != null && kb.fKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
            RollPressed = false;   // the roll is gone (2 Dec 2026); its keys crouch
            CrouchPressed = Take(ref TouchCrouch) || (kb != null && (kb.leftCtrlKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame)) ||
                            (pad != null && pad.buttonEast.wasPressedThisFrame);
            InteractPressed = tInteract || (kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame);
            // J: a ride as a passenger (an auto / the tirri: AutoRide; owner, 29 Nov 2026: "tirri chlaane ka E dedo..or bhethne ka J")
            RidePressed = Take(ref TouchRide) || (kb != null && kb.jKey.wasPressedThisFrame) || (pad != null && pad.dpad.down.wasPressedThisFrame);
            NightTogglePressed = (kb != null && kb.nKey.wasPressedThisFrame) || (pad != null && pad.selectButton.wasPressedThisFrame);
            BlockHeld = rmb || (kb != null && kb.qKey.isPressed) || (pad != null && pad.leftTrigger.isPressed) || TouchBlock;
            SprintHeld = (kb != null && kb.leftShiftKey.isPressed) || (pad != null && (pad.leftStickButton.isPressed || pad.rightTrigger.isPressed)) || TouchSprint || TouchRun;
            WalkHeld = kb != null && kb.leftAltKey.isPressed;
            JumpHeld = TouchJumpHeld || (kb != null && kb.spaceKey.isPressed) || (pad != null && pad.buttonSouth.isPressed);
            MapPressed = Take(ref TouchMap) || (kb != null && kb.mKey.wasPressedThisFrame) || (pad != null && pad.dpad.left.wasPressedThisFrame);
            PausePressed = (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)) || (pad != null && pad.startButton.wasPressedThisFrame);
            HornPressed = Take(ref TouchHorn) || (kb != null && kb.gKey.wasPressedThisFrame) || (pad != null && pad.leftShoulder.wasPressedThisFrame);
            RadioPressed = Take(ref TouchRadio) || (kb != null && kb.rKey.wasPressedThisFrame);
            CameraPressed = Take(ref TouchCamera) || (kb != null && kb.vKey.wasPressedThisFrame) || (pad != null && pad.rightStickButton.wasPressedThisFrame);
            if (StoryLock)
            {
                // a cutscene runs (Story/Cutscene.cs): the game hears nothing; the story UI reads the keys itself
                Move = Look = Vector2.zero; Zoom = 0f;
                JumpPressed = AttackPressed = KickPressed = RollPressed = InteractPressed = NightTogglePressed = RidePressed = CrouchPressed = false;
                BlockHeld = SprintHeld = WalkHeld = JumpHeld = MapPressed = PausePressed = HornPressed = CameraPressed = RadioPressed = false;
            }
            if (HoldStill > 0)
            {
                // a story pause (a tour stop, a hand-over): no walking or driving, the camera may still look round
                Move = Vector2.zero;
                JumpPressed = AttackPressed = KickPressed = RollPressed = InteractPressed = RidePressed = CrouchPressed = false;
                BlockHeld = SprintHeld = WalkHeld = HornPressed = false;
                JumpHeld = CarController.Driving != null;   // in a car: the handbrake stays on
            }
            // a story mission without fighting (StoryRules, the intro): no punches, kicks or blocks
            if (StoryRules.NoCombat) { AttackPressed = KickPressed = false; BlockHeld = false; }
            if (StoryRules.SkipOffered) PausePressed = false;   // (held Esc skips the ride)
        }

        /// <summary>A cutscene has the controls (Cutscene): every gameplay input reads as nothing.</summary>
        public static bool StoryLock;
        /// <summary>Above 0: the player may not walk or drive, only turn the camera (StoryKit.Pause). A count, so
        /// overlapping pauses nest.</summary>
        public static int HoldStill;
        /// <summary>J this frame: get in an auto / the tirri as a passenger (or out of it). TouchRide: the on-screen button.</summary>
        public static bool RidePressed, TouchRide;

        /// <summary>The view in a vehicle: behind it / through his own eyes (ThirdPersonCamera, V / the Camera button).</summary>
        public static bool CameraPressed, TouchCamera;

        /// <summary>R / the on-screen Radio button: the next station in a vehicle (Radio).</summary>
        public static bool RadioPressed, TouchRadio;

        /// <summary>The on-screen controls are up (a phone, or the editor's phone play test): words name the buttons, not
        /// the keys (owner, 2 Dec 2026: "phone pe kehra E dabao..pr whan E kaise dbaaye").</summary>
        public static bool TouchUI => TouchControls.Instance != null;

        /// <summary>Code that reads InteractPressed / RidePressed without an Interactable (a story step: get on behind Uncle,
        /// a mission's "press E here", an auto to hire) calls these every frame it wants the press, so the phone shows the
        /// Use / Sawari button (with this label) for it.</summary>
        public static void AskUse(string label = null) { askUseFrame = Time.frameCount; askUseLabel = label; }
        public static void AskRide(string label = null) { askRideFrame = Time.frameCount; askRideLabel = label; }
        static int askUseFrame = -10, askRideFrame = -10;
        static string askUseLabel, askRideLabel;
        public static bool UseAsked(out string label) { label = askUseLabel; return Time.frameCount - askUseFrame <= 1; }
        public static bool RideAsked(out string label) { label = askRideLabel; return Time.frameCount - askRideFrame <= 1; }

        /// <summary>A key's name for a hint: the key on a PC, the button's word on a phone.</summary>
        public static string KeyName(string key)
        {
            if (!TouchUI) return key;
            switch (key)
            {
                case "E": return Loc.L("USE", "USE");
                case "J": return Loc.L("SAWARI", "RIDE");
                case "M": return Loc.L("MAP", "MAP");
                case "T": return Loc.L("PHONE", "PHONE");
                case "R": return Loc.L("RADIO", "RADIO");
                case "V": return Loc.L("CAMERA", "CAMERA");
                case "G": return Loc.L("HORN", "HORN");
                case "SPACE": return Loc.L("JUMP", "JUMP");
                case "SHIFT": return Loc.L("RUN", "RUN");
                default: return key;
            }
        }
    }
}
