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
                || g.State == Game.Phase.Shop ? 0.45f : Player.I && Player.I.Fury.On ? 0.35f : g.State == Game.Phase.Lost ? 0.3f : 1,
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
