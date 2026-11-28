# Owner's list, 29 Nov 2026 (~01:30), Chapter 0 after playing it

His words (Hinglish) and what each means. Tick when done and checked.

1. [x] "vignette abhi bhi bahut hain..isko palatne ke baad dikhaa skte hain..pehle sab theek rkho" - no vignette
   before the car flips; it may come in after.
2. [x] "blur htaado har jagah se ..sirf vignette dena in game also" - no blur anywhere (cutscenes, the story blur
   moments, the game's depth of field / motion blur / hunger blur): vignette only.
3. [x] "E dbaake bhaar aane waala 2 baar kyun hua?" - the get-out QTE happened twice.
4. [x] "uske niklte hi blast dikhaao..aag poore me..ragdoll on kro..ya basic giraado" - as soon as he is out: the blast,
   the whole car on fire, he is thrown down (ragdoll or a basic fall).
5. [x] "ambualnce ke frame me starting me jlti hui gaadi me 2 second rukega phir ambuialnce chlegi" - the sirens
   scene opens on the burning car for 2 s, then the ambulance moves.
6. [x] "ambualnce me andr aise lgega ki real ambualnce hai...like + sign something" - a real ambulance inside
   (red cross / star of life, equipment, markings).
7. [x] "next scene click pe kyun start hora? usko 3 second ke gap pe chlaado..neeche likhke bhi aaye hosptial" - the
   next scene must start by itself after 3 s, with "Hospital" written at the bottom.
8. [x] "nurse or doctor ka head rotation camera ki taraf kro..like they are actually talking" - they look at the
   camera (at Nikhil) while they talk. "ye choti choti cheezein khud socha kro" - think of such details myself.
9. [x] "docter elevnlabs se nhi bolra" - the doctor's lines are not the ElevenLabs voice.
10. [x] "uske baad phirse poora blur hai" - the blur after the hospital (see 2).
11. [x] "camera shake kyun krrha player ka" - the player's camera shakes in the game after the cutscenes.
12. [x] "WASD me ek ek krke mid screen pe btaao ki kaise chlna hai..coz starting hai" - teach W, A, S, D one at a
    time in the middle of the screen.
13. [x] "jab tak is intro mission me hai..tbtk driving, maarna..even NPC bnd krdo..area utna hi rkho jitne me kaam
    hai..basically player sirf marker tk hi jaa paaye" - during the intro: no driving, no fighting, no NPCs; only the
    area needed; the player can only go to the marker.
14. [x] "talk animation khraab hai..simple idle dikhaado" - talking people play a simple idle.
15. [x] "interaction ke baad uncle aarpaar chle gye..or mapp road ke upper pe aise hi pahuch gye" - after the talk
    Uncle walked through things and the route went oddly up over the road.
16. [x] "uncle bike pe lejaaye ghr tk. and proper road se..not wierd route...and bethne ka option dena" - Uncle takes
    him home on a bike, on proper roads; a prompt to sit on the bike.
17. [x] "ye hmesha yaad rkhna ki kis mission me kitna restrict krna hai...and cutscene me kitna rkhan hai" - a standing
    rule: each mission states what is allowed and what is locked; each cutscene states what it shows.
18. [x] "camera hmesha main objects pe focus rhega..jaisea ambulance scene me cmamera bahut upr hai..aise hi poore me frame
    check kro" - every shot framed on what matters (the ambulance shot sat too high); check every scene's frames.
19. [x] "camera shake pta lggya..vo cinematic teaser bnaya tha na..uski clips chlri thi maybe..usko bnd kro" - the
    teaser's timelines (CinematicAnimation / MorningShot) were playing in the game and moving the camera: switch off.
20. [x] "bike properly us ghr ke bhaar hi ruke..ye yaad rkhna" - the bike rides all the way and stops right outside the
    house (a rule: a ride ends where it is going, not cut halfway).
21. [x] "bike preview me bike bahut door hai camera se" - the camera behind the bike is too far.
22. [x] "bike sound bhi nhi hai" - the bike has no engine sound.
23. [x] "bike ride lmbi hogi..or skip ka option bhi dedena..jo pahucne se 2 second pehle krdega sbkuch" - a skip that
    jumps to 2 s before arriving.

## Done (29 Nov 2026, ~02:25)

- 1: vignette 0 until the car turns over (StoryDirector.vignette / vignetteFrom; trip 0.22 from the crash)
- 2: no depth of field / motion blur anywhere: StoryCinema, the story blur, GameSettings (every grade), the hunger effect (vignette only)
- 3: QTE: 10 presses, slow decay; when time runs out he gets out anyway - never twice. Play-tested: passed once
- 4: 1.4 s after he is out: a fireball (VehicleDamage.Fireball), five fires along the upturned car, he is thrown 2 m (knocked_down) and lies (death_back). The explosion heard at 62.9 s in Play; the blast's look still to be seen by the owner
- 5: 2.2 s on the burning car (fires, its sounds), then the 108's inside as it pulls away
- 6: red crosses on the back doors, the blue star of life, oxygen cylinders, the monitor's trace, glass cabinets, a drip bag, grab rails, a red-white stripe
- 7: 3 s black with 'Hospital' low on the screen, then his eyes open by themselves; no one-option choice to click
- 8: StoryLook: nurse and doctor look at the camera (his eyes); Uncle and the landlord at Nikhil, Nikhil at them. The neck turns, not the head (turning the head pulled the lips off the teeth)
- 9: measured in Play: the doctor's lines 03 / 04 are the ElevenLabs files and play as loud as the nurse's (0.12-0.18). Asked the owner to listen again
- 10: the hunger effect after the hospital was a priority-40 blur with a swell: blur gone, no swell
- 11: see 19 (the teaser) and the hunger swell (10)
- 12: W, S, A, D one at a time, each a big key in the middle of the screen (StoryUI.Hint), then Shift, the camera, the map, the phone
- 13: StoryRules: no vehicles / boats / passenger seats, no attack / kick / block, the people, traffic, animals, police, incidents and buses off, fed; the intro's way only (the roads' route Lower Mall -> the lake, 7 m); on every chapter mission; cleared at the chapter's end
- 14: the talking clip becomes a plain idle (f_idle / m_idle) everywhere in the bake
- 15: the walk is gone: Uncle rides a bike on the roads (see 16)
- 16: Uncle waits on his bike at the road; 'E: Uncle ke peeche baitho' (middle of the screen); the ride on the roads' route; play-tested: 1521 m, 181 s
- 17: memory feedback_naini_mission_restrictions + docs/STORY.md 'Mission rules'
- 18: every scene's frames at 3 s checked: the ambulance POV now his eyes on the stretcher; tighter on the nurse and the doctor; the landlord's head no longer cut; Nikhil's close-up re-aimed
- 19: CinematicAnimation's director had Play On Awake on (it moved the game's camera): off, Nainital.unity saved (StoryTest.TeaserOff)
- 20: the ride goes all the way and stops at the road outside the house (play-tested: stopped at 1229, 828, -1249). Found: with the traffic switched off the road graph was not found (RoadRoute.ReadyAny ignored an inactive TrafficManager) and the way was a straight line through the houses - fixed
- 21: the camera behind a bike's back seat at 5.5 m (13 m for a bus)
- 22: the bike's engine (eng_bike, pitch with its speed)
- 23: 'Skip: hold Esc' during the ride (Esc does not pause then): a short fade to ~20 m before the stop; play-tested
