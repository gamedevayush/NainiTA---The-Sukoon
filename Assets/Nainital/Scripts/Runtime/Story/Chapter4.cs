using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Chapter 4 - New Friend, New Nights (the bible's section B; own decisions of 4 Dec 2026, the owner corrects later).
    ///   4.1 Night Ride        - at night, Jassi's scooty from above the Mallital ghat along the Lower Mall to Tallital; he sits
    ///                           behind and the talk is spread over the whole way (Ride).
    ///   4.2 Maggi with a View - late afternoon, the scooty up to Lover's Point, down the walk to the real "MAGGI TEA OMLET" shed;
    ///                           he orders, they eat on the landing by it and tell each other about their parents. The same
    ///                           table stands there again in 6.1 (MaggiBench / MaggiSet).
    ///   4.3 Rooftop Nights    - evening at the Lake Breeze Cafe (a real rooftop cannot be walked on): three rounds of
    ///                           remembering Jassi's order; a wrong one is what arrives. Two right: Jassi pays.
    ///   4.4 Back Lanes        - on foot: Bada Bazar, an aunty who still wants her kite back, haggling at the Tibetan Market,
    ///                           the Naina Devi bell, Tashi's momos.
    ///   4.5 Bus Day           - tickets, the bus to the Eco Cave gate, the window-seat quarrel, a photo of Jassi.
    ///   4.6 His Girl          - the bench by the ghat: Himanshi; the running joke for the first time.
    /// Lines: Tools/story/scenes/c4.json. Texts: Tools/story/strings_c4.tsv.
    /// </summary>
    public static class Chapter4
    {
        const string F = "c4", ScootyKey = "jassi_scooty";

        // ------------------------------------------------------------------ places (world x, y, z)
        /// <summary>Between the Mallital ghat and the Lower Mall: Jassi waits here with his scooty.</summary>
        static readonly Vector3 Meet = new Vector3(87f, 748.6f, 79f);
        static readonly Vector3 Tallital = new Vector3(846f, 748f, -1062f);
        static readonly Vector3 LoversPoint = new Vector3(-1419f, 925f, -375f);
        static readonly Vector3 Cafe = new Vector3(650.9f, 754.5f, -340.8f);
        static readonly Vector3 Bazar = new Vector3(-172f, 778f, 202f), Masjid = new Vector3(-140f, 752f, 38f), RunTo = new Vector3(-118f, 751f, -24f),
                                Tibetan = new Vector3(-98f, 749f, -131f), NainaDevi = new Vector3(-57f, 747f, -150f), Momo = new Vector3(-105.2f, 748f, -76.9f);
        static readonly Vector3 BusStop = new Vector3(-150f, 779f, 224f), EcoGate = new Vector3(-936.6f, 851.5f, 181.5f), EcoPhoto = new Vector3(-938.7f, 851.5f, 184.4f);   // under the arch / on the paving before it
        static readonly Vector3 GhatBench = new Vector3(89.7f, 748.4f, 55.5f);

        static PlayerController P => StoryKit.P;
        static Vector3 Me => P ? P.transform.position : Meet;

        /// <summary>The Maggi bench at Lover's Point: the level landing of the walk by the "MAGGI TEA OMLET" shed, 15 m above the
        /// Suicide Point ledge. 4.2 is played here and 6.1 comes back to it.</summary>
        public static Vector3 MaggiBench() => StoryKit.Floor(new Vector3(-1449.3f, 921.2f, -389.9f));
        /// <summary>The way the walk runs there: the two seats face each other along it, the valley on the side.</summary>
        static readonly Vector3 MaggiAlong = new Vector3(-0.993f, 0f, -0.119f);
        /// <summary>The table and its two benches there (gone when the mission ends); returns the middle of the table's top.</summary>
        public static Vector3 MaggiSet(out Vector3 seatA, out Vector3 seatB) => Set(MaggiBench(), MaggiAlong, out seatA, out seatB);

        public static void Build(List<Mission> list)
        {
            list.Add(NightRide());
            list.Add(Maggi());
            list.Add(RooftopNights());
            list.Add(BackLanes());
            list.Add(BusDay());
            list.Add(HisGirl());
        }

        // ------------------------------------------------------------------ shared bits
        /// <summary>Jassi: the one already by the player, else made beside him.</summary>
        static StoryNpc Jassi()
        {
            var n = StoryNpc.Get("jassi");
            bool here = n && !n.GetComponentInParent<VehicleParts>() && StoryKit.Flat(n.transform.position - Me) < 16f;
            return StoryKit.Person(F, "jassi", here ? n.transform.position : StoryKit.Spot(Me, 1.6f), Me);   // (clears his "!", his to the mission)
        }
        static StoryNpc[] With() => new[] { Jassi() };

        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }

        /// <summary>Jassi comes along till the player stands at `to`.</summary>
        static IEnumerator Come(Vector3 to, float radius)
        {
            var j = Jassi();
            j.Follow(P ? P.transform : null);
            while (StoryKit.Flat(Me - to) > radius || (P && P.CurrentMode != PlayerController.Mode.Normal)) yield return null;
            if (j) j.Follow(null);
        }

        const float Top = 0.72f;
        /// <summary>A small wooden table with a bench either side of it along `face`; the seats are the floor under them.</summary>
        static Vector3 Set(Vector3 at, Vector3 face, out Vector3 a, out Vector3 b)
        {
            face.y = 0f; face = face.sqrMagnitude > 1e-4f ? face.normalized : Vector3.forward;
            Vector3 side = new Vector3(face.z, 0f, -face.x);
            a = at - face * 0.74f; b = at + face * 0.74f;
            StoryKit.Box(at + Vector3.up * (Top - 0.05f), new Vector3(0.82f, 0.05f, 0.56f), face, Pal.WoodLight);
            foreach (float s in new[] { -0.34f, 0.34f }) StoryKit.Box(at + side * s, new Vector3(0.07f, Top - 0.05f, 0.4f), face, Pal.WoodDark);
            foreach (var seat in new[] { a, b })
            {
                StoryKit.Box(seat + Vector3.up * 0.38f, new Vector3(0.86f, 0.05f, 0.3f), face, Pal.WoodLight);
                foreach (float s in new[] { -0.36f, 0.36f }) StoryKit.Box(seat + side * s, new Vector3(0.06f, 0.38f, 0.26f), face, Pal.WoodDark);
            }
            return at + Vector3.up * Top;
        }

        /// <summary>A plate (and a cup) on a table's top.</summary>
        static void Plate(Vector3 top, int food, bool cup)
        {
            if (!GameAssets.AtlasMaterial) return;
            var mb = new MeshBuilder();
            Vector2 white = Atlas.SolidUV(Pal.ShirtWhite);
            mb.Cylinder(Vector3.zero, 0.12f, 0.11f, 0.015f, 14, white, true);
            mb.Cylinder(new Vector3(0f, 0.015f, 0f), 0.09f, 0.07f, 0.03f, 12, Atlas.SolidUV(food), true);
            if (cup) mb.Cylinder(new Vector3(0.18f, 0f, 0.04f), 0.04f, 0.035f, 0.09f, 10, white, true);
            var go = StoryKit.Keep(new GameObject("Story: plate"));
            go.transform.position = top + Vector3.up * 0.01f;
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("Story plate");
            go.AddComponent<MeshRenderer>().sharedMaterial = GameAssets.AtlasMaterial;
        }

        static void StandUp() { if (P && P.CurrentMode == PlayerController.Mode.Seated) P.StandUp(); }
        static void FreeInput() => GameInput.UiBlocking = FrontEnd.MenuOpen;

        /// <summary>Jassi's scooty with him behind, to the road by `place`. Each line comes at its share of the way (0..1), so the
        /// talk lasts the whole ride; a fall costs a word from him, then they get on again.</summary>
        static CoStep Ride(string text, Vector3 from, Vector3 place, params (float at, string line)[] talk)
        {
            StoryRide r = null;
            Vector3 stop = place;
            float share = 0f;
            var step = StoryKit.Do(text, Run, () => r == null || !r.Alive ? (Vector3?)null : r.Driven ? stop : r.Pos);
            step.progress01 = () => share;
            return step;

            IEnumerator Run(CoStep st)
            {
                r = StoryRide.Scooty(ScootyKey, from);
                StoryKit.OnlyThis(r);   // Jassi rides behind on this one
                share = 0f;
                var j = Jassi();
                stop = Chapter2.StopFor(place).road;
                float way = 0f, away = 0f, quiet = 0f;
                bool aboard = false, fell = false;
                int next = 0;
                while (true)
                {
                    if (r == null || !r.Alive) { st.fail = "Jassi ki scooty nahi rahi"; yield break; }
                    if (!j) { st.fail = "Jassi peeche chhoot gaya"; yield break; }
                    if (r.Driven)
                    {
                        away = 0f;
                        st.text = text;
                        if (!aboard)
                        {
                            aboard = true;
                            j.Follow(null);
                            r.Board(j);
                            if (way < 1f) way = Mathf.Max(60f, StoryKit.Flat(stop - r.Pos));
                        }
                        float left = StoryKit.Flat(stop - r.Pos);
                        share = Mathf.Max(share, Mathf.Clamp01(1f - left / way));
                        quiet = StoryVoice.Speaking ? 0f : quiet + Time.deltaTime;
                        if (next < talk.Length && share >= talk[next].at && quiet > 0.8f)
                        {
                            quiet = 0f;
                            StoryMissions.Run(StoryKit.Say(F, talk[next++].line));
                        }
                        if (left < 16f && r.Speed < 1.2f) break;
                    }
                    else
                    {
                        st.text = "Jassi ki scooty pe baitho";
                        if (aboard)
                        {
                            aboard = false;
                            r.Leave(j);
                            var br = r.go ? r.go.GetComponent<BikeRide>() : null;
                            if (!fell && br && br.Crashed) { fell = true; StoryMissions.Run(StoryKit.Say(F, "crash")); }
                        }
                        if (P && !j.Following) j.Follow(P.transform);
                        away = StoryKit.Flat(Me - r.Pos) > 110f ? away + Time.deltaTime : 0f;
                        if (away > 12f) { st.fail = "Jassi aur scooty peeche chhoot gaye"; yield break; }
                    }
                    yield return null;
                }
                // what is left of the talk, standing there
                while (StoryVoice.Speaking) yield return null;
                while (next < talk.Length) yield return StoryKit.Say(F, talk[next++].line);
                share = 1f;
                r.Leave(j);
                yield return StoryKit.GetOff();
            }
        }

        // ================================================================== 4.1 Night Ride
        static Mission NightRide()
        {
            var m = StoryKit.New("s4_1", "Night Ride", StoryKit.Spot(Meet), "Raat ka Nainital, Jassi ki scooty pe", "Raat mein ye shehar tum dono ka hai");
            StoryKit.Host("s4_1", F, "jassi");
            StoryKit.Hours("s4_1", 19f, 2f, "Jassi ki raat waali scooty");
            StoryKit.Call("s3_2", F, new[] { "call_41" }, "Agla: Jassi - Mallital ghat ke upar, raat ko", "Next: Jassi - above the Mallital ghat, at night");
            m.steps.Add(StoryKit.Card("New Friend, New Nights", "New Friend, New Nights", F, "n4"));
            m.steps.Add(StoryKit.Talk(F, "Mallital, raat", () => { var j = Jassi(); if (j) StoryKit.Glow(j.transform.position + j.transform.forward * 1.1f + j.transform.right * 0.9f); return j; }, "a1", "nik_a1", "a2"));
            m.steps.Add(Ride("Lower Mall se Tallital chalo", Meet, Tallital,
                             (0.03f, "r1"), (0.10f, "r2"), (0.28f, "r3"), (0.42f, "r4"), (0.46f, "r5"), (0.50f, "r6"), (0.74f, "r7")).Check());
            // he lives close by: the scooty stays with the player for the way home
            m.steps.Add(StoryKit.Talk(F, "Tallital, jheel ke kinaare", Jassi, "a_end", "a_home"));
            m.steps.Add(StoryKit.Do("", WalksHome));
            return m;
        }

        static IEnumerator WalksHome(CoStep st)
        {
            Jassi().WalkTo(StoryKit.Spot(Me, 16f));
            yield return Wait(0.6f);
        }

        // ================================================================== 4.2 Maggi with a View
        static Mission Maggi()
        {
            var m = StoryKit.New("s4_2", "Maggi with a View", StoryKit.Spot(Meet), "Lovers Point pe Nainital ki sabse acchi Maggi", "Ab Jassi sab jaanta hai");
            StoryKit.Host("s4_2", F, "jassi");
            StoryKit.Hours("s4_2", 14f, 18f, "Jassi ki Maggi");
            StoryKit.Call("s4_1", F, new[] { "call_42" }, "Agla: Jassi ke saath Maggi - Mallital ghat ke upar", "Next: Maggi with Jassi - above the Mallital ghat");
            m.onEnd += ok => StandUp();
            m.steps.Add(StoryKit.Talk(F, "Mallital", Jassi, "w0"));
            m.steps.Add(Ride("Scooty se Lovers Point chalo", Meet, LoversPoint,
                             (0.02f, "w1"), (0.06f, "w2"), (0.09f, "w3"), (0.42f, "w4"), (0.72f, "w5"), (0.76f, "w6"), (0.79f, "w7")).Check());
            m.steps.Add(StoryKit.Walk("Seedhiyan utarkar Maggi ki dukaan tak jaao", MaggiBench(), 6f, With));
            m.steps.Add(StoryKit.Do("Maggi order karo", Order, () => Chacha().transform.position).Check());
            m.steps.Add(StoryKit.Do("", MaggiTalk));
            return m;
        }

        /// <summary>The man of the Maggi shed, on his step by the walk.</summary>
        static StoryNpc Chacha()
        {
            var n = StoryNpc.Get("chacha");
            return n ? n : StoryKit.Person(F, "chacha", new Vector3(-1444.6f, 921f, -390.6f), new Vector3(-1444.6f, 921f, -385f));
        }

        static IEnumerator Order(CoStep st)
        {
            var c = Chacha();
            yield return StoryKit.Press(c.transform.position, "Maggi order karo", 2.6f);
            int got = 0;
            yield return StoryKit.Ask("Kaunsi Maggi?", "Which Maggi?", k => got = k,
                                      ("Saadi", "Plain"), ("Makkhan waali", "With butter"), ("Double mirch", "Double chilli"));
            yield return StoryKit.Say(F, got == 0 ? "o_plain" : got == 1 ? "o_butter" : "o_mirch");
        }

        static IEnumerator MaggiTalk(CoStep st)
        {
            Vector3 a = Vector3.zero, b = Vector3.zero;
            yield return StoryKit.Black(() =>
            {
                Vector3 top = MaggiSet(out a, out b);
                Plate(top - MaggiAlong * 0.15f, Pal.JacketYellow, true);
                Plate(top + MaggiAlong * 0.15f, Pal.JacketYellow, true);
                StoryKit.SeatPlayer(a, b);
                StoryKit.Seat(Jassi(), b, a);
            });
            yield return StoryKit.TalkNow(F, "Lovers Point", null, "m1", "m2", "m3", "m4", "m5", "m6", "m7");
            PlayerStats.Eat(0.35f, 12f);
            GameEvents.RaiseAte();
            // the ride home is cut: back above the ghat
            yield return StoryKit.Later("Thodi der baad, Mallital", "A little later, Mallital", () =>
            {
                StandUp();
                if (P) SaveGame.Place(P, StoryKit.Spot(Meet) + Vector3.up * 0.1f, 200f);
            });
        }

        // ================================================================== 4.3 Rooftop Nights
        static Mission RooftopNights()
        {
            var m = StoryKit.New("s4_3", "Rooftop Nights", StoryKit.Spot(Cafe, 2.5f), "Lake Breeze Cafe mein Jassi ki party", "Bahut dino baad tum khul ke hanse");
            StoryKit.Host("s4_3", F, "jassi");
            StoryKit.Hours("s4_3", 18f, 23f, "Jassi ki party");
            StoryKit.Call("s4_2", F, new[] { "call_43" }, "Agla: Jassi ki party - Lake Breeze Cafe, Mall Road", "Next: Jassi's party - the Lake Breeze Cafe, Mall Road");
            m.onEnd += ok => { StandUp(); FreeInput(); };
            int round = 0, right = 0;
            var party = StoryKit.Do("Jassi ka order yaad rakho", Party);
            party.progress = () => round > 0 ? Loc.F("({0} sahi)", right) : "";
            party.progress01 = () => round / 3f;
            m.steps.Add(party);
            return m;

            IEnumerator Party(CoStep st)
            {
                round = right = 0;
                Vector3 a = Vector3.zero, b = Vector3.zero, top = Vector3.zero;
                yield return StoryKit.Black(() =>
                {
                    CafeSeats(out a, out b, out top);
                    StoryKit.SeatPlayer(a, b);
                    StoryKit.Seat(Jassi(), b, a);
                    Music(top + Vector3.up * 1.5f);
                });
                yield return StoryKit.TalkNow(F, "Lake Breeze Cafe, Mall Road", null, "c1");
                string[] say = { "ord1", "ord2", "ord3" };
                int[] answer = { 0, 1, 1 };
                var options = new[]
                {
                    new[] { ("Do momo, ek chai", "Two momos, one tea"), ("Ek momo, do chai", "One momo, two teas"), ("Do momo, do chai", "Two momos, two teas") },
                    new[] { ("Teen chai, ek Maggi, mirch waale momo", "Three teas, one Maggi, momos with chilli"), ("Teen chai, ek Maggi, bina mirch ke momo", "Three teas, one Maggi, momos without chilli"),
                            ("Ek chai, teen Maggi, bina mirch ke momo", "One tea, three Maggis, momos without chilli") },
                    new[] { ("Coffee pehle, phir do momo, phir Maggi", "Coffee first, then two momos, then Maggi"), ("Maggi pehle, phir ek coffee aur do momo", "Maggi first, then one coffee and two momos"),
                            ("Maggi pehle, phir do coffee aur ek momo", "Maggi first, then two coffees and one momo") },
                };
                // what he ordered is what arrives: its own answer from Jassi, and too much (or too little) on the table
                string[][] wrong = { new[] { null, "bad1a", "bad1b" }, new[] { "bad2a", null, "bad2b" }, new[] { "bad3a", null, "bad3b" } };
                int[][] plates = { new[] { 2, 1, 2 }, new[] { 3, 3, 7 }, new[] { 3, 3, 2 } };
                for (int i = 0; i < 3; i++)
                {
                    GameInput.UiBlocking = true;   // (a step would stand him up)
                    yield return StoryKit.Say(F, say[i]);
                    GameEvents.ShowToast(Loc.L("Waiter aa raha hai...", "The waiter's coming..."), 1.6f);
                    yield return Wait(1.8f);
                    int got = 0;
                    yield return StoryKit.Ask("Waiter: kya laaun?", "Waiter: what will it be?", k => got = k, options[i]);
                    GameInput.UiBlocking = true;
                    round = i + 1;
                    bool ok = got == answer[i];
                    if (ok) right++;
                    int n = plates[i][Mathf.Clamp(got, 0, 2)];
                    Vector3 across = (b - a).normalized, side = new Vector3(across.z, 0f, -across.x);
                    for (int k = 0; k < n; k++)
                        Plate(top + side * ((k % 3 - 1) * 0.2f) + across * ((k / 3 - 1) * 0.14f) + Vector3.up * (0.05f * i),
                              k % 2 == 0 ? Pal.JacketYellow : Pal.WoodLight, k == 0);
                    yield return StoryKit.Say(F, ok ? "good" + (i + 1) : wrong[i][got]);
                }
                PlayerStats.Eat(0.3f, 8f);
                GameEvents.RaiseAte();
                bool free = right >= 2;
                yield return StoryKit.Say(F, free ? "bill_j" : "bill_n");
                if (!free)
                {
                    int bill = Mathf.Min(150, GameState.Money);
                    if (bill > 0 && GameState.TrySpend(bill)) GameEvents.ShowToast(Loc.L("Party ka bill tumne diya", "You paid for the party"), 2.5f);
                }
                FreeInput();
                yield return StoryKit.TalkNow(F, null, null, "c2", "nik_c2");
                StandUp();
            }
        }

        /// <summary>Two seats face to face at the Lake Breeze Cafe's own tables (a townsperson there goes home), else a table of ours.</summary>
        static void CafeSeats(out Vector3 a, out Vector3 b, out Vector3 top)
        {
            foreach (var r in Restaurant.All)
            {
                if (!r || r.title != "Lake Breeze Cafe") continue;
                for (int i = 0; i < r.seats.Length; i++)
                    for (int k = i + 1; k < r.seats.Length; k++)
                    {
                        var s = r.seats[i]; var t = r.seats[k];
                        if (!s || !t || !s.table || s.table != t.table) continue;
                        foreach (var x in new[] { s, t }) if (x.diner) { UnityEngine.Object.Destroy(x.diner); x.diner = null; }
                        a = s.transform.position - Vector3.up * 0.05f;
                        b = t.transform.position - Vector3.up * 0.05f;
                        top = s.table.position;
                        return;
                    }
            }
            Vector3 at = StoryKit.Spot(Cafe, 3f);
            top = Set(at, Vector3.right, out a, out b);
        }

        static AudioClip tune;
        /// <summary>The cafe's evening music: a soft four-bar loop made here (no file, no licence).</summary>
        static void Music(Vector3 at)
        {
            if (!tune)
            {
                const int rate = 22050;
                const float beat = 60f / 84f;
                float[][] chord =
                {
                    new[] { 220f, 261.63f, 329.63f, 392f }, new[] { 174.61f, 220f, 261.63f, 329.63f },
                    new[] { 196f, 261.63f, 329.63f, 392f }, new[] { 196f, 246.94f, 293.66f, 392f },
                };
                var d = new float[(int)(rate * beat * 16f)];
                var rnd = new System.Random(7);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)rate;
                    int bar = Mathf.Min(3, (int)(t / (beat * 4f)));
                    float inBar = t - bar * beat * 4f, inBeat = t % beat, inHalf = t % (beat * 0.5f);
                    float pad = 0f, env = Mathf.Clamp01(inBar * 3f) * Mathf.Clamp01((beat * 4f - inBar) * 4f);
                    foreach (float f in chord[bar]) pad += Mathf.Sin(2f * Mathf.PI * f * t);
                    float note = chord[bar][(int)(inBar / (beat * 0.5f)) % 4] * 2f;
                    float pluck = Mathf.Sin(2f * Mathf.PI * note * t) * Mathf.Exp(-7f * inHalf);
                    int b = (int)(inBar / beat);
                    float kick = b % 2 == 0 ? Mathf.Sin(2f * Mathf.PI * (48f + 70f * Mathf.Exp(-28f * inBeat)) * inBeat) * Mathf.Exp(-11f * inBeat) : 0f;
                    float hat = ((float)rnd.NextDouble() * 2f - 1f) * Mathf.Exp(-70f * inHalf);
                    d[i] = Mathf.Clamp(pad * 0.045f * env + pluck * 0.09f + kick * 0.28f + hat * 0.035f, -0.9f, 0.9f);
                }
                tune = AudioClip.Create("cafe evening", d.Length, 1, rate, false);
                tune.SetData(d, 0);
            }
            var go = StoryKit.Keep(new GameObject("Story: cafe music"));
            go.transform.position = at;
            var src = go.AddComponent<AudioSource>();
            src.clip = tune; src.loop = true; src.spatialBlend = 0.85f; src.minDistance = 4f; src.maxDistance = 45f; src.dopplerLevel = 0f;
            src.volume = 0.35f * GameSettings.Master;
            src.Play();
        }

        // ================================================================== 4.4 Back Lanes
        static bool rung;
        static void OnRung(TempleBell b) => rung = true;
        static TempleBell bell;

        static Mission BackLanes()
        {
            var m = StoryKit.New("s4_4", "Back Lanes", StoryKit.Spot(Bazar), "Jassi ke saath galiyon waala Nainital", "Ab tum galiyan bhi jaante ho");
            StoryKit.Host("s4_4", F, "jassi");
            StoryKit.Hours("s4_4", 9f, 18f, "Bazaar ki galiyan");
            StoryKit.Call("s4_3", F, new[] { "call_44" }, "Agla: Jassi - Bada Bazar", "Next: Jassi - Bada Bazar");
            m.onBegin += step => { rung = false; TempleBell.Rung += OnRung; };
            m.onEnd += ok => TempleBell.Rung -= OnRung;
            m.steps.Add(StoryKit.Talk(F, "Bada Bazar", Jassi, "l1", "l2"));
            m.steps.Add(StoryKit.Walk("Jassi ke saath galiyon mein chalo", StoryKit.Spot(Masjid), 8f, With, F, "t1", "t2", "t3"));
            m.steps.Add(StoryKit.Do("Aunty se bhaago!", Kite, () => StoryKit.Spot(RunTo)).Check());
            m.steps.Add(StoryKit.Do("Tibetan Market mein topi ka mol-bhaav karo", Haggle, () => StoryKit.Spot(Tibetan)).Check());
            m.steps.Add(StoryKit.Do("Naina Devi ka ghanta bajao", Bell, BellAt).Check());
            m.steps.Add(StoryKit.Do("Tashi ke momo khao", Momos, () => StoryKit.Spot(Momo, 2f)).Check());
            return m;
        }

        /// <summary>The aunty whose kite he lost ten years ago: she runs after them; a sprint gets away dry.</summary>
        static IEnumerator Kite(CoStep st)
        {
            Jassi().Follow(P ? P.transform : null);
            Vector3 home = StoryKit.Spot(Me - (P ? P.transform.forward : Vector3.forward) * 9f);
            var aunty = StoryKit.Person(F, "neha", home, Me);
            yield return StoryKit.Say(F, "aunty1");
            if (aunty && P) aunty.Follow(P.transform);
            StoryMissions.Run(StoryKit.Say(F, "run1"));
            Vector3 goal = StoryKit.Spot(RunTo);
            for (float t = 0f; t < 40f && StoryKit.Flat(Me - goal) > 7f; t += Time.deltaTime) yield return null;
            bool dry = !aunty || StoryKit.Flat(aunty.transform.position - Me) > 8f;
            if (!dry) GameEvents.RaiseSplash(Me);
            if (aunty) { aunty.Follow(null); aunty.WalkTo(home); }
            while (StoryVoice.Speaking) yield return null;
            yield return StoryKit.Say(F, dry ? "run_ok" : "run_wet");
        }

        static IEnumerator Haggle(CoStep st)
        {
            yield return Come(StoryKit.Spot(Tibetan), 5f);
            yield return StoryKit.Say(F, "l3");
            int got = 0;
            yield return StoryKit.Ask("Topi ka kya doge?", "What will you give for the cap?", k => got = k,
                                      ("Paanch sau, jo maanga", "Five hundred, as asked"), ("Do sau, bas", "Two hundred, that's it"), ("Pachaas, final", "Fifty, final"));
            int pay = Mathf.Min(got == 0 ? 500 : got == 1 ? 200 : 0, GameState.Money);
            if (pay > 0 && GameState.TrySpend(pay)) GameEvents.ShowToast(Loc.L("Topi kharid li", "Bought the cap"), 2f);
            yield return StoryKit.Say(F, got == 0 ? "h_full" : got == 1 ? "h_mid" : "h_low");
        }

        /// <summary>The temple's big bell when the built world has it, else the court by the temple.</summary>
        static Vector3? BellAt()
        {
            if (!bell)
            {
                float best = 80f;
                foreach (var b in UnityEngine.Object.FindObjectsByType<TempleBell>(FindObjectsSortMode.None))
                {
                    float d = StoryKit.Flat(b.transform.position - NainaDevi) - (b.big ? 20f : 0f);
                    if (d < best) { best = d; bell = b; }
                }
            }
            return bell ? bell.Point : StoryKit.Spot(NainaDevi);
        }

        static IEnumerator Bell(CoStep st)
        {
            Vector3 at = BellAt() ?? NainaDevi;
            yield return Come(at, 7f);
            yield return StoryKit.Say(F, "l4");
            yield return StoryKit.Say(F, "nik_l4");
            if (bell) { rung = false; while (!rung && bell) yield return null; }
            else
            {
                yield return StoryKit.Press(at, "Ghanta bajao", 3f);
                var am = AudioManager.Instance;
                if (am) { var c = am.Clip("temple_bell"); am.PlayAt(c ? c : AudioSynth.Bell(), at + Vector3.up * 2f, 1f, 0.92f, 140f); }
            }
            yield return Wait(2.2f);   // the sound first, then him
            yield return StoryKit.Say(F, "nik_l5");
        }

        static IEnumerator Momos(CoStep st)
        {
            Vector3 at = StoryKit.Spot(Momo, 2f);
            yield return Come(at, 5f);
            yield return StoryKit.Press(at, "Momo khao", 5f);
            PlayerStats.Eat(0.25f, 8f);
            GameEvents.RaiseAte();
            yield return StoryKit.TalkNow(F, "Tashi Momo Corner", Jassi(), "l6");
        }

        // ================================================================== 4.5 Bus Day
        static Mission BusDay()
        {
            var m = StoryKit.New("s4_5", "Bus Day", StoryKit.Spot(BusStop), "Jassi ke saath bus se Eco Cave", "Khidki waali seat ka jhagda abhi baaki hai");
            StoryKit.Host("s4_5", F, "jassi");
            StoryKit.Hours("s4_5", 9f, 17f, "Eco Cave ki bus");
            StoryKit.Call("s4_4", F, new[] { "call_45" }, "Agla: bus - BD Pandey Hospital ke saamne", "Next: the bus - outside BD Pandey Hospital");
            m.onEnd += ok => PhotoOff();
            m.steps.Add(StoryKit.Talk(F, "Mallital", Jassi, "b0"));
            m.steps.Add(StoryKit.Do("Bus ka ticket lo", Ticket, () => StoryKit.Spot(BusStop, 3f)));
            m.steps.Add(StoryKit.Do("", BusRide).Check());
            m.steps.Add(StoryKit.Do("Jassi ki photo lo", Picture, () => StoryKit.Floor(EcoPhoto)).Check());
            return m;
        }

        static IEnumerator Ticket(CoStep st)
        {
            yield return StoryKit.Press(StoryKit.Spot(BusStop, 3f), "Ticket lo", 3f);
            int fare = Mathf.Min(20, GameState.Money);
            if (fare > 0) GameState.TrySpend(fare);
            GameEvents.ShowToast(Loc.L("Bus ke do ticket liye", "Bought two bus tickets"), 2f);
        }

        static IEnumerator BusRide(CoStep st)
        {
            yield return StoryBus.Ride(BusStop, EcoPhoto, With(), F, "b1", "b2", "b3", "b4", "b5", "b6");
        }

        static IEnumerator Picture(CoStep st)
        {
            var j = Jassi();
            while (StoryKit.Flat(Me - EcoPhoto) > 9f) { if (P && !j.Following) j.Follow(P.transform); yield return null; }
            // Jassi under the gate's arch, the player on the paving in front of it
            yield return StoryKit.Black(() =>
            {
                j = StoryKit.Person(F, "jassi", EcoGate, EcoPhoto);
                if (P) SaveGame.Place(P, StoryKit.Floor(EcoPhoto) + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.ProjectOnPlane(EcoGate - EcoPhoto, Vector3.up)).eulerAngles.y);
            });
            yield return StoryKit.Say(F, "b7");
            bool good = false;
            yield return Photo(j, g => good = g);
            if (!good)
            {
                yield return StoryKit.Say(F, "b8");
                yield return Photo(j, g => good = g);
            }
            yield return StoryKit.Say(F, good ? "b9" : "b8b");
            yield return StoryKit.Say(F, "b10");
        }

        static bool photoOn;
        static GameObject photoUi;

        /// <summary>Everything the photo took over, given back (also when the mission is cut short).</summary>
        static void PhotoOff()
        {
            if (photoUi) UnityEngine.Object.Destroy(photoUi);
            photoUi = null;
            if (!photoOn) return;
            photoOn = false;
            var gc = ThirdPersonCamera.Instance;
            if (gc) { gc.enabled = true; gc.SnapBehind(); }
            if (HUD.Instance) HUD.Instance.SetAlpha(1f);
            StoryUI.Ensure().Hint(null, null);
            FreeInput();
        }

        /// <summary>A photo of `who` through an unsteady hand: the frame drifts, E (a tap on a phone) takes it. `got`: was he
        /// in the middle?</summary>
        static IEnumerator Photo(StoryNpc who, Action<bool> got)
        {
            var cam = Camera.main;
            if (!cam || !P || !who) { got(true); yield break; }
            photoOn = true;
            var gc = ThirdPersonCamera.Instance;
            if (gc) gc.enabled = false;
            GameInput.UiBlocking = true;
            if (HUD.Instance) HUD.Instance.SetAlpha(0f);
            var canvas = UiKit.Canvas("Photo", 840);
            photoUi = canvas.gameObject;
            UiKit.EnsureEventSystem(canvas.transform);
            bool tap = false;
            var touch = UiKit.FullImg("Tap", canvas.transform, new Color(0f, 0f, 0f, 0f));
            touch.raycastTarget = true;
            var tb = touch.gameObject.AddComponent<TapButton>();
            tb.pressScale = 1f;
            tb.onClick = () => tap = true;
            Vector2 mid = new Vector2(0.5f, 0.5f);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sy in new[] { -1f, 1f })
                {
                    UiKit.Img("Corner", canvas.transform, mid, mid, new Vector2(sx * 190f, sy * 330f), new Vector2(90f, 6f), Color.white);
                    UiKit.Img("Corner", canvas.transform, mid, mid, new Vector2(sx * 232f, sy * 288f), new Vector2(6f, 90f), Color.white);
                }
            var flash = UiKit.FullImg("Flash", canvas.transform, new Color(1f, 1f, 1f, 0f));
            flash.raycastTarget = false;
            StoryUI.Ensure().Hint(GameInput.TouchUI ? "" : GameInput.KeyName("E"), Loc.L("Jassi beech mein aaye tab photo lo", "Take it when Jassi is in the middle"));
            Vector3 eye = P.transform.position + Vector3.up * 1.6f;
            float off = 99f, pose = 0f;
            string[] poses = { "Wave", "Nod", "Yell", "Wave" };
            int n = 0;
            for (float t = 0f; t < 30f; t += Time.deltaTime)
            {
                if (!who || !cam) break;
                Vector3 dir = who.transform.position + Vector3.up * 1.2f - eye;
                off = Mathf.Sin(t * 1.7f) * 12f + Mathf.Sin(t * 0.83f + 1f) * 4f;
                cam.transform.SetPositionAndRotation(eye + dir.normalized * 0.4f, Quaternion.LookRotation(dir) * Quaternion.Euler(Mathf.Sin(t * 1.1f) * 1.6f, off, 0f));
                cam.fieldOfView = 34f;
                if (t >= pose) { pose = t + 2.4f; if (who.rig) who.rig.PlayGesture(poses[n++ % poses.Length], 1.8f); }
                if (t > 0.7f && (tap || GameInput.InteractPressed)) break;
                yield return null;
            }
            StoryUI.Ensure().Hint(null, null);
            if (AudioManager.Instance) AudioManager.Instance.Click();
            Haptics.Success();
            for (float t = 1f; t > 0f; t -= Time.deltaTime / 0.45f) { if (flash) flash.color = new Color(1f, 1f, 1f, t); yield return null; }
            if (flash) flash.color = new Color(1f, 1f, 1f, 0f);
            yield return Wait(0.8f);   // the picture as it came out
            PhotoOff();
            got(Mathf.Abs(off) < 4.5f);
        }

        // ================================================================== 4.6 His Girl
        static Mission HisGirl()
        {
            var m = StoryKit.New("s4_6", "His Girl", StoryKit.Spot(GhatBench, 1.8f), "Jassi ko ek zaroori baat karni hai", "Kal teeno Khurpatal jaoge");
            StoryKit.Host("s4_6", F, "jassi");
            StoryKit.Hours("s4_6", 16f, 21f, "Jassi, ghat ki bench");
            StoryKit.Call("s4_5", F, new[] { "call_46" }, "Agla: Jassi - ghat ki bench, shaam ko", "Next: Jassi - the bench by the ghat, in the evening");
            m.onEnd += ok => StandUp();
            m.steps.Add(StoryKit.Do("", BenchTalk));
            return m;
        }

        /// <summary>Side by side on the real bench by the ghat (both half turned to each other), the lake in front of them.</summary>
        static IEnumerator BenchTalk(CoStep st)
        {
            Vector3 a = Vector3.zero, b = Vector3.zero, f = Vector3.zero;
            yield return StoryKit.Black(() =>
            {
                Bench near = null; float best = 14f;
                foreach (var x in UnityEngine.Object.FindObjectsByType<Bench>(FindObjectsSortMode.None))
                {
                    if (!x || !x.seat) continue;
                    float d = StoryKit.Flat(x.transform.position - GhatBench);
                    if (d < best) { best = d; near = x; }
                }
                if (near)
                {
                    Vector3 s = near.seat.position - Vector3.up * 0.05f, r = near.seat.right;
                    a = s + r * 0.42f; b = s - r * 0.42f;
                    f = near.seat.forward * 0.9f;   // both half turned to each other
                }
                else Set(StoryKit.Spot(GhatBench), Vector3.right, out a, out b);
                StoryKit.SeatPlayer(a, b + f);
                StoryKit.Seat(Jassi(), b, a + f);
            });
            yield return StoryKit.TalkNow(F, "Mallital ghat, shaam", null, "g1", "g2", "g3", "g4", "g5", "g6", "g7", "g8", "g9");
            StandUp();
        }
    }
}
