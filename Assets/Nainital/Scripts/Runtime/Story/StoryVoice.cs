using System.Collections;
using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// A line of a scene file spoken without a scene (owner, 29 Nov 2026): the talk on Uncle's bike and the calls after
    /// missions. The voice plays flat (a phone, or someone right beside him), the subtitle shows with the speaker's name
    /// and colour from the file's actors (the player: its playerKey), a mouth moves when one is given. Waits till the line
    /// is over; Stop cuts the line now.
    /// </summary>
    public class StoryVoice : MonoBehaviour
    {
        static StoryVoice inst;
        AudioSource src;
        int token;

        static StoryVoice Get()
        {
            if (inst) return inst;
            var go = new GameObject("Story voice");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<StoryVoice>();
            inst.src = go.AddComponent<AudioSource>();
            inst.src.playOnAwake = false;
            inst.src.spatialBlend = 0f;
            return inst;
        }

        /// <summary>True while a line is being spoken.</summary>
        public static bool Speaking { get; private set; }

        /// <summary>Speak the say step `line` of Resources/Story/&lt;scene&gt;; `prefix` goes before the name (a call: "Call - ").
        /// `mouth`: the person whose mouth moves (null: none).</summary>
        public static IEnumerator Say(string scene, string line, GameObject mouth = null, string prefix = null)
        {
            var s = StoryTalk.Line(scene, line);
            if (s == null) { Debug.LogWarning($"[Nainital] story voice: no line '{line}' in {scene}"); yield break; }
            var v = Get();
            int my = ++v.token;
            var clip = string.IsNullOrEmpty(s.voice) ? null : Resources.Load<AudioClip>(s.voice);
            float dur = clip ? clip.length + 0.35f : Mathf.Clamp(0.06f * (s.en ?? "").Length, 1.6f, 5f);
            Name(scene, s.who, out string name, out Color col);
            if (!string.IsNullOrEmpty(prefix)) name = prefix + name;
            string text = string.IsNullOrEmpty(s.key) ? Loc.T(s.en ?? "") : Loc.L(s.key, string.IsNullOrEmpty(s.en) ? s.key : s.en);
            if (clip)
            {
                v.src.Stop();
                v.src.clip = clip;
                v.src.volume = GameSettings.Master;
                v.src.Play();
                if (mouth) MouthTalk.Speak(mouth, v.src, clip);
            }
            var ui = StoryUI.Ensure();
            Speaking = true;
            for (float t = 0f; t < dur && my == v.token; t += Time.deltaTime)
            {
                if (!Cutscene.Playing && !StoryDirector.Current) ui.LineShow(name, text, col, Mathf.Clamp01(t / Mathf.Max(0.3f, dur * 0.5f)));
                yield return null;
            }
            if (my == v.token)
            {
                Speaking = false;
                if (!Cutscene.Playing && !StoryDirector.Current) ui.HideTalk();
            }
        }

        /// <summary>Cut the line being spoken (the ride skipped, the call over).</summary>
        public static void Stop()
        {
            if (!inst) return;
            inst.token++;
            inst.src.Stop();
            Speaking = false;
            if (!Cutscene.Playing && !StoryDirector.Current) StoryUI.Ensure().HideTalk();
        }

        /// <summary>Plays a short sound flat (the call's ring).</summary>
        public static void Play(AudioClip c, float volume)
        {
            if (!c) return;
            Get().src.PlayOneShot(c, volume * GameSettings.Master);
        }

        static void Name(string scene, string who, out string name, out Color col)
        {
            name = ""; col = new Color(1f, 0.85f, 0.45f);
            var sc = Cutscene.Load(scene);
            if (sc == null) return;
            if (who == "player") { name = Loc.L(sc.playerKey, sc.playerEn ?? sc.playerKey); col = new Color(0.45f, 0.85f, 0.85f); return; }
            foreach (var a in sc.actors)
                if (a.name == who)
                {
                    name = Loc.L(a.nameKey ?? a.name, a.nameEn ?? a.nameKey ?? a.name);
                    if (!string.IsNullOrEmpty(a.color) && ColorUtility.TryParseHtmlString(a.color, out var c)) col = c;
                    return;
                }
        }
    }
}
