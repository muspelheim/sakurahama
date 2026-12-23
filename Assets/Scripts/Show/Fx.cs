using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// Tracers, spent shells and dust puffs. Everything is pooled.
    public class Fx : MonoBehaviour
    {
        public static Fx I { get; private set; }
        public Material tracerMat, puffMat, ghostMat, flameMat, rainbowMat, invertMat;
        public GameObject shellPrefab, casePrefab;
        readonly LineRenderer[] lines = new LineRenderer[12];
        readonly float[] born = new float[12];
        int li;
        readonly Queue<Rigidbody> shells = new Queue<Rigidbody>(), cases = new Queue<Rigidbody>();
        ParticleSystem puffs;

        void Awake()
        {
            I = this;
            for (int i = 0; i < lines.Length; i++)
            {
                var l = new GameObject("Tracer").AddComponent<LineRenderer>();
                l.transform.SetParent(transform);
                l.sharedMaterial = tracerMat;
                l.positionCount = 2;
                l.enabled = false;
                l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                l.startColor = new Color(1, 0.9f, 0.5f, 0.9f);
                l.endColor = new Color(1, 0.75f, 0.25f, 0.15f);
                lines[i] = l;
            }
            puffs = new GameObject("Puffs").AddComponent<ParticleSystem>();
            puffs.transform.SetParent(transform);
            var m = puffs.main;
            m.playOnAwake = false;
            m.startLifetime = 0.45f;
            m.startSpeed = 0;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.gravityModifier = 0.25f;
            m.maxParticles = 300;
            var em = puffs.emission;
            em.enabled = false;
            var sh = puffs.shape;
            sh.enabled = false;
            var size = puffs.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0.35f, 1, 1));
            var col = puffs.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0.8f, 0), new GradientAlphaKey(0, 1) });
            col.color = g;
            puffs.GetComponent<ParticleSystemRenderer>().sharedMaterial = puffMat;
        }

        public void Tracer(Vector3 a, Vector3 b)
        {
            var l = lines[li];
            born[li] = Time.time;
            li = (li + 1) % lines.Length;
            l.SetPosition(0, a);
            l.SetPosition(1, b);
            l.enabled = true;
        }

        public void Impact(Vector3 p, Vector3 n)
        {
            for (int i = 0; i < 4; i++)
                puffs.Emit(new ParticleSystem.EmitParams { position = p + n * 0.03f,
                    velocity = n * Random.Range(0.5f, 2f) + Random.insideUnitSphere * 0.8f,
                    startSize = Random.Range(0.08f, 0.24f), startColor = new Color(0.93f, 0.92f, 0.88f) }, 1);
        }

        /// One light thing going somewhere.
        public void Streak(Vector3 p, Vector3 v, Color c) =>
            puffs.Emit(new ParticleSystem.EmitParams { position = p, velocity = v, startSize = Random.Range(0.05f, 0.12f),
            startLifetime = 0.5f, startColor = c }, 1);

        public void Sparks(Vector3 p, Vector3 n)
        {
            for (int i = 0; i < 16; i++)
                puffs.Emit(new ParticleSystem.EmitParams { position = p,
                    velocity = n * Random.Range(0.5f, 3f) + Random.insideUnitSphere * 3.4f,
                    startSize = Random.Range(0.02f, 0.05f), startLifetime = Random.Range(0.12f, 0.3f),
                    startColor = new Color(1, 0.85f, 0.4f) }, 1);
        }

        /// The click of a part: coloured sparks and a ring that opens towards the camera.
        public void Fitted(Vector3 p, Color c)
        {
            for (int i = 0; i < 26; i++)
                puffs.Emit(new ParticleSystem.EmitParams { position = p,
                    velocity = Random.onUnitSphere * Random.Range(0.8f, 3.2f) + Vector3.up * 0.6f,
                    startSize = Random.Range(0.02f, 0.055f), startLifetime = Random.Range(0.25f, 0.6f),
                    startColor = Color.Lerp(c, Color.white, Random.value * 0.6f) }, 1);
            if (!ring)
            {
                ring = new GameObject("Ring").AddComponent<LineRenderer>();
                ring.transform.SetParent(transform);
                ring.sharedMaterial = Player.I.melee.slashMat;
                ring.positionCount = 40;
                ring.loop = true;
                ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            ringAt = Time.time;
            ringPos = p;
            ring.startColor = ring.endColor = c;
            ring.enabled = true;
        }

        LineRenderer ring;
        float ringAt;
        Vector3 ringPos;
        public void Glint(Vector3 p) => puffs.Emit(new ParticleSystem.EmitParams { position = p,
            velocity = Random.insideUnitSphere * 1.6f + Vector3.up * 0.4f, startSize = Random.Range(0.015f, 0.035f),
            startLifetime = 0.25f, startColor = new Color(1, 0.9f, 0.6f) }, 1);

        public void Shell(Vector3 p, Transform gun, bool shotgun)
        {
            var pool = shotgun ? shells : cases;
            var rb = pool.Count < 40 ? Instantiate(shotgun ? shellPrefab : casePrefab, transform).GetComponent<Rigidbody>()
                : pool.Dequeue();
            pool.Enqueue(rb);
            rb.position = p;
            rb.transform.SetPositionAndRotation(p, gun.rotation);
            rb.linearVelocity = gun.right * Random.Range(1.6f, 2.4f) + Vector3.up * Random.Range(1.6f, 2.3f) + Player.I.Velocity;
            rb.angularVelocity = Random.insideUnitSphere * 25;
        }

        // Crescents and rings that open quickly: sword waves, shock waves, the edge of an explosion. They run on field time, so slow motion does not stop them.
        class Wave
        {
            public GameObject go;
            public MeshFilter f;
            public MeshRenderer r;
            public float born, time, from, to;
            public Color c;
            public Vector3 fly;
            public bool world;
        }

        readonly List<Wave> waves = new List<Wave>();
        Mesh crescent, disc;
        MaterialPropertyBlock block;
        static readonly int Tint = Shader.PropertyToID("_BaseColor");

        /// Flat arc in the xz plane, open towards +z: thick in the middle, sharp at the ends.
        static Mesh Arc(float half, float thick, bool taper)
        {
            const int n = 64;
            var v = new Vector3[(n + 1) * 3];
            var c = new Color[v.Length];
            var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, a = Mathf.Lerp(-half, half, u) * Mathf.Deg2Rad,
                    w = taper ? thick * Mathf.Pow(Mathf.Sin(Mathf.PI * u), 0.7f) : thick;
                var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                v[i * 3] = d;
                v[i * 3 + 1] = d * (1 - w * 0.35f);
                v[i * 3 + 2] = d * (1 - w);
                c[i * 3] = Color.white;
                c[i * 3 + 1] = new Color(1, 1, 1, 0.55f);
                c[i * 3 + 2] = new Color(1, 1, 1, 0);
                if (i < n)
                    for (int k = 0; k < 2; k++)
                    {
                        int q = i * 3 + k;
                        t.AddRange(new[] { q, q + 1, q + 4, q, q + 4, q + 3, q, q + 4, q + 1, q, q + 3, q + 4 });
                    }
            }
            var m = new Mesh { vertices = v, colors = c, uv = new Vector2[v.Length], triangles = t.ToArray() };
            m.RecalculateBounds();
            return m;
        }

        void Open(Mesh m, Vector3 at, Quaternion rot, float from, float to, float time, Color c, Vector3 fly, bool world)
        {
            Wave w = null;
            foreach (var q in waves)
                if (!q.go.activeSelf)
                {
                    w = q;
                    break;
                }
            if (w == null)
            {
                w = new Wave { go = new GameObject("Wave") };
                w.go.transform.SetParent(transform);
                w.f = w.go.AddComponent<MeshFilter>();
                w.r = w.go.AddComponent<MeshRenderer>();
                w.r.sharedMaterial = Player.I.melee.slashMat;
                w.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                waves.Add(w);
            }
            w.f.sharedMesh = m;
            w.go.transform.SetPositionAndRotation(at, rot);
            w.born = world ? Time.time : Clock.Field;
            w.time = time;
            w.from = from;
            w.to = to;
            w.c = c;
            w.fly = fly;
            w.world = world;
            w.go.SetActive(true);
            Step(w);
        }

        /// A moon of light flying the way it looks.
        public void Crescent(Vector3 at, Quaternion rot, float from, float to, float time, Color c, float speed = 0) =>
            Open(crescent ??= Arc(105, 0.34f, true), at, rot, from, to, time, c, rot * Vector3.forward * speed, false);
        public void Ring(Vector3 at, float from, float to, float time, Color c, bool world = false) =>
            Open(disc ??= Arc(180, 0.16f, false), at, Quaternion.identity, from, to, time, c, Vector3.zero, world);

        void Step(Wave w)
        {
            float t = ((w.world ? Time.time : Clock.Field) - w.born) / w.time;
            if (t >= 1)
            {
                w.go.SetActive(false);
                return;
            }
            float e = w.world ? t : 1 - (1 - t) * (1 - t);
            w.go.transform.localScale = Vector3.one * Mathf.Lerp(w.from, w.to, e);
            if (w.fly != Vector3.zero) w.go.transform.position += w.fly * Clock.Delta;
            block ??= new MaterialPropertyBlock();
            var c = w.c * 1.7f;
            c.a = w.c.a * Mathf.Clamp01((1 - t) * 1.8f);
            block.SetColor(Tint, c);
            w.r.SetPropertyBlock(block);
        }

        public void Dust(Vector3 at, float spread, int n, Color c, float size = 0.4f)
        {
            for (int i = 0; i < n; i++)
            {
                var o = Random.insideUnitCircle.normalized;
                puffs.Emit(new ParticleSystem.EmitParams { position = at + new Vector3(o.x, 0.1f, o.y) * spread * 0.4f,
                    velocity = new Vector3(o.x, Random.Range(0.15f, 0.7f), o.y) * spread * Random.Range(0.6f, 1.6f),
                    startSize = size * Random.Range(0.5f, 1.3f), startLifetime = Random.Range(0.35f, 0.8f), startColor = c }, 1);
            }
        }

        /// Comic explosion: fire, smoke, two rings and a flash over the whole street.
        public void Blast(Vector3 at, float r)
        {
            for (int i = 0; i < 46; i++)
            {
                var d = Random.onUnitSphere;
                float k = Random.value;
                puffs.Emit(new ParticleSystem.EmitParams { position = at + d * r * 0.12f,
                    velocity = d * r * Random.Range(0.8f, 3f) + Vector3.up, startSize = r * Random.Range(0.10f, 0.32f),
                    startLifetime = Random.Range(0.25f, 0.75f), startColor = k < 0.3f ? new Color(1, 0.95f, 0.6f) : k < 0.65f
                    ? new Color(1, 0.55f, 0.2f) : k < 0.85f ? new Color(1, 0.35f, 0.55f) : new Color(0.25f, 0.22f, 0.28f) }, 1);
            }
            Ring(at, 0.3f, r * 1.25f, 0.4f, new Color(1, 0.85f, 0.45f, 1));
            Open(disc, at, Quaternion.Euler(74, Random.Range(0, 360f), 0), 0.2f, r, 0.32f, new Color(1, 0.5f, 0.6f, 0.9f),
                Vector3.zero, false);
            Flash(new Color(0.9f, 0.5f, 0.25f) * 0.7f);
            Sfx.Play(Sfx.Boom, at, 1, Random.Range(0.92f, 1.08f));
            Birds.Scare(at, 40);
        }

        /// Light on everything for a moment: explosions, fireworks.
        public void Flash(Color c)
        {
            if (c.maxColorComponent > flash.maxColorComponent) flash = c;
        }

        Color flash;
        static readonly int FlashId = Shader.PropertyToID("_StreetFlash");
        void OnDisable() => Shader.SetGlobalColor(FlashId, Color.black);

        /// A burst of sakura petals: whatever dies beautifully dies in them.
        public void Petals(Vector3 at, int n, float speed)
        {
            if (!petals)
            {
                var a = FindAnyObjectByType<Ambience>();
                petals = new GameObject("Petal burst").AddComponent<ParticleSystem>();
                petals.transform.SetParent(transform);
                var m = petals.main;
                m.playOnAwake = false;
                m.startSpeed = 0;
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.gravityModifier = 0.10f;
                m.maxParticles = 700;
                m.startRotation3D = true;
                var em = petals.emission;
                em.enabled = false;
                var sh = petals.shape;
                sh.enabled = false;
                var lim = petals.limitVelocityOverLifetime;
                lim.enabled = true;
                lim.limit = 0.6f;
                lim.dampen = 0.10f;
                var rot = petals.rotationOverLifetime;
                rot.enabled = true;
                rot.separateAxes = true;
                rot.x = new ParticleSystem.MinMaxCurve(-4, 4);
                rot.y = new ParticleSystem.MinMaxCurve(-5, 5);
                rot.z = new ParticleSystem.MinMaxCurve(-4, 4);
                var size = petals.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(0.1f, 1),
                    new Keyframe(0.75f, 1), new Keyframe(1, 0)));
                var r = petals.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Mesh;
                r.mesh = a.petalMesh;
                r.sharedMaterial = petalMat = new Material(puffMat);
                petalMat.SetTexture("_BaseMap", null);
                petalMat.SetColor("_BaseColor", Color.white);
                r.enableGPUInstancing = false;
                r.alignment = ParticleSystemRenderSpace.World;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            for (int i = 0; i < n; i++)
                petals.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * 0.25f,
                    velocity = Random.onUnitSphere * speed * Random.Range(0.4f, 1.3f) + Vector3.up * speed * 0.35f,
                    startSize = Random.Range(0.06f, 0.13f), startLifetime = Random.Range(1.4f, 3.2f),
                    rotation3D = Random.insideUnitSphere * 360, startColor =
                    Color.Lerp(new Color(1, 0.72f, 0.84f), new Color(1, 0.93f, 0.96f), Random.value) }, 1);
        }

        ParticleSystem petals;
        Material petalMat;

        void OnDestroy()
        {
            if (petalMat) Destroy(petalMat);
        }

        /// Coloured glitter: soda, coins, sparkling eyes.
        public void Glitter(Vector3 p, Color c, int n, float speed)
        {
            for (int i = 0; i < n; i++)
                puffs.Emit(new ParticleSystem.EmitParams { position = p + Random.insideUnitSphere * 0.2f,
                    velocity = Random.onUnitSphere * speed * Random.Range(0.3f, 1f) + Vector3.up * speed * 0.5f,
                    startSize = Random.Range(0.02f, 0.06f), startLifetime = Random.Range(0.4f, 0.9f),
                    startColor = Color.Lerp(c, Color.white, Random.value * 0.6f) }, 1);
        }

        void Update()
        {
            foreach (var w in waves)
                if (w.go.activeSelf) Step(w);
            flash = Color.Lerp(flash, Color.black, 1 - Mathf.Exp(-7 * Clock.Delta));
            Shader.SetGlobalColor(FlashId, flash);
            if (ring && ring.enabled)
            {
                float u = (Time.time - ringAt) / 0.32f;
                if (u >= 1)
                    ring.enabled = false;
                else
                {
                    var cam = Player.I.rig.cam.transform;
                    float r = 0.04f + 0.30f * (1 - (1 - u) * (1 - u));
                    ring.widthMultiplier = 0.022f * (1 - u);
                    for (int i = 0; i < 40; i++)
                    {
                        float a = i / 40f * 6.2832f;
                        ring.SetPosition(i, ringPos + (cam.right * Mathf.Cos(a) + cam.up * Mathf.Sin(a)) * r);
                    }
                }
            }
            for (int i = 0; i < lines.Length; i++)
            {
                if (!lines[i].enabled) continue;
                float t = (Time.time - born[i]) / 0.09f;
                if (t >= 1)
                    lines[i].enabled = false;
                else lines[i].widthMultiplier = 0.022f * (1 - t);
            }
        }
    }
}
