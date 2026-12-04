using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Nainital
{
    /// <summary>
    /// What the missions from 2.G on are put together with (4 Dec 2026; docs/STORY.md "Chapters 2.G-10"): people found open
    /// ground and taken away again by themselves, face-to-face talks from a chapter's scene file, walks and drives with
    /// company and the talk on the way, a chapter's title card with Nikhil's narration, hours that can be waited out, the
    /// phone call that leads to the next one. Everything made through it goes when the mission ends: at once after a fail
    /// (the retry makes it anew), out of sight after a pass.
    /// </summary>
    public static class StoryKit
    {
        public static PlayerController P => PlayerController.Instance;
        public static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }
        public static T Check<T>(this T step) where T : MissionStep { step.checkpoint = true; return step; }

        // ------------------------------------------------------------------ ground
        static readonly Dictionary<Vector4, Vector3> spots = new Dictionary<Vector4, Vector3>();
        static int Solid => ~((1 << 2) | (1 << 4) | (1 << 8) | (1 << 9) | (1 << VehicleFactory.VehicleLayer));

        /// <summary>Open, level, dry ground by a place (the nearest, from `minR` out): not a roof, not the lake, not the
        /// carriageway, with room to stand. The same spot every time.</summary>
        public static Vector3 Spot(Vector3 near, float minR = 0f)
        {
            var key = new Vector4(near.x, near.y, near.z, minR);
            if (spots.TryGetValue(key, out var known)) return known;
            var t = Terrain.activeTerrain;
            for (int ring = 0; ring <= 16; ring++)
            {
                float r = minR + ring * 1.5f;
                int n = r < 0.1f ? 1 : 12;
                for (int k = 0; k < n; k++)
                {
                    float a = k * Mathf.PI * 2f / n + ring * 0.41f;
                    if (!Open(near + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r, t, out var at)) continue;
                    spots[key] = at;
                    return at;
                }
            }
            return StoryWalker.Ground(near + Vector3.up * 1.5f);   // (not kept: the world may not be loaded yet)
        }

        static bool Open(Vector3 q, Terrain t, out Vector3 at)
        {
            at = q;
            float g = t ? t.SampleHeight(q) + t.transform.position.y : q.y;
            if (!Physics.Raycast(new Vector3(q.x, g + 60f, q.z), Vector3.down, out var hit, 90f, Solid, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < 0.86f || (t && hit.point.y > g + 2.2f)) return false;
            if (LakeArea.Contains(hit.point) && hit.point.y < LakeArea.WaterY + 0.3f) return false;
            Vector3 feet = hit.point + Vector3.up * 0.1f;
            if (Physics.CheckCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.6f, 0.4f, Solid, QueryTriggerInteraction.Ignore)) return false;
            if (RoadRoute.ReadyAny())
            {
                int k = RoadRoute.Nearest(hit.point, 12f);
                if (k >= 0 && Flat(RoadRoute.Pos(k) - hit.point) < RoadRoute.Width(k) * 0.5f + 0.4f) return false;
            }
            // level round it too: two people who talk stand 1.7 m apart (4 Dec 2026: on a bank one looked at the other's knees)
            int level = 0;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector3 p = hit.point + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.6f;
                if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var h, 2.4f, Solid, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.point.y - hit.point.y) < 0.3f) level++;
            }
            if (level < 5) return false;
            at = hit.point;
            return true;
        }

        static bool FloorHit(Vector3 p, out Vector3 at)
        {
            bool ok = Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var hit, 4.2f, Solid, QueryTriggerInteraction.Ignore);
            at = ok ? hit.point : p;
            return ok;
        }

        /// <summary>The floor just under `p` (inside a room too, where the usual search from above finds the roof).</summary>
        public static Vector3 Floor(Vector3 p) { FloorHit(p, out var at); return at; }

        // ------------------------------------------------------------------ people
        static readonly HashSet<string> people = new HashSet<string>();
        static readonly List<UnityEngine.Object> kept = new List<UnityEngine.Object>();
        static readonly HashSet<string> Townsfolk = new HashSet<string> { "sharma", "bunty", "babu", "examiner" };   // Chapter1World's own

        static readonly Dictionary<string, Cutscene.StoryScript> files = new Dictionary<string, Cutscene.StoryScript>();
        static Cutscene.ActorDef Def(string file, string id)
        {
            if (!files.TryGetValue(file, out var s) || s == null) files[file] = s = Cutscene.Load(file);
            return s == null ? null : s.actors.Find(a => a.name == id);
        }

        /// <summary>A person of a scene file (its look, sex, name and colour from the file's actors): made once, else moved
        /// to `at`. Gone when the mission ends.</summary>
        public static StoryNpc Person(string file, string id, Vector3 at, Vector3 lookAt)
        {
            if (!Townsfolk.Contains(id)) people.Add(id);
            Vector3 face = Vector3.ProjectOnPlane(lookAt - at, Vector3.up);
            var n = StoryNpc.Get(id);
            if (!n)
            {
                var d = Def(file, id);
                n = Chapter1.Spawn(file, id, d?.look, d != null && d.female, d != null && d.elder, at, face);
                Put(n, at, face);
                return n;
            }
            var bye = n.GetComponent<StoryFarewell>();
            if (bye) UnityEngine.Object.Destroy(bye);
            Free(n);
            if (Flat(n.transform.position - at) > 0.6f) Put(n, at, face);
            else if (face.sqrMagnitude > 1e-3f) n.transform.rotation = Quaternion.LookRotation(face.normalized);
            return n;
        }

        /// <summary>Out of a seat or a vehicle, following nobody.</summary>
        static void Free(StoryNpc n)
        {
            if (!n) return;
            var vp = n.GetComponentInParent<VehicleParts>();
            if (vp) vp.Leave(n.transform);
            if (n.transform.parent) n.transform.SetParent(null, true);
            n.enabled = true;
            n.Follow(null);
            n.Mark(null);
            n.talk = null;
            Stand(n);
        }

        static void Put(StoryNpc n, Vector3 at, Vector3 face)
        {
            n.Place(at, face);
            if (FloorHit(at, out var f)) n.transform.position = f;   // (the height is known: under a roof too)
        }

        public static void Beside(StoryNpc main, StoryNpc other, float side = 1f)
        {
            if (!main || !other) return;
            Free(other);
            Put(other, main.transform.position + main.transform.right * (0.95f * Mathf.Sign(side)) + main.transform.forward * 0.15f, main.transform.forward);
        }

        /// <summary>Sits with the floor under the chair at `seat`, facing `lookAt`.</summary>
        public static void Seat(StoryNpc n, Vector3 seat, Vector3 lookAt)
        {
            if (!n) return;
            Free(n);
            Vector3 face = Vector3.ProjectOnPlane(lookAt - seat, Vector3.up);
            n.transform.SetPositionAndRotation(seat + Vector3.up * 0.05f, face.sqrMagnitude > 1e-3f ? Quaternion.LookRotation(face.normalized) : n.transform.rotation);
            if (n.rig) { n.rig.seated = true; n.rig.speed = 0f; }
        }

        public static void Stand(StoryNpc n) { if (n && n.rig) n.rig.seated = n.rig.driving = n.rig.riding = n.rig.pillion = n.rig.swimming = false; }

        public static void SeatPlayer(Vector3 seat, Vector3 lookAt)
        {
            if (!P) return;
            if (P.CurrentMode == PlayerController.Mode.Seated) P.StandUp();
            if (P.CurrentMode != PlayerController.Mode.Normal) return;
            var a = Keep(new GameObject("Story seat")).transform;
            Vector3 face = Vector3.ProjectOnPlane(lookAt - seat, Vector3.up);
            a.SetPositionAndRotation(seat + Vector3.up * 0.05f, face.sqrMagnitude > 1e-3f ? Quaternion.LookRotation(face.normalized) : P.transform.rotation);
            P.SitOn(a);
        }

        // ------------------------------------------------------------------ things
        public static T Keep<T>(T thing) where T : UnityEngine.Object { if (thing) kept.Add(thing); return thing; }

        public static GameObject Box(Vector3 foot, Vector3 size, Vector3 face, int pal, bool solid = false)
        {
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0f, size.y * 0.5f, 0f), size, Atlas.SolidUV(pal));
            var go = Keep(new GameObject("Story piece"));
            face.y = 0f;
            go.transform.SetPositionAndRotation(foot, face.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(face.normalized) : Quaternion.identity);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("story piece");
            go.AddComponent<MeshRenderer>().sharedMaterial = GameAssets.AtlasMaterial;
            if (solid) { var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, size.y * 0.5f, 0f); bc.size = size; }
            return go;
        }

        /// <summary>A soft warm light over a place (a talk at night away from the lamps).</summary>
        public static void Glow(Vector3 at, float intensity = 2.6f, float range = 8f)
        {
            var l = Keep(new GameObject("Story glow")).AddComponent<Light>();
            l.transform.position = at + Vector3.up * 2.5f;
            l.type = LightType.Point; l.color = new Color(1f, 0.82f, 0.6f); l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        }

        /// <summary>A small wooden table with a bench on either side; the seats face each other along `face`.</summary>
        public static void Table(Vector3 at, Vector3 face, out Vector3 seatA, out Vector3 seatB)
        {
            face.y = 0f;
            face = face.sqrMagnitude > 1e-4f ? face.normalized : Vector3.forward;
            Vector3 f = Floor(at);
            Box(f + Vector3.up * 0.70f, new Vector3(1.25f, 0.05f, 0.7f), face, Pal.WoodLight, true);
            Vector3 right = new Vector3(face.z, 0f, -face.x);
            foreach (float s in new[] { -1f, 1f })
            {
                Box(f + right * (0.5f * s), new Vector3(0.08f, 0.70f, 0.5f), face, Pal.WoodDark);
                Box(f + face * (0.88f * s) + Vector3.up * 0.40f, new Vector3(1.2f, 0.05f, 0.34f), face, Pal.WoodDark);
                foreach (float x in new[] { -0.48f, 0.48f }) Box(f + face * (0.88f * s) + right * x, new Vector3(0.07f, 0.40f, 0.3f), face, Pal.WoodDark);
            }
            seatA = f - face * 0.9f;
            seatB = f + face * 0.9f;
        }

        // ------------------------------------------------------------------ missions
        /// <summary>A story mission: no fighting while it runs, everything of StoryKit cleaned up at its end. A giver of zero
        /// = it begins by itself after the one before.</summary>
        public static Mission New(string id, string title, Vector3 giver, string intro, string passNote, int reward = 0)
        {
            var m = new Mission { id = id, title = title, giver = giver, intro = intro, passNote = passNote, reward = reward, story = true, autoStart = giver == Vector3.zero };
            m.onBegin = step => { StoryRules.NoCombat = true; StoryRules.FedFloor = 0.35f; StoryRules.Apply(); };   // fed: no hunger blur over a scene (HungryBelow 0.3)
            m.onEnd = Clean;
            return m;
        }

        static void Clean(bool passed)
        {
            foreach (var c in beside) StoryMissions.Stop(c);
            beside.Clear();
            StoryVoice.Stop();
            var ui = StoryUI.Instance;
            if (asking) { asking = false; GameInput.UiBlocking = false; if (ui) ui.CancelChoice(); }
            if (ui && !Cutscene.Playing && !StoryDirector.Current) { ui.SkipAllowed = ui.SkipRequested = false; if (ui.FadeAlpha > 0f) ui.StartCoroutine(ui.Fade(0f, 0.4f)); }
            StoryCard.Hide();
            StoryRules.NoCombat = false; StoryRules.Allowed = null; StoryRules.AllowRide = StoryRules.SkipOffered = false;
            StoryRules.OnFoot = StoryRules.OnlyAllowed = false; StoryRules.FedFloor = 0f; StoryRules.Apply();
            if (P && P.CurrentMode == PlayerController.Mode.Seated) P.StandUp();
            StoryRide.EndAll(passed);
            foreach (var id in people)
            {
                var n = StoryNpc.Get(id);
                if (!n) continue;
                if (!passed) { StoryNpc.Remove(id); continue; }
                if (n.GetComponentInParent<VehicleParts>()) Free(n);
                n.Mark(null); n.talk = null; n.Follow(null);
                if (!n.GetComponent<StoryFarewell>()) n.gameObject.AddComponent<StoryFarewell>().id = id;
            }
            people.Clear();
            foreach (var o in kept)
            {
                if (!o) continue;
                var go = o as GameObject;
                if (go) BusPassenger.Evict(go);
                if (go && passed) { if (!go.GetComponent<StoryFarewell>()) go.AddComponent<StoryFarewell>(); }
                else UnityEngine.Object.Destroy(o);
            }
            kept.Clear();
            if (weather) { weather = false; if (WeatherSystem.Instance) WeatherSystem.Instance.autoCycle = true; }
        }

        internal static readonly Dictionary<string, (string file, string id)> Hosts = new Dictionary<string, (string, string)>();
        /// <summary>Who waits by the mission's yellow marker (with a "!") before it begins.</summary>
        public static void Host(string missionId, string file, string person) => Hosts[missionId] = (file, person);

        /// <summary>The mission begins only in these hours; E at the closed marker passes the time till then.</summary>
        public static void Hours(string missionId, float from, float to, string who) => MissionHours.Add(missionId, from, to, who);

        /// <summary>The phone call ~10 s after `afterMission` passes, leading to the next one.</summary>
        public static void Call(string afterMission, string file, string[] lines, string nextKey, string nextEn) => StoryCall.Add(afterMission, file, lines, nextKey, nextEn);

        /// <summary>MissionManager: E at a closed marker - the clock goes on to its hours, then it begins.</summary>
        internal static IEnumerator WaitThenBegin(Mission m)
        {
            if (!MissionHours.TryWindow(m.id, out float from, out _)) yield break;
            yield return Later("Thoda intezaar...", "A while later...", () => Clock(from + 0.1f));
            if (MissionManager.Instance && MissionManager.Instance.Active == null) MissionManager.Instance.Begin(m);
        }

        // ------------------------------------------------------------------ talk
        public static MissionStep Talk(string file, string place, Func<StoryNpc> with, params string[] script) =>
            new HookStep("", () => TalkNow(file, place, with?.Invoke(), script));

        /// <summary>A talk made of the scene file's lines: "line", "?choice", ":label", "&gt;label". Face to face with `with`;
        /// when he sits, or with null, where he is.</summary>
        /// <summary>A free place for him in front of `with`: 1.7 m out, else closer or a little to a side. The car he just
        /// left stands at the kerb there; put inside it, its collider pushed him half a metre sideways during the talk and
        /// his head covered the speaker (6.3 at the church, 4 Dec 2026).</summary>
        static Vector3 FreeFront(StoryNpc with)
        {
            Transform t = with.transform;
            Vector3 first = Floor(t.position + t.forward * 1.7f + Vector3.up * 0.3f);
            foreach (float f in new[] { 1.7f, 1.4f, 1.15f })
                foreach (float s in new[] { 0f, -0.45f, 0.45f })
                {
                    Vector3 p = Floor(t.position + t.forward * f + t.right * s + Vector3.up * 0.3f);
                    bool blocked = false;
                    foreach (var c in Physics.OverlapCapsule(p + Vector3.up * 0.55f, p + Vector3.up * 1.5f, 0.32f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                        if (!(P && c.transform.IsChildOf(P.transform))) { blocked = true; break; }
                    if (!blocked) return p;
                }
            return first;
        }

        public static IEnumerator TalkNow(string file, string place, StoryNpc with, params string[] script)
        {
            if (P && P.CurrentMode != PlayerController.Mode.Normal && P.CurrentMode != PlayerController.Mode.Seated)
            {
                yield return GetOff();
                // out of a car he stands anywhere beside it: in front of the one he talks to, or his head covers them
                if (with && P) SaveGame.Place(P, FreeFront(with) + Vector3.up * 0.05f, with.transform.eulerAngles.y + 180f);
            }
            bool seated = P && P.CurrentMode == PlayerController.Mode.Seated;
            string who = with ? with.id : "player";
            if (!with)
                foreach (var l in script)
                {
                    var s0 = l.Length > 0 && "?:>".IndexOf(l[0]) < 0 ? StoryTalk.Line(file, l) : null;
                    if (s0 != null && s0.who != "player" && StoryNpc.Get(s0.who)) { who = s0.who; break; }
                }
            // the cameras stand by how far apart the two really are: across a table, or where he already stands (StoryTalk.Play
            // leaves him there when he is close and in front) - else his head covers the one who speaks
            var other = seated ? StoryNpc.Get(who) : with;
            float gap = 1.7f;
            if (other && P)
            {
                Vector3 d = Vector3.ProjectOnPlane(P.transform.position - other.transform.position, Vector3.up);
                if (seated || (d.magnitude > 0.9f && d.magnitude < 3.2f && Vector3.Dot(d.normalized, other.transform.forward) > 0.2f)) gap = Mathf.Clamp(d.magnitude, 1.1f, 2.4f);
            }
            var s = new Chapter1.Scene(file, file + "_" + (script.Length > 0 ? script[0] : "talk"), gap, seated ? 0.42f : 0f);
            s.Open(who, place, place);
            foreach (var l in script)
            {
                if (string.IsNullOrEmpty(l)) continue;
                if (l[0] == '?') s.Choice(l.Substring(1));
                else if (l[0] == ':') s.Label(l.Substring(1));
                else if (l[0] == '>') s.Goto(l.Substring(1));
                else s.Say(l);
            }
            yield return Chapter1.Talk(s.Close(), seated ? null : with, 1.7f);
        }

        /// <summary>One line in the game: the voice, the subtitle, the speaker's mouth.</summary>
        public static IEnumerator Say(string file, string line)
        {
            var s = StoryTalk.Line(file, line);
            var n = s != null && s.who != "player" ? StoryNpc.Get(s.who) : null;
            yield return StoryVoice.Say(file, line, n ? n.gameObject : s != null && s.who == "player" && P ? P.gameObject : null);
        }

        public static IEnumerator Chat(string file, params string[] lines)
        {
            foreach (var l in lines)
            {
                while (Cutscene.Playing || StoryVoice.Speaking) yield return null;
                yield return Say(file, l);
                for (float t = 0f; t < 0.45f; t += Time.deltaTime) yield return null;
            }
        }

        static readonly List<Coroutine> beside = new List<Coroutine>();
        static bool asking;

        /// <summary>A question in the game (the world goes on behind it).</summary>
        public static IEnumerator Ask(string key, string en, Action<int> got, params (string key, string en)[] options)
        {
            var list = new List<string>();
            foreach (var o in options) list.Add(Loc.L(o.key, o.en));
            int pick = 0;
            asking = true;
            GameInput.UiBlocking = true;
            yield return StoryUI.Ensure().Choose(list, i => pick = i, 0f, 0, Loc.L(key, en));
            GameInput.UiBlocking = false;
            asking = false;
            got?.Invoke(Mathf.Clamp(pick, 0, options.Length - 1));
        }

        /// <summary>A chapter's title on black with a line of Nikhil's narration.</summary>
        public static MissionStep Card(string titleKey, string titleEn, string file, string line) =>
            new HookStep("", () => StoryCard.Show(Loc.L(titleKey, titleEn), file, line));

        // ------------------------------------------------------------------ steps
        public static CoStep Do(string text, Func<CoStep, IEnumerator> run, Func<Vector3?> target = null) => new CoStep(text, run, target);

        /// <summary>On foot to a place, with company (or alone: with = null) and the talk on the way.</summary>
        public static CoStep Walk(string text, Vector3 to, float radius, Func<StoryNpc[]> with, string file = null, params string[] chat) =>
            new CoStep(text, st => WalkRun(st, to, radius, with, file, chat), () => to);

        static IEnumerator WalkRun(CoStep st, Vector3 to, float radius, Func<StoryNpc[]> with, string file, string[] chat)
        {
            var ns = with?.Invoke() ?? new StoryNpc[0];
            foreach (var n in ns) if (n) { n.Mark(null); n.talk = null; n.Follow(P ? P.transform : null); }
            if (ns.Length > 0) { StoryRules.OnFoot = true; StoryRules.Apply(); }   // they walk: so does he (no car to leave them behind)
            bool talking = file != null && chat != null && chat.Length > 0;
            if (talking) beside.Add(StoryMissions.Run(Then(Chat(file, chat), () => talking = false)));
            float far = 0f;
            while (true)
            {
                bool all = true, lost = false;
                foreach (var n in ns)
                {
                    if (!n) { StoryRules.OnFoot = false; st.fail = "Saathi kho gaya"; yield break; }
                    float d = P ? Flat(n.transform.position - P.transform.position) : 0f;
                    if (Flat(n.transform.position - to) > radius + 9f) all = false;
                    if (d > 75f) lost = true;
                }
                far = lost ? far + Time.deltaTime : 0f;
                if (far > 8f) { StoryRules.OnFoot = false; st.fail = "Saathi peeche chhoot gaya"; yield break; }
                if (all && P && Flat(P.transform.position - to) < radius && P.CurrentMode == PlayerController.Mode.Normal) break;
                yield return null;
            }
            StoryRules.OnFoot = false;
            for (float w = 0f; talking && w < 20f; w += Time.deltaTime) yield return null;   // the talk is heard to its end
            foreach (var n in ns) if (n) n.Follow(null);
        }

        static IEnumerator Then(IEnumerator e, Action after) { yield return e; after(); }

        /// <summary>He drives `ride` to the road by `place`; the others get on and off with him, the talk on the way. Done when
        /// it stands there.</summary>
        public static CoStep Drive(string text, Func<StoryRide> ride, Vector3 place, Func<StoryNpc[]> with, string file = null, params string[] chat)
        {
            StoryRide r = null;
            Vector3? stop = null;
            return new CoStep(text, st => DriveRun(st, text, r = ride(), place, p => stop = p, with, file, chat),
                              () => r == null || !r.Alive ? null : r.Driven ? stop : r.Pos);
        }

        static IEnumerator DriveRun(CoStep st, string text, StoryRide r, Vector3 place, Action<Vector3> told, Func<StoryNpc[]> with, string file, string[] chat)
        {
            var stop = Chapter2.StopFor(place);
            told(stop.road);
            var ns = with?.Invoke() ?? new StoryNpc[0];
            // only this car / scooty: with any other the company would be left on the kerb
            if (r != null && r.go) { StoryRules.Allowed = r.go; StoryRules.OnlyAllowed = true; StoryRules.Apply(); }
            bool talking = false, talked = false, aboard = false;
            float away = 0f;
            while (true)
            {
                if (r == null || !r.Alive) { StoryRules.OnlyAllowed = false; StoryRules.Allowed = null; st.fail = "Gaadi toot gayi"; yield break; }
                if (r.Driven)
                {
                    away = 0f;
                    if (!aboard)
                    {
                        aboard = true;
                        foreach (var n in ns) r.Board(n);
                        st.text = text;
                        if (!talked && file != null && chat != null && chat.Length > 0)
                        {
                            talked = talking = true;
                            beside.Add(StoryMissions.Run(Then(Chat(file, chat), () => talking = false)));
                        }
                    }
                    if (Flat(r.Pos - stop.road) < 14f && r.Speed < 1f) break;
                }
                else
                {
                    if (aboard) { aboard = false; foreach (var n in ns) r.Leave(n); }
                    st.text = r.TwoWheeler ? "Scooty pe baitho" : "Gaadi mein baitho";
                    away = P && Flat(P.transform.position - r.Pos) > 90f ? away + Time.deltaTime : 0f;
                    if (away > 10f) { StoryRules.OnlyAllowed = false; StoryRules.Allowed = null; st.fail = "Gaadi peeche chhod di"; yield break; }
                }
                yield return null;
            }
            StoryRules.OnlyAllowed = false; StoryRules.Allowed = null;
            for (float w = 0f; talking && w < 20f; w += Time.deltaTime) yield return null;
            foreach (var n in ns) r.Leave(n);
        }

        /// <summary>Waits for E at `at` (the phone shows the Use button).</summary>
        /// <summary>Only `r` may be driven till the step ends (the company rides in it); MissionManager clears it.</summary>
        public static void OnlyThis(StoryRide r) { if (r != null && r.go) { StoryRules.Allowed = r.go; StoryRules.OnlyAllowed = true; StoryRules.Apply(); } }

        /// <summary>On foot till the step ends (following someone, walking with them).</summary>
        public static void OnFoot() { StoryRules.OnFoot = true; StoryRules.Apply(); }

        public static IEnumerator Press(Vector3 at, string prompt, float radius = 2.2f)
        {
            bool done = false;
            var go = Keep(new GameObject("Story press"));
            go.transform.position = at;
            var b = go.AddComponent<StoryButton>();
            b.prompt = prompt;
            b.radius = radius;
            b.press = () => done = true;
            while (!done) yield return null;
            UnityEngine.Object.Destroy(go);
        }

        // ------------------------------------------------------------------ the screen, the hour, the weather
        public static IEnumerator Black(Action between, float hold = 0.4f)
        {
            var ui = StoryUI.Ensure();
            yield return ui.Fade(1f, 0.45f);
            between?.Invoke();
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime) yield return null;
            yield return ui.Fade(0f, 0.45f);
        }

        /// <summary>"A little later..." on black.</summary>
        public static IEnumerator Later(string key, string en, Action between) => StoryCard.Show(Loc.L(key, en), null, null, between);

        /// <summary>Out of whatever he rides, on his feet beside it.</summary>
        public static IEnumerator GetOff()
        {
            if (!P || P.CurrentMode == PlayerController.Mode.Normal) yield break;
            if (P.CurrentMode == PlayerController.Mode.Seated) { P.StandUp(); yield return null; yield break; }
            var ui = StoryUI.Ensure();
            yield return ui.Fade(1f, 0.3f);
            if (PlayerBike.Riding) PlayerBike.Riding.ForceExit();
            else if (P.Car) P.Car.ForceExit();
            else if (BoatController.Driving) { var b = BoatController.Driving; Vector3 at = Spot(b.transform.position); b.ForceExit(); P.ExitBoat(at + Vector3.up * 0.1f); }
            else if (BusPassenger.Riding) BusPassenger.Riding.ForceExit();
            for (float w = 0f; w < 2f && P && P.CurrentMode != PlayerController.Mode.Normal; w += Time.unscaledDeltaTime) yield return null;
            yield return ui.Fade(0f, 0.3f);
        }

        public static void Clock(float hour)
        {
            var d = DayNightCycle.Instance;
            if (!d) return;
            d.timeOfDay = Mathf.Repeat(hour, 24f);
            d.Apply();
        }

        static bool weather;
        public static void Weather(WeatherSystem.Kind k)
        {
            var w = WeatherSystem.Instance;
            if (!w) return;
            weather = true;
            w.autoCycle = false;
            w.Set(k);
        }
    }

    /// <summary>A vehicle of a mission: one per key, kept till the mission ends (the one he drives away in after a pass stays his).</summary>
    public class StoryRide
    {
        static readonly Dictionary<string, StoryRide> all = new Dictionary<string, StoryRide>();
        public GameObject go;
        public int Knocks;
        CarController car;
        PlayerBike bike;
        BikeRide br;
        static bool listening;

        public bool TwoWheeler => br;
        public bool Alive
        {
            get
            {
                if (!go) return false;
                var d = go.GetComponent<VehicleDamage>();
                return !d || !d.Wrecked;
            }
        }
        public Vector3 Pos => go ? go.transform.position : Vector3.zero;
        public float Speed => br ? br.Speed : car ? car.Speed : 0f;
        public bool Driven
        {
            get
            {
                var p = PlayerController.Instance;
                if (!p || p.Boarding || !go) return false;
                return br ? PlayerBike.Riding == bike && p.CurrentMode == PlayerController.Mode.Bike
                          : p.CurrentMode == PlayerController.Mode.Vehicle && p.Car == car;
            }
        }

        static void OnKnock(VehicleDamage d, float dv, Vector3 at)
        {
            foreach (var r in all.Values) if (d && r.go == d.gameObject) r.Knocks++;
        }

        static StoryRide Get(string key)
        {
            if (!listening) { listening = true; VehicleDamage.Knocked += OnKnock; }
            if (all.TryGetValue(key, out var r) && r.Alive) return r;
            if (r != null && r.go) UnityEngine.Object.Destroy(r.go);
            return null;
        }

        static void Kerb(Vector3 near, out Vector3 at, out Vector3 dir, out Vector3 up)
        {
            at = near; dir = Vector3.forward; up = Vector3.up;
            if (RoadRoute.ReadyAny())
            {
                int k = RoadRoute.Nearest(StoryWalker.Ground(near + Vector3.up * 1.5f), 250f);
                if (k >= 0)
                {
                    dir = RoadRoute.Heading(k); dir.y = 0f; dir.Normalize();
                    at = RoadRoute.Pos(k) + new Vector3(-dir.z, 0f, dir.x) * Mathf.Max(0.8f, RoadRoute.Width(k) * 0.5f - 1.3f);
                }
            }
            int mask = ~((1 << VehicleFactory.VehicleLayer) | (1 << 8) | (1 << 9) | (1 << 2) | (1 << 4));
            if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out var hit, 9f, mask, QueryTriggerInteraction.Ignore))
            {
                at = hit.point;
                if (hit.normal.y > 0.8f) up = hit.normal;
            }
        }

        public static StoryRide Scooty(string key, Vector3 near)
        {
            var r = Get(key);
            if (r != null) return r;
            var lib = VehicleLibrary.Instance;
            var e = lib ? (lib.Bike("scooty_neoretro") ?? lib.PickBike(0.5f)) : null;
            if (e == null) return null;
            Kerb(near, out var at, out var dir, out _);
            r = new StoryRide { go = BikeRide.Create(e, "Story: " + key) };
            r.br = r.go.GetComponent<BikeRide>();
            r.br.Place(at, dir);
            r.br.Park();
            r.bike = r.go.AddComponent<PlayerBike>();
            return all[key] = r;
        }

        public static StoryRide Car(string key, Vector3 near, CarType type = CarType.Taxi)
        {
            var r = Get(key);
            if (r != null) return r;
            Kerb(near, out var at, out var dir, out var up);
            var lib = VehicleLibrary.Instance;
            r = new StoryRide { go = VehicleFactory.Create(type, Px.CarWhite, PoliceManager.Mat, true, "Story: " + key, lib ? lib.Pick(type, 0.3f) : -1) };
            Vector3 fwd = Vector3.ProjectOnPlane(dir, up).normalized;
            r.go.transform.SetPositionAndRotation(at + up * 0.05f, Quaternion.LookRotation(fwd, up));
            Physics.SyncTransforms();
            var rb = r.go.GetComponent<Rigidbody>();
            if (rb) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            var d = r.go.GetComponent<VehicleDamage>();
            if (d) d.graceUntil = Time.time + 5f;
            r.car = r.go.GetComponent<CarController>();
            return all[key] = r;
        }

        /// <summary>On a two-wheeler behind him; in a car the free seat furthest forward.</summary>
        public void Board(StoryNpc n)
        {
            var vp = go ? go.GetComponentInChildren<VehicleParts>() : null;
            if (!n || !vp || !vp.HasSetup || vp.SeatOf(n.transform) >= 0) return;
            int seat = -1;
            float z = float.MinValue;
            for (int i = 1; i < vp.SeatCount; i++) if (vp.IsFree(i) && vp.SeatLocal(i).z > z) { z = vp.SeatLocal(i).z; seat = i; }
            if (seat < 1) return;
            n.Follow(null);
            n.Mark(null);
            n.enabled = false;   // he sits: no walking, no looking round
            vp.Sit(n.transform, n.rig, seat);
        }

        public void Leave(StoryNpc n)
        {
            var vp = go ? go.GetComponentInChildren<VehicleParts>() : null;
            if (!n) return;
            int seat = vp ? vp.SeatOf(n.transform) : -1;
            if (vp && seat >= 0)
            {
                Vector3 at = vp.WayOut(seat, out _);
                vp.Leave(n.transform);
                n.transform.SetParent(null, true);
                n.Place(at, -go.transform.right);
            }
            n.enabled = true;
            StoryKit.Stand(n);
        }

        internal static void EndAll(bool passed)
        {
            foreach (var r in all.Values)
            {
                if (!r.go) continue;
                foreach (var n in r.go.GetComponentsInChildren<StoryNpc>(true)) r.Leave(n);
                if (passed) { if (!r.Driven && !r.go.GetComponent<StoryFarewell>()) r.go.AddComponent<StoryFarewell>(); continue; }
                if (r.Driven) { if (r.bike) r.bike.ForceExit(); else if (r.car) r.car.ForceExit(); }
                UnityEngine.Object.Destroy(r.go);
            }
            all.Clear();
        }
    }

    /// <summary>Goes once nobody looks: far off, or out of the camera's view for a while (a mission's people and things after a pass).</summary>
    public class StoryFarewell : MonoBehaviour
    {
        public string id;
        float unseen;

        void Update()
        {
            var p = PlayerController.Instance;
            var cam = Camera.main;
            if (!p || !cam || Cutscene.Playing || StoryDirector.Current) { unseen = 0f; return; }
            if (p.transform.IsChildOf(transform)) { Destroy(this); return; }   // he took it: it is his
            float d = (transform.position - p.transform.position).magnitude;
            Vector3 v = cam.WorldToViewportPoint(transform.position + Vector3.up);
            bool seen = v.z > 0f && v.x > -0.15f && v.x < 1.15f && v.y > -0.3f && v.y < 1.3f;
            unseen = seen ? 0f : unseen + Time.deltaTime;
            if (d < 90f && (d < 10f || unseen < 3f)) return;
            if (!string.IsNullOrEmpty(id)) StoryNpc.Remove(id); else Destroy(gameObject);
        }
    }

    /// <summary>Words on black over everything: a chapter's title with its narration, "a little later...".</summary>
    public class StoryCard : MonoBehaviour
    {
        static StoryCard inst;
        CanvasGroup group;
        Text title, line;

        static StoryCard Make()
        {
            if (inst) return inst;
            var canvas = UiKit.Canvas("Story card", 900);
            DontDestroyOnLoad(canvas.gameObject);
            inst = canvas.gameObject.AddComponent<StoryCard>();
            inst.group = canvas.gameObject.AddComponent<CanvasGroup>();
            inst.group.alpha = 0f;
            inst.group.blocksRaycasts = false;
            UiKit.FullImg("Black", canvas.transform, Color.black);
            inst.title = UiKit.Txt("Title", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1500f, 110f), 62, TextAnchor.MiddleCenter, HudStyle.Marigold, true);
            inst.line = UiKit.Txt("Line", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(1300f, 140f), 34, TextAnchor.UpperCenter, HudStyle.Ink);
            return inst;
        }

        public static void Hide() { if (inst) { inst.StopAllCoroutines(); inst.group.alpha = 0f; } }

        /// <summary>The card: the title, then the narration if there is one (E / Space / a tap moves on), `between` behind the black.</summary>
        public static IEnumerator Show(string text, string file, string say, Action between = null)
        {
            var c = Make();
            c.title.text = text;
            var s = say != null ? StoryTalk.Line(file, say) : null;
            c.line.text = s != null ? Loc.L(s.key, string.IsNullOrEmpty(s.en) ? s.key : s.en) : "";
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.5f) { c.group.alpha = t; yield return null; }
            c.group.alpha = 1f;
            between?.Invoke();
            if (s != null)
            {
                bool over = false;
                var talk = StoryMissions.Run(Voice(file, say, () => over = true));
                for (float t = 0f; !over; t += Time.unscaledDeltaTime)
                {
                    if (t > 0.8f && (GameInput.InteractPressed || GameInput.JumpPressed)) { StoryMissions.Stop(talk); StoryVoice.Stop(); break; }
                    yield return null;
                }
            }
            for (float t = 0f; t < (s != null ? 0.5f : 1.3f); t += Time.unscaledDeltaTime) yield return null;
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.6f) { c.group.alpha = t; yield return null; }
            c.group.alpha = 0f;
        }

        static IEnumerator Voice(string file, string say, Action over) { yield return StoryVoice.Say(file, say); over(); }
    }

    /// <summary>The person who waits by the next mission's marker (StoryKit.Host): there while the player is about and the
    /// mission's hours are open.</summary>
    public class StoryHosts : MonoBehaviour
    {
        float next;
        string shown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("Story hosts");
            DontDestroyOnLoad(go);
            go.AddComponent<StoryHosts>();
        }

        static bool InView(Vector3 p)
        {
            var cam = Camera.main;
            if (!cam || (cam.transform.position - p).magnitude > 80f) return false;
            Vector3 v = cam.WorldToViewportPoint(p + Vector3.up);
            return v.z > 0f && v.x > -0.05f && v.x < 1.05f && v.y > -0.2f && v.y < 1.2f;
        }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.5f;
            var mm = MissionManager.Instance;
            var p = PlayerController.Instance;
            bool playing = !FrontEnd.Instance || FrontEnd.Instance.Current == FrontEnd.State.Playing;
            if (!mm || !p || !playing || !GameAssets.AtlasMaterial) return;
            if (mm.Active != null) { shown = null; return; }   // the mission has its people now
            var m = StoryMissions.Next;
            (string file, string id) h = default;
            bool want = m != null && StoryKit.Hosts.TryGetValue(m.id, out h) && MissionHours.IsOpen(m) && StoryKit.Flat(p.transform.position - m.giver) < 140f;
            if (shown != null && (!want || shown != h.id)) { StoryNpc.Remove(shown); shown = null; }
            if (!want) return;
            var n = StoryNpc.Get(h.id);
            Vector3 at = StoryKit.Spot(m.giver, 1.5f);
            if (shown == null)
            {
                // still standing about from the last mission: never moved before his eyes
                if (n && StoryKit.Flat(n.transform.position - at) > 1.5f && InView(n.transform.position)) return;
                n = StoryKit.Person(h.file, h.id, at, m.giver);
            }
            else if (!n) n = StoryKit.Person(h.file, h.id, at, m.giver);
            shown = h.id;
            n.Mark(Cutscene.Playing ? null : "!");
        }
    }
}
