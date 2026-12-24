using System;
using UnityEngine;

namespace Street
{
    /// Every effect is synthesised at start-up; only the music comes from files.
    public static class Sfx
    {
        const int Rate = 44100;
        static System.Random rng = new System.Random(5);
        public static AudioClip Voice, Shot, Pump, Insert, Splat, Groan, Step, Bell, Chime, Hurt, Kill, Sea, Rumble, Pistol, Rifle,
            MagOut, Swing, Slice, Gush, Unsheathe, Clang, Jump, Land, Pick, Fit, Dash, Slow, Click, Boom, Crackle, Spit, Roar, Coin,
            Can, Taiko, Ting, Meow, Saw, Whistle, Horn, Bark;
        /// For whoever writes down what was played, and where from.
        public static event Action<AudioClip, Vector3, float, float> Heard;
        static AudioSource[] pool;
        static int next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Init()
        {
            float N() => (float)rng.NextDouble() * 2 - 1;
            float lp = 0, lp2 = 0;
            float Low(float x, float k)
            {
                lp += (x - lp) * k;
                return lp;
            }
            float Low2(float x, float k)
            {
                lp2 += (x - lp2) * k;
                return lp2;
            }
            float Sin(float f, float t) => Mathf.Sin(2 * Mathf.PI * f * t);
            float Exp(float t, float k) => Mathf.Exp(-t * k);

            Shot = Make("Shot", 1.1f, t =>
            {
                float n = N();
                return Mathf.Clamp(n * Exp(t, 38) * 0.9f + Low(n, 0.16f) * Exp(t, 9) * 2.2f + Sin(62 - 24 * t, t) * Exp(t, 11) * 0.9f
                    + Low2(n, 0.03f) * Exp(t, 3.4f) * 1.6f, -1, 1);
            });
            Pump = Make("Pump", 0.34f, t =>
            {
                float a = Exp(t, 60) + (t > 0.17f ? Exp(t - 0.17f, 55) * 1.2f : 0);
                return N() * a * 0.5f + (Sin(1900, t) + Sin(2730, t)) * a * 0.13f;
            });
            Insert = Make("Insert", 0.16f, t => N() * Exp(t, 70) * 0.4f + Sin(1250, t) * Exp(t, 55) * 0.3f
                + Sin(420, t) * Exp(t, 40) * 0.3f);
            Splat = Make("Splat", 0.3f, t => Low(N(), 0.12f + 0.1f * Sin(23, t)) * Exp(t, 14) * 2.6f
                + Sin(110 - 160 * t, t) * Exp(t, 20) * 0.5f);
            Groan = Make("Groan", 1.3f, t =>
            {
                float f = 78 + 14 * Sin(2.1f, t) + 5 * Sin(19, t), ph = Mathf.Repeat(t * f, 1) * 2 - 1,
                    env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.3f));
                return (Low(ph, 0.09f) * 1.3f + Low2(N(), 0.05f) * 0.9f) * env * (0.75f + 0.25f * Sin(27, t));
            });
            Step = Make("Step", 0.12f, t => Low(N(), 0.2f) * Exp(t, 45) * 1.2f);
            Bell = Make("Bell", 0.9f, t =>
            {
                float u = Mathf.Repeat(t, 0.45f);
                return (Sin(740, u) * 0.5f + Sin(1110, u) * 0.3f + Sin(1870, u) * 0.12f) * Exp(u, 7) * 0.7f;
            });
            Chime = Make("Chime", 1.1f, t =>
            {
                float s = 0;
                float[] f = { 784, 988, 1175, 1568 };
                for (int i = 0; i < 4; i++)
                {
                    float u = t - i * 0.09f;
                    if (u > 0) s += Sin(f[i], u) * Exp(u, 5) * 0.22f;
                }
                return s;
            });
            Hurt = Make("Hurt", 0.35f, t => Low(N(), 0.1f) * Exp(t, 12) * 1.6f + Sin(170 - 140 * t, t) * Exp(t, 13) * 0.6f);
            Kill = Make("Kill", 0.14f, t => Sin(1320, t) * Exp(t, 36) * 0.5f);
            Sea = Make("Sea", 12, t =>
            {
                float wave = 0.45f + 0.35f * Sin(1 / 6f, t) + 0.2f * Sin(1 / 4f, t), s = Low(N(), 0.035f) * wave * 1.5f;
                float c = Mathf.Repeat(t, 3);
                if (c < 0.5f && t < 11)
                {
                    float u = Mathf.Repeat(c, 0.125f);
                    s += Sin(3300 + 900 * Sin(16, c), u) * Exp(u, 30) * 0.05f;
                }
                return s;
            });
            Rumble = Make("Rumble", 1.2f, t =>
            {
                float u = Mathf.Repeat(t, 0.6f);
                return Low(N(), 0.02f) * 2.2f + Low2(N(), 0.2f) * (Exp(u, 30) + (u > 0.12f ? Exp(u - 0.12f, 30) : 0)) * 0.6f;
            });
            Pistol = Make("Pistol", 0.55f, t =>
            {
                float n = N();
                return Mathf.Clamp(n * Exp(t, 60) * 1.0f + Low(n, 0.24f) * Exp(t, 17) * 1.7f + Sin(150 - 170 * t, t) * Exp(t, 24) * 0.8f
                    + Low2(n, 0.05f) * Exp(t, 7) * 0.8f, -1, 1);
            });
            Rifle = Make("Rifle", 0.42f, t =>
            {
                float n = N();
                return Mathf.Clamp(n * Exp(t, 75) * 1.1f + Low(n, 0.32f) * Exp(t, 26) * 1.4f + Sin(118 - 120 * t, t) * Exp(t, 30) * 0.8f
                    + Low2(n, 0.06f) * Exp(t, 9) * 0.7f, -1, 1);
            });
            MagOut = Make("MagOut", 0.2f, t => N() * Exp(t, 80) * 0.35f + Sin(900 - 1600 * t, t) * Exp(t, 45) * 0.25f
                + (t > 0.09f ? N() * Exp(t - 0.09f, 90) * 0.3f : 0));
            Swing = Make("Swing", 0.32f, t =>
            {
                float e = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.3f));
                e *= e;
                float n = N();
                return (Low(n, 0.10f + 0.30f * e) - Low2(n, 0.05f)) * e * 1.5f;
            });
            Slice = Make("Slice", 0.42f, t =>
            {
                float n = N();
                return (n - Low(n, 0.35f)) * Exp(t, 26) * 0.7f + (Sin(2900 + 500 * t, t) + Sin(4310, t) * 0.6f) * Exp(t, 13) * 0.10f
                    + Low2(N(), 0.12f) * Exp(t - 0.05f, 13) * (t > 0.05f ? 1.9f : 0);
            });
            Gush = Make("Gush", 0.9f, t => Low(N(), 0.08f + 0.05f * Sin(17, t)) * Exp(t, 4.2f) * (0.65f + 0.35f * Sin(13, t)) * 2.4f
                + Low2(N(), 0.4f) * Exp(t, 9) * 0.25f);
            Unsheathe = Make("Unsheathe", 0.42f, t =>
            {
                float n = N();
                return (n - Low(n, 0.5f)) * Mathf.Clamp01(t * 9) * Exp(t, 8) * 0.30f
                    + (Sin(3400 + 1500 * t, t) * 0.6f + Sin(5120 + 900 * t, t) * 0.4f) * Exp(Mathf.Max(0, t - 0.12f),
                    12) * Mathf.Clamp01((t - 0.08f) * 12) * 0.12f;
            });
            Clang = Make("Clang", 0.6f, t => (Sin(2210, t) + Sin(3370, t) * 0.8f + Sin(4890, t) * 0.5f + Sin(1240, t) * 0.5f) * Exp(t,
                9) * 0.2f + N() * Exp(t, 70) * 0.5f);
            Jump = Make("Jump", 0.2f, t => Low(N(), 0.15f) * Exp(t, 20) * 0.9f * Mathf.Clamp01(t * 40));
            Land = Make("Land", 0.2f, t => Low(N(), 0.14f) * Exp(t, 26) * 1.9f + Sin(95 - 120 * t, t) * Exp(t, 26) * 0.5f);
            Pick = Make("Pick", 0.5f, t =>
            {
                float s = 0;
                float[] f = { 1047, 1319, 1568, 2093 };
                for (int i = 0; i < 4; i++)
                {
                    float u = t - i * 0.055f;
                    if (u > 0) s += (Sin(f[i], u) + 0.3f * Sin(f[i] * 2, u)) * Exp(u, 11) * 0.2f;
                }
                return s;
            });
            Fit = Make("Fit", 0.6f, t =>
            {
                float u = t - 0.16f;
                return N() * Exp(t, 80) * 0.4f + (u > 0 ? N() * Exp(u, 60) * 0.6f
                    + (Sin(1568, u) + Sin(2093, u) + Sin(2637, u)) * Exp(u, 8) * 0.15f : 0);
            });
            Dash = Make("Dash", 0.36f, t =>
            {
                float e = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.34f)), n = N();
                return (Low(n, 0.18f + 0.45f * e) - Low2(n, 0.07f)) * e * 1.7f + Sin(380 + 1100 * t, t) * e * 0.10f;
            });
            Slow = Make("Slow", 1.3f, t => (Sin(70 + 330 * Exp(t, 2.6f), t) * 0.35f + Sin(35 + 165 * Exp(t, 2.6f), t) * 0.35f) * Exp(t,
                2.2f) + Low(N(), 0.05f) * Mathf.Clamp01(1 - t / 1.2f) * 0.7f);
            Click = Make("Click", 1.2f, t =>
            {
                float u = t - 0.06f;
                return N() * Exp(t, 160) * 0.7f + (u > 0 ? N() * Exp(u, 120) * 0.5f
                    + (Sin(3136, u) + 0.7f * Sin(4699, u) + 0.4f * Sin(6272, u)) * Exp(u, 4.5f) * 0.16f : 0);
            });
            Boom = Make("Boom", 1.7f, t =>
            {
                float n = N();
                return Mathf.Clamp(n * Exp(t, 30) * 0.8f + Low(n, 0.10f) * Exp(t, 6) * 2.6f + Sin(58 - 16 * t, t) * Exp(t, 5) * 0.9f
                    + Low2(n, 0.02f) * Exp(t, 2) * 2.8f, -1, 1);
            });
            Crackle = Make("Crackle", 1.4f, t => rng.NextDouble() < 0.006 * Exp(t, 1.6f) ? N() * 0.9f
                : (N() - Low(N(), 0.4f)) * Exp(t, 5) * 0.12f);
            Spit = Make("Spit", 0.7f, t => (Sin(210 + 130 * Sin(11, t), t) * 0.35f
                + Low(N(), 0.16f + 0.1f * Sin(19, t)) * 1.5f) * Mathf.Clamp01(t * 14) * Exp(t, 4.5f));
            Roar = Make("Roar", 2.0f, t =>
            {
                float f = 46 + 16 * Sin(1.1f, t) + 6 * Sin(23, t), ph = Mathf.Repeat(t * f, 1) * 2 - 1,
                    env = Mathf.Clamp01(t * 6) * Mathf.Clamp01((2.0f - t) * 1.6f);
                return Mathf.Clamp((Low(ph, 0.14f) * 1.9f + Low2(N(), 0.09f) * 1.6f) * env * (0.7f + 0.3f * Sin(31, t)), -1, 1);
            });
            Coin = Make("Coin", 0.55f, t => t < 0.07f ? (Sin(988, t) + 0.3f * Sin(1976, t)) * 0.3f
                : (Sin(1319, t) + 0.3f * Sin(2638, t)) * Exp(t - 0.07f, 7) * 0.3f);
            Can = Make("Can", 0.9f, t =>
            {
                float n = N();
                return n * Exp(t, 90) * 0.7f + (t > 0.05f ? (n - Low(n, 0.6f)) * Exp(t - 0.05f, 6) * 0.55f : 0);
            });
            Taiko = Make("Taiko", 1.0f, t => Mathf.Clamp(Sin(104 - 34 * t, t) * Exp(t, 5) * 0.95f + Sin(171, t) * Exp(t, 11) * 0.3f
                + Low(N(), 0.12f) * Exp(t, 32) * 1.6f, -1, 1));
            Ting = Make("Ting", 1.3f, t => (Sin(2637, t) + 0.7f * Sin(3951, t) + 0.5f * Sin(5274, t) + 0.3f * Sin(7040, t)) * Exp(t,
                3.4f) * (0.75f + 0.25f * Sin(9, t)) * 0.17f);
            Meow = Make("Meow", 0.55f, t =>
            {
                float u = t / 0.55f, f = 620 + 420 * Mathf.Sin(Mathf.PI * Mathf.Min(1, u * 1.25f)) - 160 * u,
                    ph = Mathf.Repeat(t * f, 1) * 2 - 1;
                return (Sin(f, t) * 0.35f + Low(ph, 0.25f) * 0.35f) * Mathf.Sin(Mathf.PI * u);
            });
            Bark = Make("Bark", 0.26f, t =>
            {
                float u = t / 0.26f, f = 430 + 330 * Mathf.Sin(Mathf.PI * Mathf.Min(1, u * 1.6f)) - 170 * u,
                    ph = Mathf.Repeat(t * f, 1) * 2 - 1;
                return (Low(ph, 0.45f) * 0.8f + Low2(N(), 0.3f) * 0.5f) * Mathf.Clamp01(t * 90) * Mathf.Pow(1 - u, 1.4f);
            });
            Saw = Make("Saw", 0.16f, t =>
            {
                float ph = Mathf.Repeat(t * 142, 1) * 2 - 1, q = Mathf.Repeat(t * 71, 1) * 2 - 1;
                return (Low(ph, 0.4f) * 0.5f + q * 0.25f + N() * 0.25f) * Mathf.Sin(Mathf.PI * t / 0.16f) * 0.8f;
            });
            Whistle = Make("Whistle", 0.7f, t => (Sin(2350 + 120 * Mathf.Sign(Sin(24, t)), t) * 0.3f
                + N() * 0.05f) * Mathf.Clamp01(t * 30) * Mathf.Clamp01((0.7f - t) * 9));
            Horn = Make("Horn", 1.5f, t => (Sin(311, t) + Sin(370, t) + 0.5f * Sin(622, t)
                + 0.4f * Sin(740, t)) * 0.18f * Mathf.Clamp01(t * 16) * Mathf.Clamp01((1.5f - t) * 4));
            // A sung "ah": a buzz through three formants, with vibrato.
            Voice = Make("Voice", 0.62f, t =>
            {
                float f0 = 262 * (1 + 0.012f * Mathf.Sin(t * 36) * Mathf.Clamp01(t * 5)), s = 0;
                for (int h = 1; h <= 14; h++)
                {
                    float f = f0 * h, a = Mathf.Exp(-Mathf.Pow((f - 760) / 170, 2)) + 0.55f * Mathf.Exp(-Mathf.Pow((f - 1220) / 200, 2))
                        + 0.25f * Mathf.Exp(-Mathf.Pow((f - 2650) / 350, 2)) + 0.10f;
                    s += a / Mathf.Sqrt(h) * Mathf.Sin(2 * Mathf.PI * 262 * h * t + h * 0.333f * Mathf.Sin(t * 36) * Mathf.Clamp01(t * 5));
                }
                return s * 0.26f * Mathf.Clamp01(t * 28) * Mathf.Clamp01((0.62f - t) * 7);
            });
            pool = null;
        }

        static AudioClip Make(string name, float len, Func<float, float> f)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)Rate), -1, 1);
            for (int i = 0; i < 200 && i < n; i++) d[n - 1 - i] *= i / 200f;
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        public static void Play(AudioClip c, Vector3 at, float vol, float pitch)
        {
            if (pool == null || !pool[0])
            {
                pool = new AudioSource[28];
                var root = new GameObject("Audio");
                for (int i = 0; i < pool.Length; i++)
                {
                    var s = new GameObject("Voice").AddComponent<AudioSource>();
                    s.transform.SetParent(root.transform);
                    s.spatialBlend = 0.85f;
                    s.minDistance = 3;
                    s.maxDistance = 55;
                    s.dopplerLevel = 0;
                    s.playOnAwake = false;
                    pool[i] = s;
                }
            }
            var v = pool[next];
            next = (next + 1) % pool.Length;
            v.transform.position = at;
            v.clip = c;
            v.volume = vol;
            v.pitch = pitch;
            v.Play();
            Heard?.Invoke(c, at, vol, pitch);
        }

        public static AudioSource Loop(GameObject g, AudioClip c, float vol, float range)
        {
            var s = g.AddComponent<AudioSource>();
            s.clip = c;
            s.loop = true;
            s.volume = vol;
            s.playOnAwake = false;
            s.spatialBlend = range > 0 ? 1 : 0;
            s.minDistance = 8;
            s.maxDistance = Mathf.Max(10, range);
            s.rolloffMode = AudioRolloffMode.Linear;
            s.dopplerLevel = 0;
            return s;
        }
    }
}
