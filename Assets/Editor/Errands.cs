using System.Collections.Generic;
using UnityEngine;
using static Street.EditorTools.Kit;

namespace Street.EditorTools
{
    /// Models for the fork in the road and for the errands: two signposts, the walking shrine, the melonpan stand, somebody's grandmother.
    public static partial class Models
    {
        static GameObject[] Errands() => new[]
        {
            Signpost("Sign market", new[] { "市", "場" }, C(0x2B5C9E), true),
            Signpost("Sign station", new[] { "駅" }, C(0x1E7F86), false),
            Mikoshi(),
            Stand(),
            Granny()
        };

        /// Read from +Z. The arrow points to the reader's left or right.
        static GameObject Signpost(string name, string[] words, Color c, bool left)
        {
            var g = Root(name);
            var k = new Kit();
            float s = left ? 1 : -1;   // the reader looks along -Z, so his left is +X
            k.Tube(P, Vector3.zero, V(0, 2.42f, 0), 0.055f, 0.045f, 10, Wood);
            k.Ball(P, V(0, 0.02f, 0), V(0.26f, 0.09f, 0.26f), C(0x8D8878), 14, 6);
            k.Ball(P, V(0.16f, 0.02f, 0.10f), V(0.12f, 0.07f, 0.12f), C(0x9C978A), 10, 5);
            // A little roof, because rain is not an excuse.
            foreach (int f in new[] { -1, 1 })
                k.Box(P, V(0, 2.44f, f * 0.10f), V(1.30f, 0.035f, 0.26f), Red, Quaternion.Euler(f * 24, 0, 0));
            const float y = 1.98f, h = 0.31f;
            var o = new List<Vector2>
            {
                new Vector2(-0.58f, y - h),
                new Vector2(-0.58f, y + h),
                new Vector2(0.52f, y + h),
                new Vector2(0.92f, y),
                new Vector2(0.52f, y - h)
            };
            Slab(k, P, o.ConvertAll(q => new Vector2(q.x * s, q.y)).ToArray(), 0.035f, c, White);
            float size = 0.44f, x = (words.Length - 1) * 0.25f + (left ? 0.02f : -0.02f);
            foreach (var w in words)
            {
                Glyph(k, P, w, V(x, y, 0.040f), Quaternion.identity, size, White);
                x -= 0.50f;
            }
            // What is there: a fish, or a train.
            var small = V(0, 1.42f, 0.045f);
            k.Soft(P, small + V(0, 0, -0.02f), V(0.62f, 0.34f, 0.03f), 0.012f, White);
            if (left)
            {
                k.Ball(P, small, V(0.17f, 0.085f, 0.012f), Red, 16, 8);
                k.Vert4(P, small + V(-0.14f, 0, 0.012f), small + V(-0.26f, 0.09f, 0.012f), small + V(-0.22f, 0, 0.012f),
                    small + V(-0.26f, -0.09f, 0.012f), Red, Vector2.zero, Vector2.one, Vector3.forward);
                k.Ball(P, small + V(0.10f, 0.02f, 0.012f), V(0.014f, 0.014f, 0.006f), White, 8, 5);
            }
            else
            {
                k.Soft(P, small + V(0, 0.02f, 0), V(0.24f, 0.22f, 0.03f), 0.03f, C(0x1E7F86));
                k.Soft(P, small + V(0, 0.06f, 0.012f), V(0.18f, 0.08f, 0.02f), 0.01f, C(0xBFE4EE));
                foreach (int f in new[] { -1, 1 })
                    k.Ball(P, small + V(f * 0.075f, -0.045f, 0.016f), V(0.02f, 0.02f, 0.008f), Gold, 8, 5);
            }
            // A lantern on the short end.
            var lamp = V(-0.46f * s, 1.50f, 0.02f);
            k.Tube(P, lamp + V(0, 0.18f, 0), lamp + V(0, 0.13f, 0), 0.006f, 0.006f, 5, Dark);
            k.Ball(G, lamp, V(0.10f, 0.14f, 0.10f), Orange, 14, 10);
            k.Tube(P, lamp + V(0, 0.12f, 0), lamp + V(0, 0.145f, 0), 0.05f, 0.05f, 10, Dark);
            k.Tube(P, lamp - V(0, 0.12f, 0), lamp - V(0, 0.145f, 0), 0.05f, 0.05f, 10, Dark);
            Part(k, name, g.transform);
            return g;
        }

        /// A portable shrine. Normally thirty people carry it; today they are unavailable, so it walks by itself. +Z = ahead.
        static GameObject Mikoshi()
        {
            var g = Root("Mikoshi");
            var b = Point("Body", g.transform, V(0, 0.52f, 0));
            var k = new Kit();
            Color lacquer = C(0x1D1A22), red = C(0xC7281F), gold = Gold, cord = C(0x7A2F9E);
            foreach (int s in new[] { -1, 1 })
            {
                k.Tube(G, V(s * 0.46f, 0.06f, -1.45f), V(s * 0.46f, 0.06f, 1.45f), 0.055f, 0.055f, 12, lacquer);
                foreach (int f in new[] { -1, 1 })
                    k.Tube(G, V(s * 0.46f, 0.06f, f * 1.36f), V(s * 0.46f, 0.06f, f * 1.50f), 0.066f, 0.066f, 12, gold);
                k.Tube(G, V(-0.78f, 0.13f, s * 0.62f), V(0.78f, 0.13f, s * 0.62f), 0.045f, 0.045f, 12, lacquer);
            }
            k.Soft(G, V(0, 0.16f, 0), V(1.02f, 0.16f, 1.02f), 0.02f, lacquer);
            k.Soft(G, V(0, 0.27f, 0), V(0.92f, 0.07f, 0.92f), 0.015f, gold);
            // A fence and four small gates.
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90, 0);
                k.Box(P, q * V(0, 0.42f, 0.44f), Turned(q, V(0.90f, 0.03f, 0.03f)), red);
                for (int j = -3; j <= 3; j++)
                    if (j != 0) k.Box(P, q * V(j * 0.13f, 0.37f, 0.44f), V(0.03f, 0.14f, 0.03f), red);
                foreach (int s in new[] { -1, 1 }) k.Box(P, q * V(s * 0.09f, 0.42f, 0.46f), V(0.035f, 0.26f, 0.035f), red);
                k.Box(P, q * V(0, 0.55f, 0.46f), Turned(q, V(0.30f, 0.035f, 0.05f)), red);
            }
            k.Soft(G, V(0, 0.66f, 0), V(0.60f, 0.72f, 0.60f), 0.02f, gold);
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90, 0);
                k.Box(P, q * V(0, 0.64f, 0.303f), Turned(q, V(0.40f, 0.54f, 0.012f)), red);
                k.Box(P, q * V(0, 0.64f, 0.311f), Turned(q, V(0.012f, 0.54f, 0.008f)), lacquer);
                foreach (int s in new[] { -1, 1 })
                {
                    k.Tube(G, q * V(s * 0.31f, 0.30f, 0.31f), q * V(s * 0.31f, 1.02f, 0.31f), 0.03f, 0.03f, 10, lacquer);
                    if (i > 0) k.Ball(G, q * V(s * 0.05f, 0.62f, 0.318f), V(0.018f, 0.018f, 0.01f), gold, 8, 5);
                }
            }
            // Somebody looks out of the front door.
            k.Box(P, V(0, 0.68f, 0.316f), V(0.30f, 0.16f, 0.012f), C(0x0E0B12));
            foreach (int s in new[] { -1, 1 })
            {
                k.Ball(G, V(s * 0.068f, 0.685f, 0.326f), V(0.046f, 0.052f, 0.016f), Color.white, 14, 8);
                k.Ball(P, V(s * 0.060f, 0.680f, 0.340f), V(0.018f, 0.024f, 0.006f), Ink, 10, 6);
            }
            // The roof: swept, black, with gold ridges and curled tips.
            const int n = 10;
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90, 0);
                Vector3 R(float u, float v)
                {
                    // u: across (-1..1), v: from the top (0) to the eave (1)
                    float half = Mathf.Lerp(0.05f, 0.86f, v), y = 1.52f - 0.52f * Mathf.Pow(v, 0.62f)
                        + 0.20f * v * v * Mathf.Pow(Mathf.Abs(u), 2.6f);
                    return q * V(u * half, y, half);
                }
                for (int a = 0; a < n; a++)
                    for (int c = 0; c < 6; c++)
                    {
                        float u0 = a * 2f / n - 1, u1 = (a + 1) * 2f / n - 1, v0 = c / 6f, v1 = (c + 1) / 6f;
                        Vector3 p0 = R(u0, v1), p1 = R(u0, v0), p2 = R(u1, v0), p3 = R(u1, v1);
                        Vector3 N = Vector3.Cross(p3 - p0, p1 - p0).normalized;
                        if (N.y < 0) N = -N;
                        W2(k, G, p0, p1, p2, p3, lacquer, N);
                        W2(k, G, p0 + Vector3.down * 0.02f, p1 + Vector3.down * 0.02f, p2 + Vector3.down * 0.02f,
                            p3 + Vector3.down * 0.02f, red, -N);
                    }
                Vector3 last = R(1, 0);
                for (int c = 1; c <= 8; c++)
                {
                    var e = R(1, c / 8f) + Vector3.up * 0.012f;
                    k.Tube(G, last, e, 0.026f, 0.026f, 8, gold);
                    last = e;
                }
                var tip = last + q * V(0.10f, 0.13f, 0.10f);
                k.Tube(G, last, tip, 0.026f, 0.034f, 8, gold);
                k.Ball(G, tip, Vector3.one * 0.05f, gold, 10, 8);
                // A cord with a tassel and a bell from every corner.
                k.Tube(P, last, last + Vector3.down * 0.42f, 0.014f, 0.014f, 6, cord);
                k.Tube(P, last + Vector3.down * 0.42f, last + Vector3.down * 0.62f, 0.028f, 0.045f, 10, cord);
                k.Ball(G, last + Vector3.down * 0.36f, Vector3.one * 0.045f, gold, 10, 8);
                for (int a = 0; a < 8; a++)
                {
                    float u0 = a * 0.25f - 1, u1 = u0 + 0.25f;
                    k.Tube(G, R(u0, 1), R(u1, 1), 0.020f, 0.020f, 7, gold);
                }
                k.Ball(G, R(0, 0.62f) + q * V(0, 0.01f, 0.02f), Turned(q, V(0.10f, 0.10f, 0.02f)), gold, 14, 8);
            }
            // A golden bird on top. It has seen everything.
            k.Soft(G, V(0, 1.55f, 0), V(0.16f, 0.10f, 0.16f), 0.02f, gold);
            k.Ball(G, V(0, 1.72f, 0), V(0.075f, 0.09f, 0.13f), gold, 14, 10);
            k.Tube(G, V(0, 1.76f, 0.09f), V(0, 1.90f, 0.13f), 0.032f, 0.026f, 9, gold);
            k.Ball(G, V(0, 1.92f, 0.14f), Vector3.one * 0.042f, gold, 12, 8);
            k.Tube(G, V(0, 1.915f, 0.17f), V(0, 1.90f, 0.23f), 0.016f, 0.003f, 7, red);
            for (int s = -1; s <= 1; s += 2)
                for (int j = 0; j < 4; j++)
                    k.Tube(G, V(s * 0.05f, 1.74f, 0.02f - j * 0.02f),
                        V(s * (0.34f - j * 0.05f), 1.98f - j * 0.09f, -0.04f - j * 0.05f), 0.020f, 0.007f, 6, gold);
            for (int j = -2; j <= 2; j++)
                k.Tube(G, V(j * 0.015f, 1.72f, -0.10f), V(j * 0.09f, 1.98f - Mathf.Abs(j) * 0.03f, -0.32f), 0.016f, 0.012f, 6,
                    j % 2 == 0 ? red : gold);
            Part(k, "Mikoshi body", b);
            foreach (int s in new[] { -1, 1 })
                foreach (int f in new[] { -1, 1 })
                {
                    var leg = Point("Leg" + (f > 0 ? "F" : "B") + (s < 0 ? "L" : "R"), g.transform, V(s * 0.27f, 0.60f, f * 0.26f));
                    k = new Kit();
                    k.Tube(P, Vector3.zero, V(0, -0.40f, 0), 0.075f, 0.058f, 10, C(0xF3C7A5));
                    k.Tube(P, V(0, -0.38f, 0), V(0, -0.47f, 0), 0.058f, 0.056f, 10, White);
                    k.Ball(P, V(0, -0.485f, 0.05f), V(0.062f, 0.040f, 0.115f), White, 12, 8);
                    k.Soft(P, V(0, -0.528f, 0.04f), V(0.13f, 0.022f, 0.27f), 0.008f, Wood);
                    foreach (int t in new[] { -1, 1 }) k.Box(P, V(0, -0.565f, 0.04f + t * 0.065f), V(0.12f, 0.06f, 0.028f), Wood);
                    k.Tube(P, V(0, -0.51f, 0.12f), V(-0.05f, -0.51f, 0.02f), 0.010f, 0.010f, 5, red);
                    k.Tube(P, V(0, -0.51f, 0.12f), V(0.05f, -0.51f, 0.02f), 0.010f, 0.010f, 5, red);
                    Part(k, "Mikoshi leg " + s + f, leg);
                }
            return g;
        }

        /// The size of a box turned by a right angle.
        static Vector3 Turned(Quaternion q, Vector3 s)
        {
            var v = q * s;
            return V(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        }

        static void Melonpan(Kit k, Vector3 at, float r)
        {
            Color crust = C(0xE9C46A), line = C(0xC79A3E);
            k.Ball(P, at, V(r, r * 0.62f, r), crust, 16, 10);
            for (int i = -2; i <= 2; i++)
            {
                float o = i * 0.36f * r, w = Mathf.Sqrt(Mathf.Max(0, r * r - o * o));
                foreach (bool x in new[] { true, false })
                {
                    Vector3 last = Vector3.zero;
                    for (int j = 0; j <= 8; j++)
                    {
                        float a = Mathf.Lerp(12, 168, j / 8f) * Mathf.Deg2Rad, h = w * Mathf.Cos(a);
                        float y = 0.62f * Mathf.Sqrt(Mathf.Max(0, r * r - o * o - h * h)) + r * 0.012f;
                        var p = at + (x ? V(h, y, o) : V(o, y, h));
                        if (j > 0) k.Tube(P, last, p, r * 0.028f, r * 0.028f, 5, line);
                        last = p;
                    }
                }
            }
        }

        /// A stand on the pavement, open to +Z. Whoever runs it is under the counter.
        static GameObject Stand()
        {
            var g = Root("Stand");
            var b = Point("Body", g.transform, Vector3.zero);
            var k = new Kit();
            Color green = C(0x5E9E56), cream = C(0xF6EBCB), wood = C(0xA8703F);
            const float W = 2.3f, D = 1.25f;
            k.Soft(P, V(0, 0.50f, D / 2 - 0.16f), V(W, 1.0f, 0.30f), 0.02f, cream);
            for (int i = 0; i < 9; i++)
                k.Box(P, V(-W / 2 + 0.128f + i * 0.256f, 0.48f, D / 2 - 0.002f), V(0.02f, 0.86f, 0.012f), wood);
            k.Soft(G, V(0, 1.02f, D / 2 - 0.12f), V(W + 0.12f, 0.06f, 0.52f), 0.02f, wood);
            foreach (int s in new[] { -1, 1 })
            {
                k.Box(P, V(s * (W / 2 - 0.03f), 0.55f, 0), V(0.06f, 1.1f, D), cream);
                foreach (int f in new[] { -1, 1 })
                    k.Box(P, V(s * (W / 2 - 0.04f), 1.18f, f * (D / 2 - 0.05f)), V(0.08f, 2.36f, 0.08f), wood);
            }
            k.Box(P, V(0, 1.12f, -D / 2 + 0.03f), V(W, 2.24f, 0.06f), C(0xE4D3A6));
            for (int j = 0; j < 2; j++)
            {
                k.Box(P, V(0, 1.32f + j * 0.42f, -D / 2 + 0.20f), V(W - 0.2f, 0.03f, 0.30f), wood);
                for (int i = 0; i < 6; i++) Melonpan(k, V(-0.86f + i * 0.345f, 1.37f + j * 0.42f, -D / 2 + 0.22f), 0.125f);
            }
            for (int i = 0; i < 4; i++) Melonpan(k, V(-0.85f + i * 0.30f, 1.08f, D / 2 - 0.10f), 0.12f);
            // The oven that takes its time.
            k.Soft(G, V(0.78f, 1.24f, D / 2 - 0.18f), V(0.42f, 0.36f, 0.34f), 0.03f, C(0x4A525C));
            k.Soft(G, V(0.78f, 1.24f, D / 2 - 0.004f), V(0.30f, 0.20f, 0.02f), 0.01f, C(0xFFB04A));
            // Striped awning.
            const int n = 11;
            for (int i = 0; i < n; i++)
            {
                float x0 = -W / 2 - 0.12f + i * (W + 0.24f) / n, x1 = x0 + (W + 0.24f) / n;
                var c = i % 2 == 0 ? green : White;
                Vector3 a = V(x0, 2.52f, -D / 2 - 0.08f), e = V(x1, 2.52f, -D / 2 - 0.08f), f = V(x0, 2.20f, D / 2 + 0.42f),
                    h = V(x1, 2.20f, D / 2 + 0.42f);
                W2(k, P, f, a, e, h, c, V(0, 1, 0.2f).normalized);
                W2(k, P, f + V(0, -0.02f, 0), a + V(0, -0.02f, 0), e + V(0, -0.02f, 0), h + V(0, -0.02f, 0), c * 0.86f,
                    V(0, -1, -0.2f).normalized);
                W2(k, P, f + V(0, -0.16f, 0), f, h, h + V(0, -0.16f, 0), c, Vector3.forward);
                W2(k, P, f + V(0, -0.16f, -0.01f), f, h, h + V(0, -0.16f, -0.01f), c, Vector3.back);
            }
            // The biggest melonpan in town. Not for sale.
            k.Tube(P, V(0, 2.36f, 0), V(0, 2.72f, 0), 0.05f, 0.05f, 8, wood);
            Melonpan(k, V(0, 2.98f, 0), 0.52f);
            foreach (int s in new[] { -1, 1 })
            {
                k.Ball(P, V(s * 0.15f, 3.02f, 0.475f), V(0.035f, 0.05f, 0.02f), Ink, 10, 7);
                k.Ball(P, V(s * 0.26f, 2.93f, 0.43f), V(0.05f, 0.03f, 0.02f), Pink, 10, 6);
            }
            k.Tube(P, V(-0.05f, 2.95f, 0.50f), V(0, 2.925f, 0.505f), 0.010f, 0.010f, 5, Ink);
            k.Tube(P, V(0.05f, 2.95f, 0.50f), V(0, 2.925f, 0.505f), 0.010f, 0.010f, 5, Ink);
            Part(k, "Stand", b);
            var flag = Point("Flag", b, V(-0.45f, 0.92f, 0.05f));
            k = new Kit();
            k.Tube(P, V(0, -0.35f, 0), V(0, 0.22f, 0), 0.05f, 0.045f, 9, C(0xF3C7A5));
            k.Ball(P, V(0, 0.25f, 0), Vector3.one * 0.065f, C(0xF3C7A5), 12, 8);
            k.Tube(P, V(0, 0.10f, 0.02f), V(0, 0.80f, 0.02f), 0.013f, 0.013f, 6, wood);
            foreach (int s in new[] { -1, 1 }) k.Quad(P, V(0.20f, 0.66f, 0.02f), V(0, 0, s), Vector3.up, 0.40f, 0.26f, White);
            Part(k, "Stand flag", flag);
            foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.layer = 0;
            var box = g.AddComponent<BoxCollider>();
            box.center = V(0, 1.2f, 0);
            box.size = V(W, 2.4f, D);
            return g;
        }

        /// One metre thirty-eight of common sense.
        static GameObject Granny()
        {
            var g = Root("Granny");
            Color skin = C(0xF1C9A8), hair = C(0xD9D6DC), dress = C(0x7C5C9B), apron = C(0xFBF6EC), sock = C(0xEDE8E0), bag = C(0xC23B4B);
            var b = Point("Body", g.transform, V(0, 0.50f, 0));
            var k = new Kit();
            // A skirt to the ankles, a bent back, an apron with a pocket.
            Tapered(k, P, V(0, -0.36f, 0), V(0, 0.10f, -0.01f), V(0.24f, 1, 0.20f), V(0.185f, 1, 0.155f), dress);
            Tapered(k, P, V(0, 0.08f, -0.01f), V(0, 0.44f, 0.10f), V(0.185f, 1, 0.155f), V(0.165f, 1, 0.135f), dress);
            k.Ball(P, V(0, 0.44f, 0.09f), V(0.180f, 0.09f, 0.145f), dress, 16, 10);
            k.Ball(P, V(0, 0.32f, -0.03f), V(0.165f, 0.17f, 0.13f), dress, 16, 10);
            Tapered(k, P, V(0, -0.28f, 0.035f), V(0, 0.12f, 0.030f), V(0.205f, 1, 0.185f), V(0.170f, 1, 0.142f), apron, 0.5f);
            Tapered(k, P, V(0, 0.12f, 0.030f), V(0, 0.40f, 0.118f), V(0.150f, 1, 0.140f), V(0.115f, 1, 0.126f), apron, 0.5f);
            k.Soft(P, V(0.07f, -0.04f, 0.225f), V(0.12f, 0.10f, 0.02f), 0.01f, C(0xF0D9E4));
            k.Ring(P, V(0, 0.12f, 0.0f), Vector3.up, 0.176f, 0.014f, apron, 22);
            foreach (int s in new[] { -1, 1 }) k.Ball(P, V(s * 0.05f, 0.13f, -0.185f), V(0.055f, 0.032f, 0.02f), apron, 10, 6);
            Part(k, "Granny body", b);
            var head = Point("Head", b, V(0, 0.50f, 0.13f));
            k = new Kit();
            k.Tube(P, V(0, -0.06f, -0.01f), V(0, 0.04f, 0), 0.045f, 0.045f, 9, skin);
            k.Ball(P, V(0, 0.14f, 0.02f), V(0.128f, 0.135f, 0.125f), skin, 20, 14);
            k.Ball(P, V(0, 0.175f, -0.015f), V(0.142f, 0.135f, 0.130f), hair, 20, 14);
            k.Ball(P, V(0, 0.30f, -0.06f), Vector3.one * 0.070f, hair, 14, 10);
            k.Tube(P, V(-0.12f, 0.335f, -0.07f), V(0.12f, 0.285f, -0.05f), 0.007f, 0.007f, 6, Red);
            k.Ball(G, V(-0.125f, 0.338f, -0.07f), Vector3.one * 0.018f, Gold, 8, 6);
            foreach (int s in new[] { -1, 1 })
            {
                k.Ball(P, V(s * 0.128f, 0.13f, 0.01f), V(0.018f, 0.030f, 0.022f), skin, 8, 6);
                // Glasses, and eyes shut with contentment. For now.
                k.Ring(G, V(s * 0.050f, 0.140f, 0.143f), V(s * 0.18f, 0, 1), 0.034f, 0.0045f, Dark, 18);
                var last = V(s * 0.028f, 0.134f, 0.146f);
                for (int j = 1; j <= 5; j++)
                {
                    float a = j / 5f;
                    var p = V(s * (0.028f + 0.044f * a), 0.134f + 0.014f * Mathf.Sin(a * Mathf.PI), 0.146f - 0.010f * a);
                    k.Tube(P, last, p, 0.0035f, 0.0035f, 5, Ink);
                    last = p;
                }
                k.Ball(P, V(s * 0.075f, 0.095f, 0.118f), V(0.024f, 0.015f, 0.010f), Pink, 10, 6);
                k.Tube(P, V(s * 0.030f, 0.190f, 0.136f), V(s * 0.072f, 0.196f, 0.122f), 0.005f, 0.003f, 5, hair);
            }
            k.Tube(G, V(-0.017f, 0.142f, 0.150f), V(0.017f, 0.142f, 0.150f), 0.004f, 0.004f, 5, Dark);
            k.Ball(P, V(0, 0.112f, 0.148f), V(0.014f, 0.012f, 0.012f), C(0xE9B590), 8, 6);
            k.Tube(P, V(-0.022f, 0.074f, 0.134f), V(0, 0.067f, 0.140f), 0.0035f, 0.0035f, 5, C(0xA8514A));
            k.Tube(P, V(0.022f, 0.074f, 0.134f), V(0, 0.067f, 0.140f), 0.0035f, 0.0035f, 5, C(0xA8514A));
            Part(k, "Granny head", head);
            foreach (int s in new[] { -1, 1 })
            {
                var arm = Point(s < 0 ? "ArmL" : "ArmR", b, V(s * 0.165f, 0.42f, 0.09f));
                k = new Kit();
                Vector3 el = V(s * 0.055f, -0.17f, 0.02f), hand = V(s * 0.045f, -0.30f, 0.14f);
                k.Tube(P, Vector3.zero, el, 0.060f, 0.052f, 10, dress);
                k.Ball(P, el, Vector3.one * 0.052f, dress, 10, 8);
                k.Tube(P, el, Vector3.Lerp(el, hand, 0.75f), 0.052f, 0.056f, 10, apron);
                k.Ball(P, hand, Vector3.one * 0.036f, skin, 10, 8);
                if (s < 0)
                {
                    // The cane.
                    k.Tube(P, hand + V(0, 0.04f, 0.01f), hand + V(-0.01f, -0.61f, 0.10f), 0.013f, 0.011f, 8, Wood);
                    k.Tube(P, hand + V(0, 0.04f, 0.01f), hand + V(0, 0.05f, -0.08f), 0.015f, 0.013f, 8, Wood);
                }
                else
                {
                    // The bag. What is in it, nobody knows. It weighs nine kilos.
                    k.Ring(P, hand + V(0, -0.06f, 0), Vector3.right, 0.065f, 0.010f, C(0x6E2230), 18);
                    k.Soft(G, hand + V(0, -0.22f, 0), V(0.13f, 0.22f, 0.27f), 0.04f, bag);
                    k.Ball(G, hand + V(0, -0.11f, 0), Vector3.one * 0.018f, Gold, 8, 6);
                    k.Tube(P, hand + V(0, -0.10f, 0.08f), hand + V(0.01f, 0.10f, 0.16f), 0.016f, 0.020f, 7, White);
                    k.Tube(P, hand + V(0.01f, 0.10f, 0.16f), hand + V(0.02f, 0.24f, 0.20f), 0.020f, 0.028f, 7, Leaf);
                }
                Part(k, "Granny arm " + (s < 0 ? "L" : "R"), arm);
                var foot = Point(s < 0 ? "FootL" : "FootR", g.transform, V(s * 0.085f, 0.20f, 0));
                k = new Kit();
                k.Tube(P, V(0, 0, 0), V(0, -0.15f, 0), 0.045f, 0.040f, 9, sock);
                k.Ball(P, V(0, -0.150f, 0.035f), V(0.048f, 0.035f, 0.095f), sock, 12, 8);
                k.Soft(P, V(0, -0.185f, 0.03f), V(0.10f, 0.025f, 0.21f), 0.01f, C(0xB0413A));
                Part(k, "Granny foot " + (s < 0 ? "L" : "R"), foot);
            }
            return g;
        }

        /// An oval cone from a to b; 'part' below 1 = only the front of it.
        static void Tapered(Kit k, Material m, Vector3 a, Vector3 b, Vector3 ra, Vector3 rb, Color c, float part = 1)
        {
            int n = part < 1 ? 12 : 22;
            float open = part * Mathf.PI * 2;
            for (int i = 0; i < n; i++)
            {
                Vector3 D(int j)
                {
                    float w = -open / 2 + j * open / n;
                    return V(Mathf.Sin(w), 0, Mathf.Cos(w));
                }
                Vector3 d0 = D(i), d1 = D(i + 1);
                W2(k, m, a + V(d0.x * ra.x, 0, d0.z * ra.z), b + V(d0.x * rb.x, 0, d0.z * rb.z), b + V(d1.x * rb.x, 0, d1.z * rb.z),
                    a + V(d1.x * ra.x, 0, d1.z * ra.z), c, (d0 + d1).normalized);
            }
        }
    }
}
