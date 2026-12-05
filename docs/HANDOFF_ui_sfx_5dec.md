# Handoff: EyeCity UI + SFX (5 Dec 2026)

Pushed in a hurry so work can go on from the other PC. Read this before touching anything.

## Done in this commit
- **Name:** "EyeCity : The Story of Nainital". `Runtime/UI/Brand.cs` holds the name, the tagline, the logo (`Brand.Make`), the Yatra One font (`Assets/Resources/Fonts/YatraOne-Regular.ttf`, OFL) and the `Reveal` / `Breathe` animations.
- **Main menu, rebuilt** (`FrontEnd.cs`, `MenuBackdrop` and `CardItem`): the lake at dusk behind it (`MenuDusk`, `MenuHour = 17.6`), a card with Aipan borders, icons and hover glow.
- **Settings and Credits panels** in the menu theme (`RightPanel`).
- **Splash and loading screen** (`Boot.cs`): the loading screen shows a tip that changes each time, with no chapter or mission name.
- **Mission cards** (`Runtime/UI/MissionCards.cs`):
  - Start card: "CHAPTER N", the title, an Aipan strip and the line in the other language.
  - Passed card: "MISSION PASSED" and "+ ₹X" only. The HUD balance waits for the card (`HUD.HoldMoneyUntil` / `FlyMoneyNow`).
  - `MissionManager` calls both cards.
- **Loc:** `Loc.HindiOf` / `EnglishOf`, and new rows in `Tools/loc/strings_world.tsv` for the mission titles and Prologue/Chapter. `strings.json` and the Rajdhani fonts were rebuilt by `build_loc.py`.
- **SFX:** 27 sounds made on ElevenLabs. The review page with both takes of each is `Tools/sfx_review/index.html`, and `make_sfx.py --process-only` reprocesses them without spending credits.
  - The take for each sound was picked automatically (fewest flags, least gain) and copied to `Assets/Resources/Audio/ui/<name>.ogg`.
  - The owner has **not** listened yet.
- **SFX wiring:** new file `Runtime/UI/UiSfx.cs`, with `UiSfx.Play(name)` and `UiSfx.Ring(seconds)`.
  - **Buttons** (`TapButton` in `UiKit.cs`): `ui_hover` (mouse only), `ui_select`, `ui_back` on close buttons, `ui_tab` on settings tabs.
  - **Menus** (`FrontEnd.cs`): `ui_slider` on the settings sliders, `ui_back` on Esc, `ui_popup` when the game pauses.
  - **HUD** (`HUD.cs`): `mission_failed` (banner), `busted` (GIRAFTAAR banner), `wasted` (player death), `money_gain` / `money_spend`.
  - **Story and phone:**
    - `phone_open` / `phone_close` (`Phone.cs`)
    - `ringtone` for story calls (`StoryCall.cs`, with the old synth ring as fallback)
    - `objective` (`StoryUI.Objective`)
  - **Elsewhere:**
    - `menu_logo` on the splash (`Boot.cs`, with fallback to `temple_bell`)
    - `AudioManager.Click()` now plays `ui_select`
    - `mission_start` / `mission_passed` (already in `MissionCards`)

## NOT verified
1. **Compile check was interrupted** after the SFX wiring. First thing on the other PC: open Unity, let it import (`UiSfx.cs` has no `.meta` yet; Unity makes one), then run
   `Tools\.venv\Scripts\python.exe -I Tools\pipeline\compile_check.py`.
2. **No sound has been heard in-game.** Play the menu: hover, click, tabs, slider, close, pause. Then pass and fail a mission, die, get busted, open the phone, and wait for a story call (the ringtone).
3. **The splash** text was moved down (`Boot.cs`, y -262 / -312). It has not been captured since.
4. **The chapter card's Hindi line** has not been re-checked in-game since the Loc rows were added.

## Still to do
- **Weak SFX takes** (see `Tools/sfx_review/results.json`):
  - `ui_select` and `ui_toggle` came back near-silent and were boosted 27-33 dB, so there may be hiss.
  - `ui_toggle_b` is missing.
  - `objective` is short (0.33 s) and quiet.
  - Regenerate these, or make them in code with `AudioSynth`, after the owner listens.
- **Not wired yet:** `checkpoint`, `pickup`, `unlock`, `notify`, `save_done`, `timer_tick`, `timer_end`, `ui_error`, `ui_toggle`. The clips are in `Audio/ui/`.
- **No menu music** exists. Ask the owner before generating any (ElevenLabs credits).
- **HUD tray buttons** (Day/Night, Help, Stats, Bus Ride) are still the old grey style.
- **Open questions for the owner:**
  - Change `PlayerSettings.productName` from "Naina Horizons"? Changing it also changes the save folder.
  - Which names go in the Credits?
- **`Editor/StoryPilot.cs`** (the mission-jump tester) is pushed but unfinished. The missions playtest is paused.

## Rules
- Stage files by name; never `git add -A`.
- Do not commit the `.fbx.meta` / anim-meta churn, `Packages/`, `ProjectSettings/` or `Blender/`.
- Keep Unity at BelowNormal priority.
- Look at captures before saying anything works.
