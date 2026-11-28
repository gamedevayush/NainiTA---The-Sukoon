using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// Moves a story person's mouth with the voice they are speaking (owner, 29 Nov 2026: lipsync with the Blender mouths).
    /// The mouth and its shapes Jaw_Open / Mouth_O / Mouth_Wide / Mouth_Press are in the character's FBX
    /// (Tools/characters/add_mouth_shapes.py). Nothing is baked: while the AudioSource plays the line's clip, each frame
    /// reads what it outputs - loudness opens the jaw, bright sound (ee, i, s) widens the lips, dark sound (oo, o) rounds
    /// them, a pause inside the line presses them shut a little. When the clip stops the mouth eases shut.
    /// Use: MouthTalk.Speak(person, source, clip) right after source.Play() (StoryDirector.LineBegin, Cutscene.Say).
    /// </summary>
    public class MouthTalk : MonoBehaviour
    {
        SkinnedMeshRenderer body;
        int jaw = -1, round = -1, wide = -1, press = -1;
        AudioSource src;
        AudioClip clip;
        float env, open, oo, ee, mm, floor = 0.012f, peak = 0.08f;
        readonly float[] samples = new float[256];
        readonly float[] spectrum = new float[512];

        /// <summary>The person's MouthTalk (added once), or null if their model has no mouth shapes.</summary>
        public static MouthTalk For(GameObject person)
        {
            if (!person) return null;
            var m = person.GetComponentInChildren<MouthTalk>(true);
            if (m) return m.body ? m : null;
            SkinnedMeshRenderer found = null;
            foreach (var smr in person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.sharedMesh && smr.sharedMesh.GetBlendShapeIndex("Jaw_Open") >= 0) { found = smr; break; }
            if (!found) return null;
            m = person.AddComponent<MouthTalk>();
            m.body = found;
            var mesh = found.sharedMesh;
            m.jaw = mesh.GetBlendShapeIndex("Jaw_Open");
            m.round = mesh.GetBlendShapeIndex("Mouth_O");
            m.wide = mesh.GetBlendShapeIndex("Mouth_Wide");
            m.press = mesh.GetBlendShapeIndex("Mouth_Press");
            return m;
        }

        /// <summary>Follow `source` while it plays `voice`. A person without a mouth is skipped quietly.</summary>
        public static void Speak(GameObject person, AudioSource source, AudioClip voice)
        {
            var m = For(person);
            if (!m || !source || !voice) return;
            m.src = source; m.clip = voice;
            m.floor = 0.012f; m.peak = 0.08f;    // the level adapts to each line from here
        }

        float lastLevel, lastBright, held, heldLevel, quiet;
        /// <summary>Speaking right now (StoryCinema focuses on them).</summary>
        public bool Talking => src && clip && src.clip == clip && src.isPlaying;
        /// <summary>For tests: the source, its clip, whether it plays, the last level and brightness.</summary>
        public string State => $"src {(src ? src.name : "-")} clip {(clip ? clip.name : "-")} playing {(src && src.isPlaying)} same {(src && src.clip == clip)} level {lastLevel:F4} floor {floor:F4} peak {peak:F4} bright {lastBright:F2} open {open:F2}";

        void LateUpdate()
        {
            if (!body) return;
            float dt = Time.unscaledDeltaTime;   // story scenes run with the game paused (timeScale 0)
            bool talking = src && clip && src.clip == clip && src.isPlaying;
            float level = 0f, bright = 0.5f;
            if (talking)
            {
                src.GetOutputData(samples, 0);
                float sum = 0f;
                for (int i = 0; i < samples.Length; i++) sum += samples[i] * samples[i];
                float vol = Mathf.Max(0.05f, src.volume);
                level = Mathf.Sqrt(sum / samples.Length) / vol;
                // some frames get an empty buffer (exactly 0) mid-word: keep the last level for a moment, not a slammed shut mouth
                if (sum == 0f && held < 0.15f) { held += dt; level = heldLevel; }
                else { held = 0f; heldLevel = level; }
                // the line's own range: the loudest it has been (slowly forgotten) and its quiet floor
                peak = Mathf.Max(level, peak - dt * 0.02f);
                floor = Mathf.Lerp(floor, Mathf.Min(floor, level + 0.002f), dt * 2f);
                src.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);
                // bins of ~47 Hz at 48 kHz: low = 250-1000 Hz (o, u), high = 1800-4000 Hz (e, i, s)
                float hz = AudioSettings.outputSampleRate / 2f / spectrum.Length;
                float lo = 0f, hi = 0f;
                for (int i = Mathf.FloorToInt(250 / hz); i < Mathf.CeilToInt(1000 / hz); i++) lo += spectrum[i];
                for (int i = Mathf.FloorToInt(1800 / hz); i < Mathf.Min(spectrum.Length, Mathf.CeilToInt(4000 / hz)); i++) hi += spectrum[i];
                bright = hi / Mathf.Max(1e-6f, lo + hi * 2.5f) * 2.5f;
            }
            else if (src && clip && src.clip != clip) { src = null; clip = null; }
            lastLevel = level; lastBright = bright;

            // loudness -> how open, with a fast attack and a slower release (syllables stay readable)
            float target = talking ? Mathf.Clamp01((level - floor) / Mathf.Max(0.01f, (peak - floor) * 0.8f)) : 0f;
            env = Mathf.MoveTowards(env, target, dt * (target > env ? 14f : 8f));
            open = Mathf.Lerp(open, env, 1f - Mathf.Exp(-dt * 30f));
            float b = Mathf.Clamp01((bright - 0.35f) / 0.4f);
            ee = Mathf.Lerp(ee, talking ? b * open : 0f, 1f - Mathf.Exp(-dt * 12f));
            oo = Mathf.Lerp(oo, talking ? (1f - b) * open : 0f, 1f - Mathf.Exp(-dt * 12f));
            // a short pause inside a line: the lips meet (m, b, p)
            quiet = talking && target < 0.06f ? quiet + dt : 0f;
            mm = Mathf.Lerp(mm, quiet > 0.1f ? 1f : 0f, 1f - Mathf.Exp(-dt * 18f));

            Set(jaw, open * 62f);
            Set(round, oo * 55f);
            Set(wide, ee * 60f);
            Set(press, mm * 45f);
        }

        void Set(int i, float w) { if (i >= 0) body.SetBlendShapeWeight(i, w); }
    }
}
