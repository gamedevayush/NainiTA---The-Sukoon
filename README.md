# NainiTA – The Sukoon

An open-world game set in Nainital, Uttarakhand, built in Unity. The town is made from real map data and you play it from third person. It runs on PC and on Android, with touch controls.

The repository holds the whole project except the built world. That folder (`Assets/Nainital/Generated`, about 600 MB) is rebuilt from the data in the repository by one menu command, which takes about 10 minutes.

## Setting up on a new PC

### 1. Install the tools

| Tool | Version | Notes |
|---|---|---|
| Git | any recent | <https://git-scm.com> |
| Git LFS | 3.x | Ships with Git for Windows. Check with `git lfs version`. |
| Unity Hub | latest | <https://unity.com/download> |
| Unity Editor | **6000.4.1f1** | Use exactly this version. In Unity Hub: Installs → Install Editor → Archive. Add the **Android Build Support** module (with OpenJDK and Android SDK & NDK) if you want to build for phones. |

### 2. Download the project

Run this once:

```
git lfs install
```

Then clone the project:

```
git clone https://github.com/gamedevayush/NainiTA---The-Sukoon.git
cd NainiTA---The-Sukoon
git lfs pull
```

The models, textures, animations, sounds and map data come through Git LFS, about 360 MB. Check that the LFS files really downloaded:

```
git lfs ls-files | head
```

A `*` after a file's id means it was downloaded. A `-` means only a small pointer file arrived; run `git lfs pull` again.

### 3. Open in Unity

1. In Unity Hub, choose **Add → Add project from disk** and pick the cloned folder. Open it with 6000.4.1f1.
2. The first import takes 20–40 minutes, because Unity rebuilds its `Library` cache. Wait until the progress bar at the bottom right is gone.
3. If Unity asks about the new Input System or an API update, choose **Yes**.

### 4. Build the world (once per PC)

1. In the top menu, choose **Nainital → 1. Project Setup**. This sets up the project settings the game expects (layers and so on).
2. Choose **Nainital → 2. Build World (generate scene)**.
   - It takes about 8–10 minutes. The Console prints `[Nainital] ...` lines as it goes.
   - It creates `Assets/Nainital/Generated` (terrain, town meshes, building atlas, materials, road network, lamp glow) and saves `Assets/Nainital/Scenes/Nainital.unity`.
   - Wait until the Console shows `terrain texture weights after save`.
3. Choose **Nainital → 0. Open Nainital scene**.

### 5. Play

Press **Play**.

| Action | Keyboard / mouse | Phone (touch) |
|---|---|---|
| Move | WASD | Joystick, bottom left |
| Look | Mouse | Drag the right side of the screen; pinch to zoom |
| Sprint | Shift | **Daudo** |
| Jump | Space | **Jump** |
| Use / talk / get in | E | **Use** |
| Punch / kick / block / roll | Mouse buttons, Q, … | Buttons on the right |
| Map | M | **Map** |
| Cheats | Type the code: UDAAN, SAFAR, JEEVAN, AMAR, GAADI, JEEP, TAXI, BUS | **Cheat** button |
| In a car | W/S throttle and brake, A/D steer, Space handbrake, G horn | Joystick; **Brake**; **Horn** |
| Take a moving car | E near it: it pulls up, the driver gets out, then you get in | **Use** |
| Weather and time | Pause menu | **Mausam**: Saaf / Baadal / Kohra / Baarish, time presets, ±1 hour, stop the clock |
| Report a bug | F8 (or **Nainital → Bug capture karo**, Ctrl+Shift+B, in the editor) | **Bug** |

The phone controls only show on a phone. To try them on PC, set PlayerPrefs `nt_touch = 1`.

Traffic runs on real car physics, each vehicle with its own mass. Crashes add up: after 4 or 5 knocks black smoke comes out of the bonnet, after 7 or 8 the car catches fire and then blows up.

A bug report grabs the screen, asks what is wrong (in the editor it can also attach more photos), and saves a folder in `BugReports/` with `screen.png` and `note.txt`. The note has the player and camera position, the hour and the weather. On a phone the folder goes to the app's data folder. On an iPhone, saving opens the Share sheet (WhatsApp, Mail, Save to Files), and the reports are also in the Files app under On My iPhone → Nainital Open World → BugReports. `BugReports/` is not in git.

### 6. Build the Android APK (optional)

1. Choose **Nainital → 5. Android: switch platform**. It takes about 5 minutes the first time, while textures are re-compressed.
2. Choose **Nainital → 6. Android: build APK**.
   - The first IL2CPP build takes about an hour.
   - The APK is written to `Builds/Android/NainitalOpenWorld.apk`. It is about 600 MB, ARM64, and needs Android 9 or later.
3. To install on a phone with USB debugging (or wireless debugging) on:
   ```
   adb install -r Builds/Android/NainitalOpenWorld.apk
   ```

### 7. Install on an iPhone (optional; no Mac and no paid Apple account needed)

The quick way: close Unity and run `Tools/pipeline/make_ipa.ps1` (see the helper scripts below); it does steps 1 and 2. By hand:

1. **Make the Xcode project (on Windows).** Install the iOS Build Support module for 6000.4.1f1. Then choose **Nainital → 8. iOS: switch platform**, then **Nainital → 9. iOS: build Xcode project**. The project is written to `Builds/iOS`.
2. **Compile it on GitHub's free Mac.**
   - Zip the contents of `Builds/iOS` as `NainitalGame-iOS-Xcode.zip`.
   - Attach it to a GitHub release with the tag `ios-build`.
   - Run the **iOS IPA (unsigned, for Sideloadly)** workflow (Actions tab). About 30–60 minutes later, `NainiTA-unsigned.ipa` appears on the same release.
3. **Install it with [Sideloadly](https://sideloadly.io)** on the Windows PC.
   - Install iTunes and iCloud from Apple's website and connect the iPhone by cable.
   - On the iPhone, turn on **Settings → Privacy & Security → Developer Mode** (iOS 16+).
   - In Sideloadly, drop the .ipa, sign in with your Apple ID and press Start.
   - On the iPhone, allow the app in **Settings → General → VPN & Device Management**.
   - With a free Apple ID the app works for 7 days. Re-install it from Sideloadly to refresh.

## Work in progress (last updated 4 Dec 2026)

### START HERE - story missions: what is done, what is left (4 Dec 2026, evening)

**Done**
- All missions of the bible's section B are written and in the chain, 0.0 to 10.4. New on 4 Dec: the 28 from 2.G to 10.4 (list with places and interactions: docs/STORY.md "Chapters 2.G to 10").
- 460 new dialogue lines in Hindi and English, with free draft voices. Jassi, Himanshi and Shreya are in the character library.
- The test bot took all 28 to their end, and a picture of their scenes was looked at; what looked wrong was fixed, except the first item below.

**Left - to fix or check**
1. ~~6.3, last talk at St. Francis Church: Nikhil's head still covers Verma ji's face.~~ Fixed 4 Dec evening: out of the cab he was put inside it, and it pushed him sideways during the talk; `StoryKit.FreeFront` now finds a free spot in front of the speaker (bot picture checked).
2. Nobody has played the 28 by hand. The bot jumps to each target, moves the vehicles itself, skips the talk, and the dodging (6.1) and binoculars (7.1, 8.2) play themselves. So check by hand: driving and riding, the swim and tow (3.2), rowing (6.4, 6.6), the timers (3.2, 6.6, 6.7), dodging, binoculars, following (9.2), the cab fares of 2.G.
3. The phone's touch controls and the Hindi display in the new missions are not checked.
4. "Screen position out of view frustum" comes up in the log now and then far from the lake; cause unknown, nothing wrong seen.
- Done 4 Dec late night: every mission's hours and play rules checked; walking-with-company now blocks vehicles, story drives allow only the mission's vehicle, no hunger blur in scenes, 6.2 without crowd (docs/STORY.md "Rules for 2.G to 10.4"); bot: all 28 PASS.

**Left - the owner**
5. Play and give corrections (pace, difficulty, dialogue).
6. Approve the dialogue; then the ElevenLabs voices (about 23,500 characters; how: docs/STORY.md "Voices are drafts").
7. Shreya's age and background and the Boss reveal: the story after 10.4 waits for them.

**Not built**: 2.2's drone recording; a rooftop to walk on for 4.3 (it is played at the open-air Lake Breeze Cafe).

**On each PC after pulling**: Nainital > 2. Build World if it was last built before 4 Dec (2.2's karts, the temple bells). The second PC has not been rebuilt since 3 Dec.

### 4 Dec 2026 (night, main PC) - every ride can be ridden, petrol lasts, 13 more mouths (owner: "saare dialogues bolne waalo ka mooh chlra?"; "petrol bahut kam chlra hai"; "saare me jhoolna enable kro")
| What | Why / how | Where |
|---|---|---|
| Petrol | a full tank was 17 min of town driving, now about 67 | `VehicleFuel.TankSeconds` |
| Ropeway | a cabin stood 20 s at the station, then was away for minutes: no prompt. Now it hurries in when you come near and waits for you. Rs 300, Mallital <-> Snow View | `Ropeway`, `RopewayRide` |
| Tower 360 | Rs 200, the seat nearest to you, up 30 m, all the way round, down | `Tower360Ride` |
| Zip line | Rs 250, E at the tower's foot | `ZipRide` (put on when the scene loads) |
| Go-karts, bumping cars | were locked behind mission 2.2; open 10 AM - 7 PM when no mission runs. Hands on the wheel, feet on the pedals | `KartTrack`, `BumperArena`, `RideModel.Hold` |
| Models | kart, bumping car, Tower 360's ring, KMVN cabin, after his photos (made in Blender, not Tripo). After changing one: `call RideModels.Setup` | `Tools/rides/make_rides.py`, `Assets/Nainital/Rides/` |
| Mouths | 13 speaking models had no mouth shapes, so nothing moved | `Tools/characters/mouths.json` (`knife`), `MouthCheck` |

5 Dec: the ropeway's cabins ride ON the cables (the path had 6 m of sag, the built ropes are straight), the carriage turns
with the slope, a solid floor, two riders beside him; E at the station's ENTRY goes up to the platform and arriving lets him
out at the door (`RopewayGate`). Tower 360: riders in the other seats, the camera from outside the ring.
5 Dec: the zip line shows its cable (thick, light, over the built black one), a trolley on it, a handle, a side camera; the
trees on its way go at run time (`TreeRenderer.ClearLine`). Its old empty seat goes with the next Build World. Mouths checked in Unity (`MouthCheck.Shots`); blend shape normals are off, calculated ones drew
black lines. Open: the `goan_*` people (Dhanu, Chacha, Pinku, the cook) have no mouth shapes; a dialogue with the new
mouths in Play; the ropeway's stairs on foot (not needed any more).
Ride tests: `call RideTest.Go / Use / State` (Bridge/arg.txt = rope0, rope1, t360, zip, kart, bump).

### 4 Dec 2026 (afternoon, second PC) - story missions 2.G to 10.4, all 28 written (owner: "tum aage ke missions bnaao..phir correction baad me krenge")
- **On the next PC:** pull, then Nainital > 2. Build World if it has not been built since 4 Dec (2.2's karts and the temple bells come with it; the new missions themselves need no build). Jump to any mission: Nainital > Test: mission se shuru.
- **What each mission is, where, and what he may want to change:** docs/STORY.md "Chapters 2.G to 10".
- **State:** the test bot has played all 28 to the end (4 Dec evening), and a picture of every scene was looked at; none played by a person yet, so how long and how hard they feel is still to be judged.
- **Voices** are free drafts; ElevenLabs after he approves the dialogue (same section).
- **Fixed on the way:** being put somewhere lower (a story cut, a bus ride, SAFAR) counted as a fall and could knock the player out (`CharacterMotor.Teleports`); a step's time limit ran on into the next step (`MissionManager`).

### 4 Dec 2026 (after midnight, main PC) - bells you ring at Naina Devi, flags in the wind, shops shut 11-11:30 PM, Chapter 2.2 Fun at Tower 360 (owner: "mandir me ghanta bjaane ka, flags jitne hai vo thoda havaa jaisa animation dein..or suno 11 pm se 11:30 pm tk dukaain bnd sab..phir aage mission ke kaam pe lgjaao")
- **Temple bells (`Runtime/World/TempleBell.cs`, `Editor/LandmarkBuilder.NainaDevi.cs` NainaBells / NainaBellObjects)**: the three brass bells on the bell gate are their own objects now (pivot at the hang point, a clapper inside), not part of the gate's mesh. Walk up and press E ("Ghanta bajao" / "Ghanti bajao"): it strikes at once and swings away from you as a damped pendulum, striking again at each big swing, softer each time (Resources/Audio/temple_bell if present, else `AudioSynth.Bell`). The big one is lower-pitched; static event `TempleBell.Rung` for missions.
- **Flags in the wind (`Shaders/NtWind.hlsl`, cloth material `_ClothFlags`)**: every pennant (`LandmarkBuilder.Flag`: Naina Devi, Gurudwara Nishan Sahib, temples) is now a 10 x 3 strip that waves from the pole out, more at the tip, faster and wider out there; every hanging flag (prayer-flag strings at Snow View and Naina Devi, the park's box flags; `HangFlag`) swings along the wind and flutters. Each flag has its own phase. The vertex tags ride in uv0 (mode, seed, distance from the hoist), so every pass (forward, shadow, depth, normals, GBuffer) moves the same way. Only in Play / with time running; the editor still shots show them at rest.
- **Shops shut 11-11:30 PM (`Runtime/World/TownClock.cs`)**: each shop shuts at its own minute between 23:00 and 23:30 (hashed from where it stands) and opens between 8:30 and 9:30 AM. Walk-in Mall shops and the nine eateries pull a steel shutter down (`ShopShutter.cs`, 3.5 s roll when you are near, a collider while down); the keeper, the till and the restaurant follow the same clock ("... band hai - subah 9:05 AM khulegi").
- **Chapter 2.2 Fun at Tower 360 (`Runtime/Story/Chapter2.cs` Park, `KartTrack.cs`, `BumperArena.cs`, lines `Tools/story/scenes/c2_park.json`)**: after 2.1 Bunty calls ("Pappu mera dost hai"); at the Snow View Adventure Park's go-kart counter Pappu (new, voice Abhii) starts a 4-lap race against three AI karts, the player from the back of the grid (countdown, laps, place on screen; brake before the tyre-walled turns). Then a minute in the bumping cars against five others, the bumps counted. Pay: 1st Rs 300 / 2nd Rs 150 / 3rd Rs 50 + Rs 10 a bump (max Rs 150). Open 10 AM-7 PM (`MissionHours`). After 2.2 both are rides anyone can pay for (race Rs 150, prize Rs 200 / 100; bumping Rs 100). The karts and cars are made at run time (the yards in the editor are empty); the old parked karts / cars are gone. 11 new voice lines, checked with speech-to-text.
- **Played in the editor (4 Dec, GUI through the bridge, his save kept by PlayTest.Begin/End)**:
  - The big bell: "Ring the bell" shows, the bell swings (1.7° → 5.7° → -1.1° → 0.5° over ~10 s) and settles.
  - Shutters: 0 of 108 down at 22:54, 49 at 23:15, all 108 at 23:36. Gyani rolls down in front of the player.
  - Flags: two frames 0.35 s apart differ only at the flags, the trees and the people.
  - 2.2 from the start: Pappu's talk; the race (4 laps in 38 s, ~9.5 s a lap; the test autopilot came 2nd from the back of the grid); the bumping cars; paid Rs 150.
- **Fixed from that play test**:
  - **Bumping cars piled up** (`BumperArena.cs`): all six jammed onto the player and pushed there, 0 bumps in a minute. Now a car that knocks or is stuck backs out with a twist and picks a new aim. The player's hit is read before the bounce: it was read after, which left a fast hit an eighth of its speed, so almost none counted. Re-test: 28 bumps in the minute.
  - **Shop lights behind the shutter**: an eatery's or a walk-in shop's own lamps go out while its shutter is down (`InteriorZone.cs`). A house's porch bulb is no longer put on a walk-in shop or eatery front (`WorldBuilder.NightLights.cs`): one sat in Gyani's door, glared inside and lit a hot spot on the shutter all night.
  - **Place card**: a long name ("Adventure Park (Snow View)") shrinks onto one line instead of running over the clock (`HUD.cs`).
  - **Bumping-car roof**: the front middle post stood in the way in; now two posts flank the gap (`LandmarkBuilder.SnowViewPark.cs`).
- **Start from any story mission (owner: "editor me or phone testing dono me custom mission set krne ka option aaye..mtlb uske aage se shuru hoga")**: `Runtime/Story/StoryJump.cs`. Editor: **Nainital > Test: mission se shuru...** - pick one, Play starts straight in the game from it (desktop or phone view); his own save is taken first and comes back after Play (TestSave). In Play the pick jumps at once. Phone / build: DEV panel (cheat DEV or F3) > MISSION SE SHURU, with a Yes / No (that changes the save). What it does: every story mission before it passed, it and the later ones forgotten; the licence flags the passed ones leave (c1_ll, dl_car, dl_bike) set, retest flags cleared; money at least Rs 2,000 + the skipped rewards; the clock moved into the mission's hours; the player by its yellow marker (E) - a mission with no marker begins by itself. Compiled in the open editor; not played yet.
- Test helpers: `PlayTest.AutoRides` (the kart and the bumping car drive themselves), `RideReport`, `Hour`, `ToBell`, `BellReport`, `ShutReport`.

### 3 Dec 2026 (late night, main PC) - Naina Devi: depth, real textures, soft edges (owner: "naina devi me depth bnaado..bahut basic texture hain..tgda krdo"; "my concern is sharp edges..curvy krdo na thoda thoda")
- **Depth (`Editor/LandmarkBuilder.NainaDevi.cs`, the video's frames at 1:44-2:20 and 3:12-3:42)**: the plinth has a granite skirting, a granite coping band round its edge, cladding joints, five steps with granite nosings and a gold railing on red posts (gold caps, turned knobs, balusters, lozenges) on its three closed sides; the sanctum has corner and face pilasters, raised panel frames, two cornice courses with dentils, pointed pink windows in frames on three sides; the door is three stepped silver / gold / silver frames, two gold leaves with raised panels, a gold medallion, a marigold toran, a threshold and gold railings either side; twelve yellow posts on granite feet with gold rings and flared gold capitals, wound in gold LEDs; a yellow soffit, a white fascia and a valance of drops; corrugation ribs and hip caps on the red tin; pilasters and framed lavender niches on the drum; a ribbed spire with hip caps and a turned kalash. The court has polished marble slabs, a third of them a shade warmer or greyer, fine grey joints, granite bands at its edge and round the temple. The Hanuman shrine's and the left row's pillars are round granite with orange bases and capitals; the bell gate has lavender columns ringed in red, an orange arch and three turned brass bells; the peepals' planters hold real forest trees (`NainaCourtTrees`, planted by `WorldBuilder.BuildTrees`, banj oak) instead of ball crowns.
- **Real textures (`Editor/LandmarkBuilder.PhotoReal.cs`)**: any part can now take a real skin with its own tint (`Real(Skin, colour)`: UV x >= 4 carries the skin, y the tint), not only the atlas colours. New skins made once into `Assets/Nainital/Generated/`: `T_MarbleFine` (polished, low-contrast thin veins) and `T_Granite` (salt-and-pepper grains), plus Silver. `Detail(uv)` parts render but do not collide (ribs, balusters, joints) so the collider stays light.
- **Soft edges**: `RoundBox` (edges and corners rounded with smooth normals), `SmoothCyl` (posts and pillars shade round) and `SmoothLathe` (kalash, bells, knobs, the planter's rim, the chhatris' domes) at the end of NainaDevi.cs; almost every box of the place goes through them. On a real skin the rounded mesh only renders and a plain box (an eight-sided one for cylinders) collides (`ColliderOnly`, UV y >= 8192). The main roof is no longer two flat pitches: it flares out at the eave (`FlaredRoof`, five profile points, steeper as it rises, smooth down each side) with ribs running straight down the slope to the hips; the bell gate's arch has 24 pieces (was 12).
- **Quick look without Build World**: batch `call LandmarkBuilder.RebuildNainaDeviBatch` rebuilds only Naina Devi in the saved scene (~1 min); trees and LEDs come only with Build World.

### 3 Dec 2026 (night, second PC) - lanes a bike goes up to every house, earth paths off the highways, Naina Devi's court below its gate, the Gurudwara's front (owner: "adhoore waale poore kro...abhi missions aage mt bhdaao"; "jahan road bnd krrhe ho na..wahan se baaki ghro ke liye ek bike chlaane layak ptli road bnaa dena"; "naina devi mandir is still wrong layout built"; Gurudwara "is video se idea lelo")
- **On the next PC: pull, then Nainital > 2. Build World** (the world is not in git). Built once on the second PC (Unity 6000.3.28) with the lanes, the earth-path fix, the new Naina Devi and the Gurudwara; the two house-loop skips below (Naina Devi's court houses, Upper Mall duplicates) were compile-checked only - they come in with the next Build World. Then look (Shots/ is not in git: take them there): lanes from above and on the ground, Naina Devi from the top of the steps and from the court, the Gurudwara front; the Mall shops audit (`call MallShopsCheck.Audit` -> `Logs/mallshops_audit.txt`).
- **Lanes and stairs (`Tools/roads/hill_lanes.py` -> `Data/extra_roads.json`, `Editor/WorldBuilder.HillLanes.cs`)**: the whole map now (was the two hillsides only): every house 14 m or more from a road gets a way, laid a house at a time nearest first over the real slope, joining the roads or the lanes already laid. A lane is cement a bike goes up (2 m; 2.5 m serving 8+ houses; 3 m serving 30+), climbing straight or in zig-zags up to 28 %; a stair only where no lane can climb (cost 5 + 3 x grade a metre against a lane's 1 + (grade/0.25)^2). Result: 5,109 houses far from a road, 4,760 given a way, 3,551 of them all the way by bike; 4,438 lanes 109 km, 1,144 stairs 17 km. Not in world.json: traffic, lamps, walls, shops and the roads' ground are as before. Build World: step "Hill lanes and stairs" right after the roads' ground - the ground under each way set to its smoothed line (+-6 m for a lane, +-3 m for a stair; samples under a mapped road left to the road), two bank rings, painted into the road mask (lanes: the grey cement channel; stairs: grey pavers); the houses are built after it, on it. Step "Hill stairs" on the final ground: treads level with the ground at their upper edge (0.17 m risers where gentle, up to ~0.28 m), risers, sides, a collider (MeshCollider per 250 m piece). Trees, rocks (`DropOffHillWays`) and grass (`FillGrassMask`) keep off them.
- **Earth paths off the highways** (owner: "kuch highways ko kaccha road krdiya..street view me dekho ki weidth or material kya hai"; Street View, `Tools/streetview/earth_roads_route.py` + `sv.js`, car panos of Aug 2022): the bodies of the Naini Peak trail, the Tiffin Top bridleway and the Land's End track have no car coverage and no road on the satellite - real earth trails, they stay earth. Their ends are paved: Kilbury Rd at the trail's start, UT SH 41 / Kaladhungi Road at Barapathar (the bridleway ran ~200 m beside it, 7-15 m off, a strip of earth along the highway), the Haldwani road at the south path's end. `DirtKeep` (HillLanes.cs, used by BuildRoads): no earth painted within a paved road's half width + 1 m, and none where a path runs within 12 m of one for 30 m or more.
- **Naina Devi (`Editor/LandmarkBuilder.NainaDevi.cs`, the owner's video youtube dIrYWeXXAHs from 10:35, frames in `D:\Unity\ref\naina_yt_dec3\`)**: was a raised plinth with the gate behind the dharamshala. Now: from the red gate on the Tibetan market square a wide flight of marble steps goes DOWN 1.9 m into one open court of grey-white marble that runs to the lake's railing (two white chhatris on it); the main temple on a marble plinth with steps along its front (to the way in): white sanctum in a ring of slim yellow posts under a wide square red tin roof, white eight-sided drum with lavender niches between yellow bands, red spire, gold kalash; the Hanuman shrine at the foot of the steps on the right with the big brass bell; a row of orange two-storey shrines with balconies along the left; the pink dharamshala at the back left; a peepal on a round marble planter; benches, notice boards, flags, bulbs. Step "Naina Devi plan" (before the houses) sets the site 21 m behind the gate along the way in, lowers the court's ground and a ramp under the steps, and lists the data's houses in the court (left out in the house loop after their random draws: the rest of the town unchanged). The chowk's edge wall stays open at the steps. "Worship places: rebuild in place" still works (the ViewShot marker carries the new site).
- **Gurudwara front (the owner's short youtube u_ONU5Bp1qY)**: the yellow arch out in the forecourt and the steel shed are gone; a white portal built onto the front (two square pillars, a deep lintel with the gold khanda) with a steel arch of rings under it, gold letters "GURUDWARA SHRI" / "GURU SINGH SABHA" on a white band either side, terracotta pavers, potted plants, the Nishan Sahib either side.
- **Mall shops toward 90 %**: step "Mall Road shops plan": near Upper Mall, of two data houses sharing 45 %+ of the smaller one's area, the smaller is left out (after its random draws) - the 18 fronts that had a second house over them should open. Not built yet: check the "Mall Road shops plan" line and the audit after Build World. Left from the last audit: 5 doors blocked by a neighbour room's colliders, 3 by the Mall hill wall, 6 rooms with ground over the floor.
- **Second PC**: `Tools/pipeline/compile_check.py`, `run_photobatch.ps1`, `run_photobatch_guarded.ps1` fall back to `D:\Unity\Hub\Editor\6000.3.28f1` when 6000.4.1f1 is not installed.

### 3 Dec 2026 (evening) - Upper Mall's shops you walk into; no pink buransh, no bushes / litter step (owner: "jaise tumne interiors bnaaye the kuch..aise hi 90% mall road ki dukaano bhi krna hai"; "tum theek krdo sab, perfect krdo")
- **What was there first (not kept)**: a pass that afternoon (another agent) put a press-E door on 125 shop fronts that carried the player into a box room built 320 m over the shop (flat atlas boxes, TextMesh labels). Taken out: its files are in `D:\NainiTA_backup\codex_mall_teleport_3dec\` (outside the repo), its lines in `SaveGame.cs`, `PlayerController.cs`, `Glyph3D.cs`, `WorldBuilder.Mall*.cs` reverted.
- **Now (`Editor/MallShops.cs`)**: like the nine eateries, you walk straight in. An Upper Mall shop house is built as before (same BuildingKit call, same random draws) but only above its ground floor is kept; its ground floor is rebuilt (sides / back as BuildingKit, plinths, the front band) and each ~4 m unit of its front that is not a shutter gets a room: as deep as the house allows before another house of the data begins (rows overlap), floor level with the step, painted plaster / planks / tiles / stone (PBR), a cornice, tube lights, the shop's name in 3D letters on the back wall, a counter with the shopkeeper behind it (`Runtime/World/MallShopKeeper.cs`, spawned within 14 m), and by kind: folded stacks and rails of clothes, shelves of books / candles / brass bowls / shoes / bags / jars and fruit crates, chemist's drawers and the green cross, spectacles and an eye chart, phones under glass, a bank's teller counter and ATM, a travel desk, a hotel reception with keys and a sofa, glass cases of sweets and cakes, and cafes / dhabas / fast food / ice cream with tables you sit at and order (`Restaurant`, `populateRange` 16 m). Each shop sells its own goods at its counter (`Shop`, ShopCatalog). Glass fronts get real glass with the door open. The hill under a room is dug out. The eight old pavement shops on Upper Mall (`LandmarkBuilder.Shops`) are not built any more.
- **Light**: `Shaders/InteriorLit.shader` (URP Lit + vertex colour: tint, and the room's light baked per vertex with corner darkening), so all rooms look lit day and night without a real light each; one real light per room only while the camera is at / in it (`InteriorZone`, its reverb off for shops; `InteriorZone`'s `GetComponent ?? Add` bug that threw in the editor for every eatery fixed).
- **Quick look without Build World**: menu **Nainital > Mall Road shops: rebuild in place** (or batch `call MallShops.RebuildInPlace`) rebuilds the rooms from `Generated/mall_shops.json`. Checks: `call MallShopsCheck.Audit` (Logs/mallshops_audit.txt), `call MallShopsCheck.Shots` (Shots/mallshops/).
- **Trees**: the buransh (tree type 4, pink blossom balls and a pink crown from afar) grows as a banj oak now, same places. **Bushes and litter** (`FillEmptyGround`): the step is off in Build World (the owner removed them: lag); the menu can still run it.
- **Built and checked (this PC, Unity 6000.3.28)**: 99 walk-in rooms of 134 units on 81 houses (74%); 26 units stay shutters because another house of the data stands right behind (18 of them overlap the front itself: two data houses on one spot) - next: sort those pairs out to reach ~90%. Audit (`Logs/mallshops_audit.txt`): doors blocked 11 (were 64 before the doorway rule), ground over a floor in 6 (were 34 before the late dig step "Mall Road shops: the hill out from under their rooms"), no other house inside a room; house count unchanged (4917). Shots: `Shots/mallshops/` (sheets `sheet_in_*.jpg`, `sheet_out_*.jpg`).
- **Roads - started, not in the game yet**: OSM maps only ~157 roads in the box (the game has 138 of them), so the lanes and steps up to the hillside houses were never in the data: above Upper Mall half of 1035 houses stand 60 m+ from any road, above Thandi Sadak 286 of 372 are 30 m+ away. `Tools/roads/hill_lanes.py` grows a network of cement lanes and stone steps from the roads to those houses over the real slope (merging, branching, width by houses served, clear of every house) into `Assets/Nainital/Data/extra_roads.json` (1546 ways, ~32 km; nothing of world.json changes). Still to do: WorldBuilder reading it, real stairs on the "steps" parts, a look in shots; and the earth roads (bridleway to Land's End / Tiffin Top, the track by Lover's Point, the Naini Peak trail) checked against Street View (Aug 2022 panos found on their ends) for width and surface.

### 3 Dec 2026 (later) - nine Mall Road eateries you walk into (owner: "mall road pe ... kareeb 8-9 interior waale restaurant, dine in, and themed jagah"; "brand name real waale se thoda alag rkhna")
- **Which**: nine real eateries found on Google Maps and looked at on Street View, each in the house of the data on its pin, under a name a little off the real one: **Dominic's Pizza** (Domino's, 65 Mall Rd), **Saklee's** (Sakley's, beside the Chocolate Room), **Burger Sardar** (Burger Singh, Mallital), **Cafe Lakeview** (Cafe LakeSide; its inside from its 360 photo: stone wall, mustard banquette, glass pendants, beams, fairy lights), **Machaan** (Machan: red letters on black; a tree-house inside), **Gyani Ice Cream** (Giani's), **Walnut Factory** (Belgian Waffle's spot; the Hazelnut Factory is in the Tibetan market's stalls), **New Nanak** (Nanak, beside Sardar Sons and Bata), **Zuby's Kitchen** (Zooby's).
- **How** (`Editor/LandmarkBuilder.Eateries.cs`): a plan step before Buildings picks the house nearest the pin, its side facing the nearest road (the shop front) and the floor (the ground outside the door), digs the hill out of the room and leaves out data houses standing inside the room. In the house loop (`WorldBuilder.BuildBuildings`) the house stands from its first floor up (BuildingKit, same colours and roof) and the ground floor is the eatery: glass front, name board with 3D letters, an open door; inside Poly Haven scans / tiles / painted plaster, a counter of its kind (pizza oven, cake case, ice-cream freezer, grill, tandoor, coffee machine, chocolates), tables and chairs that are `RestaurantSeat`s (sit -> menu -> the waiter brings it; townsfolk at the other tables), pendants, pictures, plants, fans / neon / fairy lights / creepers by theme, its own lights (`InteriorZone`, on only near by), a warm wash on the street at night, a rain roof. Left-out and replaced houses still go through BuildingKit unseen, so every other house's random picks stay as they were.
- 13 new meals (`Runtime/Core/Inventory.cs`: burger, fries, shake, sundae, waffle, brownie, pastry, garlic bread, pasta, dal makhani, paneer, biryani, kebab) with English / Hindi in `Tools/loc/strings_shops.tsv` (built); plate colours per dish (`Runtime/Interaction/Restaurant.cs`).
- Shots: `Shots/eat_sheet_a/b/c.jpg` (first build). Fixed after it: stained plaster scan -> painted walls with the plaster's relief; data houses inside a room left out (Dominic's had a whole house and its shop front inside, Walnut Factory and Gyani a neighbour's wall); 4.5 m rooms (Gyani, Machaan) get a row of tables. Needs Build World. Not played in Play mode yet.
- **Next (owner's list, in this order)**: (1) Naina Devi, the Gurudwara and the Jama Masjid photoreal - see docs/TRACKER.md 3 Dec "Next"; (2) houses and trees as in the satellite round the lake; (3) LAST: every road of the map, houses joined to roads, without disturbing what exists.

### 3 Dec 2026 - far lights: the town glitters from the peaks (owner, night photos from Naina / Cheena Peak: "door se lights bnd hojaati hai... vo hi lights kuch lightest form me dikhe")
- **Why it went dark**: a lamp halo 1-2 km off is far under a pixel and fell between pixels; the pixel-size floor never ran because a flipped projection (render texture on D3D) has `UNITY_MATRIX_P._m11 < 0` (now `abs`).
- **`Shaders/LampGlow.shader`**: every halo keeps >= 1.35 px of radius (`FarDotPx`); once that small it is a soft point, strength `pow(size / floor, law)` x 1.7 (`FarDotGain`, the haze pass after it eats much), law 0.6 for bulbs / windows, 1.6 for the 5 cm festive LEDs (rows of them summed into one white band round the Mall), far points lean warm, Unity fog takes a far point only a quarter way. Lake streaks lose strength past 400 m (a whole shore of widened streaks was one white band).
- **Far window lights** (`WorldBuilder.LampGlow.cs`, `WorldBuilder.HouseBoxes` filled in the house loop): ~9,300 warm / some white points on 4,200 houses, a storey at a time on a random face, shown only past 180-290 m (uv2.y) where the real windows are a pixel; in play only the hour's share stays lit (same `LitShare` as `NainitalRooms.hlsl`, after midnight most go dark).
- Checked in shots `Shots/nl8_sheet.jpg` (peak / Snow View / over Tallital / near houses); A/B against far points off: near views unchanged. Needs Build World (done locally). Not played in Play mode / on the phone yet.
- **Later (owner: "dark jyada hora hai game me..ek base hlka sa light... in points ki bloom bhda do... ditto ref images")**: far points of bulbs and windows get their own bloom (`FarGlowR` 3.2 x the core, `FarGlowAmt` 0.11; not the LEDs: overdraw), a brighter gaussian core, warmer tint (1.15, 0.88, 0.56). Night base light: ambient x1.6 (`DayNightCycle` skyNight / eqNight / grNight), moon 0.2 -> 0.27, night haze a lighter navy, night grade exposure 0.1 -> 0.35 (`WorldBuilder` + the built `Generated/NainitalNight.asset`), sky floor a deeper indigo (`Sky.shader`). Shots: `Shots/nw_peak.png`, `Shots/nn_sheet.jpg`. Not pushed (owner: "abhi push mt kro").
- **Baked light (APV) - tried, parked** (owner: "kya poori lights bake nhi hoskti?"): the whole-map bake ran the PC out of memory (36 GB, crash, Wi-Fi down); a small Mall Road bake worked inside its box (warm lamp bounce on the walls) but changed URP Lit landmarks far outside it (the Capitol brown by day), so it is out of the scene again (`Editor/ProbeGI.cs`: BakeTest / Bake / Remove; details in docs/TRACKER.md 3 Dec). No lightmaps or probe data in the project.

### 2 Dec 2026 (later) - driving tests, bike arrows on the phone (owner: "gaadi hava se girti hai..pehle hi damage", "speed pe baar baar alert", "tips bulva skte ho")
- **Phone**: a bike / scooty drives with the car's arrow buttons (left / right, race, brake), not the joystick; the hand-brake button reads "Brake".
- **Test vehicle** (`Chapter1.DriveTest`): set down on the ground under the road point (short ray from road height) and along the slope (the start is a ~7% hill; it stood level, sank one end and dropped the other), held still (FreezeAll) until he is aboard, then free; no damage, touches or "fell" until 3 s and 3 m after that (a scooty knocked over before stands up again).
- **Examiner**: "Dheere!" once a test. Tips (8 new ElevenLabs lines in c1_test, checked by speech-to-text): before sharp bends on the route ("mod ki ulti taraf thodi jagah lo, phir andar kaato", brake before the bend, horn on a blind bend, don't cut early / lean the scooty), steep descent / climb, keep left. One per 15 s, six at most.
- Compile-checked; not played yet.

### 2 Dec 2026 - mission hours + ride stops on the road (owner: "aadhi raat me bhi mission allow hore hain", "customer ko road pe rkho")
- **Mission hours** (`Missions/MissionHours.cs`): each job begins only in its hours (Sharma ji 8 AM-8 PM, Bunty 9 AM-7 PM, ARTO 10 AM-5 PM, tests 10 AM-4 PM, tour 7 AM-4 PM, tourists 7 AM-9 PM). Closed: grey marker / radar M, no "!", no job people; near it a toast says when it opens (night: sleep, wake at 7). The call after a mission shows the next one's hours.
- **2.1 tour**: Mrs. Bansal waits on the kerb of the road nearest the boat point (the boat point is ~80 m from any road); every point's stop, marker and GPS are on the nearest road (`Chapter2.StopFor`), never inside the place. The old search used height 0, so hill places found no road and the stop fell inside them.
- Compile-checked; not played yet.

### 2 Dec 2026 - phone controls for every key (owner: "missions me kehra bike pe bethne ke liye E dabao..pr whan E kaise dbaaye")
- **Use button on demand**: a step that reads E itself (Uncle's bike in 0.3, a mission's "press E here") calls `GameInput.AskUse(label)` every frame; the phone shows the Use button with that word (Baitho). Hints name the button on a phone (`GameInput.KeyName`, `TouchUI`).
- **New buttons**: **Sawari** (J: hire an auto beside it; Utro while riding), **Radio** (R, while the radio plays), **Skip** ring holdable on a phone (cutscenes, Uncle's ride), **Band karo** in bowling.
- **Phone**: a round **X** beside the open phone, and a tap outside closes it (the open phone covered its own button).
- **Texts**: toasts / steps / banners that name keys have phone versions (`Input/TouchWords.cs`, English + Hindi in `Tools/loc/strings_touch.tsv`); phone help page `HUD_HELP_TOUCH`. A new text that names a key: add it to both.
- Compile-checked (`compile_check.py`); not play-tested on the phone yet.

### 1-2 Dec 2026 - Naina Horizons: name, teaser timeline, real sun, skies, lake mirror, hill clouds, dev mode, street lamps (details: docs/TRACKER.md "1 Dec" / "1-2 Dec")
- **Name**: the game is **Naina Horizons** (boot, main menu, app name, help, bug paths). Player folders keep "NainiTA". The main menu has its own **portrait layout**.
- **Teaser**: one Timeline, object **Teaser** in the Nainital scene (EditorOnly: never in a build). It has a free camera (Activation + Animation tracks), **game actions as Signals** (SignalReceiver -> `TeaserActions`: Hour, Busy, Crowd, PlayerAt, Walk, Car, MenuHover, Title...; arguments editable in the Inspector), and the voice track. Record: `call Teaser.BeginMenu`, then menu **Nainital > Teaser > Record** -> `Cinematics/teaser/NainaHorizons_timeline_9x16.mp4`. **"Build teaser timeline" overwrites hand edits.** VO: `docs/promo/naina_vo_hindi_v2.mp3`.
- **Build World keeps the hand-made timelines** (Teaser, CinematicAnimation, MorningShot): `KeepOnRebuild` saves them as prefabs before and restores them with their bindings after.
- **Real sun** for Nainital (`DayNightCycle.dayOfYear`, default 15 Oct: rise 6:13, set 17:42).
- **Skies**: orange sunrise/sunset band, blue hour, indigo night, clouds lit gold/orange from below, **mackerel sky** (`_AltoCover`), **monsoon drama** (`_CloudDrama`).
- **Lake**: light, clear blue water. **Planar mirror** (`LakeReflection`), soft and weak on purpose (owner: "bahut reflective..sharp lights" fixed). Low quality = off.
- **Clouds on the hills** (`HillClouds`, Resources/Shaders/HillCloud): patches on the slopes, amount from the weather.
- **Dev mode**: **F3** or cheat **DEV**. Time, day, weather, sky sliders, presets, **drive anything** (no DL / story lock), HUD, busy town, quality. Owner photo refs: `docs/refs/weather_2026-12-01/`.
- **Mall Road crowd**: no walking into walls or railings to reach a door on the other level (they leave by their walkway); no walkers on the deck side strips; ~97% of the ground-floor shops open and lit.
- **Street lamps**: spot lights pointing down (pools under the lamps, dark poles), small halo cores; the wide glow only in fog or rain. Tune in LampManager: Lamp Range / Intensity / Cone.
- IPA of 2 Dec 00:59 has everything except the street-lamp fix.

### PENDING - next session starts here (25 Nov 2026, day)

- The 24 Nov memory-fix IPA works on his iPhone (no crash, 25 Nov).
- Sounds in 3D at places: done in code + Build World (below); not yet heard in Play / on the phone. Check: Play at dawn
  (hour 6) in the woods (birds + rooster near) and on Mall Road (no rooster, birds faint).

- The barricades of the Mallital one-way are BACK (26 Nov, below).
- 28 Nov: Chapter 0's 27 voice lines are now ElevenLabs voices with emotion (docs/STORY.md, "Dialogue"). Same files and
  GUIDs, so the Timelines took them as they are. Waiting for the owner's ears; not yet heard in Play.
- 28 Nov: story cast looks (Papa, Mummy, Uncle, doctor in a white coat, landlord, nurse in white), all six Chapter 0
  timelines re-baked, the camera no longer swings through cuts (`StoryAnimFix`), car inside without stray cubes. Lipsync
  started and parked (docs/STORY.md): the prefabs are on the FBX meshes again.
- 29 Nov: the 7 story people have real mouths made in Blender (lips that part, mouth inside, teeth, gums) with shapes
  Jaw_Open / Mouth_O / Mouth_Wide / Mouth_Press (docs/STORY.md "Mouths"), moved by the voice while a line plays
  (`MouthTalk`, Timelines and Cutscene).
- 29 Nov: every cutscene has a film look (grade, focus on the speaker, a key light on faces, hand-held camera, 2.39:1
  bars: `StoryCinema`) and sound design (ambience, engine, crash, ringing ears, heartbeat, fire, sirens, drones, keys).
- 29 Nov (03:30): **Chapter 1 IN PROGRESS, half built, not playable yet** (docs/TRACKER.md "Chapter 1 started"). In:
  the side mission tracker (dots + a bar on the current step, HUD), J = ride an auto / tirri as a passenger (AutoRide,
  fare Rs 30 + Rs 15/km), the driving licence lock (no car before the car test, no bike/scooty before the scooty test:
  `StoryRules.Refuse`), the Chapter 1 cast with Blender mouths (Sharma ji, Bunty, Babu ji, examiner), people standing
  in the world who talk / follow / ride along (`StoryNpc`), the DL card check (`LicenceCard`). Not yet: Chapter1.cs (the
  five missions and the jobs), the scene lines + voices, signboards, play tests.

### 27 Nov 2026 - Timeline cutscenes, the sun fix, cinematics and the trailer (CLAUDE.md "Cinematics")

| What | Where | File |
|---|---|---|
| Chapter 0's cutscenes are Unity Timelines the owner can edit (vehicles, cameras, body animations, lines, QTE cues); the rest of the world freezes during a scene (time, traffic, sounds, loops) | scene `Story_C0.unity`; `call StoryTimelineBaker.BakeChapter0` (arg `force [id]`) | `Editor/StoryTimelineBaker.cs`, `Runtime/Story/Timeline/`, `Assets/Nainital/Story/Chapter0/` |
| The crash: the car flips onto its roof ON the road, Nikhil is dragged out through the window; a real car interior (seats, dashboard, wheel) | Haldwani road bend | `StoryTimelineBaker.cs`, `StorySets.cs` |
| A curvy highway tail before the trip's start (the car comes from behind) | south of (150, -3240) | `Data/world.json` |
| **Sun fix**: a game started by day kept the scene's sun (30 degrees up, north-east) all day - Mall Road always in the hill's shade, no shadows | - | `Runtime/World/DayNightCycle.cs` |
| Cinematic renders of the owner's timelines (4K stills / 4K60 shots, best shadows, lamp + headlight shadows), the MorningShot timeline (lake water to Naina Peak at 6:15) | `call CinemaReel.Timeline` / `MakeMorningShot` | `Editor/CinemaReel.cs`, `Runtime/Dev/CinemaRunner.cs`, `Assets/Nainital/Cinematics/` |
| The trailer "First Glimpse of NainiVerse : The Story of Lake City" (1080p60, day -> strobe -> night per shot, titles, sound) | `python Tools/trailer/build.py all` | `Tools/trailer/` |

### 26 Nov 2026 - story missions: Chapter 0 (prologue) built and played through (docs/STORY.md)

| What | Where | File |
|---|---|---|
| The 8 old demo missions are gone; MissionManager runs the story's chain (only the next mission open, ones that follow start by themselves, a failed one retries from its checkpoint) | - | `Runtime/Missions/MissionManager.cs`, `StorySteps.cs`, `Runtime/Story/StoryMissions.cs` |
| 0.0 the crash on the Haldwani highway (QTE out of the burning car), 0.0b the ambulance, 0.0c the hospital, 0.1 Mall Road tutorial, 0.2 Uncle -> follow -> the Zoo Road house -> sleep = save | bend (267, -3034); Lower Mall (833, -896), Uncle (804, -743) | `Runtime/Story/Chapter0.cs`, `Tools/story/scenes/c0_*.json` |
| Every line in Hindi + English, voiced (edge-tts, a voice per character); `python Tools/story/build_story.py` writes the scenes, the voices and the loc rows | - | `Tools/story/`, `Resources/Voices/Story/` |
| Cutscene: set pieces in code (`call`), seats (`sit`), the viewer's look round, shake, sounds, a camera riding a car (`follow` rigid) | - | `Runtime/Story/Cutscene.cs` |

### 26 Nov 2026 - one-way barricades back, each one movable (owner: "single mesh me poora barricade taaki main move krsku..har barricade ko invidually join krdo")

| What | Where | File |
|---|---|---|
| The "One-way barricades" step is on again, same places as 24 Nov | Mall end of the Bada Bazar road; SBM tiraha on the Jama Masjid road | `Editor/WorldBuilder.cs` |
| Each barricade = ONE object, ONE mesh (rails, legs, stripes, red board, NO ENTRY letters), pivot on the ground at its middle: `Barricade 1`, `Barricade 2`; each ONE WAY board = its own object (`One way board 1/2`, pivot at the pole's foot). Under `One-way barricades (Mallital)`. Move one, then Nainital > Keep my move so Build World keeps it | Mallital | `Editor/WorldBuilder.OneWay.cs` (`Letters()` writes 3D letters into the same mesh) |

### 25 Nov 2026 (day) - birds and roosters only at places, heard from there (owner: "chidiya ka sound 3d space pe ho... har jagah murga, chidiya sunaai dera.. kuch places pe set rkdo")

- New sound zones (`WorldBuilder.Sound.cs`, `AudioManager.Zone.Birds = 6, Rooster = 7`): birds from tree clusters (80 m
  cells with 12+ trees, 60 m+ from the Mall / bazaars / bus stand; ~5100) and every 60 m round the lake outside the Mall;
  roosters from house clusters (120 m cells, 6+ houses, 150 m+ from town, every other one by a fixed hash; ~138).
- `AudioManager`: the bird beds (`amb_birds_day/morning`) scale with the birds-zone nearness (no 2D birds everywhere;
  `amb_forest` keeps 15 %); chirps play IN the nearest bird zone's trees (3D, 110 m), more often near them and at dawn;
  the rooster crows from the nearest hen houses only (200 m reach: the Mall's nearest is ~234 m away); a dog barks from
  a real dog within 70 m (`Animal.Live`), else only a far bark at night; a cow moos only where a real cow is.
  `AudioManager.NearOf(Zone)` for tests.

### 25 Nov 2026 (02:30) - realism without load: road wear, far culling, phone shadows

- Road wear in the terrain shader (`Shaders/NainitalTerrainRoads.hlsl`, tarmac pixels only, no textures): repair patches
  (16 % of 7 m cells), potholes (7 % of 9 m cells, water in them in the rain), round iron manhole covers (10 % of 23 m
  cells). Trap: editing only the .hlsl does not recompile the terrain shader in batch - touch `NainitalTerrain.shader`.
- `GameSettings.ApplyCull`: vehicles not drawn beyond 140/200/280 m, people and animals beyond 70/100/140 m (Low/Medium/
  High; layers Vehicle 10, Character 9; the player's layer never). `ApplyPhoneShadows`: on phones 40/60/90 m, Low 1024 map.
- Already in the game, not redone: sound zones, lake sounds, birds, chimney smoke / tea steam (AmbientLife), crowd by the
  hour (TownClock), colour grades, reflection probes. Skipped: vertex AO (AtlasLit has no vertex colour; meshes without a
  colour channel risk black on Metal) and occlusion baking (big chunk meshes, memory on the phone).

### 25 Nov 2026 (01:45) - bus stand between the roads, traffic lights movable in the editor, his moves kept (docs/owner_issues_25nov/LIST.md)

- Tallital bus stand: canopy + yard fitted in the strip between the Haldwani highway and the Bhowali road (`BusStrip`,
  `WorldBuilder.BusStandRow.cs`; buses centred, taxis only where there is room - `WorldBuilder.Living.cs`).
- Traffic lights: Build World shows them under **"Traffic Lights (placed)"**; move a post and save the scene ->
  `Assets/Resources/TrafficLightPlaces.json`, the game stands it there (`Editor/TrafficLightPlaces.cs`, `TrafficSignals`).
  Reset: Nainital > Traffic Lights > Back to automatic places.
- **Your own moves survive Build World**: select what you moved, Nainital > Keep my move (selected) ->
  `Data/hand_moves.json` (`Editor/HandMoves.cs`); the Snow View ropeway bench and the Tallital traffic post are in it.

### 24-25 Nov 2026 (night) - iPhone crash + memory, fast IPA, the owner's Tallital list (docs/owner_issues_24nov/LIST.md)

- iPhone stopped after the Unity logo ("level1 is corrupted"): `ArcadeCabinet` lived in `ArcadeScreen.cs`; a component the
  builders put in the scene must be in its own file named like the class. Then iOS killed it at 3072 MB: world meshes now
  render-only (`WorldBuilder.MeshMemory.cs`, ~354 MB), `MemoryLog` prints the footprint to the device log.
- Fast IPA: `Tools/pipeline/make_ipa.ps1 -Mode delta` (`ipa_delta.py` + ccache on the Mac), see the helper-scripts table.
- Owner's list (from the editor, 24 Nov night):
  1. Box motorbikes gone (`WorldBuilder.Town.cs` shop steps, `WorldBuilder.Tallital.cs` terrace).
  2. Tallital lakeside (`WorldBuilder.AmbedkarPark.cs`): the boat stand moved to the real boats (836, -1075, satellite) -
     `BuildJettyAt` lengthens the deck until the boats float; the moored row moved there too (`WorldBuilder.Details.cs`,
     never on ground or across a jetty); green grill along the water from the chowk's terrace to the fork; Dr. Bhimrao
     Ambedkar Park between the road and the water up to the fork (red pavers, grill, red gate pillars + board, statue,
     benches, lamps).
  3. Army Rest gate where the compound's road crosses the wall (`LandmarkBuilder.ArmyRest.cs`); the long yellow building
     (teal tin) on the Bhowali road from the junction towards the bus stand (`WorldBuilder.BusStandRow.cs`).
  4. Lower Mall bend: extra asphalt on the lake side, 2.6 m at the fork easing out over 24 m (`WorldBuilder.LowerMallBend.cs`);
     Ambedkar Park's grill is its boundary. Road data / traffic unchanged.
  5. Floating balconies: Mall Road balconies hang only on houses really built, at their own height (`BuiltHouses`).

### 24 Nov 2026 (01:30) - animals, fire truck, story characters (details: docs/TRACKER.md "24 Nov")

- Cow, dog, cat, monkey: Tripo models rigged by `Tools/animals/rig_animal.py`, in `Assets/Nainital/Animals/Resources/Animals`;
  monkeys added to the game (Naina Devi / Snow View / Tiffin Top troops). Not yet checked in Play: `call AnimalTest.Spawn`.
- Fire truck `truck_fire` in the game (the 101 call), from `Tools/characters/FireTruck_v02.blend`; not yet seen in Play.
- All 12 story characters rigged (Characters/Models: f_ladki, m_player, f_mummy, m_papa, m_uncle, m_dost, f_dost_gf,
  m_doctor, m_landlord, m_hotel, m_rental, m_rto), Humanoid avatars valid; not yet wired into the story.

### PENDING - next session starts here (24 Nov 2026, 04:30; owner: "testing doosre PC pe krlunga")

Later (owner): put the Mallital one-way BARRICADES back - uncomment the "One-way barricades" step in WorldBuilder.cs
(WorldBuilder.OneWay.cs is ready), then Build World. 04:30 changes: no SBM stop, announcements louder + radio ducking,
Land's End stall gone, animals x0.1 (AnimalManager.density), driven buses take no damage. The 3x safari ride passed
(details: docs/TRACKER.md "24 Nov").

### Earlier list (24 Nov 2026, 03:45; owner: "testing doosre PC pe krlunga")

Nothing of 24 Nov has been tried in Play. After pulling: Nainital > 2. Build World (the one-way pieces, barricades and
the road network are built). Then test, in this order (docs/TRACKER.md "24 Nov" has the details):
1. Buses (BusService): stand at Tallital bus stand - a bus leaves every 5 min, the safari every 10; LED boards scroll
   and read right; ride the safari (E at the door): "<stop> aa gaya hai" ~4 s before each stop, "Agla stop ..." as it
   moves off, Hindi voice + chime; it never turns the wrong way down a one-way; `call BusServiceTest.Report` in Play lists
   the trips. Safari route detours near Eco Cave (side loop) - check, adjust BusLines stops if wrong.
2. Traffic: Lower Mall bus stand -> DSA only, Upper Mall back; Mallital one-way (out past Jama Masjid to the SBM tiraha,
   back by Bada Bazar); the two barricades block only the wrong-way half.
3. Animals: `call AnimalTest.Spawn`; punch / kick / car them (they bolt, die as ragdolls), horn (they get off the road),
   dogs by restaurant tables, their sounds.
4. Player = m_player: outfits (shop), seats in vehicles, ragdoll.
5. Fire truck (truck_fire) on a 101 call; the 12 story characters are in Characters/Models (not wired to the story).

### 24 Nov 2026 (03:00) - traffic directions, animals hurt / killed, new player body (docs/TRACKER.md "24 Nov")

- Lower Mall = bus stand -> DSA, Upper Mall = back; Mallital one-way pair (out past Jama Masjid, back past Bada Bazar)
  with one-lane barricades + ONE WAY boards at the exits. Not yet driven in Play.
- Animals flee when hit, die as ragdolls when hit hard; get off the road on a horn; dogs sit by restaurant tables; their
  calls / cries (Mixkit). The player is the new Tripo model `m_player` (outfits remade).

### PENDING - next session starts here (22 Nov 2026, 22:15; owner: "pending me daaldo ... next session me krenge")

1. **Physics: a bike shoves a bus backwards** (owner: "ek bike waala meri bus ko hi dhakka lgaate huye peeche leaaya ...
   wheres physics?"). `BikeRide` is a kinematic body moved by MovePosition, so it pushes a 7.5 t bus as if it had endless
   mass. That predates 22 Nov; the bike back-out added that night (`BikeRide.BackOut`) may add to it - not checked.
2. **The owner's bus test has NOT passed** (full traffic, bus stand -> Mall Road -> Eco Cave Park -> Lovers Point ->
   Khurpatal; `call TrafficBusTest.Run` in Play). Run 1: jam at Mallital after 1636 m. Run 2, after the junction fixes:
   stuck at the Tallital island after 98 m among bikes, the traffic post and a house; stopped by the owner. The turn onto
   Khurpatal's road has never been driven.
3. **Last edits not verified in Play:** the Mallital junction fixes (deck ends, no U-turn in a junction, another road out,
   give way), coach-wide lanes, people pushed out of a car's width, the board out of the island. The crash test (10/10),
   island test (20/20) and bus stand -> DSA runs (244 s, 237 s) were on earlier code of the same night: run them again.
4. Aar-paar still open: bike <-> bus up to 1.28 m, people in full traffic, vehicles into houses / G.O.A.N. plinths.
5. 6 of 171 turns failed (Kunjakharak, #17 -> #27, #83 -> #23, #52 -> Mall Road x2); 13 lane points have no room.
6. After pulling: **Build World** (the Upper Mall deck, junctions, lanes and boards are built, not in git).

**Next PC, in this order (21 Nov 2026):**

1. `git pull` (LFS on). Open the project (Unity 6000.4.1f1, or 6000.3.28f1 - do not commit the `.meta` /
   `ProjectSettings` / `packages-lock.json` changes 6000.3 makes).
2. **Nainital > 2. Build World** (~17 min) - `world.json` changed on 19-21 Nov (Street View fit + Mall Road joins).
   After a build, reopen `Scenes/Nainital.unity` before taking screenshots from a script (the forest is not drawn in
   them otherwise).
3. Vehicles: **the unbranded set is now the game's traffic, parked cars and police** (21 Nov afternoon), people seated
   from the approved setups with hands / feet on their targets; what is left is in **`docs/VEHICLES.md` section 0.2**
   (re-run `VehicleSetupShots.RunFits` for the two-wheelers on a PC with the riding pack; the three small cabins).
   After pulling: **Nainital > 7. Import vehicles** is already done in git (the library); just Build World.
   **Nainital > Vehicle Setup**, Play, to look at them. Blender source: `Tools/newvehicles/NewVehicles_v07.blend` (v06 + the auto's glass);
   after editing it run `blender -b NewVehicles_v07.blend -P export_unity.py -- Assets\Nainital\Vehicles\New`, then
   `call VehicleSetupWindow.FixMaterials`. Turn Auto Keying OFF in Blender (it broke v05). Details: `docs/VEHICLES.md` 9.0.
4. More Street View routes (Brave extension "Street View 360 Saver", `C:\Users\<you>\tools\streetview-360` on the main PC;
   it saves `Downloads\StreetView360\route_*`): add the route and its stretches to `SEGMENTS` / `STREET_EDITS` in
   `Tools/fit_mall_streetview.py`, run it, **then `Tools/fix_mall_road.py`** (the fit starts again from
   `Generated/world.before_svfit.json` and would undo the clean-up), then Build World. The ~500 m of Mall Road between
   the 19 Nov routes is not fitted yet.
4b. **Asset Store packs (not in git)**: in Package Manager > My Assets, download and import "Motorcycle Interaction
   Animset FREE" (SpectraMotions) and "Human Basic Motions FREE" (Kevin Iglesias), then **Nainital > 6b. Build character
   animator**. Without them riders keep the old procedural pose. Never commit `Assets/MotoInteractionAnimsFREE/` or
   `Assets/Kevin Iglesias/` (the repo is public).
5. Open: car doors, `Steering` objects and `Dmg_*` keys on the new vehicles (the game drives them once modelled); Mall
   Road heights (Lower Mall 4-6 m over the water, real ~1.5 m - needs `process_data.py` and the raw data); real shop
   names along the routes.

Start here when you pick the project up on another PC. Build the world first (**Nainital → 2. Build World**). The 17 Nov work was done on a PC with only Unity 6000.3.28f1; it opens the project fine (the repo stays on 6000.4.1f1: the `.meta`, `ProjectSettings` and `packages-lock.json` changes that 6000.3 makes on import are not committed).

### Changed on 23 Nov: the Kaladhungi road, DSA ground -> Khurpatal, matched to Street View

Owner: "street view se compare kro... jahan khaali jagah hai wahan kuch hai ya nhi... DSA ground se khurpatal tk", then
"ek ek photo ko dekhke socho ki kya kam ya jyada krna hai... sbko ditto bnaado". 117 Google Street View panoramas (car,
Aug 2022), one every 100 m along 11.6 km, were set beside game shots from the same spots and each photo was read.

| What the photos show | Before | Now |
|---|---|---|
| Hill cuts and verges under thick bushes, fern, monsoon grass | bare earth / rock cut, no bushes anywhere | ~14,000 bushes (new TreeField type 7), verges painted grass / forest floor up to 22 m from the edge |
| Oak, deodar, chir pine right behind the barrier | open edge, the map's trees kept 7-13 m back | ~900 trees by the road, kind per stretch (oak near Nainital, deodar, chir towards Khurpatal) |
| Grey W-beam crash barriers, concrete parapet blocks | whitewashed parapet everywhere | ~3.9 km of crash barrier, ~520 blocks where the photos have them; the parapet stays where they show one |
| Roadside houses, sheds, stalls (Bara Bazar, Rio Grand, shuttered shops at 2.3 km, tea stall under deodars, forest dept terrace walls, red-roofed block, dhaba, Sariyatal stalls, orange house on the bend, Khurpatal village gate ...) | empty ground | ~33 items read off the photos |
| Khurpatal: open meadow and scrub, white / pink hotels with maroon roofs | tall umbrella pines, yellow blocks | trees cleared off the flat meadow, shrubs, hotels recoloured |

Where: the per-photo reading is `Tools/streetview/kaladhungi_survey.py` (every token explained at the top; change it and
run it to write `Assets/Nainital/Data/streetview_kaladhungi.json`), built by `Editor/WorldBuilder.StreetViewRoad.cs`
(a Build World step after "Roads into the terrain"; hooks in `RoadWalls.cs` for the parapet and `BuildBuildings` for the
colours). Bush mesh: `TreeKit.Bush`; tree colliders skip bushes (`TreeRenderer`). The comparison tools (route, Street View
capture in a throw-away Brave profile, game shots, sheets, report) are in `Tools/streetview/`; the report with Street View
/ now / before for every point and the game x, y, z + Street View link of every shot: `Shots/kd_compare/index.html`
(not in git). **Run Nainital > 2. Build World after pulling.**

Still open on this road: at 2.0-2.2 km (Kumaun University hairpin) the two legs of the hairpin touch in the map data, so
from the lower leg you see the upper leg's wall and a saw-tooth of road paint (the black triangles); the real legs are a
bushy bank apart - needs the road line moved. From 6.5 to 7.7 km the game road runs 15-34 m off the real one. The hill
side reads darker than the photos in the 11:00 shots (sun behind the cut; Street View was overcast).

### Next: free-roam features (GTA San Andreas style)

The owner's plan of 21 Nov 2026 with every answer he gave, the order and the status: `docs/FREEROAM.md`.
Done so far: traffic that frees itself, vehicle sounds (22 Nov, below), the night lighting pass (22 Nov: every road among
the houses lit, wall lamps, porch bulbs, a moonlit night ambient - **run Nainital > 2. Build World after pulling**; checks
`call NightCheck.Run`). 22 Nov (late): the rest of the batch - the phone (calls 112/100/108/101, camera, glass UI,
English / Hindi), the two petrol pumps + fuel, 13 shops + 5 sit-out restaurants, the house on Zoo Road, the fire
station, stats + hunger + the open gym, the radio (own music folders), umbrellas in the rain; cows / dogs / cats wait for
their models. Every piece: `docs/FREEROAM.md` ("The rest of the batch"); test steps: `Editor/FreeroamTest.cs`.
**Run Nainital > 2. Build World after pulling** (the pumps, the shops' sit-outs, the house and the fire station are built).
22 Nov (05:40) test run 2 in Play: the restaurant order + waiter + diners, the house bed / sleep / save / wardrobe and the
gym's numbers work; fixed the waiter's look, the bed with the wardrobe open, a FrontEnd NullReference.
22 Nov (afternoon), test run 3: the gym camera picks the roomiest 3/4 view during a workout; umbrellas in the rain
(they never opened: Unity 6 instance ids are all even); the phone's Radio / Stats apps checked in English and Hindi.
**City Joggers Park rebuilt** (owner: no gate, not flat): the lake shore there moved out to the satellite's edge, rolling
ground with two openings in the Lower Mall parapet, the open gym's 9 pieces on level spots built after the last ground
step, and the road's bank rings no longer raise the ground behind the Lower Mall parapet. **Run Nainital > 2. Build
World after pulling.** Details: `docs/FREEROAM.md` HANDOFF, `docs/TRACKER.md` 22 Nov.

### Changed on 21 Nov (night): ride bikes and scooties, indicators, dipper, no more jams for the townsfolk

Owner's rules for every vehicle (in `CLAUDE.md`): the player gets in -> everyone else gets out; traffic indicates before
a turn; stuck traffic may flash its dipper; a townsperson in the way steps aside. Details: `docs/VEHICLES.md` 0.2.

| What | Where |
|---|---|
| The player takes any traffic bike / scooty (E): its people get off, he rides it (W/S, A/D, Space, horn), E to get off | `Runtime/Vehicles/PlayerBike.cs`, `TrafficBike.HandOver`, `PlayerController.Mode.Bike` |
| Indicators before turns, a turn round signals right; the dipper when held up | `RoadChoice.cs` (`TurnPlan`), `VehicleParts.BuildIndicators`, `VehicleLamps` |
| A bike / scooty knocked over (its rider thrown) can be picked up and ridden: "Bike uthao aur chalao" | `PlayerBike.Interact`, `BikeRide.Recover` / `Settled` |
| Riding: a road climbing ahead no longer slows the player's bike (only a face over ~37 deg is a wall); A/D standing still walks it round on the spot (facing a wall) | `PlayerBike.FixedUpdate`, `BikeRide.Drive(.., walkRound)` |
| Every vehicle sounds like itself: an engine per kind with gears (bikes had none), skids, air brakes, knocks by force, a two-wheeler's fall; ONE horn per vehicle for life; the dipper comes with the horn | `Runtime/Vehicles/VehicleSound.cs`, `Resources/Audio/veh` (made by `Tools/fetch_vehicle_sounds.py`, CC0 + Mixkit), `CarController.Slip` / `Throttle`; checks `VehicleTest.SoundReport` / `DriveSound` / `SkidTest` |
| Stuck traffic gets itself out: 4 tries backing out / round, then rams through ("thok ke"), out of sight put on its lane; overtakes a standing vehicle or a person who stays put; more throttle on climbs; escape bumps no longer set cars on fire | `TrafficCar.Wedged` / `Ram` / `Ghost` / `Hop` / `StartPass` / `WontMove`, `VehicleDamage`; checks `VehicleTest.WedgeTest` (arg full / half) / `PassTest` / `WedgeReport` / `WedgeClear`, `JamReport` |
| Two-wheelers no longer pass through people (they shove them out of their box) | `BikeRide.PushPeople` |
| Townsfolk step out of a waiting vehicle's way and out of a bike's | `NpcWalker.ScanTraffic` |
| Checks (start Play with `call PlayTest.Begin`: `VehicleSetupShots.Play` opens the main menu, which blocks the input) | `VehicleTest.RideBike` / `KnockBike` / `RideFallen` / `RideReport` / `RideGo` (arg "secs [steer throttle]") / `RideOff`, `SignalReport`, `FaceSignal`, `ColliderReport`, `PushTest`, `JamReport` |

### Changed on 21 Nov (evening): parked cars out of the lake, unbranded ambulance, dents where hit

Owner: "iphone build ko chodke baaki solve krdo". Details and measurements: `docs/VEHICLES.md` section 0.2; still open: 0.3.

| What | Where |
|---|---|
| Every parked vehicle was ending in the lake (the "car rescued at (0, 750.5, 0)" spam): physics sync after placing | `Runtime/Vehicles/ParkedVehicles.cs`, `CarController.Rescue`, `Core/CheatCodes.cs`; check `call PlayTest.ParkedReport` |
| The 108 ambulance is the unbranded white van | `Editor/PoliceKitBuilder.cs` (Nainital > 7b) |
| A knock dents the body where it was hit (no shape keys needed); vehicle FBX are Read/Write | `VehicleParts.DentMesh`, `Editor/NewVehicleImport.cs`; check `call VehicleTest.Crash` then `Report` |
| Night preview lights both lamps of a pair | `Editor/VehicleSetupWindow.cs` `Glow` |
| Riders refitted on the real riding clips | `Assets/Resources/VehicleFits.json` |
| Bridge helpers: open a scene, reimport the vehicle FBX | `PlayTest.OpenScene` (arg: Nainital / VehicleSetup), `VehicleTest.ReimportNew` |

### Changed on 21 Nov (afternoon): the unbranded vehicles in the game, the hand-off list done

Owner: "jo baaki kaam hai vo poora krlo..ek dam precisely perfect krdo". Details and numbers: `docs/VEHICLES.md` 0.1.

| What | Where |
|---|---|
| Traffic, parked cars, police car / bike are the unbranded set (14 vehicles + 6 two-wheelers; only the 108 ambulance stays old); mesh LODs, 1K textures on phones | `Editor/VehicleKit.cs` (`BuildNew`), `Resources/VehicleLibrary.asset`, `Vehicles/New/Prefabs`, `Editor/NewVehicleImport.cs`, `Editor/PoliceKitBuilder.cs` |
| Wheels, handlebar, steering, doors, dents, lamps and seats of a vehicle driven from its setup; drivers, passengers, riders, pillions, police and the player seated with hands / feet on their targets | `Runtime/Vehicles/VehicleParts.cs` (new), `VehicleFactory.cs`, `BikeRide.cs`, `TrafficCar.cs`, `TrafficBike.cs`, `Characters/NpcWalker.cs`, `PedestrianManager.cs`, `Player/PlayerController.cs`, `Police/PoliceOfficer.cs` |
| Who fits which seat, measured (every character in every seat) - the game seats only those | `VehicleSetupShots.RunFits` -> `Assets/Resources/VehicleFits.json`, `VehicleSetup.PickLook` |
| Hand-off items: grips on the real bar ends (street160, scooty_family), car drivers' pedals, bus_tourist driver out of his seat block, the auto's / e-rickshaw's steering wheel centred in Blender, scooty_family headlight, the tool's Snap on the fitter's rule | `Tools/vehicles/fit_vehicle_seats.py` (OVR, `feetAhead`, `LAMPS`), `Tools/newvehicles/fix_v06_bars.py`, `VehicleSetupWindow.SnapSeats` |

### Changed on 21 Nov (early morning): the owner's 20 vehicle setups checked and fitted to the models

Owner: "sab krdi hain maine..check kro", then "krskte ho theek? perfect precision ke saath?", then "iske baad agar koi
dikkat ho ya kuch change ho to push instruction pe daaldena".

| What | Where |
|---|---|
| Every seat fitted to the model: hips on the cushion's top (+ 0.12 m), feet on the floor ahead of it, people moved off open floor / out of the boot / out of each other (bus_roadways 13-17, bus_tourist 19-20, street160 pillion, suv_boxy rear, tallboy driver) | `Assets/Resources/VehicleSetup/*.json` (approved kept), `Tools/vehicles/fit_vehicle_seats.py`; before: `Tools/vehicles/setups_before_fit_21nov/` |
| Each character sits on its own body (seat of the trousers, head under the roof, sole) - measured once per pose from its skin | `Runtime/Characters/HumanoidRig.cs` (`SeatLock`, `NominalButt`, `seatRoof`, `SoleLift`), `HandIK.cs` |
| Seats store the sitting surface and the roof's inside | `VehicleSetupData.Seat.surface / roof` |
| Measuring tools: surfaces along each seat line, side scan, handlebar ends, two-sided cut views with a ruler, body offsets; sheet logs butt-gap / head-room | `Editor/VehicleSetupShots.cs`, `Tools/vehicles/*.py`, `*.ps1` |

What is still open (small cabins vs tall characters - owner to decide; a few hands / feet short; Snap still on the old
rule): `docs/VEHICLES.md` **section 0**.

### Changed on 20 Nov (night): Vehicle Setup - lamp position fields, feet on the floor and the pegs

Owner: "vehicle light transform position ka option nahi diya, or bike pe and car me bethne ka animation bhi theek nahi hai".

| What | Where |
|---|---|
| Lamps: Position / Rotation fields, Snap to body, x <-> 0 | `Editor/VehicleSetupWindow.cs` `LampRows`, `SnapLamp` |
| Feet IK (every seat), FL / FR markers, Snap / Snap everyone / Feet to default, new vehicles snapped by themselves | `Runtime/Characters/HandIK.cs`, `VehicleSetupWindow.cs` `DefaultFeet`, `SnapSeats`; `VehicleSetupData.Seat.feet / footL / footR` |
| Riders lean to the grips when the arms are short; grips found on the bar mesh; rider seated an arm's reach behind them | `HandIK.Reach`, `VehicleSetupWindow.Grips`, `Default()` |
| Check sheets of the tool's vehicles (cut views, hand / foot misses), interior probe, clip muscle report | `Editor/VehicleSetupShots.cs`, `Editor/ClipPoseReport.cs` |
| Riding from real clips: Ride (rider, Lean blend) / PillionRide states, Mount / Dismount / BikeStart, fingers gripping the wheel / grips (Asset Store packs, NOT in git) | `Editor/AnimKit.cs` (`Store`), `HumanoidRig` (`lean`, `HasRideClips`, Grip layer), `.gitignore` |
| Fixed: the car get-in / pulled-out / honk triggers never existed in the animator (since 19 Nov) | `Editor/AnimKit.cs` |

Why the car looked wrong: every Mixamo sitting clip (Driving too) is a chair pose, shins straight down; a car seat is ~0.27 m
over the floor, so the feet went through the floor and out under the car. Not done: the two free Asset Store packs for real
riding / low-seat clips were then imported by the owner (docs/VEHICLES.md section 5): the motorbike pack gives real
riding; the Kevin Iglesias pack has no sitting clips in its free version (only the finger grip is used).

### Added on 19-20 Nov: an unbranded vehicle set, the Vehicle Setup tool, hands on the wheel, Mixamo clips for getting in and out

**Full guide: [`docs/VEHICLES.md`](docs/VEHICLES.md)** (where everything is, the part names in Blender, Blender -> Unity,
how to use the tool, what is left).

| # | What | State |
|---|---|---|
| 1 | 22 original Indian-looking vehicles, no brand, no logo (Flow design -> Tripo 30k -> Blender) | 20 in the main blend **`Tools/newvehicles/NewVehicles_v06.blend`** (21 Nov: v05 + `fix_v06.py` - doors, bike 13, keys, mirrors, the van's rear wheels; every car / bus checked right-hand drive) |
| 2 | One FBX per vehicle in `Assets/Nainital/Vehicles/New` (+ PNG textures, URP materials) | Re-exported from v06 on 21 Nov (the bus doors with their fold / slide clip), imported on the main PC, `FixMaterials` + `ImportCheck` clean |
| 3 | **Nainital > Vehicle Setup** (scene VehicleSetup, Play): every vehicle one at a time with all its people in their poses (Drive / Sit / Ride / Pillion / SideSaddle), entry points, head/tail lamps + night preview, door sliders, damage sliders, wheels spinning forward/back + steering, the "player gets in" preview, Checks for the Blender parts, Save / OK | Compiled and tried in Play on 21 Nov (a car, an SUV, bike 125, the auto, both buses): Checks green, the bus door slider plays the door's own clip, wheel radius from the mesh |
| 4 | Hands on the steering wheel / handlebar grips (`HandIK`, wrist points per seat, ride on the handlebar / `Steering`) | Compiled; the rider's hands follow the handlebar in Play |
| 5 | Bikes, scooties, auto, tirri: the front wheel is a child of the `Handlebar`, which turns about its own raked axis | In the blend and the tool |
| 6 | Mixamo: Entering / Exiting Car, Pulled From Seat, Removing Driver, Honk, Jostled Passenger, Sitting (hands on thighs), Stand To Sit, Sit To Stand | In `Characters/Anims`, triggers in the controller; Mixamo has no motorcycle riding (procedural riding + a new pillion pose) |

**The 20 Nov hand-off ([`docs/VEHICLES.md` section 9](docs/VEHICLES.md)) was done on 21 Nov** - see its section 9.0
for what changed (both buses' doors are on the right, next to the driver: `Door_FR` for both). The retro 350 and the
electric scooty were removed on purpose.

Still to do after that: the game using the approved setups (seats, lamps, passengers, hands, doors, damage, handlebar
steering) and the new set replacing the branded library; car doors, `Steering` objects and the `Dmg_*` shape keys in Blender.

### Changed on 19 Nov (night): Mall Road joins, houses out of the carriageway (`Tools/fix_mall_road.py`)

The Street View fit (below) moved Upper and Lower Mall but not the short links at their ends: at Tallital (the toll plaza)
Upper Mall stopped 5.9 m short of the link from the chowk, at Mallital 6.2 m short - the ground between the road ends was
shaped by none of them (the owner: "terrain ubad khabad near toll plaza"). Now every end is pulled onto the link's end, the
pull easing out over 30 m. 21 generated houses stood in a Mall carriageway or within 0.8 m of its edge: pushed out sideways
(none removed, the house count stays); 24 trees too. A copy of the old data is `Generated/world.before_mallfix.json`.
World built with it (no errors); road-level shots at both junctions are clean.

**Still open on Mall Road** (measured by `Editor/MallProbe.cs`: `call MallProbe.Run` -> `Logs/mall_probe.txt`,
`call MallProbe.Sections` -> `Logs/mall_sections.txt`):
- Lower Mall: across the road the ground drops 1.4 m by 2 m from the centre toward the lake at x 406, 496, 731 - either the
  bank shaping (`WorldBuilder.LowerMallWater.cs`, "under the parapet and the edge of the deck") reaches into the paving, or
  the paving is narrower than world.json's 6 m (LowerHalf 2.4 m). Check in a road-level shot first.
- Upper Mall (a deck mesh): on the hill side the terrain comes up through the deck (0.3 m at 2 m from the centre near
  (708, -468)); near Tallital (x 854-875) the deck floats ~1.2 m over the lake-side ground; the Mall divider overlaps the
  Upper Mall edge by 0.5-1 m.

### Changed on 19 Nov (evening): Mall Road, Tallital and Mallital fitted to the owner's Street View routes

The owner saved three Street View routes as 360 panoramas with their GPS (Brave extension "Street View 360 Saver":
Tallital chowk -> Mall Road 935 m, Mallital 147 m, Bada Bazar -> Jama Masjid 199 m; `Downloads\StreetView360\route_*`).
Each panorama was cut into left / ahead / right views and set beside the game rendered from the same spot.

| # | What | What should be true now |
|---|---|---|
| 1 | Mall Road position | Upper and Lower Mall lie on the Street View car's track (the OSM lines ran up to 8.7 m east, so the camera stood on Lower Mall where the real Upper Mall is); the shop row moved with them |
| 2 | Tallital to Mall Road | The Army Rest & Recoup Centre: whitewashed wall along the road, the gate with the red "ARMY REST & RECOUP CENTRE NAINITAL" board, low green-roofed barracks; no shop row |
| 3 | Upper Mall 154-230 m, 364-513 m (from the chowk) | Mossy rubble retaining walls at the road, trees on the bank behind, no shops |
| 4 | Mall trees | Old broadleaves close together on the strip between the roads (123, was 51) and on the bank |
| 5 | Lower Mall lake side | City Joggers Park open gym, swan pedal boats, the Rotary Selfie Point pavilion (red tin roof, blue arch) |
| 6 | Mallital, the road west past the Flats | A garden of trees on the south side instead of shops; the clock-tower building white with a red roof |
| 7 | Bada Bazar | Left side open over the car park; right side four and five storeys, peach / pink / cream; the Flats ground grey grit |

Not done: road and ground heights (Lower Mall stands 4-6 m over the water, the real one ~1.5 m; the Bada Bazar car park
is level with the road) need `process_data.py` and the raw data; real shop names; ~500 m of Mall Road between the routes.

Where: `Tools/fit_mall_streetview.py` (SEGMENTS: which road the car was on; STREET_EDITS: drop / low / tall / fill houses
and trees per stretch; it always starts from `Generated/world.before_svfit.json`, run it, then Build World),
`Editor/LandmarkBuilder.ArmyRest.cs`, `Editor/LandmarkBuilder.LowerMallSights.cs`, `WorldBuilder.Mall.cs` UpperWalls,
`WorldBuilder.LowerMallWater.cs` (tree density). After a world build, reopen the scene before taking screenshots from a
script, or the forest is not drawn in them.

### Added on 19 Nov: Eco Cave Garden, Lover's Point, Suicide Point, Khurpatal Lake View Point, Mansa Devi, Sariyatal, Woodland Waterfall, black main roads, Raj Bhavan, the zoo gate

The owner: "nainital eco cave park bnna hai theek se, abhi to khraab sa hai, iske andr ka map dhundho, bahut badi cave
hain, 4-5 hain" (photos + the park's guide map); then Street View photos of Lover's Point with a sketch on the satellite
("orange means stairs to down, green is plain part, baaki buildings satellite view mein").

| # | What | What should be true now |
|---|---|---|
| 1 | Eco Cave Garden gate (Kaladhungi road) | Stone pillars, a green iron arch with the "ECO CAVE PARK / K.M.V.N. NAINITAL" board, a stone wall along the road, the ticket counter and the price board (adult Rs 100, child Rs 60) |
| 2 | The six caves | Apes, Flying Fox, Bats, Porcupine, Tiger and Panther caves: winding walk-through tunnels (~1.7 m wide, ~2.3 m high, 15-20 m) inside piles of grey boulders on the upper ridge, a green ENTRY / EXIT board at each mouth, two bulbs (with light) inside each |
| 3 | Walks | Stone steps with green chain railings up from the gate; flagstone walks and steps with rusty red railings to the fountain, three summer houses, cafeteria, photography kiosk (Kumaoni dresses), manager's hut, bull ride, toilets, generator room; a ridge walk past the cave exits |
| 4 | Dressing | A Kumaoni villager statue with a blue drum by the junction, a bamboo hut with a lantern, bamboo stands, oaks / deodars / pines among the walks (60 added), the direction board |
| 5 | Lover's Point (the hairpin on Kaladhungi road) | A wide verge with the Ghora Chaalak Seva Samiti hut ("WELCOMES YOU LOVERS POINT"), the green shade net, blue pipe railings, benches on a low stone wall, the horse-ride boards (6 point tour Rs 760); across the road a stone-walled horse terrace with tarp shelters, steps up and signs |
| 6 | Suicide Point | A walk from the verge's south corner along the tin-roofed tea sheds (Subhan Khan tea stall): level, steps down, level, steps, a landing with a lamp, a last flight to a railed round ledge over the valley, 11 m below the road |
| 7 | Khurpatal Lake View Point (the hairpin's tip between Lover's Point and Sariyatal) | A gravel pull-off round the tip with snack stalls under blue tarps, a big tarp over benches, concrete bench blocks, a green board; a dirt path straight out along a spur, bending towards Khurpatal, then rough rock steps down to a bare earth clearing among Himalayan cypresses, with the many-trunked cypress of the photos; trees all along (no railing, as in the photos) |
| 8 | Mansa Devi Mandir | On the knoll inside that hairpin, just above the view point: white shrine, white pyramid shikhara with a painted sun, "JAI MATA DI" in red, red collapsible gate and window grille, marigold garlands, red flag, a lamp |
| 9 | Sariyatal | The north end is the park (the water was cut back): lawn, tables and plastic chairs, umbrellas, a green-roofed cafe, a Pepsi shed, slide, swings, seesaw, flags, two fenced settling basins, a stepped weir, a crash barrier on the road above; a paved west shore walk with a blue railing, snack stalls (Laxmi Fast Food Centre) and chairs between it and the road; zorb balls and paddle boats; a small dam at the south tip. The DEM had sunk the west road up to 12 m under the water: the shore and road are raised to the lake before the roads are levelled |
| 10 | Woodland Waterfall | Gate on the lower road (stone walls, green ticket counter "RS 50", a log arch "WOODLAND WATERFALL", a red bench, a solar lamp, NO PARKING), stone steps with green railings and red flower pots up the ravine to the lower and the upper bathing pools (concrete, wire fence), a loop through the cypresses back down; the stream from the lake's south end, a cascade, two ~3.5 m falls from rock ledges, runs over stones to the road; ~110 trees; restaurant boards (Uttaranchal, Shubham) across the road |
| 11 | Main roads | The roads Google draws yellow (Kaladhungi road, Mall roads, Haldwani / Bhawali highways, the Nainital Bypass) are black tarmac with white edge lines and a dashed centre line; every other road stays the normal grey (the DSA road and the Tallital patch moved to the grey channel) |
| 12 | Raj Bhavan | Rebuilt on its real footprint from photos: dark grey rubble stone, cream string courses and Gothic windows, battlements, four towers with corner turrets (the tricolour on one), green roofs, a three-arched porch with a red railing towards the town, lawns, a gravel drive, hydrangeas, palms |
| 13 | Nainital Zoo | The gate from the photo: a concrete portal with "BHARAT RATNA PT. GOVIND BALLABH PANT / HIGH ALTITUDE ZOO, NAINITAL", green iron gates, grilles, a ticket counter; behind it a bear pit with a stone den and a deer paddock in chain-link (no animals yet: no animal models) |
| 14 | Naina Peak, Tiffin Top, Land's End | Photo pass: flagstone ground walled down to the slope, grey rock outcrops, timber railings, benches, Dorothy's Seat in dressed stone (the flat-coloured boulders and fences are gone) |

How it was laid out: the guide map fitted to the satellite (park frame along the road, origin at the gate; the six caves on
the ridge where the satellite shows the rock); Lover's Point from the owner's photos and sketch, the satellite's buildings
shifted onto the game road (the mapped road runs ~12 m east of the one in the imagery). The terrain there is a 33 degree
slope, so the ground under the verge, the walk and the sheds is shaped into the shelf the real place stands on - after
the roads are levelled. No horses or zoo animals yet (no models). Teleport: "Eco Cave Garden", "Lover's Point", "Suicide Point", "Khurpatal Lake View Point", "Mansa Devi Mandir", "Sariyatal", "Woodland Waterfall", "Raj Bhavan".

Where: `Editor/LandmarkBuilder.EcoCave.cs` (plan, caves, walks, huts, trees), `Editor/LandmarkBuilder.LoversPoint.cs`
(verge, terrace, walk, sheds, ledge, ground shaping), `Editor/LandmarkBuilder.KhurpatalLake.cs` (pull-off, spur walk, clearing,
the many-trunked cypress, Mansa Devi), `Editor/LandmarkBuilder.Sariyatal.cs` (park, shore, Woodland Waterfall),
`Editor/LandmarkBuilder.Top10.cs` (Raj Bhavan, zoo gate, peaks), `WorldBuilder.Concrete.cs` IsMainRoad (black roads), `Editor/LandmarkBuilder.SiteKit.cs` (photo-material meshes in metres,
walkways and steps, pipe and chain railings, boards in 3D letters, tin huts, terrain shaping / painting, the grey rock and
light tin scans made from the brown ones: `Data/PBR/rock_grey_*`, `tin_light_*`). Shots: `Shots/eco_*.png`, `Shots/lp_*.png`.

### Changed on 18 Nov (night): Mixamo animations, vehicle physics, smarter traffic, seats, tyres

The owner: legs not right on the player and the people ("avatar problem?"), take every animation from Mixamo; AI traffic
dumb (does not see walls); a moving vehicle jolts when touched, cars hit each other like balloons, an empty car does not
react to a hit; drivers sit in the wrong place; tyres badly cut on all vehicles.

| # | What | What should be true now |
|---|---|---|
| 1 | Walk, run, jump, fall, swim, sit, drive, die, get knocked down and up | Real Mixamo clips on every rigged character. The run cycles properly (it froze before) |
| 2 | Punch / kick / hit / dodge roll | Mixamo jab, cross, hook, roundhouse kick, hit reaction, roll (Combatant's timing kept) |
| 3 | Police | Aimed-pistol idle / walk / run, a shot recoil; the stretcher, hands up and the guard stay as arm poses |
| 4 | Women | Their own walk and run (Female Locomotion pack) |
| 5 | Crash a car into another or into a parked one | They push each other by their masses (WagonR 950 kg into a parked Bolero 1700 kg at ~14 m/s: the Bolero moves 4.5 m/s, no flying, no wild spin); a parked / empty car is a real body that wakes when hit |
| 6 | Walk into a moving car | The car is not jolted; you are moved aside (slow) or knocked over (fast) |
| 7 | Traffic | Slows for the sharpest bend ahead in time, keeps ~2 s from the car in front, brakes for a wall in its path, eases off walls at the sides, moves left for an oncoming car on a narrow road, backs out when it noses into something |
| 8 | Drivers (townspeople, police, the player) | Seated at the wheel (right-hand drive) by each model's front axle, head under the roof, with the Driving clip; the player is seen in the car now |
| 9 | Tyres | Cut again on the Ambulance, Tourist Bus, Tourist Coach, Honda Amaze (had none) and Tata 407; the others were right and are unchanged |

Why the legs were wrong: the avatars are fine (Shots/pose_*.png: every character walks right with only the Animator).
Two things in our code: the procedural pose (falling, sitting, kick legs) overrode the clips, and the run was a blend of
a 0.7 s run cycle with the 2.6 s multi-stride Jogging clip, which froze the legs (Shots/film_player_run.png).

Where: clips in `Assets/Nainital/Characters/Anims` (57 Mixamo FBX: Locomotion, Female Locomotion, Pistol/Handgun
Locomotion, Action Adventure, Gestures Basic packs one motion at a time, plus single motions; fetched with the
google-flow-automation skill's Mixamo scripts in Brave), `Editor/AnimKit.cs` (import settings, builds
`Resources/NainitalCharacter.controller`: Base / Action / Upper layers), `HumanoidRig` (Full mode, SeatLock),
`CarController` (physics), `TrafficCar` (BendSpeed, Feel, Oncoming, MakeWay, backing out), `Vehicles/VehicleSeats.cs`,
`Tools/recut_wheels.py`. Checks: `Editor/CharacterPoseSheet.cs`, `Editor/AnimFilm.cs` (frames of a character moving in
play), `Editor/VehicleTest.cs` (Crash, Seat, TrafficStats, AttackShot).

### Added on 18 Nov (evening): police, the 108 ambulance, bikes and scooties in the traffic

The owner asked for a proper police and ambulance system: when someone dies the police come, then the ambulance; the traffic stops; the ambulance takes the body away. Three police levels only. Then: bikes and scooties in the normal traffic too, and a siren and roof lights on the police and the ambulance. And (after the first test): stopped next to the police in a car, they get out and shoot from outside; driving off, they get back in and chase.

| # | What you do | What should happen |
|---|---|---|
| 1 | Hit someone (punch, or knock them with a car) | 1 star. One constable comes on a bike (6 in 10) or running, stops ~9 m off, points his pistol: "Ruk ja! Haath upar!". He does not shoot. Stay calm ~12 s: "Chal nikal! Agli baar seedha andar." and he leaves |
| 2 | Kill someone | 2 stars. A police Bolero with two men (white, "UTTARAKHAND POLICE" in 3D letters, red-blue light bar, siren) |
| 3 | 2 stars, on foot, stand still when they reach you | Arrested: hands up, then the Mallital police (fine Rs 300; 1 star Rs 100, 3 stars Rs 600) |
| 4 | 2 stars, run, fight back, or hit a policeman | They shoot (pistol, ~7 health a hit) |
| 5 | 2 stars, sitting in a stopped car | They get out, guns on you: "Gaadi se bahar niklo!". Step out and stand: arrested. Stay in ~4 s: they shoot from outside (you can die) |
| 6 | Wanted and driving off | They run back, get in and chase; the passenger fires from the window while both are moving |
| 7 | Kill 3 people, or 2 policemen | 3 stars: two Bolero and a bike, shoot on sight |
| 8 | Die while wanted | "BEHOSH!": BD Pandey District Hospital, bill Rs 200 |
| 9 | Out of their sight 30 s (2 stars) / 45 s (3 stars), once they have seen you | "Police ne peecha chhod diya". Stars blink at the top while they have lost you |
| 10 | Anyone dies (any cause) | Traffic stops ~10 m short of the body; people stop and stare; a police Bolero comes with its siren and one constable guards the body; then the 108 ambulance comes, two of its crew carry the body to it on an orange stretcher, it drives off with its siren; the traffic goes on |
| 11 | Normal traffic | Splendors and scooties with riders keep to the left edge; cars and bikes pull over for a siren. Hit one with a car: the bike tumbles, the rider is thrown (may die) |
| 12 | HUD | Three stars at the top centre; police on the radar flashing red/blue (pinned to the edge while wanted), the ambulance white |
| 13 | Cheats (phone: Cheats panel) | POLICE = one more star, SHANTI = no stars |

Checked in play mode on 18 Nov (bridge `call PoliceTest.*`, reports in `Bridge/police_report.txt`): accident → police scene car from 220 m, ambulance from 210 m, body carried and taken, traffic held then released; 1 star → bike constable aimed and left; 2 stars → car deployed 65 m off (stuck behind traffic), both men walked up, arrest, respawn at the Mallital police; 3 stars → standing still you last ~30 s against one constable; driving into a scooty knocked it over and killed the rider (2 stars, an incident). No errors logged. Pictures: `Shots/play_acc*.png`, `play_shoot*.png`, `play_bike*.png`, `play_box*.png`.

How it works and where (`Assets/Nainital/Scripts/Runtime/Police/`):
- `WantedSystem` (stars, crimes, arrest, hospital), `PoliceManager` (sends units, makes people and vehicles), `PoliceOfficer` (foot AI + pistol shots), `PoliceCar` / `PoliceBike` (`PoliceRide`), `RouteDriver` (drives a CarController to a goal along the roads, goes round cars, asks traffic to make way), `RoadRoute` (A* over the road points), `IncidentManager` + `Casualty` (bodies, traffic hold, crowd), `Ambulance` + `Medic` (stretcher), `EmergencyLights` (light bar + siren), `Pistol`.
- Traffic two-wheelers: `Runtime/Vehicles/BikeRide.cs` (moves a bike on the ground, leans, crashes) and `TrafficBike.cs`; `TrafficManager.maxBikes` (8 PC, 4 phone). Townspeople now have 60 health (`NpcWalker`).
- Models: police_1 / police_2 (the kit's PoliceGuys, cut to 18k / 6k triangles by `Tools/decimate_rigged_fbx.py`, `Characters/Models`), Ambulance108 (`Vehicles/Models`, weight 0 = never in traffic), Splendor and Scooty (`Vehicles/Bikes`, `Tools/make_vehicle_lods.py`). After changing any of them: Nainital → 4. Import rigged characters, 7. Import vehicles, then **7b. Police and ambulance kit** (`Editor/PoliceKitBuilder.cs`: lamp materials, lettering measured on the models → `Assets/Resources/PoliceKit.asset`).
- Sounds: Mixkit siren (police: "Police siren", ambulance: "Ambulance siren US") and "Game gun shot", fetched by `Tools/fetch_sounds.py` (`ONLY=siren_police,siren_ambulance,gun_pistol`).
- Known limits: police cars can be slow to get through Mall Road crowds (they then stop short and come on foot); bikes have no separate wheels (they do not spin); the player cannot ride a bike yet.

### Added on 17 Nov (night): rooms behind the glass, Mall Road shop fronts by kind

The owner asked for a fake interior shader on every building and shop, ground floor only, "pehle check kro heavy to nahi"; then photos instead of painted rooms, the crowd inside the photos (Indian, eating in restaurants, standing in shops), Mall Road shops of different kinds as in the reference videos (restaurants, shops, road shops, rooftop cafes) with a random front look, and the low-poly goods taken off the Mall Road fronts.

| # | Where (x, z) | What should be true now |
|---|---|---|
| 1 | Any ground-floor window or open shop front, e.g. Tallital (626, -1047) | A room photo behind the glass that slides behind the frame as you walk past; curtains, grills and frames stay in front. Upper floors unchanged |
| 2 | Upper Mall, Gurdeep / Moonlight stretch (556, -245) | Fronts cut into ~4 m shops of different kinds: glass fronts with people eating (restaurants, cafes), open shops with people standing (gifts, woollens, bags), hotels with a canopy and two pots, some shutters down; no goods tables or hanging shawls outside |
| 3 | Upper Mall, banks stretch (380, -58) and Nanak / Bata stretch (207, 52) | Bank, optician, books, mobiles; restaurant, footwear, sweets - the kinds video 02 shows there |
| 4 | Roofs above (560, -240) | Rooftop cafes (8): deck, rail, tables and chairs under umbrellas, string lights that glow at night |
| 5 | Mall Road at night | Shop interiors lit warm; dark windows stay dark |
| 6 | Settings → Quality → Low | Rooms behind ordinary windows switch off (Mall Road shop glass stays) |
| 7 | Frame rate | Unchanged. Measured on this PC (batch, GPU-bound 4K): rooms on vs off +0.00 to +0.06 ms (0.0-0.2 %) at five street views; rooms cover 0.1-3 % of the screen. Cost: one texture read + ~25 ALU per glass pixel, nothing per vertex, +1 draw call per Mall Road map cell (shop glass), +2.8 MB texture on the phone (ASTC 8x8) |

Built (18 Nov, 01:00): Mall Road's 110 building fronts → 169 shop units (80 glass fronts, 56 open shops, 33 shut, 8 skipped where two houses of the data overlap), 19 kiosks on the steps of shut shops, 8 rooftop cafes. Checked in shots `Shots/mf*_shop*.png`, `mf1080_roof.png`, `19_mall_upper_south_day.png`.

How it works and where:
- Photos: 32 rooms made in Google Flow from `Tools/interiors/prompts.json` (the `naini-flow-rooms.js` script of the google-flow-automation skill), watermark painted out and packed by `Tools/interiors/pack_rooms.py` into `Assets/Nainital/Data/Interiors/RoomPhotos.png` (8 x 4 tiles; the order is the room index, `Atlas.Room*`). To change one: edit its prompt, delete `Tools/interiors/raw/NN_name.png`, run the script, then `pack_rooms.py`, then Build World.
- Shaders: `Shaders/NainitalRooms.hlsl` (the photo on a plane ~2 m behind the glass: plane parallax), used by `AtlasForwardPass.hlsl` (ordinary ground-floor bays: `BuildingKit.FacadeWall` shifts their atlas UV by whole atlas widths, `Atlas.InteriorBay`, and the glass mask is the atlas alpha painted by `FacadeArt`) and by `ShopGlass.shader` (Mall Road shop glass; room index in the vertex colour, `MeshBuilder.QuadTagged`). The atlas textures now repeat (needed for the shifted UVs).
- The look (photo size / zoom, height, side shift, depths, light) is the owner's to set: **Nainital → Fake Interior Look** (sliders, live in the Scene and Game views, play mode too; saved in `Assets/Resources/InteriorLook.asset`, which the game applies at start - `Runtime/World/InteriorLook.cs`).
- Mall Road: `Editor/WorldBuilder.MallFronts.cs` (video 02 timeline → shop kind per unit, the fronts, kiosks), called from `MallShopDressing` in `WorldBuilder.Mall.cs`; rooftop cafes in `BuildingKit.RooftopCafe`, chosen in `WorldBuilder.cs`. `Editor/InteriorCost.cs` (bridge `call InteriorCost.Run`) measures the cost and saves on/off pictures `Shots/int_*.png`.

### To test on the iPhone (IPA of 18 Nov, 03:29)

`Builds/NainiTA-unsigned.ipa` (also on the `ios-build` release), install with Sideloadly. Everything of 17-18 Nov is in it.

| # | Where (x, z) | What should be true |
|---|---|---|
| 1 | Upper Mall (556, -240) and (207, 55) | Each shop has its own front and its own 3D name board; the room photo behind the glass slides as you walk; people eating in restaurants, standing in shops |
| 2 | Any ground-floor window, e.g. Tallital (626, -1047) | A room behind the glass; upper floors unchanged |
| 3 | Mall Road at night | Shop interiors and some name boards lit |
| 4 | Roofs above (560, -240) | Rooftop cafes: umbrellas, tables, string lights |
| 5 | Capitol (0, -30), Naina Devi gate, police booths, road signs | Solid 3D letters in their own fonts |
| 6 | Settings → Quality → Low | Rooms behind ordinary windows off (Mall Road shop glass stays) |
| 7 | Frame rate on Mall Road | Not lower than the 17 Nov IPA |

### Added on 18 Nov: solid 3D shop names in a font by kind

Every sign that had flat text now has solid 3D letters (owner: "tagda 3D name, different stylish font based on their category"): restaurants and cafes in a script (Pacifico), sweets and bakeries rounded (Lilita One), hotels in Roman capitals (Cinzel Decorative), crafts and gifts Indian-style (Yatra One), woollens a heavy serif (Rozha One), clothes tall (Bebas Neue), banks / chemists / opticians / police / road signs bold (Anton), the Capitol art deco (Limelight). Some letters glow at night. Each Mall Road shop has its own board and a name of its kind; kiosks too. Check at (207, 55) and (556, -240) on Upper Mall, the Capitol (0, -30), the welcome gate on the highway. Data: `Tools/fonts3d/make_fonts3d.py` → `Assets/Nainital/Data/Fonts3D/*.json`; letters: `Editor/Glyph3D.cs` (styles and names per kind).

### To test on the iPhone (IPA of 17 Nov, 15:19)

Install `Builds/NainiTA-unsigned.ipa` (or the `ios-build` release) with Sideloadly. If anything is still wrong, take a bug report on the spot (**Bug** button) and pull it with `Tools/pull_bugs.py` (below).

| # | Where (x, z) | What should be true now |
|---|---|---|
| 1 | Upper Mall walk by the Boat House Club (118, 104) | No ground or grass coming up through the walk |
| 2 | Anywhere on slopes and roads | The player's feet stay on the ground drawn; no stepped, terraced ground |
| 3 | Help centre at the Upper/Lower Mall split (100, 107) | Stands on the divider's nose in the middle of the road; the Upper Mall walk meets the junction flush |
| 4 | Road edges everywhere, e.g. Mall Road (77, 118) | Sharp, straight edges along the road; where two surfaces overlap the main one is on top (no pink blobs) |
| 5 | Colvin Road (95, 121) | No trees on the road; smooth climb |
| 6 | DSA road, Mall Road down to the Flats (81, 107) | Grey cement, one even slope |
| 7 | Bandstand, ahead of the T where the path from the Flats meets the lakeside path (45, 16) | At the water's edge, steps toward the T, no white railing or bench across it |
| 8 | Lakeside path, Capitol to the bandstand (22, -36) | Low and flat, no hump; the children's park fence complete on its wall |
| 9 | Walk above the Capitol, by the stairs (-2, -14) and the park corner (1, -13) | Flat to the wall, no trench or hole, the player never gets stuck |
| 10 | Lower Mall by the Boat House Club (153, 74) | Smooth, no dip and rise; the lake-side line lies on the road |
| 11 | Frame rate | Not lower than the 16 Nov build (the phone terrain is now a CPU mesh, see below) |

### Fixed on 17 Nov (from the iPhone reports of 16 Nov and the owner's screenshots)

| What | Code |
|---|---|
| **Phone terrain = collider.** URP decodes terrain heights with `UnpackHeightmap(real4)`, and on phones `real` is half: at our 1437 m height range every height snapped to ~0.7 m terraces (ground through the Upper Mall walk, roads up and down, feet off the ground, player stuck). The terrain shader now decodes in float in every pass, and on phones the terrain is drawn non-instanced (a CPU mesh from the same heights as the `TerrainCollider`), pixel error 1. | `Shaders/NainitalTerrainHeight.hlsl`, `NainitalTerrain.shader`, `Runtime/Core/GameManager.cs` |
| Upper Mall deck: the ground under it is lowered 40 cm below its top (the deck was left out of the carve: "0 lowered under slabs"), and at both ends the junction rises to meet it over 7 m | `Editor/WorldBuilder.Carve.cs` (`DeckEndRamps`), `WorldBuilder.cs` |
| **Road mask = signed distances** to each surface's edge (±4 m over 0..255), from 4×4-sampled coverage with Gustavson's anti-aliased edge distance. The shader cuts the edge sharp at 0, so edges stay straight at 4096 on phones (ASTC 4x4 now, not 6x6). Overlaps: cement over asphalt over grey pavers over red pavers, no blending. The plain coverage goes to `Generated/RoadCoverage.png` for the Unreal export. | `Editor/WorldBuilder.RoadMask.cs`, `Shaders/NainitalTerrainRoads.hlsl`, `Runtime/World/TerrainRoads.cs`, `Editor/UnrealExport.cs` |
| DSA road: grey cement from Mall Road to the Flats, one grade (smoothed ±24 m about the line between its ends) | `Editor/WorldBuilder.cs` (`IsDsaRoad`) |
| Mapped trees are cleared off every road (Colvin Road had trees on it) | `Editor/WorldBuilder.cs` (`BuildTrees`) |
| Tourist help centre on the divider's nose; bandstand moved to the water's edge ahead of the T (`BandstandSpot`), the lake railing, the ghat balustrade and benches keep clear of it | `WorldBuilder.MallitalEntry.cs`, `WorldBuilder.DataFixes.cs`, `WorldBuilder.Mallital.cs`, `WorldBuilder.Lakefront.cs` |
| Lake side of the children's park: the lakeside path one grade from the Capitol's level to the bandstand T (it had a 1.2 m hump); the park fence stands on the wall's coping | `WorldBuilder.CapitolGround.cs`, `WorldBuilder.Lakefront.cs` |
| Retaining walls: a flat 1.5 m stone ledge with a collider on the high side of the walk wall, the corner wall and the park walls (the low ground under a wall left a trench beside it); the park edge facing the walk strip has no wall | `WorldBuilder.CapitolGround.cs` (`InnerLedge`) |
| Lower Mall's level smoothed over ±15 m (it dipped 1.4 m by the Boat House Club); the ground follows the road 0.8 m past its lake edge | `WorldBuilder.Mall.cs` |

Everything below was built and checked in renders on 15–16 Nov, in Unity 6000.4.1f1.

In-game positions are metres: x = east, z = north. A Scene view camera looking at the point is enough to check each one. With the editor open, `Bridge/cmd.txt` takes commands (`refresh`, `world`, `shot name;x,y,z;lookX,lookY,lookZ;hour`), see `Editor/EditorBridge.cs`; shots go to `Shots/`.

Helper scripts (Windows, run from the project folder; paths are worked out from where the script is):

| Script | What it does |
|---|---|
| `Tools/pipeline/run_photobatch.ps1` | One batch-mode Unity run (BelowNormal) for the steps in `Bridge/batch.txt`: `world`, `call Type.Method`, `shots 03,38`, `shot name;x,y,z;lx,ly,lz;hour[;g]` (`g`: heights over the ground). Prints the results; log in `Logs/photobatch.log`. The editor must be closed. |
| `Tools/pipeline/make_ipa.ps1` | iPhone build with no Mac: Unity iOS batch build → zip → GitHub release `ios-build` → the `ios-ipa.yml` workflow on GitHub's Mac → `Builds/NainiTA-unsigned.ipa`. The editor must be closed. Uses the Unity version in `ProjectVersion.txt` (Hub folder on C: or D:). Upload and workflow: `ios_ipa_chain.sh` with Git Bash, or else `ios_ipa_chain.ps1` with the GitHub CLI (`gh auth login` as the repo owner). Needs the iOS module and Python. About 45 min (24 min of it the 1 GB upload); `-Mode delta` uploads only what changed (`ipa_delta.py`); progress in `Logs/make_ipa.log`. |
| `Tools/pipeline/install_apple_for_sideloadly.ps1` | iTunes, iCloud, Sideloadly, and Apple Mobile Device Support (without it Sideloadly says "no Apple devices detected"). If winget refuses Sideloadly with "installer hash does not match" (its winget entry is old), download `SideloadlySetup64.exe` from sideloadly.io and run it with `/S`. |
| `Tools/pull_bugs.py` | Pulls new bug reports from the iPhone over USB: `Tools\.venv\Scripts\python.exe Tools\pull_bugs.py BugReports`. Then **BugReview** (`Editor/BugReview.cs`, set env `NT_BUGS=2026-11-17` for one day's reports) renders each report's camera, an eye-level and a top view into `Shots/bug_*` |
| `Tools/pipeline/ipa_delta.py` | The fast upload (24 Nov 2026): `make_ipa.ps1 -Mode delta` skips the zip; `ipa_delta.py push` cuts `Builds/iOS` into content-defined ~1 MB chunks and uploads only the ones the `ios-build` release does not hold yet (~48 MB `pack-*.bin` assets + `delta-manifest.json.gz`); the workflow (`mode: delta`) runs `ipa_delta.py pull` and checks every file's sha1. `scan` prints what a push would send. Uses `py -3` with numpy (fixed 4 MB chunks without it). The Mac compile goes through ccache kept in the Actions cache. The first delta run uploads everything once; the old zip mode is the default and still works. Measured 24 Nov: whole run 23 min (was 47); upload 989 MB in 116 s on the first run, ~30 MB after a code-only change, ~0.9 GB after a Build World (scene data is rewritten); Mac job 7 min with a warm ccache (92% hits; IL2CPP's bee compile is routed through it by a linked toolchain copy), 15 min cold. |
| `Tools/pipeline/fix_ipa_frameworks.py` | Makes every framework in the IPA signable by Sideloadly and checks it (`IPA frameworks ok`). Unity 6000.4's pre-signed FAT `UnityRuntime.framework` otherwise fails on the phone: "ApplicationVerificationFailed ... 0xe8008001". `make_ipa.ps1` runs it after the download. |
| `Tools/satcheck/*.py` | Satellite comparisons (Esri World Imagery tiles cached in `Shots/satcompare/_tiles`): `satcompare.py` (the game's top view from `Editor/TopView.cs` beside the photo), `footprints_on_sat.py`, `capcrop.py x z half out.jpg` (data outlines on the photo), `gamecrop.py`, `sheet.py` (contact sheet of shots) |
| `docs/TRACKER.md` | The work log, day by day: what was tried, measured and left open |

### Fixed and checked on 16 Nov

| What | Where (x, z) | Code |
|---|---|---|
| **Roads are part of the terrain**, not meshes: every carriageway, footpath, junction and paved area is painted into one road mask (8192², 0.73 m a texel; RGBA = asphalt, cement, grey pavers, red pavers) that the terrain shader reads. Junctions blend with no seam; edges fray into the earth; grime over everything; damp patches; wet and puddles in the rain (`TerrainRoads` follows `WeatherSystem.Rain`). Dirt tracks go into the terrain's dirt layer. Phones get the mask at 4096 (ASTC 6x6). | everywhere | `Shaders/NainitalTerrain.shader`, `NainitalTerrainRoads.hlsl`, `Runtime/World/TerrainRoads.cs`, `Editor/WorldBuilder.RoadMask.cs` |
| The ground under a road is set to the road's surface (its height smoothed over ±8 m; averaged where roads overlap; two rings of samples beside it follow part way), right after the roads and again at the end. The Jama Masjid road is smooth. Still meshes: the Upper Mall deck (a two-level road with a wall between; a heightfield cannot make the step), its footway and parking; the lake road's white lines are a thin decal. | Jama Masjid road (-140, 40) | `Editor/WorldBuilder.Carve.cs`, `WorldBuilder.cs` (`BuildRoads`) |
| Capitol: its OSM outline stood 1.3 m inside the walk to Naina Devi; it is pushed clear. The children's park is a terrace at the walk's level on 1.5 m stone retaining walls; the lane, the Capitol, the Video Games hall and the lakeside path are one low level, paved red; the walk and the strip by the park are grey pavers. The stairs are out of the park: in the lane's corner, along the walk wall, against the park's wall. The walls are 1.5 m thick with low ground under them, because the terrain has a sample every 1.46 m and a thin wall left a ramp at its foot. | Capitol (0, -40) | `Editor/WorldBuilder.CapitolGround.cs`, `WorldBuilder.Capitol.cs`, `WorldBuilder.Mallital.cs` |
| Video Games / Zoom Land hall: from the Capitol to a narrow lane above the lakeside path (about 14 x 33 m, as in the satellite photo). "Capitol Boat Stand" jetty with boats below it. | hall (15, -45), boats (34, -60) | `Editor/WorldBuilder.Capitol.cs`, `WorldBuilder.Mallital.cs` |
| Lakeside lamps, benches and food stalls stay off roads: a lamp moves into the strip between the road and the railing, or is left out | Thandi Sadak, Tallital | `Editor/WorldBuilder.cs` (`BuildPromenade`) |
| `Editor/ShaderCheck.cs`: bridge `call ShaderCheck.Run` writes the project shaders' compile messages to `Logs/shadercheck.txt` | — | — |

### Fixed and checked on 15 Nov

| What | Where (x, z) | Code |
|---|---|---|
| Lake light streaks at night: long reflections from the shore towards the viewer, worked out from the camera's and the lamp's height over the water (they were 16–48 m and looked like dots from across the lake) | Mallital and Tallital shores | `Shaders/LampGlow.shader`, `Editor/WorldBuilder.LampGlow.cs` |
| Night preview shots show the lamp halos and streaks (`_NtLampGlow` was only set in play mode) | — | `Editor/PreviewCapture.cs` |
| Flats steps: the ground is cut along the whole run. `InStands` measured the distance wrongly next to a short segment, so strips beside the steps counted as road: they were raised to the road and the steps sat in blocky pits. | (-143, 45) | `Editor/WorldBuilder.FlatsEdge.cs` |
| Flats grit at the south end of the steps: no more square holes. The steps' line no longer claims ground past its first point, the cut box covers all it claims, and the ground eases down to the cut at most 10 cm a sample. | (-140, 9) | `Editor/WorldBuilder.FlatsEdge.cs`, `WorldBuilder.Flats.cs` |
| High-street colours: three strong wall colours for the high streets only (purple, blue, rose pink), in free atlas cells; the town's random colours are unchanged | (-527, 522) and (825, -1145) | `Runtime/Core/Atlas.cs` (`StrongWallPalette`), `Editor/TextureKit.cs` |
| High-street grass gaps: the street wall is built wall to wall in 1.5 m steps, a smaller building where a full one does not fit, rectangle overlap tests (it was one every 8 m with circle tests about 9 m apart, so every other one failed). 292 street-wall shops, was 108. | same | `Editor/WorldBuilder.HighStreet.cs` |
| Ropeway: every pylon went up on top of the Snow View station (two in the same spot). The stations' ends are no longer counted; one tower now stands 47 m below the upper station, the rest of the span clears the ground by 12 m. The build log lists the towers. | tower (543, 487) | `Editor/LandmarkBuilder.cs` (`BuildRopeway`) |
| New HUD, the game's own look (`UI/HudStyle.cs`): radar ringed by health with a compass, place / time / weather card, money in rupees with each change, mission card and timer, sliding notifications, key prompt, arc speedometer with gear and damage, red edges when hurt, restyled dialog, help, pause (language moved in here) and full map. Rajdhani font (SIL OFL) in `Assets/Resources/Fonts`. Checked on a 1920x1080 PC view and a 2316x1080 phone view (`Editor/HudCheck.cs` puts the HUD in each state for the bridge's `capture`). | — | `Runtime/UI/HUD.cs`, `Minimap.cs`, `TouchControls.cs` |
| Photoreal pass: no depth of field (it made the town a tilt-shift miniature), more contrast and colour, warm sun and cool shade, lower daylight ambient, lighter haze, brighter worn asphalt, softer shade; the snow range lower, smoothed and deep in the haze; greener forest floor, dark mossy rock | everywhere | `Editor/WorldBuilder.cs` (post profile), `Runtime/World/DayNightCycle.cs`, `Editor/TextureKit.cs`, `Editor/WorldBuilder.FarRidges.cs` |
| Lake: greener deep colour; broad slow ripple patches at every distance so the sun's glitter is broken up, not straight stripes; preview shots render the lake probe | lake | `Shaders/Water.shader`, `Editor/PreviewCapture.cs` |
| Forest: `HillForestFill` plants the open hillsides round the lake (about 21,500 trees; the build log says why spots were refused), and smaller trees cling to the 63-80 degree face over the west shore; far impostors 1.4x wider so the canopy closes from across the lake | hills | `Editor/WorldBuilder.HighStreet.cs`, `Editor/TreeKit.cs` |
| Lake wall capped at 3 m over the water: on the steep west shore it climbed 10-45 m with the slope and read as a khaki band from Mallital | west shore | `Editor/WorldBuilder.cs` (`BuildLakeEmbankment`) |
| `Editor/PhotoBatch.cs`: one batch-mode Unity run for a list of steps in `Bridge/batch.txt` (`world`, `call Type.Method`, `shots 03,38`), then it quits; `Tools/pipeline/run_photobatch.ps1` runs it at BelowNormal and prints the results. Use it instead of leaving the editor open. | — | — |
| Positions: `Editor/RoadAudit.cs` lists anything with a road through it. Landmarks and civic buildings are pushed off roads (`LandmarkBuilder.ClearOfRoads`); St. Francis Church fits between its two roads; lookouts are ledges at their road's level; the "above Naini lake level" floor only applies near the lake (it put the Khurpatal View Point on a 260 m tower) | Khurpatal (-2490, -1755), church (842, -765) | `Editor/LandmarkBuilder.cs`, `LandmarkBuilder.Worship.cs`, `WorldBuilder.Goan.cs` |
| Roads by the lake (Mall Road, Tallital) pale cement grey (the texture averaged 88/255 and read black); Gandhi ji's statue has his charkha and a marigold garland; ghat boats mostly yellow; yachts with striped sails | Mall Road, Tallital | `Editor/WorldBuilder.Concrete.cs`, `WorldBuilder.Tallital.cs`, `WorldBuilder.Details.cs`, `PropKit.cs` |
| Buildings against the satellite (Esri World Imagery, top view at 0.5 m/px: `Editor/TopView.cs`): the shop rows of process_data had replaced real footprints. `Tools/restore_footprints.py` put back 863 real Overture footprints (Google / Microsoft / OSM) and dropped 159 row houses on real buildings or open ground; `Tools/prune_rows_by_satellite.py` dropped 61 more row houses standing on trees (the Mall Road row is kept); `Tools/roof_colours_from_satellite.py` gives 986 real buildings their roof colour from the photo (roof type 2 = photo tin: sloped, never a G.O.A.N. box). `world.json` before all this: `Data/world.before_restore.json`. They need `fetch_overture.py` output and the tile cache in `Shots/satcompare/_tiles` | town | `Tools/*.py`, `Editor/WorldBuilder.cs` |

Also seen and fine: Mall Road colonial fronts, Lower Mall green lamps, moored boats square to the ghat, town trees.

### Checked in renders on 14 Nov

| What | Where (x, z) | Code |
|---|---|---|
| Boat House Club wing moved off the road; deck between the wings; jetty starts from the deck | (125, 60) | `Editor/LandmarkBuilder.BoatClub.cs` |
| Flats steps: one continuous run, pink lattice railing, orange rail at the foot. The ground is cut before the Flats grit is laid. | (-143, 45) | `Editor/WorldBuilder.FlatsEdge.cs`, `WorldBuilder.Flats.cs` |
| Capitol: walk level and front level are both flat, with a stone wall between them and stairs running down along it. The ramp footway is gone. | (0, -15) | `Editor/WorldBuilder.CapitolGround.cs`, `WorldBuilder.DataFixes.cs` |
| Lake bank below the Capitol: level with the path, a straight stone embankment, railing on top | (25, -40) | `Editor/WorldBuilder.CapitolGround.cs` |
| Tallital traffic post on the junction node; barricades face each road | (832, -1132) | `Editor/WorldBuilder.Tallital.cs` |
| High streets with 3–4 storey painted shop buildings and new shops along the frontage: the Sukhatal / High Court chauraha and Tallital | (-527, 522) and (825, -1145) | `Editor/WorldBuilder.HighStreet.cs` |

### Still open

- **High-street colours against Street View:** the new purple, blue and rose are picked at random along the high streets. Which real building is which colour (Hotel Beena Lodge, Hotel Kohinoor) still needs the owner's photos.
- **Rotary Club "Selfie Point" red frame** on Mall Road: location not known yet.
- **Models to make in Tripo:** see `TRIPO_LIST.md`. Notes from the YouTube comparison are in `REFERENCE_REPORT.md`.
- **Shaktipeeth gate:** placed by hand. Its position is kept in `Assets/Nainital/Data/placed_by_hand.json`, which saves when the scene is saved and is restored at build. Never place it from code.

### Rules the owner has set

- Do not make Android or iOS builds unless asked; build scenes only.
- Real places must match the owner's photos and Street View: positions, rotation, scale and roads.
- Low-poly geometry with good textures. Keep the house count.

## If something looks wrong

| Problem | Fix |
|---|---|
| Models or textures are pink, or the Console says "not a valid FBX/PNG" | The LFS files did not download. Run `git lfs pull`, then right-click Assets → Reimport. |
| The scene is empty or Generated is missing | Run **Nainital → 2. Build World** (step 4). |
| Buildings are plain white | Run **Nainital → 2. Build World** again. It recreates the building atlas material. |
| No vehicles in the traffic | Run **Nainital → 7. Import vehicles**, then Build World. |
| No people, or wrong animations | Run **Nainital → 6. Build locomotion animator**, then **4. Import rigged characters**, then Build World. |
| Wrong Unity version | Install exactly 6000.4.1f1. A newer version may upgrade the project. |

## What is where

| Path | Contents |
|---|---|
| `Assets/Nainital/Scripts` | Game code. `Runtime` holds the player, vehicles, crowd, audio, UI and the day/night schedule. `Editor` holds the world builder, import kits and Android build. |
| `Assets/Nainital/Data` | Processed real-world data: `world.json` (roads, buildings, landmarks, terrain heights), minimap, far ridges, PBR textures |
| `Assets/Nainital/Generated` | *Not in git.* The built world, made by Build World. |
| `Assets/Nainital/Vehicles` | 10 vehicle models: Ertiga, Innova Crysta, Bolero, WagonR, Honda Amaze, Scorpio, Bolero Pickup, Tata 407, tourist coach, tourist bus. Each is under 20k triangles, with LODs and spinning wheels. |
| `Assets/Nainital/Characters`, `Assets/Resources` | People, animations, the vehicle library, sounds |
| `Assets/GOAN` | Buildings from the G.O.A.N. project |
| `Tools/` | Python and Blender scripts that fetch and process the map data and prepare models and sounds. You do not need them to play; see below. |

## Rebuilding the data from scratch (optional)

`Assets/Nainital/Data` is already processed, so normally none of this is needed. To regenerate it you need Python 3.11+ (in a venv: numpy, Pillow, requests, duckdb, earthengine-api) and Blender 4.5. The steps, with scripts in `Tools/`, are:

1. Fetch the source data:
   - `fetch_data.py` and `fetch_osm_tiles.py`: OpenStreetMap and terrain
   - `fetch_overture.py`: building footprints
   - `fetch_open_buildings.py`: heights; needs an Earth Engine project
   - `fetch_textures.py`: Poly Haven
   - `fetch_sounds.py`: Mixkit
2. Process it: `process_data.py RawData <out> <preview.png>`. It needs about 20 GB RAM and takes about 7 minutes. Then run `make_minimap.py` and `make_far_ridges.py`, and copy the output to `Assets/Nainital/Data`.
3. Prepare the models: `make_vehicle_lods.py` and `make_building_lods.py` run in Blender.

## Credits and data

- Map data © OpenStreetMap contributors (ODbL), and Overture Maps.
- Building heights: Google Open Buildings 2.5D (CC BY 4.0).
- Terrain: AWS Terrain Tiles (SRTM and other public DEMs).
- Textures: Poly Haven (CC0).
- Sound effects: Mixkit (Mixkit Sound Effects Free License). They are for use inside this game; do not redistribute them as separate sound files. `Tools/fetch_sounds.py` downloads them again.
