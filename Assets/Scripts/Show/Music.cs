using UnityEngine;

namespace Street
{
    /// One cheerful track for the title, one per wave. Crossfades between them, M switches it off.
    public class Music : MonoBehaviour
    {
        [System.Serializable] public class Track
        {
            public AudioClip clip;
            public string title, author;
            public float gain = 1;
            public bool seamless;
            /// Tempo and the moment of the first beat, measured by the build.
            public float bpm, first;
        }

        public static Music I { get; private set; }
        public Track title, boss;
        public Track[] waves;
        public float volume = 0.42f;
        /// Kept between runs.
        public static bool Off;
        const float Fade = 1.2f;
        /// "-mute" on the command line starts without any sound; the first M brings it back.
        static bool Silent;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Quiet()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mute") < 0) return;
            Silent = true;
            AudioListener.volume = 0;
        }

        AudioSource[] src;
        int cur;
        Track now;
        float changed = -99;
        public Track Now => now;
        public float Changed => changed;

        // ---- the beat, for whoever fights to it
        float beat;
        /// Beats so far; only ever grows.
        public int Beats { get; private set; }
        /// 0..1 inside the beat.
        public float Phase => Mathf.Clamp01(beat - Beats);
        public float Bpm => now != null && now.bpm > 0 ? now.bpm : 120;
        public bool OnBeat => Mathf.Abs(Mathf.Repeat(beat + 0.5f, 1) - 0.5f) * 60 / Bpm < 0.10f;

        /// Runs by itself and is pulled towards what the source really plays.
        void Tick()
        {
            bool test = Time.captureDeltaTime > 0;
            beat += (test ? Time.deltaTime : Time.unscaledDeltaTime) * Bpm / 60;
            if (!test && now != null && now.bpm > 0 && src[cur].isPlaying)
            {
                float off = Mathf.Repeat((src[cur].time - now.first) * Bpm / 60 - beat + 0.5f, 1) - 0.5f;
                beat += Mathf.Abs(off) > 0.2f ? off : off * Mathf.Clamp01(Time.unscaledDeltaTime * 5);
            }
            Beats = Mathf.Max(Beats, Mathf.FloorToInt(beat));
        }

        void Awake()
        {
            I = this;
            src = new AudioSource[2];
            for (int i = 0; i < 2; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0;
                s.priority = 0;
                s.volume = 0;
                s.ignoreListenerPause = true;
                src[i] = s;
            }
        }

        void Play(Track t)
        {
            if (t == null || !t.clip) return;
            if (now != t) changed = Time.unscaledTime;
            now = t;
            cur = 1 - cur;
            src[cur].clip = t.clip;
            src[cur].loop = t.seamless;
            src[cur].time = 0;
            src[cur].Play();
        }

        void Update()
        {
            if (Controls.Mute)
            {
                if (Silent)
                {
                    Silent = false;
                    AudioListener.volume = 1;
                    Hud.I?.Toast("SOUND ON");
                }
                else
                {
                    Off = !Off;
                    Hud.I?.Toast(Off ? "MUSIC OFF" : "MUSIC ON");
                }
            }
            Tick();
            var g = Game.I;
            if (!g) return;
            var want = g.State == Game.Phase.Title || g.State == Game.Phase.Won
                || g.Wave == 0 ? title : g.Boss && g.Boss.Awake_ && boss != null && boss.clip ? boss : waves[(g.Wave - 1) % waves.Length];
            if (want != now)
                Play(want);
            else if (!now.seamless && src[cur].isPlaying && src[cur].time > now.clip.length - Fade - 0.1f)
                Play(now);   // no clean loop point: fade into itself
            else if (!src[cur].isPlaying && now.clip.loadState == AudioDataLoadState.Loaded && Application.isFocused) src[cur].Play();
            float quiet = g.State == Game.Phase.Paused || g.State == Game.Phase.Bag
                || g.State == Game.Phase.Shop ? 0.45f : Stunt.Now ? 0.35f : g.State == Game.Phase.Lost ? 0.3f : 1,
                dt = Time.unscaledDeltaTime / Fade;
            for (int i = 0; i < 2; i++)
            {
                float to = i == cur && !Off ? volume * now.gain * quiet : 0;
                src[i].volume = Mathf.MoveTowards(src[i].volume, to, dt * Mathf.Max(0.1f, volume));
                if (i != cur && src[i].volume <= 0 && src[i].isPlaying) src[i].Stop();
            }
        }
    }
}
