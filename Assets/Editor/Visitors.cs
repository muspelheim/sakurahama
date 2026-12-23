using System.Collections.Generic;
using UnityEngine;
using static Street.EditorTools.Kit;

namespace Street.EditorTools
{
    /// Models of whoever drops by: companions and the cast of the mid-wave events.
    public static partial class Models
    {
        static GameObject[] Visitors() => new[] { Umbrella(), Shade(), Foot(), Pigeon(), Daruma(), Can(), Shiba(), Jihan() };

        static void Part(Kit k, string mesh, Transform at) => k.Emit("St " + mesh, at, false);

        /// Its handle points backwards: it flies tip first.
        static GameObject Umbrella()
        {
            var g = Root("Umbrella");
            var k = new Kit();
            const int n = 8;
            Color a = Red, b = White;
            for (int i = 0; i < n; i++)
            {
                float u = i * Mathf.PI * 2 / n, v = (i + 1) * Mathf.PI * 2 / n;
                Vector3 Rim(float w, float r, float z) => V(Mathf.Cos(w) * r, Mathf.Sin(w) * r, z);
                Vector3 tip = V(0, 0, 0.34f);
                Vector3 m0 = Rim(u, 0.32f, 0.27f), m1 = Rim(v, 0.32f, 0.27f), e0 = Rim(u, 0.56f, 0.06f), e1 = Rim(v, 0.56f, 0.06f);
                var c = i % 2 == 0 ? a : b;
                foreach (int s in new[] { 1, -1 })
                {
                    Vector3 N = Vector3.Cross(m1 - tip, m0 - tip).normalized;
                    if (N.z < 0) N = -N;
                    N *= s;
                    if (s > 0)
                    {
                        k.Vert4(P, tip, tip, m0, m1, c, Vector2.zero, Vector2.one, N);
                        k.Vert4(P, m1, m0, e0, e1, c, Vector2.zero, Vector2.one, N);
                    }
                    k.Vert4(P, m1, m0, tip, tip, c, Vector2.zero, Vector2.one, N);
                    k.Vert4(P, e1, e0, m0, m1, c, Vector2.zero, Vector2.one, N);
                    k.Vert4(P, m0, m1, e1, e0, c, Vector2.zero, Vector2.one, N);
                }
                k.Tube(P, Rim(u, 0.02f, 0.33f), e0, 0.004f, 0.003f, 4, Dark);
            }
            k.Tube(P, V(0, 0, 0.42f), V(0, 0, -0.46f), 0.009f, 0.009f, 6, Dark);
            Vector3 p = V(0, 0, -0.46f);
            for (int i = 1; i <= 7; i++)
            {
                float w = i * Mathf.PI / 7;
                var q = V(0, -0.05f + 0.05f * Mathf.Cos(w), -0.46f - 0.05f * Mathf.Sin(w));
                k.Tube(P, p, q, 0.013f, 0.013f, 6, Wood);
                p = q;
            }
            Part(k, "Umbrella", g.transform);
            return g;
        }

        /// Radius 1: the shadow of something enormous.
        static GameObject Shade()
        {
            var g = Root("Shade");
            var k = new Kit();
            k.Ball(P, Vector3.zero, V(0.94f, 0.012f, 0.94f), C(0x3A2236), 40, 4);
            k.Ring(P, V(0, 0.006f, 0), Vector3.up, 0.95f, 0.022f, C(0xFF4030), 44);
            k.Ring(P, V(0, 0.006f, 0), Vector3.up, 0.70f, 0.010f, C(0xFF7A50), 40);
            k.Emit("St Shade", g.transform, false, false);
            return g;
        }

        /// Three metres of sole. Everything above the ankle is over budget.
        static GameObject Foot()
        {
            var g = Root("Foot");
            var k = new Kit();
            var r = new System.Random(11);
            float F(float a, float b) => a + (float)r.NextDouble() * (b - a);
            Color skin = C(0x4F8A5B), dark = C(0x35684A), pale = C(0xBFD39A), horn = C(0xF6E7C1);
            k.Ball(P, V(0, 0.95f, -0.35f), V(2.1f, 1.05f, 2.3f), skin, 26, 14);
            k.Ball(P, V(0, 0.42f, -0.2f), V(2.2f, 0.42f, 2.5f), pale, 26, 8);
            for (int i = 0; i < 4; i++)
            {
                float a = (-34 + i * 22.6f) * Mathf.Deg2Rad;
                Vector3 d = V(Mathf.Sin(a), 0, Mathf.Cos(a)), c = d * 2.25f + V(0, 0.55f, -0.1f);
                k.Tube(P, d * 1.0f + V(0, 0.85f, 0), c, 0.72f, 0.60f, 14, skin);
                k.Ball(P, c, V(0.62f, 0.54f, 0.62f), skin, 16, 10);
                k.Tube(G, c + d * 0.35f + V(0, 0.10f, 0), c + d * 1.25f + V(0, -0.44f, 0), 0.36f, 0.03f, 12, horn);
                for (int j = 0; j < 3; j++)
                    k.Ball(P, Vector3.Lerp(d * 1.1f, c, j / 2.2f) + V(0, 0.62f + 0.42f * (1 - j / 2.2f), 0), V(0.30f, 0.11f, 0.24f), dark,
                        10, 5);
            }
            // The leg goes on and on.
            for (int i = 0; i < 9; i++)
            {
                float y0 = 1.2f + i * 3.6f, y1 = y0 + 3.7f, r0 = 1.62f + i * 0.16f, r1 = r0 + 0.16f;
                k.Tube(P, V(0, y0, -0.6f - i * 0.12f), V(0, y1, -0.72f - i * 0.12f), r0, r1, 24, skin, false);
                k.Ring(P, V(0, y0 + 1.6f, -0.65f - i * 0.12f), Vector3.up, r0 + 0.02f, 0.12f, dark, 24);
            }
            for (int i = 0; i < 90; i++)
            {
                float y = 1.6f + i * 0.30f, a = i * 2.399f, R = 1.62f + (y - 1.2f) / 3.6f * 0.16f;
                bool front = Mathf.Cos(a) > 0.55f;
                k.Ball(P, V(Mathf.Sin(a) * R, y, -0.6f - (y - 1.2f) * 0.034f + Mathf.Cos(a) * R), Vector3.one * F(0.20f, 0.36f),
                    front ? pale : dark, 9, 6);
            }
            Part(k, "Foot", g.transform);
            return g;
        }

        static void Wings(Transform g, float x, float y, float z, float span, Color c, Color tip, string mesh)
        {
            foreach (int s in new[] { -1, 1 })
            {
                var w = Point(s < 0 ? "WingL" : "WingR", g, V(s * x, y, z));
                var k = new Kit { M = Matrix4x4.Rotate(Quaternion.Euler(90, 0, 0)) };
                Slab(k, P, new[]
                {
                    new Vector2(0, 0.09f * span),
                    new Vector2(s * 0.5f * span, 0.13f * span),
                    new Vector2(s * span, -0.08f * span),
                    new Vector2(s * 0.7f * span, -0.20f * span),
                    new Vector2(s * 0.3f * span, -0.24f * span),
                    new Vector2(0, -0.18f * span)
                }, 0.008f, c);
                Slab(k, P, new[]
                {
                    new Vector2(s * 0.62f * span, 0.09f * span),
                    new Vector2(s * 1.02f * span, -0.09f * span),
                    new Vector2(s * 0.7f * span, -0.21f * span)
                }, 0.010f, tip);
                k.M = Matrix4x4.identity;
                Part(k, mesh + (s < 0 ? " wing L" : " wing R"), w);
            }
        }

        /// Has seen your bank statements.
        static GameObject Pigeon()
        {
            var g = Root("Pigeon");
            var k = new Kit();
            Color grey = C(0x8A98AE), neck = C(0x4C9A86), dark = C(0x4A566B);
            k.Ball(P, V(0, 0, 0), V(0.105f, 0.10f, 0.19f), grey, 16, 11);
            k.Ball(P, V(0, -0.02f, 0.05f), V(0.095f, 0.09f, 0.13f), C(0xA9B4C6), 14, 10);
            k.Tube(P, V(0, 0.03f, 0.12f), V(0, 0.13f, 0.19f), 0.072f, 0.052f, 12, neck);
            k.Ring(P, V(0, 0.075f, 0.152f), V(0, 0.8f, 0.55f), 0.058f, 0.012f, C(0x9A5FA8), 14);
            k.Ball(P, V(0, 0.155f, 0.205f), V(0.058f, 0.056f, 0.062f), grey, 14, 10);
            k.Tube(P, V(0, 0.148f, 0.25f), V(0, 0.132f, 0.315f), 0.016f, 0.003f, 7, C(0xF2A83C));
            k.Ball(P, V(0, 0.160f, 0.262f), V(0.016f, 0.010f, 0.012f), White, 7, 5);
            foreach (int s in new[] { -1, 1 })
            {
                // Dark glasses. It is on duty.
                k.Soft(G, V(s * 0.031f, 0.170f, 0.250f), V(0.048f, 0.030f, 0.020f), 0.005f, Ink);
                k.Tube(P, V(s * 0.054f, 0.172f, 0.245f), V(s * 0.058f, 0.170f, 0.17f), 0.004f, 0.004f, 5, Ink);
                k.Tube(P, V(s * 0.035f, -0.08f, -0.02f), V(s * 0.035f, -0.13f, -0.07f), 0.009f, 0.007f, 5, C(0xE86A5A));
            }
            k.M = Matrix4x4.TRS(V(0, 0.01f, -0.16f), Quaternion.Euler(84, 0, 0), Vector3.one);
            Slab(k, P, new[] { new Vector2(-0.05f, 0.02f), new Vector2(0.05f, 0.02f), new Vector2(0.09f, -0.18f),
                new Vector2(-0.09f, -0.18f) }, 0.007f, dark);
            k.M = Matrix4x4.identity;
            k.Ball(G, V(0, -0.02f, 0.165f), V(0.012f, 0.018f, 0.006f), Gold, 8, 5);   // a badge
            Part(k, "Pigeon", g.transform);
            Wings(g.transform, 0.07f, 0.045f, 0.03f, 0.36f, grey, dark, "Pigeon");
            return g;
        }

        /// Radius 1.35. One eye is painted, the other one waits for the strike.
        static GameObject Daruma()
        {
            var g = Root("Daruma");
            var k = new Kit();
            const float R = 1.35f;
            k.Ball(G, Vector3.zero, V(R, R, R), C(0xD42E22), 40, 26);
            Vector3 On(float x, float y, float r = 1) => V(x, y, Mathf.Sqrt(Mathf.Max(0, 1 - x * x - y * y))) * (R * r);
            k.Ball(P, V(0, 0.36f, 0.56f), V(0.86f, 0.62f, 0.88f), C(0xFFE9CF), 30, 20);
            foreach (int s in new[] { -1, 1 })
            {
                k.Ball(P, On(s * 0.25f, 0.30f, 1.045f), V(0.24f, 0.25f, 0.10f), Color.white, 18, 10);
                k.Ring(P, On(s * 0.25f, 0.30f, 1.085f), On(s * 0.25f, 0.30f), 0.245f, 0.022f, Ink, 22);
                if (s < 0) k.Ball(P, On(s * 0.25f, 0.30f, 1.10f), V(0.12f, 0.12f, 0.07f), Ink, 14, 9);
                for (int i = 0; i < 6; i++)   // eyebrows like cranes
                {
                    float u = i / 5f;
                    k.Ball(P, On(s * (0.08f + 0.46f * u), 0.56f + 0.10f * Mathf.Sin(u * 3.1f), 1.05f), V(0.15f, 0.085f, 0.07f), Ink, 10, 6);
                }
                for (int i = 0; i < 5; i++)
                {
                    float u = i / 4f;
                    k.Ball(P, On(s * (0.14f + 0.34f * u), 0.00f - 0.18f * u * u, 1.045f), V(0.11f, 0.055f, 0.06f), Ink, 9, 5);
                }
                for (int i = 0; i < 3; i++)
                    k.Ring(P, On(s * (0.62f + 0.04f * i), -0.30f - 0.12f * i, 0.97f), On(s * (0.62f + 0.04f * i), -0.30f - 0.12f * i),
                        0.23f - 0.05f * i, 0.042f, Gold, 18);
            }
            k.Ball(P, On(0, 0.14f, 1.08f), V(0.085f, 0.075f, 0.08f), C(0xF2C9A8), 10, 7);
            k.Tube(P, On(-0.13f, -0.05f, 1.06f), On(0.13f, -0.05f, 1.06f), 0.03f, 0.03f, 6, C(0x9E1F1A));
            k.M = Matrix4x4.TRS(On(0, -0.52f, 1.01f), Quaternion.LookRotation(On(0, -0.52f), Vector3.up), Vector3.one);
            Glyph(k, P, "祭", Vector3.zero, Quaternion.identity, 0.78f, Gold, 0.13f);
            k.M = Matrix4x4.identity;
            for (int i = 0; i < 9; i++)
            {
                float a = 115 + i * 16.2f;
                var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                k.Tube(P, (d * 0.66f + Vector3.up * -0.70f) * R, (d * 0.94f + Vector3.up * -0.10f) * R * 1.01f, 0.03f, 0.05f, 6, Gold);
            }
            Part(k, "Daruma", g.transform);
            return g;
        }

        static GameObject Can()
        {
            var k = new Kit();
            k.Tube(G, V(0, 0, -0.085f), V(0, 0, 0.085f), 0.047f, 0.047f, 14, C(0x7A3B1E));
            k.Tube(G, V(0, 0, -0.02f), V(0, 0, 0.045f), 0.0478f, 0.0478f, 14, Gold);
            k.Tube(G, V(0, 0, 0.085f), V(0, 0, 0.098f), 0.047f, 0.038f, 14, Steel);
            k.Tube(G, V(0, 0, -0.085f), V(0, 0, -0.096f), 0.047f, 0.040f, 14, Steel);
            return Done(k, "Can");
        }

        /// Every limb is a child with its pivot in the joint, so that Shiba.Animate can move it.
        static GameObject Shiba()
        {
            var g = Root("Shiba");
            Color tan = C(0xE08B45), cream = C(0xFFF1DC), dark = C(0x3A2A24);
            var trunk = Point("Trunk", g.transform, V(0, 0.36f, 0));
            var k = new Kit();
            k.Ball(P, V(0, 0.02f, 0.13f), V(0.128f, 0.140f, 0.155f), tan, 18, 12);
            k.Ball(P, V(0, 0.015f, -0.13f), V(0.112f, 0.118f, 0.145f), tan, 18, 12);
            k.Ball(P, V(0, 0.02f, 0), V(0.112f, 0.115f, 0.17f), tan, 16, 11);
            k.Ball(P, V(0, -0.030f, 0.165f), V(0.108f, 0.112f, 0.128f), cream, 16, 11);
            k.Ball(P, V(0, -0.050f, -0.04f), V(0.082f, 0.072f, 0.17f), cream, 14, 9);
            // The scarf of a retired hero.
            k.Ring(P, V(0, 0.105f, 0.195f), V(0, 0.75f, 0.62f), 0.098f, 0.024f, Red, 20);
            k.M = Matrix4x4.TRS(V(0, 0.040f, 0.292f), Quaternion.Euler(24, 0, 0), Vector3.one);
            Slab(k, P, new[] { new Vector2(-0.082f, 0.045f), new Vector2(0.082f, 0.045f), new Vector2(0, -0.085f) }, 0.007f, Red);
            k.M = Matrix4x4.identity;
            Part(k, "Shiba body", trunk);

            var head = Point("Head", trunk, V(0, 0.165f, 0.245f));
            k = new Kit();
            k.Ball(P, V(0, 0.045f, 0.03f), V(0.118f, 0.108f, 0.108f), tan, 20, 14);
            foreach (int s in new[] { -1, 1 })
            {
                k.Ball(P, V(s * 0.056f, 0.008f, 0.070f), V(0.066f, 0.058f, 0.070f), cream, 14, 9);
                k.Ball(P, V(s * 0.046f, 0.098f, 0.108f), V(0.018f, 0.013f, 0.012f), cream, 9, 6);   // brow spots
                k.Ball(P, V(s * 0.047f, 0.062f, 0.122f), V(0.015f, 0.018f, 0.011f), dark, 10, 7);
                k.Ball(P, V(s * 0.043f, 0.069f, 0.1305f), Vector3.one * 0.005f, Color.white, 6, 4);
                k.M = Matrix4x4.TRS(V(s * 0.070f, 0.125f, 0.020f), Quaternion.Euler(-8, s * 14, -s * 13), Vector3.one);
                Slab(k, P, new[]
                {
                    new Vector2(-0.040f, -0.012f),
                    new Vector2(0.040f, -0.012f),
                    new Vector2(0.008f, 0.092f),
                    new Vector2(-0.008f, 0.092f)
                }, 0.013f, tan);
                k.M = Matrix4x4.TRS(V(s * 0.070f, 0.125f, 0.030f), Quaternion.Euler(-8, s * 14, -s * 13), Vector3.one);
                Slab(k, P, new[] { new Vector2(-0.024f, 0), new Vector2(0.024f, 0), new Vector2(0, 0.068f) }, 0.006f, C(0xF6C3B0));
                k.M = Matrix4x4.identity;
            }
            k.Ball(P, V(0, 0.020f, 0.128f), V(0.044f, 0.036f, 0.060f), cream, 14, 9);
            k.Tube(P, V(0, 0.062f, 0.105f), V(0, 0.046f, 0.168f), 0.030f, 0.020f, 10, tan);
            k.Ball(G, V(0, 0.042f, 0.184f), V(0.018f, 0.013f, 0.012f), dark, 10, 7);
            k.Tube(P, V(-0.026f, 0.004f, 0.168f), V(0, 0.012f, 0.184f), 0.0035f, 0.0035f, 4, dark);
            k.Tube(P, V(0.026f, 0.004f, 0.168f), V(0, 0.012f, 0.184f), 0.0035f, 0.0035f, 4, dark);
            k.Ball(P, V(0.004f, -0.013f, 0.164f), V(0.015f, 0.006f, 0.026f), C(0xF58CA0), 9, 5);   // the tongue
            Part(k, "Shiba head", head);
            Point("Mouth", head, V(0, -0.005f, 0.20f));

            var tail = Point("Tail", trunk, V(0, 0.085f, -0.235f));
            k = new Kit();
            Vector3 was = Vector3.zero;
            for (int i = 1; i <= 9; i++)
            {
                float a = i / 9f * 5.0f;
                var q = V(0, 0.072f - 0.072f * Mathf.Cos(a), -0.055f * Mathf.Sin(a) + 0.018f * i / 9f);
                k.Tube(P, was, q, 0.037f - 0.0016f * i, 0.0354f - 0.0016f * i, 9, i > 6 ? cream : tan);
                k.Ball(P, q, Vector3.one * (0.0365f - 0.0016f * i), i > 6 ? cream : tan, 9, 7);
                was = q;
            }
            Part(k, "Shiba tail", tail);

            string[] names = { "LegFL", "LegFR", "LegBL", "LegBR" };
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float s = i % 2 == 0 ? -1 : 1;
                var leg = Point(names[i], trunk, V(s * 0.070f, -0.045f, front ? 0.165f : -0.175f));
                k = new Kit();
                if (front)
                {
                    k.Tube(P, V(0, 0.05f, 0), V(0, -0.15f, 0), 0.052f, 0.034f, 10, tan);
                    k.Tube(P, V(0, -0.15f, 0), V(0, -0.29f, 0), 0.034f, 0.030f, 10, cream);
                }
                else
                {
                    k.Ball(P, V(0, -0.02f, 0.015f), V(0.052f, 0.095f, 0.078f), tan, 12, 9);
                    k.Tube(P, V(0, -0.08f, 0.02f), V(0, -0.18f, -0.035f), 0.042f, 0.028f, 10, tan);
                    k.Tube(P, V(0, -0.18f, -0.035f), V(0, -0.29f, 0), 0.028f, 0.028f, 10, cream);
                }
                k.Ball(P, V(0, -0.297f, 0.016f), V(0.036f, 0.020f, 0.048f), cream, 10, 6);
                Part(k, "Shiba " + names[i], leg);
            }
            return g;
        }

        /// The same machine that stands at the corner. It got tired of standing.
        static GameObject Jihan()
        {
            var g = Root("Jihan");
            var body = Point("Body", g.transform, V(0, 0.42f, 0));
            var k = new Kit();
            Color red = C(0xC4201D);
            k.Soft(G, V(0, 0.76f, 0), V(0.94f, 1.52f, 0.66f), 0.05f, red);
            k.Quad(Mats.Toon("Vending", "vending", null, 0, 0.35f), V(0, 0.70f, 0.337f), Vector3.forward, Vector3.up, 0.82f, 1.30f);
            foreach (int s in new[] { -1, 1 })
            {
                // Eyes on stalks: it has to see whom it serves.
                k.Tube(P, V(s * 0.20f, 1.50f, 0.14f), V(s * 0.21f, 1.66f, 0.18f), 0.035f, 0.030f, 8, C(0x8F1714));
                k.Ball(G, V(s * 0.21f, 1.74f, 0.19f), Vector3.one * 0.125f, Color.white, 16, 12);
                k.Ball(P, V(s * 0.195f, 1.74f, 0.300f), V(0.052f, 0.060f, 0.022f), Ink, 12, 8);
                k.Ball(P, V(s * 0.180f, 1.765f, 0.318f), Vector3.one * 0.014f, Color.white, 7, 5);
                k.Tube(P, V(s * 0.10f, 1.875f + (s > 0 ? 0.03f : 0), 0.27f), V(s * 0.32f, 1.90f, 0.24f), 0.018f, 0.014f, 6, Ink);
            }
            k.Soft(P, V(0, 1.55f, -0.05f), V(0.60f, 0.05f, 0.40f), 0.02f, White);
            // A headband: it works overtime.
            k.Soft(P, V(0, 1.42f, 0), V(0.97f, 0.085f, 0.69f), 0.02f, White);
            k.Ball(P, V(0, 1.42f, 0.350f), V(0.038f, 0.038f, 0.008f), Red, 12, 6);
            Part(k, "Jihan body", body);
            foreach (int s in new[] { -1, 1 })
            {
                var arm = Point(s < 0 ? "ArmL" : "ArmR", body, V(s * 0.48f, 0.95f, 0.04f));
                k = new Kit();
                k.Tube(P, Vector3.zero, V(s * 0.10f, -0.26f, 0.03f), 0.042f, 0.036f, 9, White);
                k.Tube(P, V(s * 0.10f, -0.26f, 0.03f), V(s * 0.08f, -0.44f, 0.12f), 0.036f, 0.034f, 9, White);
                k.Ball(P, V(s * 0.08f, -0.48f, 0.15f), V(0.062f, 0.062f, 0.066f), White, 12, 8);
                k.Ring(P, V(s * 0.081f, -0.43f, 0.115f), V(0, -1, 0.5f), 0.037f, 0.010f, Red, 12);
                Part(k, "Jihan arm " + (s < 0 ? "L" : "R"), arm);
                var leg = Point(s < 0 ? "LegL" : "LegR", g.transform, V(s * 0.21f, 0.46f, 0));
                k = new Kit();
                k.Tube(P, Vector3.zero, V(0, -0.36f, 0), 0.066f, 0.058f, 10, C(0xF3C7A5));
                k.Tube(P, V(0, -0.20f, 0), V(0, -0.37f, 0), 0.064f, 0.062f, 10, White);
                k.Ring(P, V(0, -0.215f, 0), Vector3.up, 0.062f, 0.009f, Red, 14);
                k.Soft(G, V(0, -0.405f, 0.06f), V(0.17f, 0.10f, 0.32f), 0.04f, Ink);
                Part(k, "Jihan leg " + (s < 0 ? "L" : "R"), leg);
            }
            var v = g.AddComponent<Vendor>();
            v.lamp = null;
            return g;
        }
    }
}
