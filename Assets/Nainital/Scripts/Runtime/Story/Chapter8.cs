using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Chapter 8 - Two Families, Two Destinations (bible section B; lines: Tools/story/scenes/c8.json):
    ///   8.1 Two Families, Two Destinations - the taxi stand by the Flats: Jassi takes one family to Khurpatal, Nikhil asks for
    ///       Himalaya Darshan and drives the Kapoors up (3.7 km; they talk on the way, the drive can be skipped).
    ///   8.2 The Illusion - follows up there: through the binoculars it is her, with the bare eye someone else; the third time they
    ///       come down Uncle stands there ("sirf chhalaave hote hain" - a false trail, she is real). Mr. Kapoor sees him talk to
    ///       no one. Then back down and paid.
    /// </summary>
    public static class Chapter8
    {
        const string File = "c8", Taxi = "kapoor_taxi";
        static PlayerController P => PlayerController.Instance;
        static readonly Vector3 TaxiStand = new Vector3(-128f, 750f, 48f), HimalayaDarshan = new Vector3(-353f, 1103f, 1367f);

        public static void Build(List<Mission> list)
        {
            list.Add(TwoFamilies());
            list.Add(Illusion());
            StoryKit.Call("s7_2", File, new[] { "call_8_1" }, "Agla: taxi stand, The Flats - Jassi", "Next: the taxi stand, The Flats - Jassi");
            StoryKit.Hours("s8_1", 8f, 15f, "Taxi stand");
            StoryKit.Host("s8_1", File, "jassi");
        }

        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }
        static Vector3 Dir(Vector3 d) { d.y = 0f; return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward; }
        static float Yaw(Vector3 d) => Quaternion.LookRotation(Dir(d)).eulerAngles.y;
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }

        // ================================================================== 8.1 Two Families, Two Destinations
        static Coroutine along, chat;

        static Mission TwoFamilies()
        {
            var m = StoryKit.New("s8_1", "Two Families, Two Destinations", StoryKit.Spot(TaxiStand, 3f), "Ek parivaar Jassi ka, ek tumhara", "Himalaya Darshan aa gaya");
            m.onEnd += ok => Quiet();
            m.steps.Add(Chapter6.Card("Chapter Eight: Two Families", File, "n8", () => Jassi()));
            m.steps.Add(StoryKit.Talk(File, "Taxi stand, The Flats", Jassi, "b1", "b2", "b3", "b4").Check());
            m.steps.Add(StoryKit.Do("", st => Set(st)).Check());   // the talk on the way, then the drive
            m.steps.Add(StoryKit.Drive("Kapoor parivaar ko Himalaya Darshan le jaao", Car, HimalayaDarshan, () => Family(TaxiStand, 5f)));
            m.steps.Add(StoryKit.Do("", st => StoryKit.GetOff()));
            return m;
        }

        static StoryRide Car() => StoryRide.Car(Taxi, TaxiStand);

        static StoryNpc Jassi()
        {
            Family(TaxiStand, 5f);
            // the Khurpatal family waits behind him
            Vector3 at = StoryKit.Spot(TaxiStand, 1.5f), away = StoryKit.Spot(TaxiStand, 8f);
            var a = StoryKit.Person(File, "other_a", away, at);
            StoryKit.Beside(a, StoryKit.Person(File, "other_b", away, at));
            return StoryKit.Person(File, "jassi", at, P ? P.transform.position : TaxiStand);
        }

        static StoryNpc[] Family(Vector3 place, float r)
        {
            Vector3 at = StoryKit.Spot(place, r);
            var he = StoryKit.Person(File, "rohan", at, place);
            var she = StoryKit.Person(File, "neha", at, place);
            var boy = StoryKit.Person(File, "chintu", at, place);
            StoryKit.Beside(he, she, 1f);
            StoryKit.Beside(he, boy, -1f);
            return new[] { he, she, boy };
        }

        static IEnumerator Set(CoStep st)
        {
            Quiet();
            along = StoryMissions.Run(Along());
            yield break;
        }

        static void Quiet()
        {
            if (along != null) StoryMissions.Stop(along);
            if (chat != null) StoryMissions.Stop(chat);
            along = chat = null;
        }

        /// <summary>They talk now and then all the way up; holding Skip brings the car to the last stretch (offered for the first
        /// 40 s: while it is, Esc skips and does not pause).</summary>
        static IEnumerator Along()
        {
            string[][] talk = { new[] { "d1", "d2" }, new[] { "d3", "d4" }, new[] { "d7" }, new[] { "d5", "d6" }, new[] { "d8" } };
            var ui = StoryUI.Ensure();
            var r = Car();
            Vector3 stop = Chapter2.StopFor(HimalayaDarshan).road;
            int next = 0;
            float at = 0f, offerTill = 0f;
            bool told = false;
            while (r != null && r.Alive)
            {
                if (r.Driven && !Cutscene.Playing)
                {
                    if (!told) offerTill = Time.time + 40f;
                    bool far = Flat(r.Pos - stop) > 160f && Time.time < offerTill;
                    if (far || StoryRules.SkipOffered) ui.SkipAllowed = StoryRules.SkipOffered = far;
                    if (!told)
                    {
                        told = true;
                        at = Time.time + 3.5f;
                        ui.SkipRequested = false;
                        GameEvents.ShowToast(GameInput.TouchUI ? Loc.L("Seedha pahunchna ho to upar-daayein Skip ko dabaye rakho", "Hold Skip (top right) to skip the drive")
                                                               : Loc.L("Seedha pahunchna ho to Esc dabaye rakho", "Hold Esc to skip the drive"), 4f);
                    }
                    if (next < talk.Length && Time.time > at && !StoryVoice.Speaking) { chat = StoryMissions.Run(StoryKit.Chat(File, talk[next])); next++; at = Time.time + 38f; }
                    if (ui.SkipRequested)
                    {
                        ui.SkipRequested = false;
                        if (far)
                        {
                            if (chat != null) StoryMissions.Stop(chat);
                            StoryVoice.Stop();
                            next = talk.Length;
                            yield return ui.Fade(1f, 0.35f);
                            LastStretch(r, stop);
                            yield return ui.Fade(0f, 0.45f);
                        }
                    }
                }
                else if (StoryRules.SkipOffered) ui.SkipAllowed = StoryRules.SkipOffered = false;
                yield return null;
            }
        }

        /// <summary>The car on its road ~50 m before the stop, facing it, standing.</summary>
        static void LastStretch(StoryRide r, Vector3 stop)
        {
            var way = new List<Vector3>();
            if (!r.go || !RoadRoute.ReadyAny() || !RoadRoute.Find(r.Pos, stop, way, 80000) || way.Count < 4) return;
            int k = way.Count - 1;
            for (float left = 0f; k > 1 && left < 50f; k--) left += Flat(way[k] - way[k - 1]);
            Vector3 dir = Dir(way[k + 1] - way[k]), up = Vector3.up, at = way[k] + new Vector3(-dir.z, 0f, dir.x) * 1.5f;
            int mask = ~((1 << VehicleFactory.VehicleLayer) | (1 << 8) | (1 << 9) | (1 << 2) | (1 << 4));
            if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out var hit, 9f, mask, QueryTriggerInteraction.Ignore)) { at = hit.point; if (hit.normal.y > 0.8f) up = hit.normal; }
            r.go.transform.SetPositionAndRotation(at + up * 0.12f, Quaternion.LookRotation(Vector3.ProjectOnPlane(dir, up).normalized, up));
            Physics.SyncTransforms();
            var rb = r.go.GetComponent<Rigidbody>();
            if (rb) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            var d = r.go.GetComponent<VehicleDamage>();
            if (d) d.graceUntil = Time.time + 4f;
        }

        // ================================================================== 8.2 The Illusion
        static Vector3 eye, standAt, herAt;
        static GameObject stand;

        static void Stage()
        {
            if (stand) return;
            standAt = StoryKit.Spot(HimalayaDarshan, 2f);
            herAt = Binoculars.SeenSpot(standAt + Vector3.up * 1.5f, Vector3.zero, 30f, 56f);   // near enough to tell her from someone else
            eye = Binoculars.Stand(standAt, herAt - standAt);
            stand = StoryKit.Keep(new GameObject("Himalaya Darshan binoculars"));
            Debug.Log($"[Nainital] chapter 8: binoculars at {standAt:F0}, she stands at {herAt:F0}, {Flat(herAt - standAt):F0} m off");
        }

        static Vector3 Behind => standAt - Dir(herAt - standAt) * 0.65f;

        static Mission Illusion()
        {
            var m = StoryKit.New("s8_2", "The Illusion", Vector3.zero, "Himalaya Darshan: doorbeen se dekho", "Wo thi... ya nahi thi?", 900);
            m.onEnd += ok => Binoculars.Close();
            m.steps.Add(StoryKit.Do("", UpThere));
            m.steps.Add(StoryKit.Do("Doorbeen se dekho", Looks, () => Behind).Check());
            m.steps.Add(StoryKit.Do("", Down).Check());
            return m;
        }

        static IEnumerator UpThere(CoStep st)
        {
            yield return StoryKit.GetOff();
            Stage();
            if (P && Flat(P.transform.position - standAt) > 70f)   // a saved game, or a start from the mission list
                yield return StoryKit.Later("Himalaya Darshan", "Himalaya Darshan", () => SaveGame.Place(P, StoryKit.Spot(HimalayaDarshan, 6f) + Vector3.up * 0.05f, Yaw(standAt - P.transform.position)));
            Family(standAt, 6.5f);
        }

        /// <summary>Up: her. Down: someone else. The third time down: Uncle.</summary>
        static IEnumerator Looks(CoStep st)
        {
            Stage();
            Family(standAt, 6.5f);
            yield return StoryKit.Press(Behind, "Doorbeen se dekho", 2.4f);
            Vector3 side = herAt + Quaternion.Euler(0f, -35f, 0f) * Dir(standAt - herAt) * 3f;
            var her = StoryKit.Person(File, "shreya", herAt, side);
            var other = StoryKit.Person(File, "someone", herAt, side);
            System.Func<Vector3> there = () => herAt + Vector3.up * 1.2f;
            void Show(bool hers) { if (her) her.gameObject.SetActive(hers); if (other) other.gameObject.SetActive(!hers); }
            Show(false);
            for (int k = 0; k < 3; k++)
            {
                bool first = k == 0;
                yield return Binoculars.Blink(() =>
                {
                    if (first) SaveGame.Place(P, StoryKit.Floor(Behind) + Vector3.up * 0.05f, Yaw(herAt - standAt));
                    Show(true);
                    Binoculars.Glass(eye, there, first ? 25f : 7f, first ? "Doorbeen ghumao" : null);
                });
                yield return Binoculars.Found();
                if (first) yield return StoryKit.Say(File, "i1"); else yield return Wait(0.9f);
                yield return Binoculars.Pressed("Doorbeen hatao");
                if (k == 2) break;
                yield return Binoculars.Blink(() => { Show(false); Binoculars.Bare(eye, there); });
                yield return StoryKit.Say(File, first ? "i2" : "i3");
                yield return Binoculars.Pressed("Doorbeen lagao");
            }
            yield return Meet();
        }

        static IEnumerator Meet()
        {
            var ui = StoryUI.Ensure();
            yield return ui.Fade(1f, 0.16f);
            StoryNpc.Remove("shreya");
            StoryNpc.Remove("someone");
            Binoculars.Close();
            Vector3 me = StoryKit.Floor(Behind), at = StoryKit.Spot(Behind, 1.5f);
            SaveGame.Place(P, me + Vector3.up * 0.05f, Yaw(at - me));
            var uncle = StoryKit.Person(File, "uncle", at, me);
            var he = StoryKit.Person(File, "rohan", StoryKit.Spot(standAt, 6.5f), me);
            float gap = Mathf.Clamp(Flat(at - me), 1.3f, 2.6f);
            yield return null;
            // right in his face, then a talk; then the only other man there asks whom he is talking to
            var f = new Chapter6.Film(File, "c8_2_uncle").Fade(1f, 0f).Bars(true).Of("uncle", new Vector3(0.12f, 1.6f, 1.0f), null, 38f).Fade(0f, 0.18f).Say("i4").Wait(0.2f);
            f.Talk(gap, 0f, "i5", "i6", "i7");
            f.Of("player", new Vector3(0.3f, 1.6f, 1.1f), null, 34f).Wait(0.3f).Do(() => { if (uncle) uncle.gameObject.SetActive(false); });
            f.Of("rohan", new Vector3(0.4f, 1.62f, 2.3f), null, 30f).Say("i8").Turn("player", "rohan");
            f.Of("player", new Vector3(1.9f, 1.75f, 3.1f), new Vector3(0f, 1.25f, 0f), 44f).Wait(0.5f).Say("i9").Wait(0.3f).Fade(1f, 0.8f);
            yield return f.Play(() => ui.FadeNow(1f));
            StoryNpc.Remove("uncle");
        }

        static IEnumerator Down(CoStep st)
        {
            yield return StoryKit.GetOff();
            yield return StoryKit.Later("Thodi der baad, taxi stand", "A little later, at the taxi stand", () =>
            {
                StoryUI.Ensure().FadeNow(0f);
                Vector3 me = StoryKit.Spot(TaxiStand, 3f);
                SaveGame.Place(P, me + Vector3.up * 0.05f, Yaw(StoryKit.Spot(TaxiStand, 5f) - me));
                var all = Family(TaxiStand, 5f);
                foreach (var n in all) if (n) n.transform.rotation = Quaternion.LookRotation(Dir(me - n.transform.position));
                if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SnapBehind();
            });
            yield return StoryKit.Say(File, "z1");
        }
    }
}
