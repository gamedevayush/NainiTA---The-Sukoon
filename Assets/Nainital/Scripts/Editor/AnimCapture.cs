using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Frame capture of a walking / running character from the side (owner, 2 Dec 2026: "saare animaiton gbdb hain ..
    /// leher ke chlre hain and leg ulta hojaara chlte chlte...frame capture kro"). Play mode (PlayTest.Begin first).
    /// Bridge: write the argument to Bridge/arg.txt, then "call AnimCapture.Start"; poll "call AnimCapture.Status" until
    /// it says done. Argument: "name;mode;frames;fps;who" - mode walk | run | sprint | idle (the player's input), who
    /// player | npc (the nearest walking pedestrian). Frames: Shots/anim/&lt;name&gt;_NN.png (a side camera that follows),
    /// numbers: Shots/anim/&lt;name&gt;.csv - per frame and leg the knee's bend and whether it points forward (a knee
    /// pointing backwards = the "leg ulta"), the feet's sideways places (crossing), the hips' yaw / roll / sideways shift
    /// against the root (the "leher").
    /// </summary>
    public static class AnimCapture
    {
        static string name, mode, who;
        static int frames, done;
        static float interval, nextAt, warmUntil;
        static Camera cam;
        static RenderTexture rt;
        static HumanoidRig rig;
        static Animator anim;
        static readonly StringBuilder csv = new StringBuilder();
        static string state = "idle";
        static readonly string Dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Shots/anim"));

        public static void Status() => Debug.Log("[Nainital] anim capture: " + state);

        /// <summary>The Crouch button once (toggle), then the player's crouch state, capsule and speed.</summary>
        public static void Crouch() { GameInput.TouchCrouch = true; }
        public static void Report()
        {
            var p = PlayerController.Instance;
            var cc = p ? p.GetComponent<CharacterController>() : null;
            Debug.Log($"[Nainital] player: crouched {(p && p.Crouched)}, capsule {(cc ? cc.height : 0f):F2} m centre {(cc ? cc.center.y : 0f):F2}, speed {(p && p.Rig ? p.Rig.speed : 0f):F2} m/s, rig.crouched {(p && p.Rig && p.Rig.crouched)}");
        }
        public static void Move(string how)
        {
            GameInput.TouchMove = how == "stop" ? Vector2.zero : new Vector2(0f, 1f);
            GameInput.TouchRun = how == "sprint";
        }
        public static void Go() => Move("go");
        public static void Sprint() => Move("sprint");
        public static void Halt() => Move("stop");

        public static void Start()
        {
            if (!EditorApplication.isPlaying) throw new System.Exception("play mode first (PlayTest.Begin)");
            string arg = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../Bridge/arg.txt"))).Trim();
            var a = arg.Split(';');
            name = a.Length > 0 && a[0].Length > 0 ? a[0] : "walk";
            mode = a.Length > 1 ? a[1] : "walk";
            frames = a.Length > 2 && int.TryParse(a[2], out var f) ? f : 24;
            interval = 1f / (a.Length > 3 && float.TryParse(a[3], out var fps) ? fps : 20f);
            who = a.Length > 4 ? a[4] : "player";
            Directory.CreateDirectory(Dir);
            foreach (var old in Directory.GetFiles(Dir, name + "_*.png")) File.Delete(old);

            var pc = PlayerController.Instance;
            rig = null;
            if (who == "npc")
            {
                float bd = float.MaxValue;
                Vector3 from = pc ? pc.transform.position : Vector3.zero;
                foreach (var r in Object.FindObjectsByType<HumanoidRig>(FindObjectsSortMode.None))
                {
                    if (!r || (pc && r.transform.IsChildOf(pc.transform)) || r.speed < 0.6f || !r.Anim) continue;
                    float d = (r.transform.position - from).sqrMagnitude;
                    if (d < bd) { bd = d; rig = r; }
                }
            }
            else rig = pc ? pc.Rig : null;
            if (!rig) throw new System.Exception("no character to capture (" + who + ")");
            anim = rig.Anim;

            // the player's input for the whole capture
            if (who == "player")
            {
                GameInput.TouchMove = mode == "idle" ? Vector2.zero : new Vector2(0f, mode == "walk" ? 0.35f : 1f);
                GameInput.TouchSprint = mode == "sprint";
            }
            if (HUD.Instance) HUD.Instance.SetAlpha(0f);

            if (!rt) rt = new RenderTexture(560, 700, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            if (!cam)
            {
                var go = new GameObject("AnimCapture camera") { hideFlags = HideFlags.DontSave };
                cam = go.AddComponent<Camera>();
                cam.fieldOfView = 32f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 300f;
                cam.enabled = false;
            }
            cam.targetTexture = rt;
            csv.Clear();
            csv.AppendLine("frame,t,speed,kneeL_deg,kneeL_fwd,kneeR_deg,kneeR_fwd,footL_x,footR_x,hip_yaw,hip_roll,hip_x,hip_y,lean");
            done = 0;
            warmUntil = Time.time + 1.5f;
            nextAt = warmUntil;
            state = $"warming {rig.name} ({who}, {mode})";
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Debug.Log($"[Nainital] anim capture {name}: {rig.name}, {who}, {mode}, {frames} frames at {1f / interval:F0} fps");
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || !rig) { Stop("stopped (play mode ended or the character went)"); return; }
            if (who == "player")   // the input is taken every frame (Take): hold it
            {
                GameInput.TouchMove = mode == "idle" ? Vector2.zero : new Vector2(0f, mode == "walk" ? 0.35f : 1f);
                GameInput.TouchSprint = mode == "sprint";
            }
            if (Time.time < nextAt) return;
            nextAt += interval;
            if (Time.time < warmUntil) return;

            Transform root = rig.transform;
            Vector3 fwd = Vector3.ProjectOnPlane(root.forward, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, fwd);
            Vector3 chest = root.position + Vector3.up * 0.95f;
            // from his right side, else his left, nearer if a wall is in the way (the run went into a hillside)
            int mask = ~((1 << 8) | (1 << 9) | (1 << 2) | (1 << VehicleFactory.VehicleLayer));
            Vector3 best = chest + right * 1.2f;
            float bestD = 0f;
            foreach (var side in new[] { right, -right })
            {
                Vector3 dirc = (side * 3.6f + Vector3.up * 0.15f - fwd * 0.4f).normalized;
                float d = Physics.Raycast(chest, dirc, out var hitc, 3.7f, mask, QueryTriggerInteraction.Ignore) ? hitc.distance - 0.3f : 3.7f;
                if (d > bestD) { bestD = d; best = chest + dirc * d; }
                if (d >= 3.6f) break;
            }
            cam.transform.position = best;
            cam.transform.LookAt(chest);
            cam.Render();
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(Dir, $"{name}_{done:00}.png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            // the numbers
            string Leg(HumanBodyBones up, HumanBodyBones low, HumanBodyBones foot, out float footX)
            {
                footX = 0f;
                if (!anim || !anim.isHuman) return ",";
                Transform h = anim.GetBoneTransform(up), k = anim.GetBoneTransform(low), f = anim.GetBoneTransform(foot);
                if (!h || !k || !f) return ",";
                Vector3 hk = k.position - h.position, kf = f.position - k.position;
                float bend = Vector3.Angle(hk, kf);
                Vector3 hf = f.position - h.position;
                Vector3 onLine = h.position + Vector3.Project(k.position - h.position, hf);
                float kneeFwd = Vector3.Dot(k.position - onLine, fwd);   // + = knee forward of the hip-foot line (right)
                footX = Vector3.Dot(f.position - root.position, right);
                return $"{bend:F1},{kneeFwd:F3}";
            }
            string l = Leg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, out float fl);
            string r = Leg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, out float fr);
            float yaw = 0f, roll = 0f, hx = 0f, hy = 0f;
            var hips = anim && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Hips) : null;
            var ul = anim && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg) : null;
            var ur = anim && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.RightUpperLeg) : null;
            if (hips && ul && ur)
            {
                Vector3 across = ur.position - ul.position;   // the pelvis's left-right line
                Vector3 flat = Vector3.ProjectOnPlane(across, Vector3.up);
                yaw = Vector3.SignedAngle(right, flat, Vector3.up);
                roll = Mathf.Atan2(across.y, flat.magnitude) * Mathf.Rad2Deg;
                hx = Vector3.Dot(hips.position - root.position, right);
                hy = hips.position.y - root.position.y;
            }
            // the torso's forward lean: hips -> head against the vertical, + = leaning forward (deg)
            float lean = 0f;
            var head = anim && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            if (hips && head) { Vector3 t = head.position - hips.position; lean = Mathf.Atan2(Vector3.Dot(t, fwd), t.y) * Mathf.Rad2Deg; }
            csv.AppendLine($"{done},{Time.time:F3},{rig.speed:F2},{l},{r},{fl:F3},{fr:F3},{yaw:F1},{roll:F1},{hx:F3},{hy:F3},{lean:F1}");
            done++;
            state = $"capturing {done}/{frames}";
            if (done >= frames)
            {
                File.WriteAllText(Path.Combine(Dir, name + ".csv"), csv.ToString());
                Stop($"done {name}: {frames} frames -> Shots/anim");
            }
        }

        static void Stop(string why)
        {
            EditorApplication.update -= Tick;
            if (who == "player") { GameInput.TouchMove = Vector2.zero; GameInput.TouchSprint = false; }
            if (HUD.Instance) HUD.Instance.SetAlpha(1f);
            state = why;
            Debug.Log("[Nainital] anim capture: " + why);
        }
    }
}
