using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Nainital.EditorTools
{
    /// <summary>
    /// Nainital > Test: mission se shuru (owner, 4 Dec 2026: "editor me or phone testing ... dono me custom mission set krne
    /// ka option aaye..mtlb uske aage se shuru hoga"). Out of Play: pick a story mission and Play starts straight in the game
    /// (no menu) from it - the missions before it passed, the player by its marker (StoryJump). His own save is taken first
    /// and comes back when Play ends (TestSave), so a test never moves his progress. In Play: the pick jumps at once.
    /// On a phone the same list is in the DEV panel (cheat DEV).
    /// </summary>
    public class MissionStartWindow : EditorWindow
    {
        const string PendingKey = "nt_story_jump";
        const string PhoneKey = "nt_story_jump_phone";
        List<(string id, string title)> list;
        string note;
        Vector2 scroll;

        [MenuItem("Nainital/Test: mission se shuru...", priority = 30)]
        static void Open() => GetWindow<MissionStartWindow>("Mission se shuru");

        void OnEnable() { list = null; }

        List<(string id, string title)> Catalogue()
        {
            if (EditorApplication.isPlaying && StoryMissions.Chain.Count > 0)
            {
                var l = new List<(string, string)>();
                foreach (var m in StoryMissions.Chain) l.Add((m.id, m.title));
                return l;
            }
            if (list != null) return list;
            list = new List<(string, string)>();
            note = null;
            try
            {
                // the same chain the game builds (Chapter0/1/2.Build), made here only to read the ids and titles
                var ms = new List<Mission>();
                StoryMissions.Build(ms);
                foreach (var m in ms) list.Add((m.id, m.title));
            }
            catch (System.Exception e) { note = "List Play mein aayegi (" + e.GetType().Name + ")"; }
            return list;
        }

        void OnGUI()
        {
            bool playing = EditorApplication.isPlaying;
            EditorGUILayout.HelpBox(playing
                ? "Play chal raha hai: mission chuno, abhi wahin se shuru hoga (is Play ke save mein)."
                : "Mission chuno: Play shuru hoga, seedha game mein, us mission se. Pehle ke missions done, player uske peele marker ke paas (E dabao). Tumhara apna save Play ke baad wapas aa jaata hai.",
                MessageType.Info);
            if (!playing)
            {
                bool phone = EditorPrefs.GetBool(PhoneKey, false);
                bool p2 = EditorGUILayout.ToggleLeft("Phone view (touch controls, 2316 x 1080)", phone);
                if (p2 != phone) EditorPrefs.SetBool(PhoneKey, p2);
            }
            if (note != null) EditorGUILayout.HelpBox(note, MessageType.Warning);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            string chapter = null;
            var left = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft };
            foreach (var (id, title) in Catalogue())
            {
                string ch = StoryJump.Chapter(id);
                if (ch != chapter) { chapter = ch; GUILayout.Space(6); GUILayout.Label("Chapter " + ch, EditorStyles.boldLabel); }
                string mark = playing && GameState.IsDone(id) ? "   (done)" : "";
                if (GUILayout.Button(StoryJump.Label(id) + "   " + title + mark, left, GUILayout.Height(24))) Go(id);
            }
            EditorGUILayout.EndScrollView();
        }

        void Go(string id)
        {
            if (EditorApplication.isPlaying)
            {
                string why = StoryJump.To(id);
                ShowNotification(new GUIContent(why ?? ("Shuru: " + StoryJump.Label(id))));
                return;
            }
            SessionState.SetString(PendingKey, id);
            if (EditorPrefs.GetBool(PhoneKey, false)) PlayTest.BeginPhone(); else PlayTest.Begin();
        }

        // after the domain reload into Play: hand the pick to the game (it jumps once the game is running)
        [InitializeOnLoadMethod]
        static void Hook()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess()) return;
            EditorApplication.playModeStateChanged -= OnPlay;
            EditorApplication.playModeStateChanged += OnPlay;
        }

        static void OnPlay(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode) return;
            string id = SessionState.GetString(PendingKey, "");
            if (id.Length == 0) return;
            SessionState.EraseString(PendingKey);
            StoryJump.Request(id);
        }
    }
}
