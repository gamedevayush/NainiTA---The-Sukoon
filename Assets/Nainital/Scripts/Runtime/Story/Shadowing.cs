using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Nainital
{
    /// <summary>
    /// Keeping behind someone without being noticed (bible 9.2: "door se follow karna - detection meter"). On foot they
    /// stop now and then and look back: standing still, crouched or behind something he is hardly seen; too close, running
    /// up behind or in front of them fills the meter at any time; too far and they are gone. By scooty the same with her
    /// mirror, and the horn. A full meter ends the try (the mission starts the part again). The story itself calls the
    /// following wrong: Jassi while it happens, she later (10.3).
    /// </summary>
    public static class Shadowing
    {
        static PlayerController P => PlayerController.Instance;
        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        /// <summary>What hides him: ground, walls, houses, trunks - not people, vehicles or water.</summary>
        static int Solid => ~((1 << 2) | (1 << 4) | (1 << 8) | (1 << 9) | (1 << VehicleFactory.VehicleLayer));

        /// <summary>A clear line between two points.</summary>
        public static bool Sees(Vector3 eye, Vector3 at) => !Physics.Linecast(eye, at, Solid, QueryTriggerInteraction.Ignore);

        // ------------------------------------------------------------------ a way, by its length
        public class Way
        {
            readonly List<Vector3> p = new List<Vector3>();
            readonly List<float> s = new List<float>();
            public float Length => s.Count > 0 ? s[s.Count - 1] : 0f;

            public Way(IList<Vector3> pts)
            {
                foreach (var q in pts)
                {
                    if (p.Count > 0 && Flat(q - p[p.Count - 1]) < 0.05f) continue;
                    s.Add(p.Count == 0 ? 0f : s[s.Count - 1] + Flat(q - p[p.Count - 1]));
                    p.Add(q);
                }
            }

            /// <summary>The point `d` metres along (clamped) and the flat heading there.</summary>
            public Vector3 At(float d, out Vector3 dir)
            {
                dir = Vector3.forward;
                if (p.Count == 0) return Vector3.zero;
                if (p.Count == 1) return p[0];
                int i = 1;
                while (i < p.Count - 1 && s[i] < d) i++;
                dir = p[i] - p[i - 1]; dir.y = 0f; dir.Normalize();
                return Vector3.Lerp(p[i - 1], p[i], Mathf.Clamp01((d - s[i - 1]) / Mathf.Max(0.01f, s[i] - s[i - 1])));
            }
        }

        // ------------------------------------------------------------------ the words of whoever is with him
        static float nextWord;
        static void Tell(Action<string> warn, string line, float gap = 7f)
        {
            if (warn == null || Time.time < nextWord) return;
            nextWord = Time.time + gap;
            warn(line);
        }

        // ------------------------------------------------------------------ on foot
        /// <summary>`lead` (and `mate` beside) walk the way after `pause` seconds; he follows. Sets st.fail when noticed or
        /// when they are lost.</summary>
        public static IEnumerator OnFoot(CoStep st, StoryNpc lead, StoryNpc mate, IList<Vector3> points, float pause, Action<string> warn)
        {
            var way = new Way(points);
            float s = 0f, speed = 0f, noticed = 0f, lost = 0f, pace = 0f;
            float turnAt = Time.time + pause + 7f, until = 0f, go = Time.time + pause;
            int phase = 0;   // 0 walking, 1 about to turn, 2 looking back
            Vector3 last = P ? P.transform.position : Vector3.zero;
            foreach (var n in new[] { lead, mate }) if (n) { n.Follow(null); n.enabled = false; }   // this moves them
            st.progress01 = () => s / Mathf.Max(1f, way.Length);
            while (s < way.Length - 0.1f)
            {
                if (!lead || !P) { st.fail = "Wo nazar se gayab ho gaye"; yield break; }
                float dt = Time.deltaTime;

                // the two of them
                if (phase == 0 && Time.time > turnAt) { phase = 1; until = Time.time + 1.1f; Tell(warn, "w_turn", 5f); }
                else if (phase == 1 && Time.time > until) { phase = 2; until = Time.time + 2.1f; }
                else if (phase == 2 && Time.time > until) { phase = 0; turnAt = Time.time + UnityEngine.Random.Range(7f, 11f); }
                speed = Mathf.MoveTowards(speed, Time.time < go || phase == 2 ? 0f : phase == 1 ? 0.5f : 1.3f, dt * 2.5f);
                s += speed * dt;
                Step(lead, way.At(s, out Vector3 dir), Time.time < go ? lead.transform.forward : phase == 2 ? -dir : dir, speed, dt);
                if (mate)
                {
                    Vector3 beside = way.At(Mathf.Max(0f, s - 0.9f), out Vector3 md);
                    Step(mate, beside + new Vector3(md.z, 0f, -md.x) * 0.4f, Time.time < go ? mate.transform.forward : md, speed, dt);
                }

                // him
                Vector3 me = P.transform.position, gap = me - lead.transform.position;
                pace = Mathf.Lerp(pace, dt > 0f ? Flat(me - last) / dt : 0f, 1f - Mathf.Exp(-8f * dt));
                last = me;
                float d = Flat(gap), front = d > 0.1f ? Vector3.Dot(lead.transform.forward, Vector3.ProjectOnPlane(gap, Vector3.up) / d) : 1f;
                bool open = d < 30f && Sees(lead.transform.position + Vector3.up * 1.5f, me + Vector3.up * (P.Crouched ? 0.7f : 1.3f));
                float rate = -0.08f;
                if (phase == 2 && front > 0.3f && open)
                    rate = Mathf.Lerp(0.95f, 0.15f, d / 28f) * (pace < 0.5f ? 0.4f : 1.5f) * (P.Crouched ? 0.5f : 1f);
                else if (front > 0.45f && d < 16f && open && phase != 2) rate = 0.75f;   // in front of them
                else if (d < 6f) rate = 0.35f;
                else if (d < 13f && pace > 4.6f) rate = 0.3f;                              // running up behind
                noticed = Mathf.Clamp01(noticed + rate * dt);
                if (rate > 0.2f && phase == 0) Tell(warn, "w_close");
                ShadowMeter.Show(noticed, phase == 0 ? "" : Loc.L("Mud rahi hai - ruk jao!", "She's turning - stand still!"));
                if (noticed >= 1f)
                {
                    for (float t = 0f; t < 1.3f; t += Time.deltaTime)   // she looks straight at him
                    {
                        Step(lead, lead.transform.position, me - lead.transform.position, 0f, Time.deltaTime);
                        yield return null;
                    }
                    st.fail = "Usne dekh liya";
                    yield break;
                }
                lost = d > 38f ? lost + dt : 0f;
                if (lost > 1f) Tell(warn, "w_far");
                if (lost > 7f) { st.fail = "Wo nazar se gayab ho gaye"; yield break; }
                yield return null;
            }
            foreach (var n in new[] { lead, mate }) if (n) { n.rig.speed = 0f; n.enabled = true; }
        }

        static void Step(StoryNpc n, Vector3 at, Vector3 face, float speed, float dt)
        {
            at.y = n.transform.position.y;   // the height he is at: the stairs under him, never an arch or a roof over him
            n.transform.position = StoryKit.Floor(at);
            face.y = 0f;
            if (face.sqrMagnitude > 1e-3f) n.transform.rotation = Quaternion.Slerp(n.transform.rotation, Quaternion.LookRotation(face), 1f - Mathf.Exp(-6f * dt));
            if (n.rig) { n.rig.speed = speed; n.rig.grounded = true; }
        }

        // ------------------------------------------------------------------ by scooty
        /// <summary>She rides `hers`; he follows on `mine` with `friend` behind him, for `metres` of the way. `started` once
        /// he is on.</summary>
        public static IEnumerator ByScooty(CoStep st, RoadRun hers, StoryRide mine, StoryNpc friend, float metres, Action<string> warn, Action started)
        {
            string text = st.text;
            float noticed = 0f, lost = 0f, mirrorAt = 0f, mirrorEnd = 0f, start = -1f;
            bool aboard = false;
            st.progress01 = () => start < 0f || !hers ? 0f : Mathf.Clamp01((start - hers.Left) / metres);
            while (true)
            {
                if (!hers || !P) { st.fail = "Wo nazar se gayab ho gaye"; yield break; }
                if (mine == null || !mine.Alive) { st.fail = "Gaadi toot gayi"; yield break; }
                float dt = Time.deltaTime;
                if (mine.Driven && !aboard)
                {
                    aboard = true;
                    mine.Board(friend);
                    if (start < 0f) { start = hers.Left; mirrorAt = Time.time + 12f; hers.go = true; started?.Invoke(); }
                }
                else if (!mine.Driven && aboard) { aboard = false; mine.Leave(friend); }
                st.text = aboard ? text : "Jassi ki scooty pe baitho";
                if (start < 0f) { yield return null; continue; }

                Vector3 gap = mine.Pos - hers.transform.position;
                float d = Flat(gap);
                bool ahead = d > 0.1f && d < 25f && Vector3.Dot(hers.transform.forward, gap / Mathf.Max(0.1f, gap.magnitude)) > 0.3f;
                if (Time.time > mirrorAt) { mirrorEnd = Time.time + 2.6f; mirrorAt = Time.time + UnityEngine.Random.Range(11f, 16f); }
                bool mirror = Time.time < mirrorEnd;
                float rate = ahead ? 0.7f : d < 9f ? 0.4f : mirror && d < 22f ? Mathf.Lerp(0.6f, 0.15f, d / 22f) : -0.07f;
                noticed = Mathf.Clamp01(noticed + rate * dt);
                if (aboard && GameInput.HornPressed && d < 70f) { noticed = Mathf.Clamp01(noticed + 0.4f); nextWord = 0f; Tell(warn, "w_horn"); }
                else if (rate > 0.2f) Tell(warn, "w_close");
                ShadowMeter.Show(noticed, mirror ? Loc.L("Sheesha dekh rahi hai - door raho!", "She's checking her mirror - hang back!") : "");
                if (noticed >= 1f) { for (float t = 0f; t < 0.8f; t += Time.deltaTime) yield return null; st.fail = "Usne dekh liya"; yield break; }

                // she waits for nobody, but the two never lose each other by a bend: slower when he is far back, or fell off
                hers.want = !aboard ? 2.2f : d > 70f ? 4.6f : d < 14f ? 8.6f : 7.2f;
                lost = d > 130f ? lost + dt : 0f;
                if (lost > 1f) Tell(warn, "w_far");
                if (lost > 8f) { st.fail = "Wo nazar se gayab ho gaye"; yield break; }
                if (hers.Done || start - hers.Left > metres) break;
                yield return null;
            }
        }
    }

    /// <summary>A story two-wheeler ridden along a way on the roads, keeping left, slowing over the end (like Uncle's bike,
    /// Chapter0.Ride). Off till `go`.</summary>
    public class RoadRun : MonoBehaviour
    {
        public bool go;
        public float want = 7f;
        public float Left { get; private set; }
        public bool Done { get; private set; }

        BikeRide bike;
        List<Vector3> way;
        float[] s;
        int i = 1;
        float t, down;
        AudioSource engine;

        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        public static RoadRun On(BikeRide b, List<Vector3> route)
        {
            var r = b.gameObject.AddComponent<RoadRun>();
            r.bike = b;
            r.way = route;
            r.s = new float[route.Count];
            for (int k = 1; k < route.Count; k++) r.s[k] = r.s[k - 1] + Flat(route[k] - route[k - 1]);
            r.Left = r.s[r.s.Length - 1];
            var e = r.engine = b.gameObject.AddComponent<AudioSource>();
            e.clip = Resources.Load<AudioClip>("Audio/veh/eng_bike");
            e.loop = true; e.playOnAwake = false; e.spatialBlend = 1f; e.minDistance = 3f; e.maxDistance = 70f; e.dopplerLevel = 0f;
            e.volume = 0.6f * GameSettings.Master; e.pitch = 0.7f;
            return r;
        }

        Vector3 Heading(int k)
        {
            Vector3 d = way[Mathf.Min(k + 1, way.Count - 1)] - way[Mathf.Max(0, k - 1)];
            d.y = 0f;
            return d.sqrMagnitude > 1e-4f ? d.normalized : transform.forward;
        }

        /// <summary>The point k of the way, on the left side of the road.</summary>
        Vector3 Lane(int k) { Vector3 d = Heading(k); return way[k] + new Vector3(-d.z, 0f, d.x) * 1.4f; }

        void FixedUpdate()
        {
            if (!go || Done || !bike || way.Count < 2) return;
            float dt = Time.fixedDeltaTime;
            if (engine && !engine.isPlaying && engine.clip) engine.Play();
            if (bike.Crashed)
            {
                // knocked over by something: up again on the road, no fuss
                if ((down += dt) > 1.5f) { down = 0f; bike.Recover(); bike.Place(StoryWalker.Ground(Lane(i) + Vector3.up * 1.5f), Heading(i)); }
                return;
            }
            Vector3 pos = transform.position;
            while (i < way.Count - 1 && Flat(way[i] - pos) < 7f) i++;
            Left = s[s.Length - 1] - s[i] + Flat(way[i] - pos);
            t += dt;
            float v = Left < 25f ? Mathf.Lerp(0f, want, Mathf.Clamp01((Left - 2f) / 23f)) : Mathf.Min(want, 1.5f + t * 2.2f);
            bike.Drive(Lane(i), v, dt);
            if (engine) engine.pitch = Mathf.Lerp(engine.pitch, 0.7f + Mathf.Clamp01(bike.Speed / 9f) * 0.6f, dt * 3f);
            if (Left < 5f && bike.Speed < 0.5f) Done = true;
        }
    }

    /// <summary>The bar that fills as he is noticed, with a word under it; it goes by itself when nobody feeds it.</summary>
    class ShadowMeter : MonoBehaviour
    {
        static ShadowMeter inst;
        CanvasGroup group;
        Image fill;
        Text label, note;
        float until;

        public static void Show(float v, string word)
        {
            if (!inst)
            {
                var canvas = UiKit.Canvas("Shadow meter", 840);
                DontDestroyOnLoad(canvas.gameObject);
                inst = canvas.gameObject.AddComponent<ShadowMeter>();
                inst.group = canvas.gameObject.AddComponent<CanvasGroup>();
                inst.group.alpha = 0f;
                inst.group.blocksRaycasts = inst.group.interactable = false;
                Vector2 top = new Vector2(0.5f, 1f);
                inst.label = UiKit.Txt("Label", canvas.transform, top, top, new Vector2(0f, -150f), new Vector2(600f, 40f), 26, TextAnchor.MiddleCenter, HudStyle.Ink, true);
                var bar = UiKit.Panel("Bar", canvas.transform, top, top, new Vector2(0f, -194f), new Vector2(420f, 18f), new Color(1f, 1f, 1f, 0.16f), true);
                inst.fill = UiKit.Img("Fill", bar.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(420f, 18f), HudStyle.Teal, HudStyle.RoundedSmall);
                inst.fill.type = Image.Type.Filled;
                inst.fill.fillMethod = Image.FillMethod.Horizontal;
                inst.note = UiKit.Txt("Note", canvas.transform, top, top, new Vector2(0f, -222f), new Vector2(1000f, 52f), 34, TextAnchor.MiddleCenter, HudStyle.Marigold, true);
            }
            inst.until = Time.unscaledTime + 0.3f;
            inst.label.text = Loc.L("Shak", "Suspicion");
            inst.note.text = word ?? "";
            inst.fill.fillAmount = v;
            inst.fill.color = Color.Lerp(HudStyle.Teal, HudStyle.Coral, v);
        }

        void Update()
        {
            bool on = Time.unscaledTime < until && !Cutscene.Playing;
            group.alpha = Mathf.MoveTowards(group.alpha, on ? 1f : 0f, Time.unscaledDeltaTime * 5f);
        }
    }
}
