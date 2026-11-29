# Owner's list, 29 Nov 2026 (evening) - after playing Chapter 0 and mission 1.1

Order: bugs first, then the story flow, then Napido. Tick when done AND play-tested.

## Urgent (his second message, 29 Nov night) - fixed in code, compile-checked, NOT play-tested (he has the editor)
- [x] U1. No main menu at Play: PlayTest's nt_skip_menu switch was left on (my test's Play was taken over by hand, no
      snapshot, TestSave returned early). Deleted from the registry; TestSave now always clears its switches.
- [x] U2. New Game showed the Mall Road fly-in before the intro: FrontEnd.StartPlaying(newGame) now skips the fly-in, keeps
      black till the prologue's scene has begun, then lifts.
- [x] U3. Every story face had its mouth open till its first line: the 10 story prefabs carried the mouth shapes at 100;
      set to 0, and CharacterLibraryBuilder zeroes them on every rebuild.
- [x] U4. Weird moving shadows inside the ambulance: the inside set no longer receives sun shadows; its lamp a bit brighter.

## Bugs
- [x] B1 (code). After dropping the tourist at the hotel the auto vanished and the tourist stayed in the sitting pose,
      sliding along while seated (mission passed anyway).
- [x] B2 (code). Driving test: the test car spawned is dropped from above and damaged on landing - place it properly on the ground.
- [~] B3 (code; the route search to Sariyatal still to be seen working - it fell back to a straight line once). Driving test route: towards **Sariyatal** (not Khurpatal) in BOTH tests, the nearest route, and the route drawn
      on the map (navigation) so he follows it.

## Story flow
- [x] S1 (code + voices). ~10 s after a mission passes: a phone call. After Chapter 0: "I told the hotel man (Sharma ji) about you - go
      see him and learn some work". After every mission: a short hint where the next one is and what it is.
- [x] S2 (code). The M icons open slowly, one by one, as he explores / progresses (not all at once).
- [x] S3 (code + voices). Chapter 0, the strange man taking him home on his bike: they talk on the way (GTA-style driving talk): Nainital,
      what jobs there are, "you can always stay in this house". After a few lines the player gets 3 questions:
      "How far is the house?" / "Who are you?" / "How do you know about my mummy-papa?" - the strange man has an answer
      for each (write good ones); no new question until the answer has finished.
- [x] S4 (code). On arrival, inside the house: a spinning save icon and GTA-style save slots; the game saves.
- [x] S5 (code + Bunty's 'cut' line re-voiced). Rental customers (1.2 and the repeat job) are NOT at the shop: they stand at the bus stand or another random
      place; ask what they want, check the DL etc., bring them to the rental shop - then the commission.

## Napido Ride App (phone) - like Rapido
- [x] N1 (code). Always on the phone: book a ride any time. Pick point + drop point -> a price per vehicle:
      tirri (1 seat), auto (3), cab (4), SUV. The vehicle comes, he gets in, it drops him, money cut (UPI before or after).
      Autos / tirri / cabs always take the shortest way. A radio option in the ride.
- [~] N2 (code: the schedule page + the per-km fare; the AC bus booked per seat is NOT done). Buses: NOT booked - the timing / schedule shown (asks pickup / drop). Fare basic, by km from where he got on to
      where he got off. AC bus: booked in Napido per seat, costlier, picks up / drops at its times, can be late in jams.
- [x] N3 (code). No hard-coded autos in missions (the J "call an auto" of 29 Nov goes): a far mission place suggests "book a
      ride on Napido" instead.

## Done earlier today (local, not pushed)
- RTO token 4 s a number, a missed number once; car retest skips the rules; intro fine Rs 100 (fine_first line +
  voice); Bunty's bonus tops up to Rs 600; Jheel Darshan sign above the awnings, ARTO board on poles.
- Touch: J has no touch button - Napido replaces J for the phone.
