using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Chapter 6 - The Break, its first night (bible section B; lines: Tools/story/scenes/c6.json):
    ///   6.1 Breaking Point - Himanshi phones; Jassi sits drunk at the Maggi bench at Lover's Point (4.2's place) and goes for
    ///       Nikhil. Twelve swings to give way to, each with its tell (Jassi draws back to one side, a word and a key say where
    ///       to go); Nikhil never hits back. Five hits taken = he is down, again from the fight. At the end he catches Jassi.
    ///   6.2 The Edge - follows in black, all scene: he walks on alone, hears his parents, stops at the board; Uncle calls him
    ///       away from there, talks him round and sends him home. Nothing to play, nothing shown of any harm.
    /// The other five missions of the chapter (6.3-6.7) are Chapter6b.
    /// </summary>
    public static class Chapter6
    {
        const string File = "c6";
        static PlayerController P => PlayerController.Instance;
        static readonly Vector3 LoversPoint = new Vector3(-1419f, 925f, -375f), EdgeBoard = new Vector3(-1463f, 913f, -401f);

        public static void Build(List<Mission> list)
        {
            list.Add(BreakingPoint());
            list.Add(Edge());
            StoryKit.Call("s5_2", File, new[] { "call_6_1a", "call_6_1b" }, "Agla: Lovers Point - raat ko", "Next: Lovers Point - at night");
            StoryKit.Hours("s6_1", 20f, 3f, "Lovers Point");
            StoryKit.Host("s6_1", File, "himanshi");
        }

        // ================================================================== 6.1 Breaking Point
        const int Swings = 12, MaxHits = 5;
        enum Way { Left, Right, Back }
        static readonly Way[] Order = { Way.Right, Way.Left, Way.Right, Way.Back, Way.Left, Way.Back, Way.Right, Way.Left, Way.Left, Way.Back, Way.Right, Way.Left };
        static int hits, dodged;
        static DodgeView view;
        /// <summary>Tests: he gives way by himself.</summary>
        public static bool AutoDodge;

        static Mission BreakingPoint()
        {
            var m = StoryKit.New("s6_1", "Breaking Point", StoryKit.Spot(LoversPoint, 9f), "Lovers Point: Jassi ko sambhalo", "");
            m.canBegin = step => { if (step == 0) m.quiet = false; return null; };
            m.onBegin += step => m.quiet = true;      // no "well done" over this
            m.onEnd += ok => { EndFight(); if (ok) HoldBlack(); };   // 6.2 follows in black
            m.steps.Add(Card("Chapter Six: The Break", File, "n6", () => Meet()));
            m.steps.Add(StoryKit.Talk(File, "Lovers Point", Meet, "f1", "f2", "f3", "f4", "f5", "f6").Check());
            var fight = StoryKit.Do("Jassi ko chot mat lagne do - bas bacho", Fight).Check();
            fight.progress = () => Loc.F("(Bache: {0}   Lage: {1})", dodged, hits);
            fight.progress01 = () => (dodged + hits) / (float)Swings;
            m.steps.Add(fight);
            m.steps.Add(StoryKit.Do("", After));
            return m;
        }

        /// <summary>A chapter's card (as StoryKit.Card) that sets its people in their places behind the black.</summary>
        internal static MissionStep Card(string title, string file, string line, Action behind) =>
            new HookStep("", () => StoryCard.Show(Loc.L(title, title), file, line, behind));

        // ------------------------------------------------------------------ the place: the Maggi bench, its bulb, room to move
        static Vector3 selfAt, foeAt, ahead, seatA, seatB;
        static GameObject bench;

        static Vector3 Right(Vector3 d) => new Vector3(d.z, 0f, -d.x);
        static int Solid => ~((1 << 2) | (1 << 4) | (1 << 8) | (1 << 9) | (1 << VehicleFactory.VehicleLayer));

        /// <summary>The ground under q within 1.5 m of it; false: a drop.</summary>
        static bool Under(Vector3 q, out Vector3 at)
        {
            bool ok = Physics.Raycast(q + Vector3.up * 1.4f, Vector3.down, out var hit, 2.9f, Solid, QueryTriggerInteraction.Ignore);
            at = ok ? hit.point : q;
            return ok;
        }

        /// <summary>The bench is 4.2's Maggi bench's place by the same search (Chapter4.MaggiBench if it ever moves).</summary>
        static void Stage()
        {
            Vector3 maggi = StoryKit.Spot(LoversPoint, 3f);
            if (ahead == Vector3.zero) Arena(maggi);
            if (bench) return;
            bench = StoryKit.Keep(new GameObject("Maggi bench"));
            StoryKit.Table(maggi, Right(ahead), out seatA, out seatB);
            // the stall's bulb on its post: the only light on them
            Under(selfAt + ahead * 1.3f - Right(ahead) * 2.3f, out var post);
            StoryKit.Box(post, new Vector3(0.07f, 2.8f, 0.07f), ahead, Pal.IronBlack);
            Vector3 bulb = post + Vector3.up * 2.72f + Right(ahead) * 0.35f;
            StoryKit.Box(bulb - Vector3.up * 0.06f, new Vector3(0.09f, 0.12f, 0.09f), ahead, Pal.LampBulb);
            var l = StoryKit.Keep(new GameObject("Stall bulb")).AddComponent<Light>();
            l.transform.position = bulb - Vector3.up * 0.1f;
            l.type = LightType.Point; l.range = 12f; l.intensity = 5f; l.color = new Color(1f, 0.8f, 0.55f); l.shadows = LightShadows.None;
        }

        /// <summary>Level ground near the bench for the two of them face to face, a step to either side and back, and the camera
        /// behind him.</summary>
        static void Arena(Vector3 near)
        {
            for (float r = 3.5f; r <= 15f; r += 1.5f)
            {
                Vector3 c = StoryKit.Spot(near, r);
                for (int k = 0; k < 8; k++)
                {
                    Vector3 d = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward;
                    if (Level(c, d)) { Place(c, d); return; }
                }
            }
            Debug.LogWarning("[Nainital] chapter 6: no level ground by the bench");
            Place(StoryKit.Spot(near, 3.5f), Vector3.forward);
        }

        static void Place(Vector3 c, Vector3 d) { selfAt = c; ahead = d; Under(c + d * 1.5f, out foeAt); }

        static bool Level(Vector3 me, Vector3 d)
        {
            Vector3 r = Right(d), foe = me + d * 1.5f;
            foreach (var q in new[] { me, foe, me + r * 0.95f, me - r * 0.95f, me - d * 0.95f, foe + r * 0.7f, foe - r * 0.7f, foe + d * 0.7f })
            {
                if (!Under(q, out var f) || Mathf.Abs(f.y - me.y) > 0.32f) return false;
                if (Physics.CheckCapsule(f + Vector3.up * 0.6f, f + Vector3.up * 1.5f, 0.27f, Solid, QueryTriggerInteraction.Ignore)) return false;
            }
            Vector3 head = me + Vector3.up * 1.6f, cam = me - d * 2.7f + r * 0.62f + Vector3.up * 1.85f;
            return !Physics.SphereCast(head, 0.2f, (cam - head).normalized, out _, (cam - head).magnitude, Solid, QueryTriggerInteraction.Ignore);
        }

        static StoryNpc Meet()
        {
            Stage();
            Girl();
            return StoryKit.Person(File, "jassi", foeAt, selfAt);
        }

        /// <summary>Himanshi a few steps to the side, out of the way.</summary>
        static void Girl()
        {
            Vector3 r = Right(ahead);
            foreach (var q in new[] { foeAt + r * 2.1f, foeAt - r * 2.1f, foeAt + ahead * 1.8f })
                if (Under(q, out var f) && Mathf.Abs(f.y - foeAt.y) < 0.6f) { StoryKit.Person(File, "himanshi", f, foeAt); return; }
            StoryKit.Person(File, "himanshi", StoryKit.Spot(foeAt, 2f), foeAt);
        }

        // ------------------------------------------------------------------ the fight he does not fight
        static IEnumerator Fight(CoStep st)
        {
            Stage();
            Girl();
            var jassi = StoryKit.Person(File, "jassi", foeAt, selfAt);
            hits = dodged = 0;
            var ui = StoryUI.Ensure();
            yield return StoryKit.GetOff();
            yield return ui.Fade(1f, 0.25f);
            view = DodgeView.Begin(jassi, selfAt, foeAt);
            if (!view) { ui.FadeNow(0f); yield break; }
            yield return ui.Fade(0f, 0.4f);
            GameEvents.ShowToast(GameInput.TouchUI ? Loc.L("Jo shabd dikhe, joystick udhar karo", "Push the joystick the way the word says")
                                                   : Loc.L("Jo key dikhe wahi dabao - us taraf hat jao", "Press the key that shows - step that way"), 3.5f);
            yield return Wait(1.6f);
            for (int i = 0; i < Swings; i++)
            {
                yield return Swing(Order[i % Order.Length], Mathf.Lerp(1.25f, 0.8f, i / (Swings - 1f)));
                if (!view) yield break;
                if (hits >= MaxHits) { st.fail = "Jassi ne gira diya"; yield break; }
                string bark = i == 1 ? "b1" : i == 3 ? "b2" : i == 5 ? "b3" : i == 7 ? "b4" : i == 8 ? "b5" : null;
                if (bark != null) yield return StoryKit.Say(File, bark);
                yield return Wait(UnityEngine.Random.Range(0.4f, 0.8f));
            }
            // the last one takes him off his own feet: catch him
            if (!view) yield break;
            view.his = new Vector2(0f, -0.55f);
            view.lean = 0.5f;
            yield return ui.Mash(Loc.L("Jassi gir raha hai - pakad lo!", "Jassi is falling - catch him!"), ok => { }, 11f, 9f, 7f, k => { if (view) view.lean = Mathf.Lerp(0.9f, 0.1f, k); });
            yield return ui.Fade(1f, 0.45f);
            EndFight();
        }

        static IEnumerator Swing(Way way, float tell)
        {
            var ui = StoryUI.Ensure();
            // the tell: he draws back to the side the blow comes from; the word says where to go
            view.his = way == Way.Right ? new Vector2(-0.55f, 0.2f) : way == Way.Left ? new Vector2(0.55f, 0.2f) : new Vector2(0f, 0.6f);
            ui.Hint(Key(way), Word(way));
            bool ready = GameInput.Move.magnitude < 0.35f, chosen = false;
            Way got = way;
            void Read(float at)
            {
                Vector2 mv = GameInput.Move;
                if (!ready) { ready = mv.magnitude < 0.35f; return; }   // (a key held since the last one does not count)
                if (chosen) return;
                if (AutoDodge && at > tell * 0.6f) { chosen = true; got = way; }
                else if (mv.y < -0.5f && Mathf.Abs(mv.y) >= Mathf.Abs(mv.x)) { chosen = true; got = Way.Back; }
                else if (Mathf.Abs(mv.x) > 0.5f) { chosen = true; got = mv.x > 0f ? Way.Right : Way.Left; }
            }
            for (float t = 0f; t < tell; t += Time.deltaTime) { if (!view) yield break; Read(t); yield return null; }
            // the blow, 0.42 s to where he stood
            if (view.foe && view.foe.rig) view.foe.rig.PlayAttack(way == Way.Back ? HumanoidRig.Attack.Cross : HumanoidRig.Attack.Haymaker, 0.85f);
            view.his = way == Way.Back ? new Vector2(0f, -0.5f) : new Vector2(way == Way.Right ? -0.12f : 0.12f, -0.2f);
            bool moved = false;
            for (float t = 0f; t < 0.42f; t += Time.deltaTime)
            {
                if (!view) yield break;
                Read(tell + t);
                if (chosen && !moved && t > 0.12f) { moved = true; Give(got); }
                yield return null;
            }
            if (chosen && !moved) Give(got);
            ui.Hint(null, null);
            if (chosen && got == way) dodged++;
            else
            {
                hits++;
                view.mine = new Vector2(0f, -0.35f);
                view.shake = 0.11f;
                if (P.Rig) { P.Rig.crouched = false; P.Rig.PlayHit(); }
                GameEvents.RaiseHit(P.transform.position + Vector3.up * 1.4f, false);
            }
            yield return Wait(0.42f);
            if (!view) yield break;
            view.mine = view.his = Vector2.zero;
            if (P && P.Rig) P.Rig.crouched = false;
            yield return Wait(0.3f);
        }

        /// <summary>He slips that way, ducking under a swing from the side.</summary>
        static void Give(Way w)
        {
            view.mine = w == Way.Right ? new Vector2(0.85f, 0f) : w == Way.Left ? new Vector2(-0.85f, 0f) : new Vector2(0f, -0.85f);
            if (P && P.Rig) P.Rig.crouched = w != Way.Back;
        }

        static string Key(Way w)
        {
            if (GameInput.TouchUI || GameInput.UsingTouch) return w == Way.Right ? Loc.L("DAAYEIN", "RIGHT") : w == Way.Left ? Loc.L("BAAYEIN", "LEFT") : Loc.L("PEECHE", "BACK");
            return w == Way.Right ? "D" : w == Way.Left ? "A" : "S";
        }
        static string Word(Way w) => w == Way.Right ? Loc.L("Daayein hato!", "Move right!") : w == Way.Left ? Loc.L("Baayein hato!", "Move left!") : Loc.L("Peeche hato!", "Step back!");

        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }

        static void EndFight()
        {
            if (StoryUI.Instance) StoryUI.Instance.Hint(null, null);
            if (P && P.Rig) P.Rig.crouched = false;
            if (view) { view.End(); UnityEngine.Object.Destroy(view.gameObject); }
            view = null;
        }

        /// <summary>At the bench where they once shared a plate of Maggi.</summary>
        static IEnumerator After(CoStep st)
        {
            var ui = StoryUI.Ensure();
            ui.FadeNow(1f);
            Stage();
            var jassi = StoryKit.Person(File, "jassi", foeAt, selfAt);
            StoryKit.Seat(jassi, seatA, seatB);
            Vector3 away = seatA - seatB; away.y = 0f;
            StoryKit.Person(File, "himanshi", StoryKit.Spot(seatA + away.normalized * 0.9f), seatA);
            GameInput.UiBlocking = true;   // (a key still held from the fight would stand him up)
            StoryKit.SeatPlayer(seatB, seatA);
            yield return null;
            yield return new Film(File, "c6_1_after").Open("jassi", 1.8f, null, 0.42f).Talk(1.8f, 0.42f, "g1", "g2", "g3", "g4").Fade(1f, 1f).Play(() => ui.FadeNow(1f));
            GameInput.UiBlocking = FrontEnd.MenuOpen;
        }

        /// <summary>Still black when the mission is over: the next one opens it. (If none does, StoryMissions lifts it.)</summary>
        internal static void HoldBlack()
        {
            var ui = StoryUI.Ensure();
            ui.StopAllCoroutines();   // (the clean-up's own fade back in)
            ui.FadeNow(1f);
            StoryDirector.HoldBlackUntil = Time.unscaledTime + 6f;
        }

        // ================================================================== 6.2 The Edge
        static Mission Edge()
        {
            var m = StoryKit.New("s6_2", "The Edge", Vector3.zero, "", "");
            m.quiet = true;
            // nobody drives or walks through the scene at the board (4 Dec 2026 audit); back on at its end
            m.onBegin += _ => { StoryRules.NoCrowd = true; StoryRules.Apply(); };
            m.onEnd += ok => { if (P) P.enabled = true; StoryRules.NoCrowd = false; StoryRules.Apply(); };
            m.steps.Add(StoryKit.Do("", EdgeScene));
            return m;
        }

        static Vector3 Dir(Vector3 d) { d.y = 0f; return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward; }

        /// <summary>Where he stops (on the road's side of the board) and where his walk there begins: open all the way.</summary>
        static void Way62(out Vector3 from, out Vector3 end, out Vector3 toBoard)
        {
            var stop = Chapter2.StopFor(EdgeBoard);
            Vector3 toRoad = Dir((stop.ok ? stop.road : LoversPoint) - EdgeBoard);
            end = StoryKit.Spot(EdgeBoard + toRoad * 2.6f);
            toBoard = Dir(EdgeBoard - end);
            from = end;
            foreach (float len in new[] { 9f, 7f, 5f })
                for (int k = 0; k < 13; k++)
                {
                    float a = (k + 1) / 2 * 12f * (k % 2 == 0 ? 1f : -1f);
                    Vector3 d = Quaternion.Euler(0f, a, 0f) * toRoad, last = end;
                    bool ok = true;
                    for (float s = 0.7f; s <= len && ok; s += 0.7f)
                    {
                        ok = Under(new Vector3(end.x + d.x * s, last.y, end.z + d.z * s), out var f) && Mathf.Abs(f.y - last.y) < 0.4f
                             && Mathf.Abs(StoryWalker.Ground(f + Vector3.up).y - f.y) < 0.3f   // nothing overhead
                             && !Physics.CheckCapsule(f + Vector3.up * 0.6f, f + Vector3.up * 1.5f, 0.3f, Solid, QueryTriggerInteraction.Ignore);
                        last = f;
                    }
                    if (ok) { from = last; return; }
                }
        }

        static IEnumerator EdgeScene(CoStep st)
        {
            var ui = StoryUI.Ensure();
            StoryDirector.HoldBlackUntil = 0f;
            ui.FadeNow(1f);
            yield return StoryKit.GetOff();
            ui.FadeNow(1f);
            StoryNpc.Remove("jassi");
            StoryNpc.Remove("himanshi");
            if (DayNightCycle.Instance && DayNightCycle.Instance.NightFactor < 0.5f) StoryKit.Clock(22f);
            Way62(out Vector3 from, out Vector3 end, out Vector3 toBoard);
            Vector3 back = from == end ? -toBoard : Dir(from - end), side = Right(toBoard);
            SaveGame.Place(P, from + Vector3.up * 0.05f, Quaternion.LookRotation(Dir(end - from)).eulerAngles.y);
            if (!Under(end + back * 3.2f, out Vector3 uncleAt)) uncleAt = end + back * 1.6f;
            Vector3 beside = uncleAt + Dir(end - uncleAt) * 1.6f;
            var uncle = StoryKit.Person(File, "uncle", uncleAt, end);
            uncle.enabled = false;
            uncle.gameObject.SetActive(false);
            yield return null;
            P.enabled = false;   // the scene walks him
            if (P.Rig) P.Rig.grounded = true;
            Vector3 voices = end + toBoard * 6f + Vector3.up * 0.4f;
            var f = new Film(File, "c6_2_edge").Unseen("mummy", voices + side).Unseen("papa", voices - side);
            f.Fade(1f, 0f).Bars(true).Follow("player", new Vector3(0.9f, 1.75f, -2.9f), new Vector3(0f, 1.4f, 3f), 42f);
            f.Walk("player", end, 0.85f, false).Fade(0f, 1.8f).Wait(0.6f).Say("e0").Wait(0.5f).Say("m1").Wait(0.5f);
            f.Follow("player", new Vector3(-1.4f, 1.55f, 2.2f), null, 36f).Say("m2").Walk("player", end, 1f, true).Face("player", toBoard);
            // the board: he stops there
            f.At(end - toBoard * 1.3f + side * 0.6f + Vector3.up * 1.75f, StoryWalker.Ground(EdgeBoard + Vector3.up) + Vector3.up * 1.4f, 38f).Say("bd", 3.2f);
            f.Of("player", new Vector3(0.32f, 1.6f, 1.15f), null, 34f).Say("e1").Wait(0.7f);
            // Uncle, from behind; he turns, and goes to him
            f.Do(() => uncle.gameObject.SetActive(true)).Say("u1").Face("player", -toBoard);
            f.Talk(3.2f, 0f, "e2", "u2").Walk("player", beside, 1.1f, true).Turn("player", "uncle").Turn("uncle", "player");
            f.Talk(1.6f, 0f, "e3", "u3", "u4", "u5", "e4", "u6", "u7", "u8");
            // gone again
            f.Of("player", new Vector3(0.35f, 1.6f, 1.2f), null, 34f).Wait(0.5f).Do(() => uncle.gameObject.SetActive(false)).Wait(0.8f);
            f.Of("player", new Vector3(0.7f, 1.75f, -2.1f), new Vector3(0f, 1.3f, 3f), 44f).Say("e5").Wait(0.5f).Fade(1f, 1.3f);
            yield return f.Play(() => ui.FadeNow(1f));
            StoryNpc.Remove("uncle");
            P.enabled = true;
            // home
            Vector3 door = Chapter7.HomeFront(out Vector3 face);
            SaveGame.Place(P, door + Vector3.up * 0.05f, Quaternion.LookRotation(face).eulerAngles.y);
            if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SnapBehind();
            for (float t = 0f; t < 0.9f; t += Time.unscaledDeltaTime) { ui.FadeNow(1f); yield return null; }
            ui.Place(Loc.L("Ghar", "Home"), 3.5f);
            yield return ui.Fade(0f, 1.4f);
            yield return StoryKit.Say(File, "e6");
        }

        // ================================================================== a scene put together shot by shot (chapters 6-8)
        /// <summary>A Cutscene script from a scene file's lines, the camera placed by hand; people are the ones in the world.</summary>
        internal class Film
        {
            readonly string file;
            readonly List<string> hooks = new List<string>();
            static int made;
            public readonly Cutscene.StoryScript S;

            public Film(string file, string id)
            {
                this.file = file;
                S = new Cutscene.StoryScript { id = id, playerKey = "Nikhil", playerEn = "Nikhil", skippable = true };
                var src = Cutscene.Load(file);
                if (src != null)
                    foreach (var a in src.actors)
                        S.actors.Add(new Cutscene.ActorDef { name = a.name, nameKey = a.nameKey, nameEn = a.nameEn, color = a.color, look = a.look, female = a.female, elder = a.elder, prop = true });
            }

            static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
            Film Add(Cutscene.Step s) { S.steps.Add(s); return this; }

            /// <summary>Heard, not seen: a voice from `at` (a memory).</summary>
            public Film Unseen(string who, Vector3 at)
            {
                var a = S.actors.Find(x => x.name == who);
                if (a != null) { a.prop = false; a.hidden = true; a.pos = V(at); }
                return this;
            }

            public Film Fade(float to, float t) => Add(new Cutscene.Step { op = "fade", v = to.ToString("0.##", CultureInfo.InvariantCulture), t = t });
            public Film Bars(bool on) => Add(new Cutscene.Step { op = "bars", v = on ? "1" : "0" });
            public Film Wait(float t) => Add(new Cutscene.Step { op = "wait", t = t });
            public Film Place(string key, string en) => Add(new Cutscene.Step { op = "placecard", key = key, en = en, t = 3.2f });
            /// <summary>A shot in someone's own frame (x right, y up, z ahead); no look = the face.</summary>
            public Film Of(string who, Vector3 pos, Vector3? look, float fov, float glide = 0f) =>
                Add(new Cutscene.Step { op = "cam", of = who, pos = V(pos), look = look.HasValue ? V(look.Value) : null, fov = fov, t = glide, wait = false });
            public Film At(Vector3 pos, Vector3 look, float fov, float glide = 0f) =>
                Add(new Cutscene.Step { op = "cam", pos = V(pos), look = V(look), fov = fov, t = glide, wait = false });
            /// <summary>The camera goes along with someone, till the next shot.</summary>
            public Film Follow(string who, Vector3 pos, Vector3? look, float fov) =>   // (a cut to it first: it would glide there)
                Of(who, pos, look, fov).Add(new Cutscene.Step { op = "follow", of = who, pos = V(pos), look = look.HasValue ? V(look.Value) : null, fov = fov, wait = false });
            public Film Walk(string who, Vector3 to, float speed, bool wait) => Add(new Cutscene.Step { op = "walk", who = who, to = V(to), speed = speed, wait = wait });
            public Film Face(string who, Vector3 dir) => Add(new Cutscene.Step { op = "face", who = who, yaw = Quaternion.LookRotation(Dir(dir)).eulerAngles.y });
            public Film Turn(string who, string to) => Add(new Cutscene.Step { op = "face", who = who, at = to });

            public Film Do(Action a)
            {
                string id = "film." + ++made;
                hooks.Add(id);
                Cutscene.Hooks[id] = (c, s) => { a(); return null; };
                return Add(new Cutscene.Step { op = "call", name = id });
            }

            /// <summary>A line of the file; `auto` for one without a voice (the board).</summary>
            public Film Say(string line, float auto = 0f)
            {
                var s = StoryTalk.Line(file, line);
                if (s == null) { Debug.LogWarning($"[Nainital] film {S.id}: no line '{line}' in {file}"); return this; }
                return Add(new Cutscene.Step { op = "say", who = s.who, key = s.key, en = s.en, voice = s.voice, anim = s.anim, t = auto });
            }

            /// <summary>The two of them from the side, then in (as Chapter1.Scene opens); `drop` lower when they sit.</summary>
            public Film Open(string who, float gap, string place = null, float drop = 0f)
            {
                Fade(1f, 0f).Bars(true).Of(who, new Vector3(2.35f, 1.72f - drop, gap * 0.55f), new Vector3(-0.25f, 1.45f - drop, gap * 0.55f), 40f);
                if (!string.IsNullOrEmpty(place)) Place(place, place);
                return Fade(0f, 0.6f).Wait(0.4f);
            }

            /// <summary>Lines over the listener's shoulder onto whoever speaks.</summary>
            public Film Talk(float gap, float drop, params string[] lines)
            {
                string last = null;
                foreach (var l in lines)
                {
                    var s = StoryTalk.Line(file, l);
                    if (s != null && !string.IsNullOrEmpty(s.who) && s.who != last)
                    {
                        last = s.who;
                        Of(last, new Vector3(last == "player" ? -0.48f : 0.48f, 1.64f - drop, gap + 0.62f), null, gap > 2.4f ? 24f : 32f);
                    }
                    Say(l);
                }
                return this;
            }

            /// <summary>Plays it and waits; `atEnd` runs the moment it is over, before a frame of the game shows.</summary>
            public IEnumerator Play(Action atEnd = null)
            {
                while (Cutscene.Playing || StoryDirector.Current) yield return null;
                Bars(false);
                Add(new Cutscene.Step { op = "end" });
                bool done = false;
                if (Cutscene.Play(S, () => { done = true; atEnd?.Invoke(); }) == null) { atEnd?.Invoke(); done = true; }
                while (!done) yield return null;
                foreach (var h in hooks) Cutscene.Hooks.Remove(h);
            }
        }
    }

    /// <summary>6.1: the camera behind his shoulder while a friend swings at him, both of them moved by Chapter6 (where each is
    /// off his place: x to Nikhil's right, y towards Jassi). The player's own controls rest; everything comes back with End, or
    /// when the mission is over.</summary>
    class DodgeView : MonoBehaviour
    {
        public StoryNpc foe;
        public Vector2 mine, his;
        public float shake, lean;
        Vector3 me, him, ahead, right;
        Vector2 mineNow, hisNow;
        Camera cam;
        ThirdPersonCamera game;
        PlayerController p;
        CharacterController body;
        float fov;
        bool over;

        public static DodgeView Begin(StoryNpc foe, Vector3 me, Vector3 him)
        {
            var p = PlayerController.Instance;
            var cam = Camera.main;
            if (!p || !cam || !foe) return null;
            var v = new GameObject("Dodge view").AddComponent<DodgeView>();
            v.foe = foe; v.me = me; v.him = him; v.p = p; v.cam = cam;
            v.ahead = him - me; v.ahead.y = 0f; v.ahead.Normalize();
            v.right = new Vector3(v.ahead.z, 0f, -v.ahead.x);
            v.fov = cam.fieldOfView;
            v.game = ThirdPersonCamera.Instance;
            if (v.game) v.game.enabled = false;
            p.enabled = false;
            v.body = p.GetComponent<CharacterController>();
            if (v.body) v.body.enabled = false;
            foe.enabled = false;
            return v;
        }

        static Vector3 Ground(Vector3 q) => StoryKit.Floor(q);
        static Quaternion Face(Vector3 d) { d.y = 0f; return Quaternion.LookRotation(d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward); }

        void LateUpdate()
        {
            if (over) return;
            var mm = MissionManager.Instance;
            if (!p || !foe || !cam || !mm || mm.Active == null) { End(); return; }
            if (Cutscene.Playing || FrontEnd.MenuOpen) return;
            float dt = Time.deltaTime, t = Time.time;
            Vector2 was = mineNow, hisWas = hisNow;
            mineNow = Vector2.MoveTowards(mineNow, mine, dt * 4.6f);
            hisNow = Vector2.MoveTowards(hisNow, his + new Vector2(Mathf.Sin(t * 1.7f) * 0.1f, Mathf.Sin(t * 1.1f + 1f) * 0.07f), dt * 3.2f);   // drunk: never quite still
            Vector3 a = Ground(me + right * mineNow.x + ahead * mineNow.y), b = Ground(him + right * hisNow.x + ahead * hisNow.y);
            p.transform.SetPositionAndRotation(a, Face(b - a));
            foe.transform.SetPositionAndRotation(b, Face(a - b) * Quaternion.Euler(lean * 26f, 0f, Mathf.Sin(t * 1.3f) * 4f));
            if (p.Rig) { p.Rig.speed = (mineNow - was).magnitude > dt * 0.8f ? 1.5f : 0f; p.Rig.grounded = true; }
            if (foe.rig) { foe.rig.speed = (hisNow - hisWas).magnitude > dt * 0.8f ? 1.3f : 0f; foe.rig.grounded = true; }
            shake = Mathf.MoveTowards(shake, 0f, dt * 0.35f);
            Vector3 eye = me - ahead * 2.55f + right * 0.62f + Vector3.up * 1.82f, look = Vector3.Lerp(a, b, 0.72f) + Vector3.up * 1.25f;
            cam.transform.SetPositionAndRotation(eye + UnityEngine.Random.insideUnitSphere * shake, Quaternion.LookRotation(look - eye));
            cam.fieldOfView = 46f;
        }

        public void End()
        {
            if (over) return;
            over = true;
            if (foe) { foe.enabled = true; foe.transform.rotation = Face(foe.transform.forward); }
            if (p)
            {
                if (body) body.enabled = true;
                p.enabled = true;
                SaveGame.Place(p, Ground(p.transform.position) + Vector3.up * 0.05f, p.transform.eulerAngles.y);
            }
            if (cam) cam.fieldOfView = fov > 1f ? fov : 60f;
            if (game) { game.enabled = true; game.SnapBehind(); }
        }

        void OnDestroy() => End();
    }
}
