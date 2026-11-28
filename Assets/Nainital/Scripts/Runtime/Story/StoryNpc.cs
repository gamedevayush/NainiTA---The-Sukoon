using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// A story person standing in the world outside a scene (Chapter 1: Sharma ji at his hotel's door, Bunty at his stall,
    /// Babu ji at the ARTO counter, the examiner, the tourists and the customers): made from the character library, idle
    /// on the ground, turning the head to the player when he comes near. It can carry a mark over its head ("?" someone
    /// waiting for him, "!" the next story person), be talked to (E: `talk`), follow him (a tourist to the hotel: along his
    /// own footsteps, walking, jogging or running to keep up, and riding with him in a hired auto: AutoRide.Companion),
    /// walk somewhere by itself (into the hotel) and say a line in the game (a voice at the person, the subtitle, the moving
    /// mouth: Bark).
    /// </summary>
    public class StoryNpc : MonoBehaviour
    {
        public string id, nameKey, nameEn;
        public Color nameColor = HudStyle.Marigold;
        public HumanoidRig rig;
        /// <summary>E near it: what happens (null: nothing to say).</summary>
        public Action talk;
        public string talkPrompt = "Baat karo";
        /// <summary>Turns the head to the player within this distance (0: never).</summary>
        public float lookRadius = 6f;

        public static readonly Dictionary<string, StoryNpc> All = new Dictionary<string, StoryNpc>();
        public static StoryNpc Get(string id) => id != null && All.TryGetValue(id, out var n) && n ? n : null;

        Transform mark;
        TextMesh markText;
        StoryTalkSpot spot;
        AudioSource voice;

        /// <summary>A person `id` (a CharacterLibrary look) at `at` facing `face` (flat), registered for the code scenes
        /// (Cutscene.Props[id]).</summary>
        public static StoryNpc Spawn(string id, string look, bool female, bool elder, Vector3 at, Vector3 face, string nameKey, string nameEn, Color color)
        {
            Remove(id);
            var go = Cutscene.MakePerson("Story: " + id, look, female, elder, false, out var rig);
            var n = go.AddComponent<StoryNpc>();
            n.id = id; n.rig = rig; n.nameKey = nameKey; n.nameEn = nameEn; n.nameColor = color;
            face.y = 0f;
            go.transform.SetPositionAndRotation(StoryWalker.Ground(at + Vector3.up * 1.5f), Quaternion.LookRotation(face.sqrMagnitude > 1e-4f ? face.normalized : Vector3.forward));
            All[id] = n;
            Cutscene.Props[id] = go.transform;
            return n;
        }

        public static void Remove(string id)
        {
            if (string.IsNullOrEmpty(id) || !All.TryGetValue(id, out var n)) return;
            All.Remove(id);
            if (Cutscene.Props.TryGetValue(id, out var t) && (!t || (n && t == n.transform))) Cutscene.Props.Remove(id);
            if (n) Destroy(n.gameObject);
        }

        public static void RemoveAll(Func<string, bool> which = null)
        {
            var ids = new List<string>(All.Keys);
            foreach (var k in ids) if (which == null || which(k)) Remove(k);
        }

        void Awake()
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false; voice.spatialBlend = 0.75f; voice.minDistance = 4f; voice.maxDistance = 40f; voice.dopplerLevel = 0f;
            spot = gameObject.AddComponent<StoryTalkSpot>();
            spot.npc = this;
        }

        void OnDestroy()
        {
            if (AutoRide.Companion == gameObject) { AutoRide.Companion = null; AutoRide.CompanionRig = null; }
        }

        // ------------------------------------------------------------------ the mark over the head
        /// <summary>"?" (waits for him, marigold), "!" (the story's next, marigold), "" / null: none.</summary>
        public void Mark(string s)
        {
            if (string.IsNullOrEmpty(s)) { if (mark) mark.gameObject.SetActive(false); return; }
            if (!mark)
            {
                var g = new GameObject("Mark");
                mark = g.transform;
                mark.SetParent(transform, false);
                mark.localPosition = Vector3.up * 2.35f;
                markText = g.AddComponent<TextMesh>();
                markText.font = HudStyle.Bold;
                g.GetComponent<MeshRenderer>().sharedMaterial = HudStyle.Bold.material;
                markText.fontSize = 96; markText.characterSize = 0.07f;
                markText.anchor = TextAnchor.MiddleCenter;
                markText.color = new Color(1f, 0.8f, 0.2f);
                g.AddComponent<FaceCamera>();
            }
            mark.gameObject.SetActive(true);
            markText.text = s;
        }

        // ------------------------------------------------------------------ each frame: idle, the look, following
        Transform follow;
        readonly List<Vector3> crumbs = new List<Vector3>();
        float speedNow, behindFor;
        Vector3? walkTo; Action walkDone;
        /// <summary>How far behind the one it follows (flat metres; 0 when not following).</summary>
        public float Behind { get; private set; }
        public bool Following => follow;

        /// <summary>Walk behind `who` (null: stop) along their footsteps.</summary>
        public void Follow(Transform who)
        {
            follow = who; crumbs.Clear(); behindFor = 0f;
            if (who) { AutoRide.Companion = gameObject; AutoRide.CompanionRig = rig; }
            else if (AutoRide.Companion == gameObject) { AutoRide.Companion = null; AutoRide.CompanionRig = null; }
        }

        /// <summary>Walk straight to `p` (on the ground) and call `done` there.</summary>
        public void WalkTo(Vector3 p, Action done = null) { walkTo = p; walkDone = done; }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!rig) return;
            if (AutoRide.Companion == gameObject && AutoRide.CompanionSeated) { crumbs.Clear(); return; }   // riding with him
            var p = PlayerController.Instance;
            float want = 0f;
            Vector3 me = transform.position;
            if (walkTo.HasValue)
            {
                Vector3 to = walkTo.Value - me; to.y = 0f;
                if (to.magnitude < 0.4f) { walkTo = null; var d = walkDone; walkDone = null; d?.Invoke(); }
                else { Step(to, 1.4f, dt); return; }
            }
            if (follow && p)
            {
                Vector3 lead = follow.position;
                // his footsteps (every 0.7 m), so it goes where he went - round corners and through doors, not through walls
                if (crumbs.Count == 0 || Flat(lead - crumbs[crumbs.Count - 1]) > 0.7f) crumbs.Add(lead);
                if (crumbs.Count > 400) crumbs.RemoveAt(0);
                Behind = Flat(lead - me);
                // a big gap (he ran off, or got off an auto far away): it waits where it is and calls out (the mission does)
                while (crumbs.Count > 1 && Flat(crumbs[0] - me) < 0.5f) crumbs.RemoveAt(0);
                if (Behind > 2.2f && crumbs.Count > 0)
                {
                    want = Behind > 14f ? 4.6f : Behind > 6f ? 3.0f : 1.5f;
                    Vector3 to = crumbs[0] - me; to.y = 0f;
                    if (to.sqrMagnitude < 0.01f && crumbs.Count > 1) { crumbs.RemoveAt(0); to = crumbs[0] - me; to.y = 0f; }
                    Step(to, want, dt);
                    return;
                }
                crumbs.Clear();
                crumbs.Add(lead);
            }
            else Behind = 0f;
            // standing: idle, the head to him when he is near
            speedNow = Mathf.MoveTowards(speedNow, 0f, dt * 4f);
            rig.speed = speedNow; rig.grounded = true;
            if (lookRadius > 0f && p && !Cutscene.Playing)
            {
                bool near = Flat(p.transform.position - me) < lookRadius;
                var lk = GetComponent<StoryLook>();
                if (near) StoryLook.For(gameObject, p.transform, 0.8f);
                else if (lk && lk.target == p.transform) lk.target = null;
            }
        }

        void Step(Vector3 to, float speed, float dt)
        {
            speedNow = Mathf.MoveTowards(speedNow, speed, dt * 3f);
            Vector3 step = to.normalized * Mathf.Min(to.magnitude, speedNow * dt);
            transform.position = StoryWalker.Ground(transform.position + step + Vector3.up * 1.2f);
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-7f * dt));
            rig.speed = speedNow; rig.grounded = true;
            var lk = GetComponent<StoryLook>();
            if (lk) lk.target = null;
        }

        /// <summary>Put it at `p` (on the ground) facing `face`.</summary>
        public void Place(Vector3 p, Vector3 face)
        {
            face.y = 0f;
            transform.SetPositionAndRotation(StoryWalker.Ground(p + Vector3.up * 1.5f), face.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(face.normalized) : transform.rotation);
            crumbs.Clear(); walkTo = null;
        }

        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        // ------------------------------------------------------------------ a line in the game
        Coroutine barking;
        public bool Barking => barking != null;

        /// <summary>A line of a scene file (Resources/Story/&lt;scene&gt;.json, the say step named `line`) spoken here: the
        /// voice from this person, the subtitle, the mouth. Returns how long it lasts.</summary>
        public float Bark(string scene, string line)
        {
            var s = StoryTalk.Line(scene, line);
            if (s == null) { Debug.LogWarning($"[Nainital] story: no line '{line}' in {scene}"); return 0f; }
            if (barking != null) StopCoroutine(barking);
            var clip = string.IsNullOrEmpty(s.voice) ? null : Resources.Load<AudioClip>(s.voice);
            float dur = clip ? clip.length + 0.4f : Mathf.Clamp(0.06f * (s.en ?? "").Length, 1.6f, 5f);
            barking = StartCoroutine(BarkRun(s, clip, dur));
            return dur;
        }

        IEnumerator BarkRun(Cutscene.Step s, AudioClip clip, float dur)
        {
            var ui = StoryUI.Ensure();
            if (clip) { voice.clip = clip; voice.volume = GameSettings.Master; voice.Play(); MouthTalk.Speak(gameObject, voice, clip); }
            string text = string.IsNullOrEmpty(s.key) ? Loc.T(s.en ?? "") : Loc.L(s.key, string.IsNullOrEmpty(s.en) ? s.key : s.en);
            string name = string.IsNullOrEmpty(nameKey) ? "" : Loc.L(nameKey, nameEn ?? nameKey);
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                if (!Cutscene.Playing && !StoryDirector.Current) ui.LineShow(name, text, nameColor, Mathf.Clamp01(t / Mathf.Max(0.3f, dur * 0.5f)));
                yield return null;
            }
            if (!Cutscene.Playing && !StoryDirector.Current) ui.HideTalk();
            barking = null;
        }
    }

    /// <summary>E by a story person (StoryNpc.talk).</summary>
    public class StoryTalkSpot : Interactable
    {
        public StoryNpc npc;
        public override string Prompt => npc ? Loc.T(npc.talkPrompt) + (string.IsNullOrEmpty(npc.nameKey) ? "" : ": " + Loc.L(npc.nameKey, npc.nameEn ?? npc.nameKey)) : "";
        public override bool CanInteract(PlayerController p) =>
            npc && npc.talk != null && !Cutscene.Playing && !StoryDirector.Current && p && p.CurrentMode == PlayerController.Mode.Normal && !p.Boarding;
        public override void Interact(PlayerController p) => npc.talk?.Invoke();
        public override Vector3 Point => transform.position + Vector3.up * 1.0f;
    }

    /// <summary>
    /// The lines of a code scene file found by name (a say step's "name"), and a talk played face to face: the player
    /// put in front of the person, both turned to each other, then the scene (Cutscene, the person as a prop).
    /// </summary>
    public static class StoryTalk
    {
        static readonly Dictionary<string, Cutscene.StoryScript> cache = new Dictionary<string, Cutscene.StoryScript>();

        public static Cutscene.Step Line(string scene, string name)
        {
            if (!cache.TryGetValue(scene, out var sc) || sc == null) cache[scene] = sc = Cutscene.Load(scene);
            if (sc == null || sc.steps == null) return null;
            foreach (var s in sc.steps) if (s.op == "say" && s.name == name) return s;
            return null;
        }

        /// <summary>Face to face with `npc` (he stands `gap` in front of it), then the scene `id`; `done` after.</summary>
        public static bool Play(StoryNpc npc, string id, Action done, float gap = 1.6f) => Play(npc, Cutscene.Load(id), done, gap);

        /// <summary>Face to face with `npc` (null: where he is), then the scene `script`; `done` after.</summary>
        public static bool Play(StoryNpc npc, Cutscene.StoryScript script, Action done, float gap = 1.6f)
        {
            var p = PlayerController.Instance;
            if (script == null || !p || Cutscene.Playing) return false;
            if (!npc) return Cutscene.Play(script, done) != null;
            Vector3 front = npc.transform.forward; front.y = 0f; front.Normalize();
            Vector3 at = npc.transform.position + front * gap;
            // he stands where he is if he is already close and in front of it
            Vector3 d = p.transform.position - npc.transform.position; d.y = 0f;
            if (d.magnitude > 0.9f && d.magnitude < 3.2f && Vector3.Dot(d.normalized, front) > 0.2f) at = p.transform.position;
            Vector3 toNpc = npc.transform.position - at; toNpc.y = 0f;
            SaveGame.Place(p, StoryWalker.Ground(at + Vector3.up * 1.2f), Quaternion.LookRotation(toNpc.normalized).eulerAngles.y);
            npc.transform.rotation = Quaternion.LookRotation(-toNpc.normalized);
            return Cutscene.Play(script, done) != null;
        }
    }
}
