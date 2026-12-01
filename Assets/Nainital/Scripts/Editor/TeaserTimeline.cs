using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Rendering.Universal;
using UnityEngine.Timeline;

namespace Nainital.EditorTools
{
    /// <summary>
    /// The Naina Horizons teaser as ONE timeline in the Nainital scene (owner, 1 Dec 2026: "timeline tum hi poori create
    /// krdo..single shot..and runtime pe functions ke liye events call..taaki main bhi edit krsku").
    ///
    /// The object "Teaser" (tag EditorOnly: stripped from every build, so it can never play in the game; inactive, its
    /// director does not play on awake) holds:
    ///   - PlayableDirector + Assets/Nainital/Cinematics/Teaser/Teaser.playable
    ///   - TeaserCam: a second camera for the free shots (Activation track = when it is on, Animation track = its moves:
    ///     Teaser_cam.anim, keys you can move in the Animation window / record over in the Timeline)
    ///   - SignalReceiver + TeaserActions: the "Game actions" Signal track's markers; each signal's reaction lists the calls
    ///     (Hour, Busy, Crowd, PlayerAt, Walk, Car, MenuHover, Title ...) with their arguments - edit them in the Inspector
    ///   - an Audio track with the voice (naina_vo_hindi_v2), 0.3 s in, to time things against
    /// When the free camera is off, the game's own camera (behind the player) is what you see.
    ///
    /// Bridge / menu:
    ///   call TeaserTimeline.Build   - (edit mode) makes it all again from the shot list below: overwrites hand edits!
    ///   call Teaser.BeginMenu       - Play with the main menu at 1080 x 1920, then
    ///   call TeaserTimeline.Play    - plays it (to watch), or
    ///   call TeaserTimeline.Rec     - records it: Cinematics/teaser/NainaHorizons_timeline_9x16.mp4 (voice muxed in)
    /// </summary>
    public static class TeaserTimeline
    {
        const string Folder = "Assets/Nainital/Cinematics/Teaser";
        const string TlPath = Folder + "/Teaser.playable";
        const string AnimPath = Folder + "/Teaser_cam.anim";
        const string VoAsset = Folder + "/naina_vo_hindi_v2.mp3";
        const float VoAt = 0.3f, Length = 54.5f, Lake = 746.4f;
        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        // ---------------------------------------------------------------- the free camera's shots
        struct Cam { public string name; public float t0, t1, fov0, fov1; public Vector3 p0, l0, p1, l1; }

        static Vector3 G(float x, float z, float h) => StoryWalker.Ground(new Vector3(x, 2000f, z)) + Vector3.up * h;
        static Vector3 W(float x, float z, float h) => new Vector3(x, Lake + h, z);

        /// <summary>The centre of a landmark built into the scene (by name), else the map's point on the ground.</summary>
        static Vector3 Landmark(string[] names, float x, float z)
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                foreach (var n in names)
                    if (t.name == n || t.name.StartsWith(n))
                    {
                        var rs = t.GetComponentsInChildren<Renderer>();
                        if (rs.Length == 0) continue;
                        var b = rs[0].bounds;
                        foreach (var r in rs) b.Encapsulate(r.bounds);
                        if (b.size.magnitude > 200f) continue;   // a whole group, not the building
                        Debug.Log($"[Nainital] teaser: {n} = {t.name} at {b.center:F0} size {b.size:F0}");
                        return b.center;
                    }
            Debug.Log($"[Nainital] teaser: {names[0]} not in the scene, map point used");
            return G(x, z, 6f);
        }

        /// <summary>A slow orbit round a building: from `dist` m towards `toward`, `h` m up, turning `deg`.</summary>
        static Cam Orbit(string name, float t0, float t1, Vector3 c, Vector2 toward, float dist, float h, float deg, float fov)
        {
            Vector3 d = new Vector3(toward.x - c.x, 0f, toward.y - c.z).normalized;
            Vector3 P(float a) { var r = Quaternion.Euler(0, a, 0) * d * dist; var p = c + r; p.y = Mathf.Max(G(p.x, p.z, 2f).y, c.y + h); return p; }
            return new Cam { name = name, t0 = t0, t1 = t1, p0 = P(-deg * 0.5f), p1 = P(deg * 0.5f), l0 = c, l1 = c, fov0 = fov, fov1 = fov };
        }

        /// <summary>A viewpoint: the camera at the point, looking out where the ground falls away most (or `dir`), panning.</summary>
        static Cam View(string name, float t0, float t1, float x, float z, Vector2? dir, float pan, float fov, float h)
        {
            Vector3 at = G(x, z, 0f);
            Vector3 best = Vector3.forward;
            if (dir.HasValue) best = new Vector3(dir.Value.x, 0, dir.Value.y).normalized;
            else
            {
                float low = float.MaxValue;
                for (int i = 0; i < 24; i++)
                {
                    var d = Quaternion.Euler(0, i * 15f, 0) * Vector3.forward;
                    float s = 0f;
                    for (float r = 120f; r <= 420f; r += 60f) s += G(x + d.x * r, z + d.z * r, 0f).y;
                    if (s < low) { low = s; best = d; }
                }
            }
            Vector3 p = at - best * 6f;
            p.y = Mathf.Max(G(p.x, p.z, h).y, at.y + h);   // high enough to see over the railings, stalls and trees
            Vector3 L(float a) { var q = p + Quaternion.Euler(0, a, 0) * best * 220f; q.y = at.y - 10f; return q; }
            return new Cam { name = name, t0 = t0, t1 = t1, p0 = p, p1 = p + best * 1.5f, l0 = L(-pan * 0.5f), l1 = L(pan * 0.5f), fov0 = fov, fov1 = fov };
        }

        static List<Cam> Shots()
        {
            var s = new List<Cam>
            {
                // 2.4-6.4 "...open-world game... Naina Horizons!": high over the lake at dawn, down the lake to the sunrise
                new Cam { name = "lake_dawn", t0 = 2.4f, t1 = 6.4f, p0 = W(40f, -40f, 42f), l0 = W(760f, -860f, 0f), p1 = W(120f, -125f, 34f), l1 = W(790f, -880f, 4f), fov0 = 62f, fov1 = 58f },
                // 9.4-11.4 "...wahi Nainital wali vibe": Upper Mall ahead of the player, he walks towards us in the crowd
                new Cam { name = "mall_vibe", t0 = 9.4f, t1 = 11.4f, p0 = G(668.5f, -383.5f, 3.4f), l0 = G(640f, -343f, 1.4f), p1 = G(664f, -377f, 3.0f), l1 = G(638f, -341f, 1.4f), fov0 = 52f, fov1 = 52f },
                // 11.4-15.5 "jheel ke paani mein sheher ka reflection": low over the water at dusk, lights of Mallital
                new Cam { name = "reflection", t0 = 11.4f, t1 = 15.5f, p0 = W(300f, -280f, 2.2f), l0 = W(-40f, 40f, 12f), p1 = W(268f, -246f, 2.8f), l1 = W(-75f, 45f, 12f), fov0 = 50f, fov1 = 50f },
            };
            Vector2 lakeMid = new Vector2(380f, -420f);
            // 17.6-20.7 "...Jama Masjid, Gurudwara, Church"
            s.Add(Orbit("jama_masjid", 17.6f, 18.9f, Landmark(new[] { "Jama Masjid" }, -40f, 60f), lakeMid, 42f, 12f, 14f, 55f));
            s.Add(Orbit("gurudwara", 18.9f, 19.8f, Landmark(new[] { "Gurudwara Sahib", "Gurudwara", "Gurdwara" }, -36f, -126f), lakeMid, 34f, 10f, 12f, 55f));
            s.Add(Orbit("church", 19.8f, 20.7f, Landmark(new[] { "Church of St. Francis", "St. Francis", "St Francis" }, 842f, -765f), lakeMid, 34f, 10f, 12f, 55f));
            // 20.7-25.3 "...Lovers' Point, Khurpatal View, Himalaya Darshan aur Naina Peak"
            s.Add(View("lovers_point", 20.7f, 22.6f, -1424f, -378f, null, 18f, 64f, 11f));
            s.Add(View("naina_peak", 22.6f, 25.3f, -1340f, 1479f, new Vector2(0.15f, 1f), 26f, 64f, 8f));
            // 33.0-36.4 "ek kahaani bhi hai, hasoge, roge": Naina Devi chowk and the Tibetan market at night, from above
            s.Add(new Cam { name = "chowk_night", t0 = 33.0f, t1 = 36.4f, p0 = G(-20f, -95f, 36f), l0 = G(-80f, -145f, 2f), p1 = G(-35f, -100f, 28f), l1 = G(-85f, -148f, 2f), fov0 = 58f, fov1 = 58f });
            // 47.6-54.5 "Baaki... follow kar lo. Mall Road pe milte hain!": Mall Road at night, rising over the crowd
            s.Add(new Cam { name = "mall_night_rise", t0 = 47.6f, t1 = Length, p0 = G(823f, -821f, 2.3f), l0 = G(838f, -868f, 1.6f), p1 = G(812f, -806f, 26f), l1 = G(846f, -905f, 0f), fov0 = 55f, fov1 = 62f });
            return s;
        }

        // ---------------------------------------------------------------- the game actions (signals)
        enum A { Hour, Busy, Crowd, PlayerAt, Walk, Stop, Car, TurnToCamera, MenuHover, MenuContinue, Hud, Title, TitleOff, FadeOut }
        struct Call { public A a; public object v; public Call(A a, object v = null) { this.a = a; this.v = v; } }
        struct Sig { public float t; public string name; public Call[] calls; }

        static Call C(A a, object v = null) => new Call(a, v);

        static List<Sig> Signals()
        {
            const string mallDay = "620.7,-325.9,645.7,-349.2", ndGate = "-95,-135,-56,-154", tallital = "829,-833,839,-882",
                         bazar = "-185,232,-156,205", market = "-96.8,-147.3,-97.1,-173.4", capitol = "23.6,-2.1,450,-350";
            return new List<Sig>
            {
                new Sig { t = 0f,    name = "T00 Menu hover",     calls = new[] { C(A.Busy, true), C(A.MenuHover, 2.2f) } },
                new Sig { t = 2.4f,  name = "T01 Continue",       calls = new[] { C(A.MenuContinue), C(A.Hour, 6.42f) } },
                new Sig { t = 3.3f,  name = "T02 Prep Mall day",  calls = new[] { C(A.Hud, false), C(A.PlayerAt, mallDay), C(A.Crowd, 45) } },
                new Sig { t = 4.6f,  name = "T03 Title",          calls = new[] { C(A.Title, "NAINA|HORIZONS") } },
                new Sig { t = 6.4f,  name = "T04 Mall day walk",  calls = new[] { C(A.TitleOff), C(A.Hour, 11.5f), C(A.PlayerAt, mallDay), C(A.Walk, "0,1") } },
                new Sig { t = 11.4f, name = "T05 Reflection",     calls = new[] { C(A.Stop), C(A.Hour, 18.6f), C(A.PlayerAt, ndGate), C(A.Crowd, 35) } },
                new Sig { t = 15.5f, name = "T06 Naina Devi walk", calls = new[] { C(A.Hour, 16.5f), C(A.PlayerAt, ndGate), C(A.Walk, "0,1") } },
                new Sig { t = 17.6f, name = "T07 Places",         calls = new[] { C(A.Stop) } },
                new Sig { t = 20.7f, name = "T08 Viewpoints",     calls = new[] { C(A.Hour, 6.42f) } },
                new Sig { t = 22.7f, name = "T09 Prep drive",     calls = new[] { C(A.PlayerAt, tallital), C(A.Car, "GAADI"), C(A.Crowd, 30) } },
                new Sig { t = 25.3f, name = "T10 Drive",          calls = new[] { C(A.Hour, 10.5f), C(A.Walk, "0,0.7") } },
                new Sig { t = 30.0f, name = "T11 Bada Bazar",     calls = new[] { C(A.Stop), C(A.Hour, 12f), C(A.PlayerAt, bazar), C(A.Crowd, 50), C(A.Walk, "0,1") } },
                new Sig { t = 33.0f, name = "T12 Night chowk",    calls = new[] { C(A.Stop), C(A.Hour, 20.5f), C(A.PlayerAt, market), C(A.Crowd, 50) } },
                new Sig { t = 36.4f, name = "T13 Market walk",    calls = new[] { C(A.Hour, 17.3f), C(A.PlayerAt, market), C(A.Walk, "0,1") } },
                new Sig { t = 40.2f, name = "T14 Capitol",        calls = new[] { C(A.Stop), C(A.Hour, 6.42f), C(A.PlayerAt, capitol), C(A.Walk, "0,1") } },
                new Sig { t = 42.3f, name = "T15 At the rail",    calls = new[] { C(A.Stop) } },
                new Sig { t = 43.6f, name = "T16 Mall night",     calls = new[] { C(A.Hour, 20.5f), C(A.PlayerAt, tallital), C(A.Crowd, 60), C(A.Walk, "0,1") } },
                new Sig { t = 44.4f, name = "T17 Ek minute",      calls = new[] { C(A.Stop), C(A.TurnToCamera, 0.7f) } },
                new Sig { t = 52.3f, name = "T18 End card",       calls = new[] { C(A.Title, "NAINA|HORIZONS|FOLLOW KARO") } },
                new Sig { t = 53.9f, name = "T19 Fade",           calls = new[] { C(A.FadeOut, 0.6f) } },
            };
        }

        static void AddCall(UnityEvent ev, TeaserActions ta, Call c)
        {
            switch (c.a)
            {
                case A.Hour: UnityEventTools.AddFloatPersistentListener(ev, ta.Hour, (float)c.v); break;
                case A.Busy: UnityEventTools.AddBoolPersistentListener(ev, ta.Busy, (bool)c.v); break;
                case A.Crowd: UnityEventTools.AddIntPersistentListener(ev, ta.Crowd, (int)c.v); break;
                case A.PlayerAt: UnityEventTools.AddStringPersistentListener(ev, ta.PlayerAt, (string)c.v); break;
                case A.Walk: UnityEventTools.AddStringPersistentListener(ev, ta.Walk, (string)c.v); break;
                case A.Stop: UnityEventTools.AddVoidPersistentListener(ev, ta.Stop); break;
                case A.Car: UnityEventTools.AddStringPersistentListener(ev, ta.Car, (string)c.v); break;
                case A.TurnToCamera: UnityEventTools.AddFloatPersistentListener(ev, ta.TurnToCamera, (float)c.v); break;
                case A.MenuHover: UnityEventTools.AddFloatPersistentListener(ev, ta.MenuHover, (float)c.v); break;
                case A.MenuContinue: UnityEventTools.AddVoidPersistentListener(ev, ta.MenuContinue); break;
                case A.Hud: UnityEventTools.AddBoolPersistentListener(ev, ta.Hud, (bool)c.v); break;
                case A.Title: UnityEventTools.AddStringPersistentListener(ev, ta.Title, (string)c.v); break;
                case A.TitleOff: UnityEventTools.AddVoidPersistentListener(ev, ta.TitleOff); break;
                case A.FadeOut: UnityEventTools.AddFloatPersistentListener(ev, ta.FadeOut, (float)c.v); break;
            }
        }

        // ---------------------------------------------------------------- build
        [MenuItem("Nainital/Teaser/Build teaser timeline (overwrites)")]
        public static void Build()
        {
            if (Application.isPlaying) { Debug.Log("[Nainital] teaser: leave Play mode first"); return; }
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Nainital/Cinematics", "Teaser");
            if (!AssetDatabase.IsValidFolder(Folder + "/Signals")) AssetDatabase.CreateFolder(Folder, "Signals");
            string voSrc = Path.Combine(Root, "docs/promo/naina_vo_hindi_v2.mp3");
            if (!File.Exists(Path.Combine(Root, VoAsset)) && File.Exists(voSrc)) { File.Copy(voSrc, Path.Combine(Root, VoAsset)); AssetDatabase.ImportAsset(VoAsset); }

            // the scene object
            var old = Object.FindObjectsByType<PlayableDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(d => d.name == "Teaser");
            if (old) Object.DestroyImmediate(old.gameObject);
            var go = new GameObject("Teaser") { tag = "EditorOnly" };
            var dir = go.AddComponent<PlayableDirector>();
            dir.playOnAwake = false;
            dir.timeUpdateMode = DirectorUpdateMode.GameTime;
            dir.extrapolationMode = DirectorWrapMode.None;
            var receiver = go.AddComponent<SignalReceiver>();
            var ta = go.AddComponent<TeaserActions>();
            go.AddComponent<Animator>();   // on the root (always on while it plays): drives TeaserCam, which the Activation track switches
            var camGo = new GameObject("TeaserCam");
            camGo.transform.SetParent(go.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.depth = 50; cam.fieldOfView = 55f; cam.nearClipPlane = 0.2f; cam.farClipPlane = 6000f;
            var cd = camGo.AddComponent<UniversalAdditionalCameraData>();
            cd.renderPostProcessing = true;
            cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camGo.SetActive(false);

            // the camera's moves
            var shots = Shots();
            var clip = new AnimationClip { name = "Teaser_cam", frameRate = 60 };
            string[] props = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "localEulerAnglesRaw.x", "localEulerAnglesRaw.y", "localEulerAnglesRaw.z" };
            var curves = props.Select(_ => new AnimationCurve()).ToArray();
            var fovCurve = new AnimationCurve();
            foreach (var s in shots)
            {
                float y0 = 0f;
                for (int k = 0; k <= 8; k++)
                {
                    float u = k / 8f, e = Mathf.Lerp(u, Mathf.SmoothStep(0f, 1f, u), 0.6f);   // gently eased in and out
                    float t = k == 8 ? s.t1 - 0.002f : Mathf.Lerp(s.t0, s.t1, u);
                    Vector3 p = Vector3.Lerp(s.p0, s.p1, e), l = Vector3.Lerp(s.l0, s.l1, e);
                    var eul = Quaternion.LookRotation(l - p).eulerAngles;
                    float pitch = Mathf.DeltaAngle(0f, eul.x), yaw = eul.y;
                    if (k == 0) y0 = yaw; else yaw = y0 + Mathf.DeltaAngle(y0, yaw);
                    float[] v = { p.x, p.y, p.z, pitch, yaw, 0f };
                    for (int i = 0; i < 6; i++) curves[i].AddKey(new Keyframe(t, v[i]));
                    fovCurve.AddKey(new Keyframe(t, Mathf.Lerp(s.fov0, s.fov1, e)));
                }
            }
            void Bind(AnimationCurve c, System.Type type, string prop)
            {
                for (int i = 0; i < c.length; i++) { AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Linear); }
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("TeaserCam", type, prop), c);
            }
            for (int i = 0; i < 6; i++) Bind(curves[i], typeof(Transform), props[i]);
            Bind(fovCurve, typeof(Camera), "field of view");
            AssetDatabase.DeleteAsset(AnimPath);
            AssetDatabase.CreateAsset(clip, AnimPath);

            // the timeline
            AssetDatabase.DeleteAsset(TlPath);
            var tl = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(tl, TlPath);
            tl.editorSettings.frameRate = 30;
            tl.durationMode = TimelineAsset.DurationMode.FixedLength;
            tl.fixedDuration = Length;

            var act = tl.CreateTrack<ActivationTrack>(null, "Free camera on (else: the game camera)");
            foreach (var s in shots)   // one clip a shot, named: drag its ends to change when the free camera cuts in / out
            {
                var c = act.CreateDefaultClip();
                c.start = s.t0; c.duration = s.t1 - s.t0; c.displayName = s.name;
            }
            var anim = tl.CreateTrack<AnimationTrack>(null, "Free camera moves");
            var ac = anim.CreateClip(clip);
            ac.start = 0; ac.duration = Length; ac.displayName = "Teaser_cam (keys)";
            var sigTrack = tl.CreateTrack<SignalTrack>(null, "Game actions (Teaser > SignalReceiver)");
            foreach (var sg in Signals())
            {
                string sp = $"{Folder}/Signals/{sg.name}.signal";
                var asset = AssetDatabase.LoadAssetAtPath<SignalAsset>(sp);
                if (!asset) { asset = ScriptableObject.CreateInstance<SignalAsset>(); AssetDatabase.CreateAsset(asset, sp); }
                var em = sigTrack.CreateMarker<SignalEmitter>(sg.t);
                em.asset = asset; em.name = sg.name; em.retroactive = false; em.emitOnce = true;
                var ev = new UnityEvent();
                foreach (var c in sg.calls) AddCall(ev, ta, c);
                receiver.AddReaction(asset, ev);
            }
            var vo = AssetDatabase.LoadAssetAtPath<AudioClip>(VoAsset);
            if (vo)
            {
                var at = tl.CreateTrack<AudioTrack>(null, "Voice (naina_vo_hindi_v2)");
                var c = at.CreateClip(vo);
                c.start = VoAt;
            }
            dir.playableAsset = tl;
            dir.SetGenericBinding(act, camGo);
            dir.SetGenericBinding(anim, go.GetComponent<Animator>());
            dir.SetGenericBinding(sigTrack, receiver);
            EditorUtility.SetDirty(tl);
            AssetDatabase.SaveAssets();
            go.SetActive(false);
            EditorSceneManager.MarkSceneDirty(go.scene);
            EditorSceneManager.SaveScene(go.scene);
            Debug.Log($"[Nainital] teaser: built {TlPath}: {shots.Count} free shots, {Signals().Count} signals, voice {(vo ? "yes" : "MISSING")}");
            foreach (var s in shots) Debug.Log($"[Nainital] teaser shot {s.name} {s.t0:F1}-{s.t1:F1} cam {s.p0:F0} -> {s.p1:F0}");
        }

        // ---------------------------------------------------------------- play / record
        static PlayableDirector Director()
        {
            var d = Object.FindObjectsByType<PlayableDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(x => x.name == "Teaser");
            if (!d) throw new System.Exception("no Teaser object: call TeaserTimeline.Build first");
            return d;
        }

        [MenuItem("Nainital/Teaser/Play teaser timeline (in Play mode)")]
        public static void Play()
        {
            if (!Application.isPlaying) throw new System.Exception("Play first: Teaser.BeginMenu");
            var d = Director();
            d.gameObject.SetActive(true);
            d.time = 0;
            d.Play();
            d.stopped -= Done; d.stopped += Done;
            Debug.Log("[Nainital] teaser: playing " + d.duration.ToString("F1") + " s");
        }

        static void Done(PlayableDirector d) { if (d) d.gameObject.SetActive(false); }

        [MenuItem("Nainital/Teaser/Record teaser timeline (in Play mode)")]
        public static void Rec()
        {
            if (TeaserRecorder.Running) throw new System.Exception("busy: " + TeaserRecorder.Progress);
            if (!Application.isPlaying) throw new System.Exception("Play first: Teaser.BeginMenu");
            var dir = Path.Combine(Root, "Cinematics/teaser");
            Directory.CreateDirectory(dir);
            var r = new GameObject("TeaserRecorder").AddComponent<TeaserRecorder>();
            r.file = Path.Combine(dir, "NainaHorizons_timeline_silent.mp4");
            r.seconds = Length;
            r.menuCursor = false; r.hideHud = false;
            r.waitMenu = true;
            r.onStart = Play;
            r.ffmpeg = CinemaReel.FFmpeg();
            r.onDone = () =>
            {
                string vo = Path.Combine(Root, "docs/promo/naina_vo_hindi_v2.mp3");
                string outF = Path.Combine(dir, "NainaHorizons_timeline_9x16.mp4");
                var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(r.ffmpeg,
                    $"-y -loglevel error -i \"{r.file}\" -i \"{vo}\" -filter_complex \"[1:a]adelay={(int)(VoAt * 1000)}:all=1,apad,atrim=duration={Length},afade=t=out:st={Length - 0.6f}:d=0.6[a]\" -map 0:v -map \"[a]\" -c:v copy -c:a aac -b:a 192k -shortest -movflags +faststart \"{outF}\"")
                { UseShellExecute = false, CreateNoWindow = true });
                p.WaitForExit();
                Debug.Log($"[Nainital] teaser: {outF} (mux exit {p.ExitCode})");
            };
            Debug.Log("[Nainital] teaser: recording the timeline -> " + r.file);
        }
    }
}
