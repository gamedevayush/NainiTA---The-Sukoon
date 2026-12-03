using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>Nainital's famous cheeky monkeys: wander near temples/viewpoints, snatch snacks, run off when chased.
    /// The body is the Tripo monkey (Resources/Animals/monkey, the same model as AnimalManager's troops) with its own clips
    /// (owner, 3 Dec 2026: "mandir ke bandar ko apna asli tripo bandar se replace kro"); WorldBuilder.BuildMonkeys puts it
    /// in the scene, and a monkey built before that (the old procedural rig with a tail) gets it when play starts.</summary>
    [RequireComponent(typeof(CharacterMotor))]
    public class Monkey : MonoBehaviour
    {
        public float wanderRadius = 9f;
        Vector3 home, target;
        CharacterMotor motor;
        HumanoidRig rig;
        float think, fleeTimer, stealCooldown;

        Animation anim;
        readonly Dictionary<string, string> clips = new Dictionary<string, string>();
        string playing;
        bool tripo;
        static GameObject tripoPrefab;
        static Material tripoMat;
        static bool tripoTried;
        static readonly string[] Keys = { "idle", "walk", "run", "sit" };

        static readonly string[] Steals =
        {
            "Bandar aapke haath se bhutta cheen ke bhaag gaya!",
            "Bandar ne chips ka packet uda liya!",
            "Bandar aapka chashma kheench ke le gaya... aur wapas phek diya!",
            "Bandar ne momos wala dona cheen liya!",
        };

        void Awake()
        {
            motor = GetComponent<CharacterMotor>();
            tripo = UseTripo();
            if (!tripo) rig = GetComponentInChildren<HumanoidRig>();
            home = transform.position;
            target = home;
            stealCooldown = Random.Range(5f, 20f);
        }

        /// <summary>The Tripo body: the one the scene carries ("Model"), else made here in place of the old rig.</summary>
        bool UseTripo()
        {
            var model = transform.Find("Model");
            if (!model)
            {
                if (!tripoTried) { tripoTried = true; tripoPrefab = Resources.Load<GameObject>("Animals/monkey"); }
                if (!tripoPrefab) return false;
                foreach (var old in GetComponentsInChildren<HumanoidRig>(true)) old.gameObject.SetActive(false);
                var go = Instantiate(tripoPrefab, transform, false);
                go.name = "Model";
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * go.transform.localRotation;   // AnimalManager.modelYaw
                go.transform.localScale *= Random.Range(0.92f, 1.08f);
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = TripoMaterial(r.sharedMaterial);
                    if (r is SkinnedMeshRenderer smr) { smr.updateWhenOffscreen = false; if (Application.isMobilePlatform) smr.quality = SkinQuality.Bone2; }
                }
                model = go.transform;
            }
            // the monkey's own size (Animal.MonkeySpec: 0.5 m tall, 0.15 m round), not the old rig's 0.9 m
            var cc = GetComponent<CharacterController>();
            if (cc)
            {
                var spec = Animal.MonkeySpec;
                cc.radius = spec.radius;
                cc.height = Mathf.Max(spec.height, spec.radius * 2f + 0.06f);
                cc.center = new Vector3(0f, cc.height * 0.5f + 0.02f, 0f);
                cc.stepOffset = Mathf.Min(0.3f, cc.height * 0.9f);
                cc.skinWidth = Mathf.Min(0.08f, spec.radius * 0.25f);
            }
            anim = model.GetComponentInChildren<Animation>(true);
            clips.Clear();
            if (anim)
            {
                anim.playAutomatically = false;
                anim.cullingType = AnimationCullingType.BasedOnRenderers;
                foreach (AnimationState s in anim)
                {
                    string n = s.name.ToLowerInvariant();
                    int bar = n.LastIndexOf('|');
                    if (bar >= 0) n = n.Substring(bar + 1);
                    s.wrapMode = WrapMode.Loop;
                    foreach (var k in Keys)
                        if (n == k || (!clips.ContainsKey(k) && n.EndsWith(k))) clips[k] = s.name;
                }
            }
            return true;
        }

        /// <summary>As AnimalManager makes it: URP Lit with Animals/monkey_color, matte.</summary>
        static Material TripoMaterial(Material imported)
        {
            if (tripoMat) return tripoMat;
            var tex = Resources.Load<Texture2D>("Animals/monkey_color");
            Material m;
            if (imported && imported.shader && imported.shader.name.Contains("Universal")) m = new Material(imported);
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                m = sh ? new Material(sh) : imported ? new Material(imported) : null;
            }
            if (!m) return imported;
            m.name = "M_monkey_temple";
            if (tex)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.12f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            tripoMat = m;
            return m;
        }

        void Play(string key, float speed)
        {
            if (!anim) return;
            if (!clips.TryGetValue(key, out var name) && !clips.TryGetValue("idle", out name)) return;
            if (playing != name) { anim.CrossFade(name, key == "run" || playing == null ? 0.18f : 0.3f); playing = name; }
            var st = anim[name];
            if (st != null) st.speed = speed;
        }

        void Update()
        {
            if (!tripo && !rig) rig = GetComponentInChildren<HumanoidRig>();
            float dt = Time.deltaTime;
            var p = PlayerController.Instance;
            stealCooldown -= dt;
            Vector3 desired = Vector3.zero;
            float speed = tripo ? Animal.MonkeySpec.walk * 1.4f : 1.3f;
            if (p && p.CurrentMode == PlayerController.Mode.Normal)
            {
                Vector3 toP = p.transform.position - transform.position;
                toP.y = 0;
                float d = toP.magnitude;
                if (d < 2.2f && stealCooldown <= 0f)
                {
                    stealCooldown = Random.Range(25f, 50f);
                    fleeTimer = 3.5f;
                    GameEvents.ShowToast(Steals[Random.Range(0, Steals.Length)], 3f);
                }
                else if (d < 5f && GameInput.SprintHeld && GameInput.Move.sqrMagnitude > 0.1f)
                {
                    if (fleeTimer <= 0f) GameEvents.RaiseMonkeyScared();
                    fleeTimer = 2.5f;
                }
                if (fleeTimer > 0f)
                {
                    fleeTimer -= dt;
                    desired = -toP.normalized;
                    speed = tripo ? Animal.MonkeySpec.flee : 5.5f;
                }
            }
            if (fleeTimer <= 0f)
            {
                think -= dt;
                if (think <= 0f)
                {
                    think = Random.Range(2f, 6f);
                    Vector2 r = Random.insideUnitCircle * wanderRadius;
                    target = home + new Vector3(r.x, 0, r.y);
                }
                Vector3 to = target - transform.position;
                to.y = 0;
                if (to.magnitude > 0.8f) desired = to.normalized;
            }
            if ((transform.position - home).sqrMagnitude > 40f * 40f) desired = (home - transform.position).normalized;
            motor.Move(desired * speed, 10f, dt);
            if (desired.sqrMagnitude > 0.01f) motor.FaceTowards(desired, 500f, dt);
            float v = motor.HorizontalVelocity.magnitude;
            if (tripo)
            {
                var spec = Animal.MonkeySpec;
                if (v < 0.15f) Play(think > 3f ? "sit" : "idle", 1f);   // sits around between wanders
                else if (v < (spec.walk + spec.run) * 0.5f) Play("walk", Mathf.Clamp(v / spec.clipWalk, 0.5f, 1.8f));
                else Play("run", Mathf.Clamp(v / spec.clipRun, 0.6f, 1.7f));
            }
            else if (rig)
            {
                rig.speed = v * 1.6f;   // quick little steps
                rig.grounded = motor.Grounded || motor.AirTime < 0.2f;
                rig.seated = desired.sqrMagnitude < 0.01f && think > 3f;  // sits around between wanders
            }
        }
    }
}
