using UnityEngine;

namespace Street
{
    /// Rockets over the harbour and the hill. The sky light of every burst comes from Fx.Flash, the sound arrives later.
    public class Fireworks : MonoBehaviour
    {
        public Material spark;
        ParticleSystem ps;
        float next = 1.5f;
        readonly System.Collections.Generic.List<(float at, Vector3 where, Color c)> bangs =
            new System.Collections.Generic.List<(float, Vector3, Color)>();
        readonly Rocket[] rockets = new Rocket[6];

        class Rocket
        {
            public Vector3 from, to;
            public float at = -9, time;
            public Color a, b;
            public int kind;
            public bool up;
        }

        void Awake()
        {
            ps = new GameObject("Sparks").AddComponent<ParticleSystem>();
            ps.transform.SetParent(transform);
            var m = ps.main;
            m.playOnAwake = false;
            m.startSpeed = 0;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.gravityModifier = 0.35f;
            m.maxParticles = 3500;
            var em = ps.emission;
            em.enabled = false;
            var sh = ps.shape;
            sh.enabled = false;
            var l = ps.limitVelocityOverLifetime;
            l.enabled = true;
            l.dampen = 0.06f;
            l.limit = 3.5f;
            var s = ps.sizeOverLifetime;
            s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.6f, 0.9f),
                new Keyframe(1, 0)));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = spark;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.045f;
            r.lengthScale = 1;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < rockets.Length; i++) rockets[i] = new Rocket();
        }

        /// dir = +1 harbour, -1 shrine.
        public void Launch(int dir, int kind)
        {
            foreach (var r in rockets)
                if (!r.up)
                {
                    r.up = true;
                    r.at = Time.time;
                    r.time = Random.Range(1.0f, 1.5f);
                    r.from = new Vector3(Random.Range(-26f, 26f), 0, dir > 0 ? 125 : -120);
                    r.to = r.from + new Vector3(Random.Range(-8f, 8f), Random.Range(26f, 44f), 0);
                    r.kind = kind;
                    float h = Random.value;
                    r.a = Color.HSVToRGB(h, 0.78f, 1);
                    r.b = Color.HSVToRGB(Mathf.Repeat(h + 0.35f, 1), 0.65f, 1);
                    return;
                }
        }

        void Burst(Rocket r)
        {
            int n = r.kind == 2 ? 170 : 240;
            float speed = r.kind == 1 ? 17 : 21;
            for (int i = 0; i < n; i++)
            {
                Vector3 v = Random.onUnitSphere;
                Color c = r.a;
                float life = Random.Range(1.5f, 2.1f), k = 1;
                if (r.kind == 0)
                {
                    if (i % 3 == 0)
                    {
                        k = 0.5f;
                        c = r.b;
                    }
                }
                else if (r.kind == 1)
                {
                    float a = i / (float)n * 6.2832f;
                    float x = 16 * Mathf.Pow(Mathf.Sin(a), 3) / 16f,
                        y = (13 * Mathf.Cos(a) - 5 * Mathf.Cos(2 * a) - 2 * Mathf.Cos(3 * a) - Mathf.Cos(4 * a)) / 16f;
                    v = new Vector3(x, y, Random.Range(-0.05f, 0.05f));
                    c = new Color(1, 0.35f, 0.6f);
                }
                else
                {
                    c = new Color(1, 0.78f, 0.35f);
                    life = Random.Range(2.2f, 3.2f);
                    k = Random.Range(0.4f, 1);
                }
                ps.Emit(new ParticleSystem.EmitParams { position = r.to, velocity = v * (speed * k),
                    startSize = Random.Range(0.6f, 1.05f), startLifetime = life, startColor = c }, 1);
            }
            Fx.I.Flash(Color.Lerp(r.a, Color.white, 0.3f) * 0.16f);
            bangs.Add((Time.time + 0.45f, r.to, r.a));
        }

        void Update()
        {
            var g = Game.I;
            if (!g || Time.timeScale == 0) return;
            float now = Time.time;
            bool party = g.Resting || g.State == Game.Phase.Title;
            if (now > next)
            {
                next = now + (party ? Random.Range(0.7f, 1.6f) : Random.Range(2.6f, 5.5f));
                Launch(Random.value < 0.7f ? 1 : -1, Random.value < 0.12f ? 1 : Random.value < 0.35f ? 2 : 0);
            }
            foreach (var r in rockets)
            {
                if (!r.up) continue;
                float t = (now - r.at) / r.time;
                if (t >= 1)
                {
                    r.up = false;
                    Burst(r);
                    continue;
                }
                float e = 1 - (1 - t) * (1 - t);
                ps.Emit(new ParticleSystem.EmitParams { position = Vector3.Lerp(r.from, r.to, e),
                    velocity = Random.insideUnitSphere, startSize = 0.5f, startLifetime = 0.35f,
                    startColor = new Color(1, 0.8f, 0.5f, 0.8f) }, 1);
            }
            for (int i = bangs.Count - 1; i >= 0; i--)
                if (now > bangs[i].at)
                {
                    var at = Player.I ? Player.I.transform.position + (bangs[i].where - Player.I.transform.position).normalized * 9
                        : bangs[i].where;
                    Sfx.Play(Sfx.Boom, at, 0.14f, Random.Range(1.3f, 1.7f));
                    Sfx.Play(Sfx.Crackle, at, 0.12f, 1);
                    bangs.RemoveAt(i);
                }
        }
    }
}
