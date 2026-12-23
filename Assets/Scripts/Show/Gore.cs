using System.Collections.Generic;
using UnityEngine;

namespace Street
{
    /// Cartoon gore: droplets, splats, meat and bone, guts on a string, blood fountains. All instanced, so hundreds stay cheap.
    public class Gore : MonoBehaviour
    {
        public static Gore I { get; private set; }
        public Mesh dropMesh;
        public Mesh[] chunkMeshes;   // meat, meat, bone, eye
        public Material dropMat, splatMat, chunkMat, gutMat;
        public GameObject stump;
        const int MaxDrops = 1400, MaxSplats = 1400, MaxChunks = 260, MaxRopes = 14, Batch = 1000, Links = 15;
        const float Link = 0.052f;

        struct Drop { public Vector3 p, v; public float s; }

        struct Chunk { public Vector3 p, v, axis; public float s, spin, turn, born, floor; public bool rest; }

        struct Spring { public Transform t; public Vector3 at, dir; public float from, until, power, owed; }

        class Rope
        {
            public Vector3[] p = new Vector3[Links], q = new Vector3[Links];
            public int n;
            public Transform a, b;
            public Vector3 la, lb;
            public float floor, born, fat;
        }

        readonly List<Drop> drops = new List<Drop>(MaxDrops);
        readonly Matrix4x4[] dm = new Matrix4x4[MaxDrops];
        readonly List<Chunk>[] chunks = new List<Chunk>[4];
        readonly Matrix4x4[] cm = new Matrix4x4[MaxChunks];
        readonly List<Spring> springs = new List<Spring>();
        readonly List<Rope> ropes = new List<Rope>();
        readonly Matrix4x4[] rm = new Matrix4x4[MaxRopes * Links];
        readonly Mesh[] quads = new Mesh[4];
        readonly List<Matrix4x4>[] splats = new List<Matrix4x4>[4];
        readonly int[] next = new int[4];
        int layerCount;
        readonly Queue<GameObject> gibs = new Queue<GameObject>();

        void Awake()
        {
            I = this;
            for (int i = 0; i < 4; i++)
            {
                float u = i % 2 * 0.5f, v = i / 2 * 0.5f;
                chunks[i] = new List<Chunk>();
                quads[i] = new Mesh { vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f),
                    new Vector3(.5f, 0, -.5f) }, uv = new[] { new Vector2(u, v), new Vector2(u, v + .5f), new Vector2(u + .5f, v + .5f),
                    new Vector2(u + .5f, v) }, colors = new[] { Color.white, Color.white, Color.white,
                    Color.white }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
                quads[i].RecalculateNormals();
                splats[i] = new List<Matrix4x4>(MaxSplats / 4);
            }
        }

        /// Severed pieces: the oldest goes when there are too many.
        public void Keep(GameObject g)
        {
            gibs.Enqueue(g);
            if (gibs.Count > 10)
            {
                var old = gibs.Dequeue();
                if (old) Destroy(old);
            }
        }

        public void Burst(Vector3 at, Vector3 dir, int n)
        {
            for (int i = 0; i < n && drops.Count < MaxDrops; i++)
                drops.Add(new Drop { p = at, v = dir * Random.Range(0.5f, 4.2f) + Random.insideUnitSphere * 2.4f
                    + Vector3.up * Random.Range(0.8f, 4f), s = Random.Range(0.013f, 0.038f) });
        }

        /// A sheet of blood thrown along the way the blade went.
        public void Slash(Vector3 at, Vector3 along, Vector3 dir)
        {
            for (int i = 0; i < 26 && drops.Count < MaxDrops; i++)
            {
                float k = i / 25f;
                drops.Add(new Drop { p = at + along * (k * 0.25f - 0.1f),
                    v = along * (2 + k * 6.5f) + dir * Random.Range(0.4f, 1.6f) + Vector3.up * (0.6f + 1.8f * k)
                    + Random.insideUnitSphere * 0.5f, s = Mathf.Lerp(0.038f, 0.014f, k) * Random.Range(0.7f, 1.2f) });
            }
        }

        /// Blood on whatever is right behind the body.
        public void Spatter(Vector3 at, Vector3 dir)
        {
            var d = (dir + Random.insideUnitSphere * 0.25f).normalized;
            if (!Physics.Raycast(at, d, out var h, 2.4f, Layers.World, QueryTriggerInteraction.Ignore)) return;
            Stain(h.point, h.normal, Random.Range(0.2f, 0.55f) * (1.3f - h.distance * 0.3f));
        }

        public void Pool(Vector3 at)
        {
            for (int i = 0; i < 4; i++)
            {
                var o = Random.insideUnitCircle * 0.6f;
                Splat(at + new Vector3(o.x, 0, o.y), Random.Range(0.45f, 1.05f));
            }
        }

        void Splat(Vector3 at, float size)
        {
            if (Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, out var h, 2, Layers.World, QueryTriggerInteraction.Ignore)
                && h.normal.y > 0.8f)
                Stain(h.point, Vector3.up, size);
        }

        void Stain(Vector3 p, Vector3 n, float size)
        {
            int k = Random.Range(0, 4);
            layerCount = (layerCount + 1) % 40;
            var m = Matrix4x4.TRS(p + n * (0.006f + layerCount * 0.0002f),
                Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0, Random.Range(0, 360f), 0),
                new Vector3(size, 1, size * Random.Range(0.7f, 1f)));
            var l = splats[k];
            if (l.Count < MaxSplats / 4)
                l.Add(m);
            else
            {
                l[next[k]] = m;
                next[k] = (next[k] + 1) % l.Count;
            }
        }

        /// A long streak behind somebody who drags himself along.
        public void Smear(Vector3 at, Vector3 dir, float size)
        {
            if (!Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, out var h, 1.6f, Layers.World, QueryTriggerInteraction.Ignore)
                || h.normal.y < 0.8f)
                return;
            int k = Random.Range(0, 4);
            layerCount = (layerCount + 1) % 40;
            var m = Matrix4x4.TRS(h.point + Vector3.up * (0.006f + layerCount * 0.0002f),
                Quaternion.LookRotation(Quaternion.Euler(0, Random.Range(-14f, 14f), 0) * dir), new Vector3(size * 0.55f, 1, size * 1.7f));
            var l = splats[k];
            if (l.Count < MaxSplats / 4)
                l.Add(m);
            else
            {
                l[next[k]] = m;
                next[k] = (next[k] + 1) % l.Count;
            }
        }

        static float Floor(Vector3 at) => Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out var h, 4,
            Layers.World, QueryTriggerInteraction.Ignore) ? h.point.y : 0;

        public void Chunks(Vector3 at, Vector3 vel, int n)
        {
            for (int i = 0; i < n; i++) Throw(i % 3 == 2 ? 2 : i % 2, at, vel, Random.Range(0.045f, 0.10f));
        }

        public void Eyes(Vector3 at, Vector3 vel)
        {
            Throw(3, at, vel, 0.045f);
            Throw(3, at, vel, 0.045f);
        }

        void Throw(int kind, Vector3 at, Vector3 vel, float size)
        {
            var l = chunks[kind];
            if (l.Count >= MaxChunks / 4) l.RemoveAt(0);
            l.Add(new Chunk { p = at, v = vel * Random.Range(0.5f, 1.25f) + Random.insideUnitSphere * 1.9f, axis = Random.onUnitSphere,
                s = size, spin = Random.Range(200f, 900f), turn = Random.value * 360, born = Time.time, floor = Floor(at) });
        }

        /// Blood pumped out of a stump in beats, weaker each time.
        public void Fountain(Transform t, Vector3 at, Vector3 dir, float time, float power)
        {
            if (springs.Count < 16)
                springs.Add(new Spring { t = t, at = at, dir = dir, from = Time.time, until = Time.time + time, power = power });
        }

        /// A string of guts from bone 'a', optionally still tied to bone 'b'.
        public void Guts(Transform a, Vector3 la, Transform b, Vector3 lb, Vector3 vel, int n)
        {
            if (ropes.Count >= MaxRopes) ropes.RemoveAt(0);
            Vector3 at = a.TransformPoint(la);
            var r = new Rope { a = a, b = b, la = la, lb = lb, n = Mathf.Min(n, Links), born = Time.time, floor = Floor(at),
                fat = Random.Range(0.036f, 0.046f) };
            for (int i = 0; i < r.n; i++)
            {
                r.p[i] = at + Random.insideUnitSphere * 0.03f;
                r.q[i] = r.p[i] - vel * (0.012f * i / r.n) - Random.insideUnitSphere * 0.006f;
            }
            ropes.Add(r);
        }

        void Update()
        {
            float dt = Time.deltaTime, now = Time.time;
            if (dt <= 0)
            {
                Show();
                return;
            }
            for (int i = springs.Count - 1; i >= 0; i--)
            {
                var s = springs[i];
                if (now > s.until || !s.t)
                {
                    springs.RemoveAt(i);
                    continue;
                }
                float left = Mathf.InverseLerp(s.until, s.from, now), beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin((now - s.from) * 17), 2);
                s.owed += dt * 150 * s.power * left * (0.25f + beat);
                Vector3 p = s.t.TransformPoint(s.at), d = s.t.TransformDirection(s.dir);
                while (s.owed >= 1)
                {
                    s.owed--;
                    if (drops.Count < MaxDrops)
                        drops.Add(new Drop { p = p, v = d * (Random.Range(2.6f,
                            4.6f) * s.power * (0.35f + 0.65f * left) * (0.55f
                            + 0.45f * beat)) + Random.insideUnitSphere * 0.55f, s = Random.Range(0.012f, 0.028f) });
                }
                springs[i] = s;
            }
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.v += Vector3.down * (13 * dt);
                d.p += d.v * dt;
                if (d.p.y < 0.16f && d.v.y < 0)
                {
                    if (Random.value < 0.5f) Splat(d.p, d.s * Random.Range(8f, 16f));
                    if (d.p.y < 0.03f || Random.value < 0.5f)
                    {
                        drops[i] = drops[drops.Count - 1];
                        drops.RemoveAt(drops.Count - 1);
                        continue;
                    }
                }
                drops[i] = d;
            }
            foreach (var l in chunks)
                for (int i = l.Count - 1; i >= 0; i--)
                {
                    var c = l[i];
                    if (now > c.born + 22)
                    {
                        l.RemoveAt(i);
                        continue;
                    }
                    if (c.rest) continue;
                    c.v += Vector3.down * (13 * dt);
                    c.p += c.v * dt;
                    c.turn += c.spin * dt;
                    float y = c.floor + c.s * 0.35f;
                    if (c.p.y < y && c.v.y < 0)
                    {
                        c.p.y = y;
                        if (c.v.y < -1.6f)
                        {
                            Splat(c.p, c.s * Random.Range(2.5f, 5f));
                            c.v = new Vector3(c.v.x * 0.5f, -c.v.y * 0.28f, c.v.z * 0.5f);
                            c.spin *= 0.4f;
                        }
                        else c.rest = true;
                    }
                    l[i] = c;
                }
            for (int i = ropes.Count - 1; i >= 0; i--)
            {
                var r = ropes[i];
                if (now > r.born + 24 || !r.a)
                    ropes.RemoveAt(i);
                else Sway(r, Mathf.Min(dt, 1 / 30f));
            }
            Show();
        }

        /// Verlet string: heavy, slippery, lies down on the street.
        static void Sway(Rope r, float dt)
        {
            if (r.b && Vector3.Distance(r.a.TransformPoint(r.la), r.b.TransformPoint(r.lb)) > r.n * Link * 1.45f) r.b = null;   // stretched too far: snaps
            for (int i = 0; i < r.n; i++)
            {
                Vector3 v = (r.p[i] - r.q[i]) * 0.985f;
                r.q[i] = r.p[i];
                r.p[i] += v + Vector3.down * (11 * dt * dt);
                float y = r.floor + r.fat * 0.4f;
                if (r.p[i].y < y)
                {
                    r.p[i].y = y;
                    r.q[i] = Vector3.Lerp(r.q[i], r.p[i], 0.45f);
                }
            }
            for (int k = 0; k < 5; k++)
            {
                r.p[0] = r.a.TransformPoint(r.la);
                if (r.b) r.p[r.n - 1] = r.b.TransformPoint(r.lb);
                for (int i = 0; i + 1 < r.n; i++)
                {
                    Vector3 d = r.p[i + 1] - r.p[i];
                    float m = Mathf.Max(d.magnitude, 1e-4f);
                    d *= (m - Link) / m * 0.5f;
                    if (i > 0)
                        r.p[i] += d;
                    else d *= 2;
                    r.p[i + 1] -= d;
                }
            }
        }

        void Show()
        {
            var bounds = new Bounds(Vector3.zero, Vector3.one * 400);
            const UnityEngine.Rendering.ShadowCastingMode on = UnityEngine.Rendering.ShadowCastingMode.On;
            int n = 0;
            foreach (var d in drops)
                dm[n++] = Matrix4x4.TRS(d.p, Quaternion.LookRotation(d.v.sqrMagnitude > 0.01f ? d.v : Vector3.up),
                    new Vector3(d.s, d.s, d.s * (1.1f + d.v.magnitude * 0.42f)));
            for (int i = 0; i < n; i += Batch)
                Graphics.RenderMeshInstanced(new RenderParams(dropMat) { worldBounds = bounds, shadowCastingMode = on }, dropMesh, 0,
                    dm, Mathf.Min(Batch, n - i), i);
            for (int k = 0; k < 4; k++)
            {
                if (splats[k].Count > 0)
                    Graphics.RenderMeshInstanced(new RenderParams(splatMat) { worldBounds = bounds }, quads[k], 0, splats[k]);
                n = 0;
                foreach (var c in chunks[k])
                    cm[n++] = Matrix4x4.TRS(c.p, Quaternion.AngleAxis(c.turn, c.axis),
                        Vector3.one * (c.s * Mathf.Clamp01((c.born + 22 - Time.time) * 1.5f)));
                if (n > 0)
                    Graphics.RenderMeshInstanced(new RenderParams(chunkMat) { worldBounds = bounds, shadowCastingMode = on },
                        chunkMeshes[k], 0, cm, n);
            }
            n = 0;
            foreach (var r in ropes)
                for (int i = 0; i + 1 < r.n; i++)
                {
                    Vector3 d = r.p[i + 1] - r.p[i];
                    float m = d.magnitude, f = r.fat * (i % 2 == 0 ? 1.08f : 0.9f) * Mathf.Clamp01((r.born + 24 - Time.time) * 1.5f);
                    if (m < 1e-4f) continue;
                    rm[n++] = Matrix4x4.TRS((r.p[i] + r.p[i + 1]) / 2, Quaternion.LookRotation(d), new Vector3(f, f, m + f * 0.75f));
                }
            if (n > 0)
                Graphics.RenderMeshInstanced(new RenderParams(gutMat) { worldBounds = bounds, shadowCastingMode = on }, dropMesh, 0, rm, n);
        }
    }
}
