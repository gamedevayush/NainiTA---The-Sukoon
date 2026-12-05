using System.Collections.Generic;
using UnityEngine;

namespace Nainital
{
    /// <summary>The game's interface sounds (owner, 5 Dec 2026: "saare sfx... uttrakhandi theme"), from
    /// Resources/Audio/ui/&lt;name&gt; - made on ElevenLabs, see Tools/sfx_review. Its own 2D source on an object that
    /// lives across scenes, so it plays in the menus too; real time, so it plays while paused. A missing clip is silent.</summary>
    public static class UiSfx
    {
        static AudioSource src, ringSrc;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> last = new Dictionary<string, float>();
        static float ringStop = -1f;

        public static AudioClip Clip(string n)
        {
            if (!clips.TryGetValue(n, out var c)) { c = Resources.Load<AudioClip>("Audio/ui/" + n); clips[n] = c; }
            return c;
        }

        public static bool Has(string n) => Clip(n);

        static void Ensure()
        {
            if (src) return;
            var go = new GameObject("UiSfx");
            Object.DontDestroyOnLoad(go);
            src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
            ringSrc = go.AddComponent<AudioSource>();
            ringSrc.playOnAwake = false;
            ringSrc.loop = true;
            ringSrc.ignoreListenerPause = true;
            go.AddComponent<Runner>();
        }

        /// <summary>Plays a sound once. minGap: the same sound again sooner than this is skipped (sliders, hovers).</summary>
        public static bool Play(string n, float vol = 1f, float minGap = 0.04f)
        {
            var c = Clip(n);
            if (!c) return false;
            float now = Time.unscaledTime;
            if (last.TryGetValue(n, out var t) && now - t < minGap) return true;
            last[n] = now;
            Ensure();
            src.PlayOneShot(c, vol * GameSettings.Effects);
            return true;
        }

        /// <summary>The phone's ringtone for a while, then it fades out.</summary>
        public static bool Ring(float seconds)
        {
            var c = Clip("ringtone");
            if (!c) return false;
            Ensure();
            ringSrc.clip = c;
            ringSrc.volume = 0.8f * GameSettings.Effects;
            ringSrc.Play();
            ringStop = Time.unscaledTime + seconds;
            return true;
        }

        public static void StopRing() { if (ringSrc) ringSrc.Stop(); ringStop = -1f; }

        class Runner : MonoBehaviour
        {
            void Update()
            {
                if (ringStop < 0f || !ringSrc || !ringSrc.isPlaying) return;
                float left = ringStop - Time.unscaledTime;
                if (left <= 0f) StopRing();
                else if (left < 0.3f) ringSrc.volume = 0.8f * GameSettings.Effects * left / 0.3f;
            }
        }
    }
}
