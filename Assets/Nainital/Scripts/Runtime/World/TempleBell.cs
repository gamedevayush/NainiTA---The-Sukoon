using UnityEngine;

namespace Nainital
{
    /// <summary>
    /// A brass temple bell the player can ring (owner, 3 Dec 2026 night: "mandir me ghanta bjaane ka"): the three at the
    /// Naina Devi bell gate (LandmarkBuilder.NainaDevi.cs: NainaBells, built as their own objects by NainaBellObjects).
    /// This object is the hang point on the bar, its local x along the bar. Ringing strikes the bell at once and pushes
    /// it away from the player; it then swings on the bar as a damped pendulum and the clapper strikes again at each big
    /// swing, softer each time, from the temple's bell clip (Resources/Audio/temple_bell, else AudioSynth.Bell).
    /// </summary>
    public class TempleBell : Interactable
    {
        public bool big = true;
        /// <summary>From the hang point down to where the player's reach is measured (about chest height over the floor).</summary>
        public float reachDrop = 1.9f;
        /// <summary>The pendulum's length (m): a longer one swings slower.</summary>
        public float length = 0.7f;

        /// <summary>Raised on every ring by the player (for missions: "ghanta bajao").</summary>
        public static event System.Action<TempleBell> Rung;

        float angle, vel;   // radians, radians a second
        /// <summary>The swing now, degrees (for tests: PlayTest.BellReport).</summary>
        public float SwingDegrees => angle * Mathf.Rad2Deg;
        int lastSide;
        float nextRing;
        Quaternion rest;
        static AudioClip synth;

        public override string Prompt => Loc.T(big ? "Ghanta bajao" : "Ghanti bajao");
        public override Vector3 Point => transform.position + Vector3.down * reachDrop;
        public override bool CanInteract(PlayerController p) => Time.time >= nextRing;

        void Awake() => rest = transform.localRotation;

        public override void Interact(PlayerController p)
        {
            nextRing = Time.time + 0.4f;
            // a positive angle swings the mouth towards -forward: push it away from the player
            Vector3 away = transform.position - p.transform.position;
            float sign = Vector3.Dot(away, transform.forward) >= 0f ? -1f : 1f;
            vel = Mathf.Clamp(vel + sign * (big ? 0.9f : 1.4f), -2.4f, 2.4f);
            lastSide = vel > 0f ? 1 : -1;
            Strike(1f);
            Rung?.Invoke(this);
        }

        void Update()
        {
            if (Mathf.Abs(angle) < 0.001f && Mathf.Abs(vel) < 0.001f)
            {
                if (angle != 0f || vel != 0f) { angle = 0f; vel = 0f; transform.localRotation = rest; }
                return;
            }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            vel -= 9.81f / length * Mathf.Sin(angle) * dt;
            vel *= Mathf.Exp(-(big ? 0.55f : 0.8f) * dt);   // the rope and the air: a few swings, then still
            angle += vel * dt;
            transform.localRotation = rest * Quaternion.AngleAxis(angle * Mathf.Rad2Deg, Vector3.right);
            // the clapper meets the shell at the end of each big swing
            int side = vel > 0f ? 1 : -1;
            if (side != lastSide)
            {
                lastSide = side;
                float a = Mathf.Abs(angle);
                if (a > 0.07f) Strike(Mathf.Clamp01(a / 0.4f));
            }
        }

        void Strike(float loud)
        {
            var am = AudioManager.Instance;
            if (!am) return;
            var clip = am.Clip("temple_bell");
            if (!clip) clip = synth ? synth : (synth = AudioSynth.Bell());
            float pitch = big ? Random.Range(0.9f, 0.95f) : Random.Range(1.22f, 1.32f);
            am.PlayAt(clip, transform.position + Vector3.down * 0.4f, (big ? 1f : 0.75f) * Mathf.Lerp(0.3f, 1f, loud), pitch, 140f);
        }
    }
}
