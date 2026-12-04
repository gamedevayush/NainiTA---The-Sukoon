# Story missions - the owner's decisions and the build status

The story and every mission: `docs/Nainital_Story_Mission_Bible.docx` (made by `docs/make_story_bible.py`, v2, 23 Nov 2026).
This file holds what was decided after it and how far the missions are built.

## Decisions (owner, 26 Nov 2026)

- **Build the missions exactly as the bible's section B lists them** - every mission on its own, no merges or cuts from
  section E (owner picked "Bible jaisi hai waisi").
- **The 8 old demo missions go** (Nainital Darshan, Gunda Raj Khatam, Naav Race, Taxi Driver, Snow View Parcel, Bandar
  Bhagao, Photo Tour, Raat ki Gasht). Their parts that the story needs (markers, timer, HUD mission card) are reused.
- **Dialogue: Hindi text + AI voice**, every line voiced, each character with its own voice, generated once to files
  that ship in the game. **Since 28 Nov 2026 (owner: "saare voice isi se... with emotions... perfect lge") the voices
  are ElevenLabs**: a Hindi voice-library voice per character (`Tools/story/cast.json`: Nikhil = Laksh, Papa = Yatin,
  Mummy = Kanika, nurse = Zara, doctor = Aakash Aryan, Uncle = Danish Khan, landlord = Kabir), model `eleven_v3`, the
  emotion from audio tags in each line's `"act"` field in `Tools/story/scenes/*.json` (`[crying]`, `[whispering]`,
  `[shouting, panicked]` ...; the subtitle stays `"hi"`). Run: `ELEVENLABS_API_KEY=... python Tools/story/build_story.py`
  (the key only in the environment - this repo is public; the owner's key has TTS + speech-to-text rights only, no
  voices / user read). Each take is brought to -18 LUFS (whisper / sob lines -20, needs ffmpeg). v3 takes vary: check
  every new line by ElevenLabs speech-to-text (scribe_v1) against the Hindi - one take dropped half a sentence, one
  laughed before a sob - and that it ends before the next voiced line on its Timeline. The old edge-tts voices are kept
  as `"edge"` in cast.json (set `_engine` to anything but `eleven` to use them).
- **Names:**
  | Who | Name |
  |---|---|
  | The player (main guy) | **Nikhil** |
  | His friend, the boat operator | **Jassi** |
  | Jassi's girlfriend | **Himanshi** |
  | The girl (Boss's daughter, later Nikhil's girlfriend) | **Shreya** |
  | The mysterious man | no name - "Uncle" |
  | Mummy, Papa | no names (owner: "mummy papa ke naam nhi chahiye") |
  | Boss | not given yet |

## Still pending from the bible (section D)

Commission amounts and the exact earning gate (2.G), the 6 / 12-point package stops, the exact list of 6.3-6.7, Shreya's
personality / age / background, when and how the Boss reveal comes, Tower 360 reference photos.

## How the story missions are built (plan, 26 Nov 2026)

- **One runner** (`Runtime/Story/StoryMissions.cs`, replaces the old `MissionManager` catalogue): the chain of missions
  in the bible's order, the current one saved in `StoryFlags` (key `mission`), each mission = beats run one after
  another: a cutscene (`Resources/Story/<id>.json`, the existing `Cutscene` player: shots, lines, choices, the QTE
  `mash`), a gameplay step (the existing `MissionStep`s: go to, enter a vehicle, visit, + new ones: follow at a
  distance, swim to, drive clean (touch meter), detection meter), or a scripted set piece in code (the crash).
  The next mission's yellow marker stands where the bible says it starts; a mission that follows straight on starts
  by itself. Pass / fail / retry from the beat's checkpoint, as the bible's "Fail" column says.
- **Lines**: Hindi in Devanagari on screen (the Hinglish key + the Hindi in `Tools/loc/strings_story.tsv`), each line
  voiced: `Tools/story/make_voices.py` (edge-tts, one voice + pitch / rate per character in `Tools/story/cast.json`)
  -> `Assets/Resources/Voices/Story/<mission>/<n>.ogg`, the `voice` field of each `say`.
- **Chapter 0 set pieces**: the family car on the road into Nainital (a bend on a valley edge), the wrong-side car,
  the crash, the fire (`FireSpot`), the QTE out through the broken glass, the 108 ambulance + police lights, the POV
  ride with blur, a hospital room (built as a set), Mall Road tutorial, Uncle at the lakeside, follow him to the Zoo
  road house (FREEROAM house), the landlord, Uncle gone, sleep = save.

## Build status

| Chapter | Missions | Status |
|---|---|---|
| 0 Prologue | 0.0, 0.0b, 0.0c, 0.1, 0.2 | **built and played through (26 Nov 2026)**, English and Hindi |
| 1 Naya Kaam | 1.1 Rooms for Tourists, 1.2 Wheels for Hire, 1.3 Paperwork, 1.4 Car Test, 1.5 Scooty Test + repeat jobs (tourist, rental) | **built (29 Nov 2026)**, played in the editor except driving the tests through |
| 2 Learn the City | 2.1 Sightseeing Rounds | **built (29 Nov 2026)**; played up to the car at the hotel (pump, pick-up, stops, pay not driven yet) |
| 2 Learn the City | 2.2 Fun at Tower 360 (go-kart race + bumping cars) | **built and played in the editor (4 Dec 2026)** with the rides on the test autopilot; a race by hand not yet |
| 2.G - 10 | 2.G Saving Up, 3.1 ... 10.4 (28 missions) | **written (4 Dec 2026), each played to the end by the test bot**, draft voices; not played by a person yet - see "Chapters 2.G to 10" at the end |

**Mission hours (2 Dec 2026, owner: "aadhi raat me bhi mission allow hore hain")**: `Missions/MissionHours.cs` - 1.1 8 AM-8 PM,
tourist job 7 AM-9 PM, 1.2 / rental job 9 AM-7 PM, 1.3 ARTO 10 AM-5 PM, 1.4 / 1.5 tests 10 AM-4 PM, 2.1 tour 7 AM-4 PM.
Only beginning is bound (a running mission and its retry carry on). Closed: grey marker and radar M, no "!", no job people,
a toast near the marker with the hours (at night: sleep, the bed wakes him at 7). A new mission: add its hours there.

**Ride stops on the road (2 Dec 2026, owner: "customer ko road pe rkho...nearest road se uthe vo")**: `Chapter2.StopFor(place)` -
the nearest drivable road point to the place (searched from the place's ground height) and the kerb on its side; the
pick-up, every tour point's marker / GPS / stop check and the drop use it. Any later cab / taxi job: use StopFor.

## Chapter 0 as built (26 Nov 2026)

Code `Assets/Nainital/Scripts/Runtime/Story/Chapter0.cs`; scenes `Tools/story/scenes/c0_*.json` (-> `Resources/Story`);
27 voice lines `Resources/Voices/Story/c0_*`.

- **0.0 The Last Trip** - New Game starts it (an old save: a yellow marker at the Lower Mall start). The family's car on
  the **Haldwani - Nainital highway** (owner: "crash haldwani nainital road pe krna") from the map's edge up to the bend
  at (267, -3034) - a ~46 m drop on the left going up. Aerial, side and in-car shots through the talk (the bible's lines
  + two of mine: Mummy "Pehle Naina Devi ke darshan, phir jheel mein naav", Papa "Chalo, pahunch ke bahas karna... bas
  aadha ghanta aur"); the black SUV on their side round the bend, horn, skid, the hit; the car shoved over the left edge
  and stuck nose-down on the slope (fitted to the ground), fire at the front growing over 30 s; QTE "Sheesha todke bahar
  niklo" (E / Space / tap; each press moves him towards the window, it slides back when the presses stop; 15 s, else
  black and again); he crawls out, the car flares; from the road: the 108 and a police Bolero come down, sirens; black.
- **0.0b Sirens** - inside the ambulance (a white box with a back window built onto the model), the site with its
  police lights falling behind, blur; the player can turn his head (mouse / stick / drag) for a few seconds; "Maa...
  maa..." "Papa..."; he sobs (a narrator line).
- **0.0c Waking Up** - a hospital room (a set over BD Pandey, out of sight): "Aankhein kholo" (one press), the blur
  clears, the nurse, the one-option question "Meri mummy-papa kahan hain?", the doctor's two lines, the ceiling, black.
- **0.1 A New Start** - "Kuch din baad...", Lower Mall at (833, -896), "Naya shehar... aur main akela."; tutorial: walk
  8 m, run 1.2 s, turn the camera, the map (M) open + shut, the phone (T) open + shut; go to the lake marker.
- **0.2 A Roof Over My Head** - Uncle at the lake railing at (804, -743); Nikhil starts to tell, Uncle cuts in (bible
  lines). **Follow him** (he waits if Nikhil falls 11 m behind; 30 m for 1.5 s fails, retry from the meeting) ~300 m up
  the Upper Mall and onto the Snow View Road; then "Thodi der baad, Zoo Road..." at the house: the landlord ("Aapki
  baat to pehle hi ho chuki thi", "Ye lijiye chaabi"), Nikhil turns - Uncle is gone; sleep in the bed = save.
  MISSION PASSED + "Ghar mil gaya - bistar pe sone se game save hota hai".

**Changed from the bible (tell the owner):** the house's only way in is the Zoo Road from the Snow View Road - ~800 m on
foot from any point by the lake - so the follow is the first ~300 m and the scene cuts to the house.

**Story cast (28 Nov 2026):** each story person has a look of their own in the character library: `m_papa`, `f_mummy`,
`m_uncle`, `m_doctor` (white coat), `m_landlord`, `f_nurse` (the `f_young_denim` model with its denim recoloured white by
`Tools/characters/make_nurse_texture.py`). Made by `call CharacterLibraryBuilder.AddStoryCast` (prefabs in
`Characters/Prefabs`, body meshes straight from the FBX). After any rebuild check each prefab's `m_Mesh` guid resolves to
an FBX `.meta` - on 28 Nov they pointed at deleted lipsync copies and the cast would have been invisible.

**Timelines (28 Nov 2026):** "weird / empty shots" came from Unity's `EnsureQuaternionContinuity` re-smoothing the
rotation curves, so every cut swung the camera through the shot held before it. `Editor/StoryAnimFix.cs` makes the keys
linear and holds cuts; `StoryTimelineBaker` calls it after every bake. The baker also seats people by measurement
(`FitSeated`: hips 0.5, head under roof - 0.14), frames shots on measured eye points, and holds a first frame where asked
(`holdFirst`: lying Nikhil = getting_up's first frame). `StorySets.CarInside`: roof lining only over the heads, the
underbody only under the cabin, dark seats with rounded head rests. Probes: `call StoryProbe.Heads`,
`call StoryProbe.Renderers` (stray boxes); pictures: `call StoryTimelineShots.Render` (arg `c0_0_trip every 9`).

**Mouths (29 Nov 2026, owner: "blender se iske blendshape bnvaalo ... proper bnaake", "andar teeth jroor lgaana"):** the 7
story people (m_player, m_papa, f_mummy, m_uncle, m_doctor, m_landlord, and the nurse's f_young_denim) have a real mouth
built into their FBX in Blender by `Tools/characters/add_mouth_shapes.py` (positions per character in
`Tools/characters/mouths.json`). The Tripo faces are low-poly with painted lips, so on `Body` (LOD0) it cuts out the
mouth area and fills it with a ring patch (loops round the lips, a slit between them; positions on the old surface,
UVs from ONE UV island per face, skin weights from the old surface), a dark-red mouth pocket, upper and lower teeth
(separate crowns on an arch) and gums. Shape keys: **Jaw_Open, Mouth_O, Mouth_Wide, Mouth_Press** (weight 0 = the face as
before). `Body_Low`, the armature and the object names are unchanged, so the avatar and the prefabs' references stay.
Unity: `CharacterAssetImport` turns Import BlendShapes on for these 7 models only. Checks: `call MouthCheck.Check`
(shapes per prefab), `call MouthCheck.Shots` (Shots/mouth_[id].png), `call MouthCheck.Reimport` after new FBX files.
- Re-run: `blender -b --factory-startup --python-exit-code 1 -P Tools/characters/add_mouth_shapes.py -- <ORIGINAL fbx>
  <texture> <out fbx> '<params json>' [preview prefix]`. Input must be the FBX WITHOUT a mouth (it refuses one with shape
  keys): take it from git history (before 29 Nov). Look at the previews (back-face culling on, as Unity draws).
- Traps met: the FBX mesh is split at every UV seam (weld first); a new bmesh face's normal is zero until
  `normal_update()` (inside faces came out culled in Unity); the old custom normals do not survive (cleared); a hole edge
  that doubles back crosses spokes (fins) - the cut grows until it runs round the mouth; a lip that slopes back under a
  moustache (landlord) - the pocket goes straight back first; Blender's FBX re-import shows every shape at 1 (Unity: 0).
- The old `LipSyncBuilder` (mesh copies in Characters/LipSync) is gone.
- **Driven by the voices (29 Nov):** `Runtime/Story/MouthTalk.cs` on the speaker (added on first use). StoryDirector.LineBegin
  (Timelines) and Cutscene.Say call `MouthTalk.Speak(person, source, clip)`; while that source plays that clip it reads
  the output each frame: loudness (against the line's own floor / peak) -> Jaw_Open, bright sound (1.8-4 kHz vs 0.25-1 kHz)
  -> Mouth_Wide, dark -> Mouth_O, a pause over 0.1 s -> Mouth_Press; it eases shut when the line ends. Unscaled time
  (story scenes pause the game). Empty output buffers (exactly 0) mid-word are held 0.15 s, else the mouth flaps.
  Test: `call PlayTest.Begin`, arg `c0_2_uncle` + `call StoryTest.PlayTimeline`, `call StoryTest.Mouths` (weights, level,
  audio state). Checked 29 Nov: Uncle 0.1-0.99 open with his words, Nikhil's lips on his lines, shut when silent.

**Film look (29 Nov 2026, owner: "cinematic look chahiye proper..best ever...even saare cutscenes"):**
`Runtime/Story/StoryCinema.cs`, on while any story scene plays (StoryDirector or Cutscene), fading over 0.6 s:
- a global Volume at priority 10 (base grade 0, High 0.5, night 1 < it < story blur 20) with its OWN profile (so
  GameSettings.ApplyGraphics does not switch its depth of field off): ACES, cool shadows / warm light (Split Toning
  0.5 grey = neutral - the first try at 0.40 crushed every face to black), contrast 14, exposure +0.42, a rounded
  vignette 0.15, film grain Thin1 0.12, chromatic aberration 0.04, bloom 0.65, and NO motion blur (the world's
  camera-only motion blur smeared the whole frame while the camera rode the moving car - owner, 29 Nov: "itta bhnkr
  blur kyun aara..or vignette bhi bahut hain"; checked in Play with `call StoryTest.Volumes`);
- focus: the speaker (MouthTalk.Talking) if on screen, else the face nearest the middle, else the centre ray; racks in
  0.28 s, snaps on a cut. Gaussian only behind the subject (from 1.6 x focus + 1.5 m): faces always sharp (a Bokeh
  f/2 focus at 0.9 m blurred the faces themselves);
- a key light: a warm spot from above-left of the lens on the face in focus (within 12 m), no shadows - the faces in
  the car were black before;
- a hand-held drift (StoryCinema.Handheld, a fraction of a degree) added in StoryDirector.LateUpdate;
- true 2.39:1 bars on any screen (StoryUI, `StoryCinema.BarFraction`, at least 3.5% on a wide phone).
`StoryTimelineShots` now renders as the game shows it (post-processing on, the film look, focus, key light, bars);
arg ` post` = post-processing without the film look, ` plain` = the raw camera as before. Before / after of the trip
every 5 s: `Shots/trip_har5sec_pehle/`, `Shots/trip_har5sec_cinematic/` (`_sheet.jpg` in each).

**Sound design (29 Nov 2026, owner: "SFX lgskte hain koi..to lgaado"):** each scene's bake adds Audio tracks
(`Cut.Sound` with length / loop / fades / a vehicle to ride on, `Cut.Bed` for 2D loops): the trip has the hills and wind,
the engine riding on the car, a whoosh into a sub boom at the hit then ringing ears, the fire on the car, a heartbeat
through the QTE, the blast, both sirens riding on their vehicles and a drone under "Mummy..."; the 108 inside (siren,
diesel, heart, drone); the hospital monitor, birds, a heartbeat as he wakes and a drone as he cries; lake / birds /
street beds at Lower Mall and the lake; hills, birds, the keys at "chaabi" and a drone when Uncle has gone at the house;
a riser under the title cards. New sounds are made from scratch (no licence): `python Tools/story/make_cine_sfx.py` ->
`Resources/Audio/cine/` (whoosh, boom, ring, heart, monitor, drone, keys, riser). At a stop (press / choice / QTE) the
timeline is paused, so StoryDirector.HoldSounds keeps the sounds running then looping on their sources until it moves on.
Check: `call StoryTest.Sounds` in Play (what is playing and the scene time).

**The crash, fixed 29 Nov 2026** (owner: "front seesha white hai..transparent krdo", "car ulti hai to ek cube plane",
"papa mumy jameen pe pde honge", "laying position se bhaar ... proper window ke andr se"):
- the car model (car_sedan_compact) paints its front / back windscreens on the body (only the side windows are glass):
  `StorySets.ClearWindscreens` moves those triangles (above the beltline, sloped, facing ahead / back, off the pillars;
  1281) into the glass submesh in a copy kept at `Resources/StoryMeshes/<model>_<mesh>_clearglass.asset` (made in the
  editor, loaded on the phone - vehicle models are not readable there). Delete the file to remake it;
- the black underbody plate hung at the road's height and stood on the upturned car like a table top; then just inside
  the body's lowest point it still showed under the doors ("chalti gaadi pe ... cube jameen se thoda upr"): now a
  car's floor - a ground clearance up (sills - 0.08, measured: sills 0.23, floor 0.15), dark, set in 0.15 m from the
  sides, no skirts; `StoryVehicle.cabinFloor` keeps its height;
- the sitters' feet reached the road under the open-bottomed body ("player ka leg bhi dikhra bhaar"):
  `Runtime/Story/Timeline/SeatedLegs.cs` (on Papa, Mummy, Nikhil while seated upright) turns each lower leg about the
  knee after the animation, back under the seat first, forward only if that cannot lift it (the driver's pedal leg),
  until the sole is above the cabin floor; StoryTimelineShots applies it too and logs what it did ("legs:"). Trap: an
  actor's root carries a plain Animator of its own (the timeline's Move track) - always pick the human one (also fixed
  in StoryCinema's focus and the shot log);
- in the roll (screen black, tI+1.2) Papa and Mummy drop onto the roof's inside and lie there (death_back's last frame,
  which lies ~0.9 m behind its root: facing the back, heads under the dashboard);
- Nikhil lies face down by the rear window on F's right and crawls out head first through the QTE (the swimming clip
  scrubbed: it lies face down centred on its root, its underside 0.97 m above it - measured with the new body boxes in
  StoryTimelineShots' log), slanting across the cabin so his feet stay inside; he gets up by the car; then lies flat
  (death_back's last frame - getting_up's first frame half sat up in the air); the cameras follow where he now lies.
Checks: `call StoryProbe.Car` (materials, glass triangles by direction, the body's lowest point vs the ground), peek
shots `StoryTimelineShots` arg `"56 @After the crash (frame for the shots)|x,y,z|x,y,z"`, and each actor's root / body
box in the shot log.

**Mission rules (owner, 29 Nov 2026: "ye hmesha yaad rkhna ki kis mission me kitna restrict krna hai...and cutscene me
kitna rkhan hai"):** `Runtime/Story/StoryRules.cs`. Chapter 0, every mission (also when a save resumes there): no
vehicles / boats / passenger seats (AllowRide only for Uncle's bike), no attack / kick / block, nobody about (the
pedestrian, traffic, animal, police, incident managers and the buses switched off), hunger kept full; 0.1's way = the
roads' route from where he stands to the lake, 7 m wide (pushed back with "Abhi bas nishaan ki taraf chalo"); 0.2: the
railing to the bike, then the house to the bed. Cleared when the chapter ends (the bed). Each new mission writes its own
line here. Trap: RoadRoute found the road graph through the TrafficManager - with the traffic off it found none and every
route was a straight line (fixed: inactive included).

**Rules for 2.G to 10.4 (4 Dec 2026 audit, owner: "saare missions ke time restriction, or saare restrictions, limitation sab
check krna hai..perfectly"):**
- Every story mission (`StoryKit.New`): no attack / kick / block, hunger kept at 0.35 or more (`StoryRules.FedFloor`, above
  the 0.3 where the hunger blur starts) so no scene turns blurry. Cleared by `StoryKit.Clean` at its end or fail.
- Walking with company (`StoryKit.WalkRun`, 9.2's follow down the steps via `StoryKit.OnFoot()`): `StoryRules.OnFoot` -
  no car, bike, passenger seat or boat ("Saath mein paidal chal rahe hain - abhi gaadi nahi").
- A story drive (`StoryKit.DriveRun`, Jassi's scooty rides in chapter 4, 6.7's rush to the bus, 9.2's scooty tail):
  `StoryRules.OnlyAllowed` + `Allowed` = that vehicle only ("Mission ki gaadi wahi hai - nishaan dekho").
  `MissionManager.BeginStep` clears OnFoot / OnlyAllowed before each step (Allowed is kept: Chapter 2 uses it across steps).
- 6.2 The Edge (the board at Lovers Point): nobody about (`NoCrowd`), back on at its end.
- Hours: each mission with a giver has a window (`StoryKit.Hours` in its chapter, `MissionHours` for 1.x-2.2): nights for
  4.1 (7 PM-2 AM), 6.1 (8 PM-3 AM), 7.2 (7 PM-2 AM); evenings 4.3 (6-11 PM), 4.6 (4-9 PM); the rest by day (ghat, bus,
  bazaar, cafe, taxi stand hours). Missions that follow straight on from the one before (2.G's cab jobs aside, 6.2, 9.2,
  the 10.x chain) carry no window: only beginning is bound.
- Checked: test bot, all 28 PASS with these rules (4.4 needed the bot to ring the bell - `StoryBot.Act`).

**0.1 tutorial:** W, S, A, D one at a time, a big key in the middle of the screen (`StoryUI.Hint`), then Shift, the
camera, M, T, the lake.

**0.2 Uncle's bike (29 Nov 2026):** after the lake scene Uncle waits on a bike (bike_commuter125) at the road's left
edge; "E: Uncle ke peeche baitho" puts the player on its back seat; Uncle rides the roads' route (Lower Mall one-way to
Tallital, the Mall Road back to Mallital, the Snow View Road, the Zoo Road: 1521 m, ~3 min) keeping left and **stops at
the road outside the house** (owner's rule: a ride ends where it is going); the engine is heard; "Skip: hold Esc" jumps
to ~2 s before the stop. Then the house scene. Test: `StoryTest.Mission` arg `s0_2 1`, `StoryTest.GetOnBike`,
`StoryTest.Skip`.

**Cutscene details now standard:** no click to start a scene (an auto gap + a place card low on the screen:
`Cut.Place`); talkers in a plain idle and looking at whom they talk to (`StoryLook`, the neck turns); vignette only
where the mood needs it (`StoryDirector.vignette` / `vignetteFrom`); no blur. The teaser's CinematicAnimation must not
play on awake (it moved the game's camera).

**Open:** the family car is white (the model's paint).

## How to test (bridge, Play mode)

`call PlayTest.Begin`, then `call StoryTest.Mission` (arg.txt `s0_0` ... `s0_2`, optional ` step`), `StoryTest.MissionState`,
`StoryTest.Mash` (QTE presses), `StoryTest.Pick` (arg 1..4), `StoryTest.Lang` (`hi` / `en`), `StoryTest.FastWalk` (arg
factor) + `StoryTest.BehindUncle`, `FreeroamTest.Sleep`; `capture name` for shots. `StoryTest.ResetStory` forgets the
s0_* passes. End with `call PlayTest.End` (puts the save back).

## Chapter 2 - 2.1 Sightseeing Rounds: design (29 Nov 2026 night; owner away - "self decision", check with him)

From the bible: the owner gives a car once; on the Mall Road a tourist picks a 6-point or 12-point package; fuel check ->
the petrol pump; stop at every point (the tourist gets out and back in); back to the start; pay = package - petrol,
less for damage / for running over the tourist's time.

Decided here (amounts were pending in section D - change freely):
- The "owner" = **Sharma ji** (Hotel Jheel Darshan) - his Chapter 1 end call already says "ab gaadi chala sakte ho... ek
  bada kaam hai". Giver: his door; begins only with the car licence (flag dl_car). His hotel's white taxi (Ertiga-type),
  given with ~5 L in it the first time so the pump is learnt (Tallital or Sukhatal, Rs 100 / L, VehicleFuel).
- Pick-up: the Mallital boat point road (Mall Road's north end). The tourist family waits there.
- **6-point (city) Rs 1,200**: Naina Devi Temple, Snow View, Tiffin Top (road below), Raj Bhavan, the Zoo, Tower 360.
  **12-point Rs 2,200**: those + Eco Cave Garden, Lovers Point, Land's End, Khurpatal View Point, Sariyatal, Khurpatal.
  The car stops at the road point nearest each place (RoadRoute.Nearest).
- At a point: stop within 30 m, the tourist steps out, a place card + one line from them (voiced), ~6 s, back in. No
  long waits (owner: "user bore na ho"); the order is free - the GPS takes him to the nearest point left.
- Pay: package - Rs 100 a knock (the touch meter of the tests, no fail) - Rs 300 if over the time (6-point 12 min,
  12-point 25 min); the car wrecked = fail, retry from the pick-up. Repeatable later as a job (new tourists).
- Lines: Tools/story/scenes/c2_tour.json (Sharma ji, the tourist family's father "Mr. Bansal", a child), voiced.

## Chapter 2 - 2.2 Fun at Tower 360: design (4 Dec 2026 after midnight; owner: "phir aage mission ke kaam pe lgjaao")

From the bible: Tower 360 / the Snow View Adventure Park - go-karting and bumping cars, a fun break after the taxi work.
The bible's drone recording is left out for now (it has its own risky note).

Decided here (change freely):
- Lead-in: ~10 s after 2.1, Bunty calls (c1_calls s2_1_a / s2_1_b): go and have fun yourself, Pappu at Tower 360 is his
  friend. Hours 10 AM - 7 PM (MissionHours). Giver: the go-kart counter by the GO KARTING board.
- **Pappu** (new, `m_young_puffer`, ElevenLabs Abhii - young, energetic): Bunty's friend who runs the karts. Three lines
  at the counter, then the race.
- **Race** (`KartTrack`): the track built by LandmarkBuilder.SnowViewPark (30 x 17 m yard, tyre walls, an island in the
  middle), 4 laps, 4 karts, the player starts last on the grid. AI karts on a stadium racing line with their own lanes,
  top speeds and corner speeds, and a light rubber band so the race stays close. Grip limits the turn rate; walls and
  the island push back; karts push each other. Countdown 3-2-1-CHALO, lap / place / time on the HUD. About 40-50 s.
  Leaving it (E) fails the step: retry from the race (no walk back).
- **Bumping cars** (`BumperArena`): 13 x 9 m floor under a roof, 6 cars, one minute, slide physics and elastic bumps;
  every real hit by the player counts (closing speed and facing, a 0.6 s gap).
- **Pay**: race 1st Rs 300 / 2nd Rs 150 / 3rd Rs 50 + Rs 10 a bump (at most Rs 150). Pappu's line after each part
  depends on the result (win / second / lose; 6+ bumps or fewer).
- After 2.2 both are rides for anyone: race Rs 150 (prize 1st Rs 200, 2nd Rs 100), bumping Rs 100.
- Boredom check: talk ~15 s (skippable), race ~45 s, bumping 60 s; no waiting, no walking more than ~20 m between parts.
- Lines: Tools/story/scenes/c2_park.json (9, voiced, checked with speech-to-text).

## Chapters 2.G to 10 (4 Dec 2026, second PC; owner: "tum aage ke missions bnaao..phir correction baad me krenge")

Every mission of the bible's section B from 2.G on, with decisions made for him where section D was open. He corrects them
later. 6.3-6.7 stay five missions (his 26 Nov decision). Nothing here needs Build World: stalls, tables, vehicles and people are
made at run time on ground found by `StoryKit.Spot`.

| Mission | Where | What the player does |
|---|---|---|
| 2.G Saving Up | the whole town | Cab fares at kerbs (E, or the horn from the taxi) and the old jobs till he has Rs 10,000 (`Chapter3.SavingGoal`) |
| 3.1 Bad Blood at the Ghat | Bandstand, Mallital ghat | Walks a tourist over, answers Jassi's taunt (choice), overhears him from a distance |
| 3.2 Man Overboard | Naini Lake | Swims out to Jassi, grabs him, tows him in, both against a timer |
| 4.1 Night Ride | Mallital to Tallital | Rides the scooty with Jassi behind, the talk on the way |
| 4.2 Maggi with a View | Lover's Point | Rides up, orders, seated talk about their parents |
| 4.3 Rooftop Nights | Lake Breeze Cafe | Order-memory game, three rounds |
| 4.4 Back Lanes | Bada Bazar, Tibetan Market, Naina Devi, Tashi's | Runs from the kite aunty, haggles, rings the bell, momos |
| 4.5 Bus Day | BD Pandey to Eco Cave | Tickets, the bus, a timed photo of Jassi |
| 4.6 His Girl | ghat bench | Seated talk; the running joke begins |
| 5.1 Khurpatal Getaway | bus, Khurpatal | Stone skipping, tea, Himanshi's phone messages (choices) |
| 5.2 Caught | Mallital ghat | Flashback without Nikhil; three life jackets, colder answers each time |
| 6.1 Breaking Point | Lover's Point, night | A minute of dodging; hitting Jassi is not possible |
| 6.2 The Edge | by the Suicide Point board | Cutscene; Uncle talks him round and he goes home |
| 6.3 Two Cups of Tea | ghat to St. Francis Church | Brings tea, then a silent cab ride |
| 6.4 Wrong Left | Naini Lake | Rows two tourists, Jassi coaches badly |
| 6.5 Where Is Golu? | round the Flats | Three clues, finds the boy, walks him back |
| 6.6 Caught in the Rain | Naini Lake | Rows out to a stranded boat and back, 2:30 |
| 6.7 Like Before | Mallital to the bus stand | A timed drive (4:00), then Maggi; friends again |
| 7.1 First Sight | Snow View | Binoculars: the girl by a tree |
| 7.2 Lost in Thought | home, night | Phone, his parents' photo, Uncle on the balcony |
| 8.1 Two Families, Two Destinations | Mallital to Himalaya Darshan | Drives a family up (3.7 km, skip offered) |
| 8.2 The Illusion | Himalaya Darshan | Binoculars on and off; Uncle |
| 9.1 Second Glimpse | Pahadi Rasoi, Kaladhungi road | Eats, sees her up by the falls, the photo choice |
| 9.2 Shadowing | Woodland to Tallital | Follows on foot (suspicion meter), then her scooty for 1 km |
| 10.1 The Address | Tallital | Offers help (choice); Jassi's cab is taken |
| 10.2 Ride to Capitol | bus | An awkward talk |
| 10.3 The Missing Cab | Capitol | Runs to the empty parking; her reveal |
| 10.4 Coffee for Two | Saklee's | Order and dialogue choices; names; Uncle across the road |

**How they are built:** `Runtime/Story/StoryKit.cs` (people, talks, walks and drives with company, title cards with Nikhil's
narration, hours that E at the marker waits out, the calls between missions), `StoryBus.cs`, `Binoculars.cs`, `Shadowing.cs`,
one `Chapter*.cs` a chapter (6.3-6.7: `Chapter6b.cs`). Texts: `Tools/story/strings_c*.tsv`.

**Voices are drafts** (free edge-tts, 459 lines) so no ElevenLabs credits go on lines that may change. Changed lines:
`python Tools/story/draft_voices.py`, then `python Tools/story/build_story.py --no-voice`. Once he has approved the dialogue: take
`"draft": true` out of the scene files (or run `build_story.py --final`) with ELEVENLABS_API_KEY set - every line is made anew with
its emotion tag. New characters' voices: `cast.json`.

**Test bot:** `call PlayTest.Begin`, then `call StoryBot.Run` (arg.txt: mission ids, empty = all from 2.G) plays the missions by
itself and writes `Logs/storybot.txt`. It finds missing lines, dead ends and errors, not whether a mission is fun.

**He may want to change:** the savings goal and fares; Jassi's father drowned in this lake (4.2, 6.6); 4.3 is at an open-air cafe
(no rooftop can be walked on); 5.2's flashback is the evening before; 6.1 is 12 swings; 9.2 has the traffic off; the Vermas turn
up in all five of 6.3-6.7.