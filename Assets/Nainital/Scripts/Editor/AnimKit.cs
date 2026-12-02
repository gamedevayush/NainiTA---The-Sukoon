using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Every character move as a real Mixamo clip (user, 2026-11-18: "legs theek nahi hain... gun shoot, run, walk,
    /// shout, punch, kick and jitne animation use ho rahe hain vo Mixamo se uthaao"). The clips (Mixamo X Bot, without
    /// skin, 30 fps; packs Locomotion, Female Locomotion, Pistol/Handgun Locomotion, Action Adventure, Gestures Basic and
    /// single motions, fetched by the google-flow-automation skill's Mixamo scripts) live in Characters/Anims and play on
    /// every rigged character through its Humanoid avatar. Builds Resources/NainitalCharacter.controller:
    ///   layer 0 Base (full body): Move (idle / walk / jog / run by Speed), MoveF (the women's set), Pistol (aimed pistol
    ///           idle / walk / run), Air, Swim, Sit, Drive, Knocked -> GetUp, Dead. Chosen by the bools.
    ///   layer 1 Action (full body, weight set by HumanoidRig while one plays): Jab, Cross, Hook, Kick, Hit, Roll, Yell,
    ///           Wave, Talk, Nod, Shake, Angry (triggers), speed by ActSpeed.
    ///   layer 2 Upper (arms and chest): Shoot.
    /// Bridge / batch: call AnimKit.Build
    /// </summary>
    public static class AnimKit
    {
        public const string Dir = "Assets/Nainital/Characters/Anims";
        public const string ControllerPath = "Assets/Resources/NainitalCharacter.controller";
        /// <summary>Mixamo's X Bot in T-pose (with skin): the shared avatar of the Mixamo clips.</summary>
        public const string XBotPath = "Assets/Nainital/Characters/XBot/xbot_tpose.fbx";
        public static Avatar XBotAvatar => AssetDatabase.LoadAllAssetsAtPath(XBotPath).OfType<Avatar>().FirstOrDefault(a => a && a.isHuman && a.isValid);

        /// <summary>Re-import X Bot, then every Mixamo clip through its avatar. Bridge: call AnimKit.RelinkMixamo</summary>
        public static void RelinkMixamo()
        {
            AssetDatabase.ImportAsset(XBotPath, ImportAssetOptions.ForceUpdate);
            var av = XBotAvatar;
            if (!av) { Debug.LogError("[Nainital] anim kit: no human avatar from " + XBotPath); return; }
            int n = 0;
            foreach (var f in Directory.GetFiles(Dir, "*.fbx"))
            {
                AssetDatabase.ImportAsset(f.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
                n++;
            }
            Debug.Log($"[Nainital] anim kit: {n} Mixamo clips now read through the X Bot T-pose avatar ({av.name})");
        }

        static readonly HashSet<string> Loops = new HashSet<string>
        {
            "m_idle", "m_walking", "m_running", "f_idle", "f_walking", "f_running", "jogging", "pistol_idle", "pistol_walk",
            "pistol_run", "pistol_walk_backward", "pistol_strafe", "pistol_strafe_2", "falling_idle", "treading_water",
            "swimming", "driving", "sitting_idle", "talking", "gesture_weight_shift", "block",
            "car_passenger_jostled", "sit_hands_thighs", "crouch_idle", "crouch_walk",   // passengers (Vehicle Setup tool, 2026-11-19)
        };

        public static bool IsLoop(string file) => Loops.Contains(Path.GetFileNameWithoutExtension(file));

        static AnimationClip Clip(string name)
        {
            var c = AssetDatabase.LoadAllAssetsAtPath($"{Dir}/{name}.fbx").OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview__"));
            if (!c) Debug.LogWarning("[Nainital] anim kit: no clip " + name);
            return c;
        }

        // ---- Asset Store clips (user, 2026-11-20 night: "bike pe and car me bethne ka animation theek nahi, dhoondh ke add
        // karo" - Mixamo has no motorcycle riding). Two free packs from the owner's Unity account, Standard Asset Store EULA:
        // they are NOT in git (the repo is public; .gitignore), so on a new PC import them from Package Manager > My Assets
        // and run this again. Without them the animator is built without the Ride / Pillion / Grip states and HumanoidRig
        // keeps its procedural riding pose.
        public const string MotoDir = "Assets/MotoInteractionAnimsFREE/Animations";   // "Motorcycle Interaction Animset FREE" (SpectraMotions)
        public const string KevinPoses = "Assets/Kevin Iglesias/Human Animations/Animations/Masked Poses";   // "Human Basic Motions FREE" (Kevin Iglesias)
        // the same pack's locomotion (2 Dec 2026, owner: "leher ke chlre hain and leg ulta hojaara chlte chlte"): the frame
        // capture (AnimCapture) showed every character's LEFT knee bending backwards in the Mixamo walk and the hips
        // rolling 24 degrees in the run. ClipLegCheck found why: each Mixamo clip (X Bot, "without skin") made its own avatar
        // from its file's rest pose, which is not a T-pose, so the left leg's muscles came out twisted (Upper Leg Twist
        // -0.89, Foot Twist -3.8, knee stretch 1.38 = past straight). Kevin Iglesias' clips share one T-pose avatar
        // (HumanM_Model / HumanF_Model, CopyFromOther) and are clean and symmetric: idle, walk 1.9, run 3.8, sprint 5.7 m/s.
        public const string KevinMove = "Assets/Kevin Iglesias/Human Animations/Animations";
        static readonly Dictionary<string, string> Store = new Dictionary<string, string>
        {
            { "AS_Idle_Riding", MotoDir + "/Mounted/Idle/AS_Idle_Riding.fbx" },
            { "AS_Turn_V1_Left_Loop", MotoDir + "/Riding/Turn_V1/AS_Turn_V1_Left_Loop.fbx" },
            { "AS_Turn_V1_Right_Loop", MotoDir + "/Riding/Turn_V1/AS_Turn_V1_Right_Loop.fbx" },
            { "AS_Turn_V1_Left_Loop_Passenger", MotoDir + "/Riding/Turn_V1/AS_Turn_V1_Left_Loop_Passenger.fbx" },
            { "AS_Turn_V1_Right_Loop_Passenger", MotoDir + "/Riding/Turn_V1/AS_Turn_V1_Right_Loop_Passenger.fbx" },
            { "AS_Mount_Left", MotoDir + "/Mounted/Mount/AS_Mount_Left.fbx" },
            { "AS_Dismount_Left", MotoDir + "/Mounted/Dismount/AS_Dismount_Left.fbx" },
            { "AS_Bike_Start", MotoDir + "/Interactions/Start/AS_Bike_Start.fbx" },
            { "Human@ObjectGripHands01", KevinPoses + "/Human@ObjectGripHands01.fbx" },
            { "HumanM@Idle01", KevinMove + "/Male/Idles/HumanM@Idle01.fbx" },
            { "HumanM@Walk01_Forward", KevinMove + "/Male/Movement/Walk/HumanM@Walk01_Forward.fbx" },
            { "HumanM@Run01_Forward", KevinMove + "/Male/Movement/Run/HumanM@Run01_Forward.fbx" },
            { "HumanM@Sprint01_Forward", KevinMove + "/Male/Movement/Sprint/HumanM@Sprint01_Forward.fbx" },
            { "HumanM@Fall01", KevinMove + "/Male/Movement/Jump/HumanM@Fall01.fbx" },
            { "HumanF@Idle01", KevinMove + "/Female/Idles/HumanF@Idle01.fbx" },
            { "HumanF@Walk01_Forward", KevinMove + "/Female/Movement/Walk/HumanF@Walk01_Forward.fbx" },
            { "HumanF@Run01_Forward", KevinMove + "/Female/Movement/Run/HumanF@Run01_Forward.fbx" },
            { "HumanF@Sprint01_Forward", KevinMove + "/Female/Movement/Sprint/HumanF@Sprint01_Forward.fbx" },
        };
        static readonly HashSet<string> StoreLoops = new HashSet<string>
        {
            "AS_Idle_Riding", "AS_Turn_V1_Left_Loop", "AS_Turn_V1_Right_Loop", "AS_Turn_V1_Left_Loop_Passenger",
            "AS_Turn_V1_Right_Loop_Passenger", "Human@ObjectGripHands01",
            "HumanM@Idle01", "HumanM@Walk01_Forward", "HumanM@Run01_Forward", "HumanM@Sprint01_Forward", "HumanM@Fall01",
            "HumanF@Idle01", "HumanF@Walk01_Forward", "HumanF@Run01_Forward", "HumanF@Sprint01_Forward",
        };

        public static bool IsStoreClip(string path) => Store.ContainsValue(path);
        public static bool IsStoreLoop(string path) => StoreLoops.Contains(Path.GetFileNameWithoutExtension(path));

        static AnimationClip StoreClip(string name)
        {
            if (!Store.TryGetValue(name, out var p) || !File.Exists(p)) return null;
            return AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview__"));
        }

        /// <summary>Re-import the store clips the animator uses so AnimClipImport sets them like ours (root kept in place,
        /// loops). Returns how many were found.</summary>
        static int PrepareStoreClips()
        {
            int n = 0;
            foreach (var p in Store.Values)
                if (File.Exists(p)) { AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate); n++; }
            return n;
        }

        /// <summary>Which leg is forward at the clip's start: + left, - right (the humanoid "Upper Leg Front-Back" muscles).
        /// Blending a walk that starts on one foot with a run that starts on the other folds both legs together.</summary>
        public static float LeadLeg(AnimationClip c)
        {
            if (!c) return 0f;
            float l = 0f, r = 0f;
            foreach (var b in AnimationUtility.GetCurveBindings(c))
            {
                if (b.propertyName == "Left Upper Leg Front-Back") l = AnimationUtility.GetEditorCurve(c, b).Evaluate(0f);
                if (b.propertyName == "Right Upper Leg Front-Back") r = AnimationUtility.GetEditorCurve(c, b).Evaluate(0f);
            }
            return l - r;
        }

        /// <summary>How far each leg swings in a clip (range of the "Upper Leg Front-Back" muscle): a run whose legs barely
        /// move shows up here.</summary>
        public static void SwingReport()
        {
            var sb = new System.Text.StringBuilder("[Nainital] leg swing (muscle range L / R), length:");
            foreach (var path in Directory.GetFiles(Dir, "*.fbx"))
            {
                var c = Clip(Path.GetFileNameWithoutExtension(path));
                if (!c) continue;
                float lo = 9, hi = -9, lo2 = 9, hi2 = -9;
                foreach (var b in AnimationUtility.GetCurveBindings(c))
                {
                    bool L = b.propertyName == "Left Upper Leg Front-Back", R = b.propertyName == "Right Upper Leg Front-Back";
                    if (!L && !R) continue;
                    var cv = AnimationUtility.GetEditorCurve(c, b);
                    for (float t = 0; t <= c.length; t += c.length / 40f)
                    {
                        float v = cv.Evaluate(t);
                        if (L) { lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); } else { lo2 = Mathf.Min(lo2, v); hi2 = Mathf.Max(hi2, v); }
                    }
                }
                sb.AppendLine().Append($"  {c.name}: {hi - lo:F2} / {hi2 - lo2:F2}, {c.length:F2} s");
            }
            Debug.Log(sb.ToString());
        }

        public static void LeadReport()
        {
            var sb = new System.Text.StringBuilder("[Nainital] lead leg at t=0 (+ left forward):");
            foreach (var n in new[] { "m_walking", "jogging", "m_running", "f_walking", "f_running", "pistol_walk", "pistol_run", "swimming" })
                sb.Append($" {n} {LeadLeg(Clip(n)):F2}");
            Debug.Log(sb.ToString());
        }

        [MenuItem("Nainital/6b. Build character animator (Mixamo clips)", priority = 6)]
        public static void Build()
        {
            AssetDatabase.Refresh();
            int store = PrepareStoreClips();
            Directory.CreateDirectory("Assets/Resources");
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            void P(string n, AnimatorControllerParameterType t, float def = 0f)
            {
                ctrl.AddParameter(new AnimatorControllerParameter { name = n, type = t, defaultFloat = def, defaultBool = def > 0f });
            }
            P("Speed", AnimatorControllerParameterType.Float);
            P("ActSpeed", AnimatorControllerParameterType.Float, 1f);
            P("Grounded", AnimatorControllerParameterType.Bool, 1f);
            foreach (var b in new[] { "Dead", "Knocked", "Rising", "Seated", "Driving", "Swim", "Aim", "Female" }) P(b, AnimatorControllerParameterType.Bool);
            // the vehicle ones too: from 19 Nov their states were built but these triggers were never added, so every
            // "CarEnter" / "PulledOut" ... call did nothing and Unity logged "parameter does not exist" (found 20 Nov night)
            foreach (var t in new[] { "Jab", "Cross", "Hook", "Kick", "Hit", "Roll", "Yell", "Wave", "Talk", "Nod", "Shake", "Angry", "Shoot",
                                      "CarEnter", "CarExit", "PulledOut", "RemoveDriver", "Honk", "StandToSit", "SitToStand" })
                P(t, AnimatorControllerParameterType.Trigger);

            // ---- layer 0: where the body is and how it moves
            var sm = ctrl.layers[0].stateMachine;
            AnimatorState Blend(string name, params (string clip, float at)[] parts)
            {
                var st = ctrl.CreateBlendTreeInController(name, out var tree, 0);
                tree.blendType = BlendTreeType.Simple1D;
                tree.blendParameter = "Speed";
                tree.useAutomaticThresholds = false;
                foreach (var (clip, at) in parts) { var c = Clip(clip); if (c) tree.AddChild(c, at); }
                return st;
            }
            AnimatorState Single(AnimatorStateMachine m, string name, string clip, bool speedParam = false)
            {
                var st = m.AddState(name);
                st.motion = Clip(clip);
                if (speedParam) { st.speedParameterActive = true; st.speedParameter = "ActSpeed"; }
                return st;
            }
            // one-cycle loops only: the Jogging clip is 2.6 s of several strides, and blended with the 0.7 s run cycle
            // it froze the legs (user, 2026-11-18: "bahut kharab bhaag raha hai"). The run is pure at the player's run
            // speed (4.4 m/s); faster plays it faster (HumanoidRig.DriveAnimator).
            // Kevin Iglesias' locomotion when the pack is in (thresholds = the clips' own speeds: no sliding feet; HumanoidRig
            // WalkRef / RunRef match); else the Mixamo set as before
            AnimatorState move, moveF;
            if (StoreClip("HumanM@Walk01_Forward") && StoreClip("HumanF@Walk01_Forward"))
            {
                AnimatorState KBlend(string name, string g, float walk, float run, float sprint)
                {
                    var st = ctrl.CreateBlendTreeInController(name, out var tree, 0);
                    tree.blendType = BlendTreeType.Simple1D;
                    tree.blendParameter = "Speed";
                    tree.useAutomaticThresholds = false;
                    tree.AddChild(StoreClip($"Human{g}@Idle01"), 0f);
                    tree.AddChild(StoreClip($"Human{g}@Walk01_Forward"), walk);
                    tree.AddChild(StoreClip($"Human{g}@Run01_Forward"), run);
                    tree.AddChild(StoreClip($"Human{g}@Sprint01_Forward"), sprint);
                    return st;
                }
                move = KBlend("Move", "M", 1.9f, 3.8f, 5.7f);
                moveF = KBlend("MoveF", "F", 1.94f, 3.87f, 5.81f);
                Debug.Log("[Nainital] anim kit: locomotion from Kevin Iglesias (Human Basic Motions)");
            }
            else
            {
                move = Blend("Move", ("m_idle", 0f), ("m_walking", 1.5f), ("m_running", 4.4f));
                moveF = Blend("MoveF", ("f_idle", 0f), ("f_walking", 1.4f), ("f_running", 4.4f));
                Debug.LogWarning("[Nainital] anim kit: Kevin Iglesias pack missing - Mixamo locomotion (its left knee bends backwards)");
            }
            var pistol = Blend("Pistol", ("pistol_idle", 0f), ("pistol_walk", 1.4f), ("pistol_run", 4.5f));
            var swim = Blend("Swim", ("treading_water", 0f), ("swimming", 1.2f));
            // crouched (2 Dec 2026, owner: "crouch(sit) dedo"): idle .. walk by Speed, when crouch_idle / crouch_walk are in
            // Characters/Anims (Mixamo X Bot, like the rest); HumanoidRig sets Crouch
            AnimatorState crouch = null;
            if (File.Exists($"{Dir}/crouch_idle.fbx") && File.Exists($"{Dir}/crouch_walk.fbx"))
            {
                P("Crouch", AnimatorControllerParameterType.Bool);
                crouch = Blend("Crouch", ("crouch_idle", 0f), ("crouch_walk", 1.3f));
            }
            var air = Single(sm, "Air", "falling_idle");
            var kFall = StoreClip("HumanM@Fall01");
            if (kFall) air.motion = kFall;
            var sit = Single(sm, "Sit", "sitting_idle");
            var drive = Single(sm, "Drive", "driving");
            var knocked = Single(sm, "Knocked", "knocked_down");
            var getUp = Single(sm, "GetUp", "getting_up");
            var dead = Single(sm, "Dead", "death_back");
            sm.defaultState = move;

            // on a motorbike / scooty (the Asset Store pack): the rider's riding idle with the lean blended in by Lean
            // (-1 left .. +1 right), the pillion's two lean loops (their mix at 0 sits straight)
            AnimatorState ride = null, pillion = null;
            var rideIdle = StoreClip("AS_Idle_Riding");
            if (rideIdle)
            {
                P("Ride", AnimatorControllerParameterType.Bool);
                P("Pillion", AnimatorControllerParameterType.Bool);
                P("Lean", AnimatorControllerParameterType.Float);
                AnimatorState LeanTree(string name, (string clip, float at)[] parts)
                {
                    var st = ctrl.CreateBlendTreeInController(name, out var tree, 0);
                    tree.blendType = BlendTreeType.Simple1D;
                    tree.blendParameter = "Lean";
                    tree.useAutomaticThresholds = false;
                    foreach (var (clip, at) in parts) { var c = StoreClip(clip); if (c) tree.AddChild(c, at); }
                    return st;
                }
                ride = LeanTree("Ride", new[] { ("AS_Turn_V1_Left_Loop", -1f), ("AS_Idle_Riding", 0f), ("AS_Turn_V1_Right_Loop", 1f) });
                pillion = LeanTree("PillionRide", new[] { ("AS_Turn_V1_Left_Loop_Passenger", -1f), ("AS_Turn_V1_Right_Loop_Passenger", 1f) });
            }

            void Any(AnimatorState to, float blend, params (string p, bool v)[] when)
            {
                var t = sm.AddAnyStateTransition(to);
                t.canTransitionToSelf = false;
                t.hasExitTime = false;
                t.duration = blend;
                foreach (var (p, v) in when) t.AddCondition(v ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, p);
                // every ordinary state waits while on a bike, or Move (Grounded) would pull the rider off it every frame
                if (ride != null && to != ride && to != pillion && to != dead && to != knocked && to != getUp)
                {
                    t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Ride");
                    t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Pillion");
                }
            }
            // most important first (Any State transitions are tried in order)
            Any(dead, 0.15f, ("Dead", true));
            Any(knocked, 0.1f, ("Knocked", true), ("Dead", false));
            Any(getUp, 0.15f, ("Rising", true), ("Knocked", false), ("Dead", false));   // HumanoidRig holds Rising while it plays
            if (ride != null)
            {
                Any(ride, 0.2f, ("Ride", true), ("Dead", false), ("Knocked", false));
                Any(pillion, 0.2f, ("Pillion", true), ("Ride", false), ("Dead", false), ("Knocked", false));
            }
            Any(drive, 0.2f, ("Driving", true), ("Dead", false), ("Knocked", false));
            Any(sit, 0.25f, ("Seated", true), ("Driving", false), ("Dead", false), ("Knocked", false));
            Any(swim, 0.3f, ("Swim", true), ("Seated", false), ("Driving", false), ("Dead", false), ("Knocked", false));
            Any(air, 0.15f, ("Grounded", false), ("Swim", false), ("Seated", false), ("Driving", false), ("Dead", false), ("Knocked", false), ("Rising", false));
            Any(pistol, 0.2f, ("Aim", true), ("Grounded", true), ("Swim", false), ("Seated", false), ("Driving", false), ("Dead", false), ("Knocked", false), ("Rising", false));
            if (crouch != null)
            {
                Any(crouch, 0.25f, ("Crouch", true), ("Aim", false), ("Grounded", true), ("Swim", false), ("Seated", false), ("Driving", false), ("Dead", false), ("Knocked", false), ("Rising", false));
                Any(moveF, 0.25f, ("Female", true), ("Crouch", false), ("Aim", false), ("Grounded", true), ("Swim", false), ("Seated", false), ("Driving", false), ("Dead", false), ("Knocked", false), ("Rising", false));
                Any(move, 0.25f, ("Female", false), ("Crouch", false), ("Aim", false), ("Grounded", true), ("Swim", false), ("Seated", false), ("Driving", false), ("Dead", false), ("Knocked", false), ("Rising", false));
            }
            else
            {
                Any(moveF, 0.2f, ("Female", true), ("Aim", false), ("Grounded", true), ("Swim", false), ("Seated", false), ("Driving", false), ("Dead", false), ("Knocked", false), ("Rising", false));
                Any(move, 0.2f, ("Female", false), ("Aim", false), ("Grounded", true), ("Swim", false), ("Seated", false), ("Driving", false), ("Dead", false), ("Knocked", false), ("Rising", false));
            }
            // ---- layer 1: actions over everything (HumanoidRig fades this layer in while one plays)
            var actSm = new AnimatorStateMachine { name = "Action", hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(actSm, ctrl);
            ctrl.AddLayer(new AnimatorControllerLayer { name = "Action", stateMachine = actSm, defaultWeight = 0f, blendingMode = AnimatorLayerBlendingMode.Override });
            var none = actSm.AddState("None");
            actSm.defaultState = none;
            foreach (var (trig, clip) in new[] { ("Jab", "punch_jab"), ("Cross", "punch_cross"), ("Hook", "punch_hook"), ("Kick", "kick_roundhouse"),
                                                 ("Hit", "hit_reaction"), ("Roll", "roll"), ("Yell", "yelling"), ("Wave", "waving"), ("Talk", "talking"),
                                                 ("Nod", "gesture_head_nod_yes"), ("Shake", "gesture_shaking_head_no"), ("Angry", "gesture_angry_gesture"),
                                                 // getting in and out of vehicles (Vehicle Setup tool, 2026-11-19)
                                                 ("CarEnter", "car_enter"), ("CarExit", "car_exit"), ("PulledOut", "car_pulled_out"),
                                                 ("RemoveDriver", "car_remove_driver"), ("Honk", "car_honk"),
                                                 ("StandToSit", "stand_to_sit"), ("SitToStand", "sit_to_stand") })
            {
                var st = Single(actSm, trig, clip, true);
                var t = actSm.AddAnyStateTransition(st);
                t.hasExitTime = false;
                t.duration = 0.06f;
                t.canTransitionToSelf = true;
                t.AddCondition(AnimatorConditionMode.If, 0f, trig);
                var back = st.AddTransition(none);
                back.hasExitTime = true;
                back.exitTime = 0.95f;
                back.duration = 0.1f;
            }
            // getting on / off a two-wheeler and the kick / button start (the Asset Store pack)
            foreach (var (trig, clip) in new[] { ("Mount", "AS_Mount_Left"), ("Dismount", "AS_Dismount_Left"), ("BikeStart", "AS_Bike_Start") })
            {
                var c = StoreClip(clip);
                if (!c) continue;
                P(trig, AnimatorControllerParameterType.Trigger);
                var st = actSm.AddState(trig);
                st.motion = c;
                st.speedParameterActive = true;
                st.speedParameter = "ActSpeed";
                var t = actSm.AddAnyStateTransition(st);
                t.hasExitTime = false;
                t.duration = 0.08f;
                t.canTransitionToSelf = true;
                t.AddCondition(AnimatorConditionMode.If, 0f, trig);
                var back = st.AddTransition(none);
                back.hasExitTime = true;
                back.exitTime = 0.95f;
                back.duration = 0.12f;
            }

            // ---- layer 2: the pistol's shot over the arms and chest
            var mask = new AvatarMask { name = "UpperBody" };
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                var part = (AvatarMaskBodyPart)i;
                bool upper = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head || part == AvatarMaskBodyPart.LeftArm ||
                             part == AvatarMaskBodyPart.RightArm || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers;
                mask.SetHumanoidBodyPartActive(part, upper);
            }
            AssetDatabase.AddObjectToAsset(mask, ctrl);
            var upSm = new AnimatorStateMachine { name = "Upper", hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(upSm, ctrl);
            ctrl.AddLayer(new AnimatorControllerLayer { name = "Upper", stateMachine = upSm, defaultWeight = 0f, blendingMode = AnimatorLayerBlendingMode.Override, avatarMask = mask });
            var unone = upSm.AddState("None");
            upSm.defaultState = unone;
            var shoot = Single(upSm, "Shoot", "pistol_shoot", true);
            var ts = upSm.AddAnyStateTransition(shoot);
            ts.hasExitTime = false;
            ts.duration = 0.04f;
            ts.canTransitionToSelf = true;
            ts.AddCondition(AnimatorConditionMode.If, 0f, "Shoot");
            var tb = shoot.AddTransition(unone);
            tb.hasExitTime = true;
            tb.exitTime = 0.9f;
            tb.duration = 0.1f;

            // ---- layer 3: the fingers closed round the steering wheel / the grips (HumanoidRig weights it in while driving
            // or riding; the Kevin Iglesias "Object Grip Hands" pose, fingers only)
            var grip = StoreClip("Human@ObjectGripHands01");
            if (grip)
            {
                var fm = new AvatarMask { name = "Fingers" };
                for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                {
                    var part = (AvatarMaskBodyPart)i;
                    fm.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers);
                }
                AssetDatabase.AddObjectToAsset(fm, ctrl);
                var gSm = new AnimatorStateMachine { name = "Grip", hideFlags = HideFlags.HideInHierarchy };
                AssetDatabase.AddObjectToAsset(gSm, ctrl);
                ctrl.AddLayer(new AnimatorControllerLayer { name = "Grip", stateMachine = gSm, defaultWeight = 0f, blendingMode = AnimatorLayerBlendingMode.Override, avatarMask = fm });
                var gs = gSm.AddState("Grip");
                gs.motion = grip;
                gSm.defaultState = gs;
            }

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            // the AnimatorController calls above record Undo steps: a Ctrl+Z in the editor later (moving a seat or a lamp in
            // the Vehicle Setup tool) walked back through them and left the controller EMPTY in memory - no parameters, no
            // states, every character in its default pose dropped through its seat and 1.7 M "Parameter 'Speed' does not
            // exist" lines in the log (20 Nov 23:10). The built controller is not something to undo.
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ControllerPath)) if (o) Undo.ClearUndo(o);
            Undo.ClearUndo(ctrl);
            int clips = ctrl.animationClips.Distinct().Count();
            Debug.Log($"[Nainital] character animator: {clips} clips -> {ControllerPath}" + (rideIdle ? $" (with the motorbike pack: Ride / Pillion / Mount / Dismount; {store} store clips)" : " (no motorbike pack: procedural riding)") + (grip ? ", finger grip layer" : ""));
        }
    }

    /// <summary>Import settings for the Mixamo clips: Humanoid (their own X Bot avatar), loops where they loop, the root
    /// kept in place (rotation, height and ground position baked into the pose: the game moves the character).</summary>
    class AnimClipImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (assetPath == AnimKit.XBotPath)
            {
                // X Bot in its T-pose with skin (Mixamo, 2 Dec 2026): the one avatar every Mixamo clip is read through
                var xi = (ModelImporter)assetImporter;
                xi.animationType = ModelImporterAnimationType.Human;
                xi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                xi.importAnimation = false;
                xi.materialImportMode = ModelImporterMaterialImportMode.None;
                xi.importCameras = xi.importLights = false;
                return;
            }
            if (!assetPath.StartsWith(AnimKit.Dir + "/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Human;
            // each clip file made its own avatar from its non-T-pose rest, which twisted the left leg (ClipLegCheck, 2 Dec
            // 2026); with the T-pose X Bot in, every clip shares its avatar
            var xbot = AnimKit.XBotAvatar;
            if (xbot) { mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; mi.sourceAvatar = xbot; }
            else mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importCameras = mi.importLights = false;
            mi.animationCompression = ModelImporterAnimationCompression.Optimal;
        }

        void OnPreprocessAnimation()
        {
            if (AnimKit.IsStoreClip(assetPath))
            {
                // the Asset Store clips the animator uses: their own frame ranges and names kept (the turn loops are frames
                // 10-30 of their takes), the root held in place like ours, loops where they loop
                var si = (ModelImporter)assetImporter;
                var sc = si.clipAnimations.Length > 0 ? si.clipAnimations : si.defaultClipAnimations;
                bool sl = AnimKit.IsStoreLoop(assetPath);
                foreach (var c in sc)
                {
                    c.loopTime = sl;
                    c.lockRootRotation = true;
                    c.keepOriginalOrientation = true;
                    c.lockRootHeightY = true;
                    c.keepOriginalPositionY = true;
                    c.lockRootPositionXZ = true;
                    c.keepOriginalPositionXZ = true;
                }
                si.clipAnimations = sc;
                return;
            }
            if (!assetPath.StartsWith(AnimKit.Dir + "/")) return;
            var mi = (ModelImporter)assetImporter;
            bool loop = AnimKit.IsLoop(assetPath);
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.loopTime = loop;
                c.loopPose = false;
                c.lockRootRotation = true;
                c.keepOriginalOrientation = true;
                c.lockRootHeightY = true;
                c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = true;
                c.keepOriginalPositionXZ = true;
                c.name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            }
            mi.clipAnimations = clips;
        }
    }
}
