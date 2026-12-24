using System.Collections.Generic;
using UnityEngine;
using static Street.EditorTools.Kit;

namespace Street.EditorTools
{
    /// Everything that comes out of the storeroom (Stock) during a fight. One function per thing; add a line to All() and it can be made by name.
    public static partial class Models
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Material P => Mats.Paint;
        static Material G => Mats.PaintGloss;
        static readonly Color White = C(0xFBF8F0), Nori = C(0x1F2A24), Red = C(0xD8372B), Gold = C(0xF2B632), Steel = C(0xB9C4CF),
            Dark = C(0x2A2F38), Wood = C(0xB4794A), Pink = C(0xF7B2C6), Leaf = C(0x69A84F), Orange = C(0xF07C3C), Ink = C(0x23202B);

        static Transform Point(string n, Transform p, Vector3 at)
        {
            var t = new GameObject(n).transform;
            t.SetParent(p, false);
            t.localPosition = at;
            return t;
        }

        static GameObject Done(Kit k, string name) => k.Emit(name, null, false);

        static GameObject Root(string name) => new GameObject(name);

        /// A body she can kick, lift and throw.
        static GameObject Solid(GameObject g, float mass, Vector3 center, Vector3 size)
        {
            foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.layer = Layers.Debris;
            var c = g.AddComponent<BoxCollider>();
            c.center = center;
            c.size = size;
            var r = g.AddComponent<Rigidbody>();
            r.mass = mass;
            r.centerOfMass = center;
            return g;
        }

        /// A flat outline with thickness, facing ±X... or whatever M says. Points go round once.
        static void Slab(Kit k, Material m, Vector2[] o, float half, Color c, Color? rim = null)
        {
            Vector2 mid = Vector2.zero;
            foreach (var p in o) mid += p / o.Length;
            for (int i = 0; i < o.Length; i++)
            {
                Vector2 a = o[i], b = o[(i + 1) % o.Length];
                Vector3 A(Vector2 q, float s) => V(q.x, q.y, s * half);
                k.Vert4(m, A(mid, 1), A(b, 1), A(b, 1), A(a, 1), c, Vector2.zero, Vector2.one, Vector3.forward);
                k.Vert4(m, A(mid, 1), A(a, 1), A(a, 1), A(b, 1), c, Vector2.zero, Vector2.one, Vector3.forward);
                k.Vert4(m, A(mid, -1), A(a, -1), A(a, -1), A(b, -1), c, Vector2.zero, Vector2.one, Vector3.back);
                k.Vert4(m, A(mid, -1), A(b, -1), A(b, -1), A(a, -1), c, Vector2.zero, Vector2.one, Vector3.back);
                Vector3 n = Vector3.Cross(A(b, 1) - A(a, 1), Vector3.forward).normalized;
                k.Vert4(m, A(a, -1), A(b, -1), A(b, 1), A(a, 1), rim ?? c, Vector2.zero, Vector2.one, n);
                k.Vert4(m, A(a, 1), A(b, 1), A(b, -1), A(a, -1), rim ?? c, Vector2.zero, Vector2.one, n);
            }
        }

        static Vector2[] Triangle(float r, float round)
        {
            var l = new List<Vector2>();
            for (int i = 0; i < 3; i++)
            {
                float a = 90 + i * 120;
                Vector2 c = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * (r - round);
                for (int j = -3; j <= 3; j++)
                {
                    float b = (a + j * 20) * Mathf.Deg2Rad;
                    l.Add(c + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * round);
                }
            }
            return l.ToArray();
        }

        // ---- lunch
        static GameObject Onigiri(string name, Color rice, Color band)
        {
            var k = new Kit();
            var o = Triangle(0.058f, 0.024f);
            for (int i = 0; i < 4; i++)
            {
                float s = 1 - 0.035f * i * i;
                var q = new Vector2[o.Length];
                for (int j = 0; j < o.Length; j++) q[j] = o[j] * s;
                Slab(k, P, q, 0.016f + 0.006f * i, rice);
            }
            k.Soft(P, V(0, -0.022f, 0), V(0.046f, 0.040f, 0.074f), 0.006f, band);
            return Done(k, name);
        }

        static GameObject Wasabi()
        {
            var g = Root("Wasabi");
            var k = new Kit();
            k.Ball(G, V(0, 0, 0), V(0.050f, 0.044f, 0.050f), C(0x8CCB45), 14, 10);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, h = -0.03f + 0.008f * i;
                k.Ball(G, V(Mathf.Cos(a) * 0.042f, h, Mathf.Sin(a) * 0.042f), Vector3.one * 0.014f, C(0x79B838), 8, 6);
            }
            k.Tube(P, V(0, 0.036f, 0), V(0.006f, 0.060f, 0.004f), 0.012f, 0.002f, 8, C(0xA8E060));
            k.Ring(P, V(0, -0.008f, 0), Vector3.up, 0.050f, 0.006f, Nori, 18);
            k.Emit("St Wasabi", g.transform, false);
            return g;
        }

        static GameObject Mochi()
        {
            var g = Root("Mochi");
            var k = new Kit();
            k.Ball(G, V(0, -0.010f, 0), V(0.056f, 0.040f, 0.056f), Pink, 16, 10);
            k.Ball(G, V(0, 0.030f, 0), V(0.036f, 0.026f, 0.036f), White, 14, 9);
            k.Ball(G, V(0, 0.060f, 0), V(0.014f, 0.013f, 0.014f), Orange, 10, 8);
            foreach (int s in new[] { -1, 1 })
            {
                k.Ball(P, V(s * 0.016f, 0.032f, 0.033f), Vector3.one * 0.004f, Ink, 6, 5);
                k.Ball(P, V(s * 0.024f, 0.024f, 0.031f), V(0.005f, 0.003f, 0.003f), C(0xFF8FA6), 6, 5);
            }
            k.Emit("St Mochi", g.transform, false);
            return g;
        }

        /// Seventeen centimetres of good fortune. The right paw is separate: it waves.
        static GameObject Cat()
        {
            var g = Root("Cat");
            var k = new Kit();
            k.Ball(G, V(0, 0.045f, 0), V(0.046f, 0.050f, 0.040f), White, 16, 12);
            k.Ball(G, V(0, 0.112f, 0.004f), V(0.044f, 0.038f, 0.038f), White, 16, 12);
            foreach (int s in new[] { -1, 1 })
            {
                k.Tube(G, V(s * 0.026f, 0.138f, 0), V(s * 0.034f, 0.166f, 0), 0.014f, 0.002f, 8, s > 0 ? White : Orange);
                k.Tube(P, V(s * 0.0265f, 0.140f, 0.006f), V(s * 0.0325f, 0.160f, 0.005f), 0.008f, 0.001f, 6, C(0xFF9AB0));
                k.Ball(P, V(s * 0.016f, 0.118f, 0.036f), V(0.0065f, 0.008f, 0.004f), Ink, 8, 6);
                k.Ball(P, V(s * 0.0145f, 0.121f, 0.0395f), Vector3.one * 0.002f, Color.white, 6, 4);
                k.Ball(P, V(s * 0.027f, 0.104f, 0.033f), V(0.006f, 0.004f, 0.003f), C(0xFF9AB0), 8, 5);
                for (int i = -1; i <= 1; i++)
                    k.Tube(P, V(s * 0.020f, 0.106f + i * 0.003f, 0.038f), V(s * 0.052f, 0.107f + i * 0.007f, 0.030f), 0.0007f, 0.0005f,
                        4, Ink);
                k.Ball(G, V(s * 0.026f, 0.010f, 0.024f), V(0.017f, 0.012f, 0.024f), White, 10, 7);
            }
            k.Ball(P, V(0, 0.109f, 0.0415f), V(0.004f, 0.003f, 0.003f), C(0xE85B74), 8, 5);
            k.Ball(G, V(-0.02f, 0.146f, -0.004f), V(0.020f, 0.008f, 0.020f), Orange, 10, 6);
            k.Ring(P, V(0, 0.080f, 0.002f), Vector3.up, 0.036f, 0.005f, Red, 18);
            k.Ball(G, V(0, 0.074f, 0.040f), Vector3.one * 0.009f, Gold, 10, 8);
            // The coin says ten million. It always does.
            k.Soft(G, V(0.010f, 0.042f, 0.043f), V(0.026f, 0.048f, 0.006f), 0.003f, Gold);
            k.Tube(G, V(-0.030f, 0.062f, 0.018f), V(-0.006f, 0.048f, 0.044f), 0.011f, 0.011f, 8, White);
            k.Emit("St Cat", g.transform, false);
            var paw = Point("Paw", g.transform, V(0.040f, 0.074f, 0.006f));
            var q = new Kit();
            q.Tube(G, V(0, 0, 0), V(0.012f, 0.066f, 0.006f), 0.011f, 0.012f, 10, White);
            q.Ball(G, V(0.012f, 0.072f, 0.010f), V(0.014f, 0.014f, 0.015f), White, 10, 8);
            q.Ball(P, V(0.012f, 0.072f, 0.024f), V(0.006f, 0.006f, 0.002f), C(0xFF9AB0), 8, 5);
            q.Emit("St Cat paw", paw, false);
            return g;
        }

        /// Radius 1, a centimetre or three thick.
        static GameObject Puddle()
        {
            var k = new Kit();
            var r = new System.Random(3);
            k.Ball(G, Vector3.zero, V(0.86f, 0.045f, 0.86f), White, 26, 6);
            for (int i = 0; i < 11; i++)
            {
                float a = i * 0.571f + (float)r.NextDouble() * 0.2f, d = 0.72f + 0.16f * (float)r.NextDouble(),
                    s = 0.16f + 0.10f * (float)r.NextDouble();
                k.Ball(G, V(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d), V(s, 0.04f, s), i % 3 == 0 ? Pink : White, 12, 5);
            }
            var g = k.Emit("Puddle", null, false, false);
            return g;
        }

        static GameObject Broth()
        {
            var k = new Kit();
            var r = new System.Random(8);
            float F(float a, float b) => a + (float)r.NextDouble() * (b - a);
            Color soup = C(0xD98A3D), deep = C(0xC87430), noodle = C(0xF7DE9A);
            k.Ball(G, Vector3.zero, V(0.88f, 0.022f, 0.88f), soup, 28, 5);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 0.524f + F(0, 0.2f), d = F(0.70f, 0.88f), s = F(0.13f, 0.26f);
                k.Ball(G, V(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d), V(s, 0.02f, s), i % 2 == 0 ? soup : deep, 12, 5);
            }
            for (int i = 0; i < 26; i++)
            {
                float x = F(-0.6f, 0.6f), z = F(-0.6f, 0.6f), h = F(0, 6.28f);
                Vector3 p = V(x, 0.024f, z);
                for (int j = 0; j < 7; j++)
                {
                    h += F(-0.9f, 0.9f);
                    var q = p + V(Mathf.Cos(h) * 0.07f, 0, Mathf.Sin(h) * 0.07f);
                    k.Tube(G, p, q, 0.008f, 0.008f, 5, noodle, false);
                    p = q;
                }
            }
            for (int i = 0; i < 5; i++)
            {
                Vector3 c = V(F(-0.5f, 0.5f), 0.03f, F(-0.5f, 0.5f));
                if (i < 3)
                {
                    k.Tube(P, c, c + Vector3.up * 0.008f, 0.055f, 0.055f, 12, White);
                    k.Ring(P, c + Vector3.up * 0.010f, Vector3.up, 0.026f, 0.005f, C(0xF2799B), 12);
                }
                else
                {
                    k.Ball(G, c, V(0.055f, 0.016f, 0.042f), White, 12, 6);
                    k.Ball(G, c + Vector3.up * 0.007f, V(0.026f, 0.014f, 0.026f), C(0xF5A623), 10, 6);
                }
            }
            k.Box(P, V(0.2f, 0.028f, -0.35f), V(0.16f, 0.004f, 0.11f), Nori, Quaternion.Euler(0, 24, 3));
            return k.Emit("Broth", null, false, false);
        }

        // ---- traps
        static GameObject Trap(GameObject g, Trap.What w, Transform body, float mass, Vector3 center, Vector3 size)
        {
            Solid(g, mass, center, size);
            var t = g.AddComponent<Trap>();
            t.what = w;
            t.body = body;
            return g;
        }

        static GameObject Ramen()
        {
            var g = Root("Ramen");
            var k = new Kit();
            k.Tube(G, V(0, 0.02f, 0), V(0, 0.40f, 0), 0.215f, 0.225f, 22, Steel);
            k.Ring(G, V(0, 0.40f, 0), Vector3.up, 0.225f, 0.013f, C(0xDDE5EC), 22);
            k.Ring(G, V(0, 0.09f, 0), Vector3.up, 0.219f, 0.006f, C(0x8E9AA6), 22);
            foreach (int s in new[] { -1, 1 }) k.Ring(G, V(s * 0.245f, 0.32f, 0), Vector3.right, 0.045f, 0.010f, Dark, 12);
            k.Tube(P, V(0, 0.372f, 0), V(0, 0.378f, 0), 0.212f, 0.212f, 20, C(0xD98A3D));
            var r = new System.Random(5);
            for (int i = 0; i < 12; i++)
            {
                float a = (float)r.NextDouble() * 6.28f, d = 0.16f * (float)r.NextDouble();
                k.Ring(G, V(Mathf.Cos(a) * d, 0.385f, Mathf.Sin(a) * d), Vector3.up, 0.035f, 0.007f, C(0xF7DE9A), 9);
            }
            k.Tube(P, V(0.07f, 0.38f, 0.05f), V(0.07f, 0.392f, 0.05f), 0.045f, 0.045f, 12, White);
            k.Ring(P, V(0.07f, 0.394f, 0.05f), Vector3.up, 0.022f, 0.005f, C(0xF2799B), 10);
            k.Tube(G, V(-0.05f, 0.37f, -0.06f), V(-0.20f, 0.62f, -0.14f), 0.010f, 0.012f, 8, Wood);
            k.Box(P, V(0, 0.22f, 0.222f), V(0.17f, 0.17f, 0.010f), Red);
            Glyph(k, P, "麺", V(0, 0.22f, 0.229f), Quaternion.identity, 0.135f, White);
            k.Emit("St Ramen", g.transform, false);
            return Trap(g, Street.Trap.What.Ramen, null, 8, V(0, 0.21f, 0), V(0.42f, 0.42f, 0.42f));
        }

        static GameObject Fugu()
        {
            var g = Root("Fugu");
            var b = Point("Body", g.transform, V(0, 0.15f, 0));
            var k = new Kit();
            Color back = C(0x8D8652), belly = C(0xFFF6DE);
            k.Ball(G, V(0, 0, 0), V(0.150f, 0.132f, 0.165f), back, 20, 14);
            k.Ball(G, V(0, -0.022f, 0.004f), V(0.146f, 0.122f, 0.162f), belly, 20, 14);
            for (int i = 0; i < 46; i++)
            {
                float y = 1 - (i + 0.5f) / 46 * 2, a = i * 2.39996f, r = Mathf.Sqrt(1 - y * y);
                var n = V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                if (n.z > 0.75f) continue;
                Vector3 p = Vector3.Scale(n, V(0.146f, 0.128f, 0.160f));
                k.Tube(P, p, p + n * 0.038f, 0.008f, 0.0008f, 5, y > 0 ? C(0xD8CF95) : White);
            }
            foreach (int s in new[] { -1, 1 })
            {
                k.Ball(G, V(s * 0.082f, 0.052f, 0.112f), Vector3.one * 0.032f, Color.white, 12, 9);
                k.Ball(P, V(s * 0.090f, 0.052f, 0.138f), Vector3.one * 0.014f, Ink, 8, 7);
                k.Tube(P, V(s * 0.055f, 0.100f, 0.128f), V(s * 0.108f, 0.082f, 0.118f), 0.006f, 0.005f, 5, Ink);   // it has an opinion
                k.M = Matrix4x4.TRS(V(s * 0.150f, -0.01f, 0), Quaternion.Euler(0, 90, s * 24), Vector3.one);
                Slab(k, P, new[] { new Vector2(-0.03f, 0), new Vector2(-0.05f, 0.07f * s), new Vector2(0.02f, 0.085f * s),
                    new Vector2(0.035f, 0) }, 0.004f, C(0xE9C46A));
                k.M = Matrix4x4.identity;
            }
            k.Ring(P, V(0, -0.012f, 0.164f), Vector3.forward, 0.020f, 0.009f, C(0xF08F9E), 12);
            k.M = Matrix4x4.TRS(V(0, 0.01f, -0.16f), Quaternion.Euler(0, 90, 0), Vector3.one);
            Slab(k, P, new[]
            {
                new Vector2(0, 0.02f),
                new Vector2(0.09f, 0.07f),
                new Vector2(0.075f, 0),
                new Vector2(0.09f, -0.06f),
                new Vector2(0, -0.02f)
            }, 0.004f, C(0xE9C46A));
            k.M = Matrix4x4.identity;
            k.Emit("St Fugu", b, false);
            return Trap(g, Street.Trap.What.Fugu, b, 3, V(0, 0.15f, 0), V(0.28f, 0.27f, 0.30f));
        }

        static void Shell(Kit k, Vector3 at, Quaternion q, float s, Color c)
        {
            var was = k.M;
            k.M = was * Matrix4x4.TRS(at, q, Vector3.one * s);
            k.Tube(P, V(0, 0, -0.07f), V(0, 0, 0.07f), 0.030f, 0.030f, 12, c);
            k.Tube(P, V(0, 0, 0.07f), V(0, 0, 0.13f), 0.034f, 0.002f, 12, Gold);
            foreach (float z in new[] { -0.05f, 0, 0.05f })
                k.Tube(P, V(0, 0, z), V(0, 0, z + 0.012f), 0.0312f, 0.0312f, 12, White);
            k.Tube(P, V(0.024f, 0.012f, 0.02f), V(0.024f, 0.012f, -0.24f), 0.005f, 0.005f, 5, Wood);
            k.M = was;
        }

        static GameObject Rocket()
        {
            var k = new Kit();
            Shell(k, Vector3.zero, Quaternion.identity, 1, Red);
            return Done(k, "Rocket");
        }

        static GameObject Rockets()
        {
            var g = Root("Rockets");
            var k = new Kit();
            for (int i = 0; i < 3; i++)
                foreach (int s in new[] { -1, 1 })
                {
                    k.Soft(P, V(0, 0.05f + i * 0.095f, s * 0.19f), V(0.56f, 0.085f, 0.022f), 0.005f, Wood);
                    k.Soft(P, V(s * 0.27f, 0.05f + i * 0.095f, 0), V(0.022f, 0.085f, 0.38f), 0.005f, C(0xA66C40));
                }
            k.Box(P, V(0, 0.02f, 0), V(0.53f, 0.02f, 0.36f), C(0x8F5B34));
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 }) k.Box(P, V(x * 0.262f, 0.15f, z * 0.182f), V(0.04f, 0.31f, 0.04f), C(0x8F5B34));
            var c = new[] { Red, C(0x3E8FD8), C(0xE98BC0), C(0x57B26A), Orange };
            for (int i = 0; i < 10; i++)
                Shell(k, V(-0.19f + i % 5 * 0.095f, 0.30f, i < 5 ? -0.08f : 0.08f), Quaternion.Euler(-90 + i * 37 % 14 - 7, i * 53, 0),
                    1.15f, c[i % 5]);
            k.Box(P, V(0, 0.155f, 0.203f), V(0.30f, 0.17f, 0.006f), White);
            Glyph(k, P, "花", V(-0.07f, 0.155f, 0.208f), Quaternion.identity, 0.12f, Red);
            Glyph(k, P, "火", V(0.07f, 0.155f, 0.208f), Quaternion.identity, 0.12f, Red);
            k.Emit("St Rockets", g.transform, false);
            return Trap(g, Street.Trap.What.Fireworks, null, 9, V(0, 0.16f, 0), V(0.56f, 0.32f, 0.40f));
        }

        // ---- strange parts
        static GameObject Koi()
        {
            var k = new Kit();
            Color a = C(0xF46A2E);
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f, z = 0.16f - 0.36f * t, r = 0.062f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.22f, 0.93f, t));
                float t2 = (i + 1) / 8f, r2 = 0.062f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.22f, 0.93f, Mathf.Min(1, t2)));
                if (i < 8) k.Tube(G, V(0, 0, z), V(0, 0, z - 0.045f), r, r2, 14, i == 1 || i == 2 || i == 5 ? a : White, false);
            }
            k.Ball(G, V(0, 0, 0.155f), V(0.040f, 0.038f, 0.040f), a, 12, 9);
            foreach (int s in new[] { -1, 1 })
            {
                k.Ball(P, V(s * 0.033f, 0.014f, 0.172f), Vector3.one * 0.010f, Color.white, 8, 6);
                k.Ball(P, V(s * 0.038f, 0.014f, 0.178f), Vector3.one * 0.006f, Ink, 6, 5);
                k.Tube(P, V(s * 0.012f, -0.022f, 0.186f), V(s * 0.036f, -0.045f, 0.190f), 0.0022f, 0.001f, 4, Gold);
                k.M = Matrix4x4.TRS(V(s * 0.045f, -0.02f, 0.06f), Quaternion.Euler(90, 0, s * 30), Vector3.one);
                Slab(k, P, new[] { new Vector2(0, 0.02f), new Vector2(s * 0.085f, -0.03f), new Vector2(s * 0.05f, -0.06f),
                    new Vector2(0, -0.025f) }, 0.002f, C(0xFFD0B0));
                k.M = Matrix4x4.identity;
            }
            k.M = Matrix4x4.TRS(V(0, 0, -0.19f), Quaternion.Euler(0, 90, 0), Vector3.one);
            Slab(k, P, new[]
            {
                new Vector2(0, 0.014f),
                new Vector2(0.13f, 0.085f),
                new Vector2(0.085f, 0),
                new Vector2(0.13f, -0.085f),
                new Vector2(0, -0.014f)
            }, 0.002f, a);
            k.M = Matrix4x4.TRS(V(0, 0.05f, 0.02f), Quaternion.Euler(0, 90, 0), Vector3.one);
            Slab(k, P, new[] { new Vector2(-0.05f, 0), new Vector2(0, 0.045f), new Vector2(0.08f, 0.020f),
                new Vector2(0.09f, -0.01f) }, 0.002f, a);
            k.M = Matrix4x4.identity;
            return Done(k, "Koi");
        }

        static GameObject Shard()
        {
            var k = new Kit();
            Slab(k, G, new[]
            {
                new Vector2(-0.008f, 0),
                new Vector2(-0.004f, 0.030f),
                new Vector2(0.003f, 0.042f),
                new Vector2(0.010f, 0.012f),
                new Vector2(0.007f, 0)
            }, 0.0022f, White, C(0x3E6FB8));
            return Done(k, "Shard");
        }

        static GameObject Superball()
        {
            var k = new Kit();
            k.Ball(G, Vector3.zero, Vector3.one * 0.011f, C(0x5BE3B8), 10, 8);
            k.Ring(G, Vector3.zero, V(1, 1, 0), 0.0100f, 0.0022f, C(0xFF7FB0), 12);
            return Done(k, "Ball");
        }

        static GameObject Tooth()
        {
            var k = new Kit();
            k.Box(G, Vector3.zero, V(0.012f, 0.006f, 0.024f), Dark);
            k.Tube(G, V(0, -0.002f, -0.006f), V(0, -0.018f, 0.010f), 0.006f, 0.001f, 4, C(0xE8EEF4));
            return Done(k, "Tooth");
        }

        /// The bayonet: a round blade on an arm under the muzzle, +Z ahead. "Disc" turns about X.
        static GameObject Saw()
        {
            var g = Root("Saw");
            var k = new Kit();
            k.Soft(G, V(0, 0.004f, -0.02f), V(0.018f, 0.026f, 0.14f), 0.005f, C(0xE4572E));
            k.Tube(G, V(-0.016f, 0, 0.055f), V(0.016f, 0, 0.055f), 0.016f, 0.016f, 12, Dark);
            k.Soft(G, V(0, 0.034f, 0.045f), V(0.026f, 0.014f, 0.10f), 0.005f, C(0xE4572E));
            k.Emit("St Saw", g.transform, false);
            var d = Point("Disc", g.transform, V(0, 0, 0.055f));
            var q = new Kit();
            q.Tube(G, V(-0.003f, 0, 0), V(0.003f, 0, 0), 0.052f, 0.052f, 20, C(0xD4DDE6));
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * 6.2832f, b = a + 0.30f;
                Vector3 p = V(0, Mathf.Cos(a) * 0.050f, Mathf.Sin(a) * 0.050f), r = V(0, Mathf.Cos(b) * 0.070f, Mathf.Sin(b) * 0.070f);
                q.Tube(G, p, r, 0.0105f, 0.001f, 4, White);
            }
            q.Tube(G, V(-0.006f, 0, 0), V(0.006f, 0, 0), 0.015f, 0.015f, 10, C(0xE4572E));
            q.Emit("St Saw disc", d, false);
            return g;
        }

        /// The hungry magazine: two rows of teeth opening forward, +Z.
        static GameObject Jaw()
        {
            var g = Root("Jaw");
            Color skin = C(0x8E4FC2), lip = C(0xC94F7C);
            foreach (bool up in new[] { true, false })
            {
                var t = Point(up ? "Top" : "Bottom", g.transform, V(0, 0, -0.03f));
                float s = up ? 1 : -1;
                var k = new Kit();
                k.Ball(G, V(0, s * 0.020f, 0.040f), V(0.034f, 0.022f, 0.052f), skin, 14, 9);
                k.Ball(G, V(0, s * 0.006f, 0.042f), V(0.030f, 0.008f, 0.048f), lip, 14, 6);
                for (int i = 0; i < 9; i++)
                {
                    float a = Mathf.Lerp(-100, 100, i / 8f) * Mathf.Deg2Rad;
                    Vector3 p = V(Mathf.Sin(a) * 0.029f, s * 0.006f, 0.040f + Mathf.Cos(a) * 0.046f);
                    k.Tube(G, p, p + V(0, -s * (i % 2 == 0 ? 0.020f : 0.014f), 0), 0.0055f, 0.0006f, 5, White);
                }
                if (up)
                    foreach (int e in new[] { -1, 1 })
                    {
                        k.Ball(G, V(e * 0.018f, 0.040f, 0.040f), Vector3.one * 0.012f, Color.white, 10, 8);
                        k.Ball(P, V(e * 0.019f, 0.043f, 0.050f), Vector3.one * 0.005f, Ink, 6, 5);
                    }
                else k.Tube(G, V(0, 0.002f, 0.02f), V(0, 0.006f, 0.098f), 0.012f, 0.008f, 8, C(0xF0607F));
                k.Emit("St Jaw " + (up ? "top" : "bottom"), t, false);
            }
            return g;
        }

        // ---- evolved shells: same origin as the weapon they cover
        static GameObject Hanko()
        {
            var k = new Kit();
            Color lacquer = C(0xC22A2E), deep = C(0x8E1A22);
            k.Soft(G, V(0, 0.050f, 0.085f), V(0.050f, 0.054f, 0.20f), 0.012f, lacquer);
            k.Tube(G, V(0, 0.050f, 0.18f), V(0, 0.050f, 0.27f), 0.030f, 0.048f, 24, lacquer);
            k.Tube(G, V(0, 0.050f, 0.27f), V(0, 0.050f, 0.300f), 0.052f, 0.052f, 24, Gold);
            k.Tube(P, V(0, 0.050f, 0.300f), V(0, 0.050f, 0.306f), 0.047f, 0.047f, 24, White);
            k.Ring(P, V(0, 0.050f, 0.307f), Vector3.forward, 0.040f, 0.004f, Red, 24);
            Glyph(k, P, "印", V(0, 0.050f, 0.309f), Quaternion.identity, 0.052f, Red);
            for (int i = 0; i < 3; i++) k.Ring(G, V(0, 0.050f, 0.03f + i * 0.05f), Vector3.forward, 0.036f, 0.004f, Gold, 18);
            k.Soft(G, V(0, 0.088f, 0.03f), V(0.020f, 0.024f, 0.06f), 0.006f, deep);
            for (int i = 0; i < 3; i++)
                k.Tube(P, V(0, 0.02f, -0.02f), V(-0.02f + i * 0.02f, -0.10f - 0.02f * i, -0.06f), 0.003f, 0.002f, 5, Gold);
            return Done(k, "Hanko");
        }

        static GameObject Dragon()
        {
            var k = new Kit();
            Color jade = C(0x2E9E7A), light = C(0x8FE0B0);
            for (int i = 0; i < 9; i++)
            {
                float z = 0.30f + i * 0.052f, r = 0.036f + 0.004f * Mathf.Sin(i * 1.3f);
                k.Tube(G, V(0, 0.016f, z), V(0, 0.016f, z + 0.050f), r * 1.12f, r * 0.92f, 12, i % 2 == 0 ? jade : C(0x268A6A));
                k.Tube(G, V(0, 0.046f, z + 0.01f), V(0, 0.082f, z - 0.012f), 0.012f, 0.001f, 5, Gold);
            }
            // Head: jaws open around the muzzle.
            k.Soft(G, V(0, 0.050f, 0.83f), V(0.094f, 0.044f, 0.17f), 0.016f, jade);
            k.Soft(G, V(0, 0.062f, 0.935f), V(0.066f, 0.030f, 0.07f), 0.012f, jade);
            k.M = Matrix4x4.TRS(V(0, -0.016f, 0.79f), Quaternion.Euler(20, 0, 0), Vector3.one);
            k.Soft(G, V(0, -0.012f, 0.065f), V(0.074f, 0.024f, 0.15f), 0.010f, jade);
            for (int i = 0; i < 5; i++)
                foreach (int s in new[] { -1, 1 })
                    k.Tube(G, V(s * 0.030f, 0, 0.03f + i * 0.024f), V(s * 0.030f, 0.022f, 0.032f + i * 0.024f), 0.006f, 0.001f, 5, White);
            k.Box(G, V(0, 0.006f, 0.06f), V(0.034f, 0.010f, 0.12f), C(0xE85B74));
            k.M = Matrix4x4.identity;
            for (int i = 0; i < 5; i++)
                foreach (int s in new[] { -1, 1 })
                    k.Tube(G, V(s * 0.036f, 0.032f, 0.85f + i * 0.024f), V(s * 0.036f, 0.008f, 0.852f + i * 0.024f), 0.006f, 0.001f, 5,
                        White);
            foreach (int s in new[] { -1, 1 })
            {
                k.Ball(G, V(s * 0.040f, 0.082f, 0.86f), Vector3.one * 0.017f, C(0xFFE066), 12, 8);
                k.Ball(P, V(s * 0.044f, 0.084f, 0.873f), V(0.005f, 0.010f, 0.005f), Ink, 6, 6);
                Vector3 p = V(s * 0.030f, 0.080f, 0.78f);
                foreach (var q in new[] { V(s * 0.055f, 0.125f, 0.72f), V(s * 0.050f, 0.155f, 0.66f) })
                {
                    k.Tube(G, p, q, 0.011f, 0.007f, 6, Gold);
                    p = q;
                }
                k.Tube(G, V(s * 0.055f, 0.125f, 0.72f), V(s * 0.088f, 0.150f, 0.71f), 0.007f, 0.002f, 5, Gold);
                p = V(s * 0.030f, 0.060f, 0.96f);
                for (int i = 0; i < 6; i++)
                {
                    var q = p + V(s * 0.022f, 0.018f * Mathf.Sin(i * 1.4f), -0.028f + 0.01f * i);
                    k.Tube(P, p, q, 0.0035f, 0.003f, 5, light);
                    p = q;
                }
                for (int i = 0; i < 4; i++)
                    k.Tube(P, V(s * 0.046f, 0.05f - i * 0.012f, 0.765f), V(s * 0.080f, 0.06f - i * 0.022f, 0.69f), 0.009f, 0.001f, 5,
                        C(0xE4572E));
                k.Ball(P, V(s * 0.014f, 0.080f, 0.965f), Vector3.one * 0.007f, Ink, 6, 5);
            }
            return Done(k, "Dragon");
        }

        /// Cross-section of the nose of a bullet train, z from 0 (tip) to 1.
        static void Nose(Kit k, Vector3 tip, float len, float w, float h, Color body)
        {
            const int n = 9;
            Vector3 c0 = tip;
            float r0 = 0.12f;
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n, r = Mathf.Sqrt(t) * 0.9f + 0.1f * t;
                var was = k.M;
                k.M = was * Matrix4x4.TRS(tip, Quaternion.identity, V(w, h, len));
                k.Tube(G, V(0, 0.5f * r0 - 0.5f, -(i - 1) / (float)n), V(0, 0.5f * r - 0.5f, -t), 0.5f * r0, 0.5f * r, 18, body, i == 1);
                k.M = was;
                r0 = r;
            }
        }

        static GameObject Shinkansen()
        {
            var k = new Kit();
            Color blue = C(0x2466C0);
            // The nose looks ahead under the barrel, the cars are the handguard.
            Nose(k, V(0, 0.052f, 0.90f), 0.24f, 0.092f, 0.092f, White);
            k.Soft(G, V(0, 0.006f, 0.53f), V(0.090f, 0.090f, 0.28f), 0.020f, White);
            foreach (int s in new[] { -1, 1 })
            {
                k.Box(G, V(s * 0.0455f, -0.010f, 0.55f), V(0.003f, 0.012f, 0.34f), blue);
                for (int i = 0; i < 7; i++)
                    k.Soft(G, V(s * 0.0455f, 0.018f, 0.42f + i * 0.036f), V(0.004f, 0.018f, 0.022f), 0.002f, C(0x27394F));
                k.Ball(G, V(s * 0.030f, -0.004f, 0.845f), V(0.008f, 0.006f, 0.016f), C(0xFFF3B0), 8, 6);
            }
            k.Ball(G, V(0, 0.040f, 0.765f), V(0.028f, 0.012f, 0.045f), C(0x27394F), 12, 8);
            k.Tube(P, V(0, 0.052f, 0.47f), V(0, 0.085f, 0.50f), 0.003f, 0.003f, 5, Dark);
            k.Tube(P, V(0, 0.085f, 0.50f), V(0, 0.105f, 0.47f), 0.003f, 0.003f, 5, Dark);
            k.Box(P, V(0, 0.106f, 0.47f), V(0.07f, 0.004f, 0.008f), Dark);
            return Done(k, "Shinkansen");
        }

        /// Origin = between the rails under the nose.
        static GameObject Express()
        {
            var k = new Kit();
            Color blue = C(0x2466C0);
            Nose(k, V(0, 0.30f, 0.55f), 0.42f, 0.36f, 0.30f, White);
            for (int c = 0; c < 4; c++)
            {
                float z = -0.18f - c * 0.62f;
                k.Soft(G, V(0, 0.15f, z), V(0.36f, 0.30f, 0.60f), 0.06f, White);
                foreach (int s in new[] { -1, 1 })
                {
                    k.Box(G, V(s * 0.181f, 0.10f, z), V(0.006f, 0.035f, 0.60f), blue);
                    for (int i = 0; i < 5; i++)
                        k.Soft(G, V(s * 0.181f, 0.19f, z - 0.22f + i * 0.11f), V(0.008f, 0.06f, 0.07f), 0.004f, C(0x27394F));
                }
            }
            k.Ball(G, V(0, 0.24f, 0.24f), V(0.10f, 0.045f, 0.12f), C(0x27394F), 12, 8);
            foreach (int s in new[] { -1, 1 }) k.Ball(G, V(s * 0.09f, 0.08f, 0.44f), V(0.03f, 0.02f, 0.05f), C(0xFFF3B0), 8, 6);
            return Done(k, "Express");
        }

        /// Held by the tail: origin = hilt, +Z = nose.
        static GameObject Tuna()
        {
            var k = new Kit();
            Color back = C(0x2C4C7C), belly = C(0xDCE8F2), ice = C(0xCFF3FF);
            float R(float t) => t < 0.12f ? 0.020f : 0.105f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(Mathf.InverseLerp(0.06f, 1.08f,
                t))), 0.8f);
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n, b = (i + 1f) / n, z0 = 0.10f + 0.86f * a, z1 = 0.10f + 0.86f * b;
                var was = k.M;
                k.M = Matrix4x4.Scale(V(0.62f, 1, 1));
                k.Tube(G, V(0, 0.006f, z0), V(0, 0.006f, z1), R(a), R(b), 16, back, i == n - 1);
                k.Tube(G, V(0, -0.012f, z0), V(0, -0.012f, z1), R(a) * 0.97f, R(b) * 0.97f, 16, belly, i == n - 1);
                k.M = was;
            }
            k.Ball(G, V(0, -0.004f, 0.95f), V(0.022f, 0.036f, 0.045f), back, 12, 8);
            foreach (int s in new[] { -1, 1 })
            {
                k.Ball(G, V(s * 0.046f, 0.022f, 0.86f), Vector3.one * 0.016f, White, 10, 8);
                k.Ball(P, V(s * 0.055f, 0.022f, 0.864f), Vector3.one * 0.009f, Ink, 8, 6);
                k.M = Matrix4x4.TRS(V(s * 0.055f, -0.01f, 0.68f), Quaternion.Euler(0, 90, s * 40), Vector3.one);
                Slab(k, P, new[] { new Vector2(0, 0.015f), new Vector2(0.14f, 0.004f), new Vector2(0.02f, -0.02f) }, 0.003f, back);
                k.M = Matrix4x4.identity;
            }
            k.M = Matrix4x4.TRS(V(0, 0, 0.115f), Quaternion.Euler(0, 90, 0), Vector3.one);
            Slab(k, P, new[]
            {
                new Vector2(0, 0.02f),
                new Vector2(0.10f, 0.14f),
                new Vector2(0.045f, 0),
                new Vector2(0.10f, -0.14f),
                new Vector2(0, -0.02f)
            }, 0.006f, back);
            k.M = Matrix4x4.identity;
            for (int i = 0; i < 7; i++)
            {
                float z = 0.24f + i * 0.045f;
                foreach (int s in new[] { -1, 1 })
                    k.Tube(P, V(0, s * (R((z - 0.1f) / 0.86f) - 0.008f), z), V(0, s * (R((z - 0.1f) / 0.86f) + 0.020f), z - 0.02f),
                        0.008f, 0.001f, 4, Gold);
            }
            var r = new System.Random(11);
            for (int i = 0; i < 20; i++)
            {
                float t = 0.15f + 0.8f * (float)r.NextDouble(), a = (float)r.NextDouble() * 6.28f, q = R(t);
                Vector3 p = V(Mathf.Cos(a) * q * 0.60f, Mathf.Sin(a) * q, 0.10f + 0.86f * t), o = V(Mathf.Cos(a), Mathf.Sin(a), 0);
                k.Tube(G, p, p + o * 0.022f, 0.012f, 0.002f, 5, ice);
            }
            return Done(k, "Tuna");
        }

        /// Origin = the face of the stamp.
        static GameObject Seal()
        {
            var g = Root("Seal");
            var k = new Kit();
            k.Tube(G, V(0, 0.03f, 0), V(0, 0.42f, 0), 1.05f, 0.92f, 32, C(0xC22A2E));
            k.Tube(P, V(0, 0, 0), V(0, 0.04f, 0), 0.98f, 0.98f, 32, White);
            k.Ring(G, V(0, 0.42f, 0), Vector3.up, 0.92f, 0.06f, Gold, 30);
            k.Tube(G, V(0, 0.42f, 0), V(0, 1.0f, 0), 0.46f, 0.30f, 24, Wood);
            k.Tube(G, V(0, 1.0f, 0), V(0, 1.7f, 0), 0.30f, 0.44f, 24, Wood);
            k.Ball(G, V(0, 1.85f, 0), V(0.46f, 0.34f, 0.46f), Wood, 20, 12);
            k.Emit("St Seal", g.transform, false);
            return g;
        }

        static GameObject Stamped()
        {
            var k = new Kit();
            var m = Mats.Get("StampInk", "Street/Decal", null, C(0xD8242E), x => x.SetFloat("_Lit", 0.6f));
            Color c = Color.white;
            const int n = 40;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * 6.2832f, b = (i + 1f) / n * 6.2832f;
                Vector3 A(float t, float r) => V(Mathf.Sin(t) * r, 0, Mathf.Cos(t) * r);
                k.Vert4(m, A(a, 0.88f), A(a, 1), A(b, 1), A(b, 0.88f), c, Vector2.zero, Vector2.one, Vector3.up);
            }
            var flat = Quaternion.Euler(90, 0, 0);
            Glyph(k, m, "却", V(0, 0, 0.36f), flat, 0.70f, c, 0.0f);
            Glyph(k, m, "下", V(0, 0, -0.36f), flat, 0.66f, c, 0.0f);
            return k.Emit("Stamped", null, false, false);
        }

        /// A few characters as strokes on a 10 x 10 grid: enough for a label, no texture needed.
        static readonly Dictionary<string, string> Strokes = new Dictionary<string, string> {
            // 下
            ["下"] = "0 9 10 9;5 9 5 0;5.5 6.5 8 4.5",
                // 却
                ["却"] = "0.5 7 5 7;0 4.6 5.5 4.6;2.8 9.5 2.8 4.6;2.4 4.4 0.8 1.4;0.8 1.4 5 1.8;4 3 5.4 0.8;6.6 9 9.6 9"
                    + ";9.6 9 9.4 3;9.4 3 8.2 3;6.6 9 6.6 0",
                    // 印
                    ["印"] = "4 9 0.8 8;0.8 8.4 0.8 1.2;0.8 5 4.2 5;0.8 1.2 4.6 1.8;6 8.6 9.6 8.6;9.6 8.6 9.4 3;9.4 3 8 3" + ";6 8.6 6 0",
                        // 花
                        ["花"] = "0.4 8 9.6 8;3.2 9.6 3.2 6.8;6.8 9.6 6.8 6.8;3.6 6.2 1 3;2.5 4.6 2.5 0;8.6 4.8 5.4 2.6"
                            + ";5.4 6.2 5.4 0.8;5.4 0.8 9.2 0.8;9.2 0.8 9.2 2",
                            // 火
                            ["火"] = "5 9.6 5 5;5 5 1 0.4;5 5 9 0.4;1.8 7 2.6 4.6;8.4 7 7.2 4.8",
                                // 麺
                                ["麺"] = "0.4 8.6 4.6 8.6;0.6 7 4.4 7;2.5 9.6 2.5 5.4;0.2 5.4 4.8 5.4;1.6 5.2 0.4 2.6;3.6 5.2 0.8 1.4"
                                    + ";0.4 1.2 9.8 0.2;5.2 9 9.8 9;7.4 9 6.8 7.6;5.6 7.4 9.6 7.4;5.6 7.4 5.6 2;9.6 7.4 9.6 2"
                                    + ";5.6 2 9.6 2;7 7.4 7 2;8.2 7.4 8.2 2;7 5.4 8.2 5.4;7 3.6 8.2 3.6",
                                    // 祭
                                    ["祭"] = "4 9.8 1 6;2 8.4 5 8.4;5 8.4 1.4 4.6;6 9 9 9;9 9 6 5;6.4 8 9.4 4.6;3 5 7 5;1.4 3.4 8.6 3.4"
                                        + ";5 3.4 5 0;3 2.2 1.6 0.8;7 2.2 8.4 0.8",
                                        // 駅
                                        ["駅"] = "0.8 9.4 0.8 4;0.8 9.4 4.4 9.4;0.8 7.6 4.2 7.6;0.8 5.8 4.2 5.8;2.6 9.4 2.6 4;0.8 4 4.6 4"
                                            + ";4.6 4 4.4 0.6;0.6 2.6 0.2 1;1.8 2.6 1.8 1.2;3 2.6 3.2 1.4;5.8 9 9.4 9;9.4 9 9.4 5.6"
                                            + ";5.8 5.6 9.4 5.6;5.8 9 5.4 0.2;7.4 5.6 9.8 0.2",
                                            // 市
                                            ["市"] = "5 10 5 8.4;0.4 8.2 9.6 8.2;1.6 6.2 1.6 1.4;1.6 6.2 8.4 6.2;8.4 6.2 8.4 1.8;5 8.2 5 0",
                                                // 場
                                                ["場"] = "0.2 6.4 3.8 6.4;2 9.4 2 1.8;0.2 1.2 3.8 2.2;5 9.6 9 9.6;5 9.6 5 6;9 9.6 9 6;5 7.8 9 7.8;5 6 9 6" + ";4.2 4.8 9.8 4.8;5.6 4.6 4 2.4;5 3.4 9.4 3.4;9.4 3.4 8.6 0.2;7 3.4 5 0.4",
                                                    // 電
                                                    ["電"] = "2 9.6 8 9.6;0.8 8 9.2 8;0.8 8 0.6 6;9.2 8 9.4 6;5 9.6 5 0.8;2 4.8 8 4.8;2 4.8 2 1.8;8 4.8 8 1.8" + ";2 3.3 8 3.3;2 1.8 8 1.8;5 0.4 9.2 0.4;9.2 0.4 9.2 1.6",
                                                        // 店
                                                        ["店"] = "5 10 5 8.8;0.8 8.8 9.6 8.8;0.8 8.8 0.2 0.4;5 7.6 5 4.4;5 6 8.6 6;2.6 4.2 8.6 4.2;2.6 4.2 2.6 0.4" + ";8.6 4.2 8.6 0.4;2.6 0.6 8.6 0.6",
                                                            // ¥
                                                            ["¥"] = "1.5 9 5 5;8.5 9 5 5;5 5 5 0.5;2 4.6 8 4.6;2 2.8 8 2.8",
                                                                // 社
                                                                ["社"] = "2.2 9.8 2.6 8.6;0.4 8 4.2 8;4.2 8 0.4 4;2.2 5.4 2.2 0;2.6 5 4.4 3.6;7.2 9.4 7.2 0.6;5.2 6 9.4 6" + ";4.8 0.6 9.8 0.6",
                                                                    // 長
                                                                    ["長"] = "2.2 9.6 2.2 4.4;2.2 9.6 8.2 9.6;2.2 8 7.8 8;2.2 6.4 7.8 6.4;0.4 4.4 9.6 4.4;2.2 4.4 2.2 0.6" + ";2.2 0.6 4.4 1.4;4.6 4.4 9.6 0.4;8.4 3.4 6.4 2",
                                                                        // 上
                                                                        ["上"] = "5 9.6 5 0.6;5 5.6 8.6 5.6;0.4 0.6 9.6 0.6", };

        public static void Glyph(Kit k, Material m, string ch, Vector3 at, Quaternion q, float size, Color c, float thick = 0.004f)
        {
            foreach (var s in Strokes[ch].Split(';'))
            {
                var n = s.Split(' ');
                float F(int i) => float.Parse(n[i], System.Globalization.CultureInfo.InvariantCulture) / 10 - 0.5f;
                Vector2 a = new Vector2(F(0), F(1)) * size, b = new Vector2(F(2), F(3)) * size, d = (b - a).normalized;
                float w = size * 0.045f;
                a -= d * w;
                b += d * w;
                // The label is read from the front: +Z looks at the reader, so x is mirrored.
                Vector3 W(Vector2 p, float z) => at + q * V(-p.x, p.y, z);
                Vector2 o = new Vector2(-d.y, d.x) * w;
                Vector3 nrm = q * Vector3.forward;
                if (thick <= 0)
                {
                    W2(k, m, at + q * V(a.x - o.x, a.y - o.y, 0), at + q * V(a.x + o.x, a.y + o.y, 0),
                        at + q * V(b.x + o.x, b.y + o.y, 0), at + q * V(b.x - o.x, b.y - o.y, 0), c, -nrm);
                    continue;
                }
                W2(k, m, W(a - o, thick), W(a + o, thick), W(b + o, thick), W(b - o, thick), c, nrm);
            }
        }

        /// A quad that is visible from the side of its normal, whatever the order of its corners.
        static void W2(Kit k, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, Vector3 n)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) > 0)
                k.Vert4(m, a, b, c, d, col, Vector2.zero, Vector2.one, n);
            else k.Vert4(m, d, c, b, a, col, Vector2.zero, Vector2.one, n);
        }

        /// Origin = on the ground under the middle, +Z = ahead, the handlebar behind.
        static GameObject Cart()
        {
            var g = Root("Cart");
            var c = g.AddComponent<Cart>();
            var k = new Kit();
            Color wire = C(0xD5DDE4), red = C(0xD8372B);
            Vector3 L(float y, float z, int s) => V(s * Mathf.Lerp(0.20f, 0.29f, (y - 0.42f) / 0.5f) * Mathf.Lerp(1, 0.80f,
                (z + 0.42f) / 0.9f), y, z);
            const float back = -0.40f, front = 0.48f;
            float Z(float y, float u) => Mathf.Lerp(back, Mathf.Lerp(front - 0.10f, front, (y - 0.42f) / 0.5f), u);
            for (int i = 0; i <= 5; i++)
            {
                float y = 0.42f + 0.10f * i, r = i == 5 ? 0.011f : 0.0045f;
                Vector3 a = L(y, Z(y, 0), -1), b = L(y, Z(y, 1), -1), d = L(y, Z(y, 1), 1), e = L(y, Z(y, 0), 1);
                k.Tube(G, a, b, r, r, 6, wire);
                k.Tube(G, b, d, r, r, 6, wire);
                k.Tube(G, d, e, r, r, 6, wire);
                k.Tube(G, e, a, r, r, 6, wire);
            }
            for (int i = 0; i <= 10; i++)
            {
                float u = i / 10f;
                foreach (int s in new[] { -1, 1 })
                    k.Tube(G, L(0.42f, Z(0.42f, u), s), L(0.92f, Z(0.92f, u), s), 0.004f, 0.004f, 5, wire);
                k.Tube(G, L(0.42f, Z(0.42f, u), -1), L(0.42f, Z(0.42f, u), 1), 0.004f, 0.004f, 5, wire);
            }
            for (int i = 1; i < 7; i++)
                foreach (float u in new[] { 0f, 1f })
                    k.Tube(G, Vector3.Lerp(L(0.42f, Z(0.42f, u), -1), L(0.42f, Z(0.42f, u), 1), i / 7f),
                        Vector3.Lerp(L(0.92f, Z(0.92f, u), -1), L(0.92f, Z(0.92f, u), 1), i / 7f), 0.004f, 0.004f, 5, wire);
            foreach (int s in new[] { -1, 1 })
            {
                k.Tube(G, V(s * 0.25f, 0.13f, -0.42f), V(s * 0.27f, 0.93f, -0.44f), 0.013f, 0.013f, 8, wire);
                k.Tube(G, V(s * 0.27f, 0.93f, -0.44f), V(s * 0.27f, 1.02f, -0.54f), 0.013f, 0.013f, 8, wire);
                k.Tube(G, V(s * 0.25f, 0.13f, -0.42f), V(s * 0.19f, 0.13f, 0.36f), 0.013f, 0.013f, 8, wire);
                k.Tube(G, V(s * 0.19f, 0.13f, 0.36f), V(s * 0.17f, 0.42f, 0.05f), 0.011f, 0.011f, 8, wire);
            }
            k.Tube(G, V(-0.25f, 0.13f, -0.42f), V(0.25f, 0.13f, -0.42f), 0.013f, 0.013f, 8, wire);
            k.Tube(G, V(-0.29f, 1.02f, -0.54f), V(0.29f, 1.02f, -0.54f), 0.018f, 0.018f, 10, red);
            k.Soft(P, V(0, 0.95f, -0.455f), V(0.34f, 0.10f, 0.012f), 0.006f, C(0xFFD84A));
            // Somebody left their shopping: leeks, a melon, the wrong brand of tofu.
            k.Ball(G, V(-0.08f, 0.55f, 0.18f), Vector3.one * 0.12f, C(0x9CCB6A), 14, 10);
            foreach (int i in new[] { 0, 1, 2 })
                k.Tube(P, V(0.04f + i * 0.035f, 0.46f, -0.05f), V(0.10f + i * 0.04f, 1.08f, 0.05f), 0.014f, 0.016f, 7,
                    i == 1 ? White : Leaf);
            k.Soft(P, V(0.06f, 0.49f, 0.26f), V(0.17f, 0.11f, 0.13f), 0.01f, White);
            k.Emit("St Cart", g.transform, false);
            var ws = new List<Transform>();
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                {
                    var w = Point("Wheel", g.transform, V(x * (z > 0 ? 0.19f : 0.25f), 0.06f, z > 0 ? 0.36f : -0.42f));
                    var q = new Kit();
                    q.Tube(P, V(-0.013f, 0, 0), V(0.013f, 0, 0), 0.060f, 0.060f, 16, Dark);
                    q.Tube(P, V(-0.015f, 0, 0), V(0.015f, 0, 0), 0.030f, 0.030f, 10, Steel);
                    q.Emit("St Cart wheel", w, false);
                    ws.Add(w);
                }
            c.wheels = ws.ToArray();
            c.grip = Point("Grip", g.transform, V(0, 1.02f, -0.54f));
            return g;
        }

        public static List<GameObject> All()
        {
            var l = new List<GameObject>
            {
                Onigiri("Onigiri", White, Nori),
                Wasabi(),
                Mochi(),
                Cat(),
                Puddle(),
                Broth(),
                Ramen(),
                Fugu(),
                Rocket(),
                Rockets(),
                Koi(),
                Shard(),
                Superball(),
                Tooth(),
                Saw(),
                Jaw(),
                Hanko(),
                Dragon(),
                Shinkansen(),
                Express(),
                Tuna(),
                Seal(),
                Stamped(),
                Cart()
            };
            l.AddRange(Visitors());
            l.AddRange(Errands());
            l.AddRange(Lords());
            return l;
        }
    }
}
