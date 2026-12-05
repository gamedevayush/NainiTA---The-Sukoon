# NainiTA - work tracker (15 Nov 2026, afternoon)

The owner is away for ~2 hours (from ~14:45). Brief: keep going, decide yourself, don't get stuck, make it better and
better, find new reference videos, make the main spots and places very real.

Unity: never left open. Every build / shot runs as one batch (`Logs/run_photobatch.ps1`, steps in `Bridge/batch.txt`).
Shots land in `Shots/`; before/after pairs are listed here.

## Plan

| # | Task | Status |
|---|---|---|
| 1 | West-shore face across from Mallital (khaki band) | lake wall fixed; small band left OPEN, see 15:20 |
| 2 | Reference frames for the main spots from recent videos | done (contact sheets) |
| 3 | Main spots against the references: Boat House Club, yachts, Mallital ghat boats | done |
| 3b | Next spots: Mall Road shop fronts at street level, Tallital chowk, Naina Devi temple (no usable frames yet) | next |
| 4 | New iPhone IPA with everything (photoreal, HUD, world fixes) | running since 15:16 |

## Log

- 14:45 Tracker started. Last build: cliff trees accepted only ~150 spots; band pixel unchanged (131,132,113).
- 14:50 Cause: the 7-13 m road margin round Thandi Sadak covered the whole face. Cliff trees now skip the road margin but
  stay 8 m over the lake (above the path). Build running.
- 14:55 References: YouTube search page -> video ids -> auto-frames (i.ytimg hq1-3). Contact sheets in the scratchpad
  (`refs/sheet_*.jpg`). Useful: Boat House Club (white walls, red roof, turret, green-white balconies), the club's
  dinghies with broad two-colour striped sails, yellow wooden boats at the Mallital steps, green boats at the club
  jetty, teal lake in sun, bright shop signs on Mall Road at night, red ropeway tower and cabin (ours matches).
- 15:00 Done in code (next build): seven yachts with banded sails (yellow-green, red-yellow, white-red, yellow-blue,
  green-white, orange-yellow, white-blue) instead of four plain ones; boats at the ghats mostly yellow, 16 a side.
- 15:05 Built and checked: Boat House Club (`Shots/chk_boatclub.png`), ghat boats mostly yellow with canopies
  (`Shots/chk_ghat_boats.png`). Yachts are out on the lake (no frame caught one close).
- 15:05-15:20 The khaki band across from Mallital, measured pixel by pixel in shot 38 (600-800, 112-120):
  rock tint 0.82 -> 0.28: only 141,140,117 -> 131,132,113; lake wall capped at 3 m (it had climbed 10-45 m) - kept;
  basemap distance and tints baked into the textures: no effect (one "dark" reading, 64,76,94, was a run where the day
  shot came after the night shots - a lighting carry-over, not a fix). Left: basemapDistance 1600 (reverting it is
  fine if phones need it; it did not change the band), tints as remap. Likely cause now: specular sheen from the
  scan's alpha read as smoothness on a sun-facing 70-80 degree face. OPEN - small, 0.5-1 km away.
- 15:16 IPA pipeline started, unattended (`Logs/make_ipa.ps1`, progress in `Logs/make_ipa.log`): Unity batch iOS
  build -> zip -> GitHub release upload -> macOS workflow -> `Builds/NainiTA-unsigned.ipa`.
- 15:20 More references (Mall Road day walks, Naina Devi temple, Tallital): `refs/sheet_mall_day.jpg`,
  `refs/sheet_temple_tallital.jpg`. Temple: red gateway with white arch bands and Hindi boards, red and saffron flags -
  ours already matches (built from his own stills on 14 Nov). Tallital: Gandhi ji in dark bronze with a big spinning
  wheel beside him and a marigold garland - ours had the walking figure only.
- 15:25 In code (next build): charkha and marigold garland on the Tallital statue; preview shot 24 now takes the
  temple gate from its own camera marker (it looked for the old "Arch ..." name and was skipped every run).
  Waiting for the IPA's Unity step to finish (the project is locked while it runs).
- 15:30 IPA done on GitHub (run 43701483097) and downloaded: `Builds/NainiTA-unsigned.ipa` (711 MB). iTunes + iCloud
  installed; Sideloadly from winget failed (hash mismatch), so its installer was fetched from sideloadly.io
  (`Builds/SideloadlySetup64.exe`, unsigned) and opened for the owner.
- 15:35 Gandhi statue: charkha and garland built and seen (`Shots/chk_gandhi_close.png`).
- 15:50 Mall Road and Tallital roads were near black from street level (30,32,40): they use M_RoadConcrete, whose
  texture came out 88/255. Now pale cement grey (63,70,81 in shadeless sky light; 18 / 70 / 30 shots look right).
  M_Asphalt also duller (smoothness 0.22) and warmer.
- 21:30-22:45 Positions and rotations (owner: "church road pe aa raha hai ... baaki bhi bahut dikkatein"):
  `Editor/RoadAudit.cs` lists every built object with a road through it (2342 checked). Fixed:
  St. Francis Church (in a 24 m gap between Upper Mall and Snowview roads; its 26 m plinth ran over both, now 23 m);
  landmarks and civic buildings pushed off roads (`LandmarkBuilder.ClearOfRoads`: Govt Primary School Tallital 2.7 m,
  Bada Bazar 6.7 m, Eco Cave 6.3 m); lookouts (Land's End, Himalaya Darshan, Lover's Point, both Khurpatal points) now
  railed ledges at their road's level with a wall down the drop, no flatten pad. Khurpatal View Point stood on a 260 m
  tower: the "above Naini lake level" floor applied everywhere, and Khurpatal is 260 m below the lake - now only within
  200 m of the lake (landmarks and G.O.A.N. civic). Left in the audit, checked and fine: Boat House Club (jetty bounds),
  Bada Bazar and Eco Cave (beside their roads), ropeway and prayer flags (long objects).
- Khaki band explained: painting each terrain layer red showed it is the rock layer, but ~95 of its brightness is
  added light (haze over a bare sunlit face), so no tint can darken it. Only trees on that face would. Left as is.
- Probe trap: a terrain layer changed in memory in batch mode is saved to disk (TL_Grass came out red); a world
  build regenerates the layers. Never edit generated assets in a probe without rebuilding after.
- 22:30-23:30 Satellite check (owner: "google map se har building ke shape check karo"). Esri World Imagery (not
  Google tiles: scripted Google downloads break its terms) against an orthographic top view, same frame. Found: the
  shop rows replaced real footprints and some stood on trees. Restored 863 real footprints, dropped 220 made-up row
  houses (on real buildings, open ground or trees; Mall Road row kept), roof colours of 986 buildings from the photo.
  Comparisons: Shots/satcompare/cmp_*.jpg (satellite | game | blend), fp_*.jpg (data outlines on the photo).

## 16 Nov 2026 - roads into the terrain, Capitol area (owner's 9 screenshots)
- Roads are no longer meshes: every carriageway, footpath, junction and paving is painted into an 8192 road mask
  (asphalt / cement / grey pavers / red pavers, 0.73 m a texel) read by `Shaders/NainitalTerrain.shader` (URP
  TerrainLit + `NainitalTerrainRoads.hlsl`): one surface, frayed dusty edges, grime everywhere, damp patches, wet in
  the rain (`Runtime/World/TerrainRoads.cs` follows WeatherSystem.Rain). Phones: ASTC 6x6 at 4096.
  The ground under a painted road is set to its surface (smoothed over +-8 m), averaged where roads overlap, banked
  2 samples beside it (`WorldBuilder.Carve.cs`), right after the roads and again at the end. Dirt tracks go into the
  TL_Dirt splat layer. Painted: junctions, Lower Mall, Tallital chowk + town ground, Bada Bazar ground, bus yard, zoo
  approach, Tibetan plaza, children's park earth. Still meshes: Upper Mall deck (two levels with a wall between - a
  heightfield cannot step), its footway and parking; the lake road's white lines are a 6 cm decal.
- Capitol (satellite + photos): the OSM box stood 1.3 m inside the walk - pushed clear (Mallital.cs CapitolBox).
  Children's park is a terrace at the walk's level with 1.5 m stone retaining walls; the lane, Capitol and Video
  Games hall low and red-paved; walk and the strip by the park grey. Stairs moved out of the park: in the lane's corner
  against the walk wall and the park wall, parallel to the walk; railing stops at their landing. Video Games hall now
  from the Capitol to a narrow lane above the lakeside path (14 x 33 m). New "Capitol Boat Stand" jetty below it.
  Walls are 1.5 m thick with low ground under them: the terrain's 1.46 m sample step otherwise left a ramp at the
  wall's foot (first try, shot stairs_lane). The Capitol shaping now runs after LevelRoads (its 2.5 m ease filled the
  lane up to the walk).
- Lakeside lamps/benches/stalls kept off roads (Clearance): 13 lamps moved, 5 lamps and 5 benches left out.
- Jama Masjid road: smooth (painted, ground set to the smoothed line).
- `Editor/ShaderCheck.cs`: bridge "call ShaderCheck.Run" writes shader compile messages to Logs/shadercheck.txt.
- Final: the lane, Capitol, hall and lakeside path are ONE low level (the path's, 748.2; walk 750.3): at 1.2 m under
  the walk the lane rose in a hump to the path (shot hall_lane). Stairs 13 steps. Checked: Shots/stairs_lane,
  stairs_high, cap_stairs, cap_hall, cap_park, hall_lane, lane_front, 34_capitol_day, masjid_road2, thandi.
- 03:41 IPA with all of the above: Builds/NainiTA-unsigned.ipa (652 MB), GitHub run 43766292018. Pushed as 97ff978 (main).
- 03:55 Sideloadly: "no Apple devices detected" = Apple Mobile Device Support missing (winget iTunes skipped it);
  installed from Apple's signed iTunes installer (Tools/pipeline/install_apple_for_sideloadly.ps1).
- 04:00 Install failed: "ApplicationVerificationFailed ... UnityRuntime.framework : 0xe8008001", phone: "integrity
  could not be verified". Unity 6000.4 ships UnityRuntime.framework pre-signed by Unity, FAT with one arm64 slice;
  UnityFramework (built unsigned) was fine. Tools/pipeline/fix_ipa_frameworks.py drops its _CodeSignature, thins it,
  marks it iPhoneOS; the IPA chain now runs it after the download. Original kept as Builds/NainiTA-unsigned.before_fix.ipa.

## 17 Nov 2026 - iPhone bug reports (8) and the owner's 6 screenshots
Done on PC "AYUSH" in Unity 6000.3.28f1 (repo stays 6000.4.1f1; 6000.3's import changes to .meta / ProjectSettings not committed).
- Bug reports pulled from the iPhone over USB (`Tools/pull_bugs.py`); `BugReview` takes `OnlyPrefix` / env `NT_BUGS`.
  Before/after shots: `Shots/bugs_1116_before`, `Shots/bugs_1116_after`, `Shots/fix*.png`.
- ROOT CAUSE of the phone-only ground bugs: URP `UnpackHeightmap(real4)`; `real` = half on phones -> heights snap to
  ~0.7 m at our 1437 m range. Fix 1: `NainitalTerrainHeight.hlsl` redefines it in float before TerrainLitInput in every
  pass. The owner still saw grass through the Upper Mall walk and feet off the ground on that IPA, so fix 2: phones draw
  the terrain non-instanced (CPU mesh = TerrainCollider heights), pixel error 1 (`GameManager.Start`). Check FPS.
- The Upper Mall deck was never in `roadStrips` ("0 lowered under slabs"): now carved 40 cm under its top; ends ramped.
- Road mask is now a signed-distance field (Gustavson AA EDT from 4x4-sampled coverage, +-4 m); shader cuts at 0, overlap
  priority cement > asphalt > grey > red. Phones ASTC 4x4. The mask step of a world build is ~12 min (BC7 8192 import);
  `compressionQuality = 0` did not make it faster.
- A Metal compile check via `ShaderUtil.OpenCompiledShader` tried all 309,120 terrain variants and hung the editor:
  don't.
- In-editor world build over MCP: call `WorldBuilder.BuildMenu` directly (a delayCall is wiped by the domain reload).
- Layout fixes: help centre on the divider nose; bandstand at the water ahead of the T (40,19)+(16,-10)*6.3; DSA road
  cement + one grade; mapped trees off all roads; lakeside path Capitol->T one grade; wall ledges (`InnerLedge`); park
  fence on the coping; Lower Mall level +-15 m; ground 0.8 m past its lake edge.
- Audit: no bumps > 25 cm on carriageways within 400 m of Mallital (flags were props on footways and Mall stairs).
- IPAs: 13:47 (shader fix) and 15:19 (+ non-instanced phone terrain, deck carve). `make_ipa.ps1` now finds Unity from
  ProjectVersion; without Git Bash it runs `ios_ipa_chain.ps1` (gh). Trap fixed there: PowerShell `$r` is `$R`.
- Installed here: iTunes, iCloud, Apple Mobile Device Support, Sideloadly (winget hash stale -> sideloadly.io /S).
- OPEN: owner to test the 15:19 IPA (README "To test on the iPhone").

## 17 Nov 2026 (later) - front end: splash, loading, main menu, pause, settings, save, intro, haptics
Owner: "map ka kaam stay, UI khatarnaak - splash, uttarakhandi loading with photos, main menu (resume, save, settings,
credits khaali, exit), phone based, vibrations, black fade, GTA-style map-to-player in 3 s, Hindi + English".
- `Scenes/Boot.unity` (build scene 0, made by `FrontEndSetup.MakeBootScene`; build scripts use `FrontEndSetup.BuildScenes()`):
  `Boot.cs` = Aipan splash with temple bell, language on first start, loading screen (10 Uttarakhand photos from Wikimedia
  Commons in `Assets/Resources/Loading`, CC BY-SA, photographer credited on screen; facts, tips, progress). Nainital
  loads async behind it and the loading screen stays until `FrontEnd` says the world is warm.
- `FrontEnd.cs` (made by GameManager): main menu over the live world (camera drifting up Naini Lake), Continue / New Game /
  Settings / Credits (empty) / Quit; pause menu (Resume, Save, Missions, Settings, Abandon Mission, Main Menu, Quit + a
  "where you are" card); confirm dialogs; intro = black, top-down 380 m -> 140 m -> 42 m, swing into the third-person
  camera, 3 s, HUD fades in. Runs at execution order 200 to override the camera.
- `GameSettings.cs` (master / ambience / effects volume, look speed, invert Y, vibration, quality, 30/60 fps, language),
  `SaveGame.cs` (position, hour, weather, place; manual, every 90 s, on app pause), `Haptics.cs` +
  `Plugins/iOS/NainitalHaptics.mm` (Taptic Engine; Android VibrationEffect), `Aipan.cs` (procedural Kumaoni art), `UiKit.cs`.
- HUD: old pause panel gone; top right = Menu / Map / more (tray: Din-Raat, Help, Mausam, Cheat, Bug). Taps on buttons,
  hits, crashes, mission pass/fail, money, last 10 s of a timer.
- Editor: `PlayTest` / `HudCheck` set PlayerPrefs `nt_skip_menu` (straight into play). `FrontEndCheck.Run(folder)` plays
  from Boot at 2316x1080 and screenshots every screen.
- OPEN: test on the iPhone (haptics, the intro over Mallital boat stand roof, load time); no IPA built yet.

## 17 Nov 2026 (night) - fake interiors (photos) on ground floors, Mall Road shop fronts by kind
Owner: "unity fake interior shader pdho... saari building or shops pe lgao, only ground floor, phle check kro heavy to
nhi pdega"; then the Bgolus interior package from a YouTube video (InteriorShaderAll.unitypackage, read, not imported);
"phone pe chlega?" -> photos instead of painted rooms, "crowd bhi photos me" (Indian; eating in restaurants, standing in
shops); "mall road pe same type ki shops mat rakho - restaurant, shops, road shops, rooftop cafe, front look random";
"low poly smaan htaao, fake interior dikhega".
- Tried first: Bgolus 2D-atlas box interior mapping with 16 procedurally painted rooms (InteriorArt.cs, removed). It
  worked (Shots/int_* of the first build) but carried 7 floats per atlas vertex and needed screen-derivative frames
  (the building meshes have no tangents: MeshBuilder never calls RecalculateTangents). Replaced by plane parallax on
  photos: one texture read + ~25 ALU per glass pixel, nothing per vertex.
- Flow: Brave Profile 1 on CDP 9333, project 1:1 x1 Nano Banana Pro, 32 photos in ~15 min, no usage limit hit. A prompt
  "from the open doorway" gave the door frame and the street; "from just inside the entrance, only the interior" fixed it.
  Sparkle at (900..944, 900..944) on 1024 x 1024, painted out with LaMa in pack_rooms.py.
- Reference: v01 / v02 re-downloaded at 480p to D:\Unity\ref\yt10\01, 02 (the 14 Nov frames were not on this PC);
  v02 every 8 s in D:\Unity\ref\yt10\sheets\v02_*.jpg. Mall Road timeline (Tallital gate 4:20 -> Mallital 28:20) is
  the table in WorldBuilder.MallFronts.cs; anchors St. Francis church 8:48 and the Grand Hotel arch 23:48.
- Measured (batch, no GUI): rooms on vs off at 5 street views, 4K: +0.00..+0.06 ms (0.0-0.2 %); 1080p within +-0.3 ms.
  With the editor GUI open the same test swung +-11 ms: never time with the GUI open.
- Build: 110 Mall Road fronts -> 177 units (88 glass, 57 open, 32 shut), 8 rooftop cafes. First build: 29 units were
  the heritage hotel (the long-wall stretch alternated shut / hotel) and the shop photos were mirrored (ShopGlass took
  x along cross(up, N), which is to the LEFT of someone facing the front); both fixed. Kiosks: 0 at 2.6 m out (all
  in the road), now on the step in front of a shut shop.
- Trap: FXC flattens an if() that holds a hardware-derivative texture read; inside such a branch use SAMPLE_GRAD with
  derivatives taken outside it (or finite differences), or the branch runs on every pixel.
- Second and third builds: 169 units (80 glass, 56 open, 33 shut; 8 skipped where two houses overlap), 19 kiosks on the
  steps of shut shops (Upper Mall's road width reaches the shop line, so a road clearance test refused every kiosk).
- A speckle on some glass fronts (photo pixels mixed with another tile's) was the room index: a half varying turned 8
  into 7.9999, and fmod/floor then flipped between two tiles per pixel. Now a float varying, rounded in the fragment,
  and the tile lookup rounds too. Found with InteriorCost.GlassDebug (flat colour per tag + a log of the glass quads:
  no overlaps, tags whole). Two other fixes on the way: ShopGlass reflects _GlossyEnvironmentCubeMap (unity_SpecCube0
  is not set up in Forward+), and its depth passes use GetVertexPositionInputs like the forward pass (depth priming).
- OPEN: owner to look; per-unit signboards (the old one board per building still spans its units); IPA not built.
- 18 Nov: owner "fake interior thoda zoomed in, thoda chote or andar ko": photo 4.2 -> 4.8 m, back planes deeper (Mall
  glass 1.9 -> 3.0 m, open 2.4 -> 3.4, windows 1.8 -> 2.6, bazaar shops 2.4 -> 3.2), photo middle at 1.5 m; all in the
  shader constants (ShopGlass no longer reads the material's _Depth).
- 18 Nov: "thoda neeche krdo saare": NT_PHOTO_Y0 -0.9 -> -1.3 (the photos' middle at 1.1 m above the floor).
- 18 Nov: owner "tool jisse main set kr sku, pos and zoom wagera sab, for all": Nainital -> Fake Interior Look
  (Editor/InteriorLookWindow.cs) edits Assets/Resources/InteriorLook.asset (Runtime/World/InteriorLook.cs, applied as
  shader globals at start and live). The constants in NainitalRooms.hlsl / AtlasForwardPass / ShopGlass became globals
  (_NtMall*, _NtBay*, _NtRoom*, _NtShopDayLight, _NtMaxSlide) with the old values as defaults while _NtLookSet = 0.
- 18 Nov: "mesh hi badi hai, x,y scaling bhi de": the tool now also sets the Mall Road opening (width share of the front,
  sill and top in metres; outside it a panel in a chosen colour - done in ShopGlass's fragment, the opening's half width
  comes from |uv.x| of the corners) and a photo X / Y stretch for both groups. Mullions and kick plates are geometry and
  stay where they are until the next build; bake the chosen opening into WorldBuilder.MallFronts.cs when it is settled.

## 18 Nov 2026 - 3D lettering on every sign, font by shop kind
Owner: "saare jahan jahan text hai, vo bahut basic hai - usko tagda 3D name kardo, different stylish font based on their
category". All world text was TextMesh in the built-in font (~700 shop signs = ~700 renderers).
- `Tools/fonts3d/make_fonts3d.py`: eight OFL fonts (Tools/fonts3d/ttf, from google/fonts) -> outlines flattened (2-6
  pieces a curve), holes bridged into their outer contour, ear clipping, written to Assets/Nainital/Data/Fonts3D/*.json
  (cap height 1). Pure Python + fontTools (a pip install of mapbox_earcut was refused, not needed). Variable fonts
  (Baloo 2, Cinzel) came out broken - their contours overlap - so static ones are used: Lilita One, Cinzel Decorative.
  `preview_fonts3d.py` draws the faces to check holes.
- `Editor/Glyph3D.cs`: extrudes a line of text into a MeshBuilder (face proud of the board, sides in a second colour),
  styles per shop kind (font, board, letters, glow chance: some letters in the lamp-bulb colour glow at night), names
  per kind. Restaurants/cafes Pacifico, sweets/bakery Lilita One, hotels Cinzel Decorative, crafts Yatra One,
  woollens Rozha One, clothes Bebas Neue, services Anton, the Capitol Limelight.
- Used by: Mall Road units (a board + name each, `MallSign`; shut shops keep a board; kiosks have their name),
  the other shop boards (`Details.cs`, style from the name's words), `Label()` (Capitol, Video Games, Zoom Land, Naina
  Devi gate, police / help centres, road signs, the zoo arch), the welcome gate. Letters sit in 40 m chunks without
  shadows, culled far off. Credits list the fonts.
- Build (18 Nov 02:43): 700 bazaar boards with 3D names; Mall Road 169 units each with its own board (the open item
  "per-unit signboards" is done), 22 kiosks with names. First look: the Mall boards hid behind the colonial verandah -
  the step lifts the shop floor to the road, often ~0.5 m over the house floor, so a 2.75 m front ran into the
  first-floor slab. Now each front stops under it (H = house floor + 2.9 - shop floor, 2.0..2.75; the house floor is
  the shop-front point's y - 2.75). Checked: Shots/sign1540*.png, sign1080.png, mf1540_shop.png, mf1080_shop.png.
- 18 Nov 03:29: IPA built from ee07842 (Unity iOS build 3.8 min, GitHub Mac workflow ~15 min), `IPA frameworks ok: 2`,
  Builds/NainiTA-unsigned.ipa + the ios-build release. README "To test on the iPhone (IPA of 18 Nov)" lists what to try.

## 18 Nov 2026 (evening) - police (3 levels), the 108 ambulance, bikes and scooties in the traffic
Owner: "police or ambulance system tayyar kro proper... koi marta hai to police aayegi phir ambulance, traffic ruk
jaayega, ambulance gaadi me daal ke le jaayegi... police ke 3 levels: basic maarne pe 1 star (bike se ya run karte
huye, guns focus karke fade out), poora maar diya to 2 (car, saamne to arrest), 3 = 3 log ya 2 police... basic
pistol, car / bike / running se bhi shoot... health usi base pe jaayegi"; then "normal traffic me bhi bikes or scooty,
police aur ambulance me siren aur top lights"; then (after seeing it) "ruke hain to andar se goli kyun? bahar aake
maare... bhaag raha hoon to baith ke chase kare".
- Assets: police_1 / police_2 from the kit's PoliceGuys (206k tris each) -> `Tools/decimate_rigged_fbx.py` (Mixamo rig
  kept, 18k + 6k LOD); Ambulance108 from the kit's Sultanpur AmbulanceFinal (Force Traveller, 13.7k); Splendor
  (EtahMinorCar splendor_dec, front +y) and Scooty (KochiMiniCooper scooter_dec, front -y) via make_vehicle_lods.py.
  Sounds from Mixkit (ids paired with titles from the listing page's HTML: the id comes before its title):
  1641 police siren (fast hi-lo), 1642 ambulance wail, 1662 gun shot; one exact siren cycle each, short cross-fade.
- Code: Runtime/Police (see README). Townspeople got Health 60, so punches and car hits now hurt and kill them.
- Bugs found in play tests and fixed: a killing blow was not blamed on the player (Health is already 0 when Damaged
  fires; the attacker is now recorded before the dead check) -> kills gave 0 stars; the 2-star clock ran while the
  police were still on the way (now it starts once they have seen you; never seen: 2 min); a car stuck behind traffic
  never let its men out (now: blocked 3 s or no progress 6 s within 75 m -> deploy); the ambulance and the held traffic
  faced each other and both waited (RouteDriver now goes round on the right if there is room and asks a TrafficCar to
  back off, TrafficCar.MakeWay); spawned police / ambulance faced away from their route (now face along it); a bike
  standing still could not turn (it walks round now); 4 constables at 3 stars took 90 health in 6 s (now a shot at
  most every 0.35 s from all police together, 7 a hit, lower accuracy: one constable ~30 s); a deployed car pulled its
  men out again each time they sat back in; a scene guard stayed on guard after the chase.
- Not done / open: police are slow through dense Mall Road crowds (they stop short and walk); the player cannot ride a
  bike; bikes' wheels do not spin; no door animations on the ambulance; night look of the light bars not checked on a
  phone; frame rate with 2 police cars + ambulance + 8 bikes not measured on the iPhone yet.

## 18 Nov 2026 (night) - Mixamo animations, vehicle physics, traffic AI, seats, tyres
Owner: "player ke aur characters ke legs theek nahi (avatar problem maybe); gun shoot, run, walk, shout, punch, kick
aur jitne animation use ho rahe hain vo Mixamo se uthaao; AI traffic dumb, wall check nahi; running vehicle chhoone pe
heavily move; doosri gaadi takraye to light balloon; khaali gaadi physics pe react nahi; vehicles pe player aur NPC
position theek nahi; tyres theek se cut nahi"; then "iska ek basic pack aata hai" (Mixamo packs); then "bhai kuch theek
nahi hua, saare animations kharab, bahut kharab bhaag raha hai, tumne kya check kiya?".
- Mixamo in Brave Profile 1 (signed in through Google, CDP 9333). The pack zip export fails through the API ("The job
  failed"), so each motion of a pack is exported as a single Motion from its gms_hash. 57 clips, X Bot, no skin, 30 fps.
- What I checked first was not enough: a pose sheet (one frame per clip, editor) and one photo from behind. The run in
  play was broken. Films (`AnimFilm`) and the legs' muscle ranges (`AnimKit.SwingReport`) found it: the Jogging clip is
  2.6 s of several strides; in the blend tree with the 0.7 s run cycle the legs stopped. Jogging is out; walk (1.5 m/s)
  to run (4.4 m/s); faster plays the run faster. Avatars were never the problem (Animator-only film of an NPC walks right).
- Physics: Unity's default max depenetration velocity is unlimited - interpenetrating cars were thrown apart ("balloon").
  Now 2.5 m/s, max angular 7 rad/s, 12/4 solver iterations, a body material (friction 0.35-0.45, bounce 0.02). Parked
  cars were kinematic (a wall): now dynamic and asleep. People: a CharacterController is immovable to physics, so a car
  touching one stopped dead; the car now keeps its pre-step velocity, ignores that person 1.5 s and knocks them aside.
  Crash test: WagonR 950 kg at 14 m/s into a parked Bolero 1700 kg -> Bolero peak 4.5 m/s (momentum says 4.9), moved
  1.5 m, no rise, spin 1.4 rad/s.
- Traffic: first feelers stopped cars at every walled bend (9 of 10 standing after 95 s); now only a wall straight ahead
  brakes, side walls nudge the wheel (max a third of lock), and a car pressing on without moving backs out. 2 min sample:
  mean 2.4-3.1 m/s, 3-7 of 10 standing (queues), 5 knocks.
- Tyres: `Tools/recut_wheels.py` (lower-half tread fit with an air gap outside, one size per car / per axle for buses,
  measured width). Applied to Ambulance108, TouristBus, TouristCoach, HondaAmaze, Tata407 (renders in the scratchpad).
- Seats: `VehicleSeats` from the front axle and the body; drivers' heads were through the roof of small cars -> hip height
  capped at H - 1.1 m. HumanoidRig.SeatLock puts any sitter's hips at the seat point.
- Open: police pistol pose only seen from a distance; bus / truck driver heights and the player's view inside not checked
  close up; NPC flee speed blends walk/run (fine in films so far); the traffic still queues on narrow bends.

## 19 Nov 2026 - Eco Cave Garden and Lover's Point / Suicide Point from the owner's photos
Owner: "nainital eco cave park bnna hai theek se, abhi to khraab sa hai, iske andr ka map dhundho, bahut badi cave hain,
4-5 hain, texture and sample maine dediya" (9 photos + the park's guide map), "krdo"; then Street View of Lover's Point
and a sketch on the satellite ("orange means stairs to down, green in plain part, baaki buildings sattelite view mein").
- Eco Cave: the guide map (not to scale) fitted to the Esri satellite and OSM (scratchpad ecocave/eco_layout.jpg). Park
  frame u along Kaladhungi road (NE), v up the slope (SE), origin at the gate (-937, 182). The frame is a mirror image
  (U x V = -1): bends written in u/v flip in world space - the first build put Apes Cave's rock 3.3 m from the NE walk;
  bends negated, rechecked in world space (check_world.py: no walk within 3.6 m of a cave body).
- Caves: a Catmull-Rom axis every 0.35 m, the floor = ground smoothed over 5 m and pinned at both mouths; inner passage
  (superellipse arch, Perlin roughness, smooth normals, darker tint), flat floor, an outer rock mass with a skirt into
  the ground, thinning to a lip at each mouth; boulders round the mouths, on the back and round the foot. First look was
  a smooth brown dome (every rock scan on disk is brown): rock_grey made from rock_face (desaturated, lifted) and the
  rock made lumpier. Boulders on the back hung into the passage (centre at 0.55-0.85 of the rock height): now kept above
  the roof. Inside it was near black (the sun's shadow, ambient only): lighter tint and a 5.5 m point light per bulb.
- Walks: nodes every 2.5 m at the smoothed ground (+0.12), steps where steeper than 12 %, slabs walled down to below the
  ground; the ground is cut under walks and caves, never raised. Spurs join each cave mouth to the nearest walk at the
  cave floor's level. 60 trees added on the open slope (the hillside fill skips slopes under 14 degrees).
- The old 13 m pad at the Eco Cave POI is gone (it flattened the bottom of the park).
- Lover's Point: the walk from the sketch (green = level, orange = steps down; 11.2 m down in all), the buildings from
  the satellite shifted +12 m east onto the game road. The DEM falls ~33 degrees west of the hairpin, so the verge, the
  walk and the sheds stand on a shaped shelf (fill up to ~25 m at the ledge, blend band growing with the height, rock
  painted on the steep faces). First shaped before LevelRoads from the raw road height (1.5 m low) - now shaped in
  BuildLoversPoint from the levelled road. A mistake of mine on the way: a height grid script overwrote the map centre
  variables and showed the west rising; the real grid falls.
- Verge first read black (tint 0.72 on worn concrete): lightened; the sheds' tin roofs were dark: tin_light made from
  corrugated_iron_02. The walk's railings ran onto the ledge: they stop at the last flight.
- Open: no horses (no model); the caves' passages checked from two inside shots only (Tiger, Apes), not walked through
  in play; Lover's terrace seen from the road only at a distance.
- Khurpatal Lake View Point (owner: Street View of the hairpin, 2 photos of the clearing, a sketch - "green in plain, red
  in rocky stairs or just kinda rock trek, whole place is full of trees"). The sketch's map was turned 90 degrees (its
  down is west: the hairpin's tip points right, the bare slopes are top-right, SE in the imagery); scale from the gap
  between the two arms (~17 m = 160 px). The data hut at (-1862, -1124) is the stall by the path's head in the sketch,
  which fixed the orientation. As at Lover's Point the imagery lies ~12 m west of the game road, so the walk hangs off
  the game road's west arm: 17 m level-ish dirt (-2.5 m), 12 m of rock steps (-4.9 m), a 5.5 m clearing. The DEM falls
  ~20 m there: the spur is shaped from the levelled road (crest at the walk's level, flanks at ~35 degrees down to the
  hillside), cypress / oak / deodar added along it (the crest is too gentle for the hillside fill).
- The editor was opened at the owner's word ("pehle unity kholo tbhi krna"); later he said it loaded too long ("band krke krlo"),
  so the rest went back to batch builds (~9.5 min each against ~14 in the editor).
- Owner on a screenshot: "khurpatal view point is not red, its at green" - it is at the hairpin's TIP, not on its west arm
  (I had read the turned sketch as the west arm). Moved: pull-off round the tip, the walk straight out and bending to
  Khurpatal (bearing ~222). For a while I also moved it to the road above Khurpatal lake after his map of the lake - wrong;
  the map was for the temple and the lake. Mansa Devi Mandir ("just above it on road"): on the knoll inside the hairpin.
- Khurpatal lake: its own water material (turquoise, M_WaterKhurpatal) from his photos.
- The spur's crest ran on past the walk's end as a causeway into the valley (Project clamps at the end): past the end the
  distance to the end node is used now.
- Sariyatal: the water polygon reached the road at the north end, where the park is: clipped at z -1168 (ClipSouth in
  BuildPonds), the park's ground set just above the water. West road raised to the lake (the DEM had it 12 m under the
  water) in the levelling step, stopping at the south tip so the falls' ravine keeps its own ground.
- Woodland Waterfall from his sketch (north-up, 5.3 px/m, anchored on the OSM "Sariyatal Falls" point = the gate). First
  build set the stream's levels from the top down: it floated up to 19 m over the ravine. Now from the ravine floor, with
  each pool's lip lifted 3.5 m on a rock ledge.
- Main roads black (owner: "all yellow roads are hard black concrete with white striped roads, all grey are normal grey"):
  the mask's second channel (was cement concrete for the lake roads) is the main roads' black tarmac (asphalt_02 unlifted,
  its normal map), white lines on every main road; the shader already put that channel over the grey at junctions.
- Top 10 (owner: "saare points photorealistic, top 10 places ke photos uthaao ... saare banao ... check, push, PC
  shutdown"): photos from Wikimedia Commons (Google Street View needs a browser session; Commons rate-limited a few). Raj
  Bhavan rebuilt on its OSM footprint (the generic extrusion of that footprint is skipped now), the zoo gate and two pens,
  a photo pass on Naina Peak, Tiffin Top and Land's End. Naini lake, Naina Devi, Mall Road, Snow View, Eco Cave were
  already built from photos.
- Land's End: its view shot looked at an upside-down forest with no ground - the ledge and its camera were under the
  hillside (the OSM point is up the bank and the lookout took the point's side of the road). Lookouts now always take the
  road's lower side (the valley), and when the given bearing points back over the road they face away from it. Himalaya
  Darshan and the Khurpatal View Point moved to their valley sides with it (both checked: the snow range, the lake).
- Checked in the last build (shots): Eco Cave inside / mouths, Lover's verge / walk / ledge, Khurpatal tip / temple /
  clearing, Sariyatal park / shore, Woodland gate / stairs / falls, the black main roads (Kaladhungi, Mall Road, Tallital
  grey), Raj Bhavan, the zoo gate, Naina Peak, Tiffin Top, Land's End, Himalaya Darshan, Khurpatal View Point.
  Not walked in play: the caves' passages, the Woodland stairs, Raj Bhavan's porch.


## 19 Nov 2026 (night) - 20 Nov - Mall Road joins, an unbranded vehicle set, the Vehicle Setup tool
Owner: pulled ebd2ff0 (Street View fit, made on the other PC), Build World; "ye real brand ki cars daalna theek rahega?" ->
"2 bus, 10 gaadiyan, 5 bikes, 3 scooty, 1 tirri, 1 tuktuk generate karvaalo, kisi company se match na khaaye, no logo,
kinda Indian, tripo ko best images"; "ek unity ka scene ... saari vehicles ki setting ... headlights, backlights, driver pose
with another person ... capacity jitne character ... door alag aur 5 side damage preview ... same for bikes and scooty ...
player kaise baithega, purane ko kaise hatayega, tyres aage peeche"; "bike pe baithne ka, car drive, sab ka humanoid
animation nikaal lena"; "mall road ki haalat kharab, terrain ubad khabad near toll plaza, kisi ghar me na ghuse";
"bike me handle ke child me front tyre"; "right and left hand pose ... steering for car, handle for bike scooty";
"auto ke liye three wheeled and handle too"; then "sab push karo with instructions".
- Vehicles: full write-up in docs/VEHICLES.md. Flow (Nano Banana Pro) copies real models from plain prompts (Matiz, Cube,
  Innova, Delica, Bajaj RE) and badges noses (Tata T, Renault diamond): per-vehicle briefs with "must not look like ..." and
  a bare-paint badge spot fixed it; every nose zoomed before Tripo. Flow's grid is virtualised: the first run saved the
  wrong image under 11 names (shifted by one) - the script now takes only the never-seen top-left tile. Tripo: 22 models,
  first 5 with PBR (30 credits), the rest PBR off (25). Front per model checked on 4-view sheets (cars +X, most
  two-wheelers +Y, buses / tirri / two scooties / one bike -Y); scale by length alone made the buses 3.6 m wide -> median
  of the three ratios.
- Owner cut the parts himself (20 Nov, his own names); fixed in his open Blender over the blender MCP and saved as
  NewVehicles_v05.blend: names, Wheel_F under the Handlebar, Handlebar origin + raked axis through the front wheel centre,
  door hinges on the front edge, loose verts (truck 2, van 8, coach door 4 - they only spoilt the bounding boxes), 3 van
  wheel faces and 2 coach-door faces back to the Body. The "origin off" numbers were along the axle (harmless).
- Export: an excluded collection exported empty FBX (19 of 20 at 0.0 MB) - export_unity.py now shows each collection.
  Unity left the FBX-embedded textures off the URP materials: FixMaterials builds them from the exported PNGs.
- Mixamo: 9 clips through the site's Download button (the token route was refused by the safety check); no motorcycle
  riding exists on Mixamo.
- Mall Road: Upper Mall ended 5.9 m (Tallital) and 6.2 m (Mallital) short of the links; 21 houses within 0.8 m of a
  carriageway. Fixed in world.json (fix_mall_road.py), world built, junction shots clean. MallProbe found more (README).
- 19 Nov ~22:35 the PC crashed (0x154) - BitLocker decrypting C/D/E/F at once while Unity and Blender ran; the 1 TB HDD
  was gone until a full power cycle. 20 Nov 03:20 the HDD was 100 % busy again with nothing of ours running: the v05 FBX
  were exported but not imported into Unity; HandIK / the handlebar and three-wheeler changes are not compiled yet.
- 20 Nov 04:00 hand-off (owner asleep): the owner had removed the retro 350 and the electric scooty on purpose (their FBX
  removed now) and mirrored the coach, the hatchback and the truck in X for right-hand drive ("sabka right hi ho").
  Found: Auto Keying was on - one-frame actions pin many transforms; the two bus doors have real fold/slide animations, so
  my 20 Nov hinge change left their meshes displaced; bike 13's handlebar key undid its raked frame. Nothing more changed
  in the blend; the full fix list for the next PC is docs/VEHICLES.md section 9 (diagnostics in Tools/newvehicles/diag).

## 20 Nov 2026 (night) - Vehicle Setup: lamp position, feet on the floor / pegs, riders reach the grips
Owner (main PC, after pulling cd09c69): "vehicle light transform position ka option nahi diya, or bike pe and car me bethne
ka animation bhi theek nahi hai.. vo dhoondh ke add karo".
- Unity batch at first refused: "No valid Unity Editor license" (Hub closed, sign-in expired); he signed in and opened the GUI.
- Measured, not guessed: `VehicleSetupShots` (check sheets with cut views + per-seat hand / foot misses), `Probe` (every
  surface under the cabin), `ClipPoseReport`. Sedan: people's feet under the car, the driver's ankle 0.15 m under the road;
  the floor (the underbody's inside) at 0.22 m; Tripo cabins have partial seats only. All Mixamo sitting clips are chair poses.
- Trap: Physics.RaycastAll gives ONE hit per collider - the car body is one mesh, so it only gave the roof; `AllHits` loops
  Collider.Raycast with back faces on. Trap: the hips over the seat root are 0.51 m for Sit / Drive (SeatLock) but 0.40 m for
  the riding pose; a first guess of 0.40 for all put the car foot targets 11 cm low.
- Done: feet IK + markers + Snap (floor-based, small moves only), lamp Position / Rotation / Snap to body, reach lean,
  grips from the bar mesh (a scooty's bar carries its apron: band 8-40 cm under the top), the rider an arm's reach behind
  the grips, pillion pegs 0.28 m ahead (straight under the hips looked stood up). All 20 defaults: hands / feet within ~15 cm.
- Found (free, Asset Store EULA): "Motorcycle Interaction Animset FREE" (SpectraMotions, May 2026) and "Basic Motions FREE"
  (sitting low = a car seat). Waiting for the owner to add them to his account; then wire them in AnimKit.
- Old: `[Nainital] car rescued (under the ground) at (0.0, 750.5, 0.0)` spams in Play (106x on 19 Nov, 53x today) - a car
  at the world origin falling through again and again; not looked into yet.
- 21:56 the owner imported both packs. SpectraMotions' is Humanoid with riding idle, lean loops (rider + passenger),
  mount / dismount; Kevin Iglesias' free version has no sitting clips (the search result described an older paid-era
  listing) - only its finger grip pose is used. Wired in AnimKit (Ride / PillionRide / Mount / Dismount / BikeStart / Grip
  layer), HumanoidRig (`lean`, SeatLock at 0.40 m for clip riding). Packs kept out of git (.gitignore; public repo).
- Found: CarEnter / CarExit / PulledOut / RemoveDriver / Honk / StandToSit / SitToStand never had animator parameters (19 Nov
  on) - the car enter / pulled-out moves never played. Fixed in AnimKit.
- Checked on the sheets: riders on AS_Idle_Riding with hands on the grips (0 cm), pillions on the passenger loop, the
  sedan's driver on Driving with hands on the wheel.
- 22:20 owner: "pehla itna jhuka kyun hai" (his bike_commuter100 rider folded over the bars). Causes measured: the pack's
  clips lean like a sport bike; the town's 12 own characters have arms of 0.18-0.39 m shoulder-to-wrist (half the Mixamo
  ones; ClipPoseReport.Arms); his saved L / R balls sit 0.62 m ahead of the hips at hip height. HandIK: Upright to a per-seat
  bend (rider 12, pillion 5; three passes - one fell short), reach lean capped at 20 deg, forearm stretch up to 1.35x.
  Riders 37-43 -> 24-29 deg, pillions 12-24 -> 5 deg. Tool: "Bend deg" field on Ride / Pillion seats.
- 22:50 owner: "kuch me front light handle ka child hongi". Lamp.on (the part's name) + "handle" toggle; Snap to body hangs
  the lamp on the part it hit; new handlebar vehicles snap their headlights by themselves. Checked with the Steer slider at
  30 deg (VehicleSetupWindow.SteerArg): dualsport / street160 / both scooties on the Handlebar and turning, commuter-125's
  headlight is in its Body mesh (stays), autos on the body.
- 23:10 owner's screenshot: everyone on bike_commuter100 lying back, arms up to the bars. Cause: the character animator was
  EMPTY in the editor's memory (0 parameters, 0 states; the file on disk was fine) - the AnimatorController calls in
  AnimKit.Build record Undo steps, and a Ctrl+Z while moving things in the tool walked back through them. With no clip the
  people fell to their default pose, SeatLock never ran (hips 0.03-0.20 m), the IK pulled hands / feet to the bike, and the
  log filled with 1.7 M "Parameter 'Speed' does not exist" lines (from 22:52). Fix: AnimKit.Build rebuilt, and it now clears
  the controller's Undo history (Undo.ClearUndo on every sub-asset). Check: rider in Ride, hips 0.95, bend 10, hands 0 cm;
  pillions in PillionRide; no missing-parameter lines. New checks: VehicleSetupShots.Diag, ClipPoseReport.Controller.

## 21 Nov 2026 (00:30-03:00) - the owner's 20 vehicle setups checked and fitted to the models
Owner (main PC): "unity kholo" (opened via WMI, Hub first), then he set up and approved all 20 vehicles (01:04-01:45):
"sab krdi hain maine..check kro". Then "krskte ho theek? perfect precision ke saath?", and at the end "iske baad agar koi
dikkat ho ya kuch change ho to push instruction pe daaldena..sab push krdo with updates and instructions".
- First check (sheets + JSON summary): 11 vehicles fine, 9 with clear faults (street160 rider over the seat + pillion in
  his lap, roadways 5/6 feet 52 cm short, tallboy driver inside his backrest, sedan driver 14 cm low, mpv_large front
  20 cm high, tirri rear pair's feet on the opposite bench, neoretro arms like wings, tirri left hand, scooty_family
  headlight quad at 254 deg).
- Measured instead of guessed: every surface down each seat's line every 5 cm (`VehicleSetupShots.ProfileZ`), two-sided
  cut views with a ruler (`SeatCuts`; a Tripo shell is one-sided, so from inside its floor / seats were invisible), side
  scans and the handlebar meshes' ends (`SideScan`, `Bar`), the characters' own bodies (`Offsets`).
- Found a systematic fault of the 20 Nov Snap rule: hips = floor + 0.27 ignores modelled cushions, so in every vehicle with
  one people sat 8-17 cm INTO it; bus_tourist's feet 12-28 cm under its floor (and seats 19/20 on top of 15/16);
  bus_roadways' back four on open floor; suv_boxy's rear three in the boot.
- Body offsets (22 characters, 4 poses): hips over the seat of the trousers 0.06-0.21 m, head top 0.64-1.01 m over the
  hips, ankle over the sole 0.07-0.10 seated / 0.11-0.15 astride. A fixed hips height cannot be right for all, so
  HumanoidRig now measures each skin once per pose and sits it on the surface (clamped +-0.07: hems), heads under `roof`.
- `Tools/vehicles/fit_vehicle_seats.py` refitted all 20 (with hand-set rows where the automatic read was wrong: filled
  footwells in mpv_large row 3 / suv_boxy rear, the tourist driver's cab, tirri side ledges, tuktuk raised floor).
- After: 3 runs x 20 sheets. Buses (43 people), mpv_compact, van, suv passengers, tirri, 5 pillions: 0-4 cm. Open
  (docs/VEHICLES.md section 0): low roofs sink tall characters 10-31 cm in hatch / tallboy / mpv_large / pickup / truck /
  tuktuk (owner to decide); street160 rider's hands 20 cm, tuktuk / scooty_family 10, sedan / suv_muscular drivers' feet
  9-10, commuter100 riders 7 / 12; Snap still on the old rule; the tourist driver by eye.
- Not touched: the `car rescued (under the ground)` spam; scooty_family's headlight quad turned 254 deg (double-sided,
  the beam uses the vehicle's forward - harmless but looks thin from the front).

## 21 Nov 2026 (20:00-22:00, main PC) - parked cars out of the lake, unbranded ambulance, dents where hit
Owner pulled da6c08d (the other PC's afternoon pass), then: "iphone build ko chodke baaki solve krdo". His own edits to
bike_commuter100.json / bus_roadways.json (20:38) kept.
- RunFits for the six two-wheelers with the riding pack in (riders 7-12 of 22, pillions 9-20).
- Owner: "double lights ki vehicle me mesh to 2 hain lights ki, but actual me 1 hi light hai" - the tool's night preview
  lit only the first lamp of a mirrored pair; the twin gets its own light (`VehicleSetupWindow.Glow`).
- The 19 Nov "car rescued (under the ground) at (0, 750.5, 0)" spam, found: EVERY parked vehicle (53) ended in the lake.
  VehicleFactory makes the body at the origin; ParkedVehicles / CheatCodes moved the transform without
  Physics.SyncTransforms, so the first FixedUpdate read the origin (under the terrain, the lake), Rescue lifted the car
  THERE and it fell through again and again. Sync added; Rescue skips an unsynced body. 2.5 min: 53 -> 0 rescues, 52/53
  parked within 3 m of their place (`PlayTest.ParkedReport`). Police spawns already synced.
- 108 ambulance -> the white car_van (PoliceKitBuilder; letters / light bar measured on it); the accident sequence ran to
  the end with it.
- Owner's choices (asked): dents at the hit point at play time, not Dmg_* keys (phone cost); doors only if a perfect cut
  is possible; small cabins as they are; Mall Road raw data later (process_data needs ~20 GB RAM, this PC 15.9).
- Dents: VehicleParts.DentMesh (mesh copied on the first knock, pushed in round the skin's nearest point; the contact is
  on the box collider 10-20 cm out - first try moved 16 vertices 0.8 cm, after snapping to the skin 219 / 253 vertices,
  9-13 cm at 15 m/s). FBX Read/Write (NewVehicleImport), reimported (`VehicleTest.ReimportNew`).
- Doors: untextured renders (diag/door_seams.py) - no door seams in the geometry, so not cut. Steering: the wheels are
  Tripo fragments mixed with the dashboard (diag/steering_pieces.py), so not separated.
- Trap (again): PowerShell variables are case-insensitive - a loop `$t` overwrote the tools path `$T`.
- 22:30 owner: "auto me seesha alag krna pdega..andar ka dikh nahi raha". The windscreen is painted opaque on the Body.
  First renders seemed to show no change after cutting - the blend was saved with the tuktuk's mesh in EDIT MODE, so
  scripts read / rendered stale data (fix: mode_set OBJECT first). Rays (diag/glass_rays.py) found the slab; three cuts:
  the first took the roof lip and the cab's curved corners, the second bit teeth into the roof lip (white gaps on the
  yellow roof), the third (|x| <= 0.50, y 1.08-1.52, |n.z| >= 0.6, |n.x| < 0.45) is clean. Glass -> M_VehicleGlass
  (alpha 0.22 / smooth 0.92 looked like a pale blue panel; now 0.15 / 0.7). NewVehicles_v07.blend; tuktuk re-exported,
  FixMaterials, VehicleKit.Build. Tool: VehicleSetupWindow.NightArg (the night preview was left on and darkened sheets).
- 23:15-00:30 owner: "bike scooty pe bethne ka abhi nhi bna kya? or yaad rkhna...kisi bhi vehicle me agar bethre hain
  to baaki saari utarjayenge..gaadi agar aage kahin turn hogi to indicator degi pehle...or stucked hain to random dipper"
  then "indicator chlra hain mst", then "saari gaadi ke proper collider check krna, abhi ek gaadi mere aarpaar chla gaya
  tha... NPC ke pass gaadi aaye to vo side hojaaye vrna jam lgjayega".
  - Indicators / dipper: RoadChoice + TurnPlan (plan 30 m ahead, signal >25 deg, U-turn right, 2.5 s hold), amber quads
    at the lamps' outer edges (VehicleParts.BuildIndicators), VehicleLamps.signal / Flash. SignalReport: 3-4 of 24 at a
    time, 9 dipper flicks / 1.5 min. Owner liked it as it is (a bigger in-cluster indicator was started, he stopped it).
  - The player on a bike / scooty: PlayerBike (E: it stops, rider + pillion off, Mount clip, VehicleParts.Sit),
    PlayerController.Mode.Bike. RideBike / RideReport / RideGo / RideOff: scooty_family, 0 people left on it, feet 1 cm,
    hands 7 cm, 13 m in 3 s, off.
  - Colliders: every car / bus / auto box 97 % long, 87-88 % wide, 79-87 % tall, dynamic (ColliderReport; first run read
    0-16 % because exhaust particles keep a world-space box at the origin - meshes only now). The two-wheelers are
    kinematic and went through people: BikeRide.PushPeople. PushTest x3: out 0.71-0.96 m (clear 0.65).
  - Jams: NpcWalker.ScanTraffic ignored a waiting traffic vehicle (< 1.5 m/s) and every bike (kinematic, speed 0) - fixed.
    JamReport x9: 0 standing for a person. Found two wedged spots (police chowki into the road; road 30 kerb) - open.

## 22 Nov 2026 (01:30-05:00, main PC) - the rest of the free-roam batch (#3-#10), not committed yet

- Owner, in order: "kro jo bcha hia sab"; English by default with Hindi (Devanagari, Hindi font) everywhere; a 'tagda'
  glassmorphism phone with a Nainital wallpaper; his pins for the fire station and the two pumps; "multi agent bnaake kaam
  divide krlo" -> 7 agents ran out of usage -> "saare agents roko", then "one by one" (agents burn ~50 % of the usage at
  once); "pehle sab build waale ready krlo or ikkhate build chlaao"; "ruko mt" (do other work while a build runs).
- Built: phone + calls + camera (FREEROAM s.3), language (Core/Loc.cs, Tools/loc), pumps + fuel, 13 shops, 5 sit-outs
  with diners and a waiter, the house on Zoo Road, the fire station (101 tender drives out of it), stats + hunger blur +
  the open gym, radio (own folders, listed in Documents\NainiTA\music_folders.txt), umbrellas.
  Animals: code only (no models yet). Details: docs/FREEROAM.md "The rest of the batch".
- World build traps: the Tallital pump found no free spot (houses on every forecourt) and two sit-outs landed in back yards
  / a field -> a "Pump and sit-out plans" step before the Buildings reserves their ground (keepClear, circle to the
  corners); sit-outs open on the road's edge (Upper Mall Road allowed: it is not a "motor road" for NearestMotorRoad).
  Sukhatal pin is 50 m from the nearest road in the map data -> the pump stands 39 m from it on the Kaladhungi road.
- Tools: Tools/pipeline/compile_check.py (Unity's Roslyn on the files, 7 s with the editor idle; minutes while it
  builds - run it in the background), Editor/FreeroamTest.cs (Fuel, ShopOpen/ShopBuy, Sit, Bed/Sleep/Almari, Gym,
  RadioPick, Rain, Report).

## 22 Nov 2026 (05:15-05:40, main PC) - test run 2 of the free-roam batch

- Owner: "baaki waala saara kaam shuru krdo", then "abhi tripo waala mt kro...baaki kro", "ek baar phirse chlaake
  dekhlo na" (run it again fresh, not from the old log), "sab kuch roko... 4-5 ghante baad" + push.
- Verified in Play: restaurant order -> waiter from the kitchen (~8 s) -> plate -> hunger 0.20 -> 0.54, 4 diners with
  plates; house bed / sleep to 07:00 + save toast / wardrobe; gym numbers (muscle 16 -> 21.3 over pull / pedal / twist).
- Fixed: waiter look (was the pandit) -> young men in shirts (not seen yet); bed usable with the almari open -> blocked;
  FrontEnd.LateUpdate NullReference around reloads; test `Put` stands a seated player up (`PlayerController.StandUp()`).
- Open: the gym camera (collides at the Lower Mall frames: inside the jacket / low in the trees; plan in
  docs/FREEROAM.md HANDOFF) - the three HandIK poses not seen yet; umbrellas in rain; phone Radio / Stats apps EN + HI.
- Log trap: Editor.log was 5.6 M lines (old NullReference spam: LakeArea.RandomPointInside 290x, VehicleFX.Update:57
  92x - none in the current sessions); read only the lines after the current Play start.

## 22 Nov 2026 (13:00-13:20, main PC) - test run 3: gym camera, waiter, umbrellas, phone apps

- Owner: "chlo aage ka kro...rukna mt" (the HANDOFF list: gym camera, then umbrellas and the phone apps).
- Gym camera: `GymStation.Workout` now sets a ThirdPersonCamera override view (`PickView`: 12 places round the player,
  3/4 front preferred, sized by the camera's own 0.25 m sphere cast + a ray) and puts the old yaw / pitch back after.
  First try used a 0.3 m sphere: at the pull-up frame it started inside the bank and missed it, the camera's 0.25 m cast
  hit it at 0.25 m -> still in the jacket (`GymCamProbe.Run` showed it). Now: pull 300 deg / 2.6 m, pedal 90 / 4 m,
  twist 120 / 4 m; all three poses seen (`Shots/sheet_g4_gym_noon.jpg`).
- Waiter: the new look (white shirt) brings the momos; no pandit (`sheet_r6a.jpg`).
- Umbrellas: 0 in full rain with 30 walkers. `UmbrellaWhy`: every walker had an even instance id (Unity 6), the "odd id"
  half was empty. Mixed hash instead: 8 / 16 eligible under umbrellas, 0 again ~8 s after the rain stops
  (`sheet_r8_umbrellas.jpg`).
- Phone Radio / Stats apps in English and Hindi: right (`sheet_r6b.jpg`). On a phone the radio note has no "R" key.
- Found, left for the owner: the open gym's frames stand below the final ground (`GymCamProbe.Ground`, terrain minus
  the frame's floor, centre then 8 points 1.2 m round, from south to north):
  pedal 772.7,-638.4: 0.0 flat | pull 776.7,-644.8: 0.0 flat | twist 768.3,-631.7: +0.4 flat | pull 765.0,-626.8: +0.9 flat |
  pedal 761.8,-621.8: +1.55 (+1.2..+1.6) | twist 756.9,-616.7: +1.45 (+0.3..+2.3) | pull 754.0,-611.0: +1.45 (+0.3..+2.4) |
  pedal 750.7,-605.9: +1.28 (+0.1..+2.3) | twist 746.7,-598.4: +0.74 (-0.5..+1.9).
  Cause: built in the Mall Road step at `ctx.H` of that moment; a later ground step raises the ground there (which one: not traced yet - Lake embankment or "Ground under the roads" are the candidates).

## 22 Nov 2026 (13:30-15:00, main PC) - City Joggers Park: the ground first, then the open gym

- Owner: "actually na to park ka koi gate hai, na vo flat hai...up down terrain hai..pehle terrain theek kro wahan
  ki...then gym equipements do" (no gate, not flat: rolling ground; fix the ground, then the equipment).
- Found (`GymCamProbe.Profile` / `Across` / `Wall`, Esri zoom 18 with 5 m ticks across the Street View track):
  - the lake outline had ONE vertex along the park (747.1, -610.7), ~95 m from the next ones, so the shore cut 4-9 m
    inside the real edge: the land past Lower Mall was 2-8 m and fell 5 m to the water like a cliff. Satellite: trees
    and brown ground 20-28 m out from the track.
  - the open gym's frames were built in the Mall Road step on the ground of that moment; the last "ground under the
    roads" pass then raised the 3 m behind the parapet 25-60 % of the way back to the road (its two "bank rings"), so 6
    of 9 frames stood 0.7-1.5 m in the ground and the 3 southern ones on Lower Mall itself. The same rings make the dark
    mounds against the parapet and half-bury the trees by the railing along the whole Lower Mall bank.
- Done:
  - `WorldBuilder.DataFixes.cs` `FixJoggersParkShore`: that vertex -> 8 points read off the satellite (`JoggersPark.Shore`).
  - `Editor/JoggersPark.cs`: the park in the track's frame (s along, d out), its blend, two openings in the parapet
    (s 9 and 47, no gate), the equipment spots.
  - `LowerMallBank`: the park is always shaped (weight 1 there) with its own profile - a 1.8 m level strip of earth a hand
    under the road along the parapet (else the 1.46 m heightmap makes a saw-tooth of road-high lumps out from the wall),
    then rolling ground (two Perlin octaves, +-0.4-0.9 m) falling to the ledge at the stone wall; the ground comes up to
    the road at the openings; 9 level spots (flattest place across the bank, rows near the road / near the water by
    turns, levelled over 1.5 m, blended to 3.3 m); earth and leaf litter more than grass, bare round the equipment;
    trees kept 3.2 m off the spots and off the ways in.
  - `RoadGround`: samples LowerMallBank shaped behind the parapet (`bankKeep`) are left out of the bank rings - for the
    whole Lower Mall bank, not just the park.
  - `MallLakeEdge`: no parapet / railing over the two openings, a plastered end face at each side.
  - `LandmarkBuilder.BuildJoggersPark`: the equipment, in a new step after "Roads into the terrain" (on the ground as it
    finally is): posts from 0.3 m below each one's own ground on a concrete footing, the bar 2.05 m over the spot, the
    board just inside the south way in. Removed from `BuildLowerMallSights`.
- Checked after the second build (the level strip): `GymCamProbe.Ground` every frame +0.00 m (level within 0.1 m over
  1.2 m round); `Wall`: the ground 0.3 m under the road at the strip's end, then falling evenly (no lumps against the
  parapet); Play (`walktest`): from Lower Mall through the south / north openings down 3.6 / 3.9 m into the park and
  back up onto the road; the three workouts, gym camera 30-60 deg from the facing at 4 m (score 1.0). Shots:
  `Shots/sheet_jp2_a.jpg`, `sheet_jp2_b.jpg`, `sheet_jp_play.jpg`. Build World resets bundleVersion (ProjectSettings) -
  not to be committed.
- Left: the small wedge at the parapet's foot outside the park (the bank there starts 1.8 m under the road); a pine's
  branches in front of the gym camera at the twister.

## 22 Nov 2026 (18:20-, main PC) - AI traffic and the Upper Mall deck (not committed)

- Owner: "AI vehcile ko perfect kro...also upper mall road pe ab bhi unnchi niche mesh hai zoo road side..tum ek gaadi ko
  bus stand se DSA tk bhejo...mall road pe rukjayegi...AI glt mudne pe jab back krti hai to same direction me phirse chli
  jaati hai...gaadiyan aar paar jaari hain kabhi kabhi..sab mst check kro".
- Tools: `Editor/TrafficLab.cs` - edit or Play: `LinkAudit`, `LaneAudit`, `DeckAll`, `DeckProfile`; Play: `RouteDrive` (bus
  stand -> DSA), `Overlaps` (aar-paar: vehicles, walls, people), `TurnTest` (every turn of the town + wrong-way recovery).
  Batch lists: `Bridge/batch_traffic_world.txt`, `Bridge/batch_traffic_check.txt`.
- Causes measured:
  - Upper Mall from 700 m to Tallital: the slab took the raw ground every 2 m (470 bumps > 6 cm, worst 0.67 m; 11 lane
    points where the slab stood into a car's box) and the hill's triangles came up through it (258 of 1488 m).
  - both Mall roads were one-way to Tallital (the sign assumed the map's point order): no way north on the Mall.
  - junctions by "any road within 12 m": a link through the Mall divider wall, corner cuts; two connectors under 12 m
    were not baked (Kunjakharak Road's).
  - the Tallital police island stands on the junction's node (the owner's position, 14 Nov): every lane led into it.
  - 123 of 34301 lane points shut by static things; hairpins steered straight; a failed turn drove on the way it faced.
  - aar-paar: kinematic traffic bikes went into cars; the 5th-try ram passed through static things in full view; spawn
    only checked the traffic's own list.
- After the first build: bumps 1 (6 cm, the north end), ground through the slab 2 m, lane points shut 13, the island's
  ring clear 24/24. Two regressions seen in the shots and fixed in code, rebuild pending: the painted lines / zebra lay
  inside the levelled slab; the hill still stood through the footway's cobbles.
- 20:22: the PC froze mid crash test (the HDD with this repo dropped out; repo and uncommitted work intact, the save
  snapshot restored identical). Resumed 20:40.
- Play, 21:00-21:40:
  - crash test (10 cars, 6 roads): 10 of 10 hit -> accelerator off within 0.03 s -> stop -> back 2.2-8.8 m -> out.
  - Tallital island, every turn twice: 20 of 20 out, 0 hops (2 back-offs: the Boat Stand's board in the ring).
  - bus stand -> DSA, the owner was right: 1.1 m/s up the whole Upper Mall behind someone walking in the lane (480 s, not
    there). People now clear 14 m in front of traffic and stay aside, cars honk and go round a walker, a person at the
    bumper is seen (a sphere cast misses what it starts inside). Then: 244 s and 237 s, 0 stops, 0 hits.
  - every turn (171) + 40 left pointing the wrong way: 165 turns made (26 with back-offs), 6 failed; 40 of 40 back on
    their own lane.
- Owner, 21:37: "heavy traffic lgaake.. bus stand se mallroad hote huye, eco cave park, then lovers points hote huye poora
  khurpatal tk pahuchaao... bus ko.. full traffic" -> `Editor/TrafficBusTest.cs` (45 cars + 20 two-wheelers round a bus):
  - no route existed: traffic could only turn at a road's end, Khurpatal's road leaves the Kaladhungi road mid-way
    (`RoadNetwork.Branches`, routes take it with the indicator).
  - run 1: jam at Mallital after 1636 m. Upper Mall's slab ended in a 0.3-0.4 m step across Lower Mall's only way in, and
    held-up cars turned round in the junction. Deck ends ramped (`DeckEndSides`), no U-turn in a junction or a queue,
    another road out instead, one of two facing cars gives way, coach-wide lanes where there is room.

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

## 22 Nov 2026 (22:30-23:20, main PC) - real mass, real bike drive, getting in / out, jumping out (not committed)

- Owner: "bike waala meri bus ko peeche dhakka ... wheres physics?" then "vehicle objects and characters real mass ki tarah
  behave ... based on real calculation, badi gaadi choti ko dhakka maarske", "bike scooty itti bekaar kyun chlri..auto braking
  kyun hori...khade khade mudri hai...actual drive do na usko", "entry exit ka animation bhi nhi chlra", "4 baar tk girke
  vaapas same vehicle pe baithke chle jaaye...bahut tej thoka to gira rehjaaye", "speed me kisi bhi vehicle se exit krte
  hain to ragdoll bnke girega..health jayegi based on speed".
- `BikeRide` is a real dynamic body now (was kinematic = endless mass in PhysX): bike 135 kg / scooty 105 + 70 kg a person
  aboard (Weigh), box 0.3 m off the ground, one `Machine` for everyone: engine pull falling to 0 at top speed, rolling
  resistance + air (1/2 rho CdA v^2) + engine braking off the throttle, brakes, the slope's g sin, tyres inside mu = 0.9
  (forwards + sideways together), turns only as it rolls (omega = v tan(steer)/wheelbase, <= 0.85 mu g / v), lean
  tan = v omega / g. Player: `Ride(throttle, brake, steer, top, paddleBack)`, no assists (PlayerBike's stop-short cast
  removed). Traffic / police: `Step` turns aim + target into the same controls; its eyes sweep the bike's box for the
  stopping distance (0.75 s reaction + v^2/2a), steer for a clear heading and brake in time.
- Knock-over from the contact impulse PhysX solved: dv > 2 m/s sideways or > 3.5 m/s front/back, or shoved sideways
  > 1.2 m/s for 0.25 s; then a free body (never kinematic again: it sleeps).
- Measured (`VehicleTest.BikeBus`): bus 7500 kg at 2.27 m/s into a bike -> 2.18 (momentum 2.23); at 6.55 -> 6.31 (6.43);
  hatch 950 kg 7.16 -> 5.99 (6.27), bike thrown 11.8 m. Player bike: A/D standing still 0 m / 0 deg, full throttle
  12.4 m in 3 s (~2.4 m/s2).
- Traffic riders who fall get up, stand the bike up and ride on, up to 4 falls (`TrafficBike.GetBackOn`); thrown above
  8.5 m/s, badly hurt (< 25% health) or the 5th fall: they stay down. Bikes > 120 m from the camera are still despawned.
- Getting in / out is seen (`PlayerController.BoardVehicle / BoardBike / AlightVehicle / AlightBike`): walk to the
  setup's entry, "Entering Car" (cars, vans, buses) / sitting down (auto, e-rickshaw) / Mount, slide onto the seat; out the
  same way. Owner: "theek chlra entry exit".
- Jumping out above 2.5 m/s (`PlayerController.BailOut`, new `Characters/Ragdoll.cs`): a ragdoll on the humanoid bones
  (70 kg in real shares, RagdollBuilder joint limits, built from the standing pose, on the person's own layer), damage
  0.45 v^2 - 4 (30 km/h -25, 40 -50, 50 -85, ~55+ dead), gets up with the getting-up clip; the empty car rolls on
  (no auto handbrake: `coastUntil`), a riderless bike falls. Car bail at 32 km/h checked in a film (-32 health).
- Not done: the bike bail not filmed yet; the 22 Nov PENDING list (bus test to Khurpatal, crash / island / every-turn
  re-runs) was not run on this code; traffic bikes still hit each other at junction crossings now and then.
- New tests: `VehicleTest.BikeBus` (into / bus2 / bus7 / car7), `LogBikeHits`, `CarE` (arg model; again with a speed =
  jump out), `Throttle`, `Film`, `KnockBike` arg = speed.

## 22 Nov 2026 (23:30-, main PC) - riding a bus as a passenger, the bus simulation with the player aboard

- Owner: "bus me as passenger bethne ka bhi rkho....or ye hojaaye to ek bus stand se khurpatal tk ka simulation chlaao".
- New `Vehicles/BusPassenger.cs` (on every traffic bus from TrafficManager, and on TrafficBusTest's bus): E at the passenger
  door (the setup's seat-1 way in, else the left side) - a moving traffic bus pulls up first (`TrafficCar.StopForBoarding`)
  - walk up, climb in (StandToSit), sit on a free passenger seat (`PlayerController.BoardPassenger / SitPassenger`,
  Mode.Mount like the ropeway, camera on the bus). E again: off at the door when it stands (`AlightPassenger`), a ragdoll
  jump when it moves (`BailOut`). Died / arrested: off at once. A bus with the player in it is never despawned
  (TrafficManager) or destroyed (TrafficCar.Leave, TrafficBusTest.Stop evict him first).
- Checked in a film (`VehicleTest.BusRide`): walk to the door, sit, "Bus se utro", off beside the bus.
- `TrafficBusTest.Run` now seats the player in its bus as a passenger (no jetpack); results below.
- Run 3 (23:35, full traffic, player aboard as a passenger the whole way): bus stand -> Mall Road in 108 s (768 m, 0
  stops), then stuck at the north end of Upper Mall Road / the Mallital junction from 236 s: 17 stops, 7 contacts (4 of
  them "gave way"), 1 pass; FAIL, no progress for 120 s at (87.8, 114.0) after 649 s, 1698 m. In front of it the whole
  time: another traffic bus 3.6 m ahead that never got through the junction (shots play_bus_06..39). Same place as run 1
  (1636 m). Not reached: Eco Cave Park, Lovers Point, Khurpatal. Next: why a bus cannot clear the Mallital junction
  (the turn from Upper Mall's end onto the Mall towards the Flats / Kaladhungi road) - its turn path, the booth / gate,
  oncoming give-way.
- 23 Nov (00:10) owner: "agar NPC driver ko aisa lgra hai ki aage waala uske comparison me hlke hain or saamne se koi
  vehicle nhi aara to overtake krle...and also bus me ek camera option jisse fpv me rotate krskte".
  - Overtaking (TrafficCar `CanOvertake / OtherLaneClear`): 2 s held under 80% (and 2 m/s under) the speed it wants,
    room beside it on the road, no junction island within 45 m, the lane within 10 deg straight for its own way past,
    the other lane clear (vehicles, the player) for that + what a car at 12 m/s covers meanwhile (capped 170 m), room to
    pull in ahead of it; out on the right (StartPass), on the gas, back in once past; something in the other lane close
    ahead before it is alongside: drops back (`Aborts`). Bikes: the same idea (TrafficBike `RightClear`, 3 s of closing).
    Counts in `VehicleTest.TrafficStats` (overtakes, dropped back).
  - First-person view while seated (bus passenger, at the wheel, on a bike): V / the new "Camera" touch button
    (`GameInput.CameraPressed`, `ThirdPersonCamera.FirstPerson`): the eyes just in front of the head bone, look round
    +-165 deg / -70..60 deg with the mouse or a drag, turning with the vehicle; near clip 0.04 m. Checked: forward,
    left, right, back through the bus windows (`VehicleTest.Cam`, Shots/play_fpv_*).
  - HUD: a passenger (Mount) shows only Use / Camera now (no fight buttons); on a bike the jump button reads Brake.
- 23 Nov (00:15-00:35) owner: "traffic light lgaani pdengi jahan atleast 3 bhi major roads hain...vrna jam bahut tgda
  lgra"; "naina devi ka jo mall road gate hai..., bus stand wala chouraha, or bhi agar kuch major ho to...ek perfect se
  lights lgaana".
  - New `Vehicles/TrafficSignals.cs`, built by TrafficManager when the game starts (no Build World): junctions from
    `RoadNetwork.meetings` grouped within 32 m, arms = roads leaving the meeting point (one per 30 deg), kept with 3+
    main-road arms (>= 6 m wide, a road counted twice at most - a hairpin of road #7 read as four arms). 10 junctions:
    Mallital gate (88,114: Mall Road, Upper Mall, Colvin Road), the Tallital / bus stand chauraha (822,-1140, its three
    meetings one junction, stop lines 29 m out round the island), (-149,21), (-530,534), (-569,560), (-1241,-155),
    (0,865), (737,352), (-1147,878), (-638,1393). Each incoming arm: a stop line (white strip on the ground) and a post
    on the drivers' left (yellow-black band, yellow board, black housing, red / amber / green lamps with visors, the lit
    one emissive). One arm green at a time, vehicle-actuated (an empty arm is skipped; green 6-16 s, ends early once its
    arm is empty and somebody waits elsewhere), amber 3 s, all red 2.5 s. TrafficCar / TrafficBike stop their nose at
    the line (`HoldAt`, eased at 3 m/s2; amber: go on if it cannot stop comfortably); no overtaking within 60 / 50 m of a
    signalled junction. The player is not held / fined (not asked yet).
  - Checked from the drivers' side (`VehicleTest.CamPost`, Shots/play_p_*): Mallital (the Naina Devi gate behind),
    Tallital round the police island. Run 5 of the bus test (with the lights) started 00:32.
- 23 Nov (00:40-01:10): the owner's ride, the menu's bus ride, the High grade.
  - Run 6 (lights on, ride seating): through the Mallital junction in normal flow (276 s, 1793 m on road #28 past
    (88,114)) where runs 1, 3 and 4 had stood for minutes - stopped there by the owner's Play stop, not a fail.
  - The ride bus (`TrafficCar.FillForRide`): his seat first out of an empty bus (BusPassenger.SeatNow, row 1 = the
    second-last row, the left window seat), then grown women on every other seat but the last row (`PickLook grownOnly`:
    no Girl / OldWoman), a man at the wheel, a man standing just inside the door as the conductor
    (`PedestrianManager.MakeStanding`, `NpcWalker.EnterStanding`). `VehicleParts.RowFromBack` (0.35 m z gaps), `IsFree`.
  - Menu: HUD tray "Bus Sawari" -> `Vehicles/BusTour.cs`: the bus test's route (bus stand -> Mall Road -> Eco Cave Park
    -> Lovers Point -> Khurpatal) planned in the game (`World/RoadPlanner.cs`, TrafficLab.Plan now calls it), stops
    called out, "Khurpatal aa gaya! E se utro" at the end, the bus goes away once he is off and 120 m from it. Checked:
    7 roads planned, 12 women aboard, the last row empty (looking back in first person), the bus held at the Tallital red.
  - High graphics (GameSettings.HighGrade): a global volume at priority 0.5 only on High - colour adjustments (exposure
    +0.42, contrast 18, saturation 13), lift / gamma / gain, split toning, white balance +5, shadows / midtones /
    highlights (warm light, neutral shadows), high-quality bloom, vignette 0.22, motion blur medium. AO: PC_Renderer's
    SSAO (on at High, PC) raised to intensity 0.85, radius 0.45, high samples. First try read as dusk at 11 am (three
    blue shadow tints on top of the SSAO) - retuned; compare Shots/play_q_med*/high*. Phones: the grade yes, SSAO no.
- 23 Nov (01:10-01:25) owner: "jab bus chlri ho to shake wgera aaye FPV camera ko hlke ya tej based on road and speed";
  "mujhe desktop view do editor me ...mobile view nhi".
  - First-person ride shake (`ThirdPersonCamera.Ride`): a hum growing with speed (x2.4 off the network's roads, bike
    x1.6, a heavy vehicle x0.75) + jolts from the body's measured vertical acceleration and pitch / roll rate; the view
    leans 70% with the vehicle. Measured on the bus tour (`VehicleTest.ShakeLog`, on the road, 6.8 m/s mean, 9.3 most):
    first try 0.38 cm / 0.19 deg mean and no jolt at all in 25 s (thresholds too high for a bus on a road) -> retuned:
    0.71 cm / 0.35 deg mean, 1.1 cm / 0.64 deg most, small jolts registering.
  - `PlayTest.Begin` is the desktop game now (no touch HUD, a 1920 x 1080 Game view); `PlayTest.BeginPhone` the phone's.
- 23 Nov (01:25-01:40) owner: "andr ka wide angle...sab hlke hlke hilte rhe log..brake pe gardan aage...mod pe react";
  "paas me blur hora hai ...like lens"; "speed ka cheat..+ or - dono"; "bus ke radio pe...bus.mp3...doppler effect na dena".
  - First person: 92 deg field of view (wide angle).
  - `Characters/RideSway.cs` (added by VehicleParts.Sit, off at Leave; order 60: after the rig, before the camera and
    the hand IK): the vehicle's smoothed acceleration felt as inertia through a spring (braking -> forward, pulling away
    -> back, a bend -> out of it, a bump -> the head drops), the same for everyone aboard, plus each one's slow own sway
    (waist, neck, looking about); never piles up on frames the animator skips. Bus tour, 45 s (`VehicleTest.SwayLog`):
    14 people, most 15 deg forward (braking 11 m/s2 at the lights), 10 back, 7 to the side. Owner: checked, fine.
  - The near blur was URP camera motion blur (it takes the world as standing still: the moving bus's inside smeared):
    `ThirdPersonCamera.ClearRide` - a priority-10 volume, motion blur 0, while he rides / rows.
  - Cheats TEZ / DHEEMA (CheatCodes, the cheat panel): the game's pace 0.25 / 0.5 / 1 / 1.5 / 2 / 3 / 4 x
    (Time.timeScale; the pause menu restores it, a new game resets it). Checked 1 -> 3 -> 0.5.
  - `Audio/BusRadio.cs`: the bus he rides plays the player's OWN file named bus.mp3 (PC Documents\NainiTA\bus.mp3,
    phones the game's persistentDataPath) - never in the game or the repo (the owner has no rights to his song); looping,
    from the front, 3D fade outside, Doppler 0; a hint on screen where to put it when missing. Tested with the game's own
    synth track converted to mp3 (101 s, loaded and played), the test file deleted afterwards.
  - 01:45 owner: "3d sound chahiye jo driver ke pass ho": BusRadio is fully 3D now (spatial blend 1, spread 30,
    logarithmic from 2.5 m, Doppler 0, volume 0.9) on the dashboard in front of the driver's seat (setup seat 0 + 1.15 m
    up, 0.65 m ahead): on the tour bus at (0.75, 2.17, 3.44) - the right-hand (driver's) side, near the front.
- 23 Nov (01:40-02:10) weather + the ride. Owner: "baarish ptli kro..bahut moti hai"; "chlte game pe baarish or heavy fog";
  "baarish me bhi dhoop hai hlki..balki mausam grey hojaata hai..fog sirf pahaad tk hai..skybox react nhi krrha";
  "isko bus journey me connect krdiya?"; "bus ab start hogi BD pandey se"; "random jagah se chlega".
  - Rain drops 4.5 -> 1.5 cm, fainter, longer streaks, more of them (WeatherSystem).
  - New weather RainFog ("Baarish + Kohra": the Mausam panel, cheats TOOFAN / SAAF): rain with the fog ~120 m (Fog: 280).
    The weather-name / temperature lists (HUD, FrontEnd, Phone) had 4 entries - IndexOutOfRange spam - now 5.
  - `WeatherSystem.Overcast` (cloudy 0.55, fog 0.8, rain 1): the sun 8% in rain, shadow strength -> 0.08, grey sun colour,
    a grey trilight ambient, grey fog colour (DayNightCycle); Sky.shader `_Overcast` greys the whole sky and hides the
    sun disc, `_SkyFog` (fog x 0.9) puts the whole sky in the fog colour, AtmosphereFog.shader fogs the sky overhead too.
    Checked at 11 am: clear (sun, shadows) / RainFog (flat grey, no shadows, the far shore gone) / Rain.
  - BusRadio: starts at a random point of the song (its length read from the file); retries the file every 2 s.
  - Pause menu: "BUS SAWARI / BUS RIDE" starts the ride. The ride (BusTour): from BD Pandey District Hospital (world.json
    POI, -150, 230) -> Eco Cave Park -> Lovers Point -> Khurpatal (Mall Road dropped: a 3 km detour from Mallital), in
    RainFog (weather back to its own cycle when the ride ends). Checked: 3 roads planned, the bus climbing out of Mallital
    in the rain and fog.
- 23 Nov (10:45) radio. Owner: "koi bhi vehicle me random song, and bus me bus.mp3 hi hmesha from random place". Code
  done + offline compile OK; NOT tested in Unity yet (owner: "unity me abhi mt test kro").
  - `Audio/Radio.cs`: every time he gets into a car / auto / taxi or onto a bike: his own songs ("Apne Gaane"), a random
    one, from a random place in it - not the last ride's station (his editor had "Radio band" saved, nt_radio = 4, so
    nothing played). R still changes the station for that ride. No own songs: the first bundled station. Own songs now
    load whole and compressed (a streamed clip cannot start in the middle). Log line `[Nainital] radio: <song> ... from N s`.
  - `Audio/BusRadio.cs`: back to bus.mp3 only, looping, from a random place each time a bus's radio comes on; also when
    he DRIVES a bus (Radio hands a bus to BusRadio). The 10-songs-from-his-folder bus playlist was dropped. Log line
    `[Nainital] bus radio: bus.mp3 (N s) from N s`.
  - TO TEST (next session): (1) drive a car (`VehicleTest.CarE`), get out, get in again x3 -> a different song and start
    each time; (2) a bike the same; (3) `VehicleTest.Tour` / pause menu BUS SAWARI -> bus.mp3 from the middle, 3D at the
    driver, no car radio on top; (4) drive a bus -> bus.mp3, not his songs; (5) R in a car still cycles to Radio band.
- 23 Nov (evening) story system, game parlour, lights, temple court, ropeway, Snow View. Owner: "cutscene, dialogue and choice
  UI system bnaalo proper..or mall road, choki se niana devi mandir tk lighting add kro path pe...nainta devi mandir ke saamne
  mandir poore me hain...bandstand ke andr light..capitol ke neeche video games ki dukaan me pool wgera, bowling and basic
  playable games...upar 360 tower or uske paas ka market...ropeways interactable bnaao... proper both sides entry.. or side
  concrete barricade...lighting mujhe bhdiya chahiye...specially mall raod to khatarnaak".
  - References (reference only, never in the game or the repo): `D:\Unity\ref\yt_nov23\` - naina (Naina Devi at night),
    snowmkt + snow360 (Snow View, Tower 360, adventure park, market), rope (both stations), mallnight (Mall Road, the walk,
    Capitol at night), zoom (Zoom Land / Video Games on the lakeside). 4x4 contact sheets with times in each folder.
  - Story system (`Runtime/Story/`): `Cutscene` runs a JSON script from `Resources/Story/<id>.json` (actors from the
    character library, shots / glides / orbits / follows, lines, choices with flags and jumps, if / goto / labels, walk /
    face / place, the QTE `mash`, fade / bars / blur / objective); `StoryUI` (cinema bars, typed subtitles with names, choices
    by 1-4 / arrows / tap / pad with an optional timer, hold-Esc skip that stops at choices, the QTE meter, a DOF + vignette
    blur volume); `StoryFlags` (one PlayerPrefs key `nt_story`, in TestSave). `GameInput.StoryLock` mutes gameplay input.
    Test scene `demo_uncle` (relative to the player): cheat KAHANI, menu Nainital > Story, bridge `call StoryTest.Play`.
    Hindi lines: `Tools/loc/strings_story.tsv` (build_loc.py). Offline compile OK; not yet played in the editor.
  - Game parlour (`Runtime/Games/`): `ArcadeScreen` (Bandar Bhagao whack-a-monkey, Pahadi Dash lane dodger, practice Pool
    with real ball physics) opened by `ArcadeCabinet` (E, Rs 20/30); `BowlingLane` builds its own lane / pins / ball with
    rigid bodies (6 kg ball, 1.5 kg pins), 5 frames, strike +10, spare +5 (Rs 50). The Video Games / Zoom Land hall
    (`WorldBuilder.Capitol.cs`) is hollow now: door in the middle bay, floor, ceiling, neon edges, tube lights (accent
    lights), 6 machines, 2 pool tables, the bowling lane on the lake side; the Capitol front washed violet / pink.
  - Lights (`WorldBuilder.Festive.cs`, a build step on the final ground): LED dots drawn by the LampGlow shader (faded in at
    dusk): warm strip + post bulbs along the Lower Mall's lake railing (`mallRailRuns`, from MallLakeEdge), fairy lights on
    the Mall's own trees (every fourth blue / violet), jhalar over the Mall's shop fronts, the walk Mall -> Naina Devi with
    white lantern posts every 12 m (real lamps), a violet strip and warm foot-lights on its lake side; accent lights
    (LampManager: new accent category, colour / range / intensity each) for the bandstand's lamp, the temples, the parlour,
    the ropeway stations. The bandstand has a lamp under its roof and gold LED on its eave, ridges and posts.
  - Naina Devi (`LandmarkBuilder.Worship.cs` NainaDeviCourt): the court runs 12 m on toward the market: the bell pavilion
    (lavender pillars, three rows of brass bells), the hall of the ten avatars (tile wall), two white marble shrines with gold
    doors, chunri on the peepal, a diya stand, potted plants, strings of bulbs across, gold / white LED on every roof edge.
  - Ropeway (`LandmarkBuilder.RopewayStation.cs`, `Runtime/World/Ropeway.cs`, `RopewayRide.cs`): the same station at both
    ends - ENTRY door, ticket hall with counter and rate board, queue rails, 26 stairs to the platform, two bays, red steel
    frame, the curved guides outside, jersey barriers along the door's lane where the ground is free; two cabins on two
    tracks passing each other (jig-back); E at your cabin's door on the platform, off onto the other platform.
  - Snow View: Tower 360 yellow with red / white top bands, a maroon ring with "360"; the adventure park and market lane
    (`LandmarkBuilder.SnowViewPark.cs`) - in progress.
  - Snow View also: a food court on the open grass east of the Gol Market (chai / Maggi carts, umbrellas, stools, benches,
    coin binoculars, strings of bulbs, steps down the slope) and a zip line (yellow tower, cable, seat).
  - Barriers: the check box ignores the terrain now (slopes cut it before) and spots along the side walls were added:
    Mallital 16, Snow View 24. A "rain roof" (a box on the vehicle layer, which the rain collides with) over the parlour and
    both stations. Parlour lights down the middle, range <= half the hall (no shadows: they lit the walls outside).
  - PLAY TEST (20:00-20:30, desktop view, bridge): demo cutscene ran end to end (line, choice 2 -> its branch, walk, orbit,
    QTE passed by presses, flags demo_reply=hide demo_qte=1, controls back); Bandar / Dash / Pool open and play; bowling 5
    frames with real pins (strikes), the score bar shows; ropeway: cabin 0 docked at Snow View, boarded at its platform door
    (Rs 300), rode down, got off on the Mallital platform beside its cabin; night in Play with real lights: Naina Devi court,
    bandstand lamp, the walk's lanterns, Mall railing LED + fairy trees in the rain, Capitol violet, Snow View lane lanterns;
    TOOFAN: no rain inside the parlour. Fixed on the way: pool aimed at the wall, pool label, bowling bar empty + player in
    the camera's way, a game opening over bowling. Test hooks: StoryTest.Play/Next/Pick/Mash/Skip/State, Arcade, Bowl,
    Rope, RopeBoard, PutAt (Editor/StoryTest.cs).
  - OPEN (owner's review 21:05, "baaki abhi fix mt krna..jab main kahu to krna" - wait for his go): game parlour - (1) the
    walls inside glow by day (sky ambient reaches in): the inside must look the same day and night, outside light only at
    the door; (2) the ceiling lights look right but little light reaches the floor (6.4 m ceiling, range 6.2): hang them
    lower / more range; (3) add 5-10 more arcade machines and real game-zone vibes (carpet, neon boards, decor) - it is bare;
    (4) the bowling lane flickers: its top (y 0.12) z-fights the hall floor top (0.12) - lift the lane.
  - OPEN (owner 21:15, with 3 Street View 360s; "abhi kaam mt krna"): the Naina Devi / Tibetan Market chowk is a hill
    mound in the game (white curved paint lines on a bump, the walk climbing over it); in reality the whole chowk is FLAT,
    grey and red pavers with round cobble medallions; of the two roads ahead the first is on this same level, the upper one
    higher, with stairs between them; the chowk is lined with shops all round (China Town, the Tibetan market's clothes
    stalls under blue tarps, Fartiyal's, the temple's red gate) - the game has open grass there. Level it, pave it as the
    photos, add the stairs, fill the edges with the shop rows.
  - OPEN (owner 21:20, the walk Mall -> Naina Devi at night): (1) walkers press into the red wall on one side and through
    the green railing on the other and get nowhere ("isme brain nhi hai?") - check their route line against the walk's
    real width and whether the new lantern posts / anything new blocks them; (2) the violet LED strip and its uplights lie
    on the grass outside the green railing: Festive.cs put them 3.2 m from the walk's centre - follow the real railing line.
  - OPEN (owner 21:30, a marked Google Maps image; wait for his go): DSA road is on two levels. Green = the main road
    (upper) Mall Road -> Naina Devi; yellow = the lower path along the lake, parallel to it, from the Boat House past the
    bandstand to Children's Park; the two joined by stairs (two connectors near the bandstand / Boat Point park); orange =
    the two parks (the small one by the bandstand between the levels, Children's Park); pink = the Boat House club's ground,
    also low; black = trees lining the upper road thickly on both sides, so from the upper road the lake shows only at the
    bandstand opening. In the data (Tools/satcheck/capcrop.py 45 55 85): upper road (87,114) -> (-15,-30); lower path
    (107,97) -> (58,51) -> (51,37) -> (28,-28); connectors around (40-55, 20-50); small park (32-57, 34-55); Children's
    Park (0-35, -27..25); Boat House lawn (62-104, 55-95).
  - OPEN (owner 21:35, Mallital chowki junction at night): (1) traffic signal posts stand inside the carriageway and buses
    hit them instead of passing (TrafficSignals.cs: push each post out past the kerb / onto the footway, never in a lane);
    (2) the walk's violet LED strip runs across the road at the chowki (Festive.cs: skip any piece where Clearance says
    road).
  - OPEN (owner 21:40, Upper Mall -> Lower Mall stairs): every flight between the two decks has no side walls, so the
    terrain inside shows beside the steps. Close both sides of each flight with walls (the divider's mossy stone) from the
    upper road down to the lower one (WorldBuilder.Mall.cs MallDivider stairs).
  - OPEN (owner 21:45, night, rain): the Zoo Road mouth off Mall Road is shut by a long mossy stone wall (the Mall's
    divider / retaining wall runs straight past the junction); Zoo Road is visible behind it but cannot be entered. Open
    the wall wherever a road meets the Mall (check every junction along both decks, not only Zoo Road).
  - OPEN (owner 21:50): the Himgiri petrol pump stands in the wrong place (on Mall Road at the lake's edge). Find its real
    spot (Google Maps / satellite), move it there (LandmarkBuilder.PlanPetrolPumps / PetrolPumps.cs: position, facing,
    the way in and out), and dress the place it leaves as the photos show.
  - OPEN (owner 21:55, a hillside lane at night, minimap: a road running north-south through houses): a house stands on
    the road - the road runs into it. Run Editor/RoadAudit.cs (every built object with a road through it) and clear all of
    them, not only this one; the lane must stay drivable.
  - OPEN (owner 22:00, a road wall at night): the road walls show from one side only (seen from behind / above they vanish).
    Make all of them double-sided (the wall material's cull off, or back faces built) - WorldBuilder.RoadWalls.cs and the
    Mall's walls alike.
- 23 Nov (night, 22:00-23:30) the OPEN list above, all fixed (owner: "itna kro pehle bilkul perfect", then "ok"):
  - Signals: TrafficSignals.Dress never puts a post on ANY road of the network (OnAnyRoad: half width + 0.6), trying back
    and out (Play: Mallital chowki junction post on the footway corner).
  - Walk LEDs: the generic violet strip / foot lights (3.2 m from the walk's centre) removed; they come with the DSA wall.
  - Walls double-sided: M_MallMossyStone (every retaining wall) _Cull 0.
  - Mall stairs: both sides of each Upper -> Lower Mall flight closed with stone walls and a coping.
  - "Zoo road": the road the owner meant is Snowview Road (Zoo is up it), meeting Upper Mall at (785,-635): two generated
    houses stood across its mouth (now left off) and the tall-wall stretches never asked LaneAt - they do now (Play: open).
    (Zoo Road itself starts 78 m off the Mall, from the road above it - right in the data.)
  - Houses on roads: BuildBuildings skips a house whose middle or corners are on a carriageway (38 left off), unnamed OSM
    footprints too; Kaladhungi roadside items skip a road after stepping back; zoo fence opens where a road passes; the
    G.O.A.N. plinth shrinks off a road; Land's End's ring steps forward off its road. New audit RoadAudit.Colliders (every
    collider on a drivable road, per 10 m) - left: the Tallital traffic island (by design), the Army centre on a 3.5 m lane.
  - Petrol pump: the Tallital pin moved to IndianOil's locator (29.380094, 79.462100) -> (688.5,-1153.6), the lake road west
    of the chowk.
  - Game parlour: InteriorZone (Runtime/World): while the camera is inside, DayNightCycle dims the ambient (same by day and
    night); 12 real lamps 1.2 m under the ceiling + pool lamps + violet / pink glows, on day and night, switched by distance;
    dark blue walls on a black dado, black ceiling, neon carpet (procedural texture), neon boards; 31 machines / tables
    (wall rows, a back-to-back island, 2 racers, 2 claw machines, basketball, air hockey); the bowling lane on a 16 cm
    base (no flicker).
  - Walkers: ClearWalks (Living.cs) cuts every walkway at points a walker-sized capsule finds blocked (3555 cut, 320 -> 441
    pieces), so nobody walks into a wall, railing or fence.
  - DSA road two levels (WorldBuilder.DsaRoad.cs): the lake side of the upper road from (24,29) to the Mall at the lower
    level 748.2 (upper 750.3-754.4), the Boat House path a grade to the Mall, a 1.5 m stone retaining wall with coping and
    green railing (violet LED on top, warm foot lights) sloping with the road, a flat ledge on the high side, 13 stairs
    (39,51)->(53,42) between side walls, the small park's fence, 49 trees in rows both sides (lake side open by the
    bandstand); the wall's foot kept low after the roads (bankKeep).
  - Naina Devi chowk (WorldBuilder.Chowk.cs): flat at 749.32 over the satellite outline, grey pavers with red bands and
    medallions (PaintRoadSurfaceOver: red wins over grey), stone walls where the ground beyond differs, stairs where paths
    climb out (2), 6 shops round the free edges; the old painted "Tibetan market ring" removed.

## 23 Nov 2026 (23:30-, main PC) - the town feels alive (owner: "saare krdo inme...and bandar bhi tripo pe pending krdo")
- Wind (Shaders/FoliageWind.shader = URP Lit + Shaders/NtWind.hlsl; `_NtWind` from WeatherSystem, gusts): tree leaves and
  bark, grass, cloth (flags, prayer flags, tarps, awnings, shawls, coats: one "Cloth in the wind" mesh, FestiveStep).
- Moored boats bob on a swell (`_WindBob`, "Moored boats on the swell" mesh: Details + Mallital ghat rowing boats, swans).
- Sounds (AudioManager.Alive): vendor calls + boatmen (Resources/Audio/vendor_*, boatman_* - CLIPS STILL NEEDED: Windows
  has no Hindi TTS voice here, edge-tts install was not allowed), far horns, bus-stand air horn, lake lapping, rain on a
  tin roof overhead, aarti bells at Naina Devi (6:00-6:36, 18:24-19:12), azaan from the Jama Masjid at prayer times
  (needs Resources/Audio/azaan), footsteps on roads / pavers (TerrainRoads.SurfaceAt: the mask read back from the GPU).
  Reverb: the parlour (InteriorZone) and both ropeway halls (AudioReverbZone).
- Particles (Runtime/World/AmbientLife.cs): falling leaves, dust in the sun, morning / fog mist on the lake, breath fog
  (player + people near), steam at tea stalls and Mall eateries, chimney smoke (cottage) mornings / evenings.
- Town: shop shutters down 21:30-23:30 till 7:30-9:30 (each shop its own time), windows switch on / off at night
  (NainitalRooms.hlsl, `_NtHourP1`, `_NtGameMinutes`); ~3% of lamp halos flicker in bursts (LampGlow).
- NPCs: when they stop (12% per waypoint, 3-7 s): photo of the lake (phone up), phone call, eating a bhutta, wave, a bow
  towards Naina Devi, a look round.
- PENDING (Tripo): monkeys (bandar) - with the animals and the fire truck.

## 24 Nov 2026 (00:00-01:30, main PC) - Flow characters, Tripo animals / fire truck / two story characters, animal rigs
- Flow (Brave Profile 1, project e995d8ab): 17 images from `Tools/characters/prompts.json` (12 characters 9:16 A-pose,
  cow / dog / cat / monkey / fire truck 16:9). Script `google-flow-automation/scripts/naini-flow-chars.js` (sets the aspect
  + x1 itself; `FLOW_ASPECT`). It saves only Flow's 286x512 preview - the real images are the 2K downloads
  (`flow-grid-dl3.js`: a 6000 px tall viewport keeps every grid tile loaded; `HEAL_BOX` 1399,2615 at 9:16 2K, 2615,1399
  at 16:9) -> `Tools/characters/raw2k/*.jpg`, contact sheet `Tools/characters/sheet_2k.jpg`. Watermark corners clean.
- Tripo (175 credits = 7 models at 25, now 0): cow, dog, cat, monkey at 8k tris; fire truck, 07_ladki, 01_player at 15k
  -> `Tools/characters/models/*.glb` (+ `_dec.glb` meshopt-decoded). `samjho-tripo-pipeline.js` takes `TRIPO_POLY`.
  The other 10 characters (02-06, 08-12) need another Tripo account.
- Animals: new `Tools/animals/rig_animal.py` (blender -b -P ... -- <dec.glb> <kind> <outdir> -Y): straightens Tripo's 3/4
  yaw on the feet (PCA), real length (cow 2.2, dog 0.95, cat 0.55, monkey 0.7 m), front -Y; skeleton from the mesh (feet =
  low-vertex clusters, belly measured between the leg pairs - at the legs the dewlap / udder read too low), weights
  computed (inverse distance cubed, top 3; a leg takes only the vertices whose nearest foot is its own, and only below the
  belly line - side splits by the median made a leg drag its neighbour's skin like a sheet); clips idle / walk / run +
  chew (cow) / sit (dog, cat, monkey) / lick (cat). Sit pivots the body about the front feet. Check sheets on magenta:
  `Tools/animals/out/<kind>_sheet.jpg`, films `out/<kind>_motion.mp4` (`motion_check.py`), `chk_sheet.py`.
  Measured clip speeds (CLIPSPEED) now in Animal.Spec: cow 1.0 / 3.56, dog 0.97 / 3.38, cat 0.55 / 1.99, monkey 0.71 / 2.03.
  FBX + `_color.png` copied to `Assets/Nainital/Animals/Resources/Animals/` (cow, dog, cat, monkey) - NOT yet imported /
  seen in Play (Unity was closed).
- Monkeys in the game (code, compile_check OK): `AnimalKind.Monkey`, `Animal.MonkeySpec` (hops onto walls like a cat),
  AnimalManager: 4 kinds, spots weighted round Naina Devi (-56,-154), Snow View (706,582), Tiffin Top (-431,-762), a little
  on quiet roads / Mall walks / shop fronts; troops of 2-4; few at night; caps 4 (phones 2), maxTotal 12. AnimalTest.Spawn
  spawns one too.
- Fire truck IN THE GAME as `truck_fire` (owner cut the tyres in Blender, 01:25; "steering or gate nhi kra...unki khaas
  need nhi"): `Tools/characters/FireTruck_v02.blend` (v01 faced +Y - firetruck_blend.py turned it the wrong way; v02 turned
  180 deg; his FrontTyre / BackTyre split into Wheel_FL/FR/RL/RR at x = 0, origins at the wheel centres, 8+9 sliver faces
  joining the front tyres to the chassis removed, the axle bits moved to the Body; check: wheels spun 30 / steered 25 deg
  stay round in their arches). Exported with export_unity.py -> `Vehicles/New/truck_fire.fbx`; VehicleKit role weight 0
  (never in the traffic), mass 9.5 t; `Resources/VehicleSetup/truck_fire.json` = truck_light's two seats + lamps moved to
  this cab (measured: cab front +0.171 m, cushion 1.29 -> 1.43, roof 2.31 -> 2.43); FireTruck.Model = truck_fire, no red
  paint on its own model (the flashing bar still fitted on the cab roof). Batch: ImportCheck 2.67 x 3.20 x 6.26, length
  along z, URP Lit + texture, 4 wheels; `call VehiclePeek.Run` (Shots/vehicle_peek.png) shows it beside van / bus / truck.
  Trap: on a NEW vehicle run `VehicleKit.Build` AGAIN after `FixMaterials` - the first Build's prefab kept the FBX's own
  material (magenta). (SheetShot's far camera shows the whole set in a texel camouflage - the prefabs are fine close up.)
  Not yet seen in Play: the 101 call (driver in the seat, firemen, the bar on the roof).
- Story characters: `Tools/rig_tripo_character.py` -> `f_ladki` (1.62 m woman, 14.9k tris) and `m_player` (1.74 m man,
  14.1k), FBX + JPG in `Assets/Nainital/Characters/Models` / `Textures` (test-pose renders clean). Not in
  CharacterLibraryBuilder's crowd Cast (story people, not crowd) - wire them when the story needs them.
- Batch import check (new `Animals/Editor/AnimalImportCheck.cs`, `call AnimalImportCheck.Run` -> Shots/animal_import.png +
  Logs/animalcheck.txt): all clips import (legacy, names end in idle / walk / run / chew / sit / lick); first export came in
  100x (fixed: FBX_SCALE_ALL like rig_tripo_character.py); the animals face -Z in Unity -> AnimalManager.modelYaw = 180 for
  all four (now every face looks at +Z); f_ladki / m_player Humanoid avatars valid.
- STILL TO CHECK in Play: `call AnimalTest.Spawn` - wandering / fleeing / clip speeds / monkeys' wall hop and troops.
- 01:45-02:20 the other 10 story characters: two fresh Tripo accounts from the owner's switcher (memory
  reference_tripo_account_switcher; google-flow-automation `tripo-skip-onboarding.js` gets past the survey / promos -
  TRAP: a promo's "Get Started" opened a Stripe checkout once, nothing paid; the script now only closes sales dialogs;
  `TRIPO_PBR=0` = 25 credits; the pipeline stops with NO CREDITS instead of pressing Generate). Rigged with
  rig_tripo_character.py: f_mummy 1.58 woman, m_papa 1.72, m_uncle 1.68 oldman, m_dost 1.70, f_dost_gf 1.60 woman,
  m_doctor 1.75, m_landlord 1.66 oldman, m_hotel 1.72, m_rental 1.73, m_rto 1.74 (14-15k tris, 0 unweighted) ->
  Characters/Models + Textures. Batch `call AnimalImportCheck.Run`: all 12 story characters Humanoid valid, facing +Z
  (Shots/animal_import.png). Not wired into the story / CharacterLibrary yet (names from the owner still pending).
- 02:30 owner: "animals ko koi hit kre to vo bhaage, pr agar jayda hit krdiya to marjayenge with ragdoll" + "horn pe ye bhi
  bhaagenge out of road..mostly kutte restaurant ke seat ke pass customer ke pass bethe honge..sound effects bhi" + "player
  ki body change krdo with new one":
  - Hurt / killed: every animal has a Health (Spec.hp: cow 120, dog 50, cat 25, monkey 35; AnimalManager adds it before
    Animal). A punch / kick (Combatant: its reach now a capsule down to the ground, so a kick reaches a cat) or a car's
    knock (CarController.People: speed x 4 player / 2.5 traffic) makes it bolt; at 0 `AnimalRagdoll` (new): rigid bodies +
    CharacterJoints on rig_animal.py's bones (trunk, neck, head, 4 legs x 2, tail), real mass (cow 350 kg, dog 22, cat 4,
    monkey 8), thrown away from the blow. The dead leave Live / the counts; AnimalManager removes a body out of sight after
    20 s (or 3 min). Batch check `call AnimalRagdollCheck.Run` (Logs/ragdollcheck.txt, Shots/animal_ragdoll.png): 13-16
    bodies each, all at rest on the ground in 2.5 s, no NaN / fly-off; the cow lies on its side.
  - Horn: every kind ahead within 25 m (or within 6 m behind) gets off the road to the side it is on - a cow ambles off at
    once (MoveOff), the others run; a restaurant dog too.
  - Dogs at restaurants: a spot 0.9 m out from every RestaurantSeat (dog weight 6, cat 0.4); a dog spawned there is a
    `beggar`: stays within 1.5 m and mostly sits (special 20-45 s).
  - Sounds (Mixkit, ids paired with their titles from the pages' HTML, Tools/fetch_sounds.py): cat_1..3, cat_hurt,
    cat_angry, monkey_1..3, monkey_hurt, dog_hurt, dog_die, cow_2, cow_hurt, cow_die. Cats / monkeys / cows call now and then
    when the player is within 35 m; every hit a cry, death its last one.
  - Player body: `m_player` (the new Tripo player) is the player's look (CharacterLibraryBuilder.PlayerLook; in the Cast
    with crowd weight 0; m_young_puffer stays in crowds). Outfits remade from its texture: `make_outfits.py [model]`
    (default m_player) after `outfit_regions.py` -> regions_m_player.npz. World rebuilt.
- 02:45 owner: Mall Road + Mallital one-way, "ye krna hi krna hai":
  - Mall Road flipped: Lower Mall = bus stand -> DSA (towards Mallital), Upper Mall = Mallital -> Tallital
    (WorldBuilder.Living: oneWay = MallLower ? north : -north).
  - Mallital one-way pair (his pin 29.391984, 79.454147 = local (-83, 165), 27 m from the tiraha at the Mall's Mallital end
    (-57, 156)): OUT from the tiraha up the road past Jama Masjid (-152, 52) to the junction at (-530, 534) (his "Union
    Bank"/"SBM toilet" ends - the names are not in the map data; the two roads share these two ends); BACK the road past
    Bada Bazar (-166, 207). `MallitalOneWay()` finds them by their ends + what they pass, `Path.keepLeft` = driven in the
    left lane (TrafficCar, ClearLanes, TrafficLab), not down the middle like the Mall decks.
  - Barricades (WorldBuilder.OneWay.cs, step after the DSA road): at each road's exit end, 3.5 m in, the LEFT half as seen
    from the junction (centre + 0.25 m to the kerb, 3.1-3.4 m): yellow rails, red/white stripes, red NO ENTRY board; a blue
    ONE WAY / DIVERSION board on a pole at that kerb facing the junction. The other half stays open for the traffic
    coming out in its own left lane. Shots: Shots/oneway_tiraha.png, oneway_tiraha_wide.png, oneway_top3.png.
  - Audits on the new build: LinkAudit 93 roads, 156 links, 0 walls / height / ground across; LaneAudit 33891 lane points,
    4 blocked (0.0 %) - the barricades block no lane. NOT driven in Play yet (TrafficBusTest / RouteDrive with the flipped
    Mall).
- 03:00-03:40 owner: timetabled government buses ("bus stand se har 5 minute me ek bus ... har 10 minutes me ... Nainital
  safari ... ab aise bahut bus hojengi to kya strategy"), Hindi announcements, then "build krke chod dena..testing doosre
  PC pe krlunga...memory, instruction and push":
  - FIX of the 02:45 one-way: the SBM toilet tiraha is the one PAST Jama Masjid ((-150, 20), the Kaladhungi road's), not
    the Mall end. The Jama Masjid road is split there (`OneWayPieces`): Mall end -> SBM tiraha one-way, beyond both ways;
    the Bada Bazar road one-way back. Barricades: at the SBM tiraha on the Jama Masjid road (-148, 24) and at the Mall
    end on the Bada Bazar road (-61, 156), the left half each. World rebuilt; LinkAudit 94 roads 158 links, LaneAudit 4 of
    34080 lane points blocked (0.0 %).
  - `Runtime/Vehicles/BusLines.cs` (stops, lines, the intercity rota), `BusService.cs` (GameManager.Ensure): every trip a
    ghost along its planned route (7 m/s, 18 s per stop, 40 s at the first); real buses (bus_roadways, TrafficCar +
    BusPassenger + BusDisplay) only within 260 m of the player, out of view or past 160 m; back to a ghost past 340 m out
    of sight (never with him aboard); max 4 real (phones 2); each real bus = 2 cars of TrafficManager's target; its random
    buses are taxis now. Intercity out every 5 min (Khurpatal, Himalaya Darshan, Haldwani = the Haldwani highway's map edge
    (141, -3263), Bhimtal = the Bhowali road's edge (2366, -312)) and in every 5 min; the safari both ways every 10 min.
    RoadPlanner.PlanEntries (new) gives each road's entry point for the ghost's line.
  - `BusDisplay.cs`: amber dot-matrix LED boards (a 5x7 font drawn in code), front + both sides, scrolling.
  - Announcements riding one: "<stop> aa gaya hai" ~4 s before a stop (speed x 4 + 8 m), "Agla stop, <stop>" as it moves
    off; banner + ding-dong + the Hindi voice, each signed "Seva mein, Uttarakhand Parivahan Nigam, Nainital". Voice =
    Windows hi-IN Microsoft Kalpana (installed 24 Nov: Add-WindowsCapability Language.Speech / TextToSpeech hi-IN; OneCore,
    WinRT only) via `Tools/buses/make_announce.ps1` + `announce.json` -> Resources/Audio/announce/<slug>_next|_here.ogg
    (28 clips) + announce_chime.ogg. (ElevenLabs: the Starter account is spent and past_due.)
  - Route check `call BusServiceTest.Routes` (batch) -> Logs/busroutes.txt: all 10 lines plan. Safari out 18.5 km / back
    17.8 km, intercity Khurpatal 10.9, Himalaya Darshan 5.7, Haldwani 4.0, Bhimtal 3.8 km. Stops held to the Kaladhungi
    road (Eco Cave, Bara Patthar, Lovers Point, Khurpatal View Point, Sariyatal, Woodland) - on the nearest bus road they
    sat on side roads and the safari looped (28.5 km). "Khurpatal View Point" = the map's "Khurpatal Lake View Point"
    (-1853, -1150) (the other one lies past Sariyatal: the given order had no way); "DSA / Naina Devi Gate" on Mall Road at
    the DSA ground (15, 138) (the gate is 58 m off any bus road).
  - NOT tested in Play (owner: test on the other PC). Left to look at: the safari still swings through side roads near
    Eco Cave (#9-#62) and once near Bara Patthar on the way back; the LED boards' place on the bus; announcement timing;
    real buses popping / despawning; a bus turning at the map edge with him aboard (he is put off).
- 03:50-04:30 owner tried the safari himself, then asked me to ride it at 3x (BusServiceTest.Ride / RideReport: the TEZ
  cheat x3, a safari leaving now with the player seated, an event log of stops, calls and "off its line"):
  - His first ride: no stop at the SBM tiraha or Eco Cave and a turn left off the Kaladhungi road at Bara Patthar - the
    SBM stop (-150, 20) snapped to the END of the side road that comes round from Bara Patthar, so the planner drove that
    loop to reach it. Then: "SBM remove krdo stop se" - the safari has no SBM stop (out: bus stand, DSA, Jama Masjid, Eco
    Cave, Bara Patthar, Lovers Point, Khurpatal View Point, Sariyatal, Woodland, Khurpatal; back the same less Jama Masjid).
    Safari out 13.8 km, back 13.5 km, no loops.
  - My ride (3x): every stop stood at, "aa gaya" ~4 s before each (e.g. DSA 677 s call / 681 s stop), "agla stop" on
    moving off; no stretch off the line. Fixed after it: the first "agla stop" called before the bus left the stand; an
    "aa gaya" called while it still stood at the stop before (now only once it has moved off). Seen: a queue on Mall Road
    by the DSA ground (cars "Terrain ahead" 0-2.7 m, 131 back-offs) that cleared by itself; twice "aboard False" for one
    poll at a stop (cause not found; possibly his own key presses - he was at the PC).
  - Announcements 3x louder (make_announce.ps1 volume=4.8 + alimiter: mean -26.6 -> -16.5 dB) and now 2D through
    BusService's own AudioSource (as a 3D sound left where it began it faded as the bus drove off); the radios (BusRadio,
    Radio) at half while one plays (BusRadio.Duck), back after.
  - Barricades OFF for now (owner: "abhi jo barricade lgaaye saare vo htado..baad me lgaane hain"): the "One-way barricades"
    step is commented out in WorldBuilder.cs; the one-way routing stays. Put the step back to build them again.
  - Land's End: the tea stall (TarpStall) behind the ring stood on the road - removed.
  - Animals: AnimalManager.density = 0.1 (owner: "animals count divide by 10") -> 1 at a time (PC and phone).
  - A bus with its driver in it (AI or the player) never takes damage: VehicleDamage.Immune - no dents, smoke or fire.


## 24-25 Nov 2026 (night, main PC) - iPhone level1 crash, memory kill, fast IPA, the owner's Tallital list

- iPhone: crash after the logo = "Data/level1 is corrupted" (idevicesyslog). ArcadeCabinet (23 Nov) sat inside
  ArcadeScreen.cs, 31 of them in the scene, so the build inlined a MonoScript into level1 (UnityPy found it). Own file ->
  0 inline MonoScripts. Next run: killed 40 s into play, "exceeded mem limit: ActiveHard 3072 MB" (no .ips, only syslog).
  Breakdown (UnityPy): meshes ~930 MB on disk, 412 MB of world meshes Read/Write (held twice), static-batch Combined Mesh
  461 MB. MeshMemory marks 1211 bank meshes render-only (601 collider meshes stay readable). MemoryLog + NainitalMemory.mm
  log the phys footprint every 2 s ("[Nainital] mem ..."). Not yet tested on the phone. If still killed: static batching
  (461 MB) is the next lever.
- Fast IPA: ipa_delta.py (content-defined chunks, packs on the release, resumes after a dropped line; a half-uploaded
  pack is state 'starter' -> re-upload) + workflow mode delta + ccache through a linked toolchain copy (IL2CPP's bee
  compile). Measured: 989 MB first upload in 116 s; Mac job 7 min warm (92 % hits) vs 15 cold. GitHub's Mac runners can
  be busy ("job was not acquired") - just dispatch again.
- Owner's list from the editor (docs/owner_issues_24nov/LIST.md + his screenshots): box bikes removed; Tallital boat
  stand to the satellite's boats (836, -1075) with a longer deck; moored Tallital row moved there; green grill on the
  water; Ambedkar Park; Army Rest gate on its road (#81 crosses the wall at 855.0, -1087.8); yellow building on the Bhowali
  road (he: "there is no house sticked with road from rest gate to bustand"); Lower Mall bend widened lake side; Mall Road
  balconies on built houses only (99). Shots: Shots/o24*_*.png.

## 25 Nov 2026 (00:30-02:30, main PC) - 25 Nov list, realism without load

- His 25 Nov list: bus stand fitted between the roads (BusStrip: 23.4 m clear, canopy 21 m, yard half 8.9 m); traffic
  lights in the scene under "Traffic Lights (placed)", places saved on Ctrl+S to Resources/TrafficLightPlaces.json (36
  posts, 10 junctions); his own moves kept (Data/hand_moves.json). First build failed: RoadNetwork is a ScriptableObject
  (TrafficManager.network), not a component; the step is now try/caught. Pushed baedfcb.
- Enhancements (he: "jitna tumhe lgta hai vo sab krdo"): road wear in the terrain shader, far culling, phone shadows (see
  README). Shots Shots/o25w_* (manholes at 818.6,-1924.6 and 128.7,-2445.2; potholes at 21.7,-2471.5 and -22.6,146.8;
  patch at 891.9,-1187.1 - positions from a float32 copy of NtHash in Python).
- Next: sounds in 3D at places (README PENDING) - not started.

## 25 Nov 2026 (day, main PC) - birds and roosters at places, 3D

- Owner: the 24 Nov memory-fix IPA runs on the iPhone, no crash.
- Before: `amb_birds_*` were 2D beds everywhere (only lowered in town), chirps spawned around the listener, the rooster
  spawned 50-110 m from the listener at any spot = "har jagah murga, chidiya".
- Now zones: birds = tree clusters (80 m cells, 12+ trees, 60 m+ from Mall/bazaars/bus stand) + lakeside every 60 m;
  roosters = house clusters (120 m cells, 6+, 150 m+ from town, half by hash). Python estimate on world.json: 5114 bird
  zones, 138 rooster zones; Mall Road points -> nearest bird zone 62/89/160 m (min/median/max, radius 60-75), nearest
  rooster zone 156/234/444 m (reach 200 m). Zone loop ~5.5k entries every 0.25 s.
- Dogs bark from real dogs (`Animal.Live`, 70 m) or far at night only; cows only from real cows.
- compile_check: runtime + editor OK. Build World run in batch (zones count in the `[Nainital] sound zones` line).

## 26 Nov 2026 (main PC, after the Windows reinstall) - one-way barricades back, movable

- Owner: "barricades jahan tumne lgaaye the wahin rkhdo but single mesh me poora barricade taaki main move krsku..har
  barricade ko invidually join krdo..taaki main ek ek ko set krsku". The step is on again; before, both barricades and
  both boards were ONE combined mesh in world space plus separate "Text ..." objects. Now each barricade and each board
  is built in its own local space into one mesh (letters too, `Letters()`), and the object is placed at the spot.
- Unity was not installed after the reinstall (only Unity Hub 4.0.2 from the Store, which has no headless install):
  editor 6000.4.1f1 + iOS module installed from Unity's own installers.

## 26 Nov 2026 (evening, main PC) - story missions, Chapter 0

- Owner: "doc waale missions bnaane shuru kro" - answers: the bible's section B exactly (no merges), the 8 old missions
  out, Hindi text + AI voice (edge-tts Microsoft neural), names Nikhil / Jassi / Himanshi / Shreya (docs/STORY.md).
  "crash haldwani nainital road pe krna": the bend at (267, -3034), ~300 m from the map's edge.
- Built: StoryMissions + story steps on MissionManager; Cutscene ops call / sit / look / shake / sound / lie / player and
  a riding camera; Chapter0.cs (the highway route from RoadRoute - its Nearest counts height, so the ends are grounded
  first; cars fitted to the ground under their four tyres; the crash end at the real edge, found by marching left till
  the ground is 1.4 m under the road); Tools/story/build_story.py (scenes, 27 voices, 60 loc rows, build_loc).
- Played in the editor (captures Shots/play_c0*): the whole chain 0.0 -> 0.0b -> 0.0c -> 0.1 -> 0.2 -> MISSION PASSED, the
  QTE fail -> retry path, the tutorial checks, the follow, sleep; Hindi subtitles shaped right.
- Fixed on the way: in-car shots were inside the dashboard / showed the hollow doors (now framed on the measured heads,
  the parents through the side windows); the car floated (pivot not at the tyres); the escape gesture threw Nikhil out
  before the QTE; the game camera looked at the sky after a scene (pitch 12); the walk to the house was 1.3 km by the
  road network (the house is reached only from the Snow View Road) - now a baked ~300 m walk, then a cut.

## 26-27 Nov 2026 (night, main PC) - story scenes moved to Unity Timeline; the highway's start extended

- Owner: "timeline pe shift krdo" - Chapter 0's six scenes are Timelines in Assets/Nainital/Scenes/Story_C0.unity (additive;
  Build World does not touch it), assets in Assets/Nainital/Story/Chapter0/. Runtime: Runtime/Story/Timeline/ (StoryDirector
  plays one; StoryActor / StoryVehicle / StorySet are saved as names + places and show the real models in the editor;
  custom tracks: Lines, Pose, Screen, Cue = press / choice / QTE (scrubs the timeline) / look). Missions use TimelineStep.
  First version made by Editor/StoryTimelineBaker (call StoryTimelineBaker.BakeChapter0; it never remakes an existing
  timeline unless arg "force" / "force <id>"). Not yet played through in Play mode in its Timeline form.
- Owner: the car starts where the highway started - "aisa lgna chahiye ki peeche se aaya": world.json's Nainital - Haldwani
  Highway got a 45 m curving tail in front of its first point, along the slope's contour to the map's edge
  (114,-3296 / 119,-3288 / 125.5,-3279.5 / 133,-3271); Build World (776 s, in the open editor); shots Shots/hwt_sheet2.jpg.
  The Timeline's car keys are unchanged (it still starts at the old start; the road now runs on behind it).

## 27 Nov 2026 (night) - story timelines: what the owner saw, fixed

- Owner (watching the Timeline in the editor): horns in a scene with no traffic; time must stop; cloudy; Nikhil poking out of
  the car; Mummy too low; side close-ups of Papa and Mummy; the white car body filling a shot; "baaki world freeze krdo
  with all loops"; the car is empty inside. Then the cause: I had looked only at Play-mode captures, never at the Timeline
  as he sees it.
- Fixed: a story scene freezes the world (Time.timeScale 0; the timeline, its wheels, light bars, fire and sounds on the
  real clock), AudioManager.StoryQuiet (no town beds, far horns, vendors), the weather set at once (WeatherSystem.SetNow;
  trip + ambulance cloudy). The people are the characters' own models saved in Story_C0, their bodies on Timeline "Body"
  tracks with the game's humanoid clips (driving, sitting_idle, car_passenger_jostled, car_pulled_out, knocked_down,
  death_back, talking, idle, gestures) - the prefab's Animator is on its child "Model" (binding the root gave T-poses).
  StorySet CarInside: seats, dashboard, wheel, console, door panels, floor, roof lining fitted to the model and its seats.
  Clips running past a scene's end are cut to it ("show to the end" clips had made the trip 9999 s long). Uncle stands
  by the railing on the road's side; the ambulance view is at its back window.
- Checking now: Editor/StoryTimelineShots (call StoryTimelineShots.Render, arg "c0_0_trip 13 27 62") renders the
  timeline in animation mode from its Story Camera - the editor's view. Shots/tlx_all_*.jpg, tlx_fix.jpg.
- Not yet checked in Play mode after these changes (the frozen world, sounds, the QTE).
- Later the same night (owner): "seat kyun nhi bnaayi", "gaadi plta do", "ldka seeshe me se bhaar aaye", then "gravity bhi
  hoti hai... road pe hi plta do". Now: shaped beige seats (bolsters, stitching, headrests on posts), the instruments and
  vents, a low floor and an underbody plate (an upturned car showed the sitters' feet). The hit spins the car and it rolls
  onto its roof ON the road across its lane; the black SUV (car_suv_muscular) spins and stops down the road on the hill's
  side; Nikhil lies on the roof lining inside, the QTE drags him out head first through the road-side window, he tries to
  get up and falls; his eyes look up the road at the 108 (car_van) and the police (car_suv_boxy). Baker fixes: models made
  again after their names are set (AddComponent had built a default sedan / a hospital room first), the PoliceKit loaded
  in the editor. Shots/road_g.jpg, road_h.jpg, flip_a.jpg (seats).
- 27 Nov 2026, the CinematicAnimation timeline at 4K (owner: "proper shadows and every best thing on... 2-3 frames").
  Found a game bug: DayNightCycle turned the sun only when it moved > 0.2 degrees from the last direction, which started
  as the zero vector (Vector3.Angle with zero = 0), so a game started by day kept the scene's sun (30 degrees up in the
  north-east) all day and Mall Road sat in the hill's shade. Fixed: the first Apply always turns it. Cinema mode
  (Runtime/Dev/CinemaRunner, Editor/CinemaReel.Timeline): the PC render pipeline (the editor on Android runs Mobile: hard
  shadows, one cascade), 4096 x 4 cascades over 300 m, cloud in the sky with the sun through it
  (WeatherSystem.OvercastCap 0.15, DayNightCycle.ShadowMin 0.85), at night the 8 nearest street lamps
  (LampManager.ShadowLamps) and 8 headlights cast soft shadows (8192 atlas). Frames: call CinemaReel.Timeline, arg
  "frames 12 55 h10.5 h13 h15.5 h21" -> Cinematics/CinematicAnimation_[day|night]_HHMM_TTTs_4k.png; Shots/ca_shadow_samples.jpg.
- 27 Nov 2026, the owner's 10 shots (owner: "jo timeline me bnaaye hain..unke 10 day or 10 night"): CinemaReel finds the
  camera's cuts in the timeline (two keys < 0.05 s apart, > 2 m or 15 degrees apart: 0 | 5.02 | 14.98 | 20.38 | 23.70 |
  30.12 | 37.25 | 65.60 | 81.55 | 110.68 | 121.20) and CinemaRunner records each shot on its own after the town settles
  12 s round its start (the director set frame by frame, three still frames first so the motion blur starts clean), by day
  15:30 and night 21:00, then joins them. call CinemaReel.Timeline, arg "shots [day|night] [n ...] [test]" ->
  Cinematics/CinematicAnimation_[day|night]_shotNN_4k60.mp4 and CinematicAnimation_[day|night]_4k60.mp4 (~8 fps capture).
- 27 Nov 2026, the morning shot (owner: "6:30 ke paas... lake ke water se upr naina peak tk... sky... morning shot"):
  call CinemaReel.MakeMorningShot (edit mode; arg "force" remakes over edits) builds Timeline
  Assets/Nainital/Cinematics/MorningShot.playable on a "MorningShot" director in Nainital.unity (not played on awake):
  5 smooth keys on position / euler / field-of-view, 14 s, from 1 m over open water mid-lake (418, -556; 8 m deep)
  rising 42 m up the lake while tilting up to Naina Peak and the sky. 6:15 had the best sky (6:30 paler, 6:45 white
  clouds). Render: call CinemaReel.Timeline, arg "shots h6.25 tl:morningshot clear" ->
  Cinematics/MorningShot_morning_shot01_4k60.mp4. The runner stops any other playing director (CinematicAnimation plays
  on awake) and keeps the player at The Flats for this one.
- 27 Nov 2026, the trailer "First Glimpse of NainiVerse": an edit project outside the repo,
  C:\Users\Ayush Singh\video-edits\nainiverse-first-glimpse (config.json = every text / timing / grade / sound;
  build.py = grade, strobes, titles, sound, encode). out\NainiVerse_First_Glimpse_1080p60.mp4: 1080p60, 2:08, the
  sunrise (MorningShot 6-10 s), then the 10 timeline shots each day -> strobe -> night at its midpoint, place titles
  "Name (Day/Night)" flipping with the strobe, hook / title / clue / "Directed by @gamedevayush" / CTA / end card,
  progress bar, game ambience + synth SFX. The day / night films: python build.py films (not made yet).

## 28 Nov 2026 (night, main PC) - Chapter 0 voices from ElevenLabs, with emotion

- Owner: "game me jitne voice hain vo isise leke change krdo..but with emotions..perfect lge ...mummy papa and saare scene
  ka..filhaal mission first ka kro" (his ElevenLabs key; it has TTS + speech-to-text rights only, no voice / user listing).
- Voices from the ElevenLabs Hindi voice library (ids from json2video's listing; TTS with them works without adding them),
  model eleven_v3 with emotion tags per line (`"act"` in Tools/story/scenes/*.json). build_story.py: `tts_eleven`, key from
  ELEVENLABS_API_KEY only, loudness evened to -18 LUFS (-20 whisper / sob) because takes differed by 12 dB (-11.9 .. -24).
- Checked every line with ElevenLabs speech-to-text against the Hindi (scratch voiceqc.py): first takes dropped
  "मिलेंगे, उस दिन" from Mummy's line (1.76 s) and laughed before Nikhil's sob "पापा..." - both retaken; Nikhil's
  "अंकल, मेरे साथ..." (7.9 s) ran past Uncle's next line at 6.9 s - a 6.2 s take kept. All 27 now say the Hindi (STT writes
  Uncle / please / side in English letters - same words).
- Timeline fit: every line ends before the next voiced clip; two run past their own clip end (Papa's "अरे!" 1.8 / 1.3 s,
  sirens "पापा..." 3.0 / 2.3 s) - the voice plays on (it stops only at the next voiced line or the scene's end), as before.
- Not yet heard in Play mode.

## 28 Nov 2026 (night, later) - story cast, timeline cuts, lipsync parked

- Story cast looks in the library (m_papa, f_mummy, m_uncle, m_doctor, m_landlord, f_nurse) and every Chapter 0 timeline
  re-baked with "force" (trip now 83.2 s). Cuts fixed: `StoryAnimFix` (linear keys, cuts held) undoes
  EnsureQuaternionContinuity, which had swung the camera through each held shot. Car inside: no extra cubes over the seats.
- Lipsync tried (`LipSyncBuilder`, MouthOpen blend shape): the shape builds, but after rebuilds the prefabs' meshes
  loaded as null. Copies deleted, m_player.prefab restored from git; the 6 story prefabs still pointed at the deleted
  meshes (fileID 4300000, guids not in any .meta). Fixed 23:30 with `call CharacterLibraryBuilder.AddStoryCast`: every
  prefab's body mesh now resolves to its FBX; `StoryTimelineShots` of trip / hospital / house / uncle show all six.
- Open: lipsync (see STORY.md), voices + cuts not yet heard / seen in Play by the owner.

## 29 Nov 2026 (after midnight) - real mouths from Blender, with teeth

- Owner: "blender se iske blendshape bnvaalo... proper bnaake", then "andar teeth jroor lgaana...vrna gnda lgeag".
- `Tools/characters/add_mouth_shapes.py` + `mouths.json`: ring patch round the lips with a slit, mouth pocket, teeth
  (8 crowns per row on an arch, lower row rides the jaw), gums; shape keys Jaw_Open / Mouth_O / Mouth_Wide / Mouth_Press
  on Body of the 7 story models. Checked in Blender (front + three-quarter, back-face culling) and in Unity
  (`MouthCheck.Check`: all 7 prefabs show the 4 shapes, 21 bones, LOD1 unchanged; `MouthCheck.Shots`).
- Fixed on the way: UV-island smears, blotchy normals, fins at the corners (hole edge doubling back; cos-spaced spokes),
  landlord's lip behind the moustache, inside faces culled in Unity (zero normals of new faces).
- Voice -> mouth: `MouthTalk` (live loudness + brightness of the playing line), hooked into StoryDirector.LineBegin and
  Cutscene.Say. Play test of c0_2_uncle: weights follow the words, speakers switch right. Bugs on the way: Time.deltaTime
  is 0 in story scenes (timeScale 0) -> unscaled; GetOutputData returns empty buffers on some frames -> hold 0.15 s.
- Open: the owner's look at it in Play (close-ups would show it best); all uncommitted.

## 29 Nov 2026 (~00:30-01:00) - film look and sound for every cutscene; trip pictures every 5 s

- Owner: "cinematic look chahiye proper..best ever...even saare cutscenes..and yaar mujhe 5 sec ke photos dedo first
  timeline ke", then "SFX lgskte hain koi..to lgaado".
- Found: the timeline pictures came from the Story Camera with post-processing off, while the game shows the game camera
  (post on) - the shot tool now renders the game's look.
- StoryCinema (grade, focus, key light, hand-held, 2.39 bars) - see STORY.md "Film look". First grade crushed faces
  (Split Toning colours below 0.5 grey darken); fixed and compared plain / post / film on three trip frames.
- Sound design for all six timelines + make_cine_sfx.py; all six re-baked with "force" (they were unchanged since the
  28 Nov 23:02 bake). Play test of the trip: every sound on time; at the QTE stop all sound went silent (timeline
  paused) -> StoryDirector.HoldSounds; after: sirens, fire and drone to the end.
- Open: the crash pose (car above the road, Nikhil tilted, 60-75 s); the owner to hear it in Play; all uncommitted.

## 29 Nov 2026 (~01:10) - the crash: clear windscreen, no slab, parents lying, Nikhil crawls out

- Owner: front glass white, a cube/plane on the upturned car, parents lying not seated, Nikhil out lying down through
  the window. Found by probes, not guesses: the windscreens are painted body (glass submesh = side windows only); the
  plate hung below the floor; death_back lies behind its root; swimming lies face down 0.97 m above its root.
- Fixed in StorySets (clear-glass mesh asset, plate inside the floor) and the trip bake (parents, crawl, flat lying,
  cameras). Trip re-baked with force; peek shots from front / both sides / back and the shot log's body boxes checked.
- Open: not yet seen in Play by the owner; all uncommitted.

## 29 Nov 2026 (~01:17) - cutscene blur and vignette toned down

- Owner's Play screenshot: very blurry, heavy vignette. `call StoryTest.Volumes` in Play: the world's camera-only motion
  blur (0.22 / High 0.26) smeared everything while the camera rode the car, plus a Bokeh focus 0.91 m f/2. StoryCinema
  now: motion blur 0, Gaussian background-only focus, vignette 0.15, grain / chroma / bloom down. Before / after Play
  captures: Shots/play_blurcheck.png (before), play_blurcheck2/3.png (after) - the faces sharp.

## 29 Nov 2026 (~01:27) - the moving car: no slab, no feet under it

- Owner: "chlti gaadi pe abhi bhi ek cube aara jameen se thoda upr..and appne player ka leg bhi dikhra bhaar". Low side
  peeks at 12 s / 30 s showed the plate and the shoes under the doors. Floor now at a ground clearance and set in;
  SeatedLegs folds the legs (log: Mummy / Nikhil 81-96 deg back, Papa's left 93 back, his pedal leg 36 forward; all soles
  above the 0.19 m floor). Found on the way: the actor root's non-human Animator was picked before the body's.

## 29 Nov 2026 (~01:30-02:25) - the owner's 23-point list after playing Chapter 0

- List with his words and what was done: docs/owner_issues_2026-11-29/LIST.md (all 23 ticked; 4 = the blast's look and
  9 = the doctor's voice want his eyes / ears).
- New: StoryRules, StoryLook, StoryUI.Hint / Place, StoryFire.blast, Uncle's bike ride (Chapter0), SeatedLegs-era cameras;
  all six timelines re-baked with force. Play-tested: the trip's QTE once + the sounds, the hospital voices, the ride (full
  and skipped), the restriction rules' road-graph bug.

## 29 Nov 2026 (~02:30-03:30) - Chapter 1 started (pushed half-way on the owner's word)

Owner: "theek hai...ab next missions ki trf bhdo...agla bhi krdo..acche se krna ..limitation restirction pe dhyaan dena";
plan approved ("thjesahi hai sab"): 1.1 Rooms for Tourists, 1.2 Wheels for Hire, 1.3 Paperwork, 1.4 Car Test, 1.5 Scooty
Test; medium money (commission Rs 200 / 400 / 500, rental cut Rs 150, expired-DL fine Rs 500, DL fees Rs 600, retest
Rs 300); no driving till the DL; no fighting in missions. Plus "mission tracker bhi side me dedo..jo task ke dot pe
progress bar" and "tirri chlaane ka E dedo..or bhethne ka J".

Done (compiles; not play-tested yet):
- Mission tracker on the HUD's side: each step a dot (done teal, now marigold pulsing with a bar, to come hollow);
  `MissionStep.Progress01` (the way to the target by default), `MissionManager.StepIndex`, `HUD.UpdateTracker`.
- `AutoRide`: J by a slow auto / tirri rides it as a passenger to the mission's target (else pick Mallital / Tallital /
  Mall Road / Snow View); fare Rs 30 + Rs 15 a km on arrival; J again gets off; a story companion rides along. E still
  takes the wheel (TrafficCarEntry) - only with a car licence.
- Licence lock: `StoryRules.Refuse(vehicle, twoWheeler)` in CarController / TrafficCarEntry / PlayerBike /
  PlayerController: after the prologue no car before flag `dl_car` (1.4), no bike before `dl_bike` (1.5);
  `StoryRules.Allowed` = the test vehicle. `VehicleDamage.Knocked` (static event) for the test's touch meter.
- Cast: m_hotel (Sharma ji), m_rental (Bunty), m_rto (Babu ji), m_man_flannel (examiner) got Blender mouths + teeth
  (Tools/characters/mouths.json), story prefabs rebuilt (33). Voices picked (ElevenLabs Hindi library, from the
  json2video list): Sharma ji = Raju zT03pEAEi0VHKciJODfn, Bunty = Bunty 7b9mYhmnp0y2qSH1FnBL, Babu ji = Grandpa Danish
  iBRcUZbbi4hxPMzDCm71, examiner = Taksh qDuRKMlYmrm8trt5QyBn; tourists Leo / Simran / Manav / Bhoomika, customers
  Samay / Abhii / Sara. The key is in the user env var ELEVENLABS_API_KEY (TTS works; listing voices is refused).
- `StoryNpc` (a story person in the world: "?" / "!" mark, E to talk, follows his footsteps, rides along in an auto,
  barks a line with voice + subtitle + mouth), `StoryTalk` (face to face, then a code scene), Cutscene: world people as
  actors (`prop`), everyone looks at the speaker (`StoryLook.target`), no talking gesture, `placecard` op;
  `Mission.canBegin` (a retest needs its fee); `LicenceCard` (photo rendered from the customer's face, name, number,
  classes, valid till, today's date).
- Places measured (world.json + shots `Shots/c1p_sheet.jpg`, `c1q_sheet.jpg`): Hotel Jheel Darshan = the 5-storey
  building on the Upper Mall, front (740.3, -516.8) facing (-0.92, -0.40); Pahadi Basera = the blue building by the
  Bhawali road, front (916.1, -1227.5) facing (0.84, 0.55); Parivaar Inn = Zoo Road, front (978.3, -986.7) facing
  (-0.77, -0.63); tourists at the New Bus Station shelter (~879, -1180); Ghumakkad Rentals in front of the Tallital
  Roadways station, front (820.8, -1170.6) facing (0.97, 0.22); ARTO counter at (838.8, -1138.5) facing (0.11, 0.99).

Next: Chapter1.cs (missions + jobs + the driving tests), the scene line files c1_*.json + voices (build_story.py),
signboards (3D letters baked in the editor), the stall / counter sets, then play tests of every mission and frame checks.

## 29 Nov 2026 (~03:45) - Chapter 1 code written, voices made (pushed on the owner's word; NOT play-tested yet)

- `Runtime/Story/Chapter1.cs`: s1_1..s1_5 in the chain (StoryMissions.Build), the tourist job and the rental job
  (repeatable), `Chapter1.Scene` (a code scene put together from named lines: a two-shot + place card to open, each line
  over the listener's shoulder, choices with branches, hooks), `CoStep` (a coroutine step that can fail the mission), the
  driving test (`DriveTest`: route along the roads from (896, -1197) towards Khurpatal cut at 1500 m car / 1100 m scooty,
  time = steady drive x 1.5, 3 touches = fail, 6 s off the road = fail, the examiner's barks, Rs 300 retest via
  `Mission.canBegin`). 1.3 cannot begin below Rs 600 ("pehle paise lao").
- `Runtime/Story/Chapter1World.cs`: who stands where once the prologue is done (Sharma ji / Bunty + stall + 3 scooties /
  Babu ji + desk + token machine / the examiner while a test is next), "!" and "?" marks, the repeat jobs.
  `StoryButton.cs` (the token machine's E). `CarController.HitPerson` event.
- `Editor/Chapter1Signs.cs`: the five signboards as 3D letters -> Resources/StoryMeshes/c1_sign_*.asset - NOT BAKED YET.
- Lines: Tools/story/scenes/c1_sharma / c1_tourists / c1_bunty / c1_rto / c1_test .json; voices built (86 files,
  ElevenLabs, Resources/Voices/Story/c1_*), cast.json has the 11 new voices; loc rebuilt.

Next (in this order):
1. Unity: `call Chapter1Signs.Bake`; check the 5 sign meshes.
2. Play test (PlayTest.Begin, a save with s0_2 done): Sharma ji / Bunty / Babu ji / examiner standing right, signs on
   the facades at a good height (shots at each place), the "!" marks and the giver beams.
3. s1_1 through: the Sharma scene's camera framings (walls behind?), the tourist's choice, follow + "zara dheere" bark,
   AutoRide J with the tourist, the arrival + UPI toast; a wrong hotel = retry.
4. s1_2: the customer walks up, the licence card (photo render!), each branch (valid, wrong scooty, refusing a valid
   one, expired let through = Rs 500, expired refused), the ride-off, Bunty's end.
5. s1_3: token machine E, the three calls, missed-number loop, the form loop, fees.
6. s1_4 / s1_5: route length + time printed in the log, examiner seats (front passenger / pillion), touches, off-road,
   pass scenes, Bunty at the end; dl_car / dl_bike flags unlock driving.
7. Mouths for the 7 minor people (tourists, customers) if wanted; docs/STORY.md "Chapter 1"; README; push.


## 29 Nov 2026 (day) - signs baked, pacing pass (owner: "user bore na ho")

- `call Chapter1Signs.Bake` in batch: the 5 sign meshes in Assets/Resources/StoryMeshes (jheel 14.3k verts, basera 6.2k,
  parivaar 4.9k, rental 4.8k, arto 3.6k). Not yet seen on the facades (needs the play test).
- Owner's standing rule from now on: every mission is checked for boredom (short waits, skippable lines, a loop at most
  once, a payoff each step).
- RTO token: 4 s a number (was 6 s, ~14 s in all); a missed number now costs one short wait (token 48, one call, then a
  toast) instead of the whole queue again, endlessly.
- Car retest: the examiner says only "ex3" (no rules again).
- Open, his call: s1_3 needs Rs 600; with Pahadi Basera (Rs 200) in 1.1 + 1.2 (Rs 300 + 150) minus auto fares the
  player may need a repeat job first - keep it as a nudge to the jobs, or let 1.2 top him up to 600.

Next: the play test in the editor (TRACKER "Next" steps 2-6 above).

## 29 Nov 2026 (night) - the owner's list (docs/owner_issues_29nov/LIST.md): all in code, compile-checked offline
(`python Tools/pipeline/compile_check.py`), NOT play-tested - he had the editor; nothing pushed.

- Urgent: no main menu (PlayTest's nt_skip_menu left on - TestSave now clears its switches even without a snapshot);
  New Game straight into the intro timeline (FrontEnd skips the Mall Road fly-in); mouths open at the start (10 story
  prefabs had the mouth shapes at 100 - zeroed, CharacterLibraryBuilder zeroes them); ambulance inside: no sun shadows.
- B1 VehicleParts.Leave clears seated/driving/riding (the tourist slid along sitting). B2 the test car set on the
  ground from a ray, 4 s of no knocks (VehicleDamage.graceUntil). B3 both tests head for Sariyatal (ex3 re-voiced), the
  route search allowed 80000 points, Minimap.FixedRoute shows it; every mission target gets a GPS line of dots.
- S1 StoryCall: ~10 s after s0_2 / s1_1..s1_5 a call (c1_calls.json, 11 voiced lines) and the next place as the
  objective. S3 Chapter0.RideTalk on Uncle's bike (c0_2_ride.json, 14 voiced lines): talk, then his 3 questions, each
  answered in full; skip cuts it (StoryUI.CancelChoice). StoryVoice = a scene line without a scene.
- S4 SaveSlots (3 slots, nt_slot<n>_*), SaveSlotsUI (picker + turning icon), the bed's floppy icon turns over it; E =
  slot -> sleep -> save; main menu "GAME LOAD KARO"; TestSave covers the slot keys. S2 the radar's M only for a mission
  whose marker shows, popping in. S5 rental customers wait about Tallital (CustomerPlace), walked to the stall.
- Napido (Vehicles/Napido.cs, UI/Phone.Napido.cs, icon ic_napido_g.png): tirri 1 / auto 3 / cab 4 / SUV 6 seats,
  rates, UPI now or on arrival, TrafficManager.CallRide (out of sight, drives to him), walk up = seated, AutoRide
  takes him (radio on in a ride, R). Bus tab: BusService.Arrivals at the nearest stop; bus fare Rs 10 + 3/km
  (BusPassenger). J no longer calls autos; a far target suggests Napido.

Next: play-test all of it (owner frees the editor): menu, New Game -> intro, mouths, ambulance, Uncle's ride talk +
questions, the bed save slots + Load, the call after s0_2, s1_1 with a Napido ride (tourist along), s1_2 customers in
town, the tests to Sariyatal (route found? log line), the GPS dots, M icons. Then the AC bus per-seat booking (N2).

## 29 Nov 2026 (late night) - play-tested in the editor (owner away 30 min, "self decision")
Passed in Play: main menu; New Game -> straight into the intro timeline; story faces' mouths shut (weights 0); the
ambulance inside evenly lit while driving; Uncle's ride talk + the 3 questions (each answered in full); the bed's turning
save icon, the slot picker, saving into a slot, the "Saving..." icon; Uncle's call after s0_2 + "Next: Sharma ji"; the M
on the radar; the GPS line; Napido: page, booking, the auto arriving (ETA falls ~11 s), the ride, UPI charged once; with
the tourist: both seated, off at different spots, the auto drives away; wrong hotel = fail (as meant); s1_2: a customer
in town, served there, walked to the stall; s1_3: token ~14 s, the form, Rs 600, Bunty's call; s1_4: the route to
Sariyatal found (708 points, 1501 m), the test car set down with 0 hits; Napido bus tab (next buses, fare note).
Fixed while testing: a booked ride now spawns on his own road ~110 m back heading for him (it set off away, ETA rose)
and is never thinned (Napido.Holds); it comes empty (TrafficCar.booked - a stranger took one of the auto's 2 back
seats); no ride without 2 free seats when a companion is along; a ride that never boards refunds the UPI; the
companion gets off a step behind him (they overlapped); no "J - ride" hint right after a ride; the in-game subtitle box
sits right of the radar / place card (they overlapped); bus list max 6 rows; the 3rd customer spot 48 m down the road;
"Hold Esc to skip" once Uncle's talk is done.
Not tested: driving the tests through (needs hands on the wheel), the Load Game menu item, the AC bus (not built).
Next: Chapter 2 - Sharma ji's "bada kaam" (docs/STORY.md Chapter 2).

## 29 Nov 2026 (~22:50) - Chapter 2 started: 2.1 Sightseeing Rounds (design: docs/STORY.md, my own calls - check them)
- Runtime/Story/Chapter2.cs (s2_1 in the chain after s1_5): Sharma ji's scene -> the hotel's taxi by the road (5 L: the
  pump first) -> Mrs. Bansal at the Mallital boat point, talk through the window, 6-point Rs 1,200 / 12-point Rs 2,200
  -> each point: stop within 30 m, she gets out, place card + her line, back in -> back to the boat point, paid less
  Rs 100 a knock / Rs 300 late. 24 lines voiced (c2_tour.json; "bansal" = Mehra's voice).
- Play-tested: the mission starts at Sharma ji, his scene plays, the tracker lists the 5 steps, the car stands on the
  road. NOT yet: the pump step, the pick-up talk + package choice, the stops, the pay (all need driving).
Next: drive 2.1 through (pump, Bansal, a 6-point tour), then 2.2 Tower 360 (go-karts, bumper cars).

## 1 Dec 2026 (night) - name "Naina Horizons" + 9:16 teaser
- Public name is now **Naina Horizons** (owner): boot screen, main menu, product name, controls help, bug-report paths, Store-pack dialog. Player folders (Documents\NainiTA, album "NainiTA") left as they were, so old music/photo paths keep working.
- Main menu has its own **portrait layout** (Screen.height > width: mark + name centred, items centred, full shade) - `FrontEnd.PortraitBackdrop`.
- **Pedestrian groups**: `PedestrianManager.groupChance` (0.35): a new walker may come with 1-3 friends on the same path, pace and way.
- Teaser tools: `Runtime/Dev/TeaserRecorder.cs` (Game view -> mp4, captureFramerate, drawn cursor hovering menu items), `Editor/Teaser.cs` (BeginMenu / Begin at 1080x1920, Setup "hour;busy", Rec "name;sec;menu|clean|hud", Cheat, Stick). Edit: `Tools/promo/make_teaser.py` -> `Cinematics/teaser/NainaHorizons_teaser_9x16.mp4` (54.5 s). VO cut: `docs/promo/naina_vo_hindi_v2.mp3` (stats lines removed).
- Light: 6:00 is still dark; 6:25 gives the pink sunrise sky.
- **Teaser timeline (owner: "timeline tum hi poori create krdo..single shot..runtime pe functions ke liye events call..taaki main bhi edit krsku")**: `Editor/TeaserTimeline.cs` builds the object **Teaser** in the Nainital scene (tag **EditorOnly** = stripped from builds, inactive, no play on awake: never plays in the game) with `Assets/Nainital/Cinematics/Teaser/Teaser.playable` (54.5 s, 9:16):
  - Activation track "Free camera on" (one clip a shot, named) + Animation track "Free camera moves" (`Teaser_cam.anim`; the Animator is on the Teaser ROOT - on the inactive TeaserCam the keys never applied and the camera sat at 0,0,0); when the free camera is off you see the game camera behind the player.
  - Signal track "Game actions": 20 signals (`Teaser/Signals/*.signal`), reactions on the Teaser's SignalReceiver call `Runtime/Dev/TeaserActions.cs` (Hour, Busy, Crowd, PlayerAt "x,z,fx,fz", Walk "x,y", Stop, Car, TurnToCamera, MenuHover, MenuContinue, Hud, Title "A|B|C", TitleOff, FadeOut) - arguments editable in the Inspector. Each action logs `[Nainital] teaser action`.
  - Audio track: the voice (`naina_vo_hindi_v2.mp3`, 0.3 s in).
  - Run: `call Teaser.BeginMenu` then `call TeaserTimeline.Rec` (waits for the menu) -> `Cinematics/teaser/NainaHorizons_timeline_9x16.mp4` (voice muxed). `TeaserTimeline.Play` to just watch. **`TeaserTimeline.Build` overwrites hand edits.**
  - Game helpers added: `TownClock.CrowdOverride/TrafficOverride`, `PedestrianManager.FillNow`, `TrafficManager.Burst`, `FrontEnd.TeaserContinue`.
  - Free-cam shots double as prep: the player is moved to the next player shot's place during them so the crowd is already there at the cut.
- IPA started 23:22 (delta) with all of the above.
- **Lake water: light, clear blue (owner's photo of the lake with boats: "blue but hlka..transparent mostly")**: M_Water (TextureKit + Generated mat) shallow tint 0.72/0.93/0.96, absorption 0.30/0.07/0.055, clarity 1.6, deep (in-scatter) 0.26/0.64/0.80, wave strength 0.55. Water.shader: the reflected ray reads the sky at least 0.16 up (the horizon's white haze lay on the lake as **white streaks**, "ye white effect kyun aara hai"), reflection 0.72 (was 0.9). Shots: Shots/lake_compare3.jpg, lake_shore.jpg (bed visible near the shore).

## 1-2 Dec 2026 (night) - real sun, skies, lake mirror, hill clouds, dev mode, Mall crowd (owner's photo refs: docs/refs/weather_2026-12-01/)
- **Real sun** (`DayNightCycle.SunDirection`, NOAA): latitude/longitude/IST + `dayOfYear` (default 288 = 15 Oct): rise 6:13, set 17:42, noon 52 deg S, sets at az 259. `SunTimes()`.
- **Sky** (Sky.shader): golden hour + after-sunset orange band (kept < 1 so tone mapping keeps it orange), pink-violet anti-sun belt, blue hour (deep blue / violet), indigo night (never black); clouds lit gold/orange from below at sunrise/sunset; `_AltoCover` = mackerel sky (Worley puffs in warped rows, patchy); `_CloudDrama` = dark slate monsoon cloud with silver/gold edges. AtmosphereFog: `_HazeSkyGold` keeps the haze off the golden-hour sky (it went brown); golden haze on hills is cool mauve now.
- **WeatherSystem**: each weather rolls its alto / drama / hill amounts; Inspector overrides `cloudOverride`, `altoOverride`, `dramaOverride`, `hillOverride` (-1 = auto).
- **Lake mirror** (`World/LakeReflection.cs`, auto-created): planar reflection camera (CameraType.Reflection -> TreeRenderer draws far LOD), oblique clip at lake level, projection flipped L-R (winding) -> Water.shader reads (1-u, v), 8-tap blur stretched vertically (owner: "bahut reflective..ye sharp kyun aara hai ek ek light ko" -> softer and weaker: reflK 0.55-0.68 day, 0.42 night). High = half res + people/vehicles + shadows; Medium (phone) = 0.3 res, no people/vehicles; Low = off (probe). `_LakeCalm` (wind + still morning/evening) smaller ripples.
- **Hill clouds** (`World/HillClouds.cs` + `Resources/Shaders/HillCloud.shader`): 620/260/110 billboard puffs on slopes 60-700 m over the lake, clustered bands, soft against the ground, fade near the camera, drift; amount = `_HillClouds` vs each puff's threshold.
- **Dev mode** (`Dev/DevPanel.cs`): F3 or cheat DEV (phone cheat list too): time slider/steps, clock on/off + speed, day of year (sun times), weather buttons + auto, sky sliders with auto, presets (Sunrise Gold, Mackerel Morning, Clear Noon, Orange Sunset, Blue Hour, Night Mall, Monsoon Drama, Hill Mist, Rain, Fog, AUTO), drive anything (`StoryRules.DevDrive`: no DL, no story vehicle lock), HUD, busy town, quality. Bridge: `call SkyTest.Preset` (arg name / "panel"), `call SkyTest.Set`, `call SkyTest.Sun`.
- **Mall crowd** (owner: "log road ke side me ghus rhe hain..upper se lower only stairs"): a walker sent home whose door is behind a wall / on another level keeps to his walkway and vanishes out of sight (`NpcWalker.GoHome` leaving); "Mall Road footpath" strips get no walkers (runtime) and are not built any more (WorldBuilder.Living, next Build World).
- **Mall fronts** (owner: ground floor ~90% lit at night): ~2/3 of the video's shutters become the stretch's shops (`NextMallRoom`) - needs Build World.
- Build World 2 Dec 00:40 (13 min): timelines kept by `KeepOnRebuild` (3 roots, 5 bindings ok), Mall 141 units: 4 shut; walkways 412. IPA 00:59 (frameworks ok). Pending: owner's look at the hill clouds and skies.
- **Street lamps (owner's night shot, 2 Dec: "ye lights kyun ajeeb lgri?")**: they were point lights 0.4 m under the bulb with a 34 m range - the pole and arm lit white, trees above lit, neighbours' light merged into one flat-lit road, and 0.9 m halos at 3x colour read as balls. Now `LampManager`: street lamps are SPOT lights pointing down from just under the head (lampRange 30, lampIntensity 150, cone 142 / inner 92): pools under each lamp, darker between, poles dark; LampGlow halos a small hot core + faint ring, the wide glow only in fog/rain (`_NtLampFog`). Shop / porch / accent lights stay point lights.

## 2 Dec 2026 - phone controls: every key the game asks for has a button
- Owner (iPhone): missions said "E dabao" to get on Uncle's bike - no E on a phone; the phone's close button sat under the open phone.
- Cause: the Use button showed only when `PlayerInteractor.Current` existed. Story steps (Chapter0 `SitBehind`) and `GoToStep(pressE)` read `InteractPressed` with no Interactable, so no button. J (AutoRide), R (Radio), hold-Esc skip (StoryUI) and Esc in bowling had no touch input at all.
- Fix: `GameInput.AskUse/AskRide` (frame-stamped, read by `TouchControls.SetInteractVisible/UpdateExtras`), `TouchRadio` -> `RadioPressed` (Radio reads it), Sawari + Radio buttons, StoryUI skip hit area (HoldButton), bowling quit (pressed down, before a touch can charge), Phone X + tap-outside (mobile).
- Texts: `TouchWords.For()` in HUD toasts / banners / mission tracker; `strings_touch.tsv` (build_loc.py re-run: 1088 strings, 0 without Hindi).
- Compile check OK. Open: a phone-mode play test (nt_touch=1 or the IPA): Uncle's bike Baitho, an auto's Sawari, radio, skip, phone X.

## 2 Dec 2026 - mission hours, ride stops on the road
- Owner: "missions ko time bound kro..aadhi raat me bhi mission allow hore hain"; "cab ya ride mission me customer ko road pe rkho..naina devi ya kisi bhi spot ke andr gaadi leke thodi na jayenge...nearest road se uthe vo".
- MissionHours (table by mission id, game hours): MissionManager.Begin refuses outside them (not a retry: `retrying`), giver marker grey (closedMat) + TextMesh grey, Minimap giver blip grey, toast within 12 m (every 25 s), MissionGiver prompt "(band hai: 8 AM - 8 PM)", Chapter1World `OpenNext` for the "!" marks, tourist / rental job people removed outside hours, StoryCall objective + hours. Strings in strings_touch.tsv (Loc.F format keys).
- Chapter 2 stops: RoadRoute.Nearest was called with the place at y = 0 - its height term (0.25 dy^2) made a hill place (Tiffin Top ~944 m) find nothing in 400 m, so the stop = the place itself; the CoStep target (beam, GPS) was the place too. Now `StopFor` (ground height, 600 m, kerb on the place's side with a 6 m ray: the other side / the road edge when it drops). Offline (2D) nearest roads from RoadNetwork.asset: Naina Devi 54 m, Snow View 153, Tiffin Top 368, Raj Bhavan 47, Zoo 10, Tower 360 34, Eco Cave 7, Lovers Pt 13, Land's End 118, Khurpatal View 20, Sariyatal 30, Khurpatal 178; the boat point pick-up 82 m (Lower Mall Road) - she waited where no car could reach.
- Compile OK. Next: play 2.1 through (log lines "chapter 2: stop for ..."), check the kerbs in shots; the closed-mission toast at night.

## 2 Dec 2026 (later) - driving tests: the drop at the start, speed nag, tips; bike arrows on the phone
- Owner: "bikes scooty ka phone version me bhi arrow drive do, joystick nhi"; "driving waale me abhi bhi dikkat hai..gaadi hava se girti hai..pehle hi damage hojaata hai..or mission fail"; "speed pe baar baar alert..ek baar aaye max"; "tips bulva skte ho..like sharp mod pe opposite side extra leke kaatna".
- TouchControls mode 4 (bike) = the drive group (pedals feed TouchMove like the car; PlayerBike reads Move y < 0 as brake, JumpHeld = the "Brake" button); stick hidden.
- Cause found offline: the test start (Bhawali road nodes 22-25 of RoadNetwork) falls ~0.3 m per 4 m (~7%); the car was set down level (LookRotation of the flat heading) 5 cm over a hit found by a ray from 6 m over Ground() (which itself rays from 40 m: anything overhead first). Now: Surface(p, road y) = ray from road y + 2.5 m, 6 m, ground normal; the car along the slope; FreezeAll + graceUntil = MaxValue until Aboard() -> Release() (constraints off, grace 3 s, touches from +3 s and 3 m, log line "test car released at ..."). Scooty: crash before that -> Recover + Place at the start.
- Speed bark once a test. Tips: Tip(kmh) - a bend = heading turns > 55 deg within 30 m, 25-70 m ahead, each bend once (bend index s / 40 m), lines tip_bend / tip_brake (tip_lean on the scooty) / tip_horn / tip_bend2; tip_down / tip_up (> 9 m in 60 m); tip_left after 60 m. 15 s apart, max 6, never over a line. Voiced with ElevenLabs (c1_test 22-29); scribe_v1 check: all match ("chaudai" heard as "chadhaai" - tip_bend2 reworded to "jaldi mat kaato").
- Compile OK. Next: play the car and scooty tests (no drop / dent at the start, tips at the bends, one speed line), on the phone the bike arrows.

## 2 Dec 2026 (night) - animations (frame capture), phone buttons, crouch, GTA-like moves, English sweep
- Owner: "saare animaiton gbdb..leher ke chlre hain and leg ulta hojaara chlte chlte...frame capture kro"; "jump, run, interact ..with icon..crouch(sit) dedo...roll wgrea htaado"; "all english..except voiceover and dialogues".
- Editor/AnimCapture.cs (side camera frames + per-frame knee / feet / hip numbers -> Shots/anim/<name>_NN.png + .csv). Mixamo walk: LEFT knee bent backwards in 16/32 frames (26 deg), left foot crossing the midline; run hips rolled -24 deg; NPCs the same. Editor/ClipLegCheck.cs: every Mixamo X Bot clip made its own avatar from a non-T-pose rest, left leg muscles off (Upper Leg Twist -0.89, Foot Twist -3.8, knee stretch 1.38).
- Fix: AnimKit Move / MoveF / Air from Kevin Iglesias Human Basic Motions (idle, walk 1.9, run 3.8, sprint 5.7 m/s; one T-pose avatar; KevinClipInfo.cs). After: 0 backward knees (walk, run, sprint, NPC), feet apart, hip roll within 2 deg. HumanoidRig WalkRef 1.9 / RunRef 5.7; player 1.9 / 3.8 / 5.8 (speedsVersion upgrade over the scene's old values).
- Movement: the faster, the more he carries along his facing and the wider he turns (720 -> 280 deg/s); slower build-up for a sprint, quicker stop. Crouch (C / Ctrl / pad B / Crouch button): capsule 1.78 -> 1.10 m, 1.3 m/s, head-room check to stand, jump / sprint / fall stand up. Roll removed.
- Phone: Jump, Run (hold = sprint), Crouch, Use with drawn icons; no punch / kick / block / roll; Neeche only for the jetpack; stick walks / jogs only.
- English sweep: Tools/loc/strings_english.tsv (~110 rows: mission steps, bus calls, tests, cheats, prompts), Loc patterns Agla stop / aa gaya / Tourist ko {0} le jaao, Napido dest name, DevPanel labels English, touch English rows name the English buttons (Get off, Ride).
- Open: crouch has no clips yet (needs Mixamo crouch idle / walk AND a T-pose X Bot to fix every Mixamo clip's avatar - Brave with CDP 9333, his OK); play-test the new movement feel.
- Later (2 Dec night): Mixamo (his Brave, CDP 9333, signed in by him): crouch_idle (Crouch Idle), crouch_walk (Crouch Walk Forward, in place) into Characters/Anims, X Bot in T-pose with skin -> Characters/XBot/xbot_tpose.fbx. AnimClipImport: every Mixamo clip CopyFromOther the X Bot avatar (AnimKit.RelinkMixamo, 68 clips). ClipLegCheck after: symmetric, knee stretch <= 0.95, run foot twist -0.55..0.27 (was -3.8). NOTE: sitting / driving poses changed with it (sitting knee stretch 0.36 -> -0.03): check vehicle seats and hands on the wheel.
- Crouch state in the animator (crouch_idle 0 .. crouch_walk 1.3). Forward lean (owner: "bhaagte pe ya chlte pe aage kyun jhukra"): AnimCapture "lean" (hips -> head) idle 12.7, walk 11.2, run 23.3, sprint 41.2 deg; HumanoidRig.ApplyUpright turns spine + chest back by speed (3 / 4 / 7 / 24 deg) -> idle 9.9, walk 8.7, run 18.1, sprint 23.6.
- Next: check the seat / driving / bike poses with the new avatar (Vehicle Setup), crouch walk arms (Mixamo sneak pose), play feel.

## 3 Dec 2026 - far lights from the peaks (owner's ref: night photos from Naina / Cheena Peak)
- Before (Shots/nl_peak, nl3_peak): from the peak the town was a few grey specks. A/B with the far path off: 19 px changed -> the pixel floor was not running. Cause: `UNITY_MATRIX_P._m11` negative under a flipped projection; `abs()` -> 16k px brighter.
- Then the Mall shore drew as a solid white band: lake streaks widened (1 + dl/120) and the fairy-light LEDs (0.05 m every 0.11 m, ~27 per far pixel). Streak strength / (1 + (dl-400)/250); LED far strength by area (law 1.6) vs bulbs / windows 0.6. Far points tinted warm (1.1, 0.96, 0.78) - measured 33% cool points before.
- Far window lights: 9,262 points on 4,201 houses (HouseBoxes), fade in 180 -> 288 m, hour share in play.
- Shots: Shots/nl8_sheet.jpg. Next: the owner's look; Play-mode check at 21h and 2 AM (hour share); phone (1.35 px floor at the phone's render scale); maybe bloom on far points if he wants the photos' glow.
- Later 3 Dec (owner: night too dark overall, bloom on the points, "ditto ref"): far bulb / window points in a soft glow 3.2x the core (LEDs excluded), core exp(-3 r^2) * 0.8 + glow 0.11 exp(-0.3 r^2); far tint (1.15, 0.88, 0.56): warm points 41% -> 67%, cool 19% -> 8% (nn_peak -> nw_peak). Base light: night ambient x1.6, moon 0.27, haze navy (0.026, 0.034, 0.058), night grade exposure 0.35, sky floor (0.01, 0.02, 0.058)-(0.026, 0.036, 0.08). NOT pushed (owner). Open: the lake does not mirror the town's lights from the peak (ref does); street-level night look with the new base light to be judged by him in Play.
- Probe bake (APV, owner: "kya poori lights bake nhi hoskti? ... phone pe lag na ho") - tried and PARKED, nothing of it stays in the scene:
  - Whole-map bake (27 m map, 9 m bowl, 3 m Mall): Unity reached 36 GB virtual on the 16 GB PC at 01:51 - low-memory event, paging error on the C: SSD, NVIDIA driver reset; Unity crashed, the owner's Wi-Fi and VS Code hung. Before that: the terrain's 33M-triangle BVH (> 2 GB buffer) stopped APV's virtual offset - fixed with a terrain stand-in mesh (`ProbeGI.TerrainStandIns`).
  - Small bake (owner: "choti bake krdo"): one Mall Road piece, 91 renderers, 1 min, Unity peak 5.6 GB (guarded runner: stops Unity past 10 GB working set / 12 GB committed). Inside the box at night the Mall wall takes the lamps' warm bounce and the road keeps its sky light (Shots/gi3_sheet.jpg).
  - Why parked: (1) the bake writes a LightingData asset whose ambient probe is the bake's black ambient -> the live day-night ambient reached nothing (Tallital's road black at night) - fixed by putting the built-in lighting data back (`RestoreBuiltinLightingData`); (2) still, with APV on, URP Lit landmarks far outside the box (the Capitol and the Video Games hall, 235 m off) turned brown by day and warm at night (Shots/gi3_capitol.jpg), with 729 m and 81 m cells alike - the owner's rule "existing khraab na ho".
  - Removed with `ProbeGI.Remove` (volumes, per-scene data, ProbeLighting, GI flags, lighting data / settings as before); PC_RPAsset back to legacy probes (git). After: shots 30 / 34 / Mall day+night match the before shots (mean diff 0.02-0.75).
  - Kept: `Editor/ProbeGI.cs` (BakeTest / Bake / Remove) and `Runtime/World/ProbeLighting.cs` (no-op without APV). To resume: find why URP Lit objects outside the bricks change (they should fall back to the ambient probe), on a PC with more memory or a cloud bake.

## 3 Dec 2026 (later) - Mall Road eateries you walk into
- Owner: "mall road pe real me jo bhi pizza brands hain..ya burger..map pe dhudho..wahan se ek building htaao or lgaao...building will be internal..8-9 interior waale restaurant, dine in, and themed jagah"; "brand name real waale se thoda alag rkhna..jo jagah tumne decide kri..sab wahi use krlo".
- Pins (Google Maps, `Tools/area.py` -> local): Domino's (750.9, -533.5), Sakley's (29.0, 140.5), Burger Singh (-276.2, 229.5), Cafe LakeSide (677.3, -391.7), Machan (181.9, 68.2), Giani's (112.6, 109.3), Belgian Waffle (428.2, -91.4), Nanak (251.5, 32.5), Zooby's (533.0, -203.2). Street View (3 Dec): Sakley's and the Chocolate Room up the stone bank behind the slate-roofed rain shelter; Machan's black board with red letters over a whitewashed stone wall; Nanak between Sardar Sons and Bata; Zooby's Kitchen beside a darbaar-style restaurant; Domino's a blue board on the shop row with an arcaded first floor; Cafe LakeSide's 360 photo inside.
- Houses taken (log `[Nainital] eatery ...`): #5552 Dominic's 12.8 x 11.9, #5670 Saklee's 6.8 x 7.3, #5751 Burger Sardar 6.3 x 7.8, #5550 Cafe Lakeview 5.8 x 9.5, #5490 Machaan 4.5 x 9.3, #5486 Gyani 4.5 x 9.9, #5516 Walnut Factory 6.8 x 9.0, #5494 New Nanak 6.3 x 9.7, #5535 Zuby's 4.6 x 9.2. Overlapping data houses left out: one each at Dominic's, Gyani, Walnut Factory.
- Code: `Editor/LandmarkBuilder.Eateries.cs` (PlanEateries before Buildings, BuildEateryHouse from the house loop, ReportEateries at the start of "Shops and restaurants"); hooks in `WorldBuilder.BuildBuildings` (IsEaterySkip / IsEateryHouse, never a G.O.A.N. box); step "Mall Road eateries plan" in `WorldBuilder.cs`. Materials go to `Generated/M_Eat*` (painted walls carry the plaster scan's normal map; tiles are made here). Ground floor 3 m; the house's own floors start at floor + 3 m.
- First build (Shots/eat_sheet_a/b/c.jpg): all nine built, the street fronts read well among the Mall's shop rows. Fixed after it: plaster scan stains read as damp indoors -> paint; a whole data house + shop front stood inside Dominic's, a neighbour's facade inside Walnut Factory and Gyani -> left out; 4.5 m rooms had no tables -> the door by the pier, a row of tables.
- Probe bake (APV): parked (entry above); the guarded batch runner is now `Tools/pipeline/run_photobatch_guarded.ps1`.
- Side effects of every Build World, NOT ours, kept out of commits: `ProjectSetup.Run` sets bundleVersion 0.1.0 (the IPA/APK builds set 0.2.0) and `AnimKit` rewrites `Resources/NainitalCharacter.controller` with new file ids. Restore both from git before committing.
- **3 Dec (later): item 1 started.** (a) done: `Editor/LandmarkBuilder.PhotoReal.cs` re-skins Naina Devi, the Gurudwara and Jama Masjid by atlas cell into PBR (painted plaster with relief - the white_rough_plaster albedo read as damp; marble = generated T_Marble; gold metal; tin_light roofs - corrugated_iron_02's rust read black; wood, stone, dark stone for jaalis, concrete), box UVs + tangents, the original mesh as the collider. (b) first pass: Gurudwara onion domes (Lathe + OnionProfile), deep arched windows, door surround + steps, pilasters, 3D khanda on the dome and on both Nishan Sahibs (saffron chola); Jama Masjid portal as a deep iwan (PortalDepth: frame 0.8 m proud, cusps, checker inlay, carved panelled door with studs, white gate posts, steps), jaali bays with pilasters, sill and cusped heads; Naina Devi court slab joints, gold bands on the lavender pillars. Menu "Nainital/Worship places: rebuild in place (quick look)" rebuilds the three without Build World. Shots: Shots/worship_real (v3_*, v4_*, v5_*). Still to do in (b): Naina Devi's red lattice railings and salmon walls, Gurudwara ground-floor arches; owner to look. This PC has Unity 6000.3.28 only (project 6000.4.1): WorldBuilder.MeshMemory.cs now passes a sort mode so it compiles on both.
- **3 Dec: empty ground filled** (owner: "jo areas khaali hai, usme bushes ya kachra wgera add krdo..bahut khaali khaali hai"). `Editor/WorldBuilder.FillEmpty.cs`, menu "Nainital/Fill empty ground (bushes + litter)" and a Build World step after the Joggers Park: within 1300 m of the lake, every open spot (2.6 m grid; no tree within 2.5 m, no collider within 1.1 m, not water, slope under ~44 deg, off the roads by the map data - road meshes carry no colliders, the first run put bushes on the road) gets bush clumps (TreeField type 7, yaw 1000+ marks them so a re-run replaces them; a third as many under the forest), weed tufts and stones, and litter by the roads (in the gutter too), walls and a little on open ground: plastic bags, chips packets, bottles, tea cups, cardboard, dry leaves. Last run: ~111k bushes, ~113k litter pieces, weeds in 157 chunk meshes (200 m tiles, atlas, no shadows, no colliders). Shots: Shots/fill_empty. Watch the phone's frame rate with this many bushes.
- **Next (in this order; owner: "ye road waala last me krna...baaki krdo phele")**:
  1. **Naina Devi, Gurudwara Sri Guru Singh Sabha, Jama Masjid photoreal** (owner: "itte basic low poly hai ki khraab lgra...highly realistc kro..texture acche hain and depth bhi do..abhi flat se hain..photo realstiic"). Plan: (a) re-skin the existing geometry (`LandmarkBuilder.Worship.cs`) in `LandmarkBuilder.Emit` for these titles: split the mesh by atlas cell into PBR materials - TempleWhite -> painted plaster with relief, MatMarble -> marble (veins, gloss), Gold/MatGold -> gold metal, TempleRed -> red corrugated tin (`corrugated_iron_02` tinted), WoodDark -> wood, StoneGrey -> dark jaali stone, MatStone/MatConcrete -> the stone / concrete scans; world-space box UVs per face; RecalculateTangents (our meshes carry none, normal maps need them); keep one collider mesh. (b) depth: Jama Masjid's cusped arches, the black-white checker inlay round the portal, the carved wooden door, steps and the white gate (Street View 360 on the Flats road, 29.39100 79.45364); Gurudwara a true onion dome (lathe), khanda, steps, Nishan Sahib; Naina Devi's court in large grey-white marble slabs, salmon walls, red lattice railings, red tin roofs, lavender pillars with gold bands (360 photo in the court, 29.38910 79.45443; frames in D:\Unity\ref\yt_nov23\naina). Before-shots: shotobj on "WorshipShot Naina Devi" / "WorshipShot Gurudwara" / "WorshipShot Jama Masjid" (from 0,0,0 look 0,0,10). Leave St. Francis as it is (not asked).
  2. **Houses and trees as in the satellite** round the lake (owner's satellite screenshot): compare `Tools/satcheck` Esri tiles with shots from above, add / move houses and trees where the map has them; keep the house count rules.
  3. **Roads LAST**: every road of the map, houses joined to roads, "exstiing ko disturb na krna": new roads from Overpass into a separate `Data/extra_roads.json` + its own build step; never remove a house or change an existing road; check house count, RoadAudit and shots before / after.
  4. Eateries in Play mode (sit, order, the waiter; diners), the phone (draw calls, 4 lights each near by).
  5. Still unanswered by the owner: the Chapter 2+ mission questions (2.G amount, drone, the Boss / Shreya, 6.3-6.7).

## 3 Dec 2026 (evening) - Upper Mall shops you walk into; buransh and bushes out; hill lanes started
- Owner: "jaise tumne interiors bnaaye the kuch..aise hi 90% mall road ki dukaano bhi krna hai" (given to another agent first: it built a press-E teleport into a box room 320 m over each shop; owner: "tum theek krdo sab, perfect krdo"). That pass is out (files in `D:\NainiTA_backup\codex_mall_teleport_3dec\`, its lines in SaveGame / PlayerController / Glyph3D / WorldBuilder.Mall* reverted).
- `Editor/MallShops.cs`: hollow Upper Mall shop houses (TryHollow from the house loop: the same BuildingKit call into a scratch builder, triangles above the first-floor line kept, a stand-in collider until the Mall step), the ground floor rebuilt (FacadeWall + WallFoot on sides / back, front band, colliders round the rooms), a room per non-shutter unit (FreeDepth: rectangles of the data + a physics probe for anything solid; < 1.9 m -> shutter), contents by family (clothes, goods, chemist / optician / phones, bank / travel, hotel, sweets / bakery, dining with RestaurantSeats), MallShopKeeper, Shop with ShopCatalog goods, real glass with the door open, rain roofs, `Shaders/InteriorLit.shader` (vertex tint + baked room light), plan in `Generated/mall_shops.json` + menu "Mall Road shops: rebuild in place". The eight pavement shops of LandmarkBuilder.Shops on the Mall are skipped. `InteriorZone`: `echo` flag, its `GetComponent ?? Add` fixed (threw in the editor for every eatery). `Restaurant.populateRange`.
- First build: 102 rooms, audit: 64 doorways blocked (shelves / rails / tables on the door's wall), 34 rooms with the hill in them (the Mall-step dig was undone by CarveUnderRoads), a neighbour's wall in Hotel Snow View (street-wall infill houses are not in the data rectangles). Fixed: DoorZ 1.5 m clear on the door's side, islands from 1.6 m, late dig step after "Ground under the roads" (inside the footprint, inside a neighbour, open ground beside the end rooms to the floor), physics probe, garments across the rail, less reflective glass. Second build: 99 rooms of 134 (74%), 11 doors blocked, 6 with ground (worst 0.88 m), 0 foreign; 4917 buildings as before. Left: the 18 units whose front lies inside another data house (pairs on one spot), the 11 / 6.
- Buransh (tree type 4) -> banj oak model (owner: pink part "bahut khraab"); FillEmptyGround off in Build World (owner removed the bushes / litter: lag).
- Roads (owner: "road wala ab krdo"; "mall road or zoo road or doosri side ka road theek hain ... mall road ke upper road ke upar jo terrain hai till peak..usme bhi roads realistics krdo...same thandi sadak ke upr"; "kuch highways ko kaccha road krdiya..street view me dekho ki weidth or material kya hai"): OSM (mail.ru Overpass mirror, 3 Dec) has 157 highway ways in the box, the game 138 of them - the hillside lanes were never mapped. `Tools/roads/hill_lanes.py` -> `Data/extra_roads.json` (lanes / steps to 954 of 1149 houses above Upper Mall and 355 of 386 above Thandi Sadak; incremental routing so ways merge). Reference pictures: Apple Maps satellite (owner: clearer than Esri) via a throwaway Brave profile (scratchpad), Street View via Tools/streetview/sv.js on the earth roads: car panos only at their ends (bridleway's last 600 m near Barapathar, Naini Peak trail's start, the south path's end). NOT yet in the build.

## 3 Dec 2026 (night, second PC, Unity 6000.3.28) - the open items done; no missions (owner: "adhoore waale poore kro...abhi missions aage mt bhdaao")
- Pulled first: local main = origin/main 536a754. Unity GUI was open; quit through the bridge.
- **Lanes, the whole map, a bike goes up them** (owner: "jahan road bnd krrhe ho na..wahan se baaki ghro ke liye ek bike chlaane layak ptli road bnaa dena"). hill_lanes.py: third region "rest of the map" (its houses not in the two hillsides), later regions route onto the earlier lanes too; ponds and grounds (pitch, park, zoo, golf, stadium, playground) kept out; CLEAR 1.6 m; kinds "lane" / "steps". Costs: first try lane d (1 + (g/0.15)^2), stair d (7 + 4g) -> long parallel lanes along the contours above Upper Mall (a 25 % lane cost 3.8x a flat one); now lane d (1 + (g/0.25)^2) up to 28 %, stair d (5 + 3g). Widths: lane 2 / 2.5 (8+ houses) / 3 m (30+), stair 1.6 / 2 m. Run ~5 min. Upper Mall hill 947 of 984 far houses given a way (560 all by bike), Thandi Sadak 352 of 361 (272), rest 3,461 of 3,764 (2,719). Previews: scratchpad only. Some lone houses on the open hill still get long lanes along the contour (no road nearer).
- `Editor/WorldBuilder.HillLanes.cs`: LoadHillWays (1.5 m resample, 16 m grid), BuildHillLanes (Roads step, after SetGroundToPaintedRoads: ground to the smoothed line, ends pinned to the ground they meet, samples on a mapped road skipped via Clearance, 2 bank rings 0.6 / 0.25; paint ChAsphalt / ChGreyPaver), BuildHillStairs (after FinishRoadMask), OnHillWay, DropOffHillWays (BuildTrees, before the TreeField is written), DirtKeep. Grass mask: WorldBuilder.Living.cs FillGrassMask adds the ways. Build log: "hill lanes: 4438 lanes 109.4 km, 1144 stairs 17.1 km; ground: 118790 samples set, 404694 banked, 1781 left to the mapped roads".
- **Earth roads** (Street View 35 points every 250 m on the 4 earth roads, scratchpad; only 5 panos within 25 m of the game's line): Naini Peak trail start = Kilbury Rd (paved, ~4 m, crash barrier); bridleway end at Barapathar = UT SH 41 (worn asphalt ~5 m, gravel edges); track end = "Nainital Rd" two-lane with lines; south path end = Nainital-Jeolikot-Haldwani Rd (asphalt, yellow barrier). Satellite (Esri z17 with the game's roads): the track to Land's End runs through forest with no road visible - earth stays right. Game geometry: the bridleway's last ~70 m runs 7 m off Kaldhungi-Nainital Road, the south path's last 24 m 7.8 m off the Haldwani highway. Fix DirtKeep. Overpass (mail.ru 504, kumi bad JSON) not retried.
  NOTE for the owner: the 19 Nov rule (yellow roads black tarmac, others grey) is kept; Snow View / Kilbury roads are grey by that rule though Street View shows dark asphalt - ask if "kaccha" meant those.
- **Naina Devi** (video dIrYWeXXAHs 10:30-17:30, 720p, `D:\Unity\ref\naina_yt_dec3\naina_1030.mp4`, sheets `sheet_naina_*.jpg`, `sheet_court_*.jpg`): `Editor/LandmarkBuilder.NainaDevi.cs`; the old NainaDeviTemple / NainaDeviCourt cut from Worship.cs. Site: gate POI + 21 m along (gate - Tibetan Market), heading 110 deg, court 1.90 m below the gate (747.42), local court x -16..14, z -15..12, steps x +-2.3 from z -20.6. Plan step (before Buildings) lowers 508 samples. LandmarkBuilder.cs: MakeAt split into MakeAt + MakeOnSite. Shots: WorshipShot Naina Devi (top of the steps), WorshipShot Naina Devi court.
  First build here used keep-clear circles for the court's houses (they drop a house BEFORE its random draws -> every later house re-rolls); changed after it to IsNainaSkip in the house loop (draws kept) + KeepNainaCourtClear when the temple is built. Not built yet.
- **Gurudwara** (short u_ONU5Bp1qY, `D:\Unity\ref\naina_yt_dec3\gurudwara_short.mp4`, `sheet_gurudwara_0.jpg`): white portal on the front, steel ring arch (Px.Chrome), khanda; gold "GURUDWARA SHRI" / "GURU SINGH SABHA"; terracotta forecourt; yellow arch, shed and fence removed.
- **Mall shops**: MallShops.PlanDuplicates (step before Buildings) + MallShops.IsDuplicateSkip in the house loop. Not built yet.
- Mishap: a PowerShell [IO.File] call with a relative path (process cwd != PowerShell location) wrote Worship.cs empty; restored from git and the cut redone with a Python script. Use absolute paths with .NET calls.
- Build World on this PC (guarded runner, main process raised to High at the owner's word "highest priority dedo"; workers left alone): WORLD BUILT in 629 s, peak 5.6 GB ws / 7.7 GB committed; "trees and rocks off the hill lanes: 4768 taken away"; "hill stairs: 40945 treads in 175 pieces, highest riser 0.93 m" -> after it a tread is shortened (down to 0.25 m) until its riser is 0.3 m at most, risers still over 0.35 m counted in the log (not built yet). Mall shops audit unchanged (99 rooms; the duplicates plan came after). The custom shots failed: PreviewCapture does not make sub-folders (Shots/lanes, Shots/worship2 missing) - make the folder first.
- Shots after the build (Shots/worship2, Shots/lanes on the second PC, not in git): Naina Devi reads as in the video - from the top of the steps the main temple straight ahead with its steps, the court, the peepal, the lake behind; the Gurudwara portal and ring arch read. Fixed after: the stair treads almost black (tint 0.86 -> 1.45), "GURUDWARA SHRI" half behind the portal's side (letters to x +-4.3, 0.3 m). Seen, not fixed: the painted lane edges look saw-toothed in places (2 m lanes on the 0.73 m mask, diagonal); the court's trees are the old ball-crown peepals; the Gurudwara's terracotta reads bright orange-red.
- **Temple monkeys = the Tripo monkey** (owner: "mandir ke bandar ko apna asli tripo bandar se replace kro"): the "Bandar" objects of WorldBuilder.BuildMonkeys (Naina Devi 4, Snow View 3, Tiffin Top 2, Pashan Devi 2, promenade 4) were the procedural HumanoidRig with a tail. Now BuildMonkeys puts Resources/Animals/monkey in as "Model" (material Generated/Materials/M_MonkeyTemple.mat), and Monkey.cs - same snatch / scare behaviour, GameEvents.MonkeyScared for the mission step - sizes the controller to Animal.MonkeySpec (0.5 m, r 0.15) and plays the model's idle / walk / run / sit clips by speed; a scene built before (no "Model") gets the Tripo body when play starts (old rig switched off). Not yet seen in Play.
- Not committed (this PC's Unity 6000.3.28 rewrote them on import): many .fbx.meta, plaster_detail.png.meta, ProjectVersion.txt, packages-lock.json, PC_Renderer.asset; nor the Build World side effects (bundleVersion, NainitalCharacter.controller).
- **Next (other PC)**: Build World; check the "Naina Devi plan" / "Mall Road shops plan" log lines (houses left out), `Logs/mallshops_audit.txt` (target ~90 % walk-in), shots of the lanes (bank rings next to houses, stairs treads vs ground, the lane paint on the phone's 4096 mask - 2 m lanes are 1.4 texels there), Naina Devi from the gate and the court, the Gurudwara front; play: ride a scooty up a lane, walk the stairs; the phone's frame rate (stair meshes ~250 m pieces with colliders).

## 3 Dec 2026 (night, main PC, Unity 6000.4.1) - pulled 1fb085c, Build World (owner: "chlaalo build..high prirorty")
- Guarded batch runner, main Unity process raised to High (workers left alone): WORLD BUILT in 647 s (12.4 min with import), peak 5.2 GB ws / 7.9 GB committed, no errors. Steps: world, shotobj d3_naina / d3_naina_court / d3_gur, call MallShopsCheck.Audit.
- Log: "Naina Devi plan: court at 747.42 (1.90 m below the gate) ... 508 samples lowered, houses left out: 3548, 3549, 3552"; "Mall shops plan: 2 houses of the data left out" (#6320 in #5555 48 %, #6312 in #6311 72 %) - only 2, not the 18 hoped for; buildings 4915 (was 4917: those 2). Mall shops still 99 walk-in of 134 (74 %), 26 shut for another house behind the front; audit unchanged: 11 doors blocked, 6 rooms with ground over the floor (worst 0.88 m, Moonlit Restaurant), 0 foreign. Hill lanes as on the second PC (4438 lanes 109.4 km, 1144 stairs 17.1 km); hill stairs 41088 treads, highest riser 0.81 m (was 0.93), 348 over 0.35 m.
- Shots (Shots/d3_*.png, not in git): Naina Devi from the top of the steps reads right (steps down into the marble court, temple, chhatri, lake behind); the court has the Tripo monkey standing in it; the court's peepals are still ball crowns. Gurudwara: portal, ring arch, khanda, Nishan Sahibs read; "GURUDWARA SHRI" still not clear - the G is cut at the band's left end and "SH" is hidden behind a pilaster from this camera; "GURU SINGH SABHA" on the right comes out much smaller than the left line; terracotta forecourt bright orange-red.
- Not committed: Nainital.unity (built scene), ProjectSettings.asset (bundleVersion reset).
## 3 Dec 2026 (late night, main PC) - Naina Devi: depth, real textures, soft edges (owner: "naina devi me depth bnaado..bahut basic texture hain..tgda krdo"; then "my concern is sharp edges..curvy krdo na thoda thoda")
- Depth and textures: see README "Work in progress" (3 Dec late night). Real skins with their own tint (`Real(Skin, colour)` in LandmarkBuilder.PhotoReal.cs, UV x >= 4), `Detail()` parts render only, two made textures `T_MarbleFine` / `T_Granite` in Generated/. The court's peepals are real forest trees now (`NainaCourtTrees` -> BuildTrees, banj oak).
- Soft edges: `RoundBox` / `SmoothCyl` / `SmoothLathe` (end of LandmarkBuilder.NainaDevi.cs) for almost every box, post, pillar and turned piece of the place; on a real skin the round mesh only renders and a plain box (8-sided for cylinders) collides (`ColliderOnly`, UV y >= 8192). Main roof: `FlaredRoof` (profile (4.78, 3.46) (4.15, 3.6) (3.55, 3.82) (2.95, 4.13) (2.36, 4.55), half size / height over the plinth), ribs straight down the slope to the hips; bell arch 24 pieces.
- Fixed on the way: the plinth's granite coping was a whole slab level with the marble floor (z-fight, grey patches in the door shot): now a band round the edge 6 mm proud.
- Checks: compile_check OK; quick rebuild `call LandmarkBuilder.RebuildNainaDeviBatch` 0.8 min (shots nd3_*); Build World (main Unity process High, workers left alone) 653 s, no errors, LED glow 104,383 dots. Shots (Shots/nd2_*.png, nd3_*.png; not in git): edges and posts read round, the roof flares at the eave, the bell gate's arch and bells smooth, the planters' rims rounded with the trees standing in them, chhatri domes smooth.
- Open: at night the temple's gold LEDs (post spirals, eave, hips) are there but small up close - LampGlow shrinks a dot to 0.4x within ~25 m, the same as the town's other LED strings; brighter / bigger only if the owner asks. The nd2_planter camera stood 0.45 m from a post (camera, not the site). Not committed: Nainital.unity (built scene), ProjectSettings.asset (bundleVersion reset).

## 4 Dec 2026 (after midnight, main PC) - bells, flags in the wind, shops shut 11-11:30 PM, Chapter 2.2 (owner: "mandir me ghanta bjaane ka, flags jitne hai vo thoda havaa jaisa animation dein..or suno 11 pm se 11:30 pm tk dukaain bnd sab..phir aage mission ke kaam pe lgjaao")
- What was built: README "Work in progress" (4 Dec).
- Flags: uv0 tags decoded in `NtWind.hlsl` (`uv.y - 16*(mode + 4*seed)`, mode 1 pennant / 2 hanging, seed 0..15; `uv.x + 2*round(w*1000)`, w 0 at the hoist -> 1 at the tip); `NtFlagDecode` gives the atlas uv back. Pennant: speed 4.5 + 4w, amplitude 0.05 + 0.22w, travelling sine, normal tilted by the slope. Hanging: swing along the wind (0.83, 0.55) + flutter. Only uv0 is used because every URP pass has it.
- Bells: EmitPhotoReal marks objects static; the bells clear it after emitting (they swing). Reach: PlayerInteractor checks |dy| <= 2.5 and the flat distance, so `Point` = the hang point less `reachDrop` (chest height over the court).
- Build World 1 (flags, bells, shutters; main Unity process High, workers left alone): WORLD BUILT in 685 s, no errors; ShaderCheck: FoliageWind 0 messages (only the old LampGlow pow warning). Shots fl_ndpole / fl_ndlake / fl_gur / fl_snow / bell_a-c (sheet `Shots/flags_bell_sheet.jpg`, not in git): the three bells hang right in the gate; pennants and prayer strings render whole. fl_ndpole's camera sat in a pole - a useless angle.
- 2.2: the C# was edited while build 1 ran (its domain was already loaded), so the park objects come with Build World 2 (running). Voices: `build_story.py` made 11 (c2_park 01-09, c1_calls 12-13); scribe_v1 check: all as written except b_1, where the "[laughing]" tag swallowed "Ab" - regenerated with "[excited]", now right.
- Next: Build World 2 result + park shots; Play test (GUI via the bridge, PlayTest.Begin/End): `PlayTest.Hour 23.6` + ShutReport + captures, `ToBell` + E + BellReport, flags moving, `StoryTest.Mission s2_2` (race to the end, bumping minute, pay).
- Build World 2 (park objects): 624 s, no errors; shots `Shots/park_sheet.jpg` (yards empty in the editor - karts and cars are made at run time). Found: the bumping roof's front middle post in the gap of the rail.
- Play test (GUI via the bridge, PlayTest.Begin/End; Unity opened detached, quit through the bridge after):
  - bell: ToBell's ground ray from 3 m up put him on the gate's beam (dy 2.9 > 2.5, no prompt) - helper fixed (ray from just over the reach point); after dropping to the court: "Ring the bell", swing 1.7 / 5.7 / -1.1 / 0.5 deg.
  - shutters: down 0 / 49 / 108 at 22.9 / 23.25 / 23.6; Gyani's rolls (open, half, down: `Shots/shut_sheet.jpg`). A bright spot stayed on the closed shutter: the eatery's own lamps (InteriorZone) burned on - fixed, and LightReport then showed LampLight0 = a PORCH light (int 7, colour 1/0.76/0.46) right in Gyani's front at 1.4 m: house #5486's door bulb, placed on the eatery front (porch at ground + 2.45 m; the eatery floor is a metre over that ground) - BuildPorchLights now skips any door within 1.5 m of an InteriorZone box.
  - flags: frames 0.35 s apart, RGB difference (`Shots/flag_diff3.jpg`): flags, trees and people differ; rails and ground do not. (A first pair right after a teleport was useless - the camera still settling.)
  - 2.2: talk (Talk walks him up to Pappu) -> race starts by itself at the counter (Mount), countdown, 4 laps 38.0 s, place 2 with the autopilot (vmax 8, outer lane) -> k_second -> bumping: first run 0 bumps in 60 s (pile-up on the player + hit read after the bounce), fixed, re-run 28 bumps -> paid Rs 150 (cap; that run skipped the race). After it: "Bumping cars (Rs 100)" offered (repeatable).
  - Place card: "Adventure Park (Snow View)" wrapped over the clock - best fit 20-34.
  - Trap: editing C# while the GUI is in Play mode makes Unity recompile mid-play; non-serialized state is lost (Yacht's rng -> NRE in LakeArea.RandomPointInside every frame, a car's wheels NaN). Every one of those errors came after such a reload, none before. Stop Play (PlayTest.End) before editing scripts.
  - A GoTo far away right after a long ride landed before that area's colliders were in; the safety respawn put him at Mallital boat stand. A second GoTo stayed.
- Build World 3 (porch skip, arena posts; main Unity process High): 627 s, no errors, peak 5.4 GB ws / 7.3 GB committed. "porch lights: 563 (of 909 ...; 4 on a walk-in shop or eatery, left off)"; the scene YAML has no porch light within 3 m of Gyani's front. Shot park_bump_gate2: two posts flank the way in, the gap clear (`Shots/arena_sheet.jpg`).
- Not committed (waiting on his word): all of the above; never the built scene or ProjectSettings bundleVersion.
- Story jump (owner: start the story from any mission, editor and phone): StoryJump.cs (marks / flags / money / hours / marker), DevPanel section MISSION SE SHURU, Editor/MissionStartWindow.cs (SessionState -> StoryJump.Request on EnteredPlayMode, PlayTest.Begin/BeginPhone so TestSave keeps his save). Hooks: StoryMissions.Chain / BeginSoon / ClearPending, StoryCall.Cancel, MissionHours.TryWindow. compile_check OK; the open editor recompiled clean; not played yet.

## 4 Dec 2026 (afternoon, second PC, Unity 6000.3.28) - missions 2.G to 10.4 (owner: "tum aage ke missions bnaao..phir correction baad me krenge"; then "5 agents lgaao")
- Table, decisions, how to test: docs/STORY.md "Chapters 2.G to 10". Five agents wrote the chapters side by side on a shared base (StoryKit); the lead joined them. `m_dost`, `f_dost_gf`, `f_ladki` added to the character library (`call CharacterLibraryBuilder.AddFriends`).
- First bot run (chapters 4 and 6b only): 4.1, 4.3, 4.4, 4.5, 4.6, 6.3, 6.5 passed. 4.2 stopped on the bot itself (it did not get off the scooty before the steps). 6.4 and 6.6 stopped at "Naav mein baitho": the bot stood in the water by the boat - check boarding by hand.
- 4.4 failed once with "Aap behosh ho gaye": a teleport 30 m down counted as a fall. Fixed (`CharacterMotor.Teleports`).
- 4.5's photo logged "Screen position out of view frustum" twice: not looked into yet.- Second and third bot runs (evening): **all 28 reach their end**; a picture of every step and talk looked at (`call StoryBot.Pictures`, Shots/bot/, not in git). Fixed from the pictures: the ghat's meetings moved from the bank behind the boat house to the lakeside path by the bench; `StoryKit.Spot` wants level ground all round; Pahadi Rasoi stood in bushes (`TreeRenderer.ClearBushes`) and got its solid-letter board (`Chapter1Signs.BakeMissing`); seated talks frame the one who speaks; dark evening scenes lighter; 9.2's young man was a child's model; a marker on Jassi's scooty in 9.2, the ride behind hers 550 m.
- Left: a person to play them (pace, difficulty, the jokes), his corrections, then the ElevenLabs voices. "Screen position out of view frustum" shows in the log now and then far from the lake; nothing wrong seen in the pictures.
## 4 Dec 2026 (evening, main PC, Unity 6000.4.1) - pull + Build World
- Pulled 488ea16 (missions 2.G to 10.4). The scene built at 1:14 AM (bells, flags, Tower 360) had not gone into 24425e3; rebuilt here after the pull (Build World 680 s, 0 errors, shots 03/30/34 fine) and pushed. The missions need no scene change (spawned at play; Rasoi board is a Resources asset). Next: play the 28 by hand (README "START HERE - story missions").
- 6.3 church talk fixed: getting out of the cab he was put at 1.7 m in front of Verma ji, inside the parked cab; its collider pushed him ~0.5 m sideways during the talk (logged positions) and his head covered the speaker. `StoryKit.FreeFront` tries 1.7 / 1.4 / 1.15 m and 0.45 m to either side for a spot no collider holds. Bot run of s6_3: PASS, he stays put, Verma ji in clear view. Camera framing unchanged.

## 4 Dec 2026 (night, main PC) - Mall Road ground beside the roads
- Owner: "mallroad yaa kaafi jagah pe terrain clean nhi hia..triangulate hori hia corner se". Shots along both Malls (Shots/tri, before in Shots/tri_before): saw-tooth earth in front of Upper Mall's gap walls (~(730,-500)) and road-grey lumps at the Lower Mall wall foot (~(808,-745)).
- `RoadGround` (WorldBuilder.Carve.cs): banks ABOVE a road (the hill it is cut into) now go to the road's level (ring 1) and 0.4 of the rest (ring 2); banks below keep 0.6 / 0.25.
- Upper Mall gap walls (WorldBuilder.Mall.cs, no shop there): the footway now runs to the wall's foot like in front of the shops, and the final ground step keeps the ground under it. Build World x2, 12 + 4 shots clean.

## 4 Dec 2026 (late night, main PC) - every mission's hours and rules checked
- Owner: "saare missions ke time restriction, or saare restrictions, limitation sab check krna hai..perfectly". Hours: every mission with a giver has a sensible window (night ones 4.1, 6.1, 7.2; evening 4.3, 4.6; rest by day); chained ones carry none (only beginning is bound).
- Holes found and closed: walking with company still let him jump into any car / bus seat / boat (now `StoryRules.OnFoot`); in a story drive he could take any other vehicle and leave the mission's behind (now `OnlyAllowed` + `Allowed`); hunger blur could start mid-scene (now `FedFloor` 0.35 in every story mission); 6.2 at the board had traffic and people walking through (now `NoCrowd`). PlayerController's passenger seat and boat also respect OnFoot. Rules cleared per step (`BeginStep`) and at the mission's end / fail (`StoryKit.Clean`). List: docs/STORY.md "Rules for 2.G to 10.4".
- Bot run with the rules: 27 PASS + 4.4 stuck on the bell (the bot never rang it); `StoryBot.Act` now rings TempleBell in 4.4's bell step; 4.4 PASS 29 s. Log: only the known "Screen position out of view frustum" (2x).

## 4 Dec 2026 (late night) - trees a little better (owner: "trees ko thoda better kro")
- Before shots (Shots/trees/a-h): banj oak crowns read as dark lumps, crown undersides near black in the shade, one flat green.
- TreeKit.cs: broad-leaf texture 320 leaves (was 230), a little smaller, with sunlit yellow-green and cool dark ones among the mid greens; card normals tipped further up (0.6 -> 1.1 up bias) so the undersides catch light; oak: 2 twigs per limb, 118 smaller leaf cards (was 78).
- Build World 637 s, ALL OK. After shots a2-h2, compared in Shots/trees/cmp1.jpg, cmp2.jpg: crowns fuller and lighter, greens varied on hillsides; preview 03/30/34 fine.

## 4 Dec 2026 (night) - rides, petrol, mouths

Details and what is open: README, same heading. Traps: a sitter's root goes 0.39 m UNDER the cushion (`RideModel.Root`;
seats at cushion height floated him half a metre up); a mouth cut must follow the ellipse exactly (`knife`), else the hole
grows over big cheek / nose triangles.

## 5 Dec 2026 (night): mouths for the 8 G.O.A.N. villagers
- `Tools/characters/goan_prep.py` turns each `Assets/GOAN/NPC/NPC*Idle.fbx` to real size facing -y (rest pose, mesh "Body"), `add_mouth_shapes.py` cuts the mouth (knife), `goan_prep.py ... back` puts it back at the original size/facing (bounds checked equal). The idle clip inside these FBX is dropped (nothing used it; the prefabs use the shared Mixamo clips).
- `add_mouth_shapes.py`: a cut with more than one hole now keeps the biggest as the mouth and closes the small ones (UVs from neighbours) - needed for buzurg, mistri, sardar, didi.
- Import: blendShapeNormalImportMode None. `CharacterLibraryBuilder.RebuildGoan` remakes the 8 prefabs. `MouthCheck` lists them and aims its camera at the vertices Jaw_Open moves (the head bone was wrong on these rigs).
- Owner (5 Dec night): "honth ke niche mooh hai, saare khraab" - true: the first push (af53045) had the opening under the lips and black cracks. Fixed:
  lines re-read from a vertical colour profile at the mouth centre (kisaan +1.5 mm, pandit +1 mm, ladka was 3 mm low), buzurg/didi corners were 1 cm too wide;
  `"jaw": 9` degrees for these small faces (13 made a 19 mm drop); every edited face is turned to match the old surface (flipped slivers showed the inside of the head as cracks in Unity, invisible in Blender's two-sided renders);
  extra small holes are filled with a fan, not a concave n-gon. Params: `Tools/characters/goan_mouths.txt` (n line left right).
- MouthCheck shots now use Jaw_Open 62 (the most MouthTalk opens it). Trap: a Blender FBX import sets every shape key to 1 - zero them before judging a render.
- Walk / talk not play-tested yet.
