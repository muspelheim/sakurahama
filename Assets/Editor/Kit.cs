using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Street.EditorTools
{
    /// Tiny mesh builder: one mesh, one submesh per material. Plain props use the vertex-coloured "Paint" material.
    public class Kit
    {
        class Buf
        {
            public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public List<Vector2> uv = new List<Vector2>();
            public List<Color> c = new List<Color>();
            public List<int> t = new List<int>();
        }

        readonly Dictionary<Material, Buf> bufs = new Dictionary<Material, Buf>();
        readonly List<Material> order = new List<Material>();
        public Matrix4x4 M = Matrix4x4.identity;
        public static Color C(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1);
        static readonly Color W = Color.white;

        Buf B(Material m)
        {
            if (!bufs.TryGetValue(m, out var b))
            {
                bufs[m] = b = new Buf();
                order.Add(m);
            }
            return b;
        }

        public void Vert4(Material m, Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br, Color c, Vector2 uv0, Vector2 uv1,
            Vector3? normal = null)
        {
            var b = B(m);
            int i = b.v.Count;
            c = new Color(Mathf.GammaToLinearSpace(c.r), Mathf.GammaToLinearSpace(c.g), Mathf.GammaToLinearSpace(c.b), c.a);
            var n = normal ?? Vector3.Cross(tl - bl, tr - bl).normalized;
            n = M.MultiplyVector(n).normalized;
            foreach (var p in new[] { bl, tl, tr, br })
            {
                b.v.Add(M.MultiplyPoint3x4(p));
                b.n.Add(n);
                b.c.Add(c);
            }
            b.uv.Add(uv0);
            b.uv.Add(new Vector2(uv0.x, uv1.y));
            b.uv.Add(uv1);
            b.uv.Add(new Vector2(uv1.x, uv0.y));
            b.t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        public void Quad(Material m, Vector3 c, Vector3 n, Vector3 up, float w, float h, Color? col = null, float ru = 1, float rv = 1)
        {
            Vector3 r = Vector3.Cross(n, up).normalized * (w / 2), u = up.normalized * (h / 2);
            Vert4(m, c - r - u, c - r + u, c + r + u, c + r - u, col ?? W, Vector2.zero, new Vector2(ru, rv), n);
        }

        public void Box(Material m, Vector3 c, Vector3 s, Color? col = null, Quaternion? rot = null)
        {
            var old = M;
            M = M * Matrix4x4.TRS(c, rot ?? Quaternion.identity, Vector3.one);
            var h = s / 2;
            Quad(m, Vector3.back * h.z, Vector3.back, Vector3.up, s.x, s.y, col);
            Quad(m, Vector3.forward * h.z, Vector3.forward, Vector3.up, s.x, s.y, col);
            Quad(m, Vector3.left * h.x, Vector3.left, Vector3.up, s.z, s.y, col);
            Quad(m, Vector3.right * h.x, Vector3.right, Vector3.up, s.z, s.y, col);
            Quad(m, Vector3.up * h.y, Vector3.up, Vector3.forward, s.x, s.z, col);
            Quad(m, Vector3.down * h.y, Vector3.down, Vector3.forward, s.x, s.z, col);
            M = old;
        }

        /// Box with rounded edges.
        public void Soft(Material m, Vector3 c, Vector3 s, float r, Color? col = null, int n = 6)
        {
            var f = B(m);
            var cc = (col ?? W).linear;
            var h = s / 2;
            r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)));
            var inner = h - Vector3.one * r;
            foreach (var d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                var a = Mathf.Abs(d.y) > 0.5f ? Vector3.forward : Vector3.up;
                var b = Vector3.Cross(a, d);
                int i = f.v.Count;
                for (int y = 0; y <= n; y++)
                    for (int x = 0; x <= n; x++)
                    {
                        float U(int q)
                        {
                            float t = q / (float)n * 2 - 1;
                            return Mathf.Sin(t * Mathf.PI / 2);
                        }
                        var p = Vector3.Scale(d + a * U(y) + b * U(x), h);
                        var q0 = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y),
                            Mathf.Clamp(p.z, -inner.z, inner.z));
                        var o = (p - q0).sqrMagnitude > 1e-10f ? (p - q0).normalized : d;
                        f.v.Add(M.MultiplyPoint3x4(c + q0 + o * r));
                        f.n.Add(M.MultiplyVector(o).normalized);
                        f.uv.Add(new Vector2(x / (float)n, y / (float)n));
                        f.c.Add(cc);
                        if (x < n && y < n)
                        {
                            int w = i + y * (n + 1) + x;
                            f.t.AddRange(new[] { w, w + n + 2, w + n + 1, w, w + 1, w + n + 2 });
                        }
                    }
            }
        }

        public void Tube(Material m, Vector3 a, Vector3 b, float r0, float r1, int seg = 8, Color? col = null, bool caps = true)
        {
            var d = (b - a).normalized;
            var x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var y = Vector3.Cross(d, x);
            var f = B(m);
            int i = f.v.Count;
            var c = (col ?? W).linear;
            for (int k = 0; k <= seg; k++)
            {
                float t = k * Mathf.PI * 2 / seg;
                var o = x * Mathf.Cos(t) + y * Mathf.Sin(t);
                foreach (var p in new[] { a + o * r0, b + o * r1 })
                {
                    f.v.Add(M.MultiplyPoint3x4(p));
                    f.n.Add(M.MultiplyVector(o).normalized);
                    f.c.Add(c);
                }
                f.uv.Add(new Vector2(k / (float)seg, 0));
                f.uv.Add(new Vector2(k / (float)seg, 1));
                if (k < seg)
                {
                    int q = i + k * 2;
                    f.t.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 });
                }
            }
            if (!caps) return;
            foreach (int e in new[] { 0, 1 })
            {
                var p = e == 0 ? a : b;
                float r = e == 0 ? r0 : r1;
                if (r < 0.001f) continue;
                int j = f.v.Count;
                f.v.Add(M.MultiplyPoint3x4(p));
                var nn = M.MultiplyVector(e == 0 ? -d : d).normalized;
                f.n.Add(nn);
                f.c.Add(c);
                f.uv.Add(Vector2.one * 0.5f);
                for (int k = 0; k <= seg; k++)
                {
                    float t = k * Mathf.PI * 2 / seg;
                    f.v.Add(M.MultiplyPoint3x4(p + (x * Mathf.Cos(t) + y * Mathf.Sin(t)) * r));
                    f.n.Add(nn);
                    f.c.Add(c);
                    f.uv.Add(new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * 0.5f + Vector2.one * 0.5f);
                    if (k < seg) f.t.AddRange(e == 0 ? new[] { j, j + k + 2, j + k + 1 } : new[] { j, j + k + 1, j + k + 2 });
                }
            }
        }

        public void Ball(Material m, Vector3 c, Vector3 r, Color? col = null, int seg = 12, int rings = 8)
        {
            var f = B(m);
            int i = f.v.Count;
            var cc = (col ?? W).linear;
            for (int a = 0; a <= rings; a++)
                for (int k = 0; k <= seg; k++)
                {
                    float t = a * Mathf.PI / rings, p = k * Mathf.PI * 2 / seg;
                    var o = new Vector3(Mathf.Sin(t) * Mathf.Cos(p), Mathf.Cos(t), Mathf.Sin(t) * Mathf.Sin(p));
                    f.v.Add(M.MultiplyPoint3x4(c + Vector3.Scale(o, r)));
                    f.n.Add(M.MultiplyVector(new Vector3(o.x / r.x, o.y / r.y, o.z / r.z)).normalized);
                    f.uv.Add(new Vector2(k / (float)seg, 1 - a / (float)rings));
                    f.c.Add(cc);
                    if (a < rings && k < seg)
                    {
                        int q = i + a * (seg + 1) + k, w = q + seg + 1;
                        f.t.AddRange(new[] { q, q + 1, w, q + 1, w + 1, w });
                    }
                }
        }

        public void Ring(Material m, Vector3 c, Vector3 axis, float R, float r, Color? col = null, int seg = 18)
        {
            var x = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var y = Vector3.Cross(axis, x);
            for (int k = 0; k < seg; k++)
            {
                float a = k * Mathf.PI * 2 / seg, b = (k + 1) * Mathf.PI * 2 / seg;
                Tube(m, c + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * R, c + (x * Mathf.Cos(b) + y * Mathf.Sin(b)) * R, r, r, 5, col, false);
            }
        }

        /// Clump of leaf cards with rounded normals, so it shades like one soft mass.
        public void Clump(Material m, Vector3 c, Vector3 r, int cards, float size, Vector3 crown, System.Random g, float sway = 1)
        {
            float F(float a, float b) => a + (float)g.NextDouble() * (b - a);
            var f = B(m);
            for (int k = 0; k < cards; k++)
            {
                var d = new Vector3(F(-1, 1), F(-1, 1), F(-1, 1));
                if (d.sqrMagnitude < 0.02f) d = Vector3.up;
                d.Normalize();
                var p = c + Vector3.Scale(d, r) * F(0.45f, 1);
                var n = (d + new Vector3(F(-.7f, .7f), F(-.5f, .7f), F(-.7f, .7f))).normalized;
                var u = Quaternion.AngleAxis(F(0, 360), n) * Vector3.Cross(n,
                    Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                var s = size * F(0.75f, 1.25f) / 2;
                var rr = Vector3.Cross(n, u) * s;
                u *= s;
                float v = Mathf.Lerp(0.8f, 1.06f, (d.y + 1) / 2) * F(0.93f, 1.05f);
                var col = new Color(v, v, v, sway * F(0.6f, 1.2f));
                int i = f.v.Count;
                bool flip = g.NextDouble() < 0.5;
                foreach (var q in new[] { p - rr - u, p - rr + u, p + rr + u, p + rr - u })
                {
                    f.v.Add(M.MultiplyPoint3x4(q));
                    f.n.Add(M.MultiplyVector(((q - c).normalized * 0.65f + (q - crown).normalized * 0.75f
                        + Vector3.up * 0.25f).normalized));
                    f.c.Add(col);
                }
                float a = flip ? 1 : 0, b = 1 - a;
                f.uv.Add(new Vector2(a, 0));
                f.uv.Add(new Vector2(a, 1));
                f.uv.Add(new Vector2(b, 1));
                f.uv.Add(new Vector2(b, 0));
                f.t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
        }

        public Mesh ToMesh(string name, out Material[] mats)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var c = new List<Color>();
            var subs = new List<int[]>();
            foreach (var m in order)
            {
                var b = bufs[m];
                int o = v.Count;
                v.AddRange(b.v);
                n.AddRange(b.n);
                uv.AddRange(b.uv);
                c.AddRange(b.c);
                var t = b.t.ToArray();
                for (int i = 0; i < t.Length; i++) t[i] += o;
                subs.Add(t);
            }
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetColors(c);
            mesh.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateBounds();
            mats = order.ToArray();
            const string dir = "Assets/Art/Meshes";
            Directory.CreateDirectory(dir);
            string path = $"{dir}/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        public GameObject Emit(string name, Transform parent, bool isStatic = true, bool shadows = true)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = ToMesh(name, out var mats);
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (isStatic)
                GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return g;
        }
    }

    public static class Mats
    {
        const string Dir = "Assets/Art/Materials";

        public static Texture2D Tex(string n)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Textures/{n}.png");
            if (!t) Debug.LogError("Missing texture " + n);
            return t;
        }

        public static Material Get(string name, string shader, string tex = null, Color? col = null, System.Action<Material> more = null)
        {
            Directory.CreateDirectory(Dir);
            string p = $"{Dir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            var s = Shader.Find(shader);
            if (!s) Debug.LogError("Missing shader " + shader);
            if (!m)
            {
                m = new Material(s);
                AssetDatabase.CreateAsset(m, p);
            }
            else m.shader = s;
            if (tex != null) m.SetTexture("_BaseMap", Tex(tex));
            m.SetColor("_BaseColor", col ?? Color.white);
            m.enableInstancing = true;
            more?.Invoke(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Toon(string name, string tex = null, Color? col = null, float world = 0, float glow = 0, float gloss = 0,
            bool twoSided = false) => Get(name, "Street/Toon", tex, col, m =>
        {
            m.SetFloat("_WorldUV", world);
            m.SetFloat("_Glow", glow);
            m.SetFloat("_Gloss", gloss);
            m.SetFloat("_Cull", twoSided ? 0 : 2);
            m.SetFloat("_NightGlow", Lit(name));
        });
        /// What shines after sunset.
        static readonly (string start, float glow)[] night =
        {
            ("Goods", 0.75f),
            ("Window0", 0.35f),
            ("Window1", 0.75f),
            ("SignH", 0.35f),
            ("SignV", 0.75f),
            ("Lantern", 1.35f),
            ("StoneLamp", 0.9f),
            ("Vending", 1.0f),
            ("LampGlow", 1),
            ("Yatai", 0.65f),
            ("Arch", 0.7f),
            ("Stall", 0.4f),
            ("Harbor", 0.4f),
            ("Dir", 0.25f),
            ("Poster", 0.2f),
            ("Noren", 0.2f),
            ("Train", 0.45f),
            ("Sale", 0.35f),
            ("Bib", 0.12f)
        };

        static float Lit(string name)
        {
            foreach (var (s, g) in night)
                if (name.StartsWith(s)) return g;
            return 0;
        }

        public static Material Leaf(string name, string tex, Color light, Color deep, float wind) =>
            Get(name, "Street/Foliage", tex, light, m =>
        {
            m.SetColor("_DeepColor", deep);
            m.SetFloat("_Wind", wind);
        });
        public static Material Paint => Toon("Paint");
        public static Material PaintGloss => Toon("PaintGloss", null, null, 0, 0, 0.35f);
    }
}
